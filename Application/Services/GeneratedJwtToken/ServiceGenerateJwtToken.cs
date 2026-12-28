using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using c___Api_Example.Models;
using Microsoft.IdentityModel.Tokens;

namespace c___Api_Example.Services
{
    public class ServiceGenerateToken
    {
        private readonly JwtKeyProvider _keyProvider;

        public ServiceGenerateToken(JwtKeyProvider keyProvider)
        {
            _keyProvider = keyProvider;
        }

        public string GenerateToken(UsuarioModel user)
        {
            var credentials = new SigningCredentials(_keyProvider.SecurityKey, SecurityAlgorithms.EcdsaSha256);
            var now = DateTime.UtcNow;

            var claims = new List<Claim>
            {
                new(ClaimTypes.Sid, user.Id.ToString()),
                new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new(JwtRegisteredClaimNames.Iat, EpochTime.GetIntDate(now).ToString(), ClaimValueTypes.Integer64),
                new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
                new("name", user.Nome ?? string.Empty),
                new("status", user.Rule?.ToString() ?? string.Empty),
                new("alarmAuth", user.alarmAuth.ToString()),
            };

            if (user.Rule.HasValue)
            {
                claims.Add(new Claim(ClaimTypes.Role, user.Rule.Value.ToString()));
            }

            var tokenConfig = new JwtSecurityToken(
                issuer: _keyProvider.Issuer,
                audience: _keyProvider.Audience,
                claims: claims,
                notBefore: now,
                expires: now.AddDays(1),
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler().WriteToken(tokenConfig);
        }

        public string GenerateResetToken(int userId, string email)
        {
            var now = DateTime.UtcNow;
            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(JwtRegisteredClaimNames.Iat, EpochTime.GetIntDate(now).ToString(), ClaimValueTypes.Integer64),
                new Claim("type", "reset"),
                new Claim(JwtRegisteredClaimNames.Email, email)
            };

            var creds = new SigningCredentials(_keyProvider.SecurityKey, SecurityAlgorithms.EcdsaSha256);

            var token = new JwtSecurityToken(
                issuer: _keyProvider.Issuer,
                audience: _keyProvider.ResetAudience,
                claims: claims,
                notBefore: now,
                expires: now.AddMinutes(10),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
