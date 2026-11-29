# Blender без окна: проверить модели автора — размеры, нормали, дыры, двойные вершины.
# blender -b --factory-startup -P мебель_проверка.py -- <fbx>...
import bpy, bmesh, sys
from mathutils import Vector

files = sys.argv[sys.argv.index('--') + 1:]
for f in files:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=f)
    print('==', f.split('/')[-1].split('\\')[-1])
    lo = Vector((1e9,) * 3); hi = Vector((-1e9,) * 3)
    for o in bpy.context.scene.objects:
        if o.type != 'MESH':
            print('  не сетка:', o.name, o.type)
            continue
        bm = bmesh.new()
        bm.from_mesh(o.data)
        bm.transform(o.matrix_world)
        for v in bm.verts:
            lo = Vector(map(min, lo, v.co)); hi = Vector(map(max, hi, v.co))
        vol = bm.calc_volume(signed=True)
        nonman = sum(1 for e in bm.edges if not e.is_manifold)
        wire = sum(1 for e in bm.edges if e.is_wire)
        bad_wind = sum(1 for e in bm.edges if e.is_manifold and not e.is_contiguous)
        loose = sum(1 for v in bm.verts if not v.link_edges)
        zero = sum(1 for fa in bm.faces if fa.calc_area() < 1e-9)
        ngons = sum(1 for fa in bm.faces if len(fa.verts) > 4)
        before = len(bm.verts)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
        dbl = before - len(bm.verts)
        # наружу ли нормали: у замкнутой сетки объём со знаком > 0
        closed = nonman == 0
        mats = [s.material.name if s.material else '—' for s in o.material_slots]
        print(f'  {o.name}: граней {len(o.data.polygons)}, замкнута {closed}, объём со знаком {vol:.4f}'
              f'{"  НАИЗНАНКУ" if closed and vol < 0 else ""}; несогласованных рёбер {bad_wind}; '
              f'открытых рёбер {nonman}; висячих рёбер {wire}; отдельных вершин {loose}; нулевых граней {zero}; '
              f'n-угольников {ngons}; двойных вершин {dbl}; материалы {mats}; uv {[u.name for u in o.data.uv_layers]}')
        bm.free()
    print(f'  рамка всего (м, Blender): {tuple(round(x, 3) for x in (hi - lo))}, низ z={lo.z:.3f}')
