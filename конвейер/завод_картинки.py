# Мозаика на заводоуправлении «Вектора-3» и лист доски почёта (23.12.2026).
# Мозаика — плиткой, как на школе (`здания_картинки.py`); портреты на доске —
# выцветшие, без лиц: кто там был, уже не разобрать.
#   python завод_картинки.py <папка>
import math
import os
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from здания_картинки import К, выложить, лучи
from текстуры import шум


def наука():
    """Рука с колбой, над колбой атом, вокруг лучи; понизу — корпуса с трубой."""
    w, h = 36 * К, 54 * К
    im = Image.new("RGB", (w, h), "#1f4a6e")
    р = ImageDraw.Draw(im)
    m = lambda *т: [(x * К, y * К) for x, y in т]
    лучи(р, (18 * К, 14 * К), 10 * К, 34 * К, 16, "#2f6a94", 0.1)
    for угол in (0, 60, 120):
        э = Image.new("L", (28 * К, 28 * К))
        ImageDraw.Draw(э).ellipse([2 * К, 9.6 * К, 26 * К, 18.4 * К], outline=255, width=int(1.2 * К))
        э = э.rotate(угол, Image.BICUBIC)
        im.paste("#e8dcb8", (int(4 * К), 0), э)
    р.ellipse(m((15, 11), (21, 17)), fill="#c43a24")
    for x, y in ((5, 8), (30, 9), (18, 26)):
        р.ellipse(m((x, y), (x + 2, y + 2)), fill="#e8b83c")
    # колба
    р.polygon(m((15.5, 27), (20.5, 27), (20.5, 32), (26, 41), (10, 41), (15.5, 32)), fill="#d8e4dc")
    р.polygon(m((13, 36), (23, 36), (26, 41), (10, 41)), fill="#d9902c")
    р.rectangle(m((14.6, 26), (21.4, 27.6)), fill="#d8e4dc")
    for x, y in ((14, 38), (19, 37.4), (22, 39)):
        р.ellipse(m((x, y), (x + 1.4, y + 1.4)), fill="#f0d488")
    # ладонь снизу
    р.polygon(m((6, 44), (10, 41), (26, 41), (30, 44), (27, 47), (22, 48), (22, 54), (12, 54), (12, 48)), fill="#d8a878")
    for x in (11, 15, 19, 23):
        р.line(m((x, 41.6), (x + 0.6, 45)), fill="#9a6a48", width=К)
    # завод по краям
    р.rectangle(m((0, 47), (9, 54)), fill="#7a2418")
    р.rectangle(m((26, 47), (36, 54)), fill="#7a2418")
    р.rectangle(m((2, 38), (4.4, 47)), fill="#a83a26")
    р.rectangle(m((31, 40), (33.4, 47)), fill="#a83a26")
    for x in (1.5, 5, 28, 31.5):
        р.rectangle(m((x, 49), (x + 2, 51)), fill="#e8b83c")
    return im


def почёт():
    """Лист 3.2 × 1.4 м: два ряда по шесть портретов; одного нет — прямоугольник клея."""
    k = 160
    w, h = int(3.2 * k), int(1.4 * k)
    г = np.random.default_rng(7)
    im = Image.new("RGB", (w, h), "#b9ae94")
    р = ImageDraw.Draw(im)
    for ряд in range(2):
        for i in range(6):
            x0, y0 = int((0.1 + i * 0.51) * k), int((0.07 + ряд * 0.67) * k)
            x1, y1 = x0 + int(0.42 * k), y0 + int(0.5 * k)
            if (ряд, i) == (1, 3):
                р.rectangle((x0, y0, x1, y1), fill="#cdbf9f")
                for _ in range(9):
                    a, b = г.integers(x0 + 4, x1 - 8), г.integers(y0 + 4, y1 - 8)
                    р.ellipse((a, b, a + 7, b + 5), fill="#a8987a")
                continue
            фон = ("#7d8b8c", "#8c8574", "#768478")[int(г.integers(0, 3))]
            р.rectangle((x0 - 2, y0 - 2, x1 + 2, y1 + 2), fill="#ece4cf")
            р.rectangle((x0, y0, x1, y1), fill=фон)
            cx = (x0 + x1) // 2
            костюм = ("#33383d", "#4a4038", "#3a4a44", "#5a3030")[int(г.integers(0, 4))]
            р.pieslice((x0 + 5, y1 - 32, x1 - 5, y1 + 36), 180, 360, fill=костюм)
            р.polygon(((cx - 8, y1 - 31), (cx + 8, y1 - 31), (cx, y1 - 12)), fill="#d8d2c0")
            р.rectangle((cx - 6, y1 - 42, cx + 6, y1 - 28), fill="#b89c80")
            р.ellipse((cx - 13, y0 + 12, cx + 13, y0 + 46), fill="#c8ac90")
            волос = ("#3a3028", "#5c4c3c", "#8a8478")[int(г.integers(0, 3))]
            р.chord((cx - 15, y0 + 8, cx + 15, y0 + 40), 175, 365, fill=волос)
            if i % 3 == 1:
                р.ellipse((cx - 17, y0 + 14, cx - 9, y0 + 40), fill=волос)
                р.ellipse((cx + 9, y0 + 14, cx + 17, y0 + 40), fill=волос)
            р.rectangle((x0 + 6, y1 + 6, x1 - 6, y1 + 9), fill="#5a5244")          # подпись — строкой, не словами
            р.rectangle((x0 + 14, y1 + 12, x1 - 14, y1 + 14), fill="#7a705c")
    а = np.asarray(im.filter(ImageFilter.GaussianBlur(0.7)), float) / 255
    ш = шум(512, 1.8, (1, 1), 17)[:h, :w]
    т = шум(512, 1.6, (6.0, 0.4), 23)[:h, :w]
    блик = np.clip((ш - 0.45) * 1.6, 0, 0.55)[..., None]
    а = а * (1 - блик) + np.array([0.78, 0.76, 0.70]) * блик
    а *= (1 - 0.35 * np.clip((т - 0.55) * 3, 0, 1))[..., None]
    return Image.fromarray((np.clip(а, 0, 1) * 255).astype(np.uint8), "RGB")


if __name__ == "__main__":
    куда = sys.argv[1]
    os.makedirs(куда, exist_ok=True)
    выложить(наука(), 61, 0.80).save(os.path.join(куда, "mosaic_plant.jpg"), quality=78)
    почёт().save(os.path.join(куда, "honor.jpg"), quality=82)
    print("завод: мозаика и доска почёта")
