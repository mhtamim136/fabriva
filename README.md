# FABRIVA — Fabric & Apparel Blockchain Records Integrity Verification Authority

3-Tier **ASP.NET Core Web API (.NET 10)** + **SQL Server (EF Core Code-First)** + **Hyperledger Fabric v2.5 LTS** (via **Node.js Express Gateway**) for Bangladesh garment export compliance, dispatch gating, issuer attestation, and SHA-256 document verification.

---

## Project Layout

- `ExportDocTrackerPlatform/` — Strict 3-Tier `.NET 10` Web API solution (`http://localhost:5000`, 30 endpoints, 8 models, 1 initial migration):
  - `ExportDocTrackerPlatform` (Presentation / API Controllers & HTTP adapters)
  - `ExportDocTrackerPlatform.BLL` (Business Logic Layer: DTOs, AutoMapper, Services, `AddBusinessLogic`)
  - `ExportDocTrackerPlatform.DAL` (Data Access Layer: Models, `AppDbContext`, Migrations, Repositories, Ledger client, `AddDataAccess`)
- `fabric-network/` — Hyperledger Fabric `test-network` (channel `exportchannel`) + TypeScript chaincode `chaincode/export-docs`
- `fabric-gateway/` — Node.js Express Gateway (`http://127.0.0.1:5101`, dual identities: `Org1MSP` write / `Org2MSP` verify & read)
- `postman/Export_Tracker_API.postman_collection.json` — Complete Postman collection (42 collection items / 53 Newman HTTP executions covering all 30 endpoints including `GET /api/auth/me` and `PUT /api/users/{id}/password`)
- `frontend/` — **FABRIVA** React + TypeScript + Vite + Tailwind CSS web UI (`http://localhost:5173`, proxying `/api` to `:5000`)
- `docs/Notion_API_Documentation.md` — Notion-ready API documentation + Fabric vs Cardano comparison

---

## Quick Start (Demo Day)

### 1. Start Hyperledger Fabric Network (Git Bash)
*(Note: On this Windows machine, ports `9443–9445` and `3001` fell inside Windows NAT excluded port ranges, so operations ports were mapped to `19443–19445` and the Node Gateway runs on `5101`.)*

```bash
export PATH="/c/Users/mhtamim136/AppData/Local/Programs/DockerDesktop/resources/bin:$PATH"
cd /f/DotNetFinalProject/fabric-network/test-network
./network.sh up createChannel -c exportchannel
./network.sh deployCC -c exportchannel -ccn export-docs -ccp ../chaincode/export-docs -ccl typescript
```

### 2. Start Node.js Fabric Gateway (Port `5101`)
```powershell
cd f:\DotNetFinalProject\fabric-gateway
npm.cmd run build
node dist/index.js
```
Health check: `http://127.0.0.1:5101/health`

### 3. Start .NET 10 Web API (Port `5000`)
*(You can also double-click `start-fabric-gateway.bat` to start Docker Fabric + Node Gateway in one window, then run the API from Visual Studio.)*

```powershell
cd f:\DotNetFinalProject\ExportDocTrackerPlatform
dotnet ef database update --project ExportDocTrackerPlatform.DAL --startup-project ExportDocTrackerPlatform
dotnet run --project ExportDocTrackerPlatform
```
*(If Docker/Gateway is stopped, set `"Ledger:Enabled": false` or leave `"Enabled": true` — the API automatically falls back to `Pending` without failing.)*

### 4. Start Frontend UI (Port `5173`)
```powershell
cd f:\DotNetFinalProject\frontend
npm.cmd install
npm.cmd run dev
# Open http://localhost:5173
```

### 5. Postman & Seeded Accounts
Import `postman/Export_Tracker_API.postman_collection.json` into Postman Desktop.

| Role | Name | Email | Password |
| :--- | :--- | :--- | :--- |
| `Admin` | Tariq Mahmud | `tariq.admin@gmail.com` | `Admin@123` |
| `Exporter` | Arif Rahman | `arif.exporter@gmail.com` | `Exporter@123` |
| `Buyer` (`Nordic Apparel AB`) | Erik Lindqvist | `erik.buyer@gmail.com` | `Buyer@123` |
| `Bank` | Nusrat Jahan | `nusrat.bank@gmail.com` | `Bank@123` |
