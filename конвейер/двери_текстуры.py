# Текстуры дверей, сделанных кодом (просьба автора 30.11.2026): межкомнатная
# эмаль цвета слоновой кости и молотковая зелёная краска стальной двери
# подъезда. «Шакально», 256 px, бесшовно (шум с заворотом краёв) — как прочие
# текстуры мебели. Пишет в Дом.Годот/модели/мебель/:
#   door_interior_enamel.jpg  — эмаль: мазки кисти вдоль, желтизна, сколы до дерева
#   door_entrance_paint.jpg   — молотковая краска: оспины, потёртости, ржавые точки
#
# Запуск: python конвейер/двери_текстуры.py

import os
import numpy as np
from PIL import Image

N = 256
ПАПКА = os.path.join(os.path.dirname(__file__), '..', 'Дом.Годот', 'модели', 'мебель')
rng = np.random.default_rng(1130)


def размыть(a, r):
    """Бесшовное размытие: среднее по сдвигам с заворотом краёв."""
    out = np.zeros_like(a)
    k = 0
    for dy in range(-r, r + 1):
        for dx in range(-r, r + 1):
            out += np.roll(np.roll(a, dy, 0), dx, 1)
            k += 1
    return out / k


def шум(r, ось=None):
    a = rng.random((N, N))
    if ось == 'y':       # мазки вдоль: тянем по вертикали
        for _ in range(3):
            a = (a + np.roll(a, 1, 0) + np.roll(a, -1, 0) + np.roll(a, 2, 0) + np.roll(a, -2, 0)) / 5
    a = размыть(a, r)
    return (a - a.min()) / max(a.max() - a.min(), 1e-6)


def пятна(сколько, rmin, rmax):
    m = np.zeros((N, N))
    yy, xx = np.mgrid[0:N, 0:N]
    for _ in range(сколько):
        cx, cy = rng.integers(0, N, 2)
        r = rng.uniform(rmin, rmax)
        dx = np.minimum(abs(xx - cx), N - abs(xx - cx))
        dy = np.minimum(abs(yy - cy), N - abs(yy - cy))
        m = np.maximum(m, np.clip(1 - np.hypot(dx, dy) / r, 0, 1))
    return m


def записать(rgb, имя):
    img = Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8), 'RGB')
    img.save(os.path.join(ПАПКА, имя), quality=70)
    print('записано', имя)


# эмаль межкомнатной двери
база = np.array([226, 219, 201], float)
мазки = шум(1, 'y') - 0.5
желтизна = шум(10)
rgb = np.ones((N, N, 3)) * база
rgb += мазки[..., None] * 14
rgb += (желтизна[..., None] - 0.5) * np.array([10, 6, -14])
сколы = (пятна(6, 1.5, 3.5) > 0.35)[..., None]
rgb = np.where(сколы, np.array([128, 98, 66], float) + мазки[..., None] * 20, rgb)
грязь = шум(6)
rgb -= (грязь[..., None] > 0.72) * 10
записать(rgb, 'door_interior_enamel.jpg')

# молотковая зелёная краска двери подъезда
база = np.array([52, 74, 60], float)
оспины = шум(1)
крупно = шум(3)
rgb = np.ones((N, N, 3)) * база
молот = (оспины - 0.5) * 0.6 + (крупно - 0.5)
rgb += молот[..., None] * np.array([26, 32, 28])
# потёртости — до серого железа
потёрто = шум(5) > 0.80
rgb = np.where(потёрто[..., None], np.array([92, 96, 92], float) + (оспины[..., None] - 0.5) * 30, rgb)
# ржавые точки
ржа = (пятна(14, 1.0, 3.0) > 0.3)[..., None]
rgb = np.where(ржа, np.array([110, 58, 30], float) + (крупно[..., None] - 0.5) * 40, rgb)
записать(rgb, 'door_entrance_paint.jpg')
