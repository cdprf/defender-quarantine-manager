using System.IO;
using System.Windows;

namespace DefenderQuarantineManager;

public partial class ExcludeDialog : Window
{
    private readonly List<string> _initialPaths;
    public List<string> ResultPaths { get; private set; } = new();

    public ExcludeDialog(IEnumerable<string> initialPaths)
    {
        InitializeComponent();
        ApplyLanguage();

        _initialPaths = initialPaths
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Select(p => p.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
            .ToList();

        SetPaths(_initialPaths);
        TxtPaths.TextChanged += (_, _) => UpdateCount();
    }

    private void ApplyLanguage()
    {
        Title = Loc.T("ExclDlgTitle");
        TxtHint.Text = Loc.T("ExclDlgHint");
        BtnUpOneLevel.Content = Loc.T("ExclDlgUpOne");
        BtnPickFolder.Content = Loc.T("ExclDlgPickFolder");
        BtnReset.Content = Loc.T("ExclDlgReset");
        BtnConfirm.Content = Loc.T("ExclDlgConfirm");
        BtnCancel.Content = Loc.T("ExclDlgCancel");
    }

    private void SetPaths(IEnumerable<string> paths)
    {
        var unique = paths
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Select(p => p.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        TxtPaths.Text = string.Join(Environment.NewLine, unique);
        UpdateCount();
    }

    private List<string> ReadCurrentPaths()
    {
        return TxtPaths.Text
            .Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim().Trim('"'))
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private void UpdateCount()
    {
        var count = ReadCurrentPaths().Count;
        LblCount.Text = Loc.F("ExclDlgCount", count);
    }

    private void BtnUpOneLevel_Click(object sender, RoutedEventArgs e)
    {
        var current = ReadCurrentPaths();
        var parents = new List<string>();
        foreach (var p in current)
        {
            var parent = Path.GetDirectoryName(p.TrimEnd('\\'));
            if (!string.IsNullOrWhiteSpace(parent) && parent.Length > 3)
                parents.Add(parent);
            else
                parents.Add(p);
        }
        SetPaths(parents);
    }

    private void BtnPickFolder_Click(object sender, RoutedEventArgs e)
    {
        using var dlg = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = Loc.T("DlgAddExclFolder"),
            UseDescriptionForTitle = true
        };
        if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.SelectedPath))
        {
            var list = ReadCurrentPaths();
            list.Add(dlg.SelectedPath);
            SetPaths(list);
        }
    }

    private void BtnReset_Click(object sender, RoutedEventArgs e) => SetPaths(_initialPaths);

    private void BtnConfirm_Click(object sender, RoutedEventArgs e)
    {
        ResultPaths = ReadCurrentPaths();
        if (ResultPaths.Count == 0)
        {
            System.Windows.MessageBox.Show(Loc.T("ExclDlgEmptyWarn"), Loc.T("TitleWarning"),
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        DialogResult = true;
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
