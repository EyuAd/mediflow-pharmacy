# Client acceptance and delivery checks

Use synthetic medicines and customers in a test installation. Record tester,
date, expected result, actual result and any defect. Client sign-off is required.

## Automated verification

Run `dotnet test`, frontend `npm run format:check`, `npm run lint`, `npm run test`,
and `npm run build`. Run `scripts/test-database-workflows.ps1` for PostgreSQL
tests; these intentionally skip in the ordinary suite without a disposable server.

The script starts a temporary PostgreSQL 18 cluster on a random loopback port with
synthetic data. It does not connect to the pharmacy database. Tests cover migrations,
reservation release, ownership, competing sales/payments, duplicate and excessive
repayments, reconciliation and restore into a fresh database. The cluster is stopped
afterwards. Ignored test artifacts remain for diagnosis. Trust authentication is
only for this temporary test instance, never the pharmacy server.

## Checks requiring client hardware and staff

1. On the client's one PC, sign in as a pharmacist, prepare/submit a sale,
   open Cashier queue, receive payment and print with the same login. Verify credit
   repayments and executing an administrator-approved refund. Confirm admin-only
   functions stay restricted. Test the optional separate Cashier role if used.
   Disconnect internet; retain LAN only if extra workstations are connected.
2. Receive 10 units and reserve all 10 in a sale. A competing sale must fail.
   Cancel the first sale with a reason. Its stock must become available and the
   cashier queue must update. Cashiers and other pharmacists cannot cancel it;
   its preparing pharmacist and administrator can. Completed sales cannot cancel.
3. Attempt payment for the same sale from two sessions (separate browser profiles
   on one PC are sufficient). Confirm exactly one
   payment, numbered receipt and stock deduction. Refresh during submission and
   verify there are no duplicated payments.
4. Sell on credit to an identified customer. Receive a partial repayment and then
   the balance. Print/reprint repayment receipts. Debt must reach zero, collections
   must increase, and sales revenue must not increase again.
5. Approve and execute returns. Credit reductions cannot exceed unpaid credit;
   money refunds cannot exceed collections less previous money refunds. A return
   currently uses one refund method. Returns needing both a debt reduction and a
   money refund need review; split-method refunds are not supported.
6. Reconcile stock, revenue, collections, outstanding credit and profit against
   written control totals. Open report and credit CSV exports. Print current stock
   for medicines/cosmetics; verify reservations, valuation and zero-stock inclusion.
7. Check expiry alerts at expired, 0/30/31/60/61/90/91 days. Zero-stock batches must
   not appear in dashboard alerts.
8. Print sale and repayment receipts on the actual printer/paper width. Check
   wrapping, margins, clipping, totals and legibility.
9. Restart the Windows server while idle. Its service must start automatically and
   the local browser and any extra workstations reconnect. Check daily-backup catch-up after downtime. A restart
   test does not prove abrupt power-loss recovery; use the agreed UPS.
10. Create/verify a backup, copy it to secondary storage, and restore to a clean test
    server. Verify logins, balances, repayments, receipts, stock and reports.
    Checksum verification alone is not a restore drill.
11. Deactivate a signed-in employee or reset their password. The next request must
    return to sign-in; reactivation must not revive the old cookie. Repeat after
    restoring an older backup with the packaged script (which retires cookie keys).

## Handover

- Confirm pharmacy name/address/phone, receipt printer, LAN and Windows versions.
- Record backup destination, storage monitoring responsibility, retention,
  secondary-copy practice, account recovery and staff training.
- Automatic backups retain all files. Monitor disk space and archive copies safely.
- Obtain owner/administrator and pharmacist sign-off, plus the cashier if that role
  is used. Tax and other deferred scope remain
  deferred. Resolve failed checks before live use.

Automated concurrency tests use separate connections on this development machine;
they do not certify the client's LAN, printer, Windows service or staff acceptance.
