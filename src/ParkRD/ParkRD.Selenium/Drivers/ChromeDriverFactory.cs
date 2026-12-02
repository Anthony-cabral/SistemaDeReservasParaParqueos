using OpenQA.Selenium.Chrome;
using ParkRD.Selenium.Configuration;

namespace ParkRD.Selenium.Drivers
{
    public static class ChromeDriverFactory
    {
        public static ChromeDriver Create(TestSettings settings)
        {
            var options = new ChromeOptions
            {
                AcceptInsecureCertificates = settings.BaseUrl.IsLoopback
            };
            options.AddArguments("--window-size=1440,1000", "--disable-notifications");
            options.AddUserProfilePreference("credentials_enable_service", false);
            options.AddUserProfilePreference("profile.password_manager_enabled", false);

            if (settings.Headless)
            {
                options.AddArgument("--headless=new");
            }

            var driver = new ChromeDriver(options);
            driver.Manage().Timeouts().PageLoad = settings.Timeout;
            return driver;
        }
    }
}
