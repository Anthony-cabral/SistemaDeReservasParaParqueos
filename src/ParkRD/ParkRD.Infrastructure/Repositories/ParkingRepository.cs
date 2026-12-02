using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using ParkRD.Domain.Entities;
using ParkRD.Infrastructure.Context;
using ParkRD.Infrastructure.Interfaces;

namespace ParkRD.Infrastructure.Repositories
{
    public class ParkingRepository : BaseRepository<Parkings>, IParkingRepository
    {
        public ParkingRepository(DataContext context) : base(context)
        {
        }

        public bool CodeExists(string code, int? id = null)
        {
            var normalizedCode = code.ToUpperInvariant();
            return _context.Parkings.Any(parking => parking.Id != id && parking.Code.Trim().ToUpper() == normalizedCode);
        }

        public IDbContextTransaction BeginWrite()
        {
            return _context.Database.BeginTransaction(IsolationLevel.Serializable);
        }

        public bool TryDelete(Parkings parking)
        {
            Delete(parking);
            try
            {
                SaveChanges();
                return true;
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 })
            {
                _context.Entry(parking).State = EntityState.Unchanged;
                return false;
            }
        }
    }
}
