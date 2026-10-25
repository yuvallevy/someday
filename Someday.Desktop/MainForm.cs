using Eto.Drawing;
using Eto.Forms;

namespace Someday.Desktop;

public sealed class MainForm : Form
{
    private readonly CalendarHeaderView header = new();
    private readonly DaySpanView daySpanView = new();
    private readonly Panel host = new();
    private readonly Button connectButton = new() { Text = "Connect Google Calendar" };
    private readonly Label statusLabel = new() { TextAlignment = TextAlignment.Center };
    private readonly Control placeholder;

    // The header stays fixed while the view below it is swapped (week now; month and day views later)
    private readonly Panel viewHost = new();
    private readonly Control calendarLayout;

    public MainForm()
    {
        header.BindDataContext(c => c.VisibleDateRange, (MainViewModel vm) => vm.VisibleDateRange,
            DualBindingMode.OneWay);
        header.BindDataContext(c => c.AvailableCalendars, (MainViewModel vm) => vm.AvailableCalendars,
            DualBindingMode.OneWay);
        header.BindDataContext(c => c.Calendar, (MainViewModel vm) => vm.CalendarSystem, DualBindingMode.OneWay);

        header.TodayClicked += (_, _) => (DataContext as MainViewModel)?.GoToToday();
        header.PreviousClicked += (_, _) => (DataContext as MainViewModel)?.GoToPrevious();
        header.NextClicked += (_, _) => (DataContext as MainViewModel)?.GoToNext();
        header.CalendarSelected += (_, calendar) =>
        {
            if (DataContext is MainViewModel viewModel) viewModel.CalendarSystem = calendar;
        };

        daySpanView.BindDataContext(c => c.Events, (MainViewModel vm) => vm.Events, DualBindingMode.OneWay);
        daySpanView.BindDataContext(c => c.TimeZone, (MainViewModel vm) => vm.TimeZone, DualBindingMode.OneWay);
        daySpanView.BindDataContext(c => c.StartDate, (MainViewModel vm) => vm.StartDate, DualBindingMode.OneWay);
        daySpanView.BindDataContext(c => c.Calendar, (MainViewModel vm) => vm.CalendarSystem, DualBindingMode.OneWay);

        viewHost.Content = daySpanView;
        calendarLayout = new TableLayout
        {
            Rows =
            {
                header,
                new TableRow(viewHost) { ScaleHeight = true }
            }
        };

        // async void because an event handler has nowhere to return a Task to
        connectButton.Click += async (_, _) =>
        {
            if (DataContext is MainViewModel viewModel)
            {
                await viewModel.Sync.SignInAsync(viewModel.StartDate, viewModel.TimeZone);
            }
        };

        placeholder = new StackLayout
        {
            Orientation = Orientation.Vertical,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Spacing = 10,
            Items = { statusLabel, connectButton }
        };

        Title = "Someday";
        ClientSize = new Size(700, 400);
        Content = host;
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (DataContext is not MainViewModel viewModel) return;

        viewModel.Sync.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName is nameof(SyncViewModel.State) or nameof(SyncViewModel.StatusMessage))
            {
                Render(viewModel);
            }
        };

        Render(viewModel);
    }

    private void Render(MainViewModel viewModel)
    {
        statusLabel.Text = viewModel.Sync.StatusMessage;

        // Only offer the sign-in button when signed out
        connectButton.Visible = viewModel.Sync.State is CalendarSyncState.SignedOut;

        host.Content = viewModel.Sync.State is CalendarSyncState.Ready ? calendarLayout : placeholder;
    }
}
