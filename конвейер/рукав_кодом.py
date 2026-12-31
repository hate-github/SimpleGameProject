# Рукав куртки героя (25.12.2026): прежде — гладкий цилиндр от запястья за край кадра.
# Теперь — сукно со складками, обшлаг с двойной строчкой, заплата у локтя → `Sleeve.glb`:
# ось +Y Godot, ноль — у запястья, длина 0.5 м (`Дом.Экран/Хват.cs`: `РУКАВ_ДЛИНА`).
#   blender -b --factory-startup -P рукав_кодом.py -- <куда>
# С 01.01.2027 рядом — рукав свитера, когда герой без куртки: вязка лицевой гладью, резинка у запястья → `SleeveKnit.glb`:
#   blender -b --factory-startup -P рукав_кодом.py -- <куда> свитер
import math
import os
import sys

import bpy
import numpy as np

куда = sys.argv[sys.argv.index("--") + 1]
СВИТЕР = "свитер" in sys.argv
ИМЯ, КРАСКА = ("SleeveKnit", "sleeve_knit") if СВИТЕР else ("Sleeve", "sleeve")
os.makedirs(куда, exist_ok=True)
ДЛИНА, КРУГОМ, ВДОЛЬ, N = 0.50, 40, 72, 512
rng = np.random.default_rng(25)


def шум(u, v, ку, кв, зерно):
    """Гладкий шум 0…1; по u — замкнут."""
    с = np.random.default_rng(зерно).random((ку, кв + 2))
    a, b = (u % 1.0) * ку, np.clip(v, 0, 1) * кв
    i, j = np.floor(a).astype(int), np.floor(b).astype(int)
    f, g = a - i, b - j
    f, g = f * f * (3 - 2 * f), g * g * (3 - 2 * g)
    i0, i1 = i % ку, (i + 1) % ку
    return (с[i0, j] * (1 - f) + с[i1, j] * f) * (1 - g) + (с[i0, j + 1] * (1 - f) + с[i1, j + 1] * f) * g


def складки(u, v):
    """Высота складки (м): у обшлага собрано, у локтя — глубокие косые, между — ровнее."""
    y = v * ДЛИНА
    косо = v * 9.0 + 0.55 * np.sin(2 * np.pi * u + 0.6) + 0.9 * шум(u, v, 5, 7, 3)
    гармошка = np.abs(np.sin(np.pi * косо)) ** 0.8 - 0.55
    сила = 0.0012 + 0.0018 * np.exp(-((y - 0.075) / 0.045) ** 2) + 0.0052 * np.exp(-((y - 0.30) / 0.085) ** 2)
    return гармошка * сила * (0.55 + 0.9 * шум(u, v, 4, 6, 5)) + 0.0030 * (шум(u, v, 6, 10, 8) - 0.5)


РЕЗИНКА, РУБЧИКОВ = 0.052, 26


def мягко(u, v):
    """Свитер: сукна нет — складки пологие, у резинки напуск, у локтя две-три широкие."""
    y = v * ДЛИНА
    косо = v * 5.5 + 0.35 * np.sin(2 * np.pi * u + 0.9) + 0.7 * шум(u, v, 4, 5, 13)
    волна = 0.5 + 0.5 * np.sin(2 * np.pi * косо)
    сила = 0.0010 + 0.0024 * np.exp(-((y - РЕЗИНКА - 0.022) / 0.022) ** 2) + 0.0036 * np.exp(-((y - 0.31) / 0.08) ** 2)
    return (волна - 0.5) * сила * (0.6 + 0.8 * шум(u, v, 3, 5, 15)) + 0.0022 * (шум(u, v, 5, 8, 18) - 0.5)


def радиус(u, v):
    y = v * ДЛИНА
    if СВИТЕР:
        резинка = 0.0375 + 0.0006 * np.cos(2 * np.pi * u * РУБЧИКОВ) + 0.0010 * np.exp(-(y / 0.004) ** 2)
        t = np.clip((y - РЕЗИНКА + 0.004) / 0.020, 0, 1)
        t = t * t * (3 - 2 * t)
        return резинка * (1 - t) + (0.0425 + 0.026 * v ** 0.9 + мягко(u, v)) * t
    r = 0.0405 + 0.034 * v ** 0.9
    обшлаг = y < 0.030
    r = np.where(обшлаг, 0.0425 + 0.0008 * np.sin(2 * np.pi * u * 2 + 1.0) - 0.0016 * np.exp(-((y - 0.027) / 0.0016) ** 2), r + складки(u, v) * np.clip((y - 0.030) / 0.012, 0, 1))
    return r


def меж(a, b, t):
    return a + (b - a) * np.asarray(t)[..., None]


def к(ц):
    return np.array([int(ц[i:i + 2], 16) / 255 for i in (1, 3, 5)])


bpy.ops.wm.read_factory_settings(use_empty=True)
верш, uv, грани = [], [], []
for j in range(ВДОЛЬ + 1):
    for i in range(КРУГОМ + 1):
        u, v = i / КРУГОМ, j / ВДОЛЬ
        а = 2 * math.pi * u
        r = float(радиус(np.array(u % 1.0), np.array(v)))
        верш.append((r * 1.05 * math.cos(а), v * ДЛИНА, r * 0.95 * math.sin(а)))
        uv.append((u, v))
Ш = КРУГОМ + 1
for j in range(ВДОЛЬ):
    for i in range(КРУГОМ):
        a = j * Ш + i
        грани.append((a, a + Ш, a + Ш + 1, a + 1))
# край обшлага заворачивается внутрь: рукав — труба, а не пробка
вход = len(верш)
for глубина, доля in ((0.0, 0.93), (0.012, 0.72)):
    for i in range(КРУГОМ + 1):
        а = 2 * math.pi * i / КРУГОМ
        r = float(радиус(np.array(i / КРУГОМ % 1.0), np.array(0.0))) * доля
        верш.append((r * 1.05 * math.cos(а), глубина, r * 0.95 * math.sin(а)))
        uv.append((i / КРУГОМ, 0.004))
for i in range(КРУГОМ):
    грани.append((вход + i, i, i + 1, вход + i + 1))
    грани.append((вход + Ш + i, вход + i, вход + i + 1, вход + Ш + i + 1))
me = bpy.data.meshes.new(ИМЯ)
# Blender → Godot: (x, z, −y); ось рукава обязана выйти +Y Godot = +Z Blender
me.from_pydata([(x, -z, y) for x, y, z in верш], [], грани)
слой = me.uv_layers.new(name="UVMap")
for п in me.polygons:
    for л in п.loop_indices:
        слой.data[л].uv = uv[me.loops[л].vertex_index]
me.shade_smooth()
me.update()
# лица — наружу
ц = me.polygons[10].center
if me.polygons[10].normal.x * ц.x + me.polygons[10].normal.y * ц.y < 0:
    me.flip_normals()
о = bpy.data.objects.new(ИМЯ, me)
bpy.context.scene.collection.objects.link(о)

U, V = np.meshgrid((np.arange(N) + 0.5) / N, (np.arange(N) + 0.5) / N)
Y = V * ДЛИНА
зерно = rng.random((N, N))
нить = 0.5 + 0.25 * np.sin(2 * np.pi * U * 118) + 0.25 * np.sin(2 * np.pi * V * 190)
ткань = меж(к("#585544"), к("#6f6b56"), 0.6 * нить + 0.4 * зерно)
ткань = меж(ткань, к("#7c775f"), np.clip(шум(U, V, 7, 9, 11) * 1.7 - 0.9, 0, 1) * 0.5)      # вытерто
h = складки(U, V)
ткань *= (0.86 + 22.0 * np.clip(h, -0.008, 0.008))[..., None]                                 # дно складки темнее
обшлаг = Y < 0.030
ткань = np.where(обшлаг[..., None], меж(к("#47443a"), к("#5a5647"), 0.6 * нить + 0.4 * зерно), ткань)
шов = np.exp(-((Y - 0.0295) / 0.0012) ** 2)
ткань = меж(ткань, к("#1e1c16"), шов * 0.85)
for где in (0.0055, 0.0235):                                                                  # строчка обшлага
    стежок = (np.abs(Y - где) < 0.0008) & ((U * 46) % 1.0 < 0.62)
    ткань = np.where(стежок[..., None], к("#a29a7c"), ткань)
вдоль = (np.abs(U - 0.27) < 0.004) & ~обшлаг                                                   # шов рукава
ткань = np.where(вдоль[..., None], ткань * 0.55, ткань)
# заплата у локтя, крупным стежком
px, py = (U - 0.62) * 2 * np.pi * 0.058, Y - 0.215
внутри = np.maximum(np.abs(px) / 0.034, np.abs(py) / 0.030) + 0.05 * (шум(U, V, 30, 40, 21) - 0.5)
ткань = np.where((внутри < 1.0)[..., None], меж(к("#6f6249"), к("#857757"), 0.5 * нить + 0.5 * зерно) * (0.86 + 22.0 * np.clip(h, -0.008, 0.008))[..., None], ткань)
край = np.abs(внутри - 0.93) < 0.035
ткань = np.where((край & (((px + py) * 210) % 1.0 < 0.55))[..., None], к("#b8ad8b"), ткань)
ткань = меж(ткань, к("#46402f"), np.clip(шум(U, V, 5, 6, 33) * 2.4 - 1.5, 0, 1) * 0.30)       # грязь
ткань = np.where((Y < 0.0032)[..., None], ткань * 0.7, ткань)
if СВИТЕР:
    # лицевая гладь: столбики «ёлочкой» — в каждом столбике две косые петли. Шерсть светлая: в тени рисованного вида тёмный
    # свитер от куртки не отличить (проба 01.01), а по рукаву игрок и видит, что он раздет
    СТОЛБИКОВ, РЯДОВ = 46, 92
    x, y_ = (U * СТОЛБИКОВ) % 1.0, V * РЯДОВ
    скос = np.abs(x - 0.5) * 2.0                                                              # 0 — середина столбика
    петля = 0.5 + 0.5 * np.cos(2 * np.pi * (y_ - 0.85 * скос))
    свет_ = 0.60 + 0.34 * петля * np.sqrt(np.clip(1 - (2 * скос - 1) ** 2, 0, 1)) - 0.20 * np.exp(-((1 - скос) / 0.16) ** 2) - 0.10 * np.exp(-(скос / 0.12) ** 2)
    рубчик = 0.5 + 0.5 * np.cos(2 * np.pi * U * РУБЧИКОВ)
    р_ = 0.42 + 0.46 * рубчик ** 0.8 * (0.82 + 0.18 * np.cos(2 * np.pi * V * 150))
    t = np.clip((Y - РЕЗИНКА + 0.001) / 0.003, 0, 1)
    свет_ = р_ * (1 - t) + свет_ * t
    ткань = np.array([0.63, 0.635, 0.58]) * (1.28 * свет_ + 0.10 * (зерно - 0.5))[..., None]
    ткань *= (0.88 + 30.0 * np.clip(мягко(U, V), -0.006, 0.006))[..., None]
    катышки = np.clip(шум(U, V, 60, 90, 41) * 3.2 - 2.45, 0, 1) * np.clip((Y - 0.10) / 0.05, 0, 1)
    ткань = меж(ткань, np.array([0.80, 0.80, 0.74]), катышки * 0.55)
    ткань = меж(ткань, np.array([0.40, 0.38, 0.33]), np.clip(шум(U, V, 5, 6, 43) * 2.2 - 1.45, 0, 1) * 0.35)   # заношен
    ткань *= (0.80 + 0.20 * np.clip(Y / 0.006, 0, 1))[..., None]
картинка = bpy.data.images.new(КРАСКА, N, N)
картинка.pixels[:] = np.dstack([np.clip(ткань, 0, 1), np.ones((N, N))]).astype(np.float32).ravel()
картинка.pack()
м = bpy.data.materials.new(КРАСКА)
м.use_nodes = True
узел = next(x for x in м.node_tree.nodes if x.type == "BSDF_PRINCIPLED")
узел.inputs["Roughness"].default_value = 0.96
т = м.node_tree.nodes.new("ShaderNodeTexImage")
т.image = картинка
м.node_tree.links.new(т.outputs["Color"], узел.inputs["Base Color"])
me.materials.append(м)
о.select_set(True)
bpy.context.view_layer.objects.active = о
bpy.ops.export_scene.gltf(filepath=os.path.join(куда, ИМЯ + ".glb"), export_format="GLB", use_selection=True,
                          export_image_format="JPEG", export_jpeg_quality=90, export_animations=False)
print("[рукав] вершин", len(me.vertices))
