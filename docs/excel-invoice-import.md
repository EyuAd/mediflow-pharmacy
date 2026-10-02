# Excel invoice import

Purchases → Import an Excel invoice reads supplier .xlsx files locally, without
internet, Microsoft Excel being installed, or AI fees. Photo OCR has been removed.
Legacy .xls, macro-enabled and password-protected workbooks are not supported;
ask the supplier to save an unprotected .xlsx copy containing actual cell data.

1. Select the file and worksheet. Choose the header row and last item row to
   exclude introductory text and invoice totals. The first 12 rows are shown.
2. Match description, batch, expiry, quantity and unit cost columns. Selling price,
   supplier unit and subtotal are optional columns. Check suggested mappings.
3. Select day/month/year or month/day/year for text dates. Real Excel dates and
   YYYY-MM-DD work automatically. Dates must be Gregorian with a complete day,
   month and year; missing dates are never invented.
4. Preview, select the active catalogue medicine for each row, verify strength,
   batch and expiry, convert packs to selling units, and enter selling prices.
   Missing products must be added in Medicines or Cosmetics first. Review every row.
5. Confirm the selection and add the reviewed rows to the purchase. Existing
   manual lines remain. Select the supplier and enter the invoice reference.
6. Receive stock through the normal purchase workflow. Opening or previewing a
   spreadsheet does not write to the database.

## Source values and limits

- Ask suppliers to store batch identifiers as Text, especially leading zeros.
  Custom numeric display padding is not reconstructed. Numeric batches carry a
  warning in their original row text; staff must verify the identifier.
- Decimal point notation is used for quantities and ETB prices. Missing/invalid
  fields remain visible for correction. No rounding or currency conversion is
  performed during mapping. Price precision is at most two decimal places.
- Formulas are not executed. Only saved calculated results are read. Recalculate
  and save in Excel before importing. Missing formula results require correction.
- Limits: 5 MB, 20 worksheets, 2,000 rows per sheet, 64 columns, 2,000 characters
  per cell, 100 items per purchase including manual lines, and a 30-second read timeout.
- Blank rows are skipped. Other rows, including totals or notes, are retained for
  explicit review/removal. Hidden worksheet rows may be included: review the range.
- Duplicate medicine/batch lines in a draft are rejected. Repeating the same
  preview is blocked while the importer is open. These are not persistent invoice
  deduplication guarantees; check purchase history before receiving an invoice.

## Verification

Run frontend unit tests, lint, formatting and build, plus `npm run test:excel` for
the real-browser offline upload/review test. The supplied master workbook's
month/year expiries, missing batches/dates/units and uncertain values need correction;
see RELEASE-READINESS.md. Suggested mappings now recognize its headers, but do
not invent missing expiry days or approve catalogue matches. Select one invoice
group at a time and check purchase history before receiving it.
