import * as grpc from '@grpc/grpc-js';
import { connect, Contract, Gateway, Identity, Signer, signers } from '@hyperledger/fabric-gateway';
import * as crypto from 'node:crypto';
import * as fs from 'node:fs/promises';
import * as path from 'node:path';

export interface RoleGatewayClients {
    exporterContract: Contract; // Org1MSP (fabriva.role=exporter)
    adminContract: Contract;    // Org1MSP (fabriva.role=admin)
    bankContract: Contract;     // Org2MSP (fabriva.role=bank)
    buyerContract: Contract;    // Org2MSP (fabriva.role=buyer)
    verifyContract: Contract;   // Org2MSP read/verify
    close: () => void;
}

const channelName = process.env.CHANNEL_NAME || 'exportchannel';
const chaincodeName = process.env.CHAINCODE_NAME || 'export-docs';
const org1PeerEndpoint = process.env.ORG1_PEER_ENDPOINT || '127.0.0.1:7051';
const org2PeerEndpoint = process.env.ORG2_PEER_ENDPOINT || '127.0.0.1:9051';
const testNetworkDir = path.resolve(process.cwd(), process.env.FABRIC_TEST_NETWORK_DIR || '../fabric-network/test-network');

async function getFirstFileInDir(dirPath: string): Promise<string> {
    const files = await fs.readdir(dirPath);
    if (files.length === 0) {
        throw new Error(`No credential file found in ${dirPath}`);
    }
    return path.join(dirPath, files[0]);
}

async function createRoleGateway(options: {
    mspId: string;
    orgDomain: string;
    userLabel: string;
    peerHostAlias: string;
    peerEndpoint: string;
}): Promise<{ gateway: Gateway; client: grpc.Client; contract: Contract }> {
    const orgDir = path.join(testNetworkDir, 'organizations', 'peerOrganizations', options.orgDomain);
    const tlsCertPath = path.join(orgDir, 'peers', options.peerHostAlias, 'tls', 'ca.crt');
    const certDir = path.join(orgDir, 'users', options.userLabel, 'msp', 'signcerts');
    const keyDir = path.join(orgDir, 'users', options.userLabel, 'msp', 'keystore');

    const [tlsRootCert, certPath, keyPath] = await Promise.all([
        fs.readFile(tlsCertPath),
        getFirstFileInDir(certDir),
        getFirstFileInDir(keyDir),
    ]);

    const [certBytes, keyPem] = await Promise.all([
        fs.readFile(certPath),
        fs.readFile(keyPath, 'utf8'),
    ]);

    const tlsCredentials = grpc.credentials.createSsl(tlsRootCert);
    const client = new grpc.Client(options.peerEndpoint, tlsCredentials, {
        'grpc.ssl_target_name_override': options.peerHostAlias,
    });

    const identity: Identity = {
        mspId: options.mspId,
        credentials: certBytes,
    };

    const privateKey = crypto.createPrivateKey(keyPem);
    const signer: Signer = signers.newPrivateKeySigner(privateKey);

    const gateway = connect({
        client,
        identity,
        signer,
        evaluateOptions: () => ({ deadline: Date.now() + 5000 }),
        endorseOptions: () => ({ deadline: Date.now() + 15000 }),
        submitOptions: () => ({ deadline: Date.now() + 5000 }),
        commitStatusOptions: () => ({ deadline: Date.now() + 60000 }),
    });

    const network = gateway.getNetwork(channelName);
    const contract = network.getContract(chaincodeName);

    return { gateway, client, contract };
}

let cachedClients: RoleGatewayClients | null = null;

export function resetDualOrgClients(): void {
    if (cachedClients) {
        try {
            cachedClients.close();
        } catch {
            // ignore close errors during reset
        }
        cachedClients = null;
    }
}

export async function getDualOrgClients(): Promise<RoleGatewayClients> {
    if (cachedClients) {
        return cachedClients;
    }

    const [exporter, admin, bank, buyer] = await Promise.all([
        createRoleGateway({
            mspId: 'Org1MSP',
            orgDomain: 'org1.example.com',
            userLabel: 'Exporter@org1.example.com',
            peerHostAlias: 'peer0.org1.example.com',
            peerEndpoint: org1PeerEndpoint,
        }),
        createRoleGateway({
            mspId: 'Org1MSP',
            orgDomain: 'org1.example.com',
            userLabel: 'PortAdmin@org1.example.com',
            peerHostAlias: 'peer0.org1.example.com',
            peerEndpoint: org1PeerEndpoint,
        }),
        createRoleGateway({
            mspId: 'Org2MSP',
            orgDomain: 'org2.example.com',
            userLabel: 'Bank@org2.example.com',
            peerHostAlias: 'peer0.org2.example.com',
            peerEndpoint: org2PeerEndpoint,
        }),
        createRoleGateway({
            mspId: 'Org2MSP',
            orgDomain: 'org2.example.com',
            userLabel: 'Buyer@org2.example.com',
            peerHostAlias: 'peer0.org2.example.com',
            peerEndpoint: org2PeerEndpoint,
        }),
    ]);

    cachedClients = {
        exporterContract: exporter.contract,
        adminContract: admin.contract,
        bankContract: bank.contract,
        buyerContract: buyer.contract,
        verifyContract: buyer.contract,
        close: () => {
            exporter.gateway.close();
            exporter.client.close();
            admin.gateway.close();
            admin.client.close();
            bank.gateway.close();
            bank.client.close();
            buyer.gateway.close();
            buyer.client.close();
        },
    };

    return cachedClients;
}
