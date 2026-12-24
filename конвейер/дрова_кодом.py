# Рубка дров (24.12.2026, пересмотр мини-игр, 3.7; автор: «топором на улице рубят поленья
# и деревья, когда собирают ресурсы») → два файла:
#   Firewood.glb — сценка (`Дом.Экран/Рубить.cs`): Round — чурбак, HalfA/HalfB — он же, расколотый
#     пополам (плоскость раскола x = 0, HalfA — в сторону +X), Block — колода с зарубками. Каждая
#     часть — в единицу: поперечник 1, высота 1, середина в нуле, стоит вдоль Y (Godot).
#   FelledTree.glb — двор, в метрах: Stump — пень (низ в нуле), Trunk — срубленный ствол, лежит
#     вдоль +Z комлем к нулю, Pile — сложенные поленья (`Дом.Годот/Мир.Рубка.cs`).
# Кора и волокно — с фотографий свободного набора (CC0, `референсы/текстуры/набор_свободный`),
# кольца спила — кодом. Картинку коры берёт и ствол сценки (`Стол3D.Рубка.cs`).
#   blender -b --factory-startup -P дрова_кодом.py -- <куда_сценка> <куда_двор> <набор_свободный/исходные>
import bpy
import bmesh
import math
import os
import random
import sys
import numpy as np
from mathutils import Matrix, Vector, noise

сценка, двор, набор = sys.argv[sys.argv.index("--") + 1:][:3]
for п in (сценка, двор):
    os.makedirs(п, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
N = 256


def снимок(файл, n=N):
    к = bpy.data.images.load(os.path.join(набор, файл))
    к.scale(n, n)
    т = np.array(к.pixels[:], dtype=np.float64).reshape(n, n, 4)[:, :, :3]
    bpy.data.images.remove(к)
    return т


def ровно(т):
    я = т.mean(axis=2)
    return (я - я.mean()) / я.std()


def кора():
    """Серо-бурая, трещины темнее: свет — с фотографии, глубина — с карты высот."""
    цвет, высота = ровно(снимок("кора_цвет.jpg")), снимок("кора_высота.jpg").mean(axis=2)
    высота = np.clip((высота - np.percentile(высота, 4)) / (np.percentile(высота, 92) - np.percentile(высота, 4)), 0, 1)
    ц = np.array([0.30, 0.255, 0.21]) * (0.38 + 0.72 * высота + 0.07 * цвет)[:, :, None]
    return ц + (np.clip(высота - 0.8, 0, 1) * 0.35)[:, :, None] * np.array([0.9, 0.95, 1.0])


def спил():
    """Кольца от середины картинки, трещины от сердцевины, по краю — кора."""
    y, x = np.mgrid[0:N, 0:N] / N - 0.5
    у = np.arctan2(y, x)
    r = np.hypot(x, y) * (1 + 0.035 * np.sin(3 * у + 1) + 0.02 * np.sin(7 * у))
    зерно = np.array([[noise.noise(Vector((i * 0.06, j * 0.06, 2.0))) for i in range(N)] for j in range(N)])
    кольца = 0.5 + 0.5 * np.sin((r + 0.006 * зерно) * 150)
    ц = np.array([0.74, 0.58, 0.38]) * (0.80 + 0.20 * кольца + 0.10 * зерно)[:, :, None]
    ц = ц * (1 - 0.28 * np.exp(-(r / 0.12) ** 2))[:, :, None]                      # сердцевина темнее
    for а, до in ((0.4, 0.34), (2.3, 0.22), (3.9, 0.30), (5.3, 0.16)):
        мимо = np.abs(np.sin(у - а)) * r * np.where(np.cos(у - а) > 0, 1, 99)
        ц = ц * (1 - 0.7 * np.clip(1 - мимо / (0.007 * (1.1 - r / до)).clip(1e-4), 0, 1) * (r < до))[:, :, None]
    край = np.clip((r - 0.445) / 0.012, 0, 1)[:, :, None]
    return ц * (1 - край) + np.array([0.17, 0.135, 0.105]) * край


def раскол():
    """Свежее дерево вдоль волокна: волокно — по v (вверх картинки)."""
    в = np.rot90(ровно(снимок("фанера_цвет.jpg")))
    y, x = np.mgrid[0:N, 0:N] / N
    рвань = np.array([[noise.noise(Vector((i * 0.16, j * 0.014, 7.0))) for i in range(N)] for j in range(N)])
    ц = np.array([0.80, 0.63, 0.41]) * (1 + 0.10 * в + 0.26 * рвань)[:, :, None]
    край = np.clip((np.abs(x - 0.5) - 0.46) / 0.02, 0, 1)[:, :, None]
    return ц * (1 - край) + np.array([0.20, 0.155, 0.12]) * край


def материал(имя, т, шер):
    к = bpy.data.images.new("wood_" + имя, N, N)
    к.pixels[:] = np.dstack([np.clip(т, 0, 1), np.ones((N, N))]).ravel()
    к.pack()
    м = bpy.data.materials.new("рубка_" + имя)
    м.use_nodes = True
    б = next(у for у in м.node_tree.nodes if у.type == "BSDF_PRINCIPLED")
    б.inputs["Roughness"].default_value = шер
    у = м.node_tree.nodes.new("ShaderNodeTexImage")
    у.image = к
    м.node_tree.links.new(у.outputs["Color"], б.inputs["Base Color"])
    return м


КОРА, СПИЛ, РАСКОЛ = материал("bark", кора(), 0.95), материал("rings", спил(), 0.85), материал("split", раскол(), 0.85)
МАТ = [КОРА, СПИЛ, РАСКОЛ]


class Тело:
    """Одна часть файла: лица с картинкой и своей развёрткой. Оси Blender: Z — вверх."""

    def __init__(я, имя):
        я.имя, я.bm = имя, bmesh.new()
        я.uv = я.bm.loops.layers.uv.new("UVMap")

    def лицо(я, точки, uv, мат, гладко=False):
        f = я.bm.faces.new([я.bm.verts.new(т) for т in точки])
        f.material_index, f.smooth = мат, гладко
        for l, т in zip(f.loops, uv):
            l[я.uv].uv = т
        return f

    def готово(я):
        bmesh.ops.remove_doubles(я.bm, verts=я.bm.verts, dist=1e-5)
        bmesh.ops.recalc_face_normals(я.bm, faces=я.bm.faces)
        me = bpy.data.meshes.new(я.имя)
        я.bm.to_mesh(me)
        я.bm.free()
        for м in МАТ:
            me.materials.append(м)
        о = bpy.data.objects.new(я.имя, me)
        bpy.context.scene.collection.objects.link(о)
        return о


КРУГОМ = 20


def обвод(сид, r=0.5, бугры=0.03):
    """Неровный круг: радиус по углу."""
    с = random.Random(сид).uniform(0, 50)
    return lambda а: r * (1 - бугры + бугры * (noise.noise(Vector((math.cos(а) * 1.4 + с, math.sin(а) * 1.4, с))) + 0.6 * math.sin(3 * а + с)))


def чурбак(т, R, z0, z1, от=0.0, до=math.tau, где=Matrix(), кора_раз=2.0, верх=СПИЛ, доля_спила=1.0):
    """Кусок ствола: кора кругом (или дугой от..до) и два спила. `где` — куда поставить."""
    n = КРУГОМ if до - от > 6 else КРУГОМ // 2
    у = [от + (до - от) * i / n for i in range(n + 1)]
    м = lambda а, z: где @ Vector((R(а) * math.cos(а), R(а) * math.sin(а), z))
    # картинка спила — квадрат в поперечник куска
    ш = max(R(а) for а in у) * 2 * 1.02
    дл = (z1 - z0) / (2 * math.pi * R(0)) * кора_раз
    for а, б in zip(у, у[1:]):
        т.лицо([м(а, z0), м(б, z0), м(б, z1), м(а, z1)],
               [(а / math.tau * кора_раз, 0), (б / math.tau * кора_раз, 0), (б / math.tau * кора_раз, дл), (а / math.tau * кора_раз, дл)], 0, True)
        for z in (z0, z1):
            точки = [где @ Vector((0, 0, z)), м(а, z), м(б, z)]
            uv = [(0.5, 0.5)] + [(0.5 + R(в) * math.cos(в) / ш, 0.5 + R(в) * math.sin(в) / ш) for в in (а, б)]
            т.лицо(точки, uv, МАТ.index(верх))


def полено(т, R, z0, z1, сторона, где=Matrix(), сид=0):
    """Половина чурбака: дуга коры, спилы и расколотая грань — чуть рваная."""
    от = -math.pi / 2 if сторона > 0 else math.pi / 2
    чурбак(т, R, z0, z1, от, от + math.pi, где)
    y0, y1 = -R(-math.pi / 2), R(math.pi / 2)
    ny, nz = 6, 5
    сл = random.Random(сид)

    def Г(i, j):
        y, z = y0 + (y1 - y0) * i / ny, z0 + (z1 - z0) * j / nz
        край = i in (0, ny) or j in (0, nz)
        x = 0 if край else сторона * (0.012 + 0.05 * noise.noise(Vector((y * 7, z * 1.3, сид * 3.1 + 5)))) * (R(0) / 0.5)
        return где @ Vector((x, y, z)), (0.02 + 0.96 * i / ny, j / nz)
    for i in range(ny):
        for j in range(nz):
            к = [Г(i, j), Г(i + 1, j), Г(i + 1, j + 1), Г(i, j + 1)]
            т.лицо([т_ for т_, _ in к], [uv for _, uv in к], 2, True)


def файл(путь, части):
    вещи = [ч.готово() for ч in части]
    for о in bpy.data.objects:
        о.select_set(о in вещи)
    bpy.ops.export_scene.gltf(filepath=путь, export_format="GLB", use_selection=True, export_image_format="JPEG")
    print(f"[дрова] {путь}: " + ", ".join(f"{о.name} {len(о.data.polygons)}" for о in вещи))
    for о in вещи:
        bpy.data.objects.remove(о)


# ---- сценка ----
обвод_ч = обвод(3)
цел, лев, прав, колода = Тело("Round"), Тело("HalfB"), Тело("HalfA"), Тело("Block")
чурбак(цел, обвод_ч, -0.5, 0.5)
полено(прав, обвод_ч, -0.5, 0.5, 1, сид=1)
полено(лев, обвод_ч, -0.5, 0.5, -1, сид=1)
чурбак(колода, обвод(11, бугры=0.05), -0.5, 0.5, кора_раз=3.0)
for а, x, y, дл in ((0.2, 0.05, 0.02, 0.30), (-0.5, -0.12, 0.10, 0.22), (0.9, 0.14, -0.12, 0.20), (1.5, -0.05, -0.18, 0.16), (0.1, -0.2, -0.05, 0.14)):
    # следы топора на колоде: узкая тёмная щель
    к, п = Vector((math.sin(а), math.cos(а), 0)) * дл / 2, Vector((math.cos(а), -math.sin(а), 0)) * 0.012
    с = Vector((x, y, 0.503))
    колода.лицо([с - к, с + п, с + к, с - п], [(0.96, 0.02), (0.99, 0.02), (0.99, 0.05), (0.96, 0.05)], 0)
файл(os.path.join(сценка, "Firewood.glb"), [цел, прав, лев, колода])

# ---- двор (метры) ----
пень, ствол, куча = Тело("Stump"), Тело("Trunk"), Тело("Pile")
R, ВЫШЕ = 0.17, 0.42


def срез(т, R, z, знак, кол, где=Matrix(), сид=0):
    """Конец, что рубили топором: с одной стороны косой затёс, с другой — рваный излом."""
    обв = обвод(сид, R)
    ряд = []
    for i in range(кол + 1):
        а = math.tau * i / кол
        x, y = обв(а) * math.cos(а), обв(а) * math.sin(а)
        # затёс — в сторону +X, глубина 2/3 ствола; дальше излом щепой
        в = z + знак * (-0.16 * max(0.0, (x + 0.33 * R) / (1.33 * R)) if x > -0.33 * R else 0.03 + 0.05 * abs(noise.noise(Vector((x * 40, y * 40, сид)))))
        ряд.append(Vector((x, y, в)))
    return ряд


def рубленый(т, R0, R1, z0, z1, верхом, сид, где=Matrix(), колец=6, изгиб=0.0):
    """Ствол от z0 до z1; рубленый конец — верхний (`верхом`) или нижний."""
    n = КРУГОМ
    ряды = []
    for k in range(колец + 1):
        д = k / колец
        z = z0 + (z1 - z0) * д
        r = R0 + (R1 - R0) * д
        ц = Vector((изгиб * math.sin(д * 3.0), изгиб * 0.6 * math.sin(д * 5.0 + 1) - изгиб * 0.6 * math.sin(1), 0))
        if (верхом and k == колец) or (not верхом and k == 0):
            ряды.append([т_ + ц for т_ in срез(т, r, z, 1 if верхом else -1, n, сид=сид)])
        else:
            обв = обвод(сид, r)
            ряды.append([Vector((обв(math.tau * i / n) * math.cos(math.tau * i / n), обв(math.tau * i / n) * math.sin(math.tau * i / n), z)) + ц for i in range(n + 1)])
    вдоль = 0.0
    for (а, б), k in zip(zip(ряды, ряды[1:]), range(колец)):
        дл = (z1 - z0) / колец / (2 * math.pi * R0)
        for i in range(n):
            т.лицо([где @ в for в in (а[i], а[i + 1], б[i + 1], б[i])],
                   [(i / n, вдоль), ((i + 1) / n, вдоль), ((i + 1) / n, вдоль + дл), (i / n, вдоль + дл)], 0, True)
        вдоль += дл
    for ряд, рубили in ((ряды[0], not верхом), (ряды[-1], верхом)):
        ц = sum(ряд[:-1], Vector()) / n
        if рубили:
            ц.z = ряд[0].z * 0.25 + max(ряд, key=lambda в: в.z if верхом else -в.z).z * 0.75
        for i in range(n):
            uv = lambda в: (0.5 + в.x / (2.4 * R0), 0.5 + в.y / (2.4 * R0) * 0.8)
            т.лицо([где @ ц, где @ ряд[i], где @ ряд[i + 1]], [uv(ц), uv(ряд[i]), uv(ряд[i + 1])], 2 if рубили else 1)


рубленый(пень, R * 1.18, R, -0.12, ВЫШЕ, True, 21, колец=4)
# ствол лежит вдоль +Z Godot = −Y Blender: комель у нуля
лёг = Matrix.Translation((0, 0, R * 0.86)) @ Matrix.Rotation(math.pi / 2, 4, "X")
рубленый(ствол, R, 0.075, 0.0, 3.5, False, 22, лёг, колец=10, изгиб=0.05)
сл = random.Random(5)
for z, а, дл, r in ((1.15, 0.5, 0.55, 0.045), (1.7, 2.4, 0.34, 0.04), (2.15, 1.4, 0.75, 0.04), (2.65, 3.4, 0.30, 0.03), (2.95, 0.1, 0.62, 0.03), (3.2, 2.0, 0.45, 0.025)):
    # сучья: короткие обломаны, длинные торчат вверх и вбок, вперёд к вершине
    вбок = Vector((math.cos(а), math.sin(а), 0.75)).normalized()
    q = Vector((0, 0, 1)).rotation_difference(вбок).to_matrix().to_4x4()
    где = лёг @ Matrix.Translation((0, 0, z)) @ q
    обв = обвод(int(z * 10), 1.0)
    for k in range(3):
        r0, r1 = r * (1 - 0.27 * k), r * (1 - 0.27 * (k + 1))
        for i in range(7):
            а0, а1 = math.tau * i / 7, math.tau * (i + 1) / 7
            гн = lambda k_: Vector((0.05 * math.sin(k_ * 1.7 + z), 0.04 * math.cos(k_ * 2.1), дл * k_ / 3))
            ствол.лицо([где @ (гн(k) + Vector((math.cos(а0), math.sin(а0), 0)) * r0), где @ (гн(k) + Vector((math.cos(а1), math.sin(а1), 0)) * r0),
                        где @ (гн(k + 1) + Vector((math.cos(а1), math.sin(а1), 0)) * r1), где @ (гн(k + 1) + Vector((math.cos(а0), math.sin(а0), 0)) * r1)],
                       [(i / 7 * 0.4, k * 0.2), ((i + 1) / 7 * 0.4, k * 0.2), ((i + 1) / 7 * 0.4, k * 0.2 + 0.2), (i / 7 * 0.4, k * 0.2 + 0.2)], 0, True)
    for i in range(7):
        а0, а1 = math.tau * i / 7, math.tau * (i + 1) / 7
        ств = гн(3)
        ствол.лицо([где @ (ств + Vector((0, 0, 0.02))), где @ (ств + Vector((math.cos(а0), math.sin(а0), 0)) * r1), где @ (ств + Vector((math.cos(а1), math.sin(а1), 0)) * r1)],
                   [(0.5, 0.5), (0.55, 0.5), (0.5, 0.55)], 2)
# поленья: четыре ряда, лежат вдоль X, грань — куда легла
for ряд, шт in enumerate((5, 4, 3, 2)):
    for i in range(шт):
        д, r = сл.uniform(0.33, 0.38), сл.uniform(0.085, 0.10)
        где = (Matrix.Translation((сл.uniform(-0.03, 0.03), (i - (шт - 1) / 2) * 0.185 + сл.uniform(-0.01, 0.01), 0.05 + ряд * 0.105))
               @ Matrix.Rotation(сл.uniform(-0.10, 0.10), 4, "Z") @ Matrix.Rotation(math.pi / 2, 4, "Y")
               @ Matrix.Rotation(сл.choice((math.pi, math.pi, 0.5, -0.4)) + сл.uniform(-0.2, 0.2), 4, "Z"))
        полено(куча, обвод(ряд * 9 + i, r), -д / 2, д / 2, 1, где, сид=ряд * 5 + i)
файл(os.path.join(двор, "FelledTree.glb"), [пень, ствол, куча])
