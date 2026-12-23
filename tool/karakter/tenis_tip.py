# Tenis oyuncusu tipi (2026-12-12): Birdie oyuncak.py'nin tip tablosuna eklenen gerçek oranlı atlet. Alanların anlamı Birdie
# oyuncak.py TIPLER notunda. Oyuncak tiplerinden farkı: gövde, kol ve bacak eksenleri bükülmez (1,0 = gerçek insan oranı);
# baş, el ve ayak yalnız telefonda okunacak kadar büyür (yaklaşık 7 baş boyu). Konsept: /mnt/project-files/tennis-smash/
# karakter-konsept/konsept_sade.png (atletik, geniş omuz, ince bel, belirgin ön kol ve baldır).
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
        T = coz0(s, T, tur); I = s.I; wr0 = T['wrL'].copy(); g = 0.; g0 = None
        for _ in range(14):
            I.uygula(T); g, q, mer = el_raket_olc(s, T)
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
