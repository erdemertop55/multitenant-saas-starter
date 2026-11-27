using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SaasStarter.Api.Auth;
using SaasStarter.Api.Data;
using SaasStarter.Api.Domain;
using SaasStarter.Api.Tenancy;

var builder = WebApplication.CreateBuilder(args);

var jwtKey = builder.Configuration["Jwt:Key"] ?? "dev-only-insecure-key-change-me-please-32b";
var connString = builder.Configuration.GetConnectionString("Default")
                 ?? "Host=localhost;Database=saas;Username=postgres;Password=postgres";

builder.Services.AddScoped<TenantContext>();
builder.Services.AddDbContext<AppDbContext>(opt => opt.UseNpgsql(connString));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddOpenApi();
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.AllowAnyHeader().AllowAnyMethod().AllowAnyOrigin()));

var app = builder.Build();

// Apply migrations and seed two demo tenants on startup (demo convenience).
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await DemoSeed.RunAsync(db);
}

app.MapOpenApi();
app.UseCors();
app.UseMiddleware<TenantMiddleware>();
app.UseAuthentication();
app.UseAuthorization();

string IssueToken(User user)
{
    var creds = new SigningCredentials(
        new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)), SecurityAlgorithms.HmacSha256);
    var token = new JwtSecurityToken(
        claims: new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim("tenant", user.TenantId.ToString())
        },
        expires: DateTime.UtcNow.AddHours(8),
        signingCredentials: creds);
    return new JwtSecurityTokenHandler().WriteToken(token);
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

// --- Auth: login is tenant-scoped via the X-Tenant header / subdomain.
app.MapPost("/api/auth/login", async (LoginDto dto, AppDbContext db, TenantContext tenant) =>
{
    if (!tenant.IsResolved) return Results.BadRequest(new { error = "tenant not resolved" });

    var user = await db.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
    if (user is null || !Passwords.Verify(dto.Password, user.PasswordHash))
        return Results.Unauthorized();

    return Results.Ok(new { token = IssueToken(user), role = user.Role });
});

// --- Projects (tenant-scoped automatically by the global query filter).
app.MapGet("/api/projects", async (AppDbContext db) =>
    await db.Projects.OrderBy(p => p.Name).ToListAsync())
    .RequireAuthorization();

app.MapPost("/api/projects", async (CreateProjectDto dto, AppDbContext db) =>
{
    var p = new Project { Name = dto.Name };
    db.Projects.Add(p);
    await db.SaveChangesAsync();
    return Results.Created($"/api/projects/{p.Id}", p);
}).RequireAuthorization();

app.MapGet("/api/projects/{projectId:guid}/tasks", async (Guid projectId, AppDbContext db) =>
    await db.Tasks.Where(t => t.ProjectId == projectId).OrderBy(t => t.CreatedAt).ToListAsync())
    .RequireAuthorization();

app.MapPost("/api/projects/{projectId:guid}/tasks", async (Guid projectId, CreateTaskDto dto, AppDbContext db) =>
{
    var exists = await db.Projects.AnyAsync(p => p.Id == projectId);
    if (!exists) return Results.NotFound();
    var t = new TaskItem { ProjectId = projectId, Title = dto.Title };
    db.Tasks.Add(t);
    await db.SaveChangesAsync();
    return Results.Created($"/api/tasks/{t.Id}", t);
}).RequireAuthorization();

app.MapPut("/api/tasks/{taskId:guid}/toggle", async (Guid taskId, AppDbContext db) =>
{
    var t = await db.Tasks.FirstOrDefaultAsync(x => x.Id == taskId);
    if (t is null) return Results.NotFound();
    t.Done = !t.Done;
    await db.SaveChangesAsync();
    return Results.Ok(t);
}).RequireAuthorization();

app.Run();

// DTOs
public record LoginDto(string Email, string Password);
public record CreateProjectDto(string Name);
public record CreateTaskDto(string Title);

// Exposed for integration tests.
public partial class Program { }
