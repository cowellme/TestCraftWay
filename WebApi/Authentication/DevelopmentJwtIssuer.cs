using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace WebApi.Authentication;

public sealed class DevelopmentJwtIssuer
{
    private const string Issuer = "TestCraftWay.Development";
    private const string Audience = "TestCraftWay.WebApi";
    private readonly SymmetricSecurityKey _key = new(RandomNumberGenerator.GetBytes(32));

    public void ConfigureValidation(JwtBearerOptions options)
    {
        var validation = options.TokenValidationParameters;
        validation.ValidIssuers = [.. validation.ValidIssuers ?? [], Issuer];
        validation.ValidAudiences = [.. validation.ValidAudiences ?? [], Audience];
        validation.IssuerSigningKeys = [.. validation.IssuerSigningKeys ?? [], _key];
    }

    public string CreateToken(EmployeeRole role)
    {
        var roleName = role.ToString();
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audience,
            Expires = DateTime.UtcNow.AddHours(1),
            SigningCredentials = new SigningCredentials(_key, SecurityAlgorithms.HmacSha256),
            Claims = new Dictionary<string, object>
            {
                ["sub"] = $"dev-{roleName}",
                ["role"] = roleName,
                ["jti"] = Guid.NewGuid().ToString()
            }
        });
    }
}
