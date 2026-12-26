"""Saçlar (2026-12-26, yasin: "Kaliteyi artıralım blender kullanmalısın", "Yine saç modelleri ve aksesuarlar falan da seçişebilmeli").
Her saç, kafa derisinden çıkan ve bir akışı izleyen sivrilen tutamlardır (mercek kesit) + saç çizgisinde tene karışan ince bir kabuk. İki gövdede aynı tarif,
aynı üçgen: köşe yerleri o gövdenin kafatası ve omuz ölçüsünden gelir. Kuyruk ve uzun örgü kendi eklemlerini taşır (ad '@'), oyun onları yayla oynatır.
  python3 -I sac.py -- <b_e.npz> <b_k.npz> <MakeHuman data> <deri.npz> <çıktı klasörü> [saç ...]
Çıktı <çıktı>/<saç>.npz: ve, vk, ne, nk, f, u, c (köşe rengi: gölge, ton, yoğunluk, toka), w, g; sac_n.png (tutam dokusu)."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kesim import *
from deri import Yuz, hedef
from scipy.ndimage import gaussian_filter1d, map_coordinates, gaussian_filter, maximum_filter
from PIL import Image
Z = np.array([0., 0., 1.])
bir = lambda v: v / np.linalg.norm(v, axis=-1, keepdims=True).clip(1e-9)
ss = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((np.asarray(x, float) - a) / (b - a), 0, 1))


def yon(az, el):
    a, e = np.radians(az), np.radians(el); return np.stack([np.sin(a) * np.cos(e), np.cos(a) * np.cos(e), np.sin(e) + 0 * a], -1)


class Bas:
    """kafatasının (kulaksız) yarıçap tablosu, saç çizgisi, omuz ve sırt"""
    def __init__(s, yol, D, deri, cins):
        s.cins = cins; Y = Yuz(yol, D, cins); s.Y = Y; V = Y.v; B = Y.B; s.B = B; s.gm = (Y.goz['l'] + Y.goz['r']) / 2; kul = [hedef(D, f'ears/{y}-ear-scale-incr')[0] for y in 'lr']; kv = V[kul[0]]
        X = np.abs(kv[:, 0]); ka, ky = kv[X > .078, 2].min(), kv[X > .087, 1].mean()   # hedef kulağın çevresini de oynatır: kepçe en dış köşelerden
        s.kulak = dict(ust=ka + .076, on=ky + .027, arka=ky - .033, alt=ka, x=X.max()); s.C = np.array([0, ky + .012, s.gm[2] + .022])
        m = np.ones(len(V), bool); m[np.concatenate(kul)] = False; bw = B.w[:, [B.g.index('head'), B.g.index('neck_01')]].sum(1); f = B.tri[m[B.tri].all(1) & (bw[B.tri].min(1) > .3) & (B.tri < 13380).all(1)]
        d = np.load(deri); vd = d['ve' if cins == 0 else 'vk'].astype(float); fd = d['f'][d['bolge'] == 0]; fd = fd[(vd[fd][..., 2].min(1) > s.gm[2] - .12)]; kd = np.abs(vd[fd][..., 0]).max(1) < s.kulak['x'] - .012; fd = fd[kd]
        T = [BVHTree.FromPolygons([tuple(x) for x in a], [tuple(map(int, t)) for t in b]) for a, b in ((V, f), (vd, fd))]; s.ad = 3.; A, E = np.arange(0, 360, s.ad), np.arange(-90, 90.1, s.ad); R = np.full((len(A), len(E)), np.nan)
        for i, a in enumerate(A):
            for j, e in enumerate(E):
                q = yon(a, e); r = []
                for t in T:
                    h = t.ray_cast(Vector(s.C + q * .5), Vector(-q), .47)
                    if h[0] is not None: r.append(np.linalg.norm(np.array(h[0]) - s.C))
                if r: R[i, j] = max(r) if e > -25 else r[0]
        yok = np.isnan(R); kx = np.array([[abs((s.C + yon(a, e) * .085)[1] - (s.kulak['on'] + s.kulak['arka']) / 2) < .034 and s.kulak['alt'] - .006 < (s.C + yon(a, e) * .085)[2] < s.kulak['ust'] + .006 and abs(yon(a, e)[0]) > .75 for e in E] for a in A]); yok |= kx; R[yok] = np.nanmean(R)
        for _ in range(400): Q = np.pad(R, ((1, 1), (0, 0)), 'wrap'); Q = np.pad(Q, ((0, 0), (1, 1)), 'edge'); R = np.where(yok, (Q[:-2, 1:-1] + Q[2:, 1:-1] + Q[1:-1, :-2] + Q[1:-1, 2:]) / 4, R)
        G = np.concatenate([R[-4:], R, R[:4]]); G = np.maximum(G, gaussian_filter(maximum_filter(G, 3), 1.) * ss(0, 1, 1)); s.R = np.where(E > 5, G[4:-4], R); s.T = BVHTree.FromPolygons([tuple(x) for x in vd], [tuple(map(int, t)) for t in d['f'][d['bolge'] == 0]]); s.dv, s.dw, s.g = vd, d['w'], [str(x) for x in d['g']]; from scipy.spatial import cKDTree; s.kd = cKDTree(vd)
        gz = s.gm[2]; ku = s.kulak['ust']; K = [(0, gz + .060), (18, gz + .062), (38, gz + (.066 if cins == 0 else .058)), (52, gz + (.050 if cins == 0 else .044)), (60, gz + .020), (66, gz - .012), (72, gz - .014), (77, ku - .010), (83, ku + .003), (98, ku + .004), (106, ku - .010), (112, ku - .034), (120, gz - .048), (140, gz - .071), (180, gz - .082)]
        s.cz = np.interp(np.arange(361), [a for a, _ in K] + [360 - a for a, _ in K[::-1][1:]], [z for _, z in K] + [z for _, z in K[::-1][1:]]); s.cz = gaussian_filter1d(s.cz, 3, mode='wrap')
    def r(s, d):
        az = np.degrees(np.arctan2(d[..., 0], d[..., 1])) % 360; el = np.degrees(np.arcsin(np.clip(d[..., 2], -1, 1))); return map_coordinates(np.concatenate([s.R, s.R[:2]], 0), [np.atleast_1d(az / s.ad), np.atleast_1d((el + 90) / s.ad)], order=1).reshape(np.shape(az))
    def nor(s, d):
        d = bir(np.asarray(d, float)); a = bir(np.cross(d, np.where(np.abs(d[..., 2:]) > .9, [1., 0, 0], Z))); b = np.cross(d, a); e = .06; f = lambda q: bir(q) * s.r(bir(q))[..., None]; n = np.cross(f(d + a * e) - f(d - a * e), f(d + b * e) - f(d - b * e)); n = bir(n); return n * np.sign((n * d).sum(-1, keepdims=True))
    def yer(s, d, h=0.):
        d = bir(np.asarray(d, float)); return s.C + d * s.r(d)[..., None] + s.nor(d) * np.asarray(h, float)[..., None]
    def cizgi(s, az, ek=0.):
        """saç çizgisinin yönü (az derece), ek metre yukarıda"""
        z = np.interp(np.asarray(az) % 360, np.arange(361), s.cz) + ek; lo, hi = np.full(np.shape(az), -60.), np.full(np.shape(az), 89.)
        for _ in range(30): m = (lo + hi) / 2; y = yon(az, m); u = s.C[2] + y[..., 2] * s.r(y) < z; lo, hi = np.where(u, m, lo), np.where(u, hi, m)
        return yon(az, (lo + hi) / 2)
    def it(s, p, pay):
        """bedenden (ve giysiden) en az pay uzakta"""
        h = s.T.find_nearest(Vector(p), .3)
        if h[0] is None: return p
        q, n = np.array(h[0]), np.array(h[1]); d = p - q; u = np.linalg.norm(d); ic = d @ n < 0
        return q + n * pay if ic else q + d / max(u, 1e-6) * pay if u < pay else p


class Sac:
    """bir saçın iki gövdede birlikte biriken parçaları"""
    def __init__(s, BB): s.BB = BB; s.V = [[], []]; s.N = [[], []]; s.F = []; s.U = []; s.K = []; s.W = []; s.n = 0; s.eklem = []; s.rng = np.random.default_rng(5)
    def ekle(s, V, N, F, U, K, W=None):
        """V, N: gövde başına dizi; W: (ad, ağırlık) sözlüğü ya da None (konumdan)"""
        for b in 0, 1: s.V[b].append(V[b]); s.N[b].append(N[b])
        s.F.append(np.asarray(F) + s.n); s.U.append(U); s.K.append(K); s.W.append(W); s.n += len(V[0])

    # ---- kabuk ----
    def kabuk(s, kal=lambda q, t: .0035 + 0 * t, ek=0., sut=48, sat=10, tepe=(0, -.25, 1), doku=.5, yog=1., gol=.55, cizgi=None, solma=(.0, .007), ton=.5, tas=.004):
        """saç çizgisine kadar inen ince kabuk; kal(yön, t: 0 tepe..1 çizgi) kalınlık; doku .5 kısa kıl, .0 tutam, .75 kıvırcık"""
        az = np.arange(sut + 1) * 360. / sut; t = np.concatenate([np.linspace(0, 1, sat) ** .9, [1.]]); T = bir(np.array(tepe, float)); V, N = [], []
        for B in s.BB:
            c = B.cizgi(az, ek) if cizgi is None else cizgi(B, az); alt = B.cizgi(az, ek - tas) if cizgi is None else cizgi(B, az, -tas); P, Q = [], []
            for i, x in enumerate(t):
                d = bir(T * (1 - x) + c * x) if i < len(t) - 1 else alt; k = kal(d, x) * (1 - ss(.80, 1., x)) + .0016 if i < len(t) - 1 else np.full(len(az), .0003); P.append(B.yer(d, k)); Q.append(B.nor(d))
            V.append(np.concatenate(P)); N.append(np.concatenate(Q))
        m = sut + 1; F = [(i * m + j, (i + 1) * m + j, (i + 1) * m + j + 1, i * m + j + 1) for i in range(len(t) - 1) for j in range(sut)]; boy = np.array([.13 * x for x in t]); boy[-1] = .135
        kat = 3 if doku == .5 else 4; u = az / 360 * kat; u = np.abs((u + .5) % 2 - 1) if doku else az / 360 * 2 % 1; gen = .5 if doku == 0 else .25; U = np.stack([np.tile(doku + .01 + u * (gen - .02), len(t)), np.repeat(boy / .10, m)], -1)
        yo = np.ones(len(t)) * yog; yo[-2], yo[-1] = .55 * yog, 0; r = np.stack([np.repeat(gol + (.25 * ss(.6, 1, t)), m), np.full(m * len(t), ton), np.repeat(yo, m), np.ones(m * len(t))], -1); s.ekle(V, N, tri(F), U, r)

    # ---- tutam ----
    def tutam(s, P, N, gen, kal, uv=None, uw=None, ton=None, gol=(.35, 1.), u0=0., yum=.45, kes=None, W=None, vo=.22, uc=True, yog=(1., 1.), toka=False):
        """P, N: gövde başına (n×3) yol ve dışa normal; gen yarı en, kal kalınlık (n) metre"""
        n = len(P[0]); tn = s.rng.uniform(.2, .8) if ton is None else ton; w = min(.46, max(gen) * 2 / .085 * .5 + .04) if uw is None else uw; a0 = s.rng.uniform(.0, .5 - w) if uv is None else uv; ks = np.array([[-1, 0], [-.55, .72], [0, 1], [.55, .72], [1, 0], [0, -.45]]) if kes is None else np.array(kes, float); m = len(ks); V, M = [], []
        for b in 0, 1:
            p, nn = np.asarray(P[b], float), bir(np.asarray(N[b], float)); t = bir(np.gradient(p, axis=0)); y = bir(np.cross(t, nn)); k = bir(np.cross(y, t)); q = p[:, None] + y[:, None] * (ks[:, 0][None] * np.asarray(gen)[:, None])[..., None] + k[:, None] * (ks[:, 1][None] * np.asarray(kal)[:, None])[..., None]
            e = np.roll(q, -1, 1) - np.roll(q, 1, 1); r = bir(np.cross(np.broadcast_to(t[:, None], e.shape), e)); r *= np.sign((r * (q - p[:, None])).sum(-1, keepdims=True) + 1e-9); r = bir(r * (1 - yum) + k[:, None] * yum * np.where(ks[:, 1] >= 0, 1, -1)[None, :, None]); V.append(q.reshape(-1, 3)); M.append(r.reshape(-1, 3))
        F = [(i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j) for i in range(n - 1) for j in range(m)]; sb = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P[0], axis=0), axis=1))] / vo + s.rng.uniform(0, 1)
        U = np.stack([np.tile(a0 + (ks[:, 0] + 1) / 2 * w, n), np.repeat(sb, m)], -1); x = np.linspace(0, 1, n); g = np.repeat(gol[0] + (gol[1] - gol[0]) * ss(0, .55, x), m) * np.tile(np.where(ks[:, 1] < 0, .45, np.where(np.abs(ks[:, 0]) > .9, .72, 1)), n)
        s.ekle(V, M, tri(F), U, np.stack([g, np.full(n * m, tn), np.repeat(np.linspace(*yog, n), m), np.full(n * m, 0. if toka else 1.)], -1), W)
    def akis(s, kok, alan, boy, yuk, gen, kal, n=7, dag=.0, zrel=None, yer=.35, pay=.012, **a):
        """kafa derisinde kok (yön) noktasından alan(B, p, i) yönünde boy metre akan tutam; yuk(x) deriden yükseklik; zrel: bu z'nin altında serbest sarkar"""
        x = np.linspace(0, 1, n); P, N = [], []; sap = s.rng.normal(0, 1, 3) * dag; H = np.array([yuk(v) for v in x]) if callable(yuk) else np.asarray(yuk)
        for B in s.BB:
            k = kok(B) if callable(kok) else kok; p = B.yer(k, H[0]); pp, nn = [p], [B.nor(k)]; v = None; alt = 4
            for i in range(1, n):
                for j in range(alt):
                    h = H[i - 1] + (H[i] - H[i - 1]) * (j + 1) / alt; d = bir(p - B.C); nr = B.nor(d); y = np.asarray(alan(B, p, (i - 1 + j / alt) / (n - 1)), float) + sap; serbest = zrel is not None and p[2] < B.gm[2] + zrel
                    if serbest: v = bir((y if v is None else v * .55 + y * .45)); p = B.it(p + v * boy / (n - 1) / alt, pay + h * .5)
                    else: y = y - nr * (y @ nr); v = bir(y) if v is None else bir(v * .5 + bir(y) * .5); p = p + v * boy / (n - 1) / alt; p = B.yer(bir(p - B.C), h)
                yat = bir((p - B.C) * [1, 1, .25]); pp.append(p); nn.append(bir(B.nor(bir(p - B.C)) * (0 if serbest else 1) + yat * (1 if serbest else 0)))
            P.append(np.array(pp)); N.append(np.array(nn))
        W_ = gen * np.array([sivri(v, yer) for v in x]); s.tutam(P, N, W_, kal * np.array([sivri(v, yer) ** .7 for v in x]) + .0004, **a); return P
    def kokler(s, sec, ara=.022, tohum=1):
        """kafa derisinde aralıklı kökler (erkek gövdede ölçülür): sec(B, p, az, el) → bool; yukarıdan aşağı değil, aşağıdan yukarı sıralı"""
        B = s.BB[0]; r = np.random.default_rng(tohum); O = []
        for _ in range(9000):
            d = bir(r.normal(0, 1, 3)); p = B.yer(d)
            if p[2] < np.interp(np.degrees(np.arctan2(d[0], d[1])) % 360, np.arange(361), B.cz) or not sec(B, p, np.degrees(np.arctan2(d[0], d[1])), np.degrees(np.arcsin(d[2]))): continue
            if all(np.linalg.norm(p - q[1]) > ara for q in O): O.append((d, p))
        O.sort(key=lambda q: q[1][2]); return [d for d, _ in O]

    # ---- örgü, demet, eklem ----
    def orgu(s, P, N, gen, tur, kal=.62, W=None, n=None, **a):
        """üç telli örgü: yol boyunca birbirine sarılan üç tutam (tur: tam dolanma sayısı)"""
        m = n or int(tur * 7) + 1; x = np.linspace(0, 1, m); Q = [[tasi_yol(P[b], x), bir(tasi_yol(N[b], x))] for b in (0, 1)]; g = np.interp(x, np.linspace(0, 1, len(gen)), gen); w = None
        if W is not None: w = {k: np.interp(x, np.linspace(0, 1, len(v)), v) for k, v in W.items()}
        for k in range(3):
            f = 2 * np.pi * (x * tur + k / 3); Pp, Nn = [], []
            for b in 0, 1:
                p, nn = Q[b]; t = bir(np.gradient(p, axis=0)); y = bir(np.cross(t, nn)); u = np.cross(y, t); Pp.append(p + y * (np.sin(f) * g * .62)[:, None] + u * (np.sin(2 * f) * g * .30)[:, None]); Nn.append(bir(u + y * (np.sin(f) * .5)[:, None]))
            s.tutam(Pp, Nn, g * .56, g * kal * .62, kes=[[-1, 0], [-.5, .9], [.5, .9], [1, 0], [0, -.9]], gol=(.8, 1.), W=None if w is None else {q: np.repeat(v, 5) for q, v in w.items()}, vo=.10, **a)
    def halka(s, P, N, yar, kalin, renk=0., W=None, n=12):
        """toka: yolun başında tutamları saran bant (renk 0: bandın rengi)"""
        fi = np.arange(n + 1) * 2 * np.pi / n; k = np.array([[-1, 0], [-.6, .8], [.6, .8], [1, 0]]); V, M = [], []
        for b in 0, 1:
            t = bir(P[b][1] - P[b][0]); u = bir(N[b][0] - t * (N[b][0] @ t)); y = np.cross(t, u); r = u[None] * np.cos(fi)[:, None] + y[None] * np.sin(fi)[:, None]; V.append((P[b][0] + r[:, None] * (yar + k[None, :, 1:] * kalin) + t * k[None, :, :1] * kalin * 1.6).reshape(-1, 3)); M.append(bir(r[:, None] * (.3 + k[None, :, 1:]) + t * k[None, :, :1]).reshape(-1, 3))
        F = [(i * 4 + j, i * 4 + j + 1, (i + 1) * 4 + j + 1, (i + 1) * 4 + j) for i in range(n) for j in range(3)]; m = len(V[0]); s.ekle(V, M, tri(F), np.stack([np.repeat(fi / 6.3 * .2, 4), np.tile([0, .1, .2, .3], n + 1)], -1), np.tile([.9, .5, 1., renk], (m, 1)), None if W is None else {q: np.full(m, v) for q, v in W.items()})
    def eklem_ek(s, ad, P, ust='head'): s.eklem.append((ad, ust, [np.asarray(p, float) for p in P]))


def tasi_yol(P, x):
    """yayca eşit aralıklı yumuşak yol"""
    from scipy.interpolate import CubicSpline
    P = np.asarray(P, float); d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1).clip(1e-6))]; return CubicSpline(d / d[-1], P)(x)


def sivri(x, yer=.35): return (.72 + .28 * ss(0, yer, x)) * (1 - ss(yer, 1.0, x) ** 1.35 * .96)


def tri(F): F = np.asarray(F); return np.concatenate([F[:, [0, 1, 2]], F[:, [0, 2, 3]]])


def yaz(s, ad, cik):
    BB = s.BB; V = [np.concatenate(v) for v in s.V]; N = [np.concatenate(v) for v in s.N]; F = np.concatenate(s.F); U = np.concatenate(s.U); K = np.concatenate(s.K); g = ['head', 'neck_01', 'spine_03'] + [a for a, _, _ in s.eklem]; W = []
    n = np.cross(V[0][F[:, 1]] - V[0][F[:, 0]], V[0][F[:, 2]] - V[0][F[:, 0]]); al = np.linalg.norm(n, axis=1); tut = al > 1e-9; ter = (n * N[0][F].mean(1)).sum(1) < 0; F[ter] = F[ter][:, ::-1]; F = F[tut]; i0 = 0
    for w, v in zip(s.W, s.V[0]):
        m = len(v); q = np.zeros((m, len(g))); B = BB[0]
        if w is None:   # konumdan: çeneye kadar baş; boyunda boyun; omzun üstünde sırt
            z = v[:, 2] - B.gm[2]; a = 1 - ss(-.150, -.075, z); c = 1 - ss(-.26, -.17, z); q[:, 0] = 1 - a; q[:, 1] = a * (1 - c * .8); q[:, 2] = a * c * .8
        else:
            for k, x in w.items(): q[:, g.index(k)] = x
        W.append(q / q.sum(1, keepdims=True))
    W = np.concatenate(W); os.makedirs(cik, exist_ok=True)
    np.savez(f'{cik}/{ad}.npz', ve=V[0].astype('f4'), vk=V[1].astype('f4'), ne=N[0].astype('f4'), nk=N[1].astype('f4'), f=F.astype('i4'), u=U.astype('f4'), c=K.clip(0, 1).astype('f4'), w=W.astype('f4'), g=np.array(g), eklem=np.array([[p for p in P] for _, _, P in s.eklem]) if s.eklem else np.zeros((0, 2, 3)), ust=np.array([u for _, u, _ in s.eklem], dtype='U16')); print(ad, 'köşe', len(V[0]), 'üçgen', len(F), flush=True)


def doku(yol):
    """1024×512: sol yarı tutam telleri, üçüncü çeyrek kısa kıl, son çeyrek kıvırcık. RG normal, B gölge, A tel gürültüsü (saç çizgisinin eşiği)"""
    r = np.random.default_rng(3); H = np.zeros((512, 1024)); A = np.zeros((512, 1024)); y = np.arange(512)
    a = np.zeros((512, 512))
    for sig, gc in ((1.1, .55), (3.2, .8), (9, 1.1)):
        t = gaussian_filter1d(r.normal(0, 1, 512), sig, mode='wrap'); t /= t.std(); k = gaussian_filter(r.normal(0, 1, (512, 512)), (70, 26), mode='wrap'); k = k / k.std() * 5.; a += gc * np.interp((np.arange(512)[None] + k) % 512, np.arange(513), np.r_[t, t[0]])
    H[:, :512] = a * .55; A[:, :512] = a
    n = np.zeros((512, 256))
    for _ in range(5200):
        x0, y0 = r.uniform(0, 256), r.uniform(0, 512); L = r.uniform(12, 26); e = r.normal(0, .22); q = np.linspace(0, 1, int(L * 1.4)); xx, yy = (x0 + e * L * q), (y0 + L * q) % 512; m = (xx >= 0) & (xx < 256); np.maximum.at(n, (yy[m].astype(int), xx[m].astype(int)), (r.uniform(.4, 1) * np.sin(np.pi * q.clip(.05, 1)))[m])
    n = gaussian_filter(n, .7, mode='wrap'); H[:, 512:768] = n * 3.; A[:, 512:768] = n / n.std() - 1
    c = np.zeros((512, 256)); yy, xx = np.mgrid[0:512, 0:256].astype(float)
    for _ in range(330):
        x0, y0, R = r.uniform(0, 256), r.uniform(0, 512), r.uniform(12, 23); dy = (yy - y0 + 256) % 512 - 256; d = np.hypot(xx - x0, dy); f = np.arctan2(dy, xx - x0); b = (d < R) * (np.sqrt(np.clip(1 - (d / R) ** 2, 0, 1)) * .9 + .42 * np.sin(d * 1.25 + f * r.choice([-1, 1]) + r.uniform(0, 6))); m = d < R; c[m] = (b + r.uniform(0, .5))[m]
    c = gaussian_filter(c, .8, mode='wrap'); H[:, 768:] = c * 2.6; A[:, 768:] = c / c.std() - 1.5; gy = (np.roll(H, -1, 0) - np.roll(H, 1, 0)) / 2; gx = np.gradient(H, axis=1); gx[:, [511, 512, 767, 768, 0, 1023]] = 0; N = bir(np.stack([-gx * .75, gy * .75, np.ones_like(gx)], -1))
    G = np.zeros_like(H)
    for a_, b_ in ((0, 512), (512, 768), (768, 1024)): h = H[:, a_:b_]; h = h - gaussian_filter(h, 7, mode='wrap'); G[:, a_:b_] = np.clip(.72 + .22 * h / h.std().clip(1e-6), .15, 1)
    O = np.dstack([N[..., 0] * .5 + .5, N[..., 1] * .5 + .5, G, np.clip(A * .22 + .5, 0, 1)])[::-1]; Image.fromarray((O * 255).round().astype(np.uint8)).save(yol)


# ---- akış yardımcıları ----
def merkezden(K):   # tepe girdabından dışarı
    K = bir(np.array(K, float)); return lambda B, p, x: (p - B.C) - K * .09
def karisim(f, v, k): v = np.array(v, float); return lambda B, p, x: bir(f(B, p, x)) * (1 - k) + v * k
def sabit(v): v = np.array(v, float); return lambda B, p, x: v
def el_(p, B): return p[2] - B.gm[2]
LOB = [[-1, 0], [-.6, .8], [.6, .8], [1, 0], [.6, -.8], [-.6, -.8]]
TUTAM4 = [[-1, 0], [-.45, .85], [.45, .85], [1, 0], [0, -.35]]


def kisa_yan(s, kal=.004, ek=0., **a): s.kabuk(lambda q, t: kal * (1 - .55 * ss(.45, .95, t)), ek=ek, doku=.5, **a)


def toplu(s, tepe, kal=.0055, n=30, gen=.011, yuk=.0045, don=0., cizgi_ek=0.):
    """bütün saç tek noktaya taranır: telleri o noktada birleşen kabuk + üstünde kabaran tutamlar. Döner: gövde başına toka noktası, dışa yön"""
    T = bir(np.array(tepe, float)); s.kabuk(lambda q, t: kal + 0 * t, tepe=T, doku=0., sat=10, ek=cizgi_ek, gol=.62)
    for i in range(n):
        az = (i + .5) * 360 / n + s.rng.uniform(-3, 3); P, N = [], []; x = np.linspace(0, .93, 7); d0 = s.BB[0].cizgi(np.array([az]), .006)[0]; ac = np.arccos(np.clip(d0 @ T, -1, 1)); h = yuk * s.rng.uniform(.7, 1.35)
        for B in s.BB: c = B.cizgi(np.array([az]), .006)[0]; d = bir(c * (1 - x)[:, None] + T * x[:, None]); P.append(B.yer(d, kal * ss(0, .25, x) + .0005)); N.append(B.nor(d))
        w = gen * min(1.25, ac / 1.0) * np.array([.55, .95, 1., .95, .8, .6, .35]); s.tutam(P, N, w, h * np.array([.25, .8, 1, 1, 1, 1, .8]), kes=TUTAM4, gol=(.62, .95), yum=.6)
    return [B.yer(T, kal + .001) for B in s.BB], [B.nor(T) for B in s.BB]


def tel(s, az, dx, dz, L=.075, gen=.0032, ileri=.35):
    """şakaktan düşen ince tel"""
    P, N = [], []
    for B in s.BB: c = B.yer(B.cizgi(np.array([az]), .004)[0], .003); x = np.linspace(0, 1, 6)[:, None]; g = np.sign(c[0]); q = c + np.array([g * dx, 0, 0]) * np.sin(x * 2.2) + np.array([0, .012, 0]) * np.sin(x * 3) * ileri + np.array([0, 0, -L]) * x ** 1.15 + np.array([0, 0, dz]) * np.sin(x * np.pi); P.append(q); N.append(np.tile(bir(np.array([g, ileri, 0.])), (6, 1)))
    s.tutam(P, N, gen * np.array([.7, 1, 1, .85, .6, .1]), .0016 * np.array([1, 1, 1, .8, .6, .2]), kes=TUTAM4)


def loblar(s, P, N, gen, adim, kal=.8, W=None, aci=38, en=.62, n=5, kes=None):
    """örgünün üst üste binen lobları (iki sıra): P, N gövde başına yol; gen yolun yarı eni"""
    L = np.linalg.norm(np.diff(tasi_yol(P[0], np.linspace(0, 1, 60)), axis=0), axis=1).sum(); m = int(L / adim); a = np.radians(aci)
    for i in range(m):
        for g in (-1, 1):
            x = (i + (.5 if g > 0 else 0) + .3) / (m + .8); w = np.interp(x, np.linspace(0, 1, len(gen)), gen); Pp, Nn = [], []; ww = None
            for b in 0, 1:
                e = 1e-3; p = tasi_yol(P[b], [x])[0]; t = bir(tasi_yol(P[b], [min(1, x + e)])[0] - tasi_yol(P[b], [max(0, x - e)])[0]); nn = bir(tasi_yol(N[b], [x])[0]); y = bir(np.cross(t, nn)) * g; q = np.linspace(-1, 1, n)[:, None]; Pp.append(p + y * w * .42 + (t * np.cos(a) - y * np.sin(a)) * q * w * 1.12 + np.cross(y, t) * g * 0 + nn * w * .10 * (1 - q ** 2)); Nn.append(np.tile(nn, (n, 1)))
            if W is not None: ww = {k: np.full(n * len(kes or LOB), np.interp(x, np.linspace(0, 1, len(v)), v)) for k, v in W.items()}
            f = np.sin(np.linspace(.35, np.pi - .30, n)); s.tutam(Pp, Nn, w * en * f, w * kal * f, kes=kes or LOB, gol=(.70, 1.), yum=.15, W=ww, vo=.12)


def zincir_w(ad, x, kok='head', gec=.12):
    """yol boyunca eklem ağırlıkları (n eklem, x 0..1)"""
    n = len(ad); W = {k: np.zeros(len(x)) for k in ad}; f = np.clip((x - gec * .5) * n, 0, n - 1e-6); i = np.minimum(f.astype(int), n - 1)
    for k in range(n): W[ad[k]] = np.clip(1 - np.abs(f - .5 - k), 0, 1)
    W[ad[0]][f < .5] = 1; W[ad[-1]][f > n - .5] = 1; h = 1 - ss(0, gec, x); [W.__setitem__(k, W[k] * (1 - h)) for k in ad]; W[kok] = h; return W


def zincir(s, ad, P, n):
    """yolu n ekleme böler (oyundaki yay zinciri)"""
    A = []
    for k in range(n): A.append(f'@{ad}{k}'); s.eklem_ek(A[-1], [tasi_yol(P[b], [(k + (0 if k else .02)) / n])[0] for b in (0, 1)], A[-2] if k else 'head')
    return A


def kuyruk(s, P, N, yar, tutam=16, gen=.011, dal=.0, ad='kuy', ne=3, sac=.02):
    """tokadan çıkan tutam demeti; yar: demet yarıçapı (yol boyunca)"""
    A = zincir(s, ad, P, ne); m = 11; x = np.linspace(0, 1, m)
    for k in range(tutam):
        f = k * 2.399; r0 = np.sqrt((k + .5) / tutam); son = s.rng.uniform(.80, 1.); xx = x * son; w = zincir_w(A, xx); Pp, Nn = [], []; faz = s.rng.uniform(0, 6)
        for b in 0, 1:
            p = tasi_yol(P[b], xx); nn = bir(tasi_yol(N[b], xx)); t = bir(np.gradient(p, axis=0)); y = bir(np.cross(t, nn)); u = np.cross(y, t); R = np.interp(xx, np.linspace(0, 1, len(yar)), yar) * r0; dg = dal * np.sin(xx * 11 + faz) * ss(.1, .5, xx); Pp.append(p + y * (np.cos(f) * R + dg)[:, None] + u * (np.sin(f) * R * .8)[:, None]); Nn.append(bir(y * np.cos(f) + u * np.sin(f) + .25 * u))
        W_ = np.array([sivri(v, .3) for v in x]); s.tutam(Pp, Nn, gen * W_ * (.75 + .5 * (1 - r0)), .006 * W_ ** .7 + .0004, W={q: np.repeat(v, 6) for q, v in w.items()}, gol=(.7, 1.))
    return A


def dokum(s, kok, az, zson, h=.010, kabar=.010, gen=.022, kal=.009, dalga=0., faz=0., ic=0., n=13, pay=.016, yer=.6, genis=1., orta=None, **a):
    """kökten kafanın az yönüne inen, oradan aşağı sarkan tutam; zson: göz hizasına göre ucun yüksekliği; ic: uçta içe kıvrılma"""
    P, N = [], []; x = np.linspace(0, 1, n)
    for B in s.BB:
        d0, d1 = bir(np.array(kok, float)), yon(az, 12.); K = [B.yer(d0, h)]; ac = np.arccos(np.clip(d0 @ d1, -1, 1)); m = max(1, int(ac / .5))
        for k in range(1, m + 1): t = k / (m + 1); K.append(B.yer(bir(d0 * np.sin((1 - t) * ac) + d1 * np.sin(t * ac)) if orta is None else bir(d0 * (1 - t) + d1 * t + np.array(orta) * np.sin(np.pi * t)), h + kabar * np.sin(np.pi * (.25 + .6 * t))))
        q = B.yer(d1, h + kabar * .55); K.append(q); r = bir((q - B.C) * [1, 1, 0]); R = np.linalg.norm((q - B.C)[:2]) * genis; z1 = B.gm[2] + zson; mm = max(1, int((q[2] - z1) / .045))
        for k in range(1, mm + 1): t = k / mm; u = K[-1] - r * (R * .16 / mm + ic * (t ** 3 - (t - 1 / mm) ** 3)) - Z * (q[2] - z1) / mm; K.append(B.it(u, pay + h * .4))
        g = tasi_yol(np.array(K), x); y = np.cross(Z, r); g = g + y * (dalga * np.sin((g[:, 2] - B.gm[2]) * 62 + faz) * ss(.02, -.08, g[:, 2] - B.gm[2]))[:, None] + r * (dalga * .5 * np.cos((g[:, 2] - B.gm[2]) * 62 + faz) * ss(.0, -.10, g[:, 2] - B.gm[2]))[:, None]
        nr = B.nor(bir(g - B.C)); w = ss(-.02, .03, g[:, 2] - B.gm[2])[:, None]; P.append(g); N.append(bir(nr * w + r * (1 - w)))
    f = np.array([sivri(v, yer) for v in x]); s.tutam(P, N, gen * f, kal * f ** .7 + .0004, **a)


# ---- on altı saç ----
def anime(s):   # Dağınık: kısa yanlar, tepede her yöne dağılan kalın tutamlar
    kisa_yan(s, .0075); r = s.rng; f = merkezden((.12, -.45, 1))
    for d in s.kokler(lambda B, p, az, el: (el_(p, B) > .050 and 16 < el < 38 and abs(az) > 58) or (abs(az) <= 58 and el_(p, B) > .058 and el < 38), .0205):
        on = d[1] > .35; s.akis(d, karisim(f, (.30 * np.sign(d[0] + .12), 1. if on else -.7, .75 if on else .0), .55), r.uniform(.044, .060), (lambda x: .005 + .030 * x) if on else (lambda x: .004 + .011 * x), .0135, .0078, dag=.22)
    for d in s.kokler(lambda B, p, az, el: el >= 38, .0205, 2):
        o = d[1] > .05; s.akis(d, karisim(f, (.45, .9 if o else -.5, .3), .45), r.uniform(.052, .072), lambda x, k=r.uniform(.030, .046): .008 + k * x ** 1.25, .0142, .0088, dag=.38)
def kisa(s):   # Kısa: yanlar kısa, üstü öne taranmış kısa kâkül
    kisa_yan(s, .006); f = merkezden((.1, -.75, .75))
    for d in s.kokler(lambda B, p, az, el: el_(p, B) > .058 and (el > 24 or abs(az) < 55), .0185):
        s.akis(d, karisim(f, (.18, .75, .05), .35), s.rng.uniform(.036, .048), lambda x, d=d: .005 + .007 * d[2] + .004 * x + (.010 * x if d[1] > .55 else 0), .0115, .0062, dag=.14)
def yan(s):   # Yana taralı: solda ayrım, üstü sağa ve geriye taranır
    kisa_yan(s, .0062); a = -.42; Y = lambda x0, fi: bir(np.array([x0, np.cos(np.radians(fi)), np.sin(np.radians(fi))]))
    for fi in np.linspace(148, 40, 10): s.akis(Y(.30, fi), lambda B, p, x: np.array([1., -.35 - .4 * x, -.5 - .8 * x]), .060, lambda x: .010 - .004 * x, .0150, .0065, dag=.06)
    for fi in np.linspace(150, 28, 14): on = fi < 66; s.akis(Y(a, fi), lambda B, p, x, on=on: np.array([1., (.05 if on else -.3) - .7 * x, .05 - .75 * x]), .112 if on else .10, lambda x, on=on: .006 + (.022 if on else .014) * np.sin(np.pi * min(1, .10 + .88 * x)), .0185, .009, n=8, yer=.55, dag=.04)
    for fi in np.linspace(140, 30, 11): on = fi < 66; s.akis(Y(-.02, fi), lambda B, p, x, on=on: np.array([1., (.0 if on else -.4) - .6 * x, -.15 - .7 * x]), .090, lambda x, on=on: (.026 if on else .019) * (1 - .55 * x * x), .0165, .008, dag=.06, gol=(.7, 1.))
    for fi in np.linspace(34, 150, 9): s.akis(Y(a - .05, fi), lambda B, p, x: np.array([-.8, -.45, -.8]), .042, lambda x: .006 - .002 * x, .0125, .0045, dag=.05)
def kazima(s): s.kabuk(lambda q, t: .0022 + 0 * t, doku=.5, yog=.80, gol=.80, sut=60, sat=13)
def orgu(s):   # Sıkı örgü: önden enseye paralel sıralar, ensede kısa uçlar
    s.kabuk(lambda q, t: .0018 + 0 * t, doku=.5, yog=.62, gol=.55, sat=11)
    for i, a in enumerate((-.90, -.66, -.40, -.135, .135, .40, .66, .90)):
        P, N = [], []; c = np.sqrt(1 - a * a)
        for B in s.BB:
            fi = np.radians(np.linspace(0, 215 if abs(a) < .8 else 200, 60)); D = np.stack([np.full(60, a), c * np.cos(fi), c * np.sin(fi)], -1); p = B.yer(D, .0035); az = np.degrees(np.arctan2(p[:, 0], p[:, 1] - B.C[1])) % 360; ok = p[:, 2] > np.interp(az, np.arange(361), B.cz) + .004; j = np.nonzero(ok)[0]; j = j[(j >= j[0])]; D = D[j[0]:j[-1] + 1]; x = np.linspace(0, len(D) - 1, 14).astype(int); p = B.yer(D[x], .0035); n = B.nor(D[x]); e = p[-1]; q = [B.it(e + np.array([0, -.004, -.018]) * k, .010) for k in (1, 2, 3)]; P.append(np.r_[p, q]); N.append(np.r_[n, np.tile(bir(n[-1] * [1, 1, 0]), (3, 1))])
        loblar(s, P, N, [.0085, .0095, .0095, .0095, .009, .0085, .006], .0112, kal=.75, n=3, kes=[[-1, -.2], [-.5, .85], [.5, .85], [1, -.2]])
def topuz(s):   # Topuz: tepede sarmal topuz
    P, N = toplu(s, (0, -.62, .80)); m = 9
    for k in range(m):
        for kat, (R, t0, t1, bur) in enumerate(((.0335, .30, 2.75, 1.9),)):
            fi = k * 2 * np.pi / m; th = np.linspace(t0, t1, 9); Pp, Nn = [], []
            for b in 0, 1: n = N[b]; a = bir(np.cross(n, [1., 0, 0])); e = np.cross(n, a); c = P[b] + n * R * .78; f = fi + bur * (th - t0) / (t1 - t0); q = -np.cos(th)[:, None] * -n * .86 + np.sin(th)[:, None] * (a * np.cos(f)[:, None] + e * np.sin(f)[:, None]); Pp.append(c + q * R); Nn.append(bir(q))
            s.tutam(Pp, Nn, .0135 * np.sin(np.linspace(.25, np.pi - .2, 9)) + .001, np.full(9, .0072), yum=.35, gol=(.8, 1.))
    s.halka([[p - n * .001, p + n * .01] for p, n in zip(P, N)], [np.tile(bir(np.cross(n, [1., 0, 0])), (2, 1)) for n in N], .017, .0035); [tel(s, az, .006, 0, L) for az, L in ((66, .07), (-64, .078), (150, .035), (-148, .03))]
def atkuyrugu(s):   # At kuyruğu
    P, N = toplu(s, (0, -.95, .27)); Q, M = [], []
    for b, B in enumerate(s.BB): n = N[b]; p = P[b]; h = np.array([0, -1., 0]); q = np.array([p, p + n * .024, p + n * .042 + h * .006 - Z * .010, p + n * .050 + h * .020 - Z * .055, p + n * .046 + h * .026 - Z * .120, p + n * .040 + h * .028 - Z * .195, p + n * .030 + h * .022 - Z * .275]); Q.append(q); t = bir(np.gradient(q, axis=0)); M.append(bir(np.cross(np.array([1., 0, 0]), t) * -1))
    kuyruk(s, Q, M, [.011, .022, .030, .029, .023, .015, .007], 19, .0165, .004); s.halka([q[:2] for q in Q], M, .0125, .0042); [tel(s, az, .006, 0, L) for az, L in ((66, .075), (-64, .082))]
def iki_orgu(s):   # İki örgü: ortadan ayrık, kulak arkasında iki kalın örgü
    s.kabuk(lambda q, t: .0048 - .0024 * np.exp(-(q[:, 0] / .035) ** 2) * (q[:, 2] > -.1), doku=0., gol=.6, tepe=(0, .1, 1), sat=10); H = [[bir(np.array([g * .80, -.52, -.30])) for g in (-1, 1)] for _ in (0, 1)]
    for gi, g in enumerate((-1, 1)):
        for i, fi in enumerate([-7, -17, -28, -40, -52] + list(np.linspace(48, 178, 10))):
            P, N = [], []; x = np.linspace(0, .95, 7); d0 = s.BB[0].cizgi(np.array([-fi * g * 1.]), .005)[0] if fi < 0 else bir(np.array([g * .045, np.cos(np.radians(fi)), np.sin(np.radians(fi))])); fi = 60 if fi < 0 else fi
            for B in s.BB: T = H[0][gi]; d = bir(d0 * (1 - x)[:, None] + T * x[:, None] + np.outer(np.sin(x * np.pi), [g * .22, .10 * np.cos(np.radians(fi)), .1] if i > 4 else [g * .10, 0, .16])); P.append(B.yer(d, .0035)); N.append(B.nor(d))
            s.tutam(P, N, .0125 * np.array([.55, 1, 1.1, 1.05, .9, .7, .4]), np.array([.002, .0055, .006, .006, .006, .006, .005]), kes=TUTAM4, gol=(.55, .95), yum=.6)
        P, N = [], []
        for B in s.BB: p = B.yer(H[0][gi], .006); q = [p, p + [g * .010, -.006, -.020], p + [g * .020, -.012, -.055]]; [q.append(B.it(q[-1] + np.array([-g * .002, -.014, -.042]), .030)) for _ in range(4)]; P.append(np.array(q)); N.append(np.tile(bir(np.array([g, -.35, .0])), (7, 1)))
        A = zincir(s, 'or' + 'lr'[gi], P, 3); xx = np.linspace(0, 1, 24); loblar(s, P, N, [.0125, .0155, .0155, .015, .0135, .011, .008], .0195, W=zincir_w(A, xx), aci=36); uc = [tasi_yol(P[b], np.linspace(.93, 1., 3)) for b in (0, 1)]; w1 = {A[-1]: 1.}
        s.halka([u[:2] for u in uc], [N[0][:2]] * 2, .0075, .003, W=w1)
        for k in range(5): f = k * 1.257; s.tutam([np.array([u[1] + np.array([np.cos(f), np.sin(f), 0]) * .004 * (1 + 1.2 * v) - Z * .040 * v for v in np.linspace(0, 1, 4)]) for u in uc], [np.tile([np.cos(f), np.sin(f), 0.], (4, 1))] * 2, .006 * np.array([.8, 1, .8, .1]), .003 * np.array([1, 1, .8, .2]), W={A[-1]: np.ones(24)})
def uzun(s):   # Uzun dalgalı: yan ayrım, omuzların arkasına dökülen dalgalar
    a = -.20; s.kabuk(lambda q, t: .0085 + 0 * t, doku=0., gol=.62, tepe=(a, .1, 1), sat=10); r = s.rng; K = lambda fi, g=0: np.array([a + g * .015, np.cos(np.radians(fi)), np.sin(np.radians(fi))]); boy = lambda az: -.190 - .085 * ss(110, 150, abs((az + 180) % 360 - 180))
    for i, az in enumerate(np.linspace(92, 268, 13)): dokum(s, yon(az, 38), az, boy(az) + .03 + .02 * np.cos(i * 2.), h=.006, gen=.026, kal=.010, dalga=.006, faz=i * .5, pay=.014, vo=.3)
    for g, AZ in ((1, np.linspace(72, 176, 12)), (-1, np.linspace(-74, -178, 11))):
        for i, az in enumerate(AZ):
            t = i / (len(AZ) - 1); on = t < .15; dokum(s, K(30 + 132 * t, g), az, boy(az) + .012 * r.uniform(-1, 1), h=.010 if on else .013, kabar=.007 if on else .012, gen=.024 if on else .027, kal=.009 if on else .011, dalga=.0085, faz=i * .55 + g, pay=.020, n=15, vo=.3, orta=(g * .22, -.02, .16) if on else None)
    for g, az in ((1, 66), (-1, -68)): dokum(s, K(29, g), az, -.165, h=.012, kabar=.010, gen=.015, kal=.008, dalga=.009, faz=1., pay=.022, n=15, vo=.3, orta=(g * .26, .04, .16), genis=1.03)
def kut(s):   # Küt: çene hizasında kesik, düz kâkül
    s.kabuk(lambda q, t: .0085 + 0 * t, doku=0., gol=.6, tepe=(0, -.2, 1), sat=10); r = s.rng; T = lambda az: bir(np.array([.10 * np.sin(np.radians(az)), -.2 + .10 * np.cos(np.radians(az)), 1.]))
    for i, az in enumerate(np.linspace(80, 280, 15)): dokum(s, yon(az, 34), az, -.098, h=.007, gen=.025, kal=.010, ic=.012, yer=.86, pay=.012, n=9, vo=.3)
    for i, az in enumerate(np.linspace(56, 304, 20)): dokum(s, T(az), az, -.092 + r.uniform(-.003, .003), h=.014, kabar=.012, gen=.0245, kal=.011, ic=.014, yer=.90, pay=.016, n=12, vo=.3, genis=1.03)
    for i, az in enumerate(np.linspace(-52, 52, 11)): s.akis(T(az), lambda B, p, x, az=az: np.array([np.sin(np.radians(az)) * .8, .8, -.9 * x]), .155 + .006 * (abs(az) / 46) ** 2, lambda x: .015 - .003 * x + .004 * np.sin(np.pi * x), .0155, .007, n=10, yer=.88, dag=.02)
def afro(s):   # Afro
    r = np.random.default_rng(8); M = bir(r.normal(0, 1, (300, 3))); Rr = r.uniform(.12, .22, 300); cz = lambda B, az, ek=0.: B.cizgi(az, ek + .012 * ss(48, 62, np.abs((az + 180) % 360 - 180)) * (1 - ss(74, 84, np.abs((az + 180) % 360 - 180))))
    def kal(q, t): D = np.arccos(np.clip(q @ M.T, -1, 1)); b = np.sqrt(np.clip(1 - (D / Rr) ** 2, 0, 1)).max(1); return (.040 + .012 * q[:, 2] + .012 * b) * (1 - .30 * ss(.4, 1, t))
    s.kabuk(kal, doku=.75, gol=.55, sut=60, sat=18, cizgi=cz)
    O = []
    for _ in range(4000):   # yüzeyi saran yuvarlak topaklar: kenar çizgisi kabarık ve düzensiz
        q = bir(r.normal(0, 1, 3)); az = np.degrees(np.arctan2(q[0], q[1])) % 360; B0 = s.BB[0]
        if B0.C[2] + q[2] * .115 > np.interp(az, np.arange(361), B0.cz) + .016 and all(np.arccos(np.clip(q @ o, -1, 1)) > .165 for o in O): O.append(q)
    for q in O:
        h = float(kal(q[None], np.array([.3]))[0]) - .0145 - .006 * ss(.1, -.5, q[2]); R = r.uniform(.0185, .0225); m = 6; te = np.array([.0, .48, 1.02]); V, N = [], []; faz = r.uniform(0, 6)
        for B in s.BB:
            c = B.yer(q, h); nr = B.nor(q); a = bir(np.cross(nr, [.3, .2, .9])); b = np.cross(nr, a); f = np.arange(m + 1) * 2 * np.pi / m + faz; y = nr * np.cos(te)[:, None, None] + (a * np.cos(f)[:, None] + b * np.sin(f)[:, None])[None] * np.sin(te)[:, None, None]; V.append((c + y * R).reshape(-1, 3)); N.append(bir(y * .8 + nr * .35).reshape(-1, 3))
        F = [(i * (m + 1) + j, i * (m + 1) + j + 1, (i + 1) * (m + 1) + j + 1, (i + 1) * (m + 1) + j) for i in range(2) for j in range(m)]; u0, v0 = .77 + r.uniform(0, .02), r.uniform(0, 1); U = np.stack([np.tile(np.abs(np.arange(m + 1) / m * 2 - 1) * .19 + u0, 3), np.repeat(te * .16 + v0, m + 1)], -1); s.ekle(V, N, tri(F), U, np.stack([np.repeat([1., .9, .55], m + 1), np.full(3 * m + 3, r.uniform(.2, .8)), np.ones(3 * m + 3), np.ones(3 * m + 3)], -1))
def bukle(s, d, L, R, tur, gen, kal, n=13, h0=.006, egil=None):
    """yay gibi kıvrılan tek bukle"""
    P, N = [], []; x = np.linspace(0, 1, n); f0 = s.rng.uniform(0, 6.3); y = s.rng.choice([-1, 1]); e = s.rng.normal(0, .35, 3) if egil is None else np.asarray(egil, float)
    for B in s.BB: p = B.yer(d, h0); nr = B.nor(d); ek = bir(nr + e); a = bir(np.cross(ek, [.3, .2, .9])); b = np.cross(ek, a); f = f0 + y * x * tur * 6.283; r = R * (.55 + .45 * ss(0, .3, x)); o = a * np.cos(f)[:, None] + b * np.sin(f)[:, None]; P.append(p + ek * (x * L)[:, None] + o * r[:, None] - Z * (.010 * x * x)[:, None]); N.append(bir(o + nr * .6))
    s.tutam(P, N, gen * np.array([sivri(v, .5) for v in x]), kal * np.array([sivri(v, .5) for v in x]) + .0004, kes=TUTAM4, gol=(.55, 1.), yum=.2, vo=.10)
def kivircik(s):   # Kıvırcık: kısa yanlar, tepede bukleler
    kisa_yan(s, .006); s.kabuk(lambda q, t: .012 + .004 * np.sin(q[:, 0] * 40) * np.cos(q[:, 1] * 37), doku=.75, gol=.4, sut=36, sat=6, cizgi=lambda B, az, ek=0: B.cizgi(az, ek + .004 + .040 * ss(40, 75, np.abs((az + 180) % 360 - 180))))
    for d in s.kokler(lambda B, p, az, el: el_(p, B) > .056 and (el > 25 or abs(az) < 50), .0172):
        o = d[1] > .6 and d[2] < .75; bukle(s, d, s.rng.uniform(.022, .034), s.rng.uniform(.0085, .0115), s.rng.uniform(1.0, 1.5), .0105, .0068, n=9, egil=(s.rng.normal(0, .3), .7, -.1) if o else None, h0=.007)
def mohikan(s):   # Mohikan: kazınmış yanlar, ortada dik ibik
    s.kabuk(lambda q, t: .0022 + 0 * t, doku=.5, yog=.72, gol=.75, sut=56, sat=12)
    for i, fi in enumerate(np.linspace(40, 208, 19)):
        for g in (-1, 0, 1):
            f = np.radians(fi + (4 if g else 0)); d = bir(np.array([g * .20, np.cos(f), np.sin(f)])); x = np.linspace(0, 1, 6); P, N = [], []; L = (.030 + .038 * np.sin(np.pi * np.clip((fi - 20) / 200, 0, 1)) ** 1.0) * (1 if g == 0 else .80) * s.rng.uniform(.88, 1.1); sap = s.rng.normal(0, .08, 3)
            for B in s.BB: p = B.yer(d, .002); nr = B.nor(d); e = bir(nr + np.array([-g * .16, -.34, .12]) + sap); q = p + (nr * .4 + e * .6) * (x * L)[:, None] + np.array([0, -.016, 0]) * (x ** 2)[:, None] * (1 if fi < 120 else -.2); P.append(q); N.append(np.tile(bir(np.array([g * 1. + .05, .0, .0]) + (np.array([.0, -.3, 0]) if g == 0 else 0)), (6, 1)))
            s.tutam(P, N, .0125 * np.array([.9, 1, .95, .8, .55, .08]), .0075 * np.array([1, 1, .9, .75, .5, .15]), gol=(.45, 1.), yum=.25)
def rasta(s):   # İnce burgular: arkada toplanan burgu saç
    s.kabuk(lambda q, t: .003 + 0 * t, doku=.75, yog=1., gol=.45, sat=8, tepe=(0, -.8, .55)); T = bir(np.array([0, -.95, .20])); C5 = [[np.cos(a), np.sin(a)] for a in np.arange(5) * 2 * np.pi / 5]; Ad = None; uc = []
    for b, B in enumerate(s.BB): p = B.yer(T, .008); n = B.nor(T); q = [p, p + n * .022]; [q.append(B.it(q[-1] + v, .030)) for v in np.array([[0, -.018, -.030], [0, -.006, -.05], [0, .0, -.055], [0, .0, -.055]])]; uc.append(np.array(q))
    Ad = zincir(s, 'bur', uc, 3); M = [np.tile([0, -1., .1], (6, 1))] * 2; m = 30
    for i in range(m):
        az = (i + .5) * 360 / m; x = np.linspace(0, 1, 8); f = i * 2.399; r0 = np.sqrt((i + .5) / m); Pp, Nn = [], []; y = np.linspace(.04, s.rng.uniform(.80, 1), 9); w0 = zincir_w(Ad, y)
        for b, B in enumerate(s.BB):
            c = B.cizgi(np.array([az]), .006 + .016 * (i % 2))[0]; d = bir(c * (1 - x)[:, None] + T * x[:, None]); a = B.yer(d, .0065 + .002 * (i % 2)); g = tasi_yol(uc[b], y); R = np.interp(y, [0, .15, .5, 1], [.012, .017, .024, .016]) * r0; g = g + np.stack([np.cos(f) * R, np.sin(f) * R * .7, 0 * R], -1); Pp.append(tasi_yol(np.r_[a[:-1], g], np.linspace(0, 1, 18))); Nn.append(np.tile(bir(np.array([.15, -.3, 1.])), (18, 1)))
        xs = np.linspace(0, 1, 18); L1 = np.linalg.norm(np.diff(Pp[0], axis=0), axis=1); so = np.r_[0, np.cumsum(L1)]; so /= so[-1]; k = np.linalg.norm(np.diff(np.r_[a[:-1]], axis=0), axis=1).sum(); bas_ = 1 - .19 / (.19 + k); xx = np.clip((so - bas_) / (1 - bas_), 0, 1); w = zincir_w(Ad, .04 + xx * .9); g_ = .0072 * (1 + .14 * np.sin(xs * 60 + i)) * np.where(xs > .97, .5, 1) * (.35 + .65 * ss(0, .09, xs)); s.tutam(Pp, Nn, g_, g_, kes=C5, gol=(.75, 1.), yum=0., W={q: np.repeat(v, 5) for q, v in w.items()}, vo=.05)
    s.halka([u[:2] + (u[1] - u[0]) * .4 for u in uc], M, .0175, .0042)
def tek_orgu(s):   # Tek örgü: sırtta tek kalın örgü
    P, N = toplu(s, (0, -.96, .20)); Q = []
    for b, B in enumerate(s.BB): q = [P[b], P[b] + N[b] * .016 - Z * .006]; [q.append(B.it(q[-1] + np.array(v), .034)) for v in ((0, -.012, -.030), (0, -.004, -.055), (0, -.002, -.06), (0, 0, -.06), (0, 0, -.06), (0, 0, -.05))]; Q.append(np.array(q))
    M = [np.tile([0, -1., .12], (8, 1))] * 2; A = zincir(s, 'tek', Q, 4); loblar(s, Q, M, [.014, .019, .021, .021, .0195, .018, .015, .012], .0245, W=zincir_w(A, np.linspace(0, 1, 30)), aci=36); uc = [tasi_yol(q, np.linspace(.95, 1, 3)) for q in Q]; s.halka([u[:2] for u in uc], M, .0105, .0036, W={A[-1]: 1.}); s.halka([q[:2] for q in Q], M, .0150, .0036)
    for k in range(7): f = k * .9; s.tutam([np.array([u[1] + np.array([np.cos(f), np.sin(f), 0]) * .006 * (1 + v) - Z * .055 * v for v in np.linspace(0, 1, 4)]) for u in uc], [np.tile([np.cos(f), np.sin(f), 0.], (4, 1))] * 2, .008 * np.array([.8, 1, .8, .1]), .004 * np.array([1, 1, .8, .2]), W={A[-1]: np.ones(24)})
    [tel(s, az, .006, 0, L) for az, L in ((66, .075), (-64, .082))]
def pompadur(s):   # Kabarık: önü yükselip geriye yatan hacim
    kisa_yan(s, .0055)
    for d in s.kokler(lambda B, p, az, el: el_(p, B) > .048 and 10 < el < 36 and 50 < abs(az) < 178, .0205): s.akis(d, sabit((0, -1, -.45)), .050, lambda x: .007 - .003 * x, .0130, .0055, dag=.06)
    for j, (fi, L, H) in enumerate(((132, .070, .008), (110, .090, .012), (88, .105, .019), (68, .118, .027), (50, .128, .034), (36, .130, .036), (27, .120, .030))):
        m = 7
        for i in range(m):
            u = (i - (m - 1) / 2) / ((m - 1) / 2) + (.08 if j % 2 else -.08); f = np.radians(fi); d = bir(np.array([u * .60, np.cos(f), np.sin(f)])); s.akis(d, lambda B, p, x, u=u: np.array([-.10 * u, -1., .0]), L * s.rng.uniform(.93, 1.05), lambda x, H=H, u=u: .006 + H * (1 - .35 * u * u) * np.sin(np.pi * min(1, .06 + x * .94)) ** .75, .0168, .0085, n=9, yer=.5, dag=.05)


SAC = dict(anime=anime, kisa=kisa, yan=yan, kazima=kazima, orgu=orgu, topuz=topuz, atkuyrugu=atkuyrugu, iki_orgu=iki_orgu, uzun=uzun, kut=kut, afro=afro, kivircik=kivircik, mohikan=mohikan, rasta=rasta, tek_orgu=tek_orgu, pompadur=pompadur)
def gizli(B, deri):
    """saçın altında kalan deri üçgenleri: saç çizgisinin 9 mm içerisi"""
    d = np.load(deri); v = B.dv[d['f']]; q = v - B.C; az = np.degrees(np.arctan2(q[..., 0], q[..., 1])) % 360; ic = v[..., 2] > np.interp(az, np.arange(361), B.cz) + .009; return ic.all(1) & (d['bolge'] == 0) & (v[..., 2].min(1) > B.gm[2] - .09) & (np.abs(v[..., 0]).max(1) < B.kulak['x'] - .008)

def deri_iz(yol): return int(np.load(yol)['f'].astype(np.int64).ravel() @ np.arange(1, np.load(yol)['f'].size + 1) % 2 ** 31)   # gizli üçgenler derinin sırasına bağlı: deri yeniden üretilince bas.npz de yenilenmeli (oyuna.py denetler; r293'te boyunda delik)


if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; os.makedirs(a[4], exist_ok=True); BB = [Bas(a[i], a[2], a[3], i) for i in (0, 1)]
    if not os.path.exists(a[4] + '/sac_n.png') or 'doku' in a: doku(a[4] + '/sac_n.png')
    np.savez(a[4] + '/bas.npz', deri_iz=deri_iz(a[3]), **{f'{n}_{b}': v for b, B in zip('ek', BB) for n, v in (('gizli', gizli(B, a[3])), ('C', B.C), ('R', B.R), ('cz', B.cz), ('gm', B.gm), ('kulak', np.array([B.kulak[k] for k in ('on', 'arka', 'ust', 'alt', 'x')])))})
    for k in [x for x in a[5:] if x != 'doku'] or SAC: s = Sac(BB); SAC[k](s); yaz(s, k, a[4])
