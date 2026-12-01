"""PROTOTYPE, throwaway. Turn Godot's premultiplied captures (*.raw.png) into straight-alpha PNGs,
plus versions over mid-grey and over a busy photo-like background, and print alpha stats."""
import sys, glob, os
import numpy as np
from PIL import Image

out = sys.argv[1]

def busy(h, w):
    rng = np.random.default_rng(7)
    y, x = np.mgrid[0:h, 0:w] / max(h, w)
    base = np.stack([0.25 + 0.5 * x, 0.35 + 0.4 * np.sin(6 * y + 3 * x) ** 2, 0.6 - 0.4 * y], -1)
    blobs = np.zeros((h, w, 3))
    for _ in range(40):
        cx, cy, r = rng.random() * w, rng.random() * h, rng.random() * h * 0.25 + 10
        c = rng.random(3)
        m = np.exp(-(((np.mgrid[0:h, 0:w][1] - cx) ** 2 + (np.mgrid[0:h, 0:w][0] - cy) ** 2) / (2 * r * r)))
        blobs += m[..., None] * (c - 0.5) * 0.6
    noise = rng.normal(0, 0.06, (h, w, 1))
    return np.clip(base + blobs + noise, 0, 1)

for p in sorted(glob.glob(os.path.join(out, '*.raw.png'))):
    a = np.asarray(Image.open(p).convert('RGBA')).astype(np.float64) / 255.0
    rgb, al = a[..., :3], a[..., 3:4]
    name = p[:-len('.raw.png')]
    straight = np.where(al > 0, np.clip(rgb / np.maximum(al, 1e-6), 0, 1), 0)
    Image.fromarray((np.concatenate([straight, al], -1) * 255 + 0.5).astype(np.uint8), 'RGBA').save(name + '.png')
    h, w = al.shape[:2]
    for tag, bg in (('grey', np.full((h, w, 3), 0.5)), ('busy', busy(h, w))):
        comp = np.clip(rgb + bg * (1 - al), 0, 1)   # premultiplied "over", as the window server does
        Image.fromarray((comp * 255 + 0.5).astype(np.uint8), 'RGB').save(f'{name}_{tag}.png')
    partial = ((al > 0.02) & (al < 0.98)).sum()
    ghost = ((al < 0.004) & (rgb.max(-1, keepdims=True) > 0.02)).sum()
    print(f'{os.path.basename(name)}: {w}x{h} partial-alpha px {partial}, rgb-without-alpha px {ghost}')
    os.remove(p)
