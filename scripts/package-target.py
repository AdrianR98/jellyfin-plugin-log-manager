"""Prepare an unpublished platform package; never changes the public catalog."""
from pathlib import Path
import argparse,hashlib,json,zipfile,subprocess
root=Path(__file__).resolve().parents[1]
parser=argparse.ArgumentParser();parser.add_argument('--platform',choices=['10','12'],required=True);parser.add_argument('--output',type=Path,default=root/'work/packages-011');args=parser.parse_args()
version='0.1.1.1' if args.platform=='12' else '0.1.1.0';server='12.4.0' if args.platform=='12' else '10.11.11';framework='net10.0' if args.platform=='12' else 'net9.0'
out=args.output.resolve();out.mkdir(parents=True,exist_ok=True);name='Jellyfin.Plugin.LogManager-0.1.1-jellyfin-'+server+'.zip';package=out/name
if package.exists():raise SystemExit('Package already exists; no overwrite performed')
dll=root/'src/Jellyfin.Plugin.LogManager/bin/Release'/framework/'Jellyfin.Plugin.LogManager.dll'
if not dll.is_file():raise SystemExit('Missing target DLL; build Release first')
check=subprocess.run(['dotnet','run','--project',str(root/'scripts/AssemblyMetadata'),'--configuration','Release','--',str(dll)],capture_output=True,text=True,cwd=root)
if check.returncode:raise SystemExit('Assembly metadata inspection failed')
actual=json.loads(check.stdout.strip().splitlines()[-1])
expected={'name':'Jellyfin.Plugin.LogManager','version':version,'framework':'.NETCoreApp,Version=v'+('10.0' if args.platform=='12' else '9.0')}
if actual!=expected:raise SystemExit('Assembly name, version or framework does not match requested target')
inputs=[root/'Directory.Build.props']+[p for p in (root/'src/Jellyfin.Plugin.LogManager').rglob('*') if p.suffix in {'.cs','.html','.csproj'} and not {'obj','bin'}.intersection(p.parts)]
if any(p.stat().st_mtime>dll.stat().st_mtime for p in inputs):raise SystemExit('Stale DLL; rebuild Release first')
if any(p.name!=dll.name for p in dll.parent.glob('*.dll')):raise SystemExit('Unexpected dependency DLL')
metadata={'name':'Jellyfin Log Manager','guid':'6577b3b3-0a8d-42c0-88c5-e38ae3b23974','version':version,'targetAbi':server+'.0','assembly':dll.name,'license':'GPL-3.0-only','dllSHA256':hashlib.sha256(dll.read_bytes()).hexdigest()}
native={k:metadata[k] for k in ['name','guid','version','targetAbi']};native.update(status='Active',imagePath='log-manager.png')
files={dll.name:dll.read_bytes(),'LICENSE':(root/'LICENSE').read_bytes(),'THIRD-PARTY-NOTICES.md':(root/'THIRD-PARTY-NOTICES.md').read_bytes(),'package-manifest.json':(json.dumps(metadata,indent=2)+'\n').encode(),'meta.json':(json.dumps(native,indent=2)+'\n').encode(),'log-manager.png':(root/'assets/log-manager.png').read_bytes()}
with zipfile.ZipFile(package,'x',compression=zipfile.ZIP_DEFLATED,compresslevel=9) as archive:
 for path,data in files.items():
  info=zipfile.ZipInfo(path,date_time=(2026,12,1,0,0,0));info.compress_type=zipfile.ZIP_DEFLATED;archive.writestr(info,data)
with zipfile.ZipFile(package) as archive:assert set(archive.namelist())==set(files) and archive.testzip() is None
data=package.read_bytes();sha256=hashlib.sha256(data).hexdigest();md5=hashlib.md5(data).hexdigest()
for algorithm,value in [('sha256',sha256),('md5',md5)]:Path(str(package)+'.'+algorithm).write_text(value+'  '+name+'\n',encoding='ascii')
result={'file':name,'version':version,'targetAbi':server+'.0','sha256':sha256,'md5':md5,'entries':list(files),'dllSHA256':metadata['dllSHA256']};(out/('checksums-'+args.platform+'.json')).write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result))
