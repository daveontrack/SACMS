using Microsoft.EntityFrameworkCore;
using Npgsql;
using SCMS.Domain.Entities;
using SCMS.Infrastructure.Data;

namespace SCMS.Tests;

public class PostgresAuditImmutabilityTests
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

    private static AppDbContext CreateDb(string cs) => new(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(cs).Options);

    [Fact]
    public async Task AuditLog_Update_Is_Rejected()
    {
        var cs = ConnStr();
        if (cs == null) return;
        await using var db = CreateDb(cs);
        var log = new AuditLog { Action = "TestAction", Entity = "TestEntity", EntityId = Guid.NewGuid().ToString() };
        db.AuditLogs.Add(log);
        await db.SaveChangesAsync();
        var ex = await Record.ExceptionAsync(() => db.Database.ExecuteSqlRawAsync("UPDATE \"AuditLogs\" SET \"Action\" = 'Tampered' WHERE \"Id\" = {0}", log.Id));
        Assert.NotNull(ex);
        Assert.IsType<PostgresException>(ex);
    }

    [Fact]
    public async Task AuditLog_Delete_Is_Rejected_And_Record_Remains()
    {
        var cs = ConnStr();
        if (cs == null) return;
        await using var db = CreateDb(cs);
        var log = new AuditLog { Action = "TestAction", Entity = "TestEntity", EntityId = Guid.NewGuid().ToString() };
        db.AuditLogs.Add(log);
        await db.SaveChangesAsync();
        var ex = await Record.ExceptionAsync(() => db.Database.ExecuteSqlRawAsync("DELETE FROM \"AuditLogs\" WHERE \"Id\" = {0}", log.Id));
        Assert.NotNull(ex);
        Assert.IsType<PostgresException>(ex);
        await using var check = CreateDb(cs);
        Assert.True(await check.AuditLogs.AnyAsync(a => a.Id == log.Id));
    }
}