# Notification Outbox

## Schema
`OutboxMessages` (migration `AddNotificationOutbox`):
- `EventType`, `Payload` (JSON), `BusinessProfileId`, `RecipientUserId`
- `Status` (Pending, Processing, Processed, Failed)
- `RetryCount`, `NextRetryAt`, `Error`, `IdempotencyKey` (unique)

## Flow
1. Business service calls `IOutboxService.EnqueueAsync(...)` after a successful operation.
2. Unique `IdempotencyKey` prevents duplicate events.
3. `OutboxWorker` (BackgroundService) polls every 10s, processes pending messages and creates notifications via `INotificationService`.
4. Failures increment `RetryCount`, set exponential `NextRetryAt`; after 5 attempts status becomes `Failed`.
5. Messages stuck in `Processing` for over 5 minutes are recovered to `Pending`.

## Guarantees
- Notification delivery failure never rolls back a completed business transaction.
- Errors store only the exception type name, never message details or secrets.
- Notifications are created only for the supplied recipient and business.

## Events wired
- `SaleCompleted` (SaleService).
