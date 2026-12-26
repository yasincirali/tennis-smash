"""Kesim dokusu: pişmiş kıvrım (tool/karakter/kesim_uret.py) + dikişler + baskının kabartması → <anahtar>_<parça>_n.png
(R, G teğet normali; B gölge: köşe karanlığı ve kıvrım çukuru). Shader TennisSmash/Skin okur. Tek doku iki gövdeye de uyar.
  python3 -I doku.py <kesim klasörü> <baskı klasörü> <parça:anahtar> ..."""
import os, sys
import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import gaussian_filter, distance_transform_edt, sobel, binary_erosion, binary_dilation, label
from scipy.spatial import cKDTree
ss = lambda a, b, x: (lambda u: u * u * (3 - 2 * u))(np.clip((x - a) / (b - a), 0, 1))
ce = lambda d, c, w: np.exp(-((d - c) / w) ** 2)


def kenarlar(V, F):
    """açık kenar halkaları (metre)"""
    from collections import Counter
    e = np.concatenate([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 0]]]); say = Counter(map(tuple, np.sort(e, 1).tolist())); kom = {}
    for a, b in e.tolist():
        if say[(min(a, b), max(a, b))] == 1: kom.setdefault(a, []).append(b); kom.setdefault(b, []).append(a)
    H = []; gor = set()
    for s in list(kom):
        if s in gor: continue
        h = [s]; gor.add(s)
        while True:
            n = [x for x in kom[h[-1]] if x not in gor]
            if not n: break
            gor.add(n[0]); h.append(n[0])
        if len(h) > 6: H.append(V[h])
    return H


def ornek(H, adim=.0012):
    S = np.concatenate([H, H[:1]]); d = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(S, axis=0), axis=1))]); u = np.arange(0, d[-1], adim); return np.stack([np.interp(u, d, S[:, k]) for k in range(3)], 1), u


def yuk_normal(h, px_m): dy, dx = np.gradient(h * px_m); n = np.stack([-dx, -dy, np.ones_like(h)], -1); return n / np.linalg.norm(n, axis=-1, keepdims=True)


def cift(d, a, adim=.0042, dolu=.62):
    """çift sıra dikiş: d kenardan uzaklık, a kenar boyunca yer → yükseklik (m)"""
    k = ((a % adim) < adim * dolu).astype(float); h = 0
    for c in (.0165, .0215): h = h + ce(d, c, .0009) * (k * .0011 - .0005) - ce(d, c, .0024) * .0006
    return h


def golge(ao, dolu, g, adl, par):
    """Köşe karanlığının temizliği: ada kenarı içeriden dolar (kenarda ince koyu çizgi olmaz); gövdenin düşük ağı deldiği küçük keskin leke çevresiyle kapanır;
    iki yüzü aynı açılımı kullanan küçük parçalar (kuşak ucu, levha, dil, bağ) koyu yüzünü almaz."""
    H, W = ao.shape; ic = binary_erosion(dolu, iterations=3); ic |= dolu & ~binary_dilation(ic, iterations=6); ao = ao[tuple(distance_transform_edt(~ic, return_indices=True)[1])]
    for ad, taban in (('yaka', .74), ('sert', .66), ('sert2', .66), ('dugum', .5), ('dil', .70), ('bag', .62), ('pat', .6), ('biye', .66)):
        t = [i for i, a in enumerate(adl) if a == ad]
        if not t: continue
        im = Image.new('1', (W, H)); dr = ImageDraw.Draw(im)
        for q in g['u'][np.isin(g['pr'], t)]: dr.polygon([tuple(x) for x in q], fill=1, outline=1)
        m = binary_dilation(np.asarray(im), iterations=3); ao = np.where(m, np.maximum(ao, taban + .25 * np.clip(ao, 0, 1)).clip(0, 1), ao)
    L, n = label((ao < .42) & dolu); say = np.bincount(L.ravel(), minlength=n + 1); kck = np.nonzero((say < 1500) & (say > 0))[0]; m = np.isin(L, kck[kck > 0])
    if m.any():
        m = binary_dilation(m, iterations=4); dol = ao[tuple(distance_transform_edt(m, return_indices=True)[1])]; ao = np.where(m, gaussian_filter(dol, 2.5), ao)
    return ao


def birlestir(kes, bas, is_):
    par, ad = is_.split(':'); g = np.load(f'{kes}/{par}_{ad}.npz'); s = {k: v.astype('f') for k, v in np.load(f'{kes}/{par}_{ad}_pis.npz').items()}; dolu = s['dolu'] > .5; H, W = dolu.shape; dosya = dict(ust='forma', alt='sort', etek='etek', ayk='ayk')[par]; pm = dict(ust=900., ayk=3345.).get(par, 920.)
    V = (g['ve'] if 've' in g.files else g['vk']).astype(float); F = g['f']; adl = [str(a) for a in g['ad']]; ana = [i for i, a in enumerate(adl) if a in ('kumas', 'etek_d') and par != 'ayk']; h = np.zeros((H, W)); y = f'{bas}/{ad}_{dosya}_h.npy'
    if os.path.exists(y): h += np.load(y)
    P = s['poz']; m = np.zeros((H, W), bool)   # kumaşın kendi pikselleri
    m[dolu] = True
    if par == 'ust': m[768:] = False
    if par == 'ayk': m[:] = False; m[0, 0] = True
    X = P[m]; yer, boy, tur = [], [], []
    for i in ana:
        for K in kenarlar(V, F[g['pr'] == i]):
            q, u = ornek(K); yer.append(q); boy.append(u); c = K.mean(0); t = 'kol' if par == 'ust' and abs(c[0]) > .15 else 'ust' if c[2] > np.median(V[:, 2]) + .06 else 'alt'; tur += [t] * len(u)
    yer = yer or [np.zeros((1, 3)) + 9]; boy = boy or [np.zeros(1)]; tur = tur or ['ust']; d, i = cKDTree(np.concatenate(yer)).query(X, workers=-1); a = np.concatenate(boy)[i]; tur = np.array(tur)[i]; e = np.zeros(len(X)); hem = tur != 'ust'; e += hem * cift(d, a)
    if ad in RIBANA and par == 'ust': r = (tur == 'kol') & (d < .022); e = np.where(r, .0007 * np.sin(a / .0042 * 2 * np.pi) * ss(.0, .003, d) * ss(.022, .019, d), e); e -= (tur == 'kol') * ce(d, .0225, .0016) * .0012
    h[m] += e; n = s['n'] * 2 - 1
    _, (iy, ix) = distance_transform_edt(~dolu, return_indices=True); n = n[iy, ix]; ao = golge(s['ao'], dolu, g, adl, par)
    k = yuk_normal(gaussian_filter(h, .6), pm); nx = n[..., 0] / n[..., 2].clip(.2) + k[..., 0] / k[..., 2]; ny = n[..., 1] / n[..., 2].clip(.2) + k[..., 1] / k[..., 2]; L = np.sqrt(nx ** 2 + ny ** 2 + 1)
    # kıvrım çukuru: normalin ıraksaması (tepe +, çukur −)
    f = 1 / np.sqrt(nx ** 2 + ny ** 2 + 1); cu = np.zeros((H, W))
    for sg, w in ((2., .9), (6., 2.4), (14., 5.)): cu += w * (np.gradient(gaussian_filter(nx, sg), axis=1) + np.gradient(gaussian_filter(ny, sg), axis=0))
    cu = np.where(dolu, cu, 0); ao = np.clip(ao, .25, 1) ** 1.1 * np.clip(1 + cu * 1.3, .72, 1.10); o = np.stack([nx / L * .5 + .5, ny / L * .5 + .5, np.clip(ao * .9, 0, 1)], -1)
    Image.fromarray((np.clip(o[::-1], 0, 1) * 255 + .5).astype(np.uint8)).save(f'{bas}/{ad}_{dosya}_n.png', optimize=True); print(is_, 'normal', o.shape)


RIBANA = ('kulup', 'retro')
if __name__ == '__main__':
    for x in sys.argv[3:]: birlestir(sys.argv[1], sys.argv[2], x)
