using SmartFactory.Api.Auth;
using SmartFactory.Contracts.Platform;
using SmartFactory.Domain.Identity;
using SmartFactory.Infrastructure.Services;

namespace SmartFactory.Api.Modules;

public static class PlatformEndpoints
{
    public static void MapPlatformEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("/api/v1");
        api.MapPost("/auth/login", (LoginRequest request, AuthService service, CancellationToken ct) => service.LoginAsync(request, ct)).RequireRateLimiting("login");
        api.MapPost("/auth/logout", async (HttpContext context, AuthService service, CancellationToken ct) => { await service.LogoutAsync(context.User, ct); return Results.NoContent(); }).RequireAuthorization();
        api.MapGet("/auth/me", (SystemService service, CancellationToken ct) => service.MeAsync(ct)).RequireAuthorization();
        api.MapGet("/permissions", () => Permissions.All).RequireAuthorization("system.manage");
        api.MapGet("/users", (HttpRequest request, SystemService service, CancellationToken ct) => service.UsersAsync(Query(request), ct)).RequireAuthorization("system.manage");
        api.MapPost("/users", (UserRequest body, HttpRequest request, SystemService service, CancellationToken ct) => service.SaveUserAsync(null, body, Key(request), ct)).RequireAuthorization("system.manage");
        api.MapPut("/users/{id:guid}", (Guid id, UserRequest body, HttpRequest request, SystemService service, CancellationToken ct) => service.SaveUserAsync(id, body, Key(request), ct)).RequireAuthorization("system.manage");
        api.MapGet("/roles", (HttpRequest request, SystemService service, CancellationToken ct) => service.RolesAsync(Query(request), ct)).RequireAuthorization("system.manage");
        api.MapPost("/roles", (RoleRequest body, HttpRequest request, SystemService service, CancellationToken ct) => service.SaveRoleAsync(null, body, Key(request), ct)).RequireAuthorization("system.manage");
        api.MapPut("/roles/{id:guid}", (Guid id, RoleRequest body, HttpRequest request, SystemService service, CancellationToken ct) => service.SaveRoleAsync(id, body, Key(request), ct)).RequireAuthorization("system.manage");
        api.MapGet("/audit-logs", (HttpRequest request, SystemService service, CancellationToken ct) => service.AuditAsync(Query(request), ct)).RequireAuthorization("system.manage");

        api.MapGet("/organizations", (HttpRequest r, MasterDataService s, CancellationToken ct) => s.OrganizationsAsync(Query(r), ct)).RequireAuthorization("masterdata.read");
        api.MapPost("/organizations", (OrganizationRequest b, HttpRequest r, MasterDataService s, CancellationToken ct) => s.SaveOrganizationAsync(null, b, Key(r), ct)).RequireAuthorization("masterdata.write");
        api.MapPut("/organizations/{id:guid}", (Guid id, OrganizationRequest b, HttpRequest r, MasterDataService s, CancellationToken ct) => s.SaveOrganizationAsync(id, b, Key(r), ct)).RequireAuthorization("masterdata.write");
        api.MapGet("/products", (HttpRequest r, MasterDataService s, CancellationToken ct) => s.ProductsAsync(Query(r), ct)).RequireAuthorization("masterdata.read");
        api.MapPost("/products", (ProductRequest b, HttpRequest r, MasterDataService s, CancellationToken ct) => s.SaveProductAsync(null, b, Key(r), ct)).RequireAuthorization("masterdata.write");
        api.MapPut("/products/{id:guid}", (Guid id, ProductRequest b, HttpRequest r, MasterDataService s, CancellationToken ct) => s.SaveProductAsync(id, b, Key(r), ct)).RequireAuthorization("masterdata.write");
        api.MapGet("/processes", (HttpRequest r, MasterDataService s, CancellationToken ct) => s.ProcessesAsync(Query(r), ct)).RequireAuthorization("masterdata.read");
        api.MapPost("/processes", (ProcessRequest b, HttpRequest r, MasterDataService s, CancellationToken ct) => s.SaveProcessAsync(null, b, Key(r), ct)).RequireAuthorization("masterdata.write");
        api.MapPut("/processes/{id:guid}", (Guid id, ProcessRequest b, HttpRequest r, MasterDataService s, CancellationToken ct) => s.SaveProcessAsync(id, b, Key(r), ct)).RequireAuthorization("masterdata.write");
        api.MapGet("/defects", (HttpRequest r, MasterDataService s, CancellationToken ct) => s.DefectsAsync(Query(r), ct)).RequireAuthorization("masterdata.read");
        api.MapPost("/defects", (DefectRequest b, HttpRequest r, MasterDataService s, CancellationToken ct) => s.SaveDefectAsync(null, b, Key(r), ct)).RequireAuthorization("masterdata.write");
        api.MapPut("/defects/{id:guid}", (Guid id, DefectRequest b, HttpRequest r, MasterDataService s, CancellationToken ct) => s.SaveDefectAsync(id, b, Key(r), ct)).RequireAuthorization("masterdata.write");
        api.MapGet("/routes", (HttpRequest r, MasterDataService s, CancellationToken ct) => s.RoutesAsync(Query(r), ct)).RequireAuthorization("masterdata.read");
        api.MapPost("/routes", (RouteRequest b, HttpRequest r, MasterDataService s, CancellationToken ct) => s.SaveRouteAsync(null, b, Key(r), ct)).RequireAuthorization("masterdata.write");
        api.MapPut("/routes/{id:guid}", (Guid id, RouteRequest b, HttpRequest r, MasterDataService s, CancellationToken ct) => s.SaveRouteAsync(id, b, Key(r), ct)).RequireAuthorization("masterdata.write");
        api.MapGet("/routes/{id:guid}/versions", (Guid id, MasterDataService s, CancellationToken ct) => s.RouteVersionsAsync(id, ct)).RequireAuthorization("masterdata.read");
        api.MapPost("/routes/{id:guid}/versions", (Guid id, RouteVersionRequest b, HttpRequest r, MasterDataService s, CancellationToken ct) => s.CreateRouteVersionAsync(id, b, Key(r), ct)).RequireAuthorization("masterdata.write");
        api.MapPost("/routes/{id:guid}/versions/{number:int}/publish", (Guid id, int number, HttpRequest r, MasterDataService s, CancellationToken ct) => s.PublishRouteVersionAsync(id, number, Key(r), ct)).RequireAuthorization("masterdata.write");
    }

    public static string? Key(HttpRequest request) => request.Headers["Idempotency-Key"].FirstOrDefault();
    public static ListQuery Query(HttpRequest request)
    {
        static int Number(HttpRequest source, string field, int fallback)
        {
            if (!source.Query.ContainsKey(field)) return fallback;
            SmartFactory.Domain.Common.Guard.Against(!int.TryParse(source.Query[field], out var value), "INVALID_PAGING", "分页参数须为整数。", new { field });
            return value;
        }
        return new(Number(request, "page", 1), Number(request, "pageSize", 20), request.Query["search"].FirstOrDefault(), request.Query["sortBy"].FirstOrDefault(), request.Query["sortDirection"].FirstOrDefault());
    }
}
