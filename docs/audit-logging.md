# Audit Logging

## Service
`IAuditService` / `AuditService` append `AuditLog` rows with: UserId, Action, Entity, EntityId, OldValues, NewValues, IpAddress, UTC Timestamp.

## Integrated services and audited operations
| Service | Operations |
|---|---|
| SaleService | SaleCompleted |
| ExpenseService | ExpenseApproved, ExpensePaid |
| PaymentService | CustomerPaymentReceived, SupplierPaymentRecorded |
| PurchaseService | PurchaseApproved, PurchaseReceived, PurchaseCancelled |
| ReturnService | ReturnApproved, ReturnRejected, ReturnReceived, RefundRecorded |

## Sensitive data
Passwords, JWTs, refresh tokens, API keys and connection strings are never written. Snapshots only contain safe business fields.

## Immutability
A PostgreSQL trigger `auditlog_immutable` (migration `AddAuditLogImmutabilityTrigger`) rejects UPDATE and DELETE on `AuditLogs`.

Verified by `PostgresAuditImmutabilityTests` against the live PostgreSQL database (UPDATE and DELETE both raise `PostgresException`; the record remains).

### Limitation
A privileged database owner/superuser can disable or drop the trigger. Immutability is enforced for the application role only.

## Remaining gaps
- AuthService/UserService, BusinessService, BranchService, CustomerService, SupplierService, Product/Category/Brand services, InventoryService and AccountingService are not yet audited.
- Audit calls use optional injection and are not written inside every business transaction; a failed audit write can be skipped.
