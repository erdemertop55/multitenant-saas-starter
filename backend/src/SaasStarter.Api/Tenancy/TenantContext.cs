namespace SaasStarter.Api.Tenancy;

/// <summary>
/// Holds the tenant for the current request/scope. Resolved by <see cref="TenantMiddleware"/>
/// and consumed by the DbContext global query filter, so every query is automatically
/// scoped to one tenant and data cannot leak across tenants.
/// </summary>
public class TenantContext
{
    public Guid? TenantId { get; private set; }
    public string? Slug { get; private set; }

    public bool IsResolved => TenantId.HasValue;

    public void Set(Guid tenantId, string slug)
    {
        TenantId = tenantId;
        Slug = slug;
    }
}
