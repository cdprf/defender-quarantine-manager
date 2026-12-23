using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace DefenderQuarantineManager;

public partial class MainWindow : Window
{
    private readonly DefenderService _defender = new();
    private List<QuarantineItem> _allItems = new();
    private List<ExclusionEntry> _allExclusions = new();
    private readonly ObservableCollection<QuarantineItem> _filteredItems = new();
    private readonly ObservableCollection<ExclusionEntry> _filteredExclusions = new();
    private bool _isBusy;
    private bool _suppressFilterEvents;
    private bool _isInitialized;
    private readonly bool _isAdmin;
    private DefenderProtectionStatus _protectionStatus = new();
    private readonly DispatcherTimer _pauseTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private DateTime? _pauseResumeAt;
    private bool _closingConfirmed;

    public MainWindow()
    {
        InitializeComponent();
        _isInitialized = true;
        _isAdmin = DefenderService.IsAdministrator();

        GridQuarantine.ItemsSource = _filteredItems;
        GridExclusions.ItemsSource = _filteredExclusions;

        if (!_isAdmin)
        {
            BadgeAdmin.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(153, 27, 27));
            TxtAdminBadge.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(254, 202, 202));
        }

        _pauseTimer.Tick += PauseTimer_Tick;
        Loc.LanguageChanged += () => Dispatcher.Invoke(ApplyLanguage);
        ApplyLanguage();

        Loaded += async (_, _) => await RefreshAllAsync();
    }

    private void ApplyLanguage()
    {
        if (!_isInitialized) return;

        Title = Loc.T("AppTitle");
        TxtHeaderTitle.Text = Loc.T("HeaderTitle");
        TxtSubtitle.Text = Loc.T("HeaderSubtitle");
        TxtAdminBadge.Text = _isAdmin ? Loc.T("BadgeAdmin") : Loc.T("BadgeStandard");
        BtnLang.Content = Loc.CurrentLanguage == "tr" ? "🌐 TR → EN" : "🌐 EN → TR";
        BtnLang.ToolTip = Loc.T("LangToggleTip");
        BtnRefresh.Content = Loc.T("BtnRefresh");

        // Real-Time Protection Timed Pause bar
        TxtRtpLabel.Text = Loc.T("RtpLabel");
        BadgeTamper.ToolTip = Loc.T("TpBadgeTip");
        BtnPause5.Content = Loc.T("BtnPause5");
        BtnPause10.Content = Loc.T("BtnPause10");
        BtnPause30.Content = Loc.T("BtnPause30");
        BtnResumeNow.Content = Loc.T("BtnResumeNow");
        BtnWinSec.Content = Loc.T("BtnWinSec");
        BtnWinSec.ToolTip = Loc.T("BtnWinSecTip");
        UpdateProtectionUi();

        // Quarantine tab
        TxtSearchPlaceholder.Text = Loc.T("SearchPlaceholder");
        TxtSearch.ToolTip = Loc.T("SearchTip");
        CmbFolderFilter.ToolTip = Loc.T("FolderFilterTip");
        CmbQuarantineSort.ToolTip = Loc.T("SortTip");

        SortQDateDesc.Content = Loc.T("SortQDateDesc");
        SortQDateAsc.Content = Loc.T("SortQDateAsc");
        SortQNameAsc.Content = Loc.T("SortQNameAsc");
        SortQNameDesc.Content = Loc.T("SortQNameDesc");
        SortQThreatAsc.Content = Loc.T("SortQThreatAsc");
        SortQDirAsc.Content = Loc.T("SortQDirAsc");
        SortQExclAsc.Content = Loc.T("SortQExclAsc");
        SortQSelDesc.Content = Loc.T("SortQSelDesc");

        BtnSelectVisible.Content = Loc.T("BtnSelectVisible");
        BtnClearSelection.Content = Loc.T("BtnClear");
        BtnInvertSelection.Content = Loc.T("BtnInvert");

        ColQSelect.Header = Loc.T("ColSelect");
        ColQFileName.Header = Loc.T("ColFileName");
        ColQThreatName.Header = Loc.T("ColThreatName");
        ColQOrigFolder.Header = Loc.T("ColOrigFolder");
        ColQDate.Header = Loc.T("ColQuarantineDate");
        ColQExclusion.Header = Loc.T("ColExclusion");

        CtxOpenFolder.Header = Loc.T("CtxOpenFolder");
        CtxCopyPath.Header = Loc.T("CtxCopyPath");
        CtxExcludeSingleDir.Header = Loc.T("CtxExcludeSingleDir");

        ChkAutoExclude.Content = Loc.T("ChkAutoExclude");
        ChkPurgeOnMove.Content = Loc.T("ChkPurgeOnMove");
        BtnRestore.Content = Loc.T("BtnRestore");
        BtnRestoreMove.Content = Loc.T("BtnRestoreMove");
        BtnAddExclusion.Content = Loc.T("BtnAddExclusion");
        BtnDelete.Content = Loc.T("BtnDelete");

        // Exclusions tab
        TxtExclSearchPlaceholder.Text = Loc.T("ExclSearchPlaceholder");
        TxtExclSearch.ToolTip = Loc.T("ExclSearchTip");
        CmbExclStatusFilter.ToolTip = Loc.T("ExclStatusTip");
        CmbExclSort.ToolTip = Loc.T("ExclSortTip");

        ExclFilterAll.Content = Loc.T("ExclFilterAll");
        ExclFilterMissing.Content = Loc.T("ExclFilterMissing");
        ExclFilterExists.Content = Loc.T("ExclFilterExists");
        ExclFilterOther.Content = Loc.T("ExclFilterOther");

        SortEStatusAsc.Content = Loc.T("SortEStatusAsc");
        SortEPathAsc.Content = Loc.T("SortEPathAsc");
        SortEPathDesc.Content = Loc.T("SortEPathDesc");
        SortETypeAsc.Content = Loc.T("SortETypeAsc");
        SortESelDesc.Content = Loc.T("SortESelDesc");

        BtnExclSelectMissing.Content = Loc.T("BtnExclSelectMissing");
        BtnExclSelectVisible.Content = Loc.T("BtnSelectVisible");
        BtnExclClearSelection.Content = Loc.T("BtnClear");

        ColESelect.Header = Loc.T("ColSelect");
        ColEStatus.Header = Loc.T("ColStatus");
        ColEType.Header = Loc.T("ColType");
        ColEPath.Header = Loc.T("ColExclPath");

        CtxExclOpenFolder.Header = Loc.T("CtxOpenFolder");
        CtxExclCopyPath.Header = Loc.T("CtxExclCopyPath");
        CtxExclRemoveSingle.Header = Loc.T("CtxExclRemoveSingle");

        BtnExclAddFolder.Content = Loc.T("BtnExclAddFolder");
        BtnExclAddFile.Content = Loc.T("BtnExclAddFile");
        BtnExclCleanMissing.ToolTip = Loc.T("BtnExclCleanMissingTip");
        BtnExclRemove.Content = Loc.T("BtnExclRemove");

        // Log & status
        TxtLogTitle.Text = Loc.T("LogTitle");
        BtnClearLog.Content = Loc.T("BtnClear");
        if (!_isBusy)
        {
            TxtStatus.Text = _allItems.Count > 0 || _allExclusions.Count > 0
                ? Loc.F("StatusReadyStats", _allItems.Count, _allExclusions.Count, _allExclusions.Count(e => e.IsMissing))
                : Loc.T("StatusReady");
        }

        // Refresh row badges and dropdown text in-place
        foreach (var item in _allItems) item.RefreshLocalizedProperties();
        foreach (var ex in _allExclusions) ex.RefreshLocalizedProperties();

        PopulateFolderFilter();
        UpdateStats();
    }

    private void BtnLang_Click(object sender, RoutedEventArgs e) => Loc.ToggleLanguage();

    private void Log(string message)
    {
        Dispatcher.Invoke(() =>
        {
            TxtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
            TxtLog.ScrollToEnd();
        });
    }

    private void SetBusy(bool busy, string statusText, bool indeterminate = false)
    {
        _isBusy = busy;
        BtnRefresh.IsEnabled = !busy;
        BtnRestore.IsEnabled = !busy;
        BtnRestoreMove.IsEnabled = !busy;
        BtnAddExclusion.IsEnabled = !busy;
        BtnDelete.IsEnabled = !busy;
        BtnExclAddFolder.IsEnabled = !busy;
        BtnExclAddFile.IsEnabled = !busy;
        BtnExclCleanMissing.IsEnabled = !busy && _allExclusions.Any(e => e.IsMissing);
        BtnExclRemove.IsEnabled = !busy;
        BtnPause5.IsEnabled = !busy;
        BtnPause10.IsEnabled = !busy;
        BtnPause30.IsEnabled = !busy;
        BtnResumeNow.IsEnabled = !busy && (_pauseResumeAt.HasValue || _protectionStatus.RealTimeProtectionEnabled == false);
        TxtStatus.Text = statusText;
        ProgressBar.IsIndeterminate = busy && indeterminate;
        if (!busy)
        {
            ProgressBar.IsIndeterminate = false;
            ProgressBar.Value = 0;
        }
    }

    private async Task RefreshAllAsync()
    {
        if (_isBusy) return;
        SetBusy(true, Loc.T("StatusLoading"), indeterminate: true);

        try
        {
            var itemsTask = _defender.ListQuarantinedItemsAsync();
            var exclTask = _defender.GetExclusionPathsAsync();
            var protTask = _defender.GetProtectionStatusAsync();
            await Task.WhenAll(itemsTask, exclTask, protTask);

            var items = await itemsTask;
            var exclPaths = await exclTask;
            _protectionStatus = await protTask;
            if (_protectionStatus.RealTimeProtectionEnabled == true && _pauseResumeAt.HasValue)
            {
                _pauseTimer.Stop();
                _pauseResumeAt = null;
            }
            UpdateProtectionUi();

            foreach (var item in items)
            {
                item.IsExcluded = DefenderService.IsPathCoveredByExclusions(item.FullPath, exclPaths);
                item.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(QuarantineItem.IsSelected))
                        UpdateStats();
                };
            }

            _allItems = items;

            var evaluatedExclusions = await Task.Run(() => exclPaths.Select(p => new ExclusionEntry(p)).ToList());
            foreach (var ex in evaluatedExclusions)
            {
                ex.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(ExclusionEntry.IsSelected))
                        UpdateStats();
                };
            }
            _allExclusions = evaluatedExclusions;

            PopulateFolderFilter();
            ApplyQuarantineFilter();
            ApplyExclusionFilter();
            UpdateStats();

            int missingCount = _allExclusions.Count(e => e.IsMissing);
            Log(Loc.F("LogRefreshed", _allItems.Count, _allExclusions.Count, missingCount));
            SetBusy(false, Loc.F("StatusReadyStats", _allItems.Count, _allExclusions.Count, missingCount));
        }
        catch (Exception ex)
        {
            Log(Loc.F("LogLoadError", ex.Message));
            SetBusy(false, Loc.T("StatusError"));
            System.Windows.MessageBox.Show(Loc.F("MsgLoadError", ex.Message), Loc.T("TitleError"),
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void PopulateFolderFilter()
    {
        _suppressFilterEvents = true;
        try
        {
            var previous = CmbFolderFilter.SelectedItem as FolderFilterOption;
            var options = new List<FolderFilterOption>
            {
                new FolderFilterOption { Path = "", Display = Loc.F("AllFolders", _allItems.Count) }
            };

            var groups = _allItems
                .GroupBy(i => i.DirectoryPath, StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(g => g.Count())
                .ThenBy(g => g.Key, StringComparer.OrdinalIgnoreCase);

            foreach (var g in groups)
            {
                options.Add(new FolderFilterOption
                {
                    Path = g.Key,
                    Display = $"{g.Key} ({g.Count()})"
                });
            }

            CmbFolderFilter.ItemsSource = options;
            var match = previous != null
                ? options.FirstOrDefault(o => o.Path.Equals(previous.Path, StringComparison.OrdinalIgnoreCase))
                : null;
            CmbFolderFilter.SelectedItem = match ?? options[0];
        }
        finally
        {
            _suppressFilterEvents = false;
        }
    }

    private void ApplyQuarantineFilter()
    {
        if (!_isInitialized || TxtSearch == null || CmbFolderFilter == null || CmbQuarantineSort == null)
            return;

        var query = (TxtSearch.Text ?? "").Trim();
        var selectedFolder = (CmbFolderFilter.SelectedItem as FolderFilterOption)?.Path ?? "";
        var sortTag = (CmbQuarantineSort.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "date_desc";

        IEnumerable<QuarantineItem> seq = _allItems;

        if (!string.IsNullOrEmpty(selectedFolder))
            seq = seq.Where(i => i.DirectoryPath.Equals(selectedFolder, StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrEmpty(query))
        {
            seq = seq.Where(i =>
                i.FileName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                i.ThreatName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                i.FullPath.Contains(query, StringComparison.OrdinalIgnoreCase));
        }

        seq = sortTag switch
        {
            "date_asc" => seq.OrderBy(i => i.SortDate).ThenBy(i => i.FileName, StringComparer.OrdinalIgnoreCase),
            "name_asc" => seq.OrderBy(i => i.FileName, StringComparer.OrdinalIgnoreCase).ThenByDescending(i => i.SortDate),
            "name_desc" => seq.OrderByDescending(i => i.FileName, StringComparer.OrdinalIgnoreCase).ThenByDescending(i => i.SortDate),
            "threat_asc" => seq.OrderBy(i => i.ThreatName, StringComparer.OrdinalIgnoreCase).ThenBy(i => i.FileName, StringComparer.OrdinalIgnoreCase),
            "dir_asc" => seq.OrderBy(i => i.DirectoryPath, StringComparer.OrdinalIgnoreCase).ThenBy(i => i.FileName, StringComparer.OrdinalIgnoreCase),
            "excl_asc" => seq.OrderBy(i => i.IsExcluded).ThenByDescending(i => i.SortDate),
            "sel_desc" => seq.OrderByDescending(i => i.IsSelected).ThenByDescending(i => i.SortDate),
            _ => seq.OrderByDescending(i => i.SortDate).ThenBy(i => i.FileName, StringComparer.OrdinalIgnoreCase)
        };

        _filteredItems.Clear();
        foreach (var item in seq)
            _filteredItems.Add(item);

        UpdateStats();
    }

    private void ApplyExclusionFilter()
    {
        if (!_isInitialized || TxtExclSearch == null || CmbExclStatusFilter == null || CmbExclSort == null)
            return;

        var query = (TxtExclSearch.Text ?? "").Trim();
        var statusTag = (CmbExclStatusFilter.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "all";
        var sortTag = (CmbExclSort.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "status_asc";

        IEnumerable<ExclusionEntry> seq = _allExclusions;

        seq = statusTag switch
        {
            "missing" => seq.Where(e => e.State == ExclusionExistenceState.Missing),
            "exists" => seq.Where(e => e.State == ExclusionExistenceState.Exists),
            "other" => seq.Where(e => e.State is ExclusionExistenceState.DriveUnavailable or ExclusionExistenceState.Wildcard),
            _ => seq
        };

        if (!string.IsNullOrEmpty(query))
            seq = seq.Where(e => e.Path.Contains(query, StringComparison.OrdinalIgnoreCase));

        seq = sortTag switch
        {
            "path_asc" => seq.OrderBy(e => e.Path, StringComparer.OrdinalIgnoreCase),
            "path_desc" => seq.OrderByDescending(e => e.Path, StringComparer.OrdinalIgnoreCase),
            "type_asc" => seq.OrderBy(e => e.EntryType, StringComparer.OrdinalIgnoreCase).ThenBy(e => e.Path, StringComparer.OrdinalIgnoreCase),
            "sel_desc" => seq.OrderByDescending(e => e.IsSelected).ThenBy(e => e.StatusSortOrder).ThenBy(e => e.Path, StringComparer.OrdinalIgnoreCase),
            _ => seq.OrderBy(e => e.StatusSortOrder).ThenBy(e => e.Path, StringComparer.OrdinalIgnoreCase)
        };

        _filteredExclusions.Clear();
        foreach (var e in seq)
            _filteredExclusions.Add(e);

        UpdateStats();
    }

    private void UpdateStats()
    {
        if (!_isInitialized || TxtStats == null || TabQuarantine == null || TabExclusions == null || BtnExclCleanMissing == null || TxtExclSummary == null)
            return;

        var selectedQ = _allItems.Count(i => i.IsSelected);
        var missingEx = _allExclusions.Count(e => e.IsMissing);
        var existsEx = _allExclusions.Count(e => e.State == ExclusionExistenceState.Exists);
        var offlineEx = _allExclusions.Count(e => e.State == ExclusionExistenceState.DriveUnavailable);
        var selectedEx = _allExclusions.Count(e => e.IsSelected);

        TxtStats.Text = Loc.F("HeaderStats", _allItems.Count, selectedQ, _allExclusions.Count, missingEx);
        TabQuarantine.Header = Loc.F("TabQuarantine", _allItems.Count);
        TabExclusions.Header = missingEx > 0
            ? Loc.F("TabExclusionsMissing", _allExclusions.Count, missingEx)
            : Loc.F("TabExclusions", _allExclusions.Count);

        BtnExclCleanMissing.Content = Loc.F("BtnExclCleanMissing", missingEx);
        BtnExclCleanMissing.IsEnabled = !_isBusy && missingEx > 0;
        TxtExclSummary.Text = Loc.F("ExclSummary", existsEx, missingEx, offlineEx, selectedEx);
    }

    private List<QuarantineItem> GetCheckedItems()
    {
        var checkedItems = _allItems.Where(i => i.IsSelected).ToList();
        if (checkedItems.Count == 0 && GridQuarantine.SelectedItems.Count > 0)
            return GridQuarantine.SelectedItems.OfType<QuarantineItem>().ToList();
        return checkedItems;
    }

    // --- UI EVENTS ---

    private async void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.F5 && !_isBusy)
        {
            e.Handled = true;
            await RefreshAllAsync();
        }
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e) => await RefreshAllAsync();

    private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e) => ApplyQuarantineFilter();

    private void CmbFolderFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_suppressFilterEvents)
            ApplyQuarantineFilter();
    }

    private void CmbQuarantineSort_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyQuarantineFilter();

    private void TxtExclSearch_TextChanged(object sender, TextChangedEventArgs e) => ApplyExclusionFilter();

    private void CmbExclStatusFilter_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyExclusionFilter();

    private void CmbExclSort_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyExclusionFilter();

    private void RowCheckBox_Click(object sender, RoutedEventArgs e) => UpdateStats();

    private void ExclRowCheckBox_Click(object sender, RoutedEventArgs e) => UpdateStats();

    private void BtnSelectVisible_Click(object sender, RoutedEventArgs e)
    {
        foreach (var item in _filteredItems) item.IsSelected = true;
        UpdateStats();
    }

    private void BtnClearSelection_Click(object sender, RoutedEventArgs e)
    {
        foreach (var item in _allItems) item.IsSelected = false;
        UpdateStats();
    }

    private void BtnInvertSelection_Click(object sender, RoutedEventArgs e)
    {
        foreach (var item in _filteredItems) item.IsSelected = !item.IsSelected;
        UpdateStats();
    }

    private void GridQuarantine_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Space && GridQuarantine.SelectedItems.Count > 0)
        {
            var selected = GridQuarantine.SelectedItems.OfType<QuarantineItem>().ToList();
            bool targetState = selected.Any(x => !x.IsSelected);
            foreach (var item in selected) item.IsSelected = targetState;
            UpdateStats();
            e.Handled = true;
        }
    }

    private void GridQuarantine_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (GridQuarantine.SelectedItem is QuarantineItem item)
        {
            item.IsSelected = !item.IsSelected;
            UpdateStats();
        }
    }

    private void GridExclusions_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Space && GridExclusions.SelectedItems.Count > 0)
        {
            var selected = GridExclusions.SelectedItems.OfType<ExclusionEntry>().ToList();
            bool targetState = selected.Any(x => !x.IsSelected);
            foreach (var item in selected) item.IsSelected = targetState;
            UpdateStats();
            e.Handled = true;
        }
    }

    private void GridExclusions_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (GridExclusions.SelectedItem is ExclusionEntry entry)
        {
            entry.IsSelected = !entry.IsSelected;
            UpdateStats();
        }
    }

    private void CtxOpenFolder_Click(object sender, RoutedEventArgs e)
    {
        if (GridQuarantine.SelectedItem is QuarantineItem item)
        {
            var dir = item.DirectoryPath;
            if (Directory.Exists(dir))
                Process.Start("explorer.exe", $"\"{dir}\"");
            else
                Log(Loc.F("LogFolderNotFound", dir));
        }
    }

    private void CtxCopyPath_Click(object sender, RoutedEventArgs e)
    {
        if (GridQuarantine.SelectedItem is QuarantineItem item)
        {
            System.Windows.Clipboard.SetText(item.FullPath);
            TxtStatus.Text = Loc.F("StatusCopied", item.FullPath);
        }
    }

    private async void CtxExcludeSingleDir_Click(object sender, RoutedEventArgs e)
    {
        if (GridQuarantine.SelectedItem is QuarantineItem item && !string.IsNullOrWhiteSpace(item.DirectoryPath))
            await RunAddExclusionsAsync(new[] { item.DirectoryPath });
    }

    private void CtxExclOpenFolder_Click(object sender, RoutedEventArgs e)
    {
        if (GridExclusions.SelectedItem is ExclusionEntry entry)
        {
            var p = entry.ExpandedPath;
            if (Directory.Exists(p))
                Process.Start("explorer.exe", $"\"{p}\"");
            else if (File.Exists(p))
                Process.Start("explorer.exe", $"/select,\"{p}\"");
            else
                Log(Loc.F("LogPathNotFound", p));
        }
    }

    private void CtxExclCopyPath_Click(object sender, RoutedEventArgs e)
    {
        if (GridExclusions.SelectedItem is ExclusionEntry entry)
        {
            System.Windows.Clipboard.SetText(entry.Path);
            TxtStatus.Text = Loc.F("StatusCopied", entry.Path);
        }
    }

    private async void CtxExclRemoveSingle_Click(object sender, RoutedEventArgs e)
    {
        if (GridExclusions.SelectedItem is ExclusionEntry entry)
            await RunRemoveExclusionsAsync(new[] { entry.Path });
    }

    // --- BULK QUARANTINE ACTIONS ---

    private async void BtnRestore_Click(object sender, RoutedEventArgs e)
    {
        var items = GetCheckedItems();
        if (items.Count == 0)
        {
            System.Windows.MessageBox.Show(Loc.T("MsgSelectToRestore"), Loc.T("TitleNoSelection"),
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        bool autoExclude = ChkAutoExclude.IsChecked == true;
        var uniqueDirs = items.Select(i => i.DirectoryPath)
            .Where(d => !string.IsNullOrWhiteSpace(d))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var confirmMsg = Loc.F("MsgConfirmRestore", items.Count) +
                         (autoExclude ? Loc.F("MsgConfirmRestoreExcl", uniqueDirs.Count) : "") +
                         Loc.T("MsgContinue");
        if (System.Windows.MessageBox.Show(confirmMsg, Loc.T("TitleRestore"), MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        SetBusy(true, Loc.T("StatusRestoring"));
        ProgressBar.Maximum = items.Count;
        ProgressBar.Value = 0;

        int okCount = 0, failCount = 0;
        try
        {
            if (autoExclude && uniqueDirs.Count > 0)
            {
                TxtStatus.Text = Loc.T("StatusAddingExcl");
                var exRes = await _defender.AddExclusionPathsAsync(uniqueDirs);
                Log(exRes.Message);
            }

            for (int idx = 0; idx < items.Count; idx++)
            {
                var item = items[idx];
                TxtStatus.Text = Loc.F("StatusRestoringItem", idx + 1, items.Count, item.FileName);
                var res = await _defender.RestoreItemToOriginalAsync(item);
                Log(res.Message);
                if (res.Success) okCount++; else failCount++;
                ProgressBar.Value = idx + 1;
            }
        }
        finally
        {
            SetBusy(false, Loc.F("StatusDoneCounts", okCount, failCount));
        }

        await RefreshAllAsync();
    }

    private async void BtnRestoreMove_Click(object sender, RoutedEventArgs e)
    {
        var items = GetCheckedItems();
        if (items.Count == 0)
        {
            System.Windows.MessageBox.Show(Loc.T("MsgSelectToMove"), Loc.T("TitleNoSelection"),
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        using var dlg = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = Loc.F("DlgMoveDesc", items.Count),
            UseDescriptionForTitle = true
        };

        if (dlg.ShowDialog() != System.Windows.Forms.DialogResult.OK || string.IsNullOrWhiteSpace(dlg.SelectedPath))
            return;

        string destDir = dlg.SelectedPath;
        bool autoExclude = ChkAutoExclude.IsChecked == true;
        bool purgeFromQuarantine = ChkPurgeOnMove.IsChecked == true;

        SetBusy(true, Loc.F("StatusMovingTo", destDir));
        ProgressBar.Maximum = items.Count;
        ProgressBar.Value = 0;

        int okCount = 0, failCount = 0;
        try
        {
            if (autoExclude)
            {
                TxtStatus.Text = Loc.F("StatusAddingTargetExcl", destDir);
                var exRes = await _defender.AddExclusionPathsAsync(new[] { destDir });
                Log(Loc.F("LogTargetExcl", exRes.Message, destDir));
            }

            for (int idx = 0; idx < items.Count; idx++)
            {
                var item = items[idx];
                TxtStatus.Text = Loc.F("StatusMovingItem", idx + 1, items.Count, item.FileName);
                var res = await _defender.RestoreAndMoveItemAsync(item, destDir, purgeFromQuarantine);
                Log(res.Message);
                if (res.Success) okCount++; else failCount++;
                ProgressBar.Value = idx + 1;
            }

            if (okCount > 0)
            {
                var openAsk = System.Windows.MessageBox.Show(
                    Loc.F("MsgMoveDoneOpen", okCount, failCount, destDir),
                    Loc.T("TitleMoveDone"), MessageBoxButton.YesNo, MessageBoxImage.Information);
                if (openAsk == MessageBoxResult.Yes)
                    Process.Start("explorer.exe", $"\"{destDir}\"");
            }
        }
        finally
        {
            SetBusy(false, Loc.F("StatusMoveDone", okCount, failCount));
        }

        await RefreshAllAsync();
    }

    private async void BtnAddExclusion_Click(object sender, RoutedEventArgs e)
    {
        var items = GetCheckedItems();
        var seedDirs = items.Select(i => i.DirectoryPath)
            .Where(d => !string.IsNullOrWhiteSpace(d))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var dialog = new ExcludeDialog(seedDirs) { Owner = this };
        if (dialog.ShowDialog() == true && dialog.ResultPaths.Count > 0)
            await RunAddExclusionsAsync(dialog.ResultPaths);
    }

    private async Task RunAddExclusionsAsync(IEnumerable<string> paths)
    {
        SetBusy(true, Loc.T("StatusAddingExclPlural"), indeterminate: true);
        try
        {
            var list = paths.ToList();
            var res = await _defender.AddExclusionPathsAsync(list);
            Log($"{res.Message} => {string.Join(", ", list)}");
            if (!res.Success && !string.IsNullOrWhiteSpace(res.RawOutput))
                Log(Loc.F("LogDetail", res.RawOutput));
        }
        finally
        {
            SetBusy(false, Loc.T("StatusExclAddDone"));
        }
        await RefreshAllAsync();
    }

    private async Task RunRemoveExclusionsAsync(IEnumerable<string> paths)
    {
        var list = paths.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (list.Count == 0) return;

        SetBusy(true, Loc.F("StatusRemovingExcl", list.Count), indeterminate: true);
        try
        {
            var res = await _defender.RemoveExclusionPathsAsync(list);
            Log($"{res.Message} => {string.Join(", ", list)}");
            if (!res.Success && !string.IsNullOrWhiteSpace(res.RawOutput))
                Log(Loc.F("LogDetail", res.RawOutput));
        }
        finally
        {
            SetBusy(false, Loc.T("StatusExclRemoveDone"));
        }

        await RefreshAllAsync();
    }

    private async void BtnDelete_Click(object sender, RoutedEventArgs e)
    {
        var items = GetCheckedItems();
        if (items.Count == 0)
        {
            System.Windows.MessageBox.Show(Loc.T("MsgSelectToDelete"), Loc.T("TitleNoSelection"),
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var existingOnDisk = items.Count(i => File.Exists(i.FullPath));
        var extraWarn = existingOnDisk > 0 ? Loc.F("MsgDeleteDiskWarn", existingOnDisk) : "";

        var confirm = System.Windows.MessageBox.Show(
            Loc.F("MsgConfirmDelete", items.Count, extraWarn),
            Loc.T("TitleConfirmDelete"),
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm != MessageBoxResult.Yes)
            return;

        SetBusy(true, Loc.T("StatusDeleting"));
        ProgressBar.Maximum = items.Count;
        ProgressBar.Value = 0;

        int okCount = 0, failCount = 0;
        try
        {
            for (int idx = 0; idx < items.Count; idx++)
            {
                var item = items[idx];
                TxtStatus.Text = Loc.F("StatusDeletingItem", idx + 1, items.Count, item.FileName);
                var res = await _defender.DeleteQuarantinedItemAsync(item, deleteExistingDiskFile: true);
                Log(res.Message);
                if (res.Success) okCount++; else failCount++;
                ProgressBar.Value = idx + 1;
            }
        }
        finally
        {
            SetBusy(false, Loc.F("StatusDeleteDone", okCount, failCount));
        }

        await RefreshAllAsync();
    }

    // --- EXCLUSIONS TAB ACTIONS ---

    private void BtnExclSelectMissing_Click(object sender, RoutedEventArgs e)
    {
        foreach (var ex in _allExclusions) ex.IsSelected = ex.IsMissing;
        UpdateStats();
    }

    private void BtnExclSelectVisible_Click(object sender, RoutedEventArgs e)
    {
        foreach (var ex in _filteredExclusions) ex.IsSelected = true;
        UpdateStats();
    }

    private void BtnExclClearSelection_Click(object sender, RoutedEventArgs e)
    {
        foreach (var ex in _allExclusions) ex.IsSelected = false;
        UpdateStats();
    }

    private async void BtnExclCleanMissing_Click(object sender, RoutedEventArgs e)
    {
        var missing = _allExclusions.Where(x => x.IsMissing).Select(x => x.Path).ToList();
        if (missing.Count == 0)
        {
            System.Windows.MessageBox.Show(Loc.T("MsgNoMissingExcl"), Loc.T("TitleClean"),
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var preview = string.Join(Environment.NewLine, missing.Take(15).Select(p => "  • " + p));
        if (missing.Count > 15)
            preview += Environment.NewLine + Loc.F("MsgMorePaths", missing.Count - 15);

        var confirm = System.Windows.MessageBox.Show(
            Loc.F("MsgConfirmCleanMissing", missing.Count, preview),
            Loc.T("TitleCleanMissing"),
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirm != MessageBoxResult.Yes)
            return;

        await RunRemoveExclusionsAsync(missing);
    }

    private async void BtnExclAddFolder_Click(object sender, RoutedEventArgs e)
    {
        using var dlg = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = Loc.T("DlgAddExclFolder"),
            UseDescriptionForTitle = true
        };
        if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.SelectedPath))
            await RunAddExclusionsAsync(new[] { dlg.SelectedPath });
    }

    private async void BtnExclAddFile_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Title = Loc.T("DlgAddExclFile"),
            Multiselect = true
        };
        if (dlg.ShowDialog() == true && dlg.FileNames.Length > 0)
            await RunAddExclusionsAsync(dlg.FileNames);
    }

    private async void BtnExclRemove_Click(object sender, RoutedEventArgs e)
    {
        var selected = _allExclusions.Where(x => x.IsSelected).Select(x => x.Path).ToList();
        if (selected.Count == 0 && GridExclusions.SelectedItems.Count > 0)
            selected = GridExclusions.SelectedItems.OfType<ExclusionEntry>().Select(x => x.Path).ToList();

        if (selected.Count == 0)
        {
            System.Windows.MessageBox.Show(Loc.T("MsgSelectExclToRemove"), Loc.T("TitleNoSelection"),
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (System.Windows.MessageBox.Show(
                Loc.F("MsgConfirmRemoveExcl", selected.Count),
                Loc.T("TitleRemoveExcl"), MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        await RunRemoveExclusionsAsync(selected);
    }

    private void BtnClearLog_Click(object sender, RoutedEventArgs e) => TxtLog.Clear();

    // --- TIMED REAL-TIME PROTECTION PAUSE ---

    private void UpdateProtectionUi()
    {
        if (!_isInitialized || TxtRtpStatus == null || BadgeRtp == null || TxtTamperStatus == null || BadgeTamper == null)
            return;

        if (_pauseResumeAt.HasValue)
        {
            var rem = _pauseResumeAt.Value - DateTime.Now;
            if (rem < TimeSpan.Zero) rem = TimeSpan.Zero;
            var mmss = $"{(int)rem.TotalMinutes:00}:{rem.Seconds:00}";
            TxtRtpStatus.Text = Loc.F("RtpPausedCountdown", mmss);
            BadgeRtp.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(180, 83, 9));
            BorderRtpBar.BorderBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(245, 158, 11));
        }
        else if (_protectionStatus.RealTimeProtectionEnabled == true)
        {
            TxtRtpStatus.Text = Loc.T("RtpOn");
            BadgeRtp.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(6, 95, 70));
            BorderRtpBar.BorderBrush = (System.Windows.Media.Brush)FindResource("BorderBrushDark");
        }
        else if (_protectionStatus.RealTimeProtectionEnabled == false)
        {
            TxtRtpStatus.Text = Loc.T("RtpOff");
            BadgeRtp.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(153, 27, 27));
            BorderRtpBar.BorderBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(239, 68, 68));
        }
        else
        {
            TxtRtpStatus.Text = Loc.T("RtpUnknown");
            BadgeRtp.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(51, 65, 85));
            BorderRtpBar.BorderBrush = (System.Windows.Media.Brush)FindResource("BorderBrushDark");
        }

        if (_protectionStatus.IsTamperProtected == true)
        {
            TxtTamperStatus.Text = Loc.T("TpBadgeOn");
            BadgeTamper.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(120, 53, 15));
        }
        else if (_protectionStatus.IsTamperProtected == false)
        {
            TxtTamperStatus.Text = Loc.T("TpBadgeOff");
            BadgeTamper.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(30, 64, 175));
        }
        else
        {
            TxtTamperStatus.Text = "Tamper Protection: ?";
            BadgeTamper.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(51, 65, 85));
        }

        BtnResumeNow.IsEnabled = !_isBusy && (_pauseResumeAt.HasValue || _protectionStatus.RealTimeProtectionEnabled == false);
    }

    private async void BtnPause5_Click(object sender, RoutedEventArgs e) => await PauseRealtimeAsync(5);
    private async void BtnPause10_Click(object sender, RoutedEventArgs e) => await PauseRealtimeAsync(10);
    private async void BtnPause30_Click(object sender, RoutedEventArgs e) => await PauseRealtimeAsync(30);

    private async Task PauseRealtimeAsync(int minutes)
    {
        if (_isBusy) return;
        SetBusy(true, Loc.F("StatusPausingRtp", minutes), indeterminate: true);

        try
        {
            _protectionStatus = await _defender.GetProtectionStatusAsync();
            UpdateProtectionUi();

            if (_protectionStatus.IsTamperProtected == true)
            {
                Log(Loc.F("LogRtpPauseFailed", Loc.T("SvcRtpStillActive")));
                SetBusy(false, Loc.T("TitleTamperBlocked"));
                var openSec = System.Windows.MessageBox.Show(
                    Loc.T("MsgTamperBlocked"),
                    Loc.T("TitleTamperBlocked"),
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Information);
                if (openSec == MessageBoxResult.Yes)
                    DefenderService.OpenWindowsSecurityThreatSettings();
                return;
            }

            var res = await _defender.SetRealtimeProtectionAsync(enable: false);
            _protectionStatus = await _defender.GetProtectionStatusAsync();

            if (res.Success)
            {
                _pauseResumeAt = DateTime.Now.AddMinutes(minutes);
                _pauseTimer.Start();
                Log(Loc.F("LogRtpPaused", minutes, _pauseResumeAt.Value.ToString("HH:mm:ss")));
                SetBusy(false, Loc.F("LogRtpPaused", minutes, _pauseResumeAt.Value.ToString("HH:mm:ss")));
            }
            else
            {
                Log(Loc.F("LogRtpPauseFailed", res.Message));
                SetBusy(false, res.Message);
                var openSec = System.Windows.MessageBox.Show(
                    res.Message + "\n\n" + Loc.T("MsgTamperBlocked"),
                    Loc.T("TitleWarning"),
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);
                if (openSec == MessageBoxResult.Yes)
                    DefenderService.OpenWindowsSecurityThreatSettings();
            }
        }
        catch (Exception ex)
        {
            Log(Loc.F("LogRtpPauseFailed", ex.Message));
            SetBusy(false, Loc.T("StatusError"));
        }
        finally
        {
            UpdateProtectionUi();
        }
    }

    private async void BtnResumeNow_Click(object sender, RoutedEventArgs e) => await ResumeRealtimeAsync(autoExpired: false);

    private async Task ResumeRealtimeAsync(bool autoExpired)
    {
        _pauseTimer.Stop();
        _pauseResumeAt = null;
        UpdateProtectionUi();

        SetBusy(true, Loc.T("StatusResumingRtp"), indeterminate: true);
        try
        {
            var res = await _defender.SetRealtimeProtectionAsync(enable: true);
            _protectionStatus = await _defender.GetProtectionStatusAsync();
            if (res.Success)
            {
                var msg = autoExpired ? Loc.T("LogRtpAutoResumed") : Loc.T("LogRtpResumed");
                Log(msg);
                SetBusy(false, msg);
            }
            else
            {
                Log(Loc.F("LogRtpResumeFailed", res.Message));
                SetBusy(false, res.Message);
            }
        }
        catch (Exception ex)
        {
            Log(Loc.F("LogRtpResumeFailed", ex.Message));
            SetBusy(false, Loc.T("StatusError"));
        }
        finally
        {
            UpdateProtectionUi();
        }
    }

    private async void PauseTimer_Tick(object? sender, EventArgs e)
    {
        if (!_pauseResumeAt.HasValue)
        {
            _pauseTimer.Stop();
            return;
        }

        if (DateTime.Now >= _pauseResumeAt.Value)
        {
            await ResumeRealtimeAsync(autoExpired: true);
            return;
        }

        UpdateProtectionUi();
    }

    private void BtnWinSec_Click(object sender, RoutedEventArgs e)
    {
        try { DefenderService.OpenWindowsSecurityThreatSettings(); }
        catch (Exception ex) { Log(ex.Message); }
    }

    private async void Window_Closing(object sender, CancelEventArgs e)
    {
        if (_closingConfirmed || !_pauseResumeAt.HasValue)
            return;

        var rem = _pauseResumeAt.Value - DateTime.Now;
        if (rem < TimeSpan.Zero) rem = TimeSpan.Zero;
        var mmss = $"{(int)rem.TotalMinutes:00}:{rem.Seconds:00}";

        var answer = System.Windows.MessageBox.Show(
            Loc.F("MsgCloseWhilePaused", mmss),
            Loc.T("TitleCloseWhilePaused"),
            MessageBoxButton.YesNoCancel,
            MessageBoxImage.Warning);

        if (answer == MessageBoxResult.Cancel)
        {
            e.Cancel = true;
            return;
        }

        if (answer == MessageBoxResult.Yes)
        {
            e.Cancel = true;
            _closingConfirmed = true;
            await ResumeRealtimeAsync(autoExpired: false);
            Close();
        }
        else
        {
            _closingConfirmed = true;
        }
    }

    private class FolderFilterOption
    {
        public string Path { get; set; } = string.Empty;
        public string Display { get; set; } = string.Empty;
        public override string ToString() => Display;
    }
}
