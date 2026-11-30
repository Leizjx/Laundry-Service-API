using System.ComponentModel.DataAnnotations;

namespace LaundryServiceAPI.Authentication
{
    public class JwtOptions
    {
        [Required]
        public string Issuer { get; set; } = "LaundryServiceAPI";

        [Required]
        public string Audience { get; set; } = "LaundryServiceAPI.Client";

        [Required]
        public string Key { get; set; } = string.Empty;

        [Range(1, 1440)]
        public int ExpirationMinutes { get; set; } = 60;
    }
}
