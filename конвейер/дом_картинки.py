# Две картинки для дома (30.12.2026): бумажная полоса «ОПЕЧАТАНО» с печатью ЖЭКа и пятно сбитой штукатурки у соседа за стеной.
#   python дом_картинки.py        → дом_картинки/опечатано.jpg, штукатурка.png
import math, os, random
from PIL import Image, ImageDraw, ImageFont, ImageFilter

КУДА = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'дом_картинки')
os.makedirs(КУДА, exist_ok=True)
rng = random.Random(31)


def грязь(и, сила):
    ш = Image.effect_noise(и.size, сила).convert('L').filter(ImageFilter.GaussianBlur(1.2))
    return Image.blend(и, Image.merge('RGB', [ш] * 3), 0.10)


и = Image.new('RGB', (640, 128), (226, 220, 200))
д = ImageDraw.Draw(и)
ф = lambda k, имя='times.ttf': ImageFont.truetype('C:/Windows/Fonts/' + имя, k)
д.text((228, 16), 'ОПЕЧАТАНО', fill=(40, 38, 42), font=ф(54, 'timesbd.ttf'))
д.text((230, 82), 'ЖЭК   «___» ___________   подпись', fill=(60, 58, 62), font=ф(22))
т = [(520 + i * 5, 92 + 9 * math.sin(i * 0.9) - i * 0.6) for i in range(20)]      # закорючка
д.line(т, fill=(40, 52, 130), width=2)
печать = Image.new('RGBA', (150, 150), (0, 0, 0, 0))
п = ImageDraw.Draw(печать)
синий = (52, 66, 150, 210)
п.ellipse((6, 6, 144, 144), outline=синий, width=5)
п.ellipse((34, 34, 116, 116), outline=синий, width=3)
for k, б in enumerate('ЖИЛИЩНО-ЭКСПЛУАТАЦИОННАЯ КОНТОРА * '):
    a = 2 * math.pi * k / 35 - math.pi / 2
    б_ = Image.new('RGBA', (30, 30), (0, 0, 0, 0))
    ImageDraw.Draw(б_).text((15, 15), б, fill=синий, font=ф(15, 'arialbd.ttf'), anchor='mm')
    б_ = б_.rotate(-math.degrees(a) - 90, resample=Image.BICUBIC)
    печать.alpha_composite(б_, (int(75 + 55 * math.cos(a)) - 15, int(75 + 55 * math.sin(a)) - 15))
п.text((75, 75), 'ЖЭК', fill=синий, font=ф(30, 'arialbd.ttf'), anchor='mm')
печать = печать.rotate(14, resample=Image.BICUBIC)
и.paste(печать, (46, -11), печать)
и = грязь(и, 60)
д = ImageDraw.Draw(и)
for _ in range(26):                                          # подтёки клея и сгибы
    x = rng.randrange(640)
    д.line((x, 0, x + rng.randint(-14, 14), 128), fill=(200, 192, 168), width=1)
и.save(os.path.join(КУДА, 'опечатано.jpg'), quality=92)

# штукатурка: рваное пятно, внутри — цемент с выбоинами, край обоев надорван
Р = 384
м = Image.new('L', (Р, Р), 0)
д = ImageDraw.Draw(м)
углы = []
for i in range(46):
    a = 2 * math.pi * i / 46
    r = 118 + 30 * math.sin(a * 2 + 0.6) + 16 * math.sin(a * 5 + 1.3) + rng.uniform(-15, 15)
    углы.append((Р / 2 + r * math.cos(a), Р / 2 + r * 1.1 * math.sin(a)))
д.polygon(углы, fill=255)
край = м.filter(ImageFilter.MaxFilter(13))
низ = Image.effect_noise((Р, Р), 90).convert('L').filter(ImageFilter.GaussianBlur(2.2))
тело = Image.merge('RGB', [низ.point(lambda v, k=k: int(k + (v - 128) * 0.55)) for k in (142, 136, 124)])
д = ImageDraw.Draw(тело)
for _ in range(34):                                          # вмятины от ударов — гуще в середине
    x, y, r = rng.gauss(Р / 2, 42), rng.gauss(Р / 2, 42), rng.uniform(5, 15)
    д.ellipse((x - r, y - r * 0.8, x + r, y + r * 0.8), fill=(104, 98, 88))
    д.ellipse((x - r * 0.7, y - r * 0.3, x + r * 0.9, y + r), fill=(120, 114, 102))
тело = тело.filter(ImageFilter.GaussianBlur(1.4))
бумага = Image.new('RGB', (Р, Р), (214, 206, 186))
и = Image.composite(тело, бумага, м)
и.putalpha(край)
и.save(os.path.join(КУДА, 'штукатурка.png'))
