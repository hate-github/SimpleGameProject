# Район блоками в Blender: лист карты на земле, на каждом его прямоугольнике — дом в свой рост (31.12.2026).
#
# Автор: «пока что выполнив в виде блоков постановку эту… где прямоугольники должны быть здания». Что где стоит
# и куда пускать — `город_план.py`; здесь только сцена. Готовый файл НЕ ПЕРЕЗАПИСЫВАЕТСЯ: его правит автор.
# Что он сдвинул, убрал и переименовал, читает `сцены.py прочесть` (метки «было», «опись» — те же, что у прочих мест).
#
#   python -X utf8 конвейер/город_блоками.py [куда.blend]        позовёт Blender сам: в его питоне нет PIL
#
# Оси: x — на восток, y — на север, метры; ноль — середина нашего дома.
import json
import math
import os
import subprocess
import sys

ЗДЕСЬ = os.path.dirname(os.path.abspath(__file__))
BLENDER = r'C:\Program Files (x86)\Steam\steamapps\common\Blender\blender.exe'


def снаружи():
    """Обычный питон: таблица и подложка — во временную папку, потом Blender."""
    import tempfile
    sys.path.insert(0, ЗДЕСЬ)
    import город_план as г
    куда = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else os.path.join(ЗДЕСЬ, '..', '..', 'сцены_blender', 'город.blend')
    куда = os.path.normpath(куда)
    if os.path.exists(куда):
        sys.exit(f'{куда} уже есть: его мог править автор, не перезаписываю')
    with tempfile.TemporaryDirectory() as т:
        г.подложка(20).save(os.path.join(т, 'лист.jpg'), quality=88)
        список = [dict(д, высота=г.высота(д)) for д in г.дома()]
        with open(os.path.join(т, 'дома.json'), 'w', encoding='utf-8') as ф:
            json.dump(dict(дома=список, метров=г.МЕТРОВ, дом=г.ДОМ, лист=(г.Ш, г.В), цвета=г.ЦВЕТА, закрыт=г.ЗАКРЫТ,
                           кварталы=[к[0] for к in г.КВАРТАЛЫ]), ф, ensure_ascii=False)
        sys.exit(subprocess.call([BLENDER, '-b', '--factory-startup', '--python-exit-code', '1', '-P', os.path.abspath(__file__), '--', т, куда]))


def внутри(папка, куда):
    import bpy
    from mathutils import Matrix, Vector
    sys.path.insert(0, ЗДЕСЬ)
    import сцены as с
    with open(os.path.join(папка, 'дома.json'), encoding='utf-8') as ф:
        д_ = json.load(ф)
    М, (дx, дy), (ш, в) = д_['метров'], д_['дом'], д_['лист']
    с.чисто()
    сцена = bpy.context.scene

    def краска(имя, цвет):
        м = bpy.data.materials.new(имя)
        лин = [((ч / 255) / 12.92 if ч / 255 <= 0.04045 else ((ч / 255 + 0.055) / 1.055) ** 2.4) for ч in цвет]
        м.diffuse_color = (*лин, 1)
        м.use_nodes = True
        н = next(н for н in м.node_tree.nodes if н.type == 'BSDF_PRINCIPLED')
        н.inputs['Base Color'].default_value = (*лин, 1)
        н.inputs['Roughness'].default_value = 0.9
        return м

    краски = {что: краска(что, ц) for что, ц in д_['цвета'].items()}
    чёрная, белая = краска('цифры', (24, 20, 18)), краска('цифры светлые', (250, 246, 236))

    # земля — сам лист карты
    к = с.коллекция('карта на земле')
    x0, x1, y0, y1 = -дx * М, (ш - дx) * М, (дy - в) * М, дy * М
    сетка = bpy.data.meshes.new('карта')
    сетка.from_pydata([(x0, y0, 0), (x1, y0, 0), (x1, y1, 0), (x0, y1, 0)], [], [(0, 1, 2, 3)])
    ув = сетка.uv_layers.new(name='UV')
    for i, т in enumerate(((0, 0), (1, 0), (1, 1), (0, 1))):
        ув.data[i].uv = т
    м = bpy.data.materials.new('карта')
    м.use_nodes = True
    н = next(н for н in м.node_tree.nodes if н.type == 'BSDF_PRINCIPLED')
    н.inputs['Roughness'].default_value = 1.0
    к_ = м.node_tree.nodes.new('ShaderNodeTexImage')
    к_.image = bpy.data.images.load(os.path.join(папка, 'лист.jpg'))
    к_.image.name = 'лист карты'
    к_.image.pack()
    м.node_tree.links.new(к_.outputs['Color'], н.inputs['Base Color'])
    м.node_tree.nodes.active = к_
    сетка.materials.append(м)
    о = bpy.data.objects.new('· карта', сетка)
    о.hide_select = True
    к.objects.link(о)

    коллекции = {}
    for i, имя in enumerate(['наш дом', 'места', *д_['кварталы']]):
        коллекции[имя] = с.коллекция(имя if i < 2 else f'квартал {имя}')
    опись = {}

    def цифры(д, родитель, что):
        """Номер на крыше: едет вместе с домом, сам не выделяется."""
        т = bpy.data.curves.new('цифры', 'FONT')
        т.body = str(д['номер'])
        т.align_x, т.align_y = 'CENTER', 'CENTER'
        т.size = min(2 * min(д['а'], д['б']) * М * 0.95, 9.0)
        т.materials.append(чёрная if что == д_['закрыт'] else белая)
        вр = bpy.data.objects.new('цифры', т)
        сцена.collection.objects.link(вр)
        bpy.context.view_layer.update()
        сетка = bpy.data.meshes.new_from_object(вр.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        bpy.data.objects.remove(вр)
        о = bpy.data.objects.new(f'· {д["номер"]}', сетка)
        о.parent = родитель
        # читается с юга: сколько повернули дом, столько назад
        о.matrix_parent_inverse = Matrix.Identity(4)
        о.matrix_local = Matrix.Translation((0, 0, д['высота'] + 0.15)) @ Matrix.Rotation(-родитель.rotation_euler.z, 4, 'Z')
        о.hide_select = True
        return о

    имена = {}
    for д in д_['дома']:
        а, б, h = д['а'] * М, д['б'] * М, д['высота']
        верх = [(x, y, h) for x, y in ((-а, -б), (а, -б), (а, б), (-а, б))]
        низ = [(x, y, 0) for x, y, _ in верх]
        грани = [(3, 2, 1, 0), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
        if д['вид'] == 'частный':                          # двускатная крыша: видно, что изба, а не ларёк
            верх = [(x, y, h * 0.6) for x, y, _ in верх]
            точки = низ + верх + [(-а, 0, h), (а, 0, h)]
            грани += [(4, 5, 9, 8), (6, 7, 8, 9), (5, 6, 9), (7, 4, 8)]
        else:
            точки = низ + верх
            грани.append((4, 5, 6, 7))
        сетка = bpy.data.meshes.new(д['имя'])
        сетка.from_pydata(точки, [], грани)
        сетка.materials.append(краски[д['что']])
        имя = д['имя']
        имена[имя] = имена.get(имя, 0) + 1
        if имена[имя] > 1:
            имя = f'{имя}, корпус {имена[имя]}'
        о = bpy.data.objects.new(имя, сетка)
        о.location = ((д['x'] - дx) * М, (дy - д['y']) * М, 0)
        о.rotation_euler.z = -д['угол']
        о.lock_location[2] = True                          # по земле, а не в небо
        о.show_name = д['что'] != д_['закрыт']
        о['было'], о['имя'], о['место'], о['сдвиг'], о['вещь'] = True, имя, д['квартал'], [0.0, 0.0, 0.0], д['вид'] or 'здание'
        к = коллекции[д['квартал']]
        к.objects.link(о)
        опись[имя] = [*(float(ч) for ч in о.location), math.degrees(о.rotation_euler.z), д['квартал'], имя, [0.0, 0.0, 0.0]]
        if д['номер']:
            к.objects.link(цифры(д, о, д['что']))

    # кубики автора: ростом с дом, подписываются через F2
    к = с.коллекция('МОИ КУБИКИ')
    м = краска('кубик', (242, 137, 64))
    for i in range(12):
        сетка = bpy.data.meshes.new('кубик')
        сетка.from_pydata([(x, y, z) for x in (-5, 5) for y in (-5, 5) for z in (0, 8)], [],
                          [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)])
        сетка.materials.append(м)
        о = bpy.data.objects.new(f'кубик {i + 1}', сетка)
        о.location = (x0 + 20 + i * 16, y0 - 20, 0)
        о['кубик'] = [float(v) for v in о.location]
        о.show_name = True
        к.objects.link(о)

    солнце = bpy.data.objects.new('· солнце', bpy.data.lights.new('солнце', 'SUN'))
    солнце.data.energy, солнце.rotation_euler = 3.2, (math.radians(48), 0, math.radians(38))
    камера = bpy.data.objects.new('· камера', bpy.data.cameras.new('камера'))
    камера.data.lens, камера.data.clip_end = 35, 3000
    середина, откуда = Vector(((x0 + x1) / 2, (y0 + y1) / 2 - 12, 0)), Vector(((x0 + x1) / 2, y0 - 175, 420))
    камера.location, камера.rotation_euler = откуда, (середина - откуда).to_track_quat('-Z', 'Y').to_euler()
    к = с.коллекция('свет и камера')
    for о in (солнце, камера):
        о.hide_select = True
        к.objects.link(о)
    сцена.camera = камера
    сцена.world.use_nodes = True
    next(н for н in сцена.world.node_tree.nodes if н.type == 'BACKGROUND').inputs[0].default_value = (0.62, 0.68, 0.76, 1)
    сцена['опись'], сцена['что'] = json.dumps(опись, ensure_ascii=False), 'город'
    с.вид_окна(середина, 520, 42)
    с.сохранить(куда)
    print('домов', len(опись), '→', куда)


if __name__ == '__main__':
    if '--' in sys.argv:
        внутри(*sys.argv[sys.argv.index('--') + 1:])
    else:
        снаружи()
