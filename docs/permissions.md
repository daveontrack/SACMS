# SCMS Role & Permission Matrix

Roles (exactly six): SuperAdmin, BusinessOwner, Manager, SalesManager, Salesperson, Accountant.

## Controllers & Endpoints

### AuthController (/api/v1/auth)
- POST login, refresh, logout, change-password, forgot-password, reset-password: Anonymous/Authenticated as noted.
- GET me: Authenticated.

### UsersController (/api/v1/users)
- All endpoints: SuperAdmin only.

### BusinessController (/api/v1/business)
- Read: Authenticated; write: SuperAdmin, BusinessOwner.

### BranchesController (/api/v1/branches)
- Read: Authenticated; create/update/status: SuperAdmin, BusinessOwner, Manager.

### CustomersController (/api/v1/customers)
- Read: Authenticated; create/update: SuperAdmin, BusinessOwner, Manager, SalesManager, Salesperson.

### SuppliersController (/api/v1/suppliers)
- Read: Authenticated; create/update: SuperAdmin, BusinessOwner, Manager, Accountant.

### ProductsController (/api/v1/products)
- Read: Authenticated; create/update/status: SuperAdmin, BusinessOwner, Manager.

### CategoriesController (/api/v1/categories)
- Read: Authenticated; write: SuperAdmin, BusinessOwner, Manager.

### BrandsController (/api/v1/brands)
- Read: Authenticated; write: SuperAdmin, BusinessOwner, Manager.

### InventoryController (/api/v1/inventory)
- Read: Authenticated; adjust: SuperAdmin, BusinessOwner, Manager.

### SalesController (/api/v1/sales)
- Read: Authenticated; checkout: SuperAdmin, BusinessOwner, Manager, SalesManager, Salesperson, Accountant.

### PosController (/api/v1/pos)
- Authenticated.

### PurchasesController (/api/v1/purchases)
- Read: Authenticated; create/approve/receive: SuperAdmin, BusinessOwner, Manager.

### PaymentsController (/api/v1/payments)
- Read: Authenticated; create: SuperAdmin, BusinessOwner, Manager, Accountant.

### ReturnsController (/api/v1/returns)
- Read: Authenticated; create/approve/receive: SuperAdmin, BusinessOwner, Manager.

### ExpensesController (/api/v1/expenses)
- Read: Authenticated; create/approve/pay: SuperAdmin, BusinessOwner, Manager, Accountant.

### AccountingController (/api/v1/accounting)
- Read: Authenticated; write/post/periods/accounts: SuperAdmin, BusinessOwner, Accountant.

### CashBankController (/api/v1/cashbank)
- Read: Authenticated; write: SuperAdmin, BusinessOwner, Accountant.

### ReportsController (/api/v1/reports)
- Authenticated.

### NotificationsController (/api/v1/notifications)
- Authenticated (recipient-scoped).

### AuditLogsController (/api/v1/audit-logs)
- SuperAdmin, BusinessOwner, Accountant, Manager.

### SettingsController (/api/v1/settings)
- Read: Authenticated; write: SuperAdmin, BusinessOwner; system: SuperAdmin.

## Isolation
- All business-scoped controllers derive BusinessProfileId from authenticated identity (server-side).
- Branch scoping enforced where implemented.

## Limitations
- Not every endpoint individually audited for branch isolation; some rely on service-level filtering.