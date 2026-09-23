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

## Receiving purchases

Select **Scan received medicine** on the Purchases screen. Scanning identifies
the catalogue medicine and adds a purchase line. Product barcodes do not
normally identify MediFlow's stock batch, so staff must still enter the batch
number, expiry date, quantity, unit cost, and selling price.

## Validation and auditing

The database enforces barcode uniqueness even if two users try to assign the
same barcode at the same time. Assigning, changing, or removing a barcode is
recorded in the audit log without copying the barcode into the audit reason.
