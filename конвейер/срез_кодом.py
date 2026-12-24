# Срез колбасы для сценки резки (24.12.2026, пересмотр мини-игр 2.2; автор дал
# четыре снимка — `референсы/миниигры/нарезка колбасы`): тёмно-розовый фарш,
# светлые куски жира, по кромке шкурка. Срезы лука — картинки автора
# (`модели/еда/onion_2.png`, свежий, и `onion_3.png`, с плесенью).
#   python срез_кодом.py <папка моделей сценок>
# Броски — от зерна: файл выходит байт в байт одинаковым.
import math
import random
import sys

from PIL import Image, ImageDraw, ImageFilter

N = 512        # рисуем крупно, отдаём мелко: зерно мира — квадратами


def срез(зерно):
    сл = random.Random(зерно)
    к = Image.new("RGB", (N, N), (122, 38, 34))
    р = ImageDraw.Draw(к)
    for _ in range(900):                                  # волокна мяса
        x, y, r = сл.randrange(N), сл.randrange(N), сл.uniform(6, 26)
        т = сл.randint(-22, 22)
        р.ellipse((x - r, y - r * 0.6, x + r, y + r * 0.6), fill=(150 + т, 52 + т // 2, 50 + т // 2))
    к = к.filter(ImageFilter.GaussianBlur(5))
    р = ImageDraw.Draw(к)
    for _ in range(95):                                   # жир: неровные куски
        x, y, r = сл.randrange(N), сл.randrange(N), сл.choice((7, 9, 12, 16, 22, 28))
        т = сл.randint(-14, 10)
        углы = 7
        точки = []
        for i in range(углы):
            а = 2 * math.pi * i / углы + сл.uniform(-0.25, 0.25)
            д = r * сл.uniform(0.6, 1.15)
            точки.append((x + д * math.cos(а), y + д * 0.8 * math.sin(а)))
        р.polygon(точки, fill=(232 + т, 196 + т, 186 + т))
    к = к.filter(ImageFilter.GaussianBlur(2))
    р = ImageDraw.Draw(к)
    р.ellipse((6, 6, N - 7, N - 7), outline=(74, 20, 16), width=20)       # шкурка
    return к.resize((96, 96), Image.BOX)


срез(24).save(sys.argv[1] + "/срез_колбаса.png", optimize=False)
