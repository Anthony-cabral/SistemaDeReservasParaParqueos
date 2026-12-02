using NUnit.Framework;
using ParkRD.Selenium.Helpers;
using ParkRD.Selenium.Pages;

namespace ParkRD.Selenium.Tests
{
    public class ParkingTests : SeleniumTest
    {
        private const string DuplicateCode = "El código de parqueo ya está registrado.";
        private const string InvalidHourlyRate = "La tarifa por hora debe ser mayor que cero, con hasta 16 enteros y 2 decimales.";
        private const string InvalidDailyRate = "La tarifa por día debe ser mayor que cero, con hasta 16 enteros y 2 decimales.";
        private const string EmptyList = "No hay parqueos registrados.";

        [Test]
        [Scenario("HU-02", "CP-04", "PRD-17", ScenarioAttribute.Correct, "Registrar un parqueo con tarifas válidas y verificar que permanece al recargar.")]
        public void CP04_CreateParking()
        {
            var code = Database.Code("CREATE");
            var page = OpenAsAdmin();

            page.Save(code, "35.50", "210");
            Assert.That(page.WaitForResult("Parqueo creado."), Is.EqualTo("Parqueo creado."));
            Assert.That(page.ReadRates(code), Is.EqualTo(new[] { "RD$35.5", "RD$210" }));

            page.Reload();
            Assert.That(page.ReadRates(code), Is.EqualTo(new[] { "RD$35.5", "RD$210" }));
            Assert.That(page.RowCount(), Is.EqualTo(1));
        }

        [Test]
        [Scenario("HU-02", "CP-05", "PRD-18", ScenarioAttribute.Negative, "Rechazar el código existente y comprobar que solo permanece la fila original.")]
        public void CP05_CreateDuplicateParking()
        {
            var code = Database.Code("DUPLICATE");
            Database.SeedParking(code, 50, 250);
            var page = OpenAsAdmin();

            page.Save(code, "75", "300");
            Assert.That(page.WaitForError(DuplicateCode), Is.EqualTo(DuplicateCode));
            Assert.That(page.ReadRates(code), Is.EqualTo(new[] { "RD$50", "RD$250" }));
            Assert.That(page.RowCount(), Is.EqualTo(1));
        }

        [Test]
        [Scenario("HU-02", "CP-06", "PRD-19", ScenarioAttribute.Boundary, "Rechazar RD$0.00 en ambas tarifas y aceptar RD$0.01, el mínimo de decimal(18,2) positivo.")]
        public void CP06_CreateParkingBoundaries()
        {
            var code = Database.Code("CREATE-MIN");
            var page = OpenAsAdmin();
            Assert.That(page.WaitForEmpty(), Is.EqualTo(EmptyList));

            page.Save(code, "0", "0.01");
            Assert.That(page.WaitForError(InvalidHourlyRate), Is.EqualTo(InvalidHourlyRate));
            page.Save(code, "0.01", "0");
            Assert.That(page.WaitForError(InvalidDailyRate), Is.EqualTo(InvalidDailyRate));
            Assert.That(page.RowCount(), Is.Zero);

            page.Save(code, "0.01", "0.01");
            Assert.That(page.WaitForResult("Parqueo creado."), Is.EqualTo("Parqueo creado."));
            Assert.That(page.ReadRates(code), Is.EqualTo(new[] { "RD$0.01", "RD$0.01" }));
        }

        [Test]
        [Scenario("HU-03", "CP-07", "PRD-8", ScenarioAttribute.Correct, "Consultar los códigos y tarifas de dos registros y comprobar la búsqueda por código.")]
        public void CP07_ListParkings()
        {
            var first = Database.Code("NORTE");
            var second = Database.Code("SUR");
            Database.SeedParking(first, 35, 175);
            Database.SeedParking(second, 55, 260);
            var page = OpenAsAdmin();

            Assert.That(page.ReadRates(first), Is.EqualTo(new[] { "RD$35", "RD$175" }));
            Assert.That(page.ReadRates(second), Is.EqualTo(new[] { "RD$55", "RD$260" }));
            Assert.That(page.RowCount(), Is.EqualTo(2));

            page.SearchFor("NORTE");
            Assert.That(page.ReadRates(first), Is.EqualTo(new[] { "RD$35", "RD$175" }));
            Assert.That(page.RowCount(), Is.EqualTo(1));
        }

        [Test]
        [Scenario("HU-03", "CP-08", "PRD-9", ScenarioAttribute.Negative, "Bloquear solo la petición del listado en Chrome, comprobar el error y verificar la recuperación.")]
        public void CP08_ListLoadFailure()
        {
            var code = Database.Code("RECOVERY");
            Database.SeedParking(code, 45, 200);
            var page = OpenAsAdmin();
            Assert.That(page.ReadRates(code), Is.EqualTo(new[] { "RD$45", "RD$200" }));

            Driver.ExecuteCdpCommand("Network.enable", new Dictionary<string, object?>());
            var listUrl = new Uri(Settings.BaseUrl, "api/parkings").AbsoluteUri;
            Driver.ExecuteCdpCommand("Network.setBlockedURLs", new Dictionary<string, object?> { ["urls"] = new[] { listUrl } });
            try
            {
                page.Reload();
                Assert.That(page.WaitForLoadError(), Is.EqualTo("No se pudo cargar el listado de parqueos."));
                Assert.That(page.RowCount(), Is.Zero);
                page.SearchFor("RECOVERY");
                CaptureCheckpoint("ErrorDeCarga");
            }
            finally
            {
                Driver.ExecuteCdpCommand("Network.setBlockedURLs", new Dictionary<string, object?> { ["urls"] = Array.Empty<string>() });
            }

            page.RetryLoad();
            Assert.That(page.ReadRates(code), Is.EqualTo(new[] { "RD$45", "RD$200" }));
            Assert.That(page.RowCount(), Is.EqualTo(1));
        }

        [Test]
        [Scenario("HU-03", "CP-09", "PRD-10", ScenarioAttribute.Boundary, "Verificar el listado realmente vacío y después con un único parqueo.")]
        public void CP09_ListBoundaries()
        {
            var code = Database.Code("ONLY");
            var page = OpenAsAdmin();
            Assert.That(page.WaitForEmpty(), Is.EqualTo(EmptyList));
            Assert.That(page.RowCount(), Is.Zero);

            page.Save(code, "25", "125");
            Assert.That(page.ReadRates(code), Is.EqualTo(new[] { "RD$25", "RD$125" }));
            Assert.That(page.RowCount(), Is.EqualTo(1));
        }

        [Test]
        [Scenario("HU-04", "CP-10", "PRD-20", ScenarioAttribute.Correct, "Modificar código y tarifas y comprobar su persistencia al recargar.")]
        public void CP10_UpdateParking()
        {
            var original = Database.Code("ORIGINAL");
            var updated = Database.Code("UPDATED");
            Database.SeedParking(original, 40, 200);
            var page = OpenAsAdmin();

            page.Edit(original);
            page.Save(updated, "75", "350");
            Assert.That(page.WaitForResult("Parqueo actualizado."), Is.EqualTo("Parqueo actualizado."));

            page.Reload();
            Assert.That(page.ReadRates(updated), Is.EqualTo(new[] { "RD$75", "RD$350" }));
            page.SearchFor(original);
            Assert.That(page.WaitForEmpty("No hay resultados para ese código."), Is.EqualTo("No hay resultados para ese código."));
            page.SearchFor(string.Empty);
            Assert.That(page.ReadRates(updated), Is.EqualTo(new[] { "RD$75", "RD$350" }));
            Assert.That(page.RowCount(), Is.EqualTo(1));
        }

        [Test]
        [Scenario("HU-04", "CP-11", "PRD-21", ScenarioAttribute.Negative, "Rechazar el código de otra fila y conservar los datos de ambos parqueos.")]
        public void CP11_UpdateDuplicateParking()
        {
            var original = Database.Code("ORIGINAL");
            var other = Database.Code("OTHER");
            Database.SeedParking(original, 45, 230);
            Database.SeedParking(other, 60, 300);
            var page = OpenAsAdmin();

            page.Edit(original);
            page.Save(other, "90", "500");
            Assert.That(page.WaitForError(DuplicateCode), Is.EqualTo(DuplicateCode));

            page.Reload();
            Assert.That(page.ReadRates(original), Is.EqualTo(new[] { "RD$45", "RD$230" }));
            Assert.That(page.ReadRates(other), Is.EqualTo(new[] { "RD$60", "RD$300" }));
            Assert.That(page.RowCount(), Is.EqualTo(2));
        }

        [Test]
        [Scenario("HU-04", "CP-12", "PRD-22", ScenarioAttribute.Boundary, "Rechazar cero y fracciones inferiores a un centavo y luego guardar el mínimo permitido.")]
        public void CP12_UpdateParkingBoundaries()
        {
            var code = Database.Code("UPDATE-MIN");
            Database.SeedParking(code, 40, 190);
            var page = OpenAsAdmin();

            page.Edit(code);
            page.Save(code, "0", "0.01");
            Assert.That(page.WaitForError(InvalidHourlyRate), Is.EqualTo(InvalidHourlyRate));
            page.Save(code, "0.01", "0.001");
            Assert.That(page.WaitForError(InvalidDailyRate), Is.EqualTo(InvalidDailyRate));
            Assert.That(page.ReadRates(code), Is.EqualTo(new[] { "RD$40", "RD$190" }));

            page.Save(code, "0.01", "0.01");
            Assert.That(page.WaitForResult("Parqueo actualizado."), Is.EqualTo("Parqueo actualizado."));
            page.Reload();
            Assert.That(page.ReadRates(code), Is.EqualTo(new[] { "RD$0.01", "RD$0.01" }));
        }

        [Test]
        [Scenario("HU-05", "CP-13", "PRD-11", ScenarioAttribute.Correct, "Confirmar la eliminación de una fila y comprobar que el otro parqueo permanece intacto.")]
        public void CP13_DeleteParking()
        {
            var removed = Database.Code("DELETE");
            var remaining = Database.Code("KEEP");
            Database.SeedParking(removed, 45, 220);
            Database.SeedParking(remaining, 70, 330);
            var page = OpenAsAdmin();

            Assert.That(page.RequestDeletion(removed), Does.Contain(removed));
            page.ConfirmDeletion(true);
            Assert.That(page.WaitForResult("Parqueo eliminado."), Is.EqualTo("Parqueo eliminado."));
            page.SearchFor(removed);
            Assert.That(page.WaitForEmpty("No hay resultados para ese código."), Is.EqualTo("No hay resultados para ese código."));

            page.Reload();
            Assert.That(page.ReadRates(remaining), Is.EqualTo(new[] { "RD$70", "RD$330" }));
            Assert.That(page.RowCount(), Is.EqualTo(1));
        }

        [Test]
        [Scenario("HU-05", "CP-14", "PRD-12", ScenarioAttribute.Negative, "Cancelar la confirmación de eliminación y comprobar la persistencia del parqueo.")]
        public void CP14_CancelParkingDeletion()
        {
            var code = Database.Code("CANCEL");
            Database.SeedParking(code, 55, 275);
            var page = OpenAsAdmin();

            Assert.That(page.RequestDeletion(code), Does.Contain(code));
            page.ConfirmDeletion(false);
            page.Reload();
            Assert.That(page.ReadRates(code), Is.EqualTo(new[] { "RD$55", "RD$275" }));
            Assert.That(page.RowCount(), Is.EqualTo(1));
        }

        [Test]
        [Scenario("HU-05", "CP-15", "PRD-13", ScenarioAttribute.Boundary, "Eliminar el último parqueo, verificar el listado vacío y comprobar que se puede volver a registrar.")]
        public void CP15_DeleteLastParking()
        {
            var last = Database.Code("LAST");
            var replacement = Database.Code("REPLACEMENT");
            Database.SeedParking(last, 50, 250);
            var page = OpenAsAdmin();
            Assert.That(page.ReadRates(last), Is.EqualTo(new[] { "RD$50", "RD$250" }));
            Assert.That(page.RowCount(), Is.EqualTo(1));

            Assert.That(page.RequestDeletion(last), Does.Contain(last));
            page.ConfirmDeletion(true);
            Assert.That(page.WaitForResult("Parqueo eliminado."), Is.EqualTo("Parqueo eliminado."));
            Assert.That(page.WaitForEmpty(), Is.EqualTo(EmptyList));
            Assert.That(page.RowCount(), Is.Zero);

            CaptureCheckpoint("ListadoVacio");
            page.Save(replacement, "28", "160");
            Assert.That(page.ReadRates(replacement), Is.EqualTo(new[] { "RD$28", "RD$160" }));
            Assert.That(page.RowCount(), Is.EqualTo(1));
        }

        private ParkingsPage OpenAsAdmin()
        {
            Login.Enter(Settings.AdminEmail, Settings.AdminPassword);
            Login.WaitForHeading("Panel administrativo");
            var page = new ParkingsPage(Driver, Settings.Timeout);
            page.Open();
            return page;
        }
    }
}
