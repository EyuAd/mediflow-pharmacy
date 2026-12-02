# Testing Strategy

## Executable PostgreSQL workflow checks

Run `scripts/test-database-workflows.ps1` on Windows with PostgreSQL 18 installed.
It creates its own temporary loopback-only cluster and never uses the configured
pharmacy database. It tests cancellation/ownership/reservation release, concurrent
sales and payment, cancellation against payment, repayments, report reconciliation
across days, and a backup restored to a fresh database. These tests are skipped by
the ordinary suite unless `MEDIFLOW_TEST_POSTGRES` is set by that script.

## Test levels

### Domain unit tests

- Money and totals.
- FEFO batch allocation.
- Expiry and available-stock rules.
- Prescription warning and override rules.
- Sale state transitions.
- Return eligibility and quantities.
- Customer-credit balance calculations.
- Revenue, collections, cost, and profit definitions.

### Backend integration tests

- Authentication, lockout, and permission enforcement.
- EF Core mappings and PostgreSQL migrations.
- Transaction rollback on payment or stock failure.
- Concurrent attempts to sell the final available quantity.
- Idempotent payment completion.
- Immutable completed sales and audit records.
- Report reconciliation against seeded transactions.

### Frontend tests

- Role-aware navigation.
- Form validation and clear failure states.
- Pharmacist submission and payment completion with the same login, plus the
  optional separate-cashier flow.
- Cashier inability to edit submitted items.
- Print layouts at supported paper sizes.

### End-to-end and deployment tests

- Full purchase-to-sale-to-return workflow.
- Dispensing, payment and receipt printing on one PC with one pharmacist login.
- Optional extra workstations operating simultaneously.
- Internet disconnected; LAN remains available if extra workstations are used.
- Server restart and application recovery.
- Browser refresh during draft and payment workflows.
- Backup on the server and restore to a clean environment.
- Installer/service startup on the selected Windows version.

## Release gates

- No critical or high-severity defects open.
- All migrations apply to an empty database and an upgrade test database.
- Automated test suite, lint, formatting, and type checking pass.
- Revenue and stock reconciliation fixtures match expected control totals.
- Restore drill succeeds.
- Admin and combined pharmacist/payment acceptance scripts pass with the client;
  test the separate Cashier role when used.
