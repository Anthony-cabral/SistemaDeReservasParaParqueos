using NUnit.Framework;
using OpenQA.Selenium.Chrome;
using ParkRD.Selenium.Configuration;
using ParkRD.Selenium.Drivers;
using ParkRD.Selenium.Helpers;
using ParkRD.Selenium.Pages;

namespace ParkRD.Selenium.Tests
{
    [NonParallelizable]
    public abstract class SeleniumTest
    {
        private ChromeDriver? _driver;
        private TestDatabase? _database;

        protected ChromeDriver Driver => _driver!;
        protected TestDatabase Database => _database!;
        protected TestSettings Settings { get; private set; } = null!;
        protected LoginPage Login { get; private set; } = null!;

        [SetUp]
        public async Task SetUp()
        {
            Settings = new TestSettings();
            _database = new TestDatabase(Settings);

            try
            {
                await _database.OpenAsync(Settings);
                _driver = ChromeDriverFactory.Create(Settings);
                Login = new LoginPage(Driver, Settings.Timeout);
                Driver.Navigate().GoToUrl(Settings.BaseUrl);
                Login.WaitForHeading("Acceso al sistema");
            }
            catch
            {
                ReleaseResources();
                throw;
            }
        }

        [TearDown]
        public void TearDown()
        {
            ReleaseResources();
        }

        private void ReleaseResources()
        {
            try
            {
                _driver?.Dispose();
            }
            finally
            {
                _driver = null;
                try
                {
                    _database?.Dispose();
                }
                finally
                {
                    _database = null;
                }
            }
        }
    }
}
