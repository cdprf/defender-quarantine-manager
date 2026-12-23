using System.Threading;
using System.Windows;

namespace DefenderQuarantineManager;

public partial class App : System.Windows.Application
{
    private static Mutex? _singleInstanceMutex;
    public static bool StartMinimized { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        StartMinimized = e.Args.Any(a => a.Equals("--minimized", StringComparison.OrdinalIgnoreCase) ||
                                         a.Equals("-m", StringComparison.OrdinalIgnoreCase));

        _singleInstanceMutex = new Mutex(true, "Local\\DefenderQuarantineManager_SingleInstance", out bool createdNew);
        if (!createdNew)
        {
            // Another instance is already running (likely in system tray)
            AppSettings.Load();
            Loc.Initialize();
            System.Windows.MessageBox.Show(Loc.T("MsgAlreadyRunning"), Loc.T("AppTitle"),
                MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        AppSettings.Load();
        Loc.Initialize();
        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try { _singleInstanceMutex?.ReleaseMutex(); } catch { }
        _singleInstanceMutex?.Dispose();
        base.OnExit(e);
    }
}
