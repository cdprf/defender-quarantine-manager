# Defender Quarantine Manager

A fast, lightweight native Windows WPF desktop utility for managing **Windows Defender** quarantined items and exclusion paths in bulk.

Built around official Microsoft Defender interfaces (`MpCmdRun.exe` and `Get-MpPreference` / `Add-MpPreference` / `Remove-MpPreference`) with a dark UI, instant live filtering/sorting, and built-in **English / Turkish** language switching.

![Defender Quarantine Manager](assets/screenshot.png)

## Features

### Quarantine Management
- **Fast Bulk Selection**: Checkbox multi-select, live search (file name, threat name, or path), quick parent-folder filter dropdown, `Select Visible`, `Clear`, `Invert`, `Space` toggle, and double-click toggle.
- **Restore to Original Location**: Bulk restore selected items via `MpCmdRun.exe -Restore -FilePath`, with an optional pre-step to automatically add target directories to Defender exclusions so files are not immediately re-quarantined.
- **Restore & Move to Another Folder**: Extract selected quarantined items to a custom destination folder with automatic filename collision handling (e.g., `file (2).exe`), optional destination exclusion, and optional quarantine record cleanup.
- **Add Folders to Exclusions**: Editable exclusion dialog with a one-click **Move All Up One Level** button (handy for excluding a parent tool directory instead of deep nested folders).
- **Permanent Deletion**: Safely remove selected items from both quarantine and disk with confirmation warnings.
- **Sorting**: Sort by date (newest/oldest), file name, threat name, folder path, exclusion status, or selected state — via quick dropdown or clickable column headers.

### Defender Exclusions Management
- **Smart Existence Detection**: Automatically classifies every `ExclusionPath` entry as:
  - **Exists** — file or folder currently exists on disk
  - **Missing** — mounted drive, path no longer exists
  - **Drive Offline** — locked BitLocker drive, unmounted VHDX/removable drive, or offline network share (protected from accidental cleanup)
  - **Pattern (`*`)** — wildcard or rule-based exclusion (protected from accidental cleanup)
- **One-Click Dead Exclusion Cleanup**: `Clean Missing` removes stale exclusions on mounted drives after showing a preview confirmation dialog.
- **Add / Remove / Filter / Sort**: Add folders or files, filter by status or search text, sort by status/path/type, and open paths directly in Explorer.

### Timed Real-Time Protection Pause (5 / 10 / 30 min)
- **Live Status Bar**: Displays current **Real-Time Protection** and **Tamper Protection** states directly in the app.
- **Quick Timed Pause (`5 min` / `10 min` / `30 min`)**: Uses Microsoft's official `Set-MpPreference -DisableRealtimeMonitoring` cmdlet with a live countdown and automatic re-enabling when the timer expires (plus a `Resume Now` button and a safety prompt if closing while paused).
- **Tamper Protection Aware**: Strictly respects Windows Tamper Protection (never attempts to bypass it). If Tamper Protection is ON, explains why Windows blocks programmatic toggling and provides a one-click button to open **Windows Security → Virus & threat protection settings**.

### VirusTotal Integration
- **Instant SHA-256 Lookup (No API Key Needed)**: Safely extracts quarantined files into a temporary isolated staging directory, computes SHA-256, immediately cleans up the temporary copy (leaving the original file safely in quarantine), and opens the VirusTotal report in your browser.
- **Optional VirusTotal API v3 Support**: Configure your free personal API key in **⚙ Settings** to see live AV detection ratios in-app and automatically upload unknown files (including files > 32 MB via `upload_url`) for analysis.

### Auto-Start & System Tray
- **Start with Windows**: Toggle in **⚙ Settings** to launch automatically at logon (minimized to tray) via an elevated Windows Scheduled Task (`DefenderQuarantineManager-AutoStart`) so UAC never blocks startup.
- **System Tray Mode**: Minimizing or closing hides the app cleanly to the System Tray with a shield icon, live tooltip, double-click restore, and a right-click tray menu (Open, Refresh, Pause 5/10/30 min, Resume, Exit). Supports `--minimized` CLI argument and single-instance detection.

### Bilingual UI (EN / TR)
- Automatically detects the Windows UI language on first launch (English for international systems, Turkish for Turkish Windows).
- Includes an instant **EN ↔ TR** switcher in the top header bar (preference saved to `%APPDATA%\DefenderQuarantineManager\settings.json`).

## Installation & Download

Download the latest release from [GitHub Releases](https://github.com/cdprf/defender-quarantine-manager/releases):

- **Recommended — Windows Installer (`DefenderQuarantineManager-Setup-v1.2.0.exe`)**:
  - **Zero prerequisites** (self-contained — no .NET runtime installation required).
  - Installs to `Program Files`, creates Start Menu & Desktop shortcuts, and registers a standard Windows uninstaller.
  - Supports both **English** and **Turkish** setup languages.
- **Standalone Portable (`DefenderQuarantineManager-Portable-x64.exe`)**:
  - **Zero prerequisites** — run directly from any folder or USB drive without installing.
- **Lightweight Framework-Dependent (`DefenderQuarantineManager.exe`, ~285 KB)**:
  - Requires [.NET 7.0 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/7.0).

## Requirements

- Windows 10 / Windows 11 (x64)
- Administrator privileges (UAC elevation is requested automatically via `app.manifest`, required by Microsoft Defender)
- *(No .NET installation required when using the Setup Installer or Portable EXE.)*

## Build from Source

```powershell
# Clone repository
git clone https://github.com/cdprf/defender-quarantine-manager.git
cd defender-quarantine-manager

# Build all artifacts (lightweight EXE, zero-dependency portable EXE, and Inno Setup installer)
.\build-release.ps1
```

Or build individually with `dotnet publish`:

```powershell
# Zero-dependency standalone single-file executable
dotnet publish DefenderQuarantineManager.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o dist-standalone
```

## Notes & Safety

- This tool uses only standard, documented Microsoft Defender CLI (`MpCmdRun.exe`) and PowerShell (`*-MpPreference`) commands. It does **not** disable Windows Defender or bypass Tamper Protection.
- Only restore or exclude files you trust (such as security testing tools, Sysinternals/NirSoft utilities, or false positives).

## License

MIT License — see [LICENSE](LICENSE).
