using System.Globalization;

namespace ParkRD.Application.Dtos
{
    public class ParkingDto
    {
        public int Id { get; set; }

        public string Code { get; set; } = string.Empty;

        public string Status { get; set; } = string.Empty;

        public decimal HourlyRate { get; set; }

        public decimal DailyRate { get; set; }

        public string HourlyRateText => HourlyRate.ToString("0.00", CultureInfo.InvariantCulture);

        public string DailyRateText => DailyRate.ToString("0.00", CultureInfo.InvariantCulture);

        public bool IsActive { get; set; }
    }
}
