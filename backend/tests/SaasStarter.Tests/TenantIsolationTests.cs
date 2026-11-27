using Microsoft.EntityFrameworkCore;
using SaasStarter.Api.Data;
using SaasStarter.Api.Domain;
using SaasStarter.Api.Tenancy;
using Xunit;

namespace SaasStarter.Tests;

public class TenantIsolationTests
{
    // One shared in-memory database, queried through contexts bound to different tenants.
    private static AppDbContext ContextFor(string dbName, Guid? tenantId, string slug = "")
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        var tenant = new TenantContext();
        if (tenantId.HasValue) tenant.Set(tenantId.Value, slug);
        return new AppDbContext(options, tenant);
    }

    [Fact]
    public async Task Query_filter_hides_other_tenants_rows()
    {
        var db = Guid.NewGuid().ToString();
        var acme = Guid.NewGuid();
        var globex = Guid.NewGuid();

        // Seed two tenants' projects directly (no tenant context -> explicit TenantId kept).
        using (var seed = ContextFor(db, null))
        {
            seed.Projects.Add(new Project { TenantId = acme, Name = "Acme Website" });
            seed.Projects.Add(new Project { TenantId = globex, Name = "Globex App" });
            await seed.SaveChangesAsync();
        }

        // Acme context sees only Acme's project.
        using (var acmeCtx = ContextFor(db, acme, "acme"))
        {
            var projects = await acmeCtx.Projects.ToListAsync();
            Assert.Single(projects);
            Assert.Equal("Acme Website", projects[0].Name);
        }

        // Globex context sees only Globex's project.
        using (var globexCtx = ContextFor(db, globex, "globex"))
        {
            var projects = await globexCtx.Projects.ToListAsync();
            Assert.Single(projects);
            Assert.Equal("Globex App", projects[0].Name);
        }
    }

    [Fact]
    public async Task New_rows_are_stamped_with_the_current_tenant()
    {
        var db = Guid.NewGuid().ToString();
        var acme = Guid.NewGuid();

        using (var acmeCtx = ContextFor(db, acme, "acme"))
        {
            // No TenantId set by the caller; SaveChanges must stamp it.
            acmeCtx.Projects.Add(new Project { Name = "Stamped Project" });
            await acmeCtx.SaveChangesAsync();
        }

        using (var check = ContextFor(db, null))
        {
            var p = await check.Projects.IgnoreQueryFilters().SingleAsync();
            Assert.Equal(acme, p.TenantId);
        }
    }
}
