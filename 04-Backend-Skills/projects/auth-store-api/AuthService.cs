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

    public AuthService(IConfiguration config)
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
    }

    public string CreateToken(string userId, string userName, string role)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secret));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim(ClaimTypes.Name, userName),
            new Claim(ClaimTypes.Role, role),
        };

        var token = new JwtSecurityToken(
            issuer: _issuer,
            audience: _audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
