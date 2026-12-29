# Дом из файла Blender — в движок (30.12.2026): сетки одним файлом и опись к ним — где петли дверей, что твёрдое, где лампы и люки.
#
#   blender -b <дом_1-464.blend> -P дом_в_движок.py -- <папка в проекте Godot>
#
# Пишет `dom_464.gltf` с картинками в `kartinki/` и `dom_464.json`. Имена узлов — латиницей (n0001…): движок портит кириллицу и точки;
# что за узел — в описи. Оси описи — игры (x вправо, y вверх, z к задней стене), ноль — двор у входа.
#
# Файл для движка собирают с крупными картинками и без общих листов: `DOM_KARTINKI=512 blender -b … дом_по_чертежу.py`.
import json, math, os, re, sys
import bpy
from mathutils import Vector
ЗДЕСЬ = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, ЗДЕСЬ)
import план_1_464 as п
import дом_вокруг as вокруг

КУДА = os.path.abspath(sys.argv[sys.argv.index('--') + 1])
os.makedirs(КУДА, exist_ok=True)
Б = п.ЦОКОЛЬ
КВ = {к.кв: к for к in п.квартиры()}
НЕ_ТВЁРДОЕ = re.compile(r'ламп|абажур|патрон|люстра|след|лужа|штор|тюль|карниз|занавес|ков[её]р|календарь|картин|фото|звонок|коврик|плакат|газет|бумаг|тарелк|чашк|кружк|надпись|зарубка|половик|дорожка|бельё|дверь|дверная|коробка двери|крышка люка|сосульк|рисун|часы|ходики|тропин|провод|бутылк|труб')
НА_ФАСАДЕ = re.compile(r'окно|подоконник|тюль|штор|карниз|занавес|батарея')
ЛАМПА = re.compile(r'ламп|абажур|люстра')
СЕТКОЙ = re.compile(r'качели|фонарь|ракета|песочница|голубятня|сушилка|перекладина|сугроб|скамейка|теплотрасс|гараж')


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
    if о.type != 'MESH' or 'кубик' in о or о.name.startswith('номер '):
        bpy.data.objects.remove(о)

узлы, двери, твёрдо, сеткой, лампы, куски = [], [], [], [], [], {}
занятые = set()
объекты = sorted(bpy.data.objects, key=lambda о: о.name)
рамки = {о.name: рамка(о) for о in объекты}

# ---- двери квартир: петля — по тому же правилу, каким сборщик их распахивал (`дом_вокруг.дверь_на_место`)
створки = [о for о in объекты if о.get('вещь') == 'дверь']
for кв, к in КВ.items():
    секция = next(s for s in п.СЕКЦИИ if s.cx == к.cx)
    if not секция.открыта:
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
        print('[движок] нет двери у кв.', кв)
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
    есть_внутри = кв <= 20 or кв in вокруг.ЖИЛЫЕ or кв in вокруг.ГОЛЫЕ
    двери.append(dict(узел=о.name, петля=в_игру((*петля, lo[2])), сейчас=сейчас * знак, настежь=100 * знак, что='квартира', кв=кв,
                      заперта='заколочено' if кв in вокруг.ЗАКОЛОЧЕНЫ else 'изнутри' if кв == п.ЗА_СТЕНОЙ else '' if есть_внутри else 'заперто'))
for о in объекты:
    и = о.get('вещь') or ''
    lo, hi = рамки[о.name]
    if и == 'дверь подъезда':
        s = min(п.СЕКЦИИ, key=lambda s: abs(s.cx - lo[0]))
        двери.append(dict(узел=о.name, петля=в_игру((s.cx - 0.6, hi[1] if s.cx == 0 else п.Н - 0.14, lo[2])), сейчас=0 if s.cx == 0 else 104, настежь=104, что='подъезд', кв=0, заперта=''))
    elif и.startswith('дверь подвала'):
        двери.append(dict(узел=о.name, петля=в_игру(о.location), сейчас=round(math.degrees(о.rotation_euler.z)) - 180, настежь=-95, что='подвал', кв=0, заперта=''))
    elif и == 'дверь между подвалами':
        двери.append(dict(узел=о.name, петля=в_игру(о.location), сейчас=round(math.degrees(о.rotation_euler.z)) + 90, настежь=100, что='подвал', кв=0, заперта=''))

# ---- что твёрдое
дверные = {д['узел'] for д in двери}
for о in объекты:
    и, (lo, hi) = о.get('вещь') or '', рамки[о.name]
    ш = [hi[i] - lo[i] for i in range(3)]
    if ЛАМПА.search(и) and ш[2] < 1.2:
        лампы.append(в_игру(((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, lo[2] + 0.05)))
    if о.name in дверные:
        continue
    двор = о.users_collection[0].name in ('вещи: двор', 'стоит: двор')
    имя = о.name.lstrip('· ')
    if имя.startswith(('стены: ', 'снег на крыше', 'снег у цоколя')) or двор and (not и and 'снег двора' not in имя and 'тропин' not in имя or СЕТКОЙ.search(и)):
        if len(о.data.polygons) < 60000 and ш[2] > 0.05 and max(abs(lo[0]), abs(hi[0])) < 62:
            сеткой.append(о.name)
        continue
    if not и or НЕ_ТВЁРДОЕ.search(и) and 'теплотрасс' not in и:
        continue
    if ш[2] < 0.25 or max(ш[0], ш[1]) < 0.2:
        continue
    if 'дерево' in и:                                        # ствол, а не крона
        c = [(lo[i] + hi[i]) / 2 for i in range(2)]
        твёрдо.append([*в_игру((о.location.x, о.location.y, lo[2] + 1.5)), 0.6, 3.0, 0.6, 0.0])
        continue
    лок = [Vector(c) for c in о.bound_box]
    l0, l1 = [min(q[i] for q in лок) for i in range(3)], [max(q[i] for q in лок) for i in range(3)]
    ц = о.matrix_world @ Vector([(l0[i] + l1[i]) / 2 for i in range(3)])
    м = о.matrix_world.to_scale()
    твёрдо.append([*в_игру(ц), *(round((l1[i] - l0[i]) * м[i], 3) for i in (0, 2, 1)), round(math.degrees(о.matrix_world.to_euler().z), 2)])

for s in п.СЕКЦИИ:                                           # лампы без имени: площадки, подвал и тамбур
    if s.открыта:
        лампы.append([s.cx, 1.0 + Б, -5.05])
        лампы += [[s.cx, э * п.ЭТАЖ + 2.35 + Б, -1.25] for э in range(п.ЭТАЖЕЙ)]
    if s.подвал:
        for x, z in ((-5.0, -1.9), (0.75, -0.55), (5.0, -1.9), (-5.0, 2.84), (0.75, 2.84), (6.0, 2.84)):
            лампы.append([s.cx + x, 0.62, z])
лампы = [л for i, л in enumerate(лампы) if not any(sum((a - b) ** 2 for a, b in zip(л, q)) < 0.5 for q in лампы[:i])]

# окна и решётки не выпускают наружу, перила и ограждения держат
for к in КВ.values():
    for о in к.окна:
        for a in п.дыра_окна(о, к.низ):
            t = 0.06
            c = (о.z, о.x)[о.ось == 'x']
            x0, x1, z0, z1 = (a[0], a[1], c - t, c + t) if о.ось == 'z' else (c - t, c + t, a[2], a[3])
            твёрдо.append([(x0 + x1) / 2, (a[4] + a[5]) / 2 + Б, (z0 + z1) / 2, x1 - x0, a[5] - a[4], z1 - z0, 0.0])
край, k0, крыша = п.Н + 0.23, п.КРАЙ + 0.23, п.ЭТАЖЕЙ * п.ЭТАЖ + 0.24 + Б
for q in ((0, -край, 2 * k0, 0.1), (0, край, 2 * k0, 0.1), (-k0, 0, 0.1, 2 * край), (k0, 0, 0.1, 2 * край)):
    твёрдо.append([q[0], крыша + 0.75, q[1], q[2], 1.5, q[3], 0.0])
for s in п.СЕКЦИИ:
    for э in range(п.ЭТАЖЕЙ - 1):                            # окно подъезда
        твёрдо.append([s.cx, э * п.ЭТАЖ + п.ЭТАЖ / 2 + 1.45 + Б, -(п.В + п.Н) / 2, 1.3, 1.2, 0.1, 0.0])
    if s.открыта:
        for x, z in вокруг.шахты(s):
            твёрдо.append([x, крыша + 0.6, z, 0.9, 1.3, 0.56, 0.0])
        твёрдо.append([s.cx + 0.75, (п.ЭТАЖЕЙ - 1) * п.ЭТАЖ + 0.5 + Б, п.ПЛОЩАДКА - 0.05, 1.4, 1.0, 0.05, 0.0])
    else:                                                    # опечатанная дверь
        твёрдо.append([s.cx, 1.1, -п.В - 0.12, 1.2, 2.2, 0.08, 0.0])

# ---- лестницы скатами: по ступеням идут, а не прыгают
скаты, перила = [], []
for x0, x1, z0, z1, y0, y1, n, что in п.марши():
    s = min(п.СЕКЦИИ, key=lambda s: abs(s.cx - (x0 + x1) / 2))
    if not s.открыта:
        continue
    скаты.append([x0, x1, z0 - (z1 - z0) / n * 0.5, z1, y0 + Б, y1 + Б])
    if что == 'марш':
        x = x0 + 0.04 if (x0 + x1) / 2 > s.cx else x1 - 0.04
        перила.append([x, z0, z1, y0 + Б, y1 + Б])

люки = [dict(низ=[s.cx + 0.95, (п.ЭТАЖЕЙ - 1) * п.ЭТАЖ + Б, -2.05], верх=[s.cx + 1.05, крыша + 0.05, п.ЛЮК[3] + 0.55]) for s in п.СЕКЦИИ if s.открыта]

# ---- имена и опись узлов
имена = {}
for i, о in enumerate(объекты):
    имена[о.name] = f'n{i:04d}'
for о in объекты:
    lo, hi = рамки[о.name]
    ц, и = [(lo[i] + hi[i]) / 2 for i in range(3)], о.get('вещь') or ''
    y = ц[2] - Б
    внутри = abs(ц[1]) < п.В + 0.02 and abs(ц[0]) < п.КРАЙ and max(hi[0] - lo[0], hi[1] - lo[1]) < 9 and not НА_ФАСАДЕ.search(и)
    этаж = -1 if y < -0.15 else min(5, int(y // п.ЭТАЖ))
    чистое = о.name.lstrip('· ')
    if чистое.startswith(('стены: стена стука', 'пролом к соседу', 'пятно на стене', 'задвижка')):
        куски[чистое.split(' ')[0].rstrip(':') if not чистое.startswith('стены') else 'стена'] = имена[о.name]
    узлы.append([имена[о.name], round(ц[0] / 20.0) if внутри else 9, этаж if внутри else 9, чистое])
for д in двери:
    д['узел'] = имена[д['узел']]
сеткой = [имена[и] for и in сеткой]
for о, и in [(о, имена[о.name]) for о in объекты]:
    о.name = 'tmp_' + и
for о in объекты:
    о.name = о.name[4:]
    for ключ in list(о.keys()):
        del о[ключ]
for i, м in enumerate(bpy.data.materials):
    м.name = f'm{i:03d}'
for i, м in enumerate(bpy.data.meshes):
    м.name = f's{i:04d}'
for i, к in enumerate(bpy.data.images):
    к.name = f'k{i:03d}'

с50 = п.ПРОЛОМ
json.dump(dict(узлы=узлы, двери=двери, твёрдо=[[round(float(v), 3) for v in т] for т in твёрдо], сеткой=сеткой, скаты=скаты, перила=перила, лампы=лампы, люки=люки, куски=куски,
               пролом=dict(x=п.МЕЖ, z=п.СТУК_Z, z0=с50[0], z1=с50[1], y0=с50[2] + Б, y1=с50[3] + Б),
               герой=[к.cx + 6.0 for к in [КВ[12]]] + [КВ[12].низ + Б + 0.05, 2.6], край=вокруг.ВАЛ_СТАЛ),
          open(os.path.join(КУДА, 'dom_464.json'), 'w', encoding='utf-8'), ensure_ascii=False)
bpy.ops.export_scene.gltf(filepath=os.path.join(КУДА, 'dom_464.gltf'), export_format='GLTF_SEPARATE', export_texture_dir='kartinki', export_apply=False,
                          export_yup=True, export_animations=False, export_extras=False, export_lights=False, export_cameras=False, export_tangents=False)
print(f'[движок] узлов {len(узлы)}, дверей {len(двери)}, твёрдых коробок {len(твёрдо)}, сеток твёрдых {len(сеткой)}, ламп {len(лампы)}, куски {sorted(куски)}')
