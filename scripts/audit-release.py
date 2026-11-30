"""Pre-publication checks. Prints only file labels and finding codes, never matched secrets."""
from pathlib import Path
import hashlib,json,re,subprocess,zipfile
root=Path(__file__).resolve().parents[1]
def git(*args,input=None):return subprocess.check_output(['git',*args],cwd=root,input=input)
paths=git('ls-files','--cached','--others','--exclude-standard','-z').decode().split('\0');paths=[p for p in paths if p]
issues=[];secrets=[]
private=root/'.local/runtime.private.json'
if private.exists():
    plan=json.loads(private.read_text())
    secrets=[str(plan[k]) for k in ['token','password','userId','serverId'] if plan.get(k)]
patterns=[('credential-pattern',re.compile(r'(?:gh[pousr]_[A-Za-z0-9]{25,}|github_pat_[A-Za-z0-9_]{30,}|-----BEGIN (?:RSA |OPENSSH )?PRIVATE KEY)')),
          ('private-local-path',re.compile(r'C:[\\/]+Users[\\/]|/Users/[A-Za-z0-9_.-]+/|/home/[A-Za-z0-9_.-]+/',re.I))]
def scan(label,data):
    texts=[data.decode('utf-8','ignore'),data.decode('utf-16-le','ignore')]
    for text in texts:
        for code,pattern in patterns:
            if pattern.search(text):issues.append({'file':label,'code':code})
        if any(secret in text for secret in secrets):issues.append({'file':label,'code':'private-lab-value'})
for name in paths:
    path=root/name;data=path.read_bytes();scan(name,data)
    assert not name.startswith(('.local/','work/','.research/','.github/workflows/'))
    if path.suffix=='.json':json.loads(data)
    if path.suffix=='.md':
        for link in re.findall(r'\]\(([^)]+)\)',data.decode('utf-8-sig')):
            if not re.match(r'[a-z]+://',link) and not (path.parent/link.split('#')[0]).exists():issues.append({'file':name,'code':'missing-local-link'})
objects=git('rev-list','--objects','--all')
metadata=git('cat-file','--batch-check=%(objectname) %(objecttype) %(objectsize) %(rest)',input=objects).decode().splitlines();blobs=0
for line in metadata:
    parts=line.split(' ',3)
    if len(parts)>2 and parts[1]=='blob':
        blobs+=1;scan('history/'+(parts[3] if len(parts)>3 else parts[0]),git('cat-file','blob',parts[0]))
authors=git('log','--all','--format=%ae%n%ce').decode().splitlines()
if any(not address.endswith('@users.noreply.github.com') for address in authors):issues.append({'file':'commit-metadata','code':'non-noreply-email-review'})
package=root/'work/release-010/Jellyfin.Plugin.LogManager-0.1.0.zip'
with zipfile.ZipFile(package) as archive:
    expected={'Jellyfin.Plugin.LogManager.dll','LICENSE','THIRD-PARTY-NOTICES.md','package-manifest.json'}
    assert set(archive.namelist())==expected and archive.testzip() is None
    for name in archive.namelist():scan('package/'+name,archive.read(name))
manifest=json.loads((root/'manifest.json').read_text())[0];data=package.read_bytes()
assert hashlib.md5(data).hexdigest()==manifest['versions'][0]['checksum']
ignored=git('ls-files','--others','--ignored','--exclude-standard','-z').decode().split('\0')
result={'trackedAndCandidateFiles':len(paths),'historicalBlobs':blobs,'commitEmails':'github-noreply','ignoredLocalFilesExcluded':len([p for p in ignored if p]),'packageEntries':4,'md5MatchesManifest':True,'sha256':hashlib.sha256(data).hexdigest(),'findings':issues,'note':'Pattern and known-lab-value scan plus manual source/package/screenshot review; not a claim that arbitrary future log text is sanitized.'}
(root/'work/security-audit.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result))
if issues:raise SystemExit(1)
