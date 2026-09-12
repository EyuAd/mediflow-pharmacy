# Testing Strategy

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
- Pharmacist submission and cashier completion flows.
- Cashier inability to edit submitted items.
- Print layouts at supported paper sizes.

### End-to-end and deployment tests

- Full purchase-to-sale-to-return workflow.
- Operation from two or three workstations simultaneously.
- Internet disconnected while LAN remains available.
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
- Admin, pharmacist, and cashier acceptance scripts pass with the client.

