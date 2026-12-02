using ParkRD.Domain.Entities;

namespace ParkRD.Infrastructure.Interfaces
{
    public interface IUserRepository : IBaseRepository<Users>
    {
        Users? GetByLoginEmail(string normalizedEmail);
    }
}
