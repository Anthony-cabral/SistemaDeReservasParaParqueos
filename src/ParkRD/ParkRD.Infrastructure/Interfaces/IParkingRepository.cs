using Microsoft.EntityFrameworkCore.Storage;
using ParkRD.Domain.Entities;

namespace ParkRD.Infrastructure.Interfaces
{
    public interface IParkingRepository : IBaseRepository<Parkings>
    {
        bool CodeExists(string code, int? id = null);

        IDbContextTransaction BeginWrite();

        bool TryDelete(Parkings parking);
    }
}
