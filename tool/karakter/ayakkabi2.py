"""Takım ayakkabıları (2026-12-26): kort_ayakkabisi.py'nin kalıbı üstüne sık örgü, dolgulu bilek ağzı, yuvarlak bağcık, dişli taban; biçim takıma göre değişir.
Doku 1024×512 (piksel, alttan): saya 0..330 (x = topuk→burun, y = iç kenar→dış kenar), taban yanı 336..400, taban altı ve küçük parçalar üstte.
İki ayak ve iki gövde aynı dokuyu paylaşır. Marka işareti yok; bütün desen ve biçim bize ait."""
import math
import numpy as np
from scipy.interpolate import PchipInterpolator as PC, CubicSpline
import kort_ayakkabisi as KA
from kesim import Parca, izgara, agirlik
YER3 = dict(saya=(0, 0, 1024, 330), yan=(0, 336, 1024, 60), alt=(0, 402, 330, 108), bag=(340, 402, 200, 30), dil=(340, 440, 200, 68), ic=(560, 402, 100, 100), dis=(680, 402, 330, 108))
_t = KA.T; F_ = {k: PC(_t, v) for k, v in dict(dis=KA.DIS, ic=KA.IC, ust=KA.UST, yaka=KA.YAKA, taban=KA.TABAN).items()}
yum = KA._yum


def px(k, u, v): x, y, w, h = YER3[k]; return np.stack([x + np.asarray(u, float) * w, y + np.asarray(v, float) * h], -1)


class Kalip:
    def __init__(s, L=.306, alcak=1., bilek=0., taban=1., burun=1., tD=.44, sivri=0., en=1.): s.L, s.bilek, s.tb, s.burun, s.tD, s.sivri, s.en, s.al = L, bilek, taban, burun, tD, sivri, en, alcak
    def ust(s, t): return float(F_['ust'](t)) * (s.al + (1 - s.al) * yum(.50, .75, t)) + s.bilek * (1 - yum(.30, .52, t))
    def yaka(s, t):
        y = float(F_['yaka'](t)) * (s.al + (1 - s.al) * yum(.50, .75, t)) - .010 * math.exp(-((t - .24) / .10) ** 2) + s.bilek * (1 - yum(.30, .50, t)); return y + s.sivri * .012 * abs((t * 9) % 1 - .5) * 2 * (t < s.tD)
    def taban(s, t): return float(F_['taban'](t)) * s.tb
    def kesit(s, t, k):
        d, i, h, z0 = float(F_['dis'](t)) * .95, float(F_['ic'](t)) * .95, s.ust(t), s.taban(t) - .004; n = 2.7 - .5 * yum(.4, .75, t); th = k * math.pi
        if t < s.tD: r = min(1., s.yaka(t) / h); c = math.asin(min(1., r ** (n / 2))) if r < 1 else math.pi / 2; th = k * 2 * c if k < .5 else math.pi - (1 - k) * 2 * c
        a, b = math.cos(th), math.sin(th); x = -math.copysign(abs(a) ** (2 / n), a); z = abs(b) ** (2 / n) * h; x *= 1 + .03 * math.sin(min(1, z / .05) * math.pi)
        x *= 1 - .24 * yum(.028, .095, z) * (1 - yum(.34, .52, t))   # topuk ve bilek yukarıda daralır
        ark = 1 - yum(0, .16, t); y = t * s.L - ark * .0055 * math.sin(math.pi * min(1, z / .085)) + ark * .010 * yum(.055, .11, z)   # topuk yuvarlağı, aşilde öne yatar
        return np.array((x * (i if x < 0 else d) * s.en, y, z0 + z))


def kur(K, bag=6, dis=0.):
    """Tek (sağ) ayakkabı, yerel metre: x yan (+ dış), y boy (topuk 0 → burun), z yukarı. Döner Parca listesi"""
    L = K.L; R = []; ts = np.unique(np.concatenate([[0, .004, .012, .025, .045], np.linspace(.075, K.tD, 9), np.linspace(K.tD, .80, 9), [.845, .89, .93, .96, .982, .994, 1.]])); ss_ = [0, .05, .12, .20, .29, .38, .45, .5, .55, .62, .71, .80, .88, .95, 1.]; n_b = sum(t < K.tD - 1e-6 for t in ts)
    # saya: ağız kısmında iki yaka, önünde kapalı
    for yan in (0, 1):
        s2 = [x for x in ss_ if (x <= .5 if yan == 0 else x >= .5)]; G = np.array([[K.kesit(t, min(x, .4999) if yan == 0 and t < K.tD else max(x, .5001) if yan == 1 and t < K.tD else x) for x in s2] for t in ts]); U = np.array([[px('saya', t, x) for x in s2] for t in ts]); R.append(izgara(G, U, ters=False, ad='kumas'))
    # dolgulu ağız: kenardan içe yuvarlanan yastık + astar
    ag_ = [K.kesit(t, .4999) for t in ts if t <= K.tD + 1e-6]; ad_ = [K.kesit(t, .5001) for t in ts if t <= K.tD + 1e-6]; H = np.array(ag_ + ad_[::-1][1:-1] if np.allclose(ag_[0], ad_[0], atol=1e-3) else ag_ + ad_[::-1]); H = H[np.concatenate([[True], np.linalg.norm(np.diff(H, axis=0), axis=1) > 1e-4])]; m = H.mean(0); ic = m - H; ic[:, 2] = 0; ic /= np.linalg.norm(ic, axis=1, keepdims=True); z = np.array([0, 0, 1.])
    on = yum(.36, .44, H[:, 1] / L)[:, None]; G = np.stack([H, H + ic * .0025 + z * .0032 * (1 - on), H + ic * .0070 + z * .0030 * (1 - on), H + ic * .0100 - z * .0030, H + ic * .0085 - z * .020, H + ic * .0080 - z * .045], 1); u = np.linspace(0, 1, len(H) + 1); v = [0, .2, .4, .6, .8, 1.]; R.append(izgara(G, np.stack([px('ic', u, np.full(len(u), q)) for q in v], 1), True, ad='ic'))
    # taban: yan duvar (üst oluk, dolgun orta, dişli dip)
    tt = np.unique(np.concatenate([[0, .012, .035, .07], np.linspace(.12, .88, 13), [.92, .955, .98, .994, 1.]])); n = len(tt)
    def halka(f, zf, kay=0.):
        o = [];
        for sg, ad in ((1, 'dis'), (-1, 'ic')):
            for t in (tt if sg > 0 else tt[::-1][1:-1]):
                x = float(F_[ad](t)); zz = K.taban(t) * zf + (.010 * yum(.86, 1., t) + .004 * (1 - yum(0, .08, t))) * (1 - zf); o.append((sg * (x + (f - 1) * .045 * min(1, x / .02)) * K.en, (t - .5) * L * (1 + (f - 1) * .55) + .5 * L, zz + kay))
        return np.array(o)
    kat = [(.92, 1.04, 0), (.99, 1.02, 0), (1.05, .88, 0), (1.07, .60, 0), (1.055, .34, 0), (1.045, .30, 0), (1.055, .24, 0), (1.03, .04, 0), (.985, 0, 0)]; Q = np.stack([halka(*q) for q in kat], 1)
    if dis: c = len(Q); w = (np.arange(c) % 2) * dis; e = Q[:, 6:8, :2] - Q[:, 6:8, :2].mean(0); Q[:, 6:8, :2] += e / np.linalg.norm(e, axis=2, keepdims=True) * w[:, None, None]
    u = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(np.concatenate([Q[:, 3], Q[:1, 3]]), axis=0), axis=1))]); u /= u[-1]; v = [1, .96, .84, .60, .42, .36, .28, .06, 0]; R.append(izgara(Q, np.stack([px('yan', u, np.full(len(u), q)) for q in v], 1), True, ad='taban'))
    A = Q[:, -1]; F, U = [], []; xm = np.abs(A[:, 0]).max()
    for i in range(1, n - 1 + 0):
        a, b = i, (len(A) - i) % len(A); c, d = i - 1, (len(A) - i + 1) % len(A)
        for f in ((c, a, b), (c, b, d)):
            if len(set(f)) == 3: F.append(f); U.append([px('alt', A[q, 1] / L, .5 + A[q, 0] / xm * .48) for q in f])
    if n >= 2: f = (n - 2, n - 1, n); F.append(f); U.append([px('alt', A[q, 1] / L, .5 + A[q, 0] / xm * .48) for q in f])
    R.append(Parca(A, F, U, ad='alt'))
    # dil: bağcık panelinin altından ağzın üstüne çıkan yastık
    tl = np.linspace(.70, K.tD + .012, 5); D = []
    for t in tl: a, b, c = K.kesit(t, .36), K.kesit(t, .5), K.kesit(t, .64); D.append([a, (a + b) / 2 + [0, 0, .004], b + [0, 0, .003], (b + c) / 2 + [0, 0, .004], c])
    a, b, c = K.kesit(K.tD + .012, .36), K.kesit(K.tD + .012, .5), K.kesit(K.tD + .012, .64)
    for y, z_, w in ((-.007, .012, 1.05), (-.013, .024, 1.08), (-.015, .029, .98)): D.append([np.array((q[0] * w, b[1] + y + abs(q[0]) * -.18, b[2] + z_ - abs(q[0]) * .34)) for q in (a, (a + b) / 2, b, (b + c) / 2, c)])
    D.append([d + np.array((0, -.006, -.010)) for d in D[-1]]); D.append([d + np.array((0, .000, -.030)) for d in D[-1]]); D = np.array(D); R.append(izgara(D, np.stack([px('dil', np.linspace(0, 1, len(D)), np.full(len(D), q)) for q in np.linspace(0, 1, 5)], 1), ad='dil'))
    # bağcık: panelden panele yuvarlakça bant, çapraz
    ad_t = np.linspace(.700, K.tD + .035, bag)
    def nokta(t, k, h): p = K.kesit(t, k); q = K.kesit(t, k + .004); r = K.kesit(min(.99, t + .01), k); nn = np.cross(r - p, q - p); nn *= np.sign(nn[2]) or 1; nn /= np.linalg.norm(nn); return p + nn * h, nn
    for i, t in enumerate(ad_t):
        for sg in ((1,) if i == 0 else (1, -1)):
            t2 = t if i == 0 else t + (ad_t[0] - ad_t[1]) * .82; P = []; N = []
            for q in np.linspace(0, 1, 7): k = .335 + .33 * (q if sg > 0 else 1 - q); p, nn = nokta(t2 + (t - t2) * q, k, .0040 + (.0018 if sg > 0 else 0) * math.sin(math.pi * q) - .0052 * (abs(2 * q - 1) > .99)); P.append(p); N.append(nn)
            P, N = np.array(P), np.array(N); e = np.gradient(P, axis=0); e /= np.linalg.norm(e, axis=1, keepdims=True); b = np.cross(N, e); G = np.stack([P - b * .0034 - N * .0014, P - b * .0022 + N * .0012, P + b * .0022 + N * .0012, P + b * .0034 - N * .0014], 1); R.append(izgara(G, np.stack([px('bag', np.linspace(0, 1, 7), np.full(7, q)) for q in (0, .33, .67, 1)], 1), ad='bag'))
    # fiyonk
    p, nn = nokta(K.tD + .02, .5, .0085)
    for sg in (-1, 1):
        for yol in ([(0, 0, 0), (.012, -.008, .006), (.026, -.007, .003), (.031, .002, -.003), (.022, .009, -.002), (.008, .005, .001)], [(0, 0, 0), (.008, .010, .001), (.018, .022, -.006), (.022, .032, -.013)]):
            P = np.array([p + np.array((sg * x, y, z)) for x, y, z in yol]); q_ = np.linspace(0, len(P) - 1, 12 if len(P) > 4 else 7); P = np.stack([CubicSpline(np.arange(len(P)), P[:, a_])(q_) for a_ in range(3)], 1); e = np.gradient(P, axis=0); e /= np.linalg.norm(e, axis=1, keepdims=True); b = np.cross(np.tile(nn, (len(P), 1)), e); b /= np.linalg.norm(b, axis=1, keepdims=True); k_ = np.cross(e, b); w = .0024; G = np.stack([P + b * w, P + k_ * w * .8, P - b * w, P - k_ * w * .8], 1); G = np.concatenate([G, G[:, :1]], 1); R.append(izgara(G, np.stack([px('bag', np.linspace(0, 1, len(P)), np.full(len(P), q)) for q in (0, .25, .5, .75, 1)], 1), ad='bag'))
    c = p + nn * .001; e1, e2 = np.array((1., 0, 0)), np.cross(nn, (1., 0, 0)); G = np.array([[c + (e1 * math.cos(a) * r1 + e2 * math.sin(a) * r1 * .8) + nn * h for r1, h in ((.0048, -.001), (.0042, .0026), (0, .0036))] for a in np.arange(8) * math.pi / 4]); R.append(izgara(G, np.stack([px('bag', np.linspace(0, .2, 9), np.full(9, q)) for q in (0, .5, 1)], 1), True, ad='bag'))
    for r in R: disari(r, np.array([0, .45 * L, .045]))
    return R


def normaller(V, F, pr, ad, keskin=('sert',)):
    """köşe normali: aynı yerdeki köşeler (dikiş) ortak normal alır; sert parça yüz yüz"""
    k = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); N = np.zeros((len(F), 3, 3)); es = {}; an = np.round(V / 2e-5).astype(np.int64)
    top = {}
    for f, t in enumerate(F):
        for c in t: top.setdefault((ad[pr[f]], *an[c]), []).append(f)
    for f, t in enumerate(F):   # iki yüzlü ince parçada (püskül, kuşak ucu) öbür yüz katılmaz: normaller birbirini götürüyordu (r289, siyah püskül)
        for j, c in enumerate(t):
            if ad[pr[f]] in keskin: N[f, j] = k[f]; continue
            y = k[top[(ad[pr[f]], *an[c])]]; N[f, j] = y[(y @ k[f]) > -.25 * np.linalg.norm(y, axis=1) * np.linalg.norm(k[f])].sum(0)
    return N / np.linalg.norm(N, axis=2, keepdims=True).clip(1e-12)


def disari(r, m):
    """parçanın yüzleri dışa baksın"""
    c = r.V[r.F]; n = np.cross(c[:, 1] - c[:, 0], c[:, 2] - c[:, 0]); g = c.mean(1); mer = r.V.mean(0) if r.ad == 'bag' else np.array([0, 0, .05]) + np.stack([0 * g[:, 0], g[:, 1] * .9 + .1 * m[1], 0 * g[:, 0]], 1)
    if r.ad in ('bag', 'dil'): s = (n[:, 2] * np.abs(n[:, 2])).sum()
    elif r.ad == 'alt': s = -n[:, 2].sum()
    elif r.ad == 'ic': s = n[len(n) // 4 * 0:, 2].clip(None, None)[: len(n)].sum()
    else: s = (n * (g - mer)).sum()
    if s < 0: r.F = r.F[:, ::-1]; r.U = r.U[:, ::-1]


def iki_ayak(R, B, L=.306, yuk=1., en=1.):
    """yerel ayakkabı → iki ayak (metre, dinlenme duruşu), ağırlık foot/ball. Sol = sağın aynası"""
    f, b = np.array(B.k['foot_r']), np.array([float(x) for x in B.d['j_ball_r']]) if 'j_ball_r' in B.d.files else None; tb = np.mean([B.d[f'j_toe{t}-1.R____head'] for t in range(1, 6)], 0).astype(float); d = tb[:2] - f[:2]; e = d / np.linalg.norm(d); z0 = -.0238; topuk = tb[:2] - e * L * .745; yan = np.array([e[1], -e[0]]); O = []
    for r in R:
        x, y, z = r.V[:, 0] * en, r.V[:, 1], r.V[:, 2] * yuk; V = np.stack([topuk[0] + e[0] * y + yan[0] * x, topuk[1] + e[1] * y + yan[1] * x, z0 + z], 1); w = yum(-.022, .022, (V[:, 0] - tb[0]) * e[0] + (V[:, 1] - tb[1]) * e[1])
        for sg, k in ((1, 'r'), (-1, 'l')):
            p = Parca(V * [sg, 1, 1], r.F if sg > 0 else r.F[:, ::-1], r.U if sg > 0 else r.U[:, ::-1], ad=r.ad); W = np.zeros((len(V), len(B.g))); W[:, B.g.index('foot_' + k)] = 1 - w; W[:, B.g.index('ball_' + k)] = w; p.W = W; O.append(p)
    return O


def corap(B, ust=.205, n=24):
    """fitilli çorap: baldırdan ayakkabının içine; gövdenin yüzeyinden 2 mm dışarıda, üstte kalın lastik"""
    from mathutils import Vector
    O = []; zs = [ust, ust, ust - .004, ust - .026, ust - .030, .150, .125, .100, .078, .055]; pay = [-.0015, .0044, .0054, .0052, .0042, .0040, .0036, .0030, .002, .002]; v = [1, .97, .94, .72, .68, .50, .36, .22, .10, 0]
    for sg, k in ((1, 'r'), (-1, 'l')):
        a, c = np.array(B.k['foot_' + k]), np.array(B.k['calf_' + k]); G = np.zeros((n, len(zs), 3)); W = np.zeros((n * len(zs), len(B.g)))
        for j, (z, p) in enumerate(zip(zs, pay)):
            q = max(0., (z - a[2]) / (c[2] - a[2])); m = np.array([a[0] + (c[0] - a[0]) * q, a[1] + (c[1] - a[1]) * q - .004, z])
            for i in range(n):
                t = 2 * math.pi * i / n; y = Vector((math.sin(t), math.cos(t), 0)); h = B.bvh.ray_cast(Vector(m), y, .12); r = h[3] if h[0] is not None else .035; r = min(r, .052 if z > .13 else .046 if z > .09 else .036); G[i, j] = m + np.array(y) * (r + p); f = yum(.075, .135, z); W[i * len(zs) + j, B.g.index('calf_' + k)] = f; W[i * len(zs) + j, B.g.index('foot_' + k)] = 1 - f
        for _ in range(2): G = (np.roll(G, 1, 0) + 2 * G + np.roll(G, -1, 0)) / 4
        r = izgara(G, np.stack([px('dis', np.linspace(0, 1, n + 1), np.full(n + 1, x)) for x in v], 1), True, ad='corap'); c_ = r.V[r.F]; nn = np.cross(c_[:, 1] - c_[:, 0], c_[:, 2] - c_[:, 0]); g = c_.mean(1) - np.array([a[0], a[1], 0])
        if (nn[:, :2] * g[:, :2]).sum() < 0: r.F = r.F[:, ::-1]; r.U = r.U[:, ::-1]
        g_ = agirlik(B, r.V, r.F, 1); j_ = yum(.10, .16, r.V[:, 2])[:, None]; r.W = W * (1 - j_) + g_ * j_; O.append(r)   # üst yarısı baldırın kendi ağırlığıyla oynar: deri çoraptan çıkmaz
    return O


AYK = dict(kulup=dict(alcak=.74, taban=.88, bag=6), lav=dict(alcak=.86, taban=1.35, sivri=.8, dis=.0045, bag=5), altin=dict(alcak=.86, taban=1.05, bilek=.030, bag=7),
           temel=dict(alcak=.76, taban=.95, bag=6), toprak=dict(alcak=.78, taban=.92, bag=6), gece=dict(alcak=.80, taban=1.20, bag=6), bogaz=dict(alcak=.70, taban=.85, bag=5), retro=dict(alcak=.86, taban=1.25, bilek=.026, bag=7), buz=dict(alcak=.86, taban=1.25, sivri=1., dis=.0035, bag=6), tur=dict(alcak=.84, taban=1.05, bilek=.018, bag=7))


def takim(ad, B, L, yuk):
    a = dict(AYK.get(ad, {})); bag, dis = a.pop('bag', 6), a.pop('dis', 0.); return iki_ayak(kur(Kalip(L=L, **a), bag, dis), B, L, yuk) + corap(B)
