using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SmartFactory.Application.Abstractions;
using SmartFactory.Domain.Identity;
using SmartFactory.Infrastructure.Persistence;

namespace SmartFactory.Api.Auth;

public static class AuthenticationSetup
{
    public static IServiceCollection AddFactoryAuthentication(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        var settings = configuration.GetSection("Jwt").Get<JwtSettings>() ?? new();
        if (Encoding.UTF8.GetByteCount(settings.SigningKey) < 32)
        {
            if (!environment.IsDevelopment() && !environment.IsEnvironment("Testing"))
                throw new InvalidOperationException("Jwt:SigningKey must contain at least 32 bytes in production.");
            settings.SigningKey = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(48));
        }
        if (settings.LifetimeMinutes is < 5 or > 1440) throw new InvalidOperationException("JWT lifetime must be 5..1440 minutes.");
        services.AddSingleton(settings);
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentActor, RequestActor>();
        services.AddScoped<AuthService>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = settings.Issuer,
                ValidateAudience = true,
                ValidAudience = settings.Audience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SigningKey)),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(10),
                NameClaimType = ClaimTypes.Name
            };
            options.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    if (context.Request.Path.StartsWithSegments("/hubs") && context.Request.Query.TryGetValue("access_token", out var token)) context.Token = token;
                    return Task.CompletedTask;
                },
                OnTokenValidated = async context =>
                {
                    var userIdText = context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub);
                    var sessionIdText = context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Jti);
                    if (!Guid.TryParse(userIdText, out var userId) || !Guid.TryParse(sessionIdText, out var sessionId)) { context.Fail("Invalid session"); return; }
                    var db = context.HttpContext.RequestServices.GetRequiredService<SmartFactoryDbContext>();
                    var ct = context.HttpContext.RequestAborted;
                    var sessionValid = await db.AuthSessions.AnyAsync(x => x.Id == sessionId && x.UserId == userId && x.RevokedAt == null && x.ExpiresAt > DateTimeOffset.UtcNow, ct);
                    var user = await db.Users.AsNoTracking().Include(x => x.UserRoles).ThenInclude(x => x.Role).SingleOrDefaultAsync(x => x.Id == userId, ct);
                    if (!sessionValid || user is null || !user.IsEnabled) { context.Fail("Session revoked"); return; }
                    var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, user.Id.ToString()), new(ClaimTypes.Name, user.UserName), new(JwtRegisteredClaimNames.Jti, sessionId.ToString()) };
                    claims.AddRange(user.UserRoles.Select(x => new Claim(ClaimTypes.Role, x.Role.Code)));
                    claims.AddRange(AuthService.UserPermissions(user).Select(x => new Claim("permission", x)));
                    context.Principal = new ClaimsPrincipal(new ClaimsIdentity(claims, JwtBearerDefaults.AuthenticationScheme));
                }
            };
        });
        services.AddAuthorization(options =>
        {
            foreach (var permission in Permissions.All) options.AddPolicy(permission, policy => policy.RequireAuthenticatedUser().RequireClaim("permission", permission));
        });
        return services;
    }
}
