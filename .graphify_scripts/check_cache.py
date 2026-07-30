import json
from pathlib import Path

detect = json.loads(Path('.graphify_detect.json').read_text())
# Only semantic files: docs, papers, images
semantic_files = []
for kind in ['document', 'paper', 'image']:
    semantic_files.extend(detect['files'].get(kind, []))

print(f'Semantic files to check: {len(semantic_files)}')

# Try to check cache - if function doesn't exist, do manual check
try:
    from graphify.cache import check_semantic_cache
    cached_nodes, cached_edges, cached_hyperedges, uncached = check_semantic_cache(semantic_files)
    print(f'Cache check: {len(semantic_files) - len(uncached)} cached, {len(uncached)} uncached')
except (ImportError, Exception) as e:
    print(f'Cache module error: {e}')
    # Fall back: all files are uncached
    uncached = semantic_files
    cached_nodes, cached_edges, cached_hyperedges = [], [], []

if cached_nodes or cached_edges or cached_hyperedges:
    Path('.graphify_cached.json').write_text(json.dumps({'nodes': cached_nodes, 'edges': cached_edges, 'hyperedges': cached_hyperedges}))

Path('.graphify_uncached.txt').write_text('\n'.join(uncached))
print(f'Uncached files to process: {len(uncached)}')