using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using LaundryServiceAPI.Authentication;
using LaundryServiceAPI.DTOs;
using LaundryServiceAPI.Models;
using LaundryServiceAPI.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace LaundryServiceAPI.Services
{
    public class AuthService : IAuthService
    {
        private readonly IAuthRepository _authRepository;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly JwtOptions _jwt;
        private readonly TimeProvider _timeProvider;

        public AuthService(IAuthRepository authRepository, IPasswordHasher<User> passwordHasher,
            IOptions<JwtOptions> jwt, TimeProvider timeProvider)
        {
            _authRepository = authRepository;
            _passwordHasher = passwordHasher;
            _jwt = jwt.Value;
            _timeProvider = timeProvider;
        }

        public async Task<LoginResponseDto?> LoginAsync(UserLoginDto request)
        {
            if (string.IsNullOrWhiteSpace(request.Username)) return null;
            var user = await _authRepository.GetByUsernameAsync(request.Username.Trim());
            if (user == null)
            {
                return null;
            }

            var verification = _passwordHasher.VerifyHashedPassword(
                user, Convert.ToBase64String(user.PasswordHash), request.Password);
            if (verification == PasswordVerificationResult.Failed)
            {
                return null;
            }

            if (verification == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash = Convert.FromBase64String(_passwordHasher.HashPassword(user, request.Password));
                _authRepository.Update(user);
                await _authRepository.SaveChangesAsync();
            }

            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var expires = now.AddMinutes(_jwt.ExpirationMinutes);
            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString(CultureInfo.InvariantCulture)),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim("name", user.FullName),
                new Claim("preferred_username", user.Username),
                new Claim("role", user.Role)
            };
            var token = new JwtSecurityToken(
                issuer: _jwt.Issuer,
                audience: _jwt.Audience,
                claims: claims,
                notBefore: now,
                expires: expires,
                signingCredentials: new SigningCredentials(
                    new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key)), SecurityAlgorithms.HmacSha256));

            return new LoginResponseDto
            {
                Token = new JwtSecurityTokenHandler().WriteToken(token),
                ExpiresAtUtc = expires
            };
        }
    }
}
