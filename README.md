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

* **Pre-Dispatch Compliance Gate:** Blocks shipment dispatch (`400 Bad Request` with exact missing documents) until all 5 required documents are `Attested`.
* **Dual-Authority Attestation:** Issuing **Bank** attests the `Letter of Credit (LC)`; **Port Authority (`Admin`)** attests `Commercial Invoice`, `Packing List`, `Bill of Lading`, and `Certificate of Origin`.
* **Tamper-Evident Verification:** Computes SHA-256 fingerprints on `%PDF-` uploads (up to 10 MB), preserves superseded revisions (`is_replaced = true`), and checks authenticity on demand (`Verified` / `NotAttested` / `Tampered`).
* **Role-Scoped Isolation:** Session-authenticated `Exporter`, `Bank`, `Admin`, and `Buyer` workspaces where buyers strictly see only their own linked orders and consignments.
* **Resilient Ledger Bridge:** Records checkpoints on Hyperledger Fabric (`exportchannel` / `export-docs`) with automatic SQL fallback (`Pending` / `retry-ledger`) if the blockchain node is offline.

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
                                     │   SQL Server (EF Code-First)  │                          │  Node.js Fabric Gateway (:5101)  │
                                     │   8 Entities • AutoMapper     │                          │  Hyperledger Fabric v2.5 LTS     │
                                     └───────────────────────────────┘                          └──────────────────────────────────┘
```

### Repository Structure

| Path | Description |
| :--- | :--- |
| `ExportDocTrackerPlatform/` | Strict 3-Tier `.NET 10` Web API solution (`API`, `BLL`, `DAL`), `31` endpoints, `8` models, `InitialCreate` migration |
| `frontend/` | React + TypeScript + Vite + Tailwind CSS v4 web application (`http://localhost:5173`) |
| `fabric-network/` | Hyperledger Fabric `test-network` (`exportchannel`) & TypeScript chaincode (`chaincode/export-docs`) |
| `fabric-gateway/` | Node.js Express Gateway (`http://127.0.0.1:5101`) using `Org1MSP` (write) & `Org2MSP` (verify/read) |
| `postman/` | Runnable Postman collection (`43` items / `55` Newman HTTP calls) & sample test PDFs |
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
