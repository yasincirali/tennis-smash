"""Tenis raketi (2026-12-24, yasin: "oyuncuları ve skinleri blenderla üret"): eski raket yuvarlak borulardan kuruluydu. Yenisi gerçek
raket kesitinde: yassı kiriş çerçeve (tepede koruyucu bant, tel oluğu), kavisli boğaz, sekizgen sap, sarma tutuş bandı, dip topuzu.
Ölçüler eskisiyle aynı (sap ekseni z, yüz normali y, baş merkezi .52, yarı eksenler .13 ve .165 m): el, temas ve içten geçme değişmez.
Parça adları aynı: tutus, bogaz, cerceve (Dükkan'ın raket skinleri rengi buradan boyar). Çıktı Resources/karakter/raket.bytes + raket_doku.png;
Game/SporcuView.RaketKur okur. Tasarım bize ait, marka işareti yok.
    python3 raket_agi.py <çıktı dizini>"""
import math, struct, sys, os
import numpy as np


def _kesit(k, e, y, us=3.2):
    """yuvarlatılmış yassı kesit: k köşe, yarı en e (düzlem içi), yarı kalınlık y"""
    o = []
    for i in range(k):
        t = (i + .5) * 2 * math.pi / k; c, s = math.cos(t), math.sin(t); o.append((math.copysign(abs(c) ** (2 / us), c) * e, math.copysign(abs(s) ** (2 / us), s) * y))
    return o


def loft(yol, en, kal, k, kapali, uv):
    """yol: Nx3 (y=0 düzleminde), her noktada kesit. uv = (u0,u1,v0,v1). Döner (V, N, UV, F)"""
    P = np.array(yol, float); n = len(P); V, U, F = [], [], []; boy = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(np.concatenate([P, P[:1]]) if kapali else P, axis=0), axis=1))]); u0, u1, v0, v1 = uv
    m = n + 1 if kapali else n
    for i in range(m):
        a, b = (P[(i - 1) % n], P[(i + 1) % n]) if kapali else (P[max(0, i - 1)], P[min(n - 1, i + 1)]); d = b - a; d /= np.linalg.norm(d); yan = np.array((d[2], 0, -d[0]))
        for j in range(k + 1):
            r, y = _kesit(k, en[i % n], kal[i % n])[j % k]; V.append(P[i % n] + yan * r + np.array((0, y, 0))); U.append((u0 + (u1 - u0) * boy[i] / boy[-1], v0 + (v1 - v0) * j / k))
    for i in range(m - 1):
        for j in range(k):
            a, b, c, d = i * (k + 1) + j, i * (k + 1) + j + 1, (i + 1) * (k + 1) + j + 1, (i + 1) * (k + 1) + j; F += [(a, b, c), (a, c, d)]
    V, U, F = np.array(V), np.array(U), np.array(F)
    # yön: normaller dışarı
    mr = np.array([P[min(int(q // (k + 1)) % n, n - 1)] for q in F[:, 0]]); N = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]])
    if ((V[F].mean(1) - mr) * N).sum() < 0: F = F[:, ::-1]
    return V, U, F


def _birlestir(l):
    V, U, F, t = [], [], [], 0
    for v, u, f in l: V.append(v); U.append(u); F.append(f + t); t += len(v)
    return np.concatenate(V), np.concatenate(U), np.concatenate(F)


def _normal(V, F, esik=50):
    """aynı konumdaki köşeler ortak normal alır (dikişte çizgi olmaz)"""
    k = {}; idx = np.array([k.setdefault(tuple(np.round(v, 5)), len(k)) for v in V]); fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); N = np.zeros((len(k), 3))
    for j in range(3): np.add.at(N, idx[F[:, j]], fn)
    N /= np.linalg.norm(N, axis=1, keepdims=True).clip(1e-12); return N[idx]


def parcalar():
    a, b, m = .132, .166, .52; n = 60; t = np.arange(n) * 2 * math.pi / n - math.pi / 2; s = np.sin(t)
    hoop = np.stack([np.cos(t) * a * (1 + .035 * s), 0 * t, m + s * b], -1)
    alt = (1 - s) / 2                                               # 1 = boğaz tarafı
    cer = loft(hoop, .0068 + .0008 * alt, .0100 + .0022 * alt, 12, True, (0, 1, .52, .98))
    # boğaz: saptan çerçeveye kavisli iki kol + aralarında köprü yok (alt çember köprüdür)
    kol = []
    for y in (-1, 1):
        q = np.linspace(0, 1, 16); p0, p1, p2, p3 = np.array((.0065 * y, .175)), np.array((.0095 * y, .262)), np.array((.060 * y, .300)), np.array((.1045 * y, .416))
        B = ((1 - q)[:, None] ** 3) * p0 + 3 * ((1 - q)[:, None] ** 2) * q[:, None] * p1 + 3 * (1 - q)[:, None] * (q[:, None] ** 2) * p2 + (q[:, None] ** 3) * p3
        kol.append(loft(np.stack([B[:, 0], 0 * q, B[:, 1]], -1), .0070 + 0 * q, .0125 - .0012 * q, 10, False, (.02, .98, .28, .48)))
    mil = loft([(0, 0, .098), (0, 0, .135), (0, 0, .185), (0, 0, .200)], np.array([.0135, .0135, .0135, .011]), np.array([.0118, .0120, .0125, .0122]), 12, False, (.02, .30, .28, .48))
    bog = _birlestir(kol + [mil])
    # sap: sekizgen, sarma bandının eğik oluğu gerçek (doku() ile aynı yer: f), dip topuzu ve üst lastik halka
    z = [-.1005, -.100, -.094, -.080, .086, .0885, .1005, .1015]; e = [.004, .0190, .0192, .0162, .0156, .0172, .0168, .0120]; k = [.003, .0168, .0170, .0142, .0138, .0152, .0148, .0110]
    zz = np.unique(np.concatenate([z, np.linspace(-.080, .086, 58)])); tut = loft([(0, 0, x) for x in zz], np.interp(zz, z, e), np.interp(zz, z, k), 16, False, (.02, .98, .02, .24))
    V, U, F = tut; f = np.mod(U[:, 0] * 9.5 + (U[:, 1] - .02) / .22, 1.); ic = (V[:, 2] > -.078) & (V[:, 2] < .085); V[:, :2] *= (1 - np.where(ic, .055 * np.exp(-(np.minimum(f, 1 - f) / .13) ** 2), 0))[:, None]
    # titreşim önleyici: alt tellerin arasında küçük yuvarlak lastik (koruyucu bandın koyu rengi)
    w = np.linspace(0, 2 * math.pi, 13)[:-1]; so = loft([(0, 0, x) for x in (.3735, .3740, .3765, .3835, .3860, .3865)], np.array([.001, .0052, .0068, .0068, .0052, .001]), np.array([.001, .0040, .0055, .0055, .0040, .001]), 10, False, (.46, .54, .72, .78))
    cer = _birlestir([cer, so])
    return {'tutus': tut, 'bogaz': bog, 'cerceve': cer}


def doku(N=512):
    """gri çarpan (1 = skin rengi). v şeritleri: alt sap, orta boğaz, üst çerçeve"""
    H = N // 2; v, u = np.meshgrid((np.arange(H) + .5) / H, (np.arange(N) + .5) / N, indexing='ij'); g = np.full_like(u, .93)
    y = lambda a, b, x, k=.004: 1 / (1 + np.exp(-(x - a) / k)) * (1 - 1 / (1 + np.exp(-(x - b) / k)))
    # çerçeve: iç yüzde tel oluğu, tepede koruyucu bant, iki yanda ince vurgu
    c = v > .51; w = (v - .52) / .46; tepe = np.abs(u - .5) < .20
    ic = np.minimum(np.abs(w - .0), np.abs(w - 1.)); dis = np.abs(w - .5)
    g = np.where(c & (dis < .13) & tepe, .30, g); g = np.where(c & (dis < .15) & (dis > .13) & (np.abs(u - .5) < .21), .62, g)
    g = np.where(c & (np.minimum(dis, ic) < .035) & ~(tepe & (dis < .13)), .60, g); delik = (np.sin(u * 2 * np.pi * 36) > .75) & (np.minimum(dis, ic) < .03); g = np.where(c & delik, .22, g)
    for m in (.13, .87): g = np.where(c & (np.abs(u - m) < .012), .55, g); g = np.where(c & (np.abs(u - m - (.022 if m < .5 else -.022)) < .003), .55, g)
    # boğaz: kenar çizgileri
    b = (v > .27) & (v < .49); g = np.where(b & (np.abs(u - .30) < .006), .60, g); g = np.where(b & (np.abs(u - .33) < .003), .60, g); g = np.where(b, g - .06 * np.sin((v - .28) / .20 * 4 * np.pi) ** 2, g)
    # sap: sarma bandı (eğik dikişler), dip topuzu, üst lastik halka
    s = v < .26; f = np.mod(u * 9.5 + (v - .02) / .22, 1.); g = np.where(s, .97 - .34 * np.exp(-(np.minimum(f, 1 - f) / .045) ** 2) - .06 * f, g); r = np.random.default_rng(5); g = np.where(s, g - .05 * (r.random(g.shape) > .72), g)
    g = np.where(s & (u < .125), .86, g); g = np.where(s & (u > .915), .42, g)
    return np.clip(g, 0, 1)


def yaz(dizin):
    import kumas as K
    from oyuna import uzak   # bpy ister (venv)
    P = parcalar(); b = struct.pack('<i', len(P)); top = uz_ = 0
    for ad, (V, U, F) in P.items():
        N = _normal(V, F); a = ad.encode(); b += struct.pack('<i', len(a)) + a + struct.pack('<ii', len(V), F.size) + np.concatenate([V, N, U], 1).astype('<f4').tobytes() + F.astype('<i4').tobytes(); top += len(F)
        for e in (.002, .25), (.004, .10): Z = uzak(V.astype(float), F, *e); uz_ += len(Z); b += struct.pack('<i', Z.size) + Z.astype('<i4').tobytes()   # sonda menü ve maç düzeyinin sade üçgenleri
    open(os.path.join(dizin, 'raket.bytes'), 'wb').write(b); K.png(os.path.join(dizin, 'raket_doku.png'), doku()); print('raket:', top, 'üçgen, maçta', uz_, {k: len(x[2]) for k, x in P.items()}, len(b), 'bayt')


if __name__ == '__main__':
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); yaz(sys.argv[-1])
