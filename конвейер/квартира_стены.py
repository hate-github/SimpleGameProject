# Вещи на стенах своей квартиры (план ночи 02.12.2026, блок 1): ковёр над
# кроватью и циферблат ходиков. Рисуются с нуля, своим зерном — картинки
# каждый раз одни и те же; в мире их вешает `Мир.Стены.cs`.
#
#   Дом.Годот/модели/квартира/ковёр.jpg       — 2.0 × 1.4 м, бордовое поле,
#                                               кайма, медальон, ромбы; потёртый
#   Дом.Годот/модели/квартира/циферблат.png   — кремовый, цифры 1–12, «ходики»
#   Дом.Годот/модели/квартира/силуэт.png      — человек в окне против света (блок 4):
#                                               голова и плечи, края мягкие, как сквозь стекло
#   Дом.Годот/модели/квартира/фото.jpg        — фотография в рамке (блок 74): двое на даче,
#                                               выцветшая сепия, лиц не разобрать
#
# Ковёр — не копия какого-то настоящего: узор собран из простых геометрических
# мотивов (ромб, крест, ступенчатая кайма), какие были у фабричных ковров
# повсюду, — без рисунка конкретной фабрики.
#
# Запуск: python конвейер/квартира_стены.py [лист.png]   (лист — для просмотра)

import os, sys, math
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ЗДЕСЬ = os.path.dirname(os.path.abspath(__file__))
ПАПКА = os.path.join(ЗДЕСЬ, '..', 'Дом.Годот', 'модели', 'квартира')
ШРИФТ = 'C:/Windows/Fonts/bahnschrift.ttf'
rng = np.random.default_rng(212)

БОРДО = (118, 24, 30)
БОРДО_ТЕМНО = (78, 14, 22)
КРАСНЫЙ = (164, 40, 36)
ЧЁРНЫЙ = (30, 20, 22)
БЕЖ = (214, 186, 140)
ОХРА = (196, 142, 62)
СИНИЙ = (40, 52, 88)
ЗЕЛЁНЫЙ = (52, 82, 62)


def ковёр():
    Ш, В = 1000, 700                      # 2.0 × 1.4 м, 5 точек на сантиметр
    im = Image.new('RGB', (Ш, В), БОРДО)
    d = ImageDraw.Draw(im)

    def ромб(cx, cy, rx, ry, цвет, контур=None, w=0):
        d.polygon([(cx, cy - ry), (cx + rx, cy), (cx, cy + ry), (cx - rx, cy)], fill=цвет,
                  outline=контур, width=w)

    # ---- поле: сетка мелких крестов ----
    for y in range(100, В - 90, 44):
        for x in range(100, Ш - 90, 44):
            if (x // 44 + y // 44) % 2:
                d.rectangle([x - 3, y - 9, x + 3, y + 9], fill=БОРДО_ТЕМНО)
                d.rectangle([x - 9, y - 3, x + 9, y + 3], fill=БОРДО_ТЕМНО)
            else:
                ромб(x, y, 5, 5, КРАСНЫЙ)

    # ---- медальон посередине: вложенные ромбы со ступенями ----
    cx, cy = Ш / 2, В / 2
    for r, цвет in ((250, ЧЁРНЫЙ), (238, БЕЖ), (222, СИНИЙ), (200, БОРДО_ТЕМНО),
                    (170, ОХРА), (150, КРАСНЫЙ), (112, БЕЖ), (96, СИНИЙ), (60, ОХРА), (34, БОРДО_ТЕМНО)):
        ромб(cx, cy, r * 1.35, r, цвет)
    # лепестки-кресты в медальоне
    for ang in range(4):
        a = ang * math.pi / 2
        x = cx + math.cos(a) * 135 * 1.35
        y = cy + math.sin(a) * 135
        ромб(x, y, 18, 18, БЕЖ)
        ромб(x, y, 8, 8, ЧЁРНЫЙ)
    # уголки поля — четверть медальона
    for (x, y) in ((78, 78), (Ш - 79, 78), (78, В - 79), (Ш - 79, В - 79)):
        for r, цвет in ((120, ЧЁРНЫЙ), (108, ОХРА), (86, СИНИЙ), (60, БОРДО_ТЕМНО), (34, БЕЖ)):
            ромб(x, y, r * 1.35, r, цвет)
    # ---- каймы поверх поля: внешняя тёмная, бежевая, бордо с ромбами, бежевая ----
    d.rectangle([0, 0, Ш - 1, В - 1], outline=ЧЁРНЫЙ, width=14)
    d.rectangle([14, 14, Ш - 15, В - 15], outline=БЕЖ, width=10)
    d.rectangle([24, 24, Ш - 25, В - 25], outline=БОРДО_ТЕМНО, width=46)
    # бегущие ромбы по кайме
    шаг = 36
    for x in range(40, Ш - 40, шаг):
        for y in (46, В - 46):
            ромб(x + шаг / 2, y, 14, 14, ОХРА)
            ромб(x + шаг / 2, y, 6, 6, СИНИЙ)
    for y in range(40, В - 40, шаг):
        for x in (46, Ш - 46):
            ромб(x, y + шаг / 2, 14, 14, ОХРА)
            ромб(x, y + шаг / 2, 6, 6, СИНИЙ)
    d.rectangle([70, 70, Ш - 71, В - 71], outline=БЕЖ, width=8)

    # ---- ворс: шум, потёртость посередине снизу (садились, прислонялись) ----
    a = np.asarray(im).astype(np.float32)
    шум = rng.normal(0, 9, (В, Ш, 1))
    a += шум
    yy, xx = np.mgrid[0:В, 0:Ш]
    потёрто = np.exp(-(((xx - Ш * 0.45) / (Ш * 0.3)) ** 2 + ((yy - В * 0.8) / (В * 0.25)) ** 2))
    a = a * (1 - 0.22 * потёрто[..., None]) + 60 * 0.22 * потёрто[..., None]
    # пыль сверху — чуть светлее и серее
    пыль = np.clip(1 - yy / (В * 0.25), 0, 1)[..., None] * 0.12
    a = a * (1 - пыль) + 150 * пыль
    im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
    return im.filter(ImageFilter.GaussianBlur(0.6))


def циферблат():
    Р = 512
    im = Image.new('RGBA', (Р, Р), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    c = Р / 2
    d.ellipse([4, 4, Р - 5, Р - 5], fill=(232, 220, 190, 255), outline=(60, 44, 30, 255), width=10)
    d.ellipse([40, 40, Р - 41, Р - 41], outline=(90, 70, 50, 255), width=3)
    f = ImageFont.truetype(ШРИФТ, 58)
    f.set_variation_by_name('Bold')
    for ч in range(1, 13):
        a = math.radians(ч * 30 - 90)
        x, y = c + math.cos(a) * 178, c + math.sin(a) * 178
        d.text((x, y), str(ч), font=f, fill=(40, 30, 26, 255), anchor='mm')
    for м in range(60):
        a = math.radians(м * 6 - 90)
        r0 = 222 if м % 5 else 212
        d.line([(c + math.cos(a) * r0, c + math.sin(a) * r0),
                (c + math.cos(a) * 234, c + math.sin(a) * 234)], fill=(50, 38, 30, 255), width=3 if м % 5 else 6)
    # надпись и цветочек, как на ходиках
    f2 = ImageFont.truetype(ШРИФТ, 30)
    d.text((c, c + 92), 'ХОДИКИ', font=f2, fill=(120, 40, 34, 255), anchor='mm')
    for k in range(5):
        a = math.radians(k * 72 - 90)
        d.ellipse([c + math.cos(a) * 26 - 16, c - 70 + math.sin(a) * 26 - 16,
                   c + math.cos(a) * 26 + 16, c - 70 + math.sin(a) * 26 + 16], fill=(180, 50, 50, 255))
    d.ellipse([c - 12, c - 82, c + 12, c - 58], fill=(220, 170, 60, 255))
    # пожелтело
    a = np.asarray(im).astype(np.float32)
    a[..., :3] += rng.normal(0, 5, (Р, Р, 1))
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), 'RGBA')


def силуэт():
    Ш, В = 256, 384                        # окно 1.0 × 1.5 м: от подоконника почти до верха
    im = Image.new('L', (Ш, В), 0)
    d = ImageDraw.Draw(im)
    c = Ш / 2
    # голова, шея, плечи и грудь — человек стоит у окна, смотрит во двор
    d.ellipse([c - 34, 70, c + 34, 158], fill=255)
    d.rectangle([c - 16, 145, c + 16, 185], fill=255)
    d.polygon([(c - 18, 172), (c + 18, 172), (c + 96, 214), (c + 112, 260), (c + 118, В),
               (c - 118, В), (c - 112, 260), (c - 96, 214)], fill=255)
    im = im.filter(ImageFilter.GaussianBlur(5))
    a = np.asarray(im).astype(np.float32) / 255.0 * 0.92
    rgba = np.zeros((В, Ш, 4), np.uint8)
    rgba[..., 0] = 18
    rgba[..., 1] = 14
    rgba[..., 2] = 12
    rgba[..., 3] = (a * 255).astype(np.uint8)
    return Image.fromarray(rgba, 'RGBA')


def фото():
    # своё зерно: прочие картинки не сдвигаются
    р = np.random.default_rng(7402)
    Ш, В = 192, 240
    y = np.linspace(0, 1, В)[:, None]
    x = np.linspace(0, 1, Ш)[None, :]
    # небо светлее, земля — трава и забор дачи темнее
    фон = np.where(y < 0.55, 0.78 - 0.1 * y, 0.5 - 0.15 * (y - 0.55))
    фон = фон + 0.04 * np.sin(x * 40) * (y > 0.55) * (y < 0.62)       # штакетник
    a = np.repeat(фон[..., None], 3, axis=2) * np.ones((В, Ш, 3))
    im = Image.fromarray((a * 255).astype(np.uint8), 'RGB')
    d = ImageDraw.Draw(im)
    # двое рядом: он выше, она ниже, обнялись — силуэты без лиц
    for cx, верх, w in ((78, 70, 30), (118, 86, 26)):
        d.ellipse([cx - w * 0.55, верх, cx + w * 0.55, верх + w * 1.25], fill=(70, 60, 52))
        d.polygon([(cx - w * 0.4, верх + w * 1.1), (cx + w * 0.4, верх + w * 1.1), (cx + w * 1.2, верх + w * 2.4),
                   (cx + w * 1.3, В), (cx - w * 1.3, В), (cx - w * 1.2, верх + w * 2.4)], fill=(92, 78, 66))
    im = im.filter(ImageFilter.GaussianBlur(2.2))
    a = np.asarray(im).astype(np.float32)
    # сепия и выцветание к краям, зерно
    серый = a.mean(axis=2, keepdims=True)
    сепия = серый * np.array([1.07, 0.93, 0.74])[None, None, :]
    края = np.minimum(1, np.minimum(np.minimum(x, 1 - x), np.minimum(y, 1 - y)) * 6)[..., None]
    сепия = сепия * (0.75 + 0.25 * края) + 40 * (1 - края)
    сепия += р.normal(0, 6, (В, Ш, 1))
    im = Image.fromarray(np.clip(сепия, 0, 255).astype(np.uint8), 'RGB')
    # белое поле фотобумаги
    рамка = Image.new('RGB', (Ш + 24, В + 24), (226, 218, 198))
    рамка.paste(im, (12, 12))
    return рамка


def main():
    os.makedirs(ПАПКА, exist_ok=True)
    к = ковёр()
    к.save(os.path.join(ПАПКА, 'ковёр.jpg'), quality=88)
    ц = циферблат()
    ц.save(os.path.join(ПАПКА, 'циферблат.png'))
    силуэт().save(os.path.join(ПАПКА, 'силуэт.png'))
    фото().save(os.path.join(ПАПКА, 'фото.jpg'), quality=85)
    print('ковёр.jpg', к.size, 'циферблат.png', ц.size)
    if len(sys.argv) > 1:
        лист = Image.new('RGB', (к.width + ц.width + 20, max(к.height, ц.height)), (40, 40, 40))
        лист.paste(к, (0, 0))
        лист.paste(ц, (к.width + 20, 0), ц)
        лист.save(sys.argv[1])


if __name__ == '__main__':
    main()
