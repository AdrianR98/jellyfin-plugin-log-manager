// SPDX-License-Identifier: GPL-3.0-only
using System.Security.Cryptography;
using MediaBrowser.Common.Configuration;

namespace Jellyfin.Plugin.LogManager;

internal sealed record CatalogEntry(LogFileDto Dto, string Identity);
public sealed class LogFileCatalog
{
    internal readonly string Root;
    private readonly object _gate = new();
    private readonly Dictionary<Guid, OwnerCatalog> _owners = [];
    private readonly TimeProvider _clock;
    private sealed record OwnerCatalog(Dictionary<string, CatalogEntry> Entries, DateTime Expires);
    public LogFileCatalog(IApplicationPaths paths) : this(paths.LogDirectoryPath, TimeProvider.System) { }
    internal LogFileCatalog(string root, TimeProvider? clock = null) { Root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root)); _clock = clock ?? TimeProvider.System; }
    internal Limits CurrentLimits => Plugin.Instance?.Configuration.Snapshot() ?? new();
    internal CatalogResult List(Guid owner)
    {
        if (owner == Guid.Empty) throw new LogManagerException("user-identity-required", 403);
        lock (_gate)
        {
            var now = _clock.GetUtcNow().UtcDateTime;
            foreach (var key in _owners.Where(x => x.Value.Expires <= now).Select(x => x.Key).ToArray()) _owners.Remove(key);
            if (!_owners.ContainsKey(owner) && _owners.Count >= 16) throw new LogManagerException("catalog-busy", 429);
            var previous = _owners.GetValueOrDefault(owner);
            var files = new List<CatalogEntry>(); var unavailable = 0; var limited = false;
            try
            {
                // Bound metadata as well as content. Do not recurse or silently return an empty list on IO failure.
                var names = Directory.EnumerateFiles(Root).Select(Path.GetFileName).Where(n => n is not null &&
                    (n.EndsWith(".log", StringComparison.OrdinalIgnoreCase) || n.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))).Take(Limits.CatalogFiles + 1).Cast<string>().ToArray();
                if (names.Length > Limits.CatalogFiles) { limited = true; names = names[..Limits.CatalogFiles]; }
                var ambiguous = names.GroupBy(n => n, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).SelectMany(g => g).ToHashSet(StringComparer.Ordinal);
                foreach (var name in names)
                {
                    if (!SafeLogFile.ValidName(name) || ambiguous.Contains(name)) { unavailable++; continue; }
                    try
                    {
                        using var file = SafeLogFile.Open(Root, name, out var state);
                        var old = previous?.Entries.Values.FirstOrDefault(x => x.Dto.Name == name && x.Identity == state.Identity);
                        var id = old?.Dto.Id ?? Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
                        files.Add(new(new(id, name, state.Length, state.CreatedUtc, state.ModifiedUtc, Classify(name)), state.Identity));
                    }
                    catch (Exception e) when (e is IOException or UnauthorizedAccessException or LogManagerException) { unavailable++; }
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { throw new LogManagerException("log-directory-unavailable", 503); }
            var sorted = files.OrderByDescending(x => x.Dto.ModifiedUtc).ThenByDescending(x => x.Dto.CreatedUtc).ThenBy(x => x.Dto.Name, StringComparer.Ordinal).ToArray();
            var expires = now.AddMinutes(10);
            _owners[owner] = new(sorted.ToDictionary(x => x.Dto.Id), expires);
            return new(sorted.Select(x => x.Dto).ToArray(), unavailable, limited, expires, CurrentLimits);
        }
    }
    internal CatalogEntry[] Resolve(Guid owner, string[] ids)
    {
        if (ids is null || ids.Length == 0 || ids.Length > CurrentLimits.MaxFiles || ids.Any(x => x is null || x.Length != 48) || ids.Distinct(StringComparer.Ordinal).Count() != ids.Length)
            throw new LogManagerException("invalid-selection", 400);
        lock (_gate)
        {
            if (!_owners.TryGetValue(owner, out var catalog) || catalog.Expires <= _clock.GetUtcNow().UtcDateTime) throw new LogManagerException("catalog-expired-reload");
            var found = ids.Select(id => catalog.Entries.GetValueOrDefault(id) ?? throw new LogManagerException("file-reference-unavailable")).ToArray();
            return found.OrderByDescending(x => x.Dto.ModifiedUtc).ThenByDescending(x => x.Dto.CreatedUtc).ThenBy(x => x.Dto.Name, StringComparer.Ordinal).ToArray();
        }
    }
    internal static string Classify(string name) => name.StartsWith("FFmpeg.DirectStream", StringComparison.OrdinalIgnoreCase) ? "directstream" :
        name.StartsWith("FFmpeg.Transcode", StringComparison.OrdinalIgnoreCase) ? "transcode" :
        name.StartsWith("log_", StringComparison.OrdinalIgnoreCase) || name.StartsWith("jellyfin", StringComparison.OrdinalIgnoreCase) ? "server" :
        name.StartsWith("FFmpeg", StringComparison.OrdinalIgnoreCase) ? "other" : "unknown";
}
