using System.Windows;

namespace DefenderQuarantineManager;

public partial class SettingsDialog : Window
{
    public bool AutoStartRequested { get; private set; }
    public bool AutoStartInitial { get; }

    public SettingsDialog(bool currentAutoStart)
    {
        InitializeComponent();
        AutoStartInitial = currentAutoStart;

        Title = Loc.T("SettingsTitle");
        TxtSecGeneral.Text = Loc.T("SettingsSecGeneral");
        ChkAutoStart.Content = Loc.T("SettingsAutoStart");
        ChkMinimizeToTray.Content = Loc.T("SettingsMinimizeToTray");
        TxtSecVt.Text = Loc.T("SettingsSecVt");
        BtnGetApiKey.Content = Loc.T("SettingsGetApiKey");
        TxtVtHint.Text = Loc.T("SettingsVtHint");
        TxtStatusNote.Text = Loc.T("SettingsAutoStartNote");
        BtnSave.Content = Loc.T("BtnSave");
        BtnCancel.Content = Loc.T("ExclDlgCancel");

        ChkAutoStart.IsChecked = currentAutoStart;
        ChkMinimizeToTray.IsChecked = AppSettings.Current.MinimizeToTray;
        TxtVtApiKey.Text = AppSettings.Current.VirusTotalApiKey;
    }

    private void BtnGetApiKey_Click(object sender, RoutedEventArgs e)
    {
        VirusTotalService.OpenUrl("https://www.virustotal.com/gui/my-apikey");
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        AutoStartRequested = ChkAutoStart.IsChecked == true;
        AppSettings.Current.MinimizeToTray = ChkMinimizeToTray.IsChecked == true;
        AppSettings.Current.VirusTotalApiKey = (TxtVtApiKey.Text ?? "").Trim();
        AppSettings.Save();
        DialogResult = true;
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
