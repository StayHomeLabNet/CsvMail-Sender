using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CsvMailSender.Utils;

namespace CsvMailSender.Services;

public sealed class AppUpdateService
{
    public const string GitHubReleasesPageUrl = "https://github.com/StayHomeLabNet/CsvMail-Sender/releases";
    private const string GitHubReleasesListApi = "https://api.github.com/repos/StayHomeLabNet/CsvMail-Sender/releases?per_page=30";
    private const string GitHubLatestReleaseApi = "https://api.github.com/repos/StayHomeLabNet/CsvMail-Sender/releases/latest";
    private const string AllowedGitHubRepoPrefix = "/stayhomelabnet/csvmail-sender/";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly HashSet<string> AllowedCdnHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "objects.githubusercontent.com",
        "release-assets.githubusercontent.com",
        "github-releases.githubusercontent.com"
    };

    private readonly string _updatesDirectory;
    private readonly Func<HttpMessageHandler> _handlerFactory;
    private string? _lastEtag;
    private AppUpdateInfo? _cachedInfo;

    public AppUpdateService()
        : this(AppPaths.UpdatesDirectory, () => new HttpClientHandler { AllowAutoRedirect = false })
    {
    }

    internal AppUpdateService(string updatesDirectory, Func<HttpMessageHandler> handlerFactory)
    {
        _updatesDirectory = updatesDirectory;
        _handlerFactory = handlerFactory;
    }

    public string UpdatesDirectory => _updatesDirectory;

    public string? PendingUpdateOnExitPath { get; private set; }

    public static string GetCurrentVersion()
    {
        var informational = Assembly
            .GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(informational))
        {
            return NormalizeVersion(informational);
        }

        var assemblyVersion = Assembly.GetExecutingAssembly().GetName().Version;
        return assemblyVersion is null
            ? "1.0.0"
            : $"{assemblyVersion.Major}.{assemblyVersion.Minor}.{assemblyVersion.Build}";
    }

    public static string NormalizeVersion(string? raw)
    {
        return (raw ?? string.Empty).Trim().TrimStart('v', 'V');
    }

    public static bool TryParseSemVer(string? raw, out (int Major, int Minor, int Patch) version)
    {
        version = default;
        var normalized = NormalizeVersion(raw);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return false;
        }

        var core = normalized.Split(['-', '+'], 2)[0];
        var parts = core.Split('.');
        if (parts.Length == 0 || !int.TryParse(parts[0], out var major) || major < 0)
        {
            return false;
        }

        var minor = 0;
        if (parts.Length >= 2 && (!int.TryParse(parts[1], out minor) || minor < 0))
        {
            return false;
        }

        var patch = 0;
        if (parts.Length >= 3 && (!int.TryParse(parts[2], out patch) || patch < 0))
        {
            return false;
        }

        version = (major, minor, patch);
        return true;
    }

    public static bool IsNewerVersion(string? current, string? latest)
    {
        if (!TryParseSemVer(current, out var cur) || !TryParseSemVer(latest, out var lat))
        {
            return false;
        }

        return lat.CompareTo(cur) > 0;
    }

    public static bool IsVersionSkipped(string? latestVersion, string? skippedVersion)
    {
        var lat = NormalizeVersion(latestVersion);
        var skip = NormalizeVersion(skippedVersion);
        return !string.IsNullOrEmpty(lat) &&
               !string.IsNullOrEmpty(skip) &&
               string.Equals(lat, skip, StringComparison.OrdinalIgnoreCase);
    }

    public static bool ShouldTriggerPeriodicCheck(
        bool checkUpdatesOnStartup,
        int intervalHours,
        long lastCheckedUtcMs,
        long nowUtcMs)
    {
        if (!checkUpdatesOnStartup || intervalHours <= 0)
        {
            return false;
        }

        var clampedHours = Math.Clamp(intervalHours, 1, 168);
        var intervalMs = (long)clampedHours * 60 * 60 * 1000;
        return lastCheckedUtcMs <= 0 || nowUtcMs - lastCheckedUtcMs >= intervalMs;
    }

    public static string? NormalizeSha256Hex(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        var trimmed = raw.Trim();
        if (trimmed.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
        {
            trimmed = trimmed[7..].Trim();
        }

        if (trimmed.Length != 64 || !trimmed.All(Uri.IsHexDigit))
        {
            return null;
        }

        return trimmed.ToLowerInvariant();
    }

    public static bool IsAllowedDownloadUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) ||
            !Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps)
        {
            return false;
        }

        if (string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase))
        {
            return uri.AbsolutePath.StartsWith(AllowedGitHubRepoPrefix, StringComparison.OrdinalIgnoreCase);
        }

        return AllowedCdnHosts.Contains(uri.Host);
    }

    public static string SanitizeDownloadFileName(string? raw)
    {
        var input = (raw ?? string.Empty).Trim();
        var slashIndex = input.LastIndexOf('/');
        if (slashIndex >= 0 && slashIndex < input.Length - 1)
        {
            input = input[(slashIndex + 1)..];
        }

        var queryIndex = input.IndexOf('?');
        if (queryIndex >= 0)
        {
            input = input[..queryIndex];
        }

        var sb = new StringBuilder(input.Length);
        foreach (var ch in input)
        {
            if (char.IsAsciiLetterOrDigit(ch) || ch is '.' or '-' or '_')
            {
                sb.Append(ch);
            }
            else
            {
                sb.Append('_');
            }
        }

        var cleaned = sb.ToString().Trim('.');
        return string.IsNullOrWhiteSpace(cleaned) ? "CsvMailSender-Update.exe" : cleaned;
    }

    public static AppUpdateAsset? SelectPlatformAsset(IReadOnlyList<AppUpdateAsset> assets, Architecture architecture)
    {
        var exeAssets = assets
            .Where(asset => asset.Name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (exeAssets.Count == 0)
        {
            return null;
        }

        if (architecture == Architecture.Arm64)
        {
            return exeAssets.FirstOrDefault(asset => asset.Name.Contains("arm64", StringComparison.OrdinalIgnoreCase))
                ?? exeAssets[0];
        }

        return exeAssets.FirstOrDefault(asset => !asset.Name.Contains("arm64", StringComparison.OrdinalIgnoreCase))
            ?? exeAssets[0];
    }

    public async Task<AppUpdateInfo> CheckForUpdatesAsync(CancellationToken cancellationToken = default)
    {
        var currentVersion = GetCurrentVersion();
        using var client = CreateApiHttpClient(currentVersion);

        using var request = new HttpRequestMessage(HttpMethod.Get, GitHubReleasesListApi);
        if (!string.IsNullOrWhiteSpace(_lastEtag))
        {
            request.Headers.IfNoneMatch.TryParseAdd(_lastEtag);
        }

        using var response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.NotModified && _cachedInfo is not null)
        {
            var cached = _cachedInfo with
            {
                CurrentVersion = currentVersion,
                HasUpdate = IsNewerVersion(currentVersion, _cachedInfo.LatestVersion),
                CheckedAtUtc = DateTimeOffset.UtcNow,
                NotModified = true
            };
            _cachedInfo = cached;
            return cached;
        }

        if (!response.IsSuccessStatusCode)
        {
            using var fallbackResponse = await client.GetAsync(GitHubLatestReleaseApi, cancellationToken).ConfigureAwait(false);
            if (!fallbackResponse.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"GitHub API returned status {(int)response.StatusCode} ({response.ReasonPhrase}).");
            }

            return await ParseAndCacheResponseAsync(fallbackResponse, currentVersion, cancellationToken).ConfigureAwait(false);
        }

        return await ParseAndCacheResponseAsync(response, currentVersion, cancellationToken).ConfigureAwait(false);
    }

    public async Task<AppUpdateDownloadResult> DownloadUpdateAsync(
        AppUpdateAsset asset,
        IProgress<AppUpdateProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (!IsAllowedDownloadUrl(asset.DownloadUrl))
        {
            throw new InvalidOperationException("Download blocked: URL must belong to official CsvMail Sender GitHub Releases.");
        }

        Directory.CreateDirectory(_updatesDirectory);
        var fileName = SanitizeDownloadFileName(string.IsNullOrWhiteSpace(asset.Name) ? asset.DownloadUrl : asset.Name);
        if (!fileName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Update blocked: unsupported installer file type ({fileName}).");
        }

        var destPath = Path.GetFullPath(Path.Combine(_updatesDirectory, fileName));
        var partPath = Path.GetFullPath(Path.Combine(_updatesDirectory, $"{fileName}.part"));
        EnsureWithinDirectory(destPath, _updatesDirectory);
        EnsureWithinDirectory(partPath, _updatesDirectory);

        var expectedSha256 = NormalizeSha256Hex(asset.Digest);
        var currentVersion = GetCurrentVersion();

        progress?.Report(new AppUpdateProgress("downloading", 0, asset.Size > 0 ? asset.Size : null, 0, $"Downloading {fileName}..."));

        using var client = CreateDownloadHttpClient(currentVersion);
        using var response = await SendWithValidatedRedirectsAsync(client, asset.DownloadUrl, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Download failed with HTTP {(int)response.StatusCode} ({response.ReasonPhrase}).");
        }

        var totalBytes = response.Content.Headers.ContentLength ?? (asset.Size > 0 ? asset.Size : null);
        long downloadedBytes = 0;

        try
        {
            using var hasher = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            await using (var remoteStream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false))
            await using (var fileStream = new FileStream(partPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
            {
                var buffer = new byte[81920];
                var lastReportTick = Environment.TickCount64;
                int bytesRead;
                while ((bytesRead = await remoteStream.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
                {
                    await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken).ConfigureAwait(false);
                    hasher.AppendData(buffer, 0, bytesRead);
                    downloadedBytes += bytesRead;

                    var nowTick = Environment.TickCount64;
                    if (nowTick - lastReportTick >= 80)
                    {
                        var percent = totalBytes > 0
                            ? (int)Math.Clamp(downloadedBytes * 100 / totalBytes.Value, 0, 100)
                            : (int?)null;
                        progress?.Report(new AppUpdateProgress("downloading", downloadedBytes, totalBytes, percent, $"Downloading {fileName}..."));
                        lastReportTick = nowTick;
                    }
                }

                await fileStream.FlushAsync(cancellationToken).ConfigureAwait(false);
            }

            var actualSha256 = Convert.ToHexString(hasher.GetHashAndReset()).ToLowerInvariant();
            var verified = false;
            if (!string.IsNullOrEmpty(expectedSha256))
            {
                progress?.Report(new AppUpdateProgress("verifying", downloadedBytes, downloadedBytes, 100, "Verifying SHA-256 checksum..."));
                if (!string.Equals(actualSha256, expectedSha256, StringComparison.OrdinalIgnoreCase))
                {
                    TryDeleteFile(partPath);
                    throw new InvalidOperationException(
                        $"SHA-256 verification failed (expected {expectedSha256[..12]}, got {actualSha256[..12]}). Downloaded file was removed.");
                }

                verified = true;
            }

            if (File.Exists(destPath))
            {
                File.Delete(destPath);
            }

            File.Move(partPath, destPath);
            progress?.Report(new AppUpdateProgress("ready", downloadedBytes, downloadedBytes, 100, $"Downloaded {fileName}."));

            return new AppUpdateDownloadResult(destPath, fileName, downloadedBytes, actualSha256, verified);
        }
        catch
        {
            TryDeleteFile(partPath);
            throw;
        }
    }

    public string ValidateDownloadedUpdatePath(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new InvalidOperationException("Update file path is empty.");
        }

        var fullPath = Path.GetFullPath(filePath);
        EnsureWithinDirectory(fullPath, _updatesDirectory);
        if (!File.Exists(fullPath))
        {
            throw new InvalidOperationException($"Downloaded update file not found: {fullPath}");
        }

        if (!fullPath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Update blocked: only .exe files can be applied.");
        }

        return fullPath;
    }

    public void ScheduleApplyOnExit(string? filePath)
    {
        PendingUpdateOnExitPath = string.IsNullOrWhiteSpace(filePath)
            ? null
            : ValidateDownloadedUpdatePath(filePath);
    }

    public static bool CanSelfReplaceCurrentExecutable(out string currentExePath, out string reason)
    {
        currentExePath = Environment.ProcessPath ?? string.Empty;
        if (string.IsNullOrWhiteSpace(currentExePath) || !File.Exists(currentExePath))
        {
            reason = "Current executable path could not be resolved.";
            return false;
        }

        var fileName = Path.GetFileName(currentExePath);
        if (fileName.Equals("dotnet.exe", StringComparison.OrdinalIgnoreCase) ||
            fileName.Equals("testhost.exe", StringComparison.OrdinalIgnoreCase) ||
            !fileName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            reason = "In-place replacement is only available when running the packaged .exe binary.";
            return false;
        }

        var dir = Path.GetDirectoryName(currentExePath);
        if (string.IsNullOrWhiteSpace(dir))
        {
            reason = "Executable directory could not be resolved.";
            return false;
        }

        try
        {
            var probe = Path.Combine(dir, $".update-write-test-{Guid.NewGuid():N}.tmp");
            using (File.Create(probe))
            {
            }

            File.Delete(probe);
            reason = string.Empty;
            return true;
        }
        catch (Exception ex)
        {
            reason = $"Current executable folder is not writable: {ex.Message}";
            return false;
        }
    }

    public bool LaunchDownloadedUpdateAndRestart(string downloadedFilePath, bool relaunch = true)
    {
        var validatedSource = ValidateDownloadedUpdatePath(downloadedFilePath);
        if (!CanSelfReplaceCurrentExecutable(out var targetExePath, out _))
        {
            return false;
        }

        var script = BuildWindowsSelfReplacePowerShellScript(
            Environment.ProcessId,
            validatedSource,
            targetExePath,
            relaunch);
        var encodedCommand = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));

        Process.Start(new ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = $"-NoProfile -NonInteractive -WindowStyle Hidden -ExecutionPolicy Bypass -EncodedCommand {encodedCommand}",
            UseShellExecute = false,
            CreateNoWindow = true
        });
        return true;
    }

    internal static string BuildWindowsSelfReplacePowerShellScript(
        int processId,
        string downloadedExePath,
        string targetExePath,
        bool relaunch)
    {
        var src = EscapePowerShellSingleQuoted(downloadedExePath);
        var dst = EscapePowerShellSingleQuoted(targetExePath);
        var relaunchLine = relaunch ? $"    Start-Process -FilePath '{dst}'\n" : string.Empty;

        return
            $"$pidToWait = {processId}\n" +
            $"$src = '{src}'\n" +
            $"$dst = '{dst}'\n" +
            "$bak = \"$dst.bak\"\n" +
            "try {\n" +
            "    $proc = Get-Process -Id $pidToWait -ErrorAction SilentlyContinue\n" +
            "    if ($proc) { $null = $proc.WaitForExit(15000) }\n" +
            "} catch {}\n" +
            "Start-Sleep -Milliseconds 400\n" +
            "for ($i = 0; $i -lt 15; $i++) {\n" +
            "    try {\n" +
            "        if (Test-Path -LiteralPath $bak) { Remove-Item -LiteralPath $bak -Force -ErrorAction SilentlyContinue }\n" +
            "        if (Test-Path -LiteralPath $dst) { Move-Item -LiteralPath $dst -Destination $bak -Force }\n" +
            "        Move-Item -LiteralPath $src -Destination $dst -Force\n" +
            "        if (Test-Path -LiteralPath $bak) { Remove-Item -LiteralPath $bak -Force -ErrorAction SilentlyContinue }\n" +
            relaunchLine +
            "        exit 0\n" +
            "    } catch {\n" +
            "        if ((-not (Test-Path -LiteralPath $dst)) -and (Test-Path -LiteralPath $bak)) {\n" +
            "            Move-Item -LiteralPath $bak -Destination $dst -Force -ErrorAction SilentlyContinue\n" +
            "        }\n" +
            "        Start-Sleep -Milliseconds 400\n" +
            "    }\n" +
            "}\n" +
            "exit 1\n";
    }

    private async Task<AppUpdateInfo> ParseAndCacheResponseAsync(
        HttpResponseMessage response,
        string currentVersion,
        CancellationToken cancellationToken)
    {
        var etag = response.Headers.ETag?.Tag;
        var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        var info = ParseReleasesJson(json, currentVersion, RuntimeInformation.ProcessArchitecture, etag);
        _lastEtag = etag;
        _cachedInfo = info;
        return info;
    }

    internal static AppUpdateInfo ParseReleasesJson(
        string json,
        string currentVersion,
        Architecture architecture,
        string? etag = null)
    {
        List<GitHubReleaseDto> releases;
        var trimmed = json.TrimStart();
        if (trimmed.StartsWith('['))
        {
            releases = JsonSerializer.Deserialize<List<GitHubReleaseDto>>(json, JsonOptions) ?? [];
        }
        else
        {
            var single = JsonSerializer.Deserialize<GitHubReleaseDto>(json, JsonOptions);
            releases = single is null ? [] : [single];
        }

        GitHubReleaseDto? bestRelease = null;
        (int Major, int Minor, int Patch) bestTuple = default;

        foreach (var rel in releases)
        {
            if (rel.Draft || rel.Prerelease)
            {
                continue;
            }

            if (!TryParseSemVer(rel.TagName, out var tuple))
            {
                continue;
            }

            if (bestRelease is null || tuple.CompareTo(bestTuple) > 0)
            {
                bestRelease = rel;
                bestTuple = tuple;
            }
        }

        if (bestRelease is null)
        {
            throw new InvalidOperationException("No valid release tags found on GitHub.");
        }

        var latestVersion = NormalizeVersion(bestRelease.TagName);
        var assets = (bestRelease.Assets ?? [])
            .Where(a => !string.IsNullOrWhiteSpace(a.Name) && !string.IsNullOrWhiteSpace(a.BrowserDownloadUrl))
            .Select(a => new AppUpdateAsset(a.Name, a.BrowserDownloadUrl, a.Size, a.Digest))
            .ToList();

        var primaryAsset = SelectPlatformAsset(assets, architecture);
        return new AppUpdateInfo(
            CurrentVersion: currentVersion,
            LatestVersion: latestVersion,
            HasUpdate: IsNewerVersion(currentVersion, latestVersion),
            ReleaseUrl: string.IsNullOrWhiteSpace(bestRelease.HtmlUrl) ? GitHubReleasesPageUrl : bestRelease.HtmlUrl,
            ReleaseName: string.IsNullOrWhiteSpace(bestRelease.Name) ? bestRelease.TagName : bestRelease.Name,
            PublishedAt: bestRelease.PublishedAt,
            Notes: bestRelease.Body ?? string.Empty,
            PrimaryAsset: primaryAsset,
            Assets: assets,
            CheckedAtUtc: DateTimeOffset.UtcNow,
            Etag: etag,
            NotModified: false);
    }

    private async Task<HttpResponseMessage> SendWithValidatedRedirectsAsync(
        HttpClient client,
        string url,
        CancellationToken cancellationToken)
    {
        var currentUrl = url;
        for (var redirectCount = 0; redirectCount < 6; redirectCount++)
        {
            if (!IsAllowedDownloadUrl(currentUrl))
            {
                throw new InvalidOperationException("Redirect blocked: URL outside official GitHub Releases allowlist.");
            }

            var response = await client.GetAsync(currentUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
            if ((int)response.StatusCode is >= 300 and < 400 && response.Headers.Location is not null)
            {
                var nextUri = response.Headers.Location.IsAbsoluteUri
                    ? response.Headers.Location
                    : new Uri(new Uri(currentUrl), response.Headers.Location);
                response.Dispose();
                currentUrl = nextUri.ToString();
                continue;
            }

            return response;
        }

        throw new InvalidOperationException("Too many redirects while downloading update.");
    }

    private HttpClient CreateApiHttpClient(string currentVersion)
    {
        var client = new HttpClient(_handlerFactory(), disposeHandler: true)
        {
            Timeout = TimeSpan.FromSeconds(15)
        };
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"CsvMail-Sender/{currentVersion}");
        return client;
    }

    private HttpClient CreateDownloadHttpClient(string currentVersion)
    {
        var client = new HttpClient(_handlerFactory(), disposeHandler: true)
        {
            Timeout = TimeSpan.FromMinutes(10)
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"CsvMail-Sender/{currentVersion}");
        return client;
    }

    private static void EnsureWithinDirectory(string targetPath, string baseDirectory)
    {
        var normalizedBase = Path.TrimEndingDirectorySeparator(Path.GetFullPath(baseDirectory)) + Path.DirectorySeparatorChar;
        var normalizedTarget = Path.GetFullPath(targetPath);
        if (!normalizedTarget.StartsWith(normalizedBase, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Update blocked: file path escapes the updates directory.");
        }
    }

    private static string EscapePowerShellSingleQuoted(string value)
    {
        return value.Replace("'", "''");
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Ignore cleanup errors.
        }
    }

    internal sealed class GitHubReleaseDto
    {
        [JsonPropertyName("tag_name")]
        public string TagName { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("html_url")]
        public string HtmlUrl { get; set; } = string.Empty;

        [JsonPropertyName("published_at")]
        public string? PublishedAt { get; set; }

        [JsonPropertyName("body")]
        public string? Body { get; set; }

        [JsonPropertyName("draft")]
        public bool Draft { get; set; }

        [JsonPropertyName("prerelease")]
        public bool Prerelease { get; set; }

        [JsonPropertyName("assets")]
        public List<GitHubAssetDto>? Assets { get; set; }
    }

    internal sealed class GitHubAssetDto
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("browser_download_url")]
        public string BrowserDownloadUrl { get; set; } = string.Empty;

        [JsonPropertyName("size")]
        public long Size { get; set; }

        [JsonPropertyName("digest")]
        public string? Digest { get; set; }
    }
}

public sealed record AppUpdateAsset(
    string Name,
    string DownloadUrl,
    long Size,
    string? Digest);

public sealed record AppUpdateInfo(
    string CurrentVersion,
    string LatestVersion,
    bool HasUpdate,
    string ReleaseUrl,
    string ReleaseName,
    string? PublishedAt,
    string Notes,
    AppUpdateAsset? PrimaryAsset,
    IReadOnlyList<AppUpdateAsset> Assets,
    DateTimeOffset CheckedAtUtc,
    string? Etag,
    bool NotModified);

public sealed record AppUpdateProgress(
    string Phase,
    long DownloadedBytes,
    long? TotalBytes,
    int? Percent,
    string Message);

public sealed record AppUpdateDownloadResult(
    string FilePath,
    string FileName,
    long Bytes,
    string Sha256,
    bool Verified);
