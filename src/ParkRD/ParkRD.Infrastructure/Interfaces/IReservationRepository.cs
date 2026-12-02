using ParkRD.Domain.Entities;

namespace ParkRD.Infrastructure.Interfaces
{
    public interface IReservationRepository : IBaseRepository<Reservations>
    {
        bool HasByParking(int parkingId);
    }
}
