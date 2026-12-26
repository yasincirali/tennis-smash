"""Tam beden (2026-12-26, yasin: "Kaliteyi artıralım blender kullanmalısın"): oyundaki iki oyuncunun kıyafetsiz, eksiksiz MakeHuman (CC0) gövdesi.
FBX'teki gövdede kıyafetin altı yoktur, kolu da kaba ağdır; yeni kesimler (kolsuz, etek, açık yaka) ve yeni yüz/el bunun üstüne kurulur.
İki gövdenin köşe numaraları, yüzleri ve UV'si aynıdır: bir gövdede dikilen kıyafet öbürüne yüzeye bağlı taşınır (kesim.py tasi()).
  BIRDIE=<birdie-smash yolu> python3 -I beden.py -- <FBX'in dinlenme verisi .npz> <çıktı .npz> [tenisci|tenisci_kadin]
Çıktı metredir ve FBX'in dinlenme duruşuyla aynı uzaydadır (tool/skin'in atlet.npz'i): v, f (dörtgen), uv (yüz köşesi), grup, w + kemik adları, j_* eklemler."""
import sys, os, types, json
import numpy as np
BURASI = os.path.dirname(os.path.abspath(__file__)); KAR = os.path.join(os.environ['BIRDIE'], 'tool', 'karakter'); sys.path[:0] = [KAR, BURASI]


def oyuncak(tip):
    import tenis_tip
    os.environ['BS_OY_TIP'] = tip
    for k, v in {**tenis_tip.ORTAM, **tenis_tip.ORTAM_TIP.get(tip, {})}.items(): os.environ.setdefault(k, v)
    s = open(os.path.join(KAR, 'oyuncak.py'), encoding='utf-8').read(); e = "TIP_ID=os.environ.get('BS_OY_TIP','atlet')"; assert e in s
    s = s.replace(e, "TIPLER.update(__import__('tenis_tip').TIPLER); " + e, 1); m = types.ModuleType('oyuncak'); m.__file__ = os.path.join(KAR, 'oyuncak.py'); sys.modules['oyuncak'] = m; exec(compile(s, m.__file__, 'exec'), m.__dict__); return m


def obj_uv(yol):
    """base.obj: grup → (yüzler, uv yüzleri), vt"""
    T, F, U, g = [], {}, {}, None
    for l in open(yol):
        if l.startswith('vt '): T.append([float(x) for x in l.split()[1:3]])
        elif l.startswith('g '): g = l.split()[1]
        elif l.startswith('f '):
            q = [t.split('/') for t in l.split()[1:]]; F.setdefault(g, []).append([int(a[0]) - 1 for a in q]); U.setdefault(g, []).append([int(a[1]) - 1 for a in q])
    return F, U, np.array(T)


def main(ref, out, tip):
    m = oyuncak(tip); from mathutils import Vector; insan = m.insan
    P, F, UW, J = m._govde(); J0 = {k: v.copy() for k, v in J.items()}
    hv = [P[i] for i in range(len(P)) if UW[i].get('head', 0) > .9]; ey = J['eye.R____head']; cene = min(p.z for p in hv if p.y > ey.y - .03 and abs(p.x) < .02)
    piv = Vector((0, (min(p.y for p in hv) + max(p.y for p in hv)) / 2, cene)); D = m.oran_donusumleri(J, piv, m.TIP)
    adlar = sorted({u for w in UW for u in w}); W = np.zeros((len(P), len(adlar)), np.float32)
    for i, w in enumerate(UW):
        for u, x in w.items(): W[i, adlar.index(u)] = x
    Q = np.array([tuple(p) for p in P]); seg = {u: m._kemik_seg(u) for u in adlar}; Y = np.zeros_like(Q); top = np.zeros(len(Q))
    yard = [g for g in F if g != 'body']; bos = W.sum(1) < 1e-6; W2 = W.copy(); W2[bos, adlar.index('head')] = 1
    for j, u in enumerate(adlar):
        h, hp, A = D[seg[u]]; A = np.array(A); w = W2[:, j]; Y += w[:, None] * (np.array(hp) + (Q - np.array(h)) @ A.T); top += w
    Y /= top[:, None]
    for k in list(J):
        h, hp, A = D[m._kemik_seg(m.ue_ad(k.split('____')[0]))]; J[k] = np.array(hp) + np.array(A) @ (np.array(J[k]) - np.array(h))
    # FBX'in kemiklerine oturt: tek ölçek + öteleme
    r = np.load(ref); es = {'upperarm_r': 'upperarm01.R', 'upperarm_l': 'upperarm01.L', 'lowerarm_r': 'lowerarm01.R', 'lowerarm_l': 'lowerarm01.L', 'hand_r': 'wrist.R', 'hand_l': 'wrist.L', 'thigh_r': 'upperleg01.R', 'thigh_l': 'upperleg01.L', 'calf_r': 'lowerleg01.R', 'calf_l': 'lowerleg01.L', 'foot_r': 'foot.R', 'foot_l': 'foot.L', 'spine_01': 'spine04', 'spine_03': 'spine02', 'neck_01': 'neck01', 'head': 'head'}
    a = np.array([J[v + '____head'] for v in es.values()]); b = np.array([r['k_' + k] for k in es]); am, bm = a.mean(0), b.mean(0); s = ((a - am) * (b - bm)).sum() / ((a - am) ** 2).sum(); t = bm - s * am
    print('ölçek', s, 'öteleme', t, 'kalan en çok (mm)', np.abs(a * s + t - b).max() * 1000)
    Y = Y * s + t; Fg, Ug, T = obj_uv(os.path.join(insan.MH, '3dobjs', 'base.obj')); veri = dict(v=Y.astype(np.float32), w=W2, g=np.array(adlar), vt=T.astype(np.float32))
    for g in Fg:
        if g.startswith('joint'): continue
        veri['f_' + g] = np.array([(q + q[:1])[:4] if len(q) == 3 else q for q in Fg[g]], np.int32); veri['u_' + g] = np.array([(q + q[:1])[:4] if len(q) == 3 else q for q in Ug[g]], np.int32)
    for k, v in J.items(): veri['j_' + k] = np.array(v) * s + t
    np.savez_compressed(out, **veri); f = veri['f_body']; print(out, 'köşe', len(np.unique(f)), 'yüz', len(f), 'z', Y[np.unique(f), 2].min(), Y[np.unique(f), 2].max())
    # eski gövde yüzeyine uzaklık (yalnız deri): kol, bacak, yüz aynı kişi mi
    from mathutils.bvhtree import BVHTree
    B = BVHTree.FromPolygons([tuple(x) for x in Y], [tuple(dict.fromkeys(q)) for q in f.tolist()]); ov = r['m_oy_govde_v']; d = np.array([B.find_nearest(tuple(x))[3] for x in ov]); print('eski gövde → yeni yüzey (mm): ortanca %.2f, %%90 %.2f' % (np.median(d) * 1000, np.percentile(d, 90) * 1000))


if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; main(a[0], a[1], a[2] if len(a) > 2 else 'tenisci')
