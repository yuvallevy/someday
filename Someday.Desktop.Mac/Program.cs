using NodaTime;
namespace Someday.Desktop;

public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        var clientSecretsPath = args.FirstOrDefault() ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Someday",
            "ClientSecret.json");
        var timeZone = DateTimeZoneProviders.Tzdb.GetSystemDefault();

        using var viewModel = new MainViewModel(clientSecretsPath)
        {
            TimeZone = timeZone,
            FocusDate = SystemClock.Instance.GetCurrentInstant().InZone(timeZone).Date
        };

        var application = new Eto.Forms.Application(Eto.Platforms.Mac64);
        var mainForm = new MainForm
        {
            DataContext = viewModel
        };

        ((Eto.Mac.Forms.ApplicationHandler)application.Handler).AllowClosingMainForm = true;
        mainForm.Closed += (_, _) => application.Quit();

        // Attempt to log in and connect calendar once the main loop is up
        application.Initialized += async (_, _) => await viewModel.Sync.StartAsync(viewModel.StartDate, viewModel.TimeZone);

        application.UnhandledException += (_, e) =>
        {
            Console.Error.WriteLine($"Unhandled: {e.ExceptionObject}");
            Eto.Forms.MessageBox.Show($"Unhandled: {e.ExceptionObject}");
        };

        application.Run(mainForm);
    }
}
