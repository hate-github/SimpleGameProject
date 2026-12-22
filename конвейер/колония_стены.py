# Стены колонии (23.12.2026): больничный белый кафель и протёртый линолеум —
# шумом, 256 px, JPEG, как прочие картинки кодом. Без Blender: numpy и Pillow.
#   python конвейер/колония_стены.py Дом.Годот/модели/колония
# → tile_white.jpg (1.2 м на картинку: плитка 15 см) и lino.jpg (2 м).
import os
import sys

import numpy as np
from PIL import Image, ImageFilter

N = 256
r = np.random.default_rng(1212)


def шум(клеток, сид):
    """Плавный шум без шва: сетка случайных чисел, растянутая с заворотом."""
    с = np.random.default_rng(сид).random((клеток, клеток))
    с = np.pad(с, 2, mode="wrap")
    м = Image.fromarray((с * 255).astype("uint8")).resize((N * (клеток + 4) // клеток,) * 2, Image.BICUBIC)
    к = 2 * N // клеток
    return np.asarray(м, dtype=float)[к:к + N, к:к + N] / 255


def плитка():
    k = 8
    a = np.zeros((N, N, 3))
    шаг = N // k
    грязь = шум(4, 1) * 0.6 + шум(16, 2) * 0.4
    for y in range(k):
        for x in range(k):
            тон = np.array([0.86, 0.89, 0.85]) * (0.93 + 0.09 * r.random())
            кусок = np.ones((шаг, шаг, 3)) * тон
            # фаска: свет сверху и слева, тень снизу и справа
            кусок[1:3, 1:-1] *= 1.05
            кусок[1:-1, 1:3] *= 1.04
            кусок[-3:-1, 1:-1] *= 0.90
            кусок[1:-1, -3:-1] *= 0.93
            кусок[0, :] = кусок[:, 0] = np.array([0.50, 0.51, 0.45])
            if r.random() < 0.10:                       # трещина наискось
                п, н = r.integers(6, шаг - 6), r.uniform(-0.7, 0.7)
                for i in range(2, шаг - 1):
                    j = int(п + н * (i - шаг / 2) + r.integers(-1, 2))
                    if 1 < j < шаг - 1:
                        кусок[i, j] *= 0.55
            if r.random() < 0.05:                       # отбитый угол
                for i in range(1, 10):
                    кусок[-i, -(11 - i):] = np.array([0.55, 0.52, 0.46]) * (0.9 + 0.2 * r.random())
            a[y * шаг:(y + 1) * шаг, x * шаг:(x + 1) * шаг] = кусок
    a *= (1.0 - 0.22 * np.clip((грязь - 0.55) * 3, 0, 1))[..., None]
    # ржавый подтёк
    for x0, y0, д in ((70, 40, 90), (201, 150, 70)):
        for i in range(д):
            ш = 2 + int(2 * np.sin(i * 0.3))
            a[(y0 + i) % N, x0 - ш:x0 + ш] = a[(y0 + i) % N, x0 - ш:x0 + ш] * 0.72 + np.array([0.42, 0.24, 0.12]) * 0.28 * (1 - i / д)
    return a


def линолеум():
    основа = np.array([0.50, 0.42, 0.33])
    a = np.ones((N, N, 3)) * основа
    a *= (0.86 + 0.22 * шум(6, 3) + 0.10 * шум(24, 4))[..., None]
    крап = r.random((N, N))
    a[крап < 0.05] *= 0.72
    a[крап > 0.96] *= 1.22
    протёрто = np.clip((шум(3, 5) - 0.55) * 3, 0, 1)[..., None]
    a = a * (1 - 0.35 * протёрто) + np.array([0.62, 0.57, 0.48]) * 0.35 * протёрто
    a[126:128, :] *= 0.55                               # стык полотен
    return a


куда = sys.argv[1]
for имя, а in (("tile_white", плитка()), ("lino", линолеум())):
    и = Image.fromarray((np.clip(а, 0, 1) * 255).astype("uint8")).filter(ImageFilter.UnsharpMask(1, 60, 2))
    и.save(os.path.join(куда, имя + ".jpg"), quality=72)
    print(имя)
