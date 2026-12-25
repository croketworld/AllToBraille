using AllToBraille.Core;

namespace AllToBraille.WinForms;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        var settings = WindowSettings.Load(WindowSettings.DefaultPath);
        Local.TryUse(settings.InterfaceLanguage);
        using var mainForm = new MainForm(settings, WindowSettings.DefaultPath);
        // Windows passes the documents that are dropped on the icon of the program.
        mainForm.AddInputs(args);
        Application.Run(mainForm);
    }
}