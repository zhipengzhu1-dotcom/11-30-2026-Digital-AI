"""PROTOTYPE, throwaway. List the Sway bones: physics bones (dynamic rigid body) that carry skin weight (251).

Usage: python3 -I sway_bones.py <model.pmx> <out.json>
Writes {"sway": [names], "fringe": [names], "parent": {name: parent}, "pos": {name: [x,y,z] in metres, glTF axes}}.
The Fringe (front hair, Bone_Hair* except Bone_HairJ01_L, which moves back hair) stays rigid.
Uses pmx_parse.py from renders/pmx-inspection/scripts (git-ignored, local).
"""
import collections, json, os, struct, sys

HERE = os.path.dirname(os.path.abspath(__file__))
MAIN = os.path.abspath(os.path.join(HERE, '..', '..', '..'))
sys.path.insert(0, os.path.join(MAIN, 'renders', 'pmx-inspection', 'scripts'))
import pmx_parse

path, out = sys.argv[1], sys.argv[2]
d = pmx_parse.parse(path)
raw = open(path, 'rb').read()

# vertex skin (same reader as verify_facts.py)
o = 8
n = raw[o]; g = raw[o + 1:o + 1 + n]; o += 1 + n
add_uv, bsize = g[1], g[5]
for _ in range(4):
    o += 4 + struct.unpack_from('<i', raw, o)[0]
nv = struct.unpack_from('<i', raw, o)[0]; o += 4
bfmt = {1: 'b', 2: 'h', 4: 'i'}[bsize]
wcount = collections.Counter()
for _ in range(nv):
    o += 32 + 16 * add_uv
    t = raw[o]; o += 1
    k = {0: 1, 1: 2, 2: 4, 3: 2, 4: 4}[t]
    bones = struct.unpack_from(f'<{k}{bfmt}', raw, o); o += k * bsize
    if t == 0: w = (1.0,)
    elif t in (1, 3):
        x = struct.unpack_from('<f', raw, o)[0]; w = (x, 1 - x); o += 4 + (36 if t == 3 else 0)
    else:
        w = struct.unpack_from('<4f', raw, o); o += 16
    o += 4
    for b, ww in zip(bones, w):
        if ww > 0: wcount[b] += 1

B = d['bones']
dyn = {r['bone'] for r in d['rigid'] if r['mode'] != 'static(bone)' and r['bone'] >= 0}
sway = [B[i]['name'] for i in sorted(dyn) if wcount[i]]
fringe = [n for n in sway if n.startswith('Bone_Hair') and n != 'Bone_HairJ01_L']
S = 0.08
res = {
    'sway': sway,
    'fringe': fringe,
    'dynamic': [B[i]['name'] for i in sorted(dyn)],
    'parent': {b['name']: (B[b['parent']]['name'] if b['parent'] >= 0 else None) for b in B},
    # PMX is left-handed, +Z back; glTF/Godot faces +Z: x -> -x? MMD Tools maps (x, y, z) -> Blender (x, z, y)... keep raw and scaled
    'pos_pmx_m': {b['name']: [c * S for c in b['pos']] for b in B},
}
print('sway bones', len(sway), 'fringe (rigid)', len(fringe), 'dynamic', len(dyn))
json.dump(res, open(out, 'w'), ensure_ascii=False, indent=0)
