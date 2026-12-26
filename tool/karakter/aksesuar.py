"""Aksesuarlar (2026-12-26, yasin: "Yine saç modelleri ve aksesuarlar falan da seçişebilmeli"): baş (bant, şapka, ters şapka, siperlik, bandana), yüz
(spor gözlük), bilek (dar, geniş, şerit bileklik, kort saati, zincir) ve kulak (küçük, halka, top küpe). Her parça iki gövdenin ölçüsüne göre kurulur, aynı üçgen.
Baş parçası yanında bir saç sınırı taşır: başın merkezinden her yönde saçın çıkabileceği en büyük uzaklık. Oyun saçı bu sınıra bastırır; şapka her saça oturur.
  python3 -I aksesuar.py -- <b_e.npz> <b_k.npz> <MakeHuman data> <deri.npz> <çıktı klasörü> [parça ...]
Köşe rengi: r ikinci renk, g üçüncü renk, b metal, a gölge."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from sac import *


def zyon(B, az, z):
    """başta az derecesinde göz hizasına göre z yüksekliğindeki yön"""
    az = np.asarray(az, float); z = B.gm[2] + np.broadcast_to(np.asarray(z, float), az.shape); lo, hi = np.full(az.shape, -70.), np.full(az.shape, 89.)
    for _ in range(30): m = (lo + hi) / 2; y = yon(az, m); u = B.C[2] + y[..., 2] * B.r(y) < z; lo, hi = np.where(u, m, lo), np.where(u, hi, m)
    return yon(az, (lo + hi) / 2)


def cizgi_z(B, on, sakak, kulak, arka_yan, arka):
    """çevre çizgisi: önde, şakakta (göze göre), kulağın üstünde (kulak ucuna göre), arkada"""
    k = B.kulak['ust'] - B.gm[2]; x = [0, 45, 90, 135, 180, 225, 270, 315, 360]; y = [on, sakak, k + kulak, arka_yan, arka, arka_yan, k + kulak, sakak, on]
    from scipy.interpolate import CubicSpline
    s = CubicSpline(x, y, bc_type='periodic'); return lambda az: s(np.asarray(az, float) % 360)


class Ak(Sac):
    def __init__(s, BB): super().__init__(BB); s.tac = []; s.ad = None
    def yuzey(s, P, U, renk, kapali=False, ters=False, W=None, tac=False):
        """P: gövde başına (i×j×3) ızgara; U (i×j×2); renk (4) ya da (i×j×4)"""
        a, b = P[0].shape[:2]; V, N = [], []
        for p in P:
            di = np.gradient(p, axis=0); dj = np.gradient(p, axis=1)
            if kapali: q = np.concatenate([p[:, -2:-1], p, p[:, 1:2]], 1); dj = (q[:, 2:] - q[:, :-2]) / 2
            n = bir(np.cross(di, dj)); n = -n if ters else n
            if kapali: n[:, 0] = n[:, -1] = bir(n[:, 0] + n[:, -1])
            V.append(p.reshape(-1, 3)); N.append(n.reshape(-1, 3))
        F = [(i * b + j, i * b + j + 1, (i + 1) * b + j + 1, (i + 1) * b + j) for i in range(a - 1) for j in range(b - 1)]; r = np.broadcast_to(np.asarray(renk, float), (a, b, 4)).reshape(-1, 4)
        if tac: s.tac.append(s.n + np.arange(a * b))
        s.ekle(V, N, tri(F), np.asarray(U, float).reshape(-1, 2), r, W or {'head': np.ones(a * b)})
    def boru(s, P, r, renk, m=8, kapali=False, W=None, uv=(10., 10.)):
        """yol boyunca boru; P gövde başına (n×3), r sayı ya da (n)"""
        n = len(P[0]); r = np.broadcast_to(np.asarray(r, float), (n,)); O = []; fi = np.arange(m + 1) * 2 * np.pi / m
        for p in P:
            t = np.gradient(p, axis=0)
            if kapali: t[0] = t[-1] = p[1] - p[-2]
            t = bir(t); y = np.cross(t[0], [.31, .17, .93]); Y = []
            for q in t: y = bir(y - q * (y @ q)); Y.append(y)
            Y = np.array(Y)
            if kapali: ac = np.arctan2(np.cross(Y[0], Y[-1]) @ t[0], Y[0] @ Y[-1]); f = -ac * np.linspace(0, 1, n); Z_ = np.cross(t, Y); Y = Y * np.cos(f)[:, None] + Z_ * np.sin(f)[:, None]
            Z_ = np.cross(t, Y); O.append(p[:, None] + (Y[:, None] * np.cos(fi)[None, :, None] + Z_[:, None] * np.sin(fi)[None, :, None]) * r[:, None, None])
        U = np.stack(np.broadcast_arrays(uv[0] + 0 * fi[None], uv[1] + 0 * np.arange(n)[:, None]), -1); s.yuzey(O, U, renk, kapali=True, W=W); n0 = s.N[0][-1]; c = [np.repeat(p, m + 1, 0) for p in P]
        for b in 0, 1: d = s.V[b][-1] - c[b]; s.N[b][-1] = bir(d)
    def kure(s, c, r, renk, m=10, k=6, W=None, uv=None, yon_=None):
        te = np.linspace(.02, np.pi - .02, k); fi = np.arange(m + 1) * 2 * np.pi / m; g = np.stack([np.sin(te)[:, None] * np.cos(fi), np.sin(te)[:, None] * np.sin(fi), np.cos(te)[:, None] + 0 * fi], -1); U = np.full((k, m + 1, 2), 10.) if uv is None else uv(g); s.yuzey([q + g * r for q in c], U, renk, kapali=True, W=W)
        for b in 0, 1: s.N[b][-1] = g.reshape(-1, 3)


def kesit_serit(s, B_z, en, kal, sut=60, renk=(0, 0, 0, 1), alt=.0015, tac=True, az=None, en_f=None, uk=0.):
    """başı saran kabarık şerit (saç bandı); uv: u önden arkaya 0..1, v alttan üste 0..1"""
    A = np.linspace(0, 360, sut + 1) if az is None else az; k = np.array([[-1, 0], [-.92, .62], [-.55, .95], [0, 1.], [.55, .95], [.92, .62], [1, 0]]); O = []
    for B in s.BB:
        z = B_z(B)(A); e = en * (np.ones(len(A)) if en_f is None else en_f(A)); O.append(np.stack([B.yer(zyon(B, A, z + q[0] * e), alt + kal * q[1]) for q in k], 1))
    O = [np.swapaxes(o, 0, 1) for o in O]; u = np.abs((A + 180) % 360 - 180) / 180; U = np.stack(np.broadcast_arrays(u[None], (k[:, 0][:, None] + 1) / 2), -1) + [uk, 0]; r = np.broadcast_to(np.array(renk, float), (7, len(A), 4)).copy(); r[[0, 6], :, 3] *= .55; r[[1, 5], :, 3] *= .85; s.yuzey(O, U, r, kapali=az is None, tac=tac)


Z_BANT = lambda B: cizgi_z(B, .050, .046, .020, .012, -.002)
Z_SAPKA = lambda B: cizgi_z(B, .044, .040, .009, .008, -.010)
def yumus(B):
    """şapkanın oturduğu yumuşak kafatası: köşesiz yarıçap"""
    R = B.R; G = np.concatenate([R[-12:], R, R[:12]]); return gaussian_filter(G, (3, 3))[12:-12]
def yari(B, R, d): az = np.degrees(np.arctan2(d[..., 0], d[..., 1])) % 360; el = np.degrees(np.arcsin(np.clip(d[..., 2], -1, 1))); return map_coordinates(np.concatenate([R, R[:2]], 0), [np.atleast_1d(az / B.ad), np.atleast_1d((el + 90) / B.ad)], order=1).reshape(np.shape(az))


def tepe(s, zf, don=0., uk=10., acik=True, renk=(0, 0, 0, 1), on=.0045, kal=.0062, kat=13, sut=72, dikis=6, kivrim=0., uvk=4.):
    """şapkanın tepesi: çevre çizgisinden tepeye; dikis panel; acik: arkadaki açıklık. don 180 = ters"""
    A = np.linspace(0, 360, sut + 1); t = np.linspace(0, 1, kat); O = []; r = np.ones((kat, sut + 1, 4)) * np.array(renk, float); a = (A + 180) % 360 - 180; ar = np.abs(np.abs(a) - 180); r_ = np.random.default_rng(4); fz = r_.uniform(0, 6, 5)
    for B in s.BB:
        R = yumus(B); az = A + don; z = zf(B)(az) + (.050 * np.sqrt(np.clip(1 - (ar / 25.) ** 2, 0, 1)) if acik else 0); e = zyon(B, az, z); T = bir(np.array([0, -.05, 1.])); G = []
        for x in t:
            d = bir(e * (1 - x) + T * x); h = .0045 + kal * ss(0, .30, x) - .0035 * ss(.75, 1, x) + on * np.exp(-(a / 34) ** 2) * np.sin(np.pi * np.clip(x * 1.25, 0, 1)); dk = dikis or 1; seam = np.abs((A / (360 / dk) + .5) % 1 - .5) * (360 / dk); h = h - (.0016 * np.exp(-(seam / 2.2) ** 2) if dikis else 0)
            if kivrim: h = h + kivrim * np.sin(a / 9 + fz[0] + x * 5) * np.sin(x * 9 + fz[1] + a / 40) * (.4 + .6 * np.abs(a) / 180)
            G.append(B.C + d * (yari(B, R, d) + h)[:, None])
        G.insert(0, B.C + e * (yari(B, R, e) + .0015)[:, None]); O.append(np.array(G))
    r = np.concatenate([r[:1], r]); r[0, :, 3] = .35; r[1, :, 3] = .8
    if dikis: r[1:, ::sut // dikis, 3] *= .62
    U = np.stack(np.broadcast_arrays((A / 360 * uvk + uk)[None], np.r_[0, t][:, None] * uvk * .42), -1); s.yuzey(O, U, r, kapali=True, tac=True); return O


def siper(s, zf, don=0., boy=.074, aci=64., renk=(0, 0, 0, 1), alt=(1, 0, 0, .8), kiv=.015, eg=.007, ofs=.0075):
    """güneşlik: çevre çizgisinden öne, yanlara doğru aşağı kıvrık; üst, alt ve kenar"""
    a = np.linspace(-aci, aci, 25); q = np.linspace(0, 1, 7); D = np.array([np.sin(np.radians(don)), np.cos(np.radians(don)), 0]); X = np.array([D[1], -D[0], 0]); ust, al = [], []   # iki uçta kalınlık sıfıra iner: yan açıklıktan içi görünmesin (r304)
    for B in s.BB:
        R = yumus(B); e = zyon(B, a + don, zf(B)(a + don) + .003); k = B.C + e * (yari(B, R, e) + ofs * .75)[:, None]; L = boy * np.sqrt(np.clip(1 - (a / (aci + 1.5)) ** 2, 0, 1)) ** .85; x = (k - B.C) @ X
        g = k[None] + D * (q[:, None] * L)[..., None] - Z * ((q[:, None] * (eg + kiv * (x / .075) ** 2)) * (L / boy) ** .5 + .0)[..., None]; ust.append(g); al.append(g - Z * (.0034 * ss(0, 10, aci - np.abs(a)))[None, :, None] - D * (.0012 * (q[:, None] > .9))[..., None])
    U = np.stack(np.broadcast_arrays((a / 40 + 12)[None], q[:, None] * 1.2), -1); r = np.ones((7, 25, 4)) * np.array(renk, float); r[0, :, 3] *= .6; ra = np.ones((7, 25, 4)) * np.array(alt, float); ra[0, :, 3] *= .5
    for i in (2, 4): r[i, :, 3] *= .80
    s.yuzey(ust, U, r, ters=True); s.yuzey(al, U, ra); s.yuzey([np.stack([u[-1], (u[-1] + w[-1]) / 2 + D * .0012, w[-1]]) for u, w in zip(ust, al)], np.full((3, 25, 2), 10.), np.array(renk) * [1, 1, 1, .9], ters=True)


def arma(s, B_yer, r=.0165):
    """önde işlemeli top arması; uv (doku ak_arma) 0..1"""
    f = np.linspace(0, 2 * np.pi, 21); q = np.array([1.06, 1., .55, .02]); h = np.array([-.0005, .0016, .0024, .0026]); O = []
    for b, B in enumerate(s.BB):
        c, n = B_yer(B, b); y = bir(np.cross(Z, n)); u = np.cross(n, y); O.append(c + (y * np.cos(f)[:, None] + u * np.sin(f)[:, None])[None] * (q * r)[:, None, None] + n * h[:, None, None])
    U = np.stack([.5 + .25 * q[:, None] / 1.0 * np.cos(f), .5 + .25 * q[:, None] * np.sin(f)], -1); s.yuzey(O, U, (0, 0, 0, 1), kapali=True)
    for b in 0, 1: s.N[b][-1] *= np.sign((s.N[b][-1] @ np.array([0, 1., .3])).mean())


def on_yer(O, sira, k0=0):   # şapka ızgarasından ön orta nokta ve normal
    def f(B, b): g = O[b]; p = g[sira, k0]; n = bir(np.cross(g[sira, k0 + 1] - g[sira, k0 - 2], g[sira + 1, k0] - g[sira - 1, k0])); n = n * np.sign(n @ (p - B.C)); return p + n * .0008, n
    return f


def dugme(s, O): c = [o[-1, 0] + Z * .0005 for o in O]; s.kure([q - Z * .003 for q in c], .0062, (1, 0, 0, .95))
def kayis(s, zf, don=0.):
    a = np.linspace(152, 208, 15); O = []
    for B in s.BB: R = yumus(B); O.append(np.array([B.C + (e := zyon(B, a + don, zf(B)(a + don) + z)) * (yari(B, R, e) + h)[:, None] for z, h in ((-.001, .002), (.000, .0065), (.012, .0068), (.013, .002))]))
    s.yuzey(O, np.full((4, 15, 2), 10.), (1, 0, 0, .9), tac=True)
    s.boru([np.array([B.C + (e := zyon(B, np.array([x + don]), zf(B)(np.array([x + don])) + .006 + w))[0] * (yari(B, yumus(B), e)[0] + .0082) for x, w in ((176, -.007), (184, -.007), (184, .007), (176, .007), (176, -.007))]) for B in s.BB], .0011, (0, 0, 1, 1), m=5)


# ---- baş ----
def bant(s): kesit_serit(s, Z_BANT, .0165, .0062)
def sapka(s): O = tepe(s, Z_SAPKA); siper(s, Z_SAPKA); dugme(s, O); kayis(s, Z_SAPKA); arma(s, on_yer(O, 5))
def sapka_ters(s):
    zf = lambda B: cizgi_z(B, .056, .046, .009, .002, -.016); O = tepe(s, zf, don=180); siper(s, zf, don=180, eg=.016, kiv=.014); dugme(s, O); kayis(s, zf, don=180); arma(s, on_yer(O, 5))
def siperlik(s): kesit_serit(s, lambda B: cizgi_z(B, .058, .053, .022, .014, .002), .0165, .0075, uk=10., en_f=lambda A: 1 - .45 * ss(70, 150, np.abs((A + 180) % 360 - 180))); siper(s, lambda B: cizgi_z(B, .046, .040, .009, .008, -.010), boy=.078, ofs=.0100); s.arma_z = .058; arma(s, lambda B, b: ((e := zyon(B, np.array([0.]), .0585)), (B.yer(e, .0088)[0], bir(B.nor(e)[0] * [0, 1, 1])))[1], r=.0135)
def bandana(s):
    zf = lambda B: cizgi_z(B, .042, .036, .007, -.004, -.030); O = tepe(s, zf, acik=False, on=.001, kal=.0062, dikis=0, kivrim=.0014, uvk=7., uk=0.); uc = []
    kesit_serit(s, lambda B: (lambda f: (lambda az: f(az) + .010))(zf(B)), .0110, .0082, renk=(0, 0, 0, .95), tac=False)
    for B in s.BB: e = zyon(B, np.array([180.]), -.020); uc.append((B.yer(e, .010)[0], B.nor(e)[0]))
    s.kure([p + n * .006 for p, n in uc], .0115, (0, 0, 0, .9), m=10, k=7, uv=lambda g: np.stack([g[..., 0] * .5, g[..., 2] * .5], -1))
    for g_, L, e in ((-1, .080, .020), (1, .066, .034)):
        x = np.linspace(0, 1, 8); P = [np.array([p + n * (.010 + .012 * np.sin(v * 2.2)) + np.array([g_ * (.004 + e * v), 0, -L * v]) for v in x]) for p, n in uc]; w = .0145 * np.array([.35, .7, .95, 1.05, 1.05, .95, .7, .08]); O = []
        for b in 0, 1: t = bir(np.gradient(P[b], axis=0)); y = bir(np.cross(t, uc[b][1])); O.append(np.stack([P[b] + y * (k * w)[:, None] + uc[b][1] * (.003 * np.cos(k * 2.6) * w / .0145)[:, None] for k in (-1, -.5, 0, .5, 1)], 1))
        U = np.stack(np.broadcast_arrays(np.linspace(0, .7, 5)[None], (x * L * 24)[:, None]), -1); s.yuzey(O, U, (0, 0, 0, .95))   # iki yüzü de gölgelendirici çizer


# ---- yüz ----
def gozluk(s):
    a = np.linspace(-76, 76, 33); O, K = [], []; fz = lambda B: B.gm[2]
    for B in s.BB:
        yb = max(float(B.dv[(np.abs(B.dv[:, 0]) < .055) & (np.abs(B.dv[:, 2] - B.gm[2] - .012) < .020), 1].max()), B.gm[1] + .024); c = np.array([0, B.gm[1] - .052, 0]); xa = B.kulak['x'] - .012 + .004; rad = np.radians(a); ya = yb + .0075 - c[1]; base = np.stack([np.sin(rad) * xa * 1.02, c[1] + np.cos(rad) ** .80 * ya, 0 * a], -1); K.append((base, B)); u = a / 76
        bur = np.exp(-(a / 9.) ** 2); ust = .0165 + .002 * np.cos(rad * 2); alt = -.0215 + .0165 * bur + .010 * np.abs(u) ** 3; h = np.linspace(0, 1, 6); O.append(np.array([base + (B.gm[2] - .002 + alt + (ust - alt) * q)[:, None] * Z + bir(base - c) * (.0030 * np.sin(np.pi * q)) for q in h]))
    U = np.zeros((6, 33, 2)); s.yuzey(O, U, (0, 1, .55, 1))
    s.boru([o[-1] for o in O], .0030, (0, 0, 0, 1), m=6); s.boru([o[0][3:-3] for o in O], .0016, (0, 0, 0, 1), m=5)
    for g in (-1, 1):   # saplar kulağın üstüne
        P = []
        for (base, B), o in zip(K, O): p0 = o[-2, -1 if g > 0 else 0]; ku = B.kulak; q = np.array([p0, [g * (ku['x'] - .010), ku['on'] + .010, B.gm[2] + .012], [g * (ku['x'] - .008), ku['on'] - .012, ku['ust'] - .010], [g * (ku['x'] - .010), ku['arka'] + .012, ku['ust'] - .016], [g * (ku['x'] - .012), ku['arka'] + .002, ku['ust'] - .034]]); P.append(np.stack([np.interp(np.linspace(0, 4, 12), range(5), q[:, i_]) for i_ in range(3)], 1))
        O2 = [np.stack([p + Z * q * np.linspace(.0052, .0030, 12)[:, None] + np.array([g, 0, 0]) * w for q, w in ((-1, -.0008), (-1, .0012), (0, .0019), (1, .0012), (1, -.0008), (-1, -.0008))], 1) for p in P]; r = np.zeros((12, 6, 4)); r[..., 3] = 1; s.yuzey(O2, np.zeros((12, 6, 2)), r, kapali=True, ters=g > 0)


# ---- bilek ----
def kol(s, y, t0, t1, kal, renk, sut=28, n=7, puf=1., serit=None, kes=None):
    """bilekte halka: t metre, bilek ekleminden dirseğe; uv u önden arkaya, v 0..1"""
    fi = np.linspace(0, 360, sut + 1); q = np.linspace(-1, 1, n) if kes is None else np.asarray(kes); O = []; W = None
    for B in s.BB:
        el, di = np.array(B.B.k[f'hand_{y}']), np.array(B.B.k[f'lowerarm_{y}']); e = bir(di - el); a = bir(np.cross(e, [0, 1., 0])); b = np.cross(e, a); g = []
        for x in q:
            c = el + e * ((t0 + t1) / 2 + x * (t1 - t0) / 2); r = []
            for f in np.radians(fi):
                d = a * np.cos(f) + b * np.sin(f); h = B.T.ray_cast(Vector(c), Vector(d), .08); r.append(np.linalg.norm(np.array(h[0]) - c) if h[0] is not None else .03)
            r = np.array(r); r = gaussian_filter1d(np.minimum(r[:-1], np.median(r) * 1.30), 1.5, mode='wrap'); r = np.r_[r, r[:1]]; k = kal * (1 - abs(x) ** 4 * puf) + .0024; g.append(c + (a * np.cos(np.radians(fi))[:, None] + b * np.sin(np.radians(fi))[:, None]) * (r + k)[:, None])
        O.append(np.array(g))
    dv, w = s.BB[0].dv, s.BB[0].dw; j = s.BB[0].kd.query(O[0].reshape(-1, 3))[1]; ww = w[j]; W = {}; i = [s.BB[0].g.index(f'hand_{y}'), s.BB[0].g.index(f'lowerarm_{y}')]; m = ww[:, i].reshape(n, sut + 1, 2).mean(1, keepdims=True).repeat(sut + 1, 1).reshape(-1, 2) + 1e-4; m /= m.sum(1, keepdims=True); W = {f'hand_{y}': m[:, 0], f'lowerarm_{y}': m[:, 1]}
    r = np.broadcast_to(np.array(renk, float), (n, sut + 1, 4)).copy(); r[[0, -1], :, 3] *= .55
    if serit: [r.__setitem__((i, slice(None), slice(0, 3)), v) for i, v in serit.items()]
    u = np.abs((fi + 180) % 360 - 180) / 180; s.yuzey(O, np.stack(np.broadcast_arrays(u[None], (q[:, None] + 1) / 2), -1), r, kapali=True, W=W, ters=True)
    ok = (s.N[0][-1] * (s.V[0][-1] - O[0].mean((0, 1)))).sum() > 0
    if not ok: s.N[0][-1] *= -1; s.N[1][-1] *= -1
    return O, W
def bilek(s): [kol(s, y, .020, .066, .0062, (0, 0, 0, 1), n=7) for y in 'rl']
def bilek_genis(s): [kol(s, y, .020, .104, .0068, (0, 0, 0, 1), n=11, serit={3: (1, 0, 0), 4: (1, 0, 0), 6: (0, 1, 0), 7: (0, 1, 0)}, kes=[-1, -.9, -.6, -.34, -.12, -.08, -.04, .20, .24, .9, 1]) for y in 'rl']
def saat(s):
    O, W = kol(s, 'l', .026, .046, .0024, (0, 0, 0, 1), n=5); s.BB[0]; kv = []
    for B, o in zip(s.BB, O):   # kadran elin üstünde (dinlenmede avuç aşağı bakar: üst = +z)
        m = o[2]; i = int(np.argmax(m[:, 2])); el, di = np.array(B.B.k['hand_l']), np.array(B.B.k['lowerarm_l']); e = bir(di - el); n = bir((m[i] - m[:-1].mean(0))); n = bir(n - e * (n @ e)); kv.append((m[i], n, e))
    g = {k: float(v[2 * 29 + 5]) for k, v in W.items()}; f = np.linspace(0, 2 * np.pi, 25); ks = [(1.0, -.004), (1.06, .0015), (1.04, .0052), (.90, .0062), (.86, .0056), (.02, .0056)]; O = []
    for c, n, e in kv: y = np.cross(n, e); O.append(np.array([c + (y * np.cos(f)[:, None] + e * np.sin(f)[:, None]) * .0165 * r + n * h for r, h in ks]))
    r = np.zeros((6, 25, 4)); r[:, :, 3] = 1; r[:4, :, 0] = 1; r[:4, :, 2] = 1; r[4:, :, 1] = 1; s.yuzey(O, np.stack([.5 + .5 * np.array([a for a, _ in ks])[:, None] * np.cos(f) * .5, .5 + .25 * np.array([a for a, _ in ks])[:, None] * np.sin(f)], -1), r, kapali=True, W={k: np.full(150, v) for k, v in g.items()})
    if (s.N[0][-1] * (s.V[0][-1] - O[0].mean((0, 1)) + kv[0][1] * .003)).sum() < 0: s.N[0][-1] *= -1; s.N[1][-1] *= -1
    for ac, L in ((.9, .010), (2.6, .007)): s.boru([np.array([c + n * .0062 + (np.cross(n, e) * np.cos(ac) + e * np.sin(ac)) * x for x in (0, L)]) for c, n, e in kv], .0007, (1, 0, .5, 1), m=4, W={k: np.full(10, v) for k, v in g.items()})
def zincir_bilek(s):
    O, W = kol(s, 'l', .024, .028, .0030, (0, 0, 1, 1), n=3); V = s.V; [L.pop() for L in (*s.V, *s.N, s.F, s.U, s.K, s.W)]; s.n -= 3 * 29; m = 26; g = {k: float(v[29 + 3]) for k, v in W.items()}
    yol = [tasi_yol(o[1], np.linspace(0, 1, m + 1)) for o in O]
    for i in range(m):   # zincir halkaları sırayla yatık ve dik
        P = []
        for o in yol: p, q = o[i], o[(i + 1)]; c = (p + q) / 2; t = bir(q - p); n = bir(c - o[:-1].mean(0)); y = np.cross(t, n); a = n if i % 2 else y; f = np.linspace(0, 2 * np.pi, 9); P.append(c + n * .0006 + t * np.cos(f)[:, None] * .0052 + a * np.sin(f)[:, None] * .0030)
        s.boru(P, .00095, (0, 0, 1, 1), m=4, kapali=True, W={k: np.full(45, v) for k, v in g.items()})


# ---- kulak ----
def kulak_yer(s):
    O = []
    for B in s.BB:
        r = []
        for g in (-1, 1): v = B.dv; m = (v[:, 0] * g > B.kulak['x'] - .024) & (v[:, 2] > B.kulak['alt'] - .008) & (v[:, 2] < B.kulak['alt'] + .025) & (v[:, 1] < B.kulak['on'] + .010) & (v[:, 1] > B.kulak['arka'] - .01); q = v[m]; p = q[np.argmin(q[:, 2])]; h = B.T.ray_cast(Vector((g * .2, p[1], p[2] + .0045)), Vector((-g, 0, 0)), .2); r.append(np.array(h[0]) if h[0] is not None else p)
        O.append(r)
    return O
def kupe(s): O = kulak_yer(s); [s.kure([o[i] + np.array([g * .0010, 0, 0]) for o in O], .0030, (0, 0, 1, 1), m=14, k=9) for i, g in enumerate((-1, 1))]
def kupe_halka(s):
    O = kulak_yer(s); f = np.linspace(0, 2 * np.pi, 21)
    for i, g in enumerate((-1, 1)): s.boru([o[i] + np.array([g * .0022, 0, -.0118]) + np.stack([0 * f + g * .0015 * np.cos(f), np.sin(f) * .0125, np.cos(f) * .0125], -1) for o in O], .00125 + .0005 * (1 - np.cos(f)) / 2, (0, 0, 1, 1), m=6, kapali=True)
def kupe_top(s):
    O = kulak_yer(s)
    for i, g in enumerate((-1, 1)): s.kure([o[i] + np.array([g * .0010, 0, 0]) for o in O], .0022, (0, 0, 1, 1), m=6, k=5); s.boru([np.array([o[i] + np.array([g * .0014, 0, -z]) for z in (0, .009)]) for o in O], .0006, (0, 0, 1, 1), m=4); s.kure([o[i] + np.array([g * .0016, 0, -.0145]) for o in O], .0058, (1, 0, 0, 1), m=12, k=8, uv=lambda g_: np.stack([.5 + g_[..., 1] * .245, .5 + g_[..., 2] * .245], -1))


AK = dict(bant=bant, sapka=sapka, sapka_ters=sapka_ters, siperlik=siperlik, bandana=bandana, gozluk=gozluk, bilek=bilek, bilek_genis=bilek_genis, saat=saat, zincir=zincir_bilek, kupe=kupe, kupe_halka=kupe_halka, kupe_top=kupe_top)


def sinir(s, b):
    """saç sınırı: 73×37 (az, el 5°) metre; parçanın iç yüzü - 1,5 mm, kenarın dışında yumuşak açılır"""
    B = s.BB[b]; ix = np.concatenate(s.tac); V = np.concatenate(s.V[b]); F = np.concatenate(s.F); f = F[np.isin(F, ix).all(1)]; T = BVHTree.FromPolygons([tuple(v) for v in V], [tuple(map(int, t)) for t in f]); A, E = np.arange(0, 361, 5.), np.arange(-90, 91, 5.); L = np.full((73, 37), np.nan)
    for i, a in enumerate(A):
        for j, e in enumerate(E):
            h = T.ray_cast(Vector(B.C) + Vector(yon(a, e)) * .03, Vector(yon(a, e)), .3)
            if h[0] is not None: L[i, j] = h[3] + .03
    D = yon(*np.meshgrid(A, E, indexing='ij')); m = ~np.isnan(L); d, r = D[m], L[m]; O = L.copy()
    for i, j in zip(*np.nonzero(~m)): c = np.arccos(np.clip(d @ D[i, j], -1, 1)); k = c.argmin(); O[i, j] = r[k] + max(0, c[k] - .06) * .10 + max(0, c[k] - .22) * .55
    from scipy.ndimage import minimum_filter
    O = np.concatenate([O[-4:-1], O, O[1:4]]); O = minimum_filter(O, 3)[3:-3]; return O - .0032


def ak_doku(cik):
    """ak_kumas (RG dokuma normali, B gölge; döşenir), ak_arma ve ak_bandana (R ikinci renk, G üçüncü renk maskesi)"""
    y, x = np.mgrid[0:128, 0:128] / 128.; k = 16; h = np.where((np.floor(x * k) + np.floor(y * k)) % 2 > 0, np.abs(np.sin(np.pi * x * k)) * (.6 + .4 * np.abs(np.sin(np.pi * y * k))), np.abs(np.sin(np.pi * y * k)) * (.6 + .4 * np.abs(np.sin(np.pi * x * k)))); h = gaussian_filter(h, .7, mode='wrap')
    gx, gy = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) / 2, (np.roll(h, -1, 0) - np.roll(h, 1, 0)) / 2; n = bir(np.stack([-gx * 1.1, gy * 1.1, np.ones_like(h)], -1)); Image.fromarray((np.dstack([n[..., 0] * .5 + .5, n[..., 1] * .5 + .5, .80 + .20 * h])[::-1] * 255).round().astype(np.uint8)).save(cik + '/ak_kumas_n.png')
    S = 512; y, x = (np.mgrid[0:S, 0:S] + .5) / S * 2 - 1; x, y = x * 2, y * 2; r = np.hypot(x, y); aa = lambda v: np.clip(.5 - v * S / 8, 0, 1); top = aa(r - .80); hal = aa(np.abs(r - .93) - .055); q = np.minimum(np.abs(np.hypot(x - 1.02, y - .0) - .80), np.abs(np.hypot(x + 1.02, y - .0) - .80)); dik = aa(q - .055) * top; Image.fromarray((np.dstack([np.clip(top - dik, 0, 1), np.clip(hal, 0, 1), 0 * r])[::-1] * 255).round().astype(np.uint8)).save(cik + '/ak_arma.png')
    rr = np.random.default_rng(2); M = np.zeros((S, S, 2)); yy, xx = np.mgrid[0:S, 0:S] + .5
    def yaz_(cx, cy, f):
        for ox in (-S, 0, S):
            for oy in (-S, 0, S): f(xx - cx - ox, yy - cy - oy)
    a2 = lambda v: np.clip(.5 - v, 0, 1)
    def top_(R, ac):
        c, s_ = np.cos(ac), np.sin(ac)
        def f(X, Y): u, w = X * c + Y * s_, -X * s_ + Y * c; d = np.hypot(u, w); M[..., 0] = np.maximum(M[..., 0], a2(np.abs(d - R) - 2.6)); e = np.minimum(np.abs(np.hypot(u - R * 1.25, w) - R), np.abs(np.hypot(u + R * 1.25, w) - R)); M[..., 0] = np.maximum(M[..., 0], a2(e - 1.8) * a2(d - R)); M[..., 1] = np.maximum(M[..., 1], a2(np.abs(d - R * 1.42) - 2.2) * (np.sin(np.arctan2(w, u) * 14) > -.2))
        return f
    for cx, cy, R, ac in ((128, 128, 46, .4), (384, 384, 46, 1.3), (384, 128, 30, 2.2), (128, 384, 30, .1)): yaz_(cx, cy, top_(R, ac))
    for i in range(8):
        for j in range(8):
            cx, cy = (i + .5) * 64, (j + .5) * 64
            if min(np.hypot((cx - a + 256) % 512 - 256, (cy - b + 256) % 512 - 256) - R_ * 1.5 for a, b, R_ in ((128, 128, 46), (384, 384, 46), (384, 128, 30), (128, 384, 30))) > 12: yaz_(cx, cy, lambda X, Y: M.__setitem__((..., 0), np.maximum(M[..., 0], a2(np.hypot(X, Y) - 6))))
    Image.fromarray((np.dstack([M, 0 * M[..., 0]])[::-1] * 255).round().astype(np.uint8)).save(cik + '/ak_bandana.png')


if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; os.makedirs(a[4], exist_ok=True); BB = [Bas(a[i], a[2], a[3], i) for i in (0, 1)]; ak_doku(a[4])
    for k in a[5:] or AK:
        s = Ak(BB); s.kt = {y: {} for y in 'rl'}; D = np.load(a[3])
        for B, v in zip(BB, ('ve', 'vk')):
            for y in 'rl': g = [i for i, n in enumerate(B.g) if n in (f'hand_{y}', f'lowerarm_{y}')]; m = B.dw[:, g].sum(1) > .5; f = D['f'][m[D['f']].all(1)]; s.kt[y][id(B)] = BVHTree.FromPolygons([tuple(q) for q in D[v].astype(float)], [tuple(map(int, t)) for t in f])
        AK[k](s); V = [np.concatenate(v) for v in s.V]; N = [np.concatenate(v) for v in s.N]; F = np.concatenate(s.F); K = np.concatenate(s.K); U = np.concatenate(s.U); g = sorted({n for w in s.W for n in w}); W = np.concatenate([np.stack([np.broadcast_to(w.get(n, 0.), (len(v),)) for n in g], 1) for w, v in zip(s.W, s.V[0])]); n = np.cross(V[0][F[:, 1]] - V[0][F[:, 0]], V[0][F[:, 2]] - V[0][F[:, 0]]); al = np.linalg.norm(n, axis=1) > 1e-11; ter = (n * N[0][F].mean(1)).sum(1) < 0; F[ter] = F[ter][:, ::-1]; F = F[al]
        o = dict(ve=V[0].astype('f4'), vk=V[1].astype('f4'), ne=N[0].astype('f4'), nk=N[1].astype('f4'), f=F.astype('i4'), u=U.astype('f4'), c=K.clip(0, 1).astype('f4'), w=(W / W.sum(1, keepdims=True)).astype('f4'), g=np.array(g))
        if s.tac: o.update(sinir_e=sinir(s, 0).astype('f4'), sinir_k=sinir(s, 1).astype('f4'))
        np.savez(f'{a[4]}/{k}.npz', **o); print(k, 'köşe', len(V[0]), 'üçgen', len(F), flush=True)
