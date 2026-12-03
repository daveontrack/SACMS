using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SCMS.Domain.Entities;
using SCMS.Infrastructure.Data;
using SCMS.Infrastructure.Identity;
using SCMS.Infrastructure.Services;

namespace SCMS.Tests;

public class BranchServiceTests
{
    private static AppDbContext CreateDb()
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(opts);
    }

    private static UserManager<ApplicationUser> CreateUserManager(AppDbContext db)
    {
        var store = new UserStore<ApplicationUser, IdentityRole<Guid>, AppDbContext, Guid>(db);
        return new UserManager<ApplicationUser>(store, null!, new PasswordHasher<ApplicationUser>(), new List<IUserValidator<ApplicationUser>>(), new List<IPasswordValidator<ApplicationUser>>(), new UpperInvariantLookupNormalizer(), new IdentityErrorDescriber(), null!, null!);
    }

    [Fact]
    public async Task Create_And_Get()
    {
        using var db = CreateDb();
        var svc = new BranchService(db, CreateUserManager(db));
        var created = await svc.CreateAsync(new SCMS.Application.DTOs.Branches.UpsertBranchRequest { Name = "Main", Code = "M1", IsMainBranch = true });
        var got = await svc.GetByIdAsync(created.Id);
        Assert.NotNull(got);
        Assert.Equal("Main", got!.Name);
    }

    [Fact]
    public async Task Duplicate_Code_Rejected()
    {
        using var db = CreateDb();
        var svc = new BranchService(db, CreateUserManager(db));
        await svc.CreateAsync(new SCMS.Application.DTOs.Branches.UpsertBranchRequest { Name = "A", Code = "X" });
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.CreateAsync(new SCMS.Application.DTOs.Branches.UpsertBranchRequest { Name = "B", Code = "X" }));
    }

    [Fact]
    public async Task Main_Branch_Uniqueness()
    {
        using var db = CreateDb();
        var svc = new BranchService(db, CreateUserManager(db));
        var a = await svc.CreateAsync(new SCMS.Application.DTOs.Branches.UpsertBranchRequest { Name = "A", IsMainBranch = true });
        var b = await svc.CreateAsync(new SCMS.Application.DTOs.Branches.UpsertBranchRequest { Name = "B", IsMainBranch = true });
        var ga = await svc.GetByIdAsync(a.Id);
        Assert.False(ga!.IsMainBranch);
        var gb = await svc.GetByIdAsync(b.Id);
        Assert.True(gb!.IsMainBranch);
    }

    [Fact]
    public async Task Set_Main_Switches()
    {
        using var db = CreateDb();
        var svc = new BranchService(db, CreateUserManager(db));
        var a = await svc.CreateAsync(new SCMS.Application.DTOs.Branches.UpsertBranchRequest { Name = "A", IsMainBranch = true });
        var b = await svc.CreateAsync(new SCMS.Application.DTOs.Branches.UpsertBranchRequest { Name = "B" });
        await svc.SetMainAsync(b.Id);
        Assert.False((await svc.GetByIdAsync(a.Id))!.IsMainBranch);
        Assert.True((await svc.GetByIdAsync(b.Id))!.IsMainBranch);
    }

    [Fact]
    public async Task Deactivate_Main_Only_Rejected()
    {
        using var db = CreateDb();
        var svc = new BranchService(db, CreateUserManager(db));
        var a = await svc.CreateAsync(new SCMS.Application.DTOs.Branches.UpsertBranchRequest { Name = "A", IsMainBranch = true });
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.SetStatusAsync(a.Id, false));
    }

    [Fact]
    public async Task Invalid_BusinessProfile_Rejected()
    {
        using var db = CreateDb();
        var svc = new BranchService(db, CreateUserManager(db));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.CreateAsync(new SCMS.Application.DTOs.Branches.UpsertBranchRequest { Name = "A", BusinessProfileId = Guid.NewGuid() }));
    }

    [Fact]
    public async Task GetAll_Filters_Assigned()
    {
        using var db = CreateDb();
        var svc = new BranchService(db, CreateUserManager(db));
        var a = await svc.CreateAsync(new SCMS.Application.DTOs.Branches.UpsertBranchRequest { Name = "A" });
        var b = await svc.CreateAsync(new SCMS.Application.DTOs.Branches.UpsertBranchRequest { Name = "B" });
        var list = await svc.GetAllAsync(null, null, null, new List<Guid> { a.Id });
        Assert.Single(list);
        Assert.Equal(a.Id, list[0].Id);
    }
}
