# Client handover status

**MediFlow is the confirmed product name.** Legal pharmacy/address, phone and
receipt details are still pending. Confirm these separately from the software
brand. Tax calculation remains outside this release; printed sales receipts
must not be represented as an approved fiscal/tax integration.

## Included in this release

- Medicines and cosmetics share stock, batches, pharmacist preparation, cashier
  payment, returns and reports. Cashiers cannot bypass the pharmacist queue.
- One PC can run the database, application and browser. Pharmacists can receive
  payments, print receipts, collect credit and execute approved refunds with the
  same account used for dispensing. Return approval and other administrator
  functions stay restricted; a separate Cashier role remains optional.
- Admin current-stock report: medicine/cosmetic/all filters, product/batch search,
  on-hand/reserved/available quantities, expiry, prices, cost and retail values,
  zero-stock option, CSV and landscape print/Save as PDF.
- Every authenticated request validates the session. Deactivation and password
  reset revoke existing sessions; reactivation does not revive them. Current
  permissions are refreshed. Recovery also retires old cookie keys.
- HTTPS installer/migration, workstation certificate trust, Secure/HttpOnly/Strict
  cookies, protected cookie keys and Private local-subnet firewall.
- Fresh client database by default. No demo database, credentials, patient files
  or database backups are bundled.
- Verified daily backups, transactional recovery with safety backup, automatic
  Windows service startup/recovery and read-only server verification.
- Offline .xlsx supplier import, column mapping, review, draft duplicate-line
  checks and required invoice reference. Import creates a draft, not automatic
  stock receipt. Check purchase history: persistent invoice deduplication is not
  implemented. OCR removed.

## Local verification versus client acceptance

Automated tests cover role boundaries, session revocation, stock/financial
reconciliation, concurrent reservations/payments, returns, migrations and backup
restoration using disposable PostgreSQL. Browser checks cover offline Excel
reading and stock-report printing.

These do **not** certify the client's computers, LAN, certificate deployment,
scanner, printer, reboot behavior or staff acceptance. Client hardware details
and access have not been supplied. Complete HANDOVER.md and CLIENT-ACCEPTANCE.md
before real patient data or live trading.

## Supplied master workbook

Read-only audit of Medicine_Invoices_Master.xlsx found 278 source rows across
15 invoice groups, with quantity × unit-price totals of **336,675.19 ETB** where
numeric values are present. This checks source-file arithmetic, not validated
opening stock. The workbook was transcribed from photos. Issues overlap:

- 215 rows have month/year expiry only, not a complete date.
- 59 lack a batch; 60 lack expiry.
- 27 lack a supplier unit; 2 have invalid/missing quantity or price.
- At least 1 description is marked unclear.

Do not guess expiry days or treat supplier codes as package barcodes. Get
corrected values, review units per pack and cost/selling price, and import one
invoice at a time. The largest group has 49 lines; the importer supports at most
100 selected lines per purchase. Missing required values stay blocked until
corrected. The original workbook is preserved and not bundled into the release.
