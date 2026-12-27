"""number plates to any text, British layout: 520 x 111 mm, characters 79 x 50, black on white in front and on yellow behind.
In the game the shader draws the characters from the text itself, so nothing here is needed there; this is for the workshop."""
import sys, os
from PIL import Image, ImageDraw, ImageFont
STROKES = None
def font(px):
    for p in ('/usr/share/fonts/truetype/liberation/LiberationSansNarrow-Bold.ttf', '/usr/share/fonts/truetype/dejavu/DejaVuSansCondensed-Bold.ttf', r'C:\Windows\Fonts\ARIALNB.TTF', r'C:\Windows\Fonts\arialbd.ttf'):
        if os.path.exists(p): return ImageFont.truetype(p, px)
def clean(t): return ''.join(c for c in t.upper() if c.isalnum())[:7]
def plate(text, back, w=1560, h=333):
    mm = w / 520; im = Image.new('RGB', (w, h), back); d = ImageDraw.Draw(im); t = clean(text); std = len(t) == 7 and t[:2].isalpha() and t[2:4].isdigit(); cw, ch, gap, sp = 50 * mm, 79 * mm, 11 * mm, 33 * mm; tot = len(t) * cw + (len(t) - 1) * gap + (sp - gap if std else 0); x = (w - tot) / 2; f = font(400)
    for i, c in enumerate(t):
        g = Image.new('L', (700, 700), 0); ImageDraw.Draw(g).text((150, 100), c, 255, font=f); B = g.getbbox(); H_ = Image.new('L', (700, 700), 0); ImageDraw.Draw(H_).text((150, 100), 'H', 255, font=f); hb = H_.getbbox(); over = 1.06 if c == 'Q' else 1; g = g.crop((B[0], hb[1], B[2], B[3] if c == 'Q' else hb[3])); k = .30 if c in 'I1' else 1; W = int(cw * k); g = g.resize((W, int(ch * over)), Image.LANCZOS); im.paste((14, 14, 15), (int(x + (cw - W) / 2), int((h - ch) / 2 - 4 * mm)), g); x += cw + (sp if std and i == 3 else gap)
    s = 'HARD GRAFT MOTORS  NORTH BRACK'; f2 = font(int(9 * mm)); b = d.textbbox((0, 0), s, font=f2); d.text(((w - b[2]) / 2, h - 13.5 * mm), s, (60, 60, 60), font=f2); return im
def sheet(text, out): plate(text, (232, 232, 226)).save(os.path.join(out, 'plate_front.png')); plate(text, (240, 184, 20)).save(os.path.join(out, 'plate_rear.png'))
def sidewall(out, words=('MARRA  GRIPWELL', '225/45 R17  91W', 'MARRA  GRIPWELL', 'RADIAL  TUBELESS')):
    """what's moulded on a tyre's side: angle across, radius up"""
    im = Image.new('L', (4096, 128), 0); d = ImageDraw.Draw(im); f = font(84); g = font(46)
    for i, t in enumerate(words): q = f if i % 2 == 0 else g; b = d.textbbox((0, 0), t, font=q); d.text((512 + i * 1024 - (b[2] - b[0]) / 2, 64 - (b[3] + b[1]) / 2), t, 255, font=q)
    im.save(os.path.join(out, 'tyre_side.png'))
if __name__ == '__main__': (sheet(sys.argv[1], sys.argv[2]), sidewall(sys.argv[2]))
