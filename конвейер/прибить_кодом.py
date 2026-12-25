# Что бывает от молотка в сценке «прибить» (F2 26.12, № 11, 16, 17) → `Дом.Годот/модели/сценки/`:
#   RugHang.glb — ковёр на гвоздях, полотно 1 × 1 (X, Z), лицом к −Y; формы n0…n5 — «гвоздь i не держит»
#     (порядок меток `Прибить`: верх слева направо, низ слева направо): угол отвис и отошёл от стены;
#   PlankSnapA/B/C.glb — доска пополам: части Left и Right, излом у x = 0, лучины светлые; длина целой — 1;
#   WallDent.glb — мятые обои, WallHole.glb — отвалилась штукатурка, видна кладка: по три штуки, радиусом 1.
#   Картинки: доски — свои же (`PlankA_cover_plankA.jpg`…), ковёр — `ковёр_чётче.py`, кладка — набор (CC0).
#   blender -b --factory-startup -P прибить_кодом.py -- <куда> <набор_свободный/исходные>
import bpy
import bmesh
import math
import os
import random
import sys
import numpy as np
from mathutils import Vector, noise

куда, набор = sys.argv[sys.argv.index("--") + 1:][:2]
bpy.ops.wm.read_factory_settings(use_empty=True)


def снимок(путь, w, h=None):
    к = bpy.data.images.load(os.path.abspath(путь))
    к.scale(w, h or w)
    т = np.array(к.pixels[:], dtype=np.float64).reshape(h or w, w, 4)[:, :, :3]
    bpy.data.images.remove(к)
    return т


def материал(имя, т, шер=0.95):
    в, ш = т.shape[:2]
    к = bpy.data.images.new(имя, ш, в)
    к.pixels[:] = np.dstack([np.clip(т, 0, 1), np.ones((в, ш))]).ravel()
    к.pack()
    м = bpy.data.materials.new("прибить_" + имя)
    м.use_nodes = True
    б = м.node_tree.nodes["Principled BSDF"]
    б.inputs["Roughness"].default_value = шер
    у = м.node_tree.nodes.new("ShaderNodeTexImage")
    у.image = к
    м.node_tree.links.new(у.outputs["Color"], б.inputs["Base Color"])
    return м


class Лепка:
    def __init__(я, имя, маты):
        я.имя, я.маты = имя, маты
        я.bm = bmesh.new()
        я.uv = я.bm.loops.layers.uv.new("UVMap")

    def т(я, x, y, z):
        return я.bm.verts.new((x, y, z))

    def грань(я, вершины, развёртка, мат=0, гладко=False):
        f = я.bm.faces.new(вершины)
        f.material_index, f.smooth = мат, гладко
        for l, (u, v) in zip(f.loops, развёртка):
            l[я.uv].uv = (u, v)
        return f

    def готово(я):
        me = bpy.data.meshes.new(я.имя)
        я.bm.to_mesh(me)
        я.bm.free()
        for м in я.маты:
            me.materials.append(м)
        о = bpy.data.objects.new(я.имя, me)
        bpy.context.scene.collection.objects.link(о)
        return о


def отдать(файл, вещи):
    bpy.context.view_layer.update()
    for о in bpy.context.scene.collection.objects:
        о.select_set(о in вещи)
    bpy.context.view_layer.objects.active = вещи[0]
    путь = os.path.join(куда, файл + ".glb")
    bpy.ops.export_scene.gltf(filepath=путь, export_format="GLB", use_selection=True, export_image_format="JPEG", export_morph=True)
    print(f"[прибить] {файл}: {', '.join(о.name for о in вещи)}; {os.path.getsize(путь) // 1024} КБ")


# ---- ковёр ----
ОТНОШЕНИЕ = 0.625                                   # высота к ширине у ковра на стене: формы гнут в этих мерах
ГВОЗДИ = [(-0.46, 0.43), (0.0, 0.43), (0.46, 0.43), (-0.46, -0.43), (0.0, -0.43), (0.46, -0.43)]


def ковёр():
    n, m = 48, 32
    л = Лепка("RugHang", [материал("rug_wool", снимок(os.path.join(куда, "ковёр_чёткий.jpg"), 1896, 1184))])
    гор = lambda u, v: -0.010 - 0.0035 * math.sin(u * 9.0 + 0.8) * (0.6 - v) - 0.003 * noise.noise(Vector((u * 4, v * 3, 1)))
    т = [[л.т(i / n - 0.5, гор(i / n - 0.5, j / m - 0.5), j / m - 0.5) for j in range(m + 1)] for i in range(n + 1)]
    з = [[(л.т(i / n - 0.5, 0, j / m - 0.5) if i in (0, n) or j in (0, m) else None) for j in range(m + 1)] for i in range(n + 1)]
    for i in range(n):
        for j in range(m):
            л.грань([т[i][j], т[i + 1][j], т[i + 1][j + 1], т[i][j + 1]],
                    [(i / n, j / m), ((i + 1) / n, j / m), ((i + 1) / n, (j + 1) / m), (i / n, (j + 1) / m)], гладко=True)
    к = lambda i, j: (0.004 + 0.992 * i / n, 0.004 + 0.992 * j / m)
    for i in range(n):
        л.грань([з[i][0], з[i + 1][0], т[i + 1][0], т[i][0]], [к(i, 0), к(i + 1, 0), к(i + 1, 0), к(i, 0)])
        л.грань([т[i][m], т[i + 1][m], з[i + 1][m], з[i][m]], [к(i, m), к(i + 1, m), к(i + 1, m), к(i, m)])
    for j in range(m):
        л.грань([з[0][j + 1], з[0][j], т[0][j], т[0][j + 1]], [к(0, j + 1), к(0, j), к(0, j), к(0, j + 1)])
        л.грань([з[n][j], з[n][j + 1], т[n][j + 1], т[n][j]], [к(n, j), к(n, j + 1), к(n, j + 1), к(n, j)])
    о = л.готово()
    о.shape_key_add(name="Basis")
    for номер, (gx, gz) in enumerate(ГВОЗДИ):
        ф = о.shape_key_add(name=f"n{номер}", from_mix=False)
        ф.value = 0.0
        верх, угол = gz > 0, gx != 0
        for i, v in enumerate(о.data.vertices):
            x, y, z = v.co
            # вес: у своего гвоздя единица, у соседнего — ноль
            dx = min(1.0, abs(x - gx) / 0.44)
            dz = min(1.0, max(0.0, (gz - z) if верх else (z - gz)) / (0.80 if верх else 0.62))
            if угол and (x - gx) * gx > 0:
                dx = 0.0
            w = (1 - dx) ** 2 * (1 + 2 * dx) * (1 - dz) ** 2 * (1 + 2 * dz)
            if верх and угол:
                # угол перегнулся к нам и вниз
                сдвиг = Vector((-math.copysign(0.10, gx) * w ** 1.5, -(0.20 * w - 0.10 * w ** 3), -0.34 * w ** 1.25))
            elif верх:
                сдвиг = Vector((0, -0.045 * w, -0.13 * w))
            else:
                сдвиг = Vector((-math.copysign(0.035, gx) * w if угол else 0, -(0.10 if угол else 0.05) * w * w, 0.05 * w * w))
            ф.data[i].co = v.co + сдвиг
    return о


# ---- доска пополам ----
def половина(номер, левая, маты):
    """Половина доски длиной 0.5: свой торец — как у целой, излом — лучинами разной длины."""
    сл = random.Random(f"излом{номер}")
    ШИРИНА, ТОЛЩИНА, m, n = 0.12, 0.026, 12, 12
    л = Лепка("Left" if левая else "Right", маты)
    # лучины: каждая тянется за середину (у второй половины — там, где у первой впадина)
    зуб = [0.0]
    for j in range(m):
        зуб.append(сл.choice([-1, 1]) * сл.uniform(0.006, 0.034) * (0.5 + 0.5 * math.sin(math.pi * (j + 1) / (m + 1))))
    з = 1 if левая else -1
    лицо, низ = [], []
    for i in range(n + 1):
        р1, р2 = [], []
        for j in range(m + 1):
            v = j / m
            конец = зуб[j] - з * 0.004
            x = (-0.5 + (0.5 + конец) * i / n) if левая else (0.5 - (0.5 - конец) * i / n)
            край_z = (v - 0.5) * (ШИРИНА - 0.006)
            y = -ТОЛЩИНА + 0.001 * noise.noise(Vector((x * 20, v * 3, ord(номер))))
            if j in (0, m) or i == 0:
                y += 0.004
            if i == n:
                y -= 0.003 * abs(зуб[j]) / 0.034            # лучины у излома отщепило к нам
            р1.append(л.т(x, y, край_z))
            р2.append(л.т(x - (з * сл.uniform(0.004, 0.014) if i == n else 0), 0, край_z))
        лицо.append(р1)
        низ.append(р2)
    u = lambda в: (в.co.x + 0.5, в.co.z / ШИРИНА + 0.5)

    def г(в, мат=0):
        if not левая:
            в = в[::-1]
        л.грань(в, [u(к) for к in в], мат)

    for i in range(n):
        for j in range(m):
            свежее = 1 if i == n - 1 and (j * 7 + ord(номер)) % 3 else 0
            г([лицо[i][j], лицо[i + 1][j], лицо[i + 1][j + 1], лицо[i][j + 1]], свежее)
        г([низ[i][0], низ[i + 1][0], лицо[i + 1][0], лицо[i][0]])
        г([лицо[i][m], лицо[i + 1][m], низ[i + 1][m], низ[i][m]])
    for j in range(m):
        г([низ[0][j], лицо[0][j], лицо[0][j + 1], низ[0][j + 1]])
        г([лицо[n][j], низ[n][j], низ[n][j + 1], лицо[n][j + 1]], 1)
    return л.готово()


# ---- стена ----
def рваный(сл, n, грубо):
    """Радиусы рваного круга, 0.7…1."""
    ф = [(сл.uniform(0, 6.28), к, сл.uniform(0.4, 1.0) / к ** 0.6) for к in (2, 3, 4, 5, 7, 9)]
    р = [sum(а * math.sin(к * 2 * math.pi * i / n + ф0) for ф0, к, а in ф) for i in range(n)]
    м = max(map(abs, р))
    return [0.87 + 0.13 * x / м + грубо * сл.uniform(-0.03, 0.03) for x in р]


def мятые(номер, мат):
    """Обои вдавлены и пошли складками; посередине надорваны."""
    сл = random.Random(f"мятые{номер}")
    n, k = 40, 7
    р = рваный(сл, n, 1)
    л = Лепка(f"D{номер}", мат)
    складки = [(сл.uniform(0, 6.28), сл.randint(3, 6)) for _ in range(3)]

    def y(а, q):
        с = sum(math.sin(к * а + ф) for ф, к in складки) / 3
        return -(0.010 + (0.11 * с + 0.05) * math.sin(math.pi * min(1, q * 1.05)) * (0.35 + 0.65 * q) + 0.02 * сл.random() * (q < 1))

    середина = л.т(0, -0.004, 0)
    кольца = [[л.т(р[i] * q * math.cos(а), min(-0.003, y(а, q)) if q < 1 else -0.002, р[i] * q * math.sin(а))
               for i in range(n) for а in [2 * math.pi * i / n]] for q in [(j + 1) / k for j in range(k)]]
    сдвиг = (сл.random(), сл.random())
    u = lambda в: (в.co.x * 0.055 + сдвиг[0], в.co.z * 0.055 + сдвиг[1])
    for i in range(n):
        i2 = (i + 1) % n
        в = [середина, кольца[0][i], кольца[0][i2]]
        л.грань(в, [u(q) for q in в], 1 if i % 5 < 3 else 0)
        for j in range(k - 1):
            в = [кольца[j][i], кольца[j + 1][i], кольца[j + 1][i2], кольца[j][i2]]
            л.грань(в, [u(q) for q in в], 1 if j == 0 and i % 4 < 2 else 0)
    return л.готово()


def кладка(номер, маты):
    """Кусок штукатурки долой: в глубине кирпич, вокруг излом штукатурки, по краю — оборванные обои."""
    сл = random.Random(f"кладка{номер}")
    n = 44
    р = рваный(сл, n, 2)
    л = Лепка(f"H{номер}", маты)
    сдвиг = (сл.random(), сл.random())
    угол = [2 * math.pi * i / n for i in range(n)]
    дно = [л.т(р[i] * 0.80 * math.cos(а), -0.002, р[i] * 0.80 * math.sin(а)) for i, а in enumerate(угол)]
    верх = [л.т((р[i] * 0.90 + сл.uniform(-0.03, 0.03)) * math.cos(а), -0.035, (р[i] * 0.90 + сл.uniform(-0.03, 0.03)) * math.sin(а)) for i, а in enumerate(угол)]
    край = [л.т(р[i] * math.cos(а), -0.004, р[i] * math.sin(а)) for i, а in enumerate(угол)]
    u = lambda в: (в.co.x * 0.11 + сдвиг[0], в.co.z * 0.11 + сдвиг[1])
    ц = л.т(0, -0.002, 0)
    for i in range(n):
        i2 = (i + 1) % n
        л.грань([ц, дно[i], дно[i2]], [u(q) for q in (ц, дно[i], дно[i2])], 0)
        for а, б, мат in ((дно, верх, 1), (верх, край, 2 if сл.random() < 0.72 else 1)):
            в = [а[i], б[i], б[i2], а[i2]]
            л.грань(в, [(q.co.x * 0.4 + 0.5, q.co.z * 0.4 + 0.5) for q in в], мат)
    # обои свисают лоскутом
    for _ in range(3):
        i = сл.randrange(n)
        а, б = угол[i], угол[(i + 3) % n]
        р0 = р[i] * 0.97
        т1, т2 = л.т(р0 * math.cos(а), -0.03, р0 * math.sin(а)), л.т(р0 * math.cos(б), -0.03, р0 * math.sin(б))
        с = сл.uniform(0.62, 0.78)
        т3 = л.т(р0 * с * math.cos((а + б) / 2), -0.13, р0 * с * math.sin((а + б) / 2) - 0.10)
        л.грань([т1, т3, т2], [(0.1, 0.1), (0.3, 0.4), (0.5, 0.1)], 2)
        зад = [л.т(в.co.x, в.co.y + 0.004, в.co.z) for в in (т1, т2, т3)]
        л.грань(зад, [(0.1, 0.1), (0.5, 0.1), (0.3, 0.4)], 1)
    return л.готово()


отдать("RugHang", [ковёр()])
for н in "ABC":
    т = снимок(os.path.join(куда, f"Plank{н}_cover_plank{н}.jpg"), 768, 96)
    ярк = т.mean(axis=2, keepdims=True)
    свежее = np.array([0.86, 0.68, 0.44]) * (0.82 + 0.5 * (ярк - ярк.min()) / (ярк.max() - ярк.min() + 1e-6) * 0.5)
    отдать("PlankSnap" + н, [половина(н, с, [материал(f"snap{н}", т, 0.85), материал(f"snap_fresh{н}", свежее, 0.9)]) for с in (True, False)])
    for о in [о for о in bpy.data.objects if о.name.startswith(("Left", "Right"))]:
        bpy.data.objects.remove(о, do_unlink=True)
обои = снимок(os.path.join(куда, "WallSheet_cover_wall.jpg"), 512)
штукатурка = снимок(os.path.join(набор, "штукатурка_битая_цвет.jpg"), 256)
штукатурка = 0.66 * (0.55 + 0.45 * штукатурка / штукатурка.mean()) * np.array([1.0, 0.97, 0.92])
кирпич = снимок(os.path.join(набор, "кирпич_красный_цвет.jpg"), 512) * np.array([0.92, 0.80, 0.74])
м_обои, м_штук, м_кирпич = материал("wall_paper", обои * 0.90), материал("wall_plaster", штукатурка), материал("wall_brick", кирпич)
отдать("WallDent", [мятые(i, [м_обои, м_штук]) for i in range(3)])
отдать("WallHole", [кладка(i, [м_кирпич, м_штук, м_обои]) for i in range(3)])
