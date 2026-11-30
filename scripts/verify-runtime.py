"""Own disposable Jellyfin lab only. Credentials and raw responses stay under ignored .local/.

Usage: python scripts/verify-runtime.py start --server <extracted Jellyfin 10.11.11 directory>
       python scripts/verify-runtime.py api|stop|restart|catalog
"""
from pathlib import Path
import argparse, hashlib, io, json, os, secrets, shutil, socket, subprocess, time, urllib.request, urllib.error, urllib.parse, zipfile

ROOT = Path(__file__).resolve().parents[1]
STATE = ROOT / '.local/runtime.private.json'
GUID = '6577b3b3-0a8d-42c0-88c5-e38ae3b23974'
CATALOG = 'https://raw.githubusercontent.com/AdrianR98/jellyfin-plugin-log-manager/main/manifest.json'

def save(plan):
    STATE.parent.mkdir(exist_ok=True)
    STATE.write_text(json.dumps(plan, indent=2), encoding='utf-8')

def req(plan, route, body=None, auth=True, method=None, expected=200, raw=False):
    headers = {'Authorization': 'MediaBrowser Client="Log Manager laboratory", Device="Disposable lab", DeviceId="synthetic-log-manager-lab", Version="0.1.0"'}
    if auth and plan.get('token'): headers['X-Emby-Token'] = plan['token']
    if body is not None: headers['Content-Type'] = 'application/json'
    request = urllib.request.Request(plan['base'] + route, headers=headers, data=None if body is None else json.dumps(body).encode(), method=method)
    try:
        with urllib.request.urlopen(request, timeout=45) as response:
            data=response.read(); status=response.status
    except urllib.error.HTTPError as error: status=error.code; data=error.read()
    if isinstance(expected,int):expected=[expected]
    assert status in expected, (route.split('?')[0], status)
    return data if raw else json.loads(data) if data else None

def login(plan):
    result=req(plan, '/Users/AuthenticateByName', {'Username':'Log Manager Lab Admin','Pw':plan['password']}, auth=False)
    plan['token']=result['AccessToken'];plan['userId']=result['User']['Id'];save(plan)

def start(plan):
    run=Path(plan['run']); server=Path(plan['server'])
    assert run.resolve().is_relative_to((ROOT/'.local').resolve())
    with socket.socket() as probe:probe.bind(('127.0.0.1',plan['port']))
    process=subprocess.Popen([str(server/'jellyfin.exe'),'--datadir',str(run/'data'),'--configdir',str(run/'config'),'--cachedir',str(run/'cache'),'--logdir',str(run/'logs'),'--webdir',str(server/'jellyfin-web'),'--ffmpeg',str(server/'ffmpeg.exe'),'--nonetchange'],stdout=(run/'stdout.private.log').open('ab'),stderr=(run/'stderr.private.log').open('ab'),creationflags=subprocess.CREATE_NO_WINDOW if os.name=='nt' else 0)
    plan['pid']=process.pid;save(plan)
    for _ in range(100):
        if process.poll() is not None:raise RuntimeError('Own lab process exited; inspect ignored logs')
        try:
            info=req(plan,'/System/Info/Public',auth=False)
            assert info['Version']=='10.11.11'
            if plan.get('serverId'):assert info['Id']==plan['serverId']
            plan['serverId']=info['Id'];save(plan);return
        except (OSError,urllib.error.URLError):time.sleep(.25)
        except AssertionError as error:
            if error.args and error.args[0] == ('/System/Info/Public',503):time.sleep(.25)
            else:raise
    process.terminate();raise RuntimeError('Own lab startup timed out')

def stop(plan):
    info=req(plan,'/System/Info/Public',auth=False);assert info['Id']==plan['serverId']
    req(plan,'/System/Shutdown',body={},expected=[200,204])
    for _ in range(100):
        with socket.socket() as probe:
            if probe.connect_ex(('127.0.0.1',plan['port']))!=0:return
        time.sleep(.1)
    raise RuntimeError('Own lab did not shut down; no unrelated process was terminated')

def initialise(server):
    assert (server/'jellyfin.exe').is_file() and (server/'jellyfin-web/index.html').is_file()
    run=ROOT/'.local'/('m1-'+secrets.token_hex(4));run.mkdir(parents=True)
    for name in ['data','config','cache','logs']: (run/name).mkdir()
    plan={'run':str(run),'server':str(server),'port':18983,'base':'http://127.0.0.1:18983/jlm-lab','browserBase':'http://jlm.test:18983/jlm-lab','password':secrets.token_urlsafe(24)}
    (run/'config/network.xml').write_text('<NetworkConfiguration><BaseUrl>/jlm-lab</BaseUrl><EnableHttps>false</EnableHttps><InternalHttpPort>18983</InternalHttpPort><PublicHttpPort>18983</PublicHttpPort><EnableIPv4>true</EnableIPv4><EnableIPv6>false</EnableIPv6><EnableRemoteAccess>false</EnableRemoteAccess><AutoDiscovery>false</AutoDiscovery><LocalNetworkAddresses><string>127.0.0.1</string></LocalNetworkAddresses></NetworkConfiguration>')
    plugin=run/'data/plugins/LogManager_0.1.0.0';plugin.mkdir(parents=True)
    shutil.copy2(ROOT/'src/Jellyfin.Plugin.LogManager/bin/Release/net9.0/Jellyfin.Plugin.LogManager.dll',plugin)
    start(plan)
    finish_initialise(plan)

def finish_initialise(plan):
    run=Path(plan['run'])
    info=req(plan,'/System/Info/Public',auth=False);assert info['Version']=='10.11.11';plan['serverId']=info['Id'];save(plan)
    req(plan,'/Startup/User',auth=False)
    req(plan,'/Startup/User',{'Name':'Log Manager Lab Admin','Password':plan['password']},auth=False,expected=[200,204])
    req(plan,'/Startup/Configuration',{'ServerName':'Log Manager isolated M1','UICulture':'en-US','MetadataCountryCode':'US','PreferredMetadataLanguage':'en'},auth=False,expected=[200,204])
    req(plan,'/Startup/RemoteAccess',{'EnableRemoteAccess':False,'EnableAutomaticPortMapping':False},auth=False,expected=[200,204])
    req(plan,'/Startup/Complete',{},auth=False,expected=[200,204]);login(plan)
    # Only synthetic fixtures are created. Real lab server logs remain in ignored storage.
    for n in range(25):
        name=('FFmpeg.Transcode' if n%3==0 else 'FFmpeg.DirectStream' if n%3==1 else 'log')+f'_synthetic-{n:02d}.log'
        path=run/'logs'/name;path.write_text(f'Synthetic log {n}\n[DBG] debug retained\n[ERR] synthetic exception\n  at Synthetic.Run()\n',encoding='utf-8')
        stamp=time.time()-n*60-60;os.utime(path,(stamp,stamp))
    save(plan);print(json.dumps({'started':True,'server':'10.11.11','port':plan['port'],'basePath':'/jlm-lab','fixtures':25}))

def check_api(plan):
    login(plan)
    plugins=req(plan,'/Plugins');assert any(x['Id'].replace('-','')==GUID.replace('-','') and x['Status']=='Active' for x in plugins)
    pages=req(plan,'/web/ConfigurationPages');assert any(x['Name']=='logmanager_0_1_0_0' and x['EnableInMainMenu'] for x in pages)
    req(plan,'/LogManager/Files',auth=False,expected=401)
    req(plan,'/LogManager/Exports',{'fileIds':[],'format':'zip'},auth=False,expected=401)
    password=secrets.token_urlsafe(20)
    viewer=req(plan,'/Users/New',{'Name':'Synthetic non-admin '+secrets.token_hex(2),'Password':password})
    viewer_plan=dict(plan)
    viewer_login=req(plan,'/Users/AuthenticateByName',{'Username':viewer['Name'],'Pw':password},auth=False)
    viewer_plan['token']=viewer_login['AccessToken']
    req(viewer_plan,'/LogManager/Files',expected=403);req(viewer_plan,'/LogManager/Exports',{'fileIds':[],'format':'zip'},expected=403)
    listing=req(plan,'/LogManager/Files');(Path(plan['run'])/'listing.private.json').write_text(json.dumps(listing))
    # Native Jellyfin serializes API DTOs with PascalCase; plugin responses must intentionally choose a stable contract.
    assert 'files' in listing, 'Plugin API must expose camelCase consistently with its frontend'
    chosen=[x for x in listing['files'] if '_synthetic-' in x['name'] and 'synthetic-limit' not in x['name']][:3];assert len(chosen)==3
    originals={x['name']:(Path(plan['run'])/'logs'/x['name']).read_bytes() for x in chosen}
    body={'fileIds':[x['id'] for x in chosen],'format':'zip'}
    data=req(plan,'/LogManager/Exports',body,raw=True)
    with zipfile.ZipFile(io.BytesIO(data)) as archive:
        manifest=json.loads(archive.read('export-manifest.json'));assert manifest['sourceBytes']=='complete'
        for source in manifest['sources']:
            actual=archive.read(source['archiveEntry']);assert actual==originals[source['sourceName']];assert hashlib.sha256(actual).hexdigest()==source['sha256']
    text=req(plan,'/LogManager/Exports',dict(body,format='text'),raw=True).decode('utf-8');assert text.count('===== BEGIN LOG ')==3 and text.count('===== END LOG ')==3
    for name,value in originals.items():assert (Path(plan['run'])/'logs'/name).read_bytes()==value
    req(plan,'/LogManager/Exports',{'fileIds':['../secret.log'],'format':'zip'},expected=400)
    req(plan,'/LogManager/Exports',dict(body,format='unsupported'),expected=400)
    result={'server':'10.11.11','activePlugin':'0.1.0.0','nativeMenu':True,'basePath':True,'anonymousDenied':True,'nonAdminDenied':True,'zipHashAndRawBytes':True,'combinedTextBoundaries':True,'originalsUnchanged':True}
    (ROOT/'work').mkdir(exist_ok=True);(ROOT/'work/runtime-evidence.json').write_text(json.dumps(result,indent=2));print(json.dumps(result))

if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('action',choices=['start','setup','api','stop','restart','deploy','catalog']);parser.add_argument('--server',type=Path);args=parser.parse_args()
    if args.action=='start':initialise(args.server.resolve())
    else:
        plan=json.loads(STATE.read_text());assert Path(plan['run']).resolve().is_relative_to((ROOT/'.local').resolve())
        if args.action=='setup':finish_initialise(plan)
        elif args.action=='api':check_api(plan)
        elif args.action=='stop':login(plan);stop(plan);print('Own isolated instance stopped')
        elif args.action in ['restart','deploy']:
            login(plan);stop(plan)
            if args.action=='deploy':
                target=Path(plan['run'])/'data/plugins/LogManager_0.1.0.0/Jellyfin.Plugin.LogManager.dll'
                for n in range(40):
                    try:shutil.copy2(ROOT/'src/Jellyfin.Plugin.LogManager/bin/Release/net9.0/Jellyfin.Plugin.LogManager.dll',target);break
                    except PermissionError:time.sleep(.25)
                else:raise RuntimeError('Own plugin DLL still locked')
            start(plan);login(plan);print('Own isolated instance restarted')
        elif args.action=='catalog':
            login(plan);stop(plan)
            run=Path(plan['run']).resolve();backup=run/('catalog-backup-'+secrets.token_hex(4));backup.mkdir()
            for folder in (run/'data/plugins').iterdir():
                if folder.is_dir() and (folder/'Jellyfin.Plugin.LogManager.dll').is_file():
                    assert folder.resolve().is_relative_to(run) and backup.resolve().is_relative_to(run)
                    folder.rename(backup/folder.name)
            start(plan);login(plan)
            assert not any(x['Id'].replace('-','')==GUID.replace('-','') for x in req(plan,'/Plugins'))
            req(plan,'/LogManager/Files',expected=404)
            req(plan,'/Repositories',[{'Name':'Jellyfin Log Manager','Url':CATALOG,'Enabled':True}],expected=[200,204])
            package=req(plan,'/Packages/Jellyfin%20Log%20Manager?assemblyGuid='+GUID)
            version=package.get('versions',package.get('Versions'))[0];assert version.get('version',version.get('Version'))=='0.1.0.0'
            req(plan,'/Packages/Installed/Jellyfin%20Log%20Manager?'+urllib.parse.urlencode({'assemblyGuid':GUID,'repositoryUrl':CATALOG}),{},expected=[200,204])
            stop(plan);start(plan);login(plan)
            assert any(x['Id'].replace('-','')==GUID.replace('-','') and x['Version']=='0.1.0.0' and x['Status']=='Active' for x in req(plan,'/Plugins'))
            with urllib.request.urlopen(CATALOG,timeout=30) as response:public=json.load(response)[0]
            release=public['versions'][0]
            with urllib.request.urlopen(release['sourceUrl'],timeout=60) as response:data=response.read()
            expected=(ROOT/'work/release-010/Jellyfin.Plugin.LogManager-0.1.0.zip').read_bytes()
            assert data==expected and hashlib.md5(data).hexdigest()==release['checksum']
            with zipfile.ZipFile(io.BytesIO(data)) as archive:
                dll=archive.read('Jellyfin.Plugin.LogManager.dll')
                installed=list((run/'data/plugins').rglob('Jellyfin.Plugin.LogManager.dll'));assert len(installed)==1 and installed[0].read_bytes()==dll
            for suffix,algorithm in [('sha256',hashlib.sha256),('md5',hashlib.md5)]:
                with urllib.request.urlopen(release['sourceUrl']+'.'+suffix,timeout=30) as response:assert response.read().decode().split()[0]==algorithm(data).hexdigest()
            assert req(plan,'/LogManager/Files')['files']
            result={'publicNativeCatalogInstall':True,'pluginAbsentBeforeInstall':True,'activeAfterRestart':True,'server':'10.11.11','version':'0.1.0.0','targetAbi':release['targetAbi'],'anonymousPublicManifestAndAssets':True,'installedDllMatchesRelease':True,'md5':hashlib.md5(data).hexdigest(),'sha256':hashlib.sha256(data).hexdigest()}
            (ROOT/'work/catalog-evidence.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result))
