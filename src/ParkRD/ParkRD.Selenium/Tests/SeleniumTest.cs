using System.Diagnostics;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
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
        private readonly Stopwatch _duration = new();
        private readonly List<string> _screenshots = [];
        private bool _recorded;

        protected ChromeDriver Driver => _driver!;
        protected TestDatabase Database => _database!;
        protected TestSettings Settings { get; private set; } = null!;
        protected LoginPage Login { get; private set; } = null!;

        [SetUp]
        public async Task SetUp()
        {
            _duration.Restart();
            _screenshots.Clear();
            _recorded = false;

            try
            {
                Settings = new TestSettings();
                _database = new TestDatabase(Settings);
                await _database.OpenAsync(Settings);
                _driver = ChromeDriverFactory.Create(Settings);
                Login = new LoginPage(Driver, Settings.Timeout);
                Driver.Navigate().GoToUrl(Settings.BaseUrl);
                Login.WaitForHeading("Acceso al sistema");
            }
            catch (Exception error)
            {
                try
                {
                    Finish(TestStatus.Failed, error.ToString());
                }
                catch (Exception teardownError)
                {
                    throw new AggregateException(error, teardownError);
                }

                throw;
            }
        }

        [TearDown]
        public void TearDown()
        {
            if (!_recorded)
            {
                var result = TestContext.CurrentContext.Result;
                Finish(result.Outcome.Status, $"{result.Message}\n{result.StackTrace}");
            }
        }

        protected void CaptureCheckpoint(string name)
        {
            _screenshots.Add(TestRun.Report.Capture(Driver, TestContext.CurrentContext.Test, name));
        }

        private void Finish(TestStatus outcome, string details)
        {
            _recorded = true;
            var test = TestContext.CurrentContext.Test;
            Exception? teardownError = null;
            try
            {
                if (_driver != null)
                {
                    _screenshots.Add(TestRun.Report.Capture(_driver, test));
                }
            }
            catch (Exception error)
            {
                teardownError = error;
            }

            try
            {
                ReleaseResources();
            }
            catch (Exception error)
            {
                teardownError = teardownError == null ? error : new AggregateException(teardownError, error);
            }

            _duration.Stop();
            if (teardownError != null)
            {
                TestRun.Report.Record(test, TestStatus.Failed, _duration.Elapsed, $"{details}\n{teardownError}", _screenshots);
                throw new InvalidOperationException("No se pudo completar la captura o la limpieza.", teardownError);
            }

            TestRun.Report.Record(test, outcome, _duration.Elapsed, details, _screenshots);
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
