import express from 'express';
import * as fs from 'node:fs';
import * as path from 'node:path';
import routes from './routes';

// Load .env
const envFile = path.resolve(process.cwd(), '.env');
if (fs.existsSync(envFile)) {
    for (const line of fs.readFileSync(envFile, 'utf8').split(/\r?\n/)) {
        const trimmed = line.trim();
        if (!trimmed || trimmed.startsWith('#')) continue;
        const eq = trimmed.indexOf('=');
        if (eq > 0) {
            const key = trimmed.slice(0, eq).trim();
            const val = trimmed.slice(eq + 1).trim();
            if (!process.env[key]) {
                process.env[key] = val;
            }
        }
    }
}

const app = express();
const port = Number(process.env.PORT || 3001);
const host = process.env.GATEWAY_HOST || '127.0.0.1';

if (process.env.NODE_ENV === 'production' && !process.env.GATEWAY_API_KEY) {
    console.error('FATAL: GATEWAY_API_KEY must be set in production.');
    process.exit(1);
}

app.use(express.json());
app.use(routes);

app.listen(port, host, () => {
    console.log(`Fabric Node Gateway listening on http://${host}:${port}`);
});
