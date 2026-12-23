"""Tenis ayakkabısı (2026-12-24, yasin: "oyuncuları ve skinleri blenderla üret"): eski ayakkabı 13,5 cm enli, düz yüzlü bir bloktu. Yenisi gerçek
kort ayakkabısı oranında: burun korumalı, bağcıklı, dilli, topuğu yükselen, orta tabanı oluklu. Tasarım bize ait; marka işareti ve şerit yok.
Yuva 0 = saya (Dükkan boyar), yuva 1 = gövde atlası (taban, bağcık, astar): eskisiyle aynı sözleşme. Sayanın dikiş, panel ve file dokusu
ikinci açılımda (t boyunca, kesit çevresinde) hesapla çizilir; iki gövde ve iki ayak aynı dokuyu paylaşır.
Uzunluklar metre; kumas.M ile model birimine çevrilir."""
import math, os
import numpy as np

T = np.array([0, .03, .10, .20, .32, .44, .55, .68, .80, .90, .97, 1.])
DIS = np.array([.0, .026, .0405, .0440, .0435, .0440, .0490, .0530, .0495, .0375, .0195, .0])      # dış kenar
IC = np.array([.0, .026, .0400, .0430, .0405, .0395, .0430, .0495, .0510, .0440, .0290, .0])       # iç kenar (başparmak)
UST = np.array([.112, .117, .118, .117, .119, .118, .098, .074, .058, .0465, .034, .020])               # sayanın tepesi (tabanın üstünden)
YAKA = np.array([.101, .100, .096, .093, .096, .108, .098, .074, .058, .0465, .034, .020])              # ağzın kenarı
TABAN = np.array([.030, .031, .031, .030, .029, .027, .025, .0235, .023, .024, .027, .030])              # taban kalınlığı (burun hafif kalkar)
tD = .44                                                                                                  # dilin başladığı yer
BEYAZ, KREM, LIME = (.0625, .1875), (.1875, .1875), (.3125, .1875)


def _i(t, y): return float(np.interp(t, T, y))


def _yum(a, b, x):
    x = np.clip((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x)


def kesit(t, s, L):
    """saya yüzeyi: t boy (0 topuk, 1 burun), s 0..1 (iç kenar → dış kenar). Döner (yan, boy, yükseklik)"""
    d, i, h, z0 = _i(t, DIS) * .95, _i(t, IC) * .95, _i(t, UST), _i(t, TABAN) - .004
    n = 2.7 - .5 * _yum(.4, .75, t); th = s * math.pi
    if t < tD:
        r = min(1., _i(t, YAKA) / h); c = math.asin(min(1., r ** (n / 2))) if r < 1 else math.pi / 2
        th = s * 2 * c if s < .5 else math.pi - (1 - s) * 2 * c
    a, b = math.cos(th), math.sin(th); x = -math.copysign(abs(a) ** (2 / n), a); z = abs(b) ** (2 / n) * h
    # sayanın altı hafif içeride, karnı dolgun
    x *= 1 + .03 * math.sin(min(1, z / .05) * math.pi)
    return (x * (i if x < 0 else d), t * L, z0 + z)


def desen(px=512, py=256):
    """sayanın dokusu: (gri çarpan .5 = etkisiz, normal). Sütun t, satır s."""
    t, s = np.meshgrid((np.arange(px) + .5) / px, (np.arange(py) + .5) / py); a = np.abs(s - .5) * 2   # a: 0 üst orta … 1 taban kenarı
    yuk = np.zeros_like(t); g = np.full_like(t, .455); dik = np.zeros_like(t)
    file = .5 + .5 * np.sin(t * 300) * np.sin(s * 2 * np.pi * 34); g -= .045 * _yum(.55, .95, file); yuk -= .25 * _yum(.55, .95, file)   # nefes alan file
    def panel(uz, kal=1., renk=.525, k=.010):   # uz: panelin işaretli uzaklığı (içerisi +)
        nonlocal yuk, g, dik
        m = _yum(-k * .3, k * .3, uz); yuk = yuk * (1 - m) + kal * m; g = g * (1 - m) + renk * m
        g -= .10 * np.exp(-((uz + k * .35) / (k * .45)) ** 2)   # panel kenarının gölgesi
        kes = (np.sin((t * 1.9 + s) * 420) > -.35); d = np.exp(-((uz - k * 1.25) / (k * .26)) ** 2); g += np.where(kes, .10, -.07) * d; dik = np.maximum(dik, d)
    panel(a - (.74 - .10 * np.sin(t * math.pi) + .10 * _yum(.6, .9, t)))                                   # taban çevresi
    panel(np.minimum(t - (.865 + .05 * a ** 2 * 0), 1.2 - a), 1.3)                                          # burun koruması
    panel(np.minimum(.215 - .10 * (a - .5) - t, 2.), 1.2)                                                   # topuk kapağı
    ey = np.where(t > .40, np.minimum(np.minimum(.52 - a, a - .17), np.minimum(t - .415, .765 - t - .05 * a)), -1.); panel(ey, 1.5, .54)   # bağcık paneli
    dil = (a < .17) & (t > .42) & (t < .73); yuk = np.where(dil, -.9, yuk); g = np.where(dil, .40, g)
    for k in range(5):                                                                                      # kuşgözleri
        r = np.hypot((t - (.462 + k * .058)) * 2.0, (a - .30) * .55); m = 1 - _yum(.011, .017, r); g = g * (1 - m) + .16 * m; yuk -= m * 1.2
    for k in range(9):                                                                                      # yanda havalandırma delikleri
        for j in range(3):
            r = np.hypot((t - (.27 + k * .016 + j * .008)) * 2.0, (a - (.40 + j * .055)) * .55) if k < 8 else np.full_like(t, 1.); m = 1 - _yum(.0035, .0065, r); g = g * (1 - m * .55)
    g -= .06 * _yum(.80, 1., a)                                                                             # tabana inen gölge
    dy, dx = np.gradient(yuk); kn = 1.1; n = np.stack([-dx * kn, -dy * kn, np.ones_like(yuk)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True)
    return np.clip(g, 0, 1), n * .5 + .5


def ag(L, topuk, eksen, en=1., yuk=1.):
    """Tek ayakkabı: V (metre, dünya), F, M (yuva), UV0 (atlas), UV1 (doku). topuk: tabandaki topuk noktası; eksen: birim boy yönü (x, y)."""
    V, F, MI, U0, U1 = [], [], [], [], []
    ts = [0, .03, .10, .20, .31, .40, .44, .52, .60, .69, .78, .86, .93, .98, 1.]; ss = [0, .10, .24, .38, .5, .62, .76, .90, 1.]
    ex, ey = eksen; yan = (ey, -ex)
    def P(p):
        x, y, z = p; x *= en; z *= yuk
        return (topuk[0] + ex * y + yan[0] * x, topuk[1] + ey * y + yan[1] * x, topuk[2] + z)
    def kose(p): V.append(P(p)); return len(V) - 1
    def yuz(ix, m, u0, u1=None): F.append(tuple(ix)); MI.append(m); U0.append([u0] * len(ix)); U1.append(u1 or [(.004, .5)] * len(ix))
    # saya
    G = {}
    for i, t in enumerate(ts):
        for j, s in enumerate(ss):
            if t < tD and s == .5:
                G[i, j, 0] = kose(kesit(t, .4999, L)); G[i, j, 1] = kose(kesit(t, .5001, L))
            else: G[i, j, 0] = G[i, j, 1] = kose(kesit(t, s, L))
    for i in range(len(ts) - 1):
        for j in range(len(ss) - 1):
            k = 1 if ss[j] == .5 else 0; k2 = 0
            q = [G[i, j, k], G[i + 1, j, k], G[i + 1, j + 1, k2], G[i, j + 1, k2]]; yuz(q[::-1], 0, BEYAZ, [(ts[a], ss[b]) for a, b in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))][::-1])
    # orta taban: üst oluk, dolgun yan, alt lastik (lime)
    def halka(f, z, tt=ts):
        o = []; n = len(tt)
        for i in range(n): o.append((_i(tt[i], DIS) * f, tt[i], z))
        for i in range(n - 1, -1, -1): o.append((-_i(tt[i], IC) * f, tt[i], z))
        return o
    tt = [0, .03, .10, .26, .44, .60, .74, .86, .94, .985, 1.]
    kat = [(.93, 1.0), (1.05, .90), (1.075, .52), (1.05, .30), (1.03, .28), (.99, 0.)]; R = []
    for f, zk in kat:
        R.append([kose((x, (t - .5) * L * (1 + (f - 1) * .55) + .5 * L, (_i(t, TABAN) * zk + (.010 * _yum(.86, 1., t) + .004 * (1 - _yum(0, .08, t))) * (1 - zk)))) for x, t, z in halka(f, zk, tt)])
    n = len(R[0])
    for k in range(len(R) - 1):
        for i in range(n):
            j = (i + 1) % n; yuz((R[k][i], R[k][j], R[k + 1][j], R[k + 1][i])[::-1], 1, LIME if k == len(R) - 2 else BEYAZ)
    m = len(tt)
    for i in range(m - 1): yuz((R[-1][i], R[-1][i + 1], R[-1][n - 2 - i], R[-1][n - 1 - i]), 1, LIME)
    # dil: ağzın önünde yukarı çıkan yastık
    a = [kesit(.455, s, L) for s in (.36, .5, .64)]; ar, on = [], []
    for (x, y, z) in a: ar.append((x * 1.1, y - .020, z + .016 - abs(x) * .25)); on.append((x * 1.05, y - .004, z + .0035))
    A = [kose((x * 1.02, y + .010, z - .004)) for x, y, z in a]; B = [kose(p) for p in on]; C = [kose(p) for p in ar]; D = [kose((x * .9, y - .010, z - .012)) for x, y, z in ar]
    for u, v in ((A, B), (B, C), (C, D)):
        for i in range(2): yuz((u[i], u[i + 1], v[i + 1], v[i])[::-1], 0, BEYAZ, [(.60, .5)] * 4)
    # bağcıklar: panelden panele beş yassı bant, sayaya yaslı düz yay; uçları kuşgözüne dalar (kenar tırtığı kalmasın), üstte fiyonk
    for k in range(5):
        t = .462 + k * .058; w = .0050; tt = max(t, tD + .001); sl, sr, so = kesit(tt, .33, L), kesit(tt, .67, L), kesit(tt, .5, L); ust, on, arka = [], [], []
        for q in np.linspace(0, 1, 5):
            x = sl[0] + (sr[0] - sl[0]) * q; b_ = 1 - (2 * q - 1) ** 2; taban_z = sl[2] + (sr[2] - sl[2]) * q; z = taban_z + (so[2] + .0042 - (sl[2] + sr[2]) / 2) * b_ ** .8 - .0022 * (1 - min(1, b_ * 4)); y = so[1]
            egim = (kesit(min(.98, tt + .02), .5, L)[2] - kesit(tt, .5, L)[2]) / (.02 * L)   # bant sayanın eğimine yatar
            ust.append((kose((x, y - w * .62, z - w * .62 * egim)), kose((x, y + w * .62, z + w * .62 * egim)))); on.append(kose((x, y + w, z + w * egim - .0034))); arka.append(kose((x, y - w, z - w * egim - .0034)))
        for i in range(4):
            yuz((ust[i][0], ust[i][1], ust[i + 1][1], ust[i + 1][0])[::-1], 1, KREM); yuz((ust[i][1], on[i], on[i + 1], ust[i + 1][1])[::-1], 1, KREM); yuz((arka[i], ust[i][0], ust[i + 1][0], arka[i + 1])[::-1], 1, KREM)
    # fiyonk: iki yassı ilmek ve düğüm
    x0, y0, z0_ = kesit(tD + .004, .5, L); z0_ += .0105
    for yn in (-1, 1):
        dis_ = [(0, 0, 0), (.010, -.0065, .0045), (.021, -.0060, .0040), (.026, .0010, -.0010), (.020, .0065, -.0010), (.009, .0050, .0010)]
        q = [kose((x0 + yn * a_, y0 + b_, z0_ + c_)) for a_, b_, c_ in dis_]; q = q if yn > 0 else q[::-1]; yuz(q, 1, KREM); yuz(q[::-1], 1, KREM)
    dg = [kose((x0 + a_, y0 + b_, z0_ + c_)) for a_, b_, c_ in ((-.0045, -.0045, .001), (.0045, -.0045, .001), (.0045, .0045, -.001), (-.0045, .0045, -.001), (0, 0, .0045))]
    for i in range(4): yuz((dg[i], dg[(i + 1) % 4], dg[4]), 1, KREM)
    # ağzın astarı: içe dönen dudak + koyu olmayan astar (çorap doldurur)
    ag_ = [G[i, 4, 0] for i in range(len(ts)) if ts[i] < tD] + [G[ts.index(.44), 4, 0]] + [G[i, 4, 1] for i in range(len(ts) - 1, -1, -1) if ts[i] < tD]
    ag_ = list(dict.fromkeys(ag_)); m_ = np.mean([V[i] for i in ag_], 0); ic = []
    for i in ag_:
        p = np.array(V[i]); d = m_ - p; d[2] = 0; d /= max(1e-6, np.linalg.norm(d)); V.append(tuple(p + d * .009 + np.array((0, 0, .0015)))); a_ = len(V) - 1; V.append(tuple(p + d * .013 - np.array((0, 0, .030)))); ic.append((a_, len(V) - 1))
    for i in range(len(ag_)):
        j = (i + 1) % len(ag_); yuz((ag_[i], ag_[j], ic[j][0], ic[i][0]), 0, BEYAZ, [(.12, .30)] * 4); yuz((ic[i][0], ic[j][0], ic[j][1], ic[i][1]), 1, KREM)
    return V, F, MI, U0, U1


def hucreler(eski, M):
    """Gövde atlasında taban (beyaz), bağcık (krem) ve alt lastik hücreleri: eski ayakkabının ağından okunur (iki gövdenin atlası farklı dizilidir)."""
    me = eski.data; uv = me.uv_layers.active.data; d = {}
    for p in me.polygons:
        if p.material_index != 1: continue
        u = tuple(round(sum(uv[l].uv[k] for l in p.loop_indices) / len(p.loop_indices), 3) for k in (0, 1)); d.setdefault(u, []).append((eski.matrix_world @ p.center).z / M)
    lime = max(d, key=lambda k: len(d[k])); o = sorted((k for k in d if k != lime), key=lambda k: np.mean(d[k])); return {BEYAZ: o[0], KREM: o[-1], LIME: lime}


def uret(out, kemik, boy=.306, en=1., hucre=None):
    """İki ayakkabı → npz (kumas.giydir okur). kemik: ad → metre konumu (foot_r, ball_r). Sol = sağın aynası."""
    import kumas as K
    h_ = hucre or {}; f, b = kemik['foot_r'], kemik['ball_r']; d = np.array([b[0] - f[0], b[1] - f[1]]); e = d / np.linalg.norm(d); z0 = -.0238
    # ball kemiği boyun .70'inde: taban kökü orada bükülür
    topuk = np.array([b[0], b[1]]) - e * boy * .745; V, F, MI, U0, U1 = ag(boy, (topuk[0], topuk[1], z0), e, en=en, yuk=boy / .300)
    es, tek, yer = {}, [], []
    for v in V:   # topuk ve burun dikişinde çakışan köşeler tek köşe olur
        k = tuple(np.round(v, 5)); yer.append(es.setdefault(k, len(tek))); tek += [v] if yer[-1] == len(tek) else []
    F = [tuple(yer[i] for i in q) for q in F]; V = np.array(tek); u = (V[:, 0] - b[0]) * e[0] + (V[:, 1] - b[1]) * e[1]; wb = _yum(-.022, .022, u) * 1.
    n = len(V); VL = V * np.array([-1, 1, 1]); W = np.zeros((2 * n, 4), np.float32); W[:n, 0] = 1 - wb; W[:n, 1] = wb; W[n:, 2] = 1 - wb; W[n:, 3] = wb
    FF, M2, A0, A1 = [], [], [], []
    for s_ in (0, 1):
        for q, m, a, c in zip(F, MI, U0, U1):
            q = [i + n * s_ for i in q]
            if s_: q, a, c = q[::-1], a[::-1], c[::-1]
            for k in range(1, len(q) - 1):   # üçgen
                t = [q[0], q[k], q[k + 1]]
                if len(set(t)) < 3: continue
                X = np.concatenate([V, VL])[t]
                if np.linalg.norm(np.cross(X[1] - X[0], X[2] - X[0])) < 1e-9: continue
                FF.append(t); M2.append(m); A0 += [h_.get(x, x) for x in (a[0], a[k], a[k + 1])]; A1 += [c[0], c[k], c[k + 1]]
    np.savez_compressed(out, ayakkabi_v=(np.concatenate([V, VL]) * K.M).astype(np.float32), ayakkabi_f=np.array(FF, np.int32), ayakkabi_uv=np.array(A1, np.float32), ayakkabi_uv0=np.array(A0, np.float32),
                        ayakkabi_m=np.array(M2, np.int32), ayakkabi_w=W, ayakkabi_g=np.array(['foot_r', 'ball_r', 'foot_l', 'ball_l'])); print('ayakkabı:', len(FF), 'üçgen (iki ayak)')
