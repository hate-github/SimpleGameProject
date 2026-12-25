"""Ковёр автора — чётко (F2 26.12, № 16: «улучши качество текстуры ковра»). У его модели картинка 237 × 148 точек:
во весь экран сценки она размыта. Узор остаётся его: четверти сложены друг на друга (он симметричный — так уходит
грязь сжатия), цвета сведены к дюжине мотков шерсти, края выпрямлены, и поверх — узелки ворса рядами.

    python ковёр_чётче.py [лист.png]     # с листом — только показать «было — стало»

Пишет `модели/сценки/ковёр_чёткий.jpg` (для `прибить_кодом.py`) и вшивает её же в `модели/мебель/rug.glb` — ковёр
над кроватью и в сценке один. Прежняя картинка — в `референсы/текстуры/набор_свободный/было/мебель__rug.png`.
"""
import io, os, sys
import numpy as np
from PIL import Image, ImageFilter
from фототекстуры import прочесть, записать, НАБОР, МОДЕЛИ

GLB = os.path.join(МОДЕЛИ, "мебель", "rug.glb")
ЗАПАС = os.path.join(НАБОР, "было", "мебель__rug.png")
РОВНО = 8                                   # точек новой картинки на точку прежней
УЗЕЛ = 4                                    # узелок ворса, точек


def картинка(j, bin_, имя):
    м = next(м for м in j["materials"] if м["name"] == имя)
    i = j["textures"][м["pbrMetallicRoughness"]["baseColorTexture"]["index"]]["source"]
    v = j["bufferViews"][j["images"][i]["bufferView"]]
    о = v.get("byteOffset", 0)
    return i, Image.open(io.BytesIO(bin_[о:о + v["byteLength"]])).convert("RGB")


# мотки шерсти — цвета его же ковра (пипеткой по чистым местам)
ШЕРСТЬ = np.array([(158, 8, 22), (88, 14, 26), (54, 18, 28), (28, 26, 42), (24, 58, 72), (96, 62, 44), (188, 124, 72),
                   (222, 176, 122), (236, 228, 208), (156, 184, 182), (66, 98, 84), (188, 112, 122)]) / 255


def шкала(a):
    """Оттенок весит больше света: иначе охра и бирюза уходят в серое."""
    л = a @ np.array([.30, .59, .11])
    return np.stack([л, 1.9 * (a[..., 0] - л), 2.3 * (a[..., 2] - л)], -1)


def сделать(было):
    a = np.asarray(было, float) / 255
    a = (a + a[:, ::-1] + a[::-1] + a[::-1, ::-1]) / 4                 # узор симметричный — шум уходит
    в, ш = a.shape[0] * РОВНО // УЗЕЛ, a.shape[1] * РОВНО // УЗЕЛ       # поле в узелках
    м = Image.fromarray((a * 255).astype("uint8")).resize((ш, в), Image.BICUBIC)
    м = м.filter(ImageFilter.UnsharpMask(3, 130, 0))
    b, ц = шкала(np.asarray(м, float) / 255), ШЕРСТЬ
    чей = ((b[:, :, None] - шкала(ц)[None, None]) ** 2).sum(3).argmin(2)
    # одиночный узелок чужого цвета — огрех сжатия, а не узор: берёт цвет соседей
    for _ in range(3):
        голоса = np.zeros((len(ц), в, ш))
        for dy in (-1, 0, 1):
            for dx in (-1, 0, 1):
                с = np.roll(чей, (dy, dx), (0, 1))
                for к in range(len(ц)):
                    голоса[к] += (с == к) * (1.6 if dx == dy == 0 else 1.0)
        чей = голоса.argmax(0)
    г = np.random.default_rng(11)
    нить = ц[чей] * (1 + 0.075 * г.standard_normal((в, ш, 1))) * (1 + 0.035 * г.standard_normal((в, 1, 1)))   # ряд от ряда
    т = нить.repeat(УЗЕЛ, 0).repeat(УЗЕЛ, 1)
    y, x = np.mgrid[0:в * УЗЕЛ, 0:ш * УЗЕЛ].astype(float)
    через = (y // УЗЕЛ).astype(int) % 2 * УЗЕЛ / 2                      # ряды — вперевязку
    u, v = ((x + через) % УЗЕЛ + 0.5) / УЗЕЛ - 0.5, (y % УЗЕЛ + 0.5) / УЗЕЛ - 0.5
    ворс = 1.09 - 0.62 * (u ** 2 + 1.3 * v ** 2) - 0.12 * v
    return Image.fromarray((np.clip(т * ворс[..., None], 0, 1) * 255).astype("uint8"))


if __name__ == "__main__":
    j, bin_ = прочесть(GLB)
    i, сейчас = картинка(j, bin_, "rug")
    if not os.path.exists(ЗАПАС):
        os.makedirs(os.path.dirname(ЗАПАС), exist_ok=True)
        сейчас.save(ЗАПАС)
    было = Image.open(ЗАПАС).convert("RGB")
    стало = сделать(было)
    if len(sys.argv) > 1:
        л = Image.new("RGB", (1500, 1000))
        л.paste(было.resize((740, 462), Image.BILINEAR), (0, 0))
        л.paste(стало.resize((740, 462), Image.LANCZOS), (750, 0))
        л.paste(было.crop((0, 0, 100, 65)).resize((740, 481), Image.BILINEAR), (0, 480))
        л.paste(стало.crop((0, 0, 800, 520)).resize((740, 481), Image.LANCZOS), (750, 480))
        л.save(sys.argv[1])
        sys.exit()
    о = io.BytesIO()
    стало.save(о, "JPEG", quality=90, subsampling=0)
    открыть = os.path.join(МОДЕЛИ, "сценки", "ковёр_чёткий.jpg")
    open(открыть, "wb").write(о.getvalue())
    куда, новое = j["images"][i]["bufferView"], b""
    for n, v in enumerate(j["bufferViews"]):
        с = v.get("byteOffset", 0)
        б = о.getvalue() if n == куда else bin_[с:с + v["byteLength"]]
        новое += b"\0" * (-len(новое) % 4)
        v["byteOffset"], v["byteLength"] = len(новое), len(б)
        новое += б
    j["images"][i]["mimeType"], j["buffers"][0]["byteLength"] = "image/jpeg", len(новое)
    записать(GLB, j, новое)
    print("ковёр", было.size, "→", стало.size, len(о.getvalue()) // 1024, "КБ")
