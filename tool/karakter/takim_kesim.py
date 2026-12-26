"""Takımların kesimleri (kesim.py üstünde). Her üst giysi: yüksek kumaş + parçalar. Bütün biçimler bize ait."""
from kesim import *


def px(k, u, v): x, y, w, h = YER[k]; return np.stack([x + np.asarray(u, float) * w, y + np.asarray(v, float) * h], -1)


def yuzey_at(T, P, pay, yon=None):
    """noktaları yüzeyin pay kadar dışına alır (yalnız içeride ya da yakın olanı iter)"""
    P = np.array(P, float); s = P.shape; Q = P.reshape(-1, 3)
    for i, p in enumerate(Q):
        q, n, f, d = T.find_nearest(Vector(map(float, p)), .08)
        if q is None: continue
        g = (Vector(map(float, p)) - q).dot(n)
        if g < pay: Q[i] = p + np.array(n) * (pay - g)
    return Q.reshape(s)


def agac(o): return BVHTree.FromObject(o, bpy.context.evaluated_depsgraph_get())


def yaka_bilgi(B, o):
    """yaka halkası: önden başlar, oyuncunun sağından arkaya döner. Döner P (n×3), dışa yön R, boy"""
    H = max((h for h in halkalar(o) if h[:, 2].mean() > B.k['spine_03'].z + .15 and abs(h[:, 0].mean()) < .05), key=len); on = H[np.argmax(H[:, 1] - np.abs(H[:, 0]) * 2)]; return H, on


def polo_yaka(B, o, n=44, dik=.027, dus=.044, uc=.020, ara=.012):
    """Gerçek polo yakası: ense boyunca dik ayak, kıvrılıp dışa düşen yaprak, önde sivri iki uç. ara: önde iki uç arasındaki yarı açıklık (m)"""
    H, on = yaka_bilgi(B, o); P, L = ornekle(H, 240, on, (1, 0, 0)); P = yumusak_halka(P, 10); e = ara / L; u = np.linspace(e, 1 - e, n); d = np.linspace(0, 1, 241); S = np.concatenate([P, P[:1]]); C = np.stack([np.interp(u, d, S[:, k]) for k in range(3)], 1)
    tg = np.gradient(C, axis=0); tg /= np.linalg.norm(tg, axis=1, keepdims=True); m = P.mean(0); eks = np.array([0, -.18, 1.]); eks /= np.linalg.norm(eks)   # boyun ekseni biraz geride
    r = C - m; r -= (r @ eks)[:, None] * eks; r /= np.linalg.norm(r, axis=1, keepdims=True); k = np.minimum(u - e, 1 - e - u) / (1 - 2 * e); s = ss(.20, .0, k); D = dik * (1 - .30 * s); F_ = dus + uc * s ** 1.5; T = agac(o)
    # kesit: iç taban → iç üst → kat → dış yaprak → uç → yaprağın altı
    kes_ = [(-.0015, -.004, 0), (-.0045, .45, 0), (-.0030, .92, 0), (.0015, 1.06, 0), (.0070, .98, 0), (.0110, .98, .30), (.0165, .98, .68), (.0215, .98, 1.), (.0205, .98, 1.02), (.0140, .98, .66), (.0080, .90, .30)]
    G = np.zeros((n, len(kes_), 3)); yan = np.sign(.5 - u)[:, None] * tg   # uçlar öne, ortaya doğru uzanır
    for j, (a, h, f) in enumerate(kes_):
        z = np.where(f > 0, D * h - F_ * f, D * h) if abs(h) > .01 else np.full(n, h); G[:, j] = C + r * (a + (.006 * f * (1 - s)))[:, None] + eks * z[:, None] + yan * (.012 * s * f)[:, None]
    for j, pay in ((5, .005), (6, .0055), (7, .0055), (8, .0045), (9, .0022), (10, .0018)):   # yaprak omza yaslanır; itme kenar boyunca yumuşar
        for tur in range(4): x = yuzey_at(T, G[:, j], pay) - G[:, j]; x = np.maximum(np.linalg.norm(x, axis=1), 0)[:, None] * (x / np.linalg.norm(x, axis=1, keepdims=True).clip(1e-9)); y = np.pad(x, ((2, 2), (0, 0)), 'edge'); G[:, j] += x if tur == 3 else (y[:-4] + y[1:-3] + y[2:-2] + y[3:-1] + y[4:]) / 5 * 1.25
    # açılım: v kesit boyu; 0..1
    b = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(G, axis=1), axis=2).mean(0))]); b /= b[-1]; U = np.stack([px('yaka', u, np.full(n, x)) for x in b], 1); q = izgara(G, U, ad='yaka')
    # uçların kapağı
    for i in (0, n - 1):
        ix = [i * len(kes_) + j for j in (3, 4, 5, 6, 7, 8, 9, 10)]; F = [[ix[0], ix[k], ix[k + 1]] for k in range(1, len(ix) - 1)]; F = [f if i == 0 else f[::-1] for f in F]; UU = [[U[i, 6]] * 3 for f in F]; q.F = np.concatenate([q.F, F]); q.U = np.concatenate([q.U, UU])
    return yonla(q, G[:, 6] - G[:, 9], 6, len(kes_))


def yonla(q, dis, j, b):
    """ızgaranın yönü: j sütunundaki yüzlerin normali dis yönüne baksın"""
    s = 0
    for f in q.F:
        if all(k % b in (j, j + 1) for k in f): s += np.cross(q.V[f[1]] - q.V[f[0]], q.V[f[2]] - q.V[f[0]]) @ dis[min(f[0] // b, len(dis) - 1)]
    if s < 0: q.F = q.F[:, ::-1]; q.U = q.U[:, ::-1]
    return q


def pat(B, o, boy=.150, en=.030, kal=.0028, dugme=3, n=12, dug=True):
    """ön pat ve düğmeler: kumaşın üstünde dikili şerit"""
    H, on = yaka_bilgi(B, o); T = agac(o); z = np.linspace(on[2] + .001, on[2] - boy, n); X = np.array([-en / 2 - .0006, -en / 2, -en / 2 + .0022, 0, en / 2 - .0022, en / 2, en / 2 + .0006]); K_ = np.array([-.0008, kal * .7, kal, kal, kal, kal * .7, -.0008]); G = np.zeros((len(z), 7, 3))
    for i, zz in enumerate(z):
        for j, x in enumerate(X):
            q, nn, f, d = T.ray_cast(Vector((x, .5, min(zz, on[2] - .004))), Vector((0, -1, 0))); G[i, j] = np.array(q) + np.array(nn) * K_[j]; G[i, j, 2] = zz if i == 0 else G[i, j, 2]
    G[-1] = G[-1] * 1.; v = np.linspace(1, 0, len(z)); U = np.stack([px('pat', np.full(len(z), (x - X[0]) / (X[-1] - X[0])), v) for x in X], 1); q = izgara(G, U, ad='pat'); q = yonla(q, np.tile([0, 1., 0], (len(z), 1)), 2, 7); alt = [(len(z) - 1) * 7 + j for j in range(7)]; R = [q]
    for k in range(dugme):
        zz = on[2] - .022 - k * (boy - .035) / max(1, dugme - 1) * .92; c, nn, f, d = T.ray_cast(Vector((0, .5, zz)), Vector((0, -1, 0))); c, nn = np.array(c), np.array(nn); R.append(dugme_(c + nn * kal, nn))
    return R


def dugme_(c, n, r=.0056, h=.0022, m=12):
    e1 = np.cross(n, [0, 0, 1.]); e1 /= np.linalg.norm(e1); e2 = np.cross(n, e1); a = np.arange(m) * 2 * math.pi / m; G = []; x, y, w, b = YER['dugme']; U = []
    for rr, hh, ur in ((r, 0, 1.), (r, h * .8, .92), (r * .82, h, .78), (r * .66, h * .72, .6), (0, h * .72, 0)):
        G.append(c + (np.cos(a)[:, None] * e1 + np.sin(a)[:, None] * e2) * rr + n * hh); t = np.append(a, 2 * math.pi); U.append(np.stack([x + w / 2 + np.cos(t) * ur * w * .48, y + b / 2 + np.sin(t) * ur * b * .48], 1))
    G = np.stack(G, 1); U = np.stack(U, 1); q = izgara(G, U, True, ad='dugme'); s = sum(np.cross(q.V[f[1]] - q.V[f[0]], q.V[f[2]] - q.V[f[0]]) @ n for f in q.F)
    if s < 0: q.F = q.F[:, ::-1]; q.U = q.U[:, ::-1]
    return q


def bantla(o, sec, gen=.022, kab=.0016):
    """kenar bandı: açık kenardan gen kadar içeri kumaş kab kadar kabarır (ribana, kıvrılmış ağız); yüksek ağda, pişince normalde görünür"""
    from scipy.spatial import cKDTree
    V, F = dizi(o); H = [h for h in halkalar(o) if sec(h)]
    if not H: return
    P = np.concatenate([ornekle(h, 600)[0] for h in H]); d, _ = cKDTree(P).query(V); N = nrm(V, F); k = ss(gen, gen - .0022, d) * kab; V = V + N * k[:, None]; o.data.vertices.foreach_set('co', V.ravel()); o.data.update()


kol_agzi = lambda P: abs(P[:, 0].mean()) > .15
etek_agzi = lambda B: (lambda P: abs(P[:, 0].mean()) < .1 and P[:, 2].mean() < B.k['spine_03'].z)


def kulup(B, A, n=2200):
    nk = B.k['neck_01']
    def yaka(P): return P[:, 2] - (nk.z - .008 - .60 * (P[:, 1] - nk.y) + 2.0 * P[:, 0] ** 2 - .030 * np.exp(-(P[:, 0] / .016) ** 2) * (P[:, 1] > nk.y))
    o = sakla('kulup_ust', lambda: ust_yuksek(B, A, yaka, kol=.46, etek=-.030, bol=(.006, .022, .013), kare=40, buyu=.04, kaba=5000, bending_stiffness=1.)); etek_duz(o, B); bantla(o, kol_agzi, .024, .0020); V, F = dusur(o, n); U, _ = forma_uv(V, F, B)
    R = [Parca(V, F, U, o, 'kumas')] + astar(V, F, derin=.030, sec=lambda P: not (P[:, 2].mean() > B.k['spine_03'].z + .15 and abs(P[:, 0].mean()) < .05)) + [polo_yaka(B, o)] + pat(B, o); return R


def on_kapak(B, o, sol=True):
    return None


def serit_yol(T, yol, en, kab, yer, u_boy=None, ters=False, n_en=5, ad='biye', pay=0., uclar=True):
    """yol: kumaş üstünde n×3 noktalar; yan: şeridin genişliği yüzeyde yola dik. Kenarı kumaşa iner, ortası kab kadar kabarık şerit (biye, klapa)."""
    yol = np.asarray(yol, float); n = len(yol); t = np.gradient(yol, axis=0); t /= np.linalg.norm(t, axis=1, keepdims=True).clip(1e-9); N = np.zeros_like(yol)
    for i, p in enumerate(yol): q, m, f, d = T.find_nearest(Vector(map(float, p))); yol[i] = np.array(q); N[i] = np.array(m)
    for _ in range(3): N[1:-1] = (N[:-2] + 2 * N[1:-1] + N[2:]) / 4
    N /= np.linalg.norm(N, axis=1, keepdims=True); yan = np.cross(N, t); w = np.linspace(-.5, .5, n_en); en = np.broadcast_to(np.asarray(en, float), (n,)); K_ = np.concatenate([[-.0010], np.full(n_en - 2, 1.), [-.0010]]); G = np.zeros((n, n_en, 3))
    for j, a in enumerate(w):
        P = yol + yan * (a * en)[:, None]
        for i, p in enumerate(P): q, m, f, d = T.find_nearest(Vector(map(float, p))); G[i, j] = np.array(q) + np.array(m) * (pay + (kab if 0 < j < n_en - 1 else -.0008))
    for tur in range(5):   # kenar yol boyunca akıcı: yumuşat, kumaşın altına inen noktayı geri çıkar
        G[1:-1] = (G[:-2] + 2 * G[1:-1] + G[2:]) / 4; G[:, 1:-1] = yuzey_at(T, G[:, 1:-1], pay + kab * .8)
    d = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(yol, axis=0), axis=1))]); d /= d[-1]; v = [0.] + [.04 + .92 * k / (n_en - 3) for k in range(n_en - 2)] + [1.]; U = np.stack([px(yer, d, np.full(n, b)) for b in v], 1); q = izgara(G, U, ad=ad); return yonla(q, N, n_en // 2 - 1, n_en)


def altin(B, A, n=2200):
    """Altın kuşak: sağ yan sola kapanan kruvaze üst, geniş altın klapa, belde kat kat altın kuşak, solda düğüm ve iki kısa uç; kol geniş ve kısa"""
    nk = B.k['neck_01']; bz = B.k['spine_01'].z + .035   # klapanın bittiği bel hizası
    def yaka(P):   # derin V: önde göğüs ortasına iner, arkada enseyi sarar
        v = nk.z - .010 - .60 * (P[:, 1] - nk.y) + 2.0 * P[:, 0] ** 2; on = ss(.0, .05, P[:, 1] - nk.y); V = nk.z - .175 + np.abs(P[:, 0]) * 2.35; return P[:, 2] - np.where(on > 0, v * (1 - on) + np.minimum(v, V) * on, v)
    o = sakla('altin_ust', lambda: ust_yuksek(B, A, yaka, kol=.40, etek=-.045, bol=(.007, .020, .014), kare=40, buyu=.028, kaba=5000, bending_stiffness=1.2)); etek_duz(o, B); T = agac(o); bantla(o, kol_agzi, .022, .0018); V, F = dusur(o, n); U, _ = forma_uv(V, F, B); R = [Parca(V, F, U, o, 'kumas')] + astar(V, F, derin=.030, sec=lambda P: not (P[:, 2].mean() > B.k['spine_03'].z + .10 and abs(P[:, 0].mean()) < .05))
    # klapa: yaka halkası boyunca kat; önde sağ klapa V ucundan sol bele çapraz iner (üstte), sol klapa altına girer
    H, on = yaka_bilgi(B, o); P, L = ornekle(H, 200, on, (1, 0, 0)); P = yumusak_halka(P, 8); cap = lambda a, b, m: np.linspace(a, b, m)[1:]
    son_l = np.array(T.find_nearest(Vector((-.105, .16, bz)))[0]); uc_ = P[0]; yol1 = np.concatenate([P[::-1][:0], P[1:], P[:1], cap(P[0], son_l, 16)])   # sağdan (0) arkaya dolanıp soldan ortaya gelir, sonra...
    yol1 = np.concatenate([P[100:0:-1], P[:1], cap(P[0], son_l, 16)]); yol2 = np.concatenate([P[100:], P[:1], cap(P[0], np.array([.016, uc_[1], uc_[2] - .024]), 4)])   # 1: enseden oyuncunun sağından inip sola geçer; 2: enseden soldan iner, altta biter
    def ince(y, m): d = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(y, axis=0), axis=1))]); u = np.linspace(0, d[-1], m); return np.stack([np.interp(u, d, y[:, k]) for k in range(3)], 1)
    def ic(y): return y
    for y, pay, m, yer in ((yol2, .0004, 26, 'pat2'), (yol1, .0030, 34, 'yaka')):
        y = ince(y, m); q = serit_yol(T, disari(T, y, .017, B), .040, .0034, yer, ad='yaka', pay=pay, n_en=6); R.append(q)
    R += kusak(B, o, bz - .040); return R


def disari(T, y, d, B):
    """yolu boyundan dışa d kadar kaydırır (şeridin iç kenarı yakanın kenarına otursun)"""
    t = np.gradient(y, axis=0); t /= np.linalg.norm(t, axis=1, keepdims=True); o = np.zeros_like(y); m = np.array([0, B.k['neck_01'].y, 0])
    for i, p in enumerate(y): n = np.array(T.find_nearest(Vector(map(float, p)))[1]); s = np.cross(n, t[i]); c = p - np.array([0, m[1], B.k['neck_01'].z + .03]); s = s if s @ c > 0 else -s; o[i] = p + s * d
    for _ in range(4): o[1:-1] = (o[:-2] + 2 * o[1:-1] + o[2:]) / 4
    return o


def kusak(B, o, z, yuks=.092, kat=4, m=56):
    """bele sarılı kuşak: üst üste kat kat kumaş, solda düğüm ve sarkan iki uç"""
    T = agac(o); th = np.linspace(0, 2 * np.pi, m + 1)[:-1]; my = -.012; pr = []; k = []
    for i in range(kat):
        a, b = i / kat, (i + 1) / kat; k += [(a + .02 / kat, .0042), (a + .30 / kat, .0088 + .0012 * i), (a + .75 / kat, .0092 + .0012 * i), (b - .02 / kat, .0062 + .0008 * i)]
    k = [(0, -.002)] + k + [(1, -.002)]; G = np.zeros((m, len(k), 3)); D = np.stack([np.sin(th), np.cos(th), 0 * th], 1); R0 = np.zeros((m, len(k)))
    for i, d in enumerate(D):
        for j, (v, h) in enumerate(k):
            zz = z + (v - .5) * yuks + .006 * np.sin(th[i] * 2 + v * 5) + .010 * np.cos(th[i]) * 0; q = T.ray_cast(Vector((0, my, zz)) + Vector(d) * .5, -Vector(d), .5); R0[i, j] = .5 - q[3]; G[i, j, 2] = zz
    R0 = R0.max(1, keepdims=True) * .30 + R0 * .70; R0 = sum(np.roll(R0, s, 0) for s in (-2, -1, 0, 1, 2)) / 5; h = np.array([x[1] for x in k]); r = R0 + h + .0015 * np.sin(th * 7)[:, None] * (h > .005); G[..., 0] = np.sin(th)[:, None] * r; G[..., 1] = np.cos(th)[:, None] * r + my
    v = np.array([x[0] for x in k]); U = np.stack([px('kusak', np.linspace(0, 1, m + 1), np.full(m + 1, a * .72)) for a in v], 1); q = izgara(G, U, True, ad='kusak'); q = yonla(q, D, 6, len(k)); R = [q]
    # düğüm: sol önde (oyuncunun solu, -x) yassı yumru ve iki uç
    a0 = -.62; d = np.array([np.sin(a0), np.cos(a0), 0]); i0 = int(round((a0 % (2 * np.pi)) / (2 * np.pi) * m)) % m; c = G[i0, 8] + d * .008; c[2] = z; e1 = np.array([np.cos(a0), -np.sin(a0), 0]); R.append(yumru(c, e1, np.array([0, 0, 1.]), d, .030, .036, .017))
    for s, boy, eg in ((-1, .150, -.10), (1, .125, .16)): R.append(uc_seridi(B, o, c - np.array([0, 0, .018]) + e1 * .008 * s, e1, d, boy, eg, s))
    return R


def yumru(c, ex, ey, ez, rx, ry, rz, a=12, b=6):
    """düğüm: kıvrımlı yassı küre"""
    G = np.zeros((a, b, 3)); U = np.zeros((a + 1, b, 2)); x, y, w, h = YER['kusak']
    for i in range(a):
        t = 2 * np.pi * i / a
        for j in range(b): p = min(np.pi / 2 - .02, np.pi / 2 * (1 - j / (b - 1)) * 1.15 - .15); k = 1 + .10 * np.cos(3 * t); G[i, j] = c + ex * np.cos(t) * np.cos(p) * rx * k + ey * np.sin(t) * np.cos(p) * ry * k + ez * np.sin(p) * rz
    for i in range(a + 1):
        for j in range(b): p = np.pi / 2 * (1 - j / (b - 1)); t = 2 * np.pi * i / a; U[i, j] = (x + w * .60 + np.cos(t) * np.cos(p) * 44, y + h * .87 + np.sin(t) * np.cos(p) * 14)   # kuşak şeridinin üstündeki boş yer: kuşağın dikişine binmez
    q = izgara(G, U, True, ad='dugum'); s = sum(np.cross(q.V[f[1]] - q.V[f[0]], q.V[f[2]] - q.V[f[0]]) @ (q.V[f].mean(0) - c + ez * rz) for f in q.F)
    if s < 0: q.F = q.F[:, ::-1]; q.U = q.U[:, ::-1]
    return q


def uc_seridi(B, o, c, ex, d, boy, eg, s, en=.040, n=8):
    """kuşağın sarkan ucu: üst giysinin ve şortun üstünde durur, uca doğru genişler"""
    T = agac(o); t = np.linspace(0, 1, n); X = np.array([-.5, -.48, -.17, .17, .48, .5]); G = np.zeros((n, 6, 3)); my = -.012
    for i, a in enumerate(t):
        m = c + np.array([0, 0, -boy * a]) + ex * (eg * boy * a) + ex * .006 * np.sin(a * 5 + s)
        for j, x in enumerate(X):
            p = m + ex * x * en * (.62 + .55 * a) + np.array([0, 0, -.012 * a * (x + .5) * s]); dd = np.array([p[0], p[1] - my, 0]); dd /= np.linalg.norm(dd); h = T.ray_cast(Vector((0, my, float(p[2]))) + Vector(dd) * .5, -Vector(dd), .5); r = (.5 - h[3]) if h[0] is not None else None
            if r is None: r = sonr
            r = min(r, sonr + .0025) if i else r
            sonr = r; k = .0125 if 0 < j < 5 else .0085; k += .0035 * np.cos(x * 9) * a; rr = r + k * (1 - .25 * a); G[i, j] = np.array([dd[0] * rr, my + dd[1] * rr, p[2]])
    U = np.stack([px('kusak', .10 + t * .16 + (0 if s < 0 else .20), np.full(n, .75 + .25 * (x + .5))) for x in X], 1); q = izgara(G, U, ad='sert2'); q = yonla(q, np.tile(d, (n, 1)), 2, 6); b = Parca(q.V - d * .003, q.F[:, ::-1], q.U[:, ::-1], ad='sert2'); q.V = np.concatenate([q.V, b.V]); q.F = np.concatenate([q.F, b.F + len(b.V)]); q.U = np.concatenate([q.U, b.U]); return q


def dik_yaka(B, o, boy=.040, n=44, on_v=.0, ac=.004, kalin=.0032, yer='yaka', dal=None):
    """dik yaka (huni): yaka halkasından yukarı, boynu sarar. on_v: önde alçalma, dal(u): üst kenarın ek yüksekliği"""
    H, on = yaka_bilgi(B, o); P, L = ornekle(H, n * 4, on, (1, 0, 0)); P = yumusak_halka(P, 30)[::4]; m = P.mean(0); eks = np.array([0, .10, 1.]); eks /= np.linalg.norm(eks); r = P - m; r -= (r @ eks)[:, None] * eks; r /= np.linalg.norm(r, axis=1, keepdims=True); u = np.linspace(0, 1, n + 1)[:-1]; k = np.minimum(u, 1 - u); D = boy - on_v * ss(.22, .0, k) + (dal(u) if dal else 0)
    ks = [(-.0020, -.012), (.0024, -.004), (.0030, .02), (.0022, .5), (.0016, .94), (.0002, 1.), (-kalin, .97), (-kalin - .0010, .5), (-kalin - .001, .0)]; G = np.stack([P + r * (a + ac * max(0, h) + (0 if h < .02 else -.006 * h))[..., None] * 1. + eks * (np.where(h > .02, D * h, h))[..., None] if False else P + r * (a + (ac - .006) * max(0., h) * (h > .02)) + eks * ((D * h) if h > .02 else np.full(n, h * 1.))[:, None] for a, h in ks], 1); G[:, 1] = yuzey_at(agac(o), G[:, 1], .0012)
    b = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(G, axis=1), axis=2).mean(0))]); b /= b[-1]; U = np.stack([px(yer, np.linspace(0, 1, n + 1), np.full(n + 1, x)) for x in b], 1); q = izgara(G, U, True, ad='yaka'); return yonla(q, r, 3, len(ks))


def plakalar(B, o, katlar, yuva, w):
    """omuz plakaları: omuz ekleminden dışa doğru yönlerle verilen köşeli taş parçaları; her biri sert, üst üste biner. katlar: [(kot, tepe, [(kol açısı°, öne açı°)...])]"""
    T, R = agac(o), []; Bb = B.bvh
    for sg, k in ((1, 'r'), (-1, 'l')):
        a, b = np.array(B.k['upperarm_' + k]), np.array(B.k['lowerarm_' + k]); d = (b - a) / np.linalg.norm(b - a); up = np.array([0, 0, 1.]) - d * d[2]; up /= np.linalg.norm(up); on = np.array([0, 1., 0]); on -= d * (on @ d); on -= up * (on @ up); on /= np.linalg.norm(on); m = a - d * .015 - up * .012
        for i, (kot, tepe, kose) in enumerate(katlar):
            def nk(e, f, h):   # e: kola doğru eğim (0 yukarı, 90 kol yönü, eksi boyna doğru), f: öne açı
                e, f = np.radians(e), np.radians(f); y = np.cos(e) * np.cos(f) * up + np.sin(e) * d + np.cos(e) * np.sin(f) * on; r = 0
                for t_ in (T, Bb):
                    q = t_.ray_cast(Vector(m) + Vector(y) * .22, -Vector(y), .22)
                    if q[0] is not None: r = max(r, .22 - q[3])
                return m + y * (r + h)
            n = len(kose); E = np.array(kose, float); c = E.mean(0); alt = np.array([nk(*(c + (x - c) * .97), -.014) for x in E]); ust = np.array([nk(*x, kot) for x in E]); ic = np.array([nk(*(c + (x - c) * .66), kot + tepe) for x in E]); mer = nk(*c, kot + tepe * 1.35); V, F, U = [], [], []; x0, y0, w0, h0 = YER['plaka']; x0 += (yuva + i) * w0 / 3; q0 = np.abs(E - c).max(0); uv = lambda x, s=1.: (x0 + w0 / 6 + (x[1] - c[1]) / q0[1] * w0 / 6 * .94 * s, y0 + h0 / 2 + (x[0] - c[0]) / q0[0] * h0 / 2 * .94 * s)
            def yuz(p, u):   # köşeli taş: her yüz kendi köşeleriyle (keskin kenar)
                t = np.array(p); nn = np.cross(t[1] - t[0], t[2] - t[0]); s = 1 if nn @ (t.mean(0) - m) > 0 or False else -1; o_ = [0, 1, 2] if s > 0 else [0, 2, 1]; F.append([len(V) + q for q in range(3)]); V.extend([p[q] for q in o_]); U.append([u[q] for q in o_])
            for j in range(n):
                l = (j + 1) % n; e, f = E[j], E[l]; si = c + (e - c) * .66; sj = c + (f - c) * .66
                yuz([ic[j], ic[l], mer], [uv(si), uv(sj), uv(c)]); yuz([ust[j], ust[l], ic[l]], [uv(e), uv(f), uv(sj)]); yuz([ust[j], ic[l], ic[j]], [uv(e), uv(sj), uv(si)]); yuz([alt[j], alt[l], ust[l]], [uv(e, 1.05), uv(f, 1.05), uv(f)]); yuz([alt[j], ust[l], ust[j]], [uv(e, 1.05), uv(f), uv(e)])
            p = Parca(V, F, U, ad='sert'); W = np.zeros((len(V), len(B.g))); W[:, B.g.index('clavicle_' + k)] = w[i]; W[:, B.g.index('upperarm_' + k)] = 1 - w[i]; p.W = W; R.append(p)
    return R


def testere(th, n, faz=0.): x = (th / (2 * np.pi) * n + faz) % 1; return np.abs(x - .5) * 2


def lav(B, A, n=2200):
    """Lav: kolsuz, boynu saran yaka, etek ucu alev gibi sivri kesik, omuzda üst üste binen volkan taşı plakalar"""
    nk = B.k['neck_01']; kal = B.k['thigh_r'].z; A2 = lambda: Alan(B, ((-.32, -.20, .86), (.32, .28, 1.66)), kolsuz=True)
    def yaka(P): return P[:, 2] - (nk.z + .004 - .50 * (P[:, 1] - nk.y) + 1.6 * P[:, 0] ** 2)
    def uc(P): th = np.arctan2(P[:, 0], P[:, 1]); return kal - .062 + .062 * testere(th, 9) ** 1.15 + .012 * np.sin(th * 4 + 1)
    o = sakla('lav_ust', lambda: ust_yuksek(B, A2(), yaka, kol=0, etek=uc, bol=(.005, .018, 0), kare=30, buyu=.030, kaba=6500, bending_stiffness=1.)); bantla(o, lambda P: abs(P[:, 0].mean()) > .12, .012, .0022); V, F = dusur(o, n, adim=.012); U, _ = forma_uv(V, F, B)
    R = [Parca(V, F, U, o, 'kumas')] + astar(V, F, derin=.030, sec=lambda P: not (P[:, 2].mean() > B.k['spine_03'].z + .15 and abs(P[:, 0].mean()) < .05)) + [dik_yaka(B, o, .040, on_v=.012)]
    return R + plakalar(B, o, [(.006, .007, [(34, 46), (58, 34), (71, 4), (60, -32), (36, -48), (28, 0)]), (.012, .008, [(2, 58), (30, 44), (50, 5), (32, -42), (2, -60), (-6, 0)]), (.018, .010, [(-46, 34), (-10, 46), (24, 26), (32, -4), (22, -34), (-12, -48), (-48, -30), (-40, 2)])], 0, (0., .12, .34))


# ---------------------------------------------------------------- öbür takımlar
yaka_disi = lambda B: (lambda P: not (P[:, 2].mean() > B.k['spine_03'].z + .10 and abs(P[:, 0].mean()) < .05))


def boyun(B, on=0., v=0., gen=2.0, eg=.60, us=0.):
    """yaka kesimi: on önde aşağı iniş (m), v V derinliği, gen yanlara açılma, eg öne eğim, us ek yükseklik"""
    nk = B.k['neck_01']
    def f(P):
        y = P[:, 1] - nk.y; o = ss(.0, .06, y); V = nk.z - .010 + us - eg * y + gen * P[:, 0] ** 2 - on * o * np.exp(-(P[:, 0] / .07) ** 2)
        if v: V = np.minimum(V, V * (1 - o) + (nk.z - v + np.abs(P[:, 0]) * 2.3) * o)
        return P[:, 2] - V
    return f


def govde_ust(ad, B, A, yaka, n=2200, kolbant=(.022, .0018), etekbant=None, adim=.015, **ay):
    ay.setdefault('kaba', 5000); ay.setdefault('bending_stiffness', 1.); ay.setdefault('kare', 40); ay.setdefault('buyu', .035); o = sakla(ad + '_ust', lambda: ust_yuksek(B, A, yaka, **ay)); callable(ay.get('etek')) or etek_duz(o, B); bantla(o, kol_agzi, *kolbant)
    if etekbant: bantla(o, etek_agzi(B), *etekbant)
    V, F = dusur(o, n, adim=adim); U, _ = forma_uv(V, F, B); return o, [Parca(V, F, U, o, 'kumas')] + astar(V, F, derin=.030, sec=yaka_disi(B))


def ribana_yaka(B, o, boy=.020): return dik_yaka(B, o, boy, ac=-.004, kalin=.0030)


def temel(B, A):
    """Düz tişört: bisiklet yaka ribana; bütün tek renkler ve tek parça formalar bu kesimle"""
    o, R = govde_ust('temel', B, A, boyun(B, .018), kol=.46, etek=-.030, bol=(.006, .022, .013), etekbant=(.020, .0012)); return R + [ribana_yaka(B, o)]


def yama(B, o, cx, cz, w, h, yer, u0, u1, kal=.0022, on=True, sivri=.012):
    """dikili parça (cep): kumaşa oturan kalın dikdörtgen, altı hafif sivri"""
    T = agac(o); y = 1 if on else -1; X = np.array([-.503, -.5, -.44, -.15, .15, .44, .5, .503]) * w; Z = np.array([.503, .5, .42, .1, -.2, -.44, -.5, -.503]) * h; G = np.zeros((8, 8, 3))
    for i, a in enumerate(Z):
        for j, b in enumerate(X): z = cz + a - sivri * (1 - abs(b) / w * 2) * (a < 0) * (-a / h * 2); q, n, f, d = T.ray_cast(Vector((cx + b, .5 * y, float(z))), Vector((0, -y, 0))); G[i, j] = np.array(q) + np.array(n) * (-.0008 if i in (0, 7) or j in (0, 7) else kal)
    U = np.stack([px(yer, np.full(8, u0) + (x / w + .5) * (u1 - u0), Z / h + .5) for x in X], 1); q = izgara(G, U, ad='pat'); return yonla(q, np.tile([0, 1. * y, 0], (8, 1)), 3, 8)


def toprak(B, A):
    """Toprak ustası: açık yakalı keten gömlek; geniş yatık yaka, boydan pat ve ahşap düğme, kıvrılmış kol, göğüs cebi"""
    o, R = govde_ust('toprak', B, A, boyun(B, v=.085), kol=.50, etek=-.035, bol=(.010, .030, .020), kolbant=(.036, .0042), etekbant=(.018, .0014), kaba=5600); H, on = yaka_bilgi(B, o); boy = on[2] - (B.k['thigh_r'].z - .035) - .030
    return R + [polo_yaka(B, o, dik=.012, dus=.052, uc=.034, ara=.010)] + pat(B, o, boy, .032, .0030, 5, 26) + [yama(B, o, .088, B.k['spine_03'].z + .045, .085, .090, 'kusak', 0., .10)]


def halka_v(B, o, n, bas=0.): H, on = yaka_bilgi(B, o); P, L = ornekle(H, n, on, (1, 0, 0)); return yumusak_halka(P, 6), L, on


def cek_kolu(c, n, yer='dugme'):
    """fermuar kolu: küçük yassı metal dil"""
    G = np.zeros((4, 4, 3)); X = np.array([-.0045, -.0045, .0045, .0045]); Z = np.array([.004, -.010, -.022, -.026])
    for i in range(4):
        for j in range(4): G[i, j] = c + np.array([X[j] * (1 - .25 * (i == 3)), 0, Z[i]]) + n * (.0050 if j in (1, 2) else .0010)
    return yonla(izgara(G, np.stack([px(yer, np.full(4, .5 + x * 40), .5 + Z * 8) for x in X], 1), ad='dugme'), np.tile(n, (4, 1)), 1, 4)


def gece(B, A):
    """Gece seansı: yarım fermuarlı teknik üst; dik yaka, önde fermuar, yakadan koltuk altına neon biye, uzun kol"""
    nk, gz = B.k['neck_01'], B.k['spine_03'].z; o, R = govde_ust('gece', B, A, boyun(B, us=.012, eg=.50, gen=1.6), kol=.62, etek=-.020, bol=(.004, .014, .008), kolbant=(.016, .0022), etekbant=(.014, .0016), kaba=6000, buyu=.022); T = agac(o); R += [dik_yaka(B, o, .044, on_v=.006, ac=.003)] + pat(B, o, .155, .020, .0024, 0, 14)
    H, on = yaka_bilgi(B, o); c, n, f, d = T.ray_cast(Vector((0, .5, on[2] - .140)), Vector((0, -1, 0))); R.append(cek_kolu(np.array(c) + np.array(n) * .0024, np.array(n)))
    for s in (1, -1):   # reglan biyesi: önde ve arkada yaka ucundan koltuk altına
        a = np.array(B.k['upperarm_' + 'rl'[s < 0]])
        for y, yy in ((1, .045), (-1, -.055)):
            p0 = np.array([s * .050, nk.y + yy, nk.z - .012 - .45 * yy]); p1 = np.array([s * .125, a[1] + y * .085, a[2] - .040]); p2 = np.array([s * (abs(a[0]) - .012), a[1] + y * .055, a[2] - .115]); t = np.linspace(0, 1, 14)[:, None]; R.append(serit_yol(T, (1 - t) ** 2 * p0 + 2 * t * (1 - t) * p1 + t * t * p2, .0085, .0024, 'kara', ad='biye'))
    return R


def denizci_yaka(B, o, kenar, n=52, m=9, kal=.0032, yer='kusak'):
    """denizci yakası: önde V ucundan başlar, omzu geçer, sırtta kare düşer. kenar: dış kenarın yarım yolu [(x, y, z)] V ucundan sırt ortasına"""
    T = agac(o); P, L, on = halka_v(B, o, n * 4); u = np.linspace(0, 1, 2 * n + 1); d = np.linspace(0, 1, len(P) + 1); S = np.concatenate([P, P[:1]]); C = np.stack([np.interp(u, d, S[:, k]) for k in range(3)], 1); K_ = np.array(kenar, float); e = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(K_, axis=0), axis=1))]); K_ = np.concatenate([K_, K_[-2::-1] * [-1, 1, 1]]); e = np.concatenate([e, 2 * e[-1] - e[-2::-1]]) / (2 * e[-1]); Q = np.stack([np.interp(u, e, K_[:, k]) for k in range(3)], 1)
    Q = yuzey_at(T, Q, kal, .2); v = np.linspace(0, 1, m); G = C[:, None] * (1 - v[None, :, None]) + Q[:, None] * v[None, :, None]
    for tur in range(12):
        G[1:-1, 1:-1] = (G[1:-1, 1:-1] * 2 + G[:-2, 1:-1] + G[2:, 1:-1] + G[1:-1, :-2] + G[1:-1, 2:]) / 6
        for j in range(1, m): G[:, j] = yuzey_at(T, G[:, j], kal + .0006 * j)
    # iç kenar: ribana gibi içeri kıvrılır; dış kenar kumaşa döner
    N = np.array([np.array(T.find_nearest(Vector(map(float, p)))[1]) for p in G.reshape(-1, 3)]).reshape(G.shape); ic = G[:, :1] - N[:, :1] * .004; ust = G[:, :1] + N[:, :1] * .0032; dis = G[:, -1:] - N[:, -1:] * (kal + .001); G = np.concatenate([ic, ust, G[:, 1:], dis], 1); vv = np.concatenate([[0, .02], .04 + .94 * v[1:], [1.]]); U = np.stack([px(yer, u, np.full(len(u), x)) for x in vv], 1); q = izgara(G, U, ad='yaka'); return yonla(q, N[:, 4], 4, G.shape[1])


def bogaz(B, A):
    """Boğaz: denizci üstü; sırtta kare düşen geniş yaka, önde bağlanan fular, düz geniş kol"""
    nk = B.k['neck_01']; o, R = govde_ust('bogaz', B, A, boyun(B, v=.115), kol=.48, etek=-.025, bol=(.008, .026, .018), kolbant=(.030, .0020), etekbant=(.016, .0012)); H, on = yaka_bilgi(B, o); z = nk.z
    R.append(denizci_yaka(B, o, [(on[0], on[1] + .004, on[2] - .010), (.060, .13, z - .060), (.112, .07, z - .030), (.150, -.01, z - .035), (.158, -.07, z - .070), (.155, -.16, z - .185), (.080, -.17, z - .190), (0, -.17, z - .192)])); T = agac(o); c, n, f, d = T.ray_cast(Vector((0, .5, on[2] - .018)), Vector((0, -1, 0))); c, n = np.array(c), np.array(n); n /= np.linalg.norm(n); e1 = np.array([1., 0, 0]); R.append(yumru(c + n * .009, e1, np.cross(n, e1), n, .021, .017, .012))
    for s, boy, eg in ((-1, .115, -.34), (1, .100, .30)): R.append(uc_seridi(B, o, c + n * .006 + e1 * .006 * s, e1, n, boy, eg, s, .042))
    return R


def retro(B, A):
    """Retro: bol, düşük omuzlu kısa tişört; kalın ribana yaka, dirseğe yakın geniş kol, belde kısa kesim"""
    o, R = govde_ust('retro', B, A, boyun(B, .010, us=-.002, gen=1.6), kol=.66, etek=.005, bol=(.016, .040, .030), kolbant=(.030, .0032), etekbant=(.034, .0034), buyu=.045); return R + [ribana_yaka(B, o, .027)]


def omuz(B, T, k):
    """omuz çevresinin kutupsal yeri: nk(e, f, h): e kola doğru eğim (0 yukarı, 90 kol, eksi boyun), f öne açı, h yüzeyden yükseklik"""
    a, b = np.array(B.k['upperarm_' + k]), np.array(B.k['lowerarm_' + k]); d = (b - a) / np.linalg.norm(b - a); up = np.array([0, 0, 1.]) - d * d[2]; up /= np.linalg.norm(up); on = np.array([0, 1., 0]); on -= d * (on @ d); on -= up * (on @ up); on /= np.linalg.norm(on); m = a - d * .015 - up * .012
    def nk(e, f, h):
        e, f = np.radians(e), np.radians(f); y = np.cos(e) * np.cos(f) * up + np.sin(e) * d + np.cos(e) * np.sin(f) * on; r = 0
        for t_ in (T, B.bvh):
            q = t_.ray_cast(Vector(m) + Vector(y) * .22, -Vector(y), .22)
            if q[0] is not None: r = max(r, .22 - q[3])
        return m + y * (r + h), y
    return nk, (m, d, up, on)


def omuz_agirlik(B, p, k, w): W = np.zeros((len(p.V), len(B.g))); W[:, B.g.index('clavicle_' + k)] = w; W[:, B.g.index('upperarm_' + k)] = 1 - w; p.W = W; return p


def kristal(c, y, yan, r, h, kes_=6, ez=.72, yuva=(0, 1)):
    """tek buz kristali: altıgen gövde, sivri uç; her yüz düz"""
    y = y / np.linalg.norm(y); e1 = yan - y * (yan @ y); e1 /= np.linalg.norm(e1); e2 = np.cross(y, e1); a = np.arange(kes_) * 2 * math.pi / kes_ + .3; H = lambda rr, hh: c + (np.cos(a)[:, None] * e1 * rr + np.sin(a)[:, None] * e2 * rr * ez) + y * hh; A_, B_ = H(r * .78, -.012), H(r, h * .58); uc = c + y * h + e1 * r * .18; V, F, U = [], [], []; x0, y0, w0, h0 = YER['plaka']; x0 += yuva[0] * w0 / yuva[1]; w0 /= yuva[1]
    def yuz(p, u):
        t = np.array(p); nn = np.cross(t[1] - t[0], t[2] - t[0]); o_ = [0, 1, 2] if nn @ (t.mean(0) - (c + y * h * .4)) > 0 else [0, 2, 1]; F.append([len(V) + q for q in range(3)]); V.extend([p[q] for q in o_]); U.append([(x0 + w0 * (.03 + .94 * u[q][0]), y0 + h0 * u[q][1]) for q in o_])
    for i in range(kes_):
        j = (i + 1) % kes_; s, t = i / kes_, (i + 1) / kes_; yuz([A_[i], A_[j], B_[j]], [(s, 0), (t, 0), (t, .6)]); yuz([A_[i], B_[j], B_[i]], [(s, 0), (t, .6), (s, .6)]); yuz([B_[i], B_[j], uc], [(s, .6), (t, .6), ((s + t) / 2, 1)])
    return Parca(V, F, U, ad='sert')


def buz(B, A):
    """Buz: boynu saran kristal yaka, omuzdan yükselen buz kristalleri, sivri kesilmiş kol ve etek ucu"""
    nk, kal = B.k['neck_01'], B.k['thigh_r'].z
    def uc(P): th = np.arctan2(P[:, 0], P[:, 1]); return kal - .058 + .060 * testere(th, 11, .5) ** .9 * (.55 + .45 * np.cos(th * 3) ** 2)
    o, R = govde_ust('buz', B, A, boyun(B, us=.012, eg=.50, gen=1.6), kol=.40, etek=uc, bol=(.004, .016, .010), kolbant=(.010, .0020), kaba=6500, buyu=.022, adim=.012); T = agac(o); sv = lambda u: .020 * np.abs(((u * 9 + .5) % 1) * 2 - 1); R.append(dik_yaka(B, o, .032, on_v=.0, ac=.008, dal=sv, n=54))
    for sg, k in ((1, 'r'), (-1, 'l')):
        f, (m, d, up, on) = omuz(B, T, k)
        for i, (e, g, r, h, eg, w) in enumerate(((-26, 4, .015, .050, 6, 0.), (-6, -20, .018, .072, 16, .1), (6, 18, .017, .062, 22, .15), (24, -4, .020, .088, 34, .35), (44, 20, .014, .050, 58, .7), (46, -20, .015, .056, 60, .7))): c, y = f(e, g, -.004); q = np.radians(eg); yon = np.cos(q) * up + np.sin(q) * d + on * np.sin(np.radians(g)) * .45; R.append(omuz_agirlik(B, kristal(c, yon, on, r, h, 6, .75, (i % 3, 3)), k, 1 - w))
    return R


def apolet(B, T, k, w=.62):
    """şampiyon apoleti: omza oturan altın levha ve ucundan sarkan püskül"""
    f, _ = omuz(B, T, k); E = np.linspace(-52, 40, 9); G = np.zeros((9, 7, 3)); FF = np.array([-1.02, -1, -.6, 0, .6, 1, 1.02])
    for i, e in enumerate(E):
        gen = 21 + 9 * ss(-52, 10, e); gen *= 1 if i < 7 else (.94 if i == 7 else .80)
        for j, a in enumerate(FF): G[i, j] = f(e, a * gen, .0085 + .003 * (1 - a * a) if 0 < j < 6 else -.001)[0]
    U = np.stack([px('plaka', np.linspace(.02, .48, 9), np.full(9, .5 + a * .47)) for a in FF], 1); q = yonla(izgara(G, U, ad='sert2'), np.tile(f(0, 0, 0)[1], (9, 1)), 3, 7); P = [q]; ed = [0]   # iki uç kapağı
    for i in (0, 8):
        ix = [i * 7 + j for j in range(1, 6)]; al = [f(E[i] + (2 if i else -2), a * 20, -.001)[0] for a in FF[1:6]]; b = len(q.V); q.V = np.concatenate([q.V, al]); Fk = [[ix[j], ix[j + 1], b + j] for j in range(4)] + [[ix[j + 1], b + j + 1, b + j] for j in range(4)]; c = q.V[ix].mean(0) - q.V[[(4 * 7) + 3]].mean(0)
        for t in Fk:
            nn = np.cross(q.V[t[1]] - q.V[t[0]], q.V[t[2]] - q.V[t[0]]); t = t if nn @ c > 0 else t[::-1]; q.F = np.concatenate([q.F, [t]]); q.U = np.concatenate([q.U, [[tuple(px('plaka', .5, .5))] * 3]])
    n = 26; S = np.zeros((n, 3, 3))   # püskül: levhanın dış kenarından sarkar
    for i, a in enumerate(np.linspace(-62, 62, n)):
        e0 = 40 - 34 * (abs(a) / 62) ** 2.2; p, y = f(e0, a * .62, .0105); p2, y2 = f(e0 + 18, a * .86, .0125); p3, y3 = f(e0 + 34, a * .98, .0150); S[i] = p, p2, p3
    U = np.stack([px('plaka', .53 + np.linspace(0, 1, n) * .45, np.full(n, v)) for v in (.98, .5, .03)], 1); s = yonla(izgara(S, U, ad='sert2'), np.array([f(40, a, 0)[1] for a in np.linspace(-62, 62, n)]), 0, 3); b = Parca(s.V.copy(), s.F[:, ::-1], s.U[:, ::-1], ad='sert2'); s.V = np.concatenate([s.V, b.V]); s.F = np.concatenate([s.F, b.F + len(b.V)]); s.U = np.concatenate([s.U, b.U]); return [omuz_agirlik(B, q, k, w), omuz_agirlik(B, s, k, w)]


def plastron(B, o, ust=.150, alt=.088, boy=.300, kal=.0034):
    """çift sıra düğmeli ön panel"""
    H, on = yaka_bilgi(B, o); T = agac(o); z = np.concatenate([[on[2] - .006], np.linspace(on[2] - .008, on[2] - boy, 14), [on[2] - boy - .0015]]); X = np.array([-.504, -.5, -.42, -.2, 0, .2, .42, .5, .504]); G = np.zeros((16, 9, 3)); v = np.linspace(0, 1, 16)
    for i, zz in enumerate(z):
        w = ust + (alt - ust) * v[i] ** .8
        for j, x in enumerate(X):
            zq = zz + .030 * abs(x * 2) ** 2 * (1 - v[i]) ; q, n, f, d = T.ray_cast(Vector((x * w, .5, zq)), Vector((0, -1, 0))); G[i, j] = np.array(q) + np.array(n) * (-.0008 if i in (0, 15) or j in (0, 8) else kal)
    U = np.stack([px('kusak', v * .30, np.full(16, .5 + x * .98)) for x in X], 1); R = [yonla(izgara(G, U, ad='pat'), np.tile([0, 1., 0], (16, 1)), 4, 9)]
    for i in range(4):
        zz = on[2] - .045 - i * (boy - .075) / 3; w = (ust + (alt - ust) * ((on[2] - zz) / boy) ** .8) * .32
        for x in (-w, w): c, n, f, d = T.ray_cast(Vector((x, .5, zz)), Vector((0, -1, 0))); R.append(dugme_(np.array(c) + np.array(n) * kal, np.array(n), .0085, .0042))
    return R


def tur(B, A):
    """Tur şampiyonu: tören ceketi; altın kenarlı dik yaka, çift sıra altın düğmeli göğüs, omuzda püsküllü apolet"""
    o, R = govde_ust('tur', B, A, boyun(B, us=.004, eg=.55, gen=1.8), kol=.50, etek=-.040, bol=(.006, .020, .012), kolbant=(.030, .0030), etekbant=(.026, .0024)); T = agac(o); R += [dik_yaka(B, o, .040, on_v=.004, ac=.006)] + plastron(B, o)
    for k in 'rl': R += apolet(B, T, k)
    return R


UST = dict(kulup=kulup, altin=altin, lav=lav, temel=temel, toprak=toprak, gece=gece, bogaz=bogaz, retro=retro, buz=buz, tur=tur)


SEN2, SBOY2, SPX = 1024, 512, 920.   # şort ve etek dokusu: alt 330 satır kumaş, üstü kemer, iç şort, astar
YER2 = dict(kemer=(8, 344, 1008, 44), ic=(8, 400, 480, 104), astar=(984, 470, 32, 32), sus=(500, 400, 470, 104)); YER.update(kemer=YER2['kemer'], ic=YER2['ic'], astar2=YER2['astar'], sus=YER2['sus'])
SREF = (lambda V: dict(zmin=V[:, 2].min(), zmax=V[:, 2].max(), cy=(V[:, 1].max() + V[:, 1].min()) / 2, alt=np.abs(V[V[:, 2] < V[:, 2].min() + .3 * np.ptp(V[:, 2]), 0]).max(), ust=np.abs(V[V[:, 2] > V[:, 2].max() - .3 * np.ptp(V[:, 2]), 0]).max()))(ESKI['sort_v'].astype(float) / KU.M)


def sort_uv(V, F):
    """eski şortun ölçüsüne bağlı ön ve arka parça (tool/skin/kalip.py sort_uv, iki kat çözünürlük)"""
    C = V[F].mean(1); r = SREF; h = r['zmax'] - r['zmin']; par = (C[:, 1] < r['cy']).astype(int); P = V[F]; k = np.clip((P[..., 2] - r['zmin']) / h, -.1, 1); a = (r['alt'] + (r['ust'] - r['alt']) * k) * 1.04; s = np.arcsin(np.clip(P[..., 0] / a, -1, 1)) / (np.pi / 2)
    return np.stack([np.where(par[:, None] == 0, 256 - s * .245 * SPX, 768 + s * .245 * SPX), 20 + (P[..., 2] - r['zmin']) * SPX], -1), par


def alt_astar(R):
    for r in R: x, y, w, h = YER['astar2']; r.U[:] = (x + w / 2, y + h / 2)
    return R


def sort_genel(ad, n=1500, paca=(.024, .0014), **ay):
    def kur(B, A):
        o = sakla(ad + '_alt', lambda: sort_yuksek(B, A, **ay)); bantla(o, lambda P: P[:, 2].mean() < B.k['thigh_r'].z - .05, *paca); V, F = dusur(o, n); U, _ = sort_uv(V, F); return [Parca(V, F, U, o, 'kumas')] + alt_astar(astar(V, F, sec=lambda P: P[:, 2].mean() < B.k['thigh_r'].z - .05))
    return kur


def etek_genel(ad, pli=22, bel=.095, boy=.285, ac=.30, der=.013, sivri=None, kat=7):
    """Pilili tenis eteği + altında iç şort. pli: pili sayısı, ac: etek ucuna açılma (m/m), der: pili derinliği (etek ucunda). sivri(theta): ucun boy çarpanı"""
    def kur(B, A):
        kal = B.k['thigh_r'].z; z0 = kal + bel; z1 = z0 - boy; my = -.012; TH = np.linspace(0, 2 * np.pi, 121)[:-1]; ZZ = np.linspace(z0, z1 - .01, 22); rr = np.linspace(.04, .30, 131); yon = np.stack([np.sin(TH), np.cos(TH)], 1)   # theta 0 = ön, + = oyuncunun sağı
        Rb = np.zeros((len(ZZ), len(TH)))
        for i, z in enumerate(ZZ):
            Q = np.concatenate([yon[:, None] * rr[None, :, None], np.full((len(TH), len(rr), 1), z)], -1); Q[..., 1] += my; f = A(Q.reshape(-1, 3)).reshape(len(TH), len(rr)); son = np.where((f <= 0).any(1), len(rr) - 1 - np.argmax((f <= 0)[:, ::-1], 1), 0); Rb[i] = rr[np.minimum(son + 1, len(rr) - 1)]
        Rb = np.maximum.accumulate(Rb, 0); Rb = sum(np.roll(Rb, k, 1) for k in range(-3, 4)) / 7; Rb += (.0015 + .0040 * ss(kal + .06, kal + .01, ZZ) + .0085 * ss(kal, kal - .10, ZZ))[:, None]
        def nokta(th, t, yuv):   # t: 0 bel … 1 uç
            u = (th / (2 * np.pi)) % 1; z = z0 - t * boy * (sivri(th) if sivri else 1.); k = np.clip((z0 - z) / (z0 - ZZ[-1]), 0, 1) * (len(ZZ) - 1); i = np.minimum(k.astype(int), len(ZZ) - 2); x = u * len(TH); j = x.astype(int) % len(TH); fx, fz = x - np.floor(x), k - i; j2 = (j + 1) % len(TH)
            r = (Rb[i, j] * (1 - fx) + Rb[i, j2] * fx) * (1 - fz) + (Rb[i + 1, j] * (1 - fx) + Rb[i + 1, j2] * fx) * fz; r = r + ac * np.maximum(0, (kal - .015) - z) * .75 * (1 + .25 * np.sin(th * 3 + 1)) + .002
            f = (u * pli) % 1; d = der * ss(kal - .01, kal - .13, z) + .0012
            if yuv: w = np.where(f < .82, ss(0, .82, f) * .55 + f / .82 * .45, 1 - ss(.82, 1., f))   # bıçak pili: yavaş çıkar, keskin döner
            else: w = np.where(f < .82, f / .82, (1 - f) / .18)
            r = r + d * (w - .5); return np.stack([np.sin(th) * r, np.cos(th) * r + my, z], -1)
        def izg(tha, ta, yuv): T_, H = np.meshgrid(ta, tha); return nokta(H, T_, yuv)
        fa = np.array([0, .30, .62, .82]); tha = np.array([(k + f) / pli * 2 * np.pi for k in range(pli) for f in fa]); ta = np.linspace(0, 1, kat); G = izg(tha, ta, False); te = np.append(tha, 2 * np.pi)
        def uvg(th, ta_): b = (sivri(th) if sivri else np.ones(len(th)))[:, None]; return np.stack([12 + np.repeat(th[:, None], len(ta_), 1) / (2 * np.pi) * 1000, 20 + (1 - ta_[None] * b) * boy * SPX], -1)
        q = izgara(G, uvg(te, ta), True, ad='etek_d'); dis = np.stack([np.sin(tha), np.cos(tha), 0 * tha], 1); q = yonla(q, dis, kat - 2, kat); m2 = pli * 14; th2 = np.linspace(0, 2 * np.pi, m2 + 1)[:-1]; y = izgara(izg(th2, np.linspace(0, 1, 40), True), np.zeros((m2 + 1, 40, 2)), True); y = yonla(y, np.stack([np.sin(th2), np.cos(th2), 0 * th2], 1), 20, 40); q.yuksek = ag('ts_etek_y', y.V, [tuple(f) for f in y.F.tolist()])
        def agr(V):
            t = np.clip((z0 - V[:, 2]) / boy, 0, 1); w = ss(.10, .64, t) * .84; s = ss(-.055, .055, V[:, 0]); W = np.zeros((len(V), len(B.g))); W[:, B.g.index('pelvis')] = 1 - w; W[:, B.g.index('thigh_r')] = w * s; W[:, B.g.index('thigh_l')] = w * (1 - s); return W
        q.W = agr(q.V); R = [q]
        # iç yüz: aynı biçim, içeride, ters yönde
        m = pli * 2; thi = (np.linspace(0, 2 * np.pi, m + 1)[:-1] + .41 * 2 * np.pi / pli) if sivri else np.linspace(0, 2 * np.pi, m + 1)[:-1]; g = izg(thi, np.array([.12, .55, 1.]), False); c = np.stack([np.sin(thi), np.cos(thi), 0 * thi], 1)[:, None]; g = g - c * np.array([.004, .011, .0135])[None, :, None]; x, yy, w, h = YER['astar2']; U = np.zeros((m + 1, 3, 2)) + (x + w / 2, yy + h / 2); a = izgara(g, U, True, ad='ic_yuz'); a = yonla(a, -c[:, 0], 1, 3); a.W = agr(a.V); R.append(a)
        # kemer
        P = izg(thi, np.array([0.]), False)[:, 0]; n_ = c[:, 0]; k_ = np.array([(-.001, .000), (.0012, .001), (.0016, .010), (.0010, .026), (.0002, .034), (-.0030, .034)]); G2 = np.stack([P + n_ * (a_ + .001) + np.array([0, 0, b_ - .012]) for a_, b_ in k_], 1); v = np.linspace(0, 1, len(k_)); U = np.stack([px('kemer', np.linspace(0, 1, m + 1), np.full(m + 1, z_)) for z_ in v], 1); e = izgara(G2, U, True, ad='kemer'); e = yonla(e, n_, 2, len(k_)); e.W = agr(e.V); R.append(e)
        # iç şort: vücuda oturan kısa şort
        V, _, F = A.yuzey(.0014); V, F, _ = kes(V, F, V[:, 2] - (kal - .062)); V, F, _ = kes(V, F, (kal - .135) - V[:, 2]); V, F, _ = en_buyuk(V, F, (0, .10, kal - .07)); V, F = azalt(V, F, 420); x, yy, w, h = YER['ic']; U = np.stack([x + w / 2 + V[F][..., 0] / .24 * w / 2, yy + (V[F][..., 2] - (kal - .14)) / .17 * h], -1); R.append(Parca(V, F, U, None, 'ic_sort')); R[-1].W = agirlik(B, V, F, 3); return R
    return kur


_yan = lambda P: ss(.6, 1., np.abs(np.sin(np.arctan2(P[:, 0] - np.sign(P[:, 0]) * .115, P[:, 1] + .012))) * (np.abs(P[:, 0]) > .115))   # şortta dış yan
ALT = dict(kulup=sort_genel('kulup', pac=.690, bol=(.009, .032), bending_stiffness=1.), altin=sort_genel('altin', pac=.665, bol=(.009, .042), bending_stiffness=1.),
           lav=sort_genel('lav', pac=.70, bol=(.009, .030), pac_f=lambda P: .672 + .055 * testere(np.arctan2(P[:, 0] - np.sign(P[:, 0]) * .125, P[:, 1]), 6) ** 1.15, bending_stiffness=1.),
           temel=sort_genel('temel', pac=.690, bol=(.009, .032), bending_stiffness=1.), toprak=sort_genel('toprak', pac=.665, bol=(.009, .036), paca=(.040, .0044), bending_stiffness=1.2), gece=sort_genel('gece', pac=.70, bol=(.009, .022), pac_f=lambda P: .690 + .040 * _yan(P), bending_stiffness=1.),
           bogaz=sort_genel('bogaz', pac=.680, bol=(.009, .036), paca=(.034, .0024), bending_stiffness=1.), retro=sort_genel('retro', pac=.720, bol=(.009, .036), pac_f=lambda P: .706 + .060 * _yan(P), paca=(.014, .0030), bending_stiffness=.9),
           buz=sort_genel('buz', pac=.70, bol=(.009, .026), pac_f=lambda P: .676 + .060 * testere(np.arctan2(P[:, 0] - np.sign(P[:, 0]) * .125, P[:, 1]), 5, .5) ** .9, bending_stiffness=1.), tur=sort_genel('tur', pac=.675, bol=(.009, .030), paca=(.030, .0028), bending_stiffness=1.))
_sar = lambda th: .74 + .26 * ((th / (2 * np.pi) + .90) % 1)   # sarma etek: sol önden sağa uzar
ETEK = dict(kulup=etek_genel('kulup', ac=.38), altin=etek_genel('altin', pli=16, boy=.275, ac=.34, der=.018), lav=etek_genel('lav', pli=12, boy=.300, ac=.34, der=.012, sivri=lambda th: .72 + .28 * testere(th, 12, .41) ** 1.2),
            temel=etek_genel('temel', pli=22, ac=.36), toprak=etek_genel('toprak', pli=14, boy=.280, ac=.30, der=.016), gece=etek_genel('gece', pli=9, boy=.290, ac=.32, der=.010, sivri=_sar), bogaz=etek_genel('bogaz', pli=28, boy=.275, ac=.42, der=.012),
            retro=etek_genel('retro', pli=8, boy=.265, ac=.52, der=.026), buz=etek_genel('buz', pli=14, boy=.300, ac=.42, der=.016, sivri=lambda th: .74 + .26 * testere(th, 14, .41) ** .8), tur=etek_genel('tur', pli=20, boy=.285, ac=.36, der=.014))
