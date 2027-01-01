"""Вынос мест игры для Blender: спросить живой мир и записать (29.12.2026).

Автор: «Я хочу, чтобы у меня был перед глазами дом, вокруг него территория, дома рядом с ним… чтобы я точечно
проверял, что в игре не так». Вещи стоят там, где их ставит игра, поэтому спрашивается она сама, а не таблицы.

Зовёт проба: `ком.sh "вынести все"` (`песочница/пробы/игрок_ум.py` → `вынести(гд, папка, имена)`). Игра только
отвечает словами — опись места, потом сетки по частям, — а файлы пишет Python: <место>.json и <место>.bin.
Что из этого двигается, решает `сцены.py собрать`.
"""
import base64, json, os, time

# где стоит место: середина, полуразмах по X и Z, от какой высоты до какой (м) — `Мир.*.cs`, «… = new(300, 0, 0)»
МЕСТА = {
    'дом_и_двор':     (0, 0, -5, 130, 125, -8, 60),
    'магазин':        (300, 0, 0, 40, 15, -3, 12),
    'строительный':   (300, 0, 30, 14, 14, -3, 12),
    'школа':          (-300, 0, 300, 130, 130, -8, 40),
    'больница':       (300, 0, -300, 130, 130, -8, 40),
    'завод_вектор':   (300, 0, 300, 130, 130, -8, 60),
    'склад_жд':       (600, 0, 0, 130, 130, -8, 40),
    'пустырь':        (-300, 0, -300, 130, 130, -8, 40),
    'пепелище':       (-600, 0, -600, 130, 130, -8, 40),
    'садовая':        (0, 0, 600, 170, 170, -8, 40),       # стоит, только когда герой в квартале
    'участок':        (-300, 0, 0, 90, 90, -8, 40),
    'бункер':         (0, -60, 300, 60, 45, -10, 12),
    'квартира_старика': (0, -60, 360, 15, 14, -3, 8),
    'квартира_героя': (5.2, 6.65, 3.3, 5.3, 4.1, -0.2, 2.75),      # герой дома (`Проба_стенд куртка`); собирает её `квартира_героя.py`
}

ОПИСЬ = r'''
	var место = @МЕСТО@
	var мир = null
	for н in дом.get_children():
		if н.get_script() and str(н.get_script().resource_path).ends_with("/Мир.cs"):
			мир = н
	if мир == null:
		return "мира нет"
	var сетки = {}
	var краски = {}
	var картинки = {}
	var вещи = []
	var надписи = []
	var с = Vector3(место.x, место.y, место.z)
	var картинка = func(т):
		if т == null:
			return null
		if картинки.has(т.get_instance_id()):
			return картинки[т.get_instance_id()]
		var п = str(т.resource_path)
		if not п.begins_with("res://") or п.contains("::"):
			return null                     # картинка нарисована кодом — цвет вместо неё
		картинки[т.get_instance_id()] = п
		return п
	var краска = func(м):
		if м == null:
			return ""
		var ключ = str(м.get_instance_id())
		if краски.has(ключ):
			return ключ
		var о = {"вид": м.get_class(), "имя": str(м.resource_name)}
		if м is BaseMaterial3D:
			var ц = м.albedo_color
			о.merge({"цвет": [ц.r, ц.g, ц.b, ц.a], "картинка": картинка.call(м.albedo_texture), "прозрачность": int(м.transparency),
				"кругом": м.uv1_triplanar, "по_миру": м.uv1_world_triplanar, "масштаб": [м.uv1_scale.x, м.uv1_scale.y, м.uv1_scale.z],
				"вершины": м.vertex_color_use_as_albedo, "светит": м.emission_enabled, "без_света": м.shading_mode == 0})
		elif м is ShaderMaterial and м.shader:
			for п in м.shader.get_shader_uniform_list():
				var з = м.get_shader_parameter(п.name)
				if з is Texture2D and not о.has("картинка"):
					о["картинка"] = картинка.call(з)
				elif з is Color and not о.has("цвет"):
					о["цвет"] = [з.r, з.g, з.b, з.a]
		краски[ключ] = о
		return ключ
	var сетка = func(м):
		var ключ = str(м.get_instance_id())
		if not сетки.has(ключ):
			var части = []
			for i in м.get_surface_count():
				части.append(краска.call(м.surface_get_material(i)))
			сетки[ключ] = части
		return ключ
	var т12 = func(т):
		return [т.basis.x.x, т.basis.x.y, т.basis.x.z, т.basis.y.x, т.basis.y.y, т.basis.y.z, т.basis.z.x, т.basis.z.y, т.basis.z.z, т.origin.x, т.origin.y, т.origin.z]
	var люди = 0
	for г in мир.find_children("*", "GeometryInstance3D", true, false):
		if not г.is_visible_in_tree():
			continue
		var p = г.global_position - с
		if abs(p.x) > место.rx or abs(p.z) > место.rz or p.y < место.низ or p.y > место.верх:
			continue
		var цепь = []
		var а = г
		var человек = false
		while а != null and а != мир:
			if а is CharacterBody3D or (а.get_script() and str(а.get_script().resource_path).contains("Сосед3D")):
				человек = true
			if а is Node3D:
				цепь.append([str(а.name), str(а.scene_file_path), т12.call(а.global_transform)])
			а = а.get_parent()
		if человек:
			люди += 1
			continue
		if г is Label3D:
			надписи.append({"текст": г.text, "где": т12.call(г.global_transform), "высота": г.font_size * г.pixel_size, "цвет": [г.modulate.r, г.modulate.g, г.modulate.b, 1], "цепь": цепь})
			continue
		if г is MultiMeshInstance3D:
			if г.multimesh == null or г.multimesh.mesh == null:
				continue
			var места_ = []
			var n = г.multimesh.visible_instance_count if г.multimesh.visible_instance_count >= 0 else г.multimesh.instance_count
			for i in n:
				места_.append(т12.call(г.global_transform * г.multimesh.get_instance_transform(i)))
			вещи.append({"сетка": сетка.call(г.multimesh.mesh), "много": места_, "цепь": цепь, "краски": [краска.call(г.material_override)]})
			continue
		if not (г is MeshInstance3D) or г.mesh == null:
			continue
		var свои = []
		for i in г.mesh.get_surface_count():
			свои.append(краска.call(г.get_active_material(i)))
		вещи.append({"сетка": сетка.call(г.mesh), "где": т12.call(г.global_transform), "цепь": цепь, "краски": свои})
	return JSON.stringify({"место": место, "сетки": сетки, "краски": краски, "вещи": вещи, "надписи": надписи, "людей": люди})
'''

СЕТКИ = r'''
	var о = {}
	for ключ in @КЛЮЧИ@:
		var м = instance_from_id(int(ключ))
		if м == null:
			continue
		var части = []
		for i in м.get_surface_count():
			var а = м.surface_get_arrays(i)
			var ч = {}
			for пара in [["точки", Mesh.ARRAY_VERTEX], ["номера", Mesh.ARRAY_INDEX], ["развёртка", Mesh.ARRAY_TEX_UV], ["цвета", Mesh.ARRAY_COLOR]]:
				if а.size() > пара[1] and а[пара[1]] != null and а[пара[1]].size() > 0:
					ч[пара[0]] = Marshalls.raw_to_base64(а[пара[1]].to_byte_array())
			части.append(ч)
		о[ключ] = части
	return JSON.stringify(о)
'''


def вынести(гд, папка, имена=None, пиши=print):
    os.makedirs(папка, exist_ok=True)
    for имя in имена or МЕСТА:
        if имя.startswith('кв_'):               # квартира, в которой герой сейчас стоит: её сторона дома и этаж
            где = гд('\tvar p = scene_tree.root.get_camera_3d().global_position\n\treturn "%f %f" % [p.x, p.y]\n')
            x, y = map(float, где.split())
            x, y, z, rx, rz, низ, верх = (7.6 if x > 0 else -7.6), 2.8 * int(y / 2.8), 0, 6.3, 8, -0.25, 2.78
        else:
            x, y, z, rx, rz, низ, верх = МЕСТА[имя]
        место = dict(имя=имя, x=x, y=y, z=z, rx=rx, rz=rz, низ=низ, верх=верх)
        ответ = гд(ОПИСЬ.strip('\n').replace('@МЕСТО@', json.dumps(место, ensure_ascii=False)) + '\n', 60000)
        try:
            о = json.loads(ответ)
        except (json.JSONDecodeError, TypeError):
            пиши(имя, '— не вынес:', str(ответ)[:300])
            continue
        if not о['вещи']:
            пиши(имя, '— пусто: места в мире нет')
            continue
        with open(os.path.join(папка, имя + '.bin'), 'wb') as бин:
            очередь, где = list(о['сетки']), {}
            while очередь:
                пачка, очередь = очередь[:25], очередь[25:]
                части = json.loads(гд(СЕТКИ.strip('\n').replace('@КЛЮЧИ@', json.dumps(пачка)) + '\n', 60000))
                for ключ, куски in части.items():
                    где[ключ] = []
                    for краска, кусок in zip(о['сетки'][ключ], куски):
                        место_в = {'краска': краска}
                        for что, б64 in кусок.items():
                            б = base64.b64decode(б64)
                            место_в[что] = [бин.tell(), len(б)]
                            бин.write(б)
                        где[ключ].append(место_в)
            о['сетки'] = где
        with open(os.path.join(папка, имя + '.json'), 'w', encoding='utf-8') as ф:
            json.dump(о, ф, ensure_ascii=False)
        пиши(f"{имя}: вещей {len(о['вещи'])}, сеток {len(о['сетки'])}, красок {len(о['краски'])}, надписей {len(о['надписи'])}, "
             f"людей пропущено {о['людей']}, {os.path.getsize(os.path.join(папка, имя + '.bin')) / 1048576:.1f} МБ")
