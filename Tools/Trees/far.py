"""Each tree's picture of itself, for when it's further off than its leaves are worth: Resources/Greens/far.png and far.txt.  python3 far.py"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from look import *
import cv2
N = 5; C = 408; NAMES = ['oak.field', 'oak.old', 'beech.park', 'syc.field', 'ash.field', 'oak.wood', 'beech.wood', 'syc.wood', 'ash.wood', 'birch.a', 'birch.b', 'pine', 'alder', 'willow', 'rowan', 'haw.tree', 'holly']
big = np.zeros((N * C, N * C, 4), np.uint8); lines = []
for k, n in enumerate(NAMES):
    s = start(C - 8, C - 8, 24, True); s.view_settings.exposure = 0; o, v = add(n, 0, flat=True); x0, x1, y0, y1, h = v[:, 0].min(), v[:, 0].max(), v[:, 2].min(), v[:, 2].max(), v[:, 1].max(); S = max(x1 - x0, h) * 1.02; cx = float(x0 + x1) / 2
    cam(s, (cx, -200, S / 2), (cx, 0, S / 2), ortho=float(S)); s.render.image_settings.file_format = 'PNG'; s.render.image_settings.color_mode = 'RGBA'; s.render.filepath = '/tmp/far.png'; bpy.ops.render.render(write_still=True)
    q = cv2.imread('/tmp/far.png', -1).astype(np.float32); a = q[..., 3:] / 255; m = (a > .4).astype(np.float32); f = q[..., :3] * m; b = cv2.GaussianBlur(f, (0, 0), 6) / np.maximum(cv2.GaussianBlur(m, (0, 0), 6), 1e-3)[..., None]; mean = q[..., :3][m[..., 0] > 0].mean(0); near = cv2.GaussianBlur(m, (0, 0), 6)[..., None]; rgb = np.where(m > 0, q[..., :3], np.where(near > .01, b, mean))
    cell = np.dstack([rgb, q[..., 3]]); j, i = divmod(k, N); full = np.zeros((C, C, 4), np.float32); full[..., :3] = mean; full[4:C - 4, 4:C - 4] = cell; big[j * C:(j + 1) * C, i * C:(i + 1) * C] = np.clip(full, 0, 255)
    lines.append(f'{n} {k} {S:.2f} {cx:.2f}')
D_ = D; cv2.imwrite(D_ + 'far.png', big); open(D_ + 'far.txt', 'w').write('# plant, which square (five across, from the top), metres across, middle.  Tools/Trees/far.py\n' + '\n'.join(lines) + '\n')
