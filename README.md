# Defender Quarantine Manager

A fast, lightweight native Windows WPF desktop utility for managing **Windows Defender** quarantined items and exclusion paths in bulk.

Built around official Microsoft Defender interfaces (`MpCmdRun.exe` and `Get-MpPreference` / `Add-MpPreference` / `Remove-MpPreference`) with a dark UI, instant live filtering/sorting, and built-in **English / Turkish** language switching.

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

### Bilingual UI (EN / TR)
- Automatically detects the Windows UI language on first launch (English for international systems, Turkish for Turkish Windows).
- Includes an instant **EN ↔ TR** switcher in the top header bar (preference saved to `%APPDATA%\DefenderQuarantineManager\settings.json`).

## Installation & Download

Download the latest release from [GitHub Releases](https://github.com/cdprf/defender-quarantine-manager/releases):

- **Recommended — Windows Installer (`DefenderQuarantineManager-Setup-v1.0.0.exe`)**:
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
