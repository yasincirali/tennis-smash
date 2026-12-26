"""Blender çıktılarını (kesim_uret.py, deri.py, bas_uret.py) oyunun okuduğu ikili ağlara çevirir (Game/SporcuView.Kesim.cs okur).
  python3 -I oyuna.py <kes klasörü> <deri klasörü> <Resources/kesim> [ad ...]
Biçim (küçük uçlu): 'TSK1'; kemik sayısı, adları; bayrak (1 erkek, 2 kadın); köşe n; üçgen köşesi m; beden başına kutu (min, boy: 6 float) + konum (n×3 ushort) +
normal (n×3 sbyte) + gizlenen deri üçgenleri (int sayı, bit dizisi); uv (n×2 float), uv2 bayrağı + (n×2 float); renk bayrağı + (n×4 byte); kemik (n×4 byte), ağırlık (n×4 byte); üçgen (m ushort).
Eksen: x oyuncunun sağı, y yukarı, z önü (metre, dinlenme duruşu): Unity'nin sol elli düzeni; üçgen yönü buna göre ters çevrilir."""
import sys, os, struct
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kesim import *
import ayakkabi2 as A2
sys.path.insert(0, os.path.join(BURASI, '..', 'skin')); import doku
from scipy.spatial import cKDTree
OLCU = dict(ust=(EN, BOY), alt=(1024, 512), etek=(1024, 512), ayk=(1024, 512))


def yaz(yol, V, N, F, U, W, g, gizli=None, U2=None, renk=None):
    """V, N: {beden: (n×3), (m×3×3 köşe normali)}; U: m×3×2 (0..1). Dikişte köşe ayrılır."""
    b0 = next(iter(V)); m = len(F); an = np.concatenate([F.reshape(-1, 1), np.round(U.reshape(-1, 2) * 8192).astype(np.int64)] + [np.round(N[b].reshape(-1, 3) * 24).astype(np.int64) for b in V], 1); _, ilk, ters = np.unique(an, axis=0, return_index=True, return_inverse=True); sira = np.argsort(ilk); yer = np.empty_like(sira); yer[sira] = np.arange(len(sira)); ilk = ilk[sira]; T = yer[ters.ravel()].reshape(-1, 3); n = len(ilk); assert n < 65535, (yol, n); kx = F.ravel()[ilk]; o = bytearray(b'TSK1'); kul = np.nonzero(W.max(0) > 1e-3)[0]
    o += struct.pack('<i', len(kul)); [o.extend(struct.pack('<i', len(str(g[k]))) + str(g[k]).encode()) for k in kul]; o += struct.pack('<iii', sum(dict(e=1, k=2)[b] for b in V), n, 3 * m); eks = [0, 2, 1]
    for b in sorted(V, key='ek'.index):
        P = V[b][kx][:, eks].astype(float); a = P.min(0); d = np.ptp(P, axis=0).clip(1e-6); o += np.concatenate([a, d]).astype('<f4').tobytes() + np.round((P - a) / d * 65535).astype('<u2').tobytes() + np.round(N[b].reshape(-1, 3)[ilk][:, eks] * 127).astype(np.int8).tobytes(); q = (gizli or {}).get(b); q = np.zeros(0, bool) if q is None else q; o += struct.pack('<i', len(q)) + np.packbits(q, bitorder='little').tobytes()
    o += U.reshape(-1, 2)[ilk].astype('<f4').tobytes() + struct.pack('<i', U2 is not None); o += U2.reshape(-1, 2)[ilk].astype('<f4').tobytes() if U2 is not None else b''; o += struct.pack('<i', renk is not None); o += renk[kx].astype(np.uint8).tobytes() if renk is not None else b''
    w = W[kx][:, kul]; s = np.argsort(-w, 1)[:, :4]
    if s.shape[1] < 4: s = np.pad(s, ((0, 0), (0, 4 - s.shape[1])))
    x = np.take_along_axis(w, s, 1); x[:, len(kul):] = 0; x = np.round(x / x.sum(1, keepdims=True).clip(1e-9) * 255).astype(int); x[:, 0] += 255 - x.sum(1); o += s.astype(np.uint8).tobytes() + x.clip(0, 255).astype(np.uint8).tobytes() + T[:, [0, 2, 1]].astype('<u2').tobytes(); open(yol, 'wb').write(bytes(o)); return n, m, len(o)


def gizle(par, d, V, D, vk, B):
    """kıyafetin altında kalan deri üçgenleri: normal yönünde kumaş var ve açıklıktan uzak"""
    c = D[vk][D['f']].astype(float); n = np.cross(c[:, 1] - c[:, 0], c[:, 2] - c[:, 0]); n /= np.linalg.norm(n, axis=1, keepdims=True).clip(1e-12); mer = c.mean(1); o = np.zeros(len(c), bool); ten = D['bolge'] == 0
    if par == 'ayk': return ten & (c[..., 2].max(1) < .188)
    ad = [str(a) for a in d['ad']]; ana = [i for i, a in enumerate(ad) if a in (('ic_sort', 'etek_d') if par == 'etek' else ('kumas',))]; F = d['f'][np.isin(d['pr'], ana)]; T = BVHTree.FromPolygons([tuple(v) for v in V], [tuple(map(int, f)) for f in F]); H = []
    for i in ([ad.index('ic_sort')] if par == 'etek' else ana):
        for h in doku.kenarlar(V, d['f'][d['pr'] == i]):
            if par != 'ust' and h[:, 2].mean() > B.k['thigh_r'].z - (.09 if par == 'etek' else .03): continue   # belin üstü hep üst giysinin altında
            H.append(doku.ornek(h, .004)[0])
    dk = cKDTree(np.concatenate(H)).query(mer)[0]; z = B.k['thigh_r'].z
    for i in np.nonzero(ten & (mer[:, 2] < V[:, 2].max() + .01) & (mer[:, 2] > V[:, 2].min() - .01) & (dk > .020))[0]:
        h = T.ray_cast(Vector(mer[i]) - Vector(n[i]) * .004, Vector(n[i]), .075); q = T.find_nearest(Vector(mer[i]), .05); o[i] = (h[0] is not None or q[0] is not None and q[3] < .012) and dk[i] > (q[3] if q[0] is not None else .02) * .9 + .012
    if par != 'ust': o |= ten & (mer[:, 2] > z - .02) & (mer[:, 2] < z + .05) & (np.abs(mer[:, 0]) < .22)
    return o


def main(kes, der, cik, adlar):
    os.makedirs(cik, exist_ok=True); D = np.load(f'{der}/deri.npz'); BB = {b: Beden(f'{os.path.dirname(os.path.abspath(kes))}/b_{b}.npz') for b in 'ek'}; top = 0; sac = os.path.join(os.path.dirname(os.path.abspath(kes)), 'sac'); ak = os.path.join(os.path.dirname(os.path.abspath(kes)), 'ak')
    for a in adlar:
        if a == 'deri':
            V = {b: D['v' + b].astype(float) for b in 'ek'}; pr = D['bolge']; N = {b: A2.normaller(V[b], D['f'], pr, ['ten', 'goz', 'kirpik']) for b in V}; r = np.zeros((len(V['e']), 4), np.uint8); r[np.unique(D['f'][pr == 0]), 0] = 255; r[np.unique(D['f'][pr == 1]), 1] = 255; s = yaz(f'{cik}/deri.bytes', V, N, D['f'], D['u'], D['w'], D['g'], renk=r)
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
            par, ad = a.split('_', 1); d = np.load(f'{kes}/{a}.npz'); V = {b: d['v' + b].astype(float) for b in 'ek' if 'v' + b in d.files}; al = [str(x) for x in d['ad']]; N = {b: A2.normaller(V[b], d['f'], d['pr'], al) for b in V}; U = d['u'] / np.array(OLCU[par]); U2 = None
            if ad == 'temel' and par != 'ayk': b = 'e' if 'e' in V else 'k'; P = V[b][d['f']]; cy = np.median(V[b][:, 1]); z0, z1 = V[b][:, 2].min(), V[b][:, 2].max(); U2 = np.stack([np.abs(np.arctan2(P[..., 0], P[..., 1] - cy)) / np.pi, (P[..., 2] - z0) / (z1 - z0)], -1)   # eski desenlerin açılımı
            s = yaz(f'{cik}/{a}.bytes', V, N, d['f'], U, d['w'], d['g'], {b: gizle(par, d, V[b], D, 'v' + b, BB[b]) for b in V}, U2)
        top += s[2]; print(a, 'köşe', s[0], 'üçgen', s[1], 'KB', s[2] // 1024)
    print('toplam KB', top // 1024)


if __name__ == '__main__': a = sys.argv[sys.argv.index('-I') + 1:] if '-I' in sys.argv else sys.argv[1:]; main(a[0], a[1], a[2], a[3:])
