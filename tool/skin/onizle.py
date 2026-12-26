"""Skin ön izlemesi (Blender Cycles): oyunun kendi ağları, pozları ve baskı dokularıyla. Unity bulutta olmadığı için çizim burada denenir;
son söz ekran turunundur (Game/SkinTuru.cs).
  python3 -I onizle.py <iş.json>   iş = {"veri": {"atlet": [npz, poz npz], ...}, "kaynak": "Resources", "skin": "png dizini", "kareler": [
     {"govde","poz","forma","sort","ayakkabi","raket","bant", "bak":[x,y,z], "hedef":[x,y,z], "olcek":2.1, "boy":[w,h], "cikti"}]}"""
import bpy, sys, json, os, math, struct
import numpy as np
from mathutils import Vector, Matrix
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kalip as K

IS = json.load(open(sys.argv[-1])); KAY, SK = IS['kaynak'], IS['skin']; sc = bpy.context.scene
hx = lambda h: tuple((int(h[i:i + 2], 16) / 255) ** 2.2 for i in (1, 3, 5))
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
sc.render.engine = 'CYCLES'; sc.cycles.samples = IS.get('ornek', 20); sc.cycles.use_denoising = True; sc.cycles.max_bounces = 3; sc.view_settings.view_transform = 'Standard'; sc.render.film_transparent = False; sc.render.threads_mode = 'FIXED'; sc.render.threads = IS.get('is', 4)
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = w.node_tree.nodes['Background']
# ortam: üstte açık, altta koyu yeşil (vitrinin yansıması)
N, L = w.node_tree.nodes, w.node_tree.links; tc = N.new('ShaderNodeTexCoord'); sp = N.new('ShaderNodeSeparateXYZ'); rp = N.new('ShaderNodeValToRGB'); mp = N.new('ShaderNodeMapRange'); mp.inputs[1].default_value = -1
L.new(tc.outputs['Generated'], sp.inputs[0]); L.new(sp.outputs[2], mp.inputs[0]); L.new(mp.outputs[0], rp.inputs[0]); L.new(rp.outputs[0], bg.inputs[0])
rp.color_ramp.elements[0].color = (.03, .09, .06, 1); rp.color_ramp.elements[1].color = (1, .97, .9, 1); e = rp.color_ramp.elements.new(.5); e.color = (.10, .22, .17, 1); e = rp.color_ramp.elements.new(.62); e.color = (.55, .6, .58, 1); bg.inputs[1].default_value = .75


def isik(ad, yon, guc, renk, aci=.12):
    s = bpy.data.lights.new(ad, 'SUN'); s.energy = guc; s.color = renk; s.angle = aci; o = bpy.data.objects.new(ad, s); sc.collection.objects.link(o); o.rotation_euler = Vector(yon).to_track_quat('-Z', 'Y').to_euler(); return o


ANA = isik('ana', (-.5, -.62, -.62), 2.6, (1, .92, .80)); KEN = isik('kenar', (.8, .55, -.25), 1.6, (.8, .92, 1))
g = IMG = {}


def im(yol, veri=True):
    if yol not in IMG: i = bpy.data.images.load(yol); i.colorspace_settings.name = 'Non-Color' if veri else 'sRGB'; IMG[yol] = i
    return IMG[yol]


def mat(ad, renk, r=.75, metal=0., doku=None, maske=None, detay=None, uvd='k', arka=True):
    """doku: renkli baskı (uv 'b'); maske: R metal, G ışıma, B parlaklık; detay: (gri ×2, normal) uv 'd'"""
    m = bpy.data.materials.new(ad); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; b = N['Principled BSDF']; m.use_backface_culling = arka
    b.inputs['Roughness'].default_value = r; b.inputs['Metallic'].default_value = metal; b.inputs['Specular IOR Level'].default_value = .4
    def tx(y, uv, v): t = N.new('ShaderNodeTexImage'); t.image = im(y, v); u = N.new('ShaderNodeUVMap'); u.uv_map = uv; L.new(u.outputs[0], t.inputs[0]); return t.outputs[0]
    c = None
    if doku: c = tx(doku, 'b', False)
    else: q = N.new('ShaderNodeRGB'); q.outputs[0].default_value = (*renk, 1); c = q.outputs[0]
    taban = c
    if detay:
        x = N.new('ShaderNodeMix'); x.data_type = 'RGBA'; x.blend_type = 'MULTIPLY'; x.inputs['Factor'].default_value = 1; L.new(c, x.inputs['A']); d = tx(detay[0], 'd', True)
        y = N.new('ShaderNodeVectorMath'); y.operation = 'SCALE'; y.inputs[3].default_value = detay[2] if len(detay) > 2 else 2.; L.new(d, y.inputs[0]); L.new(y.outputs[0], x.inputs['B']); c = x.outputs['Result']
        if detay[1]: nm = N.new('ShaderNodeNormalMap'); nm.uv_map = 'd'; L.new(tx(detay[1], 'd', True), nm.inputs['Color']); L.new(nm.outputs[0], b.inputs['Normal'])
    L.new(c, b.inputs['Base Color'])
    if maske:
        s = N.new('ShaderNodeSeparateColor'); L.new(tx(maske, 'b', True), s.inputs[0]); L.new(s.outputs[0], b.inputs['Metallic']); L.new(taban, b.inputs['Emission Color'])
        k = N.new('ShaderNodeMath'); k.operation = 'MULTIPLY'; k.inputs[1].default_value = 1.6; L.new(s.outputs[1], k.inputs[0]); L.new(k.outputs[0], b.inputs['Emission Strength'])
        k = N.new('ShaderNodeMath'); k.operation = 'MULTIPLY_ADD'; k.inputs[1].default_value = -.75; k.inputs[2].default_value = .9; L.new(s.outputs[2], k.inputs[0]); L.new(k.outputs[0], b.inputs['Roughness'])
    return m


def ag(ad, V, F, uv, mats, mi=None, yumusak=True):
    me = bpy.data.meshes.new(ad); me.from_pydata(V.tolist(), [], F.tolist())
    for k, u in uv.items(): l = me.uv_layers.new(name=k); l.data.foreach_set('uv', np.asarray(u, 'f').reshape(-1))
    for m in mats: me.materials.append(m)
    if mi is not None: me.polygons.foreach_set('material_index', mi)
    me.polygons.foreach_set('use_smooth', [yumusak] * len(me.polygons)); o = bpy.data.objects.new(ad, me); sc.collection.objects.link(o); return o


def var(*a):
    p = os.path.join(SK, *a); return p if os.path.exists(p) else None


def atlas(yol, degis):
    """gövde atlasının kopyası: hücre rengi → yeni renk (oyunda SporcuView.GovdeMalzeme)"""
    degis = {a: b for a, b in degis.items() if b}; ad = '/tmp/atlas_' + os.path.basename(yol)[:-4] + '_' + '_'.join(b[1:] for b in degis.values()) + '.png'
    if not os.path.exists(ad):
        i = bpy.data.images.load(yol); a = np.empty(i.size[0] * i.size[1] * 4, 'f'); i.pixels.foreach_get(a); a = a.reshape(-1, 4)
        for k, y in degis.items(): e = np.array([int(k[q:q + 2], 16) / 255 for q in (1, 3, 5)]); m = np.abs(a[:, :3] - e).max(1) < .0025; a[m, :3] = [int(y[q:q + 2], 16) / 255 for q in (1, 3, 5)]
        j = bpy.data.images.new('a', *i.size); j.pixels.foreach_set(a.ravel()); j.filepath_raw = ad; j.file_format = 'PNG'; j.save()
    return ad


def raket_parca():
    b = open(KAY + '/karakter/raket.bytes', 'rb').read(); n, = struct.unpack_from('<i', b); p = 4; o = {}
    for _ in range(n):
        k, = struct.unpack_from('<i', b, p); ad = b[p + 4:p + 4 + k].decode(); p += 4 + k; nv, ni = struct.unpack_from('<ii', b, p); p += 8
        v = np.frombuffer(b, '<f4', nv * 8, p).reshape(nv, 8); p += nv * 32; o[ad] = (v[:, :3], v[:, 6:8], np.frombuffer(b, '<i4', ni, p).reshape(-1, 3)); p += ni * 4
    return o


def kur(k):
    for o in list(bpy.data.objects):
        if o.type in ('MESH', 'CAMERA'): bpy.data.objects.remove(o)
    d, z = (np.load(x) for x in IS['veri'][k['govde']]); p = f"p{k.get('poz', 0)}_"; kad = 'kadin' in k['govde']; kr = KAY + '/karakter/' + k['govde']
    P = lambda a: z[p + a]; tri = lambda a: d['m_' + a + '_f']; ke = K.kemikler(d); ren = lambda a, y: hx(k.get(a + '_renk', y)); gizle = k.get('gizle', [])
    det = (kr + '_kumas.png', kr + '_kivrim.png')
    def kumas(et, ad, uv, y):
        s = k.get(et); t = s and var(f'{s}_{et}.png'); m = mat(et, ren(et, y), .75, doku=t, maske=s and var(f'{s}_{et}_m.png'), detay=det)
        if et not in gizle: ag(et, P(ad), tri(ad), {'b': uv, 'd': d['m_' + ad + '_uv1']}, [m])
    U, _ = K.forma_uv(d['m_oy_forma_v'], tri('oy_forma'), ke); kumas('forma', 'oy_forma', U, '#F6F1E7'); U, _ = K.sort_uv(d['m_oy_sort_v'], tri('oy_sort')); kumas('sort', 'oy_sort', U, '#14213D')
    if 'govde' not in gizle:
        m = mat('govde', (1, 1, 1), .7, doku=kr + '_govde.png', arka=False); ag('govde', P('oy_govde'), tri('oy_govde'), {'b': d['m_oy_govde_uv0']}, [m]); s = 'sac_atkuyrugu' if kad else 'sac_anime'; ag('sac', P(s), tri(s), {}, [mat('sac', hx('#5B341F'), .6, arka=False)])
    EK = IS.get('ek', {}); fe, ae = EK.get(k.get('forma'), [None] * 5), EK.get(k.get('ayakkabi'), [None] * 5); govdeat = atlas(kr + '_govde.png', {'#f7f7f6': fe[0], '#f6f1e7': ae[1]}); aykat = atlas(kr + '_govde.png', {'#f6f1e7': ae[2], '#d7f23c': ae[3], '#f9f9f8': ae[4]})
    if 'govde' in bpy.data.objects: bpy.data.objects['govde'].data.materials[0] = mat('govde2', (1, 1, 1), .7, doku=govdeat, arka=False)
    s = k.get('ayakkabi'); a = 'ayk_klasik'; y1 = KAY + '/karakter/ayakkabi_kumas.png'; m0 = mat('ayk', ren('ayakkabi', '#F6F1E7'), .6, doku=s and var(f'{s}_ayakkabi.png'), maske=s and var(f'{s}_ayakkabi_m.png'), detay=(y1, y1.replace('_kumas', '_kivrim')))
    if 'ayakkabi' not in gizle: ag('ayk', P(a), tri(a), {'b': d[f'm_{a}_uv1'], 'd': d[f'm_{a}_uv1']}, [m0, mat('atlas', (1, 1, 1), .7, doku=aykat, arka=False)], d[f'm_{a}_s'])
    if 'ayakkabi' not in gizle: me = bpy.data.objects['ayk'].data; q = np.where(d[f'm_{a}_s'][:, None, None] == 1, d[f'm_{a}_uv0'], d[f'm_{a}_uv1']); me.uv_layers['b'].data.foreach_set('uv', q.astype('f').reshape(-1))
    if 'bant' not in gizle:
        for a in ('oy_bant', 'oy_bilek'):
            s = k.get('bant'); V0 = d['m_' + a + '_v']; ag(a, P(a), tri(a), {'b': K.bant_uv(V0, tri(a))}, [mat(a, ren('bant', '#F6F1E7'), .8, doku=s and var(f'{s}_bant.png'), maske=s and var(f'{s}_bant_m.png'), arka=False)])
    M = P('raket'); ex, ny, ez, mr = M; s = k.get('raket'); R = {}
    if 'raket' not in gizle:
        T = np.stack([ex, ny, ez]); don = lambda v: v @ T + mr
        for ad, (v, u, f) in raket_parca().items():
            r = ren(ad, {'tutus': '#F6F1E7', 'bogaz': '#14213D', 'cerceve': '#14213D'}[ad]); m = mat(ad, r, .35 if ad != 'tutus' else .8, doku=s and var(f'{s}_raket.png'), maske=s and var(f'{s}_raket_m.png'), detay=(KAY + '/karakter/raket_doku.png', None, 1.)); ag(ad, don(v), f[:, ::-1] if False else f, {'b': u[f], 'd': u[f]}, [m]); m.use_backface_culling = False
        n = 40; t = np.arange(n) * 2 * math.pi / n; v = np.stack([np.cos(t) * .126, 0 * t, .52 + np.sin(t) * .160], 1); v = np.concatenate([[(0, 0, .52)], v]); f = np.array([(0, i + 1, (i + 1) % n + 1) for i in range(n)]); u = np.stack([v[:, 0] / .252 + .5, (v[:, 2] - .52) / .32 + .5], 1)[f]
        kd = var(f'{s}_kordaj.png') if s else None; m = bpy.data.materials.new('kor'); m.use_nodes = True; Nn, Ll = m.node_tree.nodes, m.node_tree.links; b = Nn['Principled BSDF']; t_ = Nn.new('ShaderNodeTexImage'); t_.image = im(kd or os.path.join(SK, 'duz_kordaj.png'), False); uu = Nn.new('ShaderNodeUVMap'); uu.uv_map = 'b'; Ll.new(uu.outputs[0], t_.inputs[0]); Ll.new(t_.outputs[0], b.inputs['Base Color']); Ll.new(t_.outputs[1], b.inputs['Alpha']); Ll.new(t_.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = .25; ag('kordaj', don(v), f, {'b': u}, [m])
    if not k.get('zeminsiz'): zz = min(P('ayk_klasik')[:, 2].min(), 9) - .001; bpy.ops.mesh.primitive_circle_add(vertices=96, radius=.62, fill_type='NGON', location=(0, 0, zz)); bpy.context.object.data.materials.append(mat('kaide', hx('#174A36'), .5)); bpy.ops.mesh.primitive_plane_add(size=30, location=(0, 0, zz - .02)); bpy.context.object.data.materials.append(mat('zem', hx(k.get('zemin', '#0F3B29')), .9))
    c = bpy.data.cameras.new('c'); o = bpy.data.objects.new('c', c); sc.collection.objects.link(o); sc.camera = o; h = Vector(k.get('hedef', (0, 0, .98)))
    if k.get('nesne') == 'raket': h = Vector((mr + ez * k.get('ileri', .42)).tolist())
    if k.get('nesne') == 'ayak': q = P('ayk_klasik'); h = Vector(((q.min(0) + q.max(0)) / 2).tolist())
    y = Vector(k.get('bak', (0, 1, .1))).normalized(); o.location = h + y * 6; o.rotation_euler = (-y).to_track_quat('-Z', 'Y').to_euler(); c.type = 'ORTHO'; c.ortho_scale = k.get('olcek', 2.2)
    ya = math.atan2(y.x, y.y); ANA.rotation_euler = (Matrix.Rotation(-ya, 3, 'Z') @ Vector((-.45, -.70, -.55))).to_track_quat('-Z', 'Y').to_euler(); KEN.rotation_euler = (Matrix.Rotation(-ya, 3, 'Z') @ Vector((.75, .60, -.30))).to_track_quat('-Z', 'Y').to_euler()
    sc.render.resolution_x, sc.render.resolution_y = k.get('boy', (420, 760)); sc.render.filepath = k['cikti']; bpy.ops.render.render(write_still=True)


for k in IS['kareler']: kur(k)
