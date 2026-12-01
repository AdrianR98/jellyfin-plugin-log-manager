// SPDX-License-Identifier: GPL-3.0-only
namespace Jellyfin.Plugin.LogManager;

public sealed record Limits(int MaxFiles = 128, long MaxBytes = 512L * 1048576, int Concurrency = 2, int TimeoutSeconds = 120)
{
    public const int CopyBytes = 8 * 1048576;
    public const int BrowserBytes = 64 * 1048576;
    public const int CatalogFiles = 2000;
}
public sealed record LogFileDto(string Id, string Name, long Size, DateTime CreatedUtc, DateTime ModifiedUtc, string Type);
public sealed record CatalogResult(IReadOnlyList<LogFileDto> Files, int UnavailableFiles, bool CatalogLimited, DateTime ExpiresUtc, Limits Limits, int CopyLimitBytes = Limits.CopyBytes, int BrowserLimitBytes = Limits.BrowserBytes);
public sealed class ExportRequest
{
    public string[] FileIds { get; set; } = [];
    public string Format { get; set; } = "zip";
    public ExportFilters Filters { get; set; } = new();
}
public sealed class ExportFilters
{
    public string Search { get; set; } = "";
    public string Type { get; set; } = "all";
    public DateTimeOffset? FromUtc { get; set; }
    public DateTimeOffset? UntilUtc { get; set; }
    public string TimeZone { get; set; } = "UTC";
}
public sealed class ExportSource
{
    public string SourceName { get; set; } = "";
    public string? ArchiveEntry { get; set; }
    public DateTime SnapshotUtc { get; set; }
    public DateTime ModifiedAtSnapshotUtc { get; set; }
    public DateTime? ModifiedAfterReadUtc { get; set; }
    public long ExpectedSnapshotBytes { get; set; }
    public long ExportedBytes { get; set; }
    public string? Sha256 { get; set; }
    public bool ChangedDuringRead { get; set; }
    public bool RotatedOrReplaced { get; set; }
    public bool TruncatedDuringRead { get; set; }
    public string ByteCompleteness { get; set; } = "partial";
    public string SnapshotConsistency { get; set; } = "unknown";
    public string LogicalRecordCompleteness { get; set; } = "unknown";
    public List<string> Errors { get; set; } = [];
}
public sealed class ExportManifest
{
    public int SchemaVersion { get; set; } = 1;
    public string PluginVersion { get; set; } = typeof(Plugin).Assembly.GetName().Version!.ToString();
    public string ExportReference { get; set; } = Guid.NewGuid().ToString("N");
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public string Mode { get; set; } = "raw-files";
    public ExportFilters Filters { get; set; } = new();
    public string FilterSemantics { get; set; } = "Listing: file modification time [from,until); explicit selection including hidden files is exported whole.";
    public string Anonymization { get; set; } = "none";
    public string DiagnosticWindowCoverage { get; set; } = "not-evaluated";
    public string SourceBytes { get; set; } = "partial";
    public List<ExportSource> Sources { get; set; } = [];
    public string[] Warnings { get; set; } = ["Raw logs may contain secrets. Snapshots are not atomic; active files can change. No session association or line filtering. ZIP preserves bytes; copied text uses UTF-8 decoding with replacement for invalid sequences."];
}
internal sealed class LogManagerException(string code, int status = 409) : Exception(code)
{
    public string Code { get; } = code;
    public int Status { get; } = status;
}
