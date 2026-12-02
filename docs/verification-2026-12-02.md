# Verification - 2 December 2026

## One-PC dispensing and payment

Pharmacists retain their clinical/dispensing permissions and gain
`payments.receive` and `returns.execute`. The separate Cashier role remains
available. Administrator-only purchases, stock adjustments, return approvals,
reports, employees, audit and backup controls remain restricted.

The permission migration upgrades existing accounts without changing passwords,
roles or stock. Its rollback removes only the two new pharmacist grants. A
pharmacist prepares a sale, chooses Continue to payment, receives payment in
Cashier queue and prints the receipt with the same login. PostgreSQL, the
application and browser can run on the same Windows PC.

## Local verification

| Command/check | Result |
| --- | --- |
| `dotnet format --verify-no-changes --no-restore` | Passed after normalizing generated migration formatting. |
| `dotnet test --no-restore -m:1 -p:UseSharedCompilation=false` | 36 domain and 59 API tests passed; 13 PostgreSQL tests skipped in this ordinary run. |
| `scripts/test-database-workflows.ps1` | All 13 isolated PostgreSQL tests passed, including upgrade/rollback/reapply and same-login dispensing, payment, receipt, credit repayment, approved refund, stock and audit attribution. |
| `npm run lint` / `npm run format:check` | Passed. |
| `node node_modules/vitest/vitest.mjs run --maxWorkers=1 --testTimeout=15000` | All 58 frontend tests passed, including pharmacist navigation and successful/rejected payment handoff. |
| `npm run build` | TypeScript and Vite production build passed. |
| Windows PowerShell 5.1 parser | Deployment and release-test scripts passed parsing. |
| `git diff --check` / secret-pattern scan | Passed; no secret-pattern matches. |
| Updated operations PDF | All 12 rendered pages visually reviewed. |

The packaged production server check is `scripts/test-release-https.ps1`; it
includes combined pharmacist/cashier access and administrator-only boundaries.
The publisher creates release `2026.12.02`, includes the permission migration,
and keeps the PDF separate from the deployment ZIP.

No installed database or Windows service was changed by these checks. Apply the
new release with the normal installer/updater before expecting the new
permissions in an installed app, then refresh the browser. The client PC's
physical printer/scanner, reboot and recovery acceptance remain on-site checks.
