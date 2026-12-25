# Кисть героя одним телом (25.12.2026; автор: «кисть в мини-играх и у самого главного героя
# выполнена из отдельных частей и двигается крайне коряво») → `Дом.Годот/модели/руки/`:
#   Hand.glb, HandL.glb — правая и левая: одна сетка на скелете, голая рука обычного мужика
#   (перчатку без пальцев автор снял 25.12: «как герой паркура или игры про зомби»).
#   Поза — углами суставов (`Дом.Экран/Кисть.cs`).
#   blender -b --factory-startup -P кисть_кодом.py -- <куда>
# Форма — поле расстояний (мягкое слияние фаланг и ладони), поверхность по нему — сеткой,
# цвет — картинкой с той же формы (складки, жилы, волоски, ногти). Скелет — `кисть_кости.py`:
# у каждого сустава, кроме трёх костей, есть полукость (`…h`), она гнётся вполовину, —
# без неё согнутый палец сплющивался бы; `Cuff` — манжета, она смотрит к локтю. Оси и размеры — там же.
import math
import os
import sys

import bpy
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from кисть_кости import ЖИЛЫ, ИМЕНА, КОСТИ, МАНЖЕТА, до_ломаной, ладонь_полем, палец_полем, плавно, поле  # noqa: E402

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
        Ф[i] = поле(P)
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
        g[:, i] = поле(p + e) - поле(p - e)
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
    большого = np.zeros(n)
    for f, имя in ((4, "Thumb"), *enumerate(ИМЕНА[:4])):
        где, R, длины, r = КОСТИ[имя]
        q = (p - где) @ R
        # тыл гнётся у сустава, ладонь — дальше него: там складка
        вниз = np.clip(-q[:, 2] / r[0], -1.0, 1.0)
        остаток = доля[:, f] * (1.0 - большого)
        if имя == "Thumb":
            # пясть большого ведёт за собой мякоть и перепонку: чем ближе к ней, тем больше. Спад широкий
            # и через полукость, и чей ближе палец — не спрашивает: иначе перепонка рвалась лентами
            ось = где + np.clip(s[:, f:f + 1], 0.0, длины[0]) * R[:, 1]
            до = np.linalg.norm(p - ось, axis=1)
            пясть = мягко((0.036 - до) / 0.026) * мягко((s[:, f] + 0.010) / 0.024)
            большого = np.maximum(пясть, мягко((s[:, f] - длины[0]) / 0.014) * доля[:, f])
            начала = ((длины[0], 0.0060), (длины[0] + длины[1], 0.0048))
            пол, дальше = мягко(большого * 2), мягко(большого * 2 - 1)
            вес["Thumb1h"], цепочка, большого = пол - дальше, дальше, пол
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


# линии ладони (x, y; правая): сердца, головы, жизни; складки запястья
ЛИНИИ = (((0.0370, 0.0610), (0.0220, 0.0660), (0.0040, 0.0730), (-0.0100, 0.0840)),
         ((-0.0370, 0.0690), (-0.0180, 0.0630), (0.0060, 0.0550), (0.0270, 0.0400)),
         ((-0.0370, 0.0680), (-0.0200, 0.0590), (-0.0080, 0.0440), (-0.0030, 0.0270), (-0.0050, 0.0100)),
         ((-0.0200, 0.0030), (0.0010, 0.0005), (0.0200, 0.0040)),
         ((-0.0190, -0.0045), (0.0010, -0.0070), (0.0190, -0.0040)))
ЛИНИИ = tuple(плавно(л) for л in ЛИНИИ)


def волоски(левая):
    """[(начало, конец)] на плоскости тыла: редкие, от запястья к ребру ладони и по первым фалангам."""
    сл = np.random.default_rng(12 if левая else 7)
    out = []
    while len(out) < 230:
        x, y = сл.uniform(-0.024, 0.034), сл.uniform(-0.042, 0.070)
        if сл.random() > 0.35 + 0.65 * мягко((x + 0.012) / 0.030) or сл.random() < мягко((y - 0.035) / 0.040):
            continue
        а = math.radians(38 + 14 * math.sin(x * 90 + y * 60) + сл.uniform(-9, 9))
        д = сл.uniform(0.0028, 0.0052)
        out.append(((x, y), (x + math.cos(а) * д, y + math.sin(а) * д)))
    for имя in ИМЕНА[:4]:
        где, R, длины, r = КОСТИ[имя]
        for _ in range(12):
            q = где + R[:, 1] * сл.uniform(0.40, 0.70) * длины[0] + R[:, 0] * сл.uniform(-0.5, 0.5) * r[0]
            а = math.radians(сл.uniform(58, 80))
            д = сл.uniform(0.0018, 0.0032)
            out.append(((q[0], q[1]), (q[0] + math.cos(а) * д, q[1] + math.sin(а) * д)))
    return out


def цвет(p, левая):
    """Цвет точки руки: кожа, складки, жилы, волоски, ногти."""
    d, s = zip(*(палец_полем(p, имя) for имя in ИМЕНА))
    d, s = np.stack(d, 1), np.stack(s, 1)
    чей = d.argmin(1)
    л = ладонь_полем(p)
    на_ладони = л < d.min(1)
    тыл = мягко(p[:, 2] / 0.006)
    кожа = меж(к("#d6a98f"), к("#c79379"), шум(p, 0.014, 1))
    кожа = меж(кожа, к("#dfb9a2"), np.clip(шум(p, 0.006, 2) * 1.6 - 0.9, 0, 1) * 0.5)
    кожа = меж(кожа, к("#d99a86"), (1 - тыл) * 0.45)                                                                  # ладонь розовее тыла
    чернит = np.zeros(len(p))
    # костяшки: чуть краснее и в мелких складках
    for f, имя in enumerate(ИМЕНА[:4]):
        где = КОСТИ[имя][0] + np.array([0, -0.001, 0])
        до = np.linalg.norm((p - где)[:, :2] / np.array([0.0085, 0.0095]), axis=1)
        кожа = меж(кожа, к("#c4735f"), np.exp(-до ** 2) * тыл * 0.42)
        for сдв in (-0.0042, -0.0014, 0.0016, 0.0044):
            дуга = p[:, 1] - где[1] - сдв - 0.0010 * np.sign(сдв) * (1 - ((p[:, 0] - где[0]) / 0.009) ** 2) + 0.0012 * (шум(p, 0.004, 70 + f) - 0.5)
            чернит = np.where((тыл > 0.6) & (np.abs(p[:, 0] - где[0]) < 0.0062), np.maximum(чернит, черта(дуга, 0.00060) * 0.20), чернит)
    for f, имя in enumerate(ИМЕНА):
        где, R, длины, r = КОСТИ[имя]
        м = (чей == f) & (s[:, f] > 0.010)
        q = (p - где) @ R
        x, y, z = q[:, 0], q[:, 1], q[:, 2]
        верх = z > 0
        j1, j2, кон = длины[0], длины[0] + длины[1], sum(длины)
        красно = np.exp(-((y - j1) / 0.008) ** 2) * верх * 0.45 + np.exp(-((y - j2) / 0.006) ** 2) * верх * 0.28 + мягко((y - j2 - 0.006) / 0.012) * 0.30
        кожа = np.where(м[:, None], меж(кожа, к("#c4735f"), np.clip(красно, 0, 0.6)), кожа)
        # складки: на суставах сверху дугами, снизу — по одной-две; снизу же — у корня пальца
        for j, силой in ((j1, 0.46), (j2, 0.36)):
            for сдв, шир in ((-0.0034, 0.00065), (-0.0010, 0.00085), (0.0014, 0.00075), (0.0036, 0.00060)):
                дуга = y - j - сдв - 0.0012 * np.sign(сдв + 1e-6) * (1 - (x / r[1]) ** 2) * 0.8 + 0.0005 * (шум(p, 0.003, 7 + f) - 0.5)
                чернит = np.where(м & верх & (np.abs(x) < r[1] * 0.78), np.maximum(чернит, черта(дуга, шир) * силой), чернит)
            for сдв, сила in ((-0.0009, 0.60), (0.0013, 0.32)):
                чернит = np.where(м & ~верх, np.maximum(чернит, черта(y - j - сдв + 0.0010 * (шум(p, 0.004, 3 + f) - 0.5), 0.0007) * сила), чернит)
        if имя != "Thumb":
            чернит = np.where(м & ~верх, np.maximum(чернит, черта(y - 0.0195 + 0.0010 * (шум(p, 0.004, 80 + f) - 0.5), 0.0007) * 0.5), чернит)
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
        ноготь = меж(ноготь, к("#e2d6c2"), край_ * 0.9)
        кожа = np.where((на_ногте & (форма < 1.0))[:, None], ноготь, кожа)
        чернит = np.where(на_ногте, np.where(форма < 0.93, 0.0, чернит), чернит)
        чернит = np.where(на_ногте & (форма < 1.12), np.maximum(чернит, черта(форма - 1.0, 0.085) * 0.85), чернит)
    # ладонь: линии и складки запястья
    низ = (p[:, 2] < -0.003) & на_ладони
    for i, линия in enumerate(ЛИНИИ):
        до = до_ломаной(p[:, :2] + 0.0018 * np.stack([шум(p, 0.009, 90 + i) - 0.5, шум(p, 0.009, 95 + i) - 0.5], 1), линия)
        чернит = np.where(низ, np.maximum(чернит, черта(до, 0.00095) * (0.62 if i < 3 else 0.36)), чернит)
    # тыл: синева жил, волоски
    for жила in ЖИЛЫ:
        кожа = меж(кожа, к("#8f8a8c"), np.exp(-(до_ломаной(p[:, :2], жила) / 0.0015) ** 2) * тыл * на_ладони * 0.30)
    волос = np.zeros(len(p))
    for a, b in волоски(левая):
        рядом = (p[:, 2] > 0.002) & (np.abs(p[:, 0] - a[0]) < 0.009) & (np.abs(p[:, 1] - a[1]) < 0.009)
        if рядом.any():
            волос[рядом] = np.maximum(волос[рядом], черта(до_ломаной(p[рядом][:, :2], (a, b)), 0.00026))
    кожа = меж(кожа, к("#5b4030"), волос * 0.34)
    кожа = меж(кожа, к("#6e3a2c"), чернит * 0.72)
    дно = p[:, 1] < МАНЖЕТА + 0.0012
    return np.clip(np.where(дно[:, None], к("#5c3a2e"), кожа), 0, 1)


def затенено(p, n):
    """Темнее там, где вокруг тесно: между пальцами, у перепонки."""
    а = np.ones(len(p))
    for h, k in ((0.003, 0.9), (0.007, 0.7), (0.013, 0.45)):
        d = поле(p + n * h)
        а -= k * np.clip((h - d) / h, 0, 1) * 0.5
    внутри = поле(p) < -0.0010   # донышко: в тон кожи, иначе запястье кончалось тёмным срезом
    return np.where(внутри, 0.92, np.clip(а, 0.35, 1.0))


# ---------------------------------------------------------------- сборка

ДНО_ГДЕ, ДНО_ТОЧЕК = -0.364, 40  # где донышко — в основании ладони: у самого сгиба оно вылезало из согнутого запястья

def уйти(vec):
    return tuple(float(x) for x in vec)


def донышко():
    """Диск поперёк запястья: в мини-играх конец его тает, и без диска в руку видно насквозь."""
    y, ц = МАНЖЕТА * ДНО_ГДЕ, np.array([0.0005, 0.0, 0.0005])
    ц[1] = y
    верш = [ц]
    for k in range(ДНО_ТОЧЕК):
        у = 2 * math.pi * k / ДНО_ТОЧЕК
        куда_ = np.array([math.cos(у), 0.0, math.sin(у)])
        r = np.arange(0.004, 0.05, 0.0002)
        f = поле(ц + куда_ * r[:, None])
        верш.append(ц + куда_ * (r[np.argmax(f > -0.0009)]))
    # лицом — к локтю
    грани = [(0, 1 + k, 1 + (k + 1) % ДНО_ТОЧЕК) for k in range(ДНО_ТОЧЕК)]
    a, b, c = (верш[i] for i in грани[0])
    if np.cross(b - a, c - a)[1] > 0:
        грани = [г[::-1] for г in грани]
    return верш, грани


def внахлёст(me, N=2048):
    """Грани, лежащие в развёртке на других: меньшая из двух."""
    uv = np.empty(len(me.loops) * 2)
    me.uv_layers.active.data.foreach_get("uv", uv)
    uv = uv.reshape(-1, 2)
    uv = (uv - uv.min(0)) / (uv.max(0) - uv.min(0)).max() * (N - 4) + 2
    me.calc_loop_triangles()
    чья, счёт = -np.ones((N, N), int), {}
    тр = [(т.polygon_index, uv[list(т.loops)]) for т in me.loop_triangles]
    плошадь = lambda q: abs((q[1] - q[0])[0] * (q[2] - q[0])[1] - (q[1] - q[0])[1] * (q[2] - q[0])[0])
    for г, q in sorted(тр, key=lambda x: -плошадь(x[1])):
        D = (q[1][0] - q[0][0]) * (q[2][1] - q[0][1]) - (q[2][0] - q[0][0]) * (q[1][1] - q[0][1])
        if abs(D) < 1e-9:
            continue
        (x0, y0), (x1, y1) = np.floor(q.min(0)).astype(int), np.ceil(q.max(0)).astype(int)
        X, Y = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
        w1 = ((X - q[0][0]) * (q[2][1] - q[0][1]) - (q[2][0] - q[0][0]) * (Y - q[0][1])) / D
        w2 = ((q[1][0] - q[0][0]) * (Y - q[0][1]) - (X - q[0][0]) * (q[1][1] - q[0][1])) / D
        м = (w1 > 0.02) & (w2 > 0.02) & (w1 + w2 < 0.98)
        iy, ix = Y[м].astype(int), X[м].astype(int)
        занято = (чья[iy, ix] >= 0) & (чья[iy, ix] != г)
        if занято.sum() >= 2:
            счёт[г] = int(занято.sum())
        чья[iy[~занято], ix[~занято]] = г
    return set(счёт)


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
        p = p - наклон(p) * поле(p)[:, None] * 0.9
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
    # складка (перепонка большого) ложится в развёртке сама на себя, и на ней сидел бледный лоскут:
    # такие грани — своим островом
    for _ in range(3):
        bpy.ops.object.mode_set(mode="OBJECT")
        лишние = внахлёст(о.data)
        print("[кисть] внахлёст граней:", len(лишние))
        for г in о.data.polygons:
            г.select = г.index in лишние
        bpy.ops.object.mode_set(mode="EDIT")
        if not лишние:
            break
        bpy.ops.uv.smart_project(angle_limit=math.radians(35), island_margin=0.006, area_weight=0.6)
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.uv.select_all(action="SELECT")
        bpy.ops.uv.average_islands_scale()
        bpy.ops.uv.pack_islands(rotate=True, margin=0.008)
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.pack_islands(rotate=True, margin=0.008)
    bpy.ops.object.mode_set(mode="OBJECT")
    me = о.data
    # острова вылезали за край картинки, и на большом пальце лежали чужие пятна
    uv = np.empty(len(me.loops) * 2)
    me.uv_layers.active.data.foreach_get("uv", uv)
    uv = uv.reshape(-1, 2)
    uv = 0.008 + (uv - uv.min(0)) / (uv.max(0) - uv.min(0)).max() * 0.984
    me.uv_layers.active.data.foreach_set("uv", uv.ravel())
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
    # крупные грани — последними: складка между пальцев ложится в развёртке на соседний, пятно — под него
    a, b, c = uv[петли[:, 0]], uv[петли[:, 1]], uv[петли[:, 2]]
    порядок = np.argsort(np.abs((b - a)[:, 0] * (c - a)[:, 1] - (b - a)[:, 1] * (c - a)[:, 0]), kind="stable")
    for л, в in zip(петли[порядок], вершины[порядок]):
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
    ц = np.concatenate([цвет(x, левая) * затенено(x, y)[:, None] ** np.array([0.72, 1.10, 1.18]) for x, y in zip(np.array_split(P, 12), np.array_split(Нн, 12))])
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
