<div align="center">

# FABRIVA

**Fabric & Apparel Blockchain Records Integrity Verification Authority**

*Every Document. Every Authority. Every Shipment. Verified.*

![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square&logo=dotnet)
![React](https://img.shields.io/badge/React-19-61DAFB?style=flat-square&logo=react&logoColor=black)
![TypeScript](https://img.shields.io/badge/TypeScript-5+-3178C6?style=flat-square&logo=typescript&logoColor=white)
![SQL Server](https://img.shields.io/badge/SQL_Server-EF_Core-CC2927?style=flat-square)
![Hyperledger Fabric](https://img.shields.io/badge/Hyperledger_Fabric-v2.5_LTS-2F3134?style=flat-square)

</div>

---

## Overview

**FABRIVA** is a full-stack export compliance and shipment verification platform built for fabric and apparel exporters, issuing banks, port authorities, and international buyers.

Every shipment automatically initializes a mandatory **5-document compliance checklist**. A shipment stays dispatch-locked until all five PDFs are uploaded, hashed with SHA-256, attested by the designated authority, and anchored on a permissioned Hyperledger Fabric ledger—giving buyers instant tamper detection (`Verified`, `NotAttested`, or `Tampered`) before confirming delivery.

---

## Key Capabilities

* **Two-Stage Loading & B/L Release Gate:** Enforces **Approve Loading** (`4` pre-loading documents attested) before vessel loading, and blocks final **Dispatch** until the post-loading `Bill of Lading` is attested (`400 Bad Request` with missing documents otherwise).
* **Dual-Authority Attestation & Assigned Banks:** Designated advising **Bank** attests the assigned `Letter of Credit (LC)` (blocking unassigned banks with `403` and tracking manual SWIFT advisory boundaries); **Port Authority (`Admin`)** attests `Commercial Invoice`, `Packing List`, `Bill of Lading`, and `Certificate of Origin`.
* **PDF Content Cross-Check & Tamper Detection:** Computes SHA-256 fingerprints on `%PDF-` uploads (up to 10 MB), cross-checks order numbers, amounts, vessel, and B/L numbers inside PDF text (flagging image/scanned PDFs for manual review), and verifies authenticity on demand (`Verified` / `NotAttested` / `Tampered`).
* **Role-Attributed Fabric Ledger (`v2.0`):** Chaincode verifies both peer MSP and custom X.509 `fabriva.role` certificate attributes (`Org1MSP`: `exporter`/`admin`; `Org2MSP`: `bank`/`buyer`) with SQL `LedgerOutbox` auto-retry when the gateway is offline.
* **Pluggable Storage & Container Deployment:** Supports `Local` disk or `S3`-compatible object storage (`RustFS` / S3 via `Storage:Provider`), session-based role isolation, and `/api/health` monitoring.

---

## System Architecture

```text
┌───────────────────────────┐      /api (Vite Proxy + Session Cookie)      ┌────────────────────────────────────┐
│      FABRIVA Web UI       │ ───────────────────────────────────────────▶ │   ASP.NET Core 10 Web API (:5000)  │
│  React • TypeScript • TW  │                                              │   Presentation ──▶ BLL ──▶ DAL     │
└───────────────────────────┘                                              └─────────────┬──────────────────────┘
                                                                                         │
                                                     ┌───────────────────────────────────┴────────────────────────┐
                                                     ▼                                                            ▼
                                     ┌───────────────────────────────┐                          ┌──────────────────────────────────┐
                                     │   SQL Server & PDF Storage    │                          │  Node.js Fabric Gateway (:5101)  │
                                     │ 10 Entities • Local / S3 PDF  │                          │  Fabric v2.5 + Role X.509 Certs  │
                                     └───────────────────────────────┘                          └──────────────────────────────────┘
```

### Repository Structure

| Path | Description |
| :--- | :--- |
| `ExportDocTrackerPlatform/` | Strict 3-Tier `.NET 10` Web API solution (`API`, `BLL`, `DAL`), `37` endpoints, `10` entities, `4` EF Core migrations |
| `frontend/` | React + TypeScript + Vite + Tailwind CSS v4 web application (`http://localhost:5173`) |
| `fabric-network/` | Hyperledger Fabric `test-network` (`exportchannel`) & TypeScript chaincode `v2.0` (`chaincode/export-docs`) + role cert script |
| `fabric-gateway/` | Node.js Express Gateway (`http://127.0.0.1:5101`) using role-attributed `Org1MSP` (`exporter`/`admin`) & `Org2MSP` (`bank`/`buyer`) identities |
| `postman/` | Runnable Postman collection (`47` items across `8` folders / `60` Newman HTTP calls) & sample test PDFs |
| `docker-compose.deploy.yml` | Self-hosted container stack (`frontend` Nginx + `api` + `s3` RustFS object storage, zero paid services) |
| `docs/` | Project report & API documentation ([Notion](https://app.notion.com/p/FABRIVA-Project-Report-API-Documentation-1ce27674c90d83238132818d93e950f8?source=copy_link) • [PDF](docs/FABRIVA__Project_Report__API_Documentation.pdf)) |

---

## Getting Started

### Prerequisites

* [.NET 10 SDK](https://dotnet.microsoft.com/)
* SQL Server (`SQLEXPRESS` or `LocalDB`) + `dotnet-ef` CLI
* Node.js 20+
* Docker Desktop *(optional — required only for live Hyperledger Fabric transactions; API gracefully falls back offline)*

### 1. Start Blockchain Network & Gateway *(Optional on Windows)*

Double-click [`start-fabric-gateway.bat`](start-fabric-gateway.bat) from the repository root, or start manually:

```bash
# Terminal 1 (Git Bash) — Hyperledger Fabric network & chaincode
cd fabric-network/test-network
./network.sh up createChannel -c exportchannel
./network.sh deployCC -c exportchannel -ccn export-docs -ccp ../chaincode/export-docs -ccl typescript
```

```powershell
# Terminal 2 — Node.js Fabric Gateway (http://127.0.0.1:5101)
cd fabric-gateway
npm install
npm run build
node dist/index.js
```

### 2. Start Backend Web API (`http://localhost:5000`)

```powershell
cd ExportDocTrackerPlatform
dotnet ef database update --project ExportDocTrackerPlatform.DAL --startup-project ExportDocTrackerPlatform
dotnet run --project ExportDocTrackerPlatform --launch-profile http
```

### 3. Start Frontend UI (`http://localhost:5173`)

```powershell
cd frontend
npm install
npm run dev
```

*(On Windows PowerShell where script execution policies restrict `npm`, use `npm.cmd`.)*

### 4. Containerized Self-Hosted Deployment *(Optional — Zero Paid Services)*

A ready-to-run Docker stack (`frontend` Nginx SPA + `.NET 10 API` + S3-compatible `RustFS` object storage) is provided without any paid cloud dependencies:

```powershell
Copy-Item .env.deploy.example .env.deploy
# Edit .env.deploy with your SQL Server connection string & S3 credentials
docker compose -f docker-compose.deploy.yml --env-file .env.deploy up --build -d
```

* Web UI & reverse-proxied API: `http://localhost:8080`
* API Health Probe: `http://localhost:5000/api/health` (or `/health`)
* To use local disk instead of S3 locally, leave `Storage:Provider` as `"Local"` in `appsettings.json`.

---

## Documentation & API Testing

* **Project Report & API Documentation:** [Open in Notion](https://app.notion.com/p/FABRIVA-Project-Report-API-Documentation-1ce27674c90d83238132818d93e950f8?source=copy_link) • [Download PDF](docs/FABRIVA__Project_Report__API_Documentation.pdf)
* **Postman Collection:** Import [`postman/Export_Tracker_API.postman_collection.json`](postman/Export_Tracker_API.postman_collection.json) into Postman Desktop or run via Newman:

```powershell
npx newman run postman/Export_Tracker_API.postman_collection.json
```

### Seeded Accounts

| Role | Name | Email | Password | Scope |
| :--- | :--- | :--- | :--- | :--- |
| `Admin` | Tariq Mahmud | `tariq.admin@gmail.com` | `Admin@123` | Team management & trade document attestation |
| `Exporter` | Arif Rahman | `arif.exporter@gmail.com` | `Exporter@123` | Buyers, orders, shipments, PDF uploads & dispatch |
| `Bank` | Nusrat Jahan | `nusrat.bank@gmail.com` | `Bank@123` | Letter of Credit (LC) attestation & verification |
| `Buyer` | Erik Lindqvist | `erik.buyer@gmail.com` | `Buyer@123` | Document SHA-256 verification & delivery confirmation |

> **Security Note:** These seeded credentials are strictly for local development and academic/demo evaluation. **Change all seeded account passwords (and rotate database connection strings in `appsettings.Development.json` / environment variables) before deploying to production.**

---

## Contributors

| Name | GitHub | Area |
| :--- | :--- | :--- |
| **Md. Murad Hasan** | [@mhtamim136](https://github.com/mhtamim136) | Team Lead, 3-Tier Architecture, Auth/Security & Core UI Shell |
| **Najiat Islam Rishad** | [@munshi-rishad](https://github.com/munshi-rishad) | Buyers, Export Orders, Buyer Isolation & Postman QA Suite |
| **Mubassir Islam Jimel** | [@MI-Jimel](https://github.com/MI-Jimel) | Hyperledger Fabric Chaincode, Gateway, Shipments & Dispatch Gate |
| **Hasibul Hasan Rifat** | [@HasibulHasanRifat-644](https://github.com/HasibulHasanRifat-644) | Document Vault, Attestation, SHA-256 Verify & Documentation |
