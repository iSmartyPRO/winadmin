using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using WinAdmin.Api.Auth;
using WinAdmin.Core.Abstractions;
using WinAdmin.Core.Models;
using WinAdmin.Core.Security;
using WinAdmin.Infrastructure;
using WinAdmin.Infrastructure.Storage;

// ── CLI mode ────────────────────────────────────────────────────
if (args.Length > 0 && args[0] == "user")
{
    var cliConfig = new ConfigurationBuilder()
        .SetBasePath(AppContext.BaseDirectory)
        .AddJsonFile("appsettings.json", optional: true)
        .AddJsonFile($"appsettings.{Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production"}.json", optional: true)
        .AddEnvironmentVariables()
        .Build();
    return await WinAdmin.Api.Cli.CliRunner.RunAsync(args, cliConfig);
}

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    // When running as a Windows Service, the service working directory is System32,
    // so pin the content root to the app folder (wwwroot, appsettings, DB).
    ContentRootPath = AppContext.BaseDirectory,
});

// Enables SCM integration (start/stop handling). No-op when running as a console app or under IIS.
builder.Host.UseWindowsService();

// ── Configuration ────────────────────────────────────────────────
string? configuredDbPath = builder.Configuration["WinAdmin:DatabasePath"];
string dbPath = string.IsNullOrWhiteSpace(configuredDbPath)
    ? Path.Combine(AppContext.BaseDirectory, "WinAdmin.db")
    : configuredDbPath;
string connectionString = $"Data Source={dbPath}";
string? bootstrapKey = builder.Configuration["WinAdmin:BootstrapKey"];
var corsOrigins = builder.Configuration.GetSection("WinAdmin:CorsOrigins").Get<string[]>() ?? [];

var jwtOptions = builder.Configuration.GetSection("WinAdmin:Jwt").Get<JwtOptions>() ?? new JwtOptions();
var securityOptions = builder.Configuration.GetSection("WinAdmin:Security").Get<SecurityOptions>() ?? new SecurityOptions();
if (string.IsNullOrWhiteSpace(jwtOptions.Secret))
{
    if (builder.Environment.IsDevelopment())
    {
        var bytes = new byte[32];
        System.Security.Cryptography.RandomNumberGenerator.Fill(bytes);
        jwtOptions.Secret = Convert.ToBase64String(bytes);
        Console.WriteLine("════════════════════════════════════════════════════");
        Console.WriteLine("JWT Secret is not configured; using a temporary Development key.");
        Console.WriteLine("All sessions will be reset after restart.");
        Console.WriteLine("Set WinAdmin__Jwt__Secret for a stable secret (do not log the value).");
        Console.WriteLine("════════════════════════════════════════════════════");
    }
    else
    {
        throw new InvalidOperationException(
            "WinAdmin:Jwt:Secret (or WinAdmin__Jwt__Secret) must be configured in non-Development environments.");
    }
}

// ── Services ────────────────────────────────────────────────────
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.AddWinAdminInfrastructure(connectionString, jwtOptions, securityOptions);

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = "Auto";
        options.DefaultChallengeScheme = "Auto";
    })
    .AddPolicyScheme("Auto", "ApiKey or Bearer", options =>
    {
        options.ForwardDefaultSelector = ctx =>
            ctx.Request.Headers.ContainsKey("Authorization")
                ? JwtBearerDefaults.AuthenticationScheme
                : ApiKeyDefaults.Scheme;
    })
    .AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>(ApiKeyDefaults.Scheme, _ => { })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Secret)),
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = System.Security.Claims.ClaimTypes.Name,
        };
    });

builder.Services.AddSingleton<IAuthorizationHandler, ScopeAuthorizationHandler>();
var authzBuilder = builder.Services.AddAuthorizationBuilder();
authzBuilder.SetDefaultPolicy(new AuthorizationPolicyBuilder("Auto")
    .RequireAuthenticatedUser()
    .Build());
foreach (var scope in Scopes.All)
    authzBuilder.AddPolicy(ScopePolicy.Name(scope), p =>
    {
        p.AddAuthenticationSchemes("Auto");
        p.RequireAuthenticatedUser();
        p.AddRequirements(new ScopeRequirement(scope));
    });

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    // Partition by client IP only (prevents multi-API-key rate-limit bypass).
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
    {
        string partition = ctx.Connection.RemoteIpAddress?.ToString() ?? "anonymous";
        return RateLimitPartition.GetFixedWindowLimiter(partition, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 120,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
        });
    });
    options.AddPolicy("auth", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
            }));
});

if (corsOrigins.Length > 0)
{
    builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
        p.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod()));
}

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "WinAdmin API",
        Version = "v1",
        Description = "API for monitoring and managing a Windows machine.",
    });
    c.AddSecurityDefinition(ApiKeyDefaults.Scheme, new OpenApiSecurityScheme
    {
        Name = ApiKeyDefaults.HeaderName,
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Description = "API key in the X-API-Key header",
    });
    c.AddSecurityDefinition(JwtBearerDefaults.AuthenticationScheme, new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "JWT token from POST /api/v1/auth/login",
    });
    c.AddSecurityRequirement(doc => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference(ApiKeyDefaults.Scheme, doc)] = [],
    });
    var xml = Path.Combine(AppContext.BaseDirectory, "WinAdmin.xml");
    if (File.Exists(xml)) c.IncludeXmlComments(xml);
});

var app = builder.Build();

// ── Database + bootstrap ─────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<WinAdminDbContext>();
    if (OperatingSystem.IsWindows() && !string.IsNullOrWhiteSpace(dbPath))
        WinAdmin.Infrastructure.Security.SqliteAclHardener.RestrictToAdminsAndSystem(dbPath, app.Logger);
    db.Database.Migrate();

    var apiKeys = scope.ServiceProvider.GetRequiredService<IApiKeyService>();
    var bootstrapStatus = await apiKeys.EnsureBootstrapAsync(bootstrapKey);
    string leftoverBootstrapFile = Path.Combine(AppContext.BaseDirectory, "bootstrap-key.txt");
    if (File.Exists(leftoverBootstrapFile))
    {
        try
        {
            File.Delete(leftoverBootstrapFile);
            app.Logger.LogWarning("Deleted leftover plaintext bootstrap-key.txt from {File}", leftoverBootstrapFile);
        }
        catch (Exception ex)
        {
            app.Logger.LogError(ex, "Failed to delete leftover bootstrap-key.txt at {File}", leftoverBootstrapFile);
        }
    }

    switch (bootstrapStatus)
    {
        case BootstrapStatus.CreatedFromPreset:
            app.Logger.LogWarning(
                "Bootstrap admin API key was created from WinAdmin:BootstrapKey. Revoke it after creating production keys.");
            break;
        case BootstrapStatus.RequiresManualSetup:
            app.Logger.LogWarning("════════════════════════════════════════════════════");
            app.Logger.LogWarning("No API keys configured. Create an operator with explicit scopes:");
            app.Logger.LogWarning(
                "WinAdmin.exe user add --login admin --password <Password1!> --scopes {0}",
                string.Join(',', Scopes.All));
            app.Logger.LogWarning("Or set WinAdmin:BootstrapKey once to seed an admin API key (not logged).");
            app.Logger.LogWarning("════════════════════════════════════════════════════");
            break;
    }

    var users = scope.ServiceProvider.GetRequiredService<IUserService>();
    if (!await users.AnyAsync())
    {
        app.Logger.LogWarning("════════════════════════════════════════════════════");
            app.Logger.LogWarning("No users have been created. Create an operator with explicit scopes:");
            app.Logger.LogWarning(
                "WinAdmin.exe user add --login admin --password <Password1!> --scopes {0}",
                string.Join(',', Scopes.All));
            app.Logger.LogWarning("Note: scope 'admin' alone does not grant operational permissions.");
        app.Logger.LogWarning("════════════════════════════════════════════════════");
    }
}

// ── Pipeline ─────────────────────────────────────────────────────
if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection();

app.UseMiddleware<WinAdmin.Api.Middleware.SecurityHeadersMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "WinAdmin API v1"));
}

app.UseDefaultFiles();
app.UseStaticFiles();

if (corsOrigins.Length > 0)
    app.UseCors();

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "ok", time = DateTimeOffset.UtcNow }))
    .AllowAnonymous();

app.MapFallbackToFile("index.html");

app.Run();
return 0;

/// <summary>Entry point (public for integration tests).</summary>
public partial class Program { }
