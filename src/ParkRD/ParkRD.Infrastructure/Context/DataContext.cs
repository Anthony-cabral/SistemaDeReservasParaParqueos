using Microsoft.EntityFrameworkCore;
using ParkRD.Domain.Entities;

namespace ParkRD.Infrastructure.Context
{
    public class DataContext : DbContext
    {
        public DataContext(DbContextOptions<DataContext> options) : base(options)
        {
        }

        public DbSet<Users> Users { get; set; }

        public DbSet<Vehicles> Vehicles { get; set; }

        public DbSet<Parkings> Parkings { get; set; }

        public DbSet<Reservations> Reservations { get; set; }

        public DbSet<Wallets> Wallets { get; set; }

        public DbSet<WalletTransactions> WalletTransactions { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Users>().Property(user => user.Role).HasDefaultValue(UserRoles.User);
            modelBuilder.Entity<Parkings>().Property(parking => parking.HourlyRate).HasPrecision(18, 2);
            modelBuilder.Entity<Parkings>().Property(parking => parking.DailyRate).HasPrecision(18, 2);
            modelBuilder.Entity<Reservations>().HasOne<Parkings>()
                .WithMany()
                .HasForeignKey(reservation => reservation.ParkingId)
                .OnDelete(DeleteBehavior.NoAction);
        }
    }
}
