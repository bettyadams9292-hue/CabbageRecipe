# Paints the strand sheet every haircut is drawn from: hg_strands.png, 2048 square, root at the bottom, tip at the top.
# R how light or dark that strand is, G how deep it lies (0 underneath, 1 on top), B which way it's rounded, A hair or no hair.
# Left three quarters: six long locks, full height, thick to wispy. Right quarter: two columns of four short tufts.
#   blender -b --factory-startup -P strands.py -- <out folder>
import bpy, sys, os, numpy as np
out = sys.argv[sys.argv.index('--')+1]; N = 2048; rng = np.random.default_rng(7)
sheet = np.zeros((N, N, 4), np.float32); sheet[..., 0] = .5; sheet[..., 2] = .5
def lock(x0, y0, w, h, strands, clumps, thick, wave, tipspread, short, stray, rootfade, ragged=0.):
    """One lock: strands drawn from the deepest up, each drawn to the nearest of a few lines so they gather and part."""
    v = (np.arange(h)+.5)/h; C = np.sort(rng.uniform(.1, .9, clumps)); order = np.argsort(rng.random(strands)); tile = np.zeros((h, w, 4), np.float32); tile[..., 0] = .5; tile[..., 2] = .5; yy = np.arange(h)
    cph = rng.uniform(0, 6.28, (clumps, 3)); cdrift = rng.normal(0, .035, clumps)
    for k in range(strands):
        depth = k/strands; c = rng.integers(clumps); r = rng.uniform(.04, .96); free = rng.random() < stray
        pull = (.25 if free else .82)*np.clip(v*1.6, 0, 1)**.8                     # gathered more the further from the root
        mid = C[c]+cdrift[c]*v*2+wave*(np.sin(v*5.1+cph[c, 0])*.6+np.sin(v*11+cph[c, 1])*.25)*v
        own = (r-C[c])*tipspread*.35+rng.normal(0, .02 if not free else .09)*v**1.5+np.sin(v*rng.uniform(6, 16)+rng.uniform(0, 6.28))*.006*(1 if not free else 2.5)
        x = ((r+wave*(np.sin(v*5.1+cph[c, 0])*.6)*v*.5)*(1-pull)+(mid+own)*pull)
        x = np.clip(x, .015, .985)*w; L = 1-short*rng.beta(1.3, 2.2); L = min(L, .995)
        t = thick*rng.uniform(.75, 1.25)*np.clip((L-v)/.22, 0, 1)**.55                 # thins to a point
        s0 = ragged*rng.random()**1.5; a0 = np.clip((L-v)*h/3, 0, 1)*(np.clip((v-s0)/rootfade, 0, 1) if rootfade > 0 else 1); tone = np.clip(.5+rng.normal(0, .17)+(depth-.5)*.12, 0, 1)
        R = int(np.ceil(thick*1.3))+1; base = np.floor(x).astype(int)
        for d in range(-R, R+1):
            px = base+d; ok = (px >= 1) & (px < w-1) & (t > 0); off = px+.5-x; cov = np.clip(t/2+.5-np.abs(off), 0, 1)*a0; cov = np.where(ok, cov, 0); hit = cov > .003
            if not hit.any(): continue
            yi, xi, cv = yy[hit], px[hit], cov[hit][:, None]; side = np.clip(.5+off[hit]/np.maximum(t[hit], 1)*.9, 0, 1)
            was = tile[yi, xi]; col = np.stack([np.full(len(yi), tone), np.full(len(yi), depth), side], 1); A = cv+was[:, 3:]*(1-cv)
            tile[yi, xi, :3] = (col*cv+was[:, :3]*was[:, 3:]*(1-cv))/np.maximum(A, 1e-5); tile[yi, xi, 3:] = A
    # Colour carried out past the edges, or the small mips go grey round every strand.
    a = tile[..., 3:].copy(); c = tile[..., :3]*a; w0 = a.copy()
    for r in (1, 2, 4, 8, 16):
        for ax in (0, 1): c = c+np.roll(c, r, ax)*.5+np.roll(c, -r, ax)*.5; w0 = w0+np.roll(w0, r, ax)*.5+np.roll(w0, -r, ax)*.5
        fill = tile[..., 3:] < .02; tile[..., :3] = np.where(fill & (w0 > 1e-4), c/np.maximum(w0, 1e-4), tile[..., :3])
    sheet[y0:y0+h, x0:x0+w] = tile; print('lock', x0, y0, 'covers %.0f%%' % (tile[..., 3].mean()*100), flush=True)
#     x     y  w    h    n    clumps thick wave spread short stray rootfade
lock(0,    0, 256, N, 230, 9, 3.0, .03, .9, .18, .06, 0)          # dense, for underneath
lock(256,  0, 256, N, 190, 8, 2.8, .05, .9, .28, .08, 0)
lock(512,  0, 256, N, 140, 7, 2.6, .07, .8, .35, .12, .01)
lock(768,  0, 256, N, 100, 6, 2.5, .08, .8, .42, .16, .02)
lock(1024, 0, 256, N, 54, 5, 2.3, .09, .9, .45, .3, .03)          # thin, for on top
lock(1280, 0, 256, N, 16, 4, 2.0, .12, 1.2, .5, .7, .05)          # a few stray hairs
for i, (n, cl, th, sh, st) in enumerate([(120, 7, 3.2, .3, .08), (95, 6, 3.0, .4, .1), (70, 5, 3.0, .45, .14), (46, 5, 2.8, .5, .2), (105, 9, 2.8, .55, .25), (60, 8, 2.6, .6, .3), (34, 9, 2.5, .6, .5), (16, 7, 2.3, .55, .8)]):
    lock(1536+256*(i % 2), 512*(i//2), 256, 512, n, cl, th, .05, 1.0, sh, st, .05, .30 if i < 4 else .18)
# Short hair: a few hairs to a card, each to be seen on its own, drawn together to a point. Six narrow ones, where the three thickest tufts were.
rng = np.random.default_rng(21)
for i, (n, cl, th, sh) in enumerate([(13, 2, 7.5, .30), (11, 2, 7.0, .35), (10, 1, 7.0, .35), (9, 2, 6.5, .40), (7, 1, 6.5, .40), (6, 2, 6.0, .45)]):
    lock(1536+128*(i % 4), 512*(i//4), 128, 512, n, cl, th, .05, .9, sh, .22, .04, .10)
i = bpy.data.images.new('s', N, N, alpha=True); i.colorspace_settings.name = 'Non-Color'; i.alpha_mode = 'CHANNEL_PACKED'; i.pixels.foreach_set(np.clip(sheet, 0, 1).ravel()); i.file_format = 'PNG'; i.filepath_raw = os.path.join(out, 'hg_strands.png'); i.save()
# To look at: what it is over a mid grey.
v = np.ones((N, N, 4), np.float32); a = sheet[..., 3:]; lit = (.25+.75*sheet[..., 1:2])*(.55+.9*(sheet[..., 0:1]-.5)+.35)*(1-.9*np.abs(sheet[..., 2:3]-.5)); v[..., :3] = np.array([.55, .36, .22])*lit*a+.35*(1-a); v = v.reshape(1024, 2, 1024, 2, 4).mean((1, 3))
j = bpy.data.images.new('v', 1024, 1024); j.colorspace_settings.name = 'Non-Color'; j.pixels.foreach_set(np.clip(v, 0, 1).ravel()); j.file_format = 'PNG'; j.filepath_raw = os.path.join(out, 'look.png'); j.save()
