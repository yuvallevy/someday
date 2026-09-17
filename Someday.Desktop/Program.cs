namespace Someday.Desktop;

public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        new Eto.Forms.Application().Run(new MainForm());
    }
}