# Причёски и платок соседок (24.12.2026). Модель человека у игры одна, мужская,
# и женщина отличалась только чертами лица тушью: в споре у консервов стояли двое
# мужиков. Тело прежнее, а на кость головы садится одно из четырёх:
#   HairBob — до подбородка, HairLong — до плеч, HairBun — собраны в пучок,
#   Headscarf — платок, концы под подбородком (на улице у старших, вместо шапки).
# Кому что — `Дом.Экран/Причёска.cs`, ставит `Дом.Годот/Сосед3D.Причёска.cs`.
#
#   blender -b --factory-startup -P причёски_кодом.py -- <куда> [--вид <снимок.png>]
#
# Уговор: начало координат — кость головы (mixamorig_Head: основание черепа), вверх —
# темя, лицом к виду Front (−Y Blender, +Z Godot); размеры — файла тела (голова 0.158
# поперёк, темя на 0.218, шапка 0.194 поперёк): во столько же раз, во сколько тело,
# растит их игра. Шапка сидит на голове вплотную, и волосы сквозь неё лезли клочьями:
# под шапку — свой вариант (…Hat), без темени, от края шапки вниз.
import bpy
import math
import random
import sys

ИМЕНА = ("HairBob", "HairLong", "HairBun", "HairBobHat", "HairLongHat", "HairBunHat", "Headscarf")
КРУГ, РЯДОВ = 36, 12
ЦЕНТР_Y, ВВЕРХ = 0.122, 0.103


def ступень(a, b, x):
    т = max(0.0, min(1.0, (x - a) / (b - a)))
    return т * т * (3 - 2 * т)


ПОД_ШАПКОЙ = 0.112             # край шапки в файле тела — 0.089…0.12


def оболочка(имя, радиус, край, пряди, зерно, под_шапку=False):
    """Купол по голове и дальше вниз до края: радиус(у, выше), край(у) — высота
    нижнего края; у — угол от лица, 0…pi. Пряди — волна по радиусу."""
    сл = random.Random(зерно)
    фазы = [сл.uniform(-1, 1) for _ in range(КРУГ)]
    верш, грани = [], []
    for i in range(РЯДОВ + 1):
        for j in range(КРУГ):
            ф = 2 * math.pi * j / КРУГ
            у = abs(math.atan2(math.sin(ф), math.cos(ф)))
            низ = край(у) + 0.004 * фазы[j] * (1 if пряди else 0)
            верх = ПОД_ШАПКОЙ if под_шапку else ЦЕНТР_Y + ВВЕРХ
            низ = min(низ, верх)          # лоб под шапкой: волос там нет
            # ряды гуще у темени: косинусом
            z = верх - (верх - низ) * (i / РЯДОВ if под_шапку else 1 - math.cos(math.pi / 2 * i / РЯДОВ))
            if z > ЦЕНТР_Y:
                доля = math.sqrt(max(0.0, 1 - ((z - ЦЕНТР_Y) / ВВЕРХ) ** 2))
            else:
                доля = 1.0
            r = радиус(у, z) * доля
            if пряди:
                r *= 1 + 0.018 * фазы[j] * min(1.0, доля * 1.3) + (0.012 if j % 2 else -0.012) * доля
            верш.append((math.sin(ф) * r, -math.cos(ф) * r * 1.02, z))
    for i in range(РЯДОВ):
        for j in range(КРУГ):
            к = (j + 1) % КРУГ
            а, б, в, г = i * КРУГ + j, i * КРУГ + к, (i + 1) * КРУГ + к, (i + 1) * КРУГ + j
            if под_шапку and верш[а][2] - верш[г][2] < 1e-5 and верш[б][2] - верш[в][2] < 1e-5:
                continue
            грани.append((а, г, в, б) if i or под_шапку else (г, в, б))
    сетка = bpy.data.meshes.new(имя)
    сетка.from_pydata(верш, [], грани)
    сетка.update()
    return сетка


def шар(где, r, сжать=(1, 1, 1), n=12, m=8):
    верш = [(где[0], где[1], где[2] + r * сжать[2])]
    for i in range(1, m):
        a = math.pi * i / m
        for j in range(n):
            b = 2 * math.pi * j / n
            верш.append((где[0] + r * сжать[0] * math.sin(a) * math.cos(b),
                         где[1] + r * сжать[1] * math.sin(a) * math.sin(b), где[2] + r * сжать[2] * math.cos(a)))
    верш.append((где[0], где[1], где[2] - r * сжать[2]))
    грани = [(0, 1 + j, 1 + (j + 1) % n) for j in range(n)]
    for i in range(m - 2):
        for j in range(n):
            a, b = 1 + i * n + j, 1 + i * n + (j + 1) % n
            грани.append((a, a + n, b + n, b))
    последняя, ряд = len(верш) - 1, 1 + (m - 2) * n
    грани += [(ряд + j, последняя, ряд + (j + 1) % n) for j in range(n)]
    с = bpy.data.meshes.new("шар")
    с.from_pydata(верш, [], грани)
    с.update()
    return с


def волосы(длина_бока, длина_сзади, низ_шире):
    """Открытое лицо: спереди край — по линии волос, с висков — вниз."""
    def край(у):
        лицо = ступень(math.radians(38), math.radians(66), у)
        сзади = ступень(math.radians(95), math.radians(150), у)
        return 0.186 * (1 - лицо) + (длина_бока * (1 - сзади) + длина_сзади * сзади) * лицо

    def радиус(у, z):
        вниз = max(0.0, (0.10 - z) / 0.12)
        return 0.090 + 0.004 * ступень(1.0, 2.0, у) + низ_шире * min(1.3, вниз)
    return радиус, край


def платок():
    def край(у):
        лицо = ступень(math.radians(36), math.radians(60), у)
        сзади = ступень(math.radians(110), math.radians(175), у)
        return 0.180 * (1 - лицо) + (-0.012 * (1 - сзади) - 0.075 * сзади) * лицо

    def радиус(у, z):
        вниз = max(0.0, (0.09 - z) / 0.12)
        # к подбородку сходится, на спину — ложится шире
        return 0.101 - 0.012 * вниз * (1 - ступень(1.4, 2.4, у)) + 0.030 * min(1.4, вниз) * ступень(1.8, 2.8, у)
    return радиус, край


def построить():
    готово = {}
    for имя in ИМЕНА:
        шапка = имя.endswith("Hat")
        if имя == "Headscarf":
            части = [оболочка(имя, *платок(), False, 5)]
            части.append(шар((0, -0.078, -0.012), 0.017, (1.2, 0.9, 0.9)))
            части.append(шар((0.021, -0.086, -0.040), 0.030, (0.45, 0.25, 1.0)))
            части.append(шар((-0.019, -0.087, -0.036), 0.028, (0.45, 0.25, 1.0)))
        elif имя.startswith("HairBob"):
            части = [оболочка(имя, *волосы(0.012, 0.008, 0.012), True, 1, шапка)]
        elif имя.startswith("HairLong"):
            части = [оболочка(имя, *волосы(-0.030, -0.085, 0.034), True, 2, шапка)]
        else:
            части = [оболочка(имя, *волосы(0.085, 0.045, -0.004), True, 3, шапка)]
            части.append(шар((0, 0.105 if шапка else 0.112, 0.070 if шапка else 0.150), 0.036 if шапка else 0.040, (1.0, 0.85, 0.95)))
        об = bpy.data.objects.new(имя, части[0])
        bpy.context.scene.collection.objects.link(об)
        прочие = []
        for с in части[1:]:
            о = bpy.data.objects.new("часть", с)
            bpy.context.scene.collection.objects.link(о)
            прочие.append(о)
        if прочие:
            bpy.ops.object.select_all(action="DESELECT")
            for о in прочие + [об]:
                о.select_set(True)
            bpy.context.view_layer.objects.active = об
            bpy.ops.object.join()
        for п in об.data.polygons:
            п.use_smooth = имя == "Headscarf"
        м = bpy.data.materials.new("hair")
        м.use_backface_culling = False
        об.data.materials.clear()
        об.data.materials.append(м)
        готово[имя] = об
    return готово


def главная():
    арг = sys.argv[sys.argv.index("--") + 1:]
    for о in list(bpy.data.objects):
        bpy.data.objects.remove(о)
    готово = построить()
    for имя, об in готово.items():
        bpy.ops.object.select_all(action="DESELECT")
        об.select_set(True)
        bpy.context.view_layer.objects.active = об
        bpy.ops.export_scene.gltf(filepath=арг[0] + "/" + имя + ".glb", use_selection=True, export_yup=True)


главная()
