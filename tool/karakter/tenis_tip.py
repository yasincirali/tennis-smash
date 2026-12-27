# Tenis oyuncusu tipi (2026-12-12): Birdie oyuncak.py'nin tip tablosuna eklenen gerçek oranlı atlet. Alanların anlamı Birdie
# oyuncak.py TIPLER notunda. Oyuncak tiplerinden farkı: gövde, kol ve bacak eksenleri bükülmez (1,0 = gerçek insan oranı);
# baş, el ve ayak yalnız telefonda okunacak kadar büyür (yaklaşık 7 baş boyu). Konsept: /mnt/project-files/tennis-smash/
# karakter-konsept/konsept_sade.png (atletik, geniş omuz, ince bel, belirgin ön kol ve baldır).
import math, os as os_
TIPLER = {
    'tenisci': dict(cins=1., kas=.82, kilo=.38, boyh=.6, etnik=(1 / 3, 1 / 3, 1 / 3), omuz=1.04, kalca=.98, sac='anime', sacRenk='#5B341F',
                    boy=1.0, bas=1.16, el=1.10, ayak=1.06, govde=(1., 1.04, 1.02), kalcaR=1., boyun=(1., 1.06), klav=1.08, kol=(1., 1.12), bacak=(1., 1.10),
                    raket=1.0, hacim=1.3),
    # Kadın oyuncu (2026-12-22, yol haritası 13): aynı MakeHuman ağı ve iskelet, makro cinsiyet 0. Gerçek oran: omuz biraz dar,
    # kalça biraz geniş, boyun ve bilek ince, kas atletik (tenisçi ön kolu ve baldırı belirgin). Baş, el ve ayak büyütmesi
    # erkekten az (telefonda okunur, oyuncaklaşmaz). boy erkekle aynı model biriminde: poz hedefleri ortak; oyundaki 1,76 m
    # boyu Unity verir (Game/SporcuView BOYLAR). kasK: ince kaş.
    'tenisci_kadin': dict(dudak=1.25, kasK=.52, kirpik=1.0, cins=0., kas=.74, kilo=.40, boyh=.6, etnik=(1 / 3, 1 / 3, 1 / 3), omuz=.98, kalca=1.02, sac='atkuyrugu', sacRenk='#5B341F',
                    boy=1.0, bas=1.15, el=1.06, ayak=1.02, govde=(1., 1.0, 1.0), kalcaR=1., boyun=(1., 1.0), klav=1.02, kol=(1., 1.06), bacak=(1., 1.06),
                    raket=1.0, hacim=1.3),
}
# FBX'te kalan saç biçimleri (Birdie sac_ayk.SAC_IDS'ten; oyundaki sıra ve adlar Core/Kisi.cs SAC). Hepsi bandın altına oturanlar
# olmalı: uyum yoksa sonra() durur (bant oyunda her saçla takılır).
SACLAR = ('anime', 'kisa', 'yan', 'kazima', 'orgu', 'topuz', 'atkuyrugu', 'iki_orgu')
# oyuncak.py ortam ayarları (yalnız verilmemişse): göz bölgesi büyütmesi gerçek oranlı başta daha küçük
# Dudak (2026-12-22, maç sonu yüz çekimi): Birdie ağızda bir elipsi deriden kesip boyar; gerçek oranlı yüzde leke ağız çizgisinin
# 6 mm üstünde, burun altında ve gri duruyordu. Kesim kapatıldı (DUDYUK ~0), yerine yüze oturan iki ince şerit (dudaklar()).
ORTAM = {'BS_OY_GOZ': '1.22', 'BS_OY_DUDYUK': '.00005'}
ORTAM_TIP = {'tenisci_kadin': {'BS_OY_GOZ': '1.26'}}   # kadın yüzü: göz biraz iri (aynı ağ, aynı yöntem)


def legen_egim(p):
    """Pozun leğen eğimi (tenis.py insan.py yaması): 'legen' = (öne °, sağa °); yoksa birim dönüş."""
    import math
    from mathutils import Matrix, Vector
    l = p.get('legen')
    if not l or (abs(l[0]) < 1e-6 and abs(l[1]) < 1e-6): return Matrix.Identity(3)
    x, y = math.sin(math.radians(l[1])), math.sin(math.radians(l[0]))
    return Vector((0, 0, 1)).rotation_difference(Vector((x, y, math.sqrt(max(0, 1 - x * x - y * y))))).to_matrix()


def dudaklar(serit, hb, J, gm, mat, tip):
    """Üst ve alt dudak: kaş ve kirpikle aynı yöntem (yüze ışınla oturan şerit), ağız çizgisinin iki yanında."""
    a, b = J['oris03.L____head'], J['oris03.R____head']; k = tip.get('dudak', 1.); zm = (a.z + b.z) / 2 - .0141; w = .0170; out = []
    # (u: ortadan köşeye −1…1, çizgiden uzaklık, yarı kalınlık); üstte ortada küçük çentik
    ust = [(-1, .0002, .0003), (-.6, .0018, .0015), (-.22, .0031, .0027), (0, .0026, .0022), (.22, .0031, .0027), (.6, .0018, .0015), (1, .0002, .0003)]
    alt = [(-.86, -.0006, .0003), (-.5, -.0028, .0020), (0, -.0038, .0030), (.5, -.0028, .0020), (.86, -.0006, .0003)]
    for ad, yol in (('oy_dudak_ust', ust), ('oy_dudak_alt', alt)):
        out.append(serit(hb, [(u * w, zm + z * k + .0010 * u * u) for u, z, g in yol], [g * k for u, z, g in yol], .0014, ad, mat, 'kas', ymin=gm.y - .02))
    return out


def kadin_saci_kur():
    """Kadın gövdesinde saç çizgisi (yalnız bellekte; Birdie dosyası değişmez): şakakta aşağı iner, kulak önünden yüzü
    çerçeveleyen iki ince tutam sarkar. İlk çizimde (2026-12-22) bandın altında şakak çıplaktı, kazınmış baş gibi okunuyordu.
    Kazıma ve örgüde tutam yok."""
    import sac_ayk as SA, bmesh
    from mathutils import Vector
    _ciz, _kur = SA.cizgi, SA._sac_kur
    def cizgi(B, alin=.057, sakak=.017, ense=-.075, kulakz=.030, ense_gen=None): return _ciz(B, alin, -.020, ense, .022, ense_gen)
    def kur(B, sid):
        o = _kur(B, sid)
        if sid in ('kazima', 'orgu'): return o
        nk = o['kabuk_n']; bm = bmesh.new()
        for sx in (1, -1):
            for az, uz, r in ((66, -34, .0085), (76, -20, .0075)):
                yol = []
                for j in range(7):
                    u = j / 6; q, n = B.yuzey(B.yon(sx * (az + 6 * u * u), 26 + (uz - 26) * u)); yol.append(q + n * (.0035 + .0025 * u))
                SA.tup(bm, yol, [r * .9, r, r, r * .95, r * .8, r * .5, 0.], kenar=6)
        o = SA._birlestir(o, [SA._ek_nesne(bm, 'sac_tutam_ek')]); o['kabuk_n'] = nk
        return o
    SA.cizgi, SA._sac_kur = cizgi, kur


SRGB = lambda h: tuple(((int(h[i:i + 2], 16) / 255 + .055) / 1.055) ** 2.4 if int(h[i:i + 2], 16) / 255 > .04045 else int(h[i:i + 2], 16) / 255 / 12.92 for i in (1, 3, 5))
# Konsept renkleri (FBX'in taşıdığı varsayılanlar; oyun forma, şort ve ayakkabıyı yine kendi boyar)
RENK = {'oy_sort': '#14213D', 'oy_ayakkabi': '#F6F1E7', 'oy_orta_taban': '#F6F1E7', 'oy_taban': '#D7F23C', 'oy_ten': '#D9996B', 'oy_dudak': '#B9674F', 'oy_corap': '#F6F1E7',
        'ayk_ust': '#F6F1E7', 'ayk_klasik_orta': '#F6F1E7', 'ayk_klasik_dis': '#D7F23C', 'ayk_klasik_vurgu': '#D7F23C', 'ayk_klasik_plaka': '#D7F23C'}


def renk(ad, c):
    """oyuncak._mat buraya sorar: konseptte rengi olan malzeme o rengi alır (doğrusal), olmayan Birdie'ninkini korur."""
    return SRGB(RENK[ad]) if ad in RENK else c


def sonra(s):
    """Oyuncak kurulduktan sonra: SACLAR ve seçili ayakkabı kalır (Birdie 16 saç ve 5 ayakkabıyı FBX'e koyar; dosya küçük
    kalsın). 2026-12-22'ye kadar yalnız tek saç kalıyordu. Ayakkabı sayası (ayk_ust) ve tabanı konsept rengini alır."""
    import bpy
    uyumsuz = [k for k in SACLAR if not s.sac_bant.get(k)]
    if uyumsuz: raise SystemExit('tenis_tip: bandın altına oturmayan saç: ' + ', '.join(uyumsuz))
    for ad, sec in (('saclar', SACLAR), ('ayakkabilar', (s.ayk_sec,))):
        d = getattr(s, ad)
        for k in [k for k in d if k not in sec]:
            o = d.pop(k)
            if o in s.kalici: s.kalici.remove(o)
            bpy.data.objects.remove(o)
    if hasattr(s, 'sac_bant'): s.sac_bant = {k: v for k, v in s.sac_bant.items() if k in SACLAR}
    if hasattr(s, 'meta_ek'): s.meta_ek['sac'] = [x for x in s.meta_ek['sac'] if x['id'] in SACLAR]; s.meta_ek['ayakkabi'] = [x for x in s.meta_ek['ayakkabi'] if x['id'] == s.ayk_sec]
    for o in s.ayakkabilar.values():
        for m in o.data.materials:
            if m and m.name == 'ayk_ust': m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (*SRGB(RENK['oy_ayakkabi']), 1); m.diffuse_color = (*SRGB(RENK['oy_ayakkabi']), 1)
    import os
    if os.environ.get('TS_KIYAFET', '1') != '0': kiyafet_giy(s)
    print('tenis_tip: parçalar', [(o.name, o.get('tag'), len(o.data.polygons), [m.name for m in o.data.materials]) for o in s.kalici])


def kiyafet_giy(s):
    """Kumaş benzetimiyle üretilmiş forma, şort ve yeni ayakkabı eski ağların yerine geçer (2026-12-24, kumas.py, kort_ayakkabisi.py). Ad, etiket ve
    malzeme aynı kalır: Dükkan'ın renk ve desenleri çalışır. Veri tool/karakter/kiyafet_veri/<gövde>.npz; TS_KIYAFET=0 eski kıyafet (benzetimin girdisi)."""
    import os
    import numpy as np, kort_ayakkabisi, kumas
    ad = 'atlet_kadin' if os.environ.get('BS_OY_TIP') == 'tenisci_kadin' else 'atlet'; yol = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'kiyafet_veri', ad)
    P = {o.get('tag'): o for o in s.kalici if o.get('tag') in ('govde', 'forma', 'sort')}; ayk = s.ayakkabilar[s.ayk_sec]; kem = {b.name: (s.ao.matrix_world @ b.head_local) / kumas.M for b in s.ao.data.bones}
    v = np.array([tuple(P['forma'].matrix_world @ x.co) for x in P['forma'].data.vertices]); y = np.load(yol + '.npz')['forma_v']   # aynı uzay mı: yeni forma eskisinin üstünde
    if abs(v.mean(0) - y.mean(0)).max() > .03: raise SystemExit('tenis_tip: kıyafet verisi iskelete oturmuyor (%s / %s)' % (v.mean(0), y.mean(0)))
    # Çarpışma çözücüsü eski ağların kopyasıyla çalışmaya devam eder: hareketler kıyafetten bağımsız, daha önce ölçülmüş hallerinde kalır.
    import bpy
    for i, o in enumerate(s.C.par):
        if o in (P['govde'], P['forma'], P['sort'], ayk):
            k = o.copy(); k.data = o.data.copy(); k.name = 'cozucu_' + o.name; k.hide_render = True; bpy.context.scene.collection.objects.link(k); s.C.par[i] = k
            if getattr(s.I, 'tut', None) and s.I.tut.govde is o: s.I.tut.govde = k   # tutuş ölçümü de eski köşe numaralarıyla
    h = kort_ayakkabisi.hucreler(ayk, kumas.M); kumas.hazirla(P['govde'], P['forma'], kem, yol + '.npz')
    kumas.giydir(P['forma'], yol + '.npz', 'forma'); kumas.giydir(P['sort'], yol + '.npz', 'sort')
    kort_ayakkabisi.uret(yol + '_ayk.npz', {k: tuple(x) for k, x in kem.items()}, *((.306, 1.) if ad == 'atlet' else (.288, .92)), h); kumas.giydir(ayk, yol + '_ayk.npz', 'ayakkabi'); os.remove(yol + '_ayk.npz')


# El ve raket (2026-12-12, yasin: "Ama reketi de katı cisim gibi algılamalı, eli içinden geçmemeli"). Birdie çözücüsü raketi
# gövdeden ve sol koldan döndürerek uzaklaştırır ama badmintonda boş el rakete hiç yaklaşmaz; teniste sol el hazır duruşta
# boynu tutar, iki elli backhand'de sapı kavrar. Çözücüden sonra sol elin ve ön kolun yüzey noktaları raketin örnek
# noktalarına ölçülür: raket borusunun içine giren nokta varsa sol bilek, el merkezinden dışa doğru itilir (dirsek IK ile
# izler). El raketin yüzeyine yaslanır, içinden geçmez. Toplam itme 9 cm ile sınırlı (poz bozulmasın); kalan girme
# s.el_raket'te tutulur ve klip başına basılır (TS_EL_RAKET=0 kapatır, ölçüm sürer).
VURUS_KLIP = ('fh', 'bh', 'overhead', 'serve')
ONKOL_R = .035   # sol ön kolun yarıçapı + pay (model birimi)
EL_R, EL_PAY, EL_MAX = .013, .003, .09   # raket borusu yarıçapı + pay (model birimi; 1 birim ≈ 1,75 m)


def el_raket_olc(s, T):
    from mathutils import Vector
    C = s.C; mw = s.ao.matrix_world; C.degerlendir()
    palm = T['_C'] if '_C' in T else mw @ s._avuc('r')
    # kordaj: Birdie örnekleri yalnız çerçeve, şaft ve sap (teller çerçevenin içinde, gövdeye karşı gerekmiyordu). El kafanın
    # ortasından geçebilir; kafa noktaları merkeze doğru doldurulur (yerel çerçevede bir kez), raket_dunya ikisini de taşır.
    if not hasattr(C, 'ts_dolu'):
        yer = list(C.rk_yerel); ym = max(q.y for q in yer); kafa = [q for q in yer if q.y > .45 * ym]
        mk = sum(kafa, Vector()) / len(kafa); C.ts_dolu = yer + [mk] + [mk + (q - mk) * t for q in kafa for t in (.2, .4, .6, .8)]
    asil = C.rk_yerel; C.rk_yerel = C.ts_dolu
    try: tum = C.raket_dunya(T['_el'], T['_rk'], T['_fn']) if '_el' in T else C.raket_dunya(palm, T['rk'], T['rkFace'])
    finally: C.rk_yerel = asil
    el = C.noktalar('elL'); pts = el + C.noktalar('onkolL')
    if not pts or not tum: return 0., None, None
    mer = sum(el, Vector()) / len(el) if el else sum(pts, Vector()) / len(pts)
    en = (0., None, None)
    for p_ in pts:
        q = min(tum, key=lambda v: (v - p_).length_squared); g = EL_R - (p_ - q).length
        if g > en[0]: en = (g, q, mer)
    return en


def el_raket_kur(sinif, insan):
    import os
    coz0 = sinif.coz
    def coz(s, T, tur=20):
        s.I._carp = s.C; T = coz0(s, T, tur); I = s.I; wr0 = T['wrL'].copy(); g = 0.; g0 = None
        for _ in range(14):
            I.uygula(T)
            if T.get('_sol', (0., 0.))[0] > .02: g = 0.; g0 = 0. if g0 is None else g0; break   # sol el raketi tutuyor (sol_tutus)
            g, q, mer = el_raket_olc(s, T)
            if g0 is None: g0 = g
            if g <= 0 or os.environ.get('TS_EL_RAKET') == '0': break
            d = mer - q
            if d.length < 1e-5: d = T['wrL'] - q
            wr = T['wrL'] + d.normalized() * (g + EL_PAY); f = wr - wr0
            if f.length > EL_MAX: wr = wr0 + f * (EL_MAX / f.length)
            sh = T['shL']; el, wr = insan._ik(sh, wr, I.UA, I.FA, T['elL'] - (sh + wr) / 2); T['elL'] = el; T['wrL'] = wr
        if os.environ.get('TS_EL_IZ'): print('EL-RAKET önce %.1f cm, sonra %.1f cm, bilek itme %.1f cm' % (max(g0 or 0, 0) * 175, max(g, 0) * 175, (T['wrL'] - wr0).length * 175))
        s.el_raket = max(g, 0.); s.el_raket_en = max(getattr(s, 'el_raket_en', 0.), s.el_raket)
        return T
    sinif.coz = coz


# ================= SOL EL TUTUŞU ve sapın eldeki yeri (2026-12-24) =================
# yasin: "Karşılama pozisyonunda raket el ve diğer el sporun doğasına uygun olmalı". Ölçüm: sol elin parmakları sap ekseninden ~17 cm uzakta, açık
# duruyordu (bilek raketin üstüne konuyor, el ön kol yönünde uzanıp gidiyordu; iki elli backhand'de de). Sağ el ise Birdie'nin 38 cm'lik badminton
# sapının dibini tutuyordu, tenis tutuşu 20 cm olduğu için raketin dibi avucun ortasında bitiyordu.
#  - sap_yeri(): elin topuğu tenis raketinin dibinin ~1 cm üstünde (dört tutuş tipinde de).
#  - sol_tutus_kur(): pozun 'sol' = (ağırlık, uzaklık) kanalı 1 iken sol el rakette bir tutuş çerçevesi alır (tutus.El.eksen: avuç, sap ekseni), sapın
#    çevresindeki açı bilek ve ön kol en rahat olacak şekilde seçilir, bilek ve dirsek oradan çözülür, parmaklar sapa sarılır. 0 iken eski serbest el;
#    arada el raketten ayrılırken açılır. Kaynak: iki elli backhand'ci hazırda iki elini de sapta tutar (ftptennis.net, playyourcourt.com).
def sap_yeri(tut):
    import os, tutus
    L = -tut.y0 / .55; fark = L * (.5 - 10. / 37.7) + L * 1. / 37.7 - .010   # 37,7 cm sapın ortası = 20 cm tenis tutuşunun ortası (SporcuView.RaketKur)
    for t in tutus.TIP.values():
        if not t.get('tenis'): t['dip'] += fark; t['tenis'] = True
    # Tutuş kare kare değişmez: Birdie bileğe sığmayan pozda forehand ↔ başparmak tutuşu arasında geçiyordu, teniste raket bir karede elde 50–80°
    # dönüyordu (yuzjump ölçümü). Tek tutuş; sığmayan burulmayı tutus.el_kur'un sürekli kayması karşılar (gerçek oyuncunun sapı elinde çevirmesi).
    if os.environ.get('TS_TEKTUT', '1') == '1': tutus.TIP['bh'] = dict(tutus.TIP['on'])
    # Serviste kıta (continental) tutuşu (2026-12-26, yasin: "servis vuruş anında oyuncunun raket tutuş ... uygun durmalı"): işaret kökü üst sağ yüzde, yani raket
    # yüzü avuca paralel değil, forehand tutuşundan bir yüz (45°) backhand'e dönük. Ön kol temasta içe döner (pronasyon), yassı avuçla itmez.
    tutus.TIP['kita'] = dict(tutus.TIP['on'], yuz=tutus.TIP['on']['yuz'] + float(os.environ.get('TS_KITA', '45')))
    tutus.KLIP_TUTUS.update({k: 'kita' for k in KLIP_KITA})
KLIP_KITA = tuple('serve_' + t + y for t in ('setup', 'flat', 'kick', 'slice') for y in ('', '_av'))


def sol_tutus_kur(m, insan):
    import bpy
    from mathutils import Vector, Matrix, Quaternion
    I_ = m.OyIskelet; hed0, uyg0 = I_.hedef, I_.uygula
    def hedef(s, p):
        T = hed0(s, p); T['_sol'] = tuple(p.get('sol', (0., .055))); return T
    def uygula(s, T):
        if s.tut and not getattr(s.tut, 'sap_tamam', False): sap_yeri(s.tut); s.tut.sap_tamam = True
        uyg0(s, T); w, uz = T.get('_sol', (0., 0.))
        if s.tut and os_.environ.get('TS_SAG_IZ'): b = getattr(s.tut, 'bilgi', None); print('SAG', b and b[0], b and round(b[1], 2), 'kayma', round(getattr(s.tut, 'kayma', 0)), 'kalan', round(getattr(s.tut, 'kalan', 0)), 'acilar', getattr(s.tut, 'acilar', None), 'ekR', getattr(s.tut, 'ekR', None))
        if s.tut and w > 1e-3: _sol_kur(s, T, min(1., w), uz)
    I_.hedef, I_.uygula = hedef, uygula

    def _cer(y, z):
        z = (z - y * z.dot(y)).normalized(); return Matrix((y.cross(z), y, z)).transposed()
    def _govde_bvh(s, cp):   # gövde ve uyluk, sol kola bağlı köşeler hariç: koltuk altı kolla birlikte kabarıp çözümü kare kare oynatmasın
        from mathutils.bvhtree import BVHTree
        if '_ts_govde' in cp._bvh: return cp._bvh['_ts_govde']
        if not hasattr(cp, '_ts_serbest'):
            cp._ts_serbest = []
            for o in cp.par:
                kol = {g.index for g in o.vertex_groups if g.name.endswith('_l') and g.name.startswith(('clavicle', 'upperarm', 'lowerarm', 'hand'))}
                cp._ts_serbest.append([not any(g.group in kol and g.weight > .02 for g in v.groups) for v in o.data.vertices])
        vs = []; fs = []
        for ix, o in enumerate(cp.par):
            b = len(vs); vs += cp.V[ix]; ok = cp._ts_serbest[ix]; fs += [[b + i for i in f] for f, c in cp.fk[ix] if c in ('govde', 'uylukR', 'uylukL') and all(ok[i] for i in f)]
        t = BVHTree.FromPolygons(vs, fs) if fs else None; cp._bvh['_ts_govde'] = t; return t
    def _sol_kur(s, T, w, uz):
        import tutus
        tt = s.tut; el = tt.el['l']; P = tt.P; ao = s.ao; pb = ao.pose.bones; B = ao.data.bones; L = bpy.context.view_layer; mw3 = ao.matrix_world.to_3x3().normalized()
        gev = .0012; h, C, _ = el.eksen('on', tt.gr, gev); hw = T['_rk']; C1 = T['_C'] + hw * uz; sh = T['shL']; Mb = _cer(h, (el.n - h * el.n.dot(h)))
        serbest = T['wrL'] + (T['_wrLs'] - T['_wrLson'] if '_wrLson' in T else Vector())   # çözücünün itmesi serbest bileğe eklenir
        if '_elL0' not in T: T['_elL0'] = (T['elL'].copy(), T['wrL'].copy())   # pozun kendi ipucu: aynı karede yinelenen çözüm kendi sonucuna yaslanıp kaymasın
        el0, wr0_ = (T['elL'], T['wrL']) if str((tt.bilgi or ('',))[0]).startswith(VURUS_KLIP) else T['_elL0']; ip = el0 - (sh + wr0_) / 2; ref = T['_fn']; UF = s.UA + s.FA; R0 = _cer(hw, ref)
        yz = T['rkFace'] - hw * T['rkFace'].dot(hw); yz = yz.normalized() if yz.length > 1e-4 else ref   # avuç yüzle aynı yöne bakar (doğu tutuşu): el rakette dönmez
        # ön kol gövdeye ve formaya girmez: dirsek ona göre seçilir (el sapta kilitli olduğu için çözücünün itmesi burada işe yaramaz)
        cp = getattr(s, '_carp', None); gb = _govde_bvh(s, cp) if cp is not None and hasattr(cp, '_bvh') else None
        def sikis(e, wr):   # ön kolun gövde yüzeyine payından ne kadar yakın olduğu (model birimi)
            en = 0.
            for t in (.25, .45, .65, .85, 1.):
                q = e.lerp(wr, t); loc, nr_, _i, d_ = gb.find_nearest(q, .3)
                if loc is not None: en = max(en, ONKOL_R - (-d_ if (q - loc).dot(nr_) < -.8 * d_ else d_))
            return en
        # Vuruş kliplerinde uçlar hazır duruştaki çözüme yaslanır (kapan), ortada kol serbesttir; hazır, karşılama ve adım kliplerinde dirsek açık (duz).
        bl = tt.bilgi or ('', 0., 0, 0); vurus = str(bl[0]).startswith(VURUS_KLIP); son_ = (bl[3] - 1 - bl[1]) if len(bl) > 3 and bl[3] else 9.
        kapan = max(0., 1 - min(bl[1], son_ / 2)) if vurus else 0.; duz = kapan if vurus else 1.; haz = getattr(s, '_solHaz', None); haz = None if bl[0] == 'idle_ready' and bl[1] < 1e-6 else haz
        sag = (T['shR'] - sh).normalized()
        def dene(fi, sv=0.):   # fi: elin sap çevresindeki açısı, sv: dirseğin omuz–bilek ekseni çevresinde ipucundan sapması
            R = Matrix.Rotation(fi, 3, hw) @ R0 @ Mb.transposed(); wr = C1 - R @ C; d = (wr - sh).length
            ek = wr - sh; ip2 = Quaternion(ek.normalized(), sv) @ ip if sv else ip; e, wr2 = insan._ik(sh, wr, s.UA, s.FA, ip2); f = (wr2 - e).normalized(); a = (R @ el.a).normalized(); n = (R @ el.n).normalized()
            ua = (e - sh).normalized(); n0 = ua.cross(f); tw = insan._aci(f, n0.normalized(), n) if n0.length > 1e-4 else 0.
            sw = a.angle(f); sap = (n - hw * n.dot(hw)).angle(yz); sap = min(sap, math.pi - sap + .35)   # raket iki yüzlü
            c = sw * sw + 1.5 * sap * sap + .5 * max(0., abs(tw or 0.) - .7) ** 2 + 60 * max(0., d / UF - .97) ** 2 + 4 * (max(0., sw - 1.05)) ** 2 + .3 * sv * sv
            c += 3. * duz * max(0., ua.z + .80) ** 2   # dirsek gereksiz yere omuz hizasına kalkmaz
            c += 4. * duz * max(0., ua.dot(sag) + .05) ** 2   # sol dirsek gövdenin önüne çaprazlanmaz, sağdaki gibi dışa açık durur
            if gb is not None: c += 12000 * sikis(e, wr2) ** 2
            if onc:   # önceki kareye yakın çözüm: el sapta, dirsek de omuz çevresinde kare kare sıçramaz
                nr = (R0.transposed() @ n); c += (1. if w > .999 else 1.5) * nr.angle(onc[0]) ** 2 + 1. * (e - sh).normalized().angle(onc[1]) ** 2
            for ref_, ag in ((haz, 2 * (kapan if vurus else 1.)), (gec.get(0.) if not vurus and bl[1] > 1e-6 else None, 4.)):   # duruş kliplerinde el raketi hep aynı tutar
                if ref_ and ag > 0: c += ag * ((R0.transposed() @ n).angle(ref_[0]) ** 2 + (e - sh).normalized().angle(ref_[1]) ** 2)
            return c, R, wr2, e, fi, sw, tw, sap, sv, (wr2 - wr).length
        gec = getattr(s, '_solGec', {}); gec = gec if gec.get('klip') == bl[0] else {'klip': bl[0]}; s._solGec = gec
        onc = max((k_ for k_ in gec if k_ != 'klip' and bl[1] - .7 < k_ < bl[1] - 1e-6), default=None); onc = gec.get(onc)
        ad = [dene(math.radians(15 * i), math.radians(25 * j)) for i in range(24) for j in range(-3, 4)]; b = min(ad, key=lambda q: q[0]); st = math.radians(8)
        for _ in range(5):
            b = min([b, dene(b[4] - st, b[8]), dene(b[4] + st, b[8]), dene(b[4], b[8] - st), dene(b[4], b[8] + st)], key=lambda q: q[0]); st *= .6
        _, R, wr, e, fi, sw, tw, sap, sv, acik = b; Rg = R
        gec[bl[1]] = (R0.transposed() @ (R @ el.n).normalized(), (e - sh).normalized())
        if bl[1] < 1e-6: gec[0.] = gec[bl[1]]
        if bl[0] == 'idle_ready' and bl[1] < 1e-6: s._solHaz = gec[bl[1]]
        if __import__('os').environ.get('TS_SOL_IZ'): print('SIKIS', bl[0], round(bl[1], 2), 'fi %.0f sv %.0f maliyet %.2f' % (math.degrees(fi), math.degrees(sv), b[0]), 'sikis cm %.1f' % ((sikis(e, wr) if gb is not None else 0) * 175), 'ua %.2f %.2f %.2f' % tuple((e - sh).normalized()), 'sh %.3f %.3f %.3f' % tuple(sh), 'C1 %.3f %.3f %.3f' % tuple(C1), 'yuz %.2f %.2f %.2f' % tuple(yz), 'wr0 %.3f %.3f' % (T['_elL0'][0].x, T['_elL0'][1].x))
        # ayrılırken: bilek serbest hedefe, el dönüşü serbest yöne kayar
        if w < .999:
            wr = serbest.lerp(wr, w); ip3 = Quaternion((wr - sh).normalized(), sv * w) @ ip; e, wr = insan._ik(sh, wr, s.UA, s.FA, ip3)
        T['_wrLs'] = serbest; T['_wrLson'] = wr.copy(); T['wrL'] = wr; T['elL'] = e
        def aim(n, hedef):
            q = pb[n]; M = q.matrix.copy(); y = (M.to_3x3() @ Vector((0, 1, 0))).normalized(); d = (hedef - M.translation).normalized()
            N = y.rotation_difference(d).to_matrix().to_4x4() @ Matrix(M.to_3x3()).to_4x4(); N.translation = M.translation; q.matrix = N; L.update()
        aim('upperarm_l', e); aim('lowerarm_l', wr)
        f = (wr - e).normalized(); Rrel = B['lowerarm_l'].matrix_local.to_3x3().inverted() @ B['hand_l'].matrix_local.to_3x3()
        def burulma():   # eldeki istenen dönüşün ön kol eksenindeki payı
            N = pb['lowerarm_l'].matrix.to_3x3().normalized() @ Rrel; Q = (Rh @ N.inverted()).to_quaternion(); return tutus.q_aci(tutus.swing_twist(Q, f)[1], f)
        aim_el = pb['lowerarm_l'].matrix.to_3x3().normalized() @ Rrel   # serbest el: ön kolla düz
        Rh = Rg if w > .999 else aim_el.to_quaternion().slerp(Rg.to_quaternion(), w).to_matrix()
        # üst kol: dirseğin iç yüzü (dinlenmede öne bakan yüz) ön kolun büküldüğü yana döner; yoksa deri dirsekte yandan katlanıp kararıyordu
        ax = (e - sh).normalized(); ic = pb['upperarm_l'].matrix.to_3x3() @ (B['upperarm_l'].matrix_local.to_3x3().inverted() @ Vector((0, 1, 0))); t = insan._aci(ax, (ic - ax * ic.dot(ax)).normalized(), f) or 0.
        if __import__('os').environ.get('TS_SOL_IZ'): print('DIRSEK sol %.0f°' % math.degrees(t))
        insan.burgu_uygula(pb, 'upperarm_l', max(-1.4, min(1.4, t * .8)), ax, L); aim('lowerarm_l', wr); insan.burgu_uygula(pb, 'lowerarm_l', burulma() * .65, f, L)
        M = Rh.to_4x4(); M.translation = pb['hand_l'].matrix.translation.copy(); pb['hand_l'].matrix = M; L.update()
        s.sol_iz = dict(bukme=math.degrees(sw), burulma=math.degrees(tw or 0.), uzaklik=(wr - sh).length / UF)
        # parmaklar
        if s.parmak_coz:
            P.rahat('l'); ac = {n: q.copy() for n, q in P.Q.items() if P.kof.get(n) == 'l'}
            Hm = ao.matrix_world @ pb['hand_l'].matrix; Cw = Hm @ C; hh = (Hm.to_3x3().normalized() @ h).normalized(); P.ekR['l'] = {}
            P.sar('l', Cw, hh, tt.gr, gev, 'on'); u = w * w
            # başparmak: sapın üstünden dolanır, ucu orta parmağa doğru (Birdie'nin hedefinde uç sapın 1,5 cm üstünde havada kalıyordu)
            nw = (Hm.to_3x3().normalized() @ el.n); nw = (nw - hh * nw.dot(hh)).normalized(); rw = (Hm.to_3x3().normalized() @ el.r); rw = (rw - hh * rw.dot(hh)).normalized()
            zn = [tt.ad.p('thumb', j, 'l') for j in (1, 2, 3)]; tJ = ((Hm @ P.rel[zn[0]]).translation - Cw).dot(hh)
            P._ccd('l', zn, Cw + hh * (tJ + .50 * el.uzun['thumb']) + (nw * .90 + rw * .25).normalized() * (tt.gr + el.yaricap['thumb']), {zn[1]: (math.radians(0), math.radians(50)), zn[2]: (math.radians(5), math.radians(55))}, serbest0=True, tur=24)
            if __import__('os').environ.get('TS_SOL_IZ'):
                for k_, C_, h_ in (('l', Cw, hh), ('r', T['_C'], T['_rk'])):
                    ch = P.fk(P.Hm(k_), [tt.ad.p('thumb', j, k_) for j in (1, 2, 3)], P.Q); q = lambda v: ((v - C_).dot(h_) * 175, ((v - C_) - h_ * (v - C_).dot(h_)).length * 175)
                    print('BAS', k_, [tuple(round(x, 1) for x in q(c[0])) for c in ch], tuple(round(x, 1) for x in q(ch[-1][1])), 'gr %.1f' % (tt.gr * 175), 'uzun %.1f' % (tt.el[k_].uzun['thumb'] * 175))
            s._solQ = {n: ac[n].slerp(P.Q[n], u) for n in ac}
        if getattr(s, '_solQ', None): P.Q.update(s._solQ); P.uygula('l'); L.update()
        if __import__('os').environ.get('TS_SOL_IZ'): print(tt.bilgi[:2] if tt.bilgi else '-', 'yüz %.0f°' % math.degrees(min(ref.angle(yz), ref.angle(-yz))), 'SOL w %.2f uz %.3f bükme %.0f° burulma %.0f° uzanma %.2f sapma %.0f° dirsek %.0f° açık %.1f cm' % (w, uz, s.sol_iz['bukme'], s.sol_iz['burulma'], s.sol_iz['uzaklik'], math.degrees(sap), math.degrees(sv), acik * 175))
