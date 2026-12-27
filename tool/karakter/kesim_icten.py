"""Kesimlerin içten geçme ölçümü, Unity'siz (2026-12-26): on takımın üstü ve altı, bütün kliplerin bütün karelerinde iki ön kola karşı. Kural
Game/IctenOlc.cs Kol ile aynı: dirseğin %30'undan bileğe orta çizgi ve çevresinde 3 cm'lik dört çizgi. Son söz Unity turunundur (SkinTuru "vurus").
    python3 -I kesim_icten.py -- <Resources/karakter> <kes dizini ya da Resources/kesim> <e|k> [takım …]"""
import bpy, sys, json, os
import numpy as np
S = 1.88
a = sys.argv[sys.argv.index('--') + 1:]; R, KES, G, TK = a[0], a[1], a[2], a[3:] or 'kulup lav altin toprak gece bogaz retro buz tur temel'.split()
ad = dict(e='atlet', k='atlet_kadin')[G]; bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f'{R}/{ad}.fbx'); sc = bpy.context.scene; ar = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); C = json.load(open(f'{R}/{ad}_clips.json'))['clips']
W = np.array(ar.matrix_world); kem = [b.name for b in ar.data.bones]; I0 = {b.name: np.linalg.inv(W @ np.array(b.matrix_local)) for b in ar.data.bones}; P = {}
def bytes_oku(yol, G):
    """oyunun ağı (Resources/kesim/*.bytes, oyuna.yaz): kesim üretimi elde yokken hareket denetimi için (2026-12-26)"""
    import struct
    b = open(yol, 'rb').read(); i = 4; assert b[:4] == b'TSK1'
    def al(f):
        nonlocal i; r = struct.unpack_from('<' + f, b, i); i += struct.calcsize('<' + f); return r
    def dizi(t, n):
        nonlocal i; r = np.frombuffer(b, t, n, i); i += r.nbytes; return r
    g = []
    for _ in range(al('i')[0]): k = al('i')[0]; g.append(b[i:i + k].decode()); i += k
    bay, n, m = al('iii'); V = {}
    for z, k in ((1, 'e'), (2, 'k')):
        if not bay & z: continue
        a_, d = dizi('<f4', 3), dizi('<f4', 3); V[k] = (a_ + dizi('<u2', 3 * n).reshape(-1, 3) / 65535. * d)[:, [0, 2, 1]]; dizi('i1', 3 * n); dizi('u1', (al('i')[0] + 7) // 8)
    dizi('<f4', 4); dizi('<u2', 2 * n)
    if al('i')[0]: dizi('<f4', 4); dizi('<u2', 2 * n)
    if al('i')[0]: dizi('u1', 4 * n)
    ki, ag = dizi('u1', 4 * n).reshape(-1, 4), dizi('u1', 4 * n).reshape(-1, 4) / 255.; w = np.zeros((n, len(g))); np.add.at(w, (np.arange(n)[:, None], ki), ag)
    return np.c_[V[G] / S, np.ones(n)], dizi('<u2', m).reshape(-1, 3).astype(int), w, g
for t in TK:
    for par in ('ust', 'etek' if G == 'k' else 'alt'):
        if os.path.exists(f'{KES}/{par}_{t}.bytes'): P[t, par] = bytes_oku(f'{KES}/{par}_{t}.bytes', G); continue
        d = np.load(f'{KES}/{par}_{t}.npz'); v = d['v' + G].astype(float); P[t, par] = (np.c_[v / S, np.ones(len(v))], d['f'][[str(d['ad'][i]) != '' for i in d['pr']]], d['w'].astype(float), [str(x) for x in d['g']])
def cizgi(M):
    o = []
    for y in 'lr':
        p, q = M['lowerarm_' + y][:3, 3] * S, M['hand_' + y][:3, 3] * S; f = (q - p) / np.linalg.norm(q - p); s = np.cross(f, [0, 0, 1] if abs(f[2]) < .9 else [1, 0, 0]); s /= np.linalg.norm(s); u = np.cross(f, s); p = p + (q - p) * .3
        o += [(p + k, q + k) for k in (0 * s, s * .03, -s * .03, u * .03, -u * .03)]
    return np.array(o)
def say(L, X, F):
    t = X[F]; lo, hi = t.min(1), t.max(1); n = 0
    for p, q in L:
        m = np.all((hi >= np.minimum(p, q)) & (lo <= np.maximum(p, q)), 1)
        if not m.any(): continue
        A, B, C_ = t[m, 0], t[m, 1], t[m, 2]; d = q - p; e1, e2 = B - A, C_ - A; h = np.cross(d, e2); de = (e1 * h).sum(1); ok = np.abs(de) > 1e-14; iv = 1 / np.where(ok, de, 1); s = p - A; u = iv * (s * h).sum(1); w = np.cross(s, e1); v = iv * (w * d).sum(1); r = iv * (e2 * w).sum(1); n += int((ok & (u >= 0) & (v >= 0) & (u + v <= 1) & (r >= 0) & (r <= 1)).sum())
    return n
if os.environ.get('KLIP'): C = [c for c in C if c['name'] in os.environ['KLIP'].split(',')]
top = {}; kare = 0
for c in C:
    for fr in range(c['first'], c['last'] + 1):
        sc.frame_set(fr); M = {b.name: W @ np.array(b.matrix) for b in ar.pose.bones}; L = cizgi(M); kare += 1
        for k, (v, F, w, g) in P.items():
            X = np.zeros((len(v), 3))
            for j, b in enumerate(g):
                i = np.nonzero(w[:, j] > 1e-4)[0]
                if len(i): X[i] += w[i, j:j + 1] * (v[i] @ (M[b] @ I0[b]).T)[:, :3]
            n = say(L, X * S, F)
            if n: top.setdefault(k, []).append((n, c['name'], fr - c['first']))
print(G, 'kare', kare)
for k in P: x = top.get(k, []); print(G, *k, 'içten', len(x), sorted({f'{q[1]}' for q in x}), 'en çok', max(x) if x else '-')
