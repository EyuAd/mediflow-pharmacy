# Decisions and Open Questions

## Confirmed decisions

- Product name: MediFlow.
- Single pharmacy; one Windows PC can host the whole system. Extra LAN
  workstations and simultaneous users remain optional.
- English-only MVP.
- Roles: administrator, pharmacist with cashier duties, and optional payment-only
  cashier.
- Offline means no internet dependency; a local LAN and server are permitted.
- Browser-based workstations with ASP.NET Core and PostgreSQL on a local server.
- PostgreSQL, MediFlow and the browser can run on the same pharmacy PC.
- Patient and prescription fields are available but optional.
- Pharmacist may override a prescription warning with a mandatory reason.
- Pharmacist can receive sale payments and credit repayments, print receipts and
  execute administrator-approved refunds with the same login used for dispensing.
- Cashier receives payment and prints; cashier cannot edit submitted sale contents.
- Manual medicine entry; no barcode scanner in the MVP.
- Cash, card, bank transfer, mobile payment, customer credit, and split payment.
- Tax logic deferred; configuration starts at zero and transaction schema preserves
  a future tax snapshot.
- Administrative financial reports can be viewed, printed, and exported to PDF.

## Assumptions requiring client validation

- Currency is ETB and amounts are normally displayed with two decimal places.
- FEFO is the default batch-allocation policy.
- Browser printing is adequate for the initial receipt printer.
- Returns require an administrator's approval and retain links to original sales.
- Cashiers can execute an approved return but cannot approve one.
- Credit sales require an identified customer.
- A suitable Windows PC and UPS can be obtained before deployment.

## Open questions before implementation

1. Exact Windows versions on server and workstations.
2. Receipt printer make, model, and paper width (58 mm, 80 mm, or A4 only).
3. Pharmacy legal name, address, phone, currency presentation, and receipt fields.
4. Required receipt numbering format.
5. Whether discounts are allowed and which roles may apply or approve them.
6. Whether selling below cost needs a warning or hard block.
7. Return window and rules for opened, damaged, expired, or prescription medicines.
8. Credit limits, due dates, partial repayments, and who may authorize credit.
9. Definition and threshold for low-stock warnings.
10. Expiry warning windows, for example 30/60/90 days.
11. Whether purchase costs and profit should be hidden from pharmacists and
    cashiers in every screen, export, and printout.
12. Required backup destination, retention, encryption custody, and recovery
    targets.
13. Applicable Ethiopian regulatory, privacy, retention, and report requirements
    confirmed by the client or qualified adviser.

