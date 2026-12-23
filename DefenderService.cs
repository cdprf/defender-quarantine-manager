using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;

namespace DefenderQuarantineManager;

public class DefenderService
{
    public string MpCmdRunPath { get; }

    public DefenderService()
    {
        MpCmdRunPath = ResolveMpCmdRunPath();
    }

    public static bool IsAdministrator()
    {
        using var id = WindowsIdentity.GetCurrent();
        var principal = new WindowsPrincipal(id);
        return principal.IsInRole(WindowsBuiltInRole.Administrator);
    }

    private static string ResolveMpCmdRunPath()
    {
        try
        {
            var platformRoot = @"C:\ProgramData\Microsoft\Windows Defender\Platform";
            if (Directory.Exists(platformRoot))
            {
                var latest = Directory.GetDirectories(platformRoot)
                    .Select(d => Path.Combine(d, "MpCmdRun.exe"))
                    .Where(File.Exists)
                    .OrderByDescending(File.GetLastWriteTimeUtc)
                    .FirstOrDefault();
                if (!string.IsNullOrEmpty(latest))
                    return latest;
            }
        }
        catch { }

        return @"C:\Program Files\Windows Defender\MpCmdRun.exe";
    }

    private static async Task<(int ExitCode, string Output)> RunProcessAsync(string fileName, string arguments, CancellationToken ct = default)
    {
        var psi = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        using var proc = new Process { StartInfo = psi };
        var sb = new StringBuilder();
        proc.OutputDataReceived += (_, e) => { if (e.Data != null) sb.AppendLine(e.Data); };
        proc.ErrorDataReceived += (_, e) => { if (e.Data != null) sb.AppendLine(e.Data); };

        proc.Start();
        proc.BeginOutputReadLine();
        proc.BeginErrorReadLine();

        await proc.WaitForExitAsync(ct);
        return (proc.ExitCode, sb.ToString().Trim());
    }

    private static Task<(int ExitCode, string Output)> RunPowerShellAsync(string script, CancellationToken ct = default)
    {
        var utf8Header = "[Console]::OutputEncoding = [System.Text.Encoding]::UTF8; $OutputEncoding = [System.Text.Encoding]::UTF8; ";
        var bytes = Encoding.Unicode.GetBytes(utf8Header + script);
        var encoded = Convert.ToBase64String(bytes);
        return RunProcessAsync("powershell.exe", $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand {encoded}", ct);
    }

    private static string EscapePsSingleQuote(string value) => value.Replace("'", "''");

    public async Task<List<QuarantineItem>> ListQuarantinedItemsAsync(CancellationToken ct = default)
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"mpcmd_list_{Guid.NewGuid():N}.txt");
        try
        {
            var (_, output) = await RunProcessAsync(MpCmdRunPath, $"-Restore -ListAll -Output \"{tempFile}\"", ct);
            string content = File.Exists(tempFile)
                ? await File.ReadAllTextAsync(tempFile, Encoding.UTF8, ct)
                : output;

            return ParseQuarantineList(content);
        }
        finally
        {
            try { if (File.Exists(tempFile)) File.Delete(tempFile); } catch { }
        }
    }

    private static List<QuarantineItem> ParseQuarantineList(string content)
    {
        var items = new List<QuarantineItem>();
        if (string.IsNullOrWhiteSpace(content))
            return items;

        string currentThreat = string.Empty;
        var itemRegex = new Regex(
            @"^\s*(?<type>[A-Za-z0-9_]+):(?<path>.+?)\s+quarantined at\s+(?<date>.+?)\s*\(UTC\)\s*$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        foreach (var rawLine in content.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None))
        {
            var line = rawLine.Trim();
            if (string.IsNullOrEmpty(line))
                continue;

            if (line.StartsWith("ThreatName", StringComparison.OrdinalIgnoreCase))
            {
                var eqIdx = line.IndexOf('=');
                if (eqIdx >= 0)
                    currentThreat = line[(eqIdx + 1)..].Trim();
                continue;
            }

            var m = itemRegex.Match(rawLine);
            if (m.Success)
            {
                var rawPath = m.Groups["path"].Value.Trim();
                if (rawPath.StartsWith(@"\\?\")) rawPath = rawPath[4..];
                if (rawPath.StartsWith("_") && rawPath.Length > 2 && rawPath[2] == ':') rawPath = rawPath[1..];

                var rawDate = m.Groups["date"].Value.Trim();
                DateTime? localTime = ParseUtcTimestamp(rawDate);

                items.Add(new QuarantineItem
                {
                    ThreatName = currentThreat,
                    ResourceType = m.Groups["type"].Value.Trim().ToLowerInvariant(),
                    FullPath = rawPath,
                    QuarantinedAtRaw = rawDate,
                    QuarantinedAtLocal = localTime
                });
            }
        }

        return items;
    }

    private static DateTime? ParseUtcTimestamp(string raw)
    {
        string[] formats =
        {
            "dd.MM.yyyy HH:mm:ss",
            "d.M.yyyy HH:mm:ss",
            "M/d/yyyy h:mm:ss tt",
            "MM/dd/yyyy HH:mm:ss",
            "yyyy-MM-dd HH:mm:ss",
            "dd/MM/yyyy HH:mm:ss"
        };

        if (DateTime.TryParseExact(raw, formats, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var dt))
            return dt.ToLocalTime();

        if (DateTime.TryParse(raw, CultureInfo.CurrentCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out dt))
            return dt.ToLocalTime();

        return null;
    }

    public async Task<List<string>> GetExclusionPathsAsync(CancellationToken ct = default)
    {
        const string ps = "$p = (Get-MpPreference).ExclusionPath; if ($p) { $p | Sort-Object -Unique | ForEach-Object { Write-Output $_ } }";
        var (_, output) = await RunPowerShellAsync(ps, ct);
        if (string.IsNullOrWhiteSpace(output))
            return new List<string>();

        return output.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim())
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static bool IsPathCoveredByExclusions(string filePath, IEnumerable<string> exclusions)
    {
        if (string.IsNullOrWhiteSpace(filePath)) return false;
        var normFile = filePath.TrimEnd('\\');

        foreach (var ex in exclusions)
        {
            if (string.IsNullOrWhiteSpace(ex)) continue;
            var normEx = ex.TrimEnd('\\');
            if (normFile.Equals(normEx, StringComparison.OrdinalIgnoreCase))
                return true;
            if (normFile.StartsWith(normEx + "\\", StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    public async Task<OperationResult> AddExclusionPathsAsync(IEnumerable<string> paths, CancellationToken ct = default)
    {
        var list = paths.Where(p => !string.IsNullOrWhiteSpace(p))
            .Select(p => p.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (list.Count == 0)
            return new OperationResult { Success = true, Message = Loc.T("SvcNoPathsToAdd") };

        var arrayLiteral = string.Join(", ", list.Select(p => $"'{EscapePsSingleQuote(p)}'"));
        var ps = $"Add-MpPreference -ExclusionPath @({arrayLiteral}) -ErrorAction Stop";
        var (code, output) = await RunPowerShellAsync(ps, ct);

        return new OperationResult
        {
            Success = code == 0,
            Message = code == 0 ? Loc.F("SvcExclAdded", list.Count) : Loc.F("SvcExclAddFail", code),
            RawOutput = output
        };
    }

    public async Task<OperationResult> RemoveExclusionPathsAsync(IEnumerable<string> paths, CancellationToken ct = default)
    {
        var list = paths.Where(p => !string.IsNullOrWhiteSpace(p))
            .Select(p => p.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (list.Count == 0)
            return new OperationResult { Success = true, Message = Loc.T("SvcNoPathsToRemove") };

        var arrayLiteral = string.Join(", ", list.Select(p => $"'{EscapePsSingleQuote(p)}'"));
        var ps = $"Remove-MpPreference -ExclusionPath @({arrayLiteral}) -ErrorAction Stop";
        var (code, output) = await RunPowerShellAsync(ps, ct);

        return new OperationResult
        {
            Success = code == 0,
            Message = code == 0 ? Loc.F("SvcExclRemoved", list.Count) : Loc.F("SvcExclRemoveFail", code),
            RawOutput = output
        };
    }

    public async Task<OperationResult> RestoreItemToOriginalAsync(QuarantineItem item, CancellationToken ct = default)
    {
        var dir = item.DirectoryPath;
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            try { Directory.CreateDirectory(dir); } catch { }
        }

        var (code, output) = await RunProcessAsync(MpCmdRunPath, $"-Restore -FilePath \"{item.FullPath}\"", ct);
        bool ok = code == 0 && !output.Contains("failed", StringComparison.OrdinalIgnoreCase);
        return new OperationResult
        {
            Success = ok,
            Message = ok ? Loc.F("SvcRestored", item.FullPath) : Loc.F("SvcRestoreFail", item.FileName, FirstLine(output)),
            RawOutput = output
        };
    }

    /// <summary>
    /// Extracts a quarantined item into a staging folder without removing it from quarantine.
    /// </summary>
    public async Task<OperationResult> ExtractQuarantinedToStagingAsync(QuarantineItem item, string stagingDir, CancellationToken ct = default)
    {
        Directory.CreateDirectory(stagingDir);
        var (code, output) = await RunProcessAsync(
            MpCmdRunPath,
            $"-Restore -FilePath \"{item.FullPath}\" -Path \"{stagingDir}\"",
            ct);

        bool ok = code == 0 && Directory.GetFiles(stagingDir, "*", SearchOption.AllDirectories).Length > 0;
        return new OperationResult
        {
            Success = ok,
            Message = ok ? "OK" : FirstLine(output),
            RawOutput = output
        };
    }

    public async Task<OperationResult> RestoreAndMoveItemAsync(
        QuarantineItem item,
        string destinationFolder,
        bool removeFromQuarantine,
        CancellationToken ct = default)
    {
        Directory.CreateDirectory(destinationFolder);
        var stagingDir = Path.Combine(destinationFolder, $".dqm_stage_{Guid.NewGuid():N}");
        Directory.CreateDirectory(stagingDir);

        try
        {
            var (code, output) = await RunProcessAsync(
                MpCmdRunPath,
                $"-Restore -FilePath \"{item.FullPath}\" -Path \"{stagingDir}\"",
                ct);

            var extractedFiles = Directory.GetFiles(stagingDir, "*", SearchOption.AllDirectories);
            if (code != 0 || extractedFiles.Length == 0)
            {
                return new OperationResult
                {
                    Success = false,
                    Message = Loc.F("SvcMoveExtractFail", item.FileName, FirstLine(output)),
                    RawOutput = output
                };
            }

            var movedPaths = new List<string>();
            foreach (var src in extractedFiles)
            {
                var targetName = Path.GetFileName(src);
                var destPath = GetUniqueFilePath(destinationFolder, targetName);
                File.Move(src, destPath);
                movedPaths.Add(destPath);
            }

            string extraNote = "";
            if (removeFromQuarantine)
            {
                var purge = await PurgeFromQuarantineWithoutKeepingFileAsync(item, ct);
                extraNote = purge.Success ? Loc.T("SvcPurgedNote") : Loc.F("SvcPurgeFailNote", purge.Message);
            }

            return new OperationResult
            {
                Success = true,
                Message = Loc.F("SvcMoved", string.Join(", ", movedPaths), extraNote),
                RawOutput = output
            };
        }
        finally
        {
            try { if (Directory.Exists(stagingDir)) Directory.Delete(stagingDir, true); } catch { }
        }
    }

    public async Task<OperationResult> DeleteQuarantinedItemAsync(QuarantineItem item, bool deleteExistingDiskFile, CancellationToken ct = default)
    {
        bool existedBefore = File.Exists(item.FullPath);
        if (existedBefore && !deleteExistingDiskFile)
        {
            return new OperationResult
            {
                Success = false,
                Message = Loc.F("SvcSkipDiskExists", item.FullPath)
            };
        }

        if (existedBefore)
        {
            try { File.Delete(item.FullPath); }
            catch (Exception ex)
            {
                return new OperationResult
                {
                    Success = false,
                    Message = Loc.F("SvcDiskDeleteFail", item.FileName, ex.Message)
                };
            }
        }

        return await PurgeFromQuarantineWithoutKeepingFileAsync(item, ct);
    }

    private async Task<OperationResult> PurgeFromQuarantineWithoutKeepingFileAsync(QuarantineItem item, CancellationToken ct)
    {
        if (File.Exists(item.FullPath))
        {
            return new OperationResult
            {
                Success = false,
                Message = Loc.T("SvcNoOverwrite")
            };
        }

        bool createdTempDir = false;
        var parentDir = item.DirectoryPath;
        var addedTempExclusion = false;

        try
        {
            if (!string.IsNullOrEmpty(parentDir) && !Directory.Exists(parentDir))
            {
                Directory.CreateDirectory(parentDir);
                createdTempDir = true;
            }

            var currentExclusions = await GetExclusionPathsAsync(ct);
            if (!IsPathCoveredByExclusions(item.FullPath, currentExclusions))
            {
                var exRes = await AddExclusionPathsAsync(new[] { item.FullPath }, ct);
                addedTempExclusion = exRes.Success;
            }

            var (code, output) = await RunProcessAsync(MpCmdRunPath, $"-Restore -FilePath \"{item.FullPath}\"", ct);
            if (File.Exists(item.FullPath))
            {
                File.SetAttributes(item.FullPath, FileAttributes.Normal);
                File.Delete(item.FullPath);
            }

            bool ok = code == 0 && !File.Exists(item.FullPath);
            return new OperationResult
            {
                Success = ok,
                Message = ok ? Loc.F("SvcDeleted", item.FileName) : Loc.F("SvcDeleteFail", item.FileName, FirstLine(output)),
                RawOutput = output
            };
        }
        catch (Exception ex)
        {
            return new OperationResult
            {
                Success = false,
                Message = Loc.F("SvcDeleteEx", item.FileName, ex.Message)
            };
        }
        finally
        {
            if (addedTempExclusion)
            {
                try { await RemoveExclusionPathsAsync(new[] { item.FullPath }, ct); } catch { }
            }
            if (createdTempDir && !string.IsNullOrEmpty(parentDir))
            {
                try
                {
                    if (Directory.Exists(parentDir) && !Directory.EnumerateFileSystemEntries(parentDir).Any())
                        Directory.Delete(parentDir);
                }
                catch { }
            }
        }
    }

    private static string GetUniqueFilePath(string folder, string fileName)
    {
        var candidate = Path.Combine(folder, fileName);
        if (!File.Exists(candidate))
            return candidate;

        var name = Path.GetFileNameWithoutExtension(fileName);
        var ext = Path.GetExtension(fileName);
        int i = 2;
        while (true)
        {
            candidate = Path.Combine(folder, $"{name} ({i}){ext}");
            if (!File.Exists(candidate))
                return candidate;
            i++;
        }
    }

    private static string FirstLine(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return Loc.T("SvcNoOutput");
        var line = text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        return line ?? text;
    }

    public async Task<DefenderProtectionStatus> GetProtectionStatusAsync(CancellationToken ct = default)
    {
        const string ps = "$s = Get-MpComputerStatus -ErrorAction SilentlyContinue; if ($s) { Write-Output ('RTP=' + $s.RealTimeProtectionEnabled); Write-Output ('TP=' + $s.IsTamperProtected) }";
        var (_, output) = await RunPowerShellAsync(ps, ct);
        var status = new DefenderProtectionStatus();
        if (string.IsNullOrWhiteSpace(output))
            return status;

        foreach (var line in output.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries))
        {
            var t = line.Trim();
            if (t.StartsWith("RTP=", StringComparison.OrdinalIgnoreCase) &&
                bool.TryParse(t[4..].Trim(), out var rtp))
                status.RealTimeProtectionEnabled = rtp;
            else if (t.StartsWith("TP=", StringComparison.OrdinalIgnoreCase) &&
                bool.TryParse(t[3..].Trim(), out var tp))
                status.IsTamperProtected = tp;
        }
        return status;
    }

    public async Task<OperationResult> SetRealtimeProtectionAsync(bool enable, CancellationToken ct = default)
    {
        // Uses only Microsoft's official Defender cmdlet; respects Windows Tamper Protection.
        string disableVal = enable ? "$false" : "$true";
        var ps = $"Set-MpPreference -DisableRealtimeMonitoring {disableVal} -ErrorAction Stop";
        var (code, output) = await RunPowerShellAsync(ps, ct);

        if (code != 0)
        {
            return new OperationResult
            {
                Success = false,
                Message = Loc.F("SvcRtpSetFail", code) + (string.IsNullOrWhiteSpace(output) ? "" : $" {FirstLine(output)}"),
                RawOutput = output
            };
        }

        // Verify actual state (Tamper Protection can silently reject Set-MpPreference with exit code 0)
        await Task.Delay(350, ct);
        var status = await GetProtectionStatusAsync(ct);

        if (!enable && status.RealTimeProtectionEnabled == true)
        {
            return new OperationResult
            {
                Success = false,
                Message = Loc.T("SvcRtpStillActive"),
                RawOutput = output
            };
        }

        return new OperationResult
        {
            Success = true,
            Message = enable ? Loc.T("LogRtpResumed") : "OK",
            RawOutput = output
        };
    }

    public static void OpenWindowsSecurityThreatSettings()
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = "windowsdefender://threatsettings",
            UseShellExecute = true
        });
    }
}
