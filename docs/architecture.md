# Architecture

## Context

MediFlow is a local three-tier web application. Workstations use a browser, but all
application assets, APIs, authentication, and data remain inside the pharmacy LAN.

```text
Admin browser -----------\
Pharmacist browser -------+---- HTTPS/LAN ---- ASP.NET Core API
Cashier browser ----------/                         |
                                                   +-- PostgreSQL
                                                   +-- Backup storage
                                                   +-- Print/PDF output
```

## Components

### Web client

- React, TypeScript strict mode, and Tailwind CSS.
- Role-aware navigation and screens.
- Calls versioned JSON API endpoints.
- Contains presentation and client-side validation, not authoritative permission or
  stock rules.

### Application server

- ASP.NET Core on .NET 10 LTS.
- Runs as a Windows service and serves both the API and production web assets.
- Implements authentication, authorization, validation, transactions, reporting,
  and backup orchestration.
- Exposes a health endpoint for deployment diagnostics.

### Database

- PostgreSQL 18 on the same dedicated server for the MVP.
- Accessible only from the application server and administrative maintenance
  tools.
- Uses Entity Framework Core migrations and explicit transaction boundaries.

## Backend module boundaries

- Identity and access
- Catalogue
- Purchasing
- Inventory
- Patients and prescriptions
- Sales and dispensing
- Payments and customer credit
- Returns and adjustments
- Reporting
- Auditing
- Backup and recovery

Modules may share one database in the MVP, but communicate through application
services rather than reaching into one another's presentation layer.

## Reliability model

- PostgreSQL is the source of truth.
- The client never assumes a sale succeeded until the server commits it.
- Concurrency checks and row locks prevent two users from consuming the same stock.
- Requests that can be retried, especially payment completion, use an idempotency
  key to avoid duplicate transactions.
- A server or LAN outage stops new transactions; it must never silently create a
  second independent copy of pharmacy data.

## Printing

- MVP receipts and reports use print-optimized HTML through the workstation's
  browser and configured Windows printer.
- Receipt numbering is generated and persisted by the server before printing.
- Reprinting never creates a new sale and is recorded in the audit log.

## Deployment assumptions

- Dedicated Windows mini-PC, SSD, 8-16 GB RAM, wired network where practical.
- Server and router connected to a UPS.
- Static LAN address or stable local hostname.
- Workstation clocks synchronized to the server.
- No public inbound internet access or router port forwarding.

