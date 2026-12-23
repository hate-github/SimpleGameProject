# Зарубка прошлой жизни у косяка (23.12.2026): насечки ножом по штукатурке,
# 0.14 × 0.18 м, прозрачным. Каждая — тёмный рез и светлый скол по верхней кромке.
#   python зарубка_картинка.py <папка>
import os
import sys
import numpy as np
from PIL import Image, ImageDraw


def зарубка():
    w, h = 168, 216
    г = np.random.default_rng(12)
    im = Image.new("RGBA", (w, h), (150, 142, 124, 0))
    р = ImageDraw.Draw(im)
    for y, x0, x1 in ((46, 30, 134), (84, 22, 126), (121, 34, 141), (160, 26, 108)):
        скос = int(г.integers(-13, -4))
        n = 9
        xs = np.linspace(x0, x1, n)
        верх, низ = [], []
        for i, x in enumerate(xs):
            t = i / (n - 1)
            пузо = 9.5 * np.sin(np.pi * min(1, 0.12 + t * 0.88)) ** 0.7      # нож входит глубоко, выходит на нет
            cy = y + скос * t
            верх.append((x, cy - пузо * 0.62 - г.uniform(0, 2.2)))
            низ.append((x, cy + пузо * 0.38 + г.uniform(0, 1.2)))
        р.polygon(верх + низ[::-1], fill=(214, 206, 186, 255))               # скол: побелка до штукатурки
        рез = [(x, a + (b - a) * 0.55) for (x, a), (_, b) in zip(верх, низ)]
        р.polygon(рез + низ[::-1], fill=(52, 44, 36, 255))                   # сам рез — в тени
    return im


if __name__ == "__main__":
    куда = sys.argv[1]
    os.makedirs(куда, exist_ok=True)
    зарубка().save(os.path.join(куда, "notches.png"))
    print("зарубка: notches.png")
