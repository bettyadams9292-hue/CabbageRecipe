"""The surfaces every rebuilt building shares: one picture and one normal map each, 1024 square, joined into two texture
arrays when the game starts (Town/Rebuilt.cs). Brick, sandstone and concrete are Poly Haven scans already in the project (CC0)."""
import os, uuid, numpy as np
from PIL import Image, ImageFilter
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '../..')); G = ROOT + '/Assets/HardGraft/Streetscape/Ground/Textures/'; N = ROOT + '/Assets/HardGraft/Streetscape/Netro/Textures/'; OUT = ROOT + '/Assets/HardGraft/Resources/Kit/'
load = lambda p: np.asarray(Image.open(p).convert('RGB').resize((1024, 1024), Image.LANCZOS)).astype(float) / 255
def level(a, mean, keep=1.0):
    """Same picture, this average colour, and its large blotches evened out so the repeat doesn't show."""
    big = np.stack([wide(a[..., k]) for k in range(3)], -1); a = a - (big - big.mean((0, 1))) * 0.75; m = a.mean((0, 1)); return np.clip(np.asarray(mean) * (1 + (a / m - 1) * keep), 0, 1)
def wide(c, s=90):
    f = np.fft.fft2(c); y = np.fft.fftfreq(1024)[:, None]; x = np.fft.fftfreq(1024)[None]; return np.real(np.fft.ifft2(f * np.exp(-2 * (np.pi * s) ** 2 * (x * x + y * y))))
def old(a, seed, grey=.38, soot=.5):
    """A hundred and twenty years of a coal town on it: the colour gone out of the faces, soot settled in the joints and the pits, bricks burnt and faded each their own way. Nothing here is new."""
    l = (a * [.3, .6, .1]).sum(-1, keepdims=True); m = l.mean(); hue = a.mean((0, 1)); a = a * (1 - grey) + (l * np.array([1.05, 1.0, .93])) * grey
    pale = np.clip((l - m * 1.15) / (m * .9), 0, 1); a = a * (1 - pale * soot * .55) + np.array([.23, .215, .19]) * pale * soot * .25                     # the mortar, grey-brown and dirty
    film = np.clip(noise(seed, 9) * .5 + noise(seed + 1, 2.2) * .5, -1.6, 1.6)[..., None]; a = a * (1 - .10 * soot * (1 + film)); warm = np.clip(noise(seed + 2, 5), -1.5, 1.5)[..., None]; a = a * (1 + warm * np.array([.035, .01, -.02]))
    speck = np.clip((noise(seed + 3, 1.1) - 1.7) * 1.4, 0, 1)[..., None]; return np.clip(a * (1 - speck * .35), 0, 1)
def lin(*c): return [v / 255 for v in c]
def bumps(h, k):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * k; dy = (np.roll(h, 1, 0) - np.roll(h, -1, 0)) * k; n = np.stack([-dx, -dy, np.ones_like(h)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True); return n * 0.5 + 0.5
def noise(seed, s): r = np.random.default_rng(seed).standard_normal((1024, 1024)); r = wide(r, s); return r / r.std()
def tiles(cols, rows, base, spread, seed, round_=0.0):
    """Plain clay or concrete roof tiles, each its own shade, lapped."""
    r = np.random.default_rng(seed); y, x = np.mgrid[0:1024, 0:1024] / 1024; row = np.floor(y * rows).astype(int); xs = x * cols + (row % 2) * 0.5; col = np.floor(xs).astype(int) % cols; fy = y * rows - row; fx = xs - np.floor(xs)
    t = r.normal(0, 1, (rows, cols, 3)) * spread; one = r.normal(0, 1, (rows, cols, 1)) * spread * 2; c = np.asarray(base) + t[row, col] * 0.4 + one[row, col] * np.asarray(base) * 3 + (noise(seed + 1, 3) * 0.012 + noise(seed + 2, 14) * 0.014)[..., None]
    edge = np.minimum(fx, 1 - fx) * 1024 / cols; c = c * (1 - 0.65 * np.exp(-(edge / 1.6) ** 2))[..., None] * (1 - 0.55 * np.exp(-((fy) * 1024 / rows / 5) ** 2))[..., None]
    h = fy * 1.0 - 0.8 * np.exp(-(edge / 2.0) ** 2) + r.normal(0, 0.10, (rows, cols))[row, col] + (np.sin(fx * np.pi) * round_ if round_ else 0); return np.clip(c, 0, 1), bumps(h + noise(seed + 3, 2) * 0.02, 5)
S = {}
S[0] = level(old(np.roll(load(G + 'ph_red_brick_03_diff.jpg'), (512, 387), (0, 1)), 40), lin(118, 80, 66), .9), np.roll(load(G + 'ph_red_brick_03_nor_gl.jpg'), (512, 387), (0, 1))            # red stock brick, 2.7 m
S[1] = level(old(load(G + 'ph_red_brick_03_diff.jpg'), 50), lin(105, 76, 66)), load(G + 'ph_red_brick_03_nor_gl.jpg')                # dark red facing brick, 1.05 m
S[2] = level(old(load(G + 'ph_brick_wall_10_diff.jpg'), 60), lin(70, 59, 54), 0.95), load(G + 'ph_brick_wall_10_nor_gl.jpg')           # soot-brown, 1.65 m
S[3] = level(old(load(G + 'ph_factory_brick_diff.jpg'), 70, .30), lin(120, 100, 78)), load(G + 'ph_factory_brick_nor_gl.jpg')             # buff, 1.2 m
g = load(G + 'ph_granular_concrete_diff.jpg'); gn = load(G + 'ph_granular_concrete_nor_gl.jpg')
s = level(g, lin(136, 124, 104), 0.75) + (noise(5, 26) * 0.018 + noise(6, 7) * 0.014 - np.clip(noise(7, 3) - .8, 0, 2) * .045)[..., None] * np.array([1, .95, .8]); S[4] = np.clip(s, 0, 1), np.clip(0.5 + (gn - 0.5) * [0.45, 0.45, 1], 0, 1)   # dressed sandstone, 1.5 m
S[5] = level(load(N + 'Slate_a.png'), lin(62, 63, 67), 1.0), load(N + 'Slate_n.png')                                        # Welsh slate, 1 m
S[6] = np.clip(np.full((1024, 1024, 3), 0.86) + (noise(8, 5) * 0.014 + noise(9, 40) * 0.022 - np.clip(noise(12, 2) - 1.2, 0, 2) * .05)[..., None], 0, 1), bumps(noise(10, 3) * 0.05, 1.2)   # paint: takes the colour it's given, 1 m
S[7] = tiles(6, 10, lin(98, 66, 53), 0.016, 21)                                                                             # clay plain tiles, 1 m
S[8] = level(g, lin(150, 143, 129), 1.1), np.clip(0.5 + (gn - 0.5) * [1.5, 1.5, 1], 0, 1)                                       # roughcast render, 1.2 m
S[9] = tiles(4, 4, lin(78, 71, 65), 0.012, 33, 0.9)                                                                           # concrete interlocking tiles, 1.3 m
y, x = np.mgrid[0:1024, 0:1024] / 1024.0
def grain(seed): # long fibres up the picture, wandering, with a knot or two
    r = np.random.default_rng(seed).standard_normal((1024, 1024)); f = np.fft.fft2(r); fy = np.fft.fftfreq(1024)[:, None]; fx = np.fft.fftfreq(1024)[None]; g = np.real(np.fft.ifft2(f * np.exp(-2 * (np.pi * 60) ** 2 * fy ** 2 - 2 * (np.pi * .9) ** 2 * fx ** 2))); g /= g.std()
    w = (noise(seed + 1, 40) * 5).astype(int); return np.take_along_axis(g, (np.arange(1024)[None] + w) % 1024, 1)
g1 = grain(80); brush = grain(85); crack = np.clip(-g1 - 1.55, 0, 1.2) * np.clip(noise(82, 30) * .7 + .35, 0, 1); flake = np.clip((noise(83, 6) * .55 + noise(84, 2) * .3 - g1 * .25 - 1.95) * 3, 0, 1) * np.clip(noise(86, 45) - .2, 0, 1)
wood = np.array([.40, .345, .285]) * (1 + g1[..., None] * .10); c = np.full((1024, 1024, 3), .86) * (1 + brush[..., None] * .018 + noise(87, 14)[..., None] * .02); c = c * (1 - crack[..., None] * .55); c = c * (1 - flake[..., None]) + wood * flake[..., None]
S[10] = np.clip(c, 0, 1), bumps(brush * .10 - crack * .9 - flake * .55 + g1 * flake * .15, 2.2)                                  # old gloss paint on timber, grain up the picture, .6 m
pit = noise(90, 1.6); rust = np.clip((noise(91, 10) * .6 + noise(92, 3) * .4 - 1.1) * 2.5, 0, 1); c = np.full((1024, 1024, 3), .84) * (1 + noise(93, 3)[..., None] * .05 + noise(94, 30)[..., None] * .06); c = c * (1 - rust[..., None] * .8) + np.array([.46, .27, .16]) * (1 + pit[..., None] * .15) * rust[..., None] * .8
S[11] = np.clip(c, 0, 1), bumps(pit * .12 + noise(95, 5) * .25 - rust * .2 * (1 + pit * .4), 1.6)                                 # cast iron under thick paint, .5 m
def meta(p, normal):
    t = open(G + 'ph_brick_wall_006_nor_gl.jpg.meta').read(); t = '\n'.join(('guid: ' + uuid.uuid5(uuid.NAMESPACE_URL, 'hardgraft/' + os.path.basename(p)).hex) if l.startswith('guid:') else l for l in t.split('\n')).replace('streamingMipmaps: 1', 'streamingMipmaps: 0').replace('maxTextureSize: 2048', 'maxTextureSize: 1024')
    if not normal: t = t.replace('sRGBTexture: 0', 'sRGBTexture: 1').replace('textureType: 1', 'textureType: 0')
    open(p + '.meta', 'w').write(t)
if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    for k, (a, n) in S.items():
        for suffix, im, normal in (('a', a, False), ('n', n, True)):
            p = f'{OUT}k{k}_{suffix}.jpg'; Image.fromarray((im * 255 + 0.5).astype(np.uint8)).save(p, quality=93, subsampling=0); meta(p, normal)
    sheet = Image.new('RGB', (1500, 900))
    for k in S: sheet.paste(Image.open(f'{OUT}k{k}_a.jpg').resize((300, 300)), (k % 5 * 300, k // 5 * 300))
    sheet.save('/tmp/kit.jpg')
