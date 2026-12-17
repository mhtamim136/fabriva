import { Router, Request, Response } from 'express';
import { getDualOrgClients } from './fabricClient';

const router = Router();
const decoder = new TextDecoder();

function getParam(val: string | string[] | undefined): string {
    return Array.isArray(val) ? val[0] : (val || '');
}

router.get('/health', async (_req: Request, res: Response) => {
    try {
        await getDualOrgClients();
        res.json({
            ok: true,
            channel: process.env.CHANNEL_NAME || 'exportchannel',
            chaincode: process.env.CHAINCODE_NAME || 'export-docs',
            identities: { write: 'Org1MSP', verify: 'Org2MSP' },
        });
    } catch (err) {
        res.status(503).json({
            ok: false,
            error: err instanceof Error ? err.message : String(err),
        });
    }
});

// Register document (Org1)
router.post('/ledger/documents', async (req: Request, res: Response) => {
    try {
        const { documentId, shipmentId, documentType, hash, uploadedBy } = req.body ?? {};
        if (!documentId || !shipmentId || !documentType || !hash || !uploadedBy) {
            res.status(400).json({ error: 'documentId, shipmentId, documentType, hash, uploadedBy are required' });
            return;
        }

        const { writeContract } = await getDualOrgClients();
        const committed = await writeContract.submitAsync('RegisterDocument', {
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
        console.error('RegisterDocument error:', err);
        res.status(500).json({ error: err instanceof Error ? err.message : String(err) });
    }
});

// Attest document (Org1)
router.post('/ledger/documents/:id/attest', async (req: Request, res: Response) => {
    try {
        const documentId = getParam(req.params.id);
        const { attestedBy, role } = req.body ?? {};
        if (!documentId || !attestedBy || !role) {
            res.status(400).json({ error: 'documentId, attestedBy, role are required' });
            return;
        }

        const { writeContract } = await getDualOrgClients();
        const committed = await writeContract.submitAsync('AttestDocument', {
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
        console.error('AttestDocument error:', err);
        res.status(500).json({ error: err instanceof Error ? err.message : String(err) });
    }
});

// Verify document (Org2)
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
        console.error('VerifyDocument error:', err);
        res.status(500).json({ error: err instanceof Error ? err.message : String(err) });
    }
});

// Document history (Org2)
router.get('/ledger/documents/:id/history', async (req: Request, res: Response) => {
    try {
        const documentId = getParam(req.params.id);
        const { verifyContract } = await getDualOrgClients();
        const bytes = await verifyContract.evaluateTransaction('GetDocumentHistory', documentId);
        const history = JSON.parse(decoder.decode(bytes));
        res.json(history);
    } catch (err) {
        console.error('GetDocumentHistory error:', err);
        res.status(500).json({ error: err instanceof Error ? err.message : String(err) });
    }
});

// Update shipment status (Org1)
router.post('/ledger/shipments/:id/status', async (req: Request, res: Response) => {
    try {
        const shipmentId = getParam(req.params.id);
        const { status: shipmentStatus } = req.body ?? {};
        if (!shipmentId || !shipmentStatus) {
            res.status(400).json({ error: 'shipmentId and status are required' });
            return;
        }

        const { writeContract } = await getDualOrgClients();
        const committed = await writeContract.submitAsync('UpdateShipmentStatus', {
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
        console.error('UpdateShipmentStatus error:', err);
        res.status(500).json({ error: err instanceof Error ? err.message : String(err) });
    }
});

// Shipment history (Org2)
router.get('/ledger/shipments/:id/history', async (req: Request, res: Response) => {
    try {
        const shipmentId = getParam(req.params.id);
        const { verifyContract } = await getDualOrgClients();
        const bytes = await verifyContract.evaluateTransaction('GetShipmentHistory', shipmentId);
        const history = JSON.parse(decoder.decode(bytes));
        res.json(history);
    } catch (err) {
        console.error('GetShipmentHistory error:', err);
        res.status(500).json({ error: err instanceof Error ? err.message : String(err) });
    }
});

export default router;
