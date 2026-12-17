# FABRIVA Frontend

Web workspace for **FABRIVA** (*Fabric & Apparel Blockchain Records Integrity Verification Authority*) — an export documentation, compliance clearance, and shipment tracking platform built with React, TypeScript, Vite, and Tailwind CSS.

## Prerequisites

- **Backend API must be running first on `http://localhost:5000`** (`ExportDocTrackerPlatform`). Vite forwards all `/api` requests to `http://localhost:5000` with session cookies (`credentials: 'include'`).
- Node.js 20+

## Run Locally

```powershell
cd frontend
npm.cmd install
npm.cmd run dev
```

Open `http://localhost:5173` in your browser. *(On Windows PowerShell where execution policy blocks `npm`, use `npm.cmd`.)*

## Production Build & Lint

```powershell
npm.cmd run build
npm.cmd run lint
```
