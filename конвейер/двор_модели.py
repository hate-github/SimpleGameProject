# Двор живее (план ночи 30.11.2026, блок 13): фонарь у подъезда, машина
# под снегом, качели. Как `подъезд_модели.py` — коробки и трубы кодом,
# текстуры кодом (`текстуры.py`, `дом_текстуры.py`).
#   blender -b --factory-startup -P двор_модели.py -- <процедурные> <текстуры дома> <куда>
# Оси: Blender Z — вверх, лицо смотрит в −Y (после экспорта — в +Z Godot),
# низ — на нуле, середина — на оси.
import bpy, bmesh, sys, os, math

текстуры_п, дом_п, куда = sys.argv[sys.argv.index('--') + 1:]
os.makedirs(куда, exist_ok=True)


def материал(имя, файл, шерох, металл, цвет=None):
    if имя in bpy.data.materials:
        return bpy.data.materials[имя]
    м = bpy.data.materials.new(имя)
    м.use_nodes = True
    bsdf = м.node_tree.nodes['Principled BSDF']
    bsdf.inputs['Roughness'].default_value = шерох
    bsdf.inputs['Metallic'].default_value = металл
    if файл:
        tex = м.node_tree.nodes.new('ShaderNodeTexImage')
        tex.image = bpy.data.images.load(файл, check_existing=True)
        м.node_tree.links.new(tex.outputs['Color'], bsdf.inputs['Base Color'])
    else:
        bsdf.inputs['Base Color'].default_value = цвет
    return м


def брус(bm, uvl, мин, макс, слот, плитка=0.5, сузить=(0.0, 0.0)):
    """Коробка; `сузить` — на сколько верх уже низа по X и по Y с каждой стороны."""
    r = bmesh.ops.create_cube(bm, size=1.0)
    for v in r['verts']:
        верх = v.co.z > 0
        v.co = [(v.co[i] + 0.5) * (макс[i] - мин[i]) + мин[i] for i in range(3)]
        if верх:
            v.co.x += -сузить[0] if v.co.x > (мин[0] + макс[0]) / 2 else сузить[0]
            v.co.y += -сузить[1] if v.co.y > (мин[1] + макс[1]) / 2 else сузить[1]
    грани = list({f for v in r['verts'] for f in v.link_faces})
    bmesh.ops.recalc_face_normals(bm, faces=грани)
    for f in грани:
        f.material_index = слот
        n = f.normal
        ax = max(range(3), key=lambda i: abs(n[i]))
        for l in f.loops:
            c = l.vert.co
            u, v = {0: (c.y, c.z), 1: (c.x, c.z), 2: (c.x, c.y)}[ax]
            l[uvl].uv = (u / плитка, v / плитка)


def труба(bm, uvl, x, y, низ, верх, r, слот, плитка=0.5, r2=None):
    """Вертикальная труба (или конус, если задан верхний радиус)."""
    r_ = bmesh.ops.create_cone(bm, cap_ends=True, segments=10, radius1=r,
                               radius2=r if r2 is None else r2, depth=верх - низ)
    for v in r_['verts']:
        v.co.x += x
        v.co.y += y
        v.co.z += (низ + верх) / 2
    грани = list({f for v in r_['verts'] for f in v.link_faces})
    bmesh.ops.recalc_face_normals(bm, faces=грани)
    for f in грани:
        f.material_index = слот
        for l in f.loops:
            c = l.vert.co
            if abs(f.normal.z) > 0.7:
                l[uvl].uv = (c.x / плитка, c.y / плитка)
            else:
                l[uvl].uv = ((math.atan2(c.y - y, c.x - x) + math.pi) * r / плитка, c.z / плитка)


def фонарь(bm, uvl):
    """Фонарь у подъезда: бетонная опора 4.3 м, сужается кверху; кронштейн
    вперёд на 0.9 м; плафон-коробка (стекло — отдельной деталью `lamp`)."""
    труба(bm, uvl, 0, 0, 0, 4.3, 0.11, 0, плитка=1.0, r2=0.08)
    брус(bm, uvl, (-0.025, -0.95, 4.05), (0.025, 0.0, 4.1), 1)
    брус(bm, uvl, (-0.12, -1.05, 3.92), (0.12, -0.7, 4.06), 1)


def плафон(bm, uvl):
    брус(bm, uvl, (-0.1, -1.02, 3.905), (0.1, -0.73, 3.92), 0)


def машина(bm, uvl):
    """Легковушка под снегом: кузов, кабина, окна, колёса — и снег: шапка
    на крыше, капоте и багажнике, сугроб по пороги."""
    брус(bm, uvl, (-2.05, -0.8, 0.3), (2.05, 0.8, 0.85), 0, плитка=1.2)
    # кабина уже кверху: лобовое и заднее стекло наклонные
    брус(bm, uvl, (-1.05, -0.72, 0.85), (0.95, 0.72, 1.33), 0, плитка=1.2, сузить=(0.3, 0.08))
    # стёкла — тёмные клинья чуть поверх кабины
    брус(bm, uvl, (-0.95, -0.735, 0.9), (0.85, 0.72, 1.28), 1, сузить=(0.27, 0.07))
    брус(bm, uvl, (-0.95, 0.72, 0.9), (0.85, 0.735, 1.28), 1, сузить=(0.27, -0.07))
    брус(bm, uvl, (-1.07, -0.62, 0.88), (0.97, 0.62, 1.29), 1, сузить=(0.3, 0.06))
    # фары и бампер
    брус(bm, uvl, (-2.07, -0.7, 0.55), (-2.05, -0.45, 0.68), 3)
    брус(bm, uvl, (-2.07, 0.45, 0.55), (-2.05, 0.7, 0.68), 3)
    брус(bm, uvl, (-2.1, -0.82, 0.33), (-2.05, 0.82, 0.43), 1)
    брус(bm, uvl, (2.05, -0.82, 0.33), (2.1, 0.82, 0.43), 1)
    # снег
    брус(bm, uvl, (-0.78, -0.66, 1.32), (0.68, 0.66, 1.46), 2, плитка=1.5, сузить=(0.12, 0.1))
    брус(bm, uvl, (-0.55, -0.45, 1.45), (0.45, 0.45, 1.52), 2, плитка=1.5, сузить=(0.15, 0.12))
    брус(bm, uvl, (-2.08, -0.82, 0.85), (-1.0, 0.82, 0.99), 2, плитка=1.5, сузить=(0.08, 0.1))
    брус(bm, uvl, (0.9, -0.82, 0.85), (2.08, 0.82, 0.96), 2, плитка=1.5, сузить=(0.08, 0.1))
    брус(bm, uvl, (-2.45, -1.2, 0.0), (2.45, 1.2, 0.45), 2, плитка=1.5, сузить=(0.25, 0.25))


def качели(bm, uvl):
    """Качели-лодочка: две стойки по 2.2 м, перекладина, подвесы и доска."""
    for x in (-1.0, 1.0):
        труба(bm, uvl, x, 0, 0, 2.2, 0.04, 0)
        брус(bm, uvl, (x - 0.25, -0.04, 0.0), (x + 0.25, 0.04, 0.06), 0)
    брус(bm, uvl, (-1.05, -0.035, 2.17), (1.05, 0.035, 2.24), 0)


def лодочка(bm, uvl):
    """Подвесы и доска — отдельной деталью `seat`: игра качает её вокруг
    перекладины (ось — на высоте 2.17)."""
    for x in (-0.28, 0.28):
        for y in (-0.12, 0.12):
            брус(bm, uvl, (x - 0.008, y - 0.008, 0.48), (x + 0.008, y + 0.008, 2.17), 1)
    брус(bm, uvl, (-0.32, -0.16, 0.45), (0.32, 0.16, 0.49), 2)


def модель(имя, части):
    """Части — (имя детали, строить, материалы) одним файлом."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for часть, строить, мат in части:
        me = bpy.data.meshes.new(часть)
        o = bpy.data.objects.new(часть, me)
        bpy.context.scene.collection.objects.link(o)
        for м in мат():
            o.data.materials.append(м)
        bm = bmesh.new()
        uvl = bm.loops.layers.uv.new('UVMap')
        строить(bm, uvl)
        bm.to_mesh(me)
        bm.free()
        print(f'[двор] {имя}/{часть}: граней {len(me.polygons)}')
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(куда, имя + '.blend'))
    bpy.ops.export_scene.gltf(filepath=os.path.join(куда, имя + '.glb'), export_format='GLB',
                              export_image_format='AUTO')


П = lambda f: os.path.join(текстуры_п, f)
Д = lambda f: os.path.join(дом_п, f)
модель('lamp_post', [
    ('post', фонарь, lambda: [материал('concrete', Д('concrete.jpg'), 0.9, 0.0),
                              материал('dark', None, 0.6, 0.4, (0.05, 0.05, 0.05, 1))]),
    ('lamp', плафон, lambda: [материал('lamp', None, 0.3, 0.0, (1.0, 0.85, 0.6, 1))]),
])
модель('car_snow', [
    ('car', машина, lambda: [материал('car_paint', П('car_paint.jpg'), 0.6, 0.3),
                             материал('dark_glass', None, 0.15, 0.2, (0.06, 0.07, 0.08, 1)),
                             материал('snow', Д('snow.jpg'), 0.95, 0.0),
                             материал('headlight', None, 0.2, 0.3, (0.7, 0.7, 0.62, 1))]),
])
модель('swing', [
    ('swing', качели, lambda: [материал('swing_paint', П('swing_paint.jpg'), 0.65, 0.3)]),
    ('seat', лодочка, lambda: [материал('swing_paint', П('swing_paint.jpg'), 0.65, 0.3),
                              материал('dark', None, 0.6, 0.6, (0.08, 0.07, 0.06, 1)),
                              материал('board_wood', П('board_wood.jpg'), 0.8, 0.0)]),
])
