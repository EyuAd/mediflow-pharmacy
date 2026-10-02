"""Read-only reconciliation of the supplied master workbook; no stock writes."""
import json
import sys
from decimal import Decimal
from collections import Counter
import openpyxl

book = openpyxl.load_workbook(sys.argv[1], read_only=True, data_only=True)
sheet = book['All Medicines']
issues = Counter()
invoices = Counter()
line_sum = Decimal('0')
for row in sheet.iter_rows(min_row=2, values_only=True):
    if not any(value is not None for value in row):
        continue
    _, invoice, _, _, _, _, description, batch, expiry, unit, quantity, price, total, notes = row
    invoices[str(invoice)] += 1
    if batch is None or str(batch).strip() == '': issues['missing_batch'] += 1
    if isinstance(batch, (int, float)): issues['numeric_batch_needs_identifier_review'] += 1
    if expiry is None: issues['missing_expiry'] += 1
    elif isinstance(expiry, str) and len(expiry.strip()) == 7: issues['month_year_expiry_requires_full_date'] += 1
    if not unit: issues['missing_supplier_unit'] += 1
    if 'unclear' in str(description).lower() or 'illegible' in str(notes).lower(): issues['unclear_description'] += 1
    try:
        computed = Decimal(str(quantity)) * Decimal(str(price))
        if total is None: issues['missing_cached_line_total'] += 1
        elif abs(computed - Decimal(str(total))) > Decimal('0.01'): issues['quantity_price_total_mismatch'] += 1
        line_sum += computed
    except Exception:
        issues['invalid_quantity_or_price'] += 1
print(json.dumps({'source_rows': sum(invoices.values()), 'invoice_count': len(invoices), 'max_lines_per_invoice': max(invoices.values()), 'computed_line_total_ETB': str(line_sum), 'issues': dict(issues)}, indent=2))
