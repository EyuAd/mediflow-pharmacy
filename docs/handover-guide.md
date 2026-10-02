# MediFlow handover

The release is for installation and acceptance testing. These checks require the
actual client site. Record tester/date, expected/actual result and defects, never
passwords. The confirmed software name is MediFlow; legal pharmacy receipt details
and deferred tax scope must be agreed separately.

## Deployment

Record server name/fixed IP, Windows version, LAN/router/UPS, scanner model and
receipt printer model/paper width. Dell or HP is fine, but a manufacturer does not
identify those settings. Two computers are sufficient if one is also the server.

Install on the different client computer following README.md. Use the new
mediflow_production database, not the developer's demo database. Save credentials
in a password manager. Complete ClientSetup on each Windows user/workstation and
compare certificate thumbprints through a trusted channel. HTTPS must open without
warnings. Run Verify-MediFlowServer.ps1. No internet forwarding, guest Wi-Fi or
workstation PostgreSQL connections. Check workstation HTTPS, not only localhost.

## Test workflow and hardware in a separate test installation

- Disconnect internet while retaining LAN. Test all roles with individual accounts.
  Deactivate a signed-in employee: the next request must return to sign-in.
  Reactivation must not revive that cookie. Repeat password reset. Idle screens
  do not instantly vanish: revocation takes effect on the next server request.
- Test USB keyboard-mode scanning with Enter suffix, known/unknown codes, leading
  zeros and medicine/cosmetic products. Also test typed name and batch searches.
  Standard package barcodes identify products, not necessarily individual batches.
- Confirm supplier units per pack, selling units and cost conversion. Never count
  boxes as tablets. Check every batch, complete expiry date, quantity and price.
- Pharmacist sends a mixed sale to cashier. Cashier takes payment and prints.
  Stock decreases once; refresh/retry must not duplicate payment. Test competing
  reservations, cancellation and an approved return.
- Print/reprint on the real receipt printer. Verify paper width, margins, wrapping,
  ETB totals, receipt number and customer footer.
- Reports → Current stock: check medicine/cosmetic filters, reservations, available
  quantities, valuation, CSV and A4 landscape print/Save as PDF. Reconcile known
  stock/cost totals. Potential retail value is not revenue or net profit.

Use CLIENT-ACCEPTANCE.md for full expiry/credit/concurrency checks. Do not leave
practice records in the live database.

## Recovery and startup

Create/verify a backup, keep its dump and JSON manifest, and copy to encrypted
secondary storage. Restore on a separate test server following BACKUP-RECOVERY.md;
compare users, last receipt, stock, revenue, returns and debt to control totals.
Test invalid-checksum rejection, safety backup and old-session rejection.

Reboot the idle client server. Observe automatic PostgreSQL/MediFlow startup and
both workstations reconnecting. Verify backup catch-up. Assign backup ownership,
retention, disk monitoring and monthly restore drills. Same-disk backups do not
protect against disk failure.

## Opening stock and approval

Run Verify-MediFlowServer.ps1 -ExpectClean before real catalogue/stock setup.
Correct the supplied Excel gaps in RELEASE-READINESS.md. Import one real invoice,
review every row, receive once and reconcile quantity × cost, stock valuation and
invoice totals. Review catalogue matches manually and create unmapped products.

Train all roles and provide update/account-recovery instructions. Unresolved
hardware, security, backup or financial-total defects block live operation.

| Check | Tester/date | Actual result | Pass/fail |
| --- | --- | --- | --- |
| Trusted HTTPS on both client computers | | | |
| Offline LAN, roles and session revocation | | | |
| Scanner and pharmacist → cashier → receipt | | | |
| Excel invoice, quantities, prices and reports | | | |
| Backup restored on test server | | | |
| Windows reboot and backup catch-up | | | |
| Clean live database and staff training | | | |
| Client approval for live use | | | |
