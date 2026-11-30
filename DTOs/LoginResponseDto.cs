namespace LaundryServiceAPI.DTOs
{
    public class LoginResponseDto
    {
        public required string Token { get; set; }
        public string TokenType { get; set; } = "Bearer";
        public DateTime ExpiresAtUtc { get; set; }
    }
}
