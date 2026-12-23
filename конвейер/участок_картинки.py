# Картинки участка (23.12.2026): стенд «их разыскивает полиция» и зарубки на стене
# камеры. Лица на стенде — выцветшие, без черт; одна карточка пустая.
#   python участок_картинки.py <папка>
import os
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from текстуры import шум

ШРИФТ = "C:/Windows/Fonts/arialbd.ttf"


def розыск():
    """Стенд 1.7 × 1.15 м: шапка, два ряда по четыре фоторобота. Восьмая — без лица."""
    k = 300
    w, h = int(1.7 * k), int(1.15 * k)
    г = np.random.default_rng(12)
    im = Image.new("RGB", (w, h), "#2d4456")
    р = ImageDraw.Draw(im)
    р.rectangle((0, 0, w, 50), fill="#7c2a20")
    т = ImageFont.truetype(ШРИФТ, 27)
    стр = "ИХ РАЗЫСКИВАЕТ ПОЛИЦИЯ"
    р.text(((w - р.textlength(стр, font=т)) / 2, 9), стр, fill="#e6dcc0", font=т)
    for ряд in range(2):
        for i in range(4):
            x0, y0 = 18 + i * 122, 62 + ряд * 139
            x1, y1 = x0 + 106, y0 + 127
            р.rectangle((x0, y0, x1, y1), fill="#d8cfb6")
            f = (x0 + 14, y0 + 8, x1 - 14, y0 + 92)
            р.rectangle(f, fill="#a7a493")
            cx = (x0 + x1) // 2
            if (ряд, i) != (1, 3):
                тон = "#6d6a60"
                р.pieslice((cx - 36, y0 + 68, cx + 36, y0 + 132), 180, 360, fill="#4a4a48")
                р.rectangle((x0, y0 + 92, x1, y1), fill="#d8cfb6")
                ш = 15 + int(г.integers(0, 6))
                р.ellipse((cx - ш, y0 + 22, cx + ш, y0 + 68), fill="#c4bba4")
                вид = int(г.integers(0, 4))
                if вид < 3:
                    р.chord((cx - ш - 2, y0 + 17, cx + ш + 2, y0 + 52), 180, 360, fill=тон)
                if вид == 1:
                    р.chord((cx - ш, y0 + 44, cx + ш, y0 + 70), 0, 180, fill=тон)
                for s in (-1, 1):
                    р.line((cx + s * 4, y0 + 41, cx + s * 11, y0 + 40), fill="#4a463c", width=3)
                р.line((cx - 6, y0 + 57, cx + 6, y0 + 57), fill="#6a5c4c", width=2)
            р.rectangle((x0 + 16, y0 + 99, x1 - 16, y0 + 104), fill="#5c564a")
            р.rectangle((x0 + 24, y0 + 110, x1 - 24, y0 + 113), fill="#8c8470")
    а = np.asarray(im.filter(ImageFilter.GaussianBlur(0.6)), float) / 255
    ш = шум(512, 1.7, (1, 1), 31)[:h, :w]
    а = а * (1 - np.clip((ш - 0.5) * 0.9, 0, 0.35)[..., None]) + np.array([0.72, 0.70, 0.62]) * np.clip((ш - 0.5) * 0.9, 0, 0.35)[..., None]
    return Image.fromarray((np.clip(а, 0, 1) * 255).astype(np.uint8), "RGB")


def зарубки():
    """Зарубки по семь на стене камеры, 1.4 × 0.7 м, прозрачным: ряд за рядом, последний
    не дописан. Рядом — «12»."""
    w, h = 420, 210
    г = np.random.default_rng(5)
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    р = ImageDraw.Draw(im)
    цвет = (196, 188, 166, 255)          # процарапано сквозь краску до побелки
    for ряд in range(3):
        y = 22 + ряд * 62
        for k in range(5):
            if (ряд, k) == (2, 3):
                for i in range(3):
                    x = 16 + k * 62 + i * 7
                    р.line((x, y + г.integers(-3, 4), x + г.integers(-2, 3), y + 38), fill=цвет, width=3)
                break
            x0 = 16 + k * 62
            for i in range(6):
                x = x0 + i * 7
                р.line((x, y + int(г.integers(-3, 4)), x + int(г.integers(-2, 3)), y + 38 + int(г.integers(-3, 4))), fill=цвет, width=3)
            р.line((x0 - 5, y + 30, x0 + 41, y + 8), fill=цвет, width=3)
    # «12» — гвоздём, ломаными
    р.line([(338, 66), (352, 50), (352, 118)], fill=цвет, width=5)
    р.line([(368, 64), (378, 50), (396, 54), (398, 70), (368, 118), (402, 116)], fill=цвет, width=5)
    return im


if __name__ == "__main__":
    куда = sys.argv[1]
    os.makedirs(куда, exist_ok=True)
    розыск().save(os.path.join(куда, "wanted.jpg"), quality=84)
    зарубки().save(os.path.join(куда, "tally.png"))
    print("участок: стенд и зарубки")
