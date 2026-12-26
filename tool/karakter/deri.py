"""Oyuncunun teni (2026-12-26, yasin: "Kaliteyi artıralım blender kullanmalısın"): yüz, el, kol ve bacak tek ağ, iki gövdede aynı üçgen ve açılım.
Kişi aynı kalır (oranlar, ten, göz rengi); yüze ince biçim (yanak, burun, dudak, göz kapağı), göz küresi, kirpik, kaş telleri, tırnak ve eklem çizgisi gelir.
  python3 -I deri.py -- <b_e.npz> <b_k.npz> <MakeHuman data dizini> <çıktı klasörü>
Çıktı deri.npz: ve, vk (m), f, u (0..1), w, g, bolge (üçgen: 0 ten, 1 göz, 2 kirpik) ve deri_<e|k>.png (RGB çarpan / 1,25; A kaş), deri_<e|k>_n.png (normal, gölge)"""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kesim import *
from scipy.spatial import cKDTree
from scipy.ndimage import gaussian_filter
from PIL import Image, ImageDraw
N_ = 1024
# yüzün biçimi: (hedef, erkek, kadın) ağırlık; hepsi küçük, kişi değişmez
BICIM = [('cheek/{y}-cheek-bones-incr', .35, .45), ('cheek/{y}-cheek-volume-incr', .0, .30), ('cheek/{y}-cheek-inner-decr', .25, .10), ('chin/chin-width-incr', .22, .0), ('chin/chin-bones-incr', .30, .0), ('chin/chin-prominent-incr', .28, .10), ('chin/chin-triangle', .0, .30),
         ('nose/nose-hump-incr', .10, .0), ('nose/nose-base-up', .20, .0), ('nose/nose-compression-compress', .25, .0), ('nose/nose-curve-convex', .0, .25), ('nose/nose-point-down', .0, .32), ('nose/nose-width3-decr', .0, .20), ('nose/nose-flaring-decr', .25, .30), ('mouth/mouth-angles-up', 1.0, 1.1), ('mouth/mouth-upperlip-volume-incr', .0, .12), ('mouth/mouth-lowerlip-volume-incr', .0, .12), ('mouth/mouth-cupidsbow-incr', .10, .25), ('mouth/mouth-scale-horiz-incr', .22, .10),
         ('eyes/{y}-eye-eyefold-convex', .25, .30), ('eyes/{y}-eye-corner2-up', .20, .55), ('eyes/{y}-eye-height2-decr', .38, .22), ('eyes/{y}-eye-bag-decr', .30, .50), ('eyebrows/eyebrows-trans-forward', .25, .0)]


def hedef(D, ad):
    q = [l.split() for l in open(f'{D}/targets/{ad}.target') if l.strip() and l[0] != '#']; return np.array([int(a[0]) for a in q]), np.array([[float(x) for x in a[1:4]] for a in q])


class Yuz:
    """bir gövdenin yüksek ağı: biçimlenmiş köşeler ve yüzün ölçüleri"""
    def __init__(s, yol, D, cins):
        s.B = Beden(yol); B = s.B; T = np.array([[float(x) for x in l.split()[1:4]] for l in open(f'{D}/3dobjs/base.obj') if l.startswith('v ')])[:len(B.v)]; h = B.w[:, B.g.index('head')] > .9; h &= np.arange(len(h)) < 13380; A, *_ = np.linalg.lstsq(np.c_[T[h], np.ones(h.sum())], B.v[h], rcond=None); s.A = A[:3]; print('yüz oturması (mm)', np.abs(np.c_[T[h], np.ones(h.sum())] @ A - B.v[h]).max() * 1000); s.v = B.v.copy(); s.D = D
        for ad, e, k in BICIM:
            w = (e, k)[cins]
            if not w: continue
            for y in 'lr' if '{y}' in ad else 'l': i, o = hedef(D, ad.format(y=y)); s.v[i] += w * o @ s.A
        # burun ucu ve kanatları: kaba ağın sırtı ışıkta çizgi, delik kenarı parlak halka gibi görünüyordu (r291); yalnız orada Taubin yumuşatması
        i0 = np.nonzero(h & (np.abs(s.v[:, 0]) < .004))[0]; uc = s.v[i0[np.argmax(s.v[i0, 1])]]; w = np.clip((.030 - np.linalg.norm(s.v - uc, axis=1)) / .014, 0, 1) * h; w = (w * w * (3 - 2 * w))[:, None]; q = B.f; q = q[(q < 13380).all(1)]; e = np.unique(np.sort(np.concatenate([q[:, [0, 1]], q[:, [1, 2]], q[:, [2, 3]], q[:, [3, 0]]]), 1), axis=0); e = e[e[:, 0] != e[:, 1]]; der = np.bincount(e.ravel(), minlength=len(s.v))[:, None].clip(1)
        for t in range((0, 6)[cins]):
            for lam in (.55, -.50): m = np.zeros_like(s.v); np.add.at(m, e[:, 0], s.v[e[:, 1]]); np.add.at(m, e[:, 1], s.v[e[:, 0]]); s.v = s.v + w * lam * (m / der - s.v) * (der > 1)
        d = B.d; s.goz = {y: s.v[np.unique(d[f'f_helper-{y}-eye'])].mean(0) for y in 'lr'}; s.gr = np.linalg.norm(s.v[np.unique(d['f_helper-l-eye'])] - s.goz['l'], axis=1).max()
        i, o = hedef(D, 'mouth/mouth-upperlip-volume-incr'); j, q = hedef(D, 'mouth/mouth-lowerlip-volume-incr'); w = np.zeros(len(s.v)); w[i] = np.linalg.norm(o, axis=1) / np.linalg.norm(o, axis=1).max(); w[j] = np.maximum(w[j], np.linalg.norm(q, axis=1) / np.linalg.norm(q, axis=1).max()); s.dudak = w; s.agiz = (s.v * w[:, None]).sum(0) / w.sum(); s.cene = s.v[h & (np.abs(s.v[:, 0]) < .02), 2].min()
    def __repr__(s): return f'göz {s.goz} r {s.gr} ağız {s.agiz} çene {s.cene}'


def acilim(Y, F, UF, vt):
    """atlas (0..1): yüzün önü silindirik ve sık (512 px / 24,5 cm); kafanın gerisi, beden, eller MakeHuman açılımından küçültülmüş"""
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    e = np.concatenate([UF[:, [0, 1]], UF[:, [1, 2]], UF[:, [2, 3]]]); c = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), (len(vt), len(vt))), False)[1][UF[:, 0]]; say = np.bincount(c); C = Y.v[F].mean(1); U = vt[UF].copy(); tut = np.ones(len(F), bool); yuz = np.zeros(len(F), bool); eks = np.array([0, (Y.goz['l'][1] + Y.goz['r'][1]) / 2 - .062])
    for k in np.unique(c):
        s = c == k; m = C[s].mean(0); q = U[s].reshape(-1, 2); a, b = q.min(0), q.max(0)
        if m[2] < .3 and s.sum() > 900: tut[s] = False; continue    # ayak: ayakkabının içinde
        if s.sum() == 398:   # ağız içi: yalnız dudağın hemen gerisi (koyu döşeme), gülünce boşluk görünmesin
            ort = np.intersect1d(np.unique(F[s]), np.unique(F[c == c[np.argmax(say[c] * (C[:, 2] > 1.5) * (C[:, 2] < 1.9) * (np.abs(C[:, 0]) < .2) * (say[c] == 3116))]])); Y.agizc = ort; d = np.linalg.norm(C[:, None][s] - Y.v[ort][None], axis=2).min(1); tut[s] = d < .013; U[s] = .935 + 0 * U[s]; U[s, :, 1] = .24; U[s] += (vt[UF[s]] - vt[UF[s]].mean((0, 1))) * .1; continue
        if s.sum() == 293: U[s] = (U[s] - a) / (b - a) * .055 + ((.80, .24) if m[0] > 0 else (.87, .24)); continue
        if s.sum() == 1598: U[s] = (U[s] - a) * 1.25 + ((.005, .60) if m[0] > 0 else (.255, .60)); continue
        if s.sum() > 3500: U[s] = (U[s] - a) * .655 + (.004, .004); continue
        U[s] = (U[s] - a) * .725 + (.515, .008); P = Y.v[F]; ang = np.arctan2(P[..., 0], P[..., 1] - eks[1]); f = s & (np.abs(ang).max(1) < 1.50) & (C[:, 2] > Y.cene - .012) & (C[:, 2] < Y.goz['l'][2] + .084); n = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); n /= np.linalg.norm(n, axis=1, keepdims=True).clip(1e-9); f &= ~((n[:, 2] < -.80) & (C[:, 2] < Y.cene + .008)); yuz |= f
        U[f] = np.stack([.75 + ang[f] * .080 / .245 * .5, .5 + (P[f][..., 2] - (Y.cene - .016)) / .245 * .5], -1)
    return U, tut, yuz


def dusuk(Y, F, U, hedef_n):
    """biçimli erkek ağından oyun ağı; yüz ve el sık kalır"""
    B = Y.B; me = bpy.data.meshes.new('d'); ix = np.unique(F); yer = -np.ones(len(Y.v), int); yer[ix] = np.arange(len(ix)); f2 = [list(dict.fromkeys(q)) for q in yer[F].tolist()]; me.from_pydata(Y.v[ix].tolist(), [], f2); l = me.uv_layers.new(name='UVMap'); k = 0
    k = 0
    for i, q in enumerate(f2):
        g = list(yer[F[i]])
        for j in q: l.data[k].uv = U[i][g.index(j)]; k += 1
    o = bpy.data.objects.new('d', me); bpy.context.scene.collection.objects.link(o); g = o.vertex_groups.new(name='w'); P = Y.v[ix]; bw = B.w[ix]; el = bw[:, [i for i, a in enumerate(B.g) if a.startswith(('hand', 'thumb', 'index', 'middle', 'ring', 'pinky'))]].sum(1); bas = bw[:, B.g.index('head')]; on = (P[:, 1] > Y.goz['l'][1] - .055) & (P[:, 2] < Y.goz['l'][2] + .045) & (P[:, 2] > Y.cene - .01)
    d = np.minimum(np.linalg.norm(P - Y.goz['l'], axis=1), np.linalg.norm(P - Y.goz['r'], axis=1)); w = np.full(len(P), .80); w = np.where(el > .5, .30, w); w = np.where(bas > .6, .55, w); w = np.where((bas > .6) & on, .12, w); w = np.where((d < .034) | (np.linalg.norm(P - Y.agiz, axis=1) < .035), .03, w); govde = (P[:, 2] > B.k['thigh_r'].z - .08) & (P[:, 2] < B.k['neck_01'].z - .03) & (np.abs(P[:, 0]) < .20); w = np.where(govde, 1., w)
    for i in range(len(P)): g.add([i], float(w[i]), 'REPLACE')
    md = o.modifiers.new('t', 'TRIANGULATE'); md = o.modifiers.new('d', 'DECIMATE'); n0 = sum(len(q) - 2 for q in f2); md.ratio = hedef_n / n0; md.vertex_group = 'w'; md.vertex_group_factor = 1.; md.use_symmetry = True; md.symmetry_axis = 'X'; m2 = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); V = np.array([tuple(v.co) for v in m2.vertices]); m2.calc_loop_triangles(); T = np.array([tuple(t.vertices) for t in m2.loop_triangles]); uv = m2.uv_layers[0].data; W = np.array([[tuple(uv[j].uv) for j in t.loops] for t in m2.loop_triangles]); bpy.data.objects.remove(o); return V, T, W


GOZF = {}


def goz_ag(Y, B, cins):
    """göz küresinin önü ve üst kirpik; iki gövdede aynı düzen. Döner [(V, F, U, bölge)]"""
    O = []
    for y in 'lr':
        f = B.d[f'f_helper-{y}-eye']; c = Y.goz[y]; r = Y.gr; P = Y.v[f].mean(1) - c; f = f[GOZF.setdefault(y, P[:, 1] > -.15 * r)]; ix = np.unique(f); yer = -np.ones(len(Y.v), int); yer[ix] = np.arange(len(ix)); V = Y.v[ix]; T = np.concatenate([yer[f][:, [0, 1, 2]], yer[f][:, [0, 2, 3]]]); q = V - c; U = np.stack([.89 + (q[:, 0]) / r * .102, .112 + q[:, 2] / r * .102], 1); t = V[T]; T = T[np.linalg.norm(np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]), axis=1) > 1e-10]; O.append((V, T, U[T], 1))
        L = kapak(Y, B, y); m = len(L); s = np.linspace(0, 1, m); sg = 1 if y == 'r' else -1; dis = s if (L[-1, 0] - L[0, 0]) * sg > 0 else 1 - s; boy = (.0023 if cins else .0011) * (.35 + .9 * dis ** 1.2) * Y.gr / .0125; boy[[0, -1]] *= .25; yon = np.stack([.75 * sg * dis ** 1.5, np.full(m, .95), .15 + .80 * dis ** 1.3], 1); yon /= np.linalg.norm(yon, axis=1, keepdims=True); K = L + np.array([0, .0006, 0]); uc = K + yon * boy[:, None]; alt = K + np.array([0, .0004, -.0012 if cins else -.0008]); G = np.stack([alt, K, uc], 1); q = izgara(G, np.full((m, 3, 2), (.80, .225))); a = Parca(q.V, np.concatenate([q.F, q.F[:, ::-1]]), np.concatenate([q.U, q.U]) / 1.); O.append((a.V, a.F, a.U, 2))
    return O


def kapak(Y, B, y, n=11):
    """üst göz kapağının kenarı: göz küresine en yakın, küreden dışarıda duran deri çizgisi (soldan sağa n nokta)"""
    c, r = Y.goz[y], Y.gr; T = BVHTree.FromPolygons([tuple(x) for x in Y.v], [tuple(map(int, t)) for t in B.tri]); X = np.linspace(-.90, .90, n) * r; O = []
    for x in X:
        son = None
        for z in np.linspace(-.35, 1.1, 120) * r:   # aşağıdan yukarı: ışın önce göze, sonra kapağa çarpar
            h = T.ray_cast(Vector((c[0] + x, c[1] + 3 * r, c[2] + z)), Vector((0, -1, 0)), 3 * r)
            if h[0] is None: son = z; continue
            if son is not None and z > son: O.append((c[0] + x, h[0].y, c[2] + z)); break
        else: O.append((c[0] + x, np.nan, np.nan))
    O = np.array(O); g = ~np.isnan(O[:, 1]); O = O[g]; return np.stack([np.interp(np.linspace(O[0, 0], O[-1, 0], n), O[:, 0], O[:, k]) for k in range(3)], 1)


def boya(Y, S, cins, kapakU, kapakA):
    """S['poz'] üstünde renk çarpanı (÷1,25), kaş maskesi, yükseklik (m)"""
    P = S['poz'].astype(float); d = S['dolu']; H = P.shape[0]; C = np.ones((H, H, 3)); A = np.zeros((H, H)); h = np.zeros((H, H)); B = Y.B; x, y, z = P[..., 0], P[..., 1], P[..., 2]; r = Y.gr; gz = (Y.goz['l'][2] + Y.goz['r'][2]) / 2; gx = abs(Y.goz['l'][0]); ax, ay, az = Y.agiz; yy = np.abs(x); on = (y > Y.goz['l'][1] - .055) & (z > Y.cene - .03) & (z < gz + .12) & (yy < .1); bolge = lambda cx, cz, sx, sz: np.exp(-((yy - cx) / sx) ** 2 - ((z - cz) / sz) ** 2) * on
    def carp(m, c): nonlocal C; C = C * (1 - m[..., None] + m[..., None] * np.array(c))
    rng = np.random.default_rng(4); n1 = gaussian_filter(rng.standard_normal((H, H)), 22); n1 /= np.abs(n1).max(); n2 = gaussian_filter(rng.standard_normal((H, H)), 5); n2 /= np.abs(n2).max(); C *= (1 + .035 * n1 + .02 * n2)[..., None]
    yk = az + (gz - az) * .42; carp(bolge(gx * 1.12, yk, .024, .020) * (.55 if cins else .38), (1.02, .80, .78)); carp(bolge(0, az + (gz - az) * .40, .013, .012) * .45, (1.02, .83, .80)); carp(bolge(0, Y.cene + .012, .018, .010) * .25, (1.0, .88, .86)); carp(bolge(gx, gz - r * 1.25, r * 1.1, r * .45) * .35, (.90, .82, .84)); carp(bolge(0, gz + .055, .05, .03) * .5, (1.05, 1.04, 1.02))
    kul = (yy > .070) & (z < gz + .02) & (z > az) & (np.abs(y - (Y.goz['l'][1] - .085)) < .03); carp(gaussian_filter(kul * 1., 3) * .5, (1.0, .82, .78))
    if not cins: j = ss(az + .030, az - .004, z) * on * ss(Y.cene - .035, Y.cene + .01, z) * (1 - bolge(0, az, .032, .010)); j = np.maximum(j, bolge(0, az + .019, .024, .006) * .8); carp(gaussian_filter(j, 2) * (.55 + .25 * n2), (.86, .87, .90))
    # dudak: MakeHuman'ın dudak hedefinden köşe ağırlığı
    L = Y.v[Y.agizc]; L = L[np.argsort(L[:, 0])]; gen = np.abs(L[:, 0]).max(); X = np.linspace(-gen, gen, 81); on_ = L[L[:, 1] > L[:, 1].max() - .035]; Zc = gaussian_filter(np.interp(X, on_[:, 0], on_[:, 2]), 4); q = np.clip(np.abs(x) / gen, 0, 1.2); dz = z - np.interp(x, X, Zc); hu = (.0098 if cins else .0072) * np.clip(1 - q ** 1.7, 0, 1) * (1 + .22 * np.exp(-((q - .20) / .13) ** 2) - .20 * np.exp(-(q / .08) ** 2)); hl = (.0118 if cins else .0090) * np.clip(1 - q ** 2.2, 0, 1) ** .8
    yak = on & (np.abs(z - az) < .03) & (q < 1.02); m = np.where(dz > 0, ss(hu + .0006, hu - .0008, dz), ss(hl + .0008, hl - .0012, -dz)) * yak; m = gaussian_filter(m, .9); carp(m, (.90, .56, .57) if cins else (.92, .74, .72)); carp(np.exp(-(dz / .0009) ** 2) * yak * (q < 1) * .75, (.42, .24, .24)); h += m * .0002 + m * .00010 * np.sin(x / .0011 * 6.283); par = m * (.55 if cins else .25)
    # göz kapağı kıvrımı, kirpik dibi, göz pınarı
    for L, k in ((kapakU, 1), (kapakA, 0)):
        t = cKDTree(np.concatenate([np.stack([np.interp(np.linspace(0, 1, 160), np.linspace(0, 1, len(K)), K[:, a]) for a in range(3)], 1) for K in L])); q = np.full((H, H), 1.); m = on & (np.abs(z - gz) < .035); q[m] = t.query(P[m])[0]
        if k: carp(np.exp(-(q / (.0014 if cins else .0012)) ** 2) * (.88 if cins else .70), (.14, .09, .08)); kiv = np.exp(-((q - r * .42) / .0011) ** 2) * (z > gz); carp(gaussian_filter(kiv, .8) * .45, (.72, .56, .52)); h -= kiv * .0005; carp(np.exp(-(q / (r * .40)) ** 2) * (z > gz) * (.42 if cins else .22), (.72, .58, .56))
        else: carp(np.exp(-(q / .0013) ** 2) * (.5 if cins else .35), (.40, .26, .24))
    # kaş: iç uçta sık ve dik, dışa doğru yatan teller
    SS = 4; im = Image.new('L', (H * SS // 2, H * SS // 2), 0); dr = ImageDraw.Draw(im); eks = (Y.goz['l'][1] + Y.goz['r'][1]) / 2 - .062; uz = 2 * gx; yer = lambda X, Z, Yy: (((.75 + np.arctan2(X, Yy - eks) * .080 / .245 * .5) - .5) * H * SS, (1 - (.5 + (Z - (Y.cene - .016)) / .245 * .5)) * H * SS); T = BVHTree.FromPolygons([tuple(v) for v in Y.v], [tuple(map(int, t)) for t in B.tri]); rg = np.random.default_rng(9)
    for sg in (-1, 1):
        for k in range(330 if not cins else 200):
            t = rg.random() ** .85; u = .19 + .68 * t; kal = (1 - .72 * t ** 1.6) * (.0092 if not cins else .0056) * (.6 + .4 * ss(0, .12, t)); X = sg * u * uz; Z = gz + r * (1.50 if cins else 1.30) + uz * (.090 * np.sin(min(1., t * 1.25) * math.pi / 2) - .16 * max(0, t - .62) ** 1.15) + (rg.random() - .5) * kal * 1.0; ac = math.radians(68 * (1 - t) ** 2 + 14 - 42 * max(0, t - .55)); b = .0062 * (.7 + .5 * rg.random()); X2, Z2 = X + sg * math.cos(ac) * b, Z + math.sin(ac) * b; p = []
            for a, c in ((X, Z), (X2, Z2)): hh = T.ray_cast(Vector((a, Y.goz['l'][1] + .08, c)), Vector((0, -1, 0)), .2); p.append(yer(a, c, hh[0].y if hh[0] else Y.goz['l'][1] + .02))
            dr.line([p[0], p[1]], fill=int(150 + 105 * rg.random()), width=5 if not cins else 4)
    a = np.asarray(im.resize((H // 2, H // 2), Image.LANCZOS), float)[::-1] / 255; A[H // 2:, H // 2:] = np.clip(a * 1.15 + gaussian_filter(a, 3) * .55, 0, 1) * .94; h += A * .0003
    # el: tırnak, parmak boğumu; diz ve dirsek kızarır
    parK = np.zeros((H, H))
    for sg, k in ((1, 'R'), (-1, 'L')):
        el = np.array(B.k['hand_' + k.lower()]); yak = np.linalg.norm(P - el, axis=-1) < .24
        J = lambda f, b, u: np.array(B.d[f'j_finger{f}-{b}.{k}____{u}'], float)
        avuc = np.cross(J(5, 1, 'head') - el, J(2, 1, 'head') - el) * sg; avuc /= np.linalg.norm(avuc)   # elin sırtı yönü
        for f in range(1, 6):
            a, b = J(f, 3, 'head'), J(f, 3, 'tail'); e = b - a; bo = np.linalg.norm(e); e /= bo; p1, p2 = J(f, 1, 'head'), J(f, 2, 'head')
            if f == 1: c = J(2, 1, 'head') - J(5, 1, 'head'); sirt = np.cross(e, np.cross(c / np.linalg.norm(c) * .75 + avuc * .65, e))
            else: sirt = np.cross(e, np.cross(avuc, e))
            sirt /= np.linalg.norm(sirt); yan = np.cross(e, sirt); q = P[yak] - a; t = q @ e / bo; s_ = q @ yan; u_ = q @ sirt; R_ = .0072 if f > 1 else .0088; m = np.zeros((H, H)); m[yak] = ss(.52, .60, t) * ss(1.12, 1.02, t + (s_ / R_) ** 2 * .10) * ss(R_ * .92, R_ * .74, np.abs(s_)) * (u_ > 0) * (np.abs(t) < 2); carp(m, (1.10, 1.0, .98) if not cins else (1.06, .72, .74)); h += m * .0004 - np.clip(gaussian_filter(m, 2.2) - m, 0, 1) * .0006; parK = np.maximum(parK, m * .6)
            for c, g in ((p2, .0075), (a, .0062)): q = np.linalg.norm(P - (c + sirt * .008), axis=-1); w = np.exp(-(q / g) ** 2); carp(w * .40, (1.0, .82, .78)); n = (P - c) @ e; h -= w * .00035 * (np.cos(n / .0021 * 6.283) > .35)
        for ad, g, c in (('lowerarm_', .035, (1.0, .85, .81)), ('calf_', .05, (1.0, .87, .83))): q = np.linalg.norm(P - np.array(B.k[ad + k.lower()]) - (np.array([0, -.03, 0]) if ad[0] == 'l' else np.array([0, .04, 0])), axis=-1); carp(np.exp(-(q / g) ** 2) * .5, c)
    C[~d] = 1; k = int(.225 * H); C[k:int(.30 * H), int(.905 * H):int(.965 * H)] = (.42, .22, .22)
    return C, A, h, np.maximum(par, parK)


def goz_doku(C, cins, H=N_):
    """göz döşemesi (iris koyu kahve: açık kehribar iris koyu tende içten ışıklı, dik bakışlı duruyordu, 2026-12-26): .788..0,992 × .010..0,214; iris, göz bebeği, ışık"""
    n = int(.204 * H); y, x = np.mgrid[0:n, 0:n]; u = (x + .5) / n * 2 - 1; v = (y + .5) / n * 2 - 1; r = np.hypot(u, v); a = np.arctan2(v, u); ak = np.array([.97, .955, .94]); T = np.ones((n, n, 3)) * ak; T *= (1 - .30 * ss(.55, 1., r))[..., None]; T = T * (1 - ss(.55, 1., r)[..., None] * np.array([0, .10, .10])); rng = np.random.default_rng(3); ti = sum(np.sin(a * k + rng.random() * 6.28) * rng.random() for k in (17, 23, 31, 41, 53, 67)) / 2.2; ir = .56 if cins else .53; g = r / ir
    dis, ic = np.array([.060, .036, .020]), np.array([.27, .165, .085]); c = dis + (ic - dis) * np.clip((1 - np.abs(g - .60) * 1.7) + ti * .12, 0, 1)[..., None]; c *= (1 - .70 * ss(.84, 1., g))[..., None]; c *= (.62 + .75 * ss(.6, -.8, v / ir))[..., None]; m = ss(ir + .02, ir - .02, r)[..., None]; T = T * (1 - m) + c * m; m = ss(.40, .34, g)[..., None]; T = T * (1 - m) + .015 * m
    T *= (1 - .42 * ss(.10, .75, v))[..., None]
    for cx, cz, q, s in ((.15, .17, .080, .95),): m = ss(q, q * .72, np.hypot(u - cx, v - cz))[..., None] * s; T = T * (1 - m) + m
    i, j = int(.010 * H), int(.788 * H); C[i:i + n, j:j + n] = T; k = int(.225 * H); C[k - 8:k + 9, int(.80 * H) - 8:int(.80 * H) + 9] = (.03, .02, .018); return C


def main(be, bk, D, cik):
    os.makedirs(cik, exist_ok=True); bpy.ops.wm.read_factory_settings(use_empty=True); YE, YK = Yuz(be, D, 0), Yuz(bk, D, 1); B = YE.B; F, UF, vt = B.f, B.uf, B.vt; U, tut, yuz = acilim(YE, F, UF, vt); YK.agizc = YE.agizc; F, U = F[tut], U[tut]; V, T, W = dusuk(YE, F, U, 7600); tri = np.concatenate([F[:, [0, 1, 2]], F[:, [0, 2, 3]]]); bvh = BVHTree.FromPolygons([tuple(x) for x in YE.v], [tuple(map(int, t)) for t in tri]); VE, VK, WW = np.zeros_like(V), np.zeros_like(V), np.zeros((len(V), len(B.g)))
    for i, p in enumerate(V): q, n, f, d = bvh.find_nearest(Vector(map(float, p))); b = bary(np.array(q), YE.v[tri[f]]); VE[i] = p; VK[i] = b @ YK.v[tri[f]] + (p - np.array(q)); WW[i] = b @ B.w[tri[f]]
    print('ten üçgen', len(T)); out = {}
    for g, Y, V in (('e', YE, VE), ('k', YK, VK)):
        o = ag('yuk', Y.v, [tuple(dict.fromkeys(q)) for q in F.tolist()]); md = o.modifiers.new('s', 'SUBSURF'); md.levels = md.render_levels = 2; me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o); o = bpy.data.objects.new('yuk', me); bpy.context.scene.collection.objects.link(o); me.polygons.foreach_set('use_smooth', [True] * len(me.polygons))
        S = pisir([Parca(V, T, W * N_, o, 'ten')], Y.B, N_, N_, kafes=.004, ray=.010, govde=False); bpy.data.objects.remove(o); kap = [kapak(Y, Y.B, y, 15) for y in 'lr']
        alt = []
        for y, K in zip('lr', kap):   # alt kapak: aynı yöntem, aşağı doğru
            Q = K.copy(); c = Y.goz[y]; t_ = np.linspace(-1, 1, len(K)); Q[:, 2] = c[2] - Y.gr * .42 * (1 - t_ ** 2 * .75); alt.append(Q)
        C, A, h, par = boya(Y, S, g == 'k', kap, alt); C = goz_doku(C / 1.25, g == 'k'); im = np.concatenate([C, A[..., None]], -1); Image.fromarray((np.clip(im[::-1], 0, 1) * 255 + .5).astype(np.uint8)).save(f'{cik}/deri_{g}.png', optimize=True)
        n = S['n'] * 2 - 1; k = yuk_normal(gaussian_filter(h, .6), 2090.); nx = n[..., 0] / n[..., 2].clip(.2) + k[..., 0] / k[..., 2]; ny = n[..., 1] / n[..., 2].clip(.2) + k[..., 1] / k[..., 2]; L = np.sqrt(nx ** 2 + ny ** 2 + 1); ao = np.where(S['dolu'], np.clip(S['ao'], .3, 1), 1); ao[int(.0 * N_):int(.23 * N_), int(.78 * N_):] = 1; nn = np.stack([nx / L * .5 + .5, ny / L * .5 + .5, ao], -1); nn[int(.0 * N_):int(.23 * N_), int(.78 * N_):, :2] = .5; Image.fromarray((np.clip(nn[::-1], 0, 1) * 255 + .5).astype(np.uint8)).save(f'{cik}/deri_{g}_n.png', optimize=True); G = goz_ag(Y, Y.B, g == 'k'); out[g] = (V, G); print(g, Y)
    VV = {}; FF, UU, BB, WG = [T], [W], [np.zeros(len(T), int)], [WW]; k = len(VE); hd = np.zeros(len(B.g)); hd[B.g.index('head')] = 1
    for i, (v, f, u, b) in enumerate(out['e'][1]): FF.append(f + k); UU.append(u); BB.append(np.full(len(f), b)); WG.append(np.tile(hd, (len(v), 1))); k += len(v)
    for g in 'ek': VV['v' + g] = np.concatenate([out[g][0]] + [q[0] for q in out[g][1]]).astype('f')
    np.savez_compressed(f'{cik}/deri.npz', f=np.concatenate(FF), u=np.concatenate(UU), bolge=np.concatenate(BB), w=dort(np.concatenate(WG)).astype('f'), g=np.array(B.g), **VV); print('toplam üçgen', sum(map(len, FF)), {k: v.shape for k, v in VV.items()})


if __name__ == '__main__': a = sys.argv[sys.argv.index('--') + 1:]; main(*a[:4])
