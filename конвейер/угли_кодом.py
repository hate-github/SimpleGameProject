# Угли зала между жизнями (25.12.2026, F2 № 55; автор: «сами угольки переработать, неправильно
# смотрятся в чаше» — были кубики). Уголь — отломок обгоревшей ветки: гранёный, с ломаными
# торцами, у каждого свой. Куча в чаше уложена: каждый следующий лёг на тех, кто уже там.
#
#   blender -b --factory-startup -P угли_кодом.py -- <латинская папка>
#
# Embers.glb — шесть отломков (узлы Ember0…Ember5, длинной стороной по X, ~5 см);
# EmberBed.glb — зола и куча на дне чаши зала (ось Y вверх, ноль — край чаши).
# Жар рисует шейдер (`Зал3D.Угли.cs`): в цвете вершин R — накал отломка, G — близость к золе.

import math
import random
import sys

import bmesh
import bpy
from mathutils import Euler, Vector, noise

КУДА = sys.argv[sys.argv.index("--") + 1]
ЧАША_R = 0.46                       # `Зал.ЧАША_РАДИУС`


def отломок(зерно, длина, толщина):
    """Кусок ветки: неровный многоугольник вдоль X, торцы сломаны, рёбра сбиты."""
    сл = random.Random(зерно)
    граней = сл.choice((6, 7, 8))
    колец = 5
    bm = bmesh.new()
    углы = [math.tau * (i + сл.uniform(-0.28, 0.28)) / граней for i in range(граней)]
    радиусы = [сл.uniform(0.72, 1.12) for _ in range(граней)]
    кольца = []
    изгиб = сл.uniform(-0.18, 0.18)
    for к in range(колец):
        т = к / (колец - 1)
        кольцо = []
        for i in range(граней):
            r = толщина / 2 * радиусы[i] * (1 - 0.16 * abs(т * 2 - 1) ** 3)
            x = (т - 0.5) * длина
            if к in (0, колец - 1):                 # излом: торец не ровный
                x += (1 if к else -1) * длина * сл.uniform(-0.11, 0.07)
            y = r * math.cos(углы[i]) + изгиб * толщина * (1 - (2 * т - 1) ** 2)
            z = r * math.sin(углы[i])
            д = noise.noise(Vector((x * 60, y * 60, z * 60 + зерно))) * толщина * 0.10
            кольцо.append(bm.verts.new((x, y * (1 + д / толщина), z * (1 + д / толщина))))
        кольца.append(кольцо)
    for а, б in zip(кольца, кольца[1:]):
        for i in range(граней):
            j = (i + 1) % граней
            bm.faces.new((а[i], б[i], б[j], а[j]))
    for кольцо, знак in ((кольца[0], -1), (кольца[-1], 1)):
        с = sum((в.co for в in кольцо), Vector()) / граней
        середина = bm.verts.new(с + Vector((знак * длина * сл.uniform(-0.09, 0.03), 0, 0)))
        for i in range(граней):
            j = (i + 1) % граней
            bm.faces.new((кольцо[i], кольцо[j], середина) if знак > 0 else (кольцо[j], кольцо[i], середина))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    меш = bpy.data.meshes.new(f"отломок{зерно}")
    bm.to_mesh(меш)
    bm.free()
    return меш


def краска():
    м = bpy.data.materials.new("ember")
    м.use_nodes = True
    ш = next(у for у in м.node_tree.nodes if у.type == "BSDF_PRINCIPLED")
    ш.inputs["Base Color"].default_value = (0.03, 0.025, 0.022, 1)
    ш.inputs["Roughness"].default_value = 1.0
    ц = м.node_tree.nodes.new("ShaderNodeVertexColor")
    ц.layer_name = "Col"
    м.node_tree.links.new(ц.outputs["Color"], ш.inputs["Base Color"])
    return м


def цветом(меш, цвет):
    слой = меш.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
    for i, в in enumerate(меш.vertices):
        слой.data[i].color = цвет(в.co)
    меш.color_attributes.active_color = слой


def узел(имя, меш, м):
    о = bpy.data.objects.new(имя, меш)
    bpy.context.scene.collection.objects.link(о)
    меш.materials.clear()
    меш.materials.append(м)
    return о


def выгрузить(имя, что):
    bpy.ops.object.select_all(action="DESELECT")
    for о in что:
        о.select_set(True)
    bpy.context.view_layer.objects.active = что[0]
    bpy.ops.export_scene.gltf(filepath=f"{КУДА}/{имя}.glb", export_format="GLB", use_selection=True,
                              export_yup=True, export_normals=True, export_materials="EXPORT",
                              export_vertex_color="ACTIVE", export_all_vertex_colors=False)
    print(имя, sum(len(о.data.polygons) for о in что), "граней")


def дно(r):
    """Нутро чаши (`Зал3D.Чаша_меш`): высота от края."""
    точки = ((0.0, -0.21), (0.22, -0.19), (ЧАША_R - 0.09, -0.10), (ЧАША_R - 0.02, 0.01))
    for (а, x), (б, y) in zip(точки, точки[1:]):
        if r <= б:
            return x + (y - x) * (r - а) / (б - а)
    return точки[-1][1]


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    м = краска()
    виды = [отломок(11 + i * 5, д, т) for i, (д, т) in enumerate(
        ((0.056, 0.034), (0.048, 0.040), (0.066, 0.030), (0.042, 0.036), (0.060, 0.042), (0.050, 0.028)))]
    отломки = []
    for i, меш in enumerate(виды):
        копия = меш.copy()
        цветом(копия, lambda _: (0.55, 0.0, 0.0, 1))
        отломки.append(узел(f"Ember{i}", копия, м))
    выгрузить("Embers", отломки)

    # ---- куча: карта высот, каждый следующий ложится на неё ----
    сл = random.Random(41)
    КЛ, N = 0.011, 90
    карта = {}
    def высота(x, y):
        к = (round(x / КЛ), round(y / КЛ))
        return карта.get(к, дно(math.hypot(x, y)) + 0.012)
    bm = bmesh.new()
    слой = bm.verts.layers.float_color.new("Col")
    легли = 0
    for н in range(320):
        # сперва по всему дну, потом горкой к середине
        доля = н / 320
        r = math.sqrt(сл.random()) * (0.335 - 0.17 * доля)
        а = сл.uniform(0, math.tau)
        x, y = r * math.cos(а), r * math.sin(а)
        меш = виды[сл.randrange(len(виды))]
        мера = сл.uniform(1.15, 1.9) * (1 - 0.25 * доля)
        повёрнут = Euler((сл.uniform(0, math.tau), сл.uniform(-0.35, 0.35), сл.uniform(0, math.tau))).to_matrix()
        точки = [повёрнут @ (в.co * мера) for в in меш.vertices]
        # на сколько поднять, чтобы лечь на то, что под ним (чуть утопая)
        z = max(высота(x + т.x, y + т.y) - т.z for т in точки) - 0.010
        if z + max(т.z for т in точки) > 0.005 - 0.35 * max(0.0, r - 0.12):
            continue
        легли += 1
        накал = сл.random() ** 1.3
        верш = []
        for т in точки:
            где = Vector((x, y, z)) + т
            в = bm.verts.new(где)
            в[слой] = (накал, min(1.0, max(0.0, (где.z - дно(math.hypot(где.x, где.y))) / 0.10)), 0, 1)
            верш.append(в)
        for г in меш.polygons:
            bm.faces.new([верш[i] for i in г.vertices])
        for т in точки:
            for dx in (-1, 0, 1):
                for dy in (-1, 0, 1):
                    к = (round((x + т.x) / КЛ) + dx, round((y + т.y) / КЛ) + dy)
                    карта[к] = max(карта.get(к, -9), z + т.z)
        # внутри куска — тоже занято
        for i in range(-3, 4):
            for j in range(-3, 4):
                к = (round(x / КЛ) + i, round(y / КЛ) + j)
                карта[к] = max(карта.get(к, -9), z + max(т.z for т in точки) * (1 - (i * i + j * j) / 26))
    # зола под ними: чуть выше дна, края неровные
    ДОЛЕЙ, КОЛЕЦ = 28, 6
    середина = bm.verts.new((0, 0, дно(0) + 0.020))
    середина[слой] = (0.35, 0.0, 1, 1)
    прошлое = None
    for к in range(1, КОЛЕЦ + 1):
        кольцо = []
        for i in range(ДОЛЕЙ):
            а = math.tau * i / ДОЛЕЙ
            r = 0.365 * к / КОЛЕЦ * (1 + (0.05 * math.sin(а * 5 + 1) + 0.03 * math.sin(а * 9)) * (к == КОЛЕЦ))
            в = bm.verts.new((r * math.cos(а), r * math.sin(а),
                              дно(r) + 0.018 * (1 - (к / КОЛЕЦ) ** 4) + 0.006 * noise.noise(Vector((r * 30 * math.cos(а), r * 30 * math.sin(а), 2)))))
            в[слой] = (0.35 * (1 - к / КОЛЕЦ), 0.0, 1, 1)
            кольцо.append(в)
        for i in range(ДОЛЕЙ):
            j = (i + 1) % ДОЛЕЙ
            bm.faces.new((середина, кольцо[i], кольцо[j]) if прошлое is None else (прошлое[i], кольцо[i], кольцо[j], прошлое[j]))
        прошлое = кольцо
    куча = bpy.data.meshes.new("куча")
    bm.to_mesh(куча)
    bm.free()
    куча.color_attributes.active_color = куча.color_attributes["Col"]
    куча.color_attributes.render_color_index = куча.color_attributes.find("Col")
    выгрузить("EmberBed", [узел("EmberBed", куча, м)])
    print("отломков в куче", легли)


main()
