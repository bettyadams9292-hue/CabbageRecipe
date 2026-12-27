"""
CaliLabs FM artwork (radio/library.ts): the station's logo, the phone app's icon, and a cover for each song cut
from Leeko's own painted streets (public/art/menu), darkened, with the title set in Big Shoulders and a thin
blood-red rule. Run from the repo root:  python3 tools/radio/art.py
Add a song: give it an entry in COVERS (its id, title, artist and which street painting to crop, and where).
"""
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageEnhance
import os

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, 'public/art/radio')
FONT = os.path.join(ROOT, 'public/fonts/BigShoulders.woff')
INTER = os.path.join(ROOT, 'public/fonts/Inter-Bold.woff')
RED = (200, 22, 32)
OFF = (240, 236, 228)
INK = (12, 12, 14)

# id, title, artist, street painting, crop centre (0..1 across)
COVERS = [
    ('hard_graft_pays_off', 'HARD GRAFT PAYS OFF', 'LEEKO', 'street-2.webp', 0.36),
    ('backstreet_mood', 'BACKSTREET MOOD', 'LEEKO', 'street-4.webp', 0.62),
    ('hard_graft', 'HARD GRAFT', 'LEEKO', 'street-1.webp', 0.5),
    ('whompa_stompa', 'WHOMPA STOMPA', 'LEEKO', 'street-3.webp', 0.3),
    ('bottle_shop_philosopher', 'BOTTLE SHOP PHILOSOPHER', 'LEEKO', 'street-3.webp', 0.75),
    ('bella_and_stella', 'BELLA AND STELLA', 'LEEKO', 'street-1.webp', 0.15),
    # Leeko's next twelve (4 Dec 2026).
    ('no_handouts', "NO HANDOUTS", 'LEEKO', 'street-2.webp', 0.12),
    ('council_estate_royalty', "COUNCIL ESTATE ROYALTY", 'LEEKO', 'street-4.webp', 0.25),
    ('mouth_full_of_trouble', "MOUTH FULL OF TROUBLE", 'LEEKO', 'street-1.webp', 0.82),
    ('whos_that_then', "WHO'S THAT THEN?", 'LEEKO', 'street-3.webp', 0.5),
    ('say_less', "SAY LESS", 'LEEKO', 'street-2.webp', 0.62),
    ('last_bus_home', "LAST BUS HOME", 'LEEKO', 'street-4.webp', 0.88),
    ('no_visitors', "NO VISITORS", 'LEEKO', 'street-1.webp', 0.35),
    ('estate_politics', "ESTATE POLITICS", 'LEEKO', 'street-3.webp', 0.1),
    ('loose_talk', "LOOSE TALK", 'LEEKO', 'street-2.webp', 0.88),
    ('all_mouth', "ALL MOUTH", 'LEEKO', 'street-4.webp', 0.45),
    ('bomboclaat_christmas', "BOMBOCLAAT CHRISTMAS", 'LEEKO', 'street-3.webp', 0.95),
    ('high_street_stories', "HIGH STREET STORIES (NE28)", 'LEEKO', 'street-1.webp', 0.65),
    # Leeko's next five (5 Dec 2026).
    ('still_building', "LEEKO STILL BUILDING", 'LEEKO', 'street-2.webp', 0.48),
    ('deccas_lost_the_plot', "DECCA'S LOST THE PLOT", 'LEEKO', 'street-4.webp', 0.08),
    ('what_if_though', "DECCA: WHAT IF THOUGH", 'LEEKO', 'street-3.webp', 0.62),
    ('stack_ps_cut', "STACK P'S CUT", 'LEEKO', 'street-1.webp', 0.95),
    ('left_right_goodnight', "LEFT RIGHT GOODNIGHT", 'LEEKO', 'street-4.webp', 0.7),
    # Leeko's next ten (13 Dec 2026).
    ('brasil_to_the_toon', "BRASIL TO THE TOON", 'VINI X MAD DECCA', 'street-4.webp', 0.1),
    ('international_business', "INTERNATIONAL BUSINESS", 'LEEKO', 'street-1.webp', 0.05),
    ('white_boy_wasted', "WHITE BOY WASTED", 'LEEKO', 'street-3.webp', 0.4),
    ('cash_is_king', "CASH IS KING (YORKSHIRE MIX)", 'DECCA', 'street-2.webp', 0.25),
    ('fucking_fried_ii', "FUCKING FRIED II", 'LEEKO', 'street-4.webp', 0.72),
    ('different_calibre', "DIFFERENT CALIBRE", 'LEEKO', 'street-1.webp', 0.95),
    ('fucking_fried', "FUCKING FRIED", 'LEEKO', 'street-3.webp', 0.62),
    ('swing_then', "SWING THEN", 'DECCA', 'street-2.webp', 0.75),
    ('get_fcked', "GET F*CKED", 'LEEKO', 'street-4.webp', 0.35),
    ('worldwide_squelch', "WORLDWIDE SQUELCH", 'LEEKO', 'street-1.webp', 0.55),
]

def font(path, size):
    return ImageFont.truetype(path, size)

def fit_text(draw, text, path, max_w, start):
    size = start
    while size > 20:
        f = font(path, size)
        if draw.textlength(text, font=f) <= max_w:
            return f
        size -= 4
    return font(path, size)

def cover(cid, title, artist, street, cx, S=512):
    src = Image.open(os.path.join(ROOT, 'public/art/menu', street)).convert('RGB')
    w, h = src.size
    side = h
    left = int(max(0, min(w - side, cx * w - side / 2)))
    img = src.crop((left, 0, left + side, side)).resize((S, S), Image.LANCZOS)
    img = ImageEnhance.Color(img).enhance(0.55)
    img = ImageEnhance.Brightness(img).enhance(0.62)
    # A shade from the bottom so the title reads; grain so it's not a flat photo.
    shade = Image.new('L', (S, S))
    sd = ImageDraw.Draw(shade)
    for y in range(S):
        sd.line([(0, y), (S, y)], fill=int(230 * max(0, (y / S - 0.35) / 0.65) ** 1.4))
    img = Image.composite(Image.new('RGB', (S, S), INK), img, shade)
    d = ImageDraw.Draw(img)
    f = fit_text(d, title, FONT, S - 64, 96)
    lines = [title]
    if d.textlength(title, font=f) > S - 64 or f.size < 60:
        words = title.split()
        # Split where the two lines come out most even.
        mid = min(range(1, len(words)), key=lambda i: abs(len(' '.join(words[:i])) - len(' '.join(words[i:]))))
        lines = [' '.join(words[:mid]), ' '.join(words[mid:])]
        f = fit_text(d, max(lines, key=len), FONT, S - 64, 110)
    y = S - 70 - len(lines) * (f.size * 0.92)
    for ln in lines:
        d.text((32, y), ln, font=f, fill=OFF)
        y += f.size * 0.92
    d.rectangle([32, S - 58, 96, S - 54], fill=RED)
    d.text((32, S - 46), artist, font=font(INTER, 22), fill=(200, 196, 188))
    d.text((S - 32, S - 46), 'CALILABS FM', font=font(INTER, 16), fill=RED, anchor='ra')
    img.save(os.path.join(OUT, f'{cid}.webp'), quality=86)

def logo(S=512):
    """The station's mark: CALILABS over FM, a broadcast arc, on charcoal."""
    img = Image.new('RGB', (S, S), (18, 18, 20))
    d = ImageDraw.Draw(img)
    # Concrete-ish noise so it isn't a flat fill.
    noise = Image.effect_noise((S, S), 18).convert('L').filter(ImageFilter.GaussianBlur(0.6))
    img = Image.composite(Image.new('RGB', (S, S), (30, 30, 34)), img, noise.point(lambda v: int(v * 0.35)))
    d = ImageDraw.Draw(img)
    cx = S // 2
    for i, r in enumerate([46, 78, 110]):
        d.arc([cx - r, 176 - r, cx + r, 176 + r], 215, 325, fill=RED if i == 0 else (120, 18, 24), width=10)
    d.ellipse([cx - 14, 162, cx + 14, 190], fill=RED)
    f = fit_text(d, 'CALILABS', FONT, S - 96, 140)
    d.text((cx, 290), 'CALILABS', font=f, fill=OFF, anchor='mm')
    d.rectangle([cx - 110, 356, cx + 110, 362], fill=RED)
    d.text((cx, 418), 'FM', font=font(FONT, 92), fill=RED, anchor='mm')
    img.save(os.path.join(OUT, 'calilabs_fm.webp'), quality=90)
    # The phone's app icon: the mark alone, rounded square, as the other painted app icons are cut.
    ic = Image.new('RGBA', (256, 256), (0, 0, 0, 0))
    base = Image.new('RGBA', (256, 256), (20, 20, 22, 255))
    bd = ImageDraw.Draw(base)
    for i, r in enumerate([36, 58, 80]):
        bd.arc([128 - r, 96 - r, 128 + r, 96 + r], 210, 330, fill=RED if i == 0 else (140, 20, 28), width=8)
    bd.ellipse([118, 86, 138, 106], fill=RED)
    bd.text((128, 168), 'FM', font=font(FONT, 92), fill=OFF, anchor='mm')
    bd.rectangle([84, 214, 172, 218], fill=RED)
    mask = Image.new('L', (256, 256), 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, 255, 255], 54, fill=255)
    ic.paste(base, (0, 0), mask)
    ic.save(os.path.join(ROOT, 'public/icons/hg/calilabs_fm.webp'), quality=92)

if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    # Songs with Leeko's own cover (tools/radio/install_covers.py) are left as they are.
    keep_path = os.path.join(ROOT, 'tools/radio/leeko_covers.txt')
    keep = set(open(keep_path).read().split()) if os.path.exists(keep_path) else set()
    for c in COVERS:
        if c[0] not in keep:
            cover(*c)
    logo()
    print('wrote', sum(c[0] not in keep for c in COVERS), 'covers (Leeko drew', len(keep), 'himself), the logo and the app icon')
