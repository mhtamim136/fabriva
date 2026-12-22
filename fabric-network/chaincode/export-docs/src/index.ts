import { Context, Contract, Info, Returns, Transaction } from 'fabric-contract-api';

interface DocumentLedgerRecord {
    docType: 'document';
    documentId: string;
    shipmentId: string;
    documentType: string;
    hash: string;
    uploadedBy: string;
    signerMsp?: string;
    signerRole?: string;
    signerId?: string;
    status: 'Registered' | 'Attested';
    attested: boolean;
    attestedBy: string | null;
    attestedRole: string | null;
    attestedMsp?: string | null;
    attestedSignerId?: string | null;
    attestedAt: string | null;
    registeredAt: string;
}

interface ShipmentLedgerRecord {
    docType: 'shipment';
    shipmentId: string;
    status: string;
    updatedByMsp?: string;
    updatedByRole?: string;
    updatedBySignerId?: string;
    updatedAt: string;
}

@Info({ title: 'ExportDocsContract', description: 'Role-enforced private ledger contract for export document hashes, attestations, and shipment lifecycle' })
export class ExportDocsContract extends Contract {
    private getTxIsoTimestamp(ctx: Context): string {
        const ts = ctx.stub.getTxTimestamp();
        const millis = Number(ts.seconds) * 1000 + Math.floor(ts.nanos / 1_000_000);
        return new Date(millis).toISOString();
    }

    private assertRoleIdentity(ctx: Context, expectedMsp: string, allowedRoles: string[], action: string): { mspId: string; roleAttr: string; signerId: string } {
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

    @Transaction()
    @Returns('string')
    public async RegisterDocument(
        ctx: Context,
        documentId: string,
        shipmentId: string,
        documentType: string,
        hash: string,
        uploadedBy: string
    ): Promise<string> {
        const identity = this.assertRoleIdentity(ctx, 'Org1MSP', ['exporter'], 'RegisterDocument');

        const key = `doc:${documentId}`;
        const existingBytes = await ctx.stub.getState(key);
        if (existingBytes && existingBytes.length > 0) {
            const existing = JSON.parse(existingBytes.toString()) as DocumentLedgerRecord;
            return JSON.stringify({
                documentId: existing.documentId,
                status: existing.status,
                txId: ctx.stub.getTxID()
            });
        }

        const record: DocumentLedgerRecord = {
            docType: 'document',
            documentId,
            shipmentId,
            documentType,
            hash,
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
            registeredAt: this.getTxIsoTimestamp(ctx)
        };

        await ctx.stub.putState(key, Buffer.from(JSON.stringify(record)));

        return JSON.stringify({
            documentId,
            status: 'Registered',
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
        const identity = record.documentType === 'LC'
            ? this.assertRoleIdentity(ctx, 'Org2MSP', ['bank'], 'AttestDocument(LC)')
            : this.assertRoleIdentity(ctx, 'Org1MSP', ['admin'], `AttestDocument(${record.documentType})`);

        record.attested = true;
        record.attestedBy = attestedBy;
        record.attestedRole = role;
        record.attestedMsp = identity.mspId;
        record.attestedSignerId = identity.signerId;
        record.attestedAt = this.getTxIsoTimestamp(ctx);
        record.status = 'Attested';

        await ctx.stub.putState(key, Buffer.from(JSON.stringify(record)));

        return JSON.stringify({
            documentId,
            status: 'Attested',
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
                attested: false,
                attestedBy: null
            });
        }

        const record = JSON.parse(bytes.toString()) as DocumentLedgerRecord;
        const matches = record.hash === hash;

        return JSON.stringify({
            result: matches ? 'MATCH' : 'MISMATCH',
            attested: Boolean(record.attested),
            attestedBy: record.attestedBy
        });
    }

    @Transaction()
    @Returns('string')
    public async UpdateShipmentStatus(
        ctx: Context,
        shipmentId: string,
        status: string
    ): Promise<string> {
        const identity = status === 'Delivered'
            ? this.assertRoleIdentity(ctx, 'Org2MSP', ['buyer'], 'UpdateShipmentStatus(Delivered)')
            : this.assertRoleIdentity(ctx, 'Org1MSP', ['exporter', 'admin'], `UpdateShipmentStatus(${status})`);

        const key = `shipment:${shipmentId}`;
        const record: ShipmentLedgerRecord = {
            docType: 'shipment',
            shipmentId,
            status,
            updatedByMsp: identity.mspId,
            updatedByRole: identity.roleAttr,
            updatedBySignerId: identity.signerId,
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
