using Microsoft.EntityFrameworkCore;
using SCMS.Application.Services;
using SCMS.Infrastructure.Data;

namespace SCMS.Tests;

public class OutboxServiceTests
{
    private static (AppDbContext db, string name) CreateDb()
    {
        var name = Guid.NewGuid().ToString();
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(name).Options;
        return (new AppDbContext(opts), name);
    }

    private static AppDbContext Reopen(string name)
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(name).Options;
        return new AppDbContext(opts);
    }

    [Fact]
    public async Task Enqueue_Does_Not_Persist_Until_UnitOfWork_Saves()
    {
        var (db, name) = CreateDb();
        var notif = new NotificationService(db);
        var outbox = new OutboxService(db, notif);

        await outbox.EnqueueAsync("SaleCompleted", "sale-1", Guid.NewGuid(), "Sale completed", "Invoice INV-1");

        await using var other = Reopen(name);
        Assert.Equal(0, await other.OutboxMessages.CountAsync());
    }

    [Fact]
    public async Task Enqueue_Is_Persisted_When_UnitOfWork_Saves()
    {
        var (db, name) = CreateDb();
        var notif = new NotificationService(db);
        var outbox = new OutboxService(db, notif);

        await outbox.EnqueueAsync("SaleCompleted", "sale-2", Guid.NewGuid(), "Sale completed", "Invoice INV-2");
        await db.SaveChangesAsync();

        await using var other = Reopen(name);
        Assert.Equal(1, await other.OutboxMessages.CountAsync());
    }

    [Fact]
    public async Task Duplicate_Idempotency_Key_Is_Ignored()
    {
        var (db, _) = CreateDb();
        var notif = new NotificationService(db);
        var outbox = new OutboxService(db, notif);
        var recipient = Guid.NewGuid();

        await outbox.EnqueueAsync("SaleCompleted", "same-key", recipient, "Sale completed", "one");
        await outbox.EnqueueAsync("SaleCompleted", "same-key", recipient, "Sale completed", "two");

        Assert.Equal(1, db.OutboxMessages.Local.Count(o => o.IdempotencyKey == "same-key"));
        await db.SaveChangesAsync();
        Assert.Equal(1, await db.OutboxMessages.CountAsync(o => o.IdempotencyKey == "same-key"));
    }
}