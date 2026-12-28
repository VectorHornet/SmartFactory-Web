using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SmartFactory.Application.Abstractions;
using SmartFactory.Contracts.Platform;
using SmartFactory.Domain.Common;
using SmartFactory.Domain.Identity;
using SmartFactory.Infrastructure.Persistence;
using SmartFactory.Infrastructure.Services;

namespace SmartFactory.Api.Auth;

public sealed class SystemService(SmartFactoryDbContext db, MutationExecutor mutations, ICurrentActor actor)
{
    public async Task<PageResult<UserInfo>> UsersAsync(ListQuery query, CancellationToken ct)
    {
        var source = db.Users.AsNoTracking().Include(x => x.UserRoles).ThenInclude(x => x.Role).AsSplitQuery();
        if (!string.IsNullOrWhiteSpace(query.Search)) source = source.Where(x => x.UserName.Contains(query.Search) || x.DisplayName.Contains(query.Search));
        var page = await source.Sort(query, "UserName", "UserName", "DisplayName", "UpdatedAt").PageAsync(query, ct);
        return new(page.Items.Select(AuthService.ToInfo).ToArray(), page.Total, page.Page, page.PageSize);
    }

    public async Task<UserInfo> SaveUserAsync(Guid? id, UserRequest request, string? key, CancellationToken ct)
    {
        var savedId = await mutations.ExecuteAsync("users:" + id, key, request, async token =>
        {
            var entity = id.HasValue ? Guard.Found(await db.Users.Include(x => x.UserRoles).ThenInclude(x => x.Role).SingleOrDefaultAsync(x => x.Id == id, token)) : new User();
            var before = id.HasValue ? new { entity.UserName, entity.DisplayName, entity.IsEnabled, Roles = entity.UserRoles.Select(x => x.Role.Code).ToArray() } : null;
            if (id.HasValue) mutations.CheckVersion(entity, request.Version);
            var userName = Guard.Text(request.UserName, "userName", 100);
            Guard.Against(!System.Text.RegularExpressions.Regex.IsMatch(userName, "^[A-Za-z0-9_.-]{3,100}$"), "INVALID_USERNAME", "用户名需3～100位字母、数字、点、下划线或连字符。", new { field = "userName" });
            var roleIds = request.RoleIds?.Distinct().ToArray() ?? [];
            Guard.Against(roleIds.Length == 0 || roleIds.Length > 20, "INVALID_ROLES", "请选择1～20个有效角色。");
            var roles = await db.Roles.Where(x => roleIds.Contains(x.Id)).ToListAsync(token);
            Guard.Against(roles.Count != roleIds.Length, "INVALID_ROLES", "部分角色不存在。");
            if (id.HasValue && entity.UserRoles.Any(x => x.Role.Code == "Admin") && (!request.IsEnabled || roles.All(x => x.Code != "Admin")))
            {
                var otherAdmin = await db.Users.AnyAsync(x => x.Id != entity.Id && x.IsEnabled && x.UserRoles.Any(r => r.Role.Code == "Admin"), token);
                Guard.Against(!otherAdmin, "LAST_ADMIN", "不能停用或移除最后一名管理员。");
            }
            entity.UserName = userName; entity.NormalizedUserName = userName.ToUpperInvariant();
            entity.DisplayName = Guard.Text(request.DisplayName, "displayName"); entity.IsEnabled = request.IsEnabled;
            if (!id.HasValue || !string.IsNullOrEmpty(request.Password)) entity.PasswordHash = PasswordService.Hash(request.Password ?? "");
            if (id.HasValue)
            {
                // Role-only edits must also advance the user's concurrency token.
                entity.UpdatedAt = DateTimeOffset.UtcNow;
                db.UserRoles.RemoveRange(entity.UserRoles.Where(x => !roleIds.Contains(x.RoleId)));
                foreach (var roleId in roleIds.Where(roleId => entity.UserRoles.All(x => x.RoleId != roleId))) entity.UserRoles.Add(new UserRole { UserId = entity.Id, RoleId = roleId });
                foreach (var session in await db.AuthSessions.Where(x => x.UserId == entity.Id && x.RevokedAt == null).ToListAsync(token)) session.RevokedAt = DateTimeOffset.UtcNow;
            }
            else { foreach (var roleId in roleIds) entity.UserRoles.Add(new UserRole { UserId = entity.Id, RoleId = roleId }); db.Users.Add(entity); }
            mutations.Audit(id.HasValue ? "UpdateUser" : "CreateUser", "User", entity.Id, "维护用户与角色分配", before,
                new { entity.UserName, entity.DisplayName, entity.IsEnabled, Roles = roles.Select(x => x.Code).ToArray(), PasswordChanged = !string.IsNullOrEmpty(request.Password) });
            return entity.Id;
        }, ct);
        return AuthService.ToInfo(Guard.Found(await db.Users.AsNoTracking().Include(x => x.UserRoles).ThenInclude(x => x.Role).SingleOrDefaultAsync(x => x.Id == savedId, ct)));
    }

    public async Task<PageResult<RoleInfo>> RolesAsync(ListQuery query, CancellationToken ct)
    {
        var source = db.Roles.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search)) source = source.Where(x => x.Code.Contains(query.Search) || x.Name.Contains(query.Search));
        var page = await source.Sort(query, "Code", "Code", "Name", "UpdatedAt").PageAsync(query, ct);
        return new(page.Items.Select(RoleView).ToArray(), page.Total, page.Page, page.PageSize);
    }

    public async Task<RoleInfo> SaveRoleAsync(Guid? id, RoleRequest request, string? key, CancellationToken ct)
    {
        var savedId = await mutations.ExecuteAsync("roles:" + id, key, request, async token =>
        {
            var entity = id.HasValue ? Guard.Found(await db.Roles.FindAsync([id.Value], token)) : new Role();
            var before = id.HasValue ? RoleView(entity) : null;
            if (id.HasValue) mutations.CheckVersion(entity, request.Version);
            var permissions = request.Permissions?.Distinct().ToArray() ?? [];
            Guard.Against(permissions.Except(Permissions.All).Any(), "INVALID_PERMISSIONS", "权限包含未定义项。");
            Guard.Against(entity.IsBuiltIn && entity.Code != request.Code, "BUILTIN_ROLE", "内置角色编码不可更改。");
            Guard.Against(entity.Code == "Admin" && Permissions.All.Except(permissions).Any(), "ADMIN_PERMISSIONS", "管理员必须保留全部权限。");
            entity.Code = Guard.Text(request.Code, "code", 60); entity.Name = Guard.Text(request.Name, "name");
            entity.PermissionsJson = JsonSerializer.Serialize(permissions);
            if (!id.HasValue) db.Roles.Add(entity);
            mutations.Audit(id.HasValue ? "UpdateRole" : "CreateRole", "Role", entity.Id, "维护角色权限", before, RoleView(entity));
            return entity.Id;
        }, ct);
        return RoleView(Guard.Found(await db.Roles.AsNoTracking().SingleOrDefaultAsync(x => x.Id == savedId, ct)));
    }

    public async Task<PageResult<object>> AuditAsync(ListQuery query, CancellationToken ct)
    {
        var source = db.AuditLogs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search)) source = source.Where(x => x.ActorName.Contains(query.Search) || x.Action.Contains(query.Search) || x.Summary.Contains(query.Search));
        var page = await source.Sort(query, "OccurredAt", "OccurredAt", "ActorName", "Action", "EntityType").PageAsync(query, ct);
        return new(page.Items.Cast<object>().ToArray(), page.Total, page.Page, page.PageSize);
    }

    public async Task<UserInfo> MeAsync(CancellationToken ct) => AuthService.ToInfo(Guard.Found(await db.Users.AsNoTracking().Include(x => x.UserRoles).ThenInclude(x => x.Role).SingleOrDefaultAsync(x => x.Id == actor.UserId, ct)));
    private static RoleInfo RoleView(Role role) => new(role.Id, role.Code, role.Name, JsonSerializer.Deserialize<string[]>(role.PermissionsJson) ?? [], role.IsBuiltIn, Convert.ToBase64String(role.Version));
}
