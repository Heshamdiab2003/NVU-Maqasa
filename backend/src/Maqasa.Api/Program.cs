using System.Security.Claims;
using Maqasa.Api.Middleware;
using Maqasa.Application;
using Maqasa.Application.Common.Options;
using Maqasa.Infrastructure;
using Maqasa.Infrastructure.Persistence;
using Maqasa.Infrastructure.Services;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<EquivalencyConfig>(
    builder.Configuration.GetSection(EquivalencyConfig.SectionName));

builder.Services.AddControllers();
builder.Services.AddAuthorization();
builder.Services.AddOpenApi();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy.WithOrigins("http://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod());
});

var app = builder.Build();

var repoRoot = Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "..", "..", ".."));
var sampleDataDir = Path.Combine(repoRoot, "sample_data");

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<MaqasaDbContext>();
    await db.Database.EnsureCreatedAsync();
    await DatabaseSeeder.SeedAsync(db, sampleDataDir);
}

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseCors("Frontend");

// Validate Bearer token and populate ClaimsPrincipal for [Authorize(Roles = ...)]
app.Use(async (context, next) =>
{
    var authHeader = context.Request.Headers.Authorization.FirstOrDefault();
    if (!string.IsNullOrWhiteSpace(authHeader) && authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
    {
        var token = authHeader["Bearer ".Length..].Trim();
        var authService = context.RequestServices.GetRequiredService<AuthService>();
        var payload = authService.ValidateToken(token);
        if (payload is not null)
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, payload.UserId.ToString()),
                new Claim(ClaimTypes.Name, payload.Username),
                new Claim("full_name", payload.FullName),
                new Claim(ClaimTypes.Role, payload.Role)
            };
            context.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Bearer"));
        }
    }
    await next();
});

app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapControllers();
app.Run();
