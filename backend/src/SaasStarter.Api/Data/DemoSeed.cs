using Microsoft.EntityFrameworkCore;
using SaasStarter.Api.Auth;
using SaasStarter.Api.Domain;

namespace SaasStarter.Api.Data;

/// <summary>Seeds two tenants with one admin each, so the isolation demo is visible immediately.</summary>
public static class DemoSeed
{
    public static async Task RunAsync(AppDbContext db)
    {
        if (await db.Tenants.IgnoreQueryFilters().AnyAsync()) return;

        var acme = new Tenant { Slug = "acme", Name = "Acme Inc." };
        var globex = new Tenant { Slug = "globex", Name = "Globex LLC" };
        db.Tenants.AddRange(acme, globex);

        db.Users.AddRange(
            new User { TenantId = acme.Id,  Email = "admin@acme.test",   Role = "admin", PasswordHash = Passwords.Hash("Passw0rd!") },
            new User { TenantId = globex.Id, Email = "admin@globex.test", Role = "admin", PasswordHash = Passwords.Hash("Passw0rd!") });

        db.Projects.AddRange(
            new Project { TenantId = acme.Id,  Name = "Acme Website" },
            new Project { TenantId = globex.Id, Name = "Globex Mobile App" });

        // SaveChanges with no resolved tenant: TenantId values set explicitly above are kept.
        await db.SaveChangesAsync();
    }
}
