using Microsoft.EntityFrameworkCore;
using SCMS.Application.DTOs.Expenses;
using SCMS.Application.Services;
using SCMS.Domain.Entities;
using SCMS.Domain.Enums;
using SCMS.Infrastructure.Data;

namespace SCMS.Tests;

public class ExpenseManagementTests
{
    private static AppDbContext CreateDb()
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        return new AppDbContext(opts);
    }

    [Fact]
    public async Task Create_And_Get()
    {
        using var db = CreateDb();
        var svc = new ExpenseService(db);
        var e = await svc.CreateAsync(new CreateExpenseRequest { Title = "Rent", Amount = 100, Category = ExpenseCategory.Rent }, Guid.NewGuid());
        var got = await svc.GetByIdAsync(e.Id);
        Assert.NotNull(got);
        Assert.Equal(100, got!.Amount);
        Assert.Equal(ExpenseStatus.Draft, got.Status);
    }

    [Fact]
    public async Task Approve_And_Pay()
    {
        using var db = CreateDb();
        var user1 = Guid.NewGuid();
        var user2 = Guid.NewGuid();
        var svc = new ExpenseService(db);
        var e = await svc.CreateAsync(new CreateExpenseRequest { Title = "Rent", Amount = 100, Category = ExpenseCategory.Rent }, user1);
        await svc.SubmitAsync(e.Id, user1);
        await svc.ApproveAsync(e.Id, user2);
        await svc.PayAsync(e.Id, new PayExpenseRequest { Amount = 60, Method = PaymentMethod.Cash }, user2);
        var got = await svc.GetByIdAsync(e.Id);
        Assert.Equal(60, got!.PaidAmount);
        Assert.Equal(ExpenseStatus.Approved, got.Status);
        await svc.PayAsync(e.Id, new PayExpenseRequest { Amount = 40, Method = PaymentMethod.Cash }, user2);
        got = await svc.GetByIdAsync(e.Id);
        Assert.Equal(100, got!.PaidAmount);
        Assert.Equal(ExpenseStatus.Paid, got.Status);
    }

    [Fact]
    public async Task Overpayment_Prevented()
    {
        using var db = CreateDb();
        var u1 = Guid.NewGuid(); var u2 = Guid.NewGuid();
        var svc = new ExpenseService(db);
        var e = await svc.CreateAsync(new CreateExpenseRequest { Title = "X", Amount = 100, Category = ExpenseCategory.Other }, u1);
        await svc.SubmitAsync(e.Id, u1);
        await svc.ApproveAsync(e.Id, u2);
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.PayAsync(e.Id, new PayExpenseRequest { Amount = 150, Method = PaymentMethod.Cash }, u2));
    }

    [Fact]
    public async Task Self_Approval_Prevented()
    {
        using var db = CreateDb();
        var u = Guid.NewGuid();
        var svc = new ExpenseService(db);
        var e = await svc.CreateAsync(new CreateExpenseRequest { Title = "X", Amount = 50, Category = ExpenseCategory.Other }, u);
        await svc.SubmitAsync(e.Id, u);
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.ApproveAsync(e.Id, u));
    }

    [Fact]
    public async Task Category_Deletion_Prevented_When_Used()
    {
        using var db = CreateDb();
        var svc = new ExpenseService(db);
        var cat = await svc.CreateCategoryAsync(new CreateExpenseCategoryRequest { Name = "RentCat" }, null);
        var e = await svc.CreateAsync(new CreateExpenseRequest { Title = "X", Amount = 50, Category = ExpenseCategory.Rent, CategoryId = cat.Id }, Guid.NewGuid());
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.DeleteCategoryAsync(cat.Id));
    }

    [Fact]
    public async Task Cancelled_Rejected_Not_Payable()
    {
        using var db = CreateDb();
        var u1 = Guid.NewGuid(); var u2 = Guid.NewGuid();
        var svc = new ExpenseService(db);
        var e = await svc.CreateAsync(new CreateExpenseRequest { Title = "X", Amount = 50, Category = ExpenseCategory.Other }, u1);
        await svc.SubmitAsync(e.Id, u1);
        await svc.RejectAsync(e.Id, u2);
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.PayAsync(e.Id, new PayExpenseRequest { Amount = 10, Method = PaymentMethod.Cash }, u2));
    }
}