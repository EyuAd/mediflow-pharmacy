# Roles and Permissions

The Pharmacist role includes cashier duties. One employee can prepare a sale,
open Cashier queue, receive payment and print the receipt with the same login on
one PC. The separate Cashier role remains available for payment-only employees.

Legend: **Allow** means enabled by default. **Own** limits access to records created
or handled by that user. **Deny** means the server rejects the action.

| Capability | Admin | Pharmacist | Cashier |
|---|---:|---:|---:|
| Sign in and change own password | Allow | Allow | Allow |
| Create, deactivate, or reset users | Allow | Deny | Deny |
| Assign roles | Allow | Deny | Deny |
| Manage medicines and categories | Allow | Deny | Deny |
| View medicine catalogue and stock | Allow | Allow | Allow |
| Manage suppliers and purchases | Allow | Deny | Deny |
| Create patient/prescription details | Allow | Allow | Deny |
| Create and edit draft sales | Allow | Allow | Deny |
| Submit sale to cashier | Allow | Allow | Deny |
| Cancel unpaid sale with reason | Allow | Own | Deny |
| Receive credit repayment and print its receipt | Allow | Allow | Allow |
| View credit balances and repayment history/CSV | Allow | Allow | Allow |
| Override prescription warning | Allow | Allow + reason | Deny |
| Edit a submitted sale | Deny; cancel/recreate | Deny; cancel/recreate | Deny |
| Receive payment for submitted sale | Allow | Allow | Allow |
| Print/reprint receipt | Allow | Allow | Allow |
| Approve return | Allow | Deny | Deny |
| Execute approved return | Allow | Allow | Allow |
| Adjust stock | Allow + reason | Deny | Deny |
| View own activity/shift summary | Allow | Own | Own |
| View revenue and profit reports | Allow | Deny | Deny |
| View audit log | Allow | Deny | Deny |
| Create backup | Allow | Deny | Deny |
| Restore backup | Allow + re-authentication | Deny | Deny |
| Configure system settings | Allow | Deny | Deny |

## Permission design

Roles are collections of granular permission codes such as:

- `users.manage`
- `catalogue.manage`
- `purchases.manage`
- `stock.view`
- `stock.adjust`
- `patients.manage`
- `prescriptions.manage`
- `sales.prepare`
- `sales.submit`
- `prescriptions.override_warning`
- `payments.receive`
- `returns.approve`
- `returns.execute`
- `reports.financial.view`
- `audit.view`
- `backup.create`
- `backup.restore`

Backend endpoints and application services must enforce permission codes. The UI
may hide unavailable controls but hiding a control is not authorization.

Pharmacists receive `payments.receive` and `returns.execute` in addition to their
clinical and dispensing permissions. Purchases, stock adjustments, return
approval, financial reports, employee management, audit and backups remain
administrator-only. The permission migration applies to existing pharmacist
accounts as well as new installations.
