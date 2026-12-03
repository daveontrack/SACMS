using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SCMS.Application.Services;
using SCMS.Domain.Entities;
using SCMS.Domain.Enums;
using SCMS.Infrastructure.Data;

namespace SCMS.Tests;

public class PostgresReturnConcurrencyTests
{
    private static string? ConnStr()
    {
        var host = Environment.GetEnvironmentVariable("SUPABASE_DB_HOST");
        var port = Environment.GetEnvironmentVariable("SUPABASE_DB_PORT") ?? "5432";
        var db = Environment.GetEnvironmentVariable("SUPABASE_DB_NAME") ?? "postgres";
        var user = Environment.GetEnvironmentVariable("SUPABASE_DB_USERNAME");
        var pass = Environment.GetEnvironmentVariable("SUPABASE_DB_PASSWORD");
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(pass)) return null;
        return $"Host={host};Port={port};Database={db};Username={user};Password={pass};SSL Mode=Require;Trust Server Certificate=true";
    }

    private static AppDbContext CreateDb(string cs)
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(cs).Options;
        return new AppDbContext(opts);
    }

    [Fact]
    public async Task Postgres_Connection_Works()
    {
        var cs = ConnStr();
        if (cs == null) return;
        using var db = CreateDb(cs);
        Assert.True(await db.Database.CanConnectAsync());
    }

    [Fact]
    public async Task Concurrent_Approval_Exceeds_Quantity()
    {
        var cs = ConnStr();
        if (cs == null) return;
        // setup
        using var db = CreateDb(cs);
        var product = new Product { Name = "PGP", Sku = "PGSKU" + Guid.NewGuid().ToString("N").Substring(0, 6), PurchasePrice = 10, SellingPrice = 20, Unit = UnitOfMeasure.Piece };
        db.Products.Add(product);
        await db.SaveChangesAsync();
        var sale = new Sale { InvoiceNumber = "PG-INV-" + Guid.NewGuid().ToString("N"), Status = SaleStatus.Completed, TotalAmount = 200 };
        db.Sales.Add(sale);
        await db.SaveChangesAsync();
        var si = new SaleItem { SaleId = sale.Id, ProductId = product.Id, Quantity = 10, UnitPrice = 20, Total = 200, AppliedTaxRate = 0 };
        db.SaleItems.Add(si);
        await db.SaveChangesAsync();
        sale.Items.Add(si);
        await db.SaveChangesAsync();

        var ret1 = new Return { ReturnNumber = "PG-RET1-" + Guid.NewGuid().ToString("N"), SaleId = sale.Id, Status = ReturnStatus.Pending, TotalAmount = 120 };
        var ret2 = new Return { ReturnNumber = "PG-RET2-" + Guid.NewGuid().ToString("N"), SaleId = sale.Id, Status = ReturnStatus.Pending, TotalAmount = 120 };
        var ri1 = new ReturnItem { ReturnId = ret1.Id, SaleItemId = si.Id, ProductId = si.ProductId, Quantity = 6, UnitPrice = 20, Total = 120, Condition = ReturnCondition.Restockable };
        var ri2 = new ReturnItem { ReturnId = ret2.Id, SaleItemId = si.Id, ProductId = si.ProductId, Quantity = 6, UnitPrice = 20, Total = 120, Condition = ReturnCondition.Restockable };
        ret1.Items.Add(ri1); ret2.Items.Add(ri2);
        db.Returns.AddRange(ret1, ret2);
        await db.SaveChangesAsync();

        // run two approvals concurrently in separate contexts
        var t1 = Task.Run(async () =>
        {
            using var c = CreateDb(cs);
            var svc = new ReturnService(c);
            try { await svc.ApproveAsync(ret1.Id, Guid.NewGuid()); return "ok"; }
            catch (Exception e) { return e.GetType().Name + ":" + e.Message; }
        });
        var t2 = Task.Run(async () =>
        {
            using var c = CreateDb(cs);
            var svc = new ReturnService(c);
            try { await svc.ApproveAsync(ret2.Id, Guid.NewGuid()); return "ok"; }
            catch (Exception e) { return e.GetType().Name + ":" + e.Message; }
        });
        var r = await Task.WhenAll(t1, t2);
        // at most one ok
        Assert.True(r.Count(x => x == "ok") <= 1, string.Join(" | ", r));
    }
}