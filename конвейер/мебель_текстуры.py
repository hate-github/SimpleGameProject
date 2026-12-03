# Blender без окна: модели автора — настоящий размер, развёртка заново,
# материалы с текстурами; сохранить .blend и .glb.
# blender -b --factory-startup -P мебель_текстуры.py -- <папка моделей> <папка текстур> <куда> [имя ...]
import bpy, bmesh, sys, os, math
from mathutils import Vector

арг = sys.argv[sys.argv.index('--') + 1:]
модели_п, текстуры_п, куда = арг[:3]
только = set(арг[3:])
os.makedirs(куда, exist_ok=True)

# материал: файл текстуры, метров на плитку, шероховатость, металл
МАТ = {
    'veneer':           ('veneer.jpg', 1.0, 0.55, 0.0),
    'painted_wood':     ('painted_wood.jpg', 0.8, 0.7, 0.0),
    'barrel_paint':     ('barrel_paint.jpg', 1.0, 0.6, 0.3),
    'rust_circle':      (None, 0.0, 0.8, 0.4),        # текстура автора, кругом
    'radiator_paint':   ('radiator_paint.jpg', 0.6, 0.6, 0.0),
    'glass':            ('glass.png', 1.0, 0.15, 0.0),
    'mattress_ticking': ('mattress_ticking.jpg', 0.5, 0.95, 0.0),
    'blanket_wool':     ('blanket_wool.jpg', 0.7, 1.0, 0.0),
    'pillow_cotton':    ('pillow_cotton.jpg', 0.5, 0.95, 0.0),
    'door_paint':       ('door_paint.jpg', 0.9, 0.6, 0.0),
    'pan_burnt':        ('pan_burnt.jpg', 0.25, 0.5, 0.4),
    'aluminium_soot':   ('aluminium_soot.jpg', 0.25, 0.6, 0.7),
    'bakelite':         ('bakelite.jpg', 0.15, 0.4, 0.0),
    'porcelain':        ('porcelain.jpg', 0.25, 0.25, 0.0),
    'gold_trim':        ('gold_trim.jpg', 0.1, 0.35, 0.8),
    'enamel_white':     ('enamel_white.jpg', 0.15, 0.3, 0.0),
    'enamel_blue':      ('enamel_blue.jpg', 0.15, 0.3, 0.0),
    'board_wood':       ('board_wood.jpg', 0.4, 0.75, 0.0),
    'handle_metal':     ('handle_metal.jpg', 0.2, 0.45, 0.8),
    'upholstery':       ('upholstery.jpg', 0.35, 0.95, 0.0),
    'stool_paint':      ('stool_paint.jpg', 0.5, 0.55, 0.0),
    # компьютер автора (03.12): пластик и экран; экран в игре рисует работа
    'plastic_dark':     ('plastic_dark.jpg', 0.3, 0.6, 0.0),
    'plastic_light':    ('plastic_light.jpg', 0.3, 0.55, 0.0),
    'screen_dark':      ('screen_dark.jpg', 1.0, 0.15, 0.0),
    # ведро автора (03.12): оцинковка; вода у него своя, с текстурой
    'zinc':             ('zinc.jpg', 0.35, 0.5, 0.5),
}
РЖАВЫЙ_КРУГ = os.path.join(os.path.dirname(текстуры_п.rstrip('/\\')), 'rust metal circle 1.jpg')


def по_материалу(таблица, иначе):
    """Правило по материалу автора: имя его слота → наш материал."""
    return lambda o, мат: таблица.get(мат, иначе)


# файл: (имя на выходе, по какой оси меряем ('max' — по большей), сколько метров,
#        правило (деталь, материал автора) → наш, скобы — ось длины ручки или None)
# Правило вернуло None — грань остаётся автора: его материал (с его текстурой)
# и его развёртка. Так ковёр и вода в ведре: их автор уже покрасил сам.
def по_началу(таблица, иначе):
    """Правило по началу имени материала автора («water.003» — «water»)."""
    return lambda o, мат: next((наш for нач, наш in таблица.items() if мат.startswith(нач)), иначе)


МОДЕЛИ = [
    ('barrel (version 1).fbx', 'barrel', 'z', 0.88, lambda o, м: 'barrel', None),
    ('table (version 1).fbx', 'table', 'z', 0.75, lambda o, м: 'veneer', None),
    ('closet (version 1).fbx', 'closet', 'z', 1.9, lambda o, м: 'veneer', 'z'),
    # батарея — правка автора 03.12 (тоньше секции): его FBX из «с текстурами»
    (os.path.join('с текстурами', 'radiator.fbx'), 'radiator', 'z', 0.58, lambda o, м: 'radiator_paint', None),
    ('window (version 1).fbx', 'window', 'z', 1.5, lambda o, м: 'glass' if 'glass' in o.name else 'painted_wood', None),
    ('nightstand (version 1).fbx', 'nightstand', 'z', 0.6, lambda o, м: 'veneer', 'y'),
    ('bed (version 1).fbx', 'bed', 'y', 2.0, lambda o, м: {'mattress': 'mattress_ticking', 'blanket': 'blanket_wool',
                                                           'pillow': 'pillow_cotton'}.get(o.name.split(' ')[0], 'veneer'), None),
    ('door (version 1).fbx', 'door', 'z', 2.05, lambda o, м: 'glass' if o.name.startswith('glass') else 'door_paint', None),
    ('pan(version 1).fbx', 'pan', 'max', 0.45,
     по_материалу({'pan_inner': 'pan_burnt', 'pan_outer': 'aluminium_soot', 'pan_hand': 'bakelite'}, 'aluminium_soot'), None),
    ('plate(version 1).fbx', 'plate', 'max', 0.22, по_материалу({'gold_trim': 'gold_trim'}, 'porcelain'), None),
    ('cup(variant 1).fbx', 'cup', 'z', 0.1, по_материалу({'metal_trim': 'enamel_blue'}, 'enamel_white'), None),
    ('cutting board (version 1).fbx', 'cutting_board', 'max', 0.38, lambda o, м: 'board_wood', None),
    ('chair (version 1).fbx', 'chair', 'z', 0.9, по_материалу({'chair upholstery': 'upholstery'}, 'veneer'), None),
    ('stool (version 1).fbx', 'stool', 'z', 0.45, lambda o, м: 'stool_paint', None),
    # компьютер автора (03.12): лицо блока и экран монитора смотрят в +X,
    # нос мыши — в −X; блок — башня 0.42 м, монитор 0.44 м шириной, мышь 11.5 см
    ('pc main (version 1).fbx', 'pc', 'z', 0.42, по_материалу({'extra_pc_color': 'plastic_light'}, 'plastic_dark'), None),
    ('monitor (version 1).fbx', 'monitor', 'y', 0.44, по_материалу({'screen_color': 'screen_dark'}, 'plastic_light'), None),
    ('mouse (version 1).fbx', 'mouse', 'max', 0.115, lambda o, м: 'plastic_dark', None),
    # ведро автора (03.12): пять ведер в одной точке — пустое, 1/4 … полное;
    # десятилитровое, 0.30 м высотой; вода — его, железо — оцинковка
    ('bucket (version 1).fbx', 'bucket', 'z', 0.30, по_началу({'water': None}, 'zinc'), None),
    # ковёр автора (03.12): красный, на стену вместо картинки; 2 м длинной стороной
    ('rug (version 1).fbx', 'rug', 'max', 2.0, lambda o, м: None, None),
]

# дыры закрываются только у этих: у ведра гладь воды — открытый круг
ДЫРЫ = {'pc', 'monitor', 'mouse'}
# имена деталей, по которым их ищет игра
ИМЕНА = {'bucket (empty)': 'bucket_0', 'bucket (1/4)': 'bucket_1', 'bucket (2/4)': 'bucket_2',
         'bucket (3/4)': 'bucket_3', 'bucket (full)': 'bucket_4'}


def материал(имя):
    if имя in bpy.data.materials:
        return bpy.data.materials[имя]
    файл, _, шерох, металл = МАТ[имя]
    м = bpy.data.materials.new(имя)
    м.use_nodes = True
    nt = м.node_tree
    bsdf = nt.nodes['Principled BSDF']
    bsdf.inputs['Roughness'].default_value = шерох
    bsdf.inputs['Metallic'].default_value = металл
    путь = РЖАВЫЙ_КРУГ if файл is None else os.path.join(текстуры_п, файл)
    img = bpy.data.images.load(путь, check_existing=True)
    tex = nt.nodes.new('ShaderNodeTexImage')
    tex.image = img
    tex.location = (-400, 200)
    nt.links.new(tex.outputs['Color'], bsdf.inputs['Base Color'])
    if имя == 'glass':
        nt.links.new(tex.outputs['Alpha'], bsdf.inputs['Alpha'])
        м.surface_render_method = 'BLENDED'
        м.use_backface_culling = False
    return м


def слот(o, имя):
    м = материал(имя)
    for i, s in enumerate(o.material_slots):
        if s.material == м:
            return i
    o.data.materials.append(м)
    return len(o.data.materials) - 1


def коробкой(f, uvl, плитка):
    """UV грани — проекцией на плоскость её главной оси, в метрах."""
    n = f.normal
    ax = max(range(3), key=lambda i: abs(n[i]))
    for l in f.loops:
        c = l.vert.co
        u, v = {0: (c.y, c.z), 1: (c.x, c.z), 2: (c.x, c.y)}[ax]
        l[uvl].uv = (u / плитка, v / плитка)


def развернуть(o, правило, центр):
    """Новая развёртка: коробкой в метрах (плитка — МАТ[..][1]); у бочки
    бока — цилиндром, круглые торцы — ржавым кругом автора."""
    me = o.data
    было = [s.material.name if s.material else '' for s in o.material_slots]
    было_м = [s.material for s in o.material_slots]
    # слой развёртки — один: у граней автора (правило None) он остаётся его
    for uv in list(me.uv_layers)[1:]:
        me.uv_layers.remove(uv)
    bm = bmesh.new()
    bm.from_mesh(me)
    чьи = [было[f.material_index] if f.material_index < len(было) else '' for f in bm.faces]
    чьи_м = [было_м[f.material_index] if f.material_index < len(было_м) else None for f in bm.faces]
    me.materials.clear()
    uvl = bm.loops.layers.uv.active or bm.loops.layers.uv.new('UVMap')
    радиус = max((Vector((v.co.x - центр.x, v.co.y - центр.y)).length for v in bm.verts), default=1)
    # экран монитора (смотрит в +X): развёртка 0..1 на весь экран — картинку
    # работы игра кладёт на него целиком; вправо (глядя на экран) — это +Y
    экран = [l.vert.co for f, м in zip(bm.faces, чьи) if правило(o, м) == 'screen_dark' for l in f.loops]
    if экран:
        э_y = (min(c.y for c in экран), max(c.y for c in экран))
        э_z = (min(c.z for c in экран), max(c.z for c in экран))
    for f, мат_автора, м_автора in zip(bm.faces, чьи, чьи_м):
        n = f.normal
        имя = правило(o, мат_автора)
        if имя is None:
            # материал автора; копии «water.001»… — в один, по имени до точки
            if м_автора is not None:
                осн = м_автора.name.split('.')[0]
                м_автора = bpy.data.materials.get(осн) or м_автора
                if м_автора.name not in me.materials:
                    me.materials.append(м_автора)
                f.material_index = list(me.materials).index(м_автора)
            continue
        if имя == 'screen_dark':
            for l in f.loops:
                c = l.vert.co
                l[uvl].uv = ((c.y - э_y[0]) / max(э_y[1] - э_y[0], 1e-6), (c.z - э_z[0]) / max(э_z[1] - э_z[0], 1e-6))
            f.material_index = слот(o, имя)
            continue
        if имя == 'barrel':
            if abs(n.z) > 0.9:
                for l in f.loops:
                    c = l.vert.co
                    l[uvl].uv = (0.5 + (c.x - центр.x) / (2 * радиус), 0.5 + (c.y - центр.y) / (2 * радиус))
                f.material_index = слот(o, 'rust_circle')
                continue
            плитка = МАТ['barrel_paint'][1]
            углы = [math.atan2(l.vert.co.y - центр.y, l.vert.co.x - центр.x) for l in f.loops]
            # грань через шов ±π — развернуть углы рядом друг с другом
            for i in range(1, len(углы)):
                while углы[i] - углы[0] > math.pi: углы[i] -= 2 * math.pi
                while углы[i] - углы[0] < -math.pi: углы[i] += 2 * math.pi
            for l, a in zip(f.loops, углы):
                l[uvl].uv = (a * радиус / плитка, l.vert.co.z / плитка)
            f.material_index = слот(o, 'barrel_paint')
            continue
        коробкой(f, uvl, МАТ[имя][1])
        f.material_index = слот(o, имя)
    bm.to_mesh(me)
    bm.free()


def скобы(o, ось):
    """
    Ручка дверцы у автора — брусок, выдавленный из лица дверцы, в шпоне:
    читался деревяшкой. Брусок срезается, дыра в лице заделывается, и на его
    место встаёт металлическая скоба на двух ножках, как у мебели тех лет:
    перекладина толщиной 12 мм на 28 мм от дверцы.
    """
    bm = bmesh.new()
    bm.from_mesh(o.data)
    xs = sorted({round(f.calc_center_median().x, 4) for f in bm.faces if f.normal.x > 0.9})
    if len(xs) < 2:
        bm.free()
        return False
    лицо, торец = xs[0], xs[-1]           # лицо дверцы и торец бруска
    eps = (торец - лицо) * 0.25
    брусок = [f for f in bm.faces if any(v.co.x > лицо + eps for v in f.verts)]
    вершины = {v for f in брусок for v in f.verts}
    lo = Vector((min(v.co.x for v in вершины), min(v.co.y for v in вершины), min(v.co.z for v in вершины)))
    hi = Vector((max(v.co.x for v in вершины), max(v.co.y for v in вершины), max(v.co.z for v in вершины)))
    bmesh.ops.delete(bm, geom=брусок, context='FACES_ONLY')
    края = [e for e in bm.edges if e.is_boundary]
    bmesh.ops.holes_fill(bm, edges=края, sides=0)
    for v in [v for v in bm.verts if not v.link_faces]:
        bm.verts.remove(v)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    uvl = bm.loops.layers.uv.active or bm.loops.layers.uv.new('UVMap')
    s = слот(o, 'handle_metal')
    т, отступ = 0.012, 0.028
    i = 'xyz'.index(ось)
    центр = (lo + hi) / 2
    длина = hi[i] - lo[i]

    def брус(мин, макс):
        r = bmesh.ops.create_cube(bm, size=1.0)
        for v in r['verts']:
            v.co = Vector(((v.co.x + 0.5) * (макс.x - мин.x) + мин.x,
                           (v.co.y + 0.5) * (макс.y - мин.y) + мин.y,
                           (v.co.z + 0.5) * (макс.z - мин.z) + мин.z))
        грани = {f for v in r['verts'] for f in v.link_faces}
        bmesh.ops.recalc_face_normals(bm, faces=list(грани))
        for f in грани:
            f.material_index = s
            коробкой(f, uvl, МАТ['handle_metal'][1])

    def точка(вдоль, x):
        c = Vector((x, центр.y, центр.z))
        c[i] = вдоль
        return c

    half = Vector((т / 2,) * 3)
    # перекладина
    a = точка(центр[i], лицо + отступ)
    размах = Vector((т / 2, т / 2, т / 2)); размах[i] = длина / 2
    брус(a - размах, a + размах)
    # ножки — от лица до перекладины, у концов
    for конец in (lo[i] + т / 2, hi[i] - т / 2):
        b0 = точка(конец, лицо); b1 = точка(конец, лицо + отступ)
        брус(Vector((b0.x, b0.y - т / 2, b0.z - т / 2)) if i == 2 else Vector((b0.x, b0.y - т / 2, b0.z - т / 2)),
             Vector((b1.x, b1.y + т / 2, b1.z + т / 2)))
    bm.to_mesh(o.data)
    bm.free()
    return True


for файл, выход, ось, метров, правило, ручки in МОДЕЛИ:
    if только and выход not in только:
        continue
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(модели_п, файл))
    сетки = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    # снять масштаб и поворот импорта: всё в мировых координатах
    bpy.ops.object.select_all(action='DESELECT')
    for o in bpy.context.scene.objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = сетки[0]
    bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM')
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    for o in list(bpy.context.scene.objects):
        if o.type != 'MESH':
            bpy.data.objects.remove(o)
    lo = Vector((1e9,) * 3); hi = Vector((-1e9,) * 3)
    for o in сетки:
        for v in o.data.vertices:
            lo = Vector(map(min, lo, v.co)); hi = Vector(map(max, hi, v.co))
    размер0 = hi - lo
    i = max(range(3), key=lambda j: размер0[j]) if ось == 'max' else 'xyz'.index(ось)
    k = метров / размер0[i]
    сдвиг = Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
    вывернуто = []
    for o in сетки:
        for v in o.data.vertices:
            v.co = (v.co - сдвиг) * k
        o.data.update()
        # отражённый масштаб в файле выворачивает деталь наизнанку
        bm = bmesh.new(); bm.from_mesh(o.data)
        # дыры — закрыть: у системного блока гнездо кнопки было трубкой без дна,
        # и сквозь него просвечивал бы корпус насквозь; дно — материалом соседа
        края = [e for e in bm.edges if e.is_boundary] if выход in ДЫРЫ else []
        if края:
            новые = bmesh.ops.holes_fill(bm, edges=края, sides=0)['faces']
            for f in новые:
                сосед = [g for e in f.edges for g in e.link_faces if g is not f]
                if сосед:
                    f.material_index = сосед[0].material_index
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
            bm.to_mesh(o.data)
            print(f'[мебель] {o.name}: закрыто дыр {len(новые)} (рёбер {len(края)})')
        if bm.calc_volume(signed=True) < 0 and all(e.is_manifold for e in bm.edges):
            bmesh.ops.reverse_faces(bm, faces=bm.faces)
            bm.to_mesh(o.data)
            вывернуто.append(o.name)
        bm.free()
    размер = размер0 * k
    скоб = 0
    for o in сетки:
        # центр бочки и крышки — свой, по рамке детали
        xs = [v.co.x for v in o.data.vertices]; ys = [v.co.y for v in o.data.vertices]
        центр = Vector(((min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2, 0))
        развернуть(o, правило, центр)
        if ручки and 'door' in o.name and скобы(o, ручки):
            скоб += 1
        имя = o.name.replace(' (version 1)', '').replace('(version 1)', '')
        o.name = ИМЕНА.get(имя, имя).replace('(', '').replace(')', '')
    # правка автора лежит в «куда» с его .blend — его не перезаписывать
    if os.path.normcase(os.path.dirname(os.path.abspath(os.path.join(модели_п, файл)))) != os.path.normcase(os.path.abspath(куда)):
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(куда, выход + '.blend'))
    bpy.ops.export_scene.gltf(filepath=os.path.join(куда, выход + '.glb'), export_format='GLB',
                              export_image_format='AUTO', export_apply=True)
    print(f'[мебель] {выход}: {размер.x:.3f} × {размер.y:.3f} × {размер.z:.3f} м, частей {len(сетки)}, '
          f'материалы {sorted({s.material.name for o in сетки for s in o.material_slots})}, детали {sorted(o.name for o in сетки)}'
          + (f', развёрнуто наружу: {вывернуто}' if вывернуто else '') + (f', скоб {скоб}' if ручки else ''))
