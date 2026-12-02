# MediFlow Pharmacy

Client handover release: `2026.12.02`. The maintained
[client operations guide](docs/client-operations-guide.md) and its
[printable PDF](output/pdf/MediFlow-Setup-Backup-and-Update-Guide.pdf) cover setup,
workstations, daily operations, backups, recovery and updates. Build the deployment
ZIP with `scripts/publish-windows-server.ps1`; source-code ZIPs are not installers.
The release ZIP excludes credentials, development settings, debug symbols and
test data. PostgreSQL 18 is installed separately.

MediFlow Pharmacy is an offline-first pharmacy management system designed for a
single pharmacy with an administrator and pharmacists who can also receive
payments. One Windows PC can host PostgreSQL, the application and the browser
used for dispensing and payment. A separate Cashier role and extra LAN
workstations remain available when needed.

## Status

Unpaid sales can be cancelled by their preparing pharmacist or an administrator,
with a mandatory reason and preserved history. Cancellation releases reservations.
Customer credit includes partial/full repayments, printable repayment receipts,
balances, history, and CSV exports. Repayments affect collections and outstanding
credit without counting revenue twice. Production servers create and verify a
daily backup at 20:00 Ethiopia time and catch up after downtime.
See [client acceptance checks](docs/client-acceptance-checklist.md) for checks that
require the client's workstations and receipt printer.

The solution contains secure authentication,
catalogue and inventory management, atomic purchase receiving, batch stock,
privacy-aware optional clinical records, and sale submission with FEFO stock
reservations, audited prescription-warning overrides, atomic split-payment
completion, stock deduction, print-ready numbered receipts, and an append-only
administrator stock-adjustment ledger, and a two-role sale-return workflow.
USB keyboard-mode barcode scanners are supported for medicine setup, pharmacist
sale preparation, and purchase receiving while manual selection remains available.
The administrator financial dashboard reconciles completed sales, refunds,
collections, customer credit, batch costs, and estimated gross profit.
Operational reporting adds inventory valuation, potential margin, low-stock and
90-day expiry risk, while the protected audit viewer provides traceability.
Every financial, operational, and audit report table can be downloaded as an
Excel-compatible UTF-8 CSV file while fully offline.
Administrators can create, download, and restore-readiness verify local PostgreSQL
backups; recovery itself uses a guarded offline Windows procedure.

## Confirmed deployment model

- One local Windows server running the API and PostgreSQL.
- Two to three workstations access the application through a browser on the local
  network.
- Internet is not required for authentication, stock management, sales, printing,
  reporting, or backups.
- A dedicated mini-PC and UPS are recommended for the server and network router.

The production package combines the frontend and API into one self-contained
Windows service. Its installer prepares the database, applies migrations, creates
the initial administrator, configures Private-LAN access, and enables automatic
startup. Updates preserve local configuration and create a verified database
backup before replacing application files. See the
[Windows server deployment guide](docs/windows-server-deployment.md).
Scanner setup and staff workflow are documented in the
[barcode-scanning guide](docs/barcode-scanning.md).

## Planned stack

- ASP.NET Core / .NET 10 LTS
- React and TypeScript
- PostgreSQL 18
- Entity Framework Core
- Tailwind CSS
- xUnit, Vitest, and React Testing Library

## Repository layout

```text
src/
  MediFlow.Api/             HTTP API and composition root
  MediFlow.Application/     Use cases and application contracts
  MediFlow.Domain/          Business model and rules
  MediFlow.Infrastructure/  PostgreSQL and external infrastructure
  mediflow-web/             React web client
tests/
  MediFlow.Domain.Tests/
  MediFlow.Api.IntegrationTests/
```

## Development commands

```powershell
dotnet restore
dotnet build --no-restore
dotnet test --no-build

cd src/mediflow-web
npm install
npm run format:check
npm run lint
npm run test
npm run build
```

## Windows deployment package

```powershell
.\scripts\publish-windows-server.ps1
```

The command creates `artifacts\MediFlow-Windows-Server-win-x64.zip` and its
SHA-256 checksum. PostgreSQL 18 must be installed on the server, but the client
does not need .NET, Node.js, or internet access. The pharmacy's final name can be
applied in a later update.

Frontend source uses two-space indentation and the checked-in Prettier settings.
Run `npm run format` from `src/mediflow-web` after editing frontend files. Interface
copy uses sentence case, clear action labels, and singular/plural counts.

## Identity endpoints

- `POST /api/auth/login`
- `POST /api/auth/logout`
- `GET /api/auth/me`
- `GET /api/users` (`users.manage` permission required)
- `POST /api/users` (`users.manage` permission required)
- `PUT /api/users/{id}/active` (`users.manage` permission required)

## Catalogue endpoints

- `GET /api/catalogue/categories` (`stock.view` permission required)
- `POST /api/catalogue/categories` (`catalogue.manage` permission required)
- `GET /api/catalogue/medicines` (`stock.view` permission required)
- `POST /api/catalogue/medicines` (`catalogue.manage` permission required)
- `PUT /api/catalogue/medicines/{id}` (`catalogue.manage` permission required)
- `PUT /api/catalogue/medicines/{id}/active` (`catalogue.manage` permission required)

## Inventory endpoints

- `GET /api/suppliers` (`purchases.manage` permission required)
- `POST /api/suppliers` (`purchases.manage` permission required)
- `GET /api/purchases` (`purchases.manage` permission required)
- `POST /api/purchases/receive` (`purchases.manage` permission required)
- `GET /api/stock/batches` (`stock.view` permission required)
- `GET /api/stock/adjustments` (`stock.adjust` permission required)
- `POST /api/stock/adjustments` (`stock.adjust` permission required)

## Clinical endpoints

- `GET /api/patients` (`patients.manage` permission required)
- `POST /api/patients` (`patients.manage` permission required)
- `GET /api/prescriptions` (`prescriptions.manage` permission required)
- `GET /api/prescriptions/{id}` (`prescriptions.manage` permission required)
- `POST /api/prescriptions` (`prescriptions.manage` permission required)

## Sales handoff endpoints

- `GET /api/sales/drafts` (`sales.prepare` permission required)
  returns drafts and submitted unpaid sales owned by the operator (all for admin).
- `POST /api/sales/{id}/cancel` (`sales.prepare`, owner or administrator, reason required)
- `POST /api/sales/drafts` (`sales.prepare` permission required)
- `POST /api/sales/{id}/submit` (`sales.submit` permission required)
- `GET /api/sales/queue` (`payments.receive` permission required)
- `POST /api/sales/{id}/complete-payment` (`payments.receive` permission required)
- `GET /api/sales/{id}/receipt` (`payments.receive` permission required)

Submitting a draft reserves unexpired stock in earliest-expiry-first order inside
a serializable database transaction. Completing payment creates immutable payment
and stock-ledger entries and a unique receipt number in that same transaction.

## Return endpoints

Customer-credit balances and repayments are available at `GET /api/credit`,
`GET /api/credit/repayments`, and `POST /api/credit/{saleId}/repayments`.
These require `payments.receive` (administrator, pharmacist or cashier). Repayments accept
cash, card, transfer or mobile payment, with a duplicate-submission key.
Credit refunds and repayments share a sale lock to prevent excessive debt reductions.

- `GET /api/returns/eligible-sales` (`returns.approve` permission required)
- `POST /api/returns/approve` (`returns.approve` permission required)
- `GET /api/returns/approved` (`returns.execute` permission required)
- `POST /api/returns/{id}/execute` (`returns.execute` permission required)

Administrators approve return quantities and reasons. Pharmacists or cashiers execute the refund;
MediFlow then restores the exact original batches using compensating stock-ledger
entries. Repeated or concurrent returns cannot exceed the original sold quantity.

## Reporting endpoints

- `GET /api/reports/financial?from=YYYY-MM-DD&to=YYYY-MM-DD`
  (`reports.financial.view` permission required)

Financial reports use the Ethiopia pharmacy day boundary, support up to 367 days,
and provide a print-optimized summary and transaction detail. Tax remains excluded.

- `GET /api/reports/inventory` (`reports.financial.view` permission required)
- `GET /api/audit` (`audit.view` permission required)

## Backup endpoints

- `GET /api/backups` (`backup.create` permission required)
- `GET /api/backups/schedule` (`backup.create`): schedule and last verification/failure status.
- `POST /api/backups` (`backup.create` permission and reason required)
- `GET /api/backups/{id}/download` (`backup.create` permission required)
- `POST /api/backups/{id}/verify` (`backup.restore` permission and reason required)

Backup creation uses PostgreSQL's custom format, writes through a temporary file,
and records a SHA-256 checksum before publishing the completed file. The default
directory is `%LOCALAPPDATA%\MediFlow\Backups`; configure `Backup:DirectoryPath`
to place production copies on the intended server disk. See the recovery guide
before testing a restore.

Passwords use Argon2id with a unique random salt. Authentication cookies are
HTTP-only and SameSite Strict. Five failed attempts temporarily lock an account.

## Current environment requirement

PostgreSQL 18 must be installed before applying the initial migration. Keep the
connection string in local configuration or environment secrets and never commit
database passwords to Git.

Create the first administrator only on a trusted server after placing its values
in secure configuration, then run:

```powershell
dotnet run --project src/MediFlow.Api -- --bootstrap-admin
```

The command applies pending migrations and refuses to create another bootstrap
administrator after any user exists.

## Planning documents

- [Product requirements](docs/product-requirements.md)
- [Architecture](docs/architecture.md)
- [Roles and permissions](docs/roles-permissions.md)
- [Database design](docs/database-design.md)
- [Security](docs/security.md)
- [Backup and recovery](docs/backup-recovery.md)
- [Testing strategy](docs/testing-strategy.md)
- [Implementation plan](docs/implementation-plan.md)
- [Decisions and open questions](docs/decisions-and-open-questions.md)
