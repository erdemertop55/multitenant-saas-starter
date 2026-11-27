using Microsoft.EntityFrameworkCore;
using SaasStarter.Api.Data;

namespace SaasStarter.Api.Tenancy;

/// <summary>
/// Resolves the active tenant from the request. Strategy: an explicit "X-Tenant" header,
/// otherwise the first subdomain label of the Host (e.g. acme.app.local -> "acme").
/// In a real deployment you would prefer the subdomain and sign it into the JWT; the header
/// is kept for easy local testing and API clients.
/// </summary>
public class TenantMiddleware
{
    private readonly RequestDelegate _next;

    public TenantMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext ctx, TenantContext tenantContext, AppDbContext db)
    {
        var slug = ResolveSlug(ctx);

        if (!string.IsNullOrWhiteSpace(slug))
        {
            // IgnoreQueryFilters: the Tenants table itself is not tenant-scoped.
            var tenant = await db.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.Slug == slug);

            if (tenant is not null)
                tenantContext.Set(tenant.Id, tenant.Slug);
        }

        await _next(ctx);
    }

    private static string? ResolveSlug(HttpContext ctx)
    {
        if (ctx.Request.Headers.TryGetValue("X-Tenant", out var header) &&
            !string.IsNullOrWhiteSpace(header))
        {
            return header.ToString().Trim().ToLowerInvariant();
        }

        var host = ctx.Request.Host.Host; // e.g. acme.app.local
        var parts = host.Split('.');
        if (parts.Length >= 3) // sub.domain.tld
            return parts[0].ToLowerInvariant();

        return null;
    }
}
