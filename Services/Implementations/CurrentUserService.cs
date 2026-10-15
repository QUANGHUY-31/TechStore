using System.Security.Claims;
using TechStoreWebApi.Services.Interfaces;

namespace TechStoreWebApi.Services.Implementations
{
    public class CurrentUserService : ICurrentUserService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CurrentUserService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;

        public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

        public Guid? UserId
        {
            get
            {
                var userIdValue = Principal?.FindFirstValue(ClaimTypes.NameIdentifier);

                return Guid.TryParse(userIdValue, out var userId) ? userId : null;
            }
        }

        public string? Email => Principal?.FindFirstValue(ClaimTypes.Email);

        public bool IsInRole(string roleName)
        {
            return Principal?.IsInRole(roleName) == true;
        }
    }
}