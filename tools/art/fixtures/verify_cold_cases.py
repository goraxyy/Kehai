"""Compare two local roadside exchanges, including the packed triangle and vertex data."""
import argparse
import hashlib
import json
import math
import struct
from pathlib import Path

CABINETS = {'Module_Retail_Chiller', 'Module_Retail_Freezer'}


def check(test, error):
    if not test:
        raise ValueError(error)


def geometry(path, meshes):
    payloads = {}
    with path.open('rb') as stream:
        def read(size):
            data = stream.read(size)
            check(len(data) == size, 'Truncated geometry')
            return data

        def integer():
            return struct.unpack('<I', read(4))[0]

        def name():
            return read(integer()).decode('utf-8')

        check(read(4) == b'KHM1' and integer() == len(meshes), 'Invalid geometry header')
        for desc in meshes:
            start = stream.tell()
            key = name()
            check(key == desc['name'] and key not in payloads, 'Mesh names out of order or duplicate')
            check(integer() == len(desc['mats']), f'{key} material count')
            triangles = 0
            positions = []
            for mat in desc['mats']:
                check(name() == mat, f'{key} material order')
                nv, ni = integer(), integer()
                check(ni % 3 == 0 and nv > 0, f'{key} invalid mesh size')
                verts = read(nv * 32)
                indices = read(ni * 4)
                triangles += ni // 3
                if key in CABINETS:
                    for v in struct.iter_unpack('<8f', verts):
                        check(all(map(math.isfinite, v)), f'{key} non-finite vertex')
                        check(abs(sum(c*c for c in v[3:6])-1) < .001, f'{key} invalid normal')
                        check(all(0 < c < 1 for c in v[6:]), f'{key} bad atlas coordinates')
                        positions.append(v[:3])
                    check(all(i < nv for (i,) in struct.iter_unpack('<I', indices)), f'{key} index')
            check(triangles == desc['tri'], f'{key} incorrect triangle count')
            if key in CABINETS:
                check(desc['role'] == 'Module' and desc['pivot'] == [0, 0, 0], f'{key} pivot or role')
                check(desc['mats'] == ['Ceramic', 'Lamp'] and triangles <= 8000, f'{key} budget')
                for values, lo, hi in zip(zip(*positions), (-.9, -.735, 0), (.9, .595, 2.6)):
                    check(abs(min(values)-lo) < .0001 and abs(max(values)-hi) < .0001, f'{key} bounds')
            length = stream.tell() - start
            stream.seek(start)
            payloads[key] = hashlib.sha256(read(length)).digest()
        check(not stream.read(1), 'Extra data follows last mesh')
    return payloads


def inspect(directory):
    manifest = json.loads((directory/'market.json').read_text())
    payloads = geometry(directory/'geometry.bin', manifest['meshes'])
    images = {p.name: hashlib.sha256(p.read_bytes()).digest()
              for p in (directory/'Textures').iterdir() if p.is_file() and not p.name.startswith('.')}
    return manifest, payloads, images


def compare(before, after):
    old, a, images = inspect(before)
    new, b, updated = inspect(after)
    check(old['version'] == new['version'] == 1, 'Exchange version')
    check(a.keys() == b.keys() and len(a) == 148, 'Expected the complete M2 exchange')
    check({k for k in a if a[k] != b[k]} == CABINETS, 'Unexpected changed mesh payloads')
    check(images == updated and len(images) == 53, 'Texture files changed')
    check(old['materials'] == new['materials'], 'Material definitions changed')
    for first, second in zip(old['meshes'], new['meshes']):
        key = first['name']
        if key in CABINETS:
            print(f"{key}: {first['tri']} → {second['tri']} triangles. Bounds and pivot verified.")
            first = dict(first, tri=second['tri'])
        check(first == second, f'{key} changed metadata')
    print(f"{len(a)-2} other mesh payloads, {len(images)} textures and "
          f"{len(new['materials'])} material definitions unchanged.")


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('original', type=Path)
    parser.add_argument('revision', type=Path)
    args = parser.parse_args()
    compare(args.original, args.revision)
