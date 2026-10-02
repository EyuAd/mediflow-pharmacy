# Barcode scanning

MediFlow supports corded or wireless scanners that operate as a Windows USB HID
keyboard. No manufacturer SDK, driver, cloud service, or internet connection is
required. Configure the scanner to append Enter after each scan.

## Set up a medicine

1. Open **Catalogue** as an administrator.
2. Add a new medicine or select **Edit** beside an existing medicine.
3. Select the Barcode field and scan the medicine package.
4. Save the medicine.

Barcodes are optional but must be unique when provided. MediFlow accepts 4 to
128 printable characters. A package size with a different barcode should be a
separate catalogue entry when it has a different selling unit or price.

## Dispensing

Select **Scan medicine barcode** in the pharmacist workspace and scan the
package. The medicine is added with quantity one. Scanning it again increases
the quantity. An unknown or inactive barcode produces a warning; an
administrator must assign it in the catalogue before it can be scanned into a
sale. Manual medicine selection remains available.

Use **Find a medicine** to type a brand or generic name, strength, batch number,
or barcode. Matching is case-insensitive and accepts part of a name or number.
Results show batch numbers, expiry dates and quantities on hand, including expired
and depleted batches with labels. Stock on hand includes reserved stock. Select
**Add to sale** to add one unit, or increase the existing line by one.
Batch searches identify the medicine; they do not select a particular batch for
dispensing. Submission still reserves unexpired stock by earliest expiry, and
the server checks availability. Results are limited to 20 medicines at a time;
refine the search to find additional matches.

## Receiving purchases

Select **Scan received medicine** on the Purchases screen. Scanning identifies
the catalogue medicine and adds a purchase line. Product barcodes do not
normally identify MediFlow's stock batch, so staff must still enter the batch
number, expiry date, quantity, unit cost, and selling price.

## Validation and auditing

The database enforces barcode uniqueness even if two users try to assign the
same barcode at the same time. Assigning, changing, or removing a barcode is
recorded in the audit log without copying the barcode into the audit reason.
