"""Kıyafet (2026-12-24, yasin: "oyuncuları ve skinleri blenderla üret"): forma ve şort bedene yapışık boyanmış yüzeyler değil, bol kesimli kumaş.
Eski ağın (oy_forma, oy_sort ve gövdeye birleşik beyaz yaka/manşet) dinlenme duruşundaki hali bollaştırılır, Blender kumaş benzetimiyle gövdenin
üstüne düşürülür (gerçek kıvrım), sadeleştirilir; ince kıvrım, dikiş ve dokuma ikinci UV'deki normal ve gölge dokusuna pişer.
Aynı nesne adı, aynı etiket, aynı kemik ağırlıkları ve aynı desen UV'si (UV0 Unity'de kurulur): Dükkan'ın bütün renk ve desenleri çalışır.
Uzunluklar model birimidir (1 birim ≈ 1,88 m)."""
import bpy, bmesh, math, os, sys
from mathutils import Matrix, Vector
from mathutils.kdtree import KDTree
from mathutils.bvhtree import BVHTree

M = 1 / 1.88   # metre → birim


def _secim(o):
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o


def _nesne(ad, bm):
    me = bpy.data.meshes.new(ad); bm.to_mesh(me); o = bpy.data.objects.new(ad, me); bpy.context.scene.collection.objects.link(o)
    for p in me.polygons: p.use_smooth = True
    return o


def _dunya(o):
    """nesnenin dinlenme duruşundaki ağı (dünya)"""
    bm = bmesh.new(); bm.from_mesh(o.data); bm.transform(o.matrix_world); return bm


def _seritler(govde, forma):
    """Gövdeye birleşik beyaz yaka ve manşet yüzleri: formanın açık kenarına değen, düşük v'li beyaz atlas hücresi. Döner: (yüz listesi)"""
    me = govde.data; uv = me.uv_layers[0].data; W = govde.matrix_world
    kd = KDTree(len(forma.data.vertices))
    for v in forma.data.vertices: kd.insert(forma.matrix_world @ v.co, v.index)
    kd.balance(); hucre = {}
    for p in me.polygons:
        c = W @ p.center
        if not (.60 < c.z < .86): continue
        h = tuple(round(x * 8 - .5) for x in uv[p.loop_start].uv); d = min(kd.find(W @ me.vertices[i].co)[2] for i in p.vertices); hucre.setdefault(h, []).append((p.index, d))
    # şerit hücresi: formaya değen yüz oranı en yüksek ve sayısı az olan
    en = max((h for h in hucre if len(hucre[h]) < 700), key=lambda h: sum(d < .003 for _, d in hucre[h]) / len(hucre[h]) if len(hucre[h]) > 20 else 0)
    print('kiyafet: atlas hücreleri', {h: (len(v), sum(d < .003 for _, d in v)) for h, v in hucre.items()}, 'şerit', en)
    return [i for i, _ in hucre[en]], en


def _yuzey(parcalar):
    """[(nesne, yüzler|None)] → tek kaynaklı yüzey (dünya, metre ölçeğinde)"""
    bm = bmesh.new()
    for o, sec in parcalar:
        W = o.matrix_world; sec = None if sec is None else set(sec); yer = {}
        for p in o.data.polygons:
            if sec is not None and p.index not in sec: continue
            vs = []
            for i in p.vertices:
                if i not in yer: yer[i] = bm.verts.new((W @ o.data.vertices[i].co) / M)
                vs.append(yer[i])
            try: bm.faces.new(vs)
            except ValueError: pass
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0012)
    bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=.0008); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.normal_update(); return bm


def _benzet(o, carpan, kare, **ay):
    """kumaş benzetimi: pin grubu 'pin'; carpan = çarpışma nesneleri. Son karenin ağı nesneye yazılır."""
    sc = bpy.context.scene; sc.frame_start = 1; sc.frame_end = kare
    for c in carpan:
        if not any(m.type == 'COLLISION' for m in c.modifiers): c.modifiers.new('carp', 'COLLISION')
        c.collision.thickness_outer = .003; c.collision.thickness_inner = .02; c.collision.cloth_friction = 12
    md = o.modifiers.new('kumas', 'CLOTH'); s = md.settings; cs = md.collision_settings
    s.quality = 7; s.mass = .18; s.air_damping = 2; s.tension_stiffness = 18; s.compression_stiffness = 9; s.shear_stiffness = 5; s.bending_stiffness = .6
    s.tension_damping = 8; s.compression_damping = 8; s.shear_damping = 6; s.bending_damping = .6; s.vertex_group_mass = 'pin'; s.pin_stiffness = 1.
    cs.collision_quality = 4; cs.distance_min = .003; cs.use_self_collision = True; cs.self_distance_min = .003
    for k, v in ay.items(): setattr(s, k, v)
    md.point_cache.frame_start = 1; md.point_cache.frame_end = kare
    for f in range(1, kare + 1): sc.frame_set(f)
    dg = bpy.context.evaluated_depsgraph_get(); e = o.evaluated_get(dg); me = bpy.data.meshes.new_from_object(e); o.modifiers.remove(md); o.data = me; sc.frame_set(1)
    bm = bmesh.new(); bm.from_mesh(me)
    for h in _halkalar(bm):
        if len(h) >= 24: _duz(h, 8)
    bmesh.ops.smooth_vert(bm, verts=[v for v in bm.verts if not v.is_boundary], factor=.35, use_axis_x=True, use_axis_y=True, use_axis_z=True); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = True


def _ss(a, b, x):
    u = max(0., min(1., (x - a) / (b - a))); return u * u * (3 - 2 * u)


def _beden(parcalar, vok=.011, kasik=None):
    """Giysilerin üstüne kesildiği temiz yüzey: gövde + eski giysi tek kapalı kabuğa (voksel) çevrilir, kas ve kenar basamakları yumuşatılır."""
    bm = _yuzey([(o, None) for o in parcalar]); bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary], sides=0); bmesh.ops.triangulate(bm, faces=bm.faces)
    if kasik is not None:   # bacaklar aralanır: birbirine değen uyluk içleri tek kabuğa kaynamasın (şort iki paça)
        for v in bm.verts:
            if v.co.z < kasik: v.co.x += (1 if v.co.x > 0 else -1) * .022 * _ss(kasik, kasik - .05, v.co.z)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); o = _nesne('ts_beden', bm); print('kiyafet: beden açık kenar', sum(not e.is_manifold for e in bm.edges)); bm.free()
    md = o.modifiers.new('k', 'SOLIDIFY'); md.thickness = .024; md.offset = -1; md.use_rim = True
    md = o.modifiers.new('r', 'REMESH'); md.mode = 'VOXEL'; md.voxel_size = vok; md.use_smooth_shade = True
    md = o.modifiers.new('y', 'SMOOTH'); md.factor = .5; md.iterations = 14
    md = o.modifiers.new('t', 'TRIANGULATE'); dg = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); bpy.data.objects.remove(o)
    V = [v.co.copy() for v in me.vertices]; N = [v.normal.copy() for v in me.vertices]; F = [tuple(p.vertices) for p in me.polygons]; return V, N, F


def _kes(V, N, F, alan):
    """alan(c) > 0 olan yanı atar; kenar tam sıfırda, düzgün çizgi (üçgenler bölünür)"""
    a = [alan(c) for c in V]; yeni = {}; G = []
    def ara(i, j):
        k = (min(i, j), max(i, j))
        if k not in yeni:
            u = a[i] / (a[i] - a[j]); V.append(V[i].lerp(V[j], u)); N.append(N[i].lerp(N[j], u).normalized()); a.append(0.); yeni[k] = len(V) - 1
        return yeni[k]
    for f in F:
        ic = [a[i] <= 0 for i in f]
        if all(ic): G.append(f); continue
        if not any(ic): continue
        q = []
        for x in range(3):
            i, j = f[x], f[(x + 1) % 3]
            if a[i] <= 0: q.append(i)
            if (a[i] <= 0) != (a[j] <= 0) and a[i] != 0 and a[j] != 0: q.append(ara(i, j))
        for x in range(1, len(q) - 1): G.append((q[0], q[x], q[x + 1]))
    return V, N, G


def _parca(V, N, F, tohum):
    """tohum noktasına en yakın köşenin bağlı parçası"""
    kom = {}
    for f in F:
        for i in f: kom.setdefault(i, set()).update(f)
    b = min(kom, key=lambda i: (V[i] - tohum).length_squared); al = {b}; y = [b]
    while y:
        for j in kom[y.pop()]:
            if j not in al: al.add(j); y.append(j)
    ix = {o: n for n, o in enumerate(sorted(al))}; return [V[i] for i in sorted(al)], [N[i] for i in sorted(al)], [tuple(ix[i] for i in f) for f in F if f[0] in al]


def _halkalar(bm):
    """açık kenar halkaları: [sıralı köşeler]"""
    kal = {e for e in bm.edges if e.is_boundary}; out = []
    while kal:
        e = kal.pop(); a, b = e.verts; h = [a, b]
        while True:
            n = next((x for x in h[-1].link_edges if x in kal), None)
            if n is None: break
            kal.discard(n); h.append(n.other_vert(h[-1]))
        if h[0] is h[-1]: h.pop()
        out.append(h)
    return sorted(out, key=len, reverse=True)


def _duz(h, tur=8):
    """kenar halkasını yumuşatır (dikili kenar pürüzsüz akar)"""
    for _ in range(tur):
        P = [v.co.copy() for v in h]; n = len(P)
        for i, v in enumerate(h): v.co = P[i] * .5 + (P[i - 1] + P[(i + 1) % n]) * .25


def _uzat(me, uzat):
    """uzat(merkez) → (yön, boy, açılma, sıra) ya da None: açık kenar kalıpla uzar (paça, etek, kol ağzı düz iner, içe kıvrılmaz)"""
    bm = bmesh.new(); bm.from_mesh(me)
    for h in _halkalar(bm):
        if len(h) < 24: continue
        mer = sum((v.co for v in h), Vector()) / len(h); u = uzat(mer)
        if not u: continue
        yon, boy, ac, sira = u; yon = yon.normalized(); _duz(h, 3); on = h
        for k in range(sira):
            yeni = []
            for v in on:
                d = v.co - mer; d = d - yon * d.dot(yon); d = d.normalized() if d.length > 1e-5 else d; yeni.append(bm.verts.new(v.co + yon * boy / sira + d * ac / sira))
            for i in range(len(on)):
                j = (i + 1) % len(on)
                try: bm.faces.new((on[i], on[j], yeni[j])); bm.faces.new((on[i], yeni[j], yeni[i]))
                except ValueError: pass
            on = yeni
        # ek yeri büzgü gibi durmasın: eski kenarın çevresi yumuşatılır
        yak = {v for v in h}
        for _ in range(4): yak |= {e.other_vert(v) for v in list(yak) for e in v.link_edges}
        yak = [v for v in yak if not v.is_boundary]
        for _ in range(14): bmesh.ops.smooth_vert(bm, verts=yak, factor=.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()


def _kur(ad, V, N, F, pin, uzat=None):
    me = bpy.data.meshes.new(ad); me.from_pydata([tuple(c) for c in V], [], F); me.update(); bm = bmesh.new(); bm.from_mesh(me)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0025); bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=.001); bm.to_mesh(me); bm.free()
    if uzat: _uzat(me, uzat)
    o = bpy.data.objects.new(ad, me); bpy.context.scene.collection.objects.link(o); g = o.vertex_groups.new(name='pin')
    for p in me.polygons: p.use_smooth = True
    for v in me.vertices:
        w = pin(v.co)
        if w > .01: g.add([v.index], w, 'REPLACE')
    return o


def _yaka_uydur(forma, govde, serit):
    """eski yakanın üst kenarı: z ≈ a + b·y + c·x² (metre)"""
    import numpy as np
    bm = _yuzey([(forma, None), (govde, serit)]); pt = [v.co for e in bm.edges if e.is_boundary for v in e.verts if abs(v.co.x) < .10]; zt = max(p.z for p in pt); pt = [p.copy() for p in pt if p.z > zt - .12]; bm.free()
    A = np.array([[1, p.y, p.x * p.x] for p in pt]); return np.linalg.lstsq(A, np.array([p.z for p in pt]), rcond=None)[0]


def forma_yuksek(B, kem, yaka, kadin=False):
    """Bol kesimli forma (yüksek çözünürlük, metre). B = _beden(); kem: kemik adı → dünya konumu (metre)."""
    V, N, F = [c.copy() for c in B[0]], [n.copy() for n in B[1]], B[2]; ka, kb, kc = yaka; kal = kem['thigh_r'].z; gog = kem['spine_03']
    def kol(c):
        k = 'r' if c.x > 0 else 'l'; a, b = kem['upperarm_' + k], kem['lowerarm_' + k]; d = b - a; t = (c - a).dot(d) / d.length_squared; return t, (c - a - d * t).length, d
    def f_kol(c):
        t, r, _ = kol(c); return t - .40 if t > .20 and r < .12 else -1.
    V, N, F = _kes(V, N, F, lambda c: c.z - (ka + kb * c.y + kc * c.x * c.x) if abs(c.x) < .16 else -1.)
    V, N, F = _kes(V, N, F, f_kol); V, N, F = _kes(V, N, F, lambda c: (kal + .035) - c.z)
    V, N, F = _parca(V, N, F, gog + Vector((0, .12, .05)))
    for i, c in enumerate(V):
        t, r, d = kol(c); w = _ss(.05, .35, t) if abs(c.x) > .17 else 0.; us = ka + kb * c.y + kc * c.x * c.x - c.z
        bol = (.007 + .017 * _ss(gog.z + .02, kal, c.z)) * (1 - w) + (.006 + .006 * _ss(.2, .6, t)) * w
        bol *= 1 - .8 * _ss(.25, .75, N[i].z)   # omuz üstünde bolluk yok, kumaş omuza oturur
        V[i] = c + N[i] * (.004 + bol * _ss(.0, .06, us))
    def pin(c):
        us = ka + kb * c.y + kc * c.x * c.x - c.z; return 1 - _ss(.015, .10, us) if abs(c.x) < .17 else 0.
    def uzat(m):
        if abs(m.x) > .15: _, _, d = kol(m); return d, .032, .003, 3
        if m.z < gog.z: return Vector((0, 0, -1)), .085, .006, 8
    return _kur('ts_forma_y', V, N, F, pin, uzat)


def sort_yuksek(B, kem, kadin=False):
    V, N, F = [c.copy() for c in B[0]], [n.copy() for n in B[1]], B[2]; kal = kem['thigh_r'].z; bel = kal + .10; diz = kem['calf_r'].z; pac = kal - (.215 if not kadin else .205) * (kal - diz) / .44
    V, N, F = _kes(V, N, F, lambda c: c.z - bel); V, N, F = _kes(V, N, F, lambda c: pac - c.z)
    # eller kalça hizasında: gövdeden ayrı parça olarak düşer
    V, N, F = _parca(V, N, F, Vector((0, -.10, kal)))
    for i, c in enumerate(V):
        ic = _ss(.0, .05, abs(c.x)); h = Vector((N[i].x, N[i].y, 0)); h = h.normalized() if h.length > 1e-3 else N[i]; bacak = _ss(kal + .02, kal - .08, c.z)
        V[i] = c + N[i].lerp(h, bacak).normalized() * (.004 + (.005 + .019 * _ss(kal, pac, c.z)) * (.35 + .65 * ic))
    return _kur('ts_sort_y', V, N, F, lambda c: 1 - _ss(.02, .07, bel - c.z), lambda m: (Vector((.02 if m.x > 0 else -.02, 0, -1)), .085, .005, 8) if m.z < kal - .05 else None)


KARA = (.0035, .0035)   # dokunun sol alt köşesi: giysinin koyu içi


def _dudak(bm, ice=.012, derin=.075):
    """açık kenarlar içe kıvrılır (kumaşın kalınlığı görünür, alttan bakınca içi boş kabuk durmaz)"""
    bm.normal_update()
    for h in _halkalar(bm):
        if len(h) < 8: continue
        N = [v.normal.copy() for v in h]; yeni = []
        for i, v in enumerate(h):
            ic = Vector()   # yüzeyin içine doğru yön: komşu iç köşelerin ortalaması
            for e in v.link_edges:
                w = e.other_vert(v)
                if w not in h: ic += w.co - v.co
            ic = ic.normalized() if ic.length > 1e-5 else Vector((0, 0, 1)); yeni.append(bm.verts.new(v.co - N[i] * ice + ic * .006, v))
        uv = bm.loops.layers.uv.active; kose = {v: next(l[uv].uv.copy() for l in v.link_loops) for v in h} if uv else None
        for i in range(len(h)):
            j = (i + 1) % len(h)
            try: f = bm.faces.new((h[i], h[j], yeni[j], yeni[i]))
            except ValueError: continue
            f.normal_update()
            if f.normal.dot(N[i]) > .2: f.normal_flip()
            if uv:   # açılımda ada açmaz: kenarın rengini okur
                for l in f.loops: l[uv].uv = kose[h[i]] if l.vert in (h[i], yeni[i]) else kose[h[j]]
        # Koyu iç: paça, kol ve yakanın içine bakınca arkadaki kort görünmesin (Unity arka yüzü çizmez). Tek tepeli koni, kemik uzvun içinden geçer.
        m = sum((v.co for v in yeni), Vector()) / len(yeni); icy = sum(((sum((e.other_vert(v).co for e in v.link_edges), Vector()) / len(v.link_edges)) - v.co for v in h), Vector()).normalized()
        dl = bm.verts.layers.deform.active; tepe = bm.verts.new(m + icy * derin)
        if dl:
            top = {}
            for v in yeni:
                for g, w in v[dl].items(): top[g] = top.get(g, 0) + w / len(yeni)
            en = sorted(top.items(), key=lambda x: -x[1])[:4]; t = sum(w for _, w in en)
            for g, w in en: tepe[dl][g] = w / t
        for i in range(len(h)):
            j = (i + 1) % len(h); f = bm.faces.new((yeni[i], yeni[j], tepe)); f.normal_update()
            if f.normal.dot(icy) > 0: f.normal_flip()
            if uv:
                for l in f.loops: l[uv].uv = KARA


def dusuk(yuk, ad, ucgen):
    """yüksek ağdan oyun ağı: açık kenar korunarak sadeleşir, kenar dudağı eklenir, ikinci işlere (pişirme) hazır açılım alır"""
    bm = bmesh.new(); bm.from_mesh(yuk.data); bmesh.ops.triangulate(bm, faces=bm.faces); o = _nesne(ad, bm); g = o.vertex_groups.new(name='kenar')
    kn = {v.index for e in bm.edges if e.is_boundary for v in e.verts}; bm.free()
    for i in range(len(o.data.vertices)): g.add([i], .92 if i in kn else 1., 'REPLACE')
    _secim(o); md = o.modifiers.new('d', 'DECIMATE'); md.ratio = ucgen / len(o.data.polygons); md.vertex_group = 'kenar'; md.vertex_group_factor = .6; bpy.ops.object.modifier_apply(modifier='d'); o.vertex_groups.clear()
    for p in o.data.polygons: p.use_smooth = True
    return o


def dudakla(o):
    bm = bmesh.new(); bm.from_mesh(o.data); _dudak(bm); bmesh.ops.triangulate(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free()
    for p in o.data.polygons: p.use_smooth = True


def ustune(ust, alt, pay=.007, yay=0):
    """ust giysi alt giysinin dışında kalır (formanın eteği şortun üstünde). yay: itmenin kumaşa yayılma turu (basamak olmasın)"""
    import numpy as np
    dg = bpy.context.evaluated_depsgraph_get(); T = BVHTree.FromObject(alt, dg); me = ust.data; N = len(me.vertices); n = 0
    E = np.array([tuple(e.vertices) for e in me.edges]); der = np.bincount(E.ravel(), minlength=N).clip(1)
    for tur in range(4):
        co = np.array([tuple(v.co) for v in me.vertices]); it = np.zeros((N, 3))
        for k in range(N):
            q, no, _, d = T.find_nearest(Vector(co[k]), .06)
            if q is None: continue
            g = (Vector(co[k]) - q).dot(no)
            if g < pay: it[k] = np.array(no) * (pay - g); n += 1
        top = it.copy()
        if yay and tur == 0:
            f = it.copy()
            for _ in range(yay):
                o = np.zeros((N, 3)); np.add.at(o, E[:, 0], f[E[:, 1]]); np.add.at(o, E[:, 1], f[E[:, 0]]); o /= der[:, None]
                f = np.where(np.linalg.norm(it, axis=1)[:, None] > np.linalg.norm(o, axis=1)[:, None], it, o * .992)
            top = f
        me.vertices.foreach_set('co', (co + top).ravel())
    me.update(); print('kiyafet: üste alınan köşe', n)


def bel_kes(sort, etek_z, pay=.045):
    """şortun formanın altında kalan üstü atılır (görünmez yüz, etekten taşma)"""
    bm = bmesh.new(); bm.from_mesh(sort.data); bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, etek_z + pay), plane_no=(0, 0, 1), clear_outer=True)
    # formanın altında kalan şerit içeri alınır: etek dışarı itilmez
    ust = [v for v in bm.verts if v.co.z > etek_z - .004]
    for v in ust:
        k = min(1., (v.co.z - etek_z + .004) / .025); r = Vector((v.co.x, v.co.y - .012, 0)); v.co -= r.normalized() * .013 * k
    bm.to_mesh(sort.data); bm.free()
    for p in sort.data.polygons: p.use_smooth = True


def yumusat(o, z0, z1, tur=4):
    bm = bmesh.new(); bm.from_mesh(o.data); vs = [v for v in bm.verts if z0 < v.co.z < z1 and not v.is_boundary]
    for _ in range(tur): bmesh.ops.smooth_vert(bm, verts=vs, factor=.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    bm.to_mesh(o.data); bm.free()


def ac(nesneler, pay=.012):
    """iki giysi tek dokuda: ortak açılım"""
    bpy.ops.object.select_all(action='DESELECT')
    for o in nesneler: (o.data.uv_layers.get('UVMap') or o.data.uv_layers.new(name='UVMap')); o.select_set(True)
    bpy.context.view_layer.objects.active = nesneler[0]; bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(86), island_margin=pay, area_weight=.6); bpy.ops.object.mode_set(mode='OBJECT')
    for o in nesneler:   # köşe KARA'ya ayrılır
        for l in o.data.uv_layers['UVMap'].data: l.uv = (.012 + l.uv[0] * .986, .012 + l.uv[1] * .986)


def pisir(ciftler, yol, PX=512, dikis=None):
    """ciftler: [(düşük, yüksek)]. yol + '_n.png' (normal) ve yol + '_g.png' (gölge + dikiş, orta gri = etkisiz)"""
    import numpy as np
    sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.samples = 24; sc.cycles.use_denoising = False; out = {}
    for tur in ('NORMAL', 'AO', 'POSITION', 'SAHIP'):
        sc.cycles.samples = 1 if tur in ('POSITION', 'SAHIP') else 24   # konum pişirmesi örnekleri toplar: tek örnek = gerçek konum
        img = bpy.data.images.new('pis_' + tur, PX, PX, alpha=False, float_buffer=True); img.colorspace_settings.name = 'Non-Color'
        for k, (d, y) in enumerate(ciftler):
            m = bpy.data.materials.new('pis'); m.use_nodes = True; t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = img; m.node_tree.nodes.active = t; d.data.materials.clear(); d.data.materials.append(m)
            bpy.ops.object.select_all(action='DESELECT')
            for o in bpy.data.objects: o.hide_render = o not in (d, y)
            y.select_set(True); d.select_set(True); bpy.context.view_layer.objects.active = d
            if tur == 'SAHIP':
                b = m.node_tree.nodes['Principled BSDF']; b.inputs['Emission Color'].default_value = ((k + 1) / 8, 0, 0, 1); b.inputs['Emission Strength'].default_value = 1; y.select_set(False)
                bpy.ops.object.bake(type='EMIT', use_selected_to_active=False, margin=6, use_clear=k == 0); continue
            bpy.ops.object.bake(type=tur, use_selected_to_active=True, cage_extrusion=.012, max_ray_distance=.04, margin=6, use_clear=k == 0)
        a = np.empty(PX * PX * 4, np.float32); img.pixels.foreach_get(a); out[tur] = a.reshape(PX, PX, 4)[..., :3].copy()
    return out


def bant_ciz(o, gen=.016):
    """Beyaz yaka ve kol bandı (eski formada da vardı): düşük ağ açık kenardan gen uzaklıktaki çizgiden bölünür, bant yüzleri işaretlenir. Ayrı şerit
    konmaz: kumaşla aynı yüzey olduğundan hiçbir harekette ayrılmaz, içine girmez."""
    import numpy as np
    from mathutils.geometry import intersect_point_line as pl
    bm = bmesh.new(); bm.from_mesh(o.data); isr = bm.faces.layers.int.new('bant'); zz = [v.co.z for v in bm.verts]; orta = (min(zz) + max(zz)) / 2; H = [h for h in _halkalar(bm) if len(h) >= 8 and sum(v.co.z for v in h) / len(h) > orta]
    P = [[v.co.copy() for v in h] for h in H]
    def uz(c):
        b = 9.
        for h in P:
            for k in range(len(h)):
                q, t = pl(c, h[k - 1], h[k]); q = h[k - 1] if t < 0 else h[k] if t > 1 else q; b = min(b, (c - q).length)
        return b
    D = {v: uz(v.co) for v in bm.verts}
    for v, d in list(D.items()):   # çizgiye çok yakın köşe çizgiye oturur: kıymık üçgen çıkmaz
        if abs(d - gen) < .0035: D[v] = gen
    yeni = []
    for e in list(bm.edges):
        a, b = e.verts; da, db = D[a] - gen, D[b] - gen
        if da * db < 0: _, n = bmesh.utils.edge_split(e, a, da / (da - db)); D[n] = gen; yeni.append(n)
    cz = [v for v in bm.verts if D[v] == gen]; bmesh.ops.connect_verts(bm, verts=cz); bmesh.ops.triangulate(bm, faces=bm.faces); n = 0
    for f in bm.faces:
        if all(D[v] <= gen for v in f.verts) and any(D[v] < gen for v in f.verts): f[isr] = 1; n += 1
    bm.to_mesh(o.data); bm.free()
    for p in o.data.polygons: p.use_smooth = True
    print('kiyafet: bant', n, 'üçgen')


def bant_ayir(o, kab=.0016):
    """işaretli yüzler formadan çıkar; döner V, F, W, grup adları. Bant kumaştan kab kadar kabarık durur (dikişli biye)."""
    import numpy as np
    me = o.data; isr = me.attributes['bant'].data; adl = [g.name for g in o.vertex_groups]; yz = [p for p in me.polygons if isr[p.index].value]; ks = sorted({v for p in yz for v in p.vertices}); sira = {v: i for i, v in enumerate(ks)}
    N = {v: Vector() for v in ks}
    for p in yz:
        for v in p.vertices: N[v] += p.normal * p.area
    ic = {v for p in me.polygons if not isr[p.index].value for v in p.vertices}
    V = np.array([tuple(me.vertices[v].co + N[v].normalized() * (kab if v not in ic else 0)) for v in ks]); W = np.zeros((len(ks), len(adl)))
    for v in ks:
        for g in me.vertices[v].groups: W[sira[v], g.group] = g.weight
    F = np.array([[sira[v] for v in p.vertices] for p in yz]); sil = {p.index for p in yz}
    bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[bm.faces[i] for i in sil], context='FACES'); bm.to_mesh(me); bm.free(); return V, F, W, adl


def halka_bilgi(yuk):
    """yüksek ağın açık kenarları: [(noktalar Nx3, boy, tür)]; tür: yaka, kol, etek, bel, paca"""
    import numpy as np
    bm = bmesh.new(); bm.from_mesh(yuk.data); out = []; sort = 'sort' in yuk.name
    for h in _halkalar(bm):
        if len(h) < 24: continue
        P = np.array([tuple(v.co) for v in h]); m = P.mean(0); zz = [v.co.z for v in bm.verts]; ust = m[2] > (min(zz) + max(zz)) / 2
        tur = ('bel' if ust else 'paca') if sort else 'kol' if abs(m[0]) > .15 else 'yaka' if ust else 'etek'
        out.append((P, tur))
    bm.free(); return out


def golge(R, yukler, sahip=None):
    """Kumaş dokusu (0,5 = etkisiz): kıvrım gölgesi, çift sıra dikiş, yaka ve bel fitili, yan dikiş, ince dokuma. R = pisir()"""
    import numpy as np
    from scipy.spatial import cKDTree
    P = R['POSITION']; ao = R['AO'][..., 0]; H, W = ao.shape; dolu = np.abs(P).sum(-1) > 1e-6
    n = R['NORMAL'] * 2 - 1; g = .5 * (.50 + .50 * np.clip(ao, 0, 1) ** 1.3)
    pts, mes, tur, ait = [], [], [], []
    for m, y in enumerate(yukler):
        for Q, t in halka_bilgi(y):
            S = np.concatenate([Q, Q[:1]]); d = np.linalg.norm(np.diff(S, axis=0), axis=1); s0 = np.concatenate([[0], np.cumsum(d)])
            L = s0[-1]; u = np.arange(0, L, .0015); pts.append(np.stack([np.interp(u, s0, S[:, k]) for k in range(3)], -1)); mes.append(u); tur += [t] * len(u); ait += [m] * len(u)
    mes = np.concatenate(mes); tur = np.array(tur); X = P[dolu]; Y = np.concatenate(pts); ait = np.array(ait); hangi = sahip[dolu]
    d = np.ones(len(X)); a = np.zeros(len(X)); t = np.full(len(X), 'yok ')
    for m in range(len(yukler)):    # her giysi yalnız kendi kenarının dikişini alır
        w = np.where(ait == m)[0]; q = hangi == m; dd, ii = cKDTree(Y[w]).query(X[q]); d[q] = dd; a[q] = mes[w][ii]; t[q] = tur[w][ii]
    k = np.ones(len(X)); cizgi = lambda c, w: np.exp(-((d - c) / w) ** 2)
    dik = ((a % .013) < .0085).astype(float); hem = np.isin(t, ('etek', 'kol', 'paca'))
    for c in (.017, .024): k += hem * (.42 * dik * cizgi(c, .0016) - .22 * (1 - dik) * cizgi(c, .0018))
    k -= hem * .22 * cizgi(.0295, .0026)                                         # dikişin altındaki kıvrım çizgisi
    yk = t == 'yaka'; k += yk * (d < .017) * .07 * np.sign(np.sin(a / .0075 * 2 * np.pi)); k -= yk * .30 * cizgi(.0195, .0022)
    bl = t == 'bel'; k += 0
    rng = np.random.default_rng(3); g[dolu] = g[dolu] * k
    dok = rng.normal(0, .012, (H, W)); g = np.where(dolu, g + dok * .5, .5)
    # açılım dışını en yakın dolu pikselle doldur (mip zinciri komşu renge taşmaz)
    from scipy.ndimage import distance_transform_edt
    _, (iy, ix) = distance_transform_edt(~dolu, return_indices=True); g = g[iy, ix]; nn = R['NORMAL'][iy, ix]
    v = nn * 2 - 1; boy = np.linalg.norm(v, axis=-1); kotu = (v[..., 2] < .35) | (boy < .5); nn = np.where(kotu[..., None], (.5, .5, 1.), nn)   # ışın öbür bacağa değmiş
    b = max(2, H // 100); g[:b, :b] = .10; nn[:b, :b] = (.5, .5, 1.)
    return np.clip(g, 0, 1), np.clip(nn, 0, 1)


def png(yol, a):
    import numpy as np
    b = np.ones((a.shape[0], a.shape[1], 4), np.float32); b[..., :3] = a[..., None] if a.ndim == 2 else a
    im = bpy.data.images.new(yol, a.shape[1], a.shape[0], alpha=False); im.colorspace_settings.name = 'Non-Color'; im.pixels.foreach_set(b.ravel()); im.filepath_raw = yol; im.file_format = 'PNG'; im.save(); bpy.data.images.remove(im)


def agirlik(o, kaynaklar):
    """Kemik ağırlıkları eski giysiden ve deriden (en yakın yüzey noktası), sonra yumuşatılır. kaynaklar: FBX ağları (dünya/M)"""
    import numpy as np
    adlar = sorted({g.name for k in kaynaklar for g in k.vertex_groups}); sira = {a: i for i, a in enumerate(adlar)}; VV, FF, WW = [], [], []
    for k in kaynaklar:
        bm = _dunya(k); t0 = len(VV); gi = {g.index: g.name for g in k.vertex_groups}; me = k.data
        for v in me.vertices:
            w = np.zeros(len(adlar))
            for g in v.groups: w[sira[gi[g.group]]] = g.weight
            VV.append((k.matrix_world @ v.co) / M); WW.append(w / max(w.sum(), 1e-9))
        me.calc_loop_triangles(); FF += [tuple(t0 + i for i in t.vertices) for t in me.loop_triangles]; bm.free()
    T = BVHTree.FromPolygons(VV, FF); WW = np.array(WW); W = np.zeros((len(o.data.vertices), len(adlar)))
    from mathutils.geometry import barycentric_transform
    for i, v in enumerate(o.data.vertices):
        q, n, f, d = T.find_nearest(v.co); a, b, c = FF[f]; e = barycentric_transform(q, VV[a], VV[b], VV[c], Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1)))
        w = np.clip(np.array(e), 0, 1); w /= w.sum(); W[i] = w[0] * WW[a] + w[1] * WW[b] + w[2] * WW[c]
    E = np.array([tuple(e.vertices) for e in o.data.edges]); der = np.bincount(E.ravel(), minlength=len(W)).clip(1)[:, None]
    for _ in range(3):
        k = np.zeros_like(W); np.add.at(k, E[:, 0], W[E[:, 1]]); np.add.at(k, E[:, 1], W[E[:, 0]]); W = .5 * W + .5 * k / der
    # kemik başına en çok 4 (Unity), küçükler atılır
    es = np.sort(W, axis=1)[:, -4][:, None]; W = np.where(W >= np.maximum(es, .02), W, 0); W /= W.sum(1, keepdims=True); return adlar, W


def sd_ag(sd, aw):
    """yeni şortun ağırlıklı kopyası, dünya/M uzayından FBX uzayına (agirlik() kaynağı olsun)"""
    k = sd.copy(); k.data = sd.data.copy(); bpy.context.scene.collection.objects.link(k); k.hide_render = True
    for v in k.data.vertices: v.co = v.co * M
    for j, a in enumerate(aw[0]):
        vg = k.vertex_groups.new(name=a)
        for i in range(len(aw[1])):
            if aw[1][i, j] > 0: vg.add([i], float(aw[1][i, j]), 'REPLACE')
    return k


def uret(fbx, out, forma_uc=640, sort_uc=520, PX=1024, kare=20):
    """Bir gövdenin giysisi: out + '.npz' (ağ, açılım, ağırlık; FBX dünya birimi) ve out + '_kumas.png', '_kivrim.png' (gölge+dikiş, normal)."""
    import numpy as np
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=fbx)
    ar = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); ar.data.pose_position = 'REST'; bpy.context.view_layer.update()
    O = bpy.data.objects; f, s, g = O['oy_forma__forma'], O['oy_sort__sort'], O['oy_govde__govde']; y, _ = _seritler(g, f); kem = {b.name: (ar.matrix_world @ b.head_local) / M for b in ar.data.bones}; kadin = 'kadin' in os.path.basename(fbx)
    def kopya(o):
        bm = _dunya(o); bm.transform(Matrix.Scale(1 / M, 4)); return _nesne('carp_' + o.name, bm)
    carp = [kopya(x) for x in (f, s, g)]
    fy = forma_yuksek(_beden((f, s, g)), kem, _yaka_uydur(f, g, y), kadin); sy = sort_yuksek(_beden((f, s, g), kasik=kem['thigh_r'].z - .05), kem, kadin)
    _benzet(fy, carp, kare); _benzet(sy, carp, kare)
    ez = float(np.percentile([v.co.z for v in fy.data.vertices], 1)); bel_kes(sy, ez); ustune(fy, sy, .006, yay=60)
    fd, sd = dusuk(fy, 'ts_forma', forma_uc), dusuk(sy, 'ts_sort', sort_uc); ustune(fd, sd, .007); bant_ciz(fd); ac([fd, sd]); aw = [agirlik(fd, (f, g, s)), agirlik(sd, (s, g))]
    # etek şortla birlikte bükülür: uyluk kalkınca şort formanın önüne çıkmasın (alt 12 cm'de ağırlık şortunkine geçer)
    ga, Wa = aw[0]; gb, Wb = agirlik(fd, (sd_ag(sd, aw[1]),)); alt = min(v.co.z for v in fd.data.vertices); tum = sorted(set(ga) | set(gb)); X = np.zeros((len(Wa), len(tum))); Y = X.copy()
    for j, a in enumerate(ga): X[:, tum.index(a)] = Wa[:, j]
    for j, a in enumerate(gb): Y[:, tum.index(a)] = Wb[:, j]
    k = np.array([_ss(alt + .12, alt + .03, v.co.z) for v in fd.data.vertices])[:, None]; W = X * (1 - k) + Y * k; es = np.sort(W, axis=1)[:, -4][:, None]; W = np.where(W >= np.maximum(es, .02), W, 0); aw[0] = (tum, W / W.sum(1, keepdims=True))
    for o, (adlar, W) in zip((fd, sd), aw):
        for j, a in enumerate(adlar):
            if W[:, j].max() > 0:
                vg = o.vertex_groups.new(name=a)
                for i in np.nonzero(W[:, j])[0]: vg.add([int(i)], float(W[i, j]), 'REPLACE')
        dudakla(o)
    R = pisir([(fd, fy), (sd, sy)], out, PX); gr, n = golge(R, [fy, sy], np.rint(R['SAHIP'][..., 0] * 8).astype(int) - 1); png(out + '_kumas.png', gr); png(out + '_kivrim.png', n)
    BN = bant_ayir(fd); veri = {'bant_v': (BN[0] * M).astype(np.float32), 'bant_f': BN[1].astype(np.int32), 'bant_w': BN[2].astype(np.float32), 'bant_g': np.array(BN[3])}
    for ad, o in (('forma', fd), ('sort', sd)):
        me = o.data; gi = {g.index: g.name for g in o.vertex_groups}; adl = [g.name for g in o.vertex_groups]; W = np.zeros((len(me.vertices), len(adl)), np.float32)
        for v in me.vertices:
            for x in v.groups: W[v.index, adl.index(gi[x.group])] = x.weight
        veri.update({ad + '_v': np.array([tuple(v.co * M) for v in me.vertices], np.float32), ad + '_f': np.array([tuple(p.vertices) for p in me.polygons], np.int32),
                     ad + '_uv': np.array([tuple(l.uv) for l in me.uv_layers.active.data], np.float32), ad + '_w': W, ad + '_g': np.array(adl)}); print('kiyafet:', ad, len(me.polygons), 'üçgen', 'ağırlıksız', int((W.sum(1) < .5).sum()))
    np.savez_compressed(out + '.npz', **veri); return fd, sd, fy, sy


def giydir(o, yol, ad, malzeme=None):
    """Hazır kumaş ağını eski nesnenin yerine koyar: ad, etiket, malzeme ve kemik bağı aynı kalır. 2. açılım katmanı 'kumas'."""
    import numpy as np
    d = np.load(yol, allow_pickle=False); me = bpy.data.meshes.new(o.data.name); mi = o.matrix_world.inverted(); me.from_pydata([mi @ Vector(map(float, v)) for v in d[ad + '_v']], [], d[ad + '_f'].tolist())
    a = me.uv_layers.new(name='desen'); b = me.uv_layers.new(name='kumas'); b.data.foreach_set('uv', d[ad + '_uv'].ravel())
    for m in o.data.materials: me.materials.append(m)
    if ad + '_uv0' in d: a.data.foreach_set('uv', d[ad + '_uv0'].ravel()); me.polygons.foreach_set('material_index', d[ad + '_m'])
    me.polygons.foreach_set('use_smooth', [True] * len(me.polygons)); o.vertex_groups.clear(); eski = o.data; o.data = me
    W = d[ad + '_w']
    for j, g in enumerate(d[ad + '_g']):
        vg = o.vertex_groups.new(name=str(g))
        for i in np.nonzero(W[:, j])[0]: vg.add([int(i)], float(W[i, j]), 'REPLACE')
    me.update(); return o



def hazirla(govde, forma, kem, yol=None, beyaz=None):
    """yol: uret() çıktısı; beyaz yaka ve kol bantları gövde ağına katılır (atlasın eski şerit hücresi). Gövde ağı yeni kıyafete hazırlanır: beyaz yaka ve manşet şeritleri kalkar (yeni formanın altında kalır), çorabın alt ucu ayakkabının içine daralır. Forma değişmeden ÖNCE çağrılır."""
    import numpy as np
    yy, _ = _seritler(govde, forma); bm = bmesh.new(); bm.from_mesh(govde.data); bm.faces.ensure_lookup_table(); uv = bm.loops.layers.uv.active; ub = sum((l[uv].uv for l in bm.faces[yy[0]].loops), Vector((0, 0))) / len(bm.faces[yy[0]].loops); mi = bm.faces[yy[0]].material_index; bmesh.ops.delete(bm, geom=[bm.faces[i] for i in yy], context='FACES')
    W = govde.matrix_world; Wi = W.inverted(); n = 0
    for v in bm.verts:
        c = W @ v.co / M
        if c.z > .15: continue
        a = kem['foot_r'] if c.x > 0 else kem['foot_l']; m = Vector((a.x, a.y - .008, c.z)); k = 1 - .22 * _ss(.15, .10, c.z); v.co = Wi @ ((m + (c - m) * k) * M); n += 1
    if yol:
        d = np.load(yol); dl = bm.verts.layers.deform.verify(); sira = {g.name: g.index for g in govde.vertex_groups}; vs = []
        for v, w in zip(d['bant_v'], d['bant_w']):
            x = bm.verts.new(Wi @ Vector(map(float, v))); vs.append(x)
            for g, k in zip(d['bant_g'], w):
                if k > 0: x[dl][sira[str(g)] if str(g) in sira else sira.setdefault(str(g), govde.vertex_groups.new(name=str(g)).index)] = float(k)
        for t in d['bant_f']:
            f = bm.faces.new([vs[i] for i in t]); f.smooth = True; f.material_index = mi
            for l in f.loops: l[uv].uv = ub
    bm.to_mesh(govde.data); bm.free(); govde.data.update(); print('kiyafet: şerit yüzü', len(yy), 'daralan çorap köşesi', n)

if __name__ == '__main__':
    uret(*sys.argv[sys.argv.index('--') + 1:][:2])
