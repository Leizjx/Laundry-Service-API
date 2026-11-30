using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace LaundryServiceAPI.Authentication
{
    public static class AuthenticationExtensions
    {
        public static IServiceCollection AddJwtAuthentication(
            this IServiceCollection services, IConfiguration configuration, bool isDevelopment)
        {
            var jwt = configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();

            // Development có thể chạy ngay; token cũ hết hiệu lực khi khởi động lại.
            // Các môi trường khác bắt buộc cung cấp khóa riêng qua Jwt__Key.
            if (isDevelopment && string.IsNullOrWhiteSpace(jwt.Key))
            {
                jwt.Key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
            }

            Validator.ValidateObject(jwt, new ValidationContext(jwt), validateAllProperties: true);
            if (Encoding.UTF8.GetByteCount(jwt.Key) < 32)
            {
                throw new InvalidOperationException("Jwt:Key phải có ít nhất 32 byte. Cấu hình bằng biến môi trường Jwt__Key.");
            }

            services.AddSingleton<IOptions<JwtOptions>>(Options.Create(jwt));
            services.AddSingleton(TimeProvider.System);
            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.MapInboundClaims = false;
                    options.Events = new JwtBearerEvents
                    {
                        OnChallenge = context =>
                        {
                            context.HandleResponse();
                            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                            context.Response.Headers.WWWAuthenticate = "Bearer";
                            var message = context.AuthenticateFailure is SecurityTokenExpiredException
                                ? "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại."
                                : context.Request.Headers.ContainsKey("Authorization")
                                    ? "Token không hợp lệ. Vui lòng đăng nhập lại và nhập token vào Authorize."
                                    : "Bạn chưa đăng nhập. Vui lòng đăng nhập và nhập token vào Authorize.";
                            return context.Response.WriteAsJsonAsync(new { message });
                        },
                        OnForbidden = context =>
                        {
                            context.Response.StatusCode = StatusCodes.Status403Forbidden;
                            return context.Response.WriteAsJsonAsync(new
                            {
                                message = "Bạn không có quyền thực hiện thao tác này."
                            });
                        }
                    };
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = jwt.Issuer,
                        ValidAudience = jwt.Audience,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                        ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
                        NameClaimType = "name",
                        RoleClaimType = "role",
                        ClockSkew = TimeSpan.Zero
                    };
                });
            services.AddAuthorization();
            return services;
        }
    }
}
