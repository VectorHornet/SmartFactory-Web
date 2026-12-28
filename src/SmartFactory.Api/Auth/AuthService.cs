using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SmartFactory.Contracts.Platform;
using SmartFactory.Domain.Common;
using SmartFactory.Domain.Identity;
using SmartFactory.Infrastructure.Persistence;
using SmartFactory.Infrastructure.Services;

namespace SmartFactory.Api.Auth;

public sealed class AuthService(SmartFactoryDbContext db, JwtSettings settings, MutationExecutor mutations,
    SmartFactory.Application.Abstractions.ICurrentActor actor)
{
    private static readonly string DummyHash = PasswordService.Hash("TimingOnlyPassword123!");

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        Guard.Against(string.IsNullOrWhiteSpace(request.UserName) || request.UserName.Length > 100 || string.IsNullOrEmpty(request.Password) || request.Password.Length > 128,
            "INVALID_CREDENTIALS", "用户名或密码错误。");
        var normalized = request.UserName.Trim().ToUpperInvariant();
        var user = await db.Users.Include(x => x.UserRoles).ThenInclude(x => x.Role).SingleOrDefaultAsync(x => x.NormalizedUserName == normalized, ct);
        var valid = PasswordService.Verify(request.Password, user?.PasswordHash ?? DummyHash);
        var now = DateTimeOffset.UtcNow;
        if (user is null || !valid || !user.IsEnabled || user.LockedUntil > now)
        {
            if (user is not null && (user.LockedUntil is null || user.LockedUntil <= now))
            {
                user.FailedLoginCount++;
                if (user.FailedLoginCount >= 5) user.LockedUntil = now.AddMinutes(5);
                await db.SaveChangesAsync(ct);
            }
            throw new DomainException("INVALID_CREDENTIALS", "用户名或密码错误，或账户暂时不可用。", 401);
        }
        user.FailedLoginCount = 0;
        user.LockedUntil = null;
        var session = new AuthSession { UserId = user.Id, ExpiresAt = now.AddMinutes(settings.LifetimeMinutes) };
        db.AuthSessions.Add(session);
        db.AuditLogs.Add(new AuditLog { ActorId = user.Id, ActorName = user.UserName, Action = "Login", EntityType = "User", EntityId = user.Id.ToString(), Summary = "用户登录", IpAddress = actor.IpAddress, Client = actor.Client[..Math.Min(actor.Client.Length, 500)] });
        await db.SaveChangesAsync(ct);
        var claims = new[] { new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()), new Claim(JwtRegisteredClaimNames.Jti, session.Id.ToString()), new Claim(JwtRegisteredClaimNames.UniqueName, user.UserName) };
        var token = new JwtSecurityToken(settings.Issuer, settings.Audience, claims, now.UtcDateTime, session.ExpiresAt.UtcDateTime,
            new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SigningKey)), SecurityAlgorithms.HmacSha256));
        return new(new JwtSecurityTokenHandler().WriteToken(token), session.ExpiresAt, ToInfo(user));
    }

    public async Task LogoutAsync(ClaimsPrincipal principal, CancellationToken ct)
    {
        var sessionId = Guid.Parse(principal.FindFirstValue(JwtRegisteredClaimNames.Jti)!);
        var session = await db.AuthSessions.FindAsync([sessionId], ct);
        if (session is not null) session.RevokedAt = DateTimeOffset.UtcNow;
        mutations.Audit("Logout", "User", principal.FindFirstValue(ClaimTypes.NameIdentifier)!, "用户退出");
        await db.SaveChangesAsync(ct);
    }

    public static string[] UserPermissions(User user) => user.UserRoles.SelectMany(x => JsonSerializer.Deserialize<string[]>(x.Role.PermissionsJson) ?? []).Distinct().Order().ToArray();

    public static UserInfo ToInfo(User user) => new(user.Id, user.UserName, user.DisplayName, user.IsEnabled,
        user.UserRoles.Select(x => x.RoleId).ToArray(), user.UserRoles.Select(x => x.Role.Code).ToArray(), UserPermissions(user), Convert.ToBase64String(user.Version));
}
