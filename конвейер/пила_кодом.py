# Что пилят (24.12.2026, пересмотр мини-игр, 3.8; автор: «видно, что пилят доску или брус»)
# → `Дом.Годот/модели/сценки/Timber.glb`, часть Timber: строганый брус в единицу по каждой оси,
# середина в нуле, длина (и волокно) — X, торцы — годовые кольца со следами пилы. Сценка
# (`Дом.Экран/Пилить.cs`) тянет его до размеров бруса, стойки и рейки и режет на части:
# целая, перемычка под пропилом, обрезок (`ВещиНаДоске.Плаха`).
# Волокно — с фотографии свободного набора (CC0, `референсы/текстуры/набор_свободный`).
#   blender -b --factory-startup -P пила_кодом.py -- <куда> <набор_свободный/исходные>
import bpy
import bmesh
import os
import sys
import numpy as np
from mathutils import Vector, noise

куда, набор = sys.argv[sys.argv.index("--") + 1:][:2]
os.makedirs(куда, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
N = 256


def шум(мx, мy, сид):
    return np.array([[noise.noise(Vector((i * мx, j * мy, сид))) for i in range(N)] for j in range(N)])


def сосна():
    """Волокно — по u: тёмные прожилки поздней древесины, пара сучков."""
    к = bpy.data.images.load(os.path.join(набор, "фанера_цвет.jpg"))
    к.scale(N, N)
    т = np.array(к.pixels[:], dtype=np.float64).reshape(N, N, 4)[:, :, :3].mean(axis=2)
    т = (т - т.mean()) / т.std()
    y, x = np.mgrid[0:N, 0:N] / N
    гнётся = 0.05 * шум(0.012, 0.03, 2.0)
    сучки = ((0.27, 0.36, 0.020), (0.74, 0.80, 0.015))
    for сx, сy, r in сучки:                                   # волокно обтекает сучок
        гнётся += 0.045 * np.sign(y - сy) * np.exp(-((x - сx) / 0.05) ** 2 - ((y - сy) / 0.06) ** 2)
    слои = 0.5 + 0.5 * np.sin((y + гнётся) * 120 + 2 * шум(0.01, 0.02, 9.0))
    ц = np.array([0.80, 0.62, 0.39]) * (0.86 + 0.14 * слои + 0.05 * т + 0.08 * шум(0.02, 0.05, 4.0))[:, :, None]
    for сx, сy, r in сучки:
        д = np.clip(1.4 - np.hypot((x - сx) * 0.55, y - сy) / r, 0, 1)[:, :, None]
        ц = ц * (1 - 0.72 * д) + np.array([0.30, 0.17, 0.08]) * 0.72 * д
    return ц


def торец():
    """Дуги колец от сердцевины, что осталась за краем бруса, и косые следы пилы."""
    y, x = np.mgrid[0:N, 0:N] / N
    r = np.hypot(x - 0.62, y + 0.35) + 0.010 * шум(0.04, 0.04, 6.0)
    кольца = np.clip(np.sin(r * 95) * 1.4, -1, 1)
    следы = np.sin((y * 0.97 + x * 0.22) * 210)
    return np.array([0.80, 0.63, 0.42]) * (0.86 + 0.10 * кольца + 0.045 * следы + 0.05 * шум(0.05, 0.05, 1.0))[:, :, None]


def материал(имя, т):
    к = bpy.data.images.new(имя, N, N)
    к.pixels[:] = np.dstack([np.clip(т, 0, 1), np.ones((N, N))]).ravel()
    к.pack()
    м = bpy.data.materials.new("пила_" + имя)
    м.use_nodes = True
    б = next(у for у in м.node_tree.nodes if у.type == "BSDF_PRINCIPLED")
    б.inputs["Roughness"].default_value = 0.8
    у = м.node_tree.nodes.new("ShaderNodeTexImage")
    у.image = к
    м.node_tree.links.new(у.outputs["Color"], б.inputs["Base Color"])
    return м


bm = bmesh.new()
uv = bm.loops.layers.uv.new("UVMap")


def лицо(точки, развёртка, мат):
    f = bm.faces.new([bm.verts.new(т) for т in точки])
    f.material_index = мат
    for l, т in zip(f.loops, развёртка):
        l[uv].uv = т


# четыре пласти: u — вдоль X, у каждой своя четверть картинки
углы = [(-0.5, -0.5), (0.5, -0.5), (0.5, 0.5), (-0.5, 0.5)]
for i in range(4):
    (y0, z0), (y1, z1) = углы[i], углы[(i + 1) % 4]
    лицо([(-0.5, y0, z0), (0.5, y0, z0), (0.5, y1, z1), (-0.5, y1, z1)],
         [(0, i / 4), (1, i / 4), (1, (i + 1) / 4), (0, (i + 1) / 4)], 0)
for x in (-0.5, 0.5):
    лицо([(x, y, z) for y, z in углы], [(y + 0.5, z + 0.5) for y, z in углы], 1)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
me = bpy.data.meshes.new("Timber")
bm.to_mesh(me)
for м in (материал("pine_face", сосна()), материал("pine_end", торец())):
    me.materials.append(м)
о = bpy.data.objects.new("Timber", me)
bpy.context.scene.collection.objects.link(о)
о.select_set(True)
путь = os.path.join(куда, "Timber.glb")
bpy.ops.export_scene.gltf(filepath=путь, export_format="GLB", use_selection=True, export_image_format="JPEG")
print(f"[пила] {путь}: {len(me.polygons)} граней")
