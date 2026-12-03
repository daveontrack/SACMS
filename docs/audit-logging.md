# Audit Logging

## Service
`IAuditService` / `AuditService` append `AuditLog` rows with: UserId, Action, Entity, EntityId, OldValues, NewValues, IpAddress, UTC Timestamp.

## Integrated services
- SaleService: `SaleCompleted`.
- ExpenseService: `ExpenseApproved`, `ExpensePaid`.

## Sensitive data
Passwords, JWTs, refresh tokens, API keys and connection strings are never written. Snapshots only contain safe business fields.

## Immutability
A PostgreSQL trigger `auditlog_immutable` (migration `AddAuditLogImmutabilityTrigger`) rejects UPDATE and DELETE on `AuditLogs`.

Verified by `PostgresAuditImmutabilityTests` against the live PostgreSQL database (UPDATE and DELETE both raise `PostgresException`; the record remains).

### Limitation
A privileged database owner/superuser can disable or drop the trigger. Immutability is enforced for the application role only.
