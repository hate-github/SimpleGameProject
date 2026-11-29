# Дом одним файлом: коробки здания из `локация.tscn` → сплошные сетки по
# группам, с текстурами → `дом.blend` и `дом.glb`.
#
# Почему не «коробки как были»: шестьсот коробок внахлёст давали швы,
# мерцание совпавших граней, ступеньки на ровном полу и один серый цвет
# на всё. Здесь коробки сплавляются **точно**: все они стоят без поворота,
# поэтому их границы режут пространство на сетку ячеек; ячейка либо занята
# (и тогда известно, чья она и из чего), либо пуста. Грань выходит только
# между занятой ячейкой и пустой — внутренних граней, наложений и двойных
# стен не бывает по построению. Потом соседние грани одной плоскости
# и одного материала собираются в прямоугольники (жадно), чтобы сетка
# не дробилась на ячейки.
#
# Квартиры — отдельные объекты, и стены шахты строятся так, будто квартир
# нет: свою квартиру игра убирает и ставит на её место интерьер, и под ней
# не должно остаться дыр. Соседние секции — тоже отдельно: их красит
# летопись (копоть, зарево).
#
# blender -b --factory-startup -P дом.py -- <локация.tscn> <папка текстур> <куда>
import bpy, bmesh, sys, os, math, re
import numpy as np
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from tscn import boxes
from сетка import оси_сетки, срез as срез_коробки

tscn, текстуры_п, куда = sys.argv[sys.argv.index('--') + 1:]
os.makedirs(куда, exist_ok=True)
ЭТАЖ = 2.8

ЗДАНИЕ = ('шахта', 'подвал', 'крыша', 'секция')      # и квартиры
def здание(g): return g.startswith(ЗДАНИЕ) or g.startswith('квартира')
def квартира(g): return g.startswith('квартира')
# кто главнее в ячейке, занятой двумя: стены дома — квартир
def ранг_группы(g): return 1 if квартира(g) else 0

# класс коробки — по началу имени, как `Мир.Краска`
def класс(имя, группа):
    и = re.sub(r'\d+$', '', имя)
    if и.startswith('стекло_лестница'): return 'glass'
    if и.startswith('стекло'): return 'glass_dark'
    if и.startswith('пол_крыша'): return 'roof'
    if и.startswith(('пол_подвал', 'пол_приямок', 'пол_крыльцо')): return 'floor_concrete'
    if и.startswith(('пол_площадка',)) or (и == 'пол' and группа == 'шахта'): return 'floor_tile'
    if и.startswith('пол'): return 'slab'
    if и.startswith('доска'): return 'boards'
    if и.startswith('снег'): return 'snow'
    return 'wall'
# в ячейке, занятой двумя классами, — кто главнее
# двери, которые на время заливки улицы затыкаются: полширины по X,
# низ и верх от гнезда, полтолщины по Z
ПРОБКИ = {'выход': (0.9, 0.0, 2.4, 0.45), 'приямок_низ': (0.9, 0.0, 2.4, 0.5),
          'дверь': (0.15, 0.0, 2.2, 0.55)}   # створки квартир ставит код
РАНГ_КЛАССА = {'wall': 0, 'slab': 1, 'floor_tile': 1, 'floor_concrete': 1, 'roof': 1,
               'boards': 2, 'snow': 3, 'glass': 4, 'glass_dark': 4}

# материал: файл, метров на плитку по горизонтали и по вертикали
МАТ = {
    'facade': ('facade.jpg', 1.2, 1.2), 'podezd': ('podezd.jpg', 1.0, ЭТАЖ),
    'tile': ('tile.jpg', 1.0, 1.0), 'concrete': ('concrete.jpg', 1.5, 1.5),
    'ceiling': ('ceiling.jpg', 1.5, 1.5), 'roof': ('roof.jpg', 2.0, 2.0),
    'glass_dark': ('glass_dark.jpg', 1.5, 1.5), 'glass': ('glass.png', 1.0, 1.0),
    'boards': ('boards.jpg', 1.0, 1.0), 'snow': ('snow.jpg', 2.0, 2.0),
    'steps': ('steps.jpg', 1.0, 1.0), 'railing': ('railing.jpg', 0.5, 0.5),
    'handrail': ('handrail.jpg', 0.5, 0.5),
}

все, гнёзда = boxes(tscn)
наши = [b for b in все if здание(b['group'])]
видные = [b for b in наши if b['name'].startswith('вид')]
твёрдые = [b for b in наши if not b['name'].startswith('вид')]
# ---- лестница: марши — по гнёздам, как `Мир.Лестница` ----
# марш1 у одной стены идёт от площадки этажа (ШАГ) к промежуточной (ПОВ)
# и поднимается на полэтажа; марш2 у другой — обратно, ещё на полэтажа.
# Промежуточная площадка — плитой от ПОВ до передней стены шахты.
def гнездо(имя): return next(г['pos'] for г in гнёзда if г['name'] == имя)
М1, М2 = гнездо('марш1'), гнездо('марш2')
ШАГ, ПОВ = М1[2], М2[2]
Ш = max(b['pos'][0] + b['size'][0] / 2 for b in наши if b['name'].startswith('пол_площадка'))   # полширины шахты
ПЕРЁД = min(b['pos'][2] - b['size'][2] / 2 for b in наши if b['group'] == 'шахта' and b['name'].startswith('стена_перед'))
верх_шахты = max(b['pos'][1] + b['size'][1] / 2 for b in наши if b['group'] == 'шахта')
ЭТАЖЕЙ = int(round(верх_шахты / ЭТАЖ))
ПОДЪЁМЫ = [ЭТАЖ * э for э in range(ЭТАЖЕЙ - 1)]        # низ лестницы каждого этажа
ВЕРХНИЙ = ЭТАЖ * (ЭТАЖЕЙ - 1)                          # последний этаж: маршей выше нет
for y in ПОДЪЁМЫ:
    наши.append(dict(name='пол_площадка_пром', group='шахта', size=[2 * Ш, 0.2, ПЕРЁД - ПОВ],
                     pos=[0.0, y + ЭТАЖ / 2 - 0.1, (ПОВ + ПЕРЁД) / 2], rotY=0))
твёрдые = [b for b in наши if not b['name'].startswith('вид')]
print(f'[дом] лестница: марши {ШАГ:.2f}…{ПОВ:.2f}, шахта ±{Ш:.2f}, перёд {ПЕРЁД:.2f}, этажей {ЭТАЖЕЙ}')
группы = sorted({b['group'] for b in наши})
print(f'[дом] коробок здания {len(наши)} (вид {len(видные)}), групп {len(группы)}')


def сплавить(коробки, слой):
    """Ячейки, грани, прямоугольники. Возвращает {(группа, материал): [квадраты]}."""
    lo = np.array([np.array(b['pos']) - np.array(b['size']) / 2 for b in коробки])
    hi = np.array([np.array(b['pos']) + np.array(b['size']) / 2 for b in коробки])
    ещё_x, ещё_y, ещё_z = [], [ВЕРХНИЙ], [ШАГ, ПОВ]
    if слой == 'твёрдое':
        # границы интерьеров — тоже границы ячеек: иначе воздух квартиры
        # не вырезать ровно по её стенам
        for кв in range(1, 21):
            с = -1.0 if (кв - 1) % 4 < 2 else 1.0
            низ = ЭТАЖ * ((кв - 1) // 4)
            for b in ЗАГОТОВКИ['дальняя' if (кв - 1) % 4 % 2 == 1 else 'ближняя']:
                for зн in (-1, 1):
                    ещё_x.append(с * (1.65 + b['pos'][0] + зн * b['size'][0] / 2))
                    ещё_z.append(b['pos'][2] + зн * b['size'][2] / 2)
            ещё_y += [низ, низ + ПОТОЛОК]
    оси, к_индексу = оси_сетки(lo, hi, ещё=(ещё_x, ещё_y, ещё_z))
    форма = tuple(len(o) - 1 for o in оси)
    print(f'[дом] {слой}: сетка {форма}')
    # хозяин ячейки: индекс в таблице (группа, класс); 0 — пусто
    таблица = [None]
    ключ = {}
    вл = np.zeros(форма, np.int32)
    порядок = sorted(range(len(коробки)), key=lambda i: (-ранг_группы(коробки[i]['group']),
                                                         -РАНГ_КЛАССА[класс(коробки[i]['name'], коробки[i]['group'])]))
    for i in порядок:          # главные — последними: они перекрывают
        b = коробки[i]
        к = (b['group'], класс(b['name'], b['group']))
        if к not in ключ:
            ключ[к] = len(таблица); таблица.append(к)
        вл[срез_коробки(к_индексу, lo[i], hi[i])] = ключ[к]
    # Воздух квартир: внутри каждой квартиры — по полу её интерьера, от пола
    # до потолка, кроме стен самого интерьера — чужих стен быть не должно.
    # Раскладка коробок с этим расходилась: стены соседней квартиры заходили
    # в комнату на 16–22 см, коридор соседа зажимал санузел (автор, 30.11).
    # Вырезается всё, что там стоит, — для любой из двадцати квартир.
    центры = [(o[:-1] + o[1:]) / 2 for o in оси]
    if слой == 'твёрдое':
        вырезано = 0
        for кв in range(1, 21):
            маска = воздух_квартиры(кв, центры, форма)
            вырезано += int((маска & (вл > 0)).sum())
            вл[маска] = 0
        print(f'[дом] воздух квартир: вырезано ячеек {вырезано}')
    # Улица: пустые ячейки, до которых можно дойти снаружи. Двери подъезда
    # и подвала на время заливки заткнуты — иначе улица втекла бы в подъезд.
    # Что смотрит на улицу — фасад; что внутрь — подъезд, подвал, потолок.
    центры = [(o[:-1] + o[1:]) / 2 for o in оси]
    затычка = np.zeros(форма, bool)
    for имя, (dx, y0, y1, dz) in ПРОБКИ.items():
        for г in гнёзда:
            if г['name'] == имя or (г['name'].startswith(имя) and г['name'][len(имя):].isdigit()):
                x, y, z = г['pos']
                затычка |= ((np.abs(центры[0] - x) < dx)[:, None, None] & ((центры[1] > y + y0) & (центры[1] < y + y1))[None, :, None]
                            & (np.abs(центры[2] - z) < dz)[None, None, :])
    можно = (вл == 0) & ~затычка
    вне = np.zeros(форма, bool)
    for a in range(3):
        for край in (0, -1):
            sl = [slice(None)] * 3; sl[a] = край
            вне[tuple(sl)] = можно[tuple(sl)]
    while True:
        шире = вне.copy()
        for a in range(3):
            шире[tuple(slice(1, None) if d == a else slice(None) for d in range(3))] |= вне[tuple(slice(None, -1) if d == a else slice(None) for d in range(3))]
            шире[tuple(slice(None, -1) if d == a else slice(None) for d in range(3))] |= вне[tuple(slice(1, None) if d == a else slice(None) for d in range(3))]
        шире &= можно
        if (шире == вне).all():
            break
        вне = шире
    кв = np.array([False] + [квартира(т[0]) for т in таблица[1:]])
    гр = np.array([-1] + [группы.index(т[0]) for т in таблица[1:]])
    стекло = np.array([False] + [т[1].startswith('glass') for т in таблица[1:]])
    квадраты = {}
    for a in range(3):
        for знак in (+1, -1):
            # сосед по оси a в сторону знака; за краем — пусто
            пад = [(0, 0)] * 3
            пад[a] = (0, 1) if знак > 0 else (1, 0)
            p = np.pad(вл, пад)
            срез_соседа = tuple(slice(1, None) if (d == a and знак > 0) else slice(None, -1) if d == a else slice(None)
                                for d in range(3))
            сосед = p[срез_соседа]
            pв = np.pad(вне, пад, constant_values=True)
            наружу = pв[срез_соседа]
            есть = вл > 0
            # грань: сосед пуст; или сосед — квартира другой группы (её могут
            # убрать); или сосед — стекло, а мы не стекло (стекло тонкое,
            # за ним видно откос)
            грань = есть & ((сосед == 0) | ((гр[сосед] != гр[вл]) & кв[сосед]) | (стекло[сосед] & ~стекло[вл]))
            if not грань.any():
                continue
            # метка — хозяин, сторона (на улицу или внутрь), отрезок по Z
            # (до марша, вдоль, после) и верхний ли этаж: грань не должна
            # переходить через начало марша — полоса краски там ломается
            отрезок = ((центры[2] > ШАГ).astype(np.int32) + (центры[2] > ПОВ))[None, None, :]
            верхний = (центры[1] >= ВЕРХНИЙ).astype(np.int32)[None, :, None]
            метки = np.where(грань, ((вл * 2 + наружу.astype(np.int32)) * 3 + отрезок) * 2 + верхний, 0)
            # плоскость грани — граница ячейки по оси a
            for k in range(форма[a]):
                срез = np.take(метки, k, axis=a)
                if not срез.any():
                    continue
                плоскость = оси[a][k + 1] if знак > 0 else оси[a][k]
                u_ось, v_ось = [d for d in range(3) if d != a]
                for (x0, y0, x1, y1, м) in жадно(срез):
                    база = м // 6
                    q = (a, знак, плоскость, оси[u_ось][x0], оси[u_ось][x1], оси[v_ось][y0], оси[v_ось][y1], bool(база % 2))
                    квадраты.setdefault(таблица[база // 2], []).append(q)
    return квадраты


ЗАГОТОВКИ = {вид: boxes(os.path.join(os.path.dirname(tscn), f'квартира_{вид}.tscn'))[0]
             for вид in ('ближняя', 'дальняя')}
ПОТОЛОК = 2.6


def воздух_квартиры(кв, центры, форма):
    """Ячейки внутри квартиры кв: над полом интерьера (как его ставит
    `Мир.Квартира`: x = сторона·(1.65 + lx), y от пола этажа), под потолком,
    вне стен самого интерьера."""
    с = -1.0 if (кв - 1) % 4 < 2 else 1.0
    вид = 'дальняя' if (кв - 1) % 4 % 2 == 1 else 'ближняя'
    низ = ЭТАЖ * ((кв - 1) // 4)
    def мир(b):
        lo = [b['pos'][a] - b['size'][a] / 2 for a in range(3)]
        hi = [b['pos'][a] + b['size'][a] / 2 for a in range(3)]
        x0, x1 = с * (1.65 + lo[0]), с * (1.65 + hi[0])
        return (min(x0, x1), max(x0, x1)), (низ + lo[1], низ + hi[1]), (lo[2], hi[2])
    cx, cy, cz = центры
    по_y = (cy > низ + 0.01) & (cy < низ + ПОТОЛОК - 0.01)
    пол = np.zeros((len(cx), len(cz)), bool)
    for b in ЗАГОТОВКИ[вид]:
        if b['name'].startswith('пол'):
            (x0, x1), _, (z0, z1) = мир(b)
            пол |= ((cx > x0) & (cx < x1))[:, None] & ((cz > z0) & (cz < z1))[None, :]
    маска = пол[:, None, :] & по_y[None, :, None]
    for b in ЗАГОТОВКИ[вид]:
        if b['name'].startswith('пол'):
            continue
        (x0, x1), (y0, y1), (z0, z1) = мир(b)
        стена = (((cx > x0 - 0.01) & (cx < x1 + 0.01))[:, None, None] & ((cy > y0 - 0.01) & (cy < y1 + 0.01))[None, :, None]
                 & ((cz > z0 - 0.01) & (cz < z1 + 0.01))[None, None, :])
        маска &= ~стена
    return маска


def жадно(m):
    """Жадная сборка прямоугольников одной метки на двумерной маске."""
    m = m.copy()
    out = []
    H, W = m.shape
    for i in np.flatnonzero(m.any(axis=1)):
        while True:
            nz = np.flatnonzero(m[i])
            if nz.size == 0:
                break
            j = nz[0]
            v = m[i, j]
            ne = np.flatnonzero(m[i, j:] != v)
            w = ne[0] if ne.size else W - j
            h = 1
            while i + h < H and (m[i + h, j:j + w] == v).all():
                h += 1
            m[i:i + h, j:j + w] = 0
            out.append((i, j, i + h, j + w, v))
    return out


твёрдое = сплавить(твёрдые, 'твёрдое')
видное = сплавить(видные, 'вид') if видные else {}

def материал_грани(группа, кл, a, знак, плоск, u0, u1, v0, v1, наружу):
    """Из чего грань: класс ячейки, куда смотрит, на улицу ли."""
    if кл in ('glass', 'glass_dark', 'boards', 'snow'):
        return кл
    верх = a == 1 and знак > 0
    низ = a == 1 and знак < 0
    # верх грани по высоте: у стены вдоль X высота — первая ось грани (y, z), вдоль Z — вторая (x, y)
    высота = u1 if a == 0 else v1 if a == 2 else плоск
    if кл == 'roof' and верх:
        return 'roof'
    if наружу:
        if a != 1 and высота > 0.05:
            return 'facade'
        return 'concrete'
    if кл == 'floor_tile':
        return 'tile' if верх else 'ceiling' if низ else 'concrete'
    if кл in ('slab', 'roof', 'floor_concrete'):
        return 'ceiling' if (низ and группа != 'подвал') else 'concrete'
    # стена изнутри: краска подъезда — только в самой лестничной клетке;
    # стороны шахты, что смотрят в квартиры, — бетон (в квартире героя
    # их и видно: зелёная масляная краска в прихожей была бы враньём)
    if группа == 'шахта':
        if низ:
            return 'ceiling'
        if a == 1:
            return 'concrete'
        x_за = плоск + знак * 0.01 if a == 0 else (u0 + u1) / 2
        return 'podezd' if abs(x_за) < Ш else 'concrete'
    return 'concrete'


def под_ногами(a, знак, z, центр):
    """Высота пола у стены подъезда в этой точке (в пределах этажа): на
    площадке этажа — 0, на промежуточной — полэтажа, вдоль марша — по
    ступеням. Стена, что смотрит в +X, стоит у марша1 (он у −X), в −X — у марша2."""
    if центр[1] >= ВЕРХНИЙ:
        return 0.0                    # последний этаж: маршей выше нет
    пол = ЭТАЖ / 2
    if a == 2:
        return пол if центр[2] > ПОВ else 0.0
    if центр[2] < ШАГ:
        return 0.0
    if центр[2] > ПОВ:
        return пол
    t = (z - ШАГ) / (ПОВ - ШАГ)
    марш1 = (знак > 0) == (М1[0] < 0)
    return пол * t if марш1 else пол + пол * (1 - t)


def собрать(имя, квадраты_по_мат, твёрдо):
    me = bpy.data.meshes.new(имя)
    o = bpy.data.objects.new(имя, me)
    bpy.context.scene.collection.objects.link(o)
    bm = bmesh.new()
    uvl = bm.loops.layers.uv.new('UVMap')
    слоты = {}
    for мат, квадраты in квадраты_по_мат.items():
        if мат not in слоты:
            слоты[мат] = len(слоты)
            o.data.materials.append(материал(мат))
        _, тu, тv = МАТ[мат]
        for (a, знак, пл, u0, u1, v0, v1, _) in квадраты:
            u_ось, v_ось = [d for d in range(3) if d != a]
            точки = []
            for (uu, vv) in ((u0, v0), (u1, v0), (u1, v1), (u0, v1)):
                p = [0.0, 0.0, 0.0]; p[a] = пл; p[u_ось] = uu; p[v_ось] = vv
                точки.append(p)
            # порядок обхода — по нормали наружу (против часовой, если смотреть с неё)
            n = np.cross(np.subtract(точки[1], точки[0]), np.subtract(точки[2], точки[0]))
            if n[a] * знак < 0:
                точки.reverse()
            # Godot: Y вверх; Blender: Z вверх. Перевод: (x, y, z)_годо → (x, -z, y)_блендер
            vs = [bm.verts.new((p[0], -p[2], p[1])) for p in точки]
            f = bm.faces.new(vs)
            f.material_index = слоты[мат]
            центр = np.mean(точки, axis=0)
            for l, p in zip(f.loops, точки):
                # развёртка: на стенах — горизонталь и высота, на полах — x и z
                if a == 1:
                    uv = (p[0] / тu, p[2] / тv)
                else:
                    гор = p[2] if a == 0 else p[0]
                    # краска подъезда меряется от лестницы: вдоль марша граница
                    # зелёного идёт параллельно ступеням (замечание автора)
                    низ = под_ногами(a, знак, p[2], центр) if мат == 'podezd' else 0.0
                    uv = (гор / тu, (p[1] - низ) / тv)
                l[uvl].uv = uv
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bm.to_mesh(me)
    bm.free()
    o['твёрдо'] = твёрдо
    return o


def материал(имя):
    if имя in bpy.data.materials:
        return bpy.data.materials[имя]
    файл = МАТ[имя][0]
    м = bpy.data.materials.new(имя)
    м.use_nodes = True
    nt = м.node_tree
    bsdf = nt.nodes['Principled BSDF']
    bsdf.inputs['Roughness'].default_value = 0.4 if имя.startswith('glass') else 0.92
    img = bpy.data.images.load(os.path.join(текстуры_п, файл), check_existing=True)
    tex = nt.nodes.new('ShaderNodeTexImage'); tex.image = img
    nt.links.new(tex.outputs['Color'], bsdf.inputs['Base Color'])
    if имя == 'glass':
        nt.links.new(tex.outputs['Alpha'], bsdf.inputs['Alpha'])
        м.surface_render_method = 'BLENDED'
        м.use_backface_culling = False
    return м


bpy.ops.wm.read_factory_settings(use_empty=True)
for слой, данные, твёрдо in (('', твёрдое, True), ('вид_', видное, False)):
    по_группе = {}
    for (группа, кл), квадраты in данные.items():
        for q in квадраты:
            мат = материал_грани(группа, кл, *q)
            # стекло — отдельным объектом: прозрачное и тёмное красятся иначе
            часть = 'стекло' if мат.startswith('glass') else 'стены'
            по_группе.setdefault((группа, часть), {}).setdefault(мат, []).append(q)
    for (группа, часть), мат in sorted(по_группе.items()):
        o = собрать(f'{слой}{группа}|{часть}', мат, твёрдо)
        print(f'[дом] {o.name}: граней {len(o.data.polygons)}, материалы {sorted(мат)}')

# ---- марши и перила: видимые, без твёрдости (ходят по пандусам `Мир.Марш`) ----
СТУПЕНЕЙ = 8
ШИР_МАРША = Ш - 0.1


def в_блендер(p):
    """Godot (x, y, z) → Blender (x, -z, y)."""
    return (p[0], -p[2], p[1])


def коробкой_uv(f, uvl, плитка):
    n = f.normal
    ax = max(range(3), key=lambda i: abs(n[i]))
    for l in f.loops:
        c = l.vert.co
        u, v = {0: (c.y, c.z), 1: (c.x, c.z), 2: (c.x, c.y)}[ax]
        l[uvl].uv = (u / плитка, v / плитка)


def призма(bm, профиль, x0, x1):
    """Профиль в плоскости (z, y), вытянутый по X от x0 до x1."""
    лев = [bm.verts.new(в_блендер((x0, y, z))) for (z, y) in профиль]
    прав = [bm.verts.new(в_блендер((x1, y, z))) for (z, y) in профиль]
    грани = [bm.faces.new(лев), bm.faces.new(прав[::-1])]
    n = len(профиль)
    for i in range(n):
        j = (i + 1) % n
        грани.append(bm.faces.new((лев[i], лев[j], прав[j], прав[i])))
    bmesh.ops.recalc_face_normals(bm, faces=грани)
    return грани


def брусок(bm, концы, полуш, полув):
    """Брус от точки до точки (Godot), сечение 2·полуш по X на 2·полув по Y."""
    (x0, y0, z0), (x1, y1, z1) = концы
    vs = []
    for (x, y, z) in ((x0, y0, z0), (x1, y1, z1)):
        for (dx, dy) in ((-полуш, -полув), (полуш, -полув), (полуш, полув), (-полуш, полув)):
            vs.append(bm.verts.new(в_блендер((x + dx, y + dy, z))))
    а, б = vs[:4], vs[4:]
    грани = [bm.faces.new(а), bm.faces.new(б[::-1])]
    for i in range(4):
        j = (i + 1) % 4
        грани.append(bm.faces.new((а[i], а[j], б[j], б[i])))
    bmesh.ops.recalc_face_normals(bm, faces=грани)
    return грани


def лестница():
    ме, мп = bpy.data.meshes.new('вид_лестница|стены'), bpy.data.meshes.new('вид_лестница|перила')
    марши = bpy.data.objects.new(ме.name, ме)
    перила = bpy.data.objects.new(мп.name, мп)
    for o, мат in ((марши, ('steps', 'concrete', 'ceiling')), (перила, ('railing', 'handrail'))):
        bpy.context.scene.collection.objects.link(o)
        for м in мат:
            o.data.materials.append(материал(м))
    bs, bp = bmesh.new(), bmesh.new()
    uvs, uvp = bs.loops.layers.uv.new('UVMap'), bp.loops.layers.uv.new('UVMap')
    пол = ЭТАЖ / 2
    подъём = пол / СТУПЕНЕЙ
    for y in ПОДЪЁМЫ:
        for (x, z0, z1, низ) in ((М1[0], ШАГ, ПОВ, y), (М2[0], ПОВ, ШАГ, y + пол)):
            d = 1 if z1 > z0 else -1
            r = abs(z1 - z0) / СТУПЕНЕЙ
            # профиль марша: ступени сверху, наклонная плита снизу
            проф = [(z0, низ)]
            for k in range(СТУПЕНЕЙ):
                проф.append((z0 + d * r * k, низ + подъём * (k + 1)))
                проф.append((z0 + d * r * (k + 1), низ + подъём * (k + 1)))
            проф += [(z1, низ + пол - 0.2), (z0 + d * 0.25, низ)]
            for f in призма(bs, проф, x - ШИР_МАРША / 2, x + ШИР_МАРША / 2):
                up = f.normal.z
                f.material_index = 0 if up > 0.7 or (abs(f.normal.y) > 0.7 and up >= 0) and len(f.verts) == 4 and                     abs(f.calc_center_median().x - x) < ШИР_МАРША else (2 if up < -0.3 else 1)
                коробкой_uv(f, uvs, 1.0)
            # перила у внутреннего края марша: стойка на каждой ступени, поручень
            край = x - (ШИР_МАРША / 2 - 0.04) * (1 if x > 0 else -1)
            def поручень_y(z): return низ + 0.9 + подъём / 2 + пол * (z - z0) / (z1 - z0)
            for k in range(СТУПЕНЕЙ):
                z = z0 + d * r * (k + 0.5)
                for f in брусок(bp, ((край, низ + подъём * (k + 1), z), (край, поручень_y(z), z)), 0.008, 0.0):
                    pass
            for f in bp.faces:
                pass
            for f in брусок(bp, ((край, поручень_y(z0), z0), (край, поручень_y(z1), z1)), 0.025, 0.02):
                f.material_index = 1
    # стойки — вертикальные брусья: сечение задано по X, по Z — то же
    for f in bp.faces:
        коробкой_uv(f, uvp, 0.5)
    bs.to_mesh(ме); bp.to_mesh(мп)
    bs.free(); bp.free()
    print(f'[дом] лестница: маршей {2 * len(ПОДЪЁМЫ)}, граней {len(ме.polygons)}, перила {len(мп.polygons)}')


лестница()


def рамы():
    """Рамы в окна дома (план ночи 30.11, блок 10): снаружи окна были тёмными
    проёмами. Рама окна автора (`с текстурами/window.glb`, без стёкол) —
    в каждый проём со стеклом, в размер проёма, сеткой на группу (`вид_<группа>|рамы`)
    без твёрдости. Стекло квартиры остаётся своим объектом — оно светится вечером."""
    путь = os.path.join(os.path.dirname(os.path.normpath(куда)), 'с текстурами', 'window.glb')
    if not os.path.exists(путь):
        print('[дом] рам нет:', путь)
        return
    было = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=путь)
    новые = [o for o in bpy.data.objects if o not in было]
    рама = next((o for o in новые if o.type == 'MESH' and 'frame' in o.name), None)
    if рама is None:
        print('[дом] в window.glb нет рамы')
        return
    рама.data.transform(рама.matrix_world)
    рама.matrix_world.identity()
    vs = [v.co for v in рама.data.vertices]
    lo = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
    hi = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    шир, выс = hi.x - lo.x, hi.z - lo.z
    копии = {}
    for b in твёрдые:
        if not b['name'].startswith('стекло'):
            continue
        x, y, z = b['pos']
        h = b['size'][1]
        # окно в стене вдоль X (фасад) или вдоль Z (торец): ширина — по длинной стороне
        вдоль_x = b['size'][0] >= b['size'][2]
        w = b['size'][0] if вдоль_x else b['size'][2]
        o = bpy.data.objects.new('рама', рама.data.copy())
        bpy.context.scene.collection.objects.link(o)
        for v in o.data.vertices:
            c = v.co
            поперёк = (c.x - (lo.x + hi.x) / 2) * w / шир
            вглубь = c.y - (lo.y + hi.y) / 2
            вверх = (c.z - lo.z) * h / выс + y - h / 2
            v.co = (Vector((поперёк + x, вглубь - z, вверх)) if вдоль_x
                    else Vector((вглубь + x, -поперёк - z, вверх)))
        # по группе: рама своей квартиры уходит вместе с её стенами
        копии.setdefault(b['group'], []).append(o)
    for o in новые:
        bpy.data.objects.remove(o)
    окон = граней = 0
    for группа, список in sorted(копии.items()):
        bpy.ops.object.select_all(action='DESELECT')
        for o in список:
            o.select_set(True)
        bpy.context.view_layer.objects.active = список[0]
        bpy.ops.object.join()
        список[0].name = f'вид_{группа}|рамы'
        окон += len(список)
        граней += len(список[0].data.polygons)
    print(f'[дом] рамы: {окон} окон в {len(копии)} группах, граней {граней}')


рамы()

bpy.ops.wm.save_as_mainfile(filepath=os.path.join(куда, 'дом.blend'))
bpy.ops.export_scene.gltf(filepath=os.path.join(куда, 'дом.glb'), export_format='GLB',
                          export_image_format='AUTO', export_extras=True)
print('[дом] готово:', куда)
