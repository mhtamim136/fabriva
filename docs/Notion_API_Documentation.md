# FABRIVA — Project Report & API Documentation

*Fabric & Apparel Blockchain Records Integrity Verification Authority*

Course: **Advanced Programming With .NET [B], AIUB**

**Live Deployment:** Frontend: https://getfabriva.vercel.app | API: http://fabriva-api.runasp.net

| Member | Role & Ownership |
| :--- | :--- |
| Md. Murad Hasan | Team Lead & Lead Full-Stack Engineer — System Architecture, Auth/Security, Database, Blockchain & Chaincode, CI/CD, Testing & Deployment |
| Najiat Islam Rishad | Buyers, export orders, buyer isolation, Postman QA suite |
| Mubassir Islam Jimel | Hyperledger Fabric chaincode, gateway, shipments, dispatch gate |
| Hasibul Hasan Rifat | Document vault, attestation, verification, documentation |

---

## Part 1 — Project Report

### 1. Abstract

FABRIVA is an export documentation and shipment verification platform for garment exporters, trade banks, port authorities, and international buyers. Every shipment tracks a mandatory 5-document checklist across a two-stage release gate (`LoadingApproved` → `Dispatched` → `Delivered`). The assigned advising bank anchors structured Letter of Credit (LC) terms and PDF hashes on Hyperledger Fabric (`export-docs` `v6.0`), validates invoices and packing lists, and port authority (`Admin`) clears pre-loading (`3/3`) and final post-loading transport documents. Buyers can independently verify any PDF copy and receive an honest ledger-backed verdict (`VerifiedOnLedger`, `LedgerUnavailable_CacheOnly`, `IntegrityMismatch`, `NotAttested`, or `Superseded`).

### 2. Problem Background

Garment exports rely on documents exchanged between multiple organizations: Letter of Credit (LC), Commercial Invoice, Packing List, Bill of Lading (B/L), and Certificate of Origin (COO). When handled via paper, email attachments, and disconnected PDF scans:

- No single shared record exists across exporter, bank, port authority, and buyer.
- Documents or contract values can be modified after approval without invalidating prior sign-off.
- Exporter self-uploading an LC weakens trust because the bank is the actual issuing/advising authority.
- Shipments can advance before required pre-loading or post-loading documents are approved.
- Automated checks can silently miss mismatches or report a document as "verified" even when the blockchain is offline.

### 3. Objectives

- Anchor bank-issued LC terms and PDF fingerprints as the trust root on Hyperledger Fabric.
- Separate automated pre-checks (`PrecheckStatus`) from human authority attestation (`AttestStatus`).
- Enforce role, ownership, field-locking, and state-machine gates in both the ASP.NET Core API and Fabric chaincode `v6.0`.
- Preserve honest verification states when documents are replaced, rejected, tampered, or when the ledger is unreachable.
- Keep data integrity resilient offline through a single-transaction ordered SQL outbox (`LedgerOutbox`).

### 4. Proposed Solution & Problems Solved

| Problem | How FABRIVA Solves It |
| :--- | :--- |
| Exporter could upload/self-present LC | Exporter LC upload returns `403`; assigned bank anchors LC terms + PDF via `POST /api/shipments/{id}/lc` |
| Unverified edits after approval | Order financials lock after attestation/`LoadingApproved` (`409`); vessel/ports lock on `LoadingApproved` (`409`); `bl_number` locks after B/L attestation |
| Flat/unrealistic authority roles | Bank owns `LC`, `CommercialInvoice`, `PackingList`; Admin (Port Authority) owns `BillOfLading` and `CertificateOfOrigin` |
| Single rigid dispatch gate | Two-stage gate: pre-loading = `LC` + `CommercialInvoice` + `PackingList` (3); dispatch = all 5 (`+ BillOfLading`, `CertificateOfOrigin`) |
| Mismatches blocked upload blindly | PDF mismatch logs `precheck_status = Failed` + `discrepancy_summary` (`201`) for review queue; unwaived attest returns `409` until Buyer waives or rejects |
| Replaced/offline docs falsely looked Verified | Verify returns `VerifiedOnLedger`, `LedgerUnavailable_CacheOnly`, `IntegrityMismatch`, `NotAttested`, or `Superseded` |
| Chaincode accepted any status string | Chaincode `v6.0` enforces role certs, state transitions, and document attestation checks on-chain |
| Cross-tenant access & link hijacking | Admin-only bank & buyer-user linking; strict `Exporter`, `Bank`, and `Buyer` ownership checks; `X-Gateway-Key` auth; login rate limit (`429`) |

### 5. Users, Roles & UCP 600 Alignment

| Role | Allowed Scope |
| :--- | :--- |
| **Bank (Assigned Advising)** | Anchors structured `LC` terms + PDF; reviews and attests/rejects `CommercialInvoice` and `PackingList`; views only assigned orders/shipments |
| **Admin (Port Authority)** | Manages users, banks, and buyer-user links; verifies `BillOfLading` and `CertificateOfOrigin`; triggers pre-loading clearance |
| **Exporter** | Creates buyers (without user linking), orders, and shipments; uploads `CommercialInvoice`, `PackingList`, `BillOfLading`, `CertificateOfOrigin`; triggers `dispatch` on own shipments (cannot approve loading) |
| **Buyer** | Views only linked orders/shipments; verifies PDF copies; waives pre-check discrepancies (`POST /api/documents/{id}/waive`); confirms `deliver` |

*Phase 2 Roadmap:* Direct Carrier issuance of electronic Bills of Lading (eBL), Chamber of Commerce direct issuance of Certificates of Origin, dedicated Fabric CA / per-org nodes, and live SWIFT/ISO 20022 integration.

### 6. System Architecture

Strict 3-Tier `.NET 10` backend (`API → BLL → DAL`) paired with a React + TypeScript frontend, SQL Server (EF Core Code-First), pluggable `Local`/`S3` (`RustFS`) PDF storage, and an authenticated Node.js custodial gateway to Hyperledger Fabric v2.5 LTS:

```text
React/Vite UI (:5173 / Nginx :8080)
        |  /api (HttpOnly session cookie, SameSite=Lax)
ASP.NET Core 10 API (:5000)  [Controllers -> BLL -> DAL]
   |            |                   |
SQL Server   Local / S3 PDF    Node.js Fabric Gateway (:5101, X-Gateway-Key)
(10 entities, (AWSSDK.S3)           |  Org1MSP (exporter, admin)
 11 migrations)                     |  Org2MSP (bank, buyer)
                              Hyperledger Fabric v2.5 (exportchannel)
                              Chaincode: export-docs v6.0
```

- **Custodial Gateway Note:** The single-host Node.js gateway currently holds all 4 demo X.509 signing keys behind `X-Gateway-Key` authentication (timing-safe comparison). Production multi-org deployments should isolate each organization onto its own peer, gateway, and HSM.

### 7. Workflow & Human-in-the-Loop Pre-Check

1. Bank anchors structured LC (`lc_number`, `lc_amount`, `lc_currency`, `lc_expiry_date`) + PDF → `file_hash` (PDF SHA-256) and `data_hash` (RFC 8785 canonical JSON SHA-256) anchored on Fabric `v6.0`.
2. Exporter uploads `CommercialInvoice` and `PackingList`. Exact token/decimal regex checks (including partial shipment `shipment_amount`) run automatically:
   - Readable match → `precheck_status = Passed`, `system_data_matched = true` (never opens any gate automatically).
   - Scanned/image PDF → falls back to open-source OCR (`PDFtoImage` + `Tesseract` `eng.traineddata`); if still unreadable, `precheck_status = NeedsReview`, `requires_manual_review = true`.
   - Cross-document check (`CommercialInvoice`, `PackingList`, `BillOfLading`) compares quantity (`pcs`), cartons, net weight, and gross weight only when present on both documents; mismatches log `precheck_status = Failed`, `discrepancy_summary` saved (`201 Created`, not `400`).
3. Bank checks `/api/documents/review-queue`, reviews discrepancy, and either rejects with mandatory `reason` or waits for Buyer waiver (`POST /api/documents/{id}/waive`) before attesting.
4. Once `LC` + `CommercialInvoice` + `PackingList` (3/3) are attested → `PUT /api/shipments/{id}/approve-loading` transitions `Created → LoadingApproved`.
5. After vessel loading, Exporter sets `bl_number` and uploads `BillOfLading` + `CertificateOfOrigin`; Admin attests both.
6. `PUT /api/shipments/{id}/dispatch` transitions `LoadingApproved → Dispatched` (verified on-chain against all 5 attested docs).
7. Buyer verifies copies via `/api/documents/{id}/verify` and confirms `PUT /api/shipments/{id}/deliver`.

### 8. Database Design (10 Entities, 11 Migrations)

- `User` & `UserProfile` — authentication credentials (hashed), lockout (`failed_login_attempts`, `lockout_end_utc`), optional encrypted TOTP 2FA fields, and personal profile (1:1).
- `Buyer` — customer company optionally linked to a `Buyer` login (`Admin`-only linking), `row_version`.
- `Bank` — advising domestic or issuing foreign bank with unique `swift_bic` (`Admin`-only create/update), `row_version`.
- `ExportOrder` — contract header with `exporter_user_id` ownership, `advising_bank_id`, locked financials after attestation, `row_version`.
- `Shipment` — shipping metadata, optional `shipment_amount`, Bank-anchored `lc_*` fields, `loading_approved_*`, `row_version`.
- `ShipmentDocument` — unique 5-slot checklist per shipment.
- `Document` — PDF metadata, `file_hash`, canonical `data_hash`, `precheck_status`, `attest_status`, `rejection_reason`, `waived_*`, extracted cross-doc metrics (`qty`, `cartons`, `net`/`gross` weight), `is_replaced`, `row_version`.
- `DocumentVerification` — audit trail of every verify attempt and ledger response.
- `LedgerOutbox` — ordered transactional outbox (`sequence_number`, `aggregate_id`) for crash-safe FIFO ledger sync.

### 9. Hyperledger Fabric Chaincode `v6.0`

- **Identity Enforcement:** Verifies both peer MSP and X.509 attribute `fabriva.role` (`1.2.3.4.5.6.7.8.1`): `Org1MSP` (`exporter`, `admin`) and `Org2MSP` (`bank`, `buyer`).
- **On-Chain Transactions:** `RegisterDocument`, `AnchorLC`, `AttestDocument`, `RevokeDocument`, `SupersedeDocument`, `ResetShipmentLoadingApproval`, `UpdateShipmentStatus`, `VerifyDocument`, `GetDocumentHistory`, `GetShipmentHistory`.
- **On-Chain Gates:** `UpdateShipmentStatus` rejects arbitrary strings and skipped transitions, checking `shpdoc:<shipmentId>:<docType>` for `3` attested pre-loading docs before `LoadingApproved` and all `5` before `Dispatched`.
- **Canonical Data Hashing:** RFC 8785 lexicographically sorted JSON (`dataHash`) is anchored alongside the raw PDF SHA-256 (`hash`).

### 10. Security & Integrity Controls

- Password hashing via ASP.NET Core `IPasswordHasher<User>`.
- HttpOnly, `SameSite=Lax` session cookies with explicit CORS allowlist.
- Built-in `.NET` rate limiting on `POST /api/auth/login` (`20` requests/min per IP → `429`).
- Fail-closed ownership isolation for `Exporter`, `Bank`, and `Buyer` (including unassigned `advising_bank_id == null`).
- Admin-only `POST/PUT /api/banks` and `Buyer.user_id` linking.
- `X-Gateway-Key` header validation (`crypto.timingSafeEqual`) on all gateway `/ledger/*` routes; `signerRole` override disabled unless `ALLOW_SIGNER_ROLE_OVERRIDE=true`.
- Global exception handler strips stack traces from `500` responses and maps unique-constraint conflicts to `409`.
- No secrets, passwords, private keys, or connection strings committed to Git; `docker-compose.deploy.yml` requires explicit environment secrets and keeps S3 storage off host ports.

### 11. Testing Summary

- **Chaincode:** `export-docs` **`v6.0`** (sequence `7` on `exportchannel`). `LoadingApproved` is strictly `Org1MSP` + `admin`; `Dispatched` is `Org1MSP` + `exporter`; `Delivered` is `Org2MSP` + `buyer`; `SupersedeDocument` on `LC` uses `Org2MSP` + `bank`; post-dispatch locks and `Superseded` immutability enforced on-chain.
- **Postman / Newman Suite** (`postman/Export_Tracker_API.postman_collection.json`): **`12` folders, `99` items** covering **all `53/53` endpoints** (`52` distinct API endpoints + `/health` alias), including negative security, waiver, 2FA, outbox retry, ownership isolation, and admin user management tests.
- **xUnit Unit Tests** (`ExportDocTrackerPlatform.Tests`, `net10.0`): **`20/20` passed** (`DocumentContentValidator` strict labeled total & boundary regex, cross-doc quantity/carton/weight reconciliation, `CanonicalJsonHasher` determinism, `TotpHelper`, `RowVersionHelper`, `PaginationHelper`, and live `PdfOcrFallbackTextExtractor` OCR integration on `07_Commercial_Invoice_SCANNED_OCR.pdf`).
- **CI / Ops Scripts:** `.github/workflows/ci.yml` (`dotnet build`/`test`, `frontend` build, ephemeral SQL Server + Newman offline contract suite), `scripts/backup-db.ps1` (JSON backup + retention pruning), and `scripts/health-monitor.ps1`/`.sh` (local log + optional webhook alert).
- Includes negative tests: exporter LC upload `403`, non-admin bank create `403`, admin attesting invoice `403`, duplicate attest `409`, reject without reason `400`, replaced doc `Superseded`, locked order edit `409`, missing/stale `row_version` `400`/`409`, pagination bounds clamp (`page=1, pageSize=100`), 5th failed login lockout `423`, tampered copy `IntegrityMismatch`, and health probe `200`.
- **Additional Live Checks:** Gateway `X-Gateway-Key` (`401`/`200`), ownership isolation (`403`), login rate limit (`429`), offline verify (`LedgerUnavailable_CacheOnly`), chaincode `v6.0` gate rejections (`500`), UCP 600 waiver E2E flow (`200`), S3 (`RustFS`) upload/download round-trip (`201`/`200`), `dotnet build` (`0` warnings/errors), and frontend Vite build.

### 12. Limitations & Conclusion

Current limitations include the single-host custodial Fabric gateway, local OpenSSL cert issuance instead of a Fabric CA server, manual SWIFT advisory boundary, and no direct carrier/chamber issuance yet. Overall, FABRIVA provides an end-to-end, auditable, honest compliance platform aligned with strict 3-tier .NET architecture, UCP 600 responsibilities, and Hyperledger Fabric chaincode enforcement.

---

## Part 2 — API Documentation

### 13. Running Locally & Seeded Accounts

- **API:** `http://localhost:5000` (configure database and `Ledger:ApiKey` in local gitignored `appsettings.Development.json`; `Database:AutoMigrate` defaults to `false`).
- **Frontend:** `http://localhost:5173` (`npm.cmd run dev` inside `frontend/`).
- **Fabric Gateway:** `http://127.0.0.1:5101` (requires `GATEWAY_API_KEY`; run `fabric-network/scripts/issue-role-certs.ps1` once after fresh network creation).
- **Docker Stack:** `docker compose -f docker-compose.deploy.yml --env-file .env.deploy up --build -d` (optional `--profile fabric` for gateway).

Seeded local `Development` accounts *(passwords are never published in docs; configured in `DataSeeder.cs` for development only)*:

| Role | Name | Email | User ID |
| :--- | :--- | :--- | :--- |
| `Admin` | Tariq Mahmud | `tariq.admin@gmail.com` | `202601a4-7e3b-4c91-9b20-8f4d1e2a0001` |
| `Exporter` | Arif Rahman | `arif.exporter@gmail.com` | `202602b8-5d1f-4a73-8e42-7c9a3b5f0002` |
| `Buyer` | Erik Lindqvist | `erik.buyer@gmail.com` | `202603c9-2a6e-4f18-a614-5d8e9c1b0003` |
| `Bank` | Nusrat Jahan | `nusrat.bank@gmail.com` | `202604d2-8f3c-4b57-9129-3a7f6e4d0004` |

### 14. Status Codes & Enums

- `200` OK, `201` Created, `400` Validation / Gate blocked / Missing `row_version` / Missing reject reason, `401` Unauthenticated (or `requires_two_factor: true`), `403` Role or ownership forbidden, `404` Not found, `409` Duplicate / Stale `row_version` / Locked field / Unwaived discrepancy / Replaced doc, `423` Account temporarily locked, `429` Login rate limit exceeded, `503` Core DB/storage unhealthy.
- `PrecheckStatus`: `NotRun`, `Passed`, `Failed`, `NeedsReview`.
- `AttestStatus`: `Pending`, `Attested`, `Rejected`, `Superseded`.
- `VerificationStatus`: `VerifiedOnLedger`, `LedgerUnavailable_CacheOnly`, `IntegrityMismatch`, `NotAttested`, `Superseded`.
- `verification_source`: `Ledger` or `DatabaseFallback`.

### 15. Endpoint Inventory (52 Distinct Endpoints + `/health` Alias = 53)

> **Honest Security & Deployment Notes:**
> - **Demo Credentials Published:** Seeded demo account passwords are intentionally included in course docs/README for grading and demonstration. Rotate/disable demo seeding (`Seed:AllowDemoAccounts=false`) before any real production use.
> - **No Email Reset Server (SMTP):** Self-service email password reset links are not configured on this deployment; password resets are handled by Admin via `PUT /api/users/{id}/reset-password` (or users with 2FA can sign in using one-time recovery codes if they remember their password).
> - **In-Memory Sessions:** ASP.NET Core in-memory sessions clear on app-pool recycle/restart (Phase 2 plans Redis distributed sessions). The frontend explicitly shows a "Session expired — please sign in again" banner when this occurs.

All 7 list endpoints (`users`, `buyers`, `banks`, `export-orders`, `shipments`, `documents/review-queue`, `admin/outbox/failed`) return a paginated object `{ items, page, pageSize, totalCount, totalPages }` (default `page=1`, `pageSize=20`, max `100`). All `PUT` updates and `attest`/`waive` require `row_version` (`400` if missing/invalid, `409` if stale).

#### Health (1 endpoint + `/health` alias)

- `GET /api/health` (alias: `GET /health`) — Public. Returns `database`, `storage` (`provider` + `status`), `ledger`, `failedOutboxCount`, and overall `status` (`Healthy`, `Degraded` when ledger offline or `failedOutboxCount > 0`, or `Unhealthy`).

#### Admin Outbox Recovery (3 endpoints)

- `GET /api/admin/outbox/failed` — **`Admin` only**. Lists permanently `Failed` outbox entries (`200`, `403`).
- `POST /api/admin/outbox/{id}/retry` — **`Admin` only**. Resets a `Failed` entry back to `Pending` (`retry_count = 0`) to unblock its shipment queue (`200`, `403`, `404`, `409`).
- `POST /api/admin/outbox/retry-all-failed` — **`Admin` only**. Resets all `Failed` entries back to `Pending` (`200`, `403`).

```json
{
  "status": "Healthy",
  "database": "Healthy",
  "storage": { "provider": "Local", "status": "Healthy" },
  "ledger": "Healthy",
  "checkedAtUtc": "2026-12-22T15:00:00Z"
}
```

#### Auth (7 endpoints)

- `POST /api/auth/register` — `Admin`. Creates user + profile (`201`, `400`, `409`).
- `POST /api/auth/login` — Public (`ForwardedHeaders`-aware rate limit `20/min/IP` → `429`; lockout after 5 failed attempts → `423`; returns `requires_two_factor: true` if 2FA enabled and `totp_code` missing). Sets session cookie (`200`, `401`, `423`).
- `GET /api/auth/me` — Any authenticated user (`200`, `401`).
- `POST /api/auth/logout` — Any authenticated user (`200`).
- `POST /api/auth/2fa/setup` — Authenticated user. Generates encrypted pending TOTP secret + `otpauth_uri` (`200`).
- `POST /api/auth/2fa/enable` — Authenticated user. Verifies 6-digit `code` and enables 2FA (`200`, `400`, `409`).
- `POST /api/auth/2fa/disable` — Authenticated user. Verifies `password` + 6-digit `code` and disables 2FA (`200`, `400`, `401`).
- `POST /api/auth/2fa/recover` — Public (rate-limited). Consumes a single-use recovery code (`email`, `password`, `recovery_code`) to disable 2FA (`200`, `400`, `401`, `423`).
- `POST /api/admin/users/{id}/reset-2fa` — **`Admin` only**. Clears 2FA and lockout for a locked-out user (`200`, `403`, `404`).

#### Dashboard (1 endpoint)

- `GET /api/dashboard/summary` — Authenticated (role-isolated). Returns accurate counts across ALL accessible records (no 100-item truncation): `activeShipmentsCount`, `readyToDispatchCount`, `dispatchedToConfirmCount`, `ordersCount`, `buyersCount`, doc slot readiness, and top-10 `actionQueue`.

#### Users & Profiles (5 endpoints)

- `GET /api/users` — `Admin` (`200`).
- `GET /api/users/{id}` — `Admin` (`200`, `404`).
- `GET /api/users/{id}/profile` — `Admin` or self (`200`, `403`, `404`).
- `PUT /api/users/{id}/profile` — Self only (`200`, `403`).
- `PUT /api/users/{id}/password` — Self only (min 8 chars, `200`, `400` wrong current password, `403`).
- `PUT /api/users/{id}/status` — **`Admin` only**. Body: `{ "is_active": false | true }`. Deactivates/reactivates account without deleting audit history (cannot deactivate self → `409`). Deactivated accounts cannot sign in (`403`).
- `PUT /api/users/{id}/role` — **`Admin` only**. Body: `{ "role": "Exporter" | "Buyer" | "Bank" | "Admin" }` (cannot demote self → `409`).
- `PUT /api/users/{id}/reset-password` — **`Admin` only**. Body: `{ "new_password": "NewPassword@123" }` (min 8 chars, clears login lockout).

#### Banks (4 endpoints)

- `POST /api/banks` — **`Admin` only** (`201`, `400`, `403`, `409`).
- `GET /api/banks` — `Exporter`, `Admin`, `Bank` (`200`).
- `GET /api/banks/{id}` — `Exporter`, `Admin`, `Bank` (`200`, `404`).
- `PUT /api/banks/{id}` — **`Admin` only** (`200`, `400`, `403`, `404`, `409`).

#### Buyers (4 endpoints)

- `POST /api/buyers` — `Exporter`, `Admin` (`user_id` linking = **`Admin` only**, else `403`).
- `GET /api/buyers` — `Exporter`, `Admin` (`200`).
- `GET /api/buyers/{id}` — `Exporter`, `Admin` (`200`, `404`).
- `PUT /api/buyers/{id}` — `Exporter`, `Admin` (changing `user_id` = **`Admin` only**, else `403`).

#### Export Orders (4 endpoints)

- `POST /api/export-orders` — `Exporter`, `Admin` (records `exporter_user_id`, `201`).
- `GET /api/export-orders` — `Exporter` (own), `Buyer` (own), `Bank` (assigned), `Admin` (all).
- `GET /api/export-orders/{id}` — Scoped by ownership (`200`, `403`, `404`).
- `PUT /api/export-orders/{id}` — Owner `Exporter` / `Admin` (locked with `409` once any doc attested or `LoadingApproved`).

#### Shipments (8 endpoints)

- `POST /api/shipments` — Owner `Exporter` / `Admin` (optional `shipment_amount` for partial shipments; creates 5 checklist rows).
- `GET /api/shipments` — Scoped to `Buyer`, `Exporter`, `Bank`, or `Admin`.
- `GET /api/shipments/{id}` — Scoped (`200`, `403`, `404`).
- `PUT /api/shipments/{id}` — Owner `Exporter` / `Admin` (`vessel`, ports, `etd`, `shipment_amount` lock on `LoadingApproved`; `bl_number` locks once B/L attested → `409`).
- `PUT /api/shipments/{id}/approve-loading` — **`Admin` (Port Authority) only**. Requires `LC` + `CommercialInvoice` + `PackingList` (3/3 attested). Returns `200`, `403` (Exporter blocked), or `400` with `missing_documents`.
- `PUT /api/shipments/{id}/dispatch` — Owner `Exporter`. Requires `LoadingApproved`, `bl_number`, and all 5 attested docs (`+ BillOfLading`, `CertificateOfOrigin`).
- `PUT /api/shipments/{id}/deliver` — Owner `Buyer` only (`Dispatched → Delivered`).
- `GET /api/shipments/{id}/history` — Scoped (`source`: `Ledger` or `DatabaseFallback`).

#### Documents (10 endpoints)

- `POST /api/shipments/{id}/lc` — **Assigned `Bank` only** (`multipart/form-data`: `lc_number`, `lc_amount`, `lc_currency`, `lc_expiry_date`, `partial_shipment_allowed`, `file` PDF). Anchors PDF hash + canonical JSON `data_hash` on Fabric (`AnchorLC`). Returns `201`, `400`, `403`, `409`.

```json
{
  "message": "LC terms and PDF anchored on Hyperledger Fabric ledger.",
  "document": {
    "id": "b1f2c3d4-1111-4444-8888-000000000001",
    "shipment_id": "2026c3a8-6b4d-4f92-9581-4e7b2d9f0301",
    "document_type": "LC",
    "file_hash": "a4f91c2d8e30b75f61c24e9a0b3d7f8e1a2c3b4d5e6f708192a3b4c5d6e7f809",
    "data_hash": "7c8d9e0f1a2b3c4d5e6f708192a3b4c5d6e7f8091a2b3c4d5e6f708192a3b4c5",
    "ledger_status": "Registered",
    "attest_status": "Attested",
    "precheck_status": "Passed",
    "system_data_matched": true
  }
}
```

- `POST /api/shipments/{id}/documents` — Owner `Exporter` only (`CommercialInvoice`, `PackingList`, `BillOfLading`, `CertificateOfOrigin`). Uploading `LC` returns **`403`**. PDF mismatch returns **`201`** with `precheck_status = "Failed"` and `discrepancy_summary`. Replacing a pre-loading doc resets `LoadingApproved → Created` and queues `SupersedeDocument` + `ResetShipmentLoadingApproval`.
- `GET /api/documents/review-queue` — `Bank` (assigned `CI`/`PL`), `Admin` (`BL`/`COO`), `Buyer` (unwaived `Failed` discrepancies on own orders).
- `GET /api/shipments/{id}/documents` — Scoped (`200`, `403`, `404`).
- `GET /api/documents/{id}` — Scoped (`200`, `403`, `404`).
- `GET /api/documents/{id}/file` — Scoped PDF stream (`application/pdf`, `200`, `403`, `404`).
- `POST /api/documents/{id}/attest` — `Bank` for `CommercialInvoice`/`PackingList`/`LC`; `Admin` for `BillOfLading`/`CertificateOfOrigin`. Body: `{ "decision": "Attested" | "Rejected", "reason": "..." }`. `reason` is required for `Rejected` (`400`). Duplicate `Attested` or unwaived `Failed` discrepancy returns **`409`**.
- `POST /api/documents/{id}/waive` — Owner **`Buyer`** only. Body: `{ "note": "Accepting discrepancy..." }`. Allows authority to attest a `Failed` pre-check doc (`200`, `400`, `403`, `409`).
- `POST /api/documents/{id}/verify` — `Buyer`, `Bank`, `Exporter`, `Admin` (scoped). Returns `VerifiedOnLedger`, `LedgerUnavailable_CacheOnly`, `IntegrityMismatch`, `NotAttested`, or `Superseded`.

```json
{
  "verification_id": "d4e5f6a7-2222-4444-8888-000000000002",
  "document_id": "b1f2c3d4-1111-4444-8888-000000000001",
  "document_type": "LC",
  "computed_hash": "a4f91c2d8e30b75f61c24e9a0b3d7f8e1a2c3b4d5e6f708192a3b4c5d6e7f809",
  "hash_matches": true,
  "attested": true,
  "attested_by": "202604d2-8f3c-4b57-9129-3a7f6e4d0004",
  "status": "VerifiedOnLedger",
  "verification_source": "Ledger",
  "message": "Verified on ledger — genuine and attested document.",
  "verified_at": "2026-12-22T15:10:00Z"
}
```

- `POST /api/documents/{id}/retry-ledger` — Owner `Exporter` / `Admin` (`200`, `403`, `409` on replaced doc, `503` if gateway offline).

### 16. UN Comtrade Reference-Price Anomaly Check & Optimistic Concurrency (`row_version`)

- **2023 UN Comtrade Benchmark (`reference-data/comtrade_unit_prices.json`):** Contains 18 real mirror-import average unit prices (`HS 610910`, `610510`, `620342` for Bangladesh exports across 6 partner countries). When a `CommercialInvoice` is uploaded, the system flags unit prices below **40%** or above **300%** of the destination benchmark as `precheck_status = Failed` for manual review without blocking upload. Source: UN Comtrade Database Public Preview API v1 (`2023`, analytical/academic attribution license).
- **Optimistic Concurrency (`row_version`):** Mutating `PUT`/`POST` calls on Buyers, Banks, Orders, Shipments, and Documents require the Base64 `row_version` returned by the latest `GET`. Missing/invalid tokens return `400 Bad Request`; stale tokens return `409 Conflict`.

```json
// Example PUT /api/export-orders/{id} request
{
  "product_description": "Men's Cotton Polo Shirts",
  "quantity": 5000,
  "total_amount": 35000.00,
  "row_version": "AAAAAAAAB9E="
}

// Stale token response (409 Conflict)
{
  "message": "This record was modified by another user. Please refresh and try again."
}
```

### 17. Business Rules Quick Reference

- **Pre-Loading Gate (3):** `LC` + `CommercialInvoice` + `PackingList`.
- **Dispatch Gate (5):** Pre-Loading (3) + `BillOfLading` + `CertificateOfOrigin` + `bl_number` set.
- **Discrepancy Rule:** `system_data_matched = true` never bypasses human attestation; `precheck_status = Failed` blocks `Attested` (`409`) until Buyer submits a waiver.
- **Immutability Rule:** Reject/replace resets `LoadingApproved → Created` and records `RevokeDocument` / `SupersedeDocument` / `ResetShipmentLoadingApproval` via ordered transactional outbox.
