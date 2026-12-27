# Our own cloth: takes only the shading and the cut of UMA's garments, drops every print, word and logo, and leaves a pale neutral
# fabric that takes any dye.  blender -b --factory-startup -P make.py -- <texture folder> <out folder> [names]
import bpy, sys, os, numpy as np
src, out = sys.argv[sys.argv.index('--')+1:][:2]; only = sys.argv[sys.argv.index('--')+3:]
def load(n):
    i = bpy.data.images.load(os.path.join(src, n)); i.colorspace_settings.name = 'Non-Color'; w, h = i.size; a = np.empty(w*h*4, np.float32); i.pixels.foreach_get(a); bpy.data.images.remove(i); return a.reshape(h, w, 4)
def save(a, n):
    h, w = a.shape[:2]; p = np.ones((h, w, 4), np.float32); p[..., :3] = np.clip(a, 0, 1)
    i = bpy.data.images.new('o', w, h, alpha=False); i.colorspace_settings.name = 'Non-Color'; i.pixels.foreach_set(p.ravel()); i.filepath_raw = os.path.join(out, n); i.file_format = 'PNG'; i.save(); bpy.data.images.remove(i)
def ext(a, r, f):
    for ax in (0, 1):
        b = a.copy()
        for k in range(1, r+1): b = f(b, np.roll(a, k, ax)); b = f(b, np.roll(a, -k, ax))
        a = b
    return a
def blur(a, r):
    for ax in (0, 1):
        c = np.cumsum(np.concatenate([np.take(a, range(-r-1, 0), ax), a, np.take(a, range(0, r), ax)], ax), ax, dtype=np.float64)
        n = a.shape[ax]; a = ((np.take(c, range(2*r+1, 2*r+1+n), ax) - np.take(c, range(0, n), ax)) / (2*r+1)).astype(np.float32)
    return a
def clean(l, r): # thin things (words, piping, stitches) taken off, dark and light alike
    l = ext(ext(l, r, np.maximum), r, np.minimum); return ext(ext(l, r, np.minimum), r, np.maximum)
SIGN = -1
rng = np.random.default_rng(7)
def noise(h, w, r): n = blur(rng.standard_normal((h, w)).astype(np.float32), r); return n / n.std()
def fabric(h, w, kind):
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    if kind == 'jersey': return 1 + 0.018*np.sin(x*np.pi/2) + 0.012*np.sin(y*np.pi/3) + 0.012*noise(h, w, 1) + 0.012*noise(h, w, 24)
    if kind == 'fleece': return 1 + 0.035*noise(h, w, 1) + 0.02*noise(h, w, 3) + 0.018*noise(h, w, 30)
    if kind == 'nylon': return 1 + 0.01*np.sin((x+y)*np.pi/2) + 0.008*noise(h, w, 1) + 0.012*noise(h, w, 40)
    if kind == 'denim': return 1 + 0.10*np.sin((x+2*y)*np.pi/3) + 0.07*noise(h, w, 1) + 0.05*(blur(rng.standard_normal((h, w)).astype(np.float32), 1)*3) + 0.035*noise(h, w, 28)
    return np.ones((h, w), np.float32)
J = [ # out, from, fabric, how far shade may go, thin things up to (pixels), how much of a darker panel to keep
 ('hoodie', 'hoodie_grey_D.png', 'fleece', 0, 7, 0), ('jacket', 'jacket_hive_D.png', 'nylon', 0, 7, 0), ('tshirt', 'tshirt_white_D.png', 'jersey', 0, 7, 0), ('vest', 'male_tanktop_yellow_D.png', 'jersey', 0, 7, 0),
 ('joggers', 'sweatpants_black_D.png', 'fleece', 0, 7, 0), ('trackies', 'sportpants_grey_D.png', 'nylon', 0, 7, 0), ('jeans', 'sportpants_alt_black_D.png', 'denim', 0, 9, 0), ('chinos', 'sportpants_alt_black_D.png', 'jersey', 0, 9, 0),
 ('shorts', 'shorts_white_D.png', 'nylon', 0, 7, 0), ('trainers', 'shoe_low_white_D.png', 'plain', .30, 9, 1), ('hitops', 'shoes_tall_white_D.png', 'plain', .22, 11, .6),
 ('hoodie_f', 'Hoodie_turquoise_D.png', 'fleece', 0, 7, 0), ('tshirt_f', 'tshirt_turquoise_D.png', 'jersey', 0, 7, 0), ('vest_f', 'tanktop_yellow_D.png', 'jersey', 0, 7, 0), ('jumper_f', 'sportswear_sweater_granit_D.png', 'fleece', 0, 7, 0),
 ('joggers_f', 'sportwear_pants_granit_D.png', 'fleece', 0, 7, 0), ('shorts_f', 'shorts_turquoise_D.png', 'nylon', 0, 7, 0), ('leggings', 'tights_gray_D.png', 'jersey', 0, 7, 0),
]
for name, f, kind, far, thin, panels in J:
    if only and name not in only: continue
    if not os.path.exists(os.path.join(src, f)): print('none', f); continue
    a = load(f); l = a[..., :3].max(-1)*.5 + a[..., :3].mean(-1)*.5; h, w = l.shape
    empty = l < 0.012; c = clean(l, max(2, thin*w//2048)); r = max(8, 40*w//2048)
    use = (~empty).astype(np.float32); m = blur(c*use, r) / np.maximum(blur(use, r), 1e-3)
    fold = np.clip(c / np.maximum(m, .02), 1-far, 1+far*.5)
    base = np.full((h, w), .84, np.float32)
    n = f.replace('male_tanktop', 'male_tanktop').replace('_D.png', '_NM.png').replace('shoes_tall_white', 'shoes_tall_black')
    if far == 0:
        # Creases read off the surface map, which has no print on it: a little darker in the folds, lighter on the ridges.
        fold = np.ones((h, w), np.float32)
        if os.path.exists(os.path.join(src, n)):
            m = load(n)
            if m.shape[:2] == (h, w):
                px = m[..., 3] if m[..., 3].std() > .005 else m[..., 0]
                cav = np.zeros((h, w), np.float32)
                for q in (2, 5, 11):
                    s = max(1, q*w//2048); g = blur(px, s); v = blur(m[..., 1], s); cav += (np.roll(g, s, 1) - np.roll(g, -s, 1)) + (np.roll(v, s, 0) - np.roll(v, -s, 0))
                cav = blur(cav, max(1, w//1024)); fold = 1 + .055*np.tanh(SIGN*cav*1.2)
        empty[:] = False
    if panels: g = np.median(c[~empty]); base = .84*(1-panels) + panels*np.clip(blur(c, 3)/max(g, .05), .45, 1.12)*.84
    if name == 'jeans': y, x = np.mgrid[0:h, 0:w]; base = base*(1 + .10*noise(h, w, 90).clip(-1.5, 1.5)*.6)
    o = base*fold*fabric(h, w, kind); o[empty] = .80*fabric(h, w, kind)[empty]
    save(np.repeat(o[..., None], 3, -1), 'hg_'+name+'_D.png'); print('made', name, w, h, 'mean %.2f' % o.mean())
