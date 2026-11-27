using Microsoft.EntityFrameworkCore;
using SaasStarter.Api.Domain;
using SaasStarter.Api.Tenancy;

namespace SaasStarter.Api.Data;

public class AppDbContext : DbContext
{
    private readonly TenantContext _tenant;

    public AppDbContext(DbContextOptions<AppDbContext> options, TenantContext tenant)
        : base(options)
    {
        _tenant = tenant;
    }

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<TaskItem> Tasks => Set<TaskItem>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Tenant>(e =>
        {
            e.HasIndex(x => x.Slug).IsUnique();
            e.Property(x => x.Slug).HasMaxLength(63);
            e.Property(x => x.Name).HasMaxLength(200);
        });

        b.Entity<User>(e =>
        {
            e.HasIndex(x => new { x.TenantId, x.Email }).IsUnique();
            e.Property(x => x.Email).HasMaxLength(256);
        });

        b.Entity<Project>().Property(x => x.Name).HasMaxLength(200);
        b.Entity<TaskItem>().Property(x => x.Title).HasMaxLength(500);

        // --- Tenant isolation: every tenant-scoped entity gets a global query filter.
        // Any LINQ query is automatically restricted to the current tenant, so a missing
        // WHERE clause can never leak another tenant's rows. This is the core of the demo.
        b.Entity<User>().HasQueryFilter(x => x.TenantId == _tenant.TenantId);
        b.Entity<Project>().HasQueryFilter(x => x.TenantId == _tenant.TenantId);
        b.Entity<TaskItem>().HasQueryFilter(x => x.TenantId == _tenant.TenantId);
    }

    /// <summary>
    /// Stamp the current tenant onto new rows so callers never set TenantId by hand
    /// (and cannot set it to someone else's tenant).
    /// </summary>
    public override int SaveChanges()
    {
        StampTenant();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        StampTenant();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void StampTenant()
    {
        if (!_tenant.TenantId.HasValue) return;
        var tid = _tenant.TenantId.Value;

        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.State != EntityState.Added) continue;
            switch (entry.Entity)
            {
                case User u when u.TenantId == Guid.Empty: u.TenantId = tid; break;
                case Project p when p.TenantId == Guid.Empty: p.TenantId = tid; break;
                case TaskItem t when t.TenantId == Guid.Empty: t.TenantId = tid; break;
            }
        }
    }
}
