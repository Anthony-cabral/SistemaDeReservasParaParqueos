# ParkRD.Selenium

Pruebas de la interfaz web de ParkRD en C# con Selenium WebDriver, NUnit y Google Chrome. Selenium Manager administra ChromeDriver. ExtentReports genera el reporte HTML al finalizar.

## Requisitos

- Windows, PowerShell 7 y Visual Studio con soporte para .NET 10.
- SDK y runtime de .NET 10, Node.js 24, npm y Google Chrome.
- SQL Server LocalDB o una instancia de SQL Server con permisos para crear y migrar una base exclusiva de pruebas.
- Acceso a NuGet, npm y a la descarga de ChromeDriver en la primera ejecución.

## Preparar la aplicación

Ejecuta estos comandos desde `src/ParkRD`. La base de pruebas debe empezar sin parqueos y usar un nombre que comience por `ParkRD_Selenium_`.

```powershell
dotnet restore .\ParkRD.slnx
dotnet build .\ParkRD.slnx --no-restore
dotnet dev-certs https
sqllocaldb start MSSQLLocalDB

$env:ASPNETCORE_ENVIRONMENT = 'Testing'
$env:DOTNET_ENVIRONMENT = 'Testing'
$env:ConnectionStrings__DefaultConnection = 'Server=(localdb)\MSSQLLocalDB;Database=ParkRD_Selenium_Local;Integrated Security=True;TrustServerCertificate=True'

dotnet tool install --global dotnet-ef --version 10.0.9
dotnet ef database update --project .\ParkRD.Infrastructure --startup-project .\ParkRD.API

npm --prefix .\ParkRD.Frontend ci
npm --prefix .\ParkRD.Frontend run build
```

Si ya tienes `dotnet-ef`, usa la versión compatible con EF Core 10.0.9. Si usas SQL Server en lugar de LocalDB, configura la conexión en la variable de entorno. Aplica las migraciones antes de configurar las contraseñas de prueba.

```powershell
$env:TestAccounts__AdminPassword = Read-Host 'Contraseña temporal del administrador' -MaskInput
$env:TestAccounts__UserPassword = Read-Host 'Contraseña temporal del usuario' -MaskInput
$env:PARKRD_TEST_BASE_URL = 'https://localhost:3000'
$env:PARKRD_TEST_HEADLESS = 'true'
$env:PARKRD_TEST_TIMEOUT_SECONDS = '20'
```

Usa contraseñas temporales de 12 a 128 caracteres. En `Testing`, el backend prepara `selenium-admin@parkrd.example` y `selenium-user@parkrd.example` al iniciar con esas variables. Los ajustes opcionales `PARKRD_TEST_ADMIN_EMAIL` y `PARKRD_TEST_USER_EMAIL` apuntan a cuentas de prueba existentes con los roles correspondientes.

Arranca ambos servidores como procesos hijos de PowerShell para que hereden la configuración. Mantén esas ventanas y la terminal original abiertas durante las pruebas.

```powershell
Start-Process pwsh -WorkingDirectory (Get-Location).Path -ArgumentList '-NoExit', '-Command', 'dotnet run --project ParkRD.API --no-launch-profile --urls https://localhost:7183'
Start-Process pwsh -WorkingDirectory (Get-Location).Path -ArgumentList '-NoExit', '-Command', 'npm --prefix ParkRD.Frontend run dev'
```

Vite sirve el frontend en `https://localhost:3000` y reenvía `/api` a `https://localhost:7183`, según `ParkRD.Frontend/vite.config.js`. Selenium verifica que la API detrás de ese frontend esté en `Testing` y use el mismo catálogo SQL. Cada caso prepara y limpia sus propios códigos temporales.

## Ejecutar las pruebas

En la terminal original, desde `src/ParkRD`:

```powershell
dotnet test .\ParkRD.Selenium\ParkRD.Selenium.csproj --logger 'trx;LogFileName=ParkRD-TestResults.trx'
dotnet test .\ParkRD.Selenium\ParkRD.Selenium.csproj --filter 'Name~CP08'
dotnet test .\ParkRD.Selenium\ParkRD.Selenium.csproj --list-tests
```

Cambia `PARKRD_TEST_HEADLESS` a `false` para ver Chrome. Para ejecutar desde Visual Studio, abre `ParkRD.slnx` desde la terminal configurada con `devenv .\ParkRD.slnx` y selecciona **Ejecutar todas** o un caso en el **Explorador de pruebas**.

## Estructura y evidencias

- `Configuration/` lee la configuración y `Drivers/` prepara Chrome.
- `Pages/` contiene los selectores y las interacciones con la interfaz.
- `Tests/` contiene los casos de autenticación y parqueos.
- `Helpers/` prepara los datos, relaciona los casos con Jira y genera el reporte.
- `Reports/<ejecución>/ParkRD-TestReport.html` contiene el resumen y el detalle por caso.
- `Screenshots/<ejecución>/` contiene los PNG enlazados desde el HTML.
- `TestResults/ParkRD-TestResults.trx` contiene el resultado de NUnit cuando se usa el registro TRX.

Clona o descarga el repositorio y abre el HTML desde su carpeta. Conserva las carpetas `Reports` y `Screenshots` en el mismo nivel para que funcionen los enlaces de las imágenes.

La ejecución de entrega incluye [el reporte HTML](Reports/20261202-031854749-ca63f827/ParkRD-TestReport.html), [el resultado TRX](Reports/20261202-031854749-ca63f827/ParkRD-TestResults.trx) y [las capturas](Screenshots/20261202-031854749-ca63f827).

## Casos de Jira

| Historia | Caso | Clasificación | Resultado esperado |
| --- | --- | --- | --- |
| HU-01 · PRD-3 | CP-01 · PRD-14 | Funcionamiento correcto | Cada rol llega a su panel. La sesión se conserva al recargar y se puede cerrar. |
| HU-01 · PRD-3 | CP-02 · PRD-15 | Negativa | La contraseña incorrecta se rechaza y la pantalla muestra el mensaje correspondiente. |
| HU-01 · PRD-3 | CP-03 · PRD-16 | Límites | El correo vacío y la contraseña vacía muestran sus validaciones por separado. |
| HU-02 · PRD-4 | CP-04 · PRD-17 | Funcionamiento correcto | El código y las tarifas válidas se guardan y se conservan al recargar. |
| HU-02 · PRD-4 | CP-05 · PRD-18 | Negativa | El código repetido se rechaza y queda una sola fila con los datos originales. |
| HU-02 · PRD-4 | CP-06 · PRD-19 | Límites | Se rechaza RD$0.00 en ambas tarifas y se acepta RD$0.01, el menor valor positivo de `decimal(18,2)`. |
| HU-03 · PRD-5 | CP-07 · PRD-8 | Funcionamiento correcto | El listado muestra los códigos y tarifas correctos y filtra por código. |
| HU-03 · PRD-5 | CP-08 · PRD-9 | Negativa | Al bloquear en Chrome la petición del listado, aparece un error y el botón de reintento recupera los datos. |
| HU-03 · PRD-5 | CP-09 · PRD-10 | Límites | La base aislada muestra primero cero filas y luego exactamente una. |
| HU-04 · PRD-6 | CP-10 · PRD-20 | Funcionamiento correcto | El nuevo código y las tarifas actualizadas permanecen al recargar. |
| HU-04 · PRD-6 | CP-11 · PRD-21 | Negativa | El código de otro parqueo se rechaza y ambos registros conservan sus valores. |
| HU-04 · PRD-6 | CP-12 · PRD-22 | Límites | Cero y menos de un centavo se rechazan. Se acepta y se guarda RD$0.01. |
| HU-05 · PRD-7 | CP-13 · PRD-11 | Funcionamiento correcto | Se elimina el parqueo confirmado y el otro registro permanece intacto. |
| HU-05 · PRD-7 | CP-14 · PRD-12 | Negativa | Al cancelar la confirmación, el parqueo permanece después de recargar. |
| HU-05 · PRD-7 | CP-15 · PRD-13 | Límites | Al eliminar la única fila, el listado queda vacío y permite volver a registrar. |

[Tablero de ParkRD en Jira](https://anthonycabralsworkspace-45704186.atlassian.net/jira/software/projects/PRD/boards/1/backlog)
