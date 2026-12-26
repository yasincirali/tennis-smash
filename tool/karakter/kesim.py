"""Kesimler (2026-12-26, yasin: "Kaliteyi artıralım blender kullanmalısın"): takımların gerçek dikilmiş kıyafeti. Her kesim bir kez erkek gövdede
(beden.py) dikilir: bol kalıp, kumaş benzetimi, ayrı parça olarak yaka, pat, biye, kuşak, plaka; sonra oyun ağına sadeleşir, yüksek ağın kıvrımı ve
gölgesi normal/AO dokusuna pişer. Kadın gövdesine yüzeye bağlı taşınır: iki gövdede köşe, üçgen, açılım ve doku aynıdır, yalnız konum değişir.
Uzunluklar metre, uzay = FBX'in dinlenme duruşu (beden.py çıktısı)."""
import bpy, bmesh, math, os, sys
import numpy as np
from scipy.spatial import cKDTree
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
BURASI = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [BURASI, os.path.join(BURASI, '..', 'skin')]
import kumas as KU
_ss = KU._ss
ss = lambda a, b, x: (lambda u: u * u * (3 - 2 * u))(np.clip((x - a) / (b - a), 0, 1))


class Beden:
    def __init__(s, yol):
        d = np.load(yol); s.v = d['v'].astype(float); s.f = d['f_body']; s.w = d['w']; s.g = [str(x) for x in d['g']]; s.vt = d['vt']; s.uf = d['u_body']; s.d = d; J = lambda k: Vector(map(float, d['j_' + k + '____head']))
        s.k = {}
        for k, m in (('r', 'R'), ('l', 'L')):
            for a, b in (('clavicle', 'clavicle'), ('upperarm', 'upperarm01'), ('lowerarm', 'lowerarm01'), ('hand', 'wrist'), ('thigh', 'upperleg01'), ('calf', 'lowerleg01'), ('foot', 'foot')): s.k[f'{a}_{k}'] = J(f'{b}.{m}')
        for a, b in (('spine_01', 'spine04'), ('spine_02', 'spine03'), ('spine_03', 'spine02'), ('neck_01', 'neck01'), ('head', 'head')): s.k[a] = J(b)
        s.tri = np.concatenate([s.f[:, [0, 1, 2]], s.f[:, [0, 2, 3]]]); t = s.v[s.tri]; ok = np.linalg.norm(np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]), axis=1) > 1e-12; s.tri = s.tri[ok]
        s.bvh = BVHTree.FromPolygons([tuple(x) for x in s.v], [tuple(map(int, t)) for t in s.tri])
    def nesne(s, ad='ts_beden_c', maske=None):
        """çarpışma ve çizim için ağ; maske(yüz merkezi) → tut"""
        f = s.f if maske is None else s.f[maske(s.v[s.f].mean(1))]; return ag(ad, s.v, [tuple(dict.fromkeys(q)) for q in f.tolist()])


def ag(ad, V, F):
    F = [tuple(dict.fromkeys(f)) for f in F]; ix = sorted({i for f in F for i in f}); y = {o: n for n, o in enumerate(ix)}; me = bpy.data.meshes.new(ad); me.from_pydata([tuple(map(float, V[i])) for i in ix], [], [[y[i] for i in f] for f in F]); me.update()
    o = bpy.data.objects.new(ad, me); bpy.context.scene.collection.objects.link(o); me.polygons.foreach_set('use_smooth', [True] * len(me.polygons)); return o


def dizi(o):
    me = o.data; me.calc_loop_triangles(); v = np.empty(len(me.vertices) * 3); me.vertices.foreach_get('co', v); t = np.empty(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get('vertices', t); return v.reshape(-1, 3), t.reshape(-1, 3)


def kilif(B, vok=.008, kasik=None, yum=22, kolsuz=False):
    """Giysinin kesildiği temiz kabuk: gövde voksele çevrilir ve yumuşatılır (kas, göbek ve göğüs ucu izi kalmaz)."""
    if kolsuz:   # kolu olmayan giysi: gövde omuzda kapatılır, koltuk altında kumaş perdesi oluşmaz
        k = [i for i, g in enumerate(B.g) if g.startswith(('upperarm', 'lowerarm', 'hand', 'thumb', 'index', 'middle', 'ring', 'pinky'))]; w = B.w[:, k].sum(1); o = ag('ts_kilif', B.v, [tuple(dict.fromkeys(q)) for q in B.f[w[B.f].mean(1) < .5].tolist()])
    else: o = B.nesne('ts_kilif')
    if kasik is not None:
        for v in o.data.vertices:
            if v.co.z < kasik: v.co.x += (1 if v.co.x > 0 else -1) * .020 * _ss(kasik, kasik - .05, v.co.z)
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary], sides=0); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free()
    md = o.modifiers.new('r', 'REMESH'); md.mode = 'VOXEL'; md.voxel_size = vok; md.use_smooth_shade = True
    md = o.modifiers.new('y', 'SMOOTH'); md.factor = .5; md.iterations = max(1, int(yum * (.011 / vok))); md = o.modifiers.new('t', 'TRIANGULATE')
    me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o)
    return [v.co.copy() for v in me.vertices], [v.normal.copy() for v in me.vertices], [tuple(p.vertices) for p in me.polygons]


def benzet(o, carpan, kare, buyu=.05, **ay):
    """Kumaş benzetimi. buyu: kumaşın gövdeden fazlası (kıvrım bundan doğar). pin grubu tutar."""
    sc = bpy.context.scene; sc.frame_start = 1; sc.frame_end = kare
    for c in carpan:
        if not any(m.type == 'COLLISION' for m in c.modifiers): c.modifiers.new('carp', 'COLLISION')
        c.collision.thickness_outer = .0035; c.collision.thickness_inner = .02; c.collision.cloth_friction = 8
    md = o.modifiers.new('kumas', 'CLOTH'); s = md.settings; cs = md.collision_settings
    s.quality = 6; s.mass = .15; s.air_damping = 3; s.tension_stiffness = 15; s.compression_stiffness = 12; s.shear_stiffness = 5; s.bending_stiffness = 3.; s.shrink_min = -buyu
    s.tension_damping = 10; s.compression_damping = 10; s.shear_damping = 8; s.bending_damping = .5; s.vertex_group_mass = 'pin'; s.pin_stiffness = 1.
    cs.collision_quality = 3; cs.distance_min = .0035; cs.use_self_collision = True; cs.self_distance_min = .003
    for k, v in ay.items(): setattr(s, k, v)
    md.point_cache.frame_start = 1; md.point_cache.frame_end = kare
    for f in range(1, kare + 1): sc.frame_set(f)
    me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.remove(md); o.data = me; sc.frame_set(1); me.polygons.foreach_set('use_smooth', [True] * len(me.polygons))


def kol_t(B, c):
    k = 'r' if c.x > 0 else 'l'; a, b = B.k['upperarm_' + k], B.k['lowerarm_' + k]; d = b - a; t = (c - a).dot(d) / d.length_squared; return t, (c - a - d * t).length, d


class Alan:
    """Gövdenin işaretli uzaklık alanı. kapa: kapama yarıçapı (kürek kemiği, omurga oluğu, göğüs arası kumaşın altında kaybolur: giysi çukura girmez)."""
    def __init__(s, B, kutu, h=.006, kapa=.045, vok=.008, kasik=None, kolsuz=False):
        from scipy.spatial import cKDTree
        from scipy.ndimage import distance_transform_edt as edt, gaussian_filter
        s.o = np.array(kutu[0], float); s.h = h; s.n = np.ceil((np.array(kutu[1]) - s.o) / h).astype(int) + 1
        G = np.stack(np.meshgrid(*[s.o[i] + np.arange(s.n[i]) * h for i in range(3)], indexing='ij'), -1).reshape(-1, 3); 
        def alan(yum):
            V, N, F = kilif(B, vok, kasik, yum, kolsuz); V = np.array([tuple(x) for x in V]); N = np.array([tuple(x) for x in N]); d, i = cKDTree(V).query(G, workers=-1); q = G - V[i]; duz = (q * N[i]).sum(1); return np.where(np.abs(duz) < .02, np.where(d < .012, duz, np.sign(duz) * d), np.sign(duz) * d).reshape(s.n)
        p = np.minimum(alan(22), gaussian_filter(alan(3), .8))   # yumuşatma göğsü ve kalçayı küçültüyordu; ham gövde de içeride kalır
        s.ham = p; s.p = p
        if kapa: s.p = np.where(p < kapa, np.minimum(p, gaussian_filter(kapa - edt(p < kapa) * h, 1.2)), p)
    def __call__(s, P, ham=False):
        from scipy.ndimage import map_coordinates
        P = np.atleast_2d(np.asarray(P, float)); return map_coordinates(s.ham if ham else s.p, ((P - s.o) / s.h).T, order=1, mode='nearest')
    def egim(s, P, e=.004): g = np.stack([s(P + np.eye(3)[i] * e) - s(P - np.eye(3)[i] * e) for i in range(3)], 1); return g / np.linalg.norm(g, axis=1, keepdims=True).clip(1e-9)
    def yuzey(s, bol):
        """bol(P) → bolluk (m); yüzey = alan − bolluk = 0. Döner V, N, F (dışa bakan)"""
        from skimage.measure import marching_cubes
        G = np.stack(np.meshgrid(*[s.o[i] + np.arange(s.n[i]) * s.h for i in range(3)], indexing='ij'), -1); f = s.p - (bol(G.reshape(-1, 3)).reshape(s.n) if callable(bol) else bol); V, F, N, _ = marching_cubes(f, 0., spacing=(s.h,) * 3); V = V + s.o
        n = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); c = V[F].mean(1); F = F if (n * (s(c + n / np.linalg.norm(n, axis=1, keepdims=True).clip(1e-12) * .004) - s(c))[:, None]).sum() is None or np.median((s(c + n / np.linalg.norm(n, axis=1, keepdims=True).clip(1e-12) * .004) - s(c))) > 0 else F[:, ::-1]
        return V, N, F


def kol_np(B, P):
    """üst kol boyunca oran t, eksene uzaklık r (metre)"""
    r = np.where(P[:, :1] > 0, 1., -1.); a, b = np.array(B.k['upperarm_r']), np.array(B.k['lowerarm_r']); q = P * np.concatenate([r, np.ones((len(P), 2))], 1); d = b - a; t = (q - a) @ d / (d @ d); return t, np.linalg.norm(q - a - t[:, None] * d, axis=1)


def kes(V, F, a, x=None):
    """a > 0 olan yanı atar (kenar tam çizgide). a: köşe başına sayı. x: birlikte taşınan köşe verisi (n×k)"""
    V = np.asarray(V, float); x = np.zeros((len(V), 0)) if x is None else x; A = [Vector((*map(float, p),)) for p in V]; ek = np.column_stack([V, x]); say = len(V); yeni = {}; Y = []; G = []; a = np.where(np.abs(a) < 1e-9, 0., a)
    def ara(i, j):
        k = (min(i, j), max(i, j))
        if k not in yeni: u = a[i] / (a[i] - a[j]); Y.append(ek[i] * (1 - u) + ek[j] * u); yeni[k] = say + len(Y) - 1
        return yeni[k]
    ic = a <= 0; m = ic[F].sum(1); G = F[m == 3].tolist()
    for f in F[(m > 0) & (m < 3)]:
        q = []
        for k in range(3):
            i, j = int(f[k]), int(f[(k + 1) % 3])
            if ic[i]: q.append(i)
            if ic[i] != ic[j] and a[i] != 0 and a[j] != 0: q.append(ara(i, j))
        for k in range(1, len(q) - 1): G.append([q[0], q[k], q[k + 1]])
    ek = np.concatenate([ek, np.array(Y).reshape(-1, ek.shape[1])]); G = np.array(G, int); ix, ters = np.unique(G, return_inverse=True); return ek[ix, :3], ters.reshape(-1, 3), ek[ix, 3:]


def en_buyuk(V, F, tohum=None):
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components as cc
    e = np.concatenate([F[:, :2], F[:, 1:]]); _, k = cc(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), (len(V),) * 2)); b = np.bincount(k).argmax() if tohum is None else k[np.argmin(np.linalg.norm(V - np.array(tohum), axis=1))]
    f = F[k[F[:, 0]] == b]; ix, t = np.unique(f, return_inverse=True); return V[ix], t.reshape(-1, 3), ix


def kumas_nesne(ad, V, F, pin):
    o = ag(ad, V, [tuple(map(int, f)) for f in F]); bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0016); bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=.0008)
    for h in KU._halkalar(bm):
        if len(h) > 24: KU._duz(h, 6)
    bm.to_mesh(o.data); bm.free(); o.data.polygons.foreach_set('use_smooth', [True] * len(o.data.polygons)); P, _ = dizi(o); w = pin(P); g = o.vertex_groups.new(name='pin')
    for i in np.nonzero(w > .01)[0]: g.add([int(i)], float(w[i]), 'REPLACE')
    return o


def etek_duz(o, B, r=.060):
    """Alt kenarda sıkışıp katlanan kumaş (S kıvrımı): katın çevresi eğriliği en az yüzeyle yeniden dolar; gerisine dokunulmaz"""
    from scipy.sparse import csr_matrix, diags, identity
    from scipy.sparse.linalg import splu
    V = dizi(o)[0].copy(); me = o.data; E = np.array([tuple(e.vertices) for e in me.edges]); ek = {tuple(sorted(e)): i for i, e in enumerate(E.tolist())}; say = np.zeros(len(E), int)
    for p in me.polygons:
        for k in p.edge_keys: say[ek[tuple(sorted(k))]] += 1
    ke = say == 1; kom = {}
    for a, b in E[ke].tolist(): kom.setdefault(a, []).append(b); kom.setdefault(b, []).append(a)
    alt = [i for i in kom if V[i, 2] < B.k['thigh_r'].z + .06 and abs(V[i, 0]) < .32]; h = [alt[0]]; gor = set(h)
    while True:
        n = [x for x in kom[h[-1]] if x not in gor]
        if not n: break
        gor.add(n[0]); h.append(n[0])
    H = V[h]; t = np.roll(H, -2, 0) - np.roll(H, 2, 0); t /= np.linalg.norm(t, axis=1, keepdims=True).clip(1e-9); ac = np.unwrap(np.arctan2(H[:, 0], H[:, 1] + .012)); yon = np.stack([np.cos(ac), -np.sin(ac), 0 * ac], 1) * np.sign(ac[-1] - ac[0]); kat = np.nonzero((t * yon).sum(1) < .72)[0]
    if not len(kat): return o
    ser = cKDTree(H[kat]).query(V)[0] < r; kn = np.zeros(len(V), bool); kn[E[ke].ravel()] = True; a, b = E[:, 0], E[:, 1]
    i = np.concatenate([a[~kn[a] | ke], b[~kn[b] | ke]]); j = np.concatenate([b[~kn[a] | ke], a[~kn[b] | ke]]); M = csr_matrix((np.ones(len(i)), (i, j)), (len(V), len(V))); L = (diags(1 / np.asarray(M.sum(1)).ravel().clip(1)) @ M - identity(len(V))).tocsc(); Q = (L.T @ L).tocsc()
    x = splu(Q[ser][:, ser]).solve(-(Q[ser][:, ~ser] @ V[~ser])); V[ser] = x; print('alt kenar katı düzeldi', o.name, len(kat), int(ser.sum()))
    for i in np.nonzero(ser)[0]:
        q, n, f, d = B.bvh.find_nearest(Vector(V[i])); s_ = (Vector(V[i]) - q).dot(n)
        if s_ < .005: V[i] += np.array(n) * (.005 - s_)
    me.vertices.foreach_set('co', V.ravel()); me.update(); return o


def sakla(ad, kur):
    """benzetim sonucu geçici klasörde saklanır (KESIM_SAKLA); aynı ayarla ikinci üretim beklemez"""
    y = os.environ.get('KESIM_SAKLA'); f = y and os.path.join(y, ad + '.npz')
    if f and os.path.exists(f): d = np.load(f); return ag(ad, d['v'], [tuple(q) for q in d['f'].tolist()])
    o = kur()
    if f: me = o.data; np.savez(f, v=dizi(o)[0], f=np.array([(tuple(p.vertices) * 2)[:4] if len(p.vertices) == 4 else tuple(p.vertices) + (p.vertices[0],) for p in me.polygons]))
    return o


def ust_yuksek(B, A, yaka, kol=.45, etek=.02, bol=(.006, .024, .012), kare=45, buyu=.03, tut=None, kaba=0, oyuk=(.076, .108, .046), **ay):
    """Üst giysi. yaka(P) > 0 = kesilen boyun bölgesi (metre). kol: üst kolun oranı; 0 = kolsuz (omuz ucundan oyulur). etek: kalça ekleminin üstü.
    bol: omuz-göğüs, etek, kol bolluğu."""
    kal, gog, a = B.k['thigh_r'].z, B.k['spine_03'].z, np.array(B.k['upperarm_r'])
    def bolluk(P):
        t, r = kol_np(B, P); w = ss(.05, .40, t) * (np.abs(P[:, 0]) > .17) * (r < .16) if kol > 0 else 0.; b = bol[0] + (bol[1] - bol[0]) * ss(gog + .12, kal + .02, P[:, 2]); return .003 + b * (1 - w) + (bol[2] * ss(.1, .5, t) + .004) * w
    V, N, F = A.yuzey(bolluk); y = yaka(V); y = np.where((np.abs(V[:, 0]) < .20) & (V[:, 2] > gog), y, -1.); V, F, _ = kes(V, F, y); t, r = kol_np(B, V)
    if kol > 0: k = np.where((t > .1) & (r < .15), t - kol, -1.)
    else: k = np.where(np.abs(V[:, 0]) > .12, 1 - ((V[:, 1] - a[1]) / oyuk[0]) ** 2 - ((V[:, 2] - a[2] + oyuk[2]) / oyuk[1]) ** 2, -1.)   # kol oyuğu: omuz ekleminin çevresinde elips
    V, F, _ = kes(V, F, k); V, F, _ = kes(V, F, (etek(V) if callable(etek) else kal + etek) - V[:, 2]); V, F, _ = en_buyuk(V, F, B.k['spine_03'] + Vector((0, .13, .05)))
    if kaba:   # benzetim iri örgüde (geniş, sakin kıvrım); sonra yumuşak bölünür
        q = ag('kaba', V, [tuple(map(int, f)) for f in F]); md = q.modifiers.new('r', 'DECIMATE'); md.ratio = kaba / len(F); me = bpy.data.meshes.new_from_object(q.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(q); V = np.array([tuple(v.co) for v in me.vertices]); F = np.array([tuple(p.vertices) for p in me.polygons if len(p.vertices) == 3])
    o = kumas_nesne('ts_ust_y', V, F, tut or (lambda P: np.where(np.abs(P[:, 0]) < .17, 1 - ss(.010, .06, -yaka(P)), 0.)))
    cV, _, cF = A.yuzey(0.); c = ag('carp', cV, [tuple(map(int, f)) for f in cF[cV[cF][:, :, 2].min(1) > kal - .12]]); benzet(o, [c], kare, buyu, **ay); bpy.data.objects.remove(c)
    if kaba: bol_yumusak(o)
    return o


def sort_yuksek(B, A, bel=.05, pac=.70, bol=(.004, .030), kare=35, buyu=.03, kaba=4200, kasik=.05, pac_f=None, **ay):
    """Şort: bel hizası (kalça ekleminin üstü), paça yüksekliği (m), bolluk (bel, paça). A bacakları ayrık alanla kurulmuş olmalı (kasik)."""
    kal = B.k['thigh_r'].z
    def bolluk(P): return bol[0] + (bol[1] - bol[0]) * ss(kal + .02, pac + .05, P[:, 2])
    V, N, F = A.yuzey(bolluk); V, F, _ = kes(V, F, V[:, 2] - (kal + bel)); V, F, _ = kes(V, F, (pac_f(V) if pac_f else pac) - V[:, 2]); V, F, _ = en_buyuk(V, F, (0, .12, kal)); V, F = azalt(V, F, kaba)
    o = kumas_nesne('ts_alt_y', V, F, lambda P: 1 - ss(.015, .05, kal + bel - P[:, 2])); cV, _, cF = A.yuzey(0.); c = ag('carp', cV, [tuple(map(int, f)) for f in cF]); benzet(o, [c], kare, buyu, **ay); bpy.data.objects.remove(c); bol_yumusak(o); k0 = kal - kasik
    for v in o.data.vertices: v.co.x -= (1 if v.co.x > 0 else -1) * .020 * _ss(k0, k0 - .05, v.co.z)
    return o


def azalt(V, F, n):
    q = ag('kaba', V, [tuple(map(int, f)) for f in F]); md = q.modifiers.new('r', 'DECIMATE'); md.ratio = min(1, n / len(F)); me = bpy.data.meshes.new_from_object(q.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(q); return np.array([tuple(v.co) for v in me.vertices]), np.array([tuple(p.vertices) for p in me.polygons if len(p.vertices) == 3])


def bol_yumusak(o, n=2, tur=2):
    md = o.modifiers.new('t', 'TRIS_TO_QUADS') if False else None; bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.join_triangles(bm, faces=bm.faces, angle_face_threshold=1.2, angle_shape_threshold=1.2); bm.to_mesh(o.data); bm.free()
    md = o.modifiers.new('s', 'SUBSURF'); md.levels = n; md.render_levels = n; me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.remove(md); o.data = me; me.polygons.foreach_set('use_smooth', [True] * len(me.polygons))


# ---------------------------------------------------------------- oyun ağı: parçalar, açılım (tool/skin/kalip.py dokusu), ağırlık
EN, BOY, PX = 1024, 1024, 900.                 # forma dokusu: alt 768 satır dikiş kalıbı, üst 256 satır süsler (yaka, pat, kuşak)
YER = dict(yaka=(8, 776, 504, 112), pat2=(8, 776, 504, 112), pat=(520, 776, 40, 200), dugme=(568, 776, 40, 40), astar=(984, 776, 32, 32), kara=(984, 816, 32, 32), kusak=(8, 896, 960, 120), plaka=(616, 776, 360, 112))   # x, y, en, boy (piksel, alttan)


class Parca:
    """V n×3, F m×3, U m×3×2 (piksel, alttan), yuksek: pişirilecek yüksek ağ (nesne) ya da None"""
    def __init__(s, V, F, U, yuksek=None, ad=''): s.V, s.F, s.U, s.yuksek, s.ad = np.asarray(V, float), np.asarray(F, int), np.asarray(U, float), yuksek, ad


def izgara(P, U, kapali=False, ters=False, ad=''):
    """P: a×b×3 noktalar, U: a×b×2 (piksel). kapali: a yönünde halka (U son sütun ayrı verilir: U (a+1)×b)"""
    a, b = P.shape[:2]; V = P.reshape(-1, 3); F, T = [], []; ia = a if kapali else a - 1
    for i in range(ia):
        for j in range(b - 1):
            q = [i * b + j, ((i + 1) % a) * b + j, ((i + 1) % a) * b + j + 1, i * b + j + 1]; u = [U[i, j], U[i + 1, j], U[i + 1, j + 1], U[i, j + 1]]
            for t in ((0, 1, 2), (0, 2, 3)):
                t = t[::-1] if ters else t; f = [q[k] for k in t]
                if len({tuple(np.round(V[k], 6)) for k in f}) == 3: F.append(f); T.append([u[k] for k in t])
    return Parca(V, F, T, ad=ad)


def halkalar(o):
    """açık kenarlar: sıralı nokta dizileri (metre), uzunlukça azalan"""
    bm = bmesh.new(); bm.from_mesh(o.data); h = [np.array([tuple(v.co) for v in x]) for x in KU._halkalar(bm) if len(x) > 12]; bm.free(); return h


def ornekle(H, n, bas=None, yon=None):
    """kapalı halkayı eşit yay boyuyla n noktaya örnekler; bas: başlangıca en yakın nokta; yon: ilk adımın gitmesi gereken yön"""
    H = np.asarray(H)
    if bas is not None: H = np.roll(H, -int(np.argmin(np.linalg.norm(H - np.array(bas), axis=1))), axis=0)
    if yon is not None and (H[max(1, len(H) // 12)] - H[0]) @ np.array(yon) < 0: H = np.concatenate([H[:1], H[1:][::-1]])
    S = np.concatenate([H, H[:1]]); d = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(S, axis=0), axis=1))]); u = np.linspace(0, d[-1], n + 1)[:-1]; return np.stack([np.interp(u, d, S[:, k]) for k in range(3)], 1), d[-1]


def yumusak_halka(P, tur=6):
    for _ in range(tur): P = P * .5 + (np.roll(P, 1, 0) + np.roll(P, -1, 0)) * .25
    return P


def durul(o, tur=5):
    """benzetimin bıçak sırtı kırışığı yumuşar (pişen normalde siyah çatlak bırakıyordu)"""
    bm = bmesh.new(); bm.from_mesh(o.data); vs = [v for v in bm.verts if not v.is_boundary]
    for _ in range(tur): bmesh.ops.smooth_vert(bm, verts=vs, factor=.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    bm.to_mesh(o.data); bm.free()


def dusur(o, n, ad='ts_dusuk', adim=.015):
    durul(o)
    # yüksek ağ → n üçgen; açık kenar korunur. Döner V, F
    q = o.copy(); q.data = o.data.copy(); bpy.context.scene.collection.objects.link(q); bm = bmesh.new(); bm.from_mesh(q.data); bmesh.ops.triangulate(bm, faces=bm.faces); kn = {v.index for e in bm.edges if e.is_boundary for v in e.verts}; m = len(bm.faces); bm.to_mesh(q.data); bm.free()
    q.vertex_groups.clear(); g = q.vertex_groups.new(name='kenar'); g.add([i for i in range(len(q.data.vertices)) if i not in kn], 1., 'REPLACE'); g.add(list(kn), .93, 'REPLACE'); md = q.modifiers.new('d', 'DECIMATE'); md.ratio = n / m; md.vertex_group = 'kenar'; md.vertex_group_factor = .6
    me = bpy.data.meshes.new_from_object(q.evaluated_get(bpy.context.evaluated_depsgraph_get())); q.modifiers.clear(); q.data = me; 
    # açık kenar aralığı ~adim: uzun kenarda gereksiz üçgen kalmaz, kıvrım yine okunur
    bm = bmesh.new(); bm.from_mesh(q.data); es = {}
    for h in KU._halkalar(bm):
        if len(h) < 12: continue
        son = h[0]; yol = 0.
        for a, b in zip(h, h[1:]):
            yol += (b.co - a.co).length
            if yol < adim or (b.co - h[0].co).length < adim * .5: es[b] = son
            else: son = b; yol = 0.
    bmesh.ops.weld_verts(bm, targetmap=es); bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=1e-4); bmesh.ops.triangulate(bm, faces=bm.faces); bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    # katlanmış ya da kıymık üçgen kalmasın: komşusuna ters bakan yüzün köşeleri yumuşar, kenarlar güzelleşir
    for _ in range(6):
        bm.normal_update(); kt = {v for e in bm.edges if len(e.link_faces) == 2 and e.link_faces[0].normal.dot(e.link_faces[1].normal) < .35 for v in e.verts if not v.is_boundary} | {v for f in bm.faces if f.calc_area() < 6e-6 for v in f.verts if not v.is_boundary}
        if not kt: break
        bmesh.ops.smooth_vert(bm, verts=list(kt), factor=.6, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    bmesh.ops.beautify_fill(bm, faces=bm.faces, edges=[e for e in bm.edges if not e.is_boundary], method='ANGLE'); bm.to_mesh(q.data); bm.free(); V, F = dizi(q); bpy.data.objects.remove(q); return V, F


# dikiş kalıbı erkek gövdenin ESKİ formasının ölçüsüne bağlı kalır: baskılar her kesimde aynı yere düşer (kalip.py ile aynı hesap)
ESKI = np.load(os.path.join(BURASI, 'kiyafet_veri', 'atlet.npz'))


def yay_tablosu(V, F, cy, E):
    """Yumuşatılmış kumaşın çevresi boyunca gerçek yay boyu: baskıdaki daire bedende daire kalsın. Döner f(P, arka) → orta çizgiden metre; yan dikişte tam E"""
    from scipy.ndimage import gaussian_filter
    from scipy.interpolate import RegularGridInterpolator as RG
    T = BVHTree.FromPolygons([tuple(v) for v in V], [tuple(map(int, f)) for f in F]); Z = np.linspace(V[:, 2].min() + .004, V[:, 2].max() - .002, 40); A = np.linspace(-np.pi, np.pi, 145); R = np.full((len(Z), len(A)), np.nan)
    for i, z in enumerate(Z):
        for j, a in enumerate(A):
            h = T.ray_cast(Vector((0, cy, float(z))), Vector((math.sin(a), math.cos(a), 0)), .30)
            if h[0] is not None: R[i, j] = h[3]
    lim = np.sqrt(1 / ((np.sin(A) / (REF['a'] * 1.12)) ** 2 + (np.cos(A) / (REF['b'] * 1.45)) ** 2)); med = np.nanmedian(R, 0); med = np.where(np.isnan(med), lim * .85, med); R = np.where(np.isnan(R), med, R); R = np.minimum(R, lim); R = gaussian_filter(R, (1.6, 1.6), mode=('nearest', 'wrap')); sig = lambda q: q
    P = np.stack([np.sin(A) * R, np.cos(A) * R], -1); d = np.concatenate([np.zeros((len(Z), 1)), np.cumsum(np.linalg.norm(np.diff(P, axis=1), axis=2), 1)], 1); on = RG((Z, A), d - d[:, 72:73], bounds_error=False, fill_value=None); S1 = d[:, 108] - d[:, 72]; S1b = d[:, 72] - d[:, 36]
    G = d - d[:, 72:73]; ta = np.empty_like(d)   # arka: orta = ±pi
    tam = d[:, -1:]; ta = np.where(A[None] >= 0, tam - d, -(d)); ar = RG((Z, A), ta, bounds_error=False, fill_value=None); S2 = tam[:, 0] - d[:, 108]; S2b = d[:, 36]
    def f(P, arka, m):
        z = np.clip(P[..., 2], Z[0], Z[-1]); a = np.arctan2(P[..., 0], P[..., 1] - cy); a = m + (a - m + np.pi) % (2 * np.pi) - np.pi
        if not arka: s = on(np.stack([z, np.clip(a, -np.pi, np.pi)], -1)); S = np.where(a >= 0, np.interp(z, Z, S1), np.interp(z, Z, S1b))
        else:
            isr = np.sign(m); q = np.clip(a * isr, 0, 2 * np.pi - 1e-6); s = np.where(q <= np.pi, ar(np.stack([z, np.where(isr > 0, np.minimum(q, np.pi), -np.minimum(q, np.pi))], -1)), 0) ; tas = q > np.pi; s2 = ar(np.stack([z, np.where(isr > 0, q - 2 * np.pi, 2 * np.pi - q)], -1)); s = np.where(tas, s2, s); S = np.where(isr > 0, np.interp(z, Z, S2), np.interp(z, Z, S2b)) * np.ones_like(s)
        o = np.abs(s) / S; return s + np.sign(s) * (E - S) * np.minimum(o, 1.25) ** 3
    return f


def duzle(V, F, tur=22):
    """kırışığı giderilmiş yüzey (yalnız ölçü için); açık kenar yerinde"""
    e = np.sort(np.concatenate([F[:, :2], F[:, 1:], F[:, [2, 0]]]), 1); E, say = np.unique(e, axis=0, return_counts=True); ken = np.zeros(len(V), bool); ken[E[say == 1].ravel()] = True; der = np.bincount(E.ravel(), minlength=len(V)).clip(1)[:, None]; W = V.copy()
    for _ in range(tur): k = np.zeros_like(W); np.add.at(k, E[:, 0], W[E[:, 1]]); np.add.at(k, E[:, 1], W[E[:, 0]]); W = np.where(ken[:, None], W, .4 * W + .6 * k / der)
    return W


def forma_uv(V, F, B):
    import kalip as K
    V0, V = V, duzle(V, F)
    ev = ESKI['forma_v'].astype(float) / KU.M; zmin = REF['zmin']; a, b, cy = REF['a'], REF['b'], REF['cy']; C = V[F].mean(1); par = np.zeros(len(F), int); UV = np.zeros((len(F), 3, 2)); kol = {}
    for i, k in enumerate(('r', 'l')):
        o, e = np.array(B.k['upperarm_' + k]), np.array(B.k['lowerarm_' + k]); d = (e - o) / np.linalg.norm(e - o); kol[i] = (o, d); t = (C - o) @ d; yan = C[:, 0] * (1 if i == 0 else -1); uz = np.linalg.norm(C - o - t[:, None] * d, axis=1); par[(t > .035) & (yan > abs(o[0]) - .01) & (uz < .16)] = 2 + i
    th = np.arctan2(C[:, 0] / a, (C[:, 1] - cy) / b); par[(par == 0) & (np.abs(th) > np.pi / 2)] = 1
    olcu = yay_tablosu(V, F, cy, K.CEYREK)
    for p in (0, 1):
        s = par == p; P = V0[F[s]]; m = np.arctan2(C[s, 0], C[s, 1] - cy)[:, None] * np.ones((1, 3))   # yer asıl köşeden (kıvrım derinliği açıyı değiştirmez), ölçü düzlenmiş yüzeyden
        UV[s, :, 0] = (K.ON_X if p == 0 else K.ARKA_X) + (-1 if p == 0 else 1) * olcu(P, p, m) * PX; UV[s, :, 1] = K.GOVDE_Y + (P[..., 2] - zmin) * PX
    for i in (0, 1):
        s = par == 2 + i
        if not s.any(): continue
        P = V0[F[s]]; o, d = kol[i]; q = P - o; t = q @ d; tu = ((V0[np.unique(F[s])] - o) @ d).max(); ust = np.array([0, 0, 1.]) - d * d[2]; ust /= np.linalg.norm(ust); on = np.array([0, 1., 0]); on -= d * (on @ d); on -= ust * (on @ ust); on /= np.linalg.norm(on)
        r = .075; aci = np.arctan2(q @ on, q @ ust); m = np.arctan2((C[s] - o) @ on, (C[s] - o) @ ust)[:, None]; aci = m + (aci - m + np.pi) % (2 * np.pi) - np.pi; UV[s, :, 0] = K.KOL_X[i] + aci * r * PX; UV[s, :, 1] = K.KOL_Y + (tu - t) * PX
    return UV, par


def _ref():
    d = np.load(os.path.join(BURASI, 'kiyafet_veri', 'atlet.npz')); V = d['forma_v'].astype(float) / KU.M; V = V[:]; z = V[:, 2].min(); o = V[(V[:, 2] > z + .12) & (V[:, 2] < z + .34) & (np.abs(V[:, 0]) < .24)]
    return dict(zmin=z, a=np.abs(o[:, 0]).max(), b=np.ptp(o[:, 1]) / 2, cy=(o[:, 1].max() + o[:, 1].min()) / 2)
REF = _ref()


def astar(V, F, derin=.045, ice=.0035, kalin=.0026, sec=None):
    """Açık kenarın içi: kumaş kalınlığı kadar yuvarlak dudak ve içeride derin kadar astar (Unity arka yüzü çizmez). sec(halka) → bu kenarda yapılsın mı"""
    o = ag('gecici', V, [tuple(map(int, f)) for f in F]); bm = bmesh.new(); bm.from_mesh(o.data); bm.normal_update(); R = []
    for h in KU._halkalar(bm):
        if len(h) < 8: continue
        P = np.array([tuple(v.co) for v in h])
        if sec and not sec(P): continue
        N = np.array([tuple(v.normal) for v in h]); I = np.zeros_like(P); hs = set(h)
        for i, v in enumerate(h):
            x = Vector()
            for e in v.link_edges:
                w = e.other_vert(v)
                if w not in hs: x += (w.co - v.co).normalized()
            I[i] = tuple(x.normalized()) if x.length > 1e-6 else (0, 0, 1)
        I = yumusak_halka(I, 4); I /= np.linalg.norm(I, axis=1, keepdims=True).clip(1e-6); N = yumusak_halka(N, 2)
        G = np.stack([P, P - N * kalin * .5 - I * kalin * .35, P - N * kalin, P - N * ice * 1.9 + I * derin], 1); x, y, w, b = YER['astar']; U = np.zeros((len(P) + 1, 4, 2)); U[..., 0] = x + w / 2; U[..., 1] = y + b / 2
        q = izgara(G, U, True); t = q.V[q.F[0]]; n = np.cross(t[1] - t[0], t[2] - t[0]); f0 = q.F[0][0] // 4
        T_ = BVHTree.FromPolygons([tuple(map(float, v)) for v in V], [tuple(map(int, f)) for f in F])
        for k in range(len(q.V)):   # astar kumaşın içinde kalır
            if k % 4 < 3: continue
            c, m_, _, _ = T_.find_nearest(Vector(map(float, q.V[k])), .1); g = (Vector(map(float, q.V[k])) - c).dot(m_)
            if g > -.0045: q.V[k] -= np.array(m_) * (g + .0045)
        if np.median([np.cross(q.V[f[1]] - q.V[f[0]], q.V[f[2]] - q.V[f[0]]) @ N[f[0] // 4] for f in q.F if min(k % 4 for k in f) >= 2]) > 0: q.F = q.F[:, ::-1]; q.U = q.U[:, ::-1]
        R.append(q)
    bm.free(); bpy.data.objects.remove(o); return R


def agirlik(B, V, F, tur=6, dis=('head', 'hand_r', 'hand_l')):
    """gövdenin en yakın yüzey noktasından kemik ağırlığı, kumaş boyunca yumuşatılır. Döner W (n × len(B.g))"""
    W = np.zeros((len(V), len(B.g))); yas = [i for i, g in enumerate(B.g) if g in dis or g.startswith(('thumb', 'index', 'middle', 'ring', 'pinky'))]; bw = B.w.copy(); bw[:, yas] = 0; tut = bw.sum(1) > .6
    tr = B.tri[tut[B.tri].all(1)]; bvh = BVHTree.FromPolygons([tuple(x) for x in B.v], [tuple(map(int, t)) for t in tr])
    for i, p in enumerate(V): q, n, f, d = bvh.find_nearest(Vector(map(float, p))); W[i] = bary(np.array(q), B.v[tr[f]]) @ bw[tr[f]]
    W /= W.sum(1, keepdims=True).clip(1e-9); E = np.unique(np.sort(np.concatenate([F[:, :2], F[:, 1:], F[:, [2, 0]]]), 1), axis=0); der = np.bincount(E.ravel(), minlength=len(V)).clip(1)[:, None]
    for _ in range(tur): k = np.zeros_like(W); np.add.at(k, E[:, 0], W[E[:, 1]]); np.add.at(k, E[:, 1], W[E[:, 0]]); W = .5 * W + .5 * k / der
    return W


def bary(p, t):
    a, b, c = t; v0, v1, v2 = b - a, c - a, p - a; d00, d01, d11, d20, d21 = v0 @ v0, v0 @ v1, v1 @ v1, v2 @ v0, v2 @ v1; k = d00 * d11 - d01 * d01
    if abs(k) < 1e-18: return np.array([1., 0, 0])
    v, w = (d11 * d20 - d01 * d21) / k, (d00 * d21 - d01 * d20) / k; r = np.clip([1 - v - w, v, w], 0, 1); return r / r.sum()


def dort(W, esik=.02):
    """kemik başına en çok 4 (Unity)"""
    e = np.sort(W, axis=1)[:, -4][:, None]; W = np.where(W >= np.maximum(e, esik), W, 0); return W / W.sum(1, keepdims=True)


def tasi(B1, B2, V, F, pay=.0065, tur=14, A2=None, alt=None):
    """erkek gövdede dikilen ağ → kadın gövde: yüzeye bağlı taşınır (aynı üçgen, aynı ağırlık merkezi, aynı uzaklık), kayma alanı yumuşatılır, gövdeye giren köşe itilir"""
    n1 = nrm(B1.v, B1.tri); n2 = nrm(B2.v, B2.tri); D = np.zeros_like(V)
    for i, p in enumerate(V):
        q, n, f, d = B1.bvh.find_nearest(Vector(map(float, p))); t = B1.tri[f]; b = bary(np.array(q), B1.v[t]); u = p - np.array(q); m1 = b @ n1[t]; m2 = b @ n2[t]; m1 /= np.linalg.norm(m1); m2 /= np.linalg.norm(m2); D[i] = b @ B2.v[t] + u + (m2 - m1) * (u @ m1) - p
    E = np.unique(np.sort(np.concatenate([F[:, :2], F[:, 1:], F[:, [2, 0]]]), 1), axis=0); der = np.bincount(E.ravel(), minlength=len(V)).clip(1)[:, None]
    for _ in range(tur): k = np.zeros_like(D); np.add.at(k, E[:, 0], D[E[:, 1]]); np.add.at(k, E[:, 1], D[E[:, 0]]); D = .4 * D + .6 * k / der
    V = V + D
    if A2 is not None:   # kadın gövdenin kapalı kabuğuna göre itme; itme kumaşa yayılır (göğüste iz ve delik kalmaz)
        for tur in range(16):
            g = np.maximum(0, pay + .0015 * (tur < 9) - A2(V)); m = V[E].mean(1); gm = np.maximum(0, pay - .001 - A2(m)); np.maximum.at(g, E[:, 0], gm); np.maximum.at(g, E[:, 1], gm); u = A2.egim(V) * g[:, None]   # köşe ve kenar ortası dışarıda
            if tur < 9:
                for _ in range(5): k = np.zeros_like(u); np.add.at(k, E[:, 0], u[E[:, 1]]); np.add.at(k, E[:, 1], u[E[:, 0]]); u = np.where(np.linalg.norm(u, axis=1)[:, None] > np.linalg.norm(k / der, axis=1)[:, None], u, k / der)
            V = V + u
        if alt is not None: V = disina(V, F, *alt)
        return V
    return it(B2, V, F, pay)


def disina(V, F, aV, aF, pay=.007, yay=40):
    """üst giysi alt giysinin (etek, şort) dışında kalır; itme kumaşa yayılır"""
    T = BVHTree.FromPolygons([tuple(map(float, v)) for v in aV], [tuple(map(int, f)) for f in aF]); E = np.unique(np.sort(np.concatenate([F[:, :2], F[:, 1:], F[:, [2, 0]]]), 1), axis=0); der = np.bincount(E.ravel(), minlength=len(V)).clip(1)[:, None]; zu = aV[:, 2].max() + .01; za = aV[:, 2].min(); V = V.copy(); mer = np.array([0, -.012])
    for tur in range(4):
        u = np.zeros_like(V)
        m = V[E].mean(1); X = np.concatenate([V, m]); uz = np.zeros(len(X)); yo = np.zeros_like(X)
        for i in np.nonzero((X[:, 2] < zu) & (X[:, 2] > za))[0]:   # yatay dışarı ışın: alttaki giysinin en dış yüzü nerede (köşe ve kenar ortası)
            d = X[i, :2] - mer; r = np.linalg.norm(d); d = Vector((*(d / r), 0)); yo[i] = d; h = T.ray_cast(Vector((mer[0], mer[1], float(X[i, 2]))) + d * .6, -d, .6)
            if h[0] is not None: uz[i] = max(0, (.6 - h[3]) + pay - r)
        g = uz[:len(V)].copy(); gm = uz[len(V):]; np.maximum.at(g, E[:, 0], gm); np.maximum.at(g, E[:, 1], gm); yy = V[:, :2] - mer; u[:, :2] = yy / np.linalg.norm(yy, axis=1, keepdims=True) * g[:, None]
        if tur == 0:
            f = u.copy()
            for _ in range(yay): k = np.zeros_like(f); np.add.at(k, E[:, 0], f[E[:, 1]]); np.add.at(k, E[:, 1], f[E[:, 0]]); k /= der; f = np.where((np.linalg.norm(u, axis=1) > np.linalg.norm(k, axis=1))[:, None], u, k * .985)
            u = f
        V = V + u
    return V


def it(B, V, F, pay=.0035, tur=3):
    V = V.copy()
    for _ in range(tur):
        for i, p in enumerate(V):
            q, n, f, d = B.bvh.find_nearest(Vector(map(float, p)), .05)
            if q is None: continue
            g = (Vector(map(float, p)) - q).dot(n)
            if g < pay: V[i] = p + np.array(n) * (pay - g)
    return V


def nrm(V, F):
    n = np.zeros_like(V); k = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]])
    for j in range(3): np.add.at(n, F[:, j], k)
    return n / np.linalg.norm(n, axis=1, keepdims=True).clip(1e-12)


# ---------------------------------------------------------------- pişirme: kıvrım normali, gölge, konum (doku uzayında)
def birlestir(R):
    """parçalar → V, F, U (piksel), P (üçgen → parça sırası)"""
    V, F, U, P, k = [], [], [], [], 0
    for i, r in enumerate(R): V.append(r.V); F.append(r.F + k); U.append(r.U); P += [i] * len(r.F); k += len(r.V)
    return np.concatenate(V), np.concatenate(F), np.concatenate(U), np.array(P)


def uvli(ad, V, F, U, en=EN, boy=BOY):
    me = bpy.data.meshes.new(ad); me.from_pydata(V.tolist(), [], F.tolist()); l = me.uv_layers.new(name='UVMap'); l.data.foreach_set('uv', (U.reshape(-1, 2) / (en, boy)).ravel().astype('f')); me.polygons.foreach_set('use_smooth', [True] * len(F)); me.validate(); o = bpy.data.objects.new(ad, me); bpy.context.scene.collection.objects.link(o); return o


def pisir(R, B, en=EN, boy=BOY, engel=(), kafes=.010, ray=.03, govde=True):
    """Döner dict: n (h×w×3 teğet normali), ao, poz (metre), dolu. Satır 0 = dokunun ALTI. engel: gölge düşüren başka nesneler"""
    sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.use_denoising = False; out = {}; ana = [r for r in R if r.yuksek is not None]; hep = uvli('hep', *birlestir(R)[:3], en, boy); O = [uvli('p%d' % i, r.V, r.F, r.U, en, boy) for i, r in enumerate(ana)]; bed = B.nesne('ts_golge'); nb_ = nrm(B.v, B.tri); bed.data.vertices.foreach_set('co', (B.v - nb_ * .004).ravel()) if len(bed.data.vertices) == len(B.v) else print('UYARI gölge gövdesi kaydırılmadı', len(bed.data.vertices), len(B.v));   # gölge gövdesi 4 mm içeride: kumaşa değen deri leke bırakmaz
    gizli = {o: o.hide_render for o in bpy.data.objects}
    def bir(ad, d, y, tur, img, sil, ornek):
        m = bpy.data.materials.new('pis'); m.use_nodes = True; t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = img; m.node_tree.nodes.active = t; d.data.materials.clear(); d.data.materials.append(m); sc.cycles.samples = ornek; bpy.ops.object.select_all(action='DESELECT'); ac_ = (d, y) if y else (d, *((bed,) if govde else ()), *engel)
        for o in bpy.data.objects: o.hide_render = o not in ac_
        d.hide_set(False); d.select_set(True)
        if y: y.hide_set(False); y.select_set(True)
        bpy.context.view_layer.objects.active = d; bpy.ops.object.bake(type=tur, use_selected_to_active=y is not None, cage_extrusion=kafes, max_ray_distance=ray, margin=5, margin_type='EXTEND', use_clear=sil)
    def al(img): a = np.empty(en * boy * 4, np.float32); img.pixels.foreach_get(a); return a.reshape(boy, en, 4)[..., :3].copy()
    def yeni(ad): i = bpy.data.images.new(ad, en, boy, alpha=False, float_buffer=True); i.colorspace_settings.name = 'Non-Color'; return i
    im = yeni('n'); im.generated_color = (.5, .5, 1, 1)
    for k, (d, r) in enumerate(zip(O, ana)): bir('n', d, r.yuksek, 'NORMAL', im, k == 0, 4)
    n = al(im); bos = np.abs(n).sum(-1) < 1e-4; n[bos] = (.5, .5, 1); v = n * 2 - 1; kotu = (v[..., 2] < .30) | (np.linalg.norm(v, axis=-1) < .5); n[kotu] = (.5, .5, 1); out['n'] = n
    im = yeni('p'); bir('p', hep, None, 'POSITION', im, True, 1); out['poz'] = al(im); im = yeni('a'); w = bpy.context.scene.world
    if w is None: w = bpy.data.worlds.new('w'); bpy.context.scene.world = w
    w.light_settings.distance = .12; bir('a', hep, None, 'AO', im, True, 48); a = al(im)[..., 0]; from scipy.ndimage import gaussian_filter
    out['ao'] = gaussian_filter(a, .8); out['dolu'] = np.abs(out['poz']).sum(-1) > 1e-5
    for o in O + [hep, bed]: bpy.data.objects.remove(o)
    for o, g in gizli.items():
        try: o.hide_render = g
        except ReferenceError: pass
    return out


def yuk_normal(h, px_m=PX):
    """yükseklik (metre) → teğet normali (satır 0 alt)"""
    dy, dx = np.gradient(h * px_m); n = np.stack([-dx, -dy, np.ones_like(h)], -1); return n / np.linalg.norm(n, axis=-1, keepdims=True)


def karistir(a, b):
    """iki teğet normali (UDN): a taban (0..1), b ek (-1..1)"""
    v = a * 2 - 1; r = np.stack([v[..., 0] / v[..., 2].clip(.2) + b[..., 0] / b[..., 2].clip(.2), v[..., 1] / v[..., 2].clip(.2) + b[..., 1] / b[..., 2].clip(.2), np.ones(a.shape[:2])], -1); return r / np.linalg.norm(r, axis=-1, keepdims=True) * .5 + .5


# ---------------------------------------------------------------- görüntü
def malz(ad, renk, puruz=.75, metal=0., kadife=.3, **g):
    m = bpy.data.materials.new(ad); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; r = [int(renk[i:i + 2], 16) / 255 for i in (1, 3, 5)]; b.inputs['Base Color'].default_value = (*[((x + .055) / 1.055) ** 2.4 if x > .04045 else x / 12.92 for x in r], 1)
    b.inputs['Roughness'].default_value = puruz; b.inputs['Metallic'].default_value = metal; b.inputs['Sheen Weight'].default_value = kadife; m.diffuse_color = b.inputs['Base Color'].default_value; return m


def cek(yol, yonler=((0, 1, .12),), merkez=(0, 0, 1.), en=1.2, px=(700, 900), ornek=32, zemin=None):
    """Cycles kareleri: yönler (kameranın durduğu yan). Döner: yazılan dosyalar"""
    sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.samples = ornek; sc.cycles.use_denoising = True; sc.render.resolution_x, sc.render.resolution_y = px; sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast' if hasattr(sc.view_settings, 'look') else 'None'
    if 'ts_kam' not in bpy.data.objects:
        k = bpy.data.objects.new('ts_kam', bpy.data.cameras.new('ts_kam')); sc.collection.objects.link(k); sc.camera = k; 
        if sc.world is None: w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.32, .40, .47, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .55
        for ad, e, b in (('anahtar', 60, .8), ('dolgu', 14, 2.), ('sirt', 70, .8)): l = bpy.data.lights.new('ts_' + ad, 'AREA'); l.energy = e; l.size = b; o = bpy.data.objects.new('ts_' + ad, l); sc.collection.objects.link(o)
    k = bpy.data.objects['ts_kam']; k.data.lens = 85; out = []; m = Vector(merkez)
    for i, y in enumerate(yonler):
        y = Vector(y).normalized(); uz = en / (36 * max(1, px[0] / px[1]) / 85) / (1 if px[0] >= px[1] else px[0] / px[1]) * (px[0] / px[1] if px[0] < px[1] else 1); k.location = m + y * uz; k.rotation_euler = (-y).to_track_quat('-Z', 'Y').to_euler()
        yan = y.cross(Vector((0, 0, 1))).normalized()
        for ad, p in (('anahtar', y * 1.8 - yan * 1.3 + Vector((0, 0, 1.5))), ('dolgu', y * 1.8 + yan * 1.8), ('sirt', -y * 1.6 + yan * 1. + Vector((0, 0, 1.4)))): l = bpy.data.objects['ts_' + ad]; l.location = m + p; l.rotation_euler = (-p).to_track_quat('-Z', 'Y').to_euler()
        f = f'{yol}{i}.png'; sc.render.filepath = f; bpy.ops.render.render(write_still=True); out.append(f)
    return out
