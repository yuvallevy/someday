using Eto.Drawing;
using Eto.Forms;

namespace Someday.Desktop;

public class MainForm : Form
{
    public MainForm()
    {
        Title = "My Cross-Platform App";
        ClientSize = new Size(200, 200);
        Content = new Label { Text = "Hello World!" };
    }
}