using System.Windows;

namespace DefenderQuarantineManager;

public partial class App : System.Windows.Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        Loc.Initialize();
        base.OnStartup(e);
    }
}
