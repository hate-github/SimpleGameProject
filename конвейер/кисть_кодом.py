# Кисть героя одним телом (25.12.2026; автор: «кисть в мини-играх и у самого главного героя
# выполнена из отдельных частей и двигается крайне коряво») → `Дом.Годот/модели/руки/`:
#   Hand.glb, HandL.glb — правая и левая: одна сетка на скелете, вязаная перчатка без
#   пальцев, кожа, ногти. Поза — углами суставов (`Дом.Экран/Кисть.cs`).
#   blender -b --factory-startup -P кисть_кодом.py -- <куда>
# Форма — поле расстояний (мягкое слияние фаланг и ладони), поверхность по нему — сеткой,
# цвет — картинкой с той же формы (вязка по пальцам, складки, ногти). Скелет — `кисть_кости.py`:
# у каждого сустава, кроме трёх костей, есть полукость (`…h`), она гнётся вполовину, —
# без неё согнутый палец сплющивался бы; `Cuff` — манжета, она смотрит к локтю. Оси и размеры — там же.
import math
import os
import sys

import bpy
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from кисть_кости import ВЯЗКА_Т, ИМЕНА, КОСТИ, МАНЖЕТА, СРЕЗ, ладонь_полем, палец_полем, поле  # noqa: E402

куда = sys.argv[sys.argv.index("--") + 1]
os.makedirs(куда, exist_ok=True)
КАРТИНКА = 1024
ШАГ = 0.00105
ГРАНЕЙ = 13000


# ---------------------------------------------------------------- сетка (surface nets)

def сетка():
    мин, макс = np.array([-0.092, МАНЖЕТА - 0.004, -0.078]), np.array([0.062, 0.210, 0.032])
    n = np.ceil((макс - мин) / ШАГ).astype(int) + 1
    оси = [мин[i] + ШАГ * np.arange(n[i]) for i in range(3)]
    Ф = np.empty(n, np.float32)
    for i, x in enumerate(оси[0]):
        Y, Z = np.meshgrid(оси[1], оси[2], indexing="ij")
        P = np.stack([np.full_like(Y, x), Y, Z], axis=-1)
        a, b = поле(P)
        Ф[i] = np.minimum(a, b)
    внутри = Ф < 0
    # клетка с перепадом — вершина в середине пересечений её рёбер
    c = [внутри[dx:n[0] - 1 + dx, dy:n[1] - 1 + dy, dz:n[2] - 1 + dz] for dx in (0, 1) for dy in (0, 1) for dz in (0, 1)]
    сумма = sum(x.astype(np.int8) for x in c)
    клетки = np.argwhere((сумма > 0) & (сумма < 8))
    номер = -np.ones(n - 1, int)
    номер[tuple(клетки.T)] = np.arange(len(клетки))
    углы = np.array([(dx, dy, dz) for dx in (0, 1) for dy in (0, 1) for dz in (0, 1)])
    зн = np.stack([Ф[tuple((клетки + у).T)] for у in углы], axis=1)
    вес, точка = np.zeros(len(клетки)), np.zeros((len(клетки), 3))
    for a in range(8):
        for b in range(a + 1, 8):
            if np.abs(углы[a] - углы[b]).sum() != 1:
                continue
            да = (зн[:, a] < 0) != (зн[:, b] < 0)
            t = np.where(да, зн[:, a] / np.where(да, зн[:, a] - зн[:, b], 1.0), 0.0)
            точка += np.where(да[:, None], углы[a] + (углы[b] - углы[a]) * t[:, None], 0.0)
            вес += да
    верш = мин + (клетки + точка / вес[:, None]) * ШАГ
    грани = []
    for ось in range(3):
        u, v = (ось + 1) % 3, (ось + 2) % 3
        срез_a = [slice(1, n[i] - 1) for i in range(3)]
        срез_a[ось] = slice(0, n[ось] - 1)
        срез_b = list(срез_a)
        срез_b[ось] = slice(1, n[ось])
        a, b = внутри[tuple(срез_a)], внутри[tuple(срез_b)]
        for да, прямо in ((a & ~b, True), (~a & b, False)):
            м = np.argwhere(да) + np.array([1 if i != ось else 0 for i in range(3)])
            eu, ev = np.eye(3, dtype=int)[u], np.eye(3, dtype=int)[v]
            q = [номер[tuple((м - s).T)] for s in (eu + ev, ev, 0 * eu, eu)]
            грани.append(np.stack(q if прямо else q[::-1], axis=1))
    return верш, np.concatenate(грани)


def наклон(p, h=0.0004):
    """Нормаль поверхности: куда растёт расстояние."""
    g = np.zeros_like(p)
    for i in range(3):
        e = np.zeros(3)
        e[i] = h
        g[:, i] = np.minimum(*поле(p + e)) - np.minimum(*поле(p - e))
    return g / np.maximum(np.linalg.norm(g, axis=1, keepdims=True), 1e-9)


# ---------------------------------------------------------------- веса

def мягко(x):
    x = np.clip(x, 0.0, 1.0)
    return x * x * (3 - 2 * x)


def веса(p):
    """Кому из костей сколько: {кость: вес на вершину}."""
    n = len(p)
    ладонь = ладонь_полем(p)
    d, s = zip(*(палец_полем(p, имя) for имя in ИМЕНА))
    d, s = np.stack(d, 1), np.stack(s, 1)
    доля = np.exp(-(d - d.min(1, keepdims=True)) / 0.0018)
    доля /= доля.sum(1, keepdims=True)
    вес = {"Hand": np.zeros(n)}
    for f, имя in enumerate(ИМЕНА):
        где, R, длины, r = КОСТИ[имя]
        q = (p - где) @ R
        # тыл гнётся у сустава, ладонь — дальше него: там складка
        вниз = np.clip(-q[:, 2] / r[0], -1.0, 1.0)
        остаток = доля[:, f].copy()
        if имя == "Thumb":
            # пясть большого ведёт за собой мякоть: чем ближе к ней, тем больше
            ось = где + np.clip(s[:, f:f + 1], 0.0, длины[0]) * R[:, 1]
            до = np.linalg.norm(p - ось, axis=1)
            пясть = мягко((0.030 - до) / 0.016) * мягко((s[:, f] + 0.010) / 0.024)
            пясть = np.maximum(пясть, мягко((s[:, f] - длины[0] * 0.72) / 0.012))
            остаток = np.where(s[:, f] > длины[0] * 0.5, np.maximum(остаток, пясть * (доля[:, f] > 0.02)), 1.0) * пясть
            начала = ((длины[0], 0.0060), (длины[0] + длины[1], 0.0048))
            цепочка = остаток
            прежняя = "Thumb1"
            for j, (где_j, ш) in enumerate(начала):
                t = (s[:, f] - где_j - вниз * 0.0015) / ш
                пол, дальше = мягко((t + 1.25) / 1.25), мягко(t / 1.25)
                вес[прежняя] = вес.get(прежняя, 0) + цепочка * (1 - пол)
                вес[f"Thumb{j + 2}h"] = цепочка * (пол - дальше)
                цепочка = цепочка * дальше
                прежняя = f"Thumb{j + 2}"
            вес[прежняя] = цепочка
            continue
        цепочка, прежняя = остаток, "Hand"
        for j, (где_j, ш, складка) in enumerate(((0.0, 0.0070, 0.0085), (длины[0], 0.0052, 0.0012), (длины[0] + длины[1], 0.0044, 0.0008))):
            t = (s[:, f] - где_j - np.clip(вниз, 0, 1) * складка) / ш
            пол, дальше = мягко((t + 1.25) / 1.25), мягко(t / 1.25)
            вес[прежняя] = вес.get(прежняя, 0) + цепочка * (1 - пол)
            вес[f"{имя}{j + 1}h"] = цепочка * (пол - дальше)
            цепочка = цепочка * дальше
            прежняя = f"{имя}{j + 1}"
        вес[прежняя] = цепочка
    всего = sum(вес.values())
    вес["Hand"] = вес["Hand"] + np.maximum(0.0, 1.0 - всего)
    # запястье: манжета идёт за рукавом, а не торчит из него обрубком
    пол, дальше = мягко((0.014 - p[:, 1]) / 0.016), мягко((0.0 - p[:, 1]) / 0.016)
    вес["Cuffh"], вес["Cuff"], вес["Hand"] = вес["Hand"] * (пол - дальше), вес["Hand"] * дальше, вес["Hand"] * (1 - пол)
    всего = sum(вес.values())
    return {к: в / всего for к, в in вес.items()}


# ---------------------------------------------------------------- цвет

def шум(p, мера, зерно=0):
    """Гладкий шум 0…1 по точкам."""
    q = p / мера
    i = np.floor(q).astype(np.int64)
    f = q - i
    f = f * f * (3 - 2 * f)
    итог = 0.0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                к = (i[:, 0] + dx) * 73856093 ^ (i[:, 1] + dy) * 19349663 ^ (i[:, 2] + dz) * 83492791 ^ зерно * 2654435761
                к = (к ^ (к >> 13)) * 1274126177 & 0x7FFFFFFF
                в = (к % 10007) / 10006.0
                итог = итог + в * (f[:, 0] if dx else 1 - f[:, 0]) * (f[:, 1] if dy else 1 - f[:, 1]) * (f[:, 2] if dz else 1 - f[:, 2])
    return итог


def к(ц):
    return np.array([int(ц[i:i + 2], 16) / 255 for i in (1, 3, 5)])


def меж(a, b, t):
    return a + (b - a) * np.asarray(t)[..., None]


def черта(x, шир):
    """1 — на черте, 0 — дальше ширины."""
    return np.clip(1.0 - np.abs(x) / шир, 0.0, 1.0)


def цвет(p, левая):
    """Цвет точки руки: кожа со складками и ногтями или вязка."""
    голая, вязаная = поле(p)
    d, s = zip(*(палец_полем(p, имя) for имя in ИМЕНА))
    d, s = np.stack(d, 1), np.stack(s, 1)
    чей = d.argmin(1)
    свой = np.take_along_axis(s, чей[:, None], 1)[:, 0]
    # ---- кожа
    кожа = меж(к("#d9a284"), к("#c98a6d"), шум(p, 0.012, 1))
    кожа = меж(кожа, к("#e0b193"), np.clip(шум(p, 0.005, 2) * 1.6 - 0.9, 0, 1) * 0.5)
    чернит = np.zeros(len(p))
    for f, имя in enumerate(ИМЕНА):
        где, R, длины, r = КОСТИ[имя]
        м = чей == f
        q = (p - где) @ R
        x, y, z = q[:, 0], q[:, 1], q[:, 2]
        верх = z > 0
        j1, j2, кон = длины[0], длины[0] + длины[1], sum(длины)
        # красные от холода костяшки и кончики
        красно = np.exp(-((y - j1) / 0.008) ** 2) * верх * 0.75 + np.exp(-((y - j2) / 0.006) ** 2) * верх * 0.5 + мягко((y - j2 - 0.006) / 0.012) * 0.55
        кожа = np.where(м[:, None], меж(кожа, к("#c25f4c"), np.clip(красно, 0, 0.8)), кожа)
        # складки: на суставах сверху дугами, снизу — по одной-две
        for j, силой in ((j1, 0.75), (j2, 0.6)):
            for сдв, шир in ((-0.0034, 0.00050), (-0.0010, 0.00062), (0.0014, 0.00055), (0.0036, 0.00045)):
                дуга = y - j - сдв - 0.0012 * np.sign(сдв + 1e-6) * (1 - (x / r[1]) ** 2) * 0.8 + 0.0005 * (шум(p, 0.003, 7 + f) - 0.5)
                чернит = np.where(м & верх & (np.abs(x) < r[1] * 0.78), np.maximum(чернит, черта(дуга, шир) * силой), чернит)
            for сдв in (-0.0009, 0.0011):
                чернит = np.where(м & ~верх, np.maximum(чернит, черта(y - j - сдв + 0.0006 * (шум(p, 0.004, 3 + f) - 0.5), 0.0006) * 0.8), чернит)
        # ноготь
        ш = r[3] * (0.80 if имя != "Thumb" else 0.92)
        н0, н1 = кон - 0.0125 - (0.002 if имя == "Thumb" else 0), кон + 0.0004
        ц, пол = (н0 + н1) / 2, (н1 - н0) / 2
        форма = (np.abs(x / ш) ** 3.2 + np.abs((y - ц) / пол) ** 3.2) ** (1 / 3.2)
        на_ногте = м & (z > r[3] * 0.10)
        ноготь = меж(к("#dcae98"), к("#cf9580"), мягко((y - н0) / 0.006 - 0.2))
        ноготь = меж(ноготь, к("#ecd2c0"), np.clip(черта(x + ш * 0.35, ш * 0.22), 0, 1) * 0.4)                    # блик вдоль
        ноготь = меж(ноготь, к("#f2e0d4"), (((x / ш) ** 2 + ((y - н0 - 0.0012) / 0.0030) ** 2) < 0.65) * 0.55)       # лунка
        край_ = (y > н1 - 0.0021 + 0.0009 * (x / ш) ** 2)
        ноготь = меж(ноготь, к("#d8cbb4"), край_ * 0.9)
        кожа = np.where((на_ногте & (форма < 1.0))[:, None], ноготь, кожа)
        чернит = np.where(на_ногте, np.where(форма < 0.93, 0.0, чернит), чернит)
        чернит = np.where(на_ногте & (форма < 1.12), np.maximum(чернит, черта(форма - 1.0, 0.085) * 0.95), чернит)
        грязь = на_ногте & (форма < 1.0) & (np.abs(y - (н1 - 0.0004)) < 0.0007)
        чернит = np.where(грязь, np.maximum(чернит, 0.55), чернит)
    # пластырь: у правой на указательном, у левой — на среднем
    f = 1 if левая else 0
    где, R, длины, r = КОСТИ[ИМЕНА[f]]
    y = (p - где) @ R[:, 1]
    от, до = длины[0] + 0.0070, длины[0] + 0.0190
    пластырь = (чей == f) & (y > от) & (y < до)
    лента = меж(к("#cdb58c"), к("#b79a6e"), шум(p, 0.004, 21))
    лента = меж(лента, к("#8a6a48"), np.clip(шум(p, 0.007, 22) * 2.2 - 1.3, 0, 1) * 0.6)
    кожа = np.where(пластырь[:, None], лента, кожа)
    чернит = np.where(пластырь, 0.0, чернит)
    чернит = np.where((чей == f), np.maximum(чернит, np.maximum(черта(y - от, 0.0006), черта(y - до, 0.0006)) * 0.85), чернит)
    # грязь работы: в складках и пятнами
    кожа = меж(кожа, к("#7d5a44"), np.clip(шум(p, 0.009, 31) * 2.4 - 1.55, 0, 1) * 0.5)
    кожа = меж(кожа, к("#5e2f24"), чернит * 0.80)
    # ---- вязка: петли-ёлочки вдоль пальца, на ладони — вдоль руки
    ряд, столб = 0.0027, 0.0036
    u, v = np.empty(len(p)), np.empty(len(p))
    край = np.full(len(p), 9.0)
    на_пальце = np.zeros(len(p), bool)
    for f, имя in enumerate(ИМЕНА):
        где, R, длины, r = КОСТИ[имя]
        q = (p - где) @ R
        м = (чей == f) & ((свой > (0.012 if имя != "Thumb" else длины[0] * 0.6)))
        u = np.where(м, np.arctan2(q[:, 0], q[:, 2]) * (r[0] + ВЯЗКА_Т) / столб, u)
        v = np.where(м, q[:, 1] / ряд, v)
        на_пальце |= м
        край = np.where(чей == f, np.abs(q[:, 1] - длины[0] * СРЕЗ[имя]), край)
    гор = np.where(np.abs(p[:, 0]) > 0.026, p[:, 2] * np.sign(p[:, 0]) + p[:, 0], p[:, 0] + 0.35 * p[:, 2])
    u = np.where(на_пальце, u, гор / столб)
    v = np.where(на_пальце, v, p[:, 1] / ряд)
    fu = u - np.floor(u) - 0.5
    fv = v + np.abs(fu) * 1.35
    fv = fv - np.floor(fv)
    петля = np.sin(np.pi * fv) ** 0.7 * (1.0 - 0.75 * черта(fu, 0.10)) * (1.0 - 0.80 * черта(np.abs(fu) - 0.5, 0.10))
    резинка = (край < 0.0052) | (p[:, 1] < 0.006)
    ru = u * 1.0
    ребро = np.abs(np.sin(np.pi * ru)) ** 0.8
    петля = np.where(резинка, ребро * (0.75 + 0.25 * np.sin(np.pi * (v - np.floor(v)))), петля)
    нить = шум(p, 0.0016, 41)
    шерсть = меж(к("#6f675a"), к("#a89d87"), нить)
    шерсть = меж(шерсть, к("#6f7a80"), (шум(p, 0.0021, 42) > 0.72) * 0.6)
    шерсть = np.where(резинка[:, None], меж(к("#5a5449"), к("#877d6b"), нить), шерсть)
    # полоса у запястья — кирпичная, вязали дома из остатков
    полоса_ = (p[:, 1] > 0.0085) & (p[:, 1] < 0.0165)
    шерсть = np.where(полоса_[:, None], меж(к("#7a3527"), к("#9c4a36"), нить), шерсть)
    # штопка другой ниткой: у правой на костяшке, у левой — на ребре ладони
    ц = np.array([0.030, 0.045, 0.012]) if левая else КОСТИ["Middle"][0] + np.array([0.004, -0.010, 0.012])
    до_штопки = np.maximum(np.abs(p[:, 0] - ц[0]) * 1.15, np.abs(p[:, 1] - ц[1])) + 0.0030 * (шум(p, 0.0022, 51) - 0.5)
    штопка = (до_штопки < 0.0076) & (p[:, 2] > 0.0)
    клетка = np.where((np.floor(p[:, 0] / 0.0013) + np.floor(p[:, 1] / 0.0013)) % 2 > 0, 1.0, 0.62)
    шерсть = np.where(штопка[:, None], меж(к("#4a4038"), к("#6d5a48"), нить), шерсть)
    петля = np.where(штопка, клетка * (1 - 0.7 * черта(до_штопки - 0.0076, 0.0010)), петля)
    шерсть = шерсть * (0.42 + 0.58 * петля)[:, None]
    шерсть = меж(шерсть, к("#3a2f24"), np.clip(шум(p, 0.014, 61) * 2.2 - 1.3, 0, 1) * 0.55)
    дно = p[:, 1] < МАНЖЕТА + 0.0012
    шерсть = np.where(дно[:, None], к("#2a241d"), шерсть)
    ц = np.where((вязаная < голая)[:, None], шерсть, кожа)
    # тень под краем перчатки
    шов = np.clip(1.0 - np.abs(вязаная - голая) / 0.0009, 0, 1) * (край < 0.004)
    return np.clip(меж(ц, к("#241a14"), шов * 0.75), 0, 1)


def затенено(p, n):
    """Темнее там, где вокруг тесно: между пальцами, у перепонки."""
    а = np.ones(len(p))
    for h, k in ((0.003, 0.9), (0.007, 0.7), (0.013, 0.45)):
        d = np.minimum(*поле(p + n * h))
        а -= k * np.clip((h - d) / h, 0, 1) * 0.5
    внутри = np.minimum(*поле(p)) < -0.0012   # донышко манжеты
    return np.where(внутри, 0.8, np.clip(а, 0.35, 1.0))


# ---------------------------------------------------------------- сборка

ДНО_ГДЕ, ДНО_ТОЧЕК = 0.30, 28   # где в манжете донышко (доля её длины) и сколько у него углов

def уйти(vec):
    return tuple(float(x) for x in vec)


def донышко():
    """Диск поперёк манжеты: в мини-играх конец её тает, и без него в перчатку видно насквозь."""
    y, ц = МАНЖЕТА * ДНО_ГДЕ, np.array([0.0005, 0.0, 0.0005])
    ц[1] = y
    верш = [ц]
    for k in range(ДНО_ТОЧЕК):
        у = 2 * math.pi * k / ДНО_ТОЧЕК
        куда_ = np.array([math.cos(у), 0.0, math.sin(у)])
        r = np.arange(0.004, 0.05, 0.0002)
        f = np.minimum(*поле(ц + куда_ * r[:, None]))
        верш.append(ц + куда_ * (r[np.argmax(f > -0.0005)]))
    # лицом — к локтю
    грани = [(0, 1 + k, 1 + (k + 1) % ДНО_ТОЧЕК) for k in range(ДНО_ТОЧЕК)]
    a, b, c = (верш[i] for i in грани[0])
    if np.cross(b - a, c - a)[1] > 0:
        грани = [г[::-1] for г in грани]
    return верш, грани


def построить():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    верш, грани = сетка()
    me = bpy.data.meshes.new("Hand")
    me.from_pydata([уйти(v) for v in верш], [], [tuple(int(x) for x in г) for г in грани])
    me.validate()
    о = bpy.data.objects.new("Hand", me)
    bpy.context.scene.collection.objects.link(о)
    bpy.context.view_layer.objects.active = о
    о.select_set(True)
    print("[кисть] сетка", len(верш), "вершин", len(грани), "граней")
    м = о.modifiers.new("д", "DECIMATE")
    м.ratio = min(1.0, ГРАНЕЙ / (2 * len(грани)))
    bpy.ops.object.modifier_apply(modifier="д")
    # вершины — обратно на поверхность
    p = np.empty(len(me.vertices) * 3)
    me.vertices.foreach_get("co", p)
    p = p.reshape(-1, 3)
    for _ in range(2):
        p = p - наклон(p) * np.minimum(*поле(p))[:, None] * 0.9
    me.vertices.foreach_set("co", p.ravel())
    me.update()
    import bmesh
    б = bmesh.new()
    б.from_mesh(me)
    верш, грани = донышко()
    новые = [б.verts.new(уйти(v)) for v in верш]
    for г in грани:
        б.faces.new([новые[i] for i in г])
    # первым в списке: прозрачная манжета рисуется поверх него, а не вместо
    б.faces.index_update()
    всего = len(б.faces)
    for г in б.faces:
        г.index = (г.index + len(грани)) % всего
    б.faces.sort()
    б.to_mesh(me)
    б.free()
    # развёртка
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(62), island_margin=0.006, area_weight=0.6)
    bpy.ops.object.mode_set(mode="OBJECT")
    me = о.data
    p = np.empty(len(me.vertices) * 3)
    me.vertices.foreach_get("co", p)
    p = p.reshape(-1, 3)
    n = наклон(p)
    n[-1 - ДНО_ТОЧЕК:] = (0.0, -1.0, 0.0)
    me.shade_smooth()
    me.normals_split_custom_set_from_vertices([уйти(x) for x in n])
    print("[кисть] после прореживания", len(me.vertices), "вершин", len(me.polygons), "граней")
    return о, p, n


def запечь(о, p, n, левая):
    """Цвет в картинку: каждый её пиксель — точка поверхности в покое."""
    me = о.data
    me.calc_loop_triangles()
    N = КАРТИНКА
    uv = np.empty(len(me.loops) * 2)
    me.uv_layers.active.data.foreach_get("uv", uv)
    uv = uv.reshape(-1, 2) * N
    где = np.full((N, N, 3), np.nan)
    кудан = np.zeros((N, N, 3))
    петли = np.array([т.loops for т in me.loop_triangles])
    вершины = np.array([т.vertices for т in me.loop_triangles])
    for л, в in zip(петли, вершины):
        a, b, c = uv[л]
        x0, y0 = np.floor(np.minimum(np.minimum(a, b), c) - 1).astype(int)
        x1, y1 = np.ceil(np.maximum(np.maximum(a, b), c) + 1).astype(int)
        x0, y0, x1, y1 = max(x0, 0), max(y0, 0), min(x1, N - 1), min(y1, N - 1)
        X, Y = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
        D = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
        if abs(D) < 1e-9:
            continue
        w1 = ((X - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (Y - a[1])) / D
        w2 = ((b[0] - a[0]) * (Y - a[1]) - (X - a[0]) * (b[1] - a[1])) / D
        w0 = 1 - w1 - w2
        м = (w0 > -0.02) & (w1 > -0.02) & (w2 > -0.02)
        if not м.any():
            continue
        т = w0[м][:, None] * p[в[0]] + w1[м][:, None] * p[в[1]] + w2[м][:, None] * p[в[2]]
        нн = w0[м][:, None] * n[в[0]] + w1[м][:, None] * n[в[1]] + w2[м][:, None] * n[в[2]]
        iy, ix = Y[м].astype(int), X[м].astype(int)
        где[iy, ix], кудан[iy, ix] = т, нн
    есть = ~np.isnan(где[..., 0])
    P, Нн = где[есть], кудан[есть]
    Нн /= np.maximum(np.linalg.norm(Нн, axis=1, keepdims=True), 1e-9)
    ц = np.concatenate([цвет(x, левая) * затенено(x, y)[:, None] for x, y in zip(np.array_split(P, 12), np.array_split(Нн, 12))])
    т = np.zeros((N, N, 3))
    т[есть] = ц
    # разнести цвет за края островов, чтобы швы не темнели
    for _ in range(10):
        сумма, счёт = np.zeros_like(т), np.zeros((N, N))
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            сумма += np.roll(т * есть[..., None], (dy, dx), (0, 1))
            счёт += np.roll(есть, (dy, dx), (0, 1))
        новые = ~есть & (счёт > 0)
        т[новые] = сумма[новые] / счёт[новые][:, None]
        есть = есть | новые
    к_ = bpy.data.images.new("hand_left" if левая else "hand_right", N, N)
    к_.pixels[:] = np.dstack([т, np.ones((N, N))]).astype(np.float32).ravel()
    к_.pack()
    return к_


def скелет(левая):
    """Кости: ладонь, по три на палец и полукости у суставов."""
    с = -1.0 if левая else 1.0
    а = bpy.data.armatures.new("Skeleton")
    о = bpy.data.objects.new("Armature", а)
    bpy.context.scene.collection.objects.link(о)
    bpy.context.view_layer.objects.active = о
    bpy.ops.object.mode_set(mode="EDIT")
    З = lambda v: (float(v[0]) * с, float(v[1]), float(v[2]))
    рука = а.edit_bones.new("Hand")
    рука.head, рука.tail = (0, 0, 0), (0, 0.05, 0)
    рука.align_roll((0, 0, 1))
    for хвост in ("h", ""):
        м = а.edit_bones.new("Cuff" + хвост)
        м.head, м.tail = (0, 0, 0), (0, -0.05 if not хвост else -0.01, 0)
        м.align_roll((0, 0, 1))
        м.parent = рука
    for имя in ИМЕНА:
        где, R, длины, _ = КОСТИ[имя]
        родитель, g = рука, np.array(где)
        for j, длина in enumerate(длины):
            for хвост in ("h", ""):
                if имя == "Thumb" and j == 0 and хвост:
                    continue
                б = а.edit_bones.new(f"{имя}{j + 1}{хвост}")
                б.head, б.tail = З(g), З(g + R[:, 1] * (длина if not хвост else 0.008))
                б.align_roll(З(R[:, 2]))
                б.parent = родитель
            родитель = а.edit_bones[f"{имя}{j + 1}"]
            g = g + R[:, 1] * длина
    bpy.ops.object.mode_set(mode="OBJECT")
    return о


def выгрузить(о, p, левая):
    имя = "HandL" if левая else "Hand"
    if левая:
        q = p * np.array([-1.0, 1.0, 1.0])
        о.data.vertices.foreach_set("co", q.ravel())
        о.data.flip_normals()
        о.data.normals_split_custom_set_from_vertices([уйти(x) for x in n * np.array([-1.0, 1.0, 1.0])])
    # вторая развёртка — далеко ли точка от запястья к концу манжеты (0…1): по ней рука тает в мини-играх
    if "cuff" not in о.data.uv_layers:
        тает = о.data.uv_layers.new(name="cuff", do_init=False)
        кто = np.empty(len(о.data.loops), int)
        о.data.loops.foreach_get("vertex_index", кто)
        тает.data.foreach_set("uv", np.stack([p[кто, 1] / МАНЖЕТА, np.zeros(len(кто))], 1).ravel())
        о.data.uv_layers.active_index = 0
    а = скелет(левая)
    for г in list(о.vertex_groups):
        о.vertex_groups.remove(г)
    в = веса(p)
    имена = list(в)
    таблица = np.stack([в[и] for и in имена], 1)
    # не больше четырёх костей на вершину
    порядок = np.argsort(-таблица, axis=1)[:, 4:]
    np.put_along_axis(таблица, порядок, 0.0, 1)
    таблица[таблица < 0.004] = 0
    таблица /= таблица.sum(1, keepdims=True)
    for j, и in enumerate(имена):
        г = о.vertex_groups.new(name=и)
        for i in np.nonzero(таблица[:, j])[0]:
            г.add([int(i)], float(таблица[i, j]), "REPLACE")
    м = о.modifiers.new("Armature", "ARMATURE")
    м.object = а
    о.parent = а
    о.name = имя
    for x in bpy.context.view_layer.objects:
        x.select_set(x in (о, а))
    bpy.ops.export_scene.gltf(filepath=os.path.join(куда, имя + ".glb"), export_format="GLB", use_selection=True,
                              export_image_format="JPEG", export_jpeg_quality=92, export_animations=False, export_skins=True,
                              export_all_influences=False, export_def_bones=False)
    о.parent = None
    о.modifiers.remove(м)
    bpy.data.objects.remove(а)
    print("[кисть]", имя, "→", куда)


о, p, n = построить()
for левая in (False, True):
    картинка = запечь(о, p, n, левая)
    м = bpy.data.materials.new("hand_left" if левая else "hand_right")
    м.use_nodes = True
    узел = next(x for x in м.node_tree.nodes if x.type == "BSDF_PRINCIPLED")
    узел.inputs["Roughness"].default_value = 0.88
    узел.inputs["Metallic"].default_value = 0.0
    т = м.node_tree.nodes.new("ShaderNodeTexImage")
    т.image = картинка
    м.node_tree.links.new(т.outputs["Color"], узел.inputs["Base Color"])
    о.data.materials.clear()
    о.data.materials.append(м)
    выгрузить(о, p, левая)
