using System.Security.Claims;
using TechStoreWebApi.Models.Exceptions;

using TechStoreWebApi.Helpers;

namespace TechStoreWebApi.Services.Models;

// Constructed only from the authenticated HTTP/Hub principal, never from a client DTO.
public sealed record ChatActor(Guid UserId, bool IsSupport)
{
    public const string AllowedRoles = "CUSTOMER," + SupportRoles;
    public const string SupportRoles = StaffAccess.WarehouseRoles;

    public static ChatActor FromPrincipal(ClaimsPrincipal? principal)
    {
        if (principal?.Identity?.IsAuthenticated != true ||
            principal.FindFirstValue("token_type") is not null ||
            !Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
            throw new ChatException(401, "Cần đăng nhập bằng access token hợp lệ.");

        var support = principal.IsInRole("OWNER") || principal.IsInRole("ADMIN") || principal.IsInRole(StaffAccess.Warehouse);
        if (!support && !principal.IsInRole("CUSTOMER"))
            throw new ChatException(403, "Bạn không có quyền sử dụng chat.");
        return new ChatActor(id, support);
    }
}
