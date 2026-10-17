using Eto.Drawing;
using Eto.Forms;

namespace Someday.Desktop;

public sealed class MainForm : Form
{
    private readonly DaySpanView daySpanView = new();
    private readonly Panel host = new();
    private readonly Label statusLabel = new() { TextAlignment = TextAlignment.Center };
    private readonly Control placeholder;

    public MainForm()
    {
        daySpanView.BindDataContext(c => c.Events, (MainViewModel vm) => vm.Events, DualBindingMode.OneWay);
        daySpanView.BindDataContext(c => c.TimeZone, (MainViewModel vm) => vm.TimeZone, DualBindingMode.OneWay);
        daySpanView.BindDataContext(c => c.StartDate, (MainViewModel vm) => vm.StartDate, DualBindingMode.OneWay);

        placeholder = new StackLayout
        {
            Orientation = Orientation.Vertical,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Spacing = 10,
            Items = { statusLabel }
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

        host.Content = viewModel.Sync.State is CalendarSyncState.Ready ? daySpanView : placeholder;
    }
}
