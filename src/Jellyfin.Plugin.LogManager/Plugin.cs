// SPDX-License-Identifier: GPL-3.0-only
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Plugins;
using Microsoft.Extensions.DependencyInjection;

namespace Jellyfin.Plugin.LogManager;

public sealed class Plugin : BasePlugin<PluginConfiguration>, IHasWebPages
{
    public const string PluginGuid = "6577b3b3-0a8d-42c0-88c5-e38ae3b23974";
    public Plugin(IApplicationPaths paths, IXmlSerializer serializer) : base(paths, serializer) => Instance = this;
    internal static Plugin? Instance { get; private set; }
    public override string Name => "Jellyfin Log Manager";
    public override Guid Id => new(PluginGuid);
    public override string Description => "Administrator-only selection, combined copy and streaming ZIP export of Jellyfin and FFmpeg logs.";
    public IEnumerable<PluginPageInfo> GetPages() => [new()
    {
        Name = "logmanager_" + Version.ToString().Replace('.', '_'), DisplayName = "Jellyfin Log Manager", EnableInMainMenu = true,
        MenuSection = "server", MenuIcon = "description",
        EmbeddedResourcePath = "Jellyfin.Plugin.LogManager.Web.configPage.html"
    }];
    public override void UpdateConfiguration(BasePluginConfiguration configuration)
    {
        if (configuration is not PluginConfiguration c || c.MaxFilesPerExport is < 1 or > 256 ||
            c.MaxExportMiB is < 1 or > 4096 || c.MaxConcurrentExports is < 1 or > 4 || c.ExportTimeoutSeconds is < 10 or > 600)
            throw new ArgumentException("invalid-log-manager-limits");
        base.UpdateConfiguration(configuration);
    }
}

public sealed class PluginConfiguration : BasePluginConfiguration
{
    public int MaxFilesPerExport { get; set; } = 128;
    public int MaxExportMiB { get; set; } = 512;
    public int MaxConcurrentExports { get; set; } = 2;
    public int ExportTimeoutSeconds { get; set; } = 120;
    internal Limits Snapshot() => new(Math.Clamp(MaxFilesPerExport, 1, 256), Math.Clamp(MaxExportMiB, 1, 4096) * 1048576L,
        Math.Clamp(MaxConcurrentExports, 1, 4), Math.Clamp(ExportTimeoutSeconds, 10, 600));
}

public sealed class ServiceRegistrator : IPluginServiceRegistrator
{
    public void RegisterServices(IServiceCollection services, IServerApplicationHost applicationHost)
    {
        services.AddSingleton<LogFileCatalog>();
        services.AddSingleton<ExportService>();
    }
}
