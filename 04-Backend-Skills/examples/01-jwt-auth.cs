// Example 01 - JWT Auth
// SNIPPET, not a runnable project: copy AuthService and JwtSetup into
// a Minimal API project to run them.
// .NET 10, C# 14, nullable enabled.
// Needs package: Microsoft.AspNetCore.Authentication.JwtBearer
// The secret must come from config (User Secrets or env vars), never from code.

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

public sealed class AuthService
{
    private readonly string _secret;
    private readonly string _issuer;
    private readonly string _audience;
    private readonly TimeProvider _time;

    public AuthService(IConfiguration config, TimeProvider time)
    {
        // Fail fast with a clear message when the secret is missing
        // or too short, instead of crashing later with a null error.
        // I never use config["Jwt:Key"]! without this check.
        _secret = config["Jwt:Key"]!;
        if (string.IsNullOrWhiteSpace(_secret) || _secret.Length < 32)
        {
            throw new InvalidOperationException(
                "Jwt:Key is missing or too short (at least 32 characters).");
        }
        _issuer = config["Jwt:Issuer"] ?? "DotNetForge";
        // Issuer and audience are two different values: the issuer is
        // who made the token, the audience is who it is for.
        _audience = config["Jwt:Audience"] ?? "DotNetForge-Api";
        // TimeProvider, not DateTime.UtcNow: tests can freeze the clock
        // with a FakeTimeProvider instead of waiting for a token to expire.
        _time = time;
    }

    public string CreateToken(string userId, string userName, string role)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secret));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            // Short JWT names, written exactly as I read them back:
            // the constructor stores the name as written, so the long
            // ClaimTypes URI would stay long in the token.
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

public static class JwtSetup
{
    // Call this from Program.cs: JwtSetup.AddJwt(builder);
    public static void AddJwt(WebApplicationBuilder builder)
    {
        // The same fail-fast check as in AuthService: a missing or
        // short secret throws here, with a clear message, before any
        // token is created or checked.
        var jwtKey = builder.Configuration["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
        {
            throw new InvalidOperationException(
                "Jwt:Key is missing or too short (at least 32 characters).");
        }

        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<AuthService>();
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                // MapInboundClaims = false: claims arrive exactly as written
                // in the token — no renaming. My tokens carry the short
                // "sub" and "role", and I read them back by those names.
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    NameClaimType = "sub",
                    RoleClaimType = "role",
                    ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "DotNetForge",
                    ValidAudience = builder.Configuration["Jwt:Audience"] ?? "DotNetForge-Api",
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(jwtKey)),
                    // ClockSkew = Zero: the 5-minute default lets an expired
                    // token pass for 5 more minutes — a third of a 15-minute life.
                    ClockSkew = TimeSpan.Zero
                };
            });
        builder.Services.AddAuthorization();
    }
}
