"""Ссадины на кисти героя (25.12.2026): маска поверх кожи — R костяшки, G порез на указательном,
B царапины по тылу. Каждый пиксель развёртки — точка поверхности в покое, рисуется в миллиметрах.

    python -X utf8 конвейер/ссадины.py [папка]     # по умолчанию Дом.Годот/модели/руки

Читает готовые Hand.glb и HandL.glb: сменилась кисть (`кисть_кодом.py`) — прогнать снова.
Оси GLB: пальцы — к −Z, тыл — +Y. Имена картинок латиницей."""
import io, json, os, struct, sys
import numpy as np
from PIL import Image

ПАПКА = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Дом.Годот", "модели", "руки")
N = 1024


def читать(путь):
    b = open(путь, "rb").read()
    n = struct.unpack_from("<I", b, 12)[0]
    j, начало = json.loads(b[20:20 + n]), 20 + n + 8
    ТИП = {5126: ("<f4", 4), 5123: ("<u2", 2), 5125: ("<u4", 4), 5121: ("u1", 1)}
    ШИРИНА = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT4": 16}

    def взять(i):
        а = j["accessors"][i]
        в = j["bufferViews"][а["bufferView"]]
        т, байт = ТИП[а["componentType"]]
        к = ШИРИНА[а["type"]]
        с = начало + в.get("byteOffset", 0) + а.get("byteOffset", 0)
        return np.frombuffer(b, т, а["count"] * к, с).reshape(-1, к)

    п = j["meshes"][0]["primitives"][0]
    к = j["skins"][0]
    обратно = взять(к["inverseBindMatrices"]).reshape(-1, 4, 4).transpose(0, 2, 1)
    суставы = {j["nodes"][у]["name"]: np.linalg.inv(м)[:3, 3] for у, м in zip(к["joints"], обратно)}
    return взять(п["attributes"]["POSITION"]), взять(п["attributes"]["NORMAL"]), взять(п["attributes"]["TEXCOORD_0"]), взять(п["indices"]).ravel().reshape(-1, 3), суставы


def точки(p, n, uv, грани):
    """Пиксель → точка и нормаль (NaN — мимо развёртки)."""
    где, куда = np.full((N, N, 3), np.nan), np.zeros((N, N, 3))
    u = uv * N
    for г in грани:
        a, b, c = u[г]
        D = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
        if abs(D) < 1e-9:
            continue
        x0, y0 = np.maximum(np.floor(np.minimum(np.minimum(a, b), c) - 1).astype(int), 0)
        x1, y1 = np.minimum(np.ceil(np.maximum(np.maximum(a, b), c) + 1).astype(int), N - 1)
        X, Y = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
        w1 = ((X - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (Y - a[1])) / D
        w2 = ((b[0] - a[0]) * (Y - a[1]) - (X - a[0]) * (b[1] - a[1])) / D
        w = np.stack([1 - w1 - w2, w1, w2], -1)
        м = (w > -0.15).all(-1)
        iy, ix = Y[м].astype(int), X[м].astype(int)
        где[iy, ix], куда[iy, ix] = w[м] @ p[г], w[м] @ n[г]
    return где, куда


def шум(q, зерно):
    """Гладкий шум по двум координатам (мм)."""
    г = np.random.default_rng(зерно).random((64, 64))
    i = np.floor(q).astype(int)
    f = q - i
    f = f * f * (3 - 2 * f)
    а = lambda dx, dy: г[(i[..., 0] + dx) % 64, (i[..., 1] + dy) % 64]
    return (а(0, 0) * (1 - f[..., 0]) + а(1, 0) * f[..., 0]) * (1 - f[..., 1]) + (а(0, 1) * (1 - f[..., 0]) + а(1, 1) * f[..., 0]) * f[..., 1]


def мягко(а, б, x):
    т = np.clip((x - а) / (б - а), 0, 1)
    return т * т * (3 - 2 * т)


def черта(q, a, b, полширины, зерно):
    """Царапина от a к b (мм): к концам тоньше, местами пропадает."""
    a, b = np.array(a, float), np.array(b, float)
    д = b - a
    t = np.clip(((q - a) @ д) / (д @ д), 0, 1)
    волна = (шум(q * 0.35, зерно) - 0.5) * 1.6
    до = np.linalg.norm(q - a - t[..., None] * д, axis=-1) + волна * 0.35
    w = полширины * np.sin(np.pi * np.clip(t * 0.94 + 0.03, 0, 1)) ** 0.5
    рвано = мягко(0.22, 0.42, шум(q * 0.9 + 7, зерно + 1))
    return (1 - мягко(w * 0.55, w * 1.25, до)) * (0.35 + 0.65 * рвано) + 0.28 * (1 - мягко(w, w * 4.0, до))


def маска(P, Н, с, левая):
    к_большому = -1.0 if (с["Thumb1"][0] < с["Middle1"][0]) else 1.0
    def плоско(центр):
        """Мм от центра: вправо — к большому, вперёд — к пальцам; высота — отдельно."""
        d = (P - центр) * 1000
        return np.stack([d[..., 0] * к_большому, -d[..., 2]], -1), d[..., 1]
    тыл = мягко(0.15, 0.45, Н[..., 1])
    # костяшки: содрана кожа на двух первых
    R = np.zeros(P.shape[:2])
    for имя, сила, зерно in (("Index1", 1.0, 3), ("Middle1", 0.85, 11)):
        q, _ = плоско(с[имя])
        q = q - np.array([0.0, 1.0])
        r = np.sqrt((q[..., 0] / 6.6) ** 2 + (q[..., 1] / 5.2) ** 2) + (шум(q * 0.5, зерно) - 0.5) * 0.9
        пятно = 1 - мягко(0.45, 1.0, r)
        полосы = 0.45 + 0.55 * мягко(0.35, 0.6, шум(np.stack([q[..., 0] * 1.5 + q[..., 1] * 0.5, q[..., 1] * 0.22], -1), зерно + 5))
        R = np.maximum(R, сила * (пятно * полосы + 0.25 * (1 - мягко(0.7, 1.7, r))) * тыл)
    # порез: поперёк указательного у среднего сустава, со стороны большого
    q, _ = плоско(с["Index2"])
    q = q + np.array([0.0, 6.0])
    бок = мягко(-0.35, 0.1, Н[..., 1] + 0.6 * Н[..., 0] * к_большому)
    G = черта(q, (9.5, -2.6), (-6.0, 2.4), 1.15, 21) * бок * (np.abs(q[..., 1]) < 12)
    # тыл: три царапины к запястью
    q, _ = плоско((с["Index1"] + с["Middle1"]) / 2)
    B = np.zeros(P.shape[:2])
    for i, (a, b, w) in enumerate((((6, -14), (-3, -40), 0.85), ((11, -17), (3, -45), 1.05), ((15, -23), (9, -42), 0.7))):
        B = np.maximum(B, черта(q, a, b, w, 31 + i))
    return np.clip(np.stack([R, G, B * тыл], -1), 0, 1)


for имя, левая in (("Hand", False), ("HandL", True)):
    p, n, uv, грани, с = читать(os.path.join(ПАПКА, имя + ".glb"))
    P, Н = точки(p, n, uv, грани)
    есть = ~np.isnan(P[..., 0])
    м = маска(np.nan_to_num(P, nan=9.0), Н / np.maximum(np.linalg.norm(Н, axis=-1, keepdims=True), 1e-9), с, левая)
    м[~есть] = 0
    путь = os.path.join(ПАПКА, имя + "_scrapes.png")
    Image.fromarray((м * 255).astype(np.uint8)).save(путь, optimize=True)
    print(имя, "покрыто", [round(float((м[..., i] > 0.3).mean() * 100), 3) for i in range(3)], "%, КБ", os.path.getsize(путь) // 1024)
