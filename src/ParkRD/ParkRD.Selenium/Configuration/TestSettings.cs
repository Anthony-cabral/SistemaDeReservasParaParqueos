using Microsoft.Data.SqlClient;

namespace ParkRD.Selenium.Configuration
{
    public class TestSettings
    {
        public Uri BaseUrl { get; }
        public string ConnectionString { get; }
        public string DatabaseName { get; }
        public string AdminEmail { get; }
        public string AdminPassword { get; }
        public string UserEmail { get; }
        public string UserPassword { get; }
        public bool Headless { get; }
        public TimeSpan Timeout { get; }

        public TestSettings()
        {
            var url = Environment.GetEnvironmentVariable("PARKRD_TEST_BASE_URL") ?? "https://localhost:3000";
            if (!Uri.TryCreate(url, UriKind.Absolute, out var baseUrl) || baseUrl.Scheme != Uri.UriSchemeHttps ||
                baseUrl.AbsolutePath != "/" || !string.IsNullOrEmpty(baseUrl.UserInfo) ||
                !string.IsNullOrEmpty(baseUrl.Query) || !string.IsNullOrEmpty(baseUrl.Fragment))
            {
                throw new InvalidOperationException("PARKRD_TEST_BASE_URL debe ser la URL HTTPS del frontend.");
            }

            var connection = new SqlConnectionStringBuilder(Require("ConnectionStrings__DefaultConnection"));
            if (!connection.InitialCatalog.StartsWith("ParkRD_Selenium_", StringComparison.Ordinal) ||
                connection.InitialCatalog.Length == "ParkRD_Selenium_".Length)
            {
                throw new InvalidOperationException("Configura una base de pruebas con el prefijo ParkRD_Selenium_.");
            }

            var timeout = Environment.GetEnvironmentVariable("PARKRD_TEST_TIMEOUT_SECONDS") ?? "20";
            var headless = Environment.GetEnvironmentVariable("PARKRD_TEST_HEADLESS") ?? "true";
            if (!int.TryParse(timeout, out var seconds) || seconds <= 0 || !bool.TryParse(headless, out var runHeadless))
            {
                throw new InvalidOperationException("Configura el tiempo de espera en segundos positivos y el modo headless como true o false.");
            }

            BaseUrl = baseUrl;
            connection.Pooling = false;
            ConnectionString = connection.ConnectionString;
            DatabaseName = connection.InitialCatalog;
            AdminEmail = Environment.GetEnvironmentVariable("PARKRD_TEST_ADMIN_EMAIL") ?? "selenium-admin@parkrd.example";
            AdminPassword = Require("TestAccounts__AdminPassword");
            UserEmail = Environment.GetEnvironmentVariable("PARKRD_TEST_USER_EMAIL") ?? "selenium-user@parkrd.example";
            UserPassword = Require("TestAccounts__UserPassword");
            Headless = runHeadless;
            Timeout = TimeSpan.FromSeconds(seconds);
        }

        private static string Require(string name)
        {
            var value = Environment.GetEnvironmentVariable(name);
            return !string.IsNullOrWhiteSpace(value)
                ? value
                : throw new InvalidOperationException($"Configura la variable de entorno {name}.");
        }
    }
}
