import json
from pathlib import Path

detect = json.loads(Path('.graphify_detect.json').read_text())


def is_junk(p):
    norm = p.replace('\\', '/').lower()
    junk_markers = [
        '/obj/', '/bin/', '/lp/', 'graphify-out/',
        'filelistabsolute.txt', 'staticwebassets',
        'r.txt', 'public.txt', 'proguard.txt', 'baseline-prof.txt',
        'designtime/', '/jl/', 'versionedparcelable', 'profileinstaller',
        'startup-runtime', 'tracing', 'licenses.txt',
    ]
    return any(m in norm for m in junk_markers)


for ftype, files in detect['files'].items():
    if not files:
        continue
    junk = [f for f in files if is_junk(f)]
    kept = [f for f in files if not is_junk(f)]
    print(f'=== {ftype}: {len(files)} total, {len(junk)} junk, {len(kept)} kept ===')
    # show kept file extensions
    from collections import Counter
    ext = Counter(Path(f).suffix.lower() for f in kept)
    print(f'  kept exts: {dict(ext)}')
    # show a few junk examples
    if junk:
        print(f'  junk sample: {junk[0]}')

# Save filtered detect
new_files = {}
for ftype, files in detect['files'].items():
    new_files[ftype] = [f for f in files if not is_junk(f)]
detect['files'] = new_files
detect['total_files'] = sum(len(v) for v in new_files.values())
Path('.graphify_detect.json').write_text(json.dumps(detect, indent=2))
print()
print(f'FILTERED detect saved: {detect["total_files"]} total files')
for k, v in new_files.items():
    if v:
        print(f'  {k}: {len(v)}')
