using System.Security.Claims;
using ParkRD.Domain.Entities;

namespace ParkRD.API.Authentication
{
    public static class UserClaims
    {
        public const string SecurityStamp = "parkrd:security_stamp";

        public static int GetUserId(this ClaimsPrincipal user)
        {
            return int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
        }

        public static bool CanAccessUser(this ClaimsPrincipal user, int id)
        {
            return user.IsInRole(UserRoles.Admin) || user.GetUserId() == id;
        }
    }
}
