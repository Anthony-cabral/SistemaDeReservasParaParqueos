using OpenQA.Selenium;

namespace ParkRD.Selenium.Pages
{
    public class LoginPage : BrowserPage
    {
        private static readonly By Email = By.Name("email");
        private static readonly By Password = By.Name("password");
        private static readonly By Submit = By.CssSelector(".login-form button[type='submit']");
        private static readonly By Alert = By.CssSelector(".login-form [role='alert']");
        private static readonly By Heading = By.CssSelector("main h1");
        private static readonly By ParkingNavigation = By.CssSelector("[data-testid='parking-navigation']");
        private static readonly By Logout = By.XPath("//aside//button[normalize-space()='Cerrar sesión']");

        public LoginPage(IWebDriver driver, TimeSpan timeout) : base(driver, timeout)
        {
        }

        public void Enter(string email, string password)
        {
            Fill(Email, email);
            Fill(Password, password);
            Click(Submit);
        }

        public string WaitForHeading(string expected)
        {
            return Text(Heading, expected);
        }

        public string WaitForError(string expected)
        {
            return Text(Alert, expected);
        }

        public bool CanManageParkings()
        {
            return Driver.FindElements(ParkingNavigation).Any(element => element.Displayed);
        }

        public void SignOut()
        {
            Click(Logout);
            WaitForHeading("Acceso al sistema");
        }
    }
}
