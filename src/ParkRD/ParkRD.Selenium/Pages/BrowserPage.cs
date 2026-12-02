using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace ParkRD.Selenium.Pages
{
    public abstract class BrowserPage
    {
        protected IWebDriver Driver { get; }
        protected WebDriverWait Wait { get; }

        protected BrowserPage(IWebDriver driver, TimeSpan timeout)
        {
            Driver = driver;
            Wait = new WebDriverWait(driver, timeout);
            Wait.IgnoreExceptionTypes(typeof(StaleElementReferenceException));
        }

        protected IWebElement Visible(By selector)
        {
            return Wait.Until(driver => driver.FindElements(selector).FirstOrDefault(element => element.Displayed))!;
        }

        protected void Click(By selector)
        {
            Wait.Until(driver =>
            {
                var element = driver.FindElements(selector).FirstOrDefault(item => item.Displayed && item.Enabled);
                if (element == null)
                {
                    return false;
                }

                element.Click();
                return true;
            });
        }

        protected void Fill(By selector, string value)
        {
            var input = Visible(selector);
            if (!string.IsNullOrEmpty(input.GetDomProperty("value")))
            {
                var selectAll = OperatingSystem.IsMacOS() ? Keys.Command : Keys.Control;
                input.SendKeys(selectAll + "a");
                input.SendKeys(Keys.Backspace);
            }

            if (value.Length > 0)
            {
                input.SendKeys(value);
            }
        }

        protected string Text(By selector, string expected)
        {
            return Wait.Until(driver => driver.FindElements(selector)
                .Where(element => element.Displayed)
                .Select(element => element.Text)
                .FirstOrDefault(text => text == expected))!;
        }
    }
}
