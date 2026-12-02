using NUnit.Framework;
using ParkRD.Selenium.Helpers;

namespace ParkRD.Selenium.Tests
{
    public class LoginTests : SeleniumTest
    {
        [Test]
        [Scenario("HU-01", "CP-01", "PRD-14", ScenarioAttribute.Correct, "Iniciar sesión con ambos roles, comprobar su panel y verificar la sesión al recargar.")]
        public void CP01_LoginValid()
        {
            Login.Enter(Settings.AdminEmail, Settings.AdminPassword);
            Assert.That(Login.WaitForHeading("Panel administrativo"), Is.EqualTo("Panel administrativo"));
            Assert.That(Login.CanManageParkings(), Is.True);

            Driver.Navigate().Refresh();
            Assert.That(Login.WaitForHeading("Panel administrativo"), Is.EqualTo("Panel administrativo"));
            Login.SignOut();

            Driver.Navigate().Refresh();
            Assert.That(Login.WaitForHeading("Acceso al sistema"), Is.EqualTo("Acceso al sistema"));
            Login.Enter(Settings.UserEmail, Settings.UserPassword);
            Assert.That(Login.WaitForHeading("Reserva tu espacio de parqueo"), Is.EqualTo("Reserva tu espacio de parqueo"));
            Assert.That(Login.CanManageParkings(), Is.False);
        }

        [Test]
        [Scenario("HU-01", "CP-02", "PRD-15", ScenarioAttribute.Negative, "Rechazar la contraseña incorrecta de un correo registrado.")]
        public void CP02_LoginInvalid()
        {
            const string error = "El correo electrónico o la contraseña son incorrectos.";
            Login.Enter(Settings.AdminEmail, Guid.NewGuid().ToString());
            Assert.That(Login.WaitForError(error), Is.EqualTo(error));
            Assert.That(Login.WaitForHeading("Acceso al sistema"), Is.EqualTo("Acceso al sistema"));
            Assert.That(Login.CanManageParkings(), Is.False);
        }

        [Test]
        [Scenario("HU-01", "CP-03", "PRD-16", ScenarioAttribute.Boundary, "Comprobar las validaciones individuales del correo y la contraseña vacíos.")]
        public void CP03_LoginBoundaries()
        {
            const string emailRequired = "El correo electrónico es obligatorio.";
            const string passwordRequired = "La contraseña es obligatoria.";

            Login.Enter(string.Empty, "valor-de-prueba");
            Assert.That(Login.WaitForError(emailRequired), Is.EqualTo(emailRequired));

            Login.Enter(Settings.AdminEmail, string.Empty);
            Assert.That(Login.WaitForError(passwordRequired), Is.EqualTo(passwordRequired));
            Assert.That(Login.WaitForHeading("Acceso al sistema"), Is.EqualTo("Acceso al sistema"));
        }
    }
}
