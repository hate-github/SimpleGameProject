# Клипы из набора Quaternius «Universal Animation Library» 1 и 2 (24.12.2026; автор:
# «найди в интернете пак анимаций подходящих и повтори их», «скачать набор»).
# Лицензия набора — CC0; бесплатная часть (Standard). Файлы набора — вне репозитория:
# референсы/анимации/quaternius/.
#
# Скелет у набора свой (кости Unreal, покой — Т-поза), у наших людей — Mixamo с руками,
# опущенными в покое. Перенос:
#   · покой нашего скелета ставится в Т-позу набора: руки кратчайшим поворотом —
#     ладонь, что смотрела на бедро, ложится вниз, как у набора; ноги — по своим костям;
#   · поворот каждой кости от Т-позы берётся из набора как есть, в осях «лево, верх, лицо»;
#   · места бёдер и стоп — в длине наших ног; нога дотягивается до своей стопы двумя
#     костями, колено — туда, куда смотрело у набора: стопа не скользит и не тонет;
#   · `короче` — шаг короче при том же ритме: ход бёдер и стоп вперёд, доля;
#   · `качка` — доля подскока: бёдра к своей середине, полёт ниже;
#   · `темп` — во сколько раз быстрее (меньше единицы — медленнее): кадры берутся
#     между кадрами набора; `зеркало: True` — левое на правое;
#   · `кисти: True` — кисти встают туда же, где у набора (от груди, в длине рук):
#     там, где они держат одно (пистолет, коробка) — плечи у нас уже.
# Шаги берутся из файлов «_RM» (с ходом вперёд): ход вынимает загрузчик игры и по нему
# подгоняет темп ног.
#
#   blender -b --factory-startup -P набор_кодом.py -- <папка набора> <Idle.fbx> <куда> [--вид <модель.fbx>] [имя…]
# Пишет <куда>/<имя>.fbx; с --вид — листы снимков <куда>/<имя>_NN.png. Пути латиницей, полные.

import bpy, sys, math, os
from mathutils import Vector, Quaternion, Matrix

арг = sys.argv[sys.argv.index('--') + 1:]
НАБОР, ОСНОВА, КУДА = арг[:3]
арг = арг[3:]
МОДЕЛЬ = None
if '--вид' in арг:
    k = арг.index('--вид')
    МОДЕЛЬ = арг[k + 1]
    del арг[k:k + 2]
ТОЛЬКО = set(арг)
os.makedirs(КУДА, exist_ok=True)

К = 'mixamorig:'
ФПС = 30
U, F, L = Vector((0, 1, 0)), Vector((0, 0, 1)), Vector((1, 0, 0))   # верх, лицо, лево
ИЗ_НАБОРА = Matrix(((1, 0, 0), (0, 0, 1), (0, -1, 0)))             # Blender (верх Z, лицо −Y) → наши оси

# имя файла: (часть, клип набора, что ещё)
КЛИПЫ = {
    # у набора — 4.9 м/с; соседи бегут 2.6, и на половинном темпе висели в воздухе
    'UAL Jog': (1, 'Jog_Fwd_Loop', dict(шаг=True, короче=0.56, качка=0.55)),
    'UAL Pistol Aim': (1, 'Pistol_Idle_Loop', dict(кисти=True)),
    'UAL Punch Cross': (1, 'Punch_Cross', dict(темп=0.85)),
    'UAL Punch Jab': (1, 'Punch_Jab', dict(темп=0.85)),
    'UAL Fixing': (1, 'Fixing_Kneeling', dict(кисти=True)),
    'UAL Chopping': (2, 'TreeChopping_Loop', dict(темп=0.75)),
    # получил снежком: у набора треть секунды — за смешением не увидеть
    'UAL Hit Chest': (1, 'Hit_Chest', dict(темп=0.55)),
    'UAL Hit Head': (1, 'Hit_Head', dict(темп=0.55)),
    'UAL Throw': (2, 'OverhandThrow', {}),
    # у набора берут левой — у нас вещь в правой
    'UAL Place': (1, 'PickUp_Table', dict(зеркало=True, темп=0.45)),
}

ПАРЫ = [('Hips', 'pelvis'), ('Spine', 'spine_01'), ('Spine1', 'spine_02'), ('Spine2', 'spine_03'),
        ('Neck', 'neck_01'), ('Head', 'Head')]
for с, х in (('Left', 'l'), ('Right', 'r')):
    ПАРЫ += [(с + 'Shoulder', 'clavicle_' + х), (с + 'Arm', 'upperarm_' + х), (с + 'ForeArm', 'lowerarm_' + х),
             (с + 'Hand', 'hand_' + х), (с + 'HandIndex1', 'middle_01_' + х), (с + 'HandIndex2', 'middle_02_' + х),
             (с + 'HandIndex3', 'middle_03_' + х), (с + 'UpLeg', 'thigh_' + х), (с + 'Leg', 'calf_' + х),
             (с + 'Foot', 'foot_' + х), (с + 'ToeBase', 'ball_' + х)]
# у этих костей и направление в Т-позе — как у набора
ВЫПРЯМИТЬ = {с + к: с + д for с in ('Left', 'Right') for к, д in (('Arm', 'ForeArm'), ('ForeArm', 'Hand'), ('Hand', 'HandIndex1'),
             ('HandIndex1', 'HandIndex2'), ('HandIndex2', 'HandIndex3'), ('HandIndex3', 'HandIndex4'), ('UpLeg', 'Leg'), ('Leg', 'Foot'))}


def арматура(sc):
    return next(o for o in sc.objects if o.type == 'ARMATURE')


def кости_по_порядку(а):
    out = []

    def вниз(b):
        out.append(b)
        for c in b.children:
            вниз(c)
    for b in а.data.bones:
        if b.parent is None:
            вниз(b)
    return out


def оси(g):
    верх = (g('Head') - g('Hips')).normalized()
    влево = g('LeftUpLeg') - g('RightUpLeg')
    влево = (влево - верх * влево.dot(верх)).normalized()
    return Matrix((влево, верх, влево.cross(верх))).transposed()


def две_кости(S, W, a, b, полюс):
    д = W - S
    d = max(1e-4, min(д.length, (a + b) * 0.999))
    о = д.normalized()
    x = (a * a - b * b + d * d) / (2 * d)
    h = math.sqrt(max(0.0, a * a - x * x))
    п = полюс - о * полюс.dot(о)
    return S + о * x + п.normalized() * h, S + о * d


# ============================ набор ============================

def отразить(кадр):
    """Левое на правое: Т-поза набора симметрична, поворот и место — в зеркале X."""
    def другая(k):
        return k[:-2] + ('_r' if k.endswith('_l') else '_l') if k[-2:] in ('_l', '_r') else k
    return {другая(k): (Quaternion((q.w, q.x, -q.y, -q.z)), Vector((-p.x, p.y, p.z))) for k, (q, p) in кадр.items()}


def прочесть(часть, шаг):
    """Клипы одной части: клип → по кадрам {кость: (поворот от Т-позы, место)} в наших осях, м."""
    нужно = {имя: кл for имя, кл in КЛИПЫ.items()
             if кл[0] == часть and кл[2].get('шаг', False) == шаг and (not ТОЛЬКО or имя in ТОЛЬКО)}
    if not нужно:
        return None, {}
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.fps = ФПС
    bpy.ops.import_scene.gltf(filepath=os.path.join(НАБОР, f'UAL{часть}_Standard{"_RM" if шаг else ""}.glb'))
    а = арматура(sc)
    C = ИЗ_НАБОРА @ а.matrix_world.to_3x3().normalized()
    кости = {и for _, и in ПАРЫ} | {'root'}
    рест = {k: (C @ а.data.bones[k].matrix_local.to_3x3(), C @ а.data.bones[k].head_local) for k in кости}
    # пальцам и кисти нужен и конец — направления
    out = {}
    for имя, (_, клип, _кл) in нужно.items():
        д = next(x for x in bpy.data.actions if x.name == клип or x.name.split('.')[0] == клип)
        а.animation_data.action = д
        if hasattr(а.animation_data, 'action_slot') and д.slots:
            а.animation_data.action_slot = д.slots[0]
        for t in list(а.animation_data.nla_tracks):
            t.mute = True
        f0, f1 = д.frame_range
        кадры = []
        темп = _кл.get('темп', 1.0)
        всего = int(round((f1 - f0) / темп))
        for i in range(всего + 1):
            f = f0 + (f1 - f0) * i / всего
            sc.frame_set(int(f), subframe=f - int(f))
            кадры.append({k: ((C @ а.pose.bones[k].matrix.to_3x3() @ рест[k][0].inverted()).normalized().to_quaternion(),
                              C @ а.pose.bones[k].head) for k in кости})
        if _кл.get('зеркало'):
            кадры = [отразить(к) for к in кадры]
        out[имя] = кадры
        print('[набор]', имя, клип, len(кадры), 'кадров')
    return рест, out


# ============================ наш скелет ============================

class Тело:
    def __init__(т):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=ОСНОВА, automatic_bone_orientation=False)
        sc = bpy.context.scene
        а = арматура(sc)
        т.порядок = [(b.name, b.parent.name if b.parent else None) for b in кости_по_порядку(а)]
        A = оси(lambda к: а.data.bones[К + к].head_local).transposed()
        т.рест = {b.name: A @ b.matrix_local.to_3x3().normalized() for b in а.data.bones}
        т.где = {b.name: A @ b.head_local for b in а.data.bones}
        # стойка основы: где пол и бёдра в единицах клипа
        д = а.animation_data.action
        sc.frame_set(int(д.frame_range[0]))
        g = {pb.name: pb.head.copy() for pb in а.pose.bones}
        т.пол = min(g[К + с + 'ToeBase'].dot(U) for с in ('Left', 'Right'))
        т.стопа = min(g[К + с + 'Foot'].dot(U) for с in ('Left', 'Right')) - т.пол
        т.бёдра = g[К + 'Hips']


def тэпоза(т, рест_н):
    """Поворот нашей кости в Т-позе набора."""
    куда = {}
    нап = {}
    for с, х in (('Left', 'l'), ('Right', 'r')):
        for к, a, b in (('Arm', 'upperarm_', 'lowerarm_'), ('ForeArm', 'lowerarm_', 'hand_'), ('Hand', 'hand_', 'middle_01_'),
                        ('HandIndex1', 'middle_01_', 'middle_02_'), ('HandIndex2', 'middle_02_', 'middle_03_'),
                        ('UpLeg', 'thigh_', 'calf_'), ('Leg', 'calf_', 'foot_')):
            нап[с + к] = (рест_н[b + х][1] - рест_н[a + х][1]).normalized()
        нап[с + 'HandIndex3'] = нап[с + 'HandIndex2']
    for n, _ in т.порядок:
        к = n[len(К):]
        R = т.рест[n].to_quaternion()
        if к in нап and К + ВЫПРЯМИТЬ[к] in т.где:
            есть = (т.где[К + ВЫПРЯМИТЬ[к]] - т.где[n]).normalized()
            R = есть.rotation_difference(нап[к]) @ R
        куда[к] = R
    return куда


def перенести(т, рест_н, кадры_н, кл):
    Т = тэпоза(т, рест_н)
    пара = dict(ПАРЫ)
    дл = lambda a, b: (т.где[К + a] - т.где[К + b]).length
    нога = дл('LeftUpLeg', 'LeftLeg') + дл('LeftLeg', 'LeftFoot')
    нога_н = (рест_н['thigh_l'][1] - рест_н['calf_l'][1]).length + (рест_н['calf_l'][1] - рест_н['foot_l'][1]).length
    рука = дл('LeftArm', 'LeftForeArm') + дл('LeftForeArm', 'LeftHand')
    рука_н = (рест_н['upperarm_l'][1] - рест_н['lowerarm_l'][1]).length + (рест_н['lowerarm_l'][1] - рест_н['hand_l'][1]).length
    m = нога / нога_н                                   # единиц клипа в метре набора — по ногам
    стопа_н = рест_н['foot_l'][1].y
    таз_н = рест_н['pelvis'][1] - (рест_н['thigh_l'][1] + рест_н['thigh_r'][1]) / 2
    таз = т.где[К + 'Hips'] - (т.где[К + 'LeftUpLeg'] + т.где[К + 'RightUpLeg']) / 2
    сдвиг = {n: т.рест[p].transposed() @ (т.где[n] - т.где[p]) for n, p in т.порядок if p}
    out = []
    вперёд = кл.get('короче', 1.0)
    if вперёд != 1:
        кадры_н = [{n: (q, Vector((p.x, p.y, p.z * вперёд))) for n, (q, p) in ф.items()} for ф in кадры_н]
    качка = кл.get('качка', 1.0)
    if качка != 1:
        таз_ср = sum(ф['pelvis'][1].y for ф in кадры_н) / len(кадры_н)
        ниже = []
        for ф in кадры_н:
            полёт = max(0.0, min(ф['foot_l'][1].y, ф['foot_r'][1].y) - стопа_н) * (1 - качка)
            таз_у = (ф['pelvis'][1].y - таз_ср) * (качка - 1)
            н = {}
            for n, (q, p) in ф.items():
                нога_ли = n[:4] in ('foot', 'ball')
                н[n] = (q, Vector((p.x, p.y - полёт if нога_ли else p.y + таз_у, p.z)))
            ниже.append(н)
        кадры_н = ниже
    for ф in кадры_н:
        R = {}
        for n, p in т.порядок:
            к = n[len(К):]
            R[n] = (ф[пара[к]][0] @ Т[к]) if к in пара else None
        P = {}
        сустав = (ф['thigh_l'][1] + ф['thigh_r'][1]) / 2          # середина тазобедренных
        верх = Vector((сустав.x * m, т.пол + т.стопа + (сустав.y - стопа_н) * m, сустав.z * m))
        P[К + 'Hips'] = верх + ф['pelvis'][0] @ таз
        for n, p in т.порядок:
            if p:
                if R[n] is None:
                    R[n] = R[p] @ т.рест[p].to_quaternion().inverted() @ т.рест[n].to_quaternion()
                P[n] = P[p] + R[p] @ сдвиг[n]

        def повернуть(n, q, вокруг):
            for x, p in т.порядок:
                if x == n or p in под:
                    под.add(x)
                    P[x] = вокруг + q @ (P[x] - вокруг)
                    R[x] = q @ R[x]

        def цепь(a, b, c, цель, полюс):
            nonlocal под
            S, E, W = P[К + a], P[К + b], P[К + c]
            E1, W1 = две_кости(S, цель, (E - S).length, (W - E).length, полюс)
            прежде = {x: R[x].copy() for x in R}
            под = set()
            повернуть(К + a, (E - S).rotation_difference(E1 - S), S)
            под = set()
            повернуть(К + b, (P[К + c] - P[К + b]).rotation_difference(W1 - P[К + b]), P[К + b])
            под = set()                                 # конец цепи смотрит, как смотрел
            повернуть(К + c, прежде[К + c] @ R[К + c].inverted(), P[К + c])
        под = set()
        for с, х in (('Left', 'l'), ('Right', 'r')):
            A = ф['foot_' + х][1]
            цель = Vector((A.x * m, т.пол + т.стопа + (A.y - стопа_н) * m, A.z * m))
            H, Kн = ф['thigh_' + х][1], ф['calf_' + х][1]
            полюс = Kн - (H + A) / 2
            полюс = полюс + (ф['calf_' + х][0] @ F) * 0.05
            цепь(с + 'UpLeg', с + 'Leg', с + 'Foot', цель, полюс)
        if кл.get('кисти'):
            r = рука / рука_н
            # середина плеч — общая точка: кисти держат одно, как у набора
            плечи_н = (ф['upperarm_l'][1] + ф['upperarm_r'][1]) / 2
            плечи = (P[К + 'LeftArm'] + P[К + 'RightArm']) / 2
            for с, х in (('Left', 'l'), ('Right', 'r')):
                W, E, S = ф['hand_' + х][1], ф['lowerarm_' + х][1], ф['upperarm_' + х][1]
                цепь(с + 'Arm', с + 'ForeArm', с + 'Hand', плечи + (W - плечи_н) * r, E - (S + W) / 2)
        out.append({n: Matrix.Translation(P[n]) @ R[n].to_matrix().to_4x4() for n, _ in т.порядок})
    return out


# ============================ запись ============================

def записать(имя, кадры):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=ОСНОВА, automatic_bone_orientation=False)
    sc = bpy.context.scene
    sc.render.fps = ФПС
    а = арматура(sc)
    порядок = кости_по_порядку(а)
    for x in list(bpy.data.actions):
        bpy.data.actions.remove(x)
    if а.animation_data is None:
        а.animation_data_create()
    д = bpy.data.actions.new(имя)
    а.animation_data.action = д
    было = {}
    for b in порядок:
        а.pose.bones[b.name].rotation_mode = 'QUATERNION'
    for i, м in enumerate(кадры):
        for b in порядок:
            if b.parent is None:
                лок = b.matrix_local.inverted() @ м[b.name]
            else:
                лок = (м[b.parent.name] @ b.parent.matrix_local.inverted() @ b.matrix_local).inverted() @ м[b.name]
            q = лок.to_quaternion()
            if b.name in было and q.dot(было[b.name]) < 0:
                q.negate()
            было[b.name] = q.copy()
            pb = а.pose.bones[b.name]
            pb.rotation_quaternion = q
            pb.keyframe_insert('rotation_quaternion', frame=i + 1)
            if b.parent is None:
                pb.location = лок.to_translation()
                pb.keyframe_insert('location', frame=i + 1)
    sc.frame_start, sc.frame_end = 1, len(кадры)
    for o in sc.objects:
        o.select_set(o is а)
    bpy.context.view_layer.objects.active = а
    bpy.ops.export_scene.fbx(filepath=os.path.join(КУДА, имя + '.fbx'), use_selection=True, object_types={'ARMATURE'},
                             add_leaf_bones=False, bake_anim=True, bake_anim_use_all_bones=True,
                             bake_anim_use_nla_strips=False, bake_anim_use_all_actions=False,
                             bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0,
                             apply_unit_scale=True, global_scale=1.0, axis_forward='-Z', axis_up='Y',
                             primary_bone_axis='Y', secondary_bone_axis='X')
    print('[клип]', имя, len(кадры), 'кадров')


# ============================ снимки ============================

def снять(готово):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=МОДЕЛЬ, automatic_bone_orientation=False)
    sc = bpy.context.scene
    а = арматура(sc)
    порядок = кости_по_порядку(а)
    for p in а.pose.bones:
        p.rotation_mode = 'QUATERNION'
    sc.render.engine = 'BLENDER_WORKBENCH'
    sc.display.shading.light = 'STUDIO'
    sc.display.shading.color_type = 'OBJECT'
    sc.display.shading.show_cavity = True
    цвета = {'jacket': (0.25, 0.33, 0.5, 1), 'pants': (0.2, 0.2, 0.22, 1), 'gloves': (0.85, 0.45, 0.2, 1), 'human': (0.85, 0.65, 0.5, 1),
             'boots': (0.15, 0.12, 0.1, 1), 'hat': (0.4, 0.25, 0.2, 1)}
    for o in sc.objects:
        for к, ц in цвета.items():
            if o.name.startswith(к):
                o.color = ц
    sc.render.resolution_x, sc.render.resolution_y = 220, 280
    кам = bpy.data.objects.new('кам', bpy.data.cameras.new('кам'))
    sc.collection.objects.link(кам)
    sc.camera = кам
    кам.data.lens = 45
    рест = {b.name: b.matrix_local.copy() for b in порядок}
    Aм = оси(lambda к: рест[К + к].to_translation())
    мир = а.matrix_world.to_3x3().normalized()
    вперёд, вправо = (мир @ Aм.col[2]).normalized(), (мир @ Aм.col[0] * -1).normalized()
    pel = (а.matrix_world @ рест[К + 'Hips']).to_translation()
    for имя, кадры in готово.items():
        for n in range(8):
            м = кадры[round(n * (len(кадры) - 1) / 7)]
            q_м = {b.name: Aм.to_quaternion() @ м[b.name].to_quaternion() for b in порядок if b.name in м}
            for b in порядок:
                if b.name not in q_м:
                    continue
                r = рест[b.name].to_quaternion()
                rp = рест[b.parent.name].to_quaternion() if b.parent else None
                а.pose.bones[b.name].rotation_quaternion = (r.inverted() @ q_м[b.name] if rp is None
                    else (q_м[b.parent.name] @ rp.inverted() @ r).inverted() @ q_м[b.name])
            # высота бёдер — чтобы видеть присед и падение
            н = (м[К + 'Hips'].to_translation().y - ТЕЛО.бёдра.y) / ТЕЛО.в_метре
            а.pose.bones[К + 'Hips'].location = рест[К + 'Hips'].to_3x3().normalized().inverted() @ (Aм @ (U * н)) / а.matrix_world.to_scale().x
            bpy.context.view_layer.update()
            ц = pel - Vector((0, 0, 0.12))
            for в, (вп, вб) in {'a': (3.2, 0.9), 'b': (0.6, 3.3)}.items():
                кам.location = ц + вперёд * вп + вправо * вб + Vector((0, 0, 0.35))
                кам.rotation_euler = (ц - кам.location).to_track_quat('-Z', 'Y').to_euler()
                sc.render.filepath = os.path.join(КУДА, f'{имя.replace(" ", "_")}_{n:02d}{в}.png')
                bpy.ops.render.render(write_still=True)


def замер(имя, кадры):
    """Бёдра над полом, правая кисть вперёд от бёдер, м, каждые 3 кадра; шов петли, °."""
    м = ТЕЛО.в_метре
    б = [(к[К + 'Hips'].to_translation().y - ТЕЛО.пол) / м for к in кадры]
    р = [(к[К + 'RightHand'].to_translation() - к[К + 'Hips'].to_translation()).z / м for к in кадры]
    шов = max(math.degrees(кадры[0][n].to_quaternion().rotation_difference(кадры[-1][n].to_quaternion()).angle) % 360 for n in кадры[0])
    print('[замер]', имя, 'шов %.0f' % шов, 'бёдра', ' '.join('%.2f' % x for x in б[::3]), '| кисть', ' '.join('%.2f' % x for x in р[::3]))


из_набора = {}
for часть in (1, 2):
    for шаг in (False, True):
        рест_н, клипы = прочесть(часть, шаг)
        for имя, кадры in клипы.items():
            из_набора[имя] = (рест_н, кадры)
ТЕЛО = Тело()
ТЕЛО.в_метре = (ТЕЛО.где[К + 'HeadTop_End'] - ТЕЛО.где[К + 'LeftToeBase']).y / 1.72
готово = {имя: перенести(ТЕЛО, рест_н, кадры, КЛИПЫ[имя][2]) for имя, (рест_н, кадры) in из_набора.items()}
for имя, кадры in готово.items():
    записать(имя, кадры)
    замер(имя, кадры)
if МОДЕЛЬ:
    снять(готово)
