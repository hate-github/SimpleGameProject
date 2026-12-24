# То, чем и что обшивают в сценке «прибить» (24.12.2026, пересмотр мини-игр, 3.3 и 3.5;
# автор: «сейчас это просто гвозди в доске… показать саму дверь, доска уже приложена к ней»;
# снимки — `референсы/миниигры/доски на двери`) → `Дом.Годот/модели/сценки/`:
#   PlankA/B/C.glb — доска в единицу длины (X), 0.12 шириной (Z), 0.026 толщиной; зад в нуле,
#     лицом к −Y (в Godot к +Z); сценка тянет её по длине и ширине (`ВещиНаДоске.Доска_на`);
#   Felt.glb — войлок 1.2 × 0.72, повис складками; WallSheet.glb, FloorSheet.glb — стена
#     в обоях и паркет, листом 3.2 × 2.4, лицом туда же.
# Картинки — с фотографий свободного набора (CC0, `референсы/текстуры/набор_свободный`).
#   blender -b --factory-startup -P обшивка_кодом.py -- <куда> <набор_свободный/исходные>
import bpy
import bmesh
import math
import os
import random
import sys
import numpy as np
from mathutils import Vector, noise

ДЛИНА, ШИРИНА, ТОЛЩИНА = 1.0, 0.12, 0.026
ВОЙЛОК_Ш, ВОЙЛОК_В = 1.2, 0.72
ЛИСТ_Ш, ЛИСТ_В = 3.2, 2.4
куда, набор = sys.argv[sys.argv.index("--") + 1:][:2]
os.makedirs(куда, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)


def снимок(файл, n):
    к = bpy.data.images.load(os.path.join(набор, файл))
    к.scale(n, n)
    т = np.array(к.pixels[:], dtype=np.float64).reshape(n, n, 4)[:, :, :3]
    bpy.data.images.remove(к)
    return т


def материал(имя, т, шер):
    в, ш = т.shape[:2]
    к = bpy.data.images.new(имя, ш, в)
    к.pixels[:] = np.dstack([np.clip(т, 0, 1), np.ones((в, ш))]).ravel()
    к.pack()
    м = bpy.data.materials.new("обшивка_" + имя)
    м.use_nodes = True
    б = м.node_tree.nodes["Principled BSDF"]
    б.inputs["Roughness"].default_value = шер
    у = м.node_tree.nodes.new("ShaderNodeTexImage")
    у.image = к
    м.node_tree.links.new(у.outputs["Color"], б.inputs["Base Color"])
    return м


def дерево(номер):
    """Доска вдоль волокна: полоса фанеры с набора, сучки, грязь по краям."""
    ш, в = 768, 96
    сл = random.Random("доска" + номер)
    т = снимок("фанера_цвет.jpg", 1024)
    y0, x0 = сл.randrange(0, 1024 - 2 * в), сл.randrange(0, 1024 - ш)
    ярк = т[y0:y0 + 2 * в:2, x0:x0 + ш].mean(axis=2)
    y, x = np.mgrid[0:в, 0:ш].astype(float)
    сдвиг = np.zeros((в, ш))
    сучок = np.zeros((в, ш))
    for _ in range(сл.randint(2, 4)):
        cx, cy, r = сл.uniform(60, ш - 60), сл.uniform(18, в - 18), сл.uniform(5, 9)
        d = np.hypot((x - cx) / 2.0, y - cy)
        сдвиг += np.sign(y - cy) * r * 1.6 * np.exp(-(d / (2.4 * r)) ** 2)      # волокно обходит сучок
        сучок = np.maximum(сучок, np.clip(1.25 - d / (r * 0.8), 0, 1))
    yy = np.clip(y - сдвиг, 0, в - 1).astype(int)
    ярк = ярк[yy, x.astype(int)]
    ярк = (ярк - ярк.mean()) / ярк.std()
    пятна = np.array([[noise.noise(Vector((i * 0.012, j * 0.03, сл.random() * 0 + ord(номер)))) for i in range(ш)] for j in range(в)])
    край = np.minimum(np.minimum(y, в - 1 - y) / 9, np.minimum(x, ш - 1 - x) / 14)
    с = (0.86 + 0.15 * ярк + 0.22 * пятна) * np.clip(0.55 + 0.45 * край, 0, 1)
    основа = {"A": (0.66, 0.50, 0.32), "B": (0.56, 0.46, 0.34), "C": (0.70, 0.55, 0.37)}[номер]
    ц = с[:, :, None] * np.array(основа)
    return ц * (1 - 0.62 * сучок[:, :, None])


def обои():
    т = снимок("обои_ветхие_цвет.jpg", 512)
    ярк = т.mean(axis=2)
    ярк = (ярк - ярк.mean()) / ярк.std()
    y, x = np.mgrid[0:512, 0:512] / 512.0
    полоса = 0.5 + 0.5 * np.sign(np.sin(2 * math.pi * x * 10))
    цветок = np.clip(np.cos(2 * math.pi * x * 10) * np.cos(2 * math.pi * y * 10) - 0.55, 0, 1) * 1.4
    ц = np.array([0.60, 0.56, 0.38]) * (1 - 0.07 * полоса[:, :, None]) + цветок[:, :, None] * np.array([0.10, 0.02, -0.06])
    return ц * (0.95 + 0.09 * ярк[:, :, None])


def паркет():
    т = снимок("паркет_ёлочка_цвет.jpg", 768)
    return np.clip(т * np.array([0.62, 0.55, 0.50]), 0, 1)


def сукно():
    т = снимок("сукно_цвет.jpg", 512)
    ярк = т.mean(axis=2)
    ярк = (ярк - ярк.mean()) / ярк.std()
    пятна = np.array([[noise.noise(Vector((i * 0.02, j * 0.02, 3.0))) for i in range(512)] for j in range(512)])
    return (0.42 + 0.05 * ярк + 0.10 * пятна)[:, :, None] * np.array([1.0, 0.96, 0.90])


def объект(bm, имя, мат, гладко):
    for f in bm.faces:
        f.smooth = гладко
    me = bpy.data.meshes.new(имя)
    bm.to_mesh(me)
    bm.free()
    me.materials.append(мат)
    о = bpy.data.objects.new(имя, me)
    bpy.context.scene.collection.objects.link(о)
    print(f"[обшивка] {имя}: треугольников {sum(len(p.vertices) - 2 for p in me.polygons)}")
    return о


def доска(номер, мат):
    """Доска с неровными кромками и отколотым торцом; лицо — своей развёрткой."""
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    сл = random.Random("кромка" + номер)
    n, m = 26, 4
    ф = 0.004
    сид = сл.uniform(0, 50)

    def край(u, знак):
        return знак * (ШИРИНА / 2 - 0.004 - 0.004 * noise.noise(Vector((u * 7, знак * 3, сид))))

    скол = [[0.012 * abs(noise.noise(Vector((j * 0.9, к * 5, сид)))) + (0.03 if (j + к + ord(номер)) % 5 == 0 else 0) for j in range(m + 1)] for к in (0, 1)]
    лицо, низ = [], []
    for i in range(n + 1):
        u = i / n - 0.5
        р1, р2 = [], []
        for j in range(m + 1):
            v = j / m
            x = u * ДЛИНА
            if i == 0:
                x += скол[0][j]
            if i == n:
                x -= скол[1][j]
            z = край(u, -1) * (1 - v) + край(u, 1) * v
            y = -ТОЛЩИНА + 0.0012 * noise.noise(Vector((u * 20, v * 3, сид)))
            кромка = j in (0, m) or i in (0, n)
            р1.append(bm.verts.new((x, y + (ф if кромка else 0), z)))
            р2.append(bm.verts.new((x, 0, z)) if кромка else None)
        лицо.append(р1)
        низ.append(р2)

    def грань(в):
        f = bm.faces.new(в)
        for l in f.loops:
            c = l.vert.co
            l[uv].uv = (c.x / ДЛИНА + 0.5, (c.z + (c.y + ТОЛЩИНА) * (1 if c.z < 0 else -1)) / ШИРИНА + 0.5)

    for i in range(n):
        for j in range(m):
            грань((лицо[i][j], лицо[i + 1][j], лицо[i + 1][j + 1], лицо[i][j + 1]))
        грань((низ[i][0], низ[i + 1][0], лицо[i + 1][0], лицо[i][0]))
        грань((лицо[i][m], лицо[i + 1][m], низ[i + 1][m], низ[i][m]))
    for j in range(m):
        грань((низ[0][j], лицо[0][j], лицо[0][j + 1], низ[0][j + 1]))
        грань((лицо[n][j], низ[n][j], низ[n][j + 1], лицо[n][j + 1]))
    return объект(bm, "Plank" + номер, мат, False)


def полотно(имя, мат, ш, в, n, m, высота, мера_uv):
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    т = [[bm.verts.new((ш * (i / n - 0.5), -высота(i / n, j / m), в * (j / m - 0.5))) for j in range(m + 1)] for i in range(n + 1)]
    for i in range(n):
        for j in range(m):
            f = bm.faces.new((т[i][j], т[i + 1][j], т[i + 1][j + 1], т[i][j + 1]))
            for l in f.loops:
                l[uv].uv = (l.vert.co.x / мера_uv, l.vert.co.z / мера_uv)
    return объект(bm, имя, мат, высота(0.31, 0.47) > 0)


def складки(u, v):
    """Войлок: прижат по верху и углам, между гвоздями отстаёт, понизу загнулся."""
    прогиб = math.sin(math.pi * v) * (0.010 + 0.008 * math.sin(u * 17 + 2 * v))
    низ = (1 - v) ** 3 * 0.022 * (0.6 + 0.6 * noise.noise(Vector((u * 5, 0, 2))))
    return 0.007 + abs(прогиб) + max(0, низ) + 0.004 * noise.noise(Vector((u * 9, v * 6, 7)))


вещи = [доска(н, материал("cover_plank" + н, дерево(н), 0.85)) for н in "ABC"]
вещи.append(полотно("Felt", материал("cover_felt", сукно(), 0.98), ВОЙЛОК_Ш, ВОЙЛОК_В, 48, 30, складки, 0.55))
вещи.append(полотно("WallSheet", материал("cover_wall", обои(), 0.95), ЛИСТ_Ш, ЛИСТ_В, 1, 1, lambda u, v: 0.0, 0.9))
вещи.append(полотно("FloorSheet", материал("cover_floor", паркет(), 0.6), ЛИСТ_Ш, ЛИСТ_В, 1, 1, lambda u, v: 0.0, 1.1))
for о in вещи:
    for другой in bpy.context.view_layer.objects:
        другой.select_set(False)
    о.select_set(True)
    bpy.context.view_layer.objects.active = о
    путь = os.path.join(куда, о.name + ".glb")
    bpy.ops.export_scene.gltf(filepath=путь, export_format="GLB", use_selection=True, export_image_format="JPEG")
    print(f"[обшивка] {о.name} → {путь}")
