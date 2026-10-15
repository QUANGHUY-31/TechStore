namespace TechStoreWebApi.DTOs.Auth
{
    public class CurrentUserResponse
    {
        public Guid UserId { get; set; }

        public string? Email { get; set; }

        public IReadOnlyCollection<string> Roles { get; set; } = Array.Empty<string>();
    }
}