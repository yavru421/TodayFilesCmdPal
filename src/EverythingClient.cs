using System.Text.Json;
using System.Text.Json.Serialization;

namespace TodayFilesCmdPal;

public enum MediaKind
{
    Pdf,
    Image,
    Video,
    Other
}

public sealed record TodayFilesOptions(
    string[] WatchedRoots,
    int EverythingPort = 7999,
    string DefaultWindow = "24h",
    string PdfImageViewer = "chrome",
    string VideoPlayer = "vlc");

public sealed record RecentFileEntry(
    string Name,
    string DirectoryPath,
    string FullPath,
    long SizeBytes,
    DateTime ModifiedLocal,
    MediaKind Kind);

public sealed record EverythingQueryResult(
    IReadOnlyList<RecentFileEntry> Items,
    string? ErrorMessage);

public static class EverythingFilter
{
    public static string[] GetDefaultRoots()
    {
        var roots = new List<string>();
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        static void AddIfExists(List<string> list, string path)
        {
            if (!string.IsNullOrWhiteSpace(path) && Directory.Exists(path))
            {
                var normalized = path.EndsWith('\\') ? path : path + "\\";
                if (!list.Contains(normalized, StringComparer.OrdinalIgnoreCase))
                    list.Add(normalized);
            }
        }

        AddIfExists(roots, @"C:\dev\");
        AddIfExists(roots, @"G:\");
        AddIfExists(roots, @"H:\");
        AddIfExists(roots, @"B:\");

        if (!string.IsNullOrWhiteSpace(userProfile))
        {
            AddIfExists(roots, Path.Combine(userProfile, "Downloads"));
            AddIfExists(roots, Path.Combine(userProfile, "Desktop"));
            AddIfExists(roots, Path.Combine(userProfile, "Documents"));
            AddIfExists(roots, Path.Combine(userProfile, "Pictures"));
            AddIfExists(roots, Path.Combine(userProfile, "Videos"));
        }

        if (roots.Count == 0)
        {
            roots.Add(@"C:\Users\");
        }

        return roots.ToArray();
    }

    public static string[] ParseRoots(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return [];

        return raw
            .Split([';', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(p => p.Trim('"'))
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Select(p => p.EndsWith('\\') ? p : p + "\\")
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static readonly string[] ExcludedPathSegments =
    [
        @"\appdata\",
        @"\windows\",
        @"\programdata\",
        @"\node_modules\",
        @"\.git\",
        @"\__pycache__\",
        @"\obj\",
        @"\bin\",
        @"\.vs\",
        @"\temp\",
        @"\tmp\",
        @"\scratch\",
        @"\exec_overflow\",
        @"\.tempmediastorage\",
        @"\browser_sandbox\",
        @"\.gemini\antigravity\conversations\",
        @"\.gemini\antigravity\brain\",
        @"\$recycle.bin\"
    ];

    private static readonly HashSet<string> PdfExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf"
    };

    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".webp", ".svg"
    };

    private static readonly HashSet<string> VideoExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp4", ".mkv", ".mov", ".webm", ".avi"
    };

    public static MediaKind Classify(string fileName)
    {
        var ext = Path.GetExtension(fileName);
        if (PdfExtensions.Contains(ext)) return MediaKind.Pdf;
        if (ImageExtensions.Contains(ext)) return MediaKind.Image;
        if (VideoExtensions.Contains(ext)) return MediaKind.Video;
        return MediaKind.Other;
    }

    public static bool IsJunkFile(string fullPath, string fileName)
    {
        if (string.IsNullOrWhiteSpace(fullPath) || string.IsNullOrWhiteSpace(fileName))
            return true;

        var lowerPath = fullPath.ToLowerInvariant();
        foreach (var seg in ExcludedPathSegments)
        {
            if (lowerPath.Contains(seg, StringComparison.Ordinal))
                return true;
        }

        var lowerName = fileName.ToLowerInvariant();
        if (lowerName.Contains(".tmp.", StringComparison.Ordinal) ||
            lowerName.EndsWith(".tmp", StringComparison.Ordinal) ||
            lowerName.StartsWith("~$", StringComparison.Ordinal))
        {
            return true;
        }

        return false;
    }

    public static string BuildEverythingQuery(
        string userSearch,
        string filterId,
        IReadOnlyList<string>? watchedRoots = null,
        string defaultWindow = "24h")
    {
        var roots = watchedRoots is { Count: > 0 } ? watchedRoots : GetDefaultRoots();
        var rootsExpr = string.Join(" | ", roots.Select(r => $"\"{r}\""));

        var extExpr = filterId switch
        {
            "pdfs" => "ext:pdf",
            "images" => "ext:png;jpg;jpeg;webp;svg",
            "videos" => "ext:mp4;mkv;mov;webm;avi",
            _ => "ext:pdf;png;jpg;jpeg;webp;svg;mp4;mkv;mov;webm;avi"
        };

        var effectiveWindow = filterId is "24h" or "today" or "3days" or "7days"
            ? filterId
            : defaultWindow;

        var timeExpr = effectiveWindow switch
        {
            "today" => "dm:today",
            "3days" => "dm:last3days",
            "7days" => "dm:last7days",
            _ => "dm:last24hours"
        };

        var parts = new List<string> { $"<{rootsExpr}>", extExpr, timeExpr };
        if (!string.IsNullOrWhiteSpace(userSearch))
        {
            parts.Add(userSearch.Trim());
        }

        return string.Join(' ', parts);
    }

    public static string FormatSize(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        double kb = bytes / 1024.0;
        if (kb < 1024) return $"{kb:0.#} KB";
        double mb = kb / 1024.0;
        if (mb < 1024) return $"{mb:0.#} MB";
        return $"{mb / 1024.0:0.##} GB";
    }

    public static string FormatRelativeTime(DateTime modifiedLocal, DateTime nowLocal)
    {
        var delta = nowLocal - modifiedLocal;
        if (delta.TotalSeconds < 60) return "just now";
        if (delta.TotalMinutes < 60) return $"{(int)delta.TotalMinutes}m ago";
        if (delta.TotalHours < 24) return $"{(int)delta.TotalHours}h ago";
        return modifiedLocal.ToString("MMM d h:mm tt");
    }

    public static IReadOnlyList<RecentFileEntry> ParseJsonResponse(string json, int maxItems = 60)
    {
        var doc = JsonSerializer.Deserialize<EverythingResponseDto>(json);
        if (doc?.Results is null || doc.Results.Count == 0)
            return [];

        var results = new List<RecentFileEntry>(Math.Min(doc.Results.Count, maxItems));
        foreach (var row in doc.Results)
        {
            if (!string.Equals(row.Type, "file", StringComparison.OrdinalIgnoreCase))
                continue;
            if (string.IsNullOrWhiteSpace(row.Name) || string.IsNullOrWhiteSpace(row.Path))
                continue;

            var fullPath = Path.Combine(row.Path, row.Name);
            if (IsJunkFile(fullPath, row.Name))
                continue;

            var kind = Classify(row.Name);
            if (kind == MediaKind.Other)
                continue;

            long.TryParse(row.Size, out var sizeBytes);
            var modifiedLocal = DateTime.MinValue;
            if (long.TryParse(row.DateModified, out var fileTime) && fileTime > 0)
            {
                try { modifiedLocal = DateTime.FromFileTime(fileTime); }
                catch { modifiedLocal = DateTime.MinValue; }
            }

            results.Add(new RecentFileEntry(
                row.Name,
                row.Path,
                fullPath,
                sizeBytes,
                modifiedLocal,
                kind));

            if (results.Count >= maxItems)
                break;
        }

        return results;
    }

    private sealed class EverythingResponseDto
    {
        [JsonPropertyName("totalResults")]
        public int TotalResults { get; set; }

        [JsonPropertyName("results")]
        public List<EverythingResultRowDto>? Results { get; set; }
    }

    private sealed class EverythingResultRowDto
    {
        [JsonPropertyName("type")]
        public string? Type { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("path")]
        public string? Path { get; set; }

        [JsonPropertyName("size")]
        public string? Size { get; set; }

        [JsonPropertyName("date_modified")]
        public string? DateModified { get; set; }
    }
}

public sealed class EverythingClient
{
    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(2.5)
    };

    public async Task<EverythingQueryResult> QueryAsync(
        string userSearch,
        string filterId,
        TodayFilesOptions options,
        CancellationToken ct)
    {
        var query = EverythingFilter.BuildEverythingQuery(
            userSearch,
            filterId,
            options.WatchedRoots,
            options.DefaultWindow);

        var url = $"http://127.0.0.1:{options.EverythingPort}/?search={Uri.EscapeDataString(query)}&count=120&sort=date_modified&ascending=0&json=1&path_column=1&size_column=1&date_modified_column=1";

        try
        {
            using var resp = await Http.GetAsync(url, ct).ConfigureAwait(false);
            resp.EnsureSuccessStatusCode();
            var json = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            var items = EverythingFilter.ParseJsonResponse(json, maxItems: 60);
            return new EverythingQueryResult(items, null);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return new EverythingQueryResult([], $"Everything HTTP (:{options.EverythingPort}) unavailable: {ex.Message}");
        }
    }
}
