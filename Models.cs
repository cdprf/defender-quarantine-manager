using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;

namespace DefenderQuarantineManager;

public class QuarantineItem : INotifyPropertyChanged
{
    private bool _isSelected;
    private bool _isExcluded;
    private string _vtBadge = "—";
    private int _vtMalicious = -1;

    public bool IsSelected
    {
        get => _isSelected;
        set { if (_isSelected != value) { _isSelected = value; OnPropertyChanged(); } }
    }

    public bool IsExcluded
    {
        get => _isExcluded;
        set
        {
            if (_isExcluded != value)
            {
                _isExcluded = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ExclusionStatus));
            }
        }
    }

    public string VtBadge
    {
        get => _vtBadge;
        set { if (_vtBadge != value) { _vtBadge = value; OnPropertyChanged(); } }
    }

    public int VtMalicious
    {
        get => _vtMalicious;
        set { if (_vtMalicious != value) { _vtMalicious = value; OnPropertyChanged(); OnPropertyChanged(nameof(VtColorState)); } }
    }

    public string VtColorState => VtMalicious < 0 ? "None" : (VtMalicious == 0 ? "Clean" : "Malicious");

    public string ThreatName { get; set; } = string.Empty;
    public string ResourceType { get; set; } = "file";
    public string FullPath { get; set; } = string.Empty;
    public string FileName => string.IsNullOrWhiteSpace(FullPath) ? "" : Path.GetFileName(FullPath);
    public string DirectoryPath => string.IsNullOrWhiteSpace(FullPath) ? "" : (Path.GetDirectoryName(FullPath) ?? "");
    public string QuarantinedAtRaw { get; set; } = string.Empty;
    public DateTime? QuarantinedAtLocal { get; set; }
    public DateTime SortDate => QuarantinedAtLocal ?? DateTime.MinValue;
    public string QuarantinedAtDisplay => QuarantinedAtLocal.HasValue
        ? QuarantinedAtLocal.Value.ToString("yyyy-MM-dd HH:mm:ss")
        : QuarantinedAtRaw;
    public string ExclusionStatus => IsExcluded ? Loc.T("BadgeExcluded") : Loc.T("BadgeNo");

    public void RefreshLocalizedProperties()
    {
        OnPropertyChanged(nameof(ExclusionStatus));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public enum ExclusionExistenceState
{
    Missing = 0,          // Drive is ready/mounted and neither file nor directory exists
    DriveUnavailable = 1, // Drive root is not mounted/locked (e.g. BitLocker / offline VHDX)
    Wildcard = 2,         // Contains * or ? pattern
    Exists = 3            // Exists on disk
}

public enum ExclusionEntryKind
{
    Folder,
    File,
    Missing,
    Pattern,
    Network,
    Offline,
    Rule,
    Unknown
}

public class ExclusionEntry : INotifyPropertyChanged
{
    private bool _isSelected;

    public bool IsSelected
    {
        get => _isSelected;
        set { if (_isSelected != value) { _isSelected = value; OnPropertyChanged(); } }
    }

    public string Path { get; }
    public string ExpandedPath { get; }
    public ExclusionExistenceState State { get; }
    public ExclusionEntryKind Kind { get; }

    public int StatusSortOrder => (int)State;
    public bool IsMissing => State == ExclusionExistenceState.Missing;

    public string StatusText => State switch
    {
        ExclusionExistenceState.Exists => Loc.T("StatusExists"),
        ExclusionExistenceState.Missing => Loc.T("StatusMissing"),
        ExclusionExistenceState.DriveUnavailable => Loc.T("StatusDriveUnavailable"),
        ExclusionExistenceState.Wildcard => Loc.T("StatusWildcard"),
        _ => Loc.T("StatusUnknown")
    };

    public string EntryType => Kind switch
    {
        ExclusionEntryKind.Folder => Loc.T("TypeFolder"),
        ExclusionEntryKind.File => Loc.T("TypeFile"),
        ExclusionEntryKind.Missing => Loc.T("TypeMissing"),
        ExclusionEntryKind.Pattern => Loc.T("TypePattern"),
        ExclusionEntryKind.Network => Loc.T("TypeNetwork"),
        ExclusionEntryKind.Offline => Loc.T("TypeOffline"),
        ExclusionEntryKind.Rule => Loc.T("TypeRule"),
        _ => Loc.T("TypeUnknown")
    };

    public ExclusionEntry(string path)
    {
        Path = path;
        ExpandedPath = Environment.ExpandEnvironmentVariables(path.Trim());
        (State, Kind) = EvaluatePath(ExpandedPath);
    }

    public void RefreshLocalizedProperties()
    {
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(EntryType));
    }

    private static (ExclusionExistenceState State, ExclusionEntryKind Kind) EvaluatePath(string p)
    {
        if (string.IsNullOrWhiteSpace(p))
            return (ExclusionExistenceState.Missing, ExclusionEntryKind.Missing);

        if (p.Contains('*') || p.Contains('?'))
            return (ExclusionExistenceState.Wildcard, ExclusionEntryKind.Pattern);

        try
        {
            if (Directory.Exists(p))
                return (ExclusionExistenceState.Exists, ExclusionEntryKind.Folder);
            if (File.Exists(p))
                return (ExclusionExistenceState.Exists, ExclusionEntryKind.File);

            var root = System.IO.Path.GetPathRoot(p);
            if (!string.IsNullOrEmpty(root))
            {
                if (root.StartsWith(@"\\", StringComparison.Ordinal))
                {
                    if (!Directory.Exists(root))
                        return (ExclusionExistenceState.DriveUnavailable, ExclusionEntryKind.Network);
                }
                else
                {
                    var drive = new DriveInfo(root);
                    if (!drive.IsReady)
                        return (ExclusionExistenceState.DriveUnavailable, ExclusionEntryKind.Offline);
                }
            }
            else
            {
                return (ExclusionExistenceState.Wildcard, ExclusionEntryKind.Rule);
            }
        }
        catch
        {
            return (ExclusionExistenceState.DriveUnavailable, ExclusionEntryKind.Unknown);
        }

        return (ExclusionExistenceState.Missing, ExclusionEntryKind.Missing);
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public class OperationResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string RawOutput { get; set; } = string.Empty;
}

public class DefenderProtectionStatus
{
    public bool? RealTimeProtectionEnabled { get; set; }
    public bool? IsTamperProtected { get; set; }
}
