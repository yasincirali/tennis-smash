# Tenis kliplerini Birdie Smash karakter hattıyla üretir (2026-12-09). Birdie reposu yalnız OKUNUR: karakter.py ve
# unity_fbx.py kaynak olarak yüklenir, tenis_pozlar.py aynı ad alanında çalışır ve klip tablosunun yerine geçer.
#   BIRDIE=<birdie-smash yolu> BS_MODEL=sade python3 -I tool/karakter/tenis.py -- <çıktı> onizle [ad,ad…]   anahtar poz kareleri
#   BIRDIE=<birdie-smash yolu> BS_MODEL=sade python3 -I tool/karakter/tenis.py -- <çıktı> fbx               atlet.fbx + atlet_clips.json
# Neden kaynak yamasıyla: Birdie betikleri içe aktarılınca çalışan düz betikler (sahne kurar, render eder); kopyalamak iki
# repoda ayrışan bir hat demekti. Yamalanan satır bulunamazsa betik durur (Birdie değiştiyse sessizce yanlış üretmesin).
import sys, os, json
BURASI = os.path.dirname(os.path.abspath(__file__))
BIRDIE = os.environ.get('BIRDIE') or os.path.join(BURASI, '..', '..', '..', 'birdie-smash')
KAR = os.path.join(BIRDIE, 'tool', 'karakter')
args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
OUT = args[0] if args else '/tmp/tenis_klip'; KIP = args[1] if len(args) > 1 else 'onizle'; SEC = args[2].split(',') if len(args) > 2 else None
os.makedirs(OUT, exist_ok=True)
sys.path.insert(0, KAR)   # insan.py, sade.py
POZ = open(os.path.join(BURASI, 'tenis_pozlar.py'), encoding='utf-8').read()


def yama(src, eski, yeni):
    assert eski in src, 'Birdie kaynağında beklenen satır yok: ' + eski[:60]
    return src.replace(eski, yeni, 1)


if KIP == 'fbx':
    src = open(os.path.join(KAR, 'unity_fbx.py'), encoding='utf-8').read()
    src = yama(src, "CLIPS, build, objs = ns['CLIPS'], ns['build'], ns['objs']",
               "exec(compile(POZ, 'tenis_pozlar.py', 'exec'), ns)\nCLIPS, build, objs = ns['TENIS_CLIPS'], ns['build'], ns['objs']")
    src = yama(src, "build(CLIPS['idle'][0])\nOY = ns['OY']", "build(CLIPS['idle_ready'][0])\nOY = ns['OY']")
    src = yama(src, "LOOP = {", "LOOP = TENIS_LOOP_YER or {")
    src = yama(src, "FR, GAP, FPS = 3, 10, 30", "LOOP = ns['TENIS_LOOP']; FR, GAP, FPS = 3, 10, 30")
    src = src.replace("build(CLIPS['idle'][0])", "build(CLIPS['idle_ready'][0])")
    sys.argv = [sys.argv[0], '--', OUT, 'atlet']
    g = {'__name__': '__main__', '__file__': os.path.join(KAR, 'unity_fbx.py'), 'POZ': POZ, 'TENIS_LOOP_YER': None}
    exec(compile(src, 'unity_fbx.py', 'exec'), g)
    # Unity JsonUtility null int okumaz: hitK yoksa -1, hold yoksa 0; drop alanı kullanılmıyor
    yol = os.path.join(OUT, 'atlet_clips.json'); j = json.load(open(yol, encoding='utf-8'))
    for c in j['clips']:
        c['hitK'] = -1 if c.get('hitK') is None else c['hitK']; c['hold'] = 0 if c.get('hold') is None else c['hold']; c.pop('drop', None)
    json.dump(j, open(yol, 'w', encoding='utf-8'), indent=1, ensure_ascii=False)
    print('TENIS FBX', len(j['clips']), 'klip')
else:
    src = open(os.path.join(KAR, 'karakter.py'), encoding='utf-8').read()
    bas, sahne = src.split('# ---------- sahne ----------')
    sahne = sahne.split("if MODE=='stil':")[0]   # ışık, kamera, render yardımcıları; Birdie'nin kendi kipleri değil
    sys.argv = [sys.argv[0], '--', OUT, 'keys']
    ns = {'__name__': 'karakter', '__file__': os.path.join(KAR, 'karakter.py')}
    exec(compile(bas, 'karakter.py', 'exec'), ns); exec(compile(POZ, 'tenis_pozlar.py', 'exec'), ns); exec(compile(sahne, 'karakter_sahne', 'exec'), ns)
    import math
    from mathutils import Vector
    sc, cam = ns['sc'], ns['cam']; sc.cycles.samples = 8; sc.render.resolution_x = 300; sc.render.resolution_y = 400; cam.data.ortho_scale = 2.9
    # dört bakış: arkadan (oyuncu kamerası), önden (rakip), sağ yandan, üstten çapraz
    BAKIS = {'arka': (0, -1, 0.35), 'on': (0, 1, 0.35), 'yan': (1, 0.05, 0.15), 'sol': (-1, 0.05, 0.15)}
    def bak(v):
        d = Vector(BAKIS[v]).normalized(); cam.location = Vector((0, 0, 0.62)) + d * 4; cam.rotation_mode = 'XYZ'
        el = math.atan2(d.z, math.hypot(d.x, d.y)); cam.rotation_euler = (math.pi / 2 - el, 0, math.atan2(d.y, d.x) + math.pi / 2)
    n = 0
    for ad, ps in ns['TENIS_KEYS'].items():
        if SEC and ad not in SEC: continue
        for j, p in enumerate(ps):
            ns['build'](p); ns['hide_bands'](False)
            for v in BAKIS: bak(v); ns['render'](f'{OUT}/{ad}{j}_{v}.png')
            n += 1
    print('TENIS ONIZLE', n, 'poz')
