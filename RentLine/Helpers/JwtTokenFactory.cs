using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using RentLine.Entities;

namespace RentLine.Helpers;

public sealed class JwtTokenFactory
{
    private readonly string _secret;

    public JwtTokenFactory(string secret)
    {
        _secret = secret;
    }

    public string Create(User user, DateTime expiresUtc)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secret));
        var token = new JwtSecurityToken(
            issuer: JwtSecret.Issuer,
            audience: JwtSecret.Audience,
            claims:
            [
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, RoleNames.NameOf(user.RoleId))
            ],
            expires: expiresUtc,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
