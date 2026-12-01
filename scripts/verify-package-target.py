"""Focused negative packaging regression; restores the local build DLL in finally."""
from pathlib import Path
import os, subprocess, sys, tempfile

root = Path(__file__).resolve().parents[1]
dll = root / 'src/Jellyfin.Plugin.LogManager/bin/Release/net9.0/Jellyfin.Plugin.LogManager.dll'
original, stamp = dll.read_bytes(), dll.stat()
wrong_platform = root / 'src/Jellyfin.Plugin.LogManager/bin/Release/net10.0/Jellyfin.Plugin.LogManager.dll'
old = next(p for p in (root / '.local').rglob(dll.name) if '0.1.0.0' in str(p))
try:
    for label, candidate in [('wrong-platform', wrong_platform), ('old-assembly-version', old)]:
        dll.write_bytes(candidate.read_bytes())
        with tempfile.TemporaryDirectory(dir=root / 'work') as folder:
            result = subprocess.run([sys.executable, str(root / 'scripts/package-target.py'), '--platform', '10', '--output', folder], capture_output=True, text=True)
            assert result.returncode != 0 and 'does not match requested target' in result.stderr
            assert not list(Path(folder).glob('*.zip'))
        print(label + ': rejected before ZIP creation')
finally:
    dll.write_bytes(original)
    os.utime(dll, ns=(stamp.st_atime_ns, stamp.st_mtime_ns))
