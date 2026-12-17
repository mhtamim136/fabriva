# FABRIVA — API Documentation

## 1. Project Overview & Real-World Workflow
**FABRIVA** (*Fabric & Apparel Blockchain Records Integrity Verification Authority*) is an **ASP.NET Core Web API (.NET 10)** built for garment exporters in Bangladesh using strict **3-Tier Architecture** (`API Controllers → BLL Services → DAL Repositories / EF Core + Hyperledger Fabric`), **DTOs + AutoMapper**, **Session Authentication + Role-Based Authorization**, and **Hyperledger Fabric v2.5 LTS** private blockchain verification.

### End-to-End Story (`Nordic Apparel AB`)
1. Buyer **Nordic Apparel AB** (Sweden) orders 10,000 pcs Cotton T-Shirts ($48,000) under order `EXP-2027-0142`.
2. Exporter creates shipment `SHP-2027-0087`, which automatically initializes a **5-document checklist**: `LC`, `CommercialInvoice`, `PackingList`, `BillOfLading`, `CertificateOfOrigin`.
3. Exporter uploads each PDF (`%PDF-` magic byte checked, ≤10 MB). Server computes lowercase **SHA-256** and registers the hash on the Hyperledger Fabric ledger (or falls back safely to `Pending` if the gateway is offline).
4. **Attestation (Issuer Confirmation):** `Bank` attests `LC`; `Admin` attests the other 4 documents (`CommercialInvoice`, `PackingList`, `BillOfLading`, `CertificateOfOrigin`).
5. **Dispatch Gating:** Dispatch succeeds (`200`) **only** when all 5 documents are `Attested`. Any missing or unattested document blocks dispatch (`400`) with a detailed `missing_documents` list.
6. **Verification:** `Buyer`, `Bank`, or `Exporter` uploads a document copy to `/verify`. The API checks both hash match (against ledger) and on-chain attestation flag:
   - Hash matches + Attested → `Verified`
   - Hash matches + Not attested yet → `NotAttested`
   - Hash mismatch → `Tampered`
7. **Delivery:** The owning `Buyer` confirms delivery (`/deliver`). An `ExportOrder` transitions to `Delivered` only when **all** of its shipments are `Delivered`.

---

## 2. Local Setup & Running Instructions

### Prerequisites
- **.NET 10 SDK** (`10.0.x`)
- **SQL Server** (`localhost\SQLEXPRESS` or `(localdb)\MSSQLLocalDB`)
- **EF Core CLI:** `dotnet tool install --global dotnet-ef --version 10.0.12`
- **Docker Desktop + Node.js** (for Hyperledger Fabric network + Node.js Gateway)

### Run `.NET` Web API
```powershell
cd ExportDocTrackerPlatform
dotnet ef database update --project ExportDocTrackerPlatform.DAL --startup-project ExportDocTrackerPlatform
dotnet run --project ExportDocTrackerPlatform
# Runs on http://localhost:5000 (OpenAPI spec at /openapi/v1.json)
```

### Seeded Test Accounts
| Role | Name | Email | Password | User ID |
| :--- | :--- | :--- | :--- | :--- |
| `Admin` | Tariq Mahmud | `tariq.admin@gmail.com` | `Admin@123` | `202601a4-7e3b-4c91-9b20-8f4d1e2a0001` |
| `Exporter` | Arif Rahman | `arif.exporter@gmail.com` | `Exporter@123` | `202602b8-5d1f-4a73-8e42-7c9a3b5f0002` |
| `Buyer` | Erik Lindqvist | `erik.buyer@gmail.com` | `Buyer@123` | `202603c9-2a6e-4f18-a614-5d8e9c1b0003` |
| `Bank` | Nusrat Jahan | `nusrat.bank@gmail.com` | `Bank@123` | `202604d2-8f3c-4b57-9129-3a7f6e4d0004` |

---

## 3. Authentication & Authorization
- **Session-Based Auth:** `POST /api/auth/login` verifies passwords using ASP.NET Core `PasswordHasher<User>` (PBKDF2 + salt), clears any old session, and stores `userId`, `email`, and `role` in an HttpOnly session cookie (30-minute idle timeout).
- **Session Guard:** `SessionAuthorizer` runs in the ASP.NET Core authorization filter stage:
  - Missing/invalid session → `401 Unauthorized`
  - Valid session but disallowed role → `403 Forbidden`
- **Buyer Ownership Isolation:** When logged in as `Buyer`, `IBuyerAccessService` maps `User.id` → `Buyer.user_id`. All list, detail, document, verify, history, and deliver calls restrict access strictly to that buyer's own records (`403` otherwise).

---

## 4. Complete 30 API Endpoints

### Auth (`/api/auth`)
| Method | Route | Role | Notes |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/auth/register` | `Admin` | Creates `User` + empty `UserProfile`; duplicate email → `409`; invalid role → `400` |
| `POST` | `/api/auth/login` | Public | Creates session cookie |
| `GET` | `/api/auth/me` | Any logged-in | Returns current session user (`UserDto`, no password) |
| `POST` | `/api/auth/logout` | Any logged-in | Clears session |

### Users & Profiles (`/api/users`)
| Method | Route | Role | Notes |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/users` | `Admin` | Lists users (`UserDto`, never includes `password`) |
| `GET` | `/api/users/{id}` | `Admin` | Single user (`404` if missing) |
| `GET` | `/api/users/{id}/profile` | `Admin`, Self | View profile (`403` if other user) |
| `PUT` | `/api/users/{id}/profile` | Self | Update `name`, `first_name`, `last_name`, `address` (`403` if not self) |
| `PUT` | `/api/users/{id}/password` | Self | Change own password using `current_password` + `new_password` (≥6 chars; `400` if current is wrong) |

### Buyers (`/api/buyers`)
| Method | Route | Role | Notes |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/buyers` | `Exporter`, `Admin` | Optional `user_id` must belong to a `Buyer` user (`400`) and not be linked elsewhere (`409`) |
| `GET` | `/api/buyers` | `Exporter`, `Admin` | Lists all buyers |
| `GET` | `/api/buyers/{id}` | `Exporter`, `Admin` | Single buyer |
| `PUT` | `/api/buyers/{id}` | `Exporter`, `Admin` | Updates buyer details & `user_id` link |

### Export Orders (`/api/export-orders`)
| Method | Route | Role | Notes |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/export-orders` | `Exporter`, `Admin` | Starts `Pending`; duplicate `order_number` → `409`; `quantity > 0`, `total_amount > 0` |
| `GET` | `/api/export-orders` | `Exporter`, `Buyer*`, `Admin` | `Buyer` sees only own orders (`[]` if unlinked) |
| `GET` | `/api/export-orders/{id}` | `Exporter`, `Buyer*`, `Admin` | `Buyer` gets `403` for other/unlinked buyers |
| `PUT` | `/api/export-orders/{id}` | `Exporter`, `Admin` | `order_number` & `buyer_id` immutable; only `InProduction` transition allowed (`Shipped`/`Delivered` → `400`) |

### Shipments (`/api/shipments`)
| Method | Route | Role | Notes |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/shipments` | `Exporter`, `Admin` | Auto-creates 5 `Pending` checklist rows; blocked if order is `Delivered` (`409`) |
| `GET` | `/api/shipments` | Everyone* | `Buyer` filtered |
| `GET` | `/api/shipments/{id}` | Everyone* | Returns shipment + 5-item `checklist` |
| `PUT` | `/api/shipments/{id}` | `Exporter`, `Admin` | `Created` shipments only; `status` cannot be changed via PUT (`400`) |
| `PUT` | `/api/shipments/{id}/dispatch` | `Exporter` | Blocked (`400` + `missing_documents`) unless all 5 are `Attested`; once only |
| `PUT` | `/api/shipments/{id}/deliver` | `Buyer*` | Allowed only from `Dispatched`; marks order `Delivered` when all shipments delivered |
| `GET` | `/api/shipments/{id}/history` | Everyone* | Returns Fabric ledger history (or SQL `DatabaseFallback` timeline if offline) |

### Documents (`/api/shipments/{id}/documents` & `/api/documents/{id}`)
| Method | Route | Role | Notes |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/shipments/{id}/documents` | `Exporter` | Multipart PDF (`%PDF-`, ≤10 MB); lowercase SHA-256; replace rule preserves old row (`is_replaced=true`) |
| `GET` | `/api/shipments/{id}/documents` | Everyone* | Omits `file_path` for security |
| `GET` | `/api/documents/{id}` | Everyone* | Single document metadata & TxIds |
| `POST` | `/api/documents/{id}/attest` | `Bank` (`LC`), `Admin` (others) | Body `{ "decision": "Attested" \| "Rejected" }`; wrong issuer → `403` |
| `POST` | `/api/documents/{id}/verify` | `Buyer*`, `Bank`, `Exporter` | Multipart file upload; returns `Verified` / `NotAttested` / `Tampered` and logs to `document_verifications` |
| `POST` | `/api/documents/{id}/retry-ledger` | `Exporter`, `Admin` | Syncs `Pending` documents (`RegisterDocument` first, then `AttestDocument` if SQL attested) |

---

## 5. Hyperledger Fabric vs Cardano Comparison (Architecture Rationale)

| Criterion | Hyperledger Fabric v2.5 LTS *(Chosen)* | Cardano *(Evaluated Alternative)* |
| :--- | :--- | :--- |
| **Network Type** | Private, permissioned (Org1 Exporter + Org2 Buyer/Bank) | Public PoS blockchain (transaction graph visible publicly) |
| **Data Model** | Key-value world state (`doc:{id}`, `shipment:{id}`) — direct lookup | EUTxO — requires transaction metadata indexing |
| **.NET Integration** | Via Node.js Gateway (`@hyperledger/fabric-gateway` on port `5101`) | Direct via `CardanoSharp` / Blockfrost REST `.NET` client |
| **Cost & Demo** | Zero transaction fees, local Docker `test-network`, works offline | ADA fees per transaction (free test ADA only on `preprod`), requires internet |

---

## 6. Postman Collection
Import [`postman/Export_Tracker_API.postman_collection.json`](../postman/Export_Tracker_API.postman_collection.json) directly into Postman Desktop (`Import → Files`). Use `POST Login (Admin)` or `POST Login (Exporter)` first so Postman stores the session cookie automatically.
