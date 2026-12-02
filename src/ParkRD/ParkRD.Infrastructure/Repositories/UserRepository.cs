using ParkRD.Domain.Entities;
using ParkRD.Infrastructure.Context;
using ParkRD.Infrastructure.Interfaces;

namespace ParkRD.Infrastructure.Repositories
{
    public class UserRepository : BaseRepository<Users>, IUserRepository
    {
        public UserRepository(DataContext context) : base(context)
        {
        }

        public Users? GetByLoginEmail(string normalizedEmail)
        {
            return _context.Users.FirstOrDefault(user => user.IsActive && user.PasswordHash != null &&
                user.Email.Trim().ToUpper() == normalizedEmail);
        }
    }
}
