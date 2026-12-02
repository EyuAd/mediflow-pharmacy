# Cosmetics

Cosmetics share the existing purchase, batch, stock, sales, payment and return
workflow. The pharmacist prepares the cart and submits it to the cashier queue.
The same pharmacist can receive payment and print the receipt on one PC without
switching roles. Cashiers cannot prepare or submit carts, including cosmetic-only carts. Mixed
medicine and cosmetics receipts are supported. Cash sales do not require a
patient or prescription. Customer credit still requires an identified customer.

Administrators use **Cosmetics** to create products with a category, product name,
form and selling unit. Brand, size, shade and barcode are optional. Cosmetics
cannot require a prescription, including through direct API requests. Product
type cannot be changed through catalogue updates, preserving historical report
classification. Existing catalogue entries migrate as medicines.

The pharmacist can select **Cosmetics** in the dispensing search and search by
name, brand, size, shade, barcode or batch number. Cosmetic shade/size variants
should be distinct catalogue products with distinct names and barcodes.

Financial reports include gross sales, completed returns and net revenue by
product section. Mixed receipts are split by sale lines rather than counted twice.
Returns are reported in the period when the return completed, even if the original
sale occurred earlier. The breakdown is printable and available as a CSV export.
The overall stock and financial reports include both product types.

## Current limits

Batch number and expiry date remain mandatory for all stock receipts. Products
marked only with a period-after-opening symbol or with no expiry need a separate
non-expiring stock design; do not enter an invented expiry to bypass validation.
Quantities and prices must use the catalogue selling unit, not an unconverted pack.
Categories are shared across the two sections. Patient/prescription screens remain
available for mixed medicine carts but are not required for cosmetic-only cash sales.

## Deployment

The `CosmeticsCatalogue` migration adds product type, brand, size and shade without
deleting or replacing existing stock. Back up the database before applying the
normal server update. Source changes do not automatically update the installed
Windows service.
