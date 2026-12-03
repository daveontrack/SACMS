using Microsoft.EntityFrameworkCore;
using SCMS.Application.Interfaces;
using SCMS.Application.Services;
using SCMS.Infrastructure.Data;
using SCMS.Domain.Entities;

namespace SCMS.Tests;

public class AccountingTests
{
    private static AppDbContext CreateDb()
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        return new AppDbContext(opts);
    }

    [Fact]
    public async Task Unbalanced_Journal_Rejected()
    {
        using var db = CreateDb();
        var svc = new AccountingService(db);
        var acc = await svc.CreateAccountAsync(new CreateAccountRequest { Code = "1000", Name = "Cash", Type = 0 });
        var acc2 = await svc.CreateAccountAsync(new CreateAccountRequest { Code = "4000", Name = "Rev", Type = 3 });
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.CreateJournalEntryAsync(new CreateJournalEntryRequest
        {
            Lines = new List<JournalLineRequest> { new() { AccountId = acc.Id, Debit = 100 }, new() { AccountId = acc2.Id, Credit = 50 } }
        }, Guid.NewGuid()));
    }

    [Fact]
    public async Task Balanced_Journal_Accepted()
    {
        using var db = CreateDb();
        var svc = new AccountingService(db);
        var acc = await svc.CreateAccountAsync(new CreateAccountRequest { Code = "1000", Name = "Cash", Type = 0 });
        var acc2 = await svc.CreateAccountAsync(new CreateAccountRequest { Code = "4000", Name = "Rev", Type = 3 });
        var je = await svc.CreateJournalEntryAsync(new CreateJournalEntryRequest
        {
            Lines = new List<JournalLineRequest> { new() { AccountId = acc.Id, Debit = 100 }, new() { AccountId = acc2.Id, Credit = 100 } }
        }, Guid.NewGuid());
        Assert.NotNull(je);
    }

    [Fact]
    public async Task Duplicate_Source_Posting_Prevented()
    {
        using var db = CreateDb();
        var svc = new AccountingService(db);
        var acc = await svc.CreateAccountAsync(new CreateAccountRequest { Code = "1000", Name = "Cash", Type = 0 });
        var acc2 = await svc.CreateAccountAsync(new CreateAccountRequest { Code = "4000", Name = "Rev", Type = 3 });
        var src = Guid.NewGuid();
        await svc.CreateJournalEntryAsync(new CreateJournalEntryRequest { SourceType = "Sale", SourceId = src, Lines = new List<JournalLineRequest> { new() { AccountId = acc.Id, Debit = 100 }, new() { AccountId = acc2.Id, Credit = 100 } } }, Guid.NewGuid());
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.CreateJournalEntryAsync(new CreateJournalEntryRequest { SourceType = "Sale", SourceId = src, Lines = new List<JournalLineRequest> { new() { AccountId = acc.Id, Debit = 100 }, new() { AccountId = acc2.Id, Credit = 100 } } }, Guid.NewGuid()));
    }
}