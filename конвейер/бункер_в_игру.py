# Бункер автора — в игру (29.12.2026): из `сцены_blender/бункер_новый.blend` — модель и таблица вещей.
#
#   blender -b --factory-startup -P бункер_в_игру.py -- <бункер_новый.blend> <папка Дом.Годот> <вещи.txt>
#
# `модели/бункер/Shelter.glb`: узлы Shell_* — всё, что видно, по комнатам (его стены, пол, потолок, опоры; ступени, перила, перемычки, короб, плафоны,
# консервы), узел Walk — по чему ходят и во что упираются: то же без ступеней и мелочи, а на маршах — скаты по носам ступеней: телу героя
# ступень — порог, скат — нет. Начало координат — угол спуска, пол зала — ноль, X вправо, Z вниз плана.
# Вещи (`вещи.txt`) — строками таблицы `Мир.Бункер.cs`: их ставит `Мебель_в_мир`, у них своя твёрдость.
import bpy, bmesh, sys, os, math
import numpy as np
from mathutils import Matrix
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import бункер_автора as б

откуда, годот, таблица = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.open_mainfile(filepath=os.path.abspath(откуда))
bpy.context.view_layer.update()
СДВИГ = Matrix.Translation((-б.X0, 0, 0))
ЛАТИНИЦЕЙ = {'бетон стен': 'wall_concrete', 'бетон снаружи': 'outer_concrete', 'побелка': 'whitewash', 'панель': 'panel_blue', 'филёнка': 'panel_line', 'пол': 'floor_concrete',
             'плитка': 'floor_tile', 'ступени': 'steps', 'железо': 'steel', 'ржавое железо': 'steel_rust', 'краска железа': 'green_paint', 'труба воздуха': 'pipe_yellow', 'стекло лампы': 'lamp_glass'}


def краска_игры(м):
    """Краска для glTF: картинка в полную силу, оттенок запечён — смеси узлов движок не знает."""
    новое = ЛАТИНИЦЕЙ.get(м.name)
    if новое is None:
        return м                                            # краски моделей (консервы) — как были
    файл, _, цвет = б.КРАСКИ[м.name]
    н = bpy.data.materials.new('shelter_' + новое)
    н.use_nodes = True
    у = н.node_tree.nodes
    p = next(x for x in у if x.type == 'BSDF_PRINCIPLED')
    p.inputs['Roughness'].default_value = 0.92
    if файл is None:
        p.inputs['Base Color'].default_value = (1.0, 0.82, 0.55, 1)
        p.inputs['Emission Color'].default_value = (1.0, 0.72, 0.40, 1)
        p.inputs['Emission Strength'].default_value = 1.0
        return н
    к = bpy.data.images.load(os.path.join(б.МОДЕЛИ if '/' in файл else б.НАБОР, файл))
    ш, в = к.size
    if max(ш, в) > 1024:
        к.scale(1024 * ш // max(ш, в), 1024 * в // max(ш, в))
        ш, в = к.size
    т = np.empty(ш * в * 4, np.float32)
    к.pixels.foreach_get(т)
    т = т.reshape(-1, 4)
    т[:, :3] *= np.array(цвет, np.float32)
    г = bpy.data.images.new('shelter_' + новое, ш, в)
    г.pixels.foreach_set(т.ravel())
    г.file_format = 'JPEG'
    г.filepath_raw = os.path.join(bpy.app.tempdir, f'shelter_{новое}.jpg')
    г.save()
    г = bpy.data.images.load(г.filepath_raw)
    г.name = 'shelter_' + новое
    узел = у.new('ShaderNodeTexImage')
    узел.image = г
    н.node_tree.links.new(узел.outputs['Color'], p.inputs['Base Color'])
    return н


# висят на стене, под потолком или тонкой трубой: коробка по рамке перегородила бы проход
ВИСИТ = {'Exhaust', 'AirHeater', 'AirGrille', 'AirValve', 'EmergencyLamp', 'AirGauges', 'Extinguisher', 'FuelTank', 'SwitchPanel', 'Washbasin', 'MedBox', 'cup', 'Pot', 'FieldRadio', 'RedPhone'}
видно, ходить, коробкой, вещи, краски = [], [], [], [], {}
for о in bpy.data.objects:
    if о.type != 'MESH' or о.name.startswith(('план', 'кубик')):
        continue
    if о.get('модель'):
        x, y, z = (СДВИГ @ о.matrix_world).translation
        папка, файл = о['модель'][len('res://модели/'):-len('.glb')].rsplit('/', 1)
        вещи.append((папка, файл, x, z, -y, (math.degrees(о.rotation_euler.z) + 180) % 360 - 180))
    elif not о.name.startswith('плакат'):
        видно.append(о)
        if not о.name.startswith(('ступени', 'лампа', 'консервы', 'короб', 'трубы')):
            (коробкой if о.name.startswith('мешки') else ходить).append(о)


def слить(имя, объекты, с_красками):
    бм = bmesh.new()
    слой = бм.loops.layers.uv.new('UVMap')
    слоты = []
    for о in объекты:
        ч = bmesh.new()
        ч.from_mesh(о.data)
        ч.transform(СДВИГ @ о.matrix_world)
        uv = ч.loops.layers.uv.active
        номер = []
        for м in о.data.materials:
            if с_красками:
                м = краски.setdefault(м.name, None) or краски.setdefault('=' + м.name, краска_игры(м))
                if м not in слоты:
                    слоты.append(м)
                номер.append(слоты.index(м))
        верх = {v: бм.verts.new(v.co) for v in ч.verts}
        for f in ч.faces:
            n = бм.faces.new([верх[v] for v in f.verts])
            n.smooth = f.smooth
            if с_красками:
                n.material_index = номер[f.material_index]
                if uv:
                    for a, c in zip(n.loops, f.loops):
                        a[слой].uv = c[uv].uv
        ч.free()
    if not с_красками:
        # мягкое и складчатое — коробкой по рамке: в мешках у стеллажа было девять тысяч граней, и каждый шаг рядом с ними стоил
        # герою тридцать–восемьдесят миллисекунд (F2 29.12: «навожу на полку — просадка»)
        for о in коробкой:
            М = СДВИГ @ о.matrix_world
            т = np.array([М @ v.co for v in о.data.vertices])
            ч = bmesh.new()
            bmesh.ops.create_cube(ч, size=1.0, matrix=Matrix.Translation((т.min(0) + т.max(0)) / 2) @ Matrix.Diagonal((*(т.max(0) - т.min(0)), 1.0)))
            верх = {v: бм.verts.new(v.co) for v in ч.verts}
            for f in ч.faces:
                бм.faces.new([верх[v] for v in f.verts])
            ч.free()
        # скаты по носам ступеней
        def скат(x0, x1, y0, z0, y1, z1):
            v = [бм.verts.new(p) for p in ((x0, y0, z0), (x1, y0, z0), (x1, y1, z1), (x0, y1, z1))]
            f = бм.faces.new(v)
            f.normal_update()
            if f.normal.z < 0:
                f.normal_flip()
        for y0, z0, n in ((б.Y_НИЗ, 0.0, б.НИЖНИЙ), (б.Y_МАРШ, б.Z_ПЛОЩ, б.ВЕРХНИЙ)):
            скат(0.45, 2.55, y0 - б.СТУПЕНЬ_Г, z0, y0 + (n - 1) * б.СТУПЕНЬ_Г, z0 + n * б.СТУПЕНЬ_В)
            верх_y = y0 + (n - 1) * б.СТУПЕНЬ_Г
            скат(0.45, 2.55, верх_y, z0 + n * б.СТУПЕНЬ_В, верх_y + б.СТУПЕНЬ_Г + 0.02, z0 + n * б.СТУПЕНЬ_В)
        скат(10.80, 12.10, 1.33, 0.0, 1.33 + 0.25 * 5, б.ПРИЯМОК)
    bmesh.ops.triangulate(бм, faces=бм.faces)
    м = bpy.data.meshes.new(имя)
    бм.to_mesh(м)
    бм.free()
    for к in слоты:
        м.materials.append(к)
    н = bpy.data.objects.new(имя, м)
    bpy.context.scene.collection.objects.link(н)
    return н


def по_комнатам(о):
    """Одной сетке движок даёт не больше восьми ламп — остальные комнаты стояли тёмными. Режется по серединам стен."""
    бм = bmesh.new()
    бм.from_mesh(о.data)
    X, Y = (3.7, 7.25, 10.68, 13.92, 16.7, 20.12), (-6.12, -3.8, -0.8, 1.2, 3.62)
    for ось, места in ((0, X), (1, Y)):
        for v in места:
            точка, норм = [0, 0, 0], [0, 0, 0]
            точка[ось], норм[ось] = v, 1
            bmesh.ops.bisect_plane(бм, geom=бм.verts[:] + бм.edges[:] + бм.faces[:], dist=1e-5, plane_co=точка, plane_no=норм)
    клетки = {}
    for f in бм.faces:
        c = f.calc_center_median()
        клетки.setdefault((sum(c.x > v for v in X), sum(c.y > v for v in Y)), []).append(f.index)
    м0 = bpy.data.meshes.new('т')
    бм.to_mesh(м0)
    for к in о.data.materials:
        м0.materials.append(к)
    out = []
    for (i, j), номера in sorted(клетки.items()):
        ч = bmesh.new()
        ч.from_mesh(м0)
        ч.faces.ensure_lookup_table()
        оставить = set(номера)
        bmesh.ops.delete(ч, geom=[f for f in ч.faces if f.index not in оставить], context='FACES')
        bmesh.ops.triangulate(ч, faces=ч.faces)
        м = bpy.data.meshes.new(f'Shell_{i}{j}')
        ч.to_mesh(м)
        ч.free()
        for к in о.data.materials:
            м.materials.append(к)
        н = bpy.data.objects.new(м.name, м)
        bpy.context.scene.collection.objects.link(н)
        out.append(н)
    bpy.data.objects.remove(о)
    return out


assert sum(len(о.data.polygons) for о in ходить) < 4000, 'в твёрдую сетку попало лишнее: ' + ', '.join(f'{о.name} {len(о.data.polygons)}' for о in sorted(ходить, key=lambda о: -len(о.data.polygons))[:5])
куски = по_комнатам(слить('Shell', видно, True))
наши = [*куски, слить('Walk', ходить, False)]
for о in bpy.data.objects:
    о.select_set(False)
for о in наши:
    о.select_set(True)
путь = os.path.join(годот, 'модели', 'бункер', 'Shelter.glb')
bpy.ops.export_scene.gltf(filepath=путь, export_format='GLB', use_selection=True, export_yup=True, export_apply=False, export_animations=False, export_image_format='JPEG')
with open(таблица, 'w', encoding='utf-8') as ф:
    for п, файл, x, y, z, р in sorted(вещи, key=lambda в: (round(в[2] / 6), в[4], в[2])):
        висит = файл in ВИСИТ
        ф.write(f'        ("{п}", "{файл}", {x:.3f}f, {y:.3f}f, {z:.3f}f, {р:.0f}f, {"false" if висит else "true"}),\n')
print(f'[бункер] Shelter.glb: видно {sum(len(о.data.polygons) for о in куски)} тр. в {len(куски)} кусках, ходить {len(наши[-1].data.polygons)} тр., {os.path.getsize(путь) / 1048576:.1f} МБ; вещей {len(вещи)}')
