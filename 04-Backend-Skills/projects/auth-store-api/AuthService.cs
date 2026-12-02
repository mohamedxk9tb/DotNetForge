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

    public AuthService(IConfiguration config)
    {
        // Read the secret from config only. Never hard-code it.
        // Set it with: dotnet user-secrets set "Jwt:Key" "a-long-random-dev-secret"
        _secret = config["Jwt:Key"]
            ?? throw new InvalidOperationException("Jwt:Key is missing.");
        _issuer = config["Jwt:Issuer"] ?? "DotNetForge";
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
            audience: _issuer,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
