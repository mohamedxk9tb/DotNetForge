// AuthService.cs - JWT token creation for auth-store-api.
// .NET 10, C# 14, nullable enabled.
// WARNING: demo code for learning only. Real apps must hash passwords,
// use refresh tokens, and store users in a database.

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

public sealed class AuthService
{
    private readonly string _secret;
    private readonly string _issuer;
    private readonly string _audience;
    private readonly TimeProvider _time;

    public AuthService(IConfiguration config, TimeProvider time)
    {
        // Read the secret from config only. Never hard-code it.
        // Set it with: dotnet user-secrets set "Jwt:Key" "a-long-random-dev-secret"
        // I fail fast with a clear message when the secret is missing
        // or too short, instead of crashing later with a null error.
        _secret = config["Jwt:Key"]!;
        if (string.IsNullOrWhiteSpace(_secret) || _secret.Length < 32)
        {
            throw new InvalidOperationException(
                "Jwt:Key is missing or too short. Set a long random secret (at least 32 characters) with: " +
                "dotnet user-secrets set \"Jwt:Key\" \"<long random secret>\"");
        }

        _issuer = config["Jwt:Issuer"] ?? "DotNetForge";
        // Issuer and audience are two different values on purpose:
        // the issuer is who made the token, the audience is who the
        // token is for. Using the same value for both hides a real
        // check, so I keep them apart.
        _audience = config["Jwt:Audience"] ?? "DotNetForge-Api";
        // TimeProvider, not DateTime.UtcNow: tests can freeze the clock
        // with a FakeTimeProvider instead of waiting for a token to expire.
        _time = time;
    }

    public string CreateToken(string userId, string userName, string role)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secret));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        // I write the short standard names into the token itself:
        // "sub" for the user id, "name" for the display name, "role" for
        // the role. With MapInboundClaims = false they arrive exactly as
        // written, so I read them back by these same short names — never
        // by the long ClaimTypes.* names, which this token does not carry.
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId),
            new Claim("name", userName),
            new Claim("role", role),
        };

        var token = new JwtSecurityToken(
            issuer: _issuer,
            audience: _audience,
            claims: claims,
            expires: _time.GetUtcNow().AddMinutes(15).UtcDateTime,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
