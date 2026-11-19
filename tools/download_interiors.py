"""Download the curated CC0 Poly Haven interior library, with checksums and provenance.

Run from the workspace root with Python 3. Downloads are staged outside Assets;
only complete models are published. Existing files are never removed.
"""
import concurrent.futures
import hashlib
import json
import os
from pathlib import Path
import shutil
import time
import urllib.request
import uuid

ROOT = Path(__file__).resolve().parents[1]
STAGE = ROOT / '.interior-downloads'
DEST = ROOT / 'DeskIntro/Assets/Art/InteriorLibrary'
SELECTION = json.loads((ROOT / 'tools/interior-selection.json').read_text())
NAMESPACE = uuid.UUID('eeea9095-0b9a-4e91-815e-c437c06712d7')


def fetch(url):
    for attempt in range(4):
        try:
            req = urllib.request.Request(url, headers={'User-Agent': 'DeskIntroInteriorLibrary/1.0 (personal Unity project)'})
            with urllib.request.urlopen(req, timeout=90) as response:
                return response.read()
        except Exception:
            if attempt == 3:
                raise
            time.sleep(2 ** attempt)


def download(info, path):
    path.parent.mkdir(parents=True, exist_ok=True)
    if path.exists() and hashlib.md5(path.read_bytes()).hexdigest() == info['md5']:
        return
    data = fetch(info['url'])
    if len(data) != info['size'] or hashlib.md5(data).hexdigest() != info['md5']:
        raise ValueError('Checksum/size mismatch: ' + info['url'])
    tmp = path.with_name(path.name + '.part')
    tmp.write_bytes(data)
    tmp.replace(path)


def meta(path, logical_path):
    target = path.with_name(path.name + '.meta')
    if target.exists():
        return
    guid = uuid.uuid5(NAMESPACE, logical_path).hex
    text = 'fileFormatVersion: 2\nguid: ' + guid + '\n'
    if path.suffix.lower() in ('.jpg', '.jpeg', '.png'):
        text += 'TextureImporter:\n  serializedVersion: 13\n  textureType: 0\n  textureShape: 1\n'
    target.write_text(text)


def get_variant(info, format):
    variants = info[format]
    resolution = min(variants, key=lambda k: int(k.rstrip('k')))
    return resolution, variants[resolution][format]


def process(row):
    aid, category = row['id'], row['category']
    cache = STAGE / 'metadata' / (aid + '.json')
    cache.parent.mkdir(parents=True, exist_ok=True)
    if not cache.exists():
        cache.write_bytes(fetch('https://api.polyhaven.com/files/' + aid))
    info = json.loads(cache.read_text())
    resolution, fbx = get_variant(info, 'fbx')
    gltf_resolution, gltf_info = get_variant(info, 'gltf')
    folder = STAGE / 'models' / category / aid
    folder.mkdir(parents=True, exist_ok=True)
    download(fbx, folder / (aid + '.fbx'))
    gltf_path = STAGE / 'gltf' / (aid + '.gltf')
    download(gltf_info, gltf_path)
    gltf = json.loads(gltf_path.read_text())
    includes = gltf_info.get('include', {})
    texture_names = {}
    sources = [{'file': aid + '.fbx', 'url': fbx['url'], 'md5': fbx['md5'], 'size': fbx['size']}]
    for image in gltf.get('images', []):
        uri = image['uri']
        # Only image dependencies; no duplicate glTF geometry or Blender sources.
        if uri not in includes:
            raise ValueError('Missing image dependency: ' + uri)
        image_info = includes[uri]
        name = Path(uri).name
        download(image_info, folder / 'Textures' / name)
        texture_names[uri] = 'Textures/' + name
        sources.append({'file': 'Textures/' + name, 'url': image_info['url'], 'md5': image_info['md5'], 'size': image_info['size']})

    def texture(slot):
        if not slot:
            return ''
        image = gltf['textures'][slot['index']]['source']
        return texture_names[gltf['images'][image]['uri']]

    materials = []
    for material in gltf.get('materials', []):
        pbr = material.get('pbrMetallicRoughness', {})
        materials.append({
            'name': material.get('name', aid),
            'albedo': texture(pbr.get('baseColorTexture')),
            'normal': texture(material.get('normalTexture')),
            'arm': texture(pbr.get('metallicRoughnessTexture')),
            'ao': texture(material.get('occlusionTexture')),
            'color': pbr.get('baseColorFactor', [1, 1, 1, 1]),
            'metallic': pbr.get('metallicFactor', 1),
            'roughness': pbr.get('roughnessFactor', 1),
            'doubleSided': material.get('doubleSided', False),
            'alphaMode': material.get('alphaMode', 'OPAQUE'),
            'alphaCutoff': material.get('alphaCutoff', .5),
        })
    bindings = []
    for node in gltf.get('nodes', []):
        if 'mesh' in node:
            mesh = gltf['meshes'][node['mesh']]
            bindings.append({'name': node.get('name', ''), 'materials': [materials[p['material']]['name'] for p in mesh['primitives']]})
    if aid == 'vintage_radio_transceiver':
        # The FBX also exports the cable curve, which glTF omits as a non-mesh node.
        bindings.append({'name': 'vintage_radio_transceiver_cable_curve', 'materials': ['vintage_radio_transceiver_accessories']})
    if aid == 'desk_lamp_arm_01':
        # FBX-only curves have no UVs/material. Give the two wire curves plain rubber.
        materials.append({'name': 'wire_rubber', 'albedo': '', 'normal': '', 'arm': '', 'ao': '',
                          'color': [.015, .015, .015, 1], 'metallic': 0, 'roughness': .8,
                          'doubleSided': False, 'alphaMode': 'OPAQUE', 'alphaCutoff': .5})
        bindings.extend({'name': name, 'materials': ['wire_rubber']} for name in ('cur_middle_wire', 'cur_top_wire'))
    (folder / 'materials.json').write_text(json.dumps({'materials': materials, 'bindings': bindings}, ensure_ascii=False, indent=2))
    provenance = dict(row, source='https://polyhaven.com/a/' + aid,
                      license='CC0-1.0', license_url='https://polyhaven.com/license',
                      texture_resolution=gltf_resolution, files=sources)
    (folder / 'SOURCE.json').write_text(json.dumps(provenance, ensure_ascii=False, indent=2))
    target = DEST / category / aid
    # Preserve existing Unity GUIDs on retries. New GUIDs are stable across projects.
    for path in list(folder.rglob('*')):
        if path.is_file() and path.suffix != '.meta':
            relative = path.relative_to(folder)
            old_meta = target / str(relative.with_name(relative.name + '.meta'))
            if old_meta.exists():
                shutil.copyfile(old_meta, path.with_name(path.name + '.meta'))
            else:
                meta(path, 'InteriorLibrary/' + category + '/' + aid + '/' + relative.as_posix())
    if not target.exists():
        target.parent.mkdir(parents=True, exist_ok=True)
        os.replace(folder, target)
    else:
        shutil.copytree(folder, target, dirs_exist_ok=True)
    return provenance


def main():
    DEST.mkdir(parents=True, exist_ok=True)
    successes, failures = [], []
    with concurrent.futures.ThreadPoolExecutor(max_workers=4) as pool:
        jobs = {pool.submit(process, row): row for row in SELECTION}
        for job in concurrent.futures.as_completed(jobs):
            row = jobs[job]
            try:
                result = job.result()
                successes.append(result)
                size = sum(f['size'] for f in result['files'])
                print(f"OK {len(successes)}/{len(SELECTION)} {row['id']} {size / 1048576:.1f} MB", flush=True)
            except Exception as e:
                failures.append({'id': row['id'], 'error': str(e)})
                print('FAILED', row['id'], str(e), flush=True)
    successes.sort(key=lambda r: (r['category'], r['id']))
    (DEST / 'catalog.json').write_text(json.dumps({'assets': successes, 'failures': failures}, ensure_ascii=False, indent=2))
    (STAGE / 'result.json').write_text(json.dumps({'downloaded': len(successes), 'failures': failures}, indent=2))
    print('FINISHED', len(successes), 'models;', len(failures), 'failed', flush=True)
    if failures:
        raise SystemExit(1)


if __name__ == '__main__':
    main()
