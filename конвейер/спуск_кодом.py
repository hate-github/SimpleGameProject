# Спуск по лестнице кодом (вечер 10.12, автор: «проблема со спуском со ступеней
# связана с тем, что в самом Mixamo он не может провалиться сквозь пол, поэтому
# ноги не спускаются… сделай анимации сам»).
#
# Ступени дома: подъём 0.175 м, проступь 0.27 м (`Мир.ЭТАЖ` 2.8 на 16 ступеней,
# марш 2.16 м на 8). Круг — два шага (левая, правая), 36 кадров при 30 к/с.
# Основа — Walking Mixamo в той же фазе шага: руки, корпус, таз; ноги — целями
# (IK) на ступенях: опорная ступня стоит на своей ступени, маховая идёт через
# ступень (с i на i+2) — сначала вперёд над кромкой, потом вниз, носком вперёд;
# стопа — плоско на ступени, в махе носок опущен, перед отрывом пятка встаёт.
# Бёдра идут вдоль марша вниз и опускаются ровно настолько, чтобы обе опорные
# ноги доставали (иначе нижняя нога не дотянулась бы до нижней ступени — та самая
# беда клипа Mixamo, который сквозь пол не проваливается). Корпус чуть вперёд,
# голова — под ноги.
#
# blender -b --factory-startup -P спуск_кодом.py -- <Walking.fbx> <Idle.fbx> <куда>
import bpy, sys, math, os
from mathutils import Vector, Quaternion, Matrix

арг = sys.argv[sys.argv.index('--') + 1:]
ХОДЬБА, ПОКОЙ, КУДА = арг[0], арг[1], арг[2]
os.makedirs(КУДА, exist_ok=True)
M = 623.0
U, F, L = Vector((0, 1, 0)), Vector((0, 0, 1)), Vector((1, 0, 0))
К = 'mixamorig:'
ПОДЪЁМ, ПРОСТУПЬ = 0.175 * M, 0.27 * M
КАДРОВ, ФПС = 36, 30
НОГА = 468.5 * 0.965          # бедро—голеностоп, чуть согнута
ГОЛЕНОСТОП = 70.0             # высота голеностопа над ступенью
ПЯТКА_НАЗАД = 60.0            # голеностоп — над задней частью проступи
РАЗВОД = 68.0                 # ступни врозь от середины
ЗАПАС = 30.0                  # подъём стопы в махе


def гладко(x):
    x = max(0.0, min(1.0, x))
    return x * x * (3 - 2 * x)


bpy.ops.wm.read_factory_settings(use_empty=True)
# стопа «плоско» — из покоя (Idle, первый кадр)
bpy.ops.import_scene.fbx(filepath=ПОКОЙ, automatic_bone_orientation=False)
sc = bpy.context.scene
покой = next(o for o in sc.objects if o.type == 'ARMATURE')
sc.frame_set(1)
плоско = {с: покой.pose.bones[К + с + 'Foot'].matrix.to_quaternion().copy() for с in ('Left', 'Right')}
for o in list(sc.objects):
    bpy.data.objects.remove(o, do_unlink=True)

bpy.ops.import_scene.fbx(filepath=ХОДЬБА, automatic_bone_orientation=False)
а = next(o for o in sc.objects if o.type == 'ARMATURE')
for o in list(sc.objects):
    if o is not а:
        bpy.data.objects.remove(o, do_unlink=True)
sc.render.fps = ФПС
ходьба = а.animation_data.action
f0, f1 = int(ходьба.frame_range[0]), int(ходьба.frame_range[1])
длина = f1 - f0                      # 31 кадр круга ходьбы
# фаза: левая ступня в махе у ходьбы — с 26-го кадра; у нас мах левой — с фазы 0
НАЧАЛО_ХОДЬБЫ = 26


def кадр_ходьбы(ф):
    return f0 + ((НАЧАЛО_ХОДЬБЫ - f0) + ф * длина) % длина


# основа по фазам: повороты всех костей
основа = {pb.name: [] for pb in а.pose.bones}
for i in range(КАДРОВ):
    ф = i / КАДРОВ
    к = кадр_ходьбы(ф)
    sc.frame_set(int(к), subframe=к - int(к))
    for pb in а.pose.bones:
        основа[pb.name].append((pb.rotation_quaternion.copy(), pb.matrix.to_quaternion().copy()))


def ось_кости(имя, ось):
    return (а.data.bones[К + имя].matrix_local.to_3x3().inverted() @ ось).normalized()


# ступени: i-я — верх на y = −i·ПОДЪЁМ, середина проступи на z = i·ПРОСТУПЬ
def ступень(i):
    return -i * ПОДЪЁМ, i * ПРОСТУПЬ


def ступня(сторона, ф):
    """Где голеностоп, насколько опущен носок (рад) и стоит ли в фазе ф ∈ [0, 1).
    Левая: мах ф ∈ [0, 0.4) со ступени 0 на 2; правая: мах [0.5, 0.9) с 1 на 3."""
    мах_с, от = (0.0, 0) if сторона == 'Left' else (0.5, 1)
    x = РАЗВОД if сторона == 'Left' else -РАЗВОД
    s = ф - мах_с
    if 0 <= s < 0.4:                                # мах: вперёд над кромкой, потом вниз
        t = s / 0.4
        y0, z0 = ступень(от)
        y1, z1 = ступень(от + 2)
        tz = 1 - (1 - t) ** 2
        ty = t * t
        y = y0 + (y1 - y0) * ty + ЗАПАС * math.sin(math.pi * t)
        z = z0 + (z1 - z0) * tz
        носок = math.radians(28) * math.sin(math.pi * min(1.0, t * 1.15)) + math.radians(10) * гладко((t - 0.6) / 0.4)
        return Vector((x, y + ГОЛЕНОСТОП, z - ПЯТКА_НАЗАД)), носок, False
    стоит = от + 2 if s >= 0.4 else от
    y, z = ступень(стоит)
    до_маха = (мах_с - ф) % 1.0                     # сколько до отрыва
    после = (ф - (мах_с + 0.4)) % 1.0               # сколько с касания
    носок = 0.0
    if до_маха < 0.15:
        носок = math.radians(22) * (1 - до_маха / 0.15)   # пятка встаёт перед отрывом
    elif после < 0.1:
        носок = math.radians(10) * (1 - после / 0.1)      # только встал на носок — опускает пятку
    return Vector((x, y + ГОЛЕНОСТОП, z - ПЯТКА_НАЗАД)), носок, True


# бёдра: вдоль марша, не выше, чем достают опорные ноги
рест_бёдер = а.data.bones[К + 'Hips'].head_local.copy()
sc.frame_set(f0)
бёдра_ходьбы = а.pose.bones[К + 'Hips'].head.copy()
сустав = {'Left': а.pose.bones[К + 'LeftUpLeg'].head - бёдра_ходьбы,
          'Right': а.pose.bones[К + 'RightUpLeg'].head - бёдра_ходьбы}
высоты = []
for i in range(КАДРОВ):
    ф = i / КАДРОВ
    z = ПРОСТУПЬ * (0.35 + 2 * ф)                   # между ступнями, вперёд ровно
    рампа = -(z / ПРОСТУПЬ) * ПОДЪЁМ
    желаемо = рампа + 470
    for с in ('Left', 'Right'):
        где, _, опора = ступня(с, ф)
        if not опора:
            continue
        с_ = Vector((0, 0, z)) + сустав[с]
        dz, dx = где.z - с_.z, где.x - с_.x
        гор = dz * dz + dx * dx
        макс = где.y - сустав[с].y + math.sqrt(max(0.0, НОГА * НОГА - гор))
        желаемо = min(желаемо, макс)
    высоты.append((z, желаемо))
# сгладить по кругу (с учётом спуска: в долях от рампы)
от_рампы = [h - (-(z / ПРОСТУПЬ) * ПОДЪЁМ) for z, h in высоты]
гладкие = []
for i in range(КАДРОВ):
    окно = [от_рампы[(i + k) % КАДРОВ] for k in range(-3, 4)]
    гладкие.append(min(окно) * 0.5 + sum(окно) / len(окно) * 0.5)

# новое действие: основа + свои бёдра, корпус вперёд, голова вниз
новое = bpy.data.actions.new('работа')
а.animation_data.action = новое
if hasattr(а.animation_data, 'action_slot') and новое.slots:
    а.animation_data.action_slot = новое.slots[0]
for i in range(КАДРОВ):
    ф = i / КАДРОВ
    z = высоты[i][0]
    y = -(z / ПРОСТУПЬ) * ПОДЪЁМ + гладкие[i]
    вбок = 10.0 * math.sin(math.tau * ф - 0.4)       # таз — к опорной ноге
    цель = Vector((вбок, y, z))
    for pb in а.pose.bones:
        имя = pb.name[len(К):] if pb.name.startswith(К) else pb.name
        q, в_арм = основа[pb.name][i]
        def наклон(угол):
            return Quaternion(((q @ в_арм.inverted()) @ L).normalized(), math.radians(угол))
        if имя in ('Spine', 'Spine1'):
            q = наклон(3) @ q
        if имя == 'Neck':
            q = наклон(6) @ q
        if имя == 'Head':
            q = наклон(9) @ q
        pb.rotation_mode = 'QUATERNION'
        pb.rotation_quaternion = q
        pb.keyframe_insert('rotation_quaternion', frame=i + 1)
        if имя == 'Hips':
            pb.location = а.data.bones[pb.name].matrix_local.to_3x3().inverted() @ (цель - рест_бёдер)
            pb.keyframe_insert('location', frame=i + 1)

# цели ног и стопы
def пустышка(имя):
    е = bpy.data.objects.new(имя, None)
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
for i in range(КАДРОВ):
    ф = i / КАДРОВ
    z = высоты[i][0]
    for с in ('Left', 'Right'):
        ц, п, ст = цели[с]
        где, носок, _ = ступня(с, ф)
        ц.location = где
        ц.keyframe_insert('location', frame=i + 1)
        п.location = Vector((где.x * 1.2, где.y + 260, z + 420))
        п.keyframe_insert('location', frame=i + 1)
        ст.rotation_quaternion = Quaternion(L, носок) @ плоско[с]
        ст.keyframe_insert('rotation_quaternion', frame=i + 1)

bpy.context.view_layer.objects.active = а
а.select_set(True)
bpy.ops.object.mode_set(mode='POSE')
bpy.ops.pose.select_all(action='SELECT')
bpy.ops.nla.bake(frame_start=1, frame_end=КАДРОВ, only_selected=False, visual_keying=True,
                 clear_constraints=True, clear_parents=False, use_current_action=False, bake_types={'POSE'})
bpy.ops.object.mode_set(mode='OBJECT')
а.animation_data.action.name = 'Descending Stairs Own'
for o in list(sc.objects):
    if o.type == 'EMPTY':
        bpy.data.objects.remove(o, do_unlink=True)
sc.frame_start, sc.frame_end = 1, КАДРОВ
for o in sc.objects:
    o.select_set(o is а)
путь = os.path.join(КУДА, 'Descending Stairs Own.fbx')
bpy.ops.export_scene.fbx(filepath=путь, use_selection=True, object_types={'ARMATURE'}, add_leaf_bones=False,
                         bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False,
                         bake_anim_use_all_actions=False, bake_anim_force_startend_keying=True,
                         bake_anim_simplify_factor=0.0, apply_unit_scale=True, global_scale=1.0,
                         axis_forward='-Z', axis_up='Y', primary_bone_axis='Y', secondary_bone_axis='X')
print('[спуск]', путь, 'бёдра над рампой', round(min(гладкие), 1), '…', round(max(гладкие), 1))
