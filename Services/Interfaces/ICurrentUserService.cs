namespace TechStoreWebApi.Services.Interfaces
{
    public interface ICurrentUserService
    {
        bool IsAuthenticated { get; }

        Guid? UserId { get; }

        string? Email { get; }

        bool IsInRole(string roleName);
    }
}