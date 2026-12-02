using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using AventStack.ExtentReports;
using AventStack.ExtentReports.Reporter;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using OpenQA.Selenium;

namespace ParkRD.Selenium.Helpers
{
    public class TestReport
    {
        private readonly ExtentReports _report = new();
        private readonly Stopwatch _duration = Stopwatch.StartNew();
        private readonly string _projectDirectory;
        private readonly string _screenshotsDirectory;
        private readonly string _reportDirectory;
        private readonly string _reportPath;
        private int _passed;
        private int _failed;
        private int _skipped;

        public TestReport()
        {
            var project = new DirectoryInfo(AppContext.BaseDirectory);
            while (project != null && !File.Exists(Path.Combine(project.FullName, "ParkRD.Selenium.csproj")))
            {
                project = project.Parent;
            }

            _projectDirectory = project?.FullName ??
                throw new InvalidOperationException("No se encontró la carpeta del proyecto ParkRD.Selenium.");
            var started = DateTimeOffset.Now;
            var runId = $"{started.UtcDateTime:yyyyMMdd-HHmmssfff}-{Guid.NewGuid().ToString("N")[..8]}";
            _reportDirectory = Path.Combine(_projectDirectory, "Reports", runId);
            _screenshotsDirectory = Path.Combine(_projectDirectory, "Screenshots", runId);
            Directory.CreateDirectory(_reportDirectory);
            Directory.CreateDirectory(_screenshotsDirectory);

            _reportPath = Path.Combine(_reportDirectory, "ParkRD-TestReport.html");
            var spark = new ExtentSparkReporter(_reportPath);
            spark.Config.DocumentTitle = "ParkRD | Resultados de Selenium";
            spark.Config.ReportName = "ParkRD · Pruebas automatizadas";
            _report.AttachReporter(spark);
            _report.AddSystemInfo("Proyecto", "ParkRD.Selenium");
            _report.AddSystemInfo("Inicio", started.ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture));
        }

        public string Capture(ITakesScreenshot browser, TestContext.TestAdapter test, string? checkpoint = null)
        {
            var scenario = test.Properties.Get("Case")?.ToString() ?? "CP";
            var name = (test.MethodName ?? test.Name).Split('_').Last();
            var stem = checkpoint == null ? $"{scenario}-{name}" : $"{scenario}-{name}-{checkpoint}";
            stem = Regex.Replace(stem, "[^a-zA-Z0-9-]", "-");
            var path = Path.Combine(_screenshotsDirectory, $"{stem}.png");
            if (File.Exists(path))
            {
                path = Path.Combine(_screenshotsDirectory, $"{stem}-{Guid.NewGuid():N}.png");
            }

            browser.GetScreenshot().SaveAsFile(path);
            return Path.GetRelativePath(_reportDirectory, path).Replace('\\', '/');
        }

        public void Record(TestContext.TestAdapter test, TestStatus outcome, TimeSpan duration, string? details, IEnumerable<string> screenshots)
        {
            var story = test.Properties.Get("Story")?.ToString() ?? string.Empty;
            var scenario = test.Properties.Get("Case")?.ToString() ?? test.Name;
            var jira = test.Properties.Get("Jira")?.ToString() ?? string.Empty;
            var type = test.Properties.Get("Type")?.ToString() ?? string.Empty;
            var description = test.Properties.Get("Description")?.ToString() ?? string.Empty;
            var storyJira = story switch
            {
                "HU-01" => "PRD-3",
                "HU-02" => "PRD-4",
                "HU-03" => "PRD-5",
                "HU-04" => "PRD-6",
                "HU-05" => "PRD-7",
                _ => string.Empty
            };

            var entry = _report.CreateTest($"{scenario} · {description}", test.MethodName ?? test.Name);
            entry.AssignCategory($"{story} ({storyJira})", type);
            entry.Info($"Historia {story} · {storyJira} | Caso {scenario} · {jira} | {type}");
            entry.Info($"Duración {duration.TotalSeconds.ToString("0.00", CultureInfo.InvariantCulture)} s");

            foreach (var screenshot in screenshots)
            {
                entry.AddScreenCaptureFromPath(screenshot, Path.GetFileNameWithoutExtension(screenshot));
            }

            var error = string.IsNullOrWhiteSpace(details)
                ? string.Empty
                : $"<br><pre>{WebUtility.HtmlEncode(Sanitize(details))}</pre>";

            switch (outcome)
            {
                case TestStatus.Passed:
                    _passed++;
                    entry.Pass("Superada");
                    break;
                case TestStatus.Skipped:
                case TestStatus.Inconclusive:
                    _skipped++;
                    entry.Skip($"Omitida{error}");
                    break;
                default:
                    _failed++;
                    entry.Fail($"Fallida{error}");
                    break;
            }
        }

        public void Finish()
        {
            _duration.Stop();
            _report.AddSystemInfo("Duración total", $"{_duration.Elapsed.TotalSeconds.ToString("0.00", CultureInfo.InvariantCulture)} s");
            _report.AddSystemInfo("Total", (_passed + _failed + _skipped).ToString(CultureInfo.InvariantCulture));
            _report.AddSystemInfo("Superadas", _passed.ToString(CultureInfo.InvariantCulture));
            _report.AddSystemInfo("Fallidas", _failed.ToString(CultureInfo.InvariantCulture));
            _report.AddSystemInfo("Omitidas", _skipped.ToString(CultureInfo.InvariantCulture));
            _report.Flush();
            TestContext.Progress.WriteLine($"Reporte HTML: {_reportPath}");
        }

        private string Sanitize(string details)
        {
            foreach (var name in new[] { "TestAccounts__AdminPassword", "TestAccounts__UserPassword", "ConnectionStrings__DefaultConnection" })
            {
                var value = Environment.GetEnvironmentVariable(name);
                if (!string.IsNullOrEmpty(value))
                {
                    details = details.Replace(value, "[omitido]", StringComparison.Ordinal);
                }
            }

            var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (!string.IsNullOrEmpty(userProfile))
            {
                details = details.Replace(userProfile, "[perfil]", StringComparison.OrdinalIgnoreCase);
            }

            return details.Replace(_projectDirectory, "ParkRD.Selenium", StringComparison.OrdinalIgnoreCase);
        }
    }
}
