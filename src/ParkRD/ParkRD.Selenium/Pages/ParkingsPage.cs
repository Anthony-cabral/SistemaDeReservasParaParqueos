using OpenQA.Selenium;

namespace ParkRD.Selenium.Pages
{
    public class ParkingsPage : BrowserPage
    {
        private static readonly By Navigation = By.CssSelector("[data-testid='parking-navigation']");
        private static readonly By Form = By.CssSelector("[data-testid='parking-form']");
        private static readonly By Code = By.CssSelector("[data-testid='parking-form'] [name='code']");
        private static readonly By Hourly = By.CssSelector("[data-testid='parking-form'] [name='hourlyRate']");
        private static readonly By Daily = By.CssSelector("[data-testid='parking-form'] [name='dailyRate']");
        private static readonly By Search = By.CssSelector("[data-testid='parking-search']");
        private static readonly By Submit = By.CssSelector("[data-testid='parking-form'] button[type='submit']");
        private static readonly By Rows = By.CssSelector("[data-testid='parking-row']");
        private static readonly By Empty = By.CssSelector("[data-testid='parking-empty']");
        private static readonly By FormError = By.CssSelector("[data-testid='parking-form'] [role='alert']");
        private static readonly By Result = By.CssSelector("[data-testid='parking-form'] [role='status']");
        private static readonly By ListError = By.CssSelector("[data-testid='parking-list'] [role='alert']");
        private static readonly By Retry = By.CssSelector("[data-testid='parking-list'] button");
        private static readonly By Dialog = By.CssSelector("[role='dialog']");

        public ParkingsPage(IWebDriver driver, TimeSpan timeout) : base(driver, timeout)
        {
        }

        public void Open()
        {
            Click(Navigation);
            Visible(Form);
        }

        public void Reload()
        {
            Driver.Navigate().Refresh();
            Open();
        }

        public void Save(string code, string hourlyRate, string dailyRate)
        {
            Fill(Code, code);
            Fill(Hourly, hourlyRate);
            Fill(Daily, dailyRate);
            Click(Submit);
        }

        public void SearchFor(string code)
        {
            Fill(Search, code);
        }

        public string WaitForError(string expected)
        {
            return Text(FormError, expected);
        }

        public string WaitForResult(string expected)
        {
            return Text(Result, expected);
        }

        public string WaitForEmpty(string expected = "No hay parqueos registrados.")
        {
            return Text(Empty, expected);
        }

        public string WaitForLoadError()
        {
            return Text(ListError, "No se pudo cargar el listado de parqueos.");
        }

        public void RetryLoad()
        {
            Click(Retry);
        }

        public int RowCount()
        {
            return Driver.FindElements(Rows).Count;
        }

        public IReadOnlyList<string> ReadRates(string code)
        {
            return Wait.Until(_ => FindRow(code)?.FindElements(By.TagName("td"))
                .Skip(2).Take(2).Select(cell => cell.Text).ToArray())!;
        }

        public void Edit(string code)
        {
            ClickRowButton(code, "Editar");
        }

        public string RequestDeletion(string code)
        {
            ClickRowButton(code, "Eliminar");
            return Visible(Dialog).Text;
        }

        public void ConfirmDeletion(bool confirm)
        {
            var caption = confirm ? "Sí, continuar" : "Cancelar";
            Click(By.XPath($"//*[@role='dialog']//button[normalize-space()='{caption}']"));
            Wait.Until(driver => driver.FindElements(Dialog).Count == 0);
        }

        private IWebElement? FindRow(string code)
        {
            return Driver.FindElements(Rows).FirstOrDefault(row => row.FindElements(By.TagName("td"))[1].Text == code);
        }

        private void ClickRowButton(string code, string caption)
        {
            Wait.Until(_ =>
            {
                var button = FindRow(code)?.FindElements(By.TagName("button"))
                    .FirstOrDefault(item => item.Text == caption && item.Displayed && item.Enabled);
                if (button == null)
                {
                    return false;
                }

                button.Click();
                return true;
            });
        }
    }
}
