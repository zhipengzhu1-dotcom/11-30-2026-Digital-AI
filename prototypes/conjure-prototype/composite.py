"""PROTOTYPE, throwaway. Turn the conjure prototype's frame captures into review material.

Input:  <out>/raw/<V>_<conjure|dismiss>_<mix|add>_<fff>.raw.png  (Godot's premultiplied sRGB captures, 60 fps)
        <out>/raw/meta.json                                        (Chair region inside the crop)
Output: <out>/frames/*.png         straight-alpha PNGs
        <out>/sheets/<group>.png   contact sheet: one block per background (white, grey, dark busy), every 2nd frame
        <out>/zoom/<V>_conjure_mix_<bg>.png   3x nearest-neighbour zoom of the Chair region (real pixels)
        <out>/video/<V>_<bg>.mp4 (+ _slow4x) conjure then dismiss, mix blend, if ffmpeg is installed
Compositing is premultiplied "over" in sRGB, as the macOS window server does it.
"""
import sys, glob, os, re, json, shutil, subprocess
import numpy as np
from PIL import Image, ImageDraw

out = sys.argv[1]
raw = os.path.join(out, 'raw')
for d in ('frames', 'sheets', 'zoom', 'video'):
    os.makedirs(os.path.join(out, d), exist_ok=True)

def busy(h, w):
    rng = np.random.default_rng(7)
    y, x = np.mgrid[0:h, 0:w] / max(h, w)
    base = np.stack([0.25 + 0.5 * x, 0.35 + 0.4 * np.sin(6 * y + 3 * x) ** 2, 0.6 - 0.4 * y], -1)
    yy, xx = np.mgrid[0:h, 0:w]
    for _ in range(40):
        cx, cy, r = rng.random() * w, rng.random() * h, rng.random() * h * 0.25 + 10
        m = np.exp(-(((xx - cx) ** 2 + (yy - cy) ** 2) / (2 * r * r)))
        base = base + m[..., None] * (rng.random(3) - 0.5) * 0.6
    return np.clip(base + rng.normal(0, 0.06, (h, w, 1)), 0, 1)

_bg_cache = {}
def backgrounds(h, w):
    if (h, w) not in _bg_cache:
        _bg_cache[(h, w)] = {
            'white': np.ones((h, w, 3)),
            'grey': np.full((h, w, 3), 0.5),
            'dark': np.clip(busy(h, w) * 0.42 + 0.03, 0, 1),
        }
    return _bg_cache[(h, w)]

pat = re.compile(r'^([ABC])_(conjure|dismiss)_(mix|add)_(\d{3})\.raw\.png$')
groups = {}
for p in sorted(glob.glob(os.path.join(raw, '*.raw.png'))):
    m = pat.match(os.path.basename(p))
    if m:
        groups.setdefault(f'{m[1]}_{m[2]}_{m[3]}', []).append((int(m[4]), p))

meta = json.load(open(os.path.join(raw, 'meta.json')))
comps = {}   # group -> list of {bg: uint8 image}
for g, items in sorted(groups.items()):
    seq = []
    worst_ghost = 0
    for f, p in sorted(items):
        a = np.asarray(Image.open(p).convert('RGBA')).astype(np.float64) / 255.0
        rgb, al = a[..., :3], a[..., 3:4]
        straight = np.where(al > 0, np.clip(rgb / np.maximum(al, 1e-6), 0, 1), 0)
        Image.fromarray((np.concatenate([straight, al], -1) * 255 + 0.5).astype(np.uint8), 'RGBA').save(
            os.path.join(out, 'frames', f'{g}_{f:03d}.png'))
        h, w = al.shape[:2]
        worst_ghost = max(worst_ghost, int(((al < 0.004) & (rgb.max(-1, keepdims=True) > 0.02)).sum()))
        seq.append({k: (np.clip(rgb + bg * (1 - al), 0, 1) * 255 + 0.5).astype(np.uint8) for k, bg in backgrounds(h, w).items()})
    comps[g] = seq
    print(f'{g}: {len(seq)} frames {w}x{h}; max rgb-without-alpha px in a frame {worst_ghost}')

def label(img, text):
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, 7 * len(text) + 6, 14], fill=(0, 0, 0))
    d.text((3, 1), text, fill=(255, 220, 60))

def sheet(g, seq, tiles, scale, crop=None, nearest=False, cols=11, path=None, bgs=('white', 'grey', 'dark')):
    ims = []
    for bg in bgs:
        for f in tiles:
            im = Image.fromarray(seq[f][bg])
            if crop: im = im.crop(crop)
            im = im.resize((int(im.width * scale), int(im.height * scale)), Image.NEAREST if nearest else Image.LANCZOS)
            label(im, f'{bg} f{f} {f / 60:.3f}s')
            ims.append((bg, im))
    tw, th = ims[0][1].size
    rows_per_bg = (len(tiles) + cols - 1) // cols
    W = cols * tw
    H = len(bgs) * rows_per_bg * th + len(bgs) * 18 + 18
    S = Image.new('RGB', (W, H), (30, 30, 30))
    d = ImageDraw.Draw(S)
    d.text((4, 3), f'{g}  (60 fps; every {tiles[1] - tiles[0] if len(tiles) > 1 else 1} frames)', fill=(255, 255, 255))
    y = 18
    for bi, bg in enumerate(bgs):
        d.text((4, y + 3), bg, fill=(255, 255, 255))
        y += 18
        for i, f in enumerate(tiles):
            S.paste(ims[bi * len(tiles) + i][1], ((i % cols) * tw, y + (i // cols) * th))
        y += rows_per_bg * th
    S.save(path)
    print('sheet', path)

fx_, fy_, fw_, fh_ = meta['figure']
for g, seq in comps.items():
    sheet(g, seq, list(range(0, len(seq), 2)), 0.5, crop=(max(fx_, 0), max(fy_, 0), fx_ + fw_, fy_ + fh_), path=os.path.join(out, 'sheets', f'{g}.png'))

cx, cy, cw, ch = meta['chair']
for v in 'ABC':
    g = f'{v}_conjure_mix'
    if g not in comps: continue
    seq = comps[g]
    tiles = list(range(10, min(len(seq), 40), 2))
    for bg in ('white', 'grey', 'dark'):
        sheet(g + ' 3x zoom', seq, tiles, 3, crop=(cx, cy, cx + cw, cy + ch), nearest=True, cols=5, bgs=(bg,),
              path=os.path.join(out, 'zoom', f'{g}_{bg}.png'))
    g = f'{v}_dismiss_mix'
    if g in comps:
        seq = comps[g]
        tiles = list(range(16, min(len(seq), 40), 2))
        sheet(g + ' 3x zoom', seq, tiles, 3, crop=(cx, cy, cx + cw, cy + ch), nearest=True, cols=4, bgs=('white', 'dark'),
              path=os.path.join(out, 'zoom', f'{g}.png'))

if shutil.which('ffmpeg'):
    tmp = os.path.join(out, '_tmp_video')
    for v in 'ABC':
        for bg in ('white', 'grey', 'dark'):
            shutil.rmtree(tmp, ignore_errors=True); os.makedirs(tmp)
            frames = comps.get(f'{v}_conjure_mix', []) + comps.get(f'{v}_dismiss_mix', [])
            for i, fr in enumerate(frames):
                im = Image.fromarray(fr[bg])
                im = im.crop((0, 0, im.width - im.width % 2, im.height - im.height % 2))
                im.save(os.path.join(tmp, f'{i:04d}.png'))
            for tag, rate in (('', 60), ('_slow4x', 15)):
                dst = os.path.join(out, 'video', f'{v}_{bg}{tag}.mp4')
                subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-framerate', str(rate), '-i', os.path.join(tmp, '%04d.png'),
                                '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', '16', '-r', '60', dst], check=True)
            print('video', v, bg)
    shutil.rmtree(tmp, ignore_errors=True)
else:
    print('ffmpeg not found: no videos')
