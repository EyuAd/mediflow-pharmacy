# MediFlow Pharmacy Project Instructions

## Product

MediFlow Pharmacy is an offline-first pharmacy management system for a single
pharmacy using one Windows PC or two to three simultaneous users on a pharmacy
LAN. On one PC, the pharmacist prepares sales, takes payment and prints receipts
with the same account; that PC also hosts the application and database. Internet
access must never be required for routine operation.

## Architecture rules

- Backend: ASP.NET Core on .NET 10 LTS.
- Frontend: React with TypeScript strict mode.
- Database: PostgreSQL 18 with Entity Framework Core migrations.
- Keep domain logic out of controllers and React components.
- The frontend must never connect directly to PostgreSQL.
- All authorization is enforced by the backend, even when controls are hidden in
  the frontend.
- Use UTC for stored timestamps and display them in the configured pharmacy time
  zone.
- Store money as integer minor units plus an ISO currency code. Never use binary
  floating point for money.
- All stock-changing and payment operations must be atomic database transactions.
- Completed sales, payments, stock movements, and audit events are append-only.
  Corrections use reversals or compensating entries, not destructive edits.
- Every schema change requires a migration.
- Do not add cloud dependencies to an offline workflow.

## Security and privacy

- Give every employee an individual account; shared accounts are prohibited.
- Hash passwords with Argon2id and never log passwords or session secrets.
- Deactivate users instead of deleting them.
- Treat patient and prescription information as sensitive.
- Record privileged actions and failed authorization attempts in the audit log.
- Require a reason for prescription overrides, returns, voids, and stock
  adjustments.
- Never expose secrets in source control, logs, fixtures, or screenshots.

## Quality requirements

- Add automated tests for new business rules and permission boundaries.
- Test successful, rejected, and concurrent paths for stock and payments.
- Run formatting, linting, type checking, backend tests, and frontend tests before
  declaring a task complete.
- Keep documentation synchronized with behavior.
- Do not claim completion without reporting which verification commands ran.
- Preserve unrelated user changes and avoid destructive Git operations.

## Scope discipline

The three-week MVP excludes tax calculation, Amharic
localization, cloud synchronization, multiple branches, insurance processing,
accounting integrations, and mobile apps. Do not add deferred features without an
explicit scope decision.
