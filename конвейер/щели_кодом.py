# Окно и тряпка сценки «заткнуть щели в раме» (24.12.2026, пересмотр мини-игр, 3.1;
# автор: «выглядит странно, нужен фокус на самих щелях»; снимок холстины —
# `референсы/миниигры/щели в раме`) → `Дом.Годот/модели/сценки/`:
#   WindowFrame.glb — коробка и две створки, крупно: проём 2.2 × 2.0 единицы поля
#     сценки, середина проёма в нуле, лицом к −Y (в Godot к +Z); зазоры — ровно там,
#     где щели сценки (`Дом.Экран.Конопатить.ОКНО_Ш`, `ОКНО_В`);
#   WindowBroken.glb — она же без стёкол: в штапике осколки (окно под ковёр, 3.5);
#   Rag.glb — кусок холстины, свисает из кулака: хват в нуле, вниз по −Z;
#   RagPlug.glb — комок, который заталкивают: длиной по X, середина в нуле.
# Картинки — с фотографий свободного набора (CC0, `референсы/текстуры/набор_свободный`):
# краска по дереву перекрашена в белила, мешковина — в застиранный холст;
# морозный узор на стекле — шумом.
#   blender -b --factory-startup -P щели_кодом.py -- <куда> <набор_свободный/исходные>
import bpy
import bmesh
import math
import os
import random
import sys
import numpy as np
from mathutils import Vector, noise

ОКНО_Ш, ОКНО_В, ЗАЗОР = 2.2, 2.0, 0.026
КОРОБКА, СТВОРКА = 0.34, 0.17            # ширина досок
КОРОБКА_Г, СТВОРКА_Г = 0.10, 0.078       # насколько выступают к зрителю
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
    n = т.shape[0]
    к = bpy.data.images.new(имя, n, n)
    к.pixels[:] = np.dstack([np.clip(т, 0, 1), np.ones((n, n))]).ravel()
    к.pack()
    м = bpy.data.materials.new("щели_" + имя)
    м.use_nodes = True
    б = м.node_tree.nodes["Principled BSDF"]
    б.inputs["Roughness"].default_value = шер
    у = м.node_tree.nodes.new("ShaderNodeTexImage")
    у.image = к
    м.node_tree.links.new(у.outputs["Color"], б.inputs["Base Color"])
    return м


def краска():
    """Синяя краска снимка — белила, голое дерево — как было, у скола — тень."""
    т = снимок("краска_по_дереву_цвет.jpg", 512)
    ярк = т.mean(axis=2, keepdims=True)
    дерево = np.clip((т[:, :, :1] - т[:, :, 2:]) * 9.0 - 0.35, 0, 1)
    белила = np.array([0.80, 0.77, 0.68]) * (0.80 + 0.9 * (ярк - ярк.mean()))
    тень = np.abs(дерево - np.roll(дерево, 2, axis=0))
    return (белила * (1 - дерево) + np.clip(т * 1.35, 0, 1) * дерево) * (1 - 0.45 * тень)


def холст():
    т = снимок("мешковина_цвет.jpg", 256)
    ярк = т.mean(axis=2)
    пятна = np.array([[noise.noise(Vector((3 * math.cos(2 * math.pi * x / 256), 3 * math.sin(2 * math.pi * x / 256),
                                           3 * math.sin(2 * math.pi * y / 256)))) for x in range(256)] for y in range(256)])
    с = (0.55 + 0.45 * ярк / ярк.max() + 0.55 * (ярк - ярк.mean())) * (1 + 0.16 * пятна)
    return с[:, :, None] * np.array([0.80, 0.72, 0.58])


def мороз():
    """Стекло створки: морозный узор от краёв и углов, середина прозрачная."""
    ш, в = 192, 320
    y, x = np.mgrid[0:в, 0:ш] / np.array([в - 1, ш - 1]).reshape(2, 1, 1)
    край = np.minimum(np.minimum(x, 1 - x) * 0.6, np.minimum(y, (1 - y) * 1.9))      # снизу наросло выше всего
    шум = np.array([[noise.noise(Vector((i * 0.021, j * 0.021, 5.0))) + 0.55 * noise.noise(Vector((i * 0.06, j * 0.06, 1.0))) for i in range(ш)] for j in range(в)])
    # перья: полосы вдоль поля, изогнутого шумом
    перья = np.abs(np.sin((x * 21 + y * 13 + шум * 5.5) * 2.2)) * np.abs(np.sin((x * 17 - y * 24 + шум * 4) * 1.7))
    густо = np.clip(1.15 - край * 7.5 + шум * 0.75, 0, 1)
    а = np.clip(густо * (0.35 + 0.65 * перья), 0, 1) ** 1.3 * 0.8
    к = bpy.data.images.new("gap_frost", ш, в, alpha=True)
    к.pixels[:] = np.dstack([np.full((в, ш), 0.80), np.full((в, ш), 0.88), np.full((в, ш), 0.96), а]).ravel()
    к.pack()
    м = bpy.data.materials.new("щели_мороз")
    м.use_nodes = True
    м.surface_render_method = "BLENDED"
    б = м.node_tree.nodes["Principled BSDF"]
    б.inputs["Roughness"].default_value = 0.6
    у = м.node_tree.nodes.new("ShaderNodeTexImage")
    у.image = к
    м.node_tree.links.new(у.outputs["Color"], б.inputs["Base Color"])
    м.node_tree.links.new(у.outputs["Alpha"], б.inputs["Alpha"])
    return м


def объект(bm, имя, мат, гладко):
    for f in bm.faces:
        f.smooth = гладко
    me = bpy.data.meshes.new(имя)
    bm.to_mesh(me)
    bm.free()
    me.materials.append(мат)
    о = bpy.data.objects.new(имя, me)
    bpy.context.scene.collection.objects.link(о)
    print(f"[щели] {имя}: треугольников {sum(len(p.vertices) - 2 for p in me.polygons)}")
    return о


def брусок(bm, uv, x0, x1, z0, z1, перёд, зад, фаска, сл):
    """Доска рамы: волокно вдоль длинной стороны, фаска по лицу."""
    старые = set(bm.faces)
    r = bmesh.ops.create_cube(bm, size=1.0)
    for v in r["verts"]:
        v.co = Vector((x0 + (v.co.x + 0.5) * (x1 - x0), -зад - (0.5 - v.co.y) * (перёд - зад), z0 + (v.co.z + 0.5) * (z1 - z0)))
    лицо = [e for e in bm.edges if all(v in r["verts"] and abs(v.co.y + перёд) < 1e-6 for v in e.verts)]
    bmesh.ops.bevel(bm, geom=лицо, offset=фаска, segments=2, affect="EDGES", profile=0.6)
    стоймя = (z1 - z0) > (x1 - x0)
    du, dv = сл.random(), сл.random()
    новые = [f for f in bm.faces if f not in старые]
    bmesh.ops.recalc_face_normals(bm, faces=новые)
    for f in новые:
        for l in f.loops:
            c = l.vert.co
            вдоль, поперёк = (c.z, c.x) if стоймя else (c.x, c.z)
            l[uv].uv = (вдоль / 0.8 + du, (поперёк + c.y) / 0.8 + dv)


def рама(мат, выбито=False):
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    сл = random.Random("рама")
    X, Z, g, К, С = ОКНО_Ш / 2, ОКНО_В / 2, ЗАЗОР / 2, КОРОБКА, СТВОРКА
    # коробка: стойки во всю высоту, верх и низ между ними
    for x0, x1 in ((-X - К, -X - g), (X + g, X + К)):
        брусок(bm, uv, x0, x1, -Z - К, Z + К, КОРОБКА_Г, 0.0, 0.014, сл)
    for z0, z1 in ((-Z - К, -Z - g), (Z + g, Z + К)):
        брусок(bm, uv, -X - g, X + g, z0, z1, КОРОБКА_Г - 0.002, 0.0, 0.014, сл)
    # створки: обвязка и штапик у стекла
    for a, b in ((-X + g, -g), (g, X - g)):
        for x0, x1 in ((a, a + С), (b - С, b)):
            брусок(bm, uv, x0, x1, -Z + g, Z - g, СТВОРКА_Г, 0.012, 0.010, сл)
        for z0, z1 in ((-Z + g, -Z + g + С), (Z - g - С, Z - g)):
            брусок(bm, uv, a + С - 0.004, b - С + 0.004, z0, z1, СТВОРКА_Г - 0.002, 0.012, 0.010, сл)
        for x0, x1 in ((a + С - 0.004, a + С + 0.024), (b - С - 0.024, b - С + 0.004)):
            брусок(bm, uv, x0, x1, -Z + g + С, Z - g - С, 0.045, 0.012, 0.012, сл)
        for z0, z1 in ((-Z + g + С - 0.004, -Z + g + С + 0.024), (Z - g - С - 0.024, Z - g - С + 0.004)):
            брусок(bm, uv, a + С, b - С, z0, z1, 0.045, 0.012, 0.012, сл)
    # стёкла — двумя листами, вторая створка узором наоборот
    for н, (a, b) in enumerate(((-X + g, -g), (g, X - g))):
        x0, x1, z0, z1 = a + С, b - С, -Z + g + С, Z - g - С
        if выбито:
            # осколки в штапике: по краям, острыми концами внутрь; середины нет
            ж = random.Random("осколки%d" % н)
            углы = ((x0, z0), (x1, z0), (x1, z1), (x0, z1))
            for i in range(4):
                (ax, az), (bx, bz) = углы[i], углы[(i + 1) % 4]
                nx, nz = -(bz - az), bx - ax
                дл = math.hypot(nx, nz)
                nx, nz = nx / дл, nz / дл
                т = 0.0
                while т < 0.97:
                    до = min(1.0, т + ж.uniform(0.07, 0.26))
                    if ж.random() < 0.72:
                        г, к = ж.uniform(0.05, 0.24), т + (до - т) * ж.uniform(0.15, 0.85)
                        тр = [(ax + (bx - ax) * q + nx * s, az + (bz - az) * q + nz * s) for q, s in ((т, -0.004), (до, -0.004), (к, г))]
                        f = bm.faces.new([bm.verts.new((px, -0.02, pz)) for px, pz in тр])
                        f.material_index = 1
                        for l, (px, pz) in zip(f.loops, тр):
                            l[uv].uv = ((px - x0) / (x1 - x0), (pz - z0) / (z1 - z0))
                    т = до
            continue
        f = bm.faces.new([bm.verts.new(p) for p in ((x0, -0.02, z0), (x1, -0.02, z0), (x1, -0.02, z1), (x0, -0.02, z1))])
        f.material_index = 1
        for l, (u, v) in zip(f.loops, ((0, 0), (1, 0), (1, 1), (0, 1))):
            l[uv].uv = (1 - u if н else u, v)
    о = объект(bm, "WindowBroken" if выбито else "WindowFrame", мат, False)
    о.data.materials.append(мороз())
    return о


def лоскут(мат):
    """Кусок холстины, зажатый сверху: складки расходятся вниз, край рваный."""
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    n, m = 34, 30
    точки = []
    for j in range(m + 1):
        v = j / m
        ряд = []
        for i in range(n + 1):
            u = i / n - 0.5
            рвань = 1 + 0.16 * noise.noise(Vector((u * 7, 0.3, 1.7))) if v > 0.5 else 1
            ш = 0.045 + 0.20 * v ** 0.75
            x = u * ш * (1 + 0.10 * noise.noise(Vector((v * 5, u * 2, 4.1)))) + 0.035 * v * v * math.sin(2.2 * v)
            z = 0.02 - 0.30 * v * рвань + 0.03 * abs(u) * v
            y = (0.026 * math.sin(u * 19 + 2.6 * v) * (0.35 + 0.65 * v) + 0.020 * math.sin(u * 7 - 4 * v + 1.0) * v
                 + 0.024 * noise.noise(Vector((u * 5, v * 6, 9.0))) + 0.007 * noise.noise(Vector((u * 17, v * 17, 2.0))))
            ряд.append((bm.verts.new((x, y, z)), (u + 0.5, v)))
        точки.append(ряд)
    for j in range(m):
        for i in range(n):
            угол = (точки[j][i], точки[j + 1][i], точки[j + 1][i + 1], точки[j][i + 1])
            f = bm.faces.new([p[0] for p in угол])
            for l, p in zip(f.loops, угол):
                l[uv].uv = (p[1][0] * 1.1, p[1][1] * 1.5)
    return объект(bm, "Rag", мат, True)


def комок(мат):
    """Затолканный кусок: холстину набили пальцем — складка на складку поперёк щели. Во всю длину почти
    одной толщины, концы ныряют: соседние куски заходят друг на друга, и вдоль щели идёт ткань, а не бусы
    (F2 25.12, № 11)."""
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    n, m = 60, 26
    кольца = []
    for i in range(n + 1):
        x = -1 + 2 * i / n
        толщ = max(0.0, 1 - abs(x) ** 5) ** 0.5
        ряд = []
        for j in range(m):
            а = 2 * math.pi * j / m
            c, s = math.cos(а), math.sin(а)
            мято = noise.noise(Vector((x * 1.7, c * 0.9, s * 0.9 + 2)))
            наискось = 0.34 * s + 0.20 * c + 1.1 * мято
            петля = abs(math.sin(math.pi * (x * 4.3 + наискось)))                  # петля ткани, между петлями — острая складка
            вторая = abs(math.sin(math.pi * (x * 2.1 - 1.3 * s + 1.7 * noise.noise(Vector((x * 2.3, c, s + 7))))))
            r = толщ * (0.70 + 0.20 * петля ** 0.6 + 0.16 * вторая ** 0.5 + 0.22 * мято)
            ряд.append(bm.verts.new((x * 0.074, c * 0.031 * r, s * 0.033 * r + 0.0015 * math.sin(7 * x))))
        кольца.append(ряд)
    for i in range(n):
        for j in range(m):
            k = (j + 1) % m
            f = bm.faces.new((кольца[i][j], кольца[i + 1][j], кольца[i + 1][k], кольца[i][k]))
            for l, (ii, jj) in zip(f.loops, ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))):
                l[uv].uv = (ii / n * 1.7, jj / m * 2.0)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return объект(bm, "RagPlug", мат, True)


белила, ткань = материал("gap_paint", краска(), 0.75), материал("gap_linen", холст(), 0.95)
for о in (рама(белила), рама(белила, выбито=True), лоскут(ткань), комок(ткань)):
    for другой in bpy.context.view_layer.objects:
        другой.select_set(False)
    о.select_set(True)
    bpy.context.view_layer.objects.active = о
    путь = os.path.join(куда, о.name + ".glb")
    bpy.ops.export_scene.gltf(filepath=путь, export_format="GLB", use_selection=True, export_image_format="AUTO")
    print(f"[щели] {о.name} → {путь}")
