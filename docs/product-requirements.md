# Product Requirements

## Objective

Deliver a reliable pilot system within three weeks that manages medicines,
inventory, dispensing, payments, and administrative reporting without requiring
internet access.

## Users

- **Administrator:** manages users, configuration, purchasing, inventory controls,
  financial reports, audit history, backups, and restoration.
- **Pharmacist:** prepares sales, optionally records patient and prescription
  information, performs documented prescription-warning overrides, receives sale
  payments and credit repayments, prints receipts, and executes approved refunds.
- **Cashier (optional):** receives payment for pharmacist-submitted sales, prints
  receipts, collects credit repayments and executes approved refunds. A cashier
  cannot prepare sales, edit a submitted sale or approve a return.

One Windows PC may host the database, application and browser. A pharmacist can
complete dispensing and payment with one login. Administrator-only functions
remain separate; additional LAN workstations are optional.

## MVP capabilities

1. Local authentication and user management.
2. Role-based permissions for administrator, pharmacist, and cashier.
3. Medicines, categories, dosage forms, strengths, and selling units.
4. Suppliers, purchases, purchase items, batches, and expiry dates.
5. Stock ledger, stock balances, expiry warnings, and low-stock warnings.
6. Optional patient and prescription records.
7. Prescription-required warning with pharmacist override and mandatory reason.
8. Pending-sale workflow supporting pharmacist payment or a separate cashier.
9. Cash, card, bank transfer, mobile payment, customer credit, and split payments.
10. Printable receipts.
11. Returns and controlled stock adjustments with reasons.
12. Administrative sales, revenue, collection, profit-estimate, stock, and expiry
    reports with print/PDF support.
13. Audit logging.
14. Automated backup and tested restoration.

## Core sale workflow

1. Pharmacist creates a draft sale.
2. Pharmacist selects medicines and quantities.
3. The application allocates stock from eligible batches using FEFO (first expiry,
   first out), while allowing an authorized documented correction.
4. Patient and prescription details may be added but are optional in the MVP.
5. Missing prescription information produces a warning for medicines configured as
   prescription-required.
6. A pharmacist may override the warning only after entering a reason.
7. Pharmacist submits the sale for payment; submitted clinical and item details
   become locked.
8. The same pharmacist or a separate cashier records one or more payments in
   Cashier queue.
9. The server completes payment, stock deduction, receipt numbering, and audit
   events in one transaction.
10. The employee prints the receipt.

## Financial definitions

- **Gross sales:** total item selling value before discounts and returns.
- **Net revenue:** gross sales minus discounts and returns, excluding deferred tax
  logic until tax requirements are approved.
- **Cash collected:** payments actually received, separated by payment method.
- **Outstanding credit:** completed credit sales less customer repayments.
- **Estimated cost of goods sold:** quantity sold multiplied by the batch unit-cost
  snapshot recorded on each sale item.
- **Estimated gross profit:** net revenue minus estimated cost of goods sold.

## Acceptance criteria for the pilot

- All three roles can complete their authorized workflows and are rejected from
  prohibited workflows.
- One pharmacist can dispense, receive payment and print on one PC without
  switching roles; optional extra users cannot oversell stock.
- The system works while internet access is disconnected.
- A submitted sale cannot be altered by a cashier.
- Completing or reversing a sale produces traceable financial and stock records.
- Revenue reports reconcile to completed sales, returns, discounts, and payments.
- A backup can be restored to a clean test installation successfully.
- The application can be installed and used on one Windows PC or the client's
  private local network.

## Deferred scope

- Barcode scanners and barcode catalogue integration.
- Tax computation and statutory tax reports.
- Amharic localization.
- Multi-branch and cloud synchronization.
- Insurance claims and electronic prescribing integrations.
- Accounting-system integrations.
- Mobile applications and remote internet access.

