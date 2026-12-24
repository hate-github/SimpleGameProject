# Доски, из которых собрана ломаемая мебель (24.12.2026, пересмотр мини-игр, 3.7; автор:
# «мебель разбивают… бьём по конструкции — она расшатывается и разваливается»)
# → `Дом.Годот/модели/сценки/Break*.glb`. В каждом файле две части:
#   Slab — целая плаха в единицу по каждой оси: длина X (волокно по ней), толщина Y, ширина Z;
#   Stub — та же, но переломленная: край +X рваный, из двух слоёв, в изломе светлое дерево.
# Сценка (`Дом.Экран/Ломать.cs`) тянет плаху до размеров детали (`ВещиНаДоске.Плаха`).
# Материалы: Veneer — тёмный шпон мебели квартиры, Paint — голубая краска табурета,
# Raw — голая доска, Burnt — обгорелая, Seat — красная обивка стула.
# Картинки — с фотографий свободного набора (CC0, `референсы/текстуры/набор_свободный`).
#   blender -b --factory-startup -P ломать_кодом.py -- <куда> <набор_свободный/исходные>
import bpy
import bmesh
import os
import random
import sys
import numpy as np
from mathutils import Vector, noise

куда, набор = sys.argv[sys.argv.index("--") + 1:][:2]
os.makedirs(куда, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
N = 256
ЛИЦО, КРОМКА = 0.62, 0.80        # доли картинки снизу вверх: лицо, кромка, дальше — торец и излом


def снимок(файл, n):
    к = bpy.data.images.load(os.path.join(набор, файл))
    к.scale(n, n)
    т = np.array(к.pixels[:], dtype=np.float64).reshape(n, n, 4)[:, :, :3]
    bpy.data.images.remove(к)
    return т


def ровно(т):
    я = т.mean(axis=2)
    return (я - я.mean()) / я.std()


def шум(мx, мy, сид):
    return np.array([[noise.noise(Vector((i * мx, j * мy, сид))) for i in range(N)] for j in range(N)])


волокно = ровно(снимок("фанера_цвет.jpg", N))
пятна = шум(0.018, 0.045, 3.0)


def картинка(вид):
    """Волокно — по u (x картинки)."""
    y = np.mgrid[0:N, 0:N][0] / N
    if вид == "Veneer":
        ц = np.array([0.36, 0.23, 0.125]) * (1 + 0.17 * волокно + 0.18 * пятна)[:, :, None]
        кромка, излом = np.array([0.24, 0.15, 0.085]), np.array([0.74, 0.58, 0.38])
    elif вид == "Paint":
        фото = ровно(снимок("краска_по_дереву_цвет.jpg", N))
        ц = np.array([0.55, 0.67, 0.73]) * (1 + 0.10 * фото + 0.10 * пятна)[:, :, None]
        голо = np.clip((шум(0.05, 0.16, 8.0) - 0.30) * 7, 0, 1)[:, :, None]       # краска сошла — дерево
        ц = ц * (1 - голо) + np.array([0.46, 0.34, 0.22]) * (1 + 0.2 * волокно)[:, :, None] * голо
        кромка, излом = np.array([0.46, 0.57, 0.63]), np.array([0.76, 0.62, 0.42])
    elif вид == "Raw":
        ц = np.array([0.60, 0.46, 0.30]) * (1 + 0.17 * волокно + 0.22 * пятна)[:, :, None]
        кромка, излом = np.array([0.52, 0.39, 0.25]), np.array([0.80, 0.66, 0.45])
    elif вид == "Burnt":
        чешуя = np.clip(np.abs(шум(0.10, 0.22, 5.0)) * 5, 0, 1)
        ц = np.array([0.085, 0.075, 0.070]) * (0.45 + 0.9 * чешуя + 0.10 * волокно)[:, :, None]
        ц = ц + np.clip(пятна - 0.2, 0, 1)[:, :, None] * np.array([0.10, 0.07, 0.045])
        кромка, излом = np.array([0.07, 0.06, 0.055]), np.array([0.30, 0.19, 0.11])
    else:
        ткань = ровно(снимок("сукно_цвет.jpg", N))
        ц = np.array([0.42, 0.13, 0.125]) * (1 + 0.10 * ткань + 0.18 * пятна)[:, :, None]
        кромка, излом = np.array([0.34, 0.10, 0.10]), np.array([0.72, 0.60, 0.40])
    край = кромка * (1 + 0.14 * волокно)[:, :, None]
    торец = излом * (1 + 0.20 * волокно + 0.12 * np.sin(y * 260))[:, :, None]
    y = y[:, :, None]
    return np.where(y < ЛИЦО, ц, np.where(y < КРОМКА, край, торец))


def материал(вид, шер):
    т = картинка(вид)
    к = bpy.data.images.new("break_" + вид.lower(), N, N)
    к.pixels[:] = np.dstack([np.clip(т, 0, 1), np.ones((N, N))]).ravel()
    к.pack()
    м = bpy.data.materials.new("ломать_" + вид)
    м.use_nodes = True
    б = next(у for у in м.node_tree.nodes if у.type == "BSDF_PRINCIPLED")
    б.inputs["Roughness"].default_value = шер
    у = м.node_tree.nodes.new("ShaderNodeTexImage")
    у.image = к
    м.node_tree.links.new(у.outputs["Color"], б.inputs["Base Color"])
    return м


ЛИСТ = {"лицо": (0.01, ЛИЦО - 0.01), "кромка": (ЛИЦО + 0.02, КРОМКА - 0.02), "торец": (КРОМКА + 0.02, 0.99)}


def плаха(имя, мат, рваная, сид):
    """Оси Blender: длина X, ширина Y (в Godot −Z), толщина Z (в Godot Y)."""
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    сл = random.Random(сид)

    def грань(точки, лист, u, v):
        f = bm.faces.new([bm.verts.new(т) for т in точки])
        от, до = ЛИСТ[лист]
        for l, т in zip(f.loops, точки):
            l[uv].uv = (u(т), от + (до - от) * v(т))

    вдоль = lambda т: т[0] + 0.5
    попер = lambda т: т[1] + 0.5
    высоко = lambda т: т[2] + 0.5
    n = 11 if рваная else 1
    for z0, z1 in ((-0.5, 0.0), (0.0, 0.5)) if рваная else ((-0.5, 0.5),):
        к = []
        for j in range(n + 1):
            зуб = (0.5 - (0.02 if j % 2 else 0.12) - сл.uniform(0.0, 0.16)) if рваная else 0.5
            к.append((j / n - 0.5, зуб))
        for (y0, e0), (y1, e1) in zip(к, к[1:]):
            if z1 == 0.5:
                грань([(-0.5, y0, z1), (e0, y0, z1), (e1, y1, z1), (-0.5, y1, z1)], "лицо", вдоль, попер)
            else:
                грань([(0.15, y0, z1), (e0, y0, z1), (e1, y1, z1), (0.15, y1, z1)], "торец", вдоль, попер)
            if z0 == -0.5:
                грань([(-0.5, y1, z0), (e1, y1, z0), (e0, y0, z0), (-0.5, y0, z0)], "лицо", вдоль, попер)
            else:
                грань([(0.15, y1, z0), (e1, y1, z0), (e0, y0, z0), (0.15, y0, z0)], "торец", вдоль, попер)
            грань([(e0, y0, z0), (e1, y1, z0), (e1, y1, z1), (e0, y0, z1)], "торец", попер, высоко)
        e0, e1 = к[0][1], к[-1][1]
        грань([(-0.5, -0.5, z0), (e0, -0.5, z0), (e0, -0.5, z1), (-0.5, -0.5, z1)], "кромка", вдоль, высоко)
        грань([(e1, 0.5, z0), (-0.5, 0.5, z0), (-0.5, 0.5, z1), (e1, 0.5, z1)], "кромка", вдоль, высоко)
        грань([(-0.5, 0.5, z0), (-0.5, -0.5, z0), (-0.5, -0.5, z1), (-0.5, 0.5, z1)], "торец", попер, высоко)
    me = bpy.data.meshes.new(имя)
    bm.to_mesh(me)
    bm.free()
    me.materials.append(мат)
    о = bpy.data.objects.new(имя, me)
    bpy.context.scene.collection.objects.link(о)
    return о


for вид, шер in (("Veneer", 0.55), ("Paint", 0.7), ("Raw", 0.9), ("Burnt", 0.95), ("Seat", 0.95)):
    мат = материал(вид, шер)
    вещи = [плаха("Slab", мат, False, вид), плаха("Stub", мат, True, вид + "излом")]
    bpy.context.view_layer.update()
    for о in вещи:
        о.select_set(True)
    путь = os.path.join(куда, "Break" + вид + ".glb")
    bpy.ops.export_scene.gltf(filepath=путь, export_format="GLB", use_selection=True, export_image_format="JPEG")
    print(f"[ломать] {вид} → {путь}")
    for о in вещи:
        bpy.context.scene.collection.objects.unlink(о)        # имена частей у всех файлов одни
        о.name = вид + о.name
