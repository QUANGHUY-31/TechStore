using System.Security.Claims;

namespace TechStoreWebApi.Helpers;

public static class StaffAccess
{
    public const string Warehouse = "WAREHOUSE_STAFF";
    public const string Managers = "OWNER,ADMIN";
    public const string WarehouseRoles = Managers + "," + Warehouse;
    public static bool CanReadCatalog(this ClaimsPrincipal user) =>
        user.IsInRole("OWNER") || user.IsInRole("ADMIN") || user.IsInRole(Warehouse);
}
