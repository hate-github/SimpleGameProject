# Дом в основную игру (30.12.2026): из сборки `DOM_IGRA=1 … дом_по_чертежу.py` — сетки дома, чужих подъездов и опись к ним.
#
#   blender -b <igra.blend> -P дом_игре.py -- <Дом.Годот/модели/дом>
#
# Пишет `дом.glb` (узлы n000…, краски m000…: движок портит кириллицу в именах) и `дом.json`: что за узел, чем красить, где двери,
# твёрдое, скаты, лампы. Картинок в файле нет: краска — картинка самой игры, её путь — в описи (`Мир.ДомФайлом.cs`).
#
# Своё от чужого: квартиры 1–20 внутри и вещи своего подъезда ставит игра, здесь от них только стены, стёкла и рамы. Чужие подъезды —
# с вещами, по зонам (подъезд, этаж): дальние игра прячет. Оси описи — игры, ноль — двор у входа.
import json, math, os, re, shutil, sys
import bpy
from mathutils import Vector
ЗДЕСЬ = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, ЗДЕСЬ)
import план_1_464 as п
import дом_вокруг as вокруг

КУДА = os.path.abspath(sys.argv[sys.argv.index('--') + 1])
Б = п.ЦОКОЛЬ
КВ = {к.кв: к for к in п.квартиры()}
НЕ_ТВЁРДОЕ = re.compile(r'ламп|абажур|патрон|люстра|след|лужа|штор|тюль|карниз|занавес|ков[её]р|календарь|картин|фото|звонок|коврик|плакат|газет|бумаг|часы|ходики|рисун|'
                        r'труб|провод|полка с посудой|решётк|антенн|сосульк|пятно|мусор|карта|вешалк|пальто|одеял|покрывал|подушк|чашк|кружк|тарелк|банк')
НА_ФАСАДЕ = re.compile(r'окно|подоконник|тюль|штор|карниз|занавес|батарея')
ЛАМПА = re.compile(r'ламп|абажур|люстра')
СВОИ_КУСКИ = {'пролом к соседу': 'пролом', 'пятно на стене': 'пятно', 'задвижка': 'задвижка'}


def рамка(о):
    углы = [о.matrix_world @ Vector(c) for c in о.bound_box]
    return [min(q[i] for q in углы) for i in range(3)], [max(q[i] for q in углы) for i in range(3)]


def в_игру(v):
    return [round(float(v[0]), 4), round(float(v[2]), 4), round(-float(v[1]), 4)]


def открыть(слой):
    for д in слой.children:
        д.exclude = д.hide_viewport = False
        д.collection.hide_viewport = False
        открыть(д)


открыть(bpy.context.view_layer.layer_collection)
bpy.context.view_layer.update()
for о in list(bpy.data.objects):
    if о.type != 'MESH' or 'кубик' in о or о.name.startswith('номер ') or not о.data.polygons:
        bpy.data.objects.remove(о)
объекты = sorted(bpy.data.objects, key=lambda о: о.name)
рамки = {о.name: рамка(о) for о in объекты}
СЕКЦИИ = {round(s.cx / (2 * п.МЕЖ)): s for s in п.СЕКЦИИ}
ГРУППА = {0: 'шахта', -1: 'секция0', 1: 'секция1', -2: 'секция2', 2: 'секция3'}

# ---- двери чужих квартир: петля — по тому же правилу, каким сборщик их распахивал (`дом_вокруг.дверь_на_место`)
двери, отдельно, занятые = [], {}, set()
створки = [о for о in объекты if о.get('вещь') == 'дверь']
for кв, к in КВ.items():
    секция = next(s for s in п.СЕКЦИИ if s.cx == к.cx)
    if кв <= 20 or not секция.открыта:
        continue
    x, z, ось = к.вход
    ц = Vector((к.cx + к.с * 1.40, -z)) if ось == 'x' else Vector((x, 0.10))
    рядом = []
    for о in створки:
        lo, hi = рамки[о.name]
        r = (Vector(((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2)) - ц).length
        if abs(lo[2] - к.низ - Б) < 0.25 and r < 0.85 and о.name not in занятые and hi[2] - lo[2] > 1.5:
            рядом.append((r, о))
    if not рядом:
        print('[игре] нет двери у кв.', кв)
        continue
    о = min(рядом, key=lambda q: q[0])[1]
    занятые.add(о.name)
    lo, hi = рамки[о.name]
    сейчас = вокруг.НАСТЕЖЬ.get(кв, 0)
    if ось == 'x':
        петля = (к.cx + к.с * 1.45, -z - 0.45 if сейчас else min(-z - 0.45, lo[1]))
    else:
        петля = ((x - 0.46 if к.с < 0 else x + 0.46) if сейчас else (lo[0] if к.с < 0 else hi[0]), п.С if сейчас else (lo[1] + hi[1]) / 2)
    знак = к.с if ось == 'x' else -к.с
    есть_внутри = кв in вокруг.ЖИЛЫЕ or кв in вокруг.ГОЛЫЕ
    отдельно[о.name] = f'дверь{кв}'
    двери.append(dict(узел=о.name, петля=в_игру((*петля, lo[2])), сейчас=сейчас * знак, настежь=100 * знак, кв=кв,
                      заперта='заколочено' if кв in вокруг.ЗАКОЛОЧЕНЫ else 'изнутри' if кв == п.ЗА_СТЕНОЙ else '' if есть_внутри else 'заперто'))
for о in объекты:                                            # своя дверь из тамбура в подвал
    if о.get('вещь') == 'дверь подвала':
        отдельно[о.name] = 'дверь_подвала'
        двери.append(dict(узел=о.name, петля=в_игру(о.location), сейчас=round(math.degrees(о.rotation_euler.z)) - 180, настежь=-95, кв=0, заперта=''))
    for начало, кусок in СВОИ_КУСКИ.items():
        if о.name.lstrip('· ').startswith(начало):
            отдельно[о.name] = кусок

# ---- что твёрдое коробками: вещи чужих квартир, окна, ограждение крыши
твёрдо, лампы = [], []
for о in объекты:
    и, (lo, hi) = о.get('вещь') or '', рамки[о.name]
    ш = [hi[i] - lo[i] for i in range(3)]
    if ЛАМПА.search(и) and ш[2] < 1.2:
        лампы.append(в_игру(((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, lo[2] + 0.05)))
    if о.name in отдельно or not и or НЕ_ТВЁРДОЕ.search(и) or ш[2] < 0.25 or max(ш[0], ш[1]) < 0.2:
        continue
    лок = [Vector(c) for c in о.bound_box]
    l0, l1 = [min(q[i] for q in лок) for i in range(3)], [max(q[i] for q in лок) for i in range(3)]
    ц = о.matrix_world @ Vector([(l0[i] + l1[i]) / 2 for i in range(3)])
    м = о.matrix_world.to_scale()
    твёрдо.append([*в_игру(ц), *(round((l1[i] - l0[i]) * м[i], 3) for i in (0, 2, 1)), round(math.degrees(о.matrix_world.to_euler().z), 2)])
открытые = [s for s in п.СЕКЦИИ if s.открыта and s.cx]
for s in открытые:
    лампы.append([s.cx, 1.0 + Б, -5.05])
    лампы += [[s.cx, э * п.ЭТАЖ + 2.35 + Б, -1.25] for э in range(п.ЭТАЖЕЙ)]
    if s.подвал:
        лампы += [[s.cx + x, 0.62, z] for x, z in ((-5.0, -1.9), (0.75, -0.55), (5.0, -1.9), (-5.0, 2.84), (0.75, 2.84), (6.0, 2.84))]
лампы = [л for i, л in enumerate(лампы) if not any(sum((a - b) ** 2 for a, b in zip(л, q)) < 0.5 for q in лампы[:i])]
край, k0, крыша = п.Н + 0.23, п.КРАЙ + 0.23, п.ЭТАЖЕЙ * п.ЭТАЖ + 0.24 + Б
for q in ((0, -край, 2 * k0, 0.1), (0, край, 2 * k0, 0.1), (-k0, 0, 0.1, 2 * край), (k0, 0, 0.1, 2 * край)):
    твёрдо.append([q[0], крыша + 0.75, q[1], q[2], 1.5, q[3], 0.0])
for s in п.СЕКЦИИ:
    for x, z in вокруг.шахты(s) if s.открыта else ():
        твёрдо.append([x, крыша + 0.6, z, 0.9, 1.3, 0.56, 0.0])
    if s.открыта and s.cx:
        твёрдо.append([s.cx + 0.75, (п.ЭТАЖЕЙ - 1) * п.ЭТАЖ + 0.5 + Б, п.ПЛОЩАДКА - 0.05, 1.4, 1.0, 0.05, 0.0])
    elif not s.открыта:                                      # опечатанная дверь
        твёрдо.append([s.cx, 1.1, -п.В - 0.12, 1.2, 2.2, 0.08, 0.0])
for s in п.СЕКЦИИ:                                           # сараи: стенки из досок; двери — вещами, в общем списке
    for x0, x1, z0, z1, лицо in п.сараи(s) if s.подвал else ():
        y, zf, м = п.ПОДВАЛ + Б + 1.06, z1 if лицо > 0 else z0, (x0 + x1) / 2
        for x in (x0, x1):
            твёрдо.append([x, y, (z0 + z1) / 2, 0.05, 2.12, z1 - z0, 0.0])
        for a, b in ((x0, м - вокруг.ДВЕРЬ_САРАЯ / 2), (м + вокруг.ДВЕРЬ_САРАЯ / 2, x1)):
            твёрдо.append([(a + b) / 2, y, zf, b - a, 2.12, 0.05, 0.0])

скаты, перила = [], []                                       # лестницы чужих подъездов
for x0, x1, z0, z1, y0, y1, n, что in п.марши():
    s = min(п.СЕКЦИИ, key=lambda s: abs(s.cx - (x0 + x1) / 2))
    if s.cx and s.открыта and что != 'приямок':
        скаты.append(dict(x0=x0, x1=x1, z0=z0, z1=z1, y0=round(y0 + Б, 4), y1=round(y1 + Б, 4), ступеней=n))
        if что == 'марш':
            x = x0 + 0.04 if (x0 + x1) / 2 > s.cx else x1 - 0.04
            перила.append([x, z0, z1, round(y0 + Б, 4), round(y1 + Б, 4)])
люки = [dict(низ=[s.cx + 0.95, round((п.ЭТАЖЕЙ - 1) * п.ЭТАЖ + Б, 3), -2.05], верх=[s.cx + 1.05, round(крыша + 0.05, 3), round(п.ЛЮК[3] + 0.55, 3)]) for s in п.СЕКЦИИ if s.открыта]


# ---- куда какой предмет: (группа, часть, подъезд, этаж)
def место(о):
    lo, hi = рамки[о.name]
    ц, и, чистое = [(lo[i] + hi[i]) / 2 for i in range(3)], о.get('вещь') or '', о.name.lstrip('· ')
    if о.name in отдельно:
        return отдельно[о.name], 'сам', 0, 9
    if чистое.startswith('стены: '):
        return чистое[len('стены: '):], 'стены', 0, 9
    if 'группа' in о:
        return о['группа'], о['часть'], 0, 9
    s = round(ц[0] / 20.0)
    if о.get('часть') == 'перила':
        return ГРУППА[s], 'перила', s, 9
    y = ц[2] - Б
    внутри = abs(ц[1]) < п.В + 0.02 and abs(ц[0]) < п.КРАЙ and max(hi[0] - lo[0], hi[1] - lo[1]) < 9 and y < 14.0 and not НА_ФАСАДЕ.search(и)
    if чистое.startswith('сараи'):
        внутри = True
    if not внутри:
        return 'снаружи', 'вещи', s if hi[0] - lo[0] < 21 else 0, 9
    return 'внутри', 'вещи', s, -1 if y < -0.15 else min(5, int(y // п.ЭТАЖ))


группы = {}
for о in объекты:
    группы.setdefault(место(о), []).append(о)

узлы, краски = [], {}
сцена = bpy.context.scene.collection
итог = []
for n, (ключ, оо) in enumerate(sorted(группы.items(), key=lambda q: str(q[0]))):
    for о in оо:                                             # одна сетка на зону: точки — в мире, развёртка под одним именем
        м = о.data.copy()
        м.transform(о.matrix_world)
        if о.matrix_world.determinant() < 0:
            м.flip_normals()
        о.data = м
        о.parent = None
        о.matrix_world.identity()
        for сл in list(м.uv_layers)[1:]:
            м.uv_layers.remove(сл)
        for сл in м.uv_layers:
            сл.name = 'uv'
        if not any(q and q.get('вершины') for q in м.materials):      # цвет в вершинах — только у тех, кто им крашен
            for а in list(м.color_attributes):
                м.color_attributes.remove(а)
        for q in list(о.keys()):
            del о[q]
    for о in оо:
        if о.name not in сцена.objects:
            сцена.objects.link(о)
        о.hide_select = о.hide_viewport = False
    bpy.context.view_layer.update()
    граней_было = sum(len(о.data.polygons) for о in оо)
    if len(оо) > 1:
        with bpy.context.temp_override(active_object=оо[0], object=оо[0], selected_objects=оо, selected_editable_objects=оо):
            bpy.ops.object.join()
    о = оо[0]
    assert len(о.data.polygons) == граней_было, (ключ, len(о.data.polygons), граней_было)
    имя_узла = f'n{n:03d}'
    группа, часть, s, этаж = ключ
    if группа.startswith('дверь') or группа in СВОИ_КУСКИ.values():      # своё начало: дверь ходит на петле
        д = next((q for q in двери if отдельно.get(q['узел']) == группа), None)
        if д:
            x, y, z = д['петля']
            о.data.transform(__import__('mathutils').Matrix.Translation((-x, z, -y)))
            о.location = (x, -z, y)
            д['узел'] = имя_узла
    итог.append((о, имя_узла))
    узлы.append(dict(узел=имя_узла, группа=группа, часть=часть, подъезд=s, этаж=этаж))
for о, имя in итог:
    о.name = 'tmp_' + имя
for о, имя in итог:
    о.name = имя
    о.data.name = 's' + имя
живые = {м for о, _ in итог for м in о.data.materials if м}
for i, м in enumerate(sorted(живые, key=lambda м: м.name)):
    путь = м.get('картинка', '')
    if '/../конвейер/' in путь:                              # нарисованные для дома — в папку дома
        своя = os.path.basename(путь)
        shutil.copyfile(os.path.join(ЗДЕСЬ, 'дом_картинки', своя), os.path.join(КУДА, 'дом_' + своя))
        путь = 'res://модели/дом/дом_' + своя
    краски[f'm{i:03d}'] = dict(картинка=путь, цвет=[round(float(v), 4) for v in м.get('цвет', (0.6, 0.6, 0.6, 1))],
                               вершины=bool(м.get('вершины', False)), прозрачная=bool(м.get('прозрачная', False)))
    м['новое'] = f'm{i:03d}'
for м in list(bpy.data.materials):
    if м not in живые:
        bpy.data.materials.remove(м)
for м in живые:                                              # в файле — голая краска: картинку даёт игра
    узел = м.node_tree.nodes
    вершины = м.get('вершины', False)
    for у in list(узел):
        if у.type in ('TEX_IMAGE', 'MIX') or у.type == 'VERTEX_COLOR' and not вершины:
            узел.remove(у)
    м.name = м['новое']
нет = [к['картинка'] for к in краски.values() if к['картинка'] and not к['картинка'].endswith('дом_snow.jpg') and not os.path.exists(os.path.join(os.path.dirname(os.path.dirname(КУДА)), к['картинка'][len('res://'):]))]
for ф in нет:
    print('[игре] нет картинки', ф)

x, (z0, z1, y0, y1) = п.МЕЖ, п.ПРОЛОМ
json.dump(dict(узлы=узлы, краски=краски, двери=двери, твёрдо=[[round(float(v), 3) for v in т] for т in твёрдо], скаты=скаты, перила=перила,
               лампы=[[round(v, 3) for v in л] for л in лампы], люки=люки, пролом=dict(x=x, z=п.СТУК_Z, z0=z0, z1=z1, y0=round(y0 + Б, 3), y1=round(y1 + Б, 3))),
          open(os.path.join(КУДА, 'дом.json'), 'w', encoding='utf-8'), ensure_ascii=False, separators=(',', ':'))
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.export_scene.gltf(filepath=os.path.join(КУДА, 'дом.glb'), export_format='GLB', export_image_format='NONE', export_apply=False, export_yup=True,
                          export_animations=False, export_extras=False, export_lights=False, export_cameras=False, export_tangents=False,
                          export_vertex_color='MATERIAL', export_all_vertex_colors=False)
граней = sum(len(о.data.polygons) for о, _ in итог)
print('[игре] самые тяжёлые:', sorted(((len(о.data.vertices), next(f'{у["группа"]} {у["подъезд"]}/{у["этаж"]}' for у in узлы if у['узел'] == и)) for о, и in итог), reverse=True)[:14])
print(f'[игре] узлов {len(узлы)}, красок {len(краски)}, граней {граней}, дверей {len(двери)}, твёрдых коробок {len(твёрдо)}, ламп {len(лампы)}, '
      f'{os.path.getsize(os.path.join(КУДА, "дом.glb")) / 1048576:.1f} МБ')
for у in узлы:
    if у['часть'] != 'сам':
        print('[игре]', у['узел'], у['группа'], у['часть'], у['подъезд'], у['этаж'], len(next(о for о, и in итог if и == у['узел']).data.polygons),
              'красок', len(next(о for о, и in итог if и == у['узел']).data.materials))
