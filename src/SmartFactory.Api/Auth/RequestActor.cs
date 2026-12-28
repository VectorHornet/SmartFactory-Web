using System.Security.Claims;
using SmartFactory.Application.Abstractions;

namespace SmartFactory.Api.Auth;

public sealed class RequestActor(IHttpContextAccessor accessor) : ICurrentActor
{
    public Guid UserId => Guid.TryParse(accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty;
    public string UserName => accessor.HttpContext?.User.Identity?.Name ?? "system";
    public string IpAddress => accessor.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? "local";
    public string Client => accessor.HttpContext?.Request.Headers.UserAgent.ToString() ?? "initializer";
    public bool HasPermission(string permission) => accessor.HttpContext?.User.HasClaim("permission", permission) == true;
}
