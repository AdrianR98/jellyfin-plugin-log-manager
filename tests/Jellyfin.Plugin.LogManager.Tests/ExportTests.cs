// SPDX-License-Identifier: GPL-3.0-only
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Xunit;

namespace Jellyfin.Plugin.LogManager.Tests;

public sealed class ExportTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "jlm-test-" + Guid.NewGuid().ToString("N"));
    private readonly Guid _owner = Guid.NewGuid();
    public ExportTests() => Directory.CreateDirectory(_root);
    public void Dispose() => Directory.Delete(_root, true);
    private void Put(string name, string data) => File.WriteAllText(Path.Combine(_root, name), data, new UTF8Encoding(false));
    private (LogFileCatalog Catalog, ExportService Service, ExportRequest Request) Setup(string format = "zip")
    {
        var catalog = new LogFileCatalog(_root);
        var listed = catalog.List(_owner);
        return (catalog, new(catalog), new() { Format = format, FileIds = listed.Files.Select(x => x.Id).ToArray() });
    }

    [Theory]
    [InlineData("../secret.log")][InlineData("..\\secret.log")][InlineData("C:\\secret.log")][InlineData("\\\\server\\secret.log")]
    [InlineData("%2e%2e%2fsecret.log")][InlineData("%252e%252e.log")][InlineData("a:stream.log")][InlineData("secret.json")]
    [InlineData("test\n.log")][InlineData("test\0.log")]
    public void UnsafeNamesAreRejected(string name) => Assert.False(SafeLogFile.ValidName(name));

    [Fact] public void NativeAdminPolicyProtectsBothEndpoints()
    {
        Assert.Equal("RequiresElevation", typeof(LogManagerController).GetCustomAttribute<AuthorizeAttribute>()?.Policy);
        Assert.True(Guid.TryParse(Plugin.PluginGuid, out _));
    }
    [Fact] public void CatalogIsBoundedSortedAndFiltersOnlyLogExtensions()
    {
        Put("log_old.log", "old"); Put("FFmpeg.Transcode-new.txt", "new"); Put("private.json", "not a log");
        File.SetLastWriteTimeUtc(Path.Combine(_root, "log_old.log"), DateTime.UtcNow.AddDays(-1));
        var c = new LogFileCatalog(_root).List(_owner);
        Assert.Equal(2, c.Files.Count); Assert.Equal("transcode", c.Files[0].Type); Assert.Equal("server", c.Files[1].Type);
        Assert.All(c.Files, x => { Assert.Equal(48, x.Id.Length); Assert.DoesNotContain(_root, x.Name); });
    }
    [Fact] public void IdsAreStableAcrossReloadAndCannotBeUsedByAnotherUser()
    {
        Put("log_test.log", "synthetic"); var (c, _, r) = Setup();
        Assert.Equal(r.FileIds, c.List(_owner).Files.Select(x => x.Id));
        c.List(Guid.NewGuid()); Assert.Throws<LogManagerException>(() => c.Resolve(Guid.NewGuid(), r.FileIds));
        Assert.Throws<LogManagerException>(() => c.List(Guid.Empty));
    }
    [Fact] public void ReferencesExpire()
    {
        Put("log_test.log", "synthetic"); var clock = new Clock(); var c = new LogFileCatalog(_root, clock);
        var id = c.List(_owner).Files[0].Id; clock.Now = clock.Now.AddMinutes(11);
        Assert.Equal("catalog-expired-reload", Assert.Throws<LogManagerException>(() => c.Resolve(_owner, [id])).Code);
    }
    [Fact] public void EmptyDuplicateAndArbitrarySelectionsAreRejected()
    {
        Put("log_test.log", "synthetic"); var (_, s, r) = Setup();
        Assert.Throws<LogManagerException>(() => s.Prepare(_owner, new() { FileIds = [] }));
        Assert.Throws<LogManagerException>(() => s.Prepare(_owner, new() { FileIds = [r.FileIds[0], r.FileIds[0]] }));
        Assert.Throws<LogManagerException>(() => s.Prepare(_owner, new() { FileIds = [new string('F', 48)] }));
    }
    [Fact] public void ReplacementBeforeOpenCannotInheritTheOldReference()
    {
        Put("log_test.log", "old"); var (_, s, r) = Setup();
        File.Move(Path.Combine(_root, "log_test.log"), Path.Combine(_root, "old.saved")); Put("log_test.log", "replacement");
        Assert.Equal("no-readable-selected-files", Assert.Throws<LogManagerException>(() => s.Prepare(_owner, r)).Code);
    }
    [Fact] public void SymbolicLinkIsNotListedOrOpened()
    {
        var target = Path.Combine(_root, "not-a-log.dat"); File.WriteAllText(target, "outside allowlist");
        // Windows junctions exercise the same reparse-point rejection without requiring symlink privileges.
        var linked = Path.Combine(_root, "linked.log");
        if (OperatingSystem.IsWindows())
        {
            using var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe") { ArgumentList = { "/c", "mklink", "/J", linked, _root }, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true });
            Assert.NotNull(p); p.WaitForExit(); Assert.Equal(0, p.ExitCode);
            try { Assert.Throws<LogManagerException>(() => SafeLogFile.Open(_root, "linked.log", out _)); }
            finally { Directory.Delete(linked); }
        }
        else
        {
            File.CreateSymbolicLink(linked, target);
            Assert.Empty(new LogFileCatalog(_root).List(_owner).Files);
            Assert.Throws<LogManagerException>(() => SafeLogFile.Open(_root, "linked.log", out _));
        }
    }
    [Fact] public async Task ZipPreservesEveryByteLevelAndMultilineRecordIncludingInvalidUtf8()
    {
        var raw = Encoding.UTF8.GetBytes("[DBG] start\n[ERR] exception\n at Synthetic.Run()\n\n[INF] parallel\n").Concat(new byte[] { 0xff, 0xfe }).ToArray();
        File.WriteAllBytes(Path.Combine(_root, "FFmpeg.Transcode-test.txt"), raw);
        var (_, s, r) = Setup(); using var plan = s.Prepare(_owner, r); using var output = new MemoryStream();
        await s.WriteAsync(plan, output, default); output.Position = 0;
        using var zip = new ZipArchive(output, ZipArchiveMode.Read); using var bytes = new MemoryStream();
        await zip.Entries.Single(x => x.FullName.StartsWith("logs/", StringComparison.Ordinal)).Open().CopyToAsync(bytes);
        Assert.Equal(raw, bytes.ToArray());
        using var manifest = JsonDocument.Parse(zip.GetEntry("export-manifest.json")!.Open());
        var source = manifest.RootElement.GetProperty("sources")[0];
        Assert.Equal(Convert.ToHexString(SHA256.HashData(raw)).ToLowerInvariant(), source.GetProperty("sha256").GetString());
        Assert.Equal("complete", source.GetProperty("byteCompleteness").GetString());
        Assert.Equal(raw, File.ReadAllBytes(Path.Combine(_root, "FFmpeg.Transcode-test.txt")));
    }
    [Fact] public async Task TextHasDistinctBoundariesAndReportsMissingFiles()
    {
        Put("log_first.log", "first"); Put("log_second.log", "second"); var (_, s, r) = Setup("text");
        File.Delete(Path.Combine(_root, "log_second.log")); using var plan = s.Prepare(_owner, r); using var output = new MemoryStream();
        await s.WriteAsync(plan, output, default); var text = Encoding.UTF8.GetString(output.ToArray());
        Assert.Equal(2, text.Split("===== BEGIN LOG").Length - 1); Assert.Contains("===== END LOG", text); Assert.Contains("source-unavailable", text); Assert.Contains("\"sourceBytes\": \"partial\"", text);
    }
    [Fact] public async Task RenameAfterOpeningDoesNotReadReplacementContent()
    {
        Put("log_test.log", "original"); var (_, s, r) = Setup(); using var plan = s.Prepare(_owner, r);
        File.Move(Path.Combine(_root, "log_test.log"), Path.Combine(_root, "rotated.log")); Put("log_test.log", "replacement");
        using var output = new MemoryStream(); await s.WriteAsync(plan, output, default); output.Position = 0; using var zip = new ZipArchive(output, ZipArchiveMode.Read);
        using var reader = new StreamReader(zip.Entries[0].Open()); Assert.Equal("original", await reader.ReadToEndAsync());
        Assert.True(plan.Manifest.Sources[0].RotatedOrReplaced);
    }
    [Fact] public async Task AppendAfterSnapshotDoesNotFollowGrowingEof()
    {
        Put("log_test.log", "first"); var (_, s, r) = Setup(); using var plan = s.Prepare(_owner, r);
        File.AppendAllText(Path.Combine(_root, "log_test.log"), "appended"); using var output = new MemoryStream(); await s.WriteAsync(plan, output, default);
        Assert.Equal(5, plan.Manifest.Sources[0].ExportedBytes); Assert.True(plan.Manifest.Sources[0].ChangedDuringRead);
    }
    [Fact] public async Task TruncationIsNotReportedAsComplete()
    {
        Put("log_test.log", new string('a', 200000)); var (_, s, r) = Setup(); using var plan = s.Prepare(_owner, r);
        using (var writer = new FileStream(Path.Combine(_root, "log_test.log"), FileMode.Open, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete)) writer.SetLength(3);
        using var output = new MemoryStream(); await s.WriteAsync(plan, output, default);
        Assert.Equal("partial", plan.Manifest.SourceBytes); Assert.Contains("source-truncated-during-read", plan.Manifest.Sources[0].Errors);
        Assert.True(plan.Manifest.Sources[0].TruncatedDuringRead);
    }
    [Fact] public void CopySizeConcurrencyAndFiltersAreCheckedBeforeResponse()
    {
        Put("log_test.log", "test"); var (_, s, r) = Setup();
        using var first = s.Prepare(_owner, r); using var second = s.Prepare(_owner, r);
        Assert.Equal(429, Assert.Throws<LogManagerException>(() => s.Prepare(_owner, r)).Status);
        first.Dispose(); using var retry = s.Prepare(_owner, r);
        Assert.Equal(400, Assert.Throws<LogManagerException>(() => s.Prepare(_owner, new() { FileIds = r.FileIds, Filters = new() { FromUtc = DateTimeOffset.UtcNow, UntilUtc = DateTimeOffset.UtcNow.AddDays(-1) } })).Status);
    }
    [Fact] public void CopyRejectsOversizedFileWithoutReadingContent()
    {
        using (var file = File.Create(Path.Combine(_root, "log_big.log"))) file.SetLength(Limits.CopyBytes + 1L);
        var (_, s, r) = Setup("text"); Assert.Equal(413, Assert.Throws<LogManagerException>(() => s.Prepare(_owner, r)).Status);
    }
    [Fact] public async Task CancelledAndBrokenDestinationDoNotPretendSuccessAndReleaseTheLease()
    {
        Put("log_test.log", "test"); var (_, s, r) = Setup();
        using (var plan = s.Prepare(_owner, r))
        {
            using var cts = new CancellationTokenSource(); cts.Cancel(); using var output = new MemoryStream();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => s.WriteAsync(plan, output, cts.Token));
        }
        using var next = s.Prepare(_owner, r);
        await Assert.ThrowsAsync<IOException>(() => s.WriteAsync(next, new BrokenStream(), default));
    }
    [Fact] public async Task OutputAdapterEnforcesActualByteLimit()
    {
        using var output = new MemoryStream(); using var bounded = new BoundedOutput(output, 4, default);
        await bounded.WriteAsync(new byte[4]); await Assert.ThrowsAsync<IOException>(() => bounded.WriteAsync(new byte[1]).AsTask()); Assert.Equal(4, output.Length);
    }
    private sealed class Clock : TimeProvider { public DateTimeOffset Now = DateTimeOffset.UtcNow; public override DateTimeOffset GetUtcNow() => Now; }
    private sealed class BrokenStream : MemoryStream { public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default) => throw new IOException("synthetic-output-failure"); }
}
