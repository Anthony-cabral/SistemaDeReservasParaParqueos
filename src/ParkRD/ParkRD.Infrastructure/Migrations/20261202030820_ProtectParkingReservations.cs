using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ParkRD.Infrastructure.Migrations
{
    public partial class ProtectParkingReservations : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Reservations_ParkingId",
                table: "Reservations",
                column: "ParkingId");

            migrationBuilder.Sql("""
                IF EXISTS (
                    SELECT 1
                    FROM [Reservations] AS [r]
                    LEFT JOIN [Parkings] AS [p] ON [p].[Id] = [r].[ParkingId]
                    WHERE [p].[Id] IS NULL
                )
                    ALTER TABLE [Reservations] WITH NOCHECK
                    ADD CONSTRAINT [FK_Reservations_Parkings_ParkingId]
                    FOREIGN KEY ([ParkingId]) REFERENCES [Parkings] ([Id]);
                ELSE
                    ALTER TABLE [Reservations] WITH CHECK
                    ADD CONSTRAINT [FK_Reservations_Parkings_ParkingId]
                    FOREIGN KEY ([ParkingId]) REFERENCES [Parkings] ([Id]);
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Reservations_Parkings_ParkingId",
                table: "Reservations");

            migrationBuilder.DropIndex(
                name: "IX_Reservations_ParkingId",
                table: "Reservations");
        }
    }
}
