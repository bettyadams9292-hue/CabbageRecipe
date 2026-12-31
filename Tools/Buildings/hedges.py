"""Leaf sprays for the hedges: pieces of the hedge photographs cut out along their own leaves (Resources/Kit/spray_<leaf>.png, four to a sheet)."""
import numpy as np, os, uuid
from PIL import Image, ImageFilter
T = 'Assets/HardGraft/Streetscape/Town/Textures/'; O = 'Assets/HardGraft/Resources/Kit/'
for name, tone, s in (('HedgePrivet', (.80, .76, .72), 420), ('HedgeBeech', (.86, .80, .74), 380), ('HedgeConifer', (.72, .76, .70), 400)):
    im = Image.open(T + name + '.png').convert('RGB'); a = np.asarray(im).astype(float) / 255; L = np.asarray(im.convert('L').filter(ImageFilter.GaussianBlur(1.6))).astype(float) / 255; r = np.random.default_rng(len(name)); out = np.zeros((1024, 1024, 4))
    for q in range(4):
        x, y = r.integers(0, 1024, 2); ix = (np.arange(512) * s // 512 + x) % 1024; iy = (np.arange(512) * s // 512 + y) % 1024; p = a[np.ix_(iy, ix)]; l = L[np.ix_(iy, ix)]; yy, xx = np.mgrid[0:512, 0:512] / 255.5 - 1; th = np.arctan2(yy, xx)
        edge = .80 + .10 * np.sin(th * 3 + q) + .07 * np.sin(th * 7 + q * 2.1) + .05 * np.sin(th * 13 + q); d = np.hypot(xx, yy) / edge; k = np.percentile(l, 30); m = (l - k * (.55 + 1.25 * np.clip(d - .35, 0, 1) ** 1.3 * 2)) * 9 + .5; m = np.where(d > 1.05, 0, np.clip(m, 0, 1)); m = np.asarray(Image.fromarray((m * 255).astype('uint8')).filter(ImageFilter.MedianFilter(5))) / 255
        g = p.mean(-1, keepdims=True); p = (p * .72 + g * .28) * np.array(tone) * (1.10 - .25 * d[..., None].clip(0, 1) * 0); oy, ox = (q // 2) * 512, (q % 2) * 512; out[oy:oy + 512, ox:ox + 512, :3] = p; out[oy:oy + 512, ox:ox + 512, 3] = m
    f = O + 'spray_' + name + '.png'; Image.fromarray((out.clip(0, 1) * 255).astype('uint8')).save(f); t = open(T + 'Bramble.png.meta').read(); print(name, 'covered', round((out[..., 3] > .5).mean(), 2))
    t = '\n'.join('guid: ' + uuid.uuid5(uuid.NAMESPACE_URL, 'hardgraft/' + f).hex if l.startswith('guid:') else '    mipMapsPreserveCoverage: 1' if 'mipMapsPreserveCoverage' in l else '  isReadable: 0' if l.startswith('  isReadable') else l for l in t.split('\n')); open(f + '.meta', 'w').write(t)
