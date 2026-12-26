"""Takımların ve tek parçaların baskıları. Renkler Core/Katalog.cs'teki parça renkleridir (kimlik aynı kalır, çizim yenilenir).
  python3 -I takimlar.py <çıktı dizini> [anahtar ...]"""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ciz import *

# ============================================================ Lav (Efsane): kızgın top taşa çarpmış, çatlaklar yayılıyor
def lav_forma(D):
    t = Forma('#1A1A1E'); X, Y = t.G, np.where(t.kol, t.Y + .62, t.Y)
    d, i, N = voronoi(X, Y, 165, (0, t.per, -.05, .86), 5, per=t.per); ton = np.random.default_rng(2).random(len(N)).astype(np.float32)[i]; n = gurultu(t.H, t.W, 26 * SS, 3)
    t.boya(np.ones_like(X), hx('#141417') * (1 - ton[..., None]) + hx('#2C2A30') * ton[..., None]); t.c *= (.82 + .36 * n)[..., None]; t.g = (.22 + .30 * ton).astype(np.float32)
    kabart = ss(0, .007, d); t.c *= (.55 + .45 * kabart)[..., None]
    isi = ss(.36, .02, Y) * .95; r = np.hypot(t.X, t.Y - .33); isi = np.where(t.arka, np.maximum(isi, ss(.23, .07, r) * .95), isi); isi = np.where(t.kol, ss(.10, .0, t.Y) * .8, isi); isi = np.clip(isi * (.55 + .9 * gurultu(t.H, t.W, 55 * SS, 9)), 0, 1); catlak(t, X, Y, d, isi, .0052); t.h += ss(0, .0075, d) * .0024 * ~t.sus + gurultu(t.H, t.W, 9 * SS, 21, 3) * .0008 * kabart
    # sırtta kor top: turuncu-kırmızı ve kısık ışıma (oyundaki top sarı-yeşil; maçta karışmasın, r279)
    R = .072; m = t.arka * t.aa(r - R); g = ss(R, 0, r); t.boya(t.arka * np.exp(-np.clip(r - R, 0, 9) / .02) * .85, '#C4230E', 0., .6); t.boya(m, hx('#D92C0C') * (1 - g[..., None]) + hx('#FF6A1C') * g[..., None], 0., .55, .5)
    k = t.cokgen(kay(top_dikis(R), 0, .33, .5), t.yer('arka')) * m; t.boya(k, '#FFB878', 0., .6); t.h = np.where(m > .5, .0026 * np.sqrt(np.clip(1 - (r / R) ** 2, 0, 1)) + .0015, t.h) - gaussian_filter(k, 1.5) * .0012
    # dik yaka ve omuz plakaları: volkan taşı, dipte ve kenarda kor
    for ad, sy, sx, tk in (('yaka', .124, .56, 41), ('plaka', .124, .40, 47)):
        u, v, m = t.yer_sus(ad); d, i, N = voronoi(u * sx, v * sy, 60 if ad == 'yaka' else 34, (-.02, sx + .02, -.02, sy + .02), tk); ton = np.random.default_rng(tk).random(len(N)).astype(np.float32)[i]; t.boya(m * 1., hx('#17171B') * (1 - ton[..., None]) + hx('#34323A') * ton[..., None], 0., 0., .45)
        if ad == 'yaka': q = ss(.42, .16, v) * (v > .1)
        else: uu = np.mod(u * 3, 1) * 2 - 1; q = ss(.62, .98, np.maximum(np.abs(uu), np.abs(v * 2 - 1))) * 1.
        e = t.e.copy(); c = t.c.copy(); catlak(t, u, v, d, np.clip(q * (.6 + .7 * gurultu(t.H, t.W, 40 * SS, tk)), 0, 1) * m, .0046); t.e = np.where(m, t.e, e); t.c = np.where(m[..., None], t.c, c); t.h += m * (ss(0, .006, d) * .0016 + gurultu(t.H, t.W, 7 * SS, tk, 3) * .0009)
        if ad == 'plaka': k = m * ss(.90, .99, np.maximum(np.abs(uu), np.abs(v * 2 - 1))); t.boya(k, '#FF5A14', 0., .8)
    susle(t, None, None, None, '#7A1E0C'); t.kaydet(D, 'lav_forma')


def lav_sort(D):
    t = Sort('#1A1A1E'); d, i, N = voronoi(t.G, t.Y, 98, (0, t.per, -.05, .4), 8, per=t.per); ton = np.random.default_rng(4).random(len(N)).astype(np.float32)[i]; t.boya(np.ones_like(t.X), hx('#141417') * (1 - ton[..., None]) + hx('#2A282E') * ton[..., None]); t.c *= (.6 + .4 * ss(0, .007, d))[..., None]
    isi = np.clip(ss(.15, .0, t.Y) * 1.0 * (.5 + .9 * gurultu(t.H, t.W, 40 * SS, 5)), 0, 1); catlak(t, t.G, t.Y, d, isi, .006); t.g += .12; t.h += ss(0, .0075, d) * .0022; alt_susle(t, ('#141417', [(.42, .58, '#C4230E')]), None, '#7A1E0C'); t.kaydet(D, 'lav_sort')


def lav_etek(D):
    t = Etek('#1A1A1E'); d, i, N = voronoi(t.G, t.Y, 165, (0, t.per, -.05, .4), 18, per=t.per); ton = np.random.default_rng(6).random(len(N)).astype(np.float32)[i]; t.boya(np.ones_like(t.X), hx('#141417') * (1 - ton[..., None]) + hx('#2C2A30') * ton[..., None]); t.c *= (.6 + .4 * ss(0, .007, d))[..., None]
    uc = .300 * (1 - .72 - .28 * (np.abs(np.mod(t.u * 12 + .41, 1) - .5) * 2) ** 1.2); y = t.Y - uc; isi = np.clip(ss(.16, .0, y) * (.55 + .9 * gurultu(t.H, t.W, 40 * SS, 5)), 0, 1); catlak(t, t.u, t.Y, d, isi, .006); t.boya(ss(.012, .004, y) * 1., '#FF5A14', 0., .7); t.g += .12; t.h += ss(0, .0075, d) * .0020
    alt_susle(t, ('#141417', [(.42, .58, '#C4230E')]), '#1A1A1E', '#7A1E0C'); t.kaydet(D, 'lav_etek')


def lav_ayakkabi(D):
    t = Ayk('#1A1A1E'); d, i, N = voronoi(t.X, (t.s - .5) * .26, 90, (0, .3, -.14, .14), 3); t.c *= (.6 + .4 * ss(0, .004, d))[..., None]; isi = np.clip(ss(.35, 1., t.a) * 1.1 * (.5 + .9 * gurultu(t.H, t.W, 60, 5)), 0, 1); catlak(t, t.X, t.Y, d, isi, .0042); t.boya(ss(.86, .97, t.a), '#FF6A1A', 0., .8); t.g += .25; t.kaydet(D, 'lav_ayakkabi')


def lav_raket(D):
    """çatlaklar yalnız tepede; boğazda tek kor şerit (maç uzaklığında kalabalık durmasın)"""
    t = Raket('#22201F', '#1A1A1E', '#1A1A1E'); d, i, N = voronoi(t.u * 1.0, (t.v - .5) * .5, 80, (0, 1, -.27, .27), 6); isi = np.clip(t.cer * ss(.50, .80, t.tepe) * (.75 + .5 * gurultu(t.H, t.W, 50, 4)), 0, 1); catlak(t, t.u, t.v, d, isi, .012)
    t.boya(t.cer * (np.abs(t.tepe - .44) < .025), '#FF6A1A', 0., .9); t.boya(t.bog * (np.abs((t.v - .38) / .10) < .22), '#FF6A1A', 0., .8); t.boya(t.sap * (t.u > .93), '#FF6A1A', 0., .6); t.kaydet(D, 'lav_raket')


def lav_bant(D):
    t = Bant('#1A1A1E'); g = np.abs(t.v - .5) * 2; t.boya(ss(.62, .20, g), '#D0342C', 0., .55); t.boya(ss(.34, .14, g), '#FF8A2A', 0., .9); t.kaydet(D, 'lav_bant')


# ============================================================ Buz (Efsane): donmuş kristal yüzeyler, altı raketten kar tanesi
def facet(t, X, Y, n, kutu, tohum, ust, alt, ymin, ymax, per=None):
    from scipy.spatial import Delaunay
    r = np.random.default_rng(tohum); N = np.stack([r.uniform(kutu[0], kutu[1], n), r.uniform(kutu[2], kutu[3], n)], 1); m = len(N)
    if per: X = np.mod(X, per); N = np.concatenate([N, N + [per, 0], N - [per, 0]])
    k0, k1 = (kutu[0] - (per or 0), kutu[1] + (per or 0)); N = np.concatenate([N, [(k0 - 1, kutu[2] - 1), (k1 + 1, kutu[2] - 1), (k0 - 1, kutu[3] + 1), (k1 + 1, kutu[3] + 1)]]); De = Delaunay(N); Q = np.stack([X.ravel(), Y.ravel()], 1); f = De.find_simplex(Q)
    c = N[De.simplices].mean(1); hs = lambda a, b: np.mod(np.sin(np.round(np.mod(a, per) if per else a, 4) * 1271.3 + np.round(b, 4) * 3117.7 + tohum) * 43758.5453, 1); ton = hs(c[:, 0], c[:, 1]).astype(np.float32); k = ss(ymin, ymax, c[:, 1]).astype(np.float32); a = np.clip(k + (ton - .5) * .55, 0, 1); R = hx(alt)[None] * (1 - a[:, None]) + hx(ust)[None] * a[:, None]; g = np.clip((ton - .72) / .28, 0, 1)[:, None]; R = R * (1 - g * .8) + g * .8
    B = De.transform[f]; b = np.einsum('ijk,ik->ij', B[:, :2], Q - B[:, 2]); b = np.concatenate([b, 1 - b.sum(1, keepdims=True)], 1); ken = b.min(1).reshape(X.shape)
    e1 = hs(c[:, 0] + .1, c[:, 1])[f] - .5; e2 = hs(c[:, 0] + .2, c[:, 1])[f] - .5; t.egim = ((Q[:, 0] - c[f][:, 0]) * e1 + (Q[:, 1] - c[f][:, 1]) * e2).reshape(X.shape).astype(np.float32); return R[f].reshape(*X.shape, 3).astype(np.float32), ken.astype(np.float32), ton[f].reshape(X.shape)


def kar_raket(r): o = []; [o.extend(kay(raket_motif(r), 0, 0, math.pi / 3 * i + 0)) for i in range(6)]; [o.append(serit([(math.cos(a) * r * .16, math.sin(a) * r * .16), (math.cos(a) * r * .52, math.sin(a) * r * .52)], r * .035)) or o.extend([serit([(math.cos(a) * r * q, math.sin(a) * r * q), (math.cos(a) * r * q + math.cos(a + s) * r * .13, math.sin(a) * r * q + math.sin(a + s) * r * .13)], r * .03) for q in (.28, .40) for s in (.9, -.9)]) for a in [math.pi / 3 * i for i in range(6)]]; return o


def buz_forma(D):
    t = Forma('#DDF0FB'); X, Y = t.G, np.where(t.kol, t.Y + .60, t.Y); R, ken, ton = facet(t, X, Y, 175, (0, t.per, -.1, .84), 4, '#F4FBFF', '#2F8FD8', -.02, .46, t.per)
    t.boya(np.ones_like(X), R); t.boya(ss(.05, .0, ken) * .55, '#FFFFFF'); t.g = (.55 + .4 * ton).astype(np.float32); t.boya(ss(.12, .0, Y) * .55 * ~t.kol, '#0E4F93')
    n = gurultu(t.H, t.W, 5 * SS, 3, 2); t.boya(ss(.80, .9, n) * ss(.30, .55, Y) * .8, '#FFFFFF', None, .25)
    r = np.hypot(t.X, t.Y - .335); t.boya(t.arka * np.exp(-(r / .12) ** 2) * .75, '#1B6FB8'); L = t.cokgen(kay(kar_raket(.165), 0, .335), t.yer('arka')); H = np.clip(gaussian_filter(L, 9) * 1.6, 0, 1); t.boya(H * .55, '#BFE6FF', None, .35); t.boya(L, '#FFFFFF', None, .75)
    t.boya(t.cokgen(kay(kar_raket(.04), .080, .488), t.yer('on')), '#FFFFFF', None, .4); t.h += (ss(0, .10, ken) * .0016 + t.egim * .10) * ~t.sus; kabart(t, .0010, L)
    for ad, n_ in (('yaka', 30), ('plaka', 0)):
        u, v, m = t.yer_sus(ad)
        if n_: R2, k2, t2 = facet(t, u * .56, v * .124, n_, (-.02, .58, -.02, .15), 7, '#FFFFFF', '#6FC0F2', -.01, .11); t.boya(m * 1., R2, 0., 0., .85); t.boya(m * ss(.07, 0, k2) * .7, '#FFFFFF', None, .2); t.h += m * (ss(0, .1, k2) * .0014 + t.egim * .10)
        else: k = ss(0, .95, v)[..., None]; t.boya(m * 1., hx('#1F78BE') * (1 - k) + hx('#EAF8FF') * k, 0., 0., .95); t.boya(m * ss(.70, 1., v) * .8, '#FFFFFF', None, .45); q = np.abs(np.mod(u * 18, 1) - .5) * 2; t.boya(m * ss(.86, .98, q) * .75, '#FFFFFF', None, .35)
    susle(t, None, None, None, '#1F6FA8'); t.kaydet(D, 'buz_forma')


def buz_sort(D):
    t = Sort('#DDF0FB'); X = t.G; R, ken, ton = facet(t, X, t.Y, 70, (0, t.per, -.05, .4), 6, '#EAF6FD', '#4AA3E4', -.02, .24, t.per); t.boya(np.ones_like(X), R); t.boya(ss(.05, 0, ken) * .5, '#FFFFFF'); t.g = (.5 + .4 * ton).astype(np.float32); t.h += ss(0, .10, ken) * .0014 + t.egim * .08; alt_susle(t, ('#2E6E9E', [(.42, .58, '#FFFFFF')]), None, '#1F6FA8'); t.kaydet(D, 'buz_sort')


def buz_ayakkabi(D):
    t = Ayk('#BFE6FF'); R, ken, ton = facet(t, t.X, (t.s - .5) * .26, 90, (-.02, .32, -.15, .15), 5, '#F4FBFF', '#5DB2EC', .16, -.16); t.boya(np.ones_like(t.X), R); t.boya(ss(.05, 0, ken) * .6, '#FFFFFF'); t.boya(ss(.72, .98, t.a) * .8, '#1F78BE'); t.g = (.6 + .35 * ton).astype(np.float32); t.kaydet(D, 'buz_ayakkabi')


def buz_raket(D):
    t = Raket('#F4FBFF', '#2E6E9E', '#BFE6FF'); R, ken, ton = facet(t, t.u, t.v * .5, 130, (-.02, 1.02, 0, .52), 5, '#F4FBFF', '#4AA3E4', .5, .2); t.boya((~t.sap) * 1., R); t.boya((~t.sap) * ss(.06, 0, ken) * .7, '#FFFFFF', None, .3); t.boya(t.cer * ss(.35, .0, t.tepe) * .55, '#1F78BE'); t.g = np.where(t.sap, .2, .9).astype(np.float32); t.kaydet(D, 'buz_raket')


def buz_bant(D):
    t = Bant('#7FC8F8'); R, ken, ton = facet(t, t.u, t.v * .25, 26, (-.02, 1.02, -.02, .27), 5, '#EAF6FD', '#3F9BE0', 0, .25); t.boya(np.ones_like(t.u), R); t.boya(ss(.06, 0, ken) * .6, '#FFFFFF'); t.g[:] = .6; t.kaydet(D, 'buz_bant')


# ============================================================ Altın kuşak (Efsane): siyah kumaşta altın yelpazeler, belde altın kuşak
def yelpaze(t, X, Y, w, y0, kat=4):
    """art deco yelpaze pulları: işaretli çizgi maskesi"""
    h = w * .5; o = np.zeros_like(X); j = np.floor((Y - y0) / h); bitti = np.zeros(X.shape, bool)
    for k in (0, -1, -2):   # öndeki pul arkadakini örter
        jj = j + k; cx = (np.floor(X / w + .5 - .5 * np.mod(jj, 2)) + .5 * np.mod(jj, 2)) * w; r = np.hypot(X - cx, (Y - y0) - jj * h) / (w * .5); ic = (r < 1) & ~bitti; c = np.zeros_like(X)
        for q in range(kat): c = np.maximum(c, t.aa(np.abs(r - (.96 - q * .22)) * w * .5 - w * .018))
        a = np.arctan2(X - cx, (Y - y0) - jj * h); c = np.where(r < .30, np.maximum(c, t.aa(np.abs(np.mod(a / .45 + .5, 1) - .5) * .45 * r * w * .5 - w * .008)), c); o = np.where(ic, c, o); bitti |= ic
    return o


def dikissiz(t, u, m):
    """kuşak gövdeyi dolanır: şeridin son dörtte biri başın aynasına geçer, birleştiği yerde ton atlamaz"""
    q = np.nonzero(m.any(1))[0]; x = np.nonzero(m.any(0))[0]; a, b, c, d = q[0], q[-1] + 1, x[0], x[-1] + 1; P = t.c[a:b, c:d].copy(); w = np.linspace(0, 1, d - c); k = ss(.74, 1., w)[None, :, None]; t.c[a:b, c:d] = P * (1 - k) + P[:, ::-1] * k


def altin_forma(D):
    """siyah kruvaze: klapa ve kuşak ayrı parça (kesim); sırtta kuşaktan yükselen güneş, etek ucunda altın yelpazeler"""
    t = Forma('#17181C'); y = np.where(t.kol, yelpaze(t, t.X, t.Y, .115, 0.), yelpaze(t, t.G, t.Y, t.per / 9, 0.)); t.boya(y * .10, '#8A7440'); L = y * ((t.Y < .095) * ~t.kol + t.kol * (t.Y < .052)) * ~t.sus; altin(t, L); t.h += gaussian_filter(L, 1.2) * .0006
    a = np.arctan2(t.X, t.Y - .235); r = np.hypot(t.X, t.Y - .235); n = 15; f = np.abs(np.mod(a / math.pi * n + .5, 1) - .5) * math.pi / n * r; L = np.where(np.mod(np.round(a / math.pi * n), 2) == 0, .345, .272); isn = t.aa(f - .0085 * ss(.05, .3, r) - .0016) * (r > .135) * (r < L) * (np.abs(a) < math.pi / 2) * (t.Y > .235)
    k = np.clip(isn + t.aa(np.abs(r - .121) - .0035) * (t.Y > .235) + t.aa(np.abs(r - .109) - .0012) * (t.Y > .235), 0, 1) * t.arka; q = np.hypot(t.X, t.Y - .290); k = np.clip(k + t.arka * t.aa(np.abs(q - .042) - .0022) + t.cokgen(kay(raket_motif(.060), .018, .262, .62) + kay(raket_motif(.060), -.018, .262, -.62), t.yer('arka')) * t.arka, 0, 1); altin(t, k); t.h += gaussian_filter(k, 1.2) * .0008
    susle(t, None, None, None, '#8A6A1E'); u, v, m = t.yer_sus('yaka'); altin(t, m * 1.); z = np.abs(np.mod(u * 26, 1) - .5) * 2 + np.abs(v - .5) * 4.2; t.boya(m * ((z < 1) | (np.abs(v - .16) < .018) | (np.abs(v - .84) < .018)) * 1., '#17181C', 0., None, .4); t.h += m * gaussian_filter(((z >= 1) & (np.abs(v - .5) < .30)) * 1., 1.5) * .0006
    u, v, m = t.yer_sus('kusak'); altin(t, m * 1.); dikissiz(t, u, m); g = m * (v < .72); s_ = np.mod(u * 960 / 900 / .0032, 1); t.h += g * .00035 * np.sin(s_ * 2 * math.pi + v * 40); e = m * (v > .73) * (u < .5); t.boya(e * (np.abs(np.mod(u * 960 / 900 / .024 + .5, 1) - .5) < .16) * (np.mod(u, .2) > .11) * 1., '#17181C', 0., None, .4); t.boya(m * (u < .5) * ((np.abs(v - .755) < .008) | (np.abs(v - .985) < .008)) * 1., '#17181C', 0., None, .4)
    t.kaydet(D, 'altin_forma')


def altin_sort(D):
    t = Sort('#17181C'); y = yelpaze(t, t.G, t.Y, .098, 0.); t.boya(y * .10, '#8A7440'); altin(t, y * (t.Y < .049)); altin(t, ((t.Y > .058) & (t.Y < .064)) * 1.); altin(t, t.aa(np.abs(t.yan - .012) - .0055) * (t.Y > .064)); altin(t, t.aa(np.abs(t.yan - .026) - .0015) * (t.Y > .064)); t.h += gaussian_filter(y * (t.Y < .049) * 1., 1.2) * .0006; alt_susle(t, ('altin0', []), None, '#8A6A1E'); t.kaydet(D, 'altin_sort')


def altin_etek(D):
    """pililer siyah, her pilinin dibi altın; uçta yelpaze"""
    t = Etek('#17181C'); f = np.mod(t.u * 16, 1); altin(t, ((f < .10) | (f > .80)) * 1.); y = yelpaze(t, t.G, t.Y, t.per / 16, 0.); L = y * (t.Y < .034) * (f > .10) * (f < .80); altin(t, L); t.h += gaussian_filter(L * 1., 1.2) * .0005; altin(t, ((t.Y > .040) & (t.Y < .045)) * 1.); alt_susle(t, ('altin0', []), '#17181C', '#8A6A1E'); t.kaydet(D, 'altin_etek')


def altin_ayakkabi(D):
    t = Ayk('#D8B75E'); altin(t, np.ones_like(t.X)); y = yelpaze(t, t.t * .3, (t.s - .5) * .26 + 1., .045, 0., 3); t.boya(y * .75 * (t.a > .5), '#6E4A0E', .9); t.boya(ss(.80, .84, t.a), '#17181C', 0., None, .5); t.boya(ss(.20, .16, t.t) * (t.a > .1), '#17181C', 0., None, .5); t.kaydet(D, 'altin_ayakkabi')


def altin_raket(D):
    t = Raket('#17181C', '#D8B75E', '#17181C'); altin(t, t.bog * 1.); y = np.abs(np.mod(t.u * 36, 1) - .5) * 2 + t.yy * 1.3; altin(t, t.cer * (y < 1.) * (t.tepe > .42) * 1.); altin(t, t.cer * (np.abs(t.tepe - .40) < .012) * 1.); altin(t, t.cer * (t.yy > .86) * 1.); s = t.sap & (np.mod(t.u * 9.5 + (t.v - .02) / .22, 1) < .12); altin(t, s * 1.); t.kaydet(D, 'altin_raket')


def altin_bant(D):
    t = Bant('#17181C'); altin(t, ((t.v < .16) | (t.v > .84)) * 1.); z = np.abs(np.mod(t.u * 16, 1) - .5) * 2 + np.abs(t.v - .5) * 3.4; altin(t, (z < 1) * 1.); t.kaydet(D, 'altin_bant')


# ============================================================ Boğaz (Nadir): kızıl güneş, köprü, dalgalar
def dalga(X, faz, b, g): return g * (np.sin((X / b + faz) * 2 * math.pi) * .6 + np.abs(np.sin((X / b * .5 + faz) * 2 * math.pi)) * .5)


def bogaz_manzara(t, m, yer, merkez=0., R=.112, kule=.115, tepe=.425):
    """gün batımında köprü: m = hangi parça (maske)"""
    X, Y = t.X - merkez, t.Y; r = np.hypot(X, Y - .30); t.boya(m * np.exp(-np.clip(r - R, 0, 9) / .05) * .55, '#B3262E'); g = ss(.2, .42, Y)[..., None]; t.boya(m * t.aa(r - R - .002), hx('#E2463C') * (1 - g) + hx('#F28A55') * g)
    for q in range(4): y = .215 + q * .022; t.boya(m * t.aa(r - R - .002) * t.aa(np.abs(Y - y) - .0055 + q * .0011), '#2A3F73')
    P = []
    for x in (-kule, kule): P += [serit([(x - .010, .13), (x - .010, tepe)], .0075), serit([(x + .010, .13), (x + .010, tepe)], .0075)] + [serit([(x - .013, y), (x + .013, y)], .006) for y in (.27, .33, .39, .42) if y < tepe]
    kab = lambda x: .245 + (tepe - .255) * (abs(x) / kule) ** 2 if abs(x) <= kule else tepe - .010 - (abs(x) - kule) * 1.55
    P.append(serit([(x, kab(x)) for x in np.linspace(-kule - .115, kule + .115, 90)], .0055)); P.append(serit([(-.36, .212), (0, .222), (.36, .212)], .0105)); P += [serit([(x, .216), (x, kab(x))], .0022) for x in np.arange(-kule - .1, kule + .1, .0143) if kab(x) > .222]
    t.boya(t.cokgen(kay(P, merkez), t.yer(yer)) * m, '#F6F1E7')


def bogaz_forma(D):
    t = Forma('#14213D'); X, Y = t.X, t.Y; k = ss(.16, .60, Y); t.boya(t.govde * 1., hx('#2A3F73') * (1 - k[..., None]) + hx('#0E1730') * k[..., None]); kc = '#F6F1E7'
    bogaz_manzara(t, t.arka * 1., 'arka'); bogaz_manzara(t, t.on * 1., 'on', 0., .098, .150, .345)
    for i, (y, c, b, f) in enumerate(((.165, '#3B5596', .15, .1), (.125, '#B3262E', .13, .45), (.088, '#1C2C56', .15, .8), (.048, '#F6F1E7', .12, .2), (.036, '#14213D', .12, .2))): t.boya(t.govde * t.aa(Y - y - dalga(t.G, f, t.per / 8, .014)), c)
    marti = lambda x, y, s: [serit(yay(x - .017 * s, y - .012 * s, .017 * s, .015 * s, .2, math.pi * .95, 14), .0045 * s), serit(yay(x + .017 * s, y - .012 * s, .017 * s, .015 * s, math.pi * .05, math.pi - .2, 14), .0045 * s)]
    for x, y, s in ((.10, .49, 1.), (.145, .465, .7), (-.12, .50, .8)): t.boya(t.cokgen(marti(x, y, s), t.yer('arka')), kc)
    for x, y, s in ((.085, .44, .9), (.125, .418, .65)): t.boya(t.cokgen(marti(x, y, s), t.yer('on')), kc)
    f2 = np.mod(t.Y / .036, 1); t.boya(t.kol * t.aa((np.abs(f2 - .5) - .2) * .036) * (Y < .075), '#B3262E'); q = t.c.mean(-1); t.h += gaussian_filter(q, 1.4) * .0007 * ~t.sus
    u, v, m = t.yer_sus('kusak'); t.boya(m * 1., '#F6F1E7', 0., 0.)   # denizci yakası: dış kenarda iki lacivert, bir kırmızı şerit; fular ve düğüm kırmızı
    for a, b, c in ((.70, .76, '#14213D'), (.80, .86, '#14213D'), (.90, .955, '#B3262E')): t.boya(m * ss(a - .008, a + .004, v) * ss(b + .008, b - .004, v), c)
    susle(t, None, None, None, '#0E1730'); t.kaydet(D, 'bogaz_forma')


def bogaz_sort(D):
    t = Sort('#14213D')
    for y, c, b, f in ((.105, '#3B5596', .13, .1), (.080, '#B3262E', .12, .45), (.054, '#1C2C56', .13, .8), (.030, '#F6F1E7', .11, .2), (.020, '#14213D', .11, .2)): t.boya(t.aa(t.Y - y - dalga(t.G, f, .98 / 8, .010)), c)
    t.boya(t.aa(np.abs(t.yan - .0) - .012) * (t.Y > .12), '#B3262E'); alt_susle(t, ('#F6F1E7', [(.40, .60, '#B3262E')]), None, '#0E1730'); t.kaydet(D, 'bogaz_sort')


def bogaz_ayakkabi(D):
    t = Ayk('#E9ECEF'); t.boya(ss(.30, .29, t.t) * 1., '#14213D'); y = (1 - t.a) * .13
    for h, c, f in ((.052, '#3B5596', .1), (.038, '#B3262E', .5), (.022, '#14213D', .8)): t.boya(t.aa(y - h - dalga(t.X, f, .075, .0055)), c)
    t.kaydet(D, 'bogaz_ayakkabi')


def bogaz_raket(D):
    t = Raket('#F6F1E7', '#14213D', '#B3262E'); t.boya(t.cer * (t.tepe < .42), '#14213D'); t.boya(t.cer * (np.abs(t.tepe - .45) < .03), '#F6F1E7'); t.boya(t.bog * (np.abs(t.u - .5) < .10), '#B3262E'); t.kaydet(D, 'bogaz_raket')


def bogaz_bant(D):
    t = Bant('#14213D'); t.boya((t.v > .5) * 1., '#7A1E2C'); t.boya((np.abs(t.v - .5) < .10) * 1., '#F6F1E7'); t.kaydet(D, 'bogaz_bant')


# ============================================================ Retro (Efsane): doksanların kortu; iri şekiller, zikzak, nokta
def retro_sekil(t, yer, X, Y, m, tohum, kutu, n, bos=None):
    r = np.random.default_rng(tohum); renk = ['#2BB3A3', '#E8508F', '#FFC83D', '#2B2F6B']; yerl = []
    for i in range(n * 30):
        x, y = r.uniform(kutu[0], kutu[1]), r.uniform(kutu[2], kutu[3])
        if any(math.hypot(x - a, y - b) < .052 for a, b in yerl) or (bos and bos(x, y)): continue
        yerl.append((x, y)); c = renk[len(yerl) % 4]; k = len(yerl) % 5; a = r.uniform(0, 6.28)
        if k == 0: P = [don([(-.018, -.012), (.018, -.012), (0, .02)], a, 1, x, y)]
        elif k == 1: P = [don(serit([((i - 2.5) * .011, .008 * (1 if i % 2 else -1)) for i in range(6)], .006), a, 1, x, y)]
        elif k == 2: P = [don(yay(0, 0, .016, .016, 0, 6.3, 30) + yay(0, 0, .010, .010, 6.3, 0, 30), 0, 1, x, y)]
        elif k == 3: P = [don(serit([(-.017, 0), (.017, 0)], .007), a, 1, x, y), don(serit([(0, -.017), (0, .017)], .007), a, 1, x, y)]
        else: P = [('d', x + (i % 3 - 1) * .011, y + (i // 3 - 1) * .011, .0028) for i in range(9)]
        t.boya(t.cokgen(P, yer) * m, c)
        if len(yerl) >= n: break


def retro_forma(D):
    t = Forma('#F6F1E7'); X, Y = t.X, t.Y
    # sırtta büyük daire + üçgen + zikzak; önde çapraz blok
    A = t.arka; t.boya(A * t.aa(np.hypot(X + .045, Y - .345) - .135), '#2BB3A3'); t.boya(t.cokgen([[(-.02, .10), (.235, .10), (.235, .40)]], t.yer('arka')) * A, '#E8508F'); m = A * (np.hypot(X + .045, Y - .345) < .135) * (np.mod((X + Y) / .022, 1) < .38); t.boya(m * t.aa(np.hypot(X + .045, Y - .345) - .135) * ((X * .64 - Y * -.77) < .20), '#F6F1E7')
    t.boya(t.cokgen([serit([(-.24 + i * .052, .215 + (.042 if i % 2 else 0)) for i in range(11)], .021)], t.yer('arka')) * A, '#2B2F6B'); r = np.hypot(X - .12, Y - .43); t.boya(A * t.aa(r - .045), '#FFC83D'); t.boya(t.cokgen(kay(top_dikis(.045), .12, .43, .5), t.yer('arka')) * (r < .045), '#F6F1E7')
    for i in range(5):
        for j in range(4): t.boya(A * t.aa(np.hypot(X + .19 - i * .026, Y - .135 - j * .0 - (j - 1) * .026) - .006), '#2B2F6B')
    O = t.on; t.boya(t.cokgen([[(-.33, .24), (-.33, .42), (.33, .20), (.33, .02)]], t.yer('on')) * O, '#2BB3A3'); t.boya(t.cokgen([[(-.33, .20), (-.33, .24), (.33, .02), (.33, -.02)]], t.yer('on')) * O, '#E8508F'); t.boya(t.cokgen([serit([(-.30 + i * .05, .445 - (i * .05) * .333 + (.03 if i % 2 else 0)) for i in range(13)], .012)], t.yer('on')) * O, '#2B2F6B')
    for p, q in (('kolr', t.px < 512 * SS), ('koll', t.px >= 512 * SS)): t.boya(t.kol * q * 1., '#E8508F' if p == 'kolr' else '#2BB3A3'); retro_sekil(t, t.yer(p), X, Y, t.kol * q, 3 if p == 'kolr' else 5, (-.2, .2, .03, .11), 16)
    t.boya(t.kol * (Y < .030), '#FFC83D'); t.boya(t.govde * (Y < .034), '#2B2F6B'); t.h += gaussian_filter((np.abs(t.c - hx('#F6F1E7')).sum(-1) > .2) * (~t.sus) * 1., 1.4) * .0007
    susle(t, ('#2B2F6B', [(.40, .56, '#FFC83D')]), None, None, '#D9D2C0'); u, v, m = t.yer_sus('yaka'); t.h += m * .0007 * np.sin(u * 504 / 900 / .0042 * 2 * math.pi); t.kaydet(D, 'retro_forma')


def retro_sort(D):
    t = Sort('#2BB3A3'); t.boya(t.cokgen([[(-.25, 0), (-.25, .13), (-.05, 0)], [(.25, 0), (.25, .13), (.05, 0)]], lambda x, y: ((K.S_ON * SS + x * t.P), t.H - 1 - (K.S_Y * SS + y * t.P))) , '#E8508F'); t.boya(t.cokgen([[(-.25, 0), (-.25, .13), (-.05, 0)], [(.25, 0), (.25, .13), (.05, 0)]], lambda x, y: ((K.S_ARKA * SS + x * t.P), t.H - 1 - (K.S_Y * SS + y * t.P))), '#E8508F')
    d = np.abs(t.Y - (.13 - (.25 - np.abs(t.X)) * .65)) ; t.boya(t.aa(d - .008), '#F6F1E7'); f = np.hypot(np.mod(t.X / .03, 1) - .5, np.mod(t.Y / .03, 1) - .5) * .03; t.boya(t.aa(f - .0045) * (t.Y > .17), '#F6F1E7'); t.boya((t.Y < .012 + 0 * t.Y) * 1., '#FFC83D'); alt_susle(t, ('#FFC83D', [(.35, .65, '#2B2F6B')]), None, '#1E8478'); t.kaydet(D, 'retro_sort')


def retro_ayakkabi(D):
    t = Ayk('#2BB3A3'); t.boya((t.t < .24) * 1., '#E8508F'); t.boya((t.t > .84) * 1., '#FFC83D'); t.boya(t.aa(np.abs(t.a - .72 - .10 * (np.abs(np.mod(t.t * 9, 1) - .5) * 2 - .5)) * .13 - .0045) * ((t.t > .24) & (t.t < .84)), '#F6F1E7'); t.boya(ss(.90, .91, t.a), '#2B2F6B'); t.kaydet(D, 'retro_ayakkabi')


def retro_raket(D):
    t = Raket('#F6F1E7', '#2BB3A3', '#E8508F'); t.boya(t.cer * (t.tepe < .33), '#2BB3A3'); t.boya(t.cer * (np.abs(t.tepe - .52) < .05), '#FFC83D'); t.boya(t.cer * (np.abs(t.tepe - .36) < .022), '#2B2F6B'); z = np.abs(np.mod(t.u * 30, 1) - .5) * 2; t.boya(t.cer * (t.tepe > .60) * (np.abs(t.yy - .25 - z * .5) < .13), '#F6F1E7'); t.boya(t.bog * (np.mod(t.u * 12, 1) < .4) * (np.abs(t.u - .5) < .22), '#FFC83D'); t.kaydet(D, 'retro_raket')


def retro_bant(D):
    t = Bant('#E8508F'); z = np.abs(np.mod(t.u * 11, 1) - .5) * 2; t.boya(t.aa((np.abs(t.v - .25 - z * .5) - .13) * .25), '#F6F1E7'); t.boya(((t.v < .12) | (t.v > .88)) * 1., '#2BB3A3'); t.kaydet(D, 'retro_bant')


# ============================================================ Gece seansı (Nadir): projektörler, neon kort
def gece_forma(D):
    t = Forma('#10163A'); X, Y = t.X, t.Y; k = np.where(t.kol, ss(.02, .085, Y) * .92, ss(.05, .55, Y)); t.boya(np.ones_like(X), hx('#4B2A7A') * (1 - k[..., None]) + hx('#0B0F2C') * k[..., None])
    r = np.random.default_rng(4); t.boya(t.cokgen([('d', r.uniform(-.27, .27), r.uniform(.30, .60), r.uniform(.0008, .0024)) for _ in range(90)], t.yer('arka')) + t.cokgen([('d', r.uniform(-.27, .27), r.uniform(.25, .60), r.uniform(.0008, .0022)) for _ in range(70)], t.yer('on')), '#FFFFFF', None, .5)
    A = t.govde
    for x, a in ((-.165, .62), (.165, -.62)):   # projektör huzmeleri
        dx, dy = X - x, .515 - Y; u = dx * math.cos(a) - dy * math.sin(a); v = dx * math.sin(a) + dy * math.cos(a); t.boya(A * t.arka * np.clip(1 - np.abs(u) / (.012 + v.clip(0) * .30), 0, 1) ** .8 * (v > 0) * ss(.50, .0, v) * .62, '#C9BFFF', None, .18)
        t.boya(t.cokgen([serit([(x - .036, .50), (x + .036, .50), ], .004), serit([(x, .515), (x, .30)], .005)] + [serit([(x - .036, .512 + q * .017), (x + .036, .512 + q * .017)], .012) for q in range(3)], t.yer('arka')) * 1., '#1E1748'); t.boya(t.cokgen([('d', x + (i - 1.5) * .019, .512 + q * .017, .0066) for i in range(4) for q in range(3)], t.yer('arka')), '#FFF8D8', None, .9)
    # neon kort (perspektif): taban çizgisi etekte, file ortada
    pr = lambda x, z: (x / (1 + z * 1.05), .035 + .245 * (1 - 1 / (1 + z * 1.05)) / (1 - 1 / 2.05)); cz = []
    for x in (-.255, -.19, .19, .255): cz.append(serit([pr(x, q) for q in np.linspace(0, 1, 9)], np.linspace(.0075, .0036, 9)))
    for z, w in ((0, .0085), (.27, .0065), (.73, .0045), (1., .0045)): b = .255 if z in (0, 1.) else .19; cz.append(serit([pr(-b, z), pr(b, z)], w))
    cz.append(serit([pr(0, .27), pr(0, .73)], .005)); L = t.cokgen(cz, t.yer('arka')); H = np.clip(gaussian_filter(L, 11) * 2.2, 0, 1); t.boya(H * .55 * t.arka, '#7FBF1F', None, .30); t.boya(L * t.arka, '#D7F23C', None, .95)
    f = [serit([pr(-.29, .5), pr(.29, .5)], .004)] + [serit([(pr(x, .5)[0], pr(x, .5)[1]), (pr(x, .5)[0], pr(x, .5)[1] + .026)], .0012) for x in np.linspace(-.29, .29, 44)] + [serit([(pr(-.29, .5)[0], pr(0, .5)[1] + .026), (pr(.29, .5)[0], pr(0, .5)[1] + .026)], .0045)]; t.boya(t.cokgen(f, t.yer('arka')), '#F1ECFF')
    # önde iki neon çizgi ve hilal gibi top
    for q, w in ((0, .010), (.022, .004)): d = np.abs(Y - .23 - X * .55 - q) - w / 2; t.boya(t.on * np.exp(-np.clip(d, 0, 9) / .012) * .35, '#7FBF1F', None, .2); t.boya(t.on * t.aa(d), '#D7F23C', None, .95)
    t.boya(t.kol * (np.abs(Y - .022) < .0035), '#D7F23C', None, .95); kabart(t, .0010, (t.e > .6) * 1.); t.h += ~t.sus * .00022 * np.sin((X + Y) / .0045 * 2 * math.pi) * np.sin((X - Y) / .0045 * 2 * math.pi)
    susle(t, ('#10163A', [(.40, .455, '#D7F23C')]), ('#0B0F2C', []), None, '#0B0F2C'); u, v, m = t.yer_sus('yaka'); t.e = np.where(m & (v > .40) & (v < .455), .95, t.e); u, v, m = t.yer_sus('kara'); t.boya(m * 1., '#D7F23C', 0., .95)
    u, v, m = t.yer_sus('pat'); q = np.abs(u - .5); dis = np.mod(v * 200 / 900 / .0062 + .5 * (u > .5), 1) < .52; t.boya(m * (q < .13) * dis * 1., '#C9CED6', 1., 0., .8); t.h += m * (q < .13) * dis * .0012 + m * (q > .30) * .0006; t.boya(m * (np.abs(q - .36) < .035) * 1., '#D7F23C', 0., .9)
    u, v, m = t.yer_sus('dugme'); t.boya(m * 1., '#D7F23C', 0., .8, .6); t.kaydet(D, 'gece_forma')


def gece_sort(D):
    t = Sort('#10163A'); k = ss(0, .3, t.Y); t.boya(np.ones_like(t.X), hx('#3A2166') * (1 - k[..., None]) + hx('#0B0F2C') * k[..., None]); d = np.abs(t.yan - .020) - .005; t.boya(np.exp(-np.clip(d, 0, 9) / .012) * .4, '#7FBF1F', None, .2); t.boya(t.aa(d), '#D7F23C', None, .95); t.boya(t.aa(np.abs(t.yan - .038) - .0018), '#D7F23C', None, .9); kabart(t, .0010, (t.e > .6) * 1.); alt_susle(t, ('#0B0F2C', [(.44, .56, '#D7F23C')]), None, '#0B0F2C'); t.kaydet(D, 'gece_sort')


def gece_ayakkabi(D):
    t = Ayk('#4B2A7A'); k = t.t[..., None]; t.boya(np.ones_like(t.X), hx('#1B1F3B') * (1 - k) + hx('#6A3FB0') * k); d = np.abs(t.a - .70 + .22 * (t.t - .5)) * .13 - .0035; m = (t.t > .16) & (t.t < .9); t.boya(np.exp(-np.clip(d, 0, 9) / .008) * .4 * m, '#7FBF1F', None, .2); t.boya(t.aa(d) * m, '#D7F23C', None, .95); t.boya(ss(.91, .92, t.a), '#D7F23C', None, .7); t.kaydet(D, 'gece_ayakkabi')


def gece_raket(D):
    t = Raket('#10163A', '#D7F23C', '#1B1F3B'); t.boya(t.cer * 1., hx('#0F1330') * t.tepe[..., None] + hx('#5B34A0') * (1 - t.tepe[..., None])); t.boya(t.cer * (np.abs(t.yy - .55) < .10) * (t.tepe < .72), '#D7F23C', None, .95); t.boya(t.bog * (np.abs(t.u - .5) < .3) * 1., '#1B1F3B'); s = t.sap & (np.mod(t.u * 9.5 + (t.v - .02) / .22, 1) < .10); t.boya(s * 1., '#D7F23C', None, .8); t.kaydet(D, 'gece_raket')


def gece_bant(D):
    t = Bant('#7A4E9E'); t.boya(np.ones_like(t.u), '#3A2166'); t.boya(t.aa((np.abs(t.v - .5) - .13) * .25), '#D7F23C', None, .9); t.kaydet(D, 'gece_bant')


# ============================================================ Toprak ustası (Nadir): sıçrayan toprak, sırtta kort köşesi ve top izi
def leke(t, X, Y, n, tohum, merkez, yay_, boy=(.002, .02)):
    """toprak sıçraması: merkezden dışa savrulan damlalar"""
    r = np.random.default_rng(tohum); o = []
    for _ in range(n): a = r.uniform(0, 2 * math.pi); u = r.beta(1.2, 2.4) * yay_; s = boy[0] + (boy[1] - boy[0]) * r.beta(1, 7) * (1.2 - u / yay_); x, y = merkez[0] + math.cos(a) * u, merkez[1] + math.sin(a) * u * .8; o.append(('d', x, y, s)); o.append(don(yaprak(s * r.uniform(1.5, 5), s * .55), a, 1, x, y))
    return o


def toprak_forma(D):
    t = Forma('#A8432A'); X, Y = t.X, t.Y; k = ss(.05, .55, Y)[..., None]; k = np.where(t.kol[..., None], ss(.052, .062, Y)[..., None] * .86, k); t.boya(np.ones_like(X), hx('#8E3520') * (1 - k) + hx('#F08A4B') * k); n = gurultu(t.H, t.W, 9 * SS, 3, 3); t.c *= (.93 + .14 * n)[..., None]
    # sırtta taban çizgisiyle yan çizginin köşesi, çizgide top izi
    A = t.arka; L = t.cokgen([serit([(-.30, .165), (.105, .345)], .020), serit([(.105, .345), (.24, .06)], .016), serit([(-.30, .300), (.030, .450)], .010)], t.yer('arka')); as_ = ss(.30, .52, gurultu(t.H, t.W, 7 * SS, 8, 3)); t.boya(L * (.55 + .45 * as_), '#F4EEDF')
    a = -.35; x, y = X - .005, Y - .262; u, v = x * math.cos(a) + y * math.sin(a), -x * math.sin(a) + y * math.cos(a); iz = np.hypot(u / .078, v / .046); t.boya(A * t.aa((iz - 1) * .045), '#5E2212'); t.boya(A * t.aa((np.abs(iz - 1.05) - .10) * .045), '#F9B47E')
    t.boya(np.clip(t.cokgen(leke(t, X, Y, 80, 5, (.005, .262), .27), t.yer('arka')), 0, 1), '#FFC08C'); t.boya(np.clip(t.cokgen(leke(t, X, Y, 50, 9, (.005, .262), .20), t.yer('arka')), 0, 1), '#6E2916')
    t.boya(t.cokgen(leke(t, X, Y, 200, 6, (-.06, .02), .34), t.yer('on')), '#FFD0A3'); t.boya(t.cokgen(leke(t, X, Y, 90, 7, (-.06, .02), .30), t.yer('on')), '#5E2212'); t.boya(t.govde * (Y < .028) * 1., '#5E2212')
    t.boya(t.kol * (Y < .036) * 1., '#F4EEDF'); t.boya(t.kol * (np.abs(Y - .018) < .0035), '#A8432A'); dokuma(t, ~t.sus * 1.); t.h += t.arka * (gaussian_filter(L, 1.5) * .0006 - t.aa((iz - 1) * .045) * .0010)
    susle(t, ('#F4EEDF', [(.335, .36, '#A8432A')]), ('#F4EEDF', [(.0, .14, '#C25A2B'), (.86, 1.02, '#C25A2B')]), '#9A6B42', '#6E2916'); u, v, m = t.yer_sus('kusak'); m = m & (u < .11); t.boya(m * 1., '#B9512E', 0., 0.); t.boya(m * (v > .84) * 1., '#F4EEDF'); X_, Y_ = (u - .05) * 960 / 900, (v - .42) * 120 / 900; t.boya(m * t.aa(np.hypot(X_, Y_) - .021) * 1., '#F4EEDF'); [t.boya(m * t.aa(np.hypot(X_, Y_) - .021) * t.aa(np.abs(np.hypot(X_ - q * .026, Y_) - .020) - .0014), '#8E3520') for q in (-1, 1)]; t.h += m * (v > .84) * .0004
    q = np.minimum(np.minimum(u * 960, 96 - u * 960), np.minimum(v * 120, 120 - v * 120)); t.h += m * np.exp(-((q - 6) / 1.1) ** 2) * (np.mod(t.px / SS + t.py / SS, 5) < 3) * .0007; dokuma(t, m * 1.); t.kaydet(D, 'toprak_forma')


def toprak_sort(D):
    t = Sort('#F4EEDF')
    for i, x0 in enumerate((K.S_ON, K.S_ARKA)):
        y = lambda x, y_: (x0 * SS + x * t.P, t.H - 1 - (K.S_Y * SS + y_ * t.P))
        for s in (-1, 1): t.boya(t.cokgen(leke(t, 0, 0, 120, 3 + i * 2 + s, (s * .20, .0), .17, (.002, .017)), y), '#C25A2B'); t.boya(t.cokgen(leke(t, 0, 0, 40, 13 + i * 2 + s, (s * .20, .0), .13, (.002, .013)), y), '#8E3520')
    t.boya(ss(.035, 0, t.Y) * .9, '#A8432A'); t.boya(t.aa(t.yan - .014), '#A8432A'); t.boya(((t.Y > .038) & (t.Y < .043)) * 1., '#8E3520'); dokuma(t, 1.); alt_susle(t, ('#A8432A', [(.42, .58, '#F4EEDF')]), None, '#D9C9A8'); t.kaydet(D, 'toprak_sort')


def toprak_ayakkabi(D):
    t = Ayk('#F4EEDF'); n = gurultu(t.H, t.W, 40, 6); k = np.clip(ss(.30, .95, t.a) + (n - .5) * .9, 0, 1); t.boya(ss(.35, .55, k), '#D9743C'); t.boya(ss(.70, .80, k), '#A8432A'); r = np.random.default_rng(3); L = [('d', r.uniform(0, .3), r.uniform(-.13, .13), r.uniform(.0006, .003)) for _ in range(160)]; t.boya(t.cokgen(L, lambda x, y: (x * t.P * SS * 512 / 300 / SS, (y / .26 + .5) * t.H)), '#A8432A'); t.kaydet(D, 'toprak_ayakkabi')


def toprak_raket(D):
    t = Raket('#4A2A1A', '#4A2A1A', '#E2703A'); n = gurultu(t.H, t.W, 22, 6, 3); t.boya(t.cer * ss(.52, .60, n - .25 * (t.tepe - .5)), '#A8432A'); t.boya(t.cer * (np.abs(t.tepe - .45) < .03), '#F4EEDF'); t.boya(t.cer * (t.tepe < .40), '#4A2A1A'); t.boya(t.cer * (t.tepe < .40) * ss(.60, .66, n), '#E2703A'); t.boya(t.bog * ss(.62, .68, n), '#E2703A'); t.kaydet(D, 'toprak_raket')


def toprak_bant(D):
    t = Bant('#A8432A'); n = gurultu(t.H, t.W, 14, 6, 3); t.boya(ss(.55, .62, n), '#FFD0A3'); t.boya((np.abs(t.v - .5) < .09) * 1., '#F4EEDF'); t.kaydet(D, 'toprak_bant')


# ============================================================ Kulüp klasik (Klasik): örgü yelek, sırtta kulüp arması
def orgu(t, X, Y, w=.030):
    """saç örgüsü triko: kabartma çarpanı (.8–1.05)"""
    u = np.mod(X / w, 1); j = np.floor(X / w); k = np.mod(j, 3) == 1; f = Y / (w * 1.5) * 2 * math.pi; a = np.where(np.sin(f) > 0, u, 1 - u); orta = .5 + .26 * np.sin(f / 2 * 2); d1, d2 = np.abs(u - orta), np.abs(u - (1 - orta)); ust = np.cos(f) > 0; h = np.where(ust, np.maximum(ss(.24, .0, d1), .75 * ss(.24, .0, d2)), np.maximum(ss(.24, .0, d2), .75 * ss(.24, .0, d1))); dz = .5 + .5 * np.cos((u * 4) * 2 * math.pi); return np.where(k, .80 + .24 * h, .90 + .10 * dz)


def susle(t, yaka=None, pat=None, dugme=None, astar='#222222', kusak=None):
    """yaka, pat, düğme, astar, kuşak: (taban rengi, [(v0, v1, renk, metal, kabartma)])"""
    for ad, x in (('yaka', yaka), ('pat', pat), ('kusak', kusak)):
        if not x: continue
        u, v, m = t.yer_sus(ad); t.boya(m * 1., x[0], 0., 0.)
        for (a, b, c, *k) in x[1]:
            w = u if ad == 'pat' else v; altin(t, m * ((w > a) & (w < b))) if c == 'altin' else t.boya(m * ((w > a) & (w < b)) * 1., c)
    if dugme: u, v, m = t.yer_sus('dugme'); altin(t, m * 1.) if dugme == 'altin' else t.boya(m * 1., dugme, 0., 0., .5)
    if dugme:
        for x, y in ((-.11, -.11), (.11, .11), (-.11, .11), (.11, -.11)): t.boya(m * (np.hypot(u - .5 - x, v - .5 - y) < .055), '#2A1E0A', 0.)
    u, v, m = t.yer_sus('astar'); t.boya(m * 1., astar, 0., 0.)


def kulup_forma(D):
    """krem polo: yeşil yakada altın çizgi, göğüste kabartma arma, sırtta büyük kulüp arması"""
    t = Forma('#F4EEDF'); X, Y = t.X, t.Y
    def cizgi(m, d):
        for a, b, c in ((0, .020, '#0F3B29'), (.026, .034, '#D8B75E'), (.040, .046, '#0F3B29')): t.boya(m * ((d > a) & (d < b)) * 1., c)
    cizgi(t.govde, Y - .020); t.boya(t.kol * (Y < .0235) * 1., '#0F3B29'); t.boya(t.kol * ((Y > .010) & (Y < .0145)) * 1., '#D8B75E')
    r = np.hypot(X, Y - .385); t.boya(t.arka * t.aa(r - .098), '#0F3B29', yuk=.0008); altin(t, t.arka * t.aa(np.abs(r - .089) - .0032)); t.h += t.arka * t.aa(np.abs(r - .089) - .0032) * .0007; L = t.cokgen(kay(raket_motif(.145), .044, .325, .62) + kay(raket_motif(.145), -.044, .325, -.62), t.yer('arka')); t.boya(L, '#F4EEDF'); t.h += gaussian_filter(L, 1.5) * .0009; t.boya(t.cokgen([('d', 0, .335, .0125)], t.yer('arka')), '#D7F23C')
    r = np.hypot(X - .085, Y - .455); t.boya(t.on * t.aa(r - .027), '#0F3B29', yuk=.0010); altin(t, t.on * t.aa(np.abs(r - .0245) - .0016)); L = t.cokgen(kay(raket_motif(.040), .097, .440, .62) + kay(raket_motif(.040), .073, .440, -.62), t.yer('on')); altin(t, L); t.h += gaussian_filter(L, 1.2) * .0008
    susle(t, ('#0F3B29', [(.36, .385, 'altin'), (.325, .335, '#F4EEDF')]), ('#F4EEDF', [(0, .16, '#0F3B29'), (.84, 1.02, '#0F3B29')]), 'altin', '#D9D2C0'); t.kaydet(D, 'kulup_forma')


def kulup_sort(D):
    t = Sort('#0F3B29'); t.boya(t.aa(t.yan - .022), '#F4EEDF'); t.boya(t.aa(np.abs(t.yan - .029) - .003), '#D8B75E'); t.boya(((t.Y > .012) & (t.Y < .022)) * 1., '#F4EEDF'); alt_susle(t, ('#0F3B29', [(.4, .6, 'altin')]), None, '#0A2A1D'); t.kaydet(D, 'kulup_sort')


def alt_susle(t, kemer, ic=None, astar='#222222'):
    """şort ve etek dokusunun üstü: kemer (taban, [(v0, v1, renk)]), iç şort rengi, astar"""
    def k(ad): x, y, w, h = YER2[ad]; u, v = (t.px / SS - x) / w, (t.py / SS - y) / h; return u, v, (u > -.02) & (u < 1.02) & (v > -.12) & (v < 1.12)
    u, v, m = k('kemer'); altin(t, m * 1.) if kemer[0] == 'altin0' else t.boya(m * 1., kemer[0], 0., 0.)
    for a, b, c in kemer[1]: q = m * ((v > a) & (v < b)); altin(t, q * 1.) if c == 'altin' else t.boya(q * 1., c)
    t.h += m * .0006 * np.sin(u * 1008 / 920 / .0042 * 2 * math.pi) * (SS > 0); u, v, m = k('ic'); t.boya(m * 1., ic or (kemer[0] if kemer[0][0] == '#' else '#17181C'), 0., 0.); u, v, m = k('astar'); t.boya(m * 1., astar, 0., 0.)


def kulup_etek(D):
    t = Etek('#F4EEDF'); Y = t.Y; t.boya(((Y > .012) & (Y < .034)) * 1., '#0F3B29'); altin(t, ((Y > .040) & (Y < .047)) * 1.); alt_susle(t, ('#0F3B29', [(.40, .60, 'altin')]), '#0F3B29', '#D9D2C0'); t.kaydet(D, 'kulup_etek')


def kulup_ayakkabi(D):
    t = Ayk('#F4EEDF'); t.boya((t.t < .17) * 1., '#0F3B29'); m = (t.t > .22) & (t.t < .42)
    for q in range(3): t.boya(t.aa(np.abs(t.t - .27 - q * .055 - t.a * .07) * .3 - .0042) * (t.a > .42) * (t.a < .93), '#0F3B29' if q != 1 else '#D8B75E')
    t.boya(ss(.93, .94, t.a), '#0F3B29'); t.kaydet(D, 'kulup_ayakkabi')


def deri(t, seed=3, k=.00016): t.h += t.saya * (gurultu(t.H, t.W, 7 * SS, seed, 2) - .5) * k * 2


def ayk_ortak(t, panel, burun, topuk, goz=5, halka='#D8B75E', metal=1., file=True):
    """tenis ayakkabısının panelleri: yan file, burun koruması, topuk kapağı, bağcık paneli, kuşgözü"""
    if file: t.file((t.a > .34) & (t.a < .86) & (t.t > .16) & (t.t < .84) & t.saya)
    t.panel((t.a - (.80 - .12 * np.sin(t.t * math.pi) + .10 * ss(.6, .9, t.t))) * .125, panel); t.panel(np.minimum((t.t - .835 - .055 * (1 - t.a) ** 2) * .306, 9.), burun, .0014); t.panel((.225 - .10 * (t.a - .5) - t.t) * .306, topuk, .0013)
    ey = np.minimum(np.minimum((.56 - t.a) * .125, (t.a - .20) * .125), np.minimum((t.t - .405) * .306, (.775 - t.t - .05 * t.a) * .306)); t.panel(ey, panel, .0015)
    for k in range(goz + 1):
        x = .47 + k * (.235 / goz); r = np.hypot((t.t - x) * .306, (t.a - .335) * .125); t.boya(t.aa(r - .0040) * t.saya, halka, metal, 0., .8, yuk=.0018); t.boya(t.aa(r - .0020) * t.saya, '#1A1410', 0., 0., .2); t.h -= t.aa(r - .0020) * t.saya * .0016


def kulup_ayk(D):
    """krem deri kort ayakkabısı: yeşil topuk, altın kuşgözü, yanda küçük defne deliği sırası"""
    t = Ayk2('#F4EEDF'); deri(t); ayk_ortak(t, '#F7F2E6', '#F4EEDF', '#0F3B29', file=False)
    for q in range(3):
        for k in range(9): r = np.hypot((t.t - .275 - q * .032 - k * .0085) * .306, (t.a - .80 + k * .042) * .125); t.boya(t.aa(r - .00115) * t.saya, '#0F3B29', 0.); t.h -= t.aa(r - .0013) * t.saya * .0010
    altin(t, t.saya * t.aa((np.abs(t.t - .238 + .10 * (t.a - .5)) - .0042) * .306)); t.bitir('#F6F1E7', '#C98F52', '#FFFFFF', '#F4EEDF', '#0F3B29', '#0F3B29', ('#F6F1E7', [(.80, .86, '#0F3B29'), (.75, .775, 'altin')])); t.kaydet(D, 'kulup_ayk')


def lav_ayk(D):
    """taş kabuklu saya, dipten yükselen kor; taban yanında akan lav"""
    t = Ayk2('#1A1A1E'); d, i, N = voronoi(t.X, (t.s - .5) * .26, 120, (-.01, .32, -.14, .14), 3); ton = np.random.default_rng(8).random(len(N)).astype(np.float32)[i]; S = t.saya * 1.; t.boya(S, hx('#151518') * (1 - ton[..., None]) + hx('#302E35') * ton[..., None], 0., 0., .5); t.c *= (1 - S * (1 - (.55 + .45 * ss(0, .003, d))))[..., None]
    isi = np.clip(ss(.42, 1., t.a) * 1.1 * (.5 + .9 * gurultu(t.H, t.W, 60, 5)), 0, 1) * S; e, c = t.e.copy(), t.c.copy(); catlak(t, t.X, t.Y, d, isi, .0026); t.e = np.where(t.saya, t.e, e); t.c = np.where(t.saya[..., None], t.c, c); t.h += S * (ss(0, .0042, d) * .0021 + gurultu(t.H, t.W, 10 * SS, 4, 3) * .0007)
    ey = np.minimum(np.minimum((.52 - t.a) * .125, (t.a - .20) * .125), np.minimum((t.t - .415) * .306, (.765 - t.t) * .306)); t.panel(ey, '#101013', .0024, par=.5)
    for k in range(6): r = np.hypot((t.t - .47 - k * .047) * .306, (t.a - .335) * .125); t.boya(t.aa(r - .0040) * t.saya, '#FF6A1A', 0., .8, yuk=.0022)
    t.bitir('#151518', '#D0342C', '#FF6A1A', '#1A1A1E', '#7A1E0C', None, ('#1A1A1E', [(.78, .84, '#FF6A1A')])); u, v, m = t.yer('yan'); n = gurultu(t.H, t.W, 34 * SS, 12, 3); w = ss(.12, .0, np.abs(v - .62 - (n - .5) * .5)) * m; t.boya(w * .9, '#C4230E', 0., .6); t.boya(ss(.05, .0, np.abs(v - .62 - (n - .5) * .5)) * m, '#FFB04A', 0., .95); t.kaydet(D, 'lav_ayk')


def altin_ayk(D):
    """siyah süet bilekli, altın burun ve topuk, yanda kabartma güneş"""
    t = Ayk2('#1B1C21'); t.h += t.saya * (gurultu(t.H, t.W, 3 * SS, 5, 2) - .5) * .0004; ayk_ortak(t, '#1F2026', '#D8B75E', '#D8B75E', 6, file=False); m = np.maximum(ss(-.0004, .0007, (t.t - .835 - .055 * (1 - t.a) ** 2) * .306), ss(-.0004, .0007, (.225 - .10 * (t.a - .5) - t.t) * .306)) * t.saya; altin(t, m)
    x, y = (t.t - .33) * .306, (.88 - t.a) * .125; r = np.hypot(x, y); a = np.arctan2(x, y); f = np.abs(np.mod(a / math.pi * 13 + .5, 1) - .5) * math.pi / 13 * r; k = np.clip(t.aa(f - .0016 * ss(.004, .04, r) - .0002) * (r > .013) * (r < np.where(np.mod(np.round(a / math.pi * 13), 2) == 0, .046, .034)) * (np.abs(a) < math.pi / 2) + t.aa(np.abs(r - .0105) - .0009) * (y > 0), 0, 1) * t.saya * (t.t > .24) * (t.t < .60); altin(t, k); t.h += gaussian_filter(k, 1.4) * .0007
    t.bitir('#D8B75E', '#17181C', '#E9CF7C', '#1B1C21', '#8A6A1E', None, ('#17181C', [(.76, .90, 'altin')])); u, v, m = t.yer('yan'); altin(t, m * (v > .32)); t.boya(m * (np.abs(np.mod(u * 60, 1) - .5) * 2 + np.abs(v - .62) * 7 < 1) * 1., '#17181C', 0., 0., .4); u, v, m = t.yer('bag'); altin(t, m * 1.); t.kaydet(D, 'altin_ayk')


def temel_forma(D):
    """düz tişörtün boş baskısı: yalnız dikiş ve kıvrım dokusu için"""
    t = Forma('#FFFFFF'); t.kaydet(D, 'temel_forma')


def temel_sort(D): t = Sort('#FFFFFF'); t.kaydet(D, 'temel_sort')
def temel_etek(D): t = Etek('#FFFFFF'); t.kaydet(D, 'temel_etek')


def temel_ayk(D):
    """düz renk ayakkabının dokusu: alfa = seçilen rengin boyadığı yer (saya); taban, bağcık, çorap beyaz kalır"""
    t = Ayk2('#FFFFFF'); deri(t); ayk_ortak(t, '#F2F2F2', '#E6E6E6', '#DADADA', 6, '#C9CED6', 1.); t.bitir('#F6F4EE', '#D9D4C8', '#FFFFFF', '#F1EFEA', '#C9C5BB', None, ('#F6F4EE', [(.80, .86, '#D9D4C8')])); t.kaydet(D, 'temel_ayk')
    im = Image.open(f'{D}/temel_ayk.png').convert('RGBA'); a = t.saya.reshape(t.H // SS, SS, t.W // SS, SS).mean((1, 3)); im.putalpha(Image.fromarray((np.asarray(a) * 255).astype(np.uint8))); im.save(f'{D}/temel_ayk.png', optimize=True)


def gumus_ayk(D):
    t = Ayk2('#C9CED6'); gumus(t, t.saya * 1.); deri(t); ayk_ortak(t, '#DDE2E9', '#C9CED6', '#14213D', 6, '#14213D', 0.); gumus(t, t.saya * ss(-.0004, .0007, (t.t - .835 - .055 * (1 - t.a) ** 2) * .306)); t.bitir('#F6F1E7', '#14213D', '#14213D', '#DDE2E9', '#14213D', '#14213D', ('#F6F1E7', [(.80, .86, '#14213D')])); t.kaydet(D, 'gumus_ayk')


def toprak_etek(D):
    t = Etek('#F4EEDF'); L = [('d', x, y, q) for x, y, q in np.random.default_rng(5).uniform((0, 0, .0015), (1.08, .11, .008), (260, 3)) if y < .10 * (1 - q * 60)]; t.boya(t.cokgen(L, lambda x, y: ((12 * SS + x * t.P), t.H - 1 - (20 * SS + y * t.P))), '#C25A2B'); t.boya(ss(.045, .01, t.Y) * 1., '#A8432A'); t.boya(((t.Y > .050) & (t.Y < .054)) * 1., '#8E3520'); f = np.mod(t.u * 14, 1); t.boya(((f < .10) | (f > .82)) * .9, '#D9743C'); dokuma(t, 1.); alt_susle(t, ('#A8432A', [(.42, .58, '#F4EEDF')]), '#A8432A', '#D9C9A8'); t.kaydet(D, 'toprak_etek')


def gece_etek(D):
    t = Etek('#10163A'); uc = .290 * (1 - .74 - .26 * np.mod(t.u + .90, 1)); y = t.Y - uc; k = ss(0, .22, y)[..., None]; t.boya(np.ones_like(t.X), hx('#4B2A7A') * (1 - k) + hx('#0B0F2C') * k)
    for a, w in ((.020, .010), (.038, .004)): d = np.abs(y - a) - w / 2; t.boya(np.exp(-np.clip(d, 0, 9) / .011) * .4, '#7FBF1F', None, .2); t.boya(t.aa(d), '#D7F23C', None, .95)
    kabart(t, .0010, (t.e > .6) * 1.); alt_susle(t, ('#0B0F2C', [(.44, .56, '#D7F23C')]), '#0B0F2C', '#0B0F2C'); t.kaydet(D, 'gece_etek')


def bogaz_etek(D):
    t = Etek('#14213D')
    for y, c, f in ((.105, '#3B5596', .1), (.082, '#B3262E', .45), (.056, '#1C2C56', .8), (.034, '#F6F1E7', .2), (.022, '#14213D', .2)): t.boya(t.aa(t.Y - y - dalga(t.G, f, t.per / 8, .010)), c)
    alt_susle(t, ('#F6F1E7', [(.40, .60, '#B3262E')]), '#14213D', '#0E1730'); t.kaydet(D, 'bogaz_etek')


def retro_etek(D):
    t = Etek('#2BB3A3'); z = np.abs(np.mod(t.u * 16, 1) - .5) * 2; d = np.abs(t.Y - .062 - z * .030) - .009; t.boya((t.Y < .062 + z * .030) * 1., '#E8508F'); t.boya(t.aa(d), '#F6F1E7'); t.boya((t.Y < .018) * 1., '#FFC83D'); f = np.hypot(np.mod(t.G / (t.per / 36), 1) - .5, np.mod(t.Y / .030, 1) - .5) * .030; t.boya(t.aa(f - .0045) * (t.Y > .125), '#F6F1E7'); alt_susle(t, ('#FFC83D', [(.35, .65, '#2B2F6B')]), '#2B2F6B', '#1E8478'); t.kaydet(D, 'retro_etek')


def buz_etek(D):
    t = Etek('#DDF0FB'); R, ken, ton = facet(t, t.G, t.Y, 110, (0, t.per, -.05, .4), 9, '#F4FBFF', '#3F9BE0', -.01, .24, t.per); t.boya(np.ones_like(t.X), R); t.boya(ss(.06, 0, ken) * .6, '#FFFFFF'); t.g = (.55 + .4 * ton).astype(np.float32); t.h += ss(0, .10, ken) * .0012 + t.egim * .07; uc = .300 * (1 - .74 - .26 * (np.abs(np.mod(t.u * 14 + .41, 1) - .5) * 2) ** .8); t.boya(ss(.012, .003, t.Y - uc) * .9, '#FFFFFF', None, .35); alt_susle(t, ('#2E6E9E', [(.42, .58, '#FFFFFF')]), '#2E6E9E', '#1F6FA8'); t.kaydet(D, 'buz_etek')


def tur_etek(D):
    t = Etek('#F4EEDF'); f = np.mod(t.u * 20, 1); t.boya(((f < .10) | (f > .82)) * 1., '#4F1C7E'); altin(t, ((t.Y > .014) & (t.Y < .024)) * 1.); altin(t, ((t.Y > .030) & (t.Y < .033)) * 1.); t.boya((t.Y < .012) * 1., '#4F1C7E'); kabart(t, .0008); alt_susle(t, ('#4F1C7E', [(.36, .64, 'altin')]), '#4F1C7E', '#D9D2C0'); t.kaydet(D, 'tur_etek')


def toprak_ayk(D):
    """krem kanvas, tabandan yukarı toprak tozu, kiremit deri burun ve topuk"""
    t = Ayk2('#EFE6D2'); t.h += t.saya * .00020 * np.sin(t.X / .0016 * 2 * math.pi) * np.sin(t.Y / .0016 * 2 * math.pi); ayk_ortak(t, '#C25A2B', '#C25A2B', '#8E3520', 6, '#F4EEDF', 0., file=False); n = gurultu(t.H, t.W, 40 * SS, 6); k = np.clip(ss(.45, 1., t.a) + (n - .5) * .8, 0, 1) * t.saya; t.boya(ss(.55, .85, k) * .75, '#D9743C', None); r = np.random.default_rng(3); L = [('d', x, y, q) for x, y, q in r.uniform((0, 0, .0004), (.306, .0986, .0022), (230, 3))]; t.boya(t.cokgen(L, lambda x, y: (x / .306 * t.W, t.H - 1 - y * t.P)) * t.saya * ss(.35, .7, t.a), '#A8432A')
    t.bitir('#F4EEDF', '#B5522C', '#F4EEDF', '#EFE6D2', '#8E3520', '#C25A2B', ('#F4EEDF', [(.80, .87, '#A8432A'), (.74, .765, '#A8432A')])); t.kaydet(D, 'toprak_ayk')


def gece_ayk(D):
    """lacivertten mora örgü saya, yanda neon yol, ışıyan bağcık ve taban çizgisi"""
    t = Ayk2('#4B2A7A'); k = t.t[..., None]; t.boya(t.saya * 1., hx('#141A3E') * (1 - k) + hx('#6A3FB0') * k); ayk_ortak(t, '#1B1F4B', '#2A1F5E', '#0F1330', 6, '#D7F23C', 0.); d = np.abs(t.a - .74 + .26 * (t.t - .5)) * .125 - .0030; m = t.saya * (t.t > .20) * (t.t < .86); t.boya(np.exp(-np.clip(d, 0, 9) / .006) * .4 * m, '#7FBF1F', None, .2); L = t.aa(d) * m; t.boya(L, '#D7F23C', None, .95); t.h += gaussian_filter(L, 1.3) * .0008
    t.bitir('#F1ECFF', '#D7F23C', '#D7F23C', '#1B1F4B', '#3A2166', None, ('#10163A', [(.78, .84, '#D7F23C')])); u, v, m = t.yer('yan'); t.boya(m * ((v > .56) & (v < .72)) * 1., '#D7F23C', 0., .95); u, v, m = t.yer('bag'); t.e = np.where(m, .35, t.e); t.kaydet(D, 'gece_ayk')


def bogaz_ayk(D):
    """beyaz deri, yanında dalgalar, lacivert topuk, halat bağcık"""
    t = Ayk2('#F6F1E7'); deri(t, 5); y = (1 - t.a) * .125
    for h_, c, f in ((.058, '#3B5596', .1), (.042, '#B3262E', .5), (.026, '#14213D', .8)): q = t.aa(y - h_ - dalga(t.X, f, .078, .0055)) * t.saya; t.boya(q, c); t.h += gaussian_filter(q, 1.2) * .0005
    ayk_ortak(t, '#F6F1E7', '#F6F1E7', '#14213D', 5, '#B3262E', 0., file=False); t.bitir('#F6F1E7', '#14213D', '#F6F1E7', '#14213D', '#14213D', '#B3262E', ('#F6F1E7', [(.84, .89, '#14213D'), (.77, .82, '#14213D'), (.71, .735, '#B3262E')])); t.kaydet(D, 'bogaz_ayk')


def retro_ayk(D):
    """bilekli, blok renkli deri; her panel ayrı renk, kalın taban"""
    t = Ayk2('#F6F1E7'); deri(t, 4); ayk_ortak(t, '#2BB3A3', '#FFC83D', '#E8508F', 7, '#F6F1E7', 0.); z = np.abs(np.mod(t.t * 14, 1) - .5) * 2; d = np.abs(t.a - .60 - .13 * (z - .5)) * .125 - .0030; L = t.aa(d) * t.saya * (t.t > .25) * (t.t < .70) * (t.a > .5); t.boya(L, '#2B2F6B'); t.h += gaussian_filter(L, 1.2) * .0006
    t.bitir('#F6F1E7', '#2B2F6B', '#FFC83D', '#E8508F', '#2BB3A3', None, ('#F6F1E7', [(.82, .90, '#E8508F'), (.72, .80, '#2BB3A3')])); u, v, m = t.yer('yan'); t.boya(m * (v > .56) * (np.mod(u * 9, 1) < .5) * 1., '#E8508F'); t.kaydet(D, 'retro_ayk')


def buz_ayk(D):
    """kesme buz yüzeyli saya, sivri buz tabanı"""
    t = Ayk2('#BFE6FF'); R, ken, ton = facet(t, t.X, (t.s - .5) * .26, 105, (-.02, .33, -.15, .15), 5, '#F4FBFF', '#5DB2EC', .16, -.16); S = t.saya * 1.; t.boya(S, R, 0., 0.); t.boya(S * ss(.06, 0, ken) * .7, '#FFFFFF'); t.boya(S * ss(.70, 1., t.a) * .7, '#1F78BE'); t.g = np.where(t.saya, .6 + .35 * ton, t.g).astype(np.float32); t.h += S * (ss(0, .10, ken) * .0011 + t.egim * .16)
    ey = np.minimum(np.minimum((.52 - t.a) * .125, (t.a - .20) * .125), np.minimum((t.t - .415) * .306, (.765 - t.t) * .306)); t.panel(ey, '#EAF6FD', .0020, par=.7)
    for k in range(7): r = np.hypot((t.t - .47 - k * .040) * .306, (t.a - .335) * .125); t.boya(t.aa(r - .0036) * t.saya, '#2E6E9E', 0., 0., .7, yuk=.0020)
    t.bitir('#CDEBFB', '#2E8FD0', '#FFFFFF', '#DDF0FB', '#2E6E9E', None, ('#FFFFFF', [(.80, .87, '#4AA3E4'), (.74, .77, '#2E6E9E')])); u, v, m = t.yer('yan'); k = ss(.2, 1., v)[..., None]; t.boya(m * 1., hx('#2E8FD0') * (1 - k) + hx('#F4FBFF') * k, 0., 0., .8); t.kaydet(D, 'buz_ayk')


def tur_ayk(D):
    """mor rugan, yanda altın defne, altın topuk ve taban çizgisi"""
    t = Ayk2('#4F1C7E'); k = t.t[..., None]; t.boya(t.saya * 1., hx('#3A1163') * (1 - k) + hx('#6E2FB0') * k, 0., 0., .7); ayk_ortak(t, '#F4EEDF', '#4F1C7E', '#D8B75E', 6, file=False); m = ss(-.0004, .0007, (.225 - .10 * (t.a - .5) - t.t) * .306) * t.saya; altin(t, m)
    L = [don(yaprak(.026, .0060), .55 * s, 1, .078 + q * .019, 0) for q in range(6) for s in (-1, 1)] + [serit([(.070, 0), (.205, 0)], .0022)]; q = np.zeros_like(t.X)
    for sg in (-1, 1): q = np.maximum(q, t.cokgen(L, lambda x, y: (x / .306 * t.W, t.H - 1 - ((.5 + sg * .36) * 330 * SS + y * t.P))))
    altin(t, q * t.saya); t.h += gaussian_filter(q * t.saya, 1.3) * .0009; t.bitir('#F4EEDF', '#4F1C7E', '#F4EEDF', '#F4EEDF', '#3A1163', None, ('#F4EEDF', [(.78, .88, 'altin'), (.72, .745, '#4F1C7E')])); u, v, m = t.yer('yan'); altin(t, m * ((v > .56) & (v < .74)) * 1.); t.kaydet(D, 'tur_ayk')


def kulup_raket(D):
    t = Raket('#8A5A34', '#D8B75E', '#0F3B29'); t.boya(t.cer * (np.abs(t.tepe - .48) < .025), '#D8B75E'); t.boya(t.cer * (np.abs(t.tepe - .40) < .012), '#F4EEDF'); t.boya(t.cer * (t.tepe < .28), '#F4EEDF'); t.boya(t.cer * (t.tepe < .25), '#0F3B29'); t.boya(t.bog * (np.abs(t.u - .5) < .10), '#0F3B29'); t.kaydet(D, 'kulup_raket')


def kulup_bant(D):
    t = Bant('#0F3B29'); t.boya((np.abs(t.v - .5) < .16) * 1., '#F4EEDF'); t.boya((np.abs(t.v - .5) < .06) * 1., '#D8B75E'); t.kaydet(D, 'kulup_bant')


# ============================================================ Tur şampiyonu (Efsane): mor kadife, altın defne ve kupa
def tur_forma(D):
    t = Forma('#4F1C7E'); X, Y = t.X, t.Y; k = np.where(t.kol, .82, ss(0, .6, Y))[..., None]; t.boya(np.ones_like(X), hx('#6E2FB0') * (1 - k) + hx('#3A1163') * k); y = np.where(t.kol, Y + .2, Y); z = np.mod((y - np.abs(np.mod(X / .11 + .5, 1) - .5) * .11 * 1.1) / .036, 1); t.boya((z < .5) * .20, '#2C0B4E'); t.g[:] = .34
    altin(t, t.cokgen(kay(defne(.128, 11, .30), 0, .345), t.yer('arka'))); altin(t, t.cokgen(kay(kupa(.150), 0, .275), t.yer('arka'))); t.boya(t.cokgen(kay([yildiz(.021)], 0, .386), t.yer('arka')), '#4F1C7E', 0.)
    altin(t, t.cokgen([yildiz(.013), ], lambda x, y: t.yer('arka')(x, y + .505)) + t.cokgen([yildiz(.010)], lambda x, y: t.yer('arka')(x - .035, y + .500)) + t.cokgen([yildiz(.010)], lambda x, y: t.yer('arka')(x + .035, y + .500)))
    # önde altın V ve göğüste küçük kupa
    d = Y - (.235 + np.abs(X) * .62); altin(t, t.on * t.aa(np.abs(d) - .013)); t.boya(t.on * t.aa(np.abs(d + .026) - .0035), '#F4EEDF'); altin(t, t.cokgen(kay(kupa(.034), .080, .470), t.yer('on')))
    altin(t, (t.govde & (Y > .012) & (Y < .026)) * 1.); altin(t, (t.kol & (Y > .012) & (Y < .024)) * 1.); kabart(t, .0012); t.h += (~t.sus) * gaussian_filter((z < .5) * 1., 2.) * .0007
    susle(t, ('#F4EEDF', [(.36, .50, 'altin'), (.06, .16, 'altin')]), None, 'altin', '#2C0B4E'); u, v, m = t.yer_sus('kusak')   # göğüs paneli: krem, altın kordon kenar; u aşağı, v enine
    t.boya(m * 1., '#F4EEDF', 0., 0.); w = np.abs(v - .5) * 2; altin(t, m * ((w > .80) & (w < .93)) * 1.); q = np.abs(np.mod(u * .96 * 1000 / 900 / .068 - .30 - .55 * w ** 2, 1) - .5) * .068 - .0032; altin(t, m * t.aa(q) * (w < .70) * (u > .03)); t.h += m * gaussian_filter((((w > .80) & (w < .93)) | ((q < 0) & (w < .70) & (u > .03))) * 1., 1.3) * .0011
    u, v, m = t.yer_sus('plaka'); altin(t, m * 1.); a = m & (u < .505); w = np.abs(v - .5) * 2; t.boya(a * (w < .72) * (u > .05) * (u < .44) * 1., '#4F1C7E', 0., 0., .3); L = t.cokgen([[(px_, py_) for px_, py_ in yildiz(.011)]], lambda x, y: ((616 + 360 * .27 + x * 900) * SS, t.H - 1 - (776 + 56 + y * 900) * SS)); altin(t, L * a); t.h += a * gaussian_filter(((w > .72) | (L > .5)) * 1., 1.3) * .0012; t.h += (m & ~a) * .0011 * np.abs(np.sin(u * 360 / 900 / .0052 * math.pi)); t.c *= (1 - (m & ~a) * .22 * (np.abs(np.sin(u * 360 / 900 / .0052 * math.pi)) < .35))[..., None]; t.kaydet(D, 'tur_forma')


def tur_sort(D):
    t = Sort('#F4EEDF'); t.boya(t.aa(t.yan - .040), '#4F1C7E'); altin(t, t.aa(np.abs(t.yan - .046) - .004)); L = [];
    for x0 in (K.S_ON, K.S_ARKA):
        for s in (-1, 1): altin(t, t.cokgen([don(yaprak(.026, .0065), s * .9 + math.pi / 2, 1, s * .226, .03 + q * .032) for q in range(8)], lambda x, y: (x0 * SS + x * t.P, t.H - 1 - (K.S_Y * SS + y * t.P))))
    altin(t, ((t.Y > .010) & (t.Y < .019)) * (t.yan > .045) * 1.); kabart(t, .0010); alt_susle(t, ('#4F1C7E', [(.36, .64, 'altin')]), None, '#D9D2C0'); t.kaydet(D, 'tur_sort')


def tur_ayakkabi(D):
    t = Ayk('#5E2A93'); k = t.t[..., None]; t.boya(np.ones_like(t.X), hx('#3A1163') * (1 - k) + hx('#7A3FC0') * k); altin(t, (t.t < .16) * 1.); altin(t, ss(.88, .89, t.a)); L = [don(yaprak(.034, .0075), .5 * s, 1, .085 + q * .024, y * .085) for q in range(5) for s in (-1, 1) for y in (-1, 1)]; altin(t, t.cokgen(L, lambda x, y: (x / .30 * t.W, (.5 - y / .26) * t.H))); t.g = np.maximum(t.g, .5); t.kaydet(D, 'tur_ayakkabi')


def tur_raket(D):
    t = Raket('#F4EEDF', '#D8B75E', '#4F1C7E'); altin(t, t.bog * 1.); altin(t, t.cer * (np.abs(t.tepe - .42) < .02) * 1.); altin(t, t.cer * (np.abs(t.tepe - .36) < .010) * 1.); z = np.abs(np.mod(t.u * 26, 1) - .5) * 2; altin(t, t.cer * (t.tepe > .5) * (np.abs(t.yy - .2 - z * .6) < .14) * 1.); s = t.sap & (np.mod(t.u * 9.5 + (t.v - .02) / .22, 1) < .10); altin(t, s * 1.); t.kaydet(D, 'tur_raket')


def tur_bant(D):
    t = Bant('#4F1C7E'); q = np.mod(t.u * 14, 1) - .5; altin(t, t.aa((np.abs(np.abs(t.v - .5) - .20) + np.abs(q) * .55 - .20) * .1)); altin(t, (np.abs(t.v - .5) < .05) * 1.); t.kaydet(D, 'tur_bant')


# ============================================================ Destekçi (paket): kırmızı omuz, sırtta raketlerden kalp
def destek_forma(D):
    t = Forma('#F4EEDF'); X, Y = t.X, t.Y; alt = .415 + .05 * np.abs(X) / .2; m = t.govde * t.aa(alt - Y); t.boya(m, '#B3262E'); u = np.abs(np.mod((X + Y) / .034, 1) - .5) + np.abs(np.mod((X - Y) / .034, 1) - .5); t.boya(t.govde * ss(.25, .43, Y) * (u < ss(.22, .42, Y) * .82) * (Y < alt), '#B3262E'); altin(t, t.govde * t.aa(np.abs(Y - alt + .004) - .0045)); t.boya(t.kol * 1., '#B3262E'); altin(t, t.kol * (np.abs(Y - .034) < .0045) * 1.)
    s = .185; h = [(16 * math.sin(q) ** 3 / 32 * s, (13 * math.cos(q) - 5 * math.cos(2 * q) - 2 * math.cos(3 * q) - math.cos(4 * q)) / 32 * s) for q in np.linspace(0, 2 * math.pi, 90)]; t.boya(t.cokgen([[(x * 1.16, y * 1.16 + .245) for x, y in h]], t.yer('arka')), '#F4EEDF'); t.boya(t.cokgen([[(x, y + .245) for x, y in h]], t.yer('arka')), '#B3262E'); altin(t, t.cokgen([[(x * 1.06, y * 1.06 + .245) for x, y in h] + [(x * .98, y * .98 + .245) for x, y in h[::-1]]], t.yer('arka'))); t.boya(t.cokgen(kay(raket_motif(.125), .040, .190, .45) + kay(raket_motif(.125), -.040, .190, -.45), t.yer('arka')), '#F4EEDF')
    t.boya(t.cokgen([[(x * .20 + .080, y * .20 + .487) for x, y in h]], t.yer('on')), '#F4EEDF'); t.boya(t.govde * (Y < .022), '#B3262E'); susle(t, ('#B3262E', [(.36, .46, 'altin')]), None, None, '#7A1A20'); t.kaydet(D, 'destek_forma')


def destek_raket(D):
    t = Raket('#F4EEDF', '#D8B75E', '#B3262E'); altin(t, t.bog * 1.); z = np.abs(np.mod(t.u * 22, 1) - .5) * 2 + np.abs(t.yy - .5) * 2; t.boya(t.cer * (z < 1) * (t.tepe > .46) * 1., '#F4EEDF'); altin(t, t.cer * (np.abs(t.tepe - .43) < .018) * 1.); t.kaydet(D, 'destek_raket')


def destek_bant(D):
    t = Bant('#B3262E'); z = np.abs(np.mod(t.u * 12, 1) - .5) * 2 + np.abs(t.v - .5) * 3.2; t.boya((z < 1) * 1., '#F4EEDF'); altin(t, ((t.v < .12) | (t.v > .88)) * 1.); t.kaydet(D, 'destek_bant')


# ============================================================ tek parçalar
def firtina_forma(D):
    t = Forma('#3A4250'); X, Y = t.X, t.Y; n = gurultu(t.H, t.W, 90 * SS, 3, 5); t.boya(np.ones_like(X), hx('#1A2030') * (1 - n[..., None]) + hx('#66728A') * n[..., None]); f = np.mod((Y + X * .35 + n * .05) / .05, 1); t.boya((f < .5) * .28, '#14213D')
    P = [(.055, .56), (-.075, .33), (-.005, .335), (-.075, .10), (.105, .375), (.030, .370), (.135, .56)]; L = t.cokgen([P], t.yer('arka')); t.boya(np.clip(gaussian_filter(L, 16) * 1.6, 0, 1) * .6, '#5D7BC8', None, .25); t.boya(L, '#F2F6FF', None, .75); P2 = [((x - .02) * .27 - .085, (y - .33) * .27 + .42) for x, y in P]; t.boya(t.cokgen([P2], t.yer('on')), '#F2F6FF', None, .75); susle(t, ('#1A2030', [(.40, .46, '#F2F6FF')]), None, None, '#1A2030'); t.kaydet(D, 'firtina_forma')


def gunbatimi_forma(D):
    t = Forma('#E2703A'); X, Y = t.X, t.Y; k = np.clip(np.where(t.kol, .75, Y / .56), 0, 1)
    k = np.where(t.kol, .80, k); c = np.stack([np.interp(k, [0, .30, .55, .80, 1], [hx(h)[i] for h in ('#3B1C5A', '#7A4E9E', '#D9508A', '#F28A3E', '#FFC55A')]) for i in range(3)], -1); t.boya(np.ones_like(X), c); A = t.arka; r = np.hypot(X, Y - .335); m = A * t.aa(r - .125); cz = sum([(np.abs(Y - (.225 + q * .026)) < .0075 - q * .0013) for q in range(5)]) > 0; t.boya(m * ~cz, hx('#FFF1B8') * ss(.2, .46, Y)[..., None] + hx('#FF7A59') * (1 - ss(.2, .46, Y))[..., None])
    t.boya(t.cokgen(kay(raket_motif(.30), .02, .115, -.42), t.yer('arka')), '#2A1244'); t.boya(t.cokgen([('d', -.052, .385, .017)], t.yer('arka')), '#2A1244')
    for q, (y, h) in enumerate(((.13, '#4B2370'), (.085, '#2A1244'))): t.boya(t.govde * t.aa(Y - y - dalga(X, .2 + q * .4, .30, .022)), h)
    susle(t, ('#3B1C5A', [(.40, .46, '#FFC55A')]), None, None, '#3B1C5A'); t.kaydet(D, 'gunbatimi_forma')


def kort_forma(D):
    t = Forma('#F6F1E7'); P = []; X0, Y0, w, h = 0, .30, .112, .205; w2 = .0080
    q = lambda *p: P.append(don(serit(p, w2), 0, 1, X0, Y0))
    q((-w, -h), (w, -h)); q((-w, h), (w, h)); q((-w, -h), (-w, h)); q((w, -h), (w, h)); q((-w * .75, -h), (-w * .75, h)); q((w * .75, -h), (w * .75, h)); q((-w * .75, -h * .54), (w * .75, -h * .54)); q((-w * .75, h * .54), (w * .75, h * .54)); q((0, -h * .54), (0, h * .54)); L = t.cokgen(P, t.yer('arka')) * t.arka; t.boya(L, '#14213D'); t.boya(t.cokgen([don(serit([(-w * 1.15, 0), (w * 1.15, 0)], .011), 0, 1, 0, .30)], t.yer('arka')) * t.arka, '#D8B75E'); t.boya(t.cokgen([('d', .040, .435, .015)], t.yer('arka')), '#B6DB2A'); t.boya(t.cokgen(kay(top_dikis(.015), .040, .435, .4), t.yer('arka')), '#F6F1E7')
    d = np.abs(t.X - .11); t.boya(t.on * t.aa(np.abs(t.X + .115) - .009), '#14213D'); t.boya(t.on * t.aa(np.abs(t.X + .098) - .0025), '#D8B75E'); t.boya(t.kol * (np.abs(t.Y - .036) < .006), '#14213D'); t.boya(t.kol * (np.abs(t.Y - .048) < .002), '#D8B75E'); susle(t, ('#14213D', [(.40, .50, '#D8B75E')]), None, None, '#D9D2C0'); t.kaydet(D, 'kort_forma')


def kaptan_forma(D):
    t = Forma('#B3262E'); X, Y = t.X, t.Y; f = np.mod((Y + np.abs(X) * .8) / .10, 1); t.boya(t.govde * (f < .5) * .55, '#8E1A24')
    for q in range(3): d = np.abs(Y - (.395 - q * .040 - np.abs(X) * .55)) - .009; t.boya(t.arka * t.aa(d) * (np.abs(X) < .15), '#F6F1E7')
    t.boya(t.cokgen(kay([yildiz(.032)], 0, .475), t.yer('arka')), '#FFC83D'); t.boya(t.kol * (t.px >= 512 * SS) * (np.abs(Y - .055) < .020), '#FFC83D'); t.boya(t.on * t.aa(np.abs(Y - (.30 + X * .45)) - .014), '#F6F1E7'); t.boya(t.on * t.aa(np.abs(Y - (.272 + X * .45)) - .004), '#FFC83D'); susle(t, ('#F6F1E7', [(.36, .56, '#FFC83D')]), None, None, '#7A1A20'); t.kaydet(D, 'kaptan_forma')


def sampiyon_forma(D):
    t = Forma('#D7F23C'); X, Y = t.X, t.Y
    for q in range(9): y = .07 + q * .062; w = .030 * (1 - q / 10); d = np.abs(Y - y - (X + .25) * .28) - w / 2 * ss(-.28 + q * .03, .26, X); t.boya(t.govde * t.aa(d) * (X > -.26 + q * .03), '#14213D')
    r = np.hypot(X + .06, Y - .37); R = .085; t.boya(t.arka * t.aa(r - R - .010), '#D7F23C'); t.boya(t.arka * t.aa(r - R), '#F6FFB8'); t.boya(t.arka * t.aa(np.abs(r - R) - .004), '#14213D'); t.boya(t.cokgen(kay(top_dikis(R), -.06, .37, .5), t.yer('arka')) * (r < R), '#14213D'); t.boya(t.kol * (Y < .03), '#14213D'); susle(t, ('#14213D', [(.40, .46, '#F6FFB8')]), None, None, '#8FA31F'); t.kaydet(D, 'sampiyon_forma')


def altinraket_raket(D):
    t = Raket('#F6F1E7', '#D8B75E', '#D8B75E'); altin(t, (~t.sap) * 1.); t.boya(t.cer * (np.abs(t.tepe - .42) < .015), '#14213D', 0.); t.boya(t.cer * (np.abs(t.tepe - .36) < .006), '#14213D', 0.); t.kaydet(D, 'altinraket_raket')


def gumus(t, a): n = gurultu(t.H, t.W, 60 * SS, 7, 2)[..., None]; t.boya(a, hx('#B4BCC8') * (1 - n) + hx('#F4F7FB') * n, 1., None, .80)


def gumus_ayakkabi(D): t = Ayk('#C9CED6'); gumus(t, np.ones_like(t.X)); t.boya((t.t < .18) * 1., '#14213D', 0.); [t.boya(t.aa(np.abs(t.t - .27 - q * .055 - t.a * .07) * .3 - .0045) * (t.a > .42), '#14213D', 0.) for q in range(3)]; t.kaydet(D, 'gumus_ayakkabi')


def gumus_bant(D): t = Bant('#C9CED6'); gumus(t, np.ones_like(t.u)); t.boya((np.abs(t.v - .5) < .10) * 1., '#14213D', 0.); t.kaydet(D, 'gumus_bant')


# ============================================================ kordaj baskısı (gerçek teniste şablonla boyanır): 504x640, tel 31,5 px
def kordaj(D, ad, tel, motif, renk, isi=0.):
    H, W = 640, 504; y, x = np.mgrid[0:H, 0:W]; d = (np.mod(x + .5, 31.5) < 3) | (np.mod(y + .5, 32) < 3); k = 2; im = Image.new('L', (W * k, H * k), 0); dr = ImageDraw.Draw(im)
    for p in motif: dr.ellipse([(p[1] - p[3] + .5) * W * k, (.5 - p[2]) * H * k - p[3] * W * k, (p[1] + p[3] + .5) * W * k, (.5 - p[2]) * H * k + p[3] * W * k], fill=255) if p[0] == 'd' else dr.polygon([((a + .5) * W * k, H * k / 2 - b * W * k) for a, b in p], fill=255)
    m = np.asarray(im.resize((W, H), Image.LANCZOS), np.float32)[..., None] / 255; c = hx(tel) * (1 - m) + hx(renk) * m; a = np.zeros((H, W, 4), np.float32); a[..., :3] = c; dol = m[..., 0] * .42; a[..., 3] = np.where(d, .80 + .15 * m[..., 0], dol); Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)).save(f'{D}/{ad}_kordaj.png', optimize=True)


def _alev(): return [[(0, -.30), (.17, -.20), (.21, -.02), (.12, .12), (.10, .02), (.03, .33), (-.05, .12), (-.10, .18), (-.20, -.02), (-.17, -.20)]]


def lav_kordaj(D): kordaj(D, 'lav', '#FFB347', kay(_alev(), 0, 0, 0, .95), '#FF4A12')
def buz_kordaj(D): kordaj(D, 'buz', '#FFFFFF', [serit([(-math.cos(a) * .30, -math.sin(a) * .30), (math.cos(a) * .30, math.sin(a) * .30)], .035) for a in (0, math.pi / 3, 2 * math.pi / 3)] + [serit([(math.cos(a) * .17, math.sin(a) * .17), (math.cos(a) * .17 + math.cos(a + s) * .11, math.sin(a) * .17 + math.sin(a + s) * .11)], .03) for a in [math.pi / 3 * i for i in range(6)] for s in (.95, -.95)], '#4AA3E4')
def altin_kordaj(D): kordaj(D, 'altin', '#D8B75E', defne(.25, 8, .36), '#FFE08A')
def bogaz_kordaj(D): kordaj(D, 'bogaz', '#F6F1E7', [serit([(-.30 + i * .02, y + .045 * math.sin(i * .02 * 2 * math.pi / .3)) for i in range(31)], .045) for y in (-.11, 0, .11)], '#B3262E')
def retro_kordaj(D): kordaj(D, 'retro', '#F6F1E7', [[(.05, .34), (-.16, -.03), (-.01, -.01), (-.06, -.34), (.17, .06), (.02, .04)]], '#E8508F')
def gece_kordaj(D): kordaj(D, 'gece', '#D7F23C', [yay(0, 0, .22, .22, .7, 2 * math.pi - .7, 40) + yay(.10, 0, .17, .17, 2 * math.pi - 1.0, 1.0, 40)], '#B08CFF')
def toprak_kordaj(D): kordaj(D, 'toprak', '#F4EEDF', [('d', 0, 0, .21)], '#E2703A')
def kulup_kordaj(D): kordaj(D, 'kulup', '#F4EEDF', kay(kupa(.42), 0, -.21), '#D8B75E')
def tur_kordaj(D): kordaj(D, 'tur', '#F4EEDF', [yildiz(.29)], '#8A4FD0')
def destek_kordaj(D): kordaj(D, 'destek', '#F4EEDF', [[(16 * math.sin(q) ** 3 / 32 * .55, (13 * math.cos(q) - 5 * math.cos(2 * q) - 2 * math.cos(3 * q) - math.cos(4 * q)) / 32 * .55) for q in np.linspace(0, 2 * math.pi, 90)]], '#D0342C')
def altinraket_kordaj(D): kordaj(D, 'altinraket', '#FFF3CF', [], '#FFFFFF')
def duz_kordaj(D): kordaj(D, 'duz', '#EBEBEB', [], '#FFFFFF')


# ============================================================ eski desenler (yalnız önce / şimdi görüntüsü; Game/DesenDoku.cs'in karşılığı)
def eski(D, ad, tur, a, b, c, sa, sb, sc_, st):
    t = Forma(a); U = np.abs(t.X) / .26 * .5; U = np.where(t.arka, 1 - U, U); V = np.where(t.kol, .85, t.Y / .61); A, B, C = hx(a), hx(b), hx(c)
    if tur == 'degrade': k = ss(.08, .92, V)[..., None]; t.boya(np.ones_like(U), A * (1 - k) + B * k); t.boya(((V > .955) | ((V > .40) & (V < .415))) * 1., C)
    if tur == 'cizgili': t.boya((np.mod(V * 7, 1) < .42) * 1., B); t.boya((V > .955) * 1., C)
    if tur == 'panel': t.boya((V > .71) * 1., B); t.boya(((V > .685) & (V < .71)) * 1., C)
    if tur == 'bant': t.boya(((V > .5) & (V < .59)) * 1., B); t.boya((((V > .61) & (V < .64)) | ((V > .46) & (V < .48))) * 1., C)
    if tur == 'sevron': e = np.abs(V - (.46 + U)); t.boya((U < .3) * (e < .075), C); t.boya((U < .3) * (e < .055), B)
    t.g[:] = .18; t.kaydet(D, 'e' + ad + '_forma', False); s = Sort(sa)
    if st == 'yan': s.boya(s.aa(s.yan - .036), sc_); s.boya(s.aa(s.yan - .027), sb)
    else: s.boya(((s.Y > .023) & (s.Y < .05)) * 1., sb); s.boya(((s.Y > .056) & (s.Y < .066)) * 1., sc_)
    s.kaydet(D, 'e' + ad + '_sort', False)


def eski_hepsi(D):
    eski(D, 'lav', 'degrade', '#1A1A1E', '#D0342C', '#FF8A2A', '#1A1A1E', '#FF8A2A', '#D0342C', 'bant'); eski(D, 'bogaz', 'cizgili', '#14213D', '#B3262E', '#F6F1E7', '#14213D', '#B3262E', '#F6F1E7', 'bant'); eski(D, 'altin', 'panel', '#17181C', '#D8B75E', '#F4EEDF', '#17181C', '#D8B75E', '#F4EEDF', 'yan')
    eski(D, 'retro', 'bant', '#F6F1E7', '#2BB3A3', '#E8508F', '#2BB3A3', '#F6F1E7', '#E8508F', 'yan'); eski(D, 'buz', 'sevron', '#DDF0FB', '#7FC8F8', '#FFFFFF', '#DDF0FB', '#7FC8F8', '#FFFFFF', 'yan'); eski(D, 'gece', 'degrade', '#10163A', '#4B2A7A', '#D7F23C', '#10163A', '#D7F23C', '#4B2A7A', 'yan')


# Gövde atlasında parçanın boyadığı hücreler: formanın biyesi (yaka, kol ağzı); ayakkabının çorabı, orta tabanı, alt lastiği, bağcığı.
# Oyun aynı tabloyu Core/Skin.cs'te tutar (SkinTest karşılaştırır).
EK = {
    'kulup': ('#0F3B29', '#F4EEDF', '#F4EEDF', '#D8B75E', '#0F3B29'), 'toprak': ('#F4EEDF', '#F4EEDF', '#F4EEDF', '#A8432A', '#5E2212'), 'gece': ('#D7F23C', '#10163A', '#F1ECFF', '#D7F23C', '#D7F23C'),
    'bogaz': ('#F6F1E7', '#F6F1E7', '#F6F1E7', '#B3262E', '#B3262E'), 'retro': ('#2B2F6B', '#F6F1E7', '#F6F1E7', '#E8508F', '#FFC83D'), 'lav': ('#D0342C', '#1A1A1E', '#26262B', '#FF6A1A', '#FF8A2A'),
    'buz': ('#2E6E9E', '#FFFFFF', '#FFFFFF', '#4AA3E4', '#FFFFFF'), 'altin': ('#D8B75E', '#17181C', '#17181C', '#D8B75E', '#17181C'), 'tur': ('#E3B64C', '#F4EEDF', '#F4EEDF', '#D8B75E', '#F4EEDF'),
    'destek': ('#D8B75E', None, None, None, None), 'firtina': ('#F2F6FF', None, None, None, None), 'gunbatimi': ('#3B1C5A', None, None, None, None), 'kort': ('#14213D', None, None, None, None), 'kaptan': ('#F6F1E7', None, None, None, None),
    'sampiyon': ('#14213D', None, None, None, None), 'gumus': (None, '#F6F1E7', '#F6F1E7', '#14213D', '#F6F1E7'),
}

HEPSI = {k: v for k, v in list(globals().items()) if hasattr(v, '__code__') and k.rsplit('_', 1)[-1] in ('forma', 'sort', 'etek', 'ayakkabi', 'ayk', 'raket', 'bant', 'kordaj') and '_' in k and v.__code__.co_varnames[:1] == ('D',)}


def _calis(a): HEPSI[a[1]](a[0]); return a[1]


if __name__ == '__main__':
    from multiprocessing import Pool
    D = sys.argv[1]; os.makedirs(D, exist_ok=True); sec = [k for k in HEPSI if len(sys.argv) < 3 or any(k.startswith(a) for a in sys.argv[2:])]
    with Pool(min(4, len(sec))) as p: print(' '.join(p.imap_unordered(_calis, [(D, k) for k in sec])))
