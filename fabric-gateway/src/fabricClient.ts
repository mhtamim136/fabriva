import * as grpc from '@grpc/grpc-js';
import { connect, Contract, Gateway, Identity, Signer, signers } from '@hyperledger/fabric-gateway';
import * as crypto from 'node:crypto';
import * as fs from 'node:fs/promises';
import * as path from 'node:path';

export interface DualOrgClients {
    writeContract: Contract;   // Org1MSP (writes)
    verifyContract: Contract;  // Org2MSP (reads)
    close: () => void;
}

const channelName = process.env.CHANNEL_NAME || 'exportchannel';
const chaincodeName = process.env.CHAINCODE_NAME || 'export-docs';
const testNetworkDir = path.resolve(process.cwd(), process.env.FABRIC_TEST_NETWORK_DIR || '../fabric-network/test-network');

async function getFirstFileInDir(dirPath: string): Promise<string> {
    const files = await fs.readdir(dirPath);
    if (files.length === 0) {
        throw new Error(`No credential file found in ${dirPath}`);
    }
    return path.join(dirPath, files[0]);
}

async function createOrgGateway(options: {
    mspId: string;
    orgDomain: string;
    peerHostAlias: string;
    peerEndpoint: string;
}): Promise<{ gateway: Gateway; client: grpc.Client; contract: Contract }> {
    const orgDir = path.join(testNetworkDir, 'organizations', 'peerOrganizations', options.orgDomain);
    const tlsCertPath = path.join(orgDir, 'peers', options.peerHostAlias, 'tls', 'ca.crt');
    const certDir = path.join(orgDir, 'users', `User1@${options.orgDomain}`, 'msp', 'signcerts');
    const keyDir = path.join(orgDir, 'users', `User1@${options.orgDomain}`, 'msp', 'keystore');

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

let cachedClients: DualOrgClients | null = null;

export async function getDualOrgClients(): Promise<DualOrgClients> {
    if (cachedClients) {
        return cachedClients;
    }

    const [org1, org2] = await Promise.all([
        createOrgGateway({
            mspId: 'Org1MSP',
            orgDomain: 'org1.example.com',
            peerHostAlias: 'peer0.org1.example.com',
            peerEndpoint: 'localhost:7051',
        }),
        createOrgGateway({
            mspId: 'Org2MSP',
            orgDomain: 'org2.example.com',
            peerHostAlias: 'peer0.org2.example.com',
            peerEndpoint: 'localhost:9051',
        }),
    ]);

    cachedClients = {
        writeContract: org1.contract,
        verifyContract: org2.contract,
        close: () => {
            org1.gateway.close();
            org1.client.close();
            org2.gateway.close();
            org2.client.close();
            cachedClients = null;
        },
    };

    return cachedClients;
}
