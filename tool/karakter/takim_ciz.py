"""Takımların Blender ön izlemesi: oyunun iskeleti ve klibi, yeni kesimler (oyun ağı + pişmiş doku), yeni beden.
  python3 -I takim_ciz.py <iş.json>    iş: {"klasor": kes, "baski": bas, "beden": {"e": npz, "k": npz}, "res": Resources/karakter, "ornek": 48, "px": [w, h], "kareler": [
     {"govde": "e|k", "takim": anahtar, "klip": "vitrin", "kare": 0, "yon": [x, y, z], "merkez": [x, y, z], "en": 1.0, "cikti": png}]}"""
import sys, os, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kesim import *
import ayakkabi2 as A2
S = 1.88; IS = json.load(open(sys.argv[-1])); IMG = {}


def res(yol, veri):
    if not os.path.exists(yol): return None
    if yol not in IMG: i = bpy.data.images.load(yol); i.colorspace_settings.name = 'Non-Color' if veri else 'sRGB'; IMG[yol] = i
    return IMG[yol]


def baski(ad, taban, uv='UVMap', nk=1., renk=(1, 1, 1), kadife=.25):
    """TennisSmash/Skin'in karşılığı: renk × gölge, metal/ışıma/parlaklık maskesi, teğet normali"""
    m = bpy.data.materials.new(ad); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; b = N['Principled BSDF']; b.inputs['Roughness'].default_value = .8; b.inputs['Sheen Weight'].default_value = kadife; b.inputs['Specular IOR Level'].default_value = .35
    def tx(i): t = N.new('ShaderNodeTexImage'); t.image = i; u = N.new('ShaderNodeUVMap'); u.uv_map = uv; L.new(u.outputs[0], t.inputs[0]); return t.outputs[0]
    c, mk, n = res(taban + '.png', False), res(taban + '_m.png', True), res(taban + '_n.png', True); r = tx(c) if c else None
    if r is None: q = N.new('ShaderNodeRGB'); q.outputs[0].default_value = (*renk, 1); r = q.outputs[0]
    if n:
        s = N.new('ShaderNodeSeparateColor'); L.new(tx(n), s.inputs[0]); k = N.new('ShaderNodeCombineColor'); L.new(s.outputs[0], k.inputs[0]); L.new(s.outputs[1], k.inputs[1])
        # z = kök(1 − x² − y²)
        def mt(op, *a):
            q = N.new('ShaderNodeMath'); q.operation = op
            for i, v in enumerate(a):
                if isinstance(v, (int, float)): q.inputs[i].default_value = v
                else: L.new(v, q.inputs[i])
            return q.outputs[0]
        x, y = mt('MULTIPLY_ADD', s.outputs[0], 2, -1), mt('MULTIPLY_ADD', s.outputs[1], 2, -1); z = mt('SQRT', mt('MAXIMUM', mt('SUBTRACT', 1, mt('ADD', mt('MULTIPLY', x, x), mt('MULTIPLY', y, y))), .01)); L.new(mt('MULTIPLY_ADD', z, .5, .5), k.inputs[2])
        nm = N.new('ShaderNodeNormalMap'); nm.uv_map = uv; nm.inputs['Strength'].default_value = nk; L.new(k.outputs[0], nm.inputs['Color']); L.new(nm.outputs[0], b.inputs['Normal']); g = N.new('ShaderNodeMix'); g.data_type = 'RGBA'; g.blend_type = 'MULTIPLY'; g.inputs['Factor'].default_value = 1; L.new(r, g.inputs['A']); ga = mt('MULTIPLY', s.outputs[2], 1.1); cc = N.new('ShaderNodeCombineColor'); [L.new(ga, cc.inputs[i]) for i in range(3)]; L.new(cc.outputs[0], g.inputs['B']); L.new(g.outputs['Result'], b.inputs['Base Color'])
    else: L.new(r, b.inputs['Base Color'])
    if mk:
        s = N.new('ShaderNodeSeparateColor'); L.new(tx(mk), s.inputs[0]); L.new(s.outputs[0], b.inputs['Metallic']); L.new(r, b.inputs['Emission Color']); q = N.new('ShaderNodeMath'); q.operation = 'MULTIPLY'; q.inputs[1].default_value = 2.2; L.new(s.outputs[1], q.inputs[0]); L.new(q.outputs[0], b.inputs['Emission Strength'])
        q = N.new('ShaderNodeMath'); q.operation = 'MULTIPLY_ADD'; q.inputs[1].default_value = -.72; q.inputs[2].default_value = .92; L.new(s.outputs[2], q.inputs[0]); L.new(q.outputs[0], b.inputs['Roughness'])
    return m


def bagla(ar, ad, V, F, W, g, mats, U=None, olcu=(1, 1), mi=None, N=None):
    """metre ağı → iskelete bağlı nesne (FBX uzayı)"""
    me = bpy.data.meshes.new(ad); me.from_pydata((np.asarray(V) / S).tolist(), [], [tuple(dict.fromkeys(f)) for f in np.asarray(F).tolist()])
    if U is not None: l = me.uv_layers.new(name='UVMap'); l.data.foreach_set('uv', (np.asarray(U).reshape(-1, 2) / olcu).ravel().astype('f'))
    for m in mats: me.materials.append(m)
    if mi is not None: me.polygons.foreach_set('material_index', mi)
    me.polygons.foreach_set('use_smooth', [True] * len(me.polygons)); o = bpy.data.objects.new(ad, me); bpy.context.scene.collection.objects.link(o)
    for j, k in enumerate(g):
        w = W[:, j]; i = np.nonzero(w > 1e-4)[0]
        if len(i) == 0: continue
        vg = o.vertex_groups.new(name=str(k))
        for q in i: vg.add([int(q)], float(w[q]), 'REPLACE')
    if N is not None: me.normals_split_custom_set(N.reshape(-1, 3).tolist())
    md = o.modifiers.new('isk', 'ARMATURE'); md.object = ar; return o


def nor(d, vk): return A2.normaller(d[vk].astype(float), d['f'], d['pr'], [str(a) for a in d['ad']])


def ten():
    m = malz('ten', '#E0A37A', .48, 0, 0); b = m.node_tree.nodes['Principled BSDF']; b.inputs['Subsurface Weight'].default_value = .12; b.inputs['Subsurface Radius'].default_value = (.02, .008, .004); return m


def isikla():
    sc = bpy.context.scene; w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; N, L = w.node_tree.nodes, w.node_tree.links; bg = N['Background']; tc = N.new('ShaderNodeTexCoord'); sp = N.new('ShaderNodeSeparateXYZ'); mp = N.new('ShaderNodeMapRange'); mp.inputs[1].default_value = -1; rp = N.new('ShaderNodeValToRGB'); L.new(tc.outputs['Generated'], sp.inputs[0]); L.new(sp.outputs[2], mp.inputs[0]); L.new(mp.outputs[0], rp.inputs[0]); L.new(rp.outputs[0], bg.inputs[0])
    e = rp.color_ramp.elements; e[0].color = (.02, .05, .035, 1); e[1].color = (1, .97, .9, 1); q = e.new(.5); q.color = (.10, .20, .16, 1); q = e.new(.72); q.color = (.42, .52, .50, 1); bg.inputs[1].default_value = .75; sc.render.film_transparent = True


def sahne(ks):
    """aynı gövde + takım + poz: bir kez kurulur"""
    k = ks[0]; e = k['govde'] == 'e'; ad = 'atlet' if e else 'atlet_kadin'; bpy.ops.wm.read_factory_settings(use_empty=True); IMG.clear(); bpy.ops.import_scene.fbx(filepath=f"{IS['res']}/{ad}.fbx"); sc = bpy.context.scene; ar = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); C = {c['name']: c for c in json.load(open(f"{IS['res']}/{ad}_clips.json"))['clips']}
    ar.data.pose_position = 'REST'; bpy.context.view_layer.update(); T = k['takim']; ks_, bs = IS['klasor'], IS['baski']; B = Beden(IS['beden'][k['govde']]); sac = k.get('sac', 'anime' if e else 'atkuyrugu'); yeni = set()
    for o in list(bpy.data.objects):
        if o.type != 'MESH': continue
        n = o.name.split('__')[0]; et = o.name.split('__')[-1]
        if n.startswith('raket_') and not k.get('raket'): o.hide_render = True
        if n.startswith('sac_') and n != 'sac_' + sac: o.hide_render = True
        if n.startswith('sac_'): o.data.materials.clear(); o.data.materials.append(malz('sac', k.get('sacRenk', '#5B341F' if e else '#2A1A12'), .5, 0, .1))
    # beden: MakeHuman derisi + eski yüzün ayrı parçaları (göz, kaş, kirpik, dudak, çorap)
    P = bpy.data.objects['oy_govde__govde']; im = np.array(__import__('PIL.Image', fromlist=['x']).open(f"{IS['res']}/{ad}_govde.png").convert('RGB')); uv = P.data.uv_layers[0].data; hu, wu = im.shape[:2]; at = []
    for p in P.data.polygons:
        u = np.mean([uv[l].uv for l in p.loop_indices], 0); at.append(im[min(hu - 1, int((1 - u[1]) * hu)), min(wu - 1, int(u[0] * wu))])
    at = np.array(at); tn = np.array([0xD9, 0x99, 0x6B]); deri = np.abs(at.astype(int) - tn).max(1) < 14; z = np.array([(P.matrix_world @ p.center).z * S for p in P.data.polygons]); biye = (np.abs(at.astype(int) - 238).max(1) < 14) & (z > .3); sil = deri | biye | ((z < .4) & os.path.exists(f"{IS['klasor']}/ayk_{k['takim']}.npz"))
    bm = bmesh.new(); bm.from_mesh(P.data); bm.faces.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[bm.faces[i] for i in np.nonzero(sil)[0]], context='FACES'); bm.to_mesh(P.data); bm.free(); m = bpy.data.materials.new('atlas'); m.use_nodes = True; t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(f"{IS['res']}/{ad}_govde.png"); t.interpolation = 'Closest'; m.node_tree.links.new(t.outputs[0], m.node_tree.nodes['Principled BSDF'].inputs['Base Color']); m.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .35; P.data.materials.clear(); P.data.materials.append(m)
    ust, alt = f'{ks_}/ust_{T}.npz', next((f for f in ([] if e else [f'{ks_}/etek_{T}.npz']) + [f'{ks_}/alt_{T}.npz'] if os.path.exists(f)), None); parc = []; vk = 've' if e else 'vk'
    if os.path.exists(ust): bpy.data.objects['oy_forma__forma'].hide_render = True; d = np.load(ust); parc.append(bagla(ar, 'yeni_ust', d[vk], d['f'], d['w'], d['g'], [baski('ust', f'{bs}/{T}_forma')], d['u'], (EN, BOY), N=nor(d, vk))); yeni.add('ust')
    if alt: bpy.data.objects['oy_sort__sort'].hide_render = True; d = np.load(alt); et = 'etek' if 'etek_' in alt else 'sort'; parc.append(bagla(ar, 'yeni_alt', d[vk], d['f'], d['w'], d['g'], [baski('alt', f'{bs}/{T}_{et}')], d['u'], (1024, 512), N=nor(d, vk)))
    ay = f'{ks_}/ayk_{T}.npz'
    if os.path.exists(ay): next(o for o in bpy.data.objects if o.name.endswith('__ayakkabi')).hide_render = True; d = np.load(ay); parc.append(bagla(ar, 'yeni_ayk', d[vk], d['f'], d['w'], d['g'], [baski('ayk', f'{bs}/{T}_ayk', kadife=.05)], d['u'], (1024, 512), N=nor(d, vk)))
    # kıyafetin altında kalan deri çizilmez (oyunda da böyle); bileğin altı ayakkabıda
    c = B.v[B.f].mean(1); tut = c[:, 2] > .16
    if parc:
        def ort(f, d=None):
            d = np.load(f); h = [i for i, a in enumerate(d['ad']) if str(a) == ('ic_sort' if 'etek_' in f else 'kumas')]; return BVHTree.FromPolygons([tuple(v) for v in d[vk].astype(float)], [tuple(map(int, x)) for x in d['f'][np.isin(d['pr'], h)]])
        T_ = [(None, ort(f)) for f in (ust, alt) if f and os.path.exists(f)]
        n = nrm(B.v, B.tri); nf = n[B.f].mean(1); from scipy.spatial import cKDTree; sys.path.insert(0, os.path.join(BURASI, '..', 'skin')); import doku; ag_ = []
        for f_ in [x for x in (ust, alt) if x and os.path.exists(x)]:
            q_ = np.load(f_); i_ = [i for i, a in enumerate(q_['ad']) if str(a) == ('ic_sort' if 'etek_' in f_ else 'kumas')]; ag_ += [doku.ornek(h, .004)[0] for i in i_ for h in doku.kenarlar(q_[vk].astype(float), q_['f'][q_['pr'] == i])]
        dk_ = cKDTree(np.concatenate(ag_)).query(c)[0] if ag_ else np.full(len(c), 9.); uzak = dk_ > .028
        if ust and alt and os.path.exists(ust): uzak |= (c[:, 2] > B.k['thigh_r'].z - .02) & (c[:, 2] < B.k['thigh_r'].z + .10) & (np.abs(c[:, 0]) < .25)
        for _, t_ in T_:   # kumaşın hemen altındaki deri (kenarlardan 3,5 cm içeride)
            for i in np.nonzero(tut & (c[:, 2] > .5) & (c[:, 2] < 1.62) & uzak)[0]:
                h = t_.find_nearest(Vector(map(float, c[i])), .055)
                if h[0] is not None and (dk_[i] > h[3] + .018 or c[i, 2] > B.k['thigh_r'].z - .02 and c[i, 2] < B.k['thigh_r'].z + .10): tut[i] = False
    if os.path.exists(ay): tut |= c[:, 2] < .22; tut &= c[:, 2] > .185
    f_ = B.f[tut]; bagla(ar, 'beden', B.v, f_, B.w, B.g, [ten(), malz('corap', k.get('corap', '#F4F0E6'), .85, 0, .5)], mi=((B.v[f_].mean(1)[:, 2] < 0) if os.path.exists(ay) else np.zeros(len(f_), bool)).astype(int))
    for o in bpy.data.objects:
        if o.name.endswith('__forma') and not o.hide_render or o.name.endswith('__sort') and not o.hide_render: o.data.materials.clear(); o.data.materials.append(malz('g', '#F2EEE4' if 'forma' in o.name else '#1C2C48'))
        if o.name.endswith('__ayakkabi') and not o.hide_render: o.data.materials[0] = malz('ay', '#F2EEE4', .5); o.data.materials[1] = m
        if o.name.endswith('__bant'):
            o.hide_render = not k.get('bant', True); o.data.materials.clear(); o.data.materials.append(malz('bnt', k.get('bantRenk', '#0F3B29')))
        if o.name.endswith('__bilek'): o.data.materials.clear(); o.data.materials.append(malz('blk', k.get('bantRenk', '#0F3B29')))
    ar.data.pose_position = 'POSE'; c_ = C[k.get('klip', 'vitrin')]; sc.frame_set(c_['first'] + k.get('kare', 0)); bpy.context.view_layer.update(); isikla(); IMGOBJ = [o for o in bpy.data.objects if o.type == 'MESH']
    return ar


g = {}
for k in IS['kareler']: g.setdefault((k['govde'], k['takim'], k.get('klip', 'vitrin'), k.get('kare', 0), k.get('sac', ''), k.get('raket', 0)), []).append(k)
for ks in g.values():
    ar = sahne(ks)
    for k in ks:
        if k['merkez'] == 'ayak':
            o = bpy.data.objects.get('yeni_ayk') or next(o for o in bpy.data.objects if o.name.endswith('__ayakkabi')); e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); m_ = e.to_mesh(); q = np.array([tuple(o.matrix_world @ v.co) for v in m_.vertices]) * S; q = q[q[:, 0] > np.median(q[:, 0])] if k.get('yan', 1) > 0 else q[q[:, 0] < np.median(q[:, 0])]; k['merkez'] = ((q.min(0) + q.max(0)) / 2).tolist(); e.to_mesh_clear()
        ek = bpy.data.worlds.get('w'); f = cek(k['cikti'][:-4] + '_g', [k['yon']], [x / S for x in k['merkez']], k['en'] / S, IS.get('px', (700, 900)) if 'px' not in k else k['px'], IS.get('ornek', 40)); os.replace(f[0], k['cikti'])
print('bitti')
