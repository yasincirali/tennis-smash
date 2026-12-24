# Vücut fiziği ölçümü (2026-12-23, yasin: "fizikleri düzelt servis ve vuruş ve adımlamalarda"). Üretilen FBX'i kare kare örnekler ve
# gerçek tenis biyomekaniğiyle karşılaştırılacak sayıları verir: diz ve dirsek açısı, kalça-omuz ayrışması, gövde eğimi, kütle merkezinin
# (Dempster bölüt payları) basan ayaklara göre yeri, eklemlerin tepe hız sırası (kinetik zincir), raket başı hızı, ayağın kayması ve
# havadaki kütle merkezinin ivmesi. Klip saati ile (30 kare/sn; oyun ileri savurmayı daha hızlı oynatır, oranlar değişmez).
#   python3 -I tool/karakter/vucut_olc.py -- <fbx> <clips.json> <boy m> [klip,klip|-] [json çıktısı]
import bpy, sys, json, math
from mathutils import Vector
a = sys.argv[sys.argv.index('--') + 1:]; F, CJ, BOY = a[0], a[1], float(a[2]); SEC = a[3].split(',') if len(a) > 3 and a[3] != '-' else None; CIK = a[4] if len(a) > 4 else None
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=F); sc = bpy.context.scene
meta = json.load(open(CJ, encoding='utf-8')); clips = meta['clips']; O = bpy.data.objects
ar = next(o for o in O if o.type == 'ARMATURE'); B = ar.pose.bones; W = ar.matrix_world
kafa = next(o for o in O if o.name.startswith('raket_kafa')); sap = next(o for o in O if o.name.startswith('raket_sap'))
ar.data.pose_position = 'REST'; bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); zs = []
for o in O:
    if o.type == 'MESH' and o.name.startswith(('oy_govde', 'ayk')): e = o.evaluated_get(dg); m = e.to_mesh(); zs += [(e.matrix_world @ v.co).z for v in m.vertices]; e.to_mesh_clear()
u = (max(zs) - min(zs)) / BOY   # gerçek metre: ayakta boy (Unity Olc çömelik hazır duruştan ölçer, orada figür ~%23 büyük çıkar)
ar.data.pose_position = 'POSE'; sc.frame_set(clips[0]['first']); bpy.context.view_layer.update()
Z0 = (W @ B['ball_l'].head).z   # basılı ayakta ball kemiğinin yüksekliği
def orta(o): return sum((o.matrix_world @ Vector(c) for c in o.bound_box), Vector()) / 8
P = lambda n: (W @ B[n].head) / u
def aci(p, q, r): return math.degrees((p - q).angle(r - q))
# bölüt payları (Dempster/Winter): (baş, uç, payı, merkezin oranı)
BOLUT = [('head', None, .081, 0)] + [(x, y, m, r) for s in 'lr' for x, y, m, r in ((f'upperarm_{s}', f'lowerarm_{s}', .028, .436), (f'lowerarm_{s}', f'hand_{s}', .016, .43), (f'hand_{s}', None, .006, 0),
         (f'thigh_{s}', f'calf_{s}', .100, .433), (f'calf_{s}', f'foot_{s}', .0465, .433), (f'foot_{s}', f'ball_{s}', .0145, .5))]
def km():
    t = Vector(); m = 0
    for x, y, w, r in BOLUT: p = P(x); p = p.lerp(P(y), r) if y else p; t += p * w; m += w
    kal = (P('thigh_l') + P('thigh_r')) / 2; om = (P('upperarm_l') + P('upperarm_r')) / 2; t += kal.lerp(om, .5) * .497; m += .497; return t / m
def yaw(l, r): v = P(r) - P(l); return -math.degrees(math.atan2(v.y, v.x))   # + = sağ taraf geride (sağa dönük)
def sar(x): return (x + 180) % 360 - 180
def olc():
    o = {}; o['kal'] = yaw('thigh_l', 'thigh_r'); o['omz'] = yaw('upperarm_l', 'upperarm_r'); o['ayr'] = sar(o['omz'] - o['kal'])
    v = P('upperarm_r') - P('upperarm_l'); o['omzegim'] = math.degrees(math.atan2(-v.z, math.hypot(v.x, v.y)))   # + = sol omuz yüksek
    g = P('neck_01') - P('pelvis'); o['ileri'] = math.degrees(math.atan2(g.y, g.z)); o['yan'] = math.degrees(math.atan2(g.x, g.z))
    for s in 'lr':
        o['diz_' + s] = 180 - aci(P('thigh_' + s), P('calf_' + s), P('foot_' + s)); o['dir_' + s] = 180 - aci(P('upperarm_' + s), P('lowerarm_' + s), P('hand_' + s))
        f = P('calf_' + s) - P('foot_' + s); t = P('ball_' + s) - P('foot_' + s); o['bilek_' + s] = math.degrees(f.angle(t))
        o['ball_' + s] = P('ball_' + s) - Vector((0, 0, Z0 / u)); o['foot_' + s] = P('foot_' + s) - Vector((0, 0, Z0 / u))
        ust = P('lowerarm_' + s) - P('upperarm_' + s); o['kalkis_' + s] = 180 - math.degrees(ust.angle(g))   # üst kolun gövdeye göre açısı (0 = yanda, 90 = omuz hizası)
    o['km'] = km(); o['pel'] = P('pelvis'); o['el'] = P('hand_r'); o['ell'] = P('hand_l'); bpy.context.view_layer.update()
    # oyunun raketi (SporcuView.RaketKur): kafa merkezi saptan 52 cm
    k, s_ = orta(kafa) / u, orta(sap) / u; o['rk'] = (k - s_).normalized(); o['raket'] = s_ + o['rk'] * .52; fa = (P('hand_r') - P('lowerarm_r')).normalized(); o['bilek'] = math.degrees(fa.angle(o['rk']))
    o['bas'] = P('head'); o['q'] = {n: (W @ B[n].matrix).to_quaternion() for n in ('pelvis', 'spine_03', 'upperarm_r', 'lowerarm_r', 'hand_r')}; return o
def basili(o, s): return min(o['ball_' + s].z, o['foot_' + s].z - .078) < .022
out = {}
for c in clips:
    if SEC and c['name'] not in SEC: continue
    K = []
    for fr in range(c['first'], c['last'] + 1): sc.frame_set(fr); bpy.context.view_layer.update(); K.append(olc())
    n = len(K); hit = c['hitK'] * 3 if c.get('hitK', -1) >= 0 else None; hold = c['hold'] * 3
    dv = lambda ad, i: (K[i][ad] - K[i - 1][ad]).length * 30
    w = {b: [math.degrees(K[i]['q'][b].rotation_difference(K[i - 1]['q'][b]).angle) * 30 for i in range(1, n)] for b in K[0]['q']}
    print(f"\n== {c['name']}  kare {n}  hold {hold if hit else '-'}  temas {hit}")
    print(' kare kalça omuz ayrış omzEğ gövİl gövYn dizSağ dizSol dirSağ dirSol kolSağ kolSol bilek  kalçaZ  KMx   KMy  KMpay  raket(x y z)        rkHız basan  sağ(taban,bilek) sol cm')
    ad = 1 if n < 20 else 3
    for i, o in enumerate(K):
        if i % ad and i != hit: continue
        A, C = o['ball_r'].lerp(o['foot_r'], .5), o['ball_l'].lerp(o['foot_l'], .5); d = (C - A); d.z = 0; e = o['km'] - A; e.z = 0; pay = e.dot(d) / max(d.length_squared, 1e-6)
        r = o['raket']; bs = ('S' if basili(o, 'r') else '-') + ('L' if basili(o, 'l') else '-')
        print(f"{'*' if i == hit else ' '}{i:4d} {o['kal']:5.0f} {o['omz']:5.0f} {o['ayr']:5.0f} {o['omzegim']:5.0f} {o['ileri']:5.0f} {o['yan']:5.0f} {o['diz_r']:6.0f} {o['diz_l']:6.0f} {o['dir_r']:6.0f} {o['dir_l']:6.0f} {o['kalkis_r']:6.0f} {o['kalkis_l']:6.0f} {o['bilek']:5.0f}  {o['pel'].z:5.2f} {o['km'].x:6.2f} {o['km'].y:6.2f} {pay:5.2f}  ({r.x:5.2f} {r.y:5.2f} {r.z:5.2f}) {dv('raket', i) if i else 0:6.1f}  {bs}  {o['ball_r'].z*100:4.1f} {o['foot_r'].z*100:4.1f}  {o['ball_l'].z*100:4.1f} {o['foot_l'].z*100:4.1f}")
    kay = {s: 0. for s in 'rl'}
    for i in range(1, n):
        for s in 'rl':
            if basili(K[i], s) and basili(K[i - 1], s): kay[s] += min((K[i][b + s].xy - K[i - 1][b + s].xy).length for b in ('ball_', 'foot_'))
    if not c['loop']: print(f"  basılı ayak kayması cm: sağ {kay['r'] * 100:.1f} sol {kay['l'] * 100:.1f}")
    if hit:
        t0 = hold; t1 = min(n - 1, hit + 6); tepe = {}
        for b, v in w.items(): j = max(range(t0, t1), key=lambda i: v[i]); tepe[b] = (j + 1 - hit, round(v[j]))
        rv = [dv('raket', i) for i in range(1, n)]; j = max(range(t0, t1), key=lambda i: rv[i]); tepe['raket'] = (j + 1 - hit, round(rv[j], 1))
        kv = [dv('km', i) for i in range(1, n)]; print('  zincir (temasa göre kare, °/sn): ' + ', '.join(f'{b} {v[0]:+d} ({v[1]})' for b, v in tepe.items()) + f"  temasta raket hızı {rv[hit - 1]:.1f}")
    hav = [i for i in range(n) if not basili(K[i], 'r') and not basili(K[i], 'l')]
    if hav: print('  iki ayak havada kareler', hav, 'KM z', [round(K[i]['km'].z, 3) for i in hav])
    out[c['name']] = [{k: (list(v) if isinstance(v, Vector) else v) for k, v in o.items() if k != 'q'} for o in K]
if CIK: json.dump(out, open(CIK, 'w'))
