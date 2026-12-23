using System.Diagnostics;
using System.Text;

namespace DefenderQuarantineManager;

public static class StartupService
{
    private const string TaskName = "DefenderQuarantineManager-AutoStart";

    private static async Task<(int ExitCode, string Output)> RunPowerShellAsync(string script, CancellationToken ct = default)
    {
        var utf8Header = "[Console]::OutputEncoding = [System.Text.Encoding]::UTF8; $OutputEncoding = [System.Text.Encoding]::UTF8; ";
        var bytes = Encoding.Unicode.GetBytes(utf8Header + script);
        var encoded = Convert.ToBase64String(bytes);

        var psi = new ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand {encoded}",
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

    public static async Task<bool> IsAutoStartEnabledAsync(CancellationToken ct = default)
    {
        var ps = $"$t = Get-ScheduledTask -TaskName '{TaskName}' -ErrorAction SilentlyContinue; if ($t -and $t.State -ne 'Disabled') {{ Write-Output 'ENABLED' }} else {{ Write-Output 'DISABLED' }}";
        var (_, output) = await RunPowerShellAsync(ps, ct);
        return output.Contains("ENABLED", StringComparison.OrdinalIgnoreCase);
    }

    public static async Task<OperationResult> SetAutoStartAsync(bool enable, CancellationToken ct = default)
    {
        if (!enable)
        {
            var psOff = $"if (Get-ScheduledTask -TaskName '{TaskName}' -ErrorAction SilentlyContinue) {{ Unregister-ScheduledTask -TaskName '{TaskName}' -Confirm:$false -ErrorAction Stop }}";
            var (code, output) = await RunPowerShellAsync(psOff, ct);
            return new OperationResult
            {
                Success = code == 0,
                Message = code == 0 ? Loc.T("LogAutoStartDisabled") : Loc.F("LogAutoStartFailed", output),
                RawOutput = output
            };
        }

        var exePath = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(exePath))
        {
            return new OperationResult { Success = false, Message = Loc.F("LogAutoStartFailed", "Executable path not found") };
        }

        var safeExe = exePath.Replace("'", "''");
        var safeDir = (System.IO.Path.GetDirectoryName(exePath) ?? "").Replace("'", "''");
        var safeUser = $"{Environment.UserDomainName}\\{Environment.UserName}".Replace("'", "''");

        var psOn = $@"
$action = New-ScheduledTaskAction -Execute '{safeExe}' -Argument '--minimized' -WorkingDirectory '{safeDir}'
$trigger = New-ScheduledTaskTrigger -AtLogOn -User '{safeUser}'
$principal = New-ScheduledTaskPrincipal -UserId '{safeUser}' -LogonType Interactive -RunLevel Highest
$settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit (New-TimeSpan -Seconds 0) -MultipleInstances IgnoreNew
Register-ScheduledTask -TaskName '{TaskName}' -Description 'Auto-start Defender Quarantine Manager minimized to system tray' -Action $action -Trigger $trigger -Principal $principal -Settings $settings -Force -ErrorAction Stop | Out-Null
";
        var (exitCode, outText) = await RunPowerShellAsync(psOn, ct);
        return new OperationResult
        {
            Success = exitCode == 0,
            Message = exitCode == 0 ? Loc.T("LogAutoStartEnabled") : Loc.F("LogAutoStartFailed", outText),
            RawOutput = outText
        };
    }
}
