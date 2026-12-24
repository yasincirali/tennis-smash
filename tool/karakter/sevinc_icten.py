# Sevinçlerde içten geçme, Unity'siz ön deneme (2026-12-24): SporcuView.Sevinc'in kol yönleri (KemikYon) bekleme ve karşılama duruşlarının üstüne
# kurulur ve fbx_icten ile ölçülür. Duruşun elleri değişince sevinç de değişir (kemiğin yalnız yönü yazılır, el ve raket duruştan gelir).
# Son söz Unity turunundur (KisiTuru "sevinc" bölümü). Kullanım:
#   python3 -I tool/karakter/sevinc_icten.py -- <fbx> <clips.json> <boy m> <saç> [duruş,duruş|-]
import sys, math, importlib.util
a = sys.argv[sys.argv.index('--') + 1:]; TABAN = a[4].split(',') if len(a) > 4 and a[4][0] != '-' else ['idle_ready', 'ready_return', 'bekle_alcak', 'bekle_dik', 'bekle_zipla', 'karsi_alcak', 'karsi_dik']
sp = importlib.util.spec_from_file_location('fbx_icten', __file__.replace('sevinc_icten.py', 'fbx_icten.py')); I = importlib.util.module_from_spec(sp); sp.loader.exec_module(I)
from mathutils import Vector, Matrix, Quaternion
bpy, sc, ar = I.bpy, I.sc, I.ar; KL = {c['name']: c for c in I.clips}; W = ar.matrix_world; B = ar.pose.bones; SURE = 1.1
r, f, u = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1)); duz = lambda x, y, t: (lambda q: q * q * (3 - 2 * q))(max(0., min(1., (t - x) / (y - x)))); c01 = lambda x: max(0., min(1., x))
def don(derece, eks, v): return Quaternion(eks, -math.radians(derece)) @ v   # Unity sol elli: işaret ters
def dondur(b, q):
    M = W @ B[b].matrix; h = M.translation.copy(); N = q.to_matrix().to_4x4() @ Matrix.Translation(-h) @ M; N.translation = h; B[b].matrix = W.inverted() @ N; bpy.context.view_layer.update()
def yon(b, c, hedef, w):
    d = ((W @ B[c].head) - (W @ B[b].head)).normalized(); dondur(b, Quaternion().slerp(d.rotation_difference(hedef.normalized()), w))
def sevinc(tur, t, w):
    L, l, eL, R, k, eR = 'upperarm_l', 'lowerarm_l', 'hand_l', 'upperarm_r', 'lowerarm_r', 'hand_r'; S = math.sin; pi = math.pi
    if tur == 1: yon(L, l, -r * .8 + u * .5 + f * .3, w); yon(l, eL, don(S(c01((t - .15) / .8) * pi * 5) * 28, f, u * .95 - r * .1 + f * .2), w)
    elif tur == 2: yon(R, k, don(-S(c01((t - .25) / .6) * pi * 4) * 10, r, u * .85 + r * .35 + f * .3), w); yon(k, eR, u * .95 + f * .2 + r * .1, w); yon(L, l, -r * .45 - u * .8 + f * .25, w * .6)
    elif tur == 3:
        cak = abs(S(c01((t - .2) / .7) * pi * 2)) * 14; dondur('spine_03', Quaternion(r, -math.radians(8 * w)))
        yon(L, l, don(cak, r, (-r * .5 - u * .55 + f * .6)), w); yon(l, eL, f * .45 + u * .85 + r * .2, w); yon(R, k, don(cak, r, (r * .5 - u * .55 + f * .6)), w); yon(k, eR, f * .45 + u * .85 - r * .2, w)
    elif tur == 4: yon(R, k, -u * .7 + f * .55 + r * .35, w); yon(k, eR, f * .92 + u * .3 + r * .1, w); yon(L, l, -r * .45 - u * .8 + f * .2, w * .5)
    elif tur == 5: yon(L, l, -r * .5 + u * .85 + f * .15, w); yon(l, eL, -r * .2 + u * .97 + f * .05, w); yon(R, k, r * .5 + u * .85 + f * .15, w); yon(k, eR, r * .2 + u * .97 + f * .05, w)
    else: dondur('spine_03', Quaternion(r, math.radians(7 * w))); yon(L, l, don(S(c01((t - .3) / .35) * pi) * 18, r, -r * .55 + u * .3 + f * .4), w); yon(l, eL, u * .92 + f * .25 - r * .12, w)
top = n = 0; ak = ar.animation_data.action
for ad in TABAN:
    if ad not in KL: continue
    for tur in range(6):
        kot = []
        for i in range(1, 22):
            t = i * SURE / 22; w = min(duz(0, .18, t), 1 - duz(SURE - .3, SURE, t)); ar.animation_data.action = ak
            fr = KL[ad]['first'] + (t * 30) % (KL[ad]['last'] - KL[ad]['first']); sc.frame_set(int(fr), subframe=fr - int(fr)); P = {b.name: b.matrix_basis.copy() for b in B}; ar.animation_data.action = None
            for b in B: b.matrix_basis = P[b.name]
            bpy.context.view_layer.update(); sevinc(tur, t, w); k = I.olc()[0]; n += 1
            if k: kot.append((round(t, 2), k))
        top += len(kot); print('SEVINC', ad, tur, 'kesişen', len(kot), kot[:4])
print('SEVINC TOPLAM', n, 'kesişen', top)
