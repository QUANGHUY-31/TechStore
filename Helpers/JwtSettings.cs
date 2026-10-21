namespace TechStoreWebApi.Helpers
{
    public class JwtSettings
    {
        public const string SectionName = "Jwt";

        public string Issuer { get; set; } = string.Empty;

        public string Audience { get; set; } = string.Empty;

        public string Key { get; set; } = string.Empty;

        public int AccessTokenExpirationMinutes { get; set; } = 15;

        public string RefreshTokenKey { get; set; } = string.Empty;

        public int RefreshTokenExpirationDays { get; set; } = 7;
    }
}