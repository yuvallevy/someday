using Eto.Drawing;
using Eto.Forms;

namespace Someday.Desktop;

public sealed class MainForm : Form
{
    private readonly MenuBar _menuBar = new();
    private readonly CalendarHeaderView _header = new();
    private readonly DaySpanView _daySpanView = new();
    private readonly Panel _host = new();
    private readonly Button _connectButton = new() { Text = "Connect Google Calendar" };
    private readonly Label _statusLabel = new() { TextAlignment = TextAlignment.Center };
    private readonly Control _placeholder;

    // The header stays fixed while the view below it is swapped (week now; month and day views later)
    private readonly Panel _viewHost = new();
    private readonly Control _calendarLayout;

    public MainForm()
    {
        SetUpMenuBar();

        _header.BindDataContext(c => c.VisibleDateRange, (MainViewModel vm) => vm.VisibleDateRange,
            DualBindingMode.OneWay);
        _header.BindDataContext(c => c.AvailableCalendars, (MainViewModel vm) => vm.AvailableCalendars,
            DualBindingMode.OneWay);
        _header.BindDataContext(c => c.Calendar, (MainViewModel vm) => vm.Calendar, DualBindingMode.OneWay);

        _header.TodayClicked += GoToToday;
        _header.PreviousClicked += GoToPrevious;
        _header.NextClicked += GoToNext;
        _header.CalendarSelected += (_, calendar) =>
        {
            if (DataContext is MainViewModel viewModel) viewModel.Calendar = calendar;
        };

        _daySpanView.BindDataContext(c => c.Events, (MainViewModel vm) => vm.Events, DualBindingMode.OneWay);
        _daySpanView.BindDataContext(c => c.TimeZone, (MainViewModel vm) => vm.TimeZone, DualBindingMode.OneWay);
        _daySpanView.BindDataContext(c => c.StartDate, (MainViewModel vm) => vm.StartDate, DualBindingMode.OneWay);
        _daySpanView.BindDataContext(c => c.Calendar, (MainViewModel vm) => vm.Calendar, DualBindingMode.OneWay);

        _viewHost.Content = _daySpanView;
        _calendarLayout = new TableLayout
        {
            Rows =
            {
                _header,
                new TableRow(_viewHost) { ScaleHeight = true }
            }
        };

        // async void because an event handler has nowhere to return a Task to
        _connectButton.Click += async (_, _) =>
        {
            if (DataContext is MainViewModel viewModel)
            {
                await viewModel.Sync.SignInAsync();
            }
        };

        _placeholder = new StackLayout
        {
            Orientation = Orientation.Vertical,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Spacing = 10,
            Items = { _statusLabel, _connectButton }
        };

        Title = "Someday";
        ClientSize = new Size(700, 400);
        Content = _host;
    }

    private void GoToToday(object? o, EventArgs eventArgs) => (DataContext as MainViewModel)?.GoToToday();

    private void GoToPrevious(object? o, EventArgs eventArgs) => (DataContext as MainViewModel)?.GoToPrevious();

    private void GoToNext(object? o, EventArgs eventArgs) => (DataContext as MainViewModel)?.GoToNext();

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
        _statusLabel.Text = viewModel.Sync.StatusMessage;

        // Only offer the sign-in button when signed out
        _connectButton.Visible = viewModel.Sync.State is CalendarSyncState.SignedOut;

        _host.Content = viewModel.Sync.State is CalendarSyncState.Ready ? _calendarLayout : _placeholder;
    }

    private void SetUpMenuBar()
    {
        var menuItem = new SubMenuItem
        {
            Order = 300,
            Text = "Navigation",
            Items =
            {
                new ButtonMenuItem(GoToToday)
                    { Text = "Today", Shortcut = Application.Instance.CommonModifier | Keys.T },
                new ButtonMenuItem(GoToPrevious)
                    { Text = "Previous time frame", Shortcut = Application.Instance.CommonModifier | Keys.Left },
                new ButtonMenuItem(GoToNext)
                    { Text = "Next week", Shortcut = Application.Instance.CommonModifier | Keys.Right }
            }
        };
        _menuBar.Items.Add(menuItem);

        Menu = _menuBar;
    }
}
