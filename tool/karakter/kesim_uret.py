"""Bir takımın kesimini üretir: iki gövdenin ağı (ortak köşe, açılım, ağırlık) ve pişmiş kıvrım/gölge.
  KESIM_SAKLA=<geçici> python3 -I kesim_uret.py -- <beden erkek.npz> <beden kadın.npz> <çıktı klasörü> <parça:anahtar> ...    parça: ust | alt | etek | ayk
Çıktı <parça>_<anahtar>.npz: ve, vk (n×3 m), f, u (px), pr (parça sırası), ad (parça adları), w + g; <...>_pis.npz: n, ao, poz (dokunun altından)"""
import sys, os, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from takim_kesim import *


def agirlikla(B, R):
    """kumaş gövdeden; süsler kumaşın en yakın noktasından; düğme, toka gibi sert parçalar tek parça oynar"""
    ana = [r for r in R if r.ad in ('kumas', 'kol', 'etek_d')]; V = np.concatenate([r.V for r in ana]); k = 0; F = []
    for r in ana: F.append(r.F + k); k += len(r.V)
    F = np.concatenate(F); W = getattr(ana[0], 'W', None); W = agirlik(B, V, F, 8) if W is None else W; T = BVHTree.FromPolygons([tuple(v) for v in V], [tuple(map(int, f)) for f in F]); out = []; k = 0
    for r in R:
        if r in ana: out.append(W[k:k + len(r.V)]); k += len(r.V); continue
        if getattr(r, 'W', None) is not None: out.append(r.W); continue
        def w_(p): q, n, f, d = T.find_nearest(Vector(map(float, p))); return bary(np.array(q), V[F[f]]) @ W[F[f]]
        out.append(np.tile(w_(r.V.mean(0)), (len(r.V), 1)) if r.ad in ('dugme', 'sert') else np.array([w_(p) for p in r.V]))
    return dort(np.concatenate(out))


def kol_payi(V, K):
    """kadın gövdede göğsün dış yanı: servisin hazır duruşunda sağ ön kol oraya değiyordu (kesim_icten.py); kumaş 8 mm'ye kadar içeri, tenden en az 5 mm dışarıda kalır"""
    from scipy.spatial import cKDTree
    o = V.copy(); p = V * [1, 1, 1]; p[:, 0] = np.abs(p[:, 0]); r = np.linalg.norm((p - [.108, .172, 1.363]) * [1, .6, .8], axis=1); w = np.clip(1 - r / .085, 0, 1); w = w * w * (3 - 2 * w); d = cKDTree(K.v).query(V)[0]; o[:, 1] -= np.minimum(.008 * w, np.clip(d - .006, 0, None)); return o


def main(be, bk, cik, isler):
    os.makedirs(cik, exist_ok=True); t = time.time(); bpy.ops.wm.read_factory_settings(use_empty=True); B, K = Beden(be), Beden(bk)
    for i in isler:
        par, ad = i.split(':')
        if par == 'ayk':
            import ayakkabi2 as A2; R = A2.takim(ad, B, .306, 1.02); Rk = A2.takim(ad, K, .288, .96); V, F, U, P = birlestir(R); np.savez_compressed(f'{cik}/ayk_{ad}.npz', f=F, u=U, pr=P, ad=np.array([r.ad for r in R]), w=np.concatenate([r.W for r in R]).astype('f'), g=np.array(B.g), ve=V.astype('f'), vk=np.concatenate([r.V for r in Rk]).astype('f'))
            for r in R: r.yuksek = None
            B2 = Beden(be); B2.f = B2.f[:4]; S = pisir(R, B2, SEN2, SBOY2); np.savez_compressed(f'{cik}/ayk_{ad}_pis.npz', **{a: b.astype('f2' if b.dtype != bool else bool) for a, b in S.items()}); print(i, 'üçgen', len(F), 'pişti', round(time.time() - t), 'sn'); continue
        kur = dict(ust=UST, alt=ALT, etek=ETEK).get(par)[ad]
        G = K if par == 'etek' else B; A = Alan(G, ((-.46, -.20, .56 if par != 'ust' else .86), (.46, .28, 1.66 if par == 'ust' else 1.16)), kasik=G.k['thigh_r'].z - .05 if par == 'alt' else None, kapa=.045 if par != 'alt' else .02)
        R = kur(G, A); V, F, U, P = birlestir(R); W = agirlikla(G, R); print(i, 'ağ', round(time.time() - t), 'sn', [(r.ad, len(r.F)) for r in R], 'üçgen', len(F))
        ek = {}; sy = f'{cik}/alt_{ad}.npz'
        if par == 'ust' and os.path.exists(sy): s_ = np.load(sy); V0 = R[0].V.copy(); R[0].V = disina(R[0].V, R[0].F, s_['ve'], s_['f']); print('şortun dışına en çok (mm)', round(np.linalg.norm(R[0].V - V0, axis=1).max() * 1000, 1)); D = R[0].V - V0; from scipy.spatial import cKDTree as kd; t0 = kd(V0); [setattr(r, 'V', r.V + D[t0.query(r.V)[1]]) for r in R[1:]]; V = np.concatenate([r.V for r in R])
        if par == 'etek': ek['vk'] = V
        else:
            ana = [q for q, r in enumerate(R) if r.yuksek is not None or r.ad == 'kumas']; ek['ve'] = V; k = 0; Y = []; AK = Alan(K, ((-.46, -.20, .56 if par != 'ust' else .86), (.46, .28, 1.66 if par == 'ust' else 1.16)), kapa=.045 if par != 'alt' else 0); ey = f'{cik}/etek_{ad}.npz'; e_ = np.load(ey) if par == 'ust' and os.path.exists(ey) else None; Vk = tasi(B, K, R[0].V, R[0].F, A2=AK, alt=(e_['vk'], e_['f']) if e_ else None); D = Vk - R[0].V; T = BVHTree.FromPolygons([tuple(v) for v in R[0].V], [tuple(map(int, f)) for f in R[0].F])
            for r in R:   # süsler kumaşın kaymasını izler (kumaşa göre yerleri bozulmaz)
                if r is R[0]: Y.append(Vk); continue
                d = np.zeros_like(r.V)
                for q, p in enumerate(r.V): c, n, f, _ = T.find_nearest(Vector(map(float, p))); d[q] = bary(np.array(c), R[0].V[R[0].F[f]]) @ D[R[0].F[f]]
                Y.append(r.V + (d.mean(0) if r.ad in ('dugme', 'sert') else d))
            ek['vk'] = np.concatenate(Y)
            if par == 'ust': ek['vk'] = kol_payi(ek['vk'], K)
        np.savez_compressed(f'{cik}/{par}_{ad}.npz', f=F, u=U, pr=P, ad=np.array([r.ad for r in R]), w=W.astype('f'), g=np.array(G.g), **{a: b.astype('f') for a, b in ek.items()})
        S = pisir(R, G, *((EN, BOY) if par == 'ust' else (SEN2, SBOY2))); np.savez_compressed(f'{cik}/{par}_{ad}_pis.npz', **{a: b.astype('f2' if b.dtype != bool else bool) for a, b in S.items()}); print(i, 'pişti', round(time.time() - t), 'sn')
        for r in R:
            if r.yuksek is not None: bpy.data.objects.remove(r.yuksek)


if __name__ == '__main__': a = sys.argv[sys.argv.index('--') + 1:]; main(a[0], a[1], a[2], a[3:])
