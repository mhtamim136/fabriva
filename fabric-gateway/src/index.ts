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

app.use(express.json());
app.use(routes);

app.listen(port, '127.0.0.1', () => {
    console.log(`Fabric Node Gateway listening on http://127.0.0.1:${port}`);
});
