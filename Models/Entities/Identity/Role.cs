using System.Collections.Generic;
namespace TechStoreWebApi.Models.Entities.Identity
{
    public class Role
    {
        public short Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
    }
}
