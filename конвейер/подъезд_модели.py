# Модели подъезда, которых у автора ещё нет (план ночи 30.11.2026, блок 2):
# почтовые ящики и электрощиток; потом генератор, плитка и буржуйка (блок 12). Коробки с накладками — в той же манере, что
# мебель: низкополигонально, текстуры кодом (`текстуры.py`).
#   blender -b --factory-startup -P подъезд_модели.py -- <папка текстур> <куда>
# Оси: Blender Z — вверх, лицо смотрит в −Y (после экспорта — в +Z Godot),
# низ — на нуле, середина — на оси.
import bpy, bmesh, sys, os

текстуры_п, куда = sys.argv[sys.argv.index('--') + 1:]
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
        tex.image = bpy.data.images.load(os.path.join(текстуры_п, файл), check_existing=True)
        м.node_tree.links.new(tex.outputs['Color'], bsdf.inputs['Base Color'])
    else:
        bsdf.inputs['Base Color'].default_value = цвет
    return м


def брус(bm, uvl, мин, макс, слот, плитка=0.5):
    r = bmesh.ops.create_cube(bm, size=1.0)
    for v in r['verts']:
        v.co = [(v.co[i] + 0.5) * (макс[i] - мин[i]) + мин[i] for i in range(3)]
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


def модель(имя, строить, материалы):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    me = bpy.data.meshes.new(имя)
    o = bpy.data.objects.new(имя, me)
    bpy.context.scene.collection.objects.link(o)
    for м in материалы():
        o.data.materials.append(м)
    bm = bmesh.new()
    uvl = bm.loops.layers.uv.new('UVMap')
    строить(bm, uvl)
    bm.to_mesh(me)
    bm.free()
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(куда, имя + '.blend'))
    bpy.ops.export_scene.gltf(filepath=os.path.join(куда, имя + '.glb'), export_format='GLB',
                              export_image_format='AUTO')
    print(f'[подъезд] {имя}: граней {len(me.polygons)}')


def ящики(bm, uvl):
    """Ряд почтовых ящиков: корпус 0.8 × 0.6 × 0.2, восемь дверок 2 × 4 со щелями."""
    Ш, В, Г = 0.8, 0.6, 0.2
    брус(bm, uvl, (-Ш / 2, -Г / 2, 0), (Ш / 2, Г / 2, В), 0)
    for ряд in range(2):
        for к in range(4):
            x0 = -Ш / 2 + 0.02 + к * 0.195
            z0 = 0.03 + ряд * 0.29
            брус(bm, uvl, (x0, -Г / 2 - 0.008, z0), (x0 + 0.175, -Г / 2, z0 + 0.26), 0)
            # щель для писем и номерок
            брус(bm, uvl, (x0 + 0.03, -Г / 2 - 0.012, z0 + 0.19), (x0 + 0.145, -Г / 2 - 0.008, z0 + 0.205), 1)
            брус(bm, uvl, (x0 + 0.07, -Г / 2 - 0.011, z0 + 0.03), (x0 + 0.105, -Г / 2 - 0.008, z0 + 0.06), 2)


def щиток(bm, uvl):
    """Электрощиток на этаже: корпус 0.6 × 0.9 × 0.18, дверца с окошком
    для счётчиков, замок."""
    Ш, В, Г = 0.6, 0.9, 0.18
    брус(bm, uvl, (-Ш / 2, -Г / 2, 0), (Ш / 2, Г / 2, В), 0)
    брус(bm, uvl, (-Ш / 2 + 0.02, -Г / 2 - 0.012, 0.02), (Ш / 2 - 0.02, -Г / 2, В - 0.02), 0)
    брус(bm, uvl, (-0.12, -Г / 2 - 0.016, 0.58), (0.12, -Г / 2 - 0.012, 0.74), 1)          # окошко
    брус(bm, uvl, (Ш / 2 - 0.08, -Г / 2 - 0.03, 0.4), (Ш / 2 - 0.05, -Г / 2 - 0.012, 0.47), 2)  # замок


def генератор(bm, uvl):
    """Бензиновый генератор на раме: рама 0.6 × 0.45, двигатель, бак сверху,
    глушитель сбоку, розетки на щитке."""
    # рама — трубы по углам и поверху
    for x in (-0.28, 0.26):
        for y in (-0.2, 0.18):
            брус(bm, uvl, (x, y, 0), (x + 0.025, y + 0.025, 0.45), 1)
    брус(bm, uvl, (-0.28, -0.2, 0.43), (0.285, -0.175, 0.455), 1)
    брус(bm, uvl, (-0.28, 0.18, 0.43), (0.285, 0.205, 0.455), 1)
    брус(bm, uvl, (-0.28, -0.2, 0.0), (0.285, 0.205, 0.03), 1)
    # двигатель и генератор
    брус(bm, uvl, (-0.2, -0.13, 0.03), (0.05, 0.13, 0.3), 1)
    брус(bm, uvl, (0.05, -0.11, 0.05), (0.24, 0.11, 0.26), 0)
    # бак
    брус(bm, uvl, (-0.22, -0.15, 0.3), (0.2, 0.15, 0.43), 0)
    брус(bm, uvl, (-0.04, -0.03, 0.43), (0.04, 0.05, 0.47), 2)
    # глушитель
    брус(bm, uvl, (-0.27, 0.06, 0.12), (-0.2, 0.16, 0.24), 1)
    # щиток с розетками
    брус(bm, uvl, (0.1, -0.2, 0.1), (0.22, -0.13, 0.22), 2)


def плитка(bm, uvl):
    """Электроплитка на табурете: табурет 0.35 × 0.45, плитка с двумя
    конфорками."""
    for x in (-0.15, 0.12):
        for y in (-0.15, 0.12):
            брус(bm, uvl, (x, y, 0), (x + 0.03, y + 0.03, 0.42), 1)
    брус(bm, uvl, (-0.17, -0.17, 0.42), (0.17, 0.17, 0.45), 1)
    брус(bm, uvl, (-0.2, -0.13, 0.45), (0.2, 0.13, 0.52), 0)
    for x in (-0.18, 0.02):
        брус(bm, uvl, (x, -0.08, 0.52), (x + 0.16, 0.08, 0.53), 2)


def труба(bm, uvl, x, y, низ, верх, r, слот, плитка=0.5):
    """Вертикальная труба: десятигранник от низа до верха."""
    r_ = bmesh.ops.create_cone(bm, cap_ends=True, segments=10, radius1=r, radius2=r, depth=верх - низ)
    for v in r_['verts']:
        v.co.x += x
        v.co.y += y
        v.co.z += (низ + верх) / 2
    грани = list({f for v in r_['verts'] for f in v.link_faces})
    bmesh.ops.recalc_face_normals(bm, faces=грани)
    import math
    for f in грани:
        f.material_index = слот
        for l in f.loops:
            c = l.vert.co
            if abs(f.normal.z) > 0.7:
                l[uvl].uv = (c.x / плитка, c.y / плитка)
            else:
                l[uvl].uv = ((math.atan2(c.y - y, c.x - x) + math.pi) * r / плитка, c.z / плитка)


def буржуйка(bm, uvl):
    """Буржуйка: ящик листового железа 0.55 × 0.45 × 0.75 на ножках, топка
    с дверцей и щелями (за ними — огонь, отдельной деталью), поддувало,
    конфорка, труба до потолка — по ней стучат соседям."""
    Ш, Г = 0.55, 0.45
    for x in (-Ш / 2 + 0.02, Ш / 2 - 0.06):
        for y in (-Г / 2 + 0.02, Г / 2 - 0.06):
            брус(bm, uvl, (x, y, 0), (x + 0.04, y + 0.04, 0.13), 0)
    брус(bm, uvl, (-Ш / 2, -Г / 2, 0.12), (Ш / 2, Г / 2, 0.73), 0)
    брус(bm, uvl, (-Ш / 2 - 0.01, -Г / 2 - 0.01, 0.73), (Ш / 2 + 0.01, Г / 2 + 0.01, 0.75), 0)
    # конфорка: круглая крышка на верхнем листе
    труба(bm, uvl, -0.1, -0.05, 0.75, 0.765, 0.09, 1)
    # дверца топки с тремя щелями, ручка; поддувало ниже
    брус(bm, uvl, (-0.14, -Г / 2 - 0.012, 0.36), (0.14, -Г / 2, 0.6), 0)
    for i in range(3):
        z = 0.41 + i * 0.055
        брус(bm, uvl, (-0.1, -Г / 2 - 0.0125, z), (0.1, -Г / 2 - 0.011, z + 0.022), 1)
    брус(bm, uvl, (0.1, -Г / 2 - 0.04, 0.47), (0.12, -Г / 2 - 0.012, 0.5), 1)
    брус(bm, uvl, (-0.12, -Г / 2 - 0.01, 0.18), (0.12, -Г / 2, 0.29), 0)
    брус(bm, uvl, (-0.08, -Г / 2 - 0.011, 0.215), (0.08, -Г / 2 - 0.01, 0.235), 1)
    # труба: от задней части верха прямо вверх, в перекрытие
    труба(bm, uvl, 0.12, 0.1, 0.75, 2.66, 0.06, 0)
    труба(bm, uvl, 0.12, 0.1, 0.75, 0.8, 0.075, 0)


def огонь(bm, uvl):
    """Огонь за щелями дверцы: светящиеся полоски чуть глубже щелей
    (видны, только когда печь топится — это решает игра)."""
    for i in range(3):
        z = 0.41 + i * 0.055
        брус(bm, uvl, (-0.098, -0.225 - 0.0128, z + 0.002), (0.098, -0.225 - 0.0124, z + 0.02), 0)
    брус(bm, uvl, (-0.078, -0.225 - 0.0113, 0.217), (0.078, -0.225 - 0.0108, 0.233), 0)


def модель_с_огнём(имя):
    """Буржуйка и огонь — двумя объектами в одном файле: `stove` и `fire`."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for часть, строить, мат in (('stove', буржуйка, lambda: [материал('stove_iron', 'stove_iron.jpg', 0.75, 0.5),
                                                          материал('dark', None, 0.6, 0.3, (0.02, 0.02, 0.02, 1))]),
                                ('fire', огонь, lambda: [материал('fire', None, 0.9, 0.0, (1.0, 0.45, 0.1, 1))])):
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
        print(f'[подъезд] {имя}/{часть}: граней {len(me.polygons)}')
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(куда, имя + '.blend'))
    bpy.ops.export_scene.gltf(filepath=os.path.join(куда, имя + '.glb'), export_format='GLB',
                              export_image_format='AUTO')


def ведро(bm, uvl):
    """Эмалированное ведро у печи: 0.3 высотой, дно 0.12, верх 0.15 радиусом;
    стенка двойная (снаружи и внутри), ободок синий, дужка."""
    import math
    def конус(r1, r2, низ, верх, внутрь, слот, дно=True):
        r_ = bmesh.ops.create_cone(bm, cap_ends=False, segments=14, radius1=r1, radius2=r2, depth=верх - низ)
        for v in r_['verts']:
            v.co.z += (низ + верх) / 2
        грани = list({f for v in r_['verts'] for f in v.link_faces})
        if дно:
            низ_v = [v for v in r_['verts'] if abs(v.co.z - низ) < 1e-5]
            грани.append(bm.faces.new(sorted(низ_v, key=lambda v: math.atan2(v.co.y, v.co.x))))
        bmesh.ops.recalc_face_normals(bm, faces=грани)
        if внутрь:
            bmesh.ops.reverse_faces(bm, faces=грани)
        for f in грани:
            f.material_index = слот
            for l in f.loops:
                c = l.vert.co
                l[uvl].uv = ((math.atan2(c.y, c.x) + math.pi) * 0.15 / 0.15, c.z / 0.15)
    конус(0.12, 0.15, 0.0, 0.3, False, 0)
    конус(0.115, 0.145, 0.006, 0.3, True, 0)
    # ободок: узкий синий пояс по верху
    конус(0.152, 0.153, 0.28, 0.305, False, 1, дно=False)
    # дужка: две ушки и проволока поверху
    for x in (-0.152, 0.152):
        брус(bm, uvl, (x - 0.006, -0.012, 0.25), (x + 0.006, 0.012, 0.29), 2)
    брус(bm, uvl, (-0.15, -0.004, 0.44), (0.15, 0.004, 0.448), 2)
    for x in (-0.15, 0.142):
        брус(bm, uvl, (x, -0.004, 0.28), (x + 0.008, 0.004, 0.448), 2)


def вода(bm, uvl):
    """Гладь воды — круг на высоте ноль радиусом верха ведра; игра поднимает
    и сужает его по запасу."""
    import math
    r_ = bmesh.ops.create_circle(bm, cap_ends=True, segments=14, radius=0.145)
    грани = list({f for v in r_['verts'] for f in v.link_faces})
    for f in грани:
        f.material_index = 0
        for l in f.loops:
            l[uvl].uv = (l.vert.co.x / 0.3, l.vert.co.y / 0.3)


def модель_по_частям(имя, части):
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
        print(f'[подъезд] {имя}/{часть}: граней {len(me.polygons)}')
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(куда, имя + '.blend'))
    bpy.ops.export_scene.gltf(filepath=os.path.join(куда, имя + '.glb'), export_format='GLB',
                              export_image_format='AUTO')


модель('generator', генератор, lambda: [материал('generator_paint', 'generator_paint.jpg', 0.55, 0.3),
                                       материал('engine_dark', 'engine_dark.jpg', 0.6, 0.6),
                                       материал('dark', None, 0.5, 0.2, (0.03, 0.03, 0.03, 1))])
модель('hotplate', плитка, lambda: [материал('panel_paint', 'panel_paint.jpg', 0.6, 0.3),
                                   материал('veneer', 'veneer.jpg', 0.6, 0.0),
                                   материал('dark', None, 0.5, 0.2, (0.04, 0.03, 0.03, 1))])
модель('mailboxes', ящики, lambda: [материал('mailbox_paint', 'mailbox_paint.jpg', 0.55, 0.4),
                                   материал('dark', None, 0.6, 0.2, (0.03, 0.03, 0.03, 1)),
                                   материал('brass', None, 0.4, 0.8, (0.55, 0.45, 0.2, 1))])
модель('panel', щиток, lambda: [материал('panel_paint', 'panel_paint.jpg', 0.6, 0.3),
                                материал('dark', None, 0.2, 0.0, (0.05, 0.07, 0.08, 1)),
                                материал('brass', None, 0.4, 0.8, (0.55, 0.45, 0.2, 1))])
модель_с_огнём('stove')
модель_по_частям('bucket', [
    ('bucket', ведро, lambda: [материал('enamel_white', 'enamel_white.jpg', 0.3, 0.0),
                               материал('enamel_blue', 'enamel_blue.jpg', 0.3, 0.0),
                               материал('dark', None, 0.5, 0.6, (0.15, 0.15, 0.15, 1))]),
    ('water', вода, lambda: [материал('water', None, 0.05, 0.0, (0.25, 0.32, 0.36, 1))]),
])
