# Разворот на месте кодом (ночь 11.12, план ночи Н14).
#
# **В игру не встроен** — заготовка для следующего захода (`docs/ПЛАН_НОЧЬ_11-12.md`,
# «Н14»). Клип верный: в установившемся развороте стоящая стопа в мире стоит
# (0.1 см за кадр), маховая переносится поднятой на 5 см. Но в живой игре суммарный
# путь стоп на развороте не уменьшился (0.66–0.72 м на 90° против 0.69–0.73 без
# клипа): съедают переходы — смешение из стойки в разворот и обратно идёт
# по времени клипа (при темпе 0.6 — вдвое дольше), разворот сразу после остановки
# начинается из позы шага (стопа на 17 см впереди), конец разворота — посреди
# круга (стопы на ±27° тянутся к стойке), смена стороны. Ловушки, найденные по пути:
# верх тела одним кадром импорт Godot выбрасывает (`remove_immutable_tracks`) —
# руки замерзали в позе прошлого клипа и дёргались до 7489 °/с; плюс рыска у фигуры —
# поворот влево, и это клип «Turn Left Own» (обратный выбор крутил стопу вместе
# с телом, вдвое по полу).
#
# Сосед поворачивается телом (к собеседнику, к герою, к делу) стоя — игра
# крутит фигуру (`Сосед3D.Повернуть_тело`), а клип стойки держит стопы на месте
# в осях фигуры: разворот на 90° вёз их по полу (проба рывков мира, «разворот
# на месте»: 0.73 м стопами на 90° в подъезде, 0.69 во дворе). Н9 пробовал
# переступать клипом шага — стало хуже (1.13–1.18): у шага опорная стопа уходит
# назад, как на дорожке, а при развороте ей надо поворачиваться вокруг оси.
#
# Здесь клип только переступает. В осях фигуры стоящая стопа поворачивается
# вокруг вертикали навстречу повороту тела ровно с его скоростью — в мире она
# стоит; маховая за `МАХ` круга догоняет и ставится по повороту. Круг — два шага
# (ведущая нога, потом вторая), `КАДРОВ` кадров и `ПОВОРОТ` рад тела за круг при
# скорости 1. Игра крутит клип в темп поворота: скорость = |ω| / (ПОВОРОТ · ФПС /
# КАДРОВ) (`Анимации.ПОВОРОТ_ЗА_СЕКУНДУ`). Мах — в мире: стопа поднимается
# и опускается на месте, переносится поднятой (`стопа`).
#
# Ключей `КАДРОВ` + 1: последний равен первому, и петля в игре (длина клипа —
# от первого ключа до последнего) замыкается без шва и без сведения стыка.
#
# Основа — дыхание Idle (круг сшит плавно, см. `основа`), ноги — целями (IK) с поворотом стопы,
# таз — к опорной ноге и чуть ниже (стопа, повёрнутая вокруг оси, дальше от
# тазобедренного — нога должна доставать). Два клипа: «Turn Left Own» (ведёт
# левая) и «Turn Right Own» (ведёт правая). Покой у них — Idle (`покой:` в каталоге).
#
# blender -b --factory-startup -P поворот_кодом.py -- <Idle.fbx> <куда>
# Путь вывода — латиницей (Blender на кириллице в пути вывода спотыкается).
import bpy, sys, math, os
from mathutils import Vector, Quaternion, Matrix

арг = sys.argv[sys.argv.index('--') + 1:]
ПОКОЙ, КУДА = арг[0], арг[1]
os.makedirs(КУДА, exist_ok=True)
M = 623.0                         # единиц скелета в метре
U, F, L = Vector((0, 1, 0)), Vector((0, 0, 1)), Vector((1, 0, 0))
К = 'mixamorig:'
КАДРОВ, ФПС = 30, 30
ПОВОРОТ = math.radians(90)        # тело за круг при скорости 1 → 1.57 рад/с
МАХ = 0.4                         # доля круга в махе у каждой ноги
ЗАПАС = 0.05 * M                  # подъём стопы в махе
ОТРЫВ = 0.2                       # доля маха: поднимается (и опускается) на месте в мире
БОК = 0.02 * M                    # таз к опорной ноге
НИЖЕ = 0.015 * M                  # таз ниже: стопа, повёрнутая вокруг оси, дальше от тазобедренного


def плато(x):
    x = max(0.0, min(1.0, x))
    return x * x * x * (x * (6 * x - 15) + 10)


def стопа(ф, мах_с, вправо):
    """Поворот стопы вокруг вертикали (рад; + — к левому боку фигуры), подъём
    и стоит ли — в фазе ф. Поворот вправо: стоящая едет влево (+) со скоростью
    ПОВОРОТ за круг, мах [мах_с, мах_с + МАХ) — от +край до −край.

    Мах — в мире, а не в осях фигуры (проба 11.12: по Эрмиту стопа у самого пола,
    ниже 2 см, уже ехала — 0.6–1 см за кадр): первую и последнюю `ОТРЫВ` маха она
    в мире стоит, пока поднимается и опускается, а переносится — поднятой.
    В осях фигуры это α = край + ПОВОРОТ·(МАХ·t − S(t)), S — ступень от ОТРЫВ
    до 1 − ОТРЫВ: на краях маха скорость та же, что у стоящей."""
    край = ПОВОРОТ * (1.0 - МАХ) / 2
    s = (ф - мах_с) % 1.0
    if s < МАХ:
        t = s / МАХ
        перенос = плато((t - ОТРЫВ) / (1 - 2 * ОТРЫВ))
        α = край + ПОВОРОТ * (МАХ * t - перенос)
        подъём = ЗАПАС * плато(min(t, 1 - t) / ОТРЫВ)
        стоит = False
    else:
        α = -край + ПОВОРОТ * (s - МАХ)
        подъём = 0.0
        стоит = True
    return (α if вправо else -α), подъём, стоит


def мах_доля(ф, мах_с):
    s = (ф - мах_с) % 1.0
    return math.sin(math.pi * s / МАХ) if s < МАХ else 0.0


def клип(имя, вправо):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=ПОКОЙ, automatic_bone_orientation=False)
    sc = bpy.context.scene
    а = next(o for o in sc.objects if o.type == 'ARMATURE')
    for o in list(sc.objects):
        if o is not а:
            bpy.data.objects.remove(o, do_unlink=True)
    sc.render.fps = ФПС
    д = а.animation_data.action
    # основа — дыхание Idle, круг сшит плавно: кадр i — смесь Idle(s0 + i) и Idle(s0 − КАДРОВ + i)
    # с весом от 0 до 1, и последний кадр равен первому (Idle(s0)) вместе со скоростью.
    # Стоять одним кадром нельзя: дорожка, равная покою (у клипа из Blender покой —
    # его первый кадр), импорт Godot выбрасывает (`remove_immutable_tracks`), и руки
    # оставались в позе прошлого клипа — после разговора посреди жеста, а уходя из
    # разворота, дёргались к стойке (проба: 7489 °/с на кисти)
    s0 = int(д.frame_range[0]) + 2 * КАДРОВ
    сырые = {}
    for f in range(s0 - КАДРОВ, s0 + КАДРОВ + 1):
        sc.frame_set(f)
        сырые[f] = {pb.name: (pb.rotation_quaternion.copy(), pb.location.copy()) for pb in а.pose.bones}
    sc.frame_set(s0)
    плоско = {с: а.pose.bones[К + с + 'Foot'].matrix.to_quaternion().copy() for с in ('Left', 'Right')}
    голеностоп = {с: а.pose.bones[К + с + 'Foot'].head.copy() for с in ('Left', 'Right')}

    def основа(i, имя_):
        w = 3 * (i / КАДРОВ) ** 2 - 2 * (i / КАДРОВ) ** 3
        qa, la = сырые[s0 + i][имя_]
        qb, lb = сырые[s0 - КАДРОВ + i][имя_]
        return qa.slerp(qb, w), la.lerp(lb, w)
    ведёт = 'Right' if вправо else 'Left'
    мах_с = {ведёт: 0.0, ('Left' if вправо else 'Right'): 0.5}

    новое = bpy.data.actions.new('работа')
    а.animation_data.action = новое
    if hasattr(а.animation_data, 'action_slot') and новое.slots:
        а.animation_data.action_slot = новое.slots[0]
    кость_бёдер = а.data.bones[К + 'Hips']
    for i in range(КАДРОВ + 1):                     # и последний = первый: петля без шва
        ф = i / КАДРОВ
        # таз — к опорной: машет правая — к левой (+X), машет левая — к правой
        бок = БОК * (мах_доля(ф, мах_с['Right']) - мах_доля(ф, мах_с['Left']))
        сдвиг = L * бок - U * НИЖЕ
        for pb in а.pose.bones:
            q, loc = основа(i, pb.name)
            pb.rotation_mode = 'QUATERNION'
            pb.rotation_quaternion = q
            pb.keyframe_insert('rotation_quaternion', frame=i + 1)
            if pb.name == К + 'Hips':
                pb.location = loc + кость_бёдер.matrix_local.to_3x3().inverted() @ сдвиг
                pb.keyframe_insert('location', frame=i + 1)

    def пустышка(имя_):
        е = bpy.data.objects.new(имя_, None)
        sc.collection.objects.link(е)
        е.parent = а
        е.matrix_parent_inverse = Matrix.Identity(4)
        е.rotation_mode = 'QUATERNION'
        return е

    цели = {}
    for с in ('Left', 'Right'):
        ц, п, ст = пустышка('нога_' + с), пустышка('колено_' + с), пустышка('стопа_' + с)
        к = а.pose.bones[К + с + 'Leg'].constraints.new('IK')
        к.target, к.pole_target, к.pole_angle, к.chain_count, к.use_tail = ц, п, math.radians(90), 2, True
        кр = а.pose.bones[К + с + 'Foot'].constraints.new('COPY_ROTATION')
        кр.target = ст
        цели[с] = (ц, п, ст)
    ждём = {}
    for i in range(КАДРОВ + 1):
        ф = i / КАДРОВ
        for с in ('Left', 'Right'):
            ц, п, ст = цели[с]
            α, подъём, стоит = стопа(ф, мах_с[с], вправо)
            пов = Quaternion(U, α)
            г = голеностоп[с]
            где = пов @ Vector((г.x, 0.0, г.z)) + U * (г.y + подъём)
            ждём[(i, с)] = (где.copy(), стоит)
            ц.location = где
            ц.keyframe_insert('location', frame=i + 1)
            п.location = где + U * 260 + пов @ (F * 420 + L * (г.x * 0.2))
            п.keyframe_insert('location', frame=i + 1)
            ст.rotation_quaternion = пов @ плоско[с]
            ст.keyframe_insert('rotation_quaternion', frame=i + 1)

    bpy.context.view_layer.objects.active = а
    а.select_set(True)
    bpy.ops.object.mode_set(mode='POSE')
    bpy.ops.pose.select_all(action='SELECT')
    bpy.ops.nla.bake(frame_start=1, frame_end=КАДРОВ + 1, only_selected=False, visual_keying=True,
                     clear_constraints=True, clear_parents=False, use_current_action=False, bake_types={'POSE'})
    bpy.ops.object.mode_set(mode='OBJECT')
    а.animation_data.action.name = имя
    for o in list(sc.objects):
        if o.type == 'EMPTY':
            bpy.data.objects.remove(o, do_unlink=True)

    # сверка запечённого: голеностопы у целей; стоящая стопа поворачивается
    # вокруг оси навстречу повороту — сколько за кадр против ждём
    худшее, ход = 0.0, []
    было = {}
    for i in range(КАДРОВ + 1):
        sc.frame_set(i + 1)
        for с in ('Left', 'Right'):
            г = а.pose.bones[К + с + 'Foot'].head.copy()
            где, стоит = ждём[(i, с)]
            худшее = max(худшее, (г - где).length / M)
            if стоит and (с in было):
                а0 = math.atan2(было[с].x, было[с].z)
                а1 = math.atan2(г.x, г.z)
                ход.append((а1 - а0 + math.pi) % math.tau - math.pi)
            было[с] = г if стоит else было.pop(с, None) or г
            if not стоит:
                было.pop(с, None)
    за_кадр = ПОВОРОТ / КАДРОВ
    if ход:
        print(f'[поворот] {имя}: голеностоп от цели до {худшее:.4f} м; стоящая стопа за кадр '
              f'{min(ход):+.4f}…{max(ход):+.4f} рад (ждём {(-1 if вправо else 1) * -за_кадр:+.4f})')

    sc.frame_start, sc.frame_end = 1, КАДРОВ + 1
    for o in sc.objects:
        o.select_set(o is а)
    bpy.context.view_layer.objects.active = а
    путь = os.path.join(КУДА, имя + '.fbx')
    bpy.ops.export_scene.fbx(filepath=путь, use_selection=True, object_types={'ARMATURE'}, add_leaf_bones=False,
                             bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False,
                             bake_anim_use_all_actions=False, bake_anim_force_startend_keying=True,
                             bake_anim_simplify_factor=0.0, apply_unit_scale=True, global_scale=1.0,
                             axis_forward='-Z', axis_up='Y', primary_bone_axis='Y', secondary_bone_axis='X')
    print('[поворот]', путь, КАДРОВ + 1, 'кадров — круг', КАДРОВ / ФПС, 'с')


клип('Turn Left Own', вправо=False)
клип('Turn Right Own', вправо=True)
