"""Prepare Rodin GLB sheets for Unity in background Blender.

blender --background --factory-startup --python rodin_process.py -- SRC_DIR STAGING_DIR PREVIEW_DIR [set_id ...]

For every sheet: weld vertices, split into loose parts, drop the scale silhouettes, name parts,
decimate, set the pivot to the bottom centre, apply a real-world scale, downscale textures,
pack a URP/Lit metallic-smoothness map and export one FBX per part plus a preview GLB.
"""
import json
import math
import os
import sys
import traceback

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

# Part centres come from the glTF file (Y up); Blender imports them as (x, -z, y).
SETS = {
    'tandoor_a': {
        'src': 'OLAM_31MB.glb', 'tex': 2048,
        'scale': ('part_height', 'body_left', 0.90),
        'parts': [('body_right', (0.32, -0.29, 0.02), 6000), ('body_left', (-0.32, -0.29, 0.02), 6000),
                  ('cone_black', (0.80, -0.29, 0.00), 2000), ('top', (0.29, 0.40, -0.07), 3000),
                  (None, (-0.83, -0.23, 0.02), 0)],
    },
    'tandoor_b': {
        'src': 'OLAM_extra_33MB.glb', 'tex': 2048,
        'scale': ('part_height', 'body_left', 0.90),
        'parts': [('body_right', (0.33, -0.30, 0.00), 6000), ('body_left', (-0.33, -0.30, -0.05), 6000),
                  ('top', (0.32, 0.42, -0.08), 3000), ('cone_black', (0.82, -0.32, -0.02), 2000),
                  (None, (-0.83, -0.25, 0.03), 0), ('chunk', (-0.06, -0.58, 0.22), 600)],
    },
    'work_table': {
        'src': 'OLAM_15MB.glb', 'tex': 1024,
        'scale': ('tabletop', 'table_with_log', 0.78),
        'parts': [('table_with_log', (0.00, 0.01, 0.00), 6000), (None, (0.00, -0.48, 0.04), 0)],
    },
    'non_stack': {
        'src': 'OLAM_10MB.glb', 'tex': 1024,
        'scale': ('part_width', 'non_stack', 0.30),
        'parts': [('non_stack', (0.00, 0.00, 0.00), 4000)],
    },
    'tulip_greigii': {
        'src': 'OLAM_extra7_31.9MB.glb', 'tex': 1024,
        # высота растения 20–40 см (RHS, gardenia.net, GRIN Czech) — берём 0,3 м
        'scale': ('part_height', 'a', 0.30),
        'parts': [('a', (-0.66, -0.01, 0.02), 3000), ('b', (-0.12, -0.02, -0.04), 3000),
                  ('c', (0.37, -0.02, -0.01), 3000), ('flower', (0.76, 0.24, -0.03), 1500)],
    },
    'saxaul_black': {
        # Исходник — 6,5 млн tris, напрямую Blender его не берёт (импорт > 5 ГБ памяти). Поэтому:
        # glb_split.py → куски, rodin_chunk.py → упрощение каждого, rodin_merge.py → этот файл (~80k tris)
        # в SRC_DIR. Альтернатива для машины с 8+ ГБ свободной памяти: 'pre_decimate': 56000 на исходнике.
        'src': 'OLAM_extra6_204.1MB.glb', 'tex': 2048,
        # чёрный саксаул обычно 4–9 м, до 12 м (БСЭ, Википедия) — берём нижнюю границу, 4 м
        'scale': ('part_height', 'large', 4.0),
        'parts': [('large', (-0.14, -0.01, 0.01), 40000), ('small', (0.75, -0.30, 0.00), 15000),
                  (None, (-0.85, -0.15, 0.02), 0)],
    },
    'snow_leopard': {
        'src': 'OLAM_extra2_32.9MB.glb', 'tex': 2048,
        # самая высокая стоящая поза — 0,66 м по макушке, тогда холка ≈ 0,56 м (Toronto Zoo, WLT)
        'scale': ('max_height', None, 0.66),
        'parts': [('stand', (0.21, -0.00, -0.73), 20000), ('stand_look', (-0.30, -0.00, -0.72), 20000),
                  ('walk', (-0.03, -0.06, 0.23), 20000), ('crouch', (0.28, -0.07, 0.20), 20000),
                  ('lie', (0.13, -0.11, 0.87), 20000),
                  (None, (-0.33, -0.03, 0.32), 0), (None, (-0.38, -0.01, 0.40), 0)],
    },
    'toprak_ruins': {
        # руины из сырцового кирпича на песчаных холмиках: длинная стена с проломом, торец стены, столб
        'src': 'OLAM_extra5_38.5MB.glb', 'tex': 2048,
        # масштаб — под раскладку сцены ToprakKala: длинная стена 2,2 м, как куб Ruin_Wall_L;
        # один множитель на весь набор, чтобы кирпичи у частей совпадали
        'scale': ('part_width', 'wall_long', 2.2),
        'parts': [('wall_long', (-0.38, 0.59, 0.00), 8000), ('wall_end', (0.60, 0.59, 0.00), 6000),
                  ('pillar', (0.55, -0.05, 0.00), 4000)],
    },
    # --- batch 2026-10-30 (Cursor, лимиты Claude): одиночные листы Rodin ---
    'toprak_ruin_breach': {
        'src': 'OLAM_toprak_ruin_breach.glb', 'tex': 2048,
        'scale': ('part_height', 'main', 1.8),
        'parts': [('main', None, 10000)],
    },
    'eremurus_yellow': {
        'src': 'OLAM_eremurus_yellow.glb', 'tex': 1024,
        'scale': ('part_height', 'main', 1.5),
        'parts': [('main', None, 12000)],
    },
    'toadhead_agama': {
        # ушастая круглоголовка — batch_16. Файл, который в пакете назвали OLAM_toadhead_agama.glb, оказался вараном
        # (он теперь OLAM_desert_monitor.glb). У круглоголовок длина с хвостом 7–23 см, ушастая — самая крупная (БСЭ)
        'src': '_batch_2026-10-30/batch_16_7B3C7A6D.glb', 'tex': 1024,
        'scale': ('part_width', 'main', 0.22),
        'parts': [('main', None, 8000)],
    },
    'desert_monitor': {
        # серый варан: длина до 1,3 м (БСЭ). Отдельный кусок перед мордой — раздвоенный язык в полметра, он выброшен
        'src': 'OLAM_desert_monitor.glb', 'tex': 2048, 'inside_main_only': True,
        'scale': ('part_width', 'main', 1.3),
        'parts': [('main', None, 15000)],
    },
    'juzgun': {
        'src': 'OLAM_juzgun.glb', 'tex': 2048,
        'scale': ('part_height', 'main', 1.2),
        'parts': [('main', None, 18000)],
    },
    'archa_juniper_young': {
        'src': 'OLAM_archa_juniper_young.glb', 'tex': 1024,
        'scale': ('part_height', 'main', 1.8),
        'parts': [('main', None, 10000)],
    },
    'eremurus_pink': {
        'src': 'OLAM_eremurus_pink.glb', 'tex': 1024,
        'scale': ('part_height', 'main', 1.6),
        'parts': [('main', None, 12000)],
    },
    'tulip_uzbekistanica': {
        'src': 'OLAM_tulip_uzbekistanica.glb', 'tex': 1024,
        'scale': ('part_height', 'main', 0.35),
        'parts': [('main', None, 12000)],
    },
    'malus_sieversii': {
        'src': 'OLAM_malus_sieversii.glb', 'tex': 2048,
        'scale': ('part_height', 'main', 4.0),
        'parts': [('main', None, 25000)],
    },
    'turanga': {
        'src': 'OLAM_turanga.glb', 'tex': 2048,
        'scale': ('part_height', 'main', 8.0),
        'parts': [('main', None, 30000)],
    },
    'bukhara_deer': {
        # олень с рогами: по высоте 1,3 м (как было) он вдвое меньше настоящего. У благородного оленя холка
        # около 1,2 м (БСЭ); по длине модели 2,1 м холка выходит ≈ 1,15 м, с рогами — около 2 м
        'src': 'OLAM_bukhara_deer.glb', 'tex': 2048,
        'scale': ('part_width', 'main', 2.1),
        'parts': [('main', None, 20000)],
    },
    'turanga_alt': {
        'src': 'OLAM_turanga_alt.glb', 'tex': 2048,
        'scale': ('part_height', 'main', 6.0),
        'parts': [('main', None, 22000)],
    },
    'tugai_reed': {
        'src': 'OLAM_tugai_reed.glb', 'tex': 1024,
        'scale': ('part_height', 'main', 2.5),
        'parts': [('main', None, 12000)],
    },
    'kitchen_pestle': {
        'src': 'OLAM_kitchen_pestle.glb', 'tex': 1024,
        'scale': ('part_height', 'main', 0.35),
        'parts': [('main', None, 4000)],
    },
    'kitchen_clay_stove': {
        'src': 'OLAM_kitchen_clay_stove.glb', 'tex': 1024,
        'scale': ('part_height', 'main', 0.45),
        'parts': [('main', None, 8000)],
    },
    'kitchen_dastarkhan': {
        'src': 'OLAM_kitchen_dastarkhan.glb', 'tex': 2048,
        'scale': ('part_height', 'main', 0.55),
        'parts': [('main', None, 15000)],
    },
    'herbarium_journal': {
        'src': 'OLAM_herbarium_journal.glb', 'tex': 1024,
        'scale': ('part_height', 'main', 0.25),
        'parts': [('main', None, 8000)],
    },
    # --- пакет 2026-10-30, опознано Claude Code; размеры — под игру, где не сказано иное ---
    'water_bowl': {
        # глиняная миска с водой (extra4) для шага «смочить тесто»; поперечник как у триггера миски, 0,3 м
        'src': 'OLAM_extra4_29.1MB.glb', 'tex': 1024, 'cut_above': 0.17,
        'scale': ('part_width', 'main', 0.30),
        'parts': [('main', None, 8000)],
    },
    'baker_cushion': {
        # подушка пекаря (рапида) — купол снизу, стёганая спинка с ручками сверху; 0,32 м, как в миссии
        'src': '_batch_2026-10-30/batch_07_A3B3DB8A.glb', 'tex': 1024,
        'scale': ('part_width', 'main', 0.32),
        'parts': [('main', None, 6000)],
    },
    'kitchen_barrel': {
        'src': '_batch_2026-10-30/batch_04_B2EF9808.glb', 'tex': 1024,
        'scale': ('part_height', 'main', 0.6),
        'parts': [('main', None, 6000)],
    },
    'camera_trap': {
        # фотоловушка на столбе — тропа барса
        'src': '_batch_2026-10-30/batch_17_C1667063.glb', 'tex': 1024,
        'scale': ('part_height', 'main', 1.3),
        'parts': [('main', None, 6000)],
    },
    'mossy_boulder': {
        'src': '_batch_2026-10-30/batch_19_023FF9E5.glb', 'tex': 2048,
        'scale': ('part_width', 'main', 1.4),
        'parts': [('main', None, 6000)],
    },
    'eco_scanner': {
        # ручной эко-сканер натуралиста — модель для EcoScanner (Cursor)
        'src': '_batch_2026-10-30/batch_21_B3E879E1.glb', 'tex': 1024,
        'scale': ('part_height', 'main', 0.18),
        'parts': [('main', None, 4000)],
    },
    'flashlight': {
        # фонарик для ночной тропы — модель для Cursor
        'src': '_batch_2026-10-30/batch_26_5A7AA782.glb', 'tex': 1024,
        'scale': ('part_height', 'main', 0.2),
        'parts': [('main', None, 3000)],
    },
    'hub_doors': {
        # резные двери в раме — архитектура хаба (не предмет миссии)
        'src': '_batch_2026-10-30/batch_03_BA17E775.glb', 'tex': 2048,
        'scale': ('part_height', 'main', 2.3),
        'parts': [('main', None, 10000)],
    },
    # --- batch 2026-11-01: стены музея/тандыра + чинара/навес (Cursor) ---
    'museum_wall_long': {
        'src': 'OLAM_museum_wall_long.glb', 'tex': 2048,
        'scale': ('part_width', 'main', 6.0),
        'parts': [('main', None, 12000)],
    },
    'museum_wall_gate': {
        'src': 'OLAM_museum_wall_gate.glb', 'tex': 2048,
        'scale': ('part_height', 'main', 2.6),
        'parts': [('main', None, 10000)],
    },
    'tandoor_wall_plain': {
        'src': 'OLAM_tandoor_wall_plain.glb', 'tex': 2048,
        'scale': ('part_height', 'main', 2.55),
        'parts': [('main', None, 10000)],
    },
    'tandoor_wall_entrance': {
        'src': 'OLAM_tandoor_wall_entrance.glb', 'tex': 2048,
        'scale': ('part_height', 'main', 2.55),
        'parts': [('main', None, 10000)],
    },
    'tandoor_wall_niche': {
        'src': 'OLAM_tandoor_wall_niche.glb', 'tex': 2048,
        'scale': ('part_height', 'main', 2.55),
        'parts': [('main', None, 10000)],
    },
    # REJECT: Rodin отдал «гриб»/юрту вместо камышовой перголы (было OLAM_reed_pergola.glb).
    # Архив: Models/Rodin/Rejected/rodin_reject_mushroom_yurt/
    'kitchen_firewood': {
        'src': 'OLAM_kitchen_firewood.glb', 'tex': 1024,
        'scale': ('part_width', 'main', 0.40),
        'parts': [('main', None, 8000)],
    },
    'tree_chinar_hub': {
        'src': 'OLAM_tree_chinar_hub.glb', 'tex': 2048,
        'scale': ('part_height', 'main', 5.5),
        'parts': [('main', None, 25000)],
    },
}


def tris_of(obj):
    obj.data.calc_loop_triangles()
    return len(obj.data.loop_triangles)


def world_bbox(obj):
    """Bounding box from the vertices themselves: obj.bound_box goes stale after mesh edits."""
    co = np.empty(len(obj.data.vertices) * 3, dtype=np.float64)
    obj.data.vertices.foreach_get('co', co)
    co = co.reshape(-1, 3)
    m = np.array(obj.matrix_world)
    co = co @ m[:3, :3].T + m[:3, 3]
    return Vector(co.min(axis=0)), Vector(co.max(axis=0))


def select_only(obj):
    bpy.context.view_layer.update()
    for o in list(bpy.context.view_layer.objects):
        if o is not None and o != obj:
            o.select_set(False)
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def tabletop_height(obj):
    """Height of the largest horizontal up-facing surface above 30 % of the object's height."""
    lo, hi = world_bbox(obj)
    height = hi.z - lo.z
    bins = {}
    for p in obj.data.polygons:
        if p.normal.z > 0.95:
            b = round((p.center.z - lo.z) / (height / 200))
            bins[b] = bins.get(b, 0.0) + p.area
    cand = [(a, b) for b, a in bins.items() if b * height / 200 > 0.3 * height]
    return max(cand)[1] * height / 200 if cand else height


def image_roles(mat):
    """Map 'base' / 'normal' / 'mr' to the image texture nodes feeding the Principled BSDF."""
    roles = {}
    for node in mat.node_tree.nodes:
        if node.type != 'TEX_IMAGE' or node.image is None:
            continue
        frontier, seen = [node], set()
        while frontier:
            n = frontier.pop()
            if n.name in seen:
                continue
            seen.add(n.name)
            for out in n.outputs:
                for link in out.links:
                    to = link.to_node
                    if to.type == 'BSDF_PRINCIPLED':
                        sock = link.to_socket.name
                        if sock == 'Base Color':
                            roles['base'] = node.image
                        elif sock in ('Metallic', 'Roughness'):
                            roles['mr'] = node.image
                        elif sock == 'Normal':
                            roles['normal'] = node.image
                    else:
                        frontier.append(to)
    return roles


def save_pixels(name, size, pixels, path, colorspace):
    img = bpy.data.images.new(name, size, size, alpha=True)
    img.colorspace_settings.name = colorspace
    img.alpha_mode = 'STRAIGHT'
    img.pixels.foreach_set(pixels.ravel())
    img.filepath_raw = path
    img.file_format = 'PNG'
    img.save()


def read_scaled(img, size):
    if tuple(img.size) != (size, size):
        img.scale(size, size)
    px = np.empty(size * size * 4, dtype=np.float32)
    img.pixels.foreach_get(px)
    return px.reshape(size, size, 4)


def process(set_id, cfg, src_dir, staging, preview_dir):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    # Очень плотные листы: вершины склеиваются уже при импорте и вся сетка один раз
    # упрощается до разделения, чтобы BMesh строился только один раз (экономия памяти).
    heavy = 'pre_decimate' in cfg
    bpy.ops.import_scene.gltf(filepath=os.path.join(src_dir, cfg['src']), merge_vertices=heavy)
    meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    assert len(meshes) == 1, f'{set_id}: expected one mesh, got {len(meshes)}'
    obj = meshes[0]
    obj.parent = None
    select_only(obj)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    try:
        with bpy.context.temp_override(object=obj, active_object=obj):
            bpy.ops.mesh.customdata_custom_splitnormals_clear()
    except RuntimeError:
        pass
    if heavy:
        mod = obj.modifiers.new('PreDecimate', 'DECIMATE')
        mod.ratio = cfg['pre_decimate'] / tris_of(obj)
        mod.use_collapse_triangulate = True
        bpy.ops.object.modifier_apply(modifier=mod.name)
    else:
        bm = bmesh.new()
        bm.from_mesh(obj.data)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0005)
        bm.to_mesh(obj.data)
        bm.free()
    if 'cut_above' in cfg:
        # силуэт человека сросся с моделью (миска extra4): всё выше отметки по высоте Blender Z удаляем
        bm = bmesh.new()
        bm.from_mesh(obj.data)
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.calc_center_median().z > cfg['cut_above']], context='FACES')
        bm.to_mesh(obj.data)
        bm.free()
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.separate(type='LOOSE')
    bpy.ops.object.mode_set(mode='OBJECT')

    pieces = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    named, report = {}, {'set': set_id, 'src': cfg['src'], 'parts': [], 'dropped': [], 'unmatched': []}
    # c=None → одиночный лист Rodin: на нём одна модель, и это все куски вместе. Лепестки, листья, хвост,
    # ветви у Rodin — отдельные куски; если брать только крупнейший, модель их теряет (цветы тюльпана,
    # хвост ящерицы, ветви яблони). Выбрасывается только мелкий мусор.
    auto_parts = [(name, target) for name, c, target in cfg['parts'] if c is None and name is not None]
    expected = [(name, Vector((c[0], -c[2], c[1])), target)
                for name, c, target in cfg['parts'] if c is not None]
    if auto_parts and pieces:
        name, target = auto_parts[0]
        keep = [p for p in pieces if tris_of(p) >= 50]
        for piece in pieces:
            if piece not in keep:
                report['dropped'].append({'tris': tris_of(piece), 'auto': True})
                bpy.data.objects.remove(piece, do_unlink=True)
        main = max(keep, key=tris_of)
        if cfg.get('inside_main_only'):
            # кусок, чей центр вне габаритов основного, — не часть модели (у варана — язык длиной в полметра)
            lo, hi = world_bbox(main)
            for piece in [p for p in keep if p is not main]:
                plo, phi = world_bbox(piece)
                c = (plo + phi) / 2
                if not all(lo[i] <= c[i] <= hi[i] for i in range(3)):
                    report['dropped'].append({'tris': tris_of(piece), 'outside_main': True})
                    keep.remove(piece)
                    bpy.data.objects.remove(piece, do_unlink=True)
        if len(keep) > 1:
            bpy.context.view_layer.update()
            for o in list(bpy.context.view_layer.objects):
                o.select_set(o in keep)
            bpy.context.view_layer.objects.active = main
            bpy.ops.object.join()
        main.name = main.data.name = f'{set_id}_{name}'
        named[name] = (main, target)
        report['joined_pieces'] = len(keep)
        pieces = []
    for piece in pieces:
        lo, hi = world_bbox(piece)
        centre = (lo + hi) / 2
        best = min(expected, key=lambda e: (e[1] - centre).length)
        # одиночные листы: допуск шире (0.5), иначе центр bbox часто чуть смещён
        tol = 0.5 if len(expected) == 1 else 0.08
        if (best[1] - centre).length > tol or tris_of(piece) < 150:
            report['unmatched'].append({'tris': tris_of(piece), 'centre': [round(v, 3) for v in centre]})
            bpy.data.objects.remove(piece, do_unlink=True)
            continue
        if best[0] is None:
            report['dropped'].append({'tris': tris_of(piece), 'size': [round(v, 3) for v in hi - lo]})
            bpy.data.objects.remove(piece, do_unlink=True)
            continue
        assert best[0] not in named, f'{set_id}: two pieces match {best[0]}'
        piece.name = piece.data.name = f'{set_id}_{best[0]}'
        named[best[0]] = (piece, best[2])

    mode, ref, metres = cfg['scale']
    if mode == 'part_height':
        lo, hi = world_bbox(named[ref][0])
        factor = metres / (hi.z - lo.z)
    elif mode == 'part_width':
        lo, hi = world_bbox(named[ref][0])
        factor = metres / max(hi.x - lo.x, hi.y - lo.y)
    elif mode == 'tabletop':
        factor = metres / tabletop_height(named[ref][0])
    else:
        factor = metres / max(world_bbox(p)[1].z - world_bbox(p)[0].z for p, _ in named.values())
    report['scale_factor'] = round(factor, 4)

    mat = named[next(iter(named))][0].data.materials[0]
    mat.name = f'{set_id}_Mat'
    roles = image_roles(mat)
    out_dir = os.path.join(staging, set_id)
    os.makedirs(out_dir, exist_ok=True)
    size = cfg['tex']
    base = read_scaled(roles['base'], size)
    save_pixels(f'{set_id}_BaseColor', size, base, os.path.join(out_dir, f'{set_id}_BaseColor.png'), 'sRGB')
    if 'normal' in roles:
        nrm = read_scaled(roles['normal'], size)
        save_pixels(f'{set_id}_Normal', size, nrm, os.path.join(out_dir, f'{set_id}_Normal.png'), 'Non-Color')
    if 'mr' in roles:
        mr = read_scaled(roles['mr'], size)
        ms = np.zeros_like(mr)
        ms[..., 0] = mr[..., 2]          # metallic: glTF blue → URP red
        ms[..., 3] = 1.0 - mr[..., 1]    # smoothness: 1 − glTF roughness (green) → URP alpha
        save_pixels(f'{set_id}_MetallicSmoothness', size, ms,
                    os.path.join(out_dir, f'{set_id}_MetallicSmoothness.png'), 'Non-Color')
    report['textures'] = {'size': size, 'maps': sorted(roles.keys())}

    offset = 0.0
    for part, (piece, target) in named.items():
        before = tris_of(piece)
        if target and before > target:
            mod = piece.modifiers.new('Decimate', 'DECIMATE')
            mod.ratio = target / before
            mod.use_collapse_triangulate = True
            select_only(piece)
            bpy.ops.object.modifier_apply(modifier=mod.name)
        lo, hi = world_bbox(piece)
        pivot = Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
        piece.data.transform(Matrix.Translation(-pivot))
        piece.data.transform(Matrix.Scale(factor, 4))
        piece.location = (0, 0, 0)
        piece.data.update()
        for poly in piece.data.polygons:
            poly.use_smooth = True
        bm = bmesh.new()
        bm.from_mesh(piece.data)
        for e in bm.edges:
            if len(e.link_faces) == 2 and e.calc_face_angle(0.0) > math.radians(40):
                e.smooth = False
        bm.to_mesh(piece.data)
        bm.free()
        lo, hi = world_bbox(piece)
        fbx = os.path.join(out_dir, f'{piece.name}.fbx')
        select_only(piece)
        bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, object_types={'MESH'},
                                 apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                                 axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                 use_mesh_modifiers=True, mesh_smooth_type='OFF',
                                 add_leaf_bones=False, path_mode='STRIP', embed_textures=False)
        report['parts'].append({'name': piece.name, 'tris_before': before, 'tris_after': tris_of(piece),
                                'size_m': [round(v, 3) for v in hi - lo], 'fbx': os.path.basename(fbx)})
        piece.location = (offset - lo.x, 0, 0)
        offset += (hi.x - lo.x) + 0.15

    bpy.context.view_layer.update()
    for o in list(bpy.context.view_layer.objects):
        if o is not None:
            o.select_set(o.type == 'MESH')
    os.makedirs(preview_dir, exist_ok=True)
    bpy.ops.export_scene.gltf(filepath=os.path.join(preview_dir, f'{set_id}.glb'),
                              export_format='GLB', use_selection=True)
    return report


def main():
    args = sys.argv[sys.argv.index('--') + 1:]
    src_dir, staging, preview_dir = args[:3]
    only = args[3:] or list(SETS)
    reports = []
    for set_id in only:
        try:
            reports.append(process(set_id, SETS[set_id], src_dir, staging, preview_dir))
        except Exception:  # noqa: BLE001 — record the failure and go on with the next sheet
            reports.append({'set': set_id, 'error': traceback.format_exc()})
    os.makedirs(staging, exist_ok=True)
    with open(os.path.join(staging, 'report.json'), 'w', encoding='utf-8') as f:
        json.dump(reports, f, ensure_ascii=False, indent=1)
    print('RODIN_REPORT ' + json.dumps(reports, ensure_ascii=False))


main()
