# Three-Week Implementation Plan

The plan assumes one full-time developer, frozen MVP scope, timely access to the
target Windows/network environment, and daily verification. A pilot is feasible;
full production hardening and every regulatory edge case are not promised within
three weeks.

## Week 1: Foundation and catalogue

### Days 1-2

- Review and approve planning documents.
- Scaffold backend, frontend, tests, and local development configuration.
- Establish CI-quality commands, migrations, logging, error handling, and health
  checks.
- Create the initial database migration.

### Days 3-4

- Implement authentication, sessions, password hashing, lockout, users, roles, and
  permission enforcement.
- Add authorization integration tests.

### Days 5-7

- Implement medicines, categories, dosage forms, units, and catalogue search.
- Implement suppliers, purchases, batches, and initial inventory ledger.
- Demonstrate a complete stock-receipt workflow.

## Week 2: Dispensing and payments

### Days 8-9

- Implement patient and prescription records.
- Implement prescription-required warnings and documented pharmacist override.

### Days 10-12

- Implement draft/submitted sale states, FEFO allocation, concurrent stock safety,
  and pharmacist-to-cashier handoff.
- Implement print-ready receipt numbering and layouts.

### Days 13-14

- Implement cash, card, transfer, mobile, credit, and split payments.
- Implement customer ledger, returns, and controlled stock adjustments.
- Reconcile stock and payment ledgers through integration tests.

## Week 3: Reports, recovery, and delivery

### Days 15-16

- Implement administrative revenue, collection, payment-method, credit, profit
  estimate, stock, low-stock, and expiry reports.
- Add PDF/print views and report reconciliation tests.

### Day 17

- Implement audit views, scheduled backup, manual backup, and guarded restoration.
- Perform the first clean restoration drill.

### Days 18-19

- Execute security, concurrency, usability, and multi-workstation tests.
- Fix release-blocking defects; do not add features.

### Days 20-21

- Install on the target network, configure printers/backups, seed administrator,
  train users, run acceptance scripts, and document handover.
- Capture deferred improvements in a version-two backlog.

## Definition of done for each slice

- Acceptance criteria are documented.
- Database migration and backend authorization are included where relevant.
- UI includes loading, empty, success, and failure states.
- Automated tests cover business and permission rules.
- Relevant documentation is updated.
- Formatting, linting, type checking, and tests pass.
- Work is committed as a reviewable Git change.

