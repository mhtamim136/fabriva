import { Context, Contract, Info, Returns, Transaction } from 'fabric-contract-api';

type DocStatus = 'Registered' | 'Attested' | 'Revoked' | 'Superseded';
type ShipmentLifecycle = 'Created' | 'LoadingApproved' | 'Dispatched' | 'Delivered';

interface DocumentLedgerRecord {
    docType: 'document';
    documentId: string;
    shipmentId: string;
    documentType: string;
    hash: string;
    dataHash?: string | null;
    uploadedBy: string;
    signerMsp?: string;
    signerRole?: string;
    signerId?: string;
    status: DocStatus;
    attested: boolean;
    attestedBy: string | null;
    attestedRole: string | null;
    attestedMsp?: string | null;
    attestedSignerId?: string | null;
    attestedAt: string | null;
    rejectionReason?: string | null;
    supersededBy?: string | null;
    registeredAt: string;
}

interface ShipmentLedgerRecord {
    docType: 'shipment';
    shipmentId: string;
    status: ShipmentLifecycle;
    updatedByMsp?: string;
    updatedByRole?: string;
    updatedBySignerId?: string;
    note?: string | null;
    updatedAt: string;
}

const PRE_LOADING_DOCS = ['LC', 'CommercialInvoice', 'PackingList'];
const ALL_REQUIRED_DOCS = ['LC', 'CommercialInvoice', 'PackingList', 'BillOfLading', 'CertificateOfOrigin'];
const BANK_ATTESTED_DOCS = ['LC', 'CommercialInvoice', 'PackingList'];

@Info({ title: 'ExportDocsContract', description: 'Role-enforced private ledger contract with immutable document hashes, post-dispatch lock, and attestation gates (v6.0)' })
export class ExportDocsContract extends Contract {
    private getTxIsoTimestamp(ctx: Context): string {
        const ts = ctx.stub.getTxTimestamp();
        const millis = Number(ts.seconds) * 1000 + Math.floor(ts.nanos / 1_000_000);
        return new Date(millis).toISOString();
    }

    private assertRoleIdentity(
        ctx: Context,
        expectedMsp: string,
        allowedRoles: string[],
        action: string
    ): { mspId: string; roleAttr: string; signerId: string } {
        const cid = ctx.clientIdentity;
        const mspId = cid.getMSPID();
        const roleAttr = cid.getAttributeValue('fabriva.role') || '';
        const signerId = cid.getID();

        if (mspId !== expectedMsp || !allowedRoles.includes(roleAttr)) {
            throw new Error(
                `Chaincode access denied for ${action}: expected MSP=${expectedMsp} and fabriva.role in [${allowedRoles.join(',')}], got MSP=${mspId}, fabriva.role=${roleAttr || 'none'}`
            );
        }

        return { mspId, roleAttr, signerId };
    }

    private assertDocumentAuthority(
        ctx: Context,
        documentType: string,
        action: string
    ): { mspId: string; roleAttr: string; signerId: string } {
        return BANK_ATTESTED_DOCS.includes(documentType)
            ? this.assertRoleIdentity(ctx, 'Org2MSP', ['bank'], `${action}(${documentType})`)
            : this.assertRoleIdentity(ctx, 'Org1MSP', ['admin'], `${action}(${documentType})`);
    }

    private async assertDocsAttested(ctx: Context, shipmentId: string, requiredTypes: string[], stage: string): Promise<void> {
        const missing: string[] = [];

        for (const docType of requiredTypes) {
            const indexKey = `shpdoc:${shipmentId}:${docType}`;
            const docIdBytes = await ctx.stub.getState(indexKey);
            if (!docIdBytes || docIdBytes.length === 0) {
                missing.push(`${docType}:Missing`);
                continue;
            }

            const docId = docIdBytes.toString();
            const docBytes = await ctx.stub.getState(`doc:${docId}`);
            if (!docBytes || docBytes.length === 0) {
                missing.push(`${docType}:NotRegistered`);
                continue;
            }

            const record = JSON.parse(docBytes.toString()) as DocumentLedgerRecord;
            if (record.status !== 'Attested' || !record.attested) {
                missing.push(`${docType}:${record.status}`);
            }
        }

        if (missing.length > 0) {
            throw new Error(`Chaincode gate blocked ${stage} for shipment ${shipmentId}: ${missing.join(', ')}`);
        }
    }

    private async assertShipmentMutable(ctx: Context, shipmentId: string, action: string): Promise<void> {
        const shpBytes = await ctx.stub.getState(`shipment:${shipmentId}`);
        if (!shpBytes || shpBytes.length === 0) {
            return;
        }
        const shp = JSON.parse(shpBytes.toString()) as ShipmentLedgerRecord;
        if (shp.status === 'Dispatched' || shp.status === 'Delivered') {
            throw new Error(`Chaincode lock blocked ${action}: shipment ${shipmentId} is already ${shp.status}.`);
        }
    }

    @Transaction()
    @Returns('string')
    public async RegisterDocument(
        ctx: Context,
        documentId: string,
        shipmentId: string,
        documentType: string,
        hash: string,
        uploadedBy: string,
        dataHash: string = ''
    ): Promise<string> {
        const identity = documentType === 'LC'
            ? this.assertRoleIdentity(ctx, 'Org2MSP', ['bank'], 'RegisterDocument(LC)')
            : this.assertRoleIdentity(ctx, 'Org1MSP', ['exporter'], 'RegisterDocument');

        const key = `doc:${documentId}`;
        const existingBytes = await ctx.stub.getState(key);
        if (existingBytes && existingBytes.length > 0) {
            const existing = JSON.parse(existingBytes.toString()) as DocumentLedgerRecord;
            const normalizedExistingDataHash = existing.dataHash || null;
            const normalizedIncomingDataHash = dataHash || null;
            if (
                existing.shipmentId !== shipmentId
                || existing.documentType !== documentType
                || existing.hash !== hash
                || normalizedExistingDataHash !== normalizedIncomingDataHash
            ) {
                throw new Error(
                    `Chaincode integrity conflict for RegisterDocument(${documentId}): existing record hash/metadata does not match incoming payload.`
                );
            }
            return JSON.stringify({
                documentId: existing.documentId,
                status: existing.status,
                txId: ctx.stub.getTxID()
            });
        }

        await this.assertShipmentMutable(ctx, shipmentId, `RegisterDocument(${documentId})`);

        const record: DocumentLedgerRecord = {
            docType: 'document',
            documentId,
            shipmentId,
            documentType,
            hash,
            dataHash: dataHash || null,
            uploadedBy,
            signerMsp: identity.mspId,
            signerRole: identity.roleAttr,
            signerId: identity.signerId,
            status: 'Registered',
            attested: false,
            attestedBy: null,
            attestedRole: null,
            attestedMsp: null,
            attestedSignerId: null,
            attestedAt: null,
            rejectionReason: null,
            supersededBy: null,
            registeredAt: this.getTxIsoTimestamp(ctx)
        };

        await ctx.stub.putState(key, Buffer.from(JSON.stringify(record)));
        await ctx.stub.putState(`shpdoc:${shipmentId}:${documentType}`, Buffer.from(documentId));

        return JSON.stringify({
            documentId,
            status: 'Registered',
            txId: ctx.stub.getTxID()
        });
    }

    @Transaction()
    @Returns('string')
    public async AnchorLC(
        ctx: Context,
        documentId: string,
        shipmentId: string,
        fileHash: string,
        dataHash: string,
        anchoredBy: string
    ): Promise<string> {
        const identity = this.assertRoleIdentity(ctx, 'Org2MSP', ['bank'], 'AnchorLC');
        const key = `doc:${documentId}`;
        const existingBytes = await ctx.stub.getState(key);
        if (existingBytes && existingBytes.length > 0) {
            const existing = JSON.parse(existingBytes.toString()) as DocumentLedgerRecord;
            const normalizedExistingDataHash = existing.dataHash || null;
            const normalizedIncomingDataHash = dataHash || null;
            if (
                existing.shipmentId === shipmentId
                && existing.documentType === 'LC'
                && existing.hash === fileHash
                && normalizedExistingDataHash === normalizedIncomingDataHash
            ) {
                return JSON.stringify({
                    documentId: existing.documentId,
                    status: existing.status,
                    txId: ctx.stub.getTxID()
                });
            }

            throw new Error(
                `Chaincode integrity conflict for AnchorLC(${documentId}): documentId already exists and cannot be overwritten. Use a new documentId and SupersedeDocument.`
            );
        }

        await this.assertShipmentMutable(ctx, shipmentId, `AnchorLC(${documentId})`);

        const now = this.getTxIsoTimestamp(ctx);

        const record: DocumentLedgerRecord = {
            docType: 'document',
            documentId,
            shipmentId,
            documentType: 'LC',
            hash: fileHash,
            dataHash: dataHash || null,
            uploadedBy: anchoredBy,
            signerMsp: identity.mspId,
            signerRole: identity.roleAttr,
            signerId: identity.signerId,
            status: 'Attested',
            attested: true,
            attestedBy: anchoredBy,
            attestedRole: 'Bank',
            attestedMsp: identity.mspId,
            attestedSignerId: identity.signerId,
            attestedAt: now,
            rejectionReason: null,
            supersededBy: null,
            registeredAt: now
        };

        await ctx.stub.putState(`doc:${documentId}`, Buffer.from(JSON.stringify(record)));
        await ctx.stub.putState(`shpdoc:${shipmentId}:LC`, Buffer.from(documentId));

        return JSON.stringify({
            documentId,
            status: 'Attested',
            txId: ctx.stub.getTxID()
        });
    }

    @Transaction()
    @Returns('string')
    public async AttestDocument(
        ctx: Context,
        documentId: string,
        attestedBy: string,
        role: string
    ): Promise<string> {
        const key = `doc:${documentId}`;
        const bytes = await ctx.stub.getState(key);
        if (!bytes || bytes.length === 0) {
            throw new Error(`Document ${documentId} is not registered on the ledger.`);
        }

        const record = JSON.parse(bytes.toString()) as DocumentLedgerRecord;
        if (record.status === 'Superseded') {
            throw new Error(`Document ${documentId} has been superseded and cannot be attested.`);
        }
        await this.assertShipmentMutable(ctx, record.shipmentId, `AttestDocument(${documentId})`);

        const identity = this.assertDocumentAuthority(ctx, record.documentType, 'AttestDocument');

        record.attested = true;
        record.attestedBy = attestedBy;
        record.attestedRole = role;
        record.attestedMsp = identity.mspId;
        record.attestedSignerId = identity.signerId;
        record.attestedAt = this.getTxIsoTimestamp(ctx);
        record.rejectionReason = null;
        record.status = 'Attested';

        await ctx.stub.putState(key, Buffer.from(JSON.stringify(record)));

        return JSON.stringify({
            documentId,
            status: 'Attested',
            txId: ctx.stub.getTxID()
        });
    }

    @Transaction()
    @Returns('string')
    public async RevokeDocument(
        ctx: Context,
        documentId: string,
        revokedBy: string,
        role: string,
        reason: string
    ): Promise<string> {
        const key = `doc:${documentId}`;
        const bytes = await ctx.stub.getState(key);
        if (!bytes || bytes.length === 0) {
            throw new Error(`Document ${documentId} is not registered on the ledger.`);
        }

        const record = JSON.parse(bytes.toString()) as DocumentLedgerRecord;
        if (record.status === 'Superseded') {
            throw new Error(`Document ${documentId} has been superseded and cannot be revoked.`);
        }
        await this.assertShipmentMutable(ctx, record.shipmentId, `RevokeDocument(${documentId})`);

        const identity = this.assertDocumentAuthority(ctx, record.documentType, 'RevokeDocument');

        record.attested = false;
        record.attestedBy = revokedBy;
        record.attestedRole = role;
        record.attestedMsp = identity.mspId;
        record.attestedSignerId = identity.signerId;
        record.attestedAt = this.getTxIsoTimestamp(ctx);
        record.rejectionReason = reason || 'Revoked';
        record.status = 'Revoked';

        await ctx.stub.putState(key, Buffer.from(JSON.stringify(record)));

        return JSON.stringify({
            documentId,
            status: 'Revoked',
            txId: ctx.stub.getTxID()
        });
    }

    @Transaction()
    @Returns('string')
    public async SupersedeDocument(
        ctx: Context,
        documentId: string,
        supersededByDocumentId: string
    ): Promise<string> {
        const key = `doc:${documentId}`;
        const bytes = await ctx.stub.getState(key);
        if (!bytes || bytes.length === 0) {
            return JSON.stringify({
                documentId,
                status: 'Superseded',
                txId: ctx.stub.getTxID()
            });
        }

        const record = JSON.parse(bytes.toString()) as DocumentLedgerRecord;
        if (record.status === 'Superseded') {
            if (record.supersededBy === supersededByDocumentId) {
                return JSON.stringify({
                    documentId,
                    status: 'Superseded',
                    txId: ctx.stub.getTxID()
                });
            }
            throw new Error(`Document ${documentId} has already been superseded by ${record.supersededBy}.`);
        }
        await this.assertShipmentMutable(ctx, record.shipmentId, `SupersedeDocument(${documentId})`);

        if (record.documentType === 'LC') {
            this.assertRoleIdentity(ctx, 'Org2MSP', ['bank'], 'SupersedeDocument(LC)');
        } else {
            this.assertRoleIdentity(ctx, 'Org1MSP', ['exporter', 'admin'], `SupersedeDocument(${record.documentType})`);
        }

        record.attested = false;
        record.status = 'Superseded';
        record.supersededBy = supersededByDocumentId;

        await ctx.stub.putState(key, Buffer.from(JSON.stringify(record)));

        return JSON.stringify({
            documentId,
            status: 'Superseded',
            txId: ctx.stub.getTxID()
        });
    }

    @Transaction(false)
    @Returns('string')
    public async VerifyDocument(ctx: Context, documentId: string, hash: string): Promise<string> {
        const key = `doc:${documentId}`;
        const bytes = await ctx.stub.getState(key);
        if (!bytes || bytes.length === 0) {
            return JSON.stringify({
                result: 'MISMATCH',
                status: 'NotFound',
                attested: false,
                dataHash: null,
                attestedBy: null
            });
        }

        const record = JSON.parse(bytes.toString()) as DocumentLedgerRecord;
        const matches = record.hash === hash;
        const validAttested = record.status === 'Attested' && Boolean(record.attested);

        return JSON.stringify({
            result: matches ? 'MATCH' : 'MISMATCH',
            status: record.status,
            attested: validAttested,
            dataHash: record.dataHash || null,
            attestedBy: validAttested ? record.attestedBy : null
        });
    }

    @Transaction()
    @Returns('string')
    public async ResetShipmentLoadingApproval(
        ctx: Context,
        shipmentId: string,
        reason: string
    ): Promise<string> {
        const cid = ctx.clientIdentity;
        const mspId = cid.getMSPID();
        const roleAttr = cid.getAttributeValue('fabriva.role') || '';
        const allowed = (mspId === 'Org1MSP' && ['exporter', 'admin'].includes(roleAttr))
            || (mspId === 'Org2MSP' && roleAttr === 'bank');
        if (!allowed) {
            throw new Error(`Chaincode access denied for ResetShipmentLoadingApproval: got MSP=${mspId}, fabriva.role=${roleAttr || 'none'}`);
        }

        const key = `shipment:${shipmentId}`;
        const existingBytes = await ctx.stub.getState(key);
        if (!existingBytes || existingBytes.length === 0) {
            return JSON.stringify({ shipmentId, status: 'Created', txId: ctx.stub.getTxID() });
        }

        const existing = JSON.parse(existingBytes.toString()) as ShipmentLedgerRecord;
        if (existing.status === 'Dispatched' || existing.status === 'Delivered') {
            throw new Error(`Cannot reset loading approval for shipment ${shipmentId} from ${existing.status}.`);
        }

        const record: ShipmentLedgerRecord = {
            docType: 'shipment',
            shipmentId,
            status: 'Created',
            updatedByMsp: mspId,
            updatedByRole: roleAttr,
            updatedBySignerId: cid.getID(),
            note: reason || 'Loading approval reset',
            updatedAt: this.getTxIsoTimestamp(ctx)
        };

        await ctx.stub.putState(key, Buffer.from(JSON.stringify(record)));

        return JSON.stringify({
            shipmentId,
            status: 'Created',
            txId: ctx.stub.getTxID()
        });
    }

    @Transaction()
    @Returns('string')
    public async UpdateShipmentStatus(
        ctx: Context,
        shipmentId: string,
        status: string
    ): Promise<string> {
        if (!['LoadingApproved', 'Dispatched', 'Delivered'].includes(status)) {
            throw new Error(`Invalid shipment status transition target: '${status}'. Allowed: LoadingApproved, Dispatched, Delivered.`);
        }

        const identity = status === 'Delivered'
            ? this.assertRoleIdentity(ctx, 'Org2MSP', ['buyer'], 'UpdateShipmentStatus(Delivered)')
            : status === 'LoadingApproved'
                ? this.assertRoleIdentity(ctx, 'Org1MSP', ['admin'], 'UpdateShipmentStatus(LoadingApproved)')
                : this.assertRoleIdentity(ctx, 'Org1MSP', ['exporter'], 'UpdateShipmentStatus(Dispatched)');

        const key = `shipment:${shipmentId}`;
        const existingBytes = await ctx.stub.getState(key);
        const currentStatus = existingBytes && existingBytes.length > 0
            ? (JSON.parse(existingBytes.toString()) as ShipmentLedgerRecord).status
            : 'Created';

        if (status === 'LoadingApproved') {
            if (currentStatus !== 'Created') {
                throw new Error(`Invalid transition: LoadingApproved is only allowed from Created (current: ${currentStatus}).`);
            }
            await this.assertDocsAttested(ctx, shipmentId, PRE_LOADING_DOCS, 'LoadingApproved');
        } else if (status === 'Dispatched') {
            if (currentStatus !== 'LoadingApproved') {
                throw new Error(`Invalid transition: Dispatched is only allowed from LoadingApproved (current: ${currentStatus}).`);
            }
            await this.assertDocsAttested(ctx, shipmentId, ALL_REQUIRED_DOCS, 'Dispatched');
        } else if (status === 'Delivered') {
            if (currentStatus !== 'Dispatched') {
                throw new Error(`Invalid transition: Delivered is only allowed from Dispatched (current: ${currentStatus}).`);
            }
        }

        const record: ShipmentLedgerRecord = {
            docType: 'shipment',
            shipmentId,
            status: status as ShipmentLifecycle,
            updatedByMsp: identity.mspId,
            updatedByRole: identity.roleAttr,
            updatedBySignerId: identity.signerId,
            note: null,
            updatedAt: this.getTxIsoTimestamp(ctx)
        };

        await ctx.stub.putState(key, Buffer.from(JSON.stringify(record)));

        return JSON.stringify({
            shipmentId,
            status,
            txId: ctx.stub.getTxID()
        });
    }

    @Transaction(false)
    @Returns('string')
    public async GetDocumentHistory(ctx: Context, documentId: string): Promise<string> {
        return this.readKeyHistory(ctx, `doc:${documentId}`);
    }

    @Transaction(false)
    @Returns('string')
    public async GetShipmentHistory(ctx: Context, shipmentId: string): Promise<string> {
        return this.readKeyHistory(ctx, `shipment:${shipmentId}`);
    }

    private async readKeyHistory(ctx: Context, key: string): Promise<string> {
        const iterator = await ctx.stub.getHistoryForKey(key);
        const history: Array<{ txId: string; timestamp: string; isDelete: boolean; value: unknown }> = [];

        try {
            while (true) {
                const res = await iterator.next();
                if (res.value) {
                    const mod = res.value;
                    const millis = Number(mod.timestamp.seconds) * 1000 + Math.floor(mod.timestamp.nanos / 1_000_000);
                    let parsed: unknown = null;
                    if (mod.value && mod.value.length > 0) {
                        parsed = JSON.parse(Buffer.from(mod.value).toString('utf8'));
                    }
                    history.push({
                        txId: mod.txId,
                        timestamp: new Date(millis).toISOString(),
                        isDelete: mod.isDelete,
                        value: parsed
                    });
                }
                if (res.done) {
                    break;
                }
            }
        } finally {
            await iterator.close();
        }

        return JSON.stringify(history);
    }
}

export const contracts: typeof Contract[] = [ExportDocsContract];
