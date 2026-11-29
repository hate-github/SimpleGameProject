# Двоичный FBX с распаковкой массивов: сетки, вершины, многоугольники,
# UV, материалы по граням. Без библиотек, кроме numpy.
import struct, zlib, sys
import numpy as np

TYPES = {b'f': ('f', 4), b'd': ('d', 8), b'l': ('q', 8), b'i': ('i', 4), b'b': ('b', 1)}


def read_node(d, p, wide):
    if wide:
        end, n, plen = struct.unpack_from('<QQQ', d, p); p += 24
    else:
        end, n, plen = struct.unpack_from('<III', d, p); p += 12
    nl = d[p]; p += 1
    if end == 0:
        return None, p + nl
    name = d[p:p + nl].decode('ascii', 'replace'); p += nl
    props = []
    for _ in range(n):
        t = d[p:p + 1]; p += 1
        if t in (b'Y',):
            props.append(struct.unpack_from('<h', d, p)[0]); p += 2
        elif t == b'C':
            props.append(bool(d[p])); p += 1
        elif t == b'I':
            props.append(struct.unpack_from('<i', d, p)[0]); p += 4
        elif t == b'F':
            props.append(struct.unpack_from('<f', d, p)[0]); p += 4
        elif t == b'D':
            props.append(struct.unpack_from('<d', d, p)[0]); p += 8
        elif t == b'L':
            props.append(struct.unpack_from('<q', d, p)[0]); p += 8
        elif t in (b'S', b'R'):
            ln = struct.unpack_from('<I', d, p)[0]; p += 4
            raw = d[p:p + ln]; p += ln
            props.append(raw.decode('utf-8', 'replace') if t == b'S' else raw)
        elif t in TYPES:
            ln, enc, cl = struct.unpack_from('<III', d, p); p += 12
            raw = d[p:p + cl]; p += cl
            if enc == 1:
                raw = zlib.decompress(raw)
            fmt, sz = TYPES[t]
            props.append(np.frombuffer(raw, dtype='<' + fmt, count=ln).copy())
        else:
            raise ValueError(f'тип {t} в {name}')
    kids = []
    while p < end:
        k, p2 = read_node(d, p, wide)
        if k is None:
            p = p2
            break
        kids.append(k); p = p2
    return (name, props, kids), end


def read(path):
    d = open(path, 'rb').read()
    assert d[:20] == b'Kaydara FBX Binary  '
    ver = struct.unpack_from('<I', d, 23)[0]
    wide = ver >= 7500
    p = 27; roots = []
    while p < len(d) - 32:
        n, p2 = read_node(d, p, wide)
        if n is None:
            break
        roots.append(n); p = p2
    return roots


def kid(n, name):
    for k in n[2]:
        if k[0] == name:
            return k
    return None


def kids(n, name):
    return [k for k in n[2] if k[0] == name]


def nm(n):
    return n[1][1].split('\x00')[0] if isinstance(n[1][1], str) else str(n[1][1])


def props70(n):
    out = {}
    p = kid(n, 'Properties70')
    if p:
        for P in kids(p, 'P'):
            out[P[1][0]] = P[1][4:]
    return out


def meshes(path):
    roots = read(path)
    objs = [r for r in roots if r[0] == 'Objects'][0]
    conns = [r for r in roots if r[0] == 'Connections'][0]
    gset = {g[1][0]: g for g in kids(objs, 'Geometry')}
    models = {m[1][0]: m for m in kids(objs, 'Model')}
    mats = {m[1][0]: m for m in kids(objs, 'Material')}
    textures = {t[1][0]: t for t in kids(objs, 'Texture')}
    geo_of, mats_of, tex_of = {}, {}, {}
    parent = {}
    for c in kids(conns, 'C'):
        if c[1][0] != 'OO':
            if c[1][0] == 'OP' and c[1][1] in textures:
                tex_of.setdefault(c[1][2], []).append(textures[c[1][1]])
            continue
        ch, pa = c[1][1], c[1][2]
        if ch in gset and pa in models:
            geo_of[pa] = gset[ch]
        elif ch in mats and pa in models:
            mats_of.setdefault(pa, []).append(mats[ch])
        elif ch in models:
            parent[ch] = pa
    out = []
    for mid, m in models.items():
        if mid not in geo_of:
            continue
        g = geo_of[mid]
        v = kid(g, 'Vertices')[1][0].reshape(-1, 3)
        pv = kid(g, 'PolygonVertexIndex')[1][0]
        polys, cur = [], []
        for x in pv:
            if x < 0:
                cur.append(-x - 1); polys.append(cur); cur = []
            else:
                cur.append(int(x))
        uvl = kid(g, 'LayerElementUV')
        uv = None
        if uvl:
            arr = kid(uvl, 'UV')[1][0].reshape(-1, 2)
            idx = kid(uvl, 'UVIndex')
            mapping = kid(uvl, 'MappingInformationType')[1][0]
            if idx is not None:
                uv = arr[idx[1][0]]
            else:
                uv = arr if mapping == 'ByPolygonVertex' else arr[np.abs(pv) - (pv < 0)]
            uv_name = kid(uvl, 'Name')[1][0] if kid(uvl, 'Name') else ''
        ml = kid(g, 'LayerElementMaterial')
        pmat = np.zeros(len(polys), int)
        if ml:
            a = kid(ml, 'Materials')[1][0]
            pmat = a if len(a) == len(polys) else np.full(len(polys), a[0])
        p70 = props70(m)
        out.append(dict(name=nm(m), v=v, polys=polys, uv=uv, pmat=np.asarray(pmat),
                        mats=[nm(x) for x in mats_of.get(mid, [])],
                        mat_tex={nm(x): [nm(t) for t in tex_of.get(x[1][0], [])] for x in mats_of.get(mid, [])},
                        T=p70.get('Lcl Translation'), R=p70.get('Lcl Rotation'), S=p70.get('Lcl Scaling'),
                        parent=parent.get(mid)))
    return out


if __name__ == '__main__':
    for path in sys.argv[1:]:
        print('==', path)
        for m in meshes(path):
            v = m['v']
            lo, hi = v.min(0), v.max(0)
            ntri = sum(len(p) - 2 for p in m['polys'])
            uvinfo = 'НЕТ UV'
            if m['uv'] is not None:
                u = m['uv']
                uvinfo = f"UV {u.min(0).round(2)}..{u.max(0).round(2)}"
            print(f"  {m['name']}: верш {len(v)}, грани {len(m['polys'])}, тр {ntri}, рамка {(hi-lo).round(3)} от {lo.round(3)}; "
                  f"T {m['T']} R {m['R']} S {m['S']}; {uvinfo}; мат {m['mats']} {m['mat_tex']}; "
                  f"по граням {np.bincount(m['pmat']).tolist()}")
