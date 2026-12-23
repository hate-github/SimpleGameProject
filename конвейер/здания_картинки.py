# Мозаики на школе и больнице и сажа над окнами соседнего подъезда (23.12.2026).
# Панно выложено плиткой: рисунок — крупно, потом каждая плитка берёт один цвет
# из палитры и чуть свой тон; местами плитка выпала — под ней раствор.
#   python здания_картинки.py <папка>
import math
import os
import sys
import numpy as np
from PIL import Image, ImageDraw
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from текстуры import шум, цвет, ступень

К = 10            # точек рисунка на плитку
П = 5             # точек картинки на плитку


def выложить(рисунок, seed, дыры):
    w, h = рисунок.size[0] // К, рисунок.size[1] // К
    а = np.asarray(рисунок.resize((w, h), Image.BOX), float) / 255
    г = np.random.default_rng(seed)
    а = а * (0.86 + 0.24 * г.random((h, w, 1))) + (г.random((h, w, 3)) - 0.5) * 0.05
    б = np.repeat(np.repeat(а, П, 0), П, 1)
    шов = np.zeros((h * П, w * П), bool)
    шов[::П, :] = шов[:, ::П] = True
    раствор = np.array(цвет("#8a857b"))
    б[шов] = б[шов] * 0.45 + раствор * 0.3
    # выпавшая плитка — пятнами, гуще у низа и у краёв
    ш = шум(256, 2.2, (1, 1), seed + 1)
    ш = np.asarray(Image.fromarray((ш * 255).astype(np.uint8)).resize((w, h), Image.BILINEAR), float) / 255
    край = np.minimum(np.minimum(np.arange(w)[None, :], w - 1 - np.arange(w)[None, :]) / 8, (h - 1 - np.arange(h)[:, None]) / 14)
    нет = ш + 0.16 * np.clip(1 - край, 0, 1) > дыры
    нет = np.repeat(np.repeat(нет, П, 0), П, 1)
    б[нет] = раствор * (0.72 + 0.2 * г.random((нет.sum(), 1)))
    # потёки сверху
    т = шум(256, 1.6, (8.0, 0.5), seed + 2)
    т = np.asarray(Image.fromarray((т * 255).astype(np.uint8)).resize((w * П, h * П), Image.BILINEAR), float) / 255
    б = б * (1 - 0.3 * ступень(т, 0.55, 0.85))[..., None]
    return Image.fromarray((np.clip(б, 0, 1) * 255).astype(np.uint8), "RGB")


def лучи(р, c, r0, r1, n, краска, пол=0.09):
    for i in range(n):
        a = 2 * math.pi * i / n
        р.polygon([(c[0] + r0 * math.cos(a - пол), c[1] + r0 * math.sin(a - пол)),
                   (c[0] + r1 * math.cos(a - пол * 0.6), c[1] + r1 * math.sin(a - пол * 0.6)),
                   (c[0] + r1 * math.cos(a + пол * 0.6), c[1] + r1 * math.sin(a + пол * 0.6)),
                   (c[0] + r0 * math.cos(a + пол), c[1] + r0 * math.sin(a + пол))], fill=краска)


def школа():
    """Знания и космос: раскрытая книга, из неё — ракета, солнце, атом."""
    w, h = 72 * К, 66 * К
    im = Image.new("RGB", (w, h), "#24587c")
    р = ImageDraw.Draw(im)
    m = lambda *т: [(x * К, y * К) for x, y in т]
    р.polygon(m((0, 0), (72, 0), (72, 12), (0, 34)), fill="#173a5c")
    лучи(р, (15 * К, 16 * К), 8 * К, 15 * К, 14, "#d9902c")
    р.ellipse(m((8, 9), (22, 23)), fill="#e8b83c")
    # планета с кольцом
    р.ellipse(m((50, 34), (62, 46)), fill="#b0482c")
    for k in range(-1, 2):
        р.arc(m((44, 36 + k * 0.4), (68, 44 + k * 0.4)), 0, 200, fill="#e0c06a", width=К)
    for x, y in ((34, 6), (62, 22), (28, 30), (66, 10), (6, 40), (40, 16)):
        р.rectangle(m((x, y), (x + 1.4, y + 1.4)), fill="#eee6cc")
    # ракета по дуге из книги
    for i, к in enumerate(("#c43a24", "#d9782c", "#e8b83c")):
        р.polygon(m((33 + i, 52), (39 - i, 52), (49 - i * 0.3, 27), (45 + i * 0.3, 25)), fill=к)
    р.polygon(m((44, 26), (50, 28.5), (57, 13), (57, 4), (51.5, 10)), fill="#e6e0d0")
    р.polygon(m((57, 13), (57, 4), (51.5, 10)), fill="#c43a24")
    р.polygon(m((44, 26), (41, 28), (46, 18)), fill="#c43a24")
    р.polygon(m((50, 28.5), (54, 30), (54.5, 20)), fill="#c43a24")
    р.ellipse(m((50, 13.5), (53.6, 17.1)), fill="#24587c")
    # книга
    р.polygon(m((36, 60), (36, 50), (22, 46), (6, 49), (6, 60), (22, 57)), fill="#eee6cc")
    р.polygon(m((36, 60), (36, 50), (50, 46), (66, 49), (66, 60), (50, 57)), fill="#d8ccaa")
    for i in range(3):
        р.line(m((11, 51.6 + i * 2.5), (22, 49.6 + i * 2.5), (32, 52 + i * 2.5)), fill="#8a5a3a", width=К)
        р.line(m((40, 52 + i * 2.5), (50, 49.6 + i * 2.5), (61, 51.6 + i * 2.5)), fill="#8a5a3a", width=К)
    р.rectangle(m((0, 61), (72, 66)), fill="#7a2418")
    # атом слева
    for угол in (0, 60, 120):
        э = Image.new("L", (24 * К, 24 * К))
        ImageDraw.Draw(э).ellipse([2 * К, 8.5 * К, 22 * К, 15.5 * К], outline=255, width=К)
        э = э.rotate(угол, Image.BICUBIC)
        im.paste("#d8ccaa", (int(8 * К), int(24 * К)), э)
    р.ellipse(m((18, 34), (22, 38)), fill="#c43a24")
    return im


def больница():
    """Чаша со змеёй в ладонях и солнце над ними."""
    w, h = 36 * К, 66 * К
    im = Image.new("RGB", (w, h), "#2f6a62")
    р = ImageDraw.Draw(im)
    m = lambda *т: [(x * К, y * К) for x, y in т]
    р.polygon(m((0, 0), (36, 0), (36, 26), (0, 18)), fill="#1f4c4c")
    лучи(р, (18 * К, 12 * К), 7 * К, 14 * К, 12, "#d9902c")
    р.ellipse(m((11.5, 5.5), (24.5, 18.5)), fill="#e8b83c")
    # чаша
    р.chord(m((9, 21), (27, 39)), 0, 180, fill="#eee6cc")
    р.rectangle(m((16.8, 38), (19.2, 51)), fill="#eee6cc")
    р.polygon(m((12, 53), (24, 53), (20, 50), (16, 50)), fill="#eee6cc")
    # змея вокруг ножки и над краем
    т = [(18 + (5.2 - 0.05 * i) * math.sin(i * 0.33), 51 - i * 0.62) for i in range(40)]
    р.line(m(*т), fill="#b0482c", width=int(2.2 * К), joint="curve")
    x, y = т[-1]
    р.ellipse(m((x - 2.4, y - 1.8), (x + 2.4, y + 1.8)), fill="#c43a24")
    # ладони
    for s in (-1, 1):
        р.polygon(m((18 + s * 2, 60), (18 + s * 15, 44), (18 + s * 17, 45), (18 + s * 16, 56), (18 + s * 7, 66), (18, 66)), fill="#d8a878")
        for k in range(3):
            р.line(m((18 + s * (10 + k * 2), 52 - k * 2), (18 + s * (13 + k * 1.6), 47 - k * 1.2)), fill="#9a6a48", width=К)
    р.rectangle(m((0, 63), (36, 66)), fill="#7a2418")
    return im


def сажа(папка):
    """Язык копоти над окном: внизу шире окна, кверху сходит и бледнеет."""
    n = 128
    y, x = np.mgrid[0:n, 0:n] / (n - 1)
    u, верх = np.abs(x - 0.5) * 2, 1 - y
    ш = шум(256, 1.9, (0.7, 2.2), 77)[:n, :n]
    край = 0.92 - 0.55 * верх ** 1.4 + (ш - 0.5) * 0.5
    а = ступень(край - u, 0.0, 0.3) * (1 - ступень(верх + (ш - 0.5) * 0.5, 0.45, 1.0))
    а *= np.clip(верх / 0.03, 0, 1)
    з = np.zeros((n, n, 4))
    з[..., :3] = np.array(цвет("#0e0c0b"))
    з[..., 3] = np.clip(а, 0, 1) * 0.94
    Image.fromarray((з * 255).astype(np.uint8), "RGBA").save(os.path.join(папка, "soot.png"))


if __name__ == "__main__":
    куда = sys.argv[1]
    os.makedirs(куда, exist_ok=True)
    выложить(школа(), 81, 0.80).save(os.path.join(куда, "mosaic_school.jpg"), quality=78)
    выложить(больница(), 91, 0.80).save(os.path.join(куда, "mosaic_hospital.jpg"), quality=78)
    сажа(куда)
    print("здания: две мозаики и сажа")
