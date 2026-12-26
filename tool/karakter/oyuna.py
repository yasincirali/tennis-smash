"""Blender çıktılarını (kesim_uret.py, deri.py, bas_uret.py) oyunun okuduğu ikili ağlara çevirir (Game/SporcuView.Kesim.cs okur).
  python3 -I oyuna.py <kes klasörü> <deri klasörü> <Resources/kesim> [ad ...]
Biçim (küçük uçlu): 'TSK1'; kemik sayısı, adları; bayrak (1 erkek, 2 kadın); köşe n; üçgen köşesi m; beden başına kutu (min, boy: 6 float) + konum (n×3 ushort) +
normal (n×3 sbyte) + gizlenen deri üçgenleri (int sayı, bit dizisi); uv (n×2 float), uv2 bayrağı + (n×2 float); renk bayrağı + (n×4 byte); kemik (n×4 byte), ağırlık (n×4 byte); üçgen (m ushort).
Sonda menü ve maç düzeyinin sade üçgenleri (int sayı, ushort dizisi; ikisi); deri.bytes ayrıca iki düzeyde sade üçgen başına dört tam üçgen taşır.
Eksen: x oyuncunun sağı, y yukarı, z önü (metre, dinlenme duruşu): Unity'nin sol elli düzeni; üçgen yönü buna göre ters çevrilir."""
import sys, os, struct
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kesim import *
import ayakkabi2 as A2
sys.path.insert(0, os.path.join(BURASI, '..', 'skin')); import doku
from scipy.spatial import cKDTree
OLCU = dict(ust=(EN, BOY), alt=(1024, 512), etek=(1024, 512), ayk=(1024, 512))


def uzak(P, T, en=.010, oran=.16):
    """Maç kamerasının ağı: kenar çökertme (ikinci derece hata), konum düzeyinde. Açılım ve normal dikişinde bir yerin birkaç köşesi vardır: hepsi dikiş
    boyunca birlikte kayar, doku yırtılmaz; açık kenar yalnız kendi boyunca kayar. Köşeler eskilerin alt kümesidir (iki gövdeye, ağırlığa, dokuya aynen uyar).
    en: izin verilen en büyük sapma (metre; maçta yakındaki oyuncuda bir piksel ~6 mm)."""
    import heapq
    _, yer = np.unique(np.round(P, 5), axis=0, return_inverse=True); yer = yer.ravel().tolist(); n = max(yer) + 1; X = np.zeros((n, 3)); X[yer] = P
    U = [list(map(int, t)) for t in T]; U = [t for t in U if len({yer[x] for x in t}) == 3]; can = [True] * len(U); say = len(U); hed = max(int(say * oran), 60); kom = [set() for _ in range(n)]
    for i, t in enumerate(U): [kom[yer[x]].add(i) for x in t]
    kn = {}
    for t in U:
        for k in range(3): a, b = yer[t[k]], yer[t[k - 2]]; kn[(min(a, b), max(a, b))] = kn.get((min(a, b), max(a, b)), 0) + 1
    acik = [False] * n; Q = np.zeros((n, 4, 4))
    for t in U:
        a, b, c = (X[yer[x]] for x in t); m = np.cross(b - a, c - a); l = np.linalg.norm(m)
        if l < 1e-14: continue
        m = m / l; h = np.append(m, -m @ a); K = np.outer(h, h)
        for x in t: Q[yer[x]] += K
        for k in range(3):
            y, z = yer[t[k]], yer[t[k - 2]]
            if kn[(min(y, z), max(y, z))] != 2: e = X[z] - X[y]; q = np.cross(e, m); q /= max(np.linalg.norm(q), 1e-14); h2 = np.append(q, -q @ X[y]); K2 = np.outer(h2, h2); Q[y] += K2; Q[z] += K2; acik[y] = acik[z] = True
    kose = lambda x: {z for i in kom[x] for z in map(yer.__getitem__, U[i])} - {x}
    def mal(x, y): h = np.append(X[y], 1.); d = X[x] - X[y]; return float(h @ Q[x] @ h) + 2e-3 * float(d @ d)
    q = []; surum = [0] * n
    def ekle(x):
        for y in kose(x): heapq.heappush(q, (mal(x, y), x, y, surum[x]))
    for x in range(n):
        if kom[x]: ekle(x)
    while q and say > hed:
        m, x, y, s = heapq.heappop(q)
        if s != surum[x] or not kom[x] or not kom[y]: continue
        if m > en * en: break
        or_ = [i for i in kom[x] if i in kom[y]]
        if not or_ or acik[x] and (not acik[y] or len(or_) != 1) or not acik[x] and len(or_) != 2: continue
        if len(kose(x) & kose(y)) != len(or_): continue
        esle = {}   # x'in her köşesi → aynı dikiş yakasında y'nin köşesi
        for i in or_: a = next(z for z in U[i] if yer[z] == x); b = next(z for z in U[i] if yer[z] == y); esle.setdefault(a, b)
        if any(z not in esle for i in kom[x] if i not in or_ for z in U[i] if yer[z] == x): continue
        ok = True
        for i in kom[x]:
            if i in or_: continue
            t = [yer[z] for z in U[i]]; a, b, c = (X[z] for z in t); e = np.cross(b - a, c - a); a, b, c = (X[y if z == x else z] for z in t); f = np.cross(b - a, c - a); nf = np.linalg.norm(f)
            if nf < 1e-10 or e @ f < .30 * np.linalg.norm(e) * nf: ok = False; break
        if not ok: continue
        for i in or_: can[i] = False; say -= 1; [kom[yer[z]].discard(i) for z in U[i]]
        for i in list(kom[x]): U[i] = [esle[z] if yer[z] == x else z for z in U[i]]; kom[y].add(i)
        kom[x] = set(); Q[y] += Q[x]
        for z in kose(y) | {y}: surum[z] += 1; ekle(z)
    return np.array([t for t, c in zip(U, can) if c], int).reshape(-1, 3)


def uv16(u): a = u.min(0); d = np.ptp(u, axis=0).clip(1e-6); return np.concatenate([a, d]).astype('<f4').tobytes() + np.round((u - a) / d * 65535).astype('<u2').tobytes()


def yaz(yol, V, N, F, U, W, g, gizli=None, U2=None, renk=None, uz=True):
    """V, N: {beden: (n×3), (m×3×3 köşe normali)}; U: m×3×2 (0..1). Dikişte köşe ayrılır."""
    b0 = next(iter(V)); m = len(F); an = np.concatenate([F.reshape(-1, 1), np.round(U.reshape(-1, 2) * 8192).astype(np.int64)] + [np.round(N[b].reshape(-1, 3) * 24).astype(np.int64) for b in V], 1); _, ilk, ters = np.unique(an, axis=0, return_index=True, return_inverse=True); sira = np.argsort(ilk); yer = np.empty_like(sira); yer[sira] = np.arange(len(sira)); ilk = ilk[sira]; T = yer[ters.ravel()].reshape(-1, 3); n = len(ilk); assert n < 65535, (yol, n); kx = F.ravel()[ilk]; o = bytearray(b'TSK1'); kul = np.nonzero(W.max(0) > 1e-3)[0]
    o += struct.pack('<i', len(kul)); [o.extend(struct.pack('<i', len(str(g[k]))) + str(g[k]).encode()) for k in kul]; o += struct.pack('<iii', sum(dict(e=1, k=2)[b] for b in V), n, 3 * m); eks = [0, 2, 1]
    for b in sorted(V, key='ek'.index):
        P = V[b][kx][:, eks].astype(float); a = P.min(0); d = np.ptp(P, axis=0).clip(1e-6); o += np.concatenate([a, d]).astype('<f4').tobytes() + np.round((P - a) / d * 65535).astype('<u2').tobytes() + np.round(N[b].reshape(-1, 3)[ilk][:, eks] * 127).astype(np.int8).tobytes(); q = (gizli or {}).get(b); q = np.zeros(0, bool) if q is None else q; o += struct.pack('<i', len(q)) + np.packbits(q, bitorder='little').tobytes()
    o += uv16(U.reshape(-1, 2)[ilk]) + struct.pack('<i', U2 is not None); o += uv16(U2.reshape(-1, 2)[ilk]) if U2 is not None else b''; o += struct.pack('<i', renk is not None); o += renk[kx].astype(np.uint8).tobytes() if renk is not None else b''
    w = W[kx][:, kul]; s = np.argsort(-w, 1)[:, :4]
    if s.shape[1] < 4: s = np.pad(s, ((0, 0), (0, 4 - s.shape[1])))
    x = np.take_along_axis(w, s, 1); x[:, len(kul):] = 0; x = np.round(x / x.sum(1, keepdims=True).clip(1e-9) * 255).astype(int); x[:, 0] += 255 - x.sum(1); o += s.astype(np.uint8).tobytes() + x.clip(0, 255).astype(np.uint8).tobytes() + T[:, [0, 2, 1]].astype('<u2').tobytes(); Z = [uzak(V[b0][kx], T, *e) if uz else np.zeros((0, 3), int) for e in ((.005, .2), (.010, .16))]
    for z in Z: o += struct.pack('<i', 3 * len(z)) + z[:, [0, 2, 1]].astype('<u2').tobytes()   # menü ve maç düzeyi
    open(yol, 'wb').write(bytes(o)); return n, m, len(o), [len(z) for z in Z], [V[b0][kx][z] for z in Z]


def bel_ice(V, B):
    """kemer ve bel hep üst giysinin altındadır: 11 mm içeri çekilir, hiçbir üstten dışarı çıkmaz (her üst her altla giyilir)"""
    z = B.k['thigh_r'].z; d = V[:, :2] - np.array([0, -.012]); r = np.linalg.norm(d, axis=1, keepdims=True); V = V.copy(); V[:, :2] -= d / r * .011 * np.clip((V[:, 2:3] - z + .018) / .035, 0, 1); return V


def gizle(par, d, V, D, vk, B):
    """kıyafetin altında kalan deri üçgenleri: normal yönünde kumaş var ve açıklıktan uzak"""
    c = D[vk][D['f']].astype(float); n = np.cross(c[:, 1] - c[:, 0], c[:, 2] - c[:, 0]); n /= np.linalg.norm(n, axis=1, keepdims=True).clip(1e-12); mer = c.mean(1); o = np.zeros(len(c), bool); ten = D['bolge'] == 0
    if par == 'ayk': return ten & (c[..., 2].max(1) < .200)
    ad = [str(a) for a in d['ad']]; ana = [i for i, a in enumerate(ad) if a in (('ic_sort', 'etek_d') if par == 'etek' else ('kumas',))]; F = d['f'][np.isin(d['pr'], ana)]; T = BVHTree.FromPolygons([tuple(v) for v in V], [tuple(map(int, f)) for f in F]); H = []
    for i in ([ad.index('ic_sort')] if par == 'etek' else ana):
        for h in doku.kenarlar(V, d['f'][d['pr'] == i]):
            if par != 'ust' and h[:, 2].mean() > B.k['thigh_r'].z - (.09 if par == 'etek' else .03): continue   # belin üstü hep üst giysinin altında
            H.append(doku.ornek(h, .004)[0])
    kolsuz = [h for h in H if par == 'ust' and .09 < abs(h[:, 0].mean()) < .23]   # kolsuz üstte koltuk altı açıklığı geniştir: içeriden gövde görünsün (r289'da kort görünüyordu)
    dk = cKDTree(np.concatenate(H)).query(mer)[0]; dk = np.minimum(dk, cKDTree(np.concatenate(kolsuz)).query(mer)[0] - .055) if kolsuz else dk; z = B.k['thigh_r'].z
    for i in np.nonzero(ten & (mer[:, 2] < V[:, 2].max() + .01) & (mer[:, 2] > V[:, 2].min() - .01) & (dk > .020))[0]:
        h = T.ray_cast(Vector(mer[i]) - Vector(n[i]) * .004, Vector(n[i]), .075); q = T.find_nearest(Vector(mer[i]), .05); o[i] = (h[0] is not None or q[0] is not None and q[3] < .012) and dk[i] > (q[3] if q[0] is not None else .02) * .9 + .012
    if par != 'ust': o |= ten & (mer[:, 2] > z - .02) & (mer[:, 2] < z + .05) & (np.abs(mer[:, 0]) < .22)
    return o


def main(kes, der, cik, adlar):
    os.makedirs(cik, exist_ok=True); D = np.load(f'{der}/deri.npz'); BB = {b: Beden(f'{os.path.dirname(os.path.abspath(kes))}/b_{b}.npz') for b in 'ek'}; top = 0; sac = os.path.join(os.path.dirname(os.path.abspath(kes)), 'sac'); ak = os.path.join(os.path.dirname(os.path.abspath(kes)), 'ak')
    q_ = D['f'].astype(np.int64).ravel(); iz = int(q_ @ np.arange(1, q_.size + 1) % 2 ** 31); assert int(np.load(f'{sac}/bas.npz')['deri_iz']) == iz, 'deri.npz yenilenmiş, bas.npz eski: sac.py yeniden koşmalı (yoksa boyunda delik kalır)'
    for a in adlar:
        if a == 'deri':
            V = {b: D['v' + b].astype(float) for b in 'ek'}; pr = D['bolge']; N = {b: A2.normaller(V[b], D['f'], pr, ['ten', 'goz', 'kirpik']) for b in V}; r = np.zeros((len(V['e']), 4), np.uint8); r[np.unique(D['f'][pr == 0]), 0] = 255; r[np.unique(D['f'][pr == 1]), 1] = 255; s = yaz(f'{cik}/deri.bytes', V, N, D['f'], D['u'], D['w'], D['g'], renk=r)
            c = V['e'][D['f']].mean(1); T_ = cKDTree(c); kay = [T_.query(np.concatenate([X.mean(1, keepdims=True), X.mean(1, keepdims=True) * .3 + X * .7], 1))[1] for X in s[4]]   # sade üçgen, dört noktasının tam üçgeni de gizliyse gizlenir
            with open(f'{cik}/deri.bytes', 'ab') as f: f.write(struct.pack('<ii', 0, 0)); [f.write(struct.pack('<i', q.size) + q.astype('<u2').tobytes()) for q in kay]
            with open(f'{cik}/eklem.bytes', 'wb') as f:   # iki bedenin eklem yerleri: oyunun iskeletine oturtma
                ad = sorted(BB['e'].k); f.write(struct.pack('<i', len(ad)))
                for k in ad: f.write(struct.pack('<i', len(k)) + k.encode()); [f.write(struct.pack('<3f', BB[b].k[k].x, BB[b].k[k].z, BB[b].k[k].y)) for b in 'ek']
        elif a.startswith('sac_'):   # tool/karakter/sac.py: köşesi hazır; kuyruk ve örgü eklemleri dosyanın sonunda
            d = np.load(f'{sac}/{a[4:]}.npz'); F = d['f']; V = {b: d['v' + b].astype(float) for b in 'ek'}; N = {b: d['n' + b].astype(float)[F] for b in 'ek'}; W = d['w']; g = [str(x) for x in d['g']]
            s = yaz(f'{cik}/{a}.bytes', V, N, F, d['u'].astype(float)[F], W, g, {b: np.load(f'{sac}/bas.npz')['gizli_' + b] for b in 'ek'}, renk=np.round(d['c'] * 255)); E = d['eklem']
            with open(f'{cik}/{a}.bytes', 'ab') as f:
                f.write(struct.pack('<i', len(E))); ek = [x for x in g if x[0] == '@']
                for i, e in enumerate(E): f.write(struct.pack('<ii', len(ek[i]), -1 if str(d['ust'][i]) == 'head' else ek.index(str(d['ust'][i]))) + ek[i].encode()); [f.write(struct.pack('<3f', e[b][0], e[b][2], e[b][1])) for b in (0, 1)]
        elif a.startswith('ak_'):   # tool/karakter/aksesuar.py; baş parçası sonda saç sınırını taşır (73×37, 0,01 mm)
            d = np.load(f'{ak}/{a[3:]}.npz'); F = d['f']; V = {b: d['v' + b].astype(float) for b in 'ek'}; N = {b: d['n' + b].astype(float)[F] for b in 'ek'}
            s = yaz(f'{cik}/{a}.bytes', V, N, F, d['u'].astype(float)[F], d['w'], [str(x) for x in d['g']], None, renk=np.round(d['c'] * 255)); bs = np.load(f'{sac}/bas.npz')
            with open(f'{cik}/{a}.bytes', 'ab') as f:
                f.write(struct.pack('<ii', 0, int('sinir_e' in d.files)))
                if 'sinir_e' in d.files: [f.write(struct.pack('<3f', bs['C_' + b][0], bs['C_' + b][2], bs['C_' + b][1]) + np.round(d['sinir_' + b].clip(0, .65) * 1e5).astype('<u2').tobytes()) for b in 'ek']
        else:
            par, ad = a.split('_', 1); d = np.load(f'{kes}/{a}.npz'); V = {b: d['v' + b].astype(float) for b in 'ek' if 'v' + b in d.files}; al = [str(x) for x in d['ad']]; V = {b: bel_ice(V[b], BB[b]) if par in ('alt', 'etek') else V[b] for b in V}; N = {b: A2.normaller(V[b], d['f'], d['pr'], al) for b in V}; U = d['u'] / np.array(OLCU[par]); U2 = None
            if ad == 'temel' and par != 'ayk': b = 'e' if 'e' in V else 'k'; P = V[b][d['f']]; cy = np.median(V[b][:, 1]); z0, z1 = V[b][:, 2].min(), V[b][:, 2].max(); U2 = np.stack([np.abs(np.arctan2(P[..., 0], P[..., 1] - cy)) / np.pi, (P[..., 2] - z0) / (z1 - z0)], -1)   # eski desenlerin açılımı
            s = yaz(f'{cik}/{a}.bytes', V, N, d['f'], U, d['w'], d['g'], {b: gizle(par, d, V[b], D, 'v' + b, BB[b]) for b in V}, U2)
        top += s[2]; print(a, 'köşe', s[0], 'üçgen', s[1], 'KB', s[2] // 1024, 'uzak', s[3])
    print('toplam KB', top // 1024)


if __name__ == '__main__': a = sys.argv[sys.argv.index('-I') + 1:] if '-I' in sys.argv else sys.argv[1:]; main(a[0], a[1], a[2], a[3:])
