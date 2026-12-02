using ParkRD.Domain.Core;

namespace ParkRD.Domain.Entities
{
    public class Users : BaseEntity
    {
        public string FirstName { get; set; } = string.Empty;

        public string LastName { get; set; } = string.Empty;

        public string NationalId { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string PhoneNumber { get; set; } = string.Empty;

        public string? PasswordHash { get; set; }

        public string Role { get; set; } = UserRoles.User;

        public Guid SecurityStamp { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; }
    }
}
