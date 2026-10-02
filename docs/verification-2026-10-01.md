# Verification — 1 October 2026

Local software checks, not client acceptance:

| Command/check | Result |
| --- | --- |
| dotnet test --no-restore -m:1 -p:UseSharedCompilation=false | 36 domain + 51 API tests passed. 11 database tests intentionally skipped here. |
| scripts/test-database-workflows.ps1 | All 11 isolated PostgreSQL tests passed, including reservations/concurrency, report reconciliation, revocation and clean-database restoration. |
| dotnet format --verify-no-changes --no-restore | Passed. |
| npm run lint / npm run format:check | Passed. |
| node node_modules/vitest/vitest.mjs run --maxWorkers=1 --testTimeout=15000 | 55 frontend tests passed on the final SVG revision. Direct Node invocation and Windows subprocess permissions were required; earlier npm-forwarded retries timed out. |
| npm run build | TypeScript and Vite production build passed. |
| npm run test:excel | Real XLSX upload/review passed in Edge with no external traffic or automatic stock writes. |
| npm run test:stock-report | 70 rows, CSV, filters and print-to-PDF passed in Edge. PDF inspection confirmed landscape A4, repeated table headers and every row. |
| npm run test:table-layout | Medicines, cosmetics and backups passed at six viewport widths from 390 to 1920px. Actions, badges, file sizes, checksums and time labels stay on one line; narrow tables scroll internally without page overflow. Screenshots inspected. |
| scripts/test-release-https.ps1 | Actual self-contained server and disposable PostgreSQL passed pinned HTTPS, secure cookies, role boundary, deactivation/reactivation, password recovery and plain-HTTP rejection. An older backup restored transactionally, the server restarted and old cookies remained rejected after retiring session keys. |
| Windows PowerShell 5.1 parser / git diff --check | Passed (Git line-ending notices are informational). |

The PDF skill review caught and corrected the original portrait pagination.
Read-only spreadsheet review identified incomplete supplier values; no source
workbook or current pharmacy database was changed. A temporary test certificate
and database processes were removed/stopped; ignored diagnostic files remain.
The prior deployment ZIP was preserved before replacement.

Not performed: installation/trust on the client's different Windows PC, real
scanner and printer, simultaneous client-LAN users, observed Windows reboot,
client-server restore drill or staff sign-off. See docs/handover-guide.md. The existing local
installed service/demo database were not replaced by these release tests.

Subsequent local installation: the existing development/demo installation was
updated with the security release, followed by the table-layout correction.
This does not replace the client's on-site acceptance checks.

## Handover distribution

The separate 12-page PDF covers prerequisites, server and workstation setup,
accounts, Excel imports, daily operations, backups, restoration, updates,
troubleshooting and client sign-off. Every rendered page was visually reviewed.
Its editable source and reproducible builder are included in the repository.

The distribution script excludes development/local configuration, debug symbols,
source files, databases, credentials, sample spreadsheets and the separate PDF.
It records the release ID and Git revision and creates a ZIP checksum. The
self-contained .NET runtime remains included; PostgreSQL must be installed
separately. Update safety backups now include the matching restore manifest.

The frontend (55), domain (36), API (51) and isolated PostgreSQL (11) checks were
rerun for handover, along with formatting and Windows PowerShell 5.1 parsing.
The first PostgreSQL test attempt stopped during NuGet vulnerability-data lookup
because the external service was unavailable; the normal retry passed all 11
tests without disabling auditing. No client or development database was modified.
