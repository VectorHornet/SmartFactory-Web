using System.Diagnostics;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.RateLimiting;
using Serilog;
using Serilog.Formatting.Json;
using SmartFactory.Api.Auth;
using SmartFactory.Api.Diagnostics;
using SmartFactory.Api.Modules;
using SmartFactory.Api.Realtime;
using SmartFactory.Application.Abstractions;
using SmartFactory.Contracts;
using SmartFactory.Domain.Common;
using SmartFactory.Infrastructure;
using SmartFactory.Infrastructure.Persistence;
using SmartFactory.Infrastructure.Services;

var initialize = args.Contains("--initialize", StringComparer.Ordinal);
var builder = WebApplication.CreateBuilder(args.Where(x => x != "--initialize").ToArray());
if (!File.Exists(Path.Combine(builder.Environment.ContentRootPath, "appsettings.json")))
{
    builder.Configuration.AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.json"), optional: true, reloadOnChange: false);
    builder.Configuration.AddEnvironmentVariables();
}
var localSettings = Environment.GetEnvironmentVariable("SMARTFACTORY_SETTINGS");
if (string.IsNullOrWhiteSpace(localSettings) && builder.Environment.IsDevelopment())
{
    // F5 uses the same explicitly initialized development database as the launcher.
    // Tests and production never auto-discover a developer's local credentials.
    var developmentSettings = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, "../../data/dev-settings.json"));
    if (File.Exists(developmentSettings)) localSettings = developmentSettings;
}
if (!string.IsNullOrWhiteSpace(localSettings)) builder.Configuration.AddJsonFile(localSettings, optional: false, reloadOnChange: false);
// Explicit environment/launch-profile and command-line values override local defaults.
builder.Configuration.AddEnvironmentVariables();
builder.Configuration.AddCommandLine(args.Where(x => x != "--initialize").ToArray());
builder.Services.AddSerilog((services, configuration) => configuration
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .WriteTo.Console(new JsonFormatter()));
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddBusinessServices();
builder.Services.AddFactoryAuthentication(builder.Configuration, builder.Environment);
builder.Services.AddScoped<SystemService>();
builder.Services.AddSignalR();
builder.Services.AddSingleton<IChangePublisher, SignalRChangePublisher>();
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options => options.MultipartBodyLengthLimit = 13 * 1024 * 1024);
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 13 * 1024 * 1024);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);

var app = builder.Build();
if (initialize)
{
    using var scope = app.Services.CreateScope();
    var configuredConnection = builder.Configuration.GetConnectionString("SmartFactory");
    var initializationConnection = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(configuredConnection) { InitialCatalog = "master" };
    var readiness = await new SqlServerReadinessProbe(initializationConnection.ConnectionString, scope.ServiceProvider.GetRequiredService<ILogger<SqlServerReadinessProbe>>(), builder.Configuration.GetValue<int?>("Database:MinimumMajorVersion") ?? 16).CheckAsync(CancellationToken.None);
    if (!readiness.Ready) throw new InvalidOperationException(readiness.Description);
    var adminPassword = builder.Configuration["Bootstrap:AdminPassword"] ?? throw new InvalidOperationException("Bootstrap:AdminPassword is required.");
    var demo = builder.Configuration.GetValue<bool>("Bootstrap:DemoData");
    await DatabaseInitializer.InitializeAsync(scope.ServiceProvider.GetRequiredService<SmartFactoryDbContext>(), adminPassword, builder.Configuration["Bootstrap:DemoPassword"], demo, CancellationToken.None);
    if (demo)
    {
        var root = builder.Configuration["RepositoryRoot"] ?? Directory.GetCurrentDirectory();
        await scope.ServiceProvider.GetRequiredService<BusinessDemoSeeder>().SeedAsync(Path.Combine(root, "samples", "vision-images"), CancellationToken.None);
    }
    app.Logger.LogInformation("Database migrations and initialization completed; existing users were preserved");
    return;
}
app.Use(async (context, next) =>
{
    var traceId = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;
    context.Response.OnStarting(() =>
    {
        context.Response.Headers["X-Trace-Id"] = traceId;
        return Task.CompletedTask;
    });
    using (Serilog.Context.LogContext.PushProperty("TraceId", traceId))
    {
        await next(context);
    }
});
app.UseSerilogRequestLogging(options =>
{
    options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";
    options.GetLevel = (context, _, exception) => exception is not null || context.Response.StatusCode >= 500
        ? Serilog.Events.LogEventLevel.Error
        : context.Response.StatusCode >= 400 ? Serilog.Events.LogEventLevel.Warning
        : context.Request.Path.StartsWithSegments("/telemetry") || context.Request.Path.StartsWithSegments("/health") ||
          context.Request.Path.StartsWithSegments("/api/v1/telemetry") || context.Request.Path.Value?.EndsWith("/heartbeat", StringComparison.Ordinal) == true
            ? Serilog.Events.LogEventLevel.Debug : Serilog.Events.LogEventLevel.Information;
});
app.UseExceptionHandler();
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/health"))
        context.Response.Headers.CacheControl = "no-store";
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    await next(context);
});
if (!app.Environment.IsDevelopment() && !app.Environment.IsEnvironment("Testing"))
{
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseStatusCodePages(async context =>
{
    var response = context.HttpContext.Response;
    await response.WriteAsJsonAsync(new ApiError(
        $"HTTP_{response.StatusCode}", response.StatusCode == 404 ? "请求的接口不存在。" : "请求未完成。",
        Activity.Current?.TraceId.ToString() ?? context.HttpContext.TraceIdentifier));
});
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
var webRoot = builder.Configuration["Web:Root"] ?? Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "../../web/SmartFactory.Web/dist"));
if (Directory.Exists(webRoot))
{
    var files = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(webRoot);
    app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = files });
    app.UseStaticFiles(new StaticFileOptions { FileProvider = files });
}
app.MapPlatformEndpoints();
app.MapBusinessEndpoints();
app.MapHub<FactoryHub>("/hubs/factory");

app.MapGet("/health/live", () => Results.Ok(new
{
    status = "Healthy",
    service = "SmartFactory.Api",
    checkedAt = DateTimeOffset.UtcNow
}));
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = registration => registration.Tags.Contains("ready"),
    ResponseWriter = async (context, report) => await context.Response.WriteAsJsonAsync(new
    {
        status = report.Status.ToString(),
        service = "SmartFactory.Api",
        checkedAt = DateTimeOffset.UtcNow,
        checks = report.Entries.Select(entry => new
        {
            name = entry.Key,
            status = entry.Value.Status.ToString(),
            description = entry.Value.Description,
            code = entry.Value.Data.GetValueOrDefault("code")
        })
    })
});

app.Logger.LogInformation("SmartFactory platform host started");
app.Run();

public partial class Program;
