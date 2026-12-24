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
# Görünüm (2026-12-11, konsept karakter): Birdie'nin sade.py'si gövdeyi kurar, tenis_model.py hemen ardından yüzü, saçı,
# bandı, bileklikleri ve oranları ekler. İskelet ve boyanabilir etiketler aynı kalır. TS_MODEL=0 eski yalın mankeni verir.
# Gerçek insan gövdesi (2026-12-12, yasin: "fizyonomi olarak bir garip ... gerçek bir tenis oyuncusu gibi durmuyor ... anatomi
# olarak benzemiyor"): BS_MODEL=oyuncak Birdie'nin MakeHuman (CC0) hattını kullanır: gerçek anatomi, MakeHuman'ın kendi deri
# ağırlıkları, yüz, saç, dikişli kıyafet, ayakkabı; kemik adları ve etiket sözleşmesi aynı. Birdie o gövdeyi sonradan oyuncak
# oranına (3,4 baş boyu) büker; burada tip tablosuna gerçek oranlı "tenisci" eklenir (tenis_tip.py) ve o seçilir. Birdie
# dosyası değişmez: kaynağı okunur, tablo satırı eklenir, modül "oyuncak" adıyla kaydedilir (karakter.py onu içe aktarır).
if os.environ.get('BS_MODEL') == 'oyuncak':
    import types
    sys.path.insert(0, BURASI)
    import tenis_tip
    os.environ.setdefault('BS_OY_TIP', 'tenisci')
    for k_, v_ in {**tenis_tip.ORTAM, **tenis_tip.ORTAM_TIP.get(os.environ['BS_OY_TIP'], {})}.items(): os.environ.setdefault(k_, v_)
    # Leğen eğimi (2026-12-23, yasin: "fizikleri düzelt servis ve vuruş ve adımlamalarda"): Birdie iskeletinde leğen yalnız düşey eksende döner,
    # gövdenin bütün yana yatışı bele biniyordu (serviste gerçekte ~40° yatış leğen + omurga birlikte). Poz 'legen' = (öne °, sağa °) leğeni
    # de yatırır; yazılmamışsa 0 = eskisi birebir. Birdie dosyası değişmez, kaynağı bellekte yamalanır.
    _ins = open(os.path.join(KAR, 'insan.py'), encoding='utf-8').read(); _e = "T['Rpel']=Matrix.Rotation(pel,3,'Z')"
    assert _e in _ins, 'Birdie insan.py: leğen satırı bulunamadı'
    _ins = _ins.replace(_e, "T['Rpel']=__import__('tenis_tip').legen_egim(p)@Matrix.Rotation(pel,3,'Z')", 1)
    # Basan ayak leğenle dönmez (2026-12-23): Birdie'de ayak bileği hedefi dönen kalçaya göre veriliyordu; leğen 50° dönünce yerdeki iki ayak
    # ~10 cm kayıyordu. Şimdi hedef zemine göredir (leğen dönmemiş gibi), bacağı IK çözer.
    _e = "a=Vector(p['an'+K])*k; an=hp+(a-hpT)"; assert _e in _ins, 'Birdie insan.py: ayak bileği satırı bulunamadı'
    _ins = _ins.replace(_e, "a=Vector(p['an'+K])*k; an=root+((s.hipR if sd>0 else s.hipL)-s.root)+(a-hpT)", 1)
    _i = types.ModuleType('insan'); _i.__file__ = os.path.join(KAR, 'insan.py'); sys.modules['insan'] = _i; exec(compile(_ins, _i.__file__, 'exec'), _i.__dict__)
    _src = open(os.path.join(KAR, 'oyuncak.py'), encoding='utf-8').read()
    assert "TIP_ID=os.environ.get('BS_OY_TIP','atlet')" in _src, 'Birdie oyuncak.py: tip satırı bulunamadı'
    _src = _src.replace("TIP_ID=os.environ.get('BS_OY_TIP','atlet')", "TIPLER.update(__import__('tenis_tip').TIPLER); TIP_ID=os.environ.get('BS_OY_TIP','atlet')", 1)
    # Renkler atlas pişmeden önce konsepte çekilir (malzeme kurucusu tenis_tip.renk'e sorar). Şort atlasa girmez, ayrı parça
    # kalır ("oy_sort__sort"): Birdie'de şort hep lacivertti, teniste Oyuncum ekranı şortu boyuyor (özelleştirilebilir alan).
    for _e, _y in (("def _mat(n,c,r=.6):\n", "def _mat(n,c,r=.6):\n    c=__import__('tenis_tip').renk(n,c)\n"),
                   ("AYRI=('forma','bant','bilek')", "AYRI=('forma','bant','bilek','sort')"),
                   ("        # saç, bant, ayakkabı çeşitleri (sac_ayk.py", "        parca+=__import__('tenis_tip').dudaklar(_serit,hb,J,gm,mats['dudak'],TIP)\n        # saç, bant, ayakkabı çeşitleri (sac_ayk.py"),
                   # Şerit kalınlığı normal yönünde büyür; yol soldan sağa çizilince normal içe bakıyor, sağ gözün kirpiği ve dudak
                   # derinin içine kalınlaşıyordu (yakın planda delik kirpik). Yol hep aynı yönde çizilir.
                   ("    for (x,z),g in zip(yol,gen):\n        hs=[]", "    for (x,z),g in sorted(zip(yol,gen),key=lambda q:-q[0][0]):\n        hs=[]")):
        assert _e in _src, 'Birdie oyuncak.py: beklenen satır yok: ' + _e
        _src = _src.replace(_e, _y, 1)
    # Bacak bacağa değince havadaki ayak itilir, basan ayak yerinde kalır (2026-12-23): çapraz adımda basan ayak 5 cm yana sıçrıyordu.
    _e = "bacak_ik(K,T['an'+K]+n*(d+PAY),n*(d+PAY)*1.5); degisti=True"; assert _e in _src, 'Birdie oyuncak.py: bacak ayırma satırı bulunamadı'
    _src = _src.replace(_e, "(bacak_ik(O,T['an'+O]-n*(d+PAY),-n*(d+PAY)*1.5) if T['an'+O].z>T['an'+K].z+.012 else bacak_ik(K,T['an'+K]+n*(d+PAY),n*(d+PAY)*1.5)); degisti=True", 1)
    # Sol el raketi tutarken sağ el ve raket ondan kaçmaz (2026-12-24, tenis_tip.sol_tutus_kur): çözücü sol kolu engel saymaz.
    for _e, _y in (("hed=C.bvh(ARM_HEDEF[K])", "hed=C.bvh(tuple(k_ for k_ in ARM_HEDEF[K] if not(K=='R' and T.get('_sol',(0,))[0]>.3 and k_ in ('onkolL','elL'))))"),
                   ("hed=C.bvh(('govde','bas','uylukR','uylukL','bacakR','bacakL','kolL','onkolL','elL'))", "hed=C.bvh(('govde','bas','uylukR','uylukL','bacakR','bacakL')+(('kolL',) if T.get('_sol',(0,))[0]>.3 else ('kolL','onkolL','elL')))"),
                   ("C.bvh(('govde','bas','uylukR','uylukL','bacakR','bacakL','kolL','onkolL','elL','kolR'))", "C.bvh(('govde','bas','uylukR','uylukL','bacakR','bacakL','kolR')+(('kolL',) if T.get('_sol',(0,))[0]>.3 else ('kolL','onkolL','elL')))")):
        assert _e in _src, 'Birdie oyuncak.py: çözücü satırı yok: ' + _e
        _src = _src.replace(_e, _y, 1)
    _m = types.ModuleType('oyuncak'); _m.__file__ = os.path.join(KAR, 'oyuncak.py'); sys.modules['oyuncak'] = _m
    exec(compile(_src, _m.__file__, 'exec'), _m.__dict__)
    _oy_kur = _m.Oyuncak.__init__
    def _oy(s, M, stil=None):
        _oy_kur(s, M) if stil is None else _oy_kur(s, M, stil)
        tenis_tip.sonra(s)
    _m.Oyuncak.__init__ = _oy
    if os.environ['BS_OY_TIP'] == 'tenisci_kadin': tenis_tip.kadin_saci_kur()
    tenis_tip.el_raket_kur(_m.Oyuncak, _m.insan); tenis_tip.sol_tutus_kur(_m, _m.insan)
os.environ.setdefault('BS_SADE_CORAP', '.27')   # çorap bileğin üstünde (konsept)
if os.environ.get('TS_MODEL', '1') != '0' and os.environ.get('BS_MODEL') == 'sade':
    sys.path.insert(0, BURASI)
    import sade, tenis_model
    _sade_kur = sade.Sade.__init__
    def _kur(s, M, stil=None): _sade_kur(s, M, stil); tenis_model.guncelle(s)
    sade.Sade.__init__ = _kur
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
    # Adım boyu (2026-12-10, yasin TestFlight 1: "Hareketler zemine göre değil, kayıyor zeminde"): Birdie hattı basan ayağın
    # döngü başına yolunu ("adim") yalnız kendi ayak işi adları için ölçüyordu; tenis adlarında alan boş kalıyor, SporcuView
    # evreyi hızdan tahminle sürüyordu (kaymanın ana nedeni). Ayak izi BÜTÜN kliplerde kaydedilir: ayak işi döngülerinde adim
    # yazılır, vuruş kliplerinde yalnız tanı basılır (basılı ayağın klip içi kayması).
    src = yama(src, "ADIM_KLIP = (", "ADIM_KLIP = tuple(CLIPS); _birdie_adim_klip = (")
    # Adım boyu taban kökünden (ball) ölçülür: 2026-12-23'ten beri topuk itişte kalkıyor, bilek o sırada öne yürür ama taban kökü yerde durur.
    src = yama(src, "xy = {k: (mw_ @ AYAK[k][0].head).xy.copy() for k in 'rl'}", "xy = {k: (mw_ @ next((b for b in AYAK[k] if 'ball' in b.name), AYAK[k][0]).head).xy.copy() for k in 'rl'}")
    # Tanı izi: ayağın bütün kemikleri (ayak bileği + ball). Topuk ya da tabanda dönen ayakta bir nokta yerinde kalır; kayma
    # = basılı iki poz arasında EN AZ yer değiştiren kemiğin yolu (dönüşü kayma saymaz).
    src = yama(src, "adim_iz.setdefault(fklip[f], []).append((z, xy))",
               "adim_iz.setdefault(fklip[f], []).append((z, xy)); tenis_iz.setdefault(fklip[f], []).append((z, {k: [(mw_ @ b.head).xy.copy() for b in AYAK[k]] for k in 'rl'}))")
    # Ara kareler akis() kliplerinde eğrinin kendisinden (2026-12-23, tenis_pozlar.TENIS_ARA); öteki kliplerde eskisi gibi doğrusal karışım.
    src = yama(src, "ns['mix'](p, seq[i_ + 1], j / FR)", "ns['TENIS_ARA'](name, i_, j) or ns['mix'](p, seq[i_ + 1], j / FR)")
    # Çözücünün eski kıyafet kopyaları (tenis_tip.kiyafet_giy) dosyaya girmez.
    src = yama(src, "bpy.ops.export_scene.fbx(", "[bpy.data.objects.remove(o_) for o_ in list(bpy.data.objects) if o_.name.startswith('cozucu_')]; bpy.ops.export_scene.fbx(")
    AD_ = 'atlet_kadin' if os.environ.get('BS_OY_TIP') == 'tenisci_kadin' else 'atlet'   # 2026-12-22: iki gövde, iki FBX (Game/SporcuView KAYNAK)
    sys.argv = [sys.argv[0], '--', OUT, AD_]
    g = {'__name__': '__main__', '__file__': os.path.join(KAR, 'unity_fbx.py'), 'POZ': POZ, 'TENIS_LOOP_YER': None, 'tenis_iz': {}}
    exec(compile(src, 'unity_fbx.py', 'exec'), g)
    from mathutils import Vector
    ns_ = g['ns']; ADIM = set(ns_['TENIS_ADIM'])
    # boy: Game/SporcuView.Olc ile AYNI ölçü (idle_ready ilk karesi, (baş kemiği − sol ball kemiği) / 0,90), aynı uzayda.
    # Unity adımı dünya metresine böyle çevirir: adim / boy × 1,85 m. FBX birimi/ölçeği ne gelirse gelsin oran değişmez.
    bsc = g['sc']; bsc.frame_set(1); g['bpy'].context.view_layer.update(); mw = g['ao'].matrix_world; pb = g['pb']
    boy = ((mw @ pb['head'].head).z - (mw @ pb['ball_l'].head).z) / .90
    M = lambda u: u / boy * 1.85   # model birimi → oyun metresi
    # Unity JsonUtility null int okumaz: hitK yoksa -1, hold yoksa 0; drop alanı kullanılmıyor
    yol = os.path.join(OUT, AD_ + '_clips.json'); j = json.load(open(yol, encoding='utf-8'))
    j['boy'] = round(boy, 4)
    # Gerçek ayakta boy (2026-12-23): 'boy' çömelik bekleme duruşunda ölçülür, ona göre ölçeklenen sporcu oyunda 1,85 yerine 2,24 m duruyordu.
    # boyDik aynı ölçünün dik (rest) iskeletteki hali; SporcuView ölçeği buna göre kurar.
    _rb = g['ao'].data.bones; j['boyDik'] = round(((mw @ _rb['head'].head_local).z - (mw @ _rb['ball_l'].head_local).z) / .90, 4); print('boyDik', j['boyDik'], 'oran', round(j['boyDik'] / boy, 3))
    print('boy', round(boy, 4), 'model birimi = 1,85 m')
    for c in j['clips']:
        c['hitK'] = -1 if c.get('hitK') is None else c['hitK']; c['hold'] = 0 if c.get('hold') is None else c['hold']; c.pop('drop', None)
        iz = g['adim_iz'].get(c['name'])
        if not iz: c.pop('adim', None); continue
        zt = min(min(z.values()) for z, _ in iz) + .006
        # basılı ayağın poz başına yer değiştirmesi: düzgün evrede hepsi eşit olmalı (eşit değilse döngü içinde kayar)
        adimlar = []; yol_top = 0.
        for (za, a), (zb, b) in zip(iz, iz[1:]):
            for k in 'rl':
                if za[k] < zt and zb[k] < zt: d = a[k] - b[k]; adimlar.append(d); yol_top += d.length
        if c['name'] in ADIM and c.get('adim'):
            n = len(iz) - 1; ort = c['adim'] / n   # döngü adımının poz başına payı (uçuş evresi dahil düzeltilmiş)
            eks = sum(adimlar, Vector((0, 0))).normalized() if adimlar else Vector((0, 1))
            sap = max((abs(d.dot(eks) - ort) for d in adimlar), default=0.); yan = max((abs(d.cross(eks)) for d in adimlar), default=0.)
            print(f"ADIM {c['name']}: {c['adim']} birim = {M(c['adim']):.3f} m/döngü; poz başına sapma en çok {M(sap) * 100:.1f} cm "
                  f"(%{100 * sap / max(ort, 1e-6):.0f}), yan kayma en çok {M(yan) * 100:.1f} cm")
        else:
            c.pop('adim', None); top = 0.; ayr = []
            tz = g['tenis_iz'][c['name']]
            for i, ((za, a), (zb, b)) in enumerate(zip(tz, tz[1:])):
                for k in 'rl':
                    if za[k] < zt and zb[k] < zt:
                        d = min((p - q).length for p, q in zip(a[k], b[k])); top += d
                        if M(d) > .02: ayr.append(f"{k.upper()} {i}→{i + 1} {M(d) * 100:.0f}")
            print(f"KAYMA {c['name']}: basılı ayak klip içinde toplam {M(top) * 100:.1f} cm" + (" [" + ", ".join(ayr) + "]" if ayr else ""))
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
    sc, cam = ns['sc'], ns['cam']; E = os.environ.get   # önizleme ayarları: RX, RY (piksel), SMP (örnek), OS (kadraj genişliği), KZ (bakış yüksekliği), BAKIS (ad,ad), SAYDAM=1
    sc.cycles.samples = int(E('SMP', '8')); sc.render.resolution_x = int(E('RX', '300')); sc.render.resolution_y = int(E('RY', '400')); cam.data.ortho_scale = float(E('OS', '2.9'))
    sc.render.film_transparent = E('SAYDAM') == '1'; KZ = float(E('KZ', '.62'))
    import json as _json; _BT = _json.loads(E('BOYA_TAG', '{}'))
    # dört bakış: arkadan (oyuncu kamerası), önden (rakip), sağ yandan, üstten çapraz
    BAKIS = {'arka': (0, -1, 0.35), 'on': (0, 1, 0.35), 'yan': (1, 0.05, 0.15), 'sol': (-1, 0.05, 0.15), 'duz': (0, 1, 0.02), 'capraz': (0.45, 1, 0.22), 'tepe': (0, -1, 1.1), 'menu': (0.12, 1, 0.12), 'oyun': (0, -1, 0.65), 'oyunon': (0, 1, 0.65)}   # menu: menü kamerasının açısı (Menu.LateUpdate); oyun/oyunon: Geniş maç kamerasının 33° eğimi (arkadan / karşıdan)
    if E('BAKIS'): BAKIS = {k: BAKIS[k] for k in E('BAKIS').split(',')}
    def bak(v):
        d = Vector(BAKIS[v]).normalized(); cam.location = Vector((0, 0, KZ)) + d * 4; cam.rotation_mode = 'XYZ'
        el = math.atan2(d.z, math.hypot(d.x, d.y)); cam.rotation_euler = (math.pi / 2 - el, 0, math.atan2(d.y, d.x) + math.pi / 2)
    # Önizlemede tenis raketi (2026-12-09, yasin: "Tenis raketi bu değil ki"): hat her pozda Birdie'nin badminton raketini kurar.
    # O parçalar silinir; aynı elde, aynı eksende gerçek ölçülü tenis raketi çizilir (68,5 cm; kafa 26 × 34 cm; oyundaki
    # raket Game/SporcuView.RaketKur ile aynı oranlar). Yalnız önizleme: FBX'te raket Unity'de kodla kurulur.
    import bpy
    from mathutils import Matrix
    RTAG = ('cerceve', 'tel', 'tel2', 'grip', 'koyu')
    def _mat(ad, rgba):
        m = bpy.data.materials.get(ad)
        if m is None:
            m = bpy.data.materials.new(ad); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = rgba; b.inputs['Roughness'].default_value = .45
        return m
    _bizim = []
    def tenis_raketi(p):
        objs = ns['objs']; eski = [o for o in objs if o.get('tag') in RTAG]
        if not eski: return
        rd = Vector(p['rk']).normalized(); fn = Vector(p.get('rkFace', (1, 0, 0))); fn = fn - rd * fn.dot(rd)
        fn = fn.normalized() if fn.length > 1e-4 else rd.orthogonal().normalized()
        pts = [o.matrix_world @ v.co for o in eski if o.type == 'MESH' for v in o.data.vertices]
        # ölçek: Birdie raketi 67,5 cm çizilir (model ölçeğiyle); tenis raketi aynı ölçekten metreyle kurulur
        t0 = min(q.dot(rd) for q in pts); B = (max(q.dot(rd) for q in pts) - t0) / .675; yan = [q - rd * q.dot(rd) for q in pts if q.dot(rd) < t0 + .08]
        dip = sum(yan, Vector()) / len(yan) + rd * t0   # sapın dip ucu: el aynı yerde kalır
        for o in eski: o.hide_render = True   # silinmez: hat bir sonraki pozda kendi listesinden temizler
        for o in _bizim: bpy.data.objects.remove(o)
        _bizim.clear()
        M = Matrix.Translation(dip) @ Matrix((rd.cross(fn), fn, rd)).transposed().to_4x4()   # yerel z = raket ekseni, y = yüz normali
        def ekle(o, loc, rot=(0, 0, 0), sc=(1, 1, 1), m=None):
            o.matrix_world = M @ Matrix.Translation(loc) @ Matrix.Rotation(rot[0], 4, 'X') @ Matrix.Rotation(rot[1], 4, 'Y') @ Matrix.Diagonal((*sc, 1))
            o.data.materials.append(m); _bizim.append(o)
        koyu = _mat('tr_koyu', (.05, .07, .12, 1)); grip = _mat('tr_grip', (.96, .94, .90, 1)); cerc = _mat('tr_cerceve', (.89, .44, .23, 1)); tel = _mat('tr_tel', (.95, .95, .9, 1))
        bpy.ops.mesh.primitive_cylinder_add(radius=.016 * B, depth=.20 * B, vertices=12); ekle(bpy.context.object, (0, 0, .10 * B), m=grip)
        for sx in (-1, 1):   # boğaz: saptan kafanın iki yanına açılan çatal
            a_ = Vector((0, 0, .20 * B)); b_ = Vector((sx * .085 * B, 0, .375 * B)); d = b_ - a_
            bpy.ops.mesh.primitive_cylinder_add(radius=.010 * B, depth=d.length, vertices=8)
            ekle(bpy.context.object, (a_ + b_) / 2, rot=(0, math.atan2(d.x, d.z), 0), m=koyu)
        bpy.ops.mesh.primitive_torus_add(major_radius=1, minor_radius=.085, major_segments=40, minor_segments=8)
        ekle(bpy.context.object, (0, 0, .515 * B), rot=(math.pi / 2, 0, 0), sc=(.13 * B, .17 * B, .13 * B), m=cerc)
        for i in range(-5, 6):   # kordaj: dikey ve yatay teller, elipsin içinde kalan boyda
            x = i * .021 * B; h = .165 * B * math.sqrt(max(0, 1 - (x / (.125 * B)) ** 2))
            bpy.ops.mesh.primitive_cylinder_add(radius=.0012 * B, depth=2 * h, vertices=4); ekle(bpy.context.object, (x, 0, .515 * B), m=tel)
        for i in range(-7, 8):
            z = i * .021 * B; w = .125 * B * math.sqrt(max(0, 1 - (z / (.165 * B)) ** 2))
            bpy.ops.mesh.primitive_cylinder_add(radius=.0012 * B, depth=2 * w, vertices=4); ekle(bpy.context.object, (0, 0, .515 * B + z), rot=(0, math.pi / 2, 0), m=tel)
    # Raket gövdeden geçmesin (2026-12-17, yasin: "Raket içinden geçmemeli fizik buna göre yapılmalı"): ICTEN=1 ile her pozda
    # raketin sap dışındaki parçalarının (boğaz, çerçeve, teller) köşeleri gövde, giysi ve saç yüzeylerine göre ölçülür; yüzeyin
    # içinde kalan en derin nokta ve en dar boşluk yazılır. Sapı tutan el sayılmaz (sap köşeleri ölçülmez).
    from mathutils.bvhtree import BVHTree
    def icten(etiket):
        # Kesişim testi: raket parçalarının yüzeyi (BVH) gövde, giysi, saç ve bant yüzeyleriyle üçgen düzeyinde karşılaştırılır.
        # (İlk denemede en yakın nokta normaliyle "içeride" demek açık yüzeylerde, saçta yanıltıyordu.)
        dg = bpy.context.evaluated_depsgraph_get()
        def dunya(o):   # BVHTree.FromObject nesne uzayında kurar; dünya uzayı için köşeler matrix_world ile taşınır
            e = o.evaluated_get(dg); m = e.to_mesh(); W = o.matrix_world
            t = BVHTree.FromPolygons([W @ v.co for v in m.vertices], [tuple(p.vertices) for p in m.polygons]); e.to_mesh_clear(); return t
        govde = [o for o in bpy.data.objects if o.type == 'MESH' and not o.hide_render and o not in _bizim and o.get('tag') not in RTAG]
        agac = [(o.name, dunya(o)) for o in govde]
        kes = {}; dar = (9., '')
        # Sap (2026-12-22): eskiden hiç ölçülmüyordu, çünkü onu tutan el kesişirdi; kadın gövdesinde sapın başın içinden geçtiği
        # poz bu yüzden sayılmadı. Şimdi sap, eli ve ön kolu dışında kalan yüzeylere (gövde, baş, saç, bant, giysi) göre ölçülür.
        EL_ = ('hand_', 'thumb', 'index', 'middle', 'ring', 'pinky', 'lowerarm')
        def elsiz(o):
            gi = {g.index for g in o.vertex_groups if g.name.startswith(EL_)}
            el = {v.index for v in o.data.vertices if sum(g.weight for g in v.groups if g.group in gi) > .2}
            e = o.evaluated_get(dg); m = e.to_mesh(); W = o.matrix_world
            ps = [tuple(p.vertices) for p in m.polygons if not any(i in el for i in p.vertices)]; t = BVHTree.FromPolygons([W @ v.co for v in m.vertices], ps); e.to_mesh_clear()
            ad = lambda i: max(o.data.vertices[i].groups, key=lambda g: g.weight, default=None)
            return t, lambda i: (lambda g: o.vertex_groups[g.group].name if g else '-')(ad(ps[i][0]))   # yüz → en baskın kemik
        for o in _bizim:
            if o.data.materials and o.data.materials[0].name == 'tr_grip':
                ro = dunya(o)
                for b in govde:
                    if b.get('tag') == 'bilek': continue
                    t_, kemik = elsiz(b)
                    for _, i_ in ro.overlap(t_): k_ = f'sap×{b.name}:{kemik(i_)}'; kes[k_] = kes.get(k_, 0) + 1
                continue
            ro = dunya(o)
            for ad_, t_ in agac:
                k_ = len(ro.overlap(t_))
                if k_: kes[ad_] = kes.get(ad_, 0) + k_
                for v in list(o.data.vertices)[::3]:
                    r = t_.find_nearest(o.matrix_world @ v.co)
                    if r[0] is not None and r[3] < dar[0]: dar = (r[3], ad_)
        print(f'ICTEN {etiket}: kesişen üçgen {sum(kes.values())} {kes}, en dar boşluk {dar[0]*175:.1f} cm ({dar[1]})')
    n = 0
    # ICTEN_KLIP=1: anahtar pozlar yerine her klibin FBX'e giden tüm pozları (TENIS_CLIPS) ölçülür
    for ad, ps in (ns['TENIS_CLIPS'] if E('ICTEN_KLIP') else ns['TENIS_KEYS']).items():
        if SEC and ad not in SEC: continue
        if E('ICTEN_ARA'):   # FBX'in kurduğu ara kareler de (poz başına 3 kare, unity_fbx.py ARA): iki pozun arasında raket bacaktan geçebilir
            _b, _s = (int(x) for x in E('ICTEN_ARA').split('-')) if '-' in E('ICTEN_ARA') else (0, len(ps) - 1)
            ps = [ps[i] if j == 0 else ns['mix'](ps[i], ps[i + 1], j / 3) for i in range(_b, min(_s, len(ps) - 1)) for j in range(3)]
        for j, p in enumerate(ps):
            ns['build'](p); ns['hide_bands'](False); tenis_raketi(p)
            if E('ICTEN'):
                icten(f'{ad}{j}')
                if E('ICTEN') == 'yalniz': n += 1; continue   # yalnız ölçüm, resim yok
            # BOYA_TAG (2026-12-13, dükkan küçük resimleri): {"forma": [r,g,b,a], ...} parça etiketine göre renk (oyundaki
            # SporcuView.Giy ile aynı etiketler; ayakkabıda yalnız yuva 0 = saya). Raket çerçevesi için "cerceve".
            for o in bpy.data.objects:
                _t = o.get('tag') or (o.name.split('__')[-1] if '__' in o.name else '')
                _r = _BT.get('cerceve') if o.name.startswith('raket_kafa') or (o.type == 'MESH' and any(m and m.name == 'tr_cerceve' for m in o.data.materials)) else _BT.get(_t)
                if o.type != 'MESH' or o.hide_render or _r is None: continue
                for k_, m_ in enumerate(o.data.materials):
                    if m_ is None or (_t == 'ayakkabi' and k_ > 0): continue
                    m2 = m_.copy(); m2.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = _r; o.data.materials[k_] = m2
            for v in BAKIS: bak(v); ns['render'](f'{OUT}/{ad}{j}_{v}.png')
            n += 1
    print('TENIS ONIZLE', n, 'poz')
