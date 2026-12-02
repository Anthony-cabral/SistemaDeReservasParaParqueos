using NUnit.Framework;
using ParkRD.Selenium.Helpers;

namespace ParkRD.Selenium.Tests
{
    [SetUpFixture]
    public class TestRun
    {
        public static TestReport Report { get; private set; } = null!;

        [OneTimeSetUp]
        public void Start()
        {
            Report = new TestReport();
        }

        [OneTimeTearDown]
        public void Finish()
        {
            Report?.Finish();
        }
    }
}
