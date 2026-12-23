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

Every shipment automatically initializes a mandatory **5-document compliance checklist**. The assigned advising **Bank** anchors structured **LC** terms + PDF (RFC 8785 canonical JSON hash + SHA-256), verifies **Commercial Invoice** & **Packing List** against LC terms, and **Port Authority (`Admin`)** clears pre-loading (`3/3`) and final post-loading dispatch (`Bill of Lading` + `Certificate of Origin`). All transitions and role identities are enforced directly inside Hyperledger Fabric chaincode `v3.0`, giving buyers honest tamper verification (`VerifiedOnLedger`, `LedgerUnavailable_CacheOnly`, `IntegrityMismatch`, `NotAttested`, or `Superseded`).

---

## Key Capabilities

* **Two-Stage Loading & UCP 600 Release Gate:** **Approve Loading** is restricted to **Port Authority (`Admin`)** across API, gateway, and chaincode `v4.0`, requiring `3` pre-loading documents (`LC`, `Commercial Invoice`, `Packing List`); final **Dispatch** (`Exporter` only) requires `Bill of Lading` + `Certificate of Origin`.
* **Bank-Anchored Structured LC & Role Split:** Assigned advising **Bank** anchors structured LC terms (`data_hash` via RFC 8785 canonical JSON) + PDF (`POST /api/shipments/{id}/lc`), signs `LC` supersede transactions, and verifies `Commercial Invoice` / `Packing List`; **Port Authority (`Admin`)** verifies `Bill of Lading` & `Certificate of Origin` (Carrier/Chamber direct issuance planned for Phase 2).
* **Pre-Check vs Attestation, LC Cap & Waiver Flow:** Invoice pre-checks enforce exact labeled `Total` extraction, strict numeric boundaries (preventing `50,000` matching `50,000,000.00`), non-partial LC rules, and cumulative partial shipment caps against the LC/order amount. `shipment_amount` locks once `Commercial Invoice` is attested (`409`). Mismatches log `precheck_status = Failed` + `discrepancy_summary` (`201`) for `/api/documents/review-queue` and **Buyer waiver** (`POST /api/documents/{id}/waive`); `SystemDataMatched` never opens a gate automatically.
* **Honest Verification & Recoverable Ordered Outbox:** `Verify` distinguishes `VerifiedOnLedger`, `LedgerUnavailable_CacheOnly`, `IntegrityMismatch`, `NotAttested`, and `Superseded`. SQL mutations + ordered `LedgerOutbox` events (`sequence_number` + `aggregate_id`) commit in one transaction, with `GET /api/admin/outbox/failed`, `POST /api/admin/outbox/{id}/retry`, and `failedOutboxCount` alerting in `/api/health`.
* **Hardened Security & Custodial Gateway Transparency:** Admin-only bank & buyer-user linking, strict `Exporter`/`Bank`/`Buyer` ownership isolation, state-locking after attestation (`409`), `RowVersion` optimistic concurrency (`400`/`409`), account lockout (`423` after 5 failed attempts for 15 min), optional TOTP 2FA (`IDataProtectionProvider`-encrypted), `ForwardedHeaders` real-IP login rate limiting (`429`), optional `Https:Enabled` redirect/HSTS/secure-cookie mode, paginated list endpoints, and `X-Gateway-Key` timing-safe auth on `fabric-gateway`. Note: the single-host Node.js gateway holds all 4 demo keys as a **custodial gateway**—production multi-org deployments should run separate peer/gateway/HSM instances per organization.
* **Cross-Document Reconciliation & Open-Source OCR Fallback:** `CommercialInvoice`, `PackingList`, and `BillOfLading` automatically extract and cross-check quantity (`pcs`), cartons, net weight, and gross weight (only comparing fields present on both documents so B/L without net weight does not false-flag). Mismatches log `precheck_status = Failed` without blocking upload (`201`). Scanned image PDFs fall back to NuGet `PDFtoImage` + `Tesseract` (`tessdata_fast` `eng.traineddata`), flagging `NeedsReview` if unreadable.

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
| `ExportDocTrackerPlatform/` | Strict 3-Tier `.NET 10` Web API solution (`API`, `BLL`, `DAL`, `Tests`), `46` API endpoints (`+ /health` alias), `10` entities, `8` EF Core migrations, `18` xUnit unit tests (incl. OCR integration) |
| `frontend/` | React + TypeScript + Vite + Tailwind CSS v4 web application (`http://localhost:5173`) |
| `fabric-network/` | Hyperledger Fabric `test-network` (`exportchannel`), TypeScript chaincode `v4.0` (`chaincode/export-docs`), and `scripts/issue-role-certs.ps1` |
| `fabric-gateway/` | Authenticated custodial Node.js Express Gateway (`X-Gateway-Key`) using role-attributed `Org1MSP` (`exporter`/`admin`) & `Org2MSP` (`bank`/`buyer`) certs |
| `postman/` | Runnable Postman collection (`9` folders, `70` items / `87` Newman requests / `78` assertions) with negative security & compliance tests |
| `scripts/` | Automated database backup (`backup-db.ps1`) and `/api/health` monitoring + optional webhook alert scripts (`health-monitor.ps1` / `.sh`) |
| `.github/workflows/ci.yml` | GitHub Actions CI (`dotnet build` + `dotnet test`, `frontend` build, ephemeral SQL Server + Newman offline contract suite) |
| `docker-compose.deploy.yml` | Self-hosted container stack (`frontend` Nginx + `api` + `s3` RustFS + optional `fabric` profile `fabric-gateway`) |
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
# Terminal 1 (Git Bash) — Hyperledger Fabric network & chaincode v4.0
cd fabric-network/test-network
./network.sh up createChannel -c exportchannel
./network.sh deployCC -c exportchannel -ccn export-docs -ccp ../chaincode/export-docs -ccl typescript -ccv 4.0 -ccs 1
```

```powershell
# Issue role-attributed X.509 certificates (Exporter, PortAdmin, Bank, Buyer)
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\fabric-network\scripts\issue-role-certs.ps1

# Terminal 2 — Node.js Fabric Gateway (http://127.0.0.1:5101)
cd fabric-gateway
npm install
npm run build
$env:GATEWAY_API_KEY="your-local-shared-secret"
node dist/index.js
```

> Configure matching `Ledger:ApiKey` in `appsettings.Development.json` (gitignored) when running the API with gateway auth enabled. Note that `start-fabric-gateway.bat` runs `issue-role-certs.ps1` automatically on Windows if certs are missing.

### Phase 2 Roadmap & Deferred Production Backlog

* Direct **Carrier** API / MSP node issuance of electronic Bills of Lading (eBL) and **Chamber of Commerce** direct issuance of Certificates of Origin.
* Live **SWIFT / ISO 20022** bank messaging integration (replacing the current `ManualSwiftAdvisoryService` boundary).
* **Dedicated Multi-Org Peers & Fabric CA:** Separate peer, gateway, and HSM deployments per organization (replacing the current single-host custodial gateway).
* **Distributed Sessions (Redis):** Replace in-memory session storage with Redis so API restarts/scaling do not log out active users.
* **Secret Manager & PDF Antivirus Scanning:** Integrate Vault/KMS for production secrets and ClamAV/equivalent malware scanning on uploaded PDFs.
* **Unusual-Price / Anomaly Detection:** Deferred until sufficient real historical trade pricing data exists.

### Unit Tests

```powershell
cd ExportDocTrackerPlatform
dotnet test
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
