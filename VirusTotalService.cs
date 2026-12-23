using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;

namespace DefenderQuarantineManager;

public class VirusTotalResult
{
    public bool Success { get; set; }
    public string Sha256 { get; set; } = string.Empty;
    public string ReportUrl => string.IsNullOrEmpty(Sha256) ? "" : $"https://www.virustotal.com/gui/file/{Sha256}";
    public string Summary { get; set; } = string.Empty;
    public bool Uploaded { get; set; }
    public int MaliciousCount { get; set; } = -1;
    public int TotalEngines { get; set; }
    public string BadgeText { get; set; } = "—";
}

public class VirusTotalService
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(3) };
    private const long StandardUploadLimitBytes = 32L * 1024 * 1024; // 32 MB

    private readonly DefenderService _defender;

    public VirusTotalService(DefenderService defender)
    {
        _defender = defender;
    }

    public async Task<VirusTotalResult> CheckOrUploadQuarantinedItemAsync(
        QuarantineItem item,
        string? apiKey,
        bool uploadIfUnknown,
        bool openBrowser,
        CancellationToken ct = default)
    {
        var stagingDir = Path.Combine(Path.GetTempPath(), $"dqm_vt_{Guid.NewGuid():N}");
        Directory.CreateDirectory(stagingDir);
        bool addedTempExclusion = false;

        try
        {
            // Temporarily exclude staging dir so Defender doesn't re-quarantine during hashing/uploading
            var exRes = await _defender.AddExclusionPathsAsync(new[] { stagingDir }, ct);
            addedTempExclusion = exRes.Success;

            var extractRes = await _defender.ExtractQuarantinedToStagingAsync(item, stagingDir, ct);
            var files = Directory.GetFiles(stagingDir, "*", SearchOption.AllDirectories);
            if (!extractRes.Success || files.Length == 0)
            {
                return new VirusTotalResult
                {
                    Success = false,
                    Summary = Loc.F("VtExtractFail", item.FileName, extractRes.Message)
                };
            }

            var targetFile = files[0];
            var sha256 = await ComputeSha256Async(targetFile, ct);
            var result = new VirusTotalResult { Success = true, Sha256 = sha256 };

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                result.BadgeText = sha256[..8];
                result.Summary = Loc.F("VtHashOnlyResult", item.FileName, sha256);
                if (openBrowser)
                    OpenUrl(result.ReportUrl);
                return result;
            }

            // Query VirusTotal API v3 by SHA-256 first
            var lookup = await LookupByHashAsync(sha256, apiKey.Trim(), ct);
            if (lookup.Found)
            {
                result.MaliciousCount = lookup.Malicious + lookup.Suspicious;
                result.TotalEngines = lookup.Total;
                result.BadgeText = $"{result.MaliciousCount}/{lookup.Total}";
                result.Summary = Loc.F("VtLookupFound", item.FileName, lookup.Malicious, lookup.Suspicious, lookup.Total, sha256[..12]);
                if (openBrowser)
                    OpenUrl(result.ReportUrl);
                return result;
            }

            if (lookup.Error != null)
            {
                result.Success = false;
                result.Summary = Loc.F("VtApiError", item.FileName, lookup.Error);
                return result;
            }

            // File not known on VirusTotal yet
            if (!uploadIfUnknown)
            {
                result.Summary = Loc.F("VtNotFoundNoUpload", item.FileName, sha256[..12]);
                if (openBrowser)
                    OpenUrl(result.ReportUrl);
                return result;
            }

            // Upload file to VirusTotal API v3
            var upload = await UploadFileAsync(targetFile, item.FileName, apiKey.Trim(), ct);
            if (!upload.Success)
            {
                result.Success = false;
                result.Summary = Loc.F("VtUploadFail", item.FileName, upload.Error ?? "Unknown error");
                return result;
            }

            result.Uploaded = true;
            result.BadgeText = "Uploaded";
            result.Summary = Loc.F("VtUploadedOk", item.FileName, sha256[..12]);
            if (openBrowser)
                OpenUrl(result.ReportUrl);
            return result;
        }
        catch (Exception ex)
        {
            return new VirusTotalResult
            {
                Success = false,
                Summary = Loc.F("VtApiError", item.FileName, ex.Message)
            };
        }
        finally
        {
            try
            {
                if (Directory.Exists(stagingDir))
                {
                    foreach (var f in Directory.GetFiles(stagingDir, "*", SearchOption.AllDirectories))
                    {
                        try { File.SetAttributes(f, FileAttributes.Normal); } catch { }
                    }
                    Directory.Delete(stagingDir, true);
                }
            }
            catch { }

            if (addedTempExclusion)
            {
                try { await _defender.RemoveExclusionPathsAsync(new[] { stagingDir }, CancellationToken.None); } catch { }
            }
        }
    }

    private static async Task<string> ComputeSha256Async(string filePath, CancellationToken ct)
    {
        await using var stream = File.OpenRead(filePath);
        using var sha = SHA256.Create();
        var hash = await sha.ComputeHashAsync(stream, ct);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static async Task<(bool Found, int Malicious, int Suspicious, int Total, string? Error)> LookupByHashAsync(
        string sha256, string apiKey, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, $"https://www.virustotal.com/api/v3/files/{sha256}");
        req.Headers.Add("x-apikey", apiKey);

        using var resp = await Http.SendAsync(req, ct);
        if (resp.StatusCode == HttpStatusCode.NotFound)
            return (false, 0, 0, 0, null);

        var body = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode)
            return (false, 0, 0, 0, $"HTTP {(int)resp.StatusCode} ({resp.ReasonPhrase})");

        using var doc = JsonDocument.Parse(body);
        if (doc.RootElement.TryGetProperty("data", out var data) &&
            data.TryGetProperty("attributes", out var attrs) &&
            attrs.TryGetProperty("last_analysis_stats", out var stats))
        {
            int mal = stats.TryGetProperty("malicious", out var p1) ? p1.GetInt32() : 0;
            int susp = stats.TryGetProperty("suspicious", out var p2) ? p2.GetInt32() : 0;
            int harmless = stats.TryGetProperty("harmless", out var p3) ? p3.GetInt32() : 0;
            int undet = stats.TryGetProperty("undetected", out var p4) ? p4.GetInt32() : 0;
            return (true, mal, susp, mal + susp + harmless + undet, null);
        }

        return (true, 0, 0, 0, null);
    }

    private static async Task<(bool Success, string? Error)> UploadFileAsync(
        string filePath, string uploadFileName, string apiKey, CancellationToken ct)
    {
        string uploadUrl = "https://www.virustotal.com/api/v3/files";
        var fileInfo = new FileInfo(filePath);

        if (fileInfo.Length > StandardUploadLimitBytes)
        {
            using var urlReq = new HttpRequestMessage(HttpMethod.Get, "https://www.virustotal.com/api/v3/files/upload_url");
            urlReq.Headers.Add("x-apikey", apiKey);
            using var urlResp = await Http.SendAsync(urlReq, ct);
            if (!urlResp.IsSuccessStatusCode)
                return (false, $"upload_url HTTP {(int)urlResp.StatusCode}");

            var urlJson = await urlResp.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(urlJson);
            if (doc.RootElement.TryGetProperty("data", out var dataProp) && dataProp.ValueKind == JsonValueKind.String)
                uploadUrl = dataProp.GetString() ?? uploadUrl;
        }

        using var form = new MultipartFormDataContent();
        await using var fs = File.OpenRead(filePath);
        using var streamContent = new StreamContent(fs);
        streamContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(streamContent, "file", uploadFileName);

        using var req = new HttpRequestMessage(HttpMethod.Post, uploadUrl) { Content = form };
        req.Headers.Add("x-apikey", apiKey);

        using var resp = await Http.SendAsync(req, ct);
        if (!resp.IsSuccessStatusCode)
        {
            var errBody = await resp.Content.ReadAsStringAsync(ct);
            return (false, $"HTTP {(int)resp.StatusCode} {errBody}");
        }

        return (true, null);
    }

    public static void OpenUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) return;
        Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
    }
}
