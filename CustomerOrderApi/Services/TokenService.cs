using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace CustomerOrderApi.Services
{
    public interface ITokenService
    {
        string CreateToken(IdentityUser user, IList<string> roles);
    }

    public class TokenService : ITokenService
    {
        private readonly IConfiguration _configuration;

        public TokenService(IConfiguration configuration) => _configuration = configuration;

        public string CreateToken(IdentityUser user, IList<string> roles)
        {
            var jwtSettings = _configuration.GetSection("Jwt");

            // Добавляем проверку на null для email
            var claims = new List<Claim>
    {
        new Claim(JwtRegisteredClaimNames.Sub, user.Id),  //Основной идентификатор
        new Claim(ClaimTypes.NameIdentifier, user.Id),   // Дублируем для совместимости
        new Claim(ClaimTypes.Email, user.Email ?? string.Empty) // Защита от null
    };

            // Улучшенное добавление ролей
            if (roles?.Any() == true) // Более безопасная проверка
            {
                claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));
            }

            // Добавляем проверку ключа
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
                jwtSettings["Key"] ?? throw new ArgumentNullException("JWT Key is missing")
            ));

            var token = new JwtSecurityToken(
                issuer: jwtSettings["Issuer"],
                audience: jwtSettings["Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(jwtSettings.GetValue<int>("ExpiresInMinutes", 30)), // Значение по умолчанию
                signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
