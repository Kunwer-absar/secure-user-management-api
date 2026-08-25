using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using SecureUserManagement.Application.Abstractions;

namespace SecureUserManagement.Infrastructure.Security;

public sealed class JwtTokenService(IOptions<JwtOptions> options) : ITokenService
{
    private readonly JwtOptions _o = options.Value;
    public int RefreshTokenDays => _o.RefreshTokenDays;
    public int PasswordResetMinutes => _o.PasswordResetMinutes;

    public AccessTokenResult CreateAccessToken(
        Guid userId,
        string email,
        IReadOnlyCollection<string> roles
    )
    {
        var now = DateTime.UtcNow;
        var exp = now.AddMinutes(_o.AccessTokenMinutes);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(JwtRegisteredClaimNames.Email, email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_o.SigningKey));
        var jwt = new JwtSecurityToken(
            _o.Issuer,
            _o.Audience,
            claims,
            now,
            exp,
            new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        );
        return new(new JwtSecurityTokenHandler().WriteToken(jwt), exp);
    }

    public string CreateOpaqueToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

    public string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
