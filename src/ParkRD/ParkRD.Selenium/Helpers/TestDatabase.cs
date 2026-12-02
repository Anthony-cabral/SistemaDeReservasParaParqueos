using Microsoft.Data.SqlClient;
using ParkRD.Selenium.Configuration;

namespace ParkRD.Selenium.Helpers
{
    public class TestDatabase : IDisposable
    {
        private readonly SqlConnection _connection;
        private readonly string _prefix = $"SEL-{Guid.NewGuid():N}-";
        private bool _ready;

        public TestDatabase(TestSettings settings)
        {
            _connection = new SqlConnection(settings.ConnectionString);
        }

        public async Task OpenAsync(TestSettings settings)
        {
            var uri = new Uri(settings.BaseUrl, "api/auth/csrf");
            using var handler = new HttpClientHandler { AllowAutoRedirect = false };
            if (uri.IsLoopback)
            {
                handler.ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator;
            }

            using var client = new HttpClient(handler) { Timeout = settings.Timeout };
            using var response = await client.GetAsync(uri);
            if (!response.IsSuccessStatusCode ||
                !response.Headers.TryGetValues("X-ParkRD-Test-Database", out var databases) ||
                databases.SingleOrDefault() != settings.DatabaseName)
            {
                throw new InvalidOperationException("El frontend debe apuntar a la API en Testing y a la misma base de pruebas.");
            }

            await _connection.OpenAsync();
            using var lockCommand = _connection.CreateCommand();
            lockCommand.CommandTimeout = 65;
            lockCommand.CommandText = """
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource = N'ParkRD.Selenium', @LockMode = N'Exclusive',
                    @LockOwner = N'Session', @LockTimeout = 60000;
                SELECT @result;
                """;
            if ((int)(await lockCommand.ExecuteScalarAsync())! < 0)
            {
                throw new InvalidOperationException("La base de pruebas está siendo utilizada por otra ejecución.");
            }

            using var countCommand = _connection.CreateCommand();
            countCommand.CommandText = "SELECT COUNT(*) FROM dbo.Parkings;";
            if ((int)(await countCommand.ExecuteScalarAsync())! != 0)
            {
                throw new InvalidOperationException("La base exclusiva debe comenzar sin parqueos.");
            }

            _ready = true;
        }

        public string Code(string label)
        {
            return _prefix + label;
        }

        public void SeedParking(string code, decimal hourlyRate, decimal dailyRate)
        {
            if (!code.StartsWith(_prefix, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Usa un código temporal de este escenario.");
            }

            using var command = _connection.CreateCommand();
            command.CommandText = """
                INSERT INTO dbo.Parkings (Code, Status, HourlyRate, DailyRate, IsActive)
                VALUES (@code, 'Available', @hourlyRate, @dailyRate, 1);
                """;
            command.Parameters.AddWithValue("@code", code);
            command.Parameters.AddWithValue("@hourlyRate", hourlyRate);
            command.Parameters.AddWithValue("@dailyRate", dailyRate);
            command.ExecuteNonQuery();
        }

        public void Dispose()
        {
            try
            {
                if (_ready)
                {
                    using var cleanup = _connection.CreateCommand();
                    cleanup.CommandText = "DELETE FROM dbo.Parkings WHERE Code LIKE @prefix;";
                    cleanup.Parameters.AddWithValue("@prefix", _prefix + "%");
                    cleanup.ExecuteNonQuery();
                }
            }
            finally
            {
                _connection.Dispose();
            }
        }
    }
}
