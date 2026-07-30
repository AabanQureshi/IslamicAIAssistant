import json
from pathlib import Path

with open('.graphify_uncached.txt') as f:
    files = [line.strip() for line in f if line.strip()]

# Separate images from docs
image_exts = {'.png', '.jpg', '.jpeg', '.gif', '.webp', '.svg', '.ico'}
images = [f for f in files if Path(f).suffix.lower() in image_exts]
docs = [f for f in files if Path(f).suffix.lower() not in image_exts]

print(f'Docs: {len(docs)}, Images: {len(images)}')

# Split docs into chunks of 22
chunks = []
for i in range(0, len(docs), 22):
    chunks.append(docs[i:i+22])

# Each image gets its own chunk
for img in images:
    chunks.append([img])

print(f'Total chunks: {len(chunks)}')
for i, chunk in enumerate(chunks):
    print(f'  Chunk {i+1}: {len(chunk)} files')

# Write chunk files
for i, chunk in enumerate(chunks):
    with open(f'.graphify_chunk_{i+1:02d}.txt', 'w') as f:
        f.write('\n'.join(chunk))