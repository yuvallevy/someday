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

        var application = new Eto.Forms.Application(Eto.Platforms.Gtk);
        ConfigureControlStyles(); // After Application, which initializes GTK
        var mainForm = new MainForm
        {
            DataContext = viewModel
        };

        // Attempt to log in and connect calendar once the main loop is up
        application.Initialized += async (_, _) => await viewModel.Sync.StartAsync(viewModel.StartDate, viewModel.TimeZone);

        application.UnhandledException += (_, e) =>
        {
            Console.Error.WriteLine($"Unhandled: {e.ExceptionObject}");
            Eto.Forms.MessageBox.Show($"Unhandled: {e.ExceptionObject}");
        };

        application.Run(mainForm);
    }

    private static void ConfigureControlStyles()
    {
        // The GTK theme underlines link buttons with CSS on the child label (button:link > label)
        var css = new Gtk.CssProvider();
        // support for text-decoration alone is dodgy - using text-decoration-line instead
        css.LoadFromData("button.no-underline > label { text-decoration-line: none; }");
        Gtk.StyleContext.AddProviderForScreen(Gdk.Screen.Default, css, Gtk.StyleProviderPriority.Application);

        Eto.Style.Add<Eto.GtkSharp.Forms.Controls.LinkButtonHandler>("no-underline", handler =>
            handler.Control.StyleContext.AddClass("no-underline"));
    }
}
