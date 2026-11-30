// SPDX-License-Identifier: GPL-3.0-only
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Jellyfin.Plugin.LogManager;

internal sealed class ExportPlan(Action release) : IDisposable
{
    internal ExportManifest Manifest { get; init; } = new();
    internal List<(FileStream File, FileState State, ExportSource Result)> OpenFiles { get; } = [];
    internal required string Format { get; init; }
    internal required Limits Limits { get; init; }
    private bool _disposed;
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        foreach (var f in OpenFiles) f.File.Dispose();
        release();
    }
}

public sealed class ExportService(LogFileCatalog catalog)
{
    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private int _active;
    internal ExportPlan Prepare(Guid owner, ExportRequest request)
    {
        if (request.Format is not ("zip" or "text") || request.Filters is null || request.Filters.Search is null || request.Filters.Search.Length > 256 ||
            request.Filters.Type is not ("all" or "server" or "transcode" or "directstream" or "other" or "unknown") || request.Filters.TimeZone is null || request.Filters.TimeZone.Length > 100 ||
            (request.Filters.FromUtc.HasValue && request.Filters.UntilUtc.HasValue && request.Filters.FromUtc >= request.Filters.UntilUtc)) throw new LogManagerException("invalid-export-options", 400);
        var entries = catalog.Resolve(owner, request.FileIds);
        var limits = catalog.CurrentLimits;
        if (Interlocked.Increment(ref _active) > limits.Concurrency) { Interlocked.Decrement(ref _active); throw new LogManagerException("export-busy", 429); }
        var plan = new ExportPlan(() => Interlocked.Decrement(ref _active)) { Format = request.Format, Limits = limits, Manifest = new() { Filters = request.Filters } };
        try
        {
            long total = 0;
            foreach (var entry in entries)
            {
                var source = new ExportSource { SourceName = entry.Dto.Name, SnapshotUtc = DateTime.UtcNow, ModifiedAtSnapshotUtc = entry.Dto.ModifiedUtc, ExpectedSnapshotBytes = entry.Dto.Size };
                plan.Manifest.Sources.Add(source);
                FileStream? file = null;
                try
                {
                    file = SafeLogFile.Open(catalog.Root, entry.Dto.Name, out var state);
                    if (state.Identity != entry.Identity) throw new LogManagerException("file-replaced-reload");
                    source.ExpectedSnapshotBytes = state.Length; source.ModifiedAtSnapshotUtc = state.ModifiedUtc;
                    total = checked(total + state.Length);
                    if (total > limits.MaxBytes || (request.Format == "text" && total + entries.Length * 4096L + 16384 > Limits.CopyBytes)) throw new LogManagerException("export-size-limit", 413);
                    plan.OpenFiles.Add((file, state, source)); file = null;
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException or LogManagerException)
                {
                    if (e is LogManagerException { Status: 413 }) throw;
                    source.Errors.Add(e is LogManagerException l ? l.Code : e is UnauthorizedAccessException ? "source-access-denied" : "source-unavailable");
                }
                finally { file?.Dispose(); }
            }
            if (plan.OpenFiles.Count == 0) throw new LogManagerException("no-readable-selected-files");
            return plan;
        }
        catch { plan.Dispose(); throw; }
    }

    internal async Task WriteAsync(ExportPlan plan, Stream output, CancellationToken cancellation)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        timeout.CancelAfter(TimeSpan.FromSeconds(plan.Limits.TimeoutSeconds));
        var token = timeout.Token;
        using var sink = new BoundedOutput(output, plan.Format == "text" ? Limits.CopyBytes : plan.Limits.MaxBytes + plan.Limits.MaxBytes / 100 + 2 * 1048576L, token);
        if (plan.Format == "zip")
        {
            using var archive = new ZipArchive(sink, ZipArchiveMode.Create, leaveOpen: true);
            var index = 0;
            foreach (var file in plan.OpenFiles)
            {
                file.Result.ArchiveEntry = $"logs/{++index:D3}-{ArchiveName(file.Result.SourceName)}";
                var entry = archive.CreateEntry(file.Result.ArchiveEntry, CompressionLevel.Optimal);
                await using var stream = entry.Open();
                await CopyAsync(file.File, file.State, file.Result, stream, token).ConfigureAwait(false);
            }
            Complete(plan.Manifest);
            await using var manifest = archive.CreateEntry("export-manifest.json").Open();
            await JsonSerializer.SerializeAsync(manifest, plan.Manifest, Json, token).ConfigureAwait(false);
        }
        else
        {
            var index = 0;
            foreach (var source in plan.Manifest.Sources)
            {
                var refId = plan.Manifest.ExportReference + "/" + ++index;
                await Text(sink, $"\n===== BEGIN LOG {refId} {JsonSerializer.Serialize(source.SourceName)} =====\n", token).ConfigureAwait(false);
                var opened = plan.OpenFiles.FirstOrDefault(x => ReferenceEquals(x.Result, source));
                if (opened.File is not null) await CopyAsync(opened.File, opened.State, source, sink, token).ConfigureAwait(false);
                await Text(sink, $"\n===== END LOG {refId}; status={source.ByteCompleteness}; consistency={source.SnapshotConsistency}; errors={string.Join(',', source.Errors)} =====\n", token).ConfigureAwait(false);
            }
            Complete(plan.Manifest);
            await Text(sink, "\n===== EXPORT MANIFEST =====\n" + JsonSerializer.Serialize(plan.Manifest, Json), token).ConfigureAwait(false);
        }
        await sink.FlushAsync(token).ConfigureAwait(false);
    }

    private async Task CopyAsync(FileStream file, FileState before, ExportSource result, Stream destination, CancellationToken token)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[65536];
        var failed = false;
        while (result.ExportedBytes < before.Length)
        {
            int count;
            try { count = await file.ReadAsync(buffer.AsMemory(0, (int)Math.Min(buffer.Length, before.Length - result.ExportedBytes)), token).ConfigureAwait(false); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { result.Errors.Add("source-read-failed"); failed = true; break; }
            if (count == 0) { result.TruncatedDuringRead = true; result.Errors.Add("source-truncated-during-read"); failed = true; break; }
            // Destination failures are fatal, never mislabeled as a recoverable source error.
            await destination.WriteAsync(buffer.AsMemory(0, count), token).ConfigureAwait(false);
            hash.AppendData(buffer, 0, count); result.ExportedBytes += count;
        }
        result.Sha256 = Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
        result.ByteCompleteness = !failed && result.ExportedBytes == before.Length ? "complete" : "partial";
        try
        {
            var after = SafeLogFile.Inspect(file.SafeFileHandle, catalog.Root);
            result.ModifiedAfterReadUtc = after.ModifiedUtc;
            result.ChangedDuringRead = before.Identity != after.Identity || before.Length != after.Length || before.ModifiedUtc != after.ModifiedUtc;
            result.SnapshotConsistency = result.ChangedDuringRead ? "changed-during-read" : "unchanged-as-observed";
            if (after.Length < before.Length)
            {
                result.TruncatedDuringRead = true;
                if (!result.Errors.Contains("source-truncated-during-read")) result.Errors.Add("source-truncated-during-read");
            }
            try
            {
                using var named = SafeLogFile.Open(catalog.Root, result.SourceName, out var namedState);
                if (namedState.Identity != before.Identity) { result.RotatedOrReplaced = true; result.SnapshotConsistency = "rotated-or-replaced-old-handle-retained"; }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or LogManagerException)
            { result.RotatedOrReplaced = true; result.SnapshotConsistency = "original-name-unavailable-old-handle-retained"; }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or LogManagerException) { result.SnapshotConsistency = "unknown"; result.Errors.Add("source-final-state-unavailable"); }
    }
    private static void Complete(ExportManifest m) => m.SourceBytes = m.Sources.All(x => x.ByteCompleteness == "complete" && x.Errors.Count == 0) ? "complete" : "partial";
    private static Task Text(Stream target, string value, CancellationToken token) => target.WriteAsync(Encoding.UTF8.GetBytes(value), token).AsTask();
    private static string ArchiveName(string name) => new(name.Select(c => char.IsLetterOrDigit(c) || c is '.' or '-' or '_' ? c : '_').ToArray());
}

// ZipArchive writes its central directory synchronously. Route those bounded writes through
// async response IO rather than enabling synchronous IO globally in Jellyfin.
internal sealed class BoundedOutput(Stream inner, long limit, CancellationToken cancellation) : Stream
{
    private long _written;
    public override bool CanRead => false;
    public override bool CanSeek => false;
    public override bool CanWrite => true;
    public override long Length => _written;
    public override long Position { get => _written; set => throw new NotSupportedException(); }
    public override void Flush() => inner.FlushAsync(cancellation).GetAwaiter().GetResult();
    public override Task FlushAsync(CancellationToken token) => inner.FlushAsync(token);
    public override void Write(byte[] buffer, int offset, int count) => WriteAsync(buffer.AsMemory(offset, count), cancellation).AsTask().GetAwaiter().GetResult();
    public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken token = default)
    {
        cancellation.ThrowIfCancellationRequested();
        if (buffer.Length > limit - _written) throw new IOException("export-output-limit");
        await inner.WriteAsync(buffer, token).ConfigureAwait(false); _written += buffer.Length;
    }
    public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken token) => WriteAsync(buffer.AsMemory(offset, count), token).AsTask();
    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
}
