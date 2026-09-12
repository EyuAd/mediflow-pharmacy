# Database Design

## Design principles

- Use UUID or another non-guessable stable identifier for externally exposed IDs.
- Store money as integer minor units and currency code.
- Store timestamps in UTC.
- Use optimistic concurrency tokens where editing conflicts are possible.
- Use append-only ledgers for inventory, payments, and auditing.
- Snapshot medicine descriptions, prices, batch costs, and relevant configuration on
  completed transaction lines so historical reports do not change later.

## Core entity groups

### Identity

- `users`: username, name, password hash, role, active status, lockout state.
- `roles`, `permissions`, `role_permissions`.
- `sessions`: server-side session records and expiry.

### Catalogue and purchasing

- `medicine_categories`.
- `medicines`: name, generic name, strength, dosage form, selling unit,
  prescription-required flag, reorder level, active status.
- `suppliers`.
- `purchases` and `purchase_items`.
- `batches`: medicine, batch number, expiry date, received quantity, unit cost,
  selling price, supplier/purchase reference.

### Inventory

- `stock_movements`: immutable receipts, sales, returns, expiries, damage,
  corrections, and reversals.
- `stock_adjustments`: reason, authorization, and supporting notes.
- Current balance is derived from movements or maintained as a transactionally
  consistent projection that can be reconciled to the ledger.

### Patients and prescriptions

- `patients`: optional name, phone, sex, date of birth or stated age.
- `prescriptions`: optional prescription number/date, prescriber, institution,
  notes, and patient reference.
- `prescription_items`: medicine, dosage, frequency, duration, and instructions.
- `prescription_overrides`: pharmacist, medicine/sale, reason, and timestamp.

All patient and prescription fields are optional for the MVP, but an override
reason is mandatory when bypassing a prescription-required warning.

### Sales and payments

- `sales`: status, pharmacist, cashier, patient/prescription references, totals,
  receipt number, timestamps, and concurrency token.
- `sale_items`: medicine and batch snapshots, quantity, unit price, discount,
  unit-cost snapshot, and totals.
- `payments`: method, amount, reference, received-by user, and timestamp.
- `customers` and `customer_ledger_entries` for credit sales and repayments.
- `returns` and `return_items`, linked to original sale items when possible.

Suggested sale states:

```text
DRAFT -> SUBMITTED -> COMPLETED
   |         |
   +------> CANCELLED
COMPLETED -> PARTIALLY_RETURNED / RETURNED (through return records)
```

### Operations

- `audit_events`: actor, action, entity, before/after metadata, reason, workstation,
  timestamp, and correlation ID.
- `system_settings`: pharmacy identity, currency, numbering sequences, and report
  settings. Tax rate begins at zero but is represented in transaction snapshots.
- `backup_runs` and `restore_runs`: status, file, checksum, initiator, and result.

## Critical constraints

- Usernames and receipt numbers are unique.
- Quantities and monetary amounts have explicit domain validation.
- A completed sale requires payments to satisfy the configured payment rule.
- Customer identity is required for customer-credit amounts.
- A return cannot exceed the quantity eligible from the original sale.
- Expired batches cannot be allocated to new sales.
- Completing a sale and inserting its stock/payment/audit records is one database
  transaction.

