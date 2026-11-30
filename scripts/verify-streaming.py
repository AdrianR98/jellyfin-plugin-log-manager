"""Bounded streaming and byte integrity check in the already-running own Windows lab."""
import ctypes, hashlib, json, os, threading, time, urllib.request, zipfile
from pathlib import Path
from importlib.machinery import SourceFileLoader
lab=SourceFileLoader('jlm_lab',str(Path(__file__).with_name('verify-runtime.py'))).load_module()
plan=json.loads(lab.STATE.read_text());run=Path(plan['run']).resolve();assert run.is_relative_to((lab.ROOT/'.local').resolve())
lab.login(plan)

class Memory(ctypes.Structure):
    _fields_=[('cb',ctypes.c_ulong),('faults',ctypes.c_ulong)]+[(key,ctypes.c_size_t) for key in ['peakWorking','working','peakPaged','paged','peakNonPaged','nonPaged','pagefile','peakPagefile','private']]
kernel=ctypes.WinDLL('kernel32',use_last_error=True);psapi=ctypes.WinDLL('psapi',use_last_error=True)
kernel.OpenProcess.restype=ctypes.c_void_p;kernel.OpenProcess.argtypes=[ctypes.c_ulong,ctypes.c_int,ctypes.c_ulong]
psapi.GetProcessMemoryInfo.argtypes=[ctypes.c_void_p,ctypes.POINTER(Memory),ctypes.c_ulong]
kernel.CloseHandle.argtypes=[ctypes.c_void_p]
handle=kernel.OpenProcess(0x410,False,plan['pid']);assert handle
def private():
    m=Memory();m.cb=ctypes.sizeof(m);assert psapi.GetProcessMemoryInfo(handle,ctypes.byref(m),m.cb);return m.private

block=os.urandom(65536);size=128*1048576;expected=hashlib.sha256()
source=run/'logs/FFmpeg.Transcode_synthetic-limit-large.log'
with source.open('wb') as output:
    for _ in range(size//len(block)):output.write(block);expected.update(block)
small=run/'logs/log_synthetic-limit-medium.log'
with small.open('wb') as output:
    for _ in range(16*1048576//len(block)):output.write(block)
listing=lab.req(plan,'/LogManager/Files');entry=next(x for x in listing['files'] if x['name']==source.name)
lab.req(plan,'/LogManager/Exports',{'fileIds':[entry['id']],'format':'text'},expected=413)
baseline=private();samples=[baseline];stop=threading.Event()
def monitor():
    while not stop.wait(.02):samples.append(private())
thread=threading.Thread(target=monitor);thread.start()
archive=run/'streaming-large.private.zip';total=0
try:
    data=json.dumps({'fileIds':[entry['id']],'format':'zip'}).encode()
    request=urllib.request.Request(plan['base']+'/LogManager/Exports',headers={'X-Emby-Token':plan['token'],'Content-Type':'application/json'},data=data)
    with urllib.request.urlopen(request,timeout=150) as response,archive.open('wb') as output:
        while chunk:=response.read(65536):output.write(chunk);total+=len(chunk)
finally:stop.set();thread.join();kernel.CloseHandle(handle)
with zipfile.ZipFile(archive) as z:
    manifest=json.loads(z.read('export-manifest.json'));record=manifest['sources'][0];actual=hashlib.sha256()
    with z.open(record['archiveEntry']) as data:
        while chunk:=data.read(65536):actual.update(chunk)
    assert record['exportedBytes']==size and actual.hexdigest()==expected.hexdigest()==record['sha256']
increase=max(samples)-baseline
assert increase < 80*1048576, ('Unexpected working allocation growth',increase)
result={'sourceMiB':128,'archiveBytes':total,'serverPrivateBytesIncrease':increase,'samplingMs':20,'sha256Matches':True,'textSizeLimit413':True,'note':'Observed process allocation delta, not a formal universal memory ceiling.'}
(lab.ROOT/'work/streaming-evidence.json').write_text(json.dumps(result,indent=2));print(json.dumps(result))
