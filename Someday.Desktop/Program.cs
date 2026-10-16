using NodaTime;

namespace Someday.Desktop;

public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        var viewModel = new MainViewModel
        {
            TimeZone = DateTimeZoneProviders.Tzdb["America/Los_Angeles"],
            StartDate = new LocalDate(2026, 9, 13, CalendarSystem.Gregorian)
        };

        var application = new Eto.Forms.Application();
        var mainForm = new MainForm
        {
            DataContext = viewModel
        };

        // Connect calendar once the main loop is up
        application.Initialized += async (_, _) => await viewModel.LoadEvents();

        application.UnhandledException += (_, e) =>
            Eto.Forms.MessageBox.Show($"Unhandled: {e.ExceptionObject}");

        application.Run(mainForm);
    }
}
