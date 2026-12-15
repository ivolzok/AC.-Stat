using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Backend.Application.Interfaces.Services;
using Microsoft.IdentityModel.Tokens;

namespace Backend.Infrastructure.Services;

internal sealed class JwtTokenService : IJwtTokenService
{
    private readonly SigningCredentials _credentials;
    private readonly string _issuer;
    private readonly string _audience;
    private readonly int _lifetimeHours;

    public JwtTokenService(byte[] key, string issuer, string audience, int lifetimeHours)
    {
        ArgumentNullException.ThrowIfNull(key);

        if (key.Length < 32)
            throw new ArgumentException("Secret key is too short.", nameof(key));

        ArgumentException.ThrowIfNullOrWhiteSpace(issuer);
        ArgumentException.ThrowIfNullOrWhiteSpace(audience);

        if (lifetimeHours <= 0)
            throw new ArgumentOutOfRangeException(nameof(lifetimeHours));

        _credentials = new SigningCredentials(
            new SymmetricSecurityKey(key.ToArray()),
            SecurityAlgorithms.HmacSha256);

        _issuer = issuer;
        _audience = audience;
        _lifetimeHours = lifetimeHours;
    }

    public string GenerateToken(int userId)
    {
        if (userId <= 0)
            throw new ArgumentOutOfRangeException(nameof(userId));

        var now = DateTime.UtcNow;

        var claims = new[]
        {
            new Claim(
                JwtRegisteredClaimNames.Sub,
                userId.ToString(CultureInfo.InvariantCulture)),
            new Claim(
                JwtRegisteredClaimNames.Iat,
                EpochTime.GetIntDate(now).ToString(CultureInfo.InvariantCulture),
                ClaimValueTypes.Integer64)
        };

        var token = new JwtSecurityToken(
            issuer: _issuer,
            audience: _audience,
            claims: claims,
            expires: now.AddHours(_lifetimeHours),
            signingCredentials: _credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
