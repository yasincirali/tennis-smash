"""Skin kalıbı: forma ve şort ağının baskı koordinatı (2026-12-26, yasin: "skin kısmı daha göze hitap eder olmalı").
Eski desen uv'si (UV0) sağı ve solu aynalar, sırta ayrı çizim yapılamaz. Kalıp uv'si (Unity'de üçüncü açılım, uv3) gerçek dikiş kalıbı gibidir:
ön, arka, sağ kol, sol kol ayrı parçalar; ölçek her yerde aynı (PXM piksel = 1 m), iki gövde aynı baskıyı paylaşır.
Aynı hesap Unity'de Editor/SkinKalip.cs'te (içe aktarımda) yapılır; burası çizim ve ön izleme içindir. Sayılar iki dosyada aynı kalmalı.
Eksenler (dinlenme duruşu, metre): yan = +x oyuncunun sağı, on = +y, yukarı = z."""
import numpy as np

EN, BOY, PXM = 1024, 1024, 900.         # forma dokusu (alt 768 satır kalıp, üst 256 satır süsler: yaka, pat, kuşak, plaka; tool/karakter/kesim.py YER)
SEN, SBOY, SPXM = 1024, 512, 920.       # şort ve etek dokusu (alt 330 satır kumaş; üstü kemer, iç şort, astar: takim_kesim.py YER2)
ON_X, ARKA_X, GOVDE_Y = 256, 768, 212   # forma: ön ve arka parçanın orta sütunu, etek satırı (alttan)
KOL_X = (256, 768); KOL_Y = 8           # sağ, sol kol: üst dikişin sütunu, kol ağzı satırı
S_ON, S_ARKA, S_Y = 256, 768, 20
CEYREK = .2360                          # forma: ön ortadan yan dikişe çevre (m); baskı çevrede kesintisiz sürer (ciz.py Forma.G)
UST_Y = 768                             # forma: süslerin başladığı satır


def kemikler(d): return {k[2:]: d[k] for k in d.files if k.startswith('k_')}


def yay(t, a, b, n=16):
    """elipsin (a sin t, b cos t) 0'dan t'ye yay boyu: baskı göğüste ve sırtta enine çekilmesin (orta nokta toplamı, n adım)"""
    o = np.zeros_like(t); h = t / n
    for i in range(n): u = h * (i + .5); o = o + np.sqrt((a * np.cos(u)) ** 2 + (b * np.sin(u)) ** 2) * h
    return o


def forma_uv(V, F, K):
    """Döner: UV (üçgen × 3 × 2, 0..1, alt sol köke göre), parça (0 ön, 1 arka, 2 sağ kol, 3 sol kol)"""
    C = V[F].mean(1); zmin = V[:, 2].min(); par = np.zeros(len(F), int); UV = np.zeros((len(F), 3, 2))
    kol = {}
    for i, k in enumerate(('r', 'l')):
        a, b = K['upperarm_' + k], K['lowerarm_' + k]; d = (b - a) / np.linalg.norm(b - a); kol[i] = (a, d)
        t = (C - a) @ d; yan = C[:, 0] * (1 if i == 0 else -1); uz = np.linalg.norm(C - a - t[:, None] * d, axis=1); par[(t > .035) & (yan > abs(a[0]) - .01) & (uz < .14)] = 2 + i
    G = V[np.unique(F[par < 2])]; orta = G[(G[:, 2] > zmin + .12) & (G[:, 2] < zmin + .34)]
    a, b = np.abs(orta[:, 0]).max(), np.ptp(orta[:, 1]) / 2; cy = (orta[:, 1].max() + orta[:, 1].min()) / 2
    n = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); th = np.arctan2(C[:, 0] / a, (C[:, 1] - cy) / b); par[(par == 0) & (np.abs(th) > np.pi / 2)] = 1
    for p in (0, 1):
        s = par == p; P = V[F[s]]; y = (P[..., 1] - cy) / b * (1 if p == 0 else -1); t = np.arctan2(P[..., 0] / a, y)
        t = np.clip(t, -1.9, 1.9)   # yan dikişten biraz taşan köşe; etek ve yaka ağzının iç konisi (dokusu koyu) dağılmasın
        # ön parçaya karşıdan bakınca oyuncunun sağı soldadır; arkada sağdadır
        UV[s, :, 0] = (ON_X if p == 0 else ARKA_X) + (-1 if p == 0 else 1) * yay(t, a, b) * PXM; UV[s, :, 1] = GOVDE_Y + (P[..., 2] - zmin) * PXM
    for i in (0, 1):
        s = par == 2 + i; P = V[F[s]]; o, d = kol[i]; q = P - o; t = q @ d; tu = ((V[np.unique(F[s])] - o) @ d).max() if s.any() else 0
        ust = np.array([0, 0, 1.]) - d * d[2]; ust /= np.linalg.norm(ust); on = np.array([0, 1., 0]); on -= d * (on @ d); on -= ust * (on @ ust); on /= np.linalg.norm(on)
        aci = np.arctan2(q @ on, q @ ust); r = .075; UV[s, :, 0] = KOL_X[i] + aci * r * PXM; UV[s, :, 1] = KOL_Y + (tu - t) * PXM
        # kol altı dikişinde ±pi atlaması: üçgenin köşeleri merkezinin yanına alınır
        m = np.arctan2((C[s] - o) @ on, (C[s] - o) @ ust)[:, None]; aci2 = m + (aci - m + np.pi) % (2 * np.pi) - np.pi; UV[s, :, 0] = KOL_X[i] + aci2 * r * PXM
    UV[..., 0] /= EN; UV[..., 1] /= BOY; return UV, par


def sort_uv(V, F):
    C = V[F].mean(1); zmin = V[:, 2].min(); zmax = V[:, 2].max(); h = zmax - zmin; cy = (V[:, 1].max() + V[:, 1].min()) / 2
    alt, ust = np.abs(V[V[:, 2] < zmin + .3 * h, 0]).max(), np.abs(V[V[:, 2] > zmax - .3 * h, 0]).max(); par = (C[:, 1] < cy).astype(int); UV = np.zeros((len(F), 3, 2))
    P = V[F]; k = np.clip((P[..., 2] - zmin) / h, 0, 1); a = alt + (ust - alt) * k; s = np.arcsin(np.clip(P[..., 0] / a, -1, 1)) / (np.pi / 2)
    UV[..., 0] = np.where(par[:, None] == 0, S_ON - s * .245 * SPXM, S_ARKA + s * .245 * SPXM); UV[..., 1] = S_Y + (P[..., 2] - zmin) * SPXM
    UV[..., 0] /= SEN; UV[..., 1] /= SBOY; return UV, par


def bant_uv(V, F):
    """baş bandı ve bileklik: u = 0 ön … 1 arka (aynalı, dikişsiz), v = 0 alt … 1 üst. Bileklik iki koldaysa her halka kendi merkezinden."""
    kom = np.arange(len(V)); E = np.concatenate([F[:, :2], F[:, 1:]])
    for _ in range(64):
        y = kom.copy(); np.minimum.at(y, E[:, 0], kom[E[:, 1]]); np.minimum.at(y, E[:, 1], kom[E[:, 0]])
        if (y == kom).all(): break
        kom = y
    U = np.zeros((len(V), 2))
    for k in np.unique(kom):
        s = kom == k; P = V[s]; c = P.mean(0); Q = P - c; _, _, W = np.linalg.svd(Q, full_matrices=False); e = W[2] * (1 if W[2][2] >= 0 else -1); on = np.array([0, 1., 0]) - e * e[1]; on /= np.linalg.norm(on); yan = np.cross(e, on); h = Q @ e
        U[s, 0] = np.abs(np.arctan2(Q @ yan, Q @ on)) / np.pi; U[s, 1] = (h - h.min()) / np.ptp(h)
    return U[F]


if __name__ == '__main__':
    import sys
    for f in sys.argv[1:]:
        d = np.load(f); V, F = d['m_oy_forma_v'], d['m_oy_forma_f']; U, p = forma_uv(V, F, kemikler(d)); print(f, 'forma', V.min(0).round(3), V.max(0).round(3))
        for i in range(4): s = p == i; print('  parça', i, s.sum(), (U[s].reshape(-1, 2).min(0) * (EN, BOY)).round(), (U[s].reshape(-1, 2).max(0) * (EN, BOY)).round())
        V, F = d['m_oy_sort_v'], d['m_oy_sort_f']; U, p = sort_uv(V, F); print('  şort', V.min(0).round(3), V.max(0).round(3), (U.reshape(-1, 2).min(0) * (SEN, SBOY)).round(), (U.reshape(-1, 2).max(0) * (SEN, SBOY)).round())
