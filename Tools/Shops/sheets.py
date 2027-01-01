"""sheets.py <folder of Logs/windows>: our real shops, photographed by Hard Graft > Audit > Photograph the shop windows, onto the sheets the town's shut shops show (Resources/World/ShopDisplays, ShopDisplays2, ShopDoors, PubWindow).
Trades we haven't fitted out yet (clothes, sports: those are Derek's) keep the picture they had from windows.py."""
import sys
from PIL import Image, ImageEnhance
F = sys.argv[1]; R = 'Assets/HardGraft/Resources/World/'
def pic(n, w, h): return Image.open(f'{F}/{n}.png').convert('RGB').resize((w, h), Image.LANCZOS)
a = Image.open(R + 'ShopDisplays.png').convert('RGB'); b = Image.open(R + 'ShopDisplays2.png').convert('RGB'); c = Image.open(R + 'ShopDoors.png').convert('RGB')
for k, n in {0: '0-0', 1: '1-0', 2: '2-0', 3: '3-0', 4: '4-0', 5: '5-0', 6: '6-0', 7: '7-0', 10: '10-0', 12: '12-0', 22: '22-0', 8: '8-0', 9: '9-0', 11: '11-0', 14: '103-0', 15: '15-0', 16: 'office-0', 17: 'office-1', 18: 'office-2', 19: 'office-3', 20: '20-0', 23: 'office-4'}.items(): a.paste(pic('win-' + n, 768, 576), (k % 4 * 768, k // 4 * 576))
for k, n in {25: '25-0', 26: '26-0', 27: '27-0', 28: '28-0', 29: '29-0', 30: '30-0', 31: '31-0', 32: '32-0'}.items(): b.paste(pic('win-' + n, 768, 576), ((k - 25) % 4 * 768, (k - 25) // 4 * 576))
for k, n in {0: '2-0', 1: '103-0', 3: '9-0', 4: 'pub.a', 5: '20-0', 6: '25-0', 7: '0-0'}.items(): c.paste(pic('door-' + n, 384, 896), (k * 384, 0))
a.save(R + 'ShopDisplays.png', optimize=True); b.save(R + 'ShopDisplays2.png', optimize=True); c.save(R + 'ShopDoors.png', optimize=True); pic('win-pub.a', 768, 576).save(R + 'PubWindow.png', optimize=True)
for k, n in (('34-0', 'ShopTravel'), ('35-0', 'ShopFlorist')): pic('win-' + k, 768, 576).save(R + n + '.png', optimize=True)
