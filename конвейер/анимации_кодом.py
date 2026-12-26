# Клипы людей кодом (вечер 10.12, автор: «сделай анимации сам»; план вечера О4).
#
# Основа — клип Mixamo со стандартным скелетом (`Idle.fbx`: дыхание, перенос
# веса): его скелет и есть скелет клипа, и загрузчик игры (`Дом.Годот.Люди`)
# берёт его так же, как любой файл Mixamo. Поверх основы:
#   · позвоночник, шея, голова — малыми поворотами в осях арматуры
#     (верх +Y, лицо +Z, левая сторона героя +X), переведёнными в оси кости;
#   · руки и ноги — целями (IK): кисть туда, куда надо (у живота, за спиной),
#     ступня — там, где стояла в основе (не скользит, когда бёдра ниже);
#   · запекание видимой позы в новое действие (`nla.bake`, visual keying),
#     цели и ограничения убираются, выгрузка — FBX только со скелетом.
#
# Клипы:
#   Calm Talking    — говорит спокойно: правая рука у живота объясняет двумя-
#                     тремя движениями, левая висит, голова кивает в такт.
#   Calm Talking 2  — руки сложены у живота, пальцы-кисти чуть ходят; одна
#                     рука раз отходит в жест; кивает.
#   (Old Man Standing с 24.12 — в `общение_кодом.py`: руки за спиной ехали к животу
#   сквозь тело, теперь стоит, сложив их спереди)
#
# Запуск без окна:
#   blender -b --factory-startup -P анимации_кодом.py -- <Idle.fbx> <куда> [имя…]
# Пишет <куда>/<имя>.fbx. Путь вывода — латиницей (Blender на кириллице
# в пути вывода спотыкается — ловушка музыки 02.12).

import bpy, sys, math, os
from mathutils import Vector, Quaternion, Matrix

арг = sys.argv[sys.argv.index('--') + 1:]
ОСНОВА, КУДА = арг[0], арг[1]
ТОЛЬКО = set(арг[2:])
os.makedirs(КУДА, exist_ok=True)

M = 623.0                  # единиц скелета клипа в метре тела (рост 1.75 м)
U = Vector((0, 1, 0))      # верх
F = Vector((0, 0, 1))      # лицо
L = Vector((1, 0, 0))      # левая сторона героя
К = 'mixamorig:'


def загрузить():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=ОСНОВА, automatic_bone_orientation=False)
    sc = bpy.context.scene
    а = next(o for o in sc.objects if o.type == 'ARMATURE')
    for o in list(sc.objects):
        if o is not а:
            bpy.data.objects.remove(o, do_unlink=True)
    return sc, а


def основа_по_кадрам(sc, а, кадров):
    """Поза основы: кость → [(кватернион, место)] по кадрам 1..кадров (по кругу основы)."""
    д = а.animation_data.action
    f0, f1 = int(д.frame_range[0]), int(д.frame_range[1])
    длина = f1 - f0
    поза = {pb.name: [] for pb in а.pose.bones}
    for i in range(кадров):
        sc.frame_set(f0 + (i % длина))
        for pb in а.pose.bones:
            # третье — поворот кости в арматуре в этой позе: через него ось арматуры
            # переводится в оси кости (покой не годится — родители повёрнуты)
            поза[pb.name].append((pb.rotation_quaternion.copy(), pb.location.copy(), pb.matrix.to_quaternion().copy()))
    return поза


def ось_кости(а, имя, ось):
    """Ось арматуры — в оси кости (покой)."""
    return (а.data.bones[К + имя].matrix_local.to_3x3().inverted() @ ось).normalized()


def записать_основу(sc, а, поза, кадров, правка):
    """Новое действие: основа плюс правка(i, имя) → [(ось арматуры, угол)], сдвиг бёдер (вектор арматуры)."""
    новое = bpy.data.actions.new('работа')
    а.animation_data.action = новое
    if hasattr(а.animation_data, 'action_slot') and новое.slots:
        а.animation_data.action_slot = новое.slots[0]
    for pb in а.pose.bones:
        pb.rotation_mode = 'QUATERNION'
    for i in range(кадров):
        for pb in а.pose.bones:
            q, loc, в_арм = поза[pb.name][i]
            имя = pb.name[len(К):] if pb.name.startswith(К) else pb.name
            повороты, сдвиг = правка(i, имя)
            for ось, угол in повороты:
                # M' = R(ось) · M, M = P · B  →  B' = (P⁻¹ R P) B, ось в осях кости — B · M⁻¹ · ось
                местная = (q @ в_арм.inverted()) @ ось
                q = Quaternion(местная.normalized(), угол) @ q
            if сдвиг is not None:
                loc = loc + а.data.bones[pb.name].matrix_local.to_3x3().inverted() @ сдвиг
            pb.rotation_quaternion = q
            pb.location = loc
            pb.keyframe_insert('rotation_quaternion', frame=i + 1)
            if имя == 'Hips':
                pb.keyframe_insert('location', frame=i + 1)
    return новое


def пустышка(а, имя):
    е = bpy.data.objects.new(имя, None)
    bpy.context.scene.collection.objects.link(е)
    е.parent = а
    е.matrix_parent_inverse = Matrix.Identity(4)
    return е


# Угол полюса IK у предплечий — по стороне (замечание автора 11.12: «человек
# выворачивает руку, локоть в неестественном положении»). Было −90° у обеих рук,
# и замер по кадрам (`klipy/zamer_ruk.py`) показал: локоть смотрел внутрь, в туловище,
# у старика — ещё и вверх. Подбор по полюсу (`klipy/polus.py`): у правой локоть
# идёт к полюсу при 180°, у левой — при 0° (у живого Idle локоть — назад и наружу).
ПОЛЮС_ПРЕДПЛЕЧЬЯ = {'RightForeArm': math.radians(180), 'LeftForeArm': 0.0}


def ik(а, кость, цель, полюс, угол_полюса, цепь=2):
    pb = а.pose.bones[К + кость]
    к = pb.constraints.new('IK')
    к.target = цель
    к.pole_target = полюс
    к.pole_angle = ПОЛЮС_ПРЕДПЛЕЧЬЯ.get(кость, угол_полюса)
    к.chain_count = цепь
    к.use_tail = True
    return к


def голова_кости(а, имя):
    return а.pose.bones[К + имя].head.copy()


def хвост_кости(а, имя):
    return а.pose.bones[К + имя].tail.copy()


def запечь(sc, а, кадров, имя):
    bpy.context.view_layer.objects.active = а
    а.select_set(True)
    bpy.ops.object.mode_set(mode='POSE')
    bpy.ops.pose.select_all(action='SELECT')
    bpy.ops.nla.bake(frame_start=1, frame_end=кадров, only_selected=False, visual_keying=True,
                     clear_constraints=True, clear_parents=False, use_current_action=False,
                     bake_types={'POSE'})
    bpy.ops.object.mode_set(mode='OBJECT')
    д = а.animation_data.action
    д.name = имя
    for o in list(sc.objects):
        if o.type == 'EMPTY':
            bpy.data.objects.remove(o, do_unlink=True)
    return д


def выгрузить(sc, а, имя, кадров):
    sc.frame_start, sc.frame_end = 1, кадров
    for o in sc.objects:
        o.select_set(o is а)
    bpy.context.view_layer.objects.active = а
    путь = os.path.join(КУДА, имя + '.fbx')
    bpy.ops.export_scene.fbx(filepath=путь, use_selection=True, object_types={'ARMATURE'},
                             add_leaf_bones=False, bake_anim=True, bake_anim_use_all_bones=True,
                             bake_anim_use_nla_strips=False, bake_anim_use_all_actions=False,
                             bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0,
                             apply_unit_scale=True, global_scale=1.0, axis_forward='-Z', axis_up='Y',
                             primary_bone_axis='Y', secondary_bone_axis='X')
    print('[клип]', путь, кадров, 'кадров')


def гладко(x):
    x = max(0.0, min(1.0, x))
    return x * x * (3 - 2 * x)


def окно(t, от, до, вход=0.5, выход=0.6):
    """0..1: поднялось к `от`+вход, держится, опустилось к `до`."""
    return гладко((t - от) / вход) * (1 - гладко((t - (до - выход)) / выход))


ФПС = 30


# ---------------------------------------------------------------- спокойно говорит

def спокойно(имя, вариант):
    sc, а = загрузить()
    sc.render.fps = ФПС
    кадров = 250                                   # круг основы — 8.33 с
    поза = основа_по_кадрам(sc, а, кадров)
    сек = кадров / ФПС
    # такты речи: кивок и жест
    if вариант == 1:
        жесты = [(0.6, 2.7), (3.4, 5.2), (6.1, 7.6)]       # правая рука объясняет
        левая = []
    else:
        жесты = [(4.3, 5.9)]                              # правая раз отходит из «сложенных»
        левая = [(1.2, 2.6)]

    def правка(i, кость):
        t = i / ФПС
        пов = []
        # кивки в такт словам — мягко, ±3°
        кив = 0.05 * math.sin(t * math.tau * 0.9) * (0.5 + 0.5 * math.sin(t * math.tau / сек))
        if кость == 'Head':
            пов.append((L, кив + 0.02))
            пов.append((U, 0.05 * math.sin(t * math.tau / сек)))
        if кость == 'Neck':
            пов.append((L, 0.5 * кив))
        if кость in ('Spine1', 'Spine2'):
            пов.append((L, 0.015 + 0.01 * math.sin(t * math.tau * 2 / сек)))
        return пов, None

    записать_основу(sc, а, поза, кадров, правка)

    # цели рук: правая кисть у живота, левая — висит (влияние 0) или тоже у живота
    бёдра = голова_кости(а, 'Hips')
    кр, кл = пустышка(а, 'кисть_п'), пустышка(а, 'кисть_л')
    пр, пл = пустышка(а, 'локоть_п'), пустышка(а, 'локоть_л')
    ик_п = ik(а, 'RightForeArm', кр, пр, math.radians(-90))
    ик_л = ik(а, 'LeftForeArm', кл, пл, math.radians(-90))
    for i in range(кадров):
        t = i / ФПС
        f = i + 1
        # правая
        w = max([окно(t, от, до) for от, до in жесты] + [0.0])
        if вариант == 2:
            w_сложены = 1.0 - w                          # сложены у живота, пока нет жеста
        else:
            w_сложены = 0.0
        у_живота_п = бёдра + U * (0.07 * M) + F * (0.2 * M) + L * (-0.04 * M)     # сложены у пояса, не у груди
        жест = бёдра + U * (0.30 * M) + F * (0.33 * M) + L * (-0.20 * M) \
            + (U * math.sin(t * math.tau * 1.1) * 0.035 + L * math.cos(t * math.tau * 0.8) * -0.03) * M
        цель_п = у_живота_п * (1 - w) + жест * w if вариант == 2 else жест
        кр.location = цель_п
        кр.keyframe_insert('location', frame=f)
        ик_п.influence = max(w, w_сложены)
        ик_п.keyframe_insert('influence', frame=f)
        пр.location = бёдра + U * (0.05 * M) + F * (-0.3 * M) + L * (-0.32 * M)     # локти ближе к телу
        пр.keyframe_insert('location', frame=f)
        # левая
        wl = max([окно(t, от, до) for от, до in левая] + [0.0])
        у_живота_л = бёдра + U * (0.05 * M) + F * (0.19 * M) + L * (0.03 * M)
        жест_л = бёдра + U * (0.28 * M) + F * (0.30 * M) + L * (0.20 * M) + U * math.sin(t * math.tau * 1.3) * 0.03 * M
        if вариант == 2:
            кл.location = у_живота_л * (1 - wl) + жест_л * wl
            ик_л.influence = 1.0
        else:
            кл.location = у_живота_л
            ик_л.influence = 0.0
        кл.keyframe_insert('location', frame=f)
        ик_л.keyframe_insert('influence', frame=f)
        пл.location = бёдра + U * (0.05 * M) + F * (-0.3 * M) + L * (0.32 * M)
        пл.keyframe_insert('location', frame=f)
    запечь(sc, а, кадров, имя)
    выгрузить(sc, а, имя, кадров)


# ---------------------------------------------------------------- взять с полки

def с_полки(имя):
    """Взять с полки (магазин): правая рука тянется вперёд на уровень груди,
    берёт, опускает в корзинку у левого бедра и возвращается; левая висит
    с корзинкой (её держит левая кисть). Раз, 2.2 с; рука у полки — 0.55 с
    (`Анимации.Касание(Pick)`). Прежде — «Picking Up Object» Mixamo: поднять
    с пола, внаклонку, и корзинка в той же руке уходила сквозь пол."""
    sc, а = загрузить()
    sc.render.fps = ФПС
    кадров = 66
    поза = основа_по_кадрам(sc, а, кадров)

    def правка(i, кость):
        t = i / ФПС
        тянется = окно(t, 0.05, 1.5, вход=0.5, выход=0.5)
        пов = []
        if кость in ('Spine1', 'Spine2'):
            пов.append((U, -0.06 * тянется))                 # корпус чуть к полке (вправо)
            пов.append((L, 0.04 * тянется))
        if кость == 'Head':
            пов.append((L, 0.12 * окно(t, 0.0, 1.4, вход=0.4, выход=0.5)))   # смотрит на товар
        return пов, None

    записать_основу(sc, а, поза, кадров, правка)
    бёдра = голова_кости(а, 'Hips')
    кр, пр = пустышка(а, 'кисть_п'), пустышка(а, 'локоть_п')
    ик_п = ik(а, 'RightForeArm', кр, пр, math.radians(-90))
    полка = бёдра + F * (0.42 * M) + U * (0.3 * M) + L * (-0.1 * M)
    корзинка = бёдра + F * (0.1 * M) + U * (0.02 * M) + L * (0.1 * M)
    for i in range(кадров):
        t = i / ФПС
        f = i + 1
        # путь кисти: к полке (до 0.55), взял (до 0.85), к корзинке (до 1.45)
        if t < 0.85:
            цель = полка + F * (-0.04 * M) * гладко((t - 0.55) / 0.3)
        else:
            к = гладко((t - 0.85) / 0.6)
            дуга = U * (0.08 * M) * math.sin(math.pi * к)
            цель = (полка + F * (-0.04 * M)) * (1 - к) + корзинка * к + дуга
        кр.location = цель
        кр.keyframe_insert('location', frame=f)
        ик_п.influence = гладко(t / 0.5) * (1 - гладко((t - 1.5) / 0.6))
        ик_п.keyframe_insert('influence', frame=f)
        пр.location = бёдра + U * (0.1 * M) + F * (-0.2 * M) + L * (-0.45 * M)
        пр.keyframe_insert('location', frame=f)
    запечь(sc, а, кадров, имя)
    выгрузить(sc, а, имя, кадров)


# ---------------------------------------------------------------- стук в дверь

СТУК_УДАРЫ = (0.50, 0.75, 1.00)


def стук(имя):
    """Стук в дверь (вечер 10.12): правая рука поднимается, кулак у двери
    на уровне плеча, три удара костяшками через 0.25 с — в такт записи
    «стук_дерево» (удары в ней на 0.07, 0.32, 0.57 с), — и рука опускается.
    Раз, 1.8 с; рука поднимается за 0.45 с (за 0.3 кисть крутилась до 750°/с —
    рывок на переходе); удары — 0.50, 0.75, 1.00 с; звук пускают на 0.43
    (`Анимации.Касание(Interact)`: первый удар записи на 0.07 ложится на первый
    удар руки). Прежде — «Button Pushing» Mixamo: стучали, тыча пальцем, как в кнопку."""
    sc, а = загрузить()
    sc.render.fps = ФПС
    кадров = 54
    поза = основа_по_кадрам(sc, а, кадров)

    def правка(i, кость):
        t = i / ФПС
        стучит = окно(t, 0.05, 1.45, вход=0.45, выход=0.4)
        пов = []
        if кость in ('Spine1', 'Spine2'):
            пов.append((U, -0.04 * стучит))                 # корпус чуть к двери (вправо)
            пов.append((L, 0.03 * стучит))                  # и вперёд
        if кость == 'Head':
            пов.append((L, 0.06 * стучит))                  # голова чуть к двери — слушает
        return пов, None

    записать_основу(sc, а, поза, кадров, правка)
    sc.frame_set(1)
    кисть_покой = голова_кости(а, 'RightHand')
    бёдра = голова_кости(а, 'Hips')
    кр, пр = пустышка(а, 'кисть_п'), пустышка(а, 'локоть_п')
    ик_п = ik(а, 'RightForeArm', кр, пр, math.radians(-90))
    дверь = бёдра + F * (0.42 * M) + U * (0.46 * M) + L * (-0.1 * M)
    for i in range(кадров):
        t = i / ФПС
        f = i + 1
        # кулак у двери в миг удара, между ударами — на 6 см назад: от двери быстро,
        # к развороту плавно (1 − (1 − x)²) — удар резкий (дверь останавливает кулак),
        # а начало и развороты без скачка скорости (проба рывков: 274°/с у кисти
        # на 0.28 с при прямом ходе)
        x = min(1.0, min(abs(t - у) / 0.125 for у in СТУК_УДАРЫ))
        отвод = 1 - (1 - x) ** 2
        # цель идёт от места кисти в покое к двери и назад, IK — в полную силу:
        # вес IK от нуля смешивал повороты, и кисть по дороге уходила к середине живота
        подъём = гладко(t / 0.45) * (1 - гладко((t - 1.15) / 0.5))
        кр.location = кисть_покой.lerp(дверь + F * (-0.06 * M) * отвод, подъём)
        кр.keyframe_insert('location', frame=f)
        ик_п.influence = 1.0
        ик_п.keyframe_insert('influence', frame=f)
        пр.location = бёдра + U * (0.15 * M) + F * (0.05 * M) + L * (-0.45 * M)    # локоть вниз и в сторону
        пр.keyframe_insert('location', frame=f)
    запечь(sc, а, кадров, имя)
    выгрузить(sc, а, имя, кадров)


def кулаком(имя):
    """Кулаком по доске (26.12, № 71: «нет анимации и звука удара»): отвёл к плечу, ударил
    с корпусом вперёд, кулак секунду лежит на доске — и вниз. Раз, 1.8 с, удар — 0.60 с
    (`Анимации.Касание`): до него рука разгоняется, а не едет ровно."""
    sc, а = загрузить()
    sc.render.fps = ФПС
    кадров = 54
    поза = основа_по_кадрам(sc, а, кадров)

    def правка(i, кость):
        t = i / ФПС
        замах = гладко(t / 0.40) * (1 - гладко((t - 0.42) / 0.18))
        бьёт = гладко((t - 0.42) / 0.18) * (1 - гладко((t - 1.05) / 0.6))
        пов = []
        if кость in ('Spine1', 'Spine2'):
            пов.append((U, 0.14 * замах - 0.12 * бьёт))
            пов.append((L, -0.04 * замах + 0.10 * бьёт))
        if кость == 'Head':
            пов.append((L, 0.10 * бьёт))
        return пов, None

    записать_основу(sc, а, поза, кадров, правка)
    sc.frame_set(1)
    покой, бёдра = голова_кости(а, 'RightHand'), голова_кости(а, 'Hips')
    кр, пр = пустышка(а, 'кисть_п'), пустышка(а, 'локоть_п')
    ик_п = ik(а, 'RightForeArm', кр, пр, math.radians(-90))
    отвёл = бёдра + F * (0.25 * M) + U * (0.44 * M) + L * (-0.36 * M)
    доска = бёдра + F * (0.44 * M) + U * (0.38 * M) + L * (-0.12 * M)
    for i in range(кадров):
        t = i / ФПС
        f = i + 1
        где = покой.lerp(отвёл, гладко(t / 0.40))
        где = где.lerp(доска, min(1.0, max(0.0, (t - 0.42) / 0.18)) ** 1.6)
        где = где.lerp(покой, гладко((t - 1.10) / 0.6))
        кр.location = где
        кр.keyframe_insert('location', frame=f)
        ик_п.influence = 1.0
        ик_п.keyframe_insert('influence', frame=f)
        пр.location = бёдра + U * (0.05 * M) + F * (-0.35 * M) + L * (-0.55 * M)
        пр.keyframe_insert('location', frame=f)
    запечь(sc, а, кадров, имя)
    выгрузить(sc, а, имя, кадров)


def у_бака(имя):
    """Роется в мусорном баке стоя (26.12, № 64: баки по грудь, а соседи шарили в них на корточках):
    корпус над краем, правая разгребает, левая держится за край и тоже отгребает; раз за круг правая
    достаёт что-то к лицу — посмотрел, бросил обратно. По кругу, 8.3 с — длина основы. Край бака —
    0.30 м перед телом на 1.13 м, мусор на 0.95 (`Trash can.fbx` в 1.2 м)."""
    sc, а = загрузить()
    sc.render.fps = ФПС
    кадров = 251
    поза = основа_по_кадрам(sc, а, кадров)
    круг = (кадров - 1) / ФПС

    def достал(t):
        return окно(t, 4.6, 6.9, вход=0.55, выход=0.5)

    def правка(i, кость):
        t = i / ФПС
        д, ш = достал(t), math.sin(2 * math.pi * 6 * t / круг)
        пов = []
        if кость in ('Spine', 'Spine1', 'Spine2'):
            пов.append((L, 0.15 - 0.06 * д))
            пов.append((U, 0.025 * ш * (1 - д)))
        if кость in ('Neck', 'Head'):
            пов.append((L, 0.13 - 0.06 * д))
            пов.append((U, 0.10 * math.sin(2 * math.pi * 2 * t / круг) * (1 - д) - 0.06 * д))
        return пов, None

    записать_основу(sc, а, поза, кадров, правка)
    sc.frame_set(1)
    бёдра = голова_кости(а, 'Hips')
    кр, пр, кл, пл = (пустышка(а, и) for и in ('кисть_п', 'локоть_п', 'кисть_л', 'локоть_л'))
    ik(а, 'RightForeArm', кр, пр, 0)
    ik(а, 'LeftForeArm', кл, пл, 0)
    м = lambda вперёд, вверх, влево: бёдра + F * (вперёд * M) + U * (вверх * M) + L * (влево * M)
    for i in range(кадров):
        t = i / ФПС
        f = i + 1
        ф = 2 * math.pi * 6 * t / круг                 # шесть гребков за круг
        гребёт = м(0.53 + 0.07 * math.cos(ф), 0.17 + 0.05 * math.sin(ф), -0.10 - 0.09 * math.sin(ф + 0.6))
        к_лицу = м(0.36, 0.44 + 0.012 * math.sin(5 * t), -0.06)
        кр.location = гребёт.lerp(к_лицу, достал(t))
        кр.keyframe_insert('location', frame=f)
        отгребает = окно(t, 1.2, 4.2, вход=0.5, выход=0.5)
        край = м(0.37, 0.25, 0.27)
        сдвигает = м(0.52 - 0.05 * math.cos(ф), 0.19 + 0.04 * math.sin(ф + 2.4), 0.14 + 0.07 * math.sin(ф))
        кл.location = край.lerp(сдвигает, отгребает)
        кл.keyframe_insert('location', frame=f)
    # локти в стороны и вверх: предплечье идёт поверх края, а не сквозь него
    пр.location, пл.location = м(0.10, 0.45, -0.75), м(0.10, 0.45, 0.75)
    запечь(sc, а, кадров, имя)
    выгрузить(sc, а, имя, кадров)


if not ТОЛЬКО or 'Dig In Bin' in ТОЛЬКО:
    у_бака('Dig In Bin')
if not ТОЛЬКО or 'Fist Slam' in ТОЛЬКО:
    кулаком('Fist Slam')
if not ТОЛЬКО or 'Calm Talking' in ТОЛЬКО:
    спокойно('Calm Talking', 1)
if not ТОЛЬКО or 'Calm Talking 2' in ТОЛЬКО:
    спокойно('Calm Talking 2', 2)
if not ТОЛЬКО or 'Shelf Pick' in ТОЛЬКО:
    с_полки('Shelf Pick')
if not ТОЛЬКО or 'Knock On Door' in ТОЛЬКО:
    стук('Knock On Door')
