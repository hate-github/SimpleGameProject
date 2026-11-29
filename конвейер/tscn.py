# Разбор локация.tscn: дерево узлов, коробки (BoxMesh × масштаб) в мировых
# осях, гнёзда (Marker3D). Повторяет `Мир.Разобрать`.
import re, sys, json, math
import numpy as np


def parse(path):
    txt = open(path, encoding='utf-8').read()
    subs = {}
    for m in re.finditer(r'\[sub_resource type="BoxMesh" id="([^"]+)"\]\s*\nsize = Vector3\(([^)]*)\)', txt):
        subs[m.group(1)] = np.array([float(x) for x in m.group(2).split(',')])
    nodes = []
    for m in re.finditer(r'\[node name="([^"]+)" type="([^"]+)"(?: parent="([^"]*)")?[^\]]*\]\n((?:(?!\[)[^\n]*\n)*)', txt):
        name, typ, parent, body = m.group(1), m.group(2), m.group(3), m.group(4)
        props = {}
        for line in body.splitlines():
            if ' = ' in line:
                k, v = line.split(' = ', 1)
                props[k.strip()] = v.strip()
        nodes.append(dict(name=name, type=typ, parent=parent, props=props))
    return subs, nodes


def tr(props):
    t = props.get('transform')
    if t:
        v = [float(x) for x in re.search(r'Transform3D\(([^)]*)\)', t).group(1).split(',')]
        B = np.array(v[:9]).reshape(3, 3)  # строки: xx, xy, xz / yx ... как пишет Godot (колонки базиса по столбцам)
        # Godot пишет Transform3D(x.x, y.x, z.x, x.y, y.y, z.y, x.z, y.z, z.z, o) — матрица по строкам
        M = np.eye(4); M[:3, :3] = B; M[:3, 3] = v[9:12]
        return M
    M = np.eye(4)
    if 'position' in props:
        M[:3, 3] = [float(x) for x in re.search(r'Vector3\(([^)]*)\)', props['position']).group(1).split(',')]
    return M


def boxes(path):
    subs, nodes = parse(path)
    world = {}
    out_boxes, nests = [], []
    for n in nodes:
        p = n['parent']
        key = n['name'] if p is None else (n['name'] if p == '.' else p + '/' + n['name'])
        parentM = np.eye(4) if p is None or p == '.' and False else None
        if p is None:
            M = np.eye(4); group = ''
        else:
            pk = '' if p == '.' else p
            PM = world.get(pk, (np.eye(4), ''))[0] if pk else np.eye(4)
            M = PM @ tr(n['props'])
            group = '' if p == '.' else p.split('/')[0]
        world[key if p is not None else ''] = (M, group)
        if p is None:
            continue
        if n['type'] == 'MeshInstance3D':
            mid = re.search(r'SubResource\("([^"]+)"\)', n['props'].get('mesh', ''))
            if mid and mid.group(1) in subs:
                B = M[:3, :3]
                scale = np.linalg.norm(B, axis=0)
                size = subs[mid.group(1)] * scale
                rotY = math.degrees(math.atan2(B[0, 2] / scale[2], B[2, 2] / scale[2])) if scale[2] else 0
                out_boxes.append(dict(name=n['name'], group=group or n['name'], size=size.tolist(),
                                      pos=M[:3, 3].tolist(), rotY=round(rotY, 3)))
        elif n['type'] == 'Marker3D':
            nests.append(dict(name=n['name'], group=group, pos=M[:3, 3].tolist()))
    return out_boxes, nests


if __name__ == '__main__':
    b, g = boxes(sys.argv[1])
    from collections import Counter
    print('коробок', len(b), 'гнёзд', len(g))
    print('по группам', Counter(x['group'] for x in b).most_common())
    print('повёрнутых', sum(1 for x in b if abs(x['rotY']) > 0.01), [ (x['name'], x['rotY']) for x in b if abs(x['rotY']) > 0.01][:10])
    pre = Counter(re.sub(r'\d+$', '', x['name']) for x in b)
    print('по именам', pre.most_common())
    if len(sys.argv) > 2:
        json.dump(dict(boxes=b, nests=g), open(sys.argv[2], 'w', encoding='utf-8'), ensure_ascii=False)
