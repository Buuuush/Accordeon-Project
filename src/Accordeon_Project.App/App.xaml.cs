using Microsoft.UI.Xaml;

namespace Accordeon_Project.App;

public partial class App : Application
{
    Window? window;

    public App()
    {
        InitializeComponent();
        UnhandledException += (_, e) =>
            File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "erreurs.log"), $"{DateTime.Now:s} {e.Exception}\n");
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        window = new MainWindow();
        window.Activate();
    }
}
