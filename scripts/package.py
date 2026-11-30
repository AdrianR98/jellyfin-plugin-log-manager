"""Package only the plugin assembly and notices; MD5 is required by Jellyfin's catalog."""
from pathlib import Path
import datetime, hashlib, json, zipfile
root=Path(__file__).resolve().parents[1]
guid='6577b3b3-0a8d-42c0-88c5-e38ae3b23974';version='0.1.0.0';tag='v0.1.0'
out=root/'work/release-010';out.mkdir(parents=True,exist_ok=True)
name='Jellyfin.Plugin.LogManager-0.1.0.zip';package=out/name
metadata={'name':'Jellyfin Log Manager','guid':guid,'version':version,'targetAbi':'10.11.11.0','assembly':'Jellyfin.Plugin.LogManager.dll','license':'GPL-3.0-only'}
files={'Jellyfin.Plugin.LogManager.dll':(root/'src/Jellyfin.Plugin.LogManager/bin/Release/net9.0/Jellyfin.Plugin.LogManager.dll').read_bytes(),'LICENSE':(root/'LICENSE').read_bytes(),'THIRD-PARTY-NOTICES.md':(root/'THIRD-PARTY-NOTICES.md').read_bytes(),'package-manifest.json':(json.dumps(metadata,indent=2)+'\n').encode()}
with zipfile.ZipFile(package,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=9) as archive:
    for path,data in files.items():
        info=zipfile.ZipInfo(path,date_time=(2026,11,30,0,0,0));info.compress_type=zipfile.ZIP_DEFLATED;archive.writestr(info,data)
data=package.read_bytes();md5=hashlib.md5(data).hexdigest();sha256=hashlib.sha256(data).hexdigest()
for algorithm,value in [('sha256',sha256),('md5',md5)]: (out/(name+'.'+algorithm)).write_text(value+'  '+name+'\n',encoding='ascii')
timestamp=datetime.datetime.now(datetime.timezone.utc).strftime('%Y-%m-%dT%H:%M:%SZ')
manifest=[{'category':'General','guid':guid,'name':'Jellyfin Log Manager','description':'Administrator-only native dashboard for selecting, filtering, copying and exporting complete Jellyfin and FFmpeg logs. Original files remain read-only.','overview':'Batch log selection, combined copy and bounded streaming ZIP export.','owner':'AdrianR98','versions':[{'version':version,'changelog':'Initial release: native EN/DE dashboard; checkbox selection, latest 5/10/20, filename/type/modification-time filters, sizes, combined copy with HTTP fallback, bounded ZIP export and per-file completeness manifest. Administrator authorization and handle-validated access. No Diagnostic Sessions or anonymization yet.','targetAbi':'10.11.11.0','sourceUrl':'https://github.com/AdrianR98/jellyfin-plugin-log-manager/releases/download/'+tag+'/'+name,'checksum':md5,'timestamp':timestamp}]}]
(root/'manifest.json').write_text(json.dumps(manifest,indent=2)+'\n',encoding='utf-8')
(out/'checksums.json').write_text(json.dumps({'file':name,'sha256':sha256,'md5':md5},indent=2)+'\n')
print(json.dumps({'file':name,'sha256':sha256,'md5':md5,'entries':list(files)}))
