namespace SmartFactory.Api.Auth;

public sealed class JwtSettings
{
    public string Issuer { get; set; } = "SmartFactory";
    public string Audience { get; set; } = "SmartFactory.Clients";
    public string SigningKey { get; set; } = "";
    public int LifetimeMinutes { get; set; } = 480;
}
