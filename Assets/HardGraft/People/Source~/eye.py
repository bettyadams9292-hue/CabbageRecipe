import bpy, sys, numpy as np
src, out = sys.argv[-2:]
i = bpy.data.images.load(src); w, h = i.size; p = np.empty(w*h*4, np.float32); i.pixels.foreach_get(p); p = p.reshape(h, w, 4)
y, x = np.mgrid[0:h, 0:w]; r = np.hypot(x - w/2 + .5, y - h/2 + .5) / w * 2048
g = p[..., :3].mean(-1, keepdims=True); k = np.clip((345 - r) / 12, 0, 1)[..., None]
p[..., :3] = p[..., :3]*(1-k) + g*.55*k                      # the painted blue iris: plain grey, only ever a base for the dyed one
b = np.clip((140 - r) / 6, 0, 1)[..., None]; p[..., :3] *= 1 - b   # a true black pupil, wide enough to sit under the iris's soft edge
i.pixels.foreach_set(p.ravel()); i.filepath_raw = out; i.file_format = 'PNG'; i.save(); print('eye ok', w, h)
