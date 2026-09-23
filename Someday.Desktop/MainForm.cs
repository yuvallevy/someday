using Eto.Drawing;
using Eto.Forms;

namespace Someday.Desktop;

public sealed class MainForm : Form
{
    public MainForm()
    {
        var daySpanView = new DaySpanView();
        daySpanView.BindDataContext(c => c.Events, (MainViewModel vm) => vm.Events, DualBindingMode.OneWay);
        daySpanView.BindDataContext(c => c.TimeZone, (MainViewModel vm) => vm.TimeZone, DualBindingMode.OneWay);
        daySpanView.BindDataContext(c => c.StartDate, (MainViewModel vm) => vm.StartDate, DualBindingMode.OneWay);

        Title = "Someday";
        ClientSize = new Size(700, 400);
        Content = daySpanView;
    }
}