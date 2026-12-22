import { Router, Request, Response, NextFunction } from 'express';
import { Contract } from '@hyperledger/fabric-gateway';
import * as crypto from 'node:crypto';
import { getDualOrgClients, resetDualOrgClients, RoleGatewayClients } from './fabricClient';

const router = Router();
const decoder = new TextDecoder();

function requireGatewayApiKey(req: Request, res: Response, next: NextFunction): void {
    const expectedKey = process.env.GATEWAY_API_KEY;
    if (!expectedKey) {
        if (process.env.NODE_ENV === 'production') {
            res.status(503).json({ error: 'Gateway API key is not configured.' });
            return;
        }
        next();
        return;
    }

    const providedKey = String(req.header('X-Gateway-Key') || '');
    const expectedBuf = Buffer.from(expectedKey, 'utf8');
    const providedBuf = Buffer.from(providedKey, 'utf8');
    if (expectedBuf.length !== providedBuf.length || !crypto.timingSafeEqual(expectedBuf, providedBuf)) {
        res.status(401).json({ error: 'Unauthorized: invalid or missing X-Gateway-Key.' });
        return;
    }

    next();
}

function allowRoleOverride(requestedRole: unknown, defaultRole: string): string {
    if (requestedRole && process.env.ALLOW_SIGNER_ROLE_OVERRIDE === 'true') {
        return String(requestedRole);
    }
    return defaultRole;
}

router.use('/ledger', requireGatewayApiKey);

function getParam(val: string | string[] | undefined): string {
    return Array.isArray(val) ? val[0] : (val || '');
}

function selectRoleContract(clients: RoleGatewayClients, role: string): Contract {
    switch (role.toLowerCase()) {
        case 'bank':
            return clients.bankContract;
        case 'admin':
            return clients.adminContract;
        case 'buyer':
            return clients.buyerContract;
        default:
            return clients.exporterContract;
    }
}

function handleGatewayError(res: Response, label: string, err: unknown): void {
    console.error(`${label} error:`, err);
    if (err && typeof err === 'object' && 'code' in err && (err as { code?: number }).code === 14) {
        resetDualOrgClients();
    }
    res.status(500).json({ error: err instanceof Error ? err.message : String(err) });
}

router.get('/health', async (_req: Request, res: Response) => {
    try {
        await getDualOrgClients();
        res.json({
            ok: true,
            channel: process.env.CHANNEL_NAME || 'exportchannel',
            chaincode: process.env.CHAINCODE_NAME || 'export-docs',
            identities: {
                exporter: 'Org1MSP (fabriva.role=exporter)',
                admin: 'Org1MSP (fabriva.role=admin)',
                bank: 'Org2MSP (fabriva.role=bank)',
                buyer: 'Org2MSP (fabriva.role=buyer)',
            },
        });
    } catch (err) {
        res.status(503).json({
            ok: false,
            error: err instanceof Error ? err.message : String(err),
        });
    }
});

// Register document (Org1MSP, fabriva.role=exporter)
router.post('/ledger/documents', async (req: Request, res: Response) => {
    try {
        const { documentId, shipmentId, documentType, hash, uploadedBy, signerRole } = req.body ?? {};
        if (!documentId || !shipmentId || !documentType || !hash || !uploadedBy) {
            res.status(400).json({ error: 'documentId, shipmentId, documentType, hash, uploadedBy are required' });
            return;
        }

        const clients = await getDualOrgClients();
        const contract = selectRoleContract(clients, allowRoleOverride(signerRole, 'Exporter'));
        const committed = await contract.submitAsync('RegisterDocument', {
            arguments: [String(documentId), String(shipmentId), String(documentType), String(hash), String(uploadedBy)],
        });
        const status = await committed.getStatus();
        if (!status.successful) {
            throw new Error(`Transaction ${committed.getTransactionId()} failed with code ${status.code}`);
        }

        const payload = JSON.parse(decoder.decode(committed.getResult()));
        res.json({
            txId: committed.getTransactionId(),
            status: payload.status || 'Registered',
        });
    } catch (err) {
        handleGatewayError(res, 'RegisterDocument', err);
    }
});

// Attest document (Bank=Org2MSP role=bank for LC, Admin=Org1MSP role=admin for other docs)
router.post('/ledger/documents/:id/attest', async (req: Request, res: Response) => {
    try {
        const documentId = getParam(req.params.id);
        const { attestedBy, role, signerRole } = req.body ?? {};
        if (!documentId || !attestedBy || !role) {
            res.status(400).json({ error: 'documentId, attestedBy, role are required' });
            return;
        }

        const clients = await getDualOrgClients();
        const contract = selectRoleContract(clients, allowRoleOverride(signerRole, String(role)));
        const committed = await contract.submitAsync('AttestDocument', {
            arguments: [documentId, String(attestedBy), String(role)],
        });
        const status = await committed.getStatus();
        if (!status.successful) {
            throw new Error(`Transaction ${committed.getTransactionId()} failed with code ${status.code}`);
        }

        const payload = JSON.parse(decoder.decode(committed.getResult()));
        res.json({
            txId: committed.getTransactionId(),
            status: payload.status || 'Attested',
        });
    } catch (err) {
        handleGatewayError(res, 'AttestDocument', err);
    }
});

// Verify document (Org2MSP)
router.get('/ledger/documents/:id/verify', async (req: Request, res: Response) => {
    try {
        const documentId = getParam(req.params.id);
        const hash = String(req.query.hash || '');
        if (!documentId || !hash) {
            res.status(400).json({ error: 'documentId and hash query parameter are required' });
            return;
        }

        const { verifyContract } = await getDualOrgClients();
        const bytes = await verifyContract.evaluateTransaction('VerifyDocument', documentId, hash);
        const payload = JSON.parse(decoder.decode(bytes));
        res.json(payload);
    } catch (err) {
        handleGatewayError(res, 'VerifyDocument', err);
    }
});

// Document history (Org2MSP)
router.get('/ledger/documents/:id/history', async (req: Request, res: Response) => {
    try {
        const documentId = getParam(req.params.id);
        const { verifyContract } = await getDualOrgClients();
        const bytes = await verifyContract.evaluateTransaction('GetDocumentHistory', documentId);
        const history = JSON.parse(decoder.decode(bytes));
        res.json(history);
    } catch (err) {
        handleGatewayError(res, 'GetDocumentHistory', err);
    }
});

// Update shipment status (Exporter/Admin for LoadingApproved/Dispatched, Buyer for Delivered)
router.post('/ledger/shipments/:id/status', async (req: Request, res: Response) => {
    try {
        const shipmentId = getParam(req.params.id);
        const { status: shipmentStatus, signerRole } = req.body ?? {};
        if (!shipmentId || !shipmentStatus) {
            res.status(400).json({ error: 'shipmentId and status are required' });
            return;
        }

        const inferredRole = allowRoleOverride(signerRole, shipmentStatus === 'Delivered' ? 'Buyer' : 'Exporter');
        const clients = await getDualOrgClients();
        const contract = selectRoleContract(clients, inferredRole);
        const committed = await contract.submitAsync('UpdateShipmentStatus', {
            arguments: [shipmentId, String(shipmentStatus)],
        });
        const status = await committed.getStatus();
        if (!status.successful) {
            throw new Error(`Transaction ${committed.getTransactionId()} failed with code ${status.code}`);
        }

        res.json({
            txId: committed.getTransactionId(),
            status: String(shipmentStatus),
        });
    } catch (err) {
        handleGatewayError(res, 'UpdateShipmentStatus', err);
    }
});

// Shipment history (Org2MSP)
router.get('/ledger/shipments/:id/history', async (req: Request, res: Response) => {
    try {
        const shipmentId = getParam(req.params.id);
        const { verifyContract } = await getDualOrgClients();
        const bytes = await verifyContract.evaluateTransaction('GetShipmentHistory', shipmentId);
        const history = JSON.parse(decoder.decode(bytes));
        res.json(history);
    } catch (err) {
        handleGatewayError(res, 'GetShipmentHistory', err);
    }
});

export default router;
