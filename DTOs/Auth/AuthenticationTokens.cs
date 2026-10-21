using System.Text.Json.Serialization;

namespace TechStoreWebApi.DTOs.Auth
{
    public class AuthenticationTokens
    {
        public AuthResponse Response { get; set; } = new();

        [JsonIgnore]
        public string RefreshToken { get; set; } = string.Empty;

        [JsonIgnore]
        public DateTime RefreshTokenExpiresAtUtc { get; set; }
    }
}