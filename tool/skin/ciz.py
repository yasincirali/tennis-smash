"""Skin baskıları (2026-12-26, yasin: "skin kısmı daha göze hitap eder olmalı ... diğer oyunları düşün best practiceleri uygula").
Her takım tek bir fikirdir ve beş parçada sürer; büyük motif SIRTTADIR (maçta oyuncu arkadan görülür). Bütün çizimler bize ait, marka yok.
Çıktı Assets/Resources/skin/<anahtar>_<parça>.png (renk) ve _m.png (maske: R metal, G ışıma, B parlaklık). Kalıp: kalip.py.
  python3 -I ciz.py <çıktı dizini> [anahtar ...]      (scipy, pillow, numpy)
Ölçü metredir: ön ve arka parçada X = parçanın ortasından sağa (bakana göre), Y = etekten yukarı; kolda X = üst dikişten, Y = kol ağzından."""
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import gaussian_filter, zoom, distance_transform_edt
from scipy.spatial import cKDTree
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kalip as K

SS = 2
YER = dict(yaka=(8, 776, 504, 112), pat=(520, 776, 40, 200), dugme=(568, 776, 40, 40), astar=(984, 776, 32, 32), kara=(984, 816, 32, 32), kusak=(8, 896, 960, 120), plaka=(616, 776, 360, 112))   # kesim.py ile aynı
YER2 = dict(kemer=(8, 344, 1008, 44), ic=(8, 400, 480, 104), astar=(984, 470, 32, 32), sus=(500, 400, 470, 104))   # takim_kesim.py ile aynı
hx = lambda h: np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)], np.float32) / 255
ss = lambda a, b, x: (lambda u: u * u * (3 - 2 * u))(np.clip((x - a) / (b - a), 0, 1))


def gurultu(H, W, olcek, tohum=0, okt=4):
    r = np.random.default_rng(tohum); o = np.zeros((H, W), np.float32); g = 0
    for k in range(okt):
        s = max(2., olcek / 2 ** k); a = r.random((int(H / s) + 3, int(W / s) + 3)).astype(np.float32); z = zoom(a, (H / (a.shape[0] - 2), W / (a.shape[1] - 2)), order=3)[:H, :W]; o += z * .5 ** k; g += .5 ** k
    o /= g; return np.clip((o - .5) * 1.6 + .5, 0, 1)


class T:
    """tuval: renk + metal + ışıma + parlaklık. olc = piksel/metre (SS'li)"""
    def __init__(s, en, boy, olc, zemin, ss_=SS):
        s.W, s.H, s.P = en * ss_, boy * ss_, olc * ss_; s.k = ss_; s.c = np.ones((s.H, s.W, 3), np.float32) * hx(zemin); s.m = np.zeros((s.H, s.W), np.float32); s.e = s.m.copy(); s.g = s.m + .18
        s.py, s.px = np.mgrid[0:s.H, 0:s.W].astype(np.float32); s.py = s.H - 1 - s.py; s.mk = 0; s.h = np.zeros((s.H, s.W), np.float32)   # h: kabartma (metre)
    def boya(s, a, renk, metal=None, isi=None, par=None, yuk=None):
        """yuk: kabartma (m); boyanan yer o kadar yükselir, kenarı yuvarlak"""
        a = np.clip(a, 0, 1)
        if yuk: s.h = s.h * (1 - a) + yuk * gaussian_filter(a, 1.6)
        r = hx(renk) if isinstance(renk, str) else renk; s.c = s.c * (1 - a[..., None]) + r * a[..., None]
        for ad, v in (('m', metal), ('e', isi), ('g', par)):
            if v is not None: setattr(s, ad, getattr(s, ad) * (1 - a) + v * a)
    def aa(s, d): return np.clip(.5 - d * s.P, 0, 1)            # d: işaretli uzaklık (m)
    def cokgen(s, noktalar, yer):
        """noktalar: [[(x,y) m]...] ya da daireler ('d',x,y,r); yer(x,y) → piksel"""
        im = Image.new('L', (s.W, s.H), 0); d = ImageDraw.Draw(im)
        for p in noktalar:
            if p[0] == 'd': _, x, y, r = p; a, b = yer(x, y); r *= s.P; d.ellipse((a - r, b - r, a + r, b + r), fill=255)
            else: d.polygon([yer(*q) for q in p], fill=255)
        return np.asarray(im, np.float32) / 255
    def kaydet(s, dizin, ad, maske=True):
        def kuc(a): return a.reshape(s.H // s.k, s.k, s.W // s.k, s.k, -1).mean((1, 3))
        Image.fromarray((np.clip(kuc(s.c), 0, 1) * 255 + .5).astype(np.uint8)).save(f'{dizin}/{ad}.png', optimize=True)
        if np.abs(s.h).max() > 1e-6: np.save(f'{dizin}/{ad}_h.npy', kuc(s.h)[::-1, :, 0].astype(np.float32))
        if maske and (s.m.max() > .01 or s.e.max() > .01 or s.g.max() > .19):
            M = np.concatenate([kuc(s.m), kuc(s.e), kuc(s.g)], -1); M = M.reshape(M.shape[0] // 2, 2, M.shape[1] // 2, 2, 3).mean((1, 3)); Image.fromarray((np.clip(M, 0, 1) * 255 + .5).astype(np.uint8)).save(f'{dizin}/{ad}_m.png', optimize=True)


class Forma(T):
    def __init__(s, zemin):
        super().__init__(K.EN, K.BOY, K.PXM, zemin); s.sus = s.py >= K.UST_Y * SS; g = (s.py > 170 * SS) & ~s.sus; sol = s.px < 512 * SS; s.on, s.arka = g & sol, g & ~sol; s.kol = ~g & ~s.sus; s.govde = g
        ox = np.where(sol, 256, 768) * SS; s.X = (s.px - ox) / s.P; s.Y = (s.py - np.where(g, K.GOVDE_Y, K.KOL_Y) * SS) / s.P
        s.per = 4 * K.CEYREK; s.G = np.where(s.kol, s.X + np.where(sol, .30, .82), np.where(sol, -s.X, 2 * K.CEYREK - s.X))   # G: bedenin çevresi (ön ortadan oyuncunun sağına), yan dikişte kesintisiz; per'de başa döner
    def yer(s, parca): cx, cy = {'on': (K.ON_X, K.GOVDE_Y), 'arka': (K.ARKA_X, K.GOVDE_Y), 'kolr': (K.KOL_X[0], K.KOL_Y), 'koll': (K.KOL_X[1], K.KOL_Y)}[parca]; return lambda x, y: (cx * SS + x * s.P, s.H - 1 - (cy * SS + y * s.P))
    def yer_sus(s, ad):
        """süs parçasının yerel u, v'si (0..1) ve maskesi (tool/karakter/kesim.py YER)"""
        x, y, w, h = YER[ad]; u, v = (s.px / SS - x) / w, (s.py / SS - y) / h; return u, v, (u > -.012) & (u < 1.012) & (v > -.03) & (v < 1.03) & s.sus
    def yaka(s, renk, renk2=None, gen=.022, metal=None, isi=None):
        """yaka çevresi: önde V, arkada yatay yay (iki gövdede de yakanın altına düşer)"""
        d = np.where(s.on, .505 + np.abs(s.X) * .75, .575 - 0 * s.X); d = s.Y - d; d = np.where(np.abs(s.X) < .13, d, -1); s.boya(s.aa(-(d)) * s.govde, renk, metal, isi)
        if renk2: s.boya(s.aa(np.abs(d + gen * .6) - gen * .28) * s.govde * (np.abs(s.X) < .13), renk2, metal, isi)


class Sort(T):
    def __init__(s, zemin): super().__init__(K.SEN, K.SBOY, K.SPXM, zemin); s.X = (s.px - np.where(s.px < 512 * SS, K.S_ON, K.S_ARKA) * SS) / s.P; s.Y = (s.py - K.S_Y * SS) / s.P; s.Y2 = s.Y; s.per = .98; s.G = np.where(s.px < 512 * SS, -s.X, .49 - s.X); s.yan = .245 - np.abs(s.X)   # yan: yan dikişe uzaklık


class Etek(T):
    """etek: X = çevre (m, 0 ön orta, + oyuncunun sağı), Y = uçtan yukarı (m); pili sayısı kesimde"""
    def __init__(s, zemin): super().__init__(K.SEN, K.SBOY, K.SPXM, zemin); s.u = (s.px / SS - 12) / 1000; s.X = np.where(s.u > .5, s.u - 1, s.u) * 1000 / K.SPXM; s.Y = s.Y2 = (s.py / SS - 20) / K.SPXM; s.per = 1000 / K.SPXM; s.G = s.u * s.per


class Ayk(T):
    """t (sütun) topuk → burun, s (satır) iç kenar → dış kenar; a = 0 üst orta, 1 taban"""
    def __init__(s, zemin): super().__init__(512, 256, 1000., zemin); s.t = (s.px + .5) / s.W; s.s = (s.py + .5) / s.H; s.a = np.abs(s.s - .5) * 2; s.X = s.t * .30; s.Y = s.a * .13


YER3 = dict(saya=(0, 0, 1024, 330), yan=(0, 336, 1024, 60), alt=(0, 402, 330, 108), bag=(340, 402, 200, 30), dil=(340, 440, 200, 68), ic=(560, 402, 100, 100), dis=(680, 402, 330, 108))   # tool/karakter/ayakkabi2.py ile aynı


class Ayk2(T):
    """takım ayakkabısı 1024×512: t topuk → burun, s iç kenar → dış kenar, a = 0 üst orta … 1 taban; yer(ad) öbür parçaların u, v, maskesi"""
    def __init__(s, zemin):
        super().__init__(1024, 512, 3345., zemin); s.t = (s.px + .5) / s.W; s.s = (s.py / SS) / 330; s.saya = s.s < 1.012; s.a = np.abs(s.s - .5) * 2; s.X = s.t * .306; s.Y = s.a * .125; s.hd = np.zeros_like(s.t)
    def yer(s, ad): x, y, w, h = YER3[ad]; u, v = (s.px / SS - x) / w, (s.py / SS - y) / h; return u, v, (u > -.01) & (u < 1.01) & (v > -.04) & (v < 1.04)
    def panel(s, d, renk=None, kal=.0011, metal=None, isi=None, par=None, dikis=True, k=.0011):
        """d: panelin işaretli uzaklığı (m, içerisi +): kalın deri parça, kenarı yuvarlak, içinde sıra dikiş"""
        m = ss(-k * .4, k * .6, d) * s.saya; s.h = s.h * (1 - m) + (s.h * .25 + kal) * m
        if renk is not None: s.boya(m if not isinstance(renk, str) or renk != 'altin' else m, renk, metal, isi, par)
        if dikis: q = np.exp(-((d - .0042) / .00075) ** 2) * s.saya; s.h += q * (np.where(np.sin((s.X * 1.7 + s.Y * 1.1) * 1900) > -.4, .00045, -.00045)); return m
        return m
    def file(s, m, r=.0026, der=.0006):
        """nefes alan file"""
        x, y = s.X / r, s.Y / r; q = np.hypot(np.mod(x + .5 * np.mod(np.floor(y), 2), 1) - .5, np.mod(y, 1) - .5); s.h -= m * ss(.40, .24, q) * der; s.c *= (1 - .22 * m * ss(.40, .24, q))[..., None]
    def bitir(s, taban, lastik, bag, dil, ic, cizgi=None, corap=('#F4F0E6', [])):
        u, v, m = s.yer('dis'); s.boya(m * 1., corap[0], 0., 0., .05); s.h += m * .0006 * np.sin(u * 2 * math.pi * 46) * (v < .97); s.c *= (1 - .10 * m * (np.sin(u * 2 * math.pi * 46) < -.2))[..., None]
        for a, b, c in corap[1]: q = m * ((v > a) & (v < b)) * 1.; altin(s, q) if c == 'altin' else s.boya(q, c, 0., .7 if c == '#FF6A1A' else 0.)
        u, v, m = s.yer('yan'); s.boya(m * 1., taban, 0., 0., .25); s.boya(m * (v < .30) * 1., lastik, 0., 0., .2); s.h += m * (np.exp(-((v - .335) / .03) ** 2) * -.0012 + np.exp(-((v - .90) / .03) ** 2) * -.0009 + (v < .27) * .0007 * np.sign(np.sin(u * 2 * math.pi * 88)))
        if cizgi: s.boya(m * ((v > .60) & (v < .72)) * 1., cizgi, 0., 0.)
        u, v, m = s.yer('alt'); s.boya(m * 1., lastik, 0., 0., .2); z = np.mod(u * 26 + np.abs(np.mod(v * 6, 1) - .5) * 1.4, 1); s.h += m * ss(.10, .22, np.abs(z - .5)) * .0018; s.c *= (1 - .25 * m * (np.abs(z - .5) < .14))[..., None]
        u, v, m = s.yer('bag'); s.boya(m * 1., bag, 0., 0., .15); s.h += m * .0003 * np.sin((u * 60 + v * 3) * 2 * math.pi); u, v, m = s.yer('dil'); s.boya(m * 1., dil, 0., 0., .2); s.h += m * .0011 * ss(.05, .16, np.minimum(v, 1 - v)); u, v, m = s.yer('ic'); s.boya(m * 1., ic, 0., 0., .1)


class Raket(T):
    """raket_agi.py doku yerleşimi: v .02-.24 sap, .28-.48 boğaz, .52-.98 çerçeve; çerçevede u = çember (0 boğaz, .5 tepe)"""
    def __init__(s, sap, bogaz, cer): super().__init__(512, 256, 512., cer); s.u = (s.px + .5) / s.W; s.v = (s.py + .5) / s.H; s.cer = s.v > .5; s.bog = (s.v > .26) & (s.v < .5); s.sap = s.v <= .26; s.boya(s.bog * 1., bogaz); s.boya(s.sap * 1., sap); s.yy = np.abs((s.v - .52) / .46 - .5) * 2; s.tepe = np.abs(s.u - .5) * 2; s.g = np.where(s.sap, .15, .62).astype(np.float32)


class Bant(T):
    """u = 0 ön … 1 arka (aynalı), v = alt … üst"""
    def __init__(s, zemin): super().__init__(128, 32, 128., zemin); s.u = (s.px + .5) / s.W; s.v = (s.py + .5) / s.H


# ---------- motif parçaları (metre, orta 0,0) ----------
def don(P, a, s=1., x=0., y=0.): c, k = math.cos(a), math.sin(a); return [((p[0] * c - p[1] * k) * s + x, (p[0] * k + p[1] * c) * s + y) for p in P]


def yay(cx, cy, rx, ry, a0, a1, n=48): return [(cx + rx * math.cos(a0 + (a1 - a0) * i / n), cy + ry * math.sin(a0 + (a1 - a0) * i / n)) for i in range(n + 1)]


def serit(P, w):
    """çizgiyi w genişlikte çokgene çevirir (w sayı ya da liste)"""
    P = np.array(P, float); w = np.broadcast_to(np.array(w, float), (len(P),)); t = np.gradient(P, axis=0); t /= np.linalg.norm(t, axis=1, keepdims=True).clip(1e-9); n = np.stack([-t[:, 1], t[:, 0]], 1); return [tuple(q) for q in np.concatenate([P + n * w[:, None] / 2, (P - n * w[:, None] / 2)[::-1]])]


def raket_motif(boy=.2, tel=True):
    """kafası yukarıda tenis raketi: [çokgenler]"""
    b = boy; o = []; dis, ic = yay(0, b * .66, b * .235, b * .30, 0, 2 * math.pi), yay(0, b * .66, b * .195, b * .258, 0, 2 * math.pi)
    o.append(dis + ic[::-1])
    if tel:
        for i in range(-3, 4): x = i * b * .052; h = b * .258 * math.sqrt(max(0, 1 - (x / (b * .195)) ** 2)); o.append(serit([(x, b * .66 - h), (x, b * .66 + h)], b * .011))
        for i in range(-4, 5): y = i * b * .054; w = b * .195 * math.sqrt(max(0, 1 - (y / (b * .258)) ** 2)); o.append(serit([(-w, b * .66 + y), (w, b * .66 + y)], b * .011))
    for i in (-1, 1): o.append(serit([(i * b * .10, b * .405), (i * b * .03, b * .28), (i * b * .012, b * .20)], b * .035))
    o.append(serit([(0, 0), (0, b * .23)], b * .06)); return o


def top_dikis(r): return [serit(yay(-r * 1.25, 0, r * .95, r * 1.05, -math.pi / 2.6, math.pi / 2.6), r * .13), serit(yay(r * 1.25, 0, r * .95, r * 1.05, math.pi - math.pi / 2.6, math.pi + math.pi / 2.6), r * .13)]


def yaprak(boy, en): n = 14; return [(boy * i / n, en * math.sin(math.pi * (i / n) ** .8)) for i in range(n + 1)] + [(boy * i / n, -en * math.sin(math.pi * (i / n) ** .8)) for i in range(n, -1, -1)]


def defne(r, yp=9, boy=.32, a0=-.42, a1=.38):
    """alttan açılan defne çelengi: yarıçap r"""
    o = []
    for y in (-1, 1):
        for i in range(yp):
            q = i / (yp - 1); a = math.pi * (a0 + (a1 - a0) * q); x, z = math.cos(a) * r, math.sin(a) * r; tg = a + math.pi / 2; b = r * boy * (1 - .35 * q)
            for k in (-1, 1): P = don(yaprak(b, b * .20), tg + k * .62, 1, x, z); o.append([(y * p[0], p[1]) for p in P])
        o.append([(y * p[0], p[1]) for p in serit([(math.cos(math.pi * t) * r, math.sin(math.pi * t) * r) for t in np.linspace(a0 - .06, a1, 40)], r * .035)])
    return o


def yildiz(r, n=5, ic=.42, a=math.pi / 2): return [(math.cos(a + i * math.pi / n) * r * (1 if i % 2 == 0 else ic), math.sin(a + i * math.pi / n) * r * (1 if i % 2 == 0 else ic)) for i in range(2 * n)]


def kupa(b):
    """kulplu kupa, tabanı 0'da, boyu b"""
    s = [(.07, .0), (.19, .0), (.19, .05), (.13, .08), (.05, .16), (.04, .30), (.10, .36), (.22, .46), (.29, .62), (.31, .92), (.33, .95), (.33, 1.)]
    g = [(x * b, y * b) for x, y in s] + [(-x * b, y * b) for x, y in s[::-1]]; o = [g]
    for y in (-1, 1): P = serit([(.30, .88), (.42, .90), (.49, .80), (.45, .64), (.34, .54), (.24, .50)], .045); o.append([(y * p[0] * b, p[1] * b) for p in P])
    return o


def kay(L, x=0., y=0., a=0., s=1.): return [('d', p[1] * s + x, p[2] * s + y, p[3] * s) if p[0] == 'd' else don(p, a, s, x, y) for p in L]


def voronoi(X, Y, n, kutu, tohum, uzat=1., per=None):
    """per: X yönünde bu boyda başa döner (kutu[0..1] = 0..per olmalı)"""
    r = np.random.default_rng(tohum); N = np.stack([r.uniform(kutu[0], kutu[1], n), r.uniform(kutu[2], kutu[3], n) * uzat], 1); sar = lambda N: np.concatenate([N, N + [per, 0], N - [per, 0]]) if per else N; X = np.mod(X, per) if per else X
    for _ in range(6):   # hücreler eşitlensin (Lloyd)
        q = np.stack([r.uniform(kutu[0], kutu[1], 9000), r.uniform(kutu[2], kutu[3], 9000) * uzat], 1); _, i = cKDTree(sar(N)).query(q); w = np.where(i >= 2 * n, -per if per else 0, np.where(i >= n, per if per else 0, 0)); i = i % n; c = np.bincount(i, minlength=n).clip(1); N = np.stack([np.bincount(i, q[:, k] - (w if k == 0 else 0), minlength=n) / c for k in (0, 1)], 1)
    M = sar(N); Q = np.stack([X.ravel(), Y.ravel() * uzat], 1); d, i = cKDTree(M).query(Q, k=2, workers=-1); a, b = M[i[:, 0]], M[i[:, 1]]
    k = np.abs(((Q - (a + b) / 2) * (b - a)).sum(1)) / np.linalg.norm(b - a, axis=1).clip(1e-9); return k.reshape(X.shape).astype(np.float32), (i[:, 0] % n).reshape(X.shape), N


ALTIN, ALTIN_A, ALTIN_K = '#E3B64C', '#FFE9A8', '#8A5F14'


def altin(t, a, isi=None):
    """altın yaldız: metal maske + hafif ton oynaması (düz sarı durmasın)"""
    n = gurultu(t.H, t.W, 60 * SS, 7, 2); r = hx(ALTIN) * (1 - n[..., None]) + hx(ALTIN_A) * n[..., None]; t.boya(a, r, 1., isi, .82)


def catlak(t, X, Y, d, isi, kal, sicak=1.):
    """kor çatlağı: d çatlağa uzaklık (m), isi 0..1 ne kadar kızgın, kal kalınlık (m)"""
    w = kal * (.25 + .75 * isi); hale = np.exp(-(d / (w * 3.2 + 1e-6)) ** 1.3) * isi; t.boya(hale * .75, '#B3200F', 0., .55 * sicak); t.boya(t.aa(d - w * .62) * ss(.02, .2, isi), '#FF6A1A', 0., .9 * sicak); t.boya(t.aa(d - w * .26) * ss(.25, .6, isi), '#FFD36B', 0., 1. * sicak)


def kabart(t, k=.0008, m=None, yum=1.2):
    """boyanan motif kumaştan yükselir (nakış, lastik baskı): m yoksa altın ve ışıyan yerler"""
    m = np.clip(t.m + (t.e > .3), 0, 1) if m is None else m; t.h += gaussian_filter(np.clip(m, 0, 1).astype(np.float32), yum) * k


def dokuma(t, m, w=.0021, k=.00016):
    """keten / iri dokuma"""
    t.h += m * k * (np.sin(t.px / SS / w * 2 * math.pi / t.P * SS) * np.sin(t.py / SS / w * 2 * math.pi / t.P * SS) + gurultu(t.H, t.W, 12 * SS, 91, 2) - .5)
