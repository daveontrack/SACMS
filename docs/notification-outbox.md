# Notification Outbox

## Schema
`OutboxMessages` (migration `AddNotificationOutbox`):
- `EventType`, `Payload` (JSON), `BusinessProfileId`, `RecipientUserId`
- `Status` (Pending, Processing, Processed, Failed)
- `RetryCount`, `NextRetryAt`, `Error`, `IdempotencyKey` (unique)

## Transactional behaviour
- `IOutboxService.EnqueueAsync` only **adds** the message to the current `DbContext`. It never calls `SaveChanges`.
- The owning business service saves the operation and its outbox row in the same `SaveChanges`/transaction, so a rolled-back business operation also rolls back its outbox event.
- `IdempotencyKey` has a unique database index; duplicate keys are ignored before insert.

## Worker
`OutboxWorker` (BackgroundService) polls every 10s and calls `ProcessPendingAsync`:
1. Rows stuck in `Processing` for more than 5 minutes are reset to `Pending`.
2. Candidates are claimed with a conditional `UPDATE ... WHERE Id = x AND Status = Pending`; only the worker whose update affects one row processes the message.
3. Notification is created via `INotificationService`.
4. On success status → `Processed`; on failure `RetryCount++`, status → `Pending` (or `Failed` after 5 attempts) with exponential `NextRetryAt`.
5. `Error` stores only the exception type name.

## Events wired
| Event | Service |
|---|---|
| SaleCompleted | SaleService |
| PurchaseApproved | PurchaseService |
| PurchaseReceived | PurchaseService |
| ReturnApproved / ReturnRejected / ReturnReceived | ReturnService |
| RefundRecorded | ReturnService |
| ExpenseApproved / ExpensePaid | ExpenseService (direct notification, not yet outbox) |

## Remaining gaps
- Customer/supplier payment notifications, low-stock alerts, expense submission/rejection and user/role events are not yet enqueued.
- Retry, stale-recovery and concurrent-claim paths have no automated test (the claim uses `ExecuteUpdate`, unsupported by the InMemory test provider).
