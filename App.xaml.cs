using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace CyberLifeTerminal;

public partial class App : Application
{
    private Window? _window;

    public App()
    {
        Log("App ctor begin");
        try
        {
            InitializeComponent();
            Log("App InitializeComponent done");
        }
        catch (Exception ex)
        {
            Log("App InitializeComponent FAILED: " + ex);
            throw;
        }
        UnhandledException += (_, e) =>
        {
            Log("UNHANDLED: " + e.Exception);
        };
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            Log("APPDOMAIN UNHANDLED: " + e.ExceptionObject);
        };
        Log("App constructed");
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        try
        {
            Log("OnLaunched begin");
            if (Environment.GetEnvironmentVariable("NETWATCH_MINIMAL") == "1")
            {
                _window = new Window { Title = "NETWATCH MINIMAL" };
                _window.Content = new TextBlock
                {
                    Text = "MINIMAL WINDOW OK",
                    FontSize = 32,
                    Margin = new Thickness(40),
                };
                Log("Minimal window created");
            }
            else
            {
                _window = new MainWindow();
                Log("MainWindow created");
            }

            _window.Activate();
            Log("Window activated");
        }
        catch (Exception ex)
        {
            Log("FATAL: " + ex);
            throw;
        }
    }

    public static void Log(string message)
    {
        try
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "NETWATCH");
            Directory.CreateDirectory(dir);
            File.AppendAllText(
                Path.Combine(dir, "app.log"),
                $"{DateTime.Now:HH:mm:ss.fff} {message}{Environment.NewLine}");
        }
        catch
        {
            // 日志失败不影响应用
        }
    }
}
