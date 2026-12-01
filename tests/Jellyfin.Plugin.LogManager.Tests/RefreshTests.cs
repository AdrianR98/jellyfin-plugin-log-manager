// SPDX-License-Identifier: GPL-3.0-only
using System.Text;
using Xunit;

namespace Jellyfin.Plugin.LogManager.Tests;

public sealed class RefreshTests : IDisposable
{
    private readonly string _root=Path.Combine(Path.GetTempPath(),"jlm-refresh-"+Guid.NewGuid().ToString("N"));
    private readonly Guid _owner=Guid.NewGuid();
    public RefreshTests()=>Directory.CreateDirectory(_root);
    public void Dispose()=>Directory.Delete(_root,true);
    [Fact]public void RefreshRetainsIdentityUpdatesMetadataAndDropsRemovedReferences()
    {
        var path=Path.Combine(_root,"log_first.log");File.WriteAllText(path,"first");var catalog=new LogFileCatalog(_root);var first=Assert.Single(catalog.List(_owner).Files);
        File.AppendAllText(path," appended");File.SetLastWriteTimeUtc(path,DateTime.UtcNow.AddSeconds(1));File.WriteAllText(Path.Combine(_root,"log_new.log"),"new");
        var updated=catalog.List(_owner);var retained=Assert.Single(updated.Files,f=>f.Name=="log_first.log");Assert.Equal(first.Id,retained.Id);Assert.True(retained.Size>first.Size);Assert.True(retained.ModifiedUtc>first.ModifiedUtc);
        Assert.NotEqual(first.Id,Assert.Single(updated.Files,f=>f.Name=="log_new.log").Id);
        File.Delete(path);Assert.DoesNotContain(catalog.List(_owner).Files,f=>f.Id==first.Id);Assert.Throws<LogManagerException>(()=>catalog.Resolve(_owner,[first.Id]));
    }
    [Fact]public async Task RefreshCannotExpandPreparedExportOrItsByteSnapshot()
    {
        var path=Path.Combine(_root,"log_first.log");File.WriteAllText(path,"first",new UTF8Encoding(false));var catalog=new LogFileCatalog(_root);var id=Assert.Single(catalog.List(_owner).Files).Id;var service=new ExportService(catalog);
        using var plan=service.Prepare(_owner,new(){FileIds=[id],Format="text"});File.AppendAllText(path," appended");File.WriteAllText(Path.Combine(_root,"log_new.log"),"new");catalog.List(_owner);
        using var output=new MemoryStream();await service.WriteAsync(plan,output,default);var source=Assert.Single(plan.Manifest.Sources);Assert.Equal("log_first.log",source.SourceName);Assert.Equal(5,source.ExportedBytes);Assert.DoesNotContain("log_new.log",Encoding.UTF8.GetString(output.ToArray()));
    }
}
