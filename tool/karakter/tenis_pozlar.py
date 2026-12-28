# Tenis pozları ve klipleri (2026-12-09, yasin: "animasyonlar o sporun doğasına uygun olmalı"; "geliştirmelere iteratif
# devam edelim"). Birdie Smash tool/karakter/karakter.py'nin ad alanında çalıştırılır (tenis.py): oradaki D, sample, dongu,
# bukuk, READY ve baş üstü pozları (S_PREP/S_DROP/S_HIT/S_FOL) hazır gelir; Birdie dosyası değişmez, yalnız okunur.
# Poz çerçevesi Birdie ile aynı: x sağ, y file yönü, z yukarı; 1 birim ≈ 1,75 m. twist + = göğüs sağa dönük (sağ omuz geride).
# Kaynak: docs/hareket_sartnamesi.md §2 (kinetik zincir) ve §3 (temas geometrisi). Kırmızı çizgiler: raket hep sağ elde,
# backhand ayrı klip (aynalama yok), hiçbir klip tek uzuv pozu değil (kalça, göğüs, boş kol, baş ve ayaklar birlikte).
# Klip adları Core/Match.cs'in yazdığı adlardır (fh_open, bh2_drive, serve_flat…); Game/SporcuView.cs doğrudan bu adı arar.

SAP, BOGAZ = .062, .130   # sol avucun sağ avuca uzaklığı, raket boyunca (birim): sapta sağ elin hemen üstünde (~10 cm), boğazda (~22 cm)
def _sol_el(p, uzak):
    """Sol eli raketin üstüne koyar: sağ bilekten raket doğrultusunda `uzak` birim (0,055 = sapta üst el, iki elli
    backhand; 0,17 = boğaz, hazır duruş). İki elin ayrı ayrı yazılması karışımda sapı ikiye bölerdi."""
    w = p['wrR']; r = Vector(p['rk']).normalized()
    return D(p, wrL=(round(w[0] + r.x * uzak, 4), round(w[1] + r.y * uzak, 4), round(w[2] + r.z * uzak, 4)), sol=(1., uzak))

def _iki_el(keys, uzak=.055):
    return [(t, _sol_el(p, uzak)) for t, p in keys]

# ================= BEDEN: gövde çerçevesinde kol, gövde ve leğen eğimi, kesintisiz akış (2026-12-23) =================
# yasin 2026-12-23: "oyuncuları ve skinleri blenderla üretebilir misin fizikleri düzelt servis ve vuruş ve adımlamalarda". Ölçüm
# (vucut_olc.py): serviste temasta gövde dimdikti (yana 1°, gerçekte ~42°) ve kol 169° yukarıdaydı (gerçekte ~100–110°), raket sırta hiç
# düşmüyordu; forehand'de kalça-omuz ayrışması 61°'ye çıkıyordu (gerçekte ~27–33°); her anahtar pozda hız sıfırlandığı için raket
# dur-kalk gidiyordu; hazıra dönüşte iki ayak birden yerden kesiliyordu. Kaynaklar docs/hareket_sartnamesi.md §7.
def egil(ileri, yan):
    """gövde eğimi (öne °, sağa °) → 'lean' (göğsün kalçaya göre kayması, göğüs uzaklığı sabit)"""
    x, y = math.sin(math.radians(yan)), math.sin(math.radians(ileri)); return (round(.22 * x, 4), round(.22 * y, 4), round(.22 * math.sqrt(max(0, 1 - x * x - y * y)) - .22, 4))
def _govde_R(p):
    """gövdenin dönüşü (insan.Iskelet.hedef ile aynı): x sağ omuz, y göğsün baktığı yön, z omurga"""
    up = (Vector((0, 0, .22)) + Vector(p.get('lean', (0, 0, 0)))).normalized(); return Vector((0, 0, 1)).rotation_difference(up).to_matrix() @ Matrix.Rotation(-math.radians(p.get('twist', 0)), 3, 'Z')
def kol(p, K, ust, on, dunya=False):
    """kolu eklem yönleriyle kurar: ust = üst kolun, on = ön kolun yönü (gövde çerçevesinde; dunya=True ise dünyada). Bilek hedefi ve
    dirsek ipucu buradan çıkar; eskiden bilek dünyada elle yazılıyordu, gövde eğilince kol anatomi dışına kayıyordu."""
    R = Matrix.Identity(3) if dunya else _govde_R(p); a = (R @ Vector(ust)).normalized(); f = (R @ Vector(on)).normalized(); sd = 1 if K == 'R' else -1
    sh = Vector(p['root']) + Vector((0, 0, .22)) + Vector(p.get('lean', (0, 0, 0))) + Matrix.Rotation(-math.radians(p.get('twist', 0)), 3, 'Z') @ Vector((sd * SHW, 0, .04))
    e = sh + a * UA; w = e + f * FA; h = e - (sh + w) / 2
    if h.length < 1e-3: h = a.cross(Vector((0, 0, 1)))
    h.normalize(); p = D(p, el2=0., sol=(0., SAP)) if K == 'L' else p
    return D(p, **{'wr' + K: tuple(round(c, 4) for c in w), 'el' + K: tuple(round(c, 4) for c in h)})
def bilek(p, v, dirsek):
    """sağ bileği gövde çerçevesinde yerine koyar (v: göğüs ortasından, birim; x sağ, y öne, z yukarı); dirsek: ipucu yönü (gövde çerçevesi).
    İki elli backhand'in bitişinde el yeri iki omza göre seçilir: sol kol da yetişsin (2026-12-24)"""
    R = _govde_R(p); c = Vector(p['root']) + Vector((0, 0, .22)) + Vector(p.get('lean', (0, 0, 0))) + R @ Vector((0, 0, .04))
    return D(p, wrR=tuple(round(q, 4) for q in c + R @ Vector(v)), elR=tuple(round(q, 4) for q in R @ Vector(dirsek)))
def yuz_tasi(a, b):
    """a pozunun raket yüzü, raket b'nin yönüne en kısa yoldan dönünce nereye bakar (raket elde burulmadan)"""
    ra, rb = Vector(a['rk']).normalized(), Vector(b['rk']).normalized(); f = Vector(a['rkFace']); f = (f - ra * f.dot(ra)).normalized(); return ra.rotation_difference(rb) @ f
def yuz_ara(a, p, b, t=.5):
    """p'nin raket yüzü a ile b arasında t oranında: yüz iki komşu anahtar arasında tek yönde, eşit döner (eskiden bir karede 56–80° dönüyordu, 2026-12-24)"""
    return D(p, rkFace=tuple(round(c, 4) for c in _slerp(tuple(yuz_tasi(a, p)), tuple(yuz_tasi(b, p)), t)))
def gv(p, v):
    """gövde çerçevesindeki yön → dünya"""
    return tuple(round(c, 4) for c in _govde_R(p) @ Vector(v).normalized())

_tam0 = globals().get('_tam0') or _tam
def _tam(p):
    q = _tam0(p)
    if 'legen' not in q: q = dict(q); q['legen'] = (0., 0.)
    return q
def _pchip(ts, ys, t, dur):
    """tek kanal, aşmayan kübik (Fritsch–Carlson). dur: hızın sıfırlandığı anahtarlar (uçlar, bekleme)."""
    n = len(ts); h = [ts[i + 1] - ts[i] for i in range(n - 1)]; d = [(ys[i + 1] - ys[i]) / h[i] for i in range(n - 1)]; m = [0.] * n
    for i in range(1, n - 1):
        if i in dur or d[i - 1] * d[i] <= 0: continue
        w1, w2 = 2 * h[i] + h[i - 1], h[i] + 2 * h[i - 1]; m[i] = (w1 + w2) / (w1 / d[i - 1] + w2 / d[i])
    for i in range(n - 1):
        if t <= ts[i + 1] or i == n - 2:
            u = max(0., min(1., (t - ts[i]) / h[i])); a = 1 - u
            return ys[i] * (1 + 2 * u) * a * a + m[i] * h[i] * u * a * a + ys[i + 1] * u * u * (3 - 2 * u) - m[i + 1] * h[i] * u * u * a
def TENIS_ARA(klip, i, j):
    """FBX'in ara karesi (poz i ile i+1 arası, j/3): akis() kliplerinde eğriden, ötekilerde None (doğrusal karışım)"""
    q = getattr(TENIS_CLIPS[klip], 'ince', None); return q[3 * i + j] if q and 3 * i + j < len(q) else None
AYAK_K = ('an', 'ft', 'kn', 'fp')
TABAN_UZ = .076   # ayak bileği → taban kökü (poz birimi; iki gövdenin ortası)
def akis(keys, n, hit=None, hold=None, lead=0, once='R', uyum=()):
    """Kesintisiz akış (2026-12-23): sample() her anahtarda hızı sıfırlıyordu (kosinüs), raket anahtardan anahtara dur-kalk gidiyordu
    (forehand: 31 m/s düşüş, 2 m/s bekleme, 13 m/s temas). Burada beden kanalları aşmayan kübikle anahtarların İÇİNDEN geçer; yalnız uçlarda
    ve bekleme karesinde (hold) durur. Ayaklar ayrı: basan ayak yerinde kalır, iki anahtar arasında iki ayak da yer değiştiriyorsa sırayla
    adım atar (once: önce kalkan ayak; {bölüm: 'L'} ile bölüme göre), hiçbir karede ikisi birden havada değildir."""
    den = max(1, n - 1); ks = [(math.floor(t * den + .5) / den, {'el2': 1. if p is TR else 0., 'uz': SAP, **_tam(p)}) for t, p in keys]; ts = [t for t, _ in ks]
    A0 = {K: ks[0][1]['an' + K] for K in 'RL'}
    # Basan ayak taban kökünde döner: ayak ucu dönerken bilek gezer, taban kökü yerinde kalır (eskiden bilek sabitti, taban 3 cm/kare süpürüyordu).
    taban = lambda p, K: Vector(p['an' + K]) + Vector((p['ft' + K][0], p['ft' + K][1], 0)).normalized() * TABAN_UZ
    for K in 'RL':
        kok = taban(ks[0][1], K)
        for (_, A), (_, B) in zip(ks, ks[1:]):
            if math.hypot(B['an' + K][0] - A0[K][0] if K in A0 else 9, B['an' + K][1] - A0[K][1] if K in A0 else 9) <= .03 and max(A['an' + K][2], B['an' + K][2]) <= ZEMIN + .025:
                v = kok - (taban(B, K) - Vector(B['an' + K])); B['an' + K] = (round(v.x, 5), round(v.y, 5), B['an' + K][2])
            else: A0[K] = B['an' + K]; kok = taban(B, K)
    dur = {0, len(ks) - 1} | ({hold} if hold is not None else set()) | set(uyum); out = Klip(); kan = [k for k in ks[0][1] if k not in ('head',)]
    say = lambda v: (v,) if isinstance(v, (int, float)) else tuple(v)
    def kanal(k, t, d=dur):
        vs = [say(p[k]) for _, p in ks]
        if k in KURE: vs = [tuple(Vector(v).normalized()) for v in vs]
        r = tuple(_pchip(ts, [v[c] for v in vs], t, d) for c in range(len(vs[0])))
        if k in KURE: r = tuple(Vector(r).normalized()) if Vector(r).length > 1e-4 else vs[0]
        return r[0] if isinstance(ks[0][1][k], (int, float)) else tuple(round(c, 5) for c in r)
    ince = []   # 30 kare/sn'lik ara kareler de eğrinin üstünden (FBX'e pişer, tenis.py TENIS_ARA); anahtar karelerin arası doğrusal kesilmez
    for i in range(3 * (n - 1) + 1):
        t = i / 3 / den; p = dict(ks[0][1])
        for k in kan:
            if k[:2] in AYAK_K and k[-1] in 'RL' and len(k) == 3: continue
            if isinstance(ks[0][1][k], (int, float, tuple, list)): p[k] = kanal(k, min(1., t + lead / den) if lead and k in ('pelvis', 'legen') and hold is not None and t >= ts[hold] - 1e-9 else t)
        j = next((j for j in range(len(ts) - 1) if t <= ts[j + 1] + 1e-9), len(ts) - 2); u = (t - ts[j]) / (ts[j + 1] - ts[j]); A, B = ks[j][1], ks[j + 1][1]
        yol = {K: (taban(A, K) - taban(B, K)).to_2d().length for K in 'RL'}; yer = {K: A['an' + K][2] <= ZEMIN + .025 and B['an' + K][2] <= ZEMIN + .025 for K in 'RL'}
        ilk = once.get(j, 'R') if isinstance(once, dict) else once; iki = all(yol[K] > .03 and yer[K] for K in 'RL')
        for K in 'RL':
            v = u if not iki else max(0., min(1., u * 2 - (0 if K == ilk else 1)))
            e = v * v * (3 - 2 * v) if yer[K] else v
            for c in ('an', 'ft', 'kn'):
                a, b = Vector(A[c + K]), Vector(B[c + K]); q = _slerp(a, b, e) if c != 'an' else a.lerp(b, e); p[c + K] = tuple(round(x, 5) for x in q)
            if yer[K] and yol[K] <= .09 and (taban(A, K) - taban(B, K)).length < .004: v2 = taban(A, K) - (taban(p, K) - Vector(p['an' + K])); p['an' + K] = (round(v2.x, 5), round(v2.y, 5), p['an' + K][2])
            p['fp' + K] = A['fp' + K] + (B['fp' + K] - A['fp' + K]) * (v * v * (3 - 2 * v))
            if yer[K] and yol[K] > .03: p['an' + K] = (p['an' + K][0], p['an' + K][1], round(p['an' + K][2] + min(.05, .014 + .10 * yol[K]) * math.sin(math.pi * e), 5))
        w = max(0., min(1., p.pop('el2'))); uz = p.pop('uz')   # sol el rakette (hazır duruşta boğazda .17, iki elli backhandde sapta .055)
        p['sol'] = (w * w * (3 - 2 * w), uz)   # bilek ve el tenis_tip.sol_tutus_kur'da tutuştan çözülür; wrL raketten ayrılınca gidilen yer
        ince.append(p)
    out.extend(ince[::3]); out.ince = ince
    fk = lambda k: None if k is None else round(ts[k] * den)
    out.hit, out.hold = fk(hit), fk(hold); return out

# ---- hazır duruş: ayaklar omuzdan geniş, raket gövdenin önünde, sol el boğazda (şartname idle_ready) ----
TR = _sol_el(D(READY, root=(0, 0, 0.42), lean=(0, 0.10, 0), twist=0, wrR=(0.05, 0.285, 0.55), elR=(1, -0.2, -0.6), rk=(-0.16, 0.76, 0.63),
               rkFace=(1, 0.2, 0), elL=(-1, -0.2, -0.6), anR=(0.16, -0.01, 0.05), anL=(-0.16, 0.03, 0.05), knR=(0.2, 1, 0), knL=(-0.2, 1, 0),
               ftR=(0.15, 1, 0), ftL=(-0.15, 1, 0)), SAP)

# ---- bekleme duruşları (2026-12-17, yasin: "vuruş bekleme pozisyonu bir garip duruyor"; "serviste veya maç içinde
# karşılama … bekleme duruşları bul, her rakip random şekilde dursun"). Eski _BK sumo çömelmesiydi: kalça ayakların tam
# üstünde, gövde dik, raket sağda yukarı (arka kameradan başın üstünde anten). Ders kaynaklarındaki hazır duruş (head.com,
# NY Tennis Magazine, tacticaltennis): ayaklar omuzdan biraz geniş, ayak bileği/diz/kalça birlikte bükük, kalça GERİDE,
# gövde öne eğik (omurga düz), ağırlık parmak uçlarında, raket gövdenin ORTASINDA önde, sol el boğazda, uç topa/fileye.
# Dört tip (oyuncu üslupları): alçak salınım, atletik (kullanıcının oyuncusu), dik-rahat, zıplayan. Rakip maç başına
# birini rastgele seçer (SporcuView). TR (vuruşların tabanı) değişmez; her duruşun ralli ve karşılama döngüsü ayrı.
def _DU(sx=0., z=.405, y=-.02, ln=.17, ay=.18, kn=.22, wr=(0.045, 0.285, 0.535), rk=(-0.16, 0.80, 0.58), ft=.12, ayz=0., bas=.03):
    """Hazır duruş: sx = ağırlığın yana kayması, z = kalça yüksekliği, y = kalçanın geriye çıkışı, ln = gövdenin öne
    eğimi, ay = ayakların yarı açıklığı, rk = raket ucu öne ve hafif sola (arka maç kamerasından
    öne dik tutulan raket başın üstünde anten gibi görünüyordu; sola yatık uç başın yanında kalır), kn = dizin dışa bakışı, wr = sağ bilek (gövdenin ortasında önde), ft = ayak
    ucunun dışa açısı, ayz = topukların kalkışı (zıplama), bas = bakış yüksekliği."""
    return _sol_el(D(TR, root=(sx, y, z), lean=(sx * .35, ln, 0), twist=0, wrR=(wr[0] + sx * .6, wr[1], wr[2]), elR=(1, -0.15, -0.6),
                     rk=rk, rkFace=(1, 0.2, 0), elL=(-1, -0.15, -0.6), anR=(ay, -0.01, ZEMIN + ayz), anL=(-ay, 0.02, ZEMIN + ayz),
                     knR=(kn, 1, 0), knL=(-kn, 1, 0), ftR=(ft, 1, 0), ftL=(-ft, 1, 0), look=(0, 1, bas)), SAP)
_DUR = dict(
    # alçak salınım: geniş ve alçak, ağırlık bir ayaktan ötekine; raket aşağıda iki elle (Nadal, Djokovic karşılaması)
    alcak=lambda sx, z=0: _DU(sx, z=.385 + z, y=-.03, ln=.19, ay=.215, kn=.3, wr=(0.04, 0.28, 0.495), rk=(-0.16, 0.87, 0.47), ft=.18),
    # atletik: dengeli orta yükseklik, raket göğüs önünde öne-yukarı (ders kitabı duruşu, kullanıcının oyuncusu)
    atletik=lambda sx, z=0: _DU(sx, z=.405 + z),
    # dik ve rahat: dizler hafif bükük, gövde dik, raket gevşek önde ve uç yukarı (Federer, Medvedev)
    dik=lambda sx, z=0: _DU(sx, z=.422 + z, y=-.01, ln=.11, ay=.155, kn=.15, wr=(0.045, 0.265, 0.56), rk=(-0.14, 0.72, 0.68), ft=.1, bas=.05),
    # zıplayan: atletik taban, parmak uçlarında küçük sekme (Alcaraz, Sinner); tepe karesinde topuklar kalkar
    zipla=lambda sx, z=0: _DU(sx, z=.40 + z, y=-.02, ln=.18, ay=.18, kn=.24, ayz=min(.022, z * 1.1)),
)
def _bekle(tip, sal, karsi=False):
    f = _DUR[tip]
    if tip == 'zipla':   # sekme: alçak → yukarı (topuk kalkar) → alçak, yarım döngüde iki sekme
        return sample([(0, f(0, 0)), (.25, f(0, .02)), (.5, f(0, 0)), (.75, f(0, .02)), (1, f(0, 0))], 8, loop=True)
    a = sal * (1.6 if karsi else 1)   # karşılamada salınım daha belirgin (servisi bekleyen oyuncu ağırlığını oynatır)
    return sample([(0, f(a, 0)), (.5, f(-a, .006)), (1, f(a, 0))], 8, loop=True)
_SAL = dict(alcak=.03, atletik=.012, dik=.01, zipla=0)
BEKLE_TIP = ('alcak', 'atletik', 'dik', 'zipla')
TR_BEKLE = _DUR['atletik'](0)
# Kullanıcının oyuncusu ve varsayılan: atletik. idle_ready ilk klip kalır (SporcuView ilk klibi tabana alır); kare sayıları
# eskisiyle aynı (8), sonraki kliplerin aralıkları kaymaz. Diğer tipler listenin SONUNA eklenir (bekle_<tip>, karsi_<tip>).
idle_ready = _bekle('atletik', _SAL['atletik']); ready_return = _bekle('atletik', _SAL['atletik'], True)
BEKLE_KLIP = {}
for _t in BEKLE_TIP:
    if _t == 'atletik': continue
    BEKLE_KLIP['bekle_' + _t] = _bekle(_t, _SAL[_t])
    if _t != 'zipla': BEKLE_KLIP['karsi_' + _t] = _bekle(_t, _SAL[_t], True)   # zıplayan karşılamada da zıplar (aynı klip)

# ---- split step: Birdie'nin ölçülmüş küçük sıçraması (ayaklar ~4 cm, iniş 1,4 × omuz), eller tenis hazır duruşunda ----
# 2026-12-12 (klip taraması): split oyunda oynanıyor (SporcuView); inişi bekleme duruşuna (TR_BEKLE, atletik, ayaklar ±0,18) biter.
# 2026-12-23 fizik turu: eski klipte dizler sıçramada da inişte de 55–62° sabitti (kaskatı zıplama). Şimdi hafif çökme → itişte dizler açılır
# (~38°) → havada ayaklar açılır → önce uzak ayak basar → iniş dizle ve kalçayla emilir (~75°, en alçak an) → bekleme duruşu.
def _spl(z, ay, ayz, il, dz=(0., 0.), wz=0., fp=0.):
    return D(TR_BEKLE, root=(0, -.012, z), lean=egil(il, 0), legen=(4, 0), wrR=(TR_BEKLE['wrR'][0], TR_BEKLE['wrR'][1], TR_BEKLE['wrR'][2] + wz), el2=1., uz=SAP,
             anR=(ay, -.01, ZEMIN + ayz + dz[0]), anL=(-ay, .02, ZEMIN + ayz + dz[1]), fpR=fp, fpL=fp)
split = akis([(0, D(TR_BEKLE, el2=1., uz=SAP)), (1 / 6, _spl(.436, .175, .004, 27, wz=.03, fp=-22)), (2 / 6, _spl(.452, .185, .036, 24, wz=.045, fp=-26)),
              (3 / 6, _spl(.424, .205, .0, 26, (.012, 0.), wz=.03, fp=-10)), (4 / 6, _spl(.372, .205, .0, 34, wz=-.025)), (5 / 6, _spl(.388, .195, .0, 32, wz=-.01)), (1, D(TR_BEKLE, el2=1., uz=SAP))], 7)

# ---- ayak işi (dongu: basan ayak sabit hızla geri gider, oyunda kayma olmaz) ----
# 2026-12-23 fizik turu: gövde ayaklarla birlikte çalışır (eskiden üst gövde adım boyunca kıpırdamıyordu, yalnız bacaklar oynuyordu):
# itişte kalça yükselir, basışta çöker; leğen havadaki bacağın yanına ~4° iner, göğüs leğenin tersine döner; gövde gidişe yatar; eller bir
# adım geriden gelir. Basan ayağın yolu dongu()'dan aynen (ayak kaymaz). Kalkış ve frenleme yatışı oyunda ivmeden (SporcuView.egim).
def yuru(k, ileri, yan, zip_=.010, dus=4., don=5., el=.008, once='R', faz=0.):
    """dongu() klibine gövde: ileri/yan = ortalama yatış °, zip_ = kalça yükselişi, dus = leğen düşmesi °, don = göğüs karşı dönüşü °, el = elin gecikmeli salınımı"""
    n = len(k)
    for i, p in enumerate(k):
        a = 2 * math.pi * (i / n + faz); s2 = 1 if once == 'R' else -1
        r = p['root']; p['root'] = (r[0], r[1], round(r[2] + zip_ * math.cos(2 * a), 4)); p['lean'] = egil(ileri + 1.5 * math.cos(2 * a), yan)
        p['legen'] = (3., dus * s2 * math.sin(a)); p['twist'] = p.get('twist', 0) + don * s2 * math.cos(a)
        w = p['wrR']; dw = el * math.cos(2 * a - 1.); p['wrR'] = (w[0], w[1], round(w[2] + dw, 4))
        if k.elde: p.update(_sol_el(p, SAP))
        else: w = p['wrL']; p['wrL'] = (w[0], w[1], round(w[2] + dw, 4)); p['sol'] = (0., SAP)
    return k
def _dongu(elde, *a, ayk=(-34., -46., 8.), **b):
    """dongu() + ayağın yuvarlanması (2026-12-23): eskiden taban koşuda bile hep yere paraleldi. ayk = (itişte topuk kalkışı °, salınımın başında
    ayak ucunun sarkışı °, basışta topuk °; geri adımda ve yan kaymada önce ayak ucu basar). Basan ayağın yolu değişmez (taban kökünde döner)."""
    k = dongu(*a, **b); k.elde = elde; n, duty, dl, once = a[0], a[3], a[4], b.get('once', 'R'); it, sal, bas = ayk
    for i, p in enumerate(k):
        for K in 'RL':
            phi = (i / n - (0. if K == once else dl)) % 1.
            if phi < duty: u = phi / duty; f = bas * max(0., 1 - u / .2) + (it * ((u - .55) / .45) ** 1.5 if u > .55 else 0.)
            else:
                v = (phi - duty) / (1 - duty); f = it + (sal - it) * ease(v / .3) if v < .3 else sal + (bas - sal) * ease((v - .3) / .7)
            p['fp' + K] = round(f, 2)
    return k
def _kayma(sgn):   # yan kayma: omuz fileye açık, ayaklar çaprazlanmaz, kalça alçak
    ust = D(TR, root=(0, 0, 0.400))
    k = _dongu(True, 8, (sgn, 0), .46, .5, .3, .034, {'R': (0.16, -0.01), 'L': (-0.16, 0.03)}, ust, root=.400, bob=.006,
              once='R' if sgn > 0 else 'L', kn=((0.25, 1, 0), (-0.25, 1, 0)), ft=((0.2, 1, 0), (-0.2, 1, 0)), ayk=(-20., -16., -6.))
    return yuru(k, 22, 5 * sgn, zip_=.007, dus=3., don=4., once='R' if sgn > 0 else 'L', faz=-.05)
shuffle_r = _kayma(1); shuffle_l = _kayma(-1)
# öne koşu: raket tek elde, gövdeye yakın; kollar karşıt sallanır
_KOS = D(TR, root=(0, 0, .41), lean=(0, 0.13, 0), wrR=(0.24, 0.16, 0.56), rk=(0.1, 0.55, 0.83), wrL=(-0.245, 0.08, 0.475), sol=(0., SAP))
sprint_fwd = yuru(_dongu(False, 8, (0, 1), 1.0, .38, .5, .09, {'R': (0.10, 0.0), 'L': (-0.10, 0.0)}, _KOS, root=.412, bob=.02, kol=.15, tw=12, pel=10), 25, 0, zip_=.006, dus=5., don=0.)
# geri adım: yüz fileye dönük kısa adımlar (lob takibi için dön-koş ayrı klip, P1)
backpedal = yuru(_dongu(True, 8, (0, -1), .46, .55, .5, .045, {'R': (0.13, -0.02), 'L': (-0.13, 0.02)}, D(TR, root=(0, 0, .408)), root=.408, bob=.008, ayk=(-8., -14., -18.)), 12, 0, zip_=.005, dus=4., don=4.)

# ================= FOREHAND (açık duruş): birim dönüş → yükleme → düşüş (raket gecikir) → temas önde → karşı omuza =================
# Zincir: sağ ayak dışa basar ve yüklenir, kalça göğüsten önce açılır (lead=1), raket başı temastan önce elin altına düşer,
# temas gövdenin sağ önünde kalça hizasında, takipte raket sol omzun üstünde biter, sağ ayak dönerek öne gelir.
# Ayaklar birim dönüşte YERİNDE (2026-12-10, yasin TestFlight 1: "kayıyor zeminde"): TR (kare 0) ile birim dönüş (kare 1)
# komşu karelerdir, arada adım yayı kurulamaz; sağ ayağın dışa açılışı birim dönüşteyken iki ayak 14–16 cm kayıyordu
# (tenis.py KAYMA ölçümü). Yükleme adımı (_F_AYAK) geri çekişe (kare 3) taşındı: 1→3 arasında ara kare var, ayak yerden kalkar.
# 2026-12-23 fizik turu: zincir kalça → göğüs → kol → raket. Kalça-omuz ayrışması geri çekişin sonunda en çok ~35°, temasta ~8° (Landlinger
# 2010, PMC3761808: en çok 27–33°, temastan ~0,15 sn önce; eskiden 61° ve temasta 41°). Raket tek yayla iner: geri-yukarı → arkadan aşağı →
# el sağ kalçanın yanından geçerken raket başı arkada kalır (gecikme) → temas → topun içinden öne uzama → sol omzun üstünde biter. Ağırlık
# geri çekişte sağ bacakta (diz ~65°), temasta ortada, bitişte solda; sağ topuk kalkar ve ayak ucu döner. Sol ayak basış yerinde kalır.
_F_AYAK = dict(anR=(0.20, -0.04, 0.05), ftR=(0.75, 0.66, 0), knR=(0.65, 0.75, 0), anL=(-0.16, 0.03, 0.05))
F_UNIT = D(TR, root=(0.03, 0, 0.412), lean=egil(16, 2), twist=58, pelvis=26, wrR=(0.27, 0.06, 0.68), elR=(1, -0.4, -0.5), rk=(0.15, -0.15, 0.97),
           rkFace=(1, 0.2, 0), wrL=(0.17, 0.12, 0.70), elL=(-0.6, 0.4, -0.7), look=(0.25, 1, 0))
F_UNIT = D(bilek(F_UNIT, (.11, .25, -.05), (.85, -.1, -.5)), rk=(.10, -.02, .99), el2=1., uz=.085)   # iki el birlikte döner; sol el, eller göğüs ortasını geçince ayrılır (2026-12-24)
def _fara2(z=.398):   # birim dönüş ile geri çekiş arası: el omza sokulmadan, dirsek açık geriye gider (2026-12-24: raket bir karede savruluyordu)
    p = D(F_UNIT, root=(.048, -.008, z), lean=egil(13, 3), legen=(3, 2), twist=76, pelvis=42, burgu=.5, rkFace=(1, .35, 0), look=(.33, 1, -.03))
    p = kol(p, 'R', (.98, -.08, -.32), (.26, .50, .83)); return D(kol(p, 'L', (-.42, .82, -.10), (.58, .72, .34)), rk=(.13, -.14, .98), el2=0.)
def _fgeri(z=.385, twist=88, pelvis=53):
    p = D(F_UNIT, root=(0.065, -0.015, z), lean=egil(10, 4), legen=(6, 3), twist=twist, pelvis=pelvis, rkFace=(1, 0.5, 0), burgu=1., look=(0.4, 1, -0.05), **_F_AYAK)
    p = kol(p, 'R', (1, -.30, -.10), (.35, .30, .90)); p = kol(p, 'L', (-.35, .85, .05), (.60, .70, .25)); return D(p, rk=(.10, -.22, .97))
F_BACK = _fgeri()
def _fdus(z=.378, el=0., rz=-.12):   # yuva: el arkada bel hizasında, raket geriye uzanır ve ucu düşmeye başlar
    p = D(F_BACK, root=(0.055, 0.0, z), lean=egil(11, 4), twist=66, pelvis=38, look=(0.45, 1, -0.15))
    p = kol(p, 'R', (.95, -.35, -.62 + el), (.62, -.40, -.35 + el)); p = kol(p, 'L', (-.50, .80, .05), (.45, .85, .15)); return D(p, rk=(.42, -.88, rz), rkFace=(.75, .30, -.60))
F_DROP = _fdus()
def _fcek(z=.388, el=0., rz=-.24):   # çekiş: kalça açık, el sağ kalçanın yanında, raket başı hâlâ arkada
    p = D(F_DROP, root=(0.04, 0.02, z), lean=egil(12, 2), legen=(6, 0), twist=32, pelvis=9, fpR=-12, ftR=(0.55, 0.85, 0), knR=(0.45, 0.9, 0), look=(0.5, 0.9, -0.2))
    p = kol(p, 'R', (.80, -.02, -.80 + el), (.70, .55, -.30 + el)); p = kol(p, 'L', (-.80, .45, -.10), (.55, .80, .25)); return D(p, rk=(.66, -.70, rz), rkFace=(.70, .62, -.20))
F_CEK = _fcek()
def _ftemas(z=.408, el=0., rk=(.86, .50, .04), yuz=(-.50, .86, -.04), ust=(.36, .42, -.82), on=(.45, .88, .10)):
    p = D(TR, root=(0.02, 0.045, z), lean=egil(13, 1), legen=(6, -2), twist=-4, pelvis=-12, burgu=1., look=(0.55, 0.8, -0.25), anR=(0.20, -0.04, 0.05), ftR=(0.35, 0.95, 0), knR=(0.25, 1, 0), fpR=-24,
          anL=(-0.16, 0.03, 0.05), ftL=(-0.10, 1, 0))
    p = kol(p, 'R', (ust[0], ust[1], ust[2] + el), (on[0], on[1], on[2] + el)); p = kol(p, 'L', (-.75, .15, -.45), (.45, .70, .55)); return D(p, rk=rk, rkFace=yuz)
F_HIT = _ftemas()
def _fuza(z=.418, el=0., rk=(.42, .86, .30), yuz=(-.80, .45, -.10)):   # topun içinden: kol öne uzar, raket önde
    p = D(F_HIT, root=(0.005, 0.06, z), twist=-32, pelvis=-26, lean=egil(13, -1), fpR=-34, ftR=(0.05, 1, 0), look=(0.25, 1, -0.05))
    p = kol(p, 'R', (.30, .95, -.10 + el), (-.10, .92, .40 + el)); p = kol(p, 'L', (-.75, .10, -.35), (.35, .60, .70)); return D(p, rk=rk, rkFace=yuz)
F_UZA = _fuza()
def _fbit(z=.418, el=0., rk=(-.42, -.80, .30), yuz=(-.30, .20, .90)):   # sol omzun üstünde biter: dirsek fileye bakar, raket sırta
    p = D(F_HIT, root=(-0.02, 0.06, z), twist=-70, pelvis=-44, lean=egil(11, -2), fpR=-42, ftR=(-0.35, 0.95, 0), knR=(0, 1, 0), look=(0.05, 1, 0.02))
    p = kol(p, 'R', (-.15, .92, .30 + el), (-.75, .10, .62 + el)); p = kol(p, 'L', (-.75, -.20, -.40), (.10, .75, .65)); return D(p, rk=rk, rkFace=yuz)
F_FOL = _fbit()
_F_DON = D(TR, root=(0.0, 0.03, 0.408), twist=-30, pelvis=-18, wrR=(0.03, 0.30, 0.60), rk=(-0.35, 0.62, 0.70), wrL=(-0.17, 0.22, 0.60), elL=(-1, -0.3, -0.5), anR=(0.18, 0.04, 0.05), anL=(-0.16, 0.03, 0.05))
# boş kol önden açılarak toparlanır (2026-12-24): dirsek katlanınca ön kol kendi forma koluna değiyordu (ekran turu r260, bir kare)
_F_DON = D(kol(_F_DON, 'L', (-.50, .50, -.70), (.30, .92, .24)), el2=.35, uz=SAP)   # sol el rakete iki adımda döner (son karede sıçramasın)
FH = lambda k: k / 11
def _fara4(g, d):   # geri çekiş ile düşüş arası: raket başı tek yayla devrilir (yön iki uca göre açıda ortalanır)
    a, b = Vector(g['rk']).normalized(), Vector(d['rk']).normalized(); q = _slerp(a, b, .40); o = lambda k, u=.5: tuple(x + (y - x) * u for x, y in zip(g[k], d[k]))
    p = D(d, root=o('root'), lean=o('lean'), twist=g['twist'] * .5 + d['twist'] * .5, pelvis=g['pelvis'] * .5 + d['pelvis'] * .5, look=o('look'))
    p = kol(p, 'R', (.98, -.33, -.32), (.60, .0, .62)); return D(kol(p, 'L', (-.42, .83, .05), (.52, .78, .20)), rk=tuple(q), rkFace=o('rkFace'))
def _fh(unit=F_UNIT, geri=F_BACK, dus=F_DROP, cek=F_CEK, hit=F_HIT, uza=F_UZA, bit=F_FOL):
    return akis([(0, TR), (FH(1), unit), (FH(2), D(_fara2(geri['root'][2] + .013))), (FH(3), geri), (FH(4), _fara4(geri, dus)), (FH(5), dus), (FH(6), cek), (FH(7), hit), (FH(8), uza), (FH(9), bit), (FH(10), _F_DON), (1, TR)], 12, hit=7, hold=3, lead=.3)
fh_open = _fh()
# topspin: diz hizası topa alçaktan yükseğe. Kalça daha alçak, raket topun altına düşer, takip başın üstünden dolanır.
fh_topspin = _fh(F_UNIT, _fgeri(.365), _fdus(.352, -.08, -.40), _fcek(.362, -.10, -.55), _ftemas(.392, .05, (.87, .47, -.14), (-.47, .87, .10)), _fuza(.420, .14, (.25, .72, .64), (-.85, .35, -.10)), _fbit(.425, .22, (-.55, -.70, .20)))
# savunma uzanması: sağa geniş adım, alçak, kol tam açık; boş kol geride denge (Core topa %45'ten az yetiştiğinde seçer). Gövde topa doğru
# yatar, ağırlık sağ bacağa biner, sol ayak geride parmak ucunda sürünür; ayak topuktan basar.
_FX_AYAK = dict(anR=(0.35, 0.02, 0.05), ftR=(0.85, 0.5, 0), knR=(0.85, 0.5, 0), anL=(-0.16, 0.02, 0.05))
def _fxgeri():
    p = D(F_UNIT, root=(0.10, -0.01, .372), lean=egil(12, 12), legen=(6, 6), twist=70, pelvis=40, burgu=1., look=(0.6, 0.9, -0.1), **{**_FX_AYAK, 'anR': (0.27, 0.0, 0.05)})
    p = kol(p, 'R', (.95, -.30, -.45), (.70, -.10, .20)); p = kol(p, 'L', (-.60, .75, -.15), (.10, .85, .30)); return D(p, rk=(.45, -.70, .55), rkFace=(.85, .45, 0))
FX_BACK = _fxgeri()
def _fxtemas():
    p = D(FX_BACK, root=(0.135, 0.02, 0.342), lean=egil(16, 16), legen=(8, 8), twist=22, pelvis=4, fpL=-22, ftL=(0.3, 0.95, 0), look=(0.8, 0.6, -0.25), **{k: v for k, v in _FX_AYAK.items()})
    p = kol(p, 'R', (.72, .55, -.50), (.70, .70, .0)); p = kol(p, 'L', (-.90, -.10, .05), (-.55, .35, .55)); return D(p, rk=(.86, .48, .14), rkFace=(-.48, .87, 0))
FX_HIT = _fxtemas()
def _fxcek():
    p = D(FX_HIT, root=(0.12, 0.005, 0.352), lean=egil(14, 14), twist=46, pelvis=17); p = kol(p, 'R', (.95, .02, -.52), (.88, .10, -.30)); return D(p, rk=(.72, -.62, -.20), rkFace=(.62, .75, 0))
def _fxbit():
    p = D(FX_HIT, root=(0.13, 0.03, 0.350), lean=egil(15, 12), twist=-14, pelvis=-10, anL=(-0.14, -0.04, 0.09), fpL=-38, look=(0.5, 0.9, 0))
    p = kol(p, 'R', (.55, .85, -.05), (.10, .90, .45)); p = kol(p, 'L', (-.90, -.30, .0), (-.35, .30, .70)); return D(p, rk=(.10, .75, .65), rkFace=(-.95, .10, .20))
FX_FOL = _fxbit()
def _fara(geri, **k):   # hazırdan geri çekişe ara anahtar: dirsek gövdeden açılır, raket başın önünden değil sağından geçer (içten geçme taraması)
    p = D(F_UNIT, root=(.03, 0, .404), lean=egil(15, 3), twist=36, pelvis=20, rkFace=(.95, .3, 0), look=geri['look'], **k)
    p = kol(p, 'R', (1, .10, -.62), (.32, .62, .72)); return D(kol(p, 'L', (-.45, .85, -.35), (.55, .70, .42)), rk=(.34, .16, .93))
fh_stretch = akis([(0, TR), (1 / 7, _fara(FX_BACK, el2=0.)), (2 / 7, FX_BACK), (3 / 7, _fxcek()), (4 / 7, FX_HIT), (5 / 7, FX_FOL), (6 / 7, D(_F_DON, root=(0.09, 0.02, .376), anR=(0.30, 0.02, 0.05), anL=(-0.12, 0.0, 0.05), twist=-10, pelvis=-6)), (1, TR)], 8, hit=4, hold=2, lead=.3, once={6: 'R'})
# forehand slice: raket yukarıdan aşağı-ileri iner, yüz açık (20–30°), gövde az döner, takip uzun ve ileri
def _fsgeri():
    p = D(F_UNIT, root=(0.05, -0.01, .392), lean=egil(10, 3), legen=(5, 2), twist=74, pelvis=44, burgu=1., look=(0.4, 1, 0), **_F_AYAK)
    p = kol(p, 'R', (1, -.10, .05), (.12, .42, .92)); p = kol(p, 'L', (-.40, .85, .0), (.55, .75, .20)); return D(p, rk=(.18, -.42, .89), rkFace=(.8, .5, .2))
FS_BACK = _fsgeri()
def _fstemas():
    p = D(F_HIT, root=(0.03, 0.045, .398), lean=egil(15, 3), twist=22, pelvis=8, fpR=-12, ftR=(0.55, 0.85, 0), look=(0.5, 0.8, -0.2))
    p = kol(p, 'R', (.50, .52, -.85), (.42, .88, -.30)); p = kol(p, 'L', (-.90, .0, -.38), (-.45, .70, .22)); return D(p, rk=(.88, .46, .06), rkFace=(-.42, .80, .44))
FS_HIT = _fstemas()
def _fscek():
    p = D(FS_HIT, root=(0.04, 0.015, .395), twist=48, pelvis=24, fpR=0); p = kol(p, 'R', (.95, .15, -.25), (.45, .55, .45)); return D(p, rk=(.62, -.35, .70), rkFace=(.25, .85, .45))
def _fsbit():
    p = D(FS_HIT, root=(0.02, 0.065, .405), twist=4, pelvis=-4, fpR=-24, look=(0.2, 1, -0.1)); p = kol(p, 'R', (.38, .90, -.30), (-.05, .98, -.08)); p = kol(p, 'L', (-.90, -.15, -.40), (-.55, .60, .20)); return D(p, rk=(.30, .92, .24), rkFace=(-.25, -.15, .95))
FS_FOL = _fsbit()
fh_slice = akis([(0, TR), (1 / 9, _fara(FS_BACK, el2=0.)), (2 / 9, FS_BACK), (4 / 9, _fscek()), (5 / 9, FS_HIT), (7 / 9, FS_FOL), (1, TR)], 10, hit=4, hold=2, lead=.3)

# ================= İKİ ELLİ BACKHAND (varsayılan): sağ el altta sapı tutar, sol el üstte güç verir =================
# Zincir: sola birim dönüş (sağ omuz çenenin altına), sağ ayak fileye doğru adım atar (adım hazırlıkta biter, temasta yerde),
# raket düşer, kalça açılır, temas sağ kalçanın önünde; iki el birlikte sağ omzun üstünde biter, sol ayak sürüklenerek gelir.
# Ayaklar birim dönüşte yerinde (2026-12-10, forehand notu): komşu karede iki ayak 17–22 cm kayıyordu. Sol (arka) ayak artık
# geri çekilmeye kadar TR yerinde kalır, yalnız ucu dışa döner (topuk–taban dönüşü, kayma değil); sağ ayak öne adımını
# 1→3 arasında yerden kalkarak atar. Sol ayağın eski geri açılışı (−0,20, −0,03) kaldırıldı: iki ayağın aynı ara karede
# havaya kalkması sıçrama gibi görünürdü.
# 2026-12-23 fizik turu: sağ kol gövde çerçevesinde, sol el her karede sapta (akis 'uz' kanalı). Omuz temasta ~20° kapalı ve kalçayla arası
# ~15° (PMC4306773'teki tablo: ileri salınımda omuz ~65°, kalça ~36° döner; eskiden temasta 47° ayrışma). Raket temastan sonra topun
# içinden uzar, sağ omzun üstünde biter; ağırlık adımla sağ (ön) bacağa geçer, sol topuk kalkar.
_B_AYAK = dict(anR=(0.02, 0.20, 0.05), ftR=(-0.35, 0.95, 0), knR=(-0.25, 1, 0), anL=(-0.16, 0.03, 0.05), ftL=(-0.65, 0.75, 0), knL=(-0.6, 0.8, 0))
_B2 = dict(el2=1., uz=SAP)
B_UNIT = D(TR, root=(-0.03, 0, 0.41), lean=egil(16, -2), twist=-50, pelvis=-24, wrR=(-0.10, 0.16, 0.62), elR=(0.6, 0.6, -0.6), rk=(-0.30, -0.10, 0.95),
           rkFace=(0, 1, 0), elL=(-1, -0.2, -0.5), look=(-0.2, 1, 0), el2=1., uz=SAP)
B_UNIT = bilek(B_UNIT, (.05, .27, -.13), (.6, .1, -.9))   # eller göğsün önünde, gövdeye yapışmaz (sol bilek 60° bükülüyordu)
def _bp(kok, il, yn, tw, pel, ust, on, rk, yuz, bak, elL, **k):
    p = D(B_UNIT, root=kok, lean=egil(il, yn), twist=tw, pelvis=pel, burgu=1., look=bak, elL=elL, **{**_B_AYAK, **_B2, **k}); p = kol(p, 'R', ust, on); return D(p, rk=rk, rkFace=yuz)
B_BACK = _bp((-.055, .01, .388), 10, -5, -92, -58, (-.25, .86, -.42), (-.72, .66, .12), (-.35, -.62, .70), (.5, .75, .4), (.35, 1, -.05), (-.6, -1, -.2), legen=(6, -3))
B_DROP = _bp((-.045, .03, .378), 12, -5, -74, -44, (-.22, .78, -.58), (-.72, .62, -.28), (-.38, -.90, -.20), (.70, .10, -.70), (.3, 1, -.15), (-.8, -.8, 0), legen=(6, -3))
B_CEK = _bp((-.03, .06, .388), 13, -3, -48, -22, (-.24, .80, -.55), (-.62, .76, -.18), (-.70, -.66, -.26), (-.65, .72, -.10), (-.2, .95, -.2), (-1, -.4, -.2), legen=(6, 0), fpL=-8, ftL=(-.45, .9, 0), knL=(-.35, .95, 0))
B_HIT = _bp((-.015, .085, .404), 13, -1, -22, -7, (-.18, .86, -.46), (-.42, .90, .02), (-.93, .36, .03), (.36, .93, .0), (-.5, .85, -.25), (-1, -.2, -.4), legen=(6, 2), fpL=-20, ftL=(-.25, 1, 0), knL=(-.15, 1, 0))
B_UZA = _bp((.0, .10, .414), 13, 0, 10, 12, (.065, .965, -.085), (-.115, .90, .41), (-.29, .85, .435), (.85, .45, -.10), (-.2, 1, -.05), (-1, .3, -.2), legen=(5, 2), fpL=-30, ftL=(-.05, 1, 0), knL=(0, 1, 0))
B_FOL = _bp((.01, .11, .416), 10, 2, 50, 34, (.30, .92, .24), (.28, .49, .825), (.52, -.53, .65), (.2, -.70, -.67), (-.1, 1, 0), (-.2, 1, .3), legen=(4, 2), fpL=-40, ftL=(.1, 1, 0), knL=(.05, 1, 0))
B_DROP = yuz_ara(B_BACK, B_DROP, B_CEK)
# iki el de sapta kalır, sağ omzun üstünde biter: el iki omza göre önde ve ortada, raket ucu yukarı-geri (eskiden 130° savrulup sol eli koparıyordu)
B_UZA = bilek(B_UZA, (.035, .285, .03), (.5, .1, -.9)); B_FOL = bilek(D(B_FOL, twist=34, pelvis=26, rk=(.38, -.22, .90)), (.055, .215, .125), (.9, .5, -.5)); B_FOL = D(B_FOL, rkFace=tuple(yuz_tasi(B_UZA, B_FOL)))
_B_DON = D(TR, root=(.0, .06, .408), twist=16, pelvis=10, wrR=(.08, .29, .60), rk=(-.05, .50, .86), anR=(.06, .16, .05), anL=(-.16, .03, .05), el2=1., uz=SAP)
BH = lambda k: k / 11
bh2_drive = akis([(0, TR), (BH(1), B_UNIT), (BH(3), B_BACK), (BH(5), B_DROP), (BH(6), B_CEK), (BH(7), B_HIT), (BH(8), B_UZA), (BH(9), B_FOL), (BH(10), _B_DON), (1, TR)], 12, hit=5, hold=2, lead=.3)

# ================= TEK ELLİ BACKHAND SLICE: raket omuz hizasında açılır, aşağı-ileri keser; sol kol geriye açılıp dengeler =================
def _sp(kok, il, yn, tw, pel, ust, on, rk, yuz, bak, sol, **k):
    p = D(B_UNIT, root=kok, lean=egil(il, yn), twist=tw, pelvis=pel, burgu=1., look=bak, el2=0., **{**_B_AYAK, **k}); p = kol(p, 'R', ust, on)
    return D(kol(p, 'L', *sol) if sol else D(p, el2=1., uz=BOGAZ, elL=(-1, -.4, -.2)), rk=rk, rkFace=yuz)
SL_BACK = _sp((-.045, .01, .396), 10, -4, -84, -52, (-.10, .92, .0), (-.62, .42, .62), (-.32, -.52, .79), (.35, .75, .55), (.3, 1, 0), None, legen=(5, -3))
SL_CEK = _sp((-.035, .05, .394), 12, -3, -68, -42, (.05, .97, -.18), (-.45, .82, .30), (-.62, -.42, .66), (-.30, .82, .48), (-.2, .95, -.1), ((-.85, .35, -.25), (-.30, .75, .35)), legen=(6, -1))
SL_HIT = _sp((-.02, .085, .396), 14, -1, -54, -34, (.30, .84, -.62), (.05, .96, -.24), (-.90, .40, .07), (.36, .82, .44), (-.5, .85, -.2), ((-.95, -.25, -.15), (-.80, -.10, .25)), legen=(6, 1), fpL=-14)
SL_FOL = _sp((-.01, .105, .404), 14, 0, -42, -26, (.45, .88, -.15), (.35, .92, .05), (-.30, .88, .36), (.25, -.25, .93), (-.2, 1, -.1), ((-.95, -.30, -.22), (-.85, -.15, .15)), legen=(5, 1), fpL=-26)
# toparlanma: boş kol önden açılarak döner (eskiden dirsek katlanıp ön kol kendi forma koluna değiyordu; 2026-12-24, bol kesim forma)
_SL_DON = kol(D(_B_DON, root=(.0, .075, .406), el2=.35), 'L', (-.62, .42, -.66), (.05, .96, .28))
bh1_slice = akis([(0, TR), (2 / 9, SL_BACK), (4 / 9, SL_CEK), (5 / 9, SL_HIT), (7 / 9, SL_FOL), (8 / 9, _SL_DON), (1, TR)], 10, hit=3, hold=1, lead=.3)
# backhand uzanması: tek el, sola geniş adım (sağ ayak çapraz öne), alçak; gövde topa yatar
_BX = dict(anR=(-0.28, 0.21, 0.05), ftR=(-0.8, 0.6, 0), knR=(-0.75, 0.65, 0), anL=(-0.16, 0.0, 0.05))
BX_BACK = _sp((-.09, .02, .384), 12, -10, -84, -52, (-.05, .92, -.15), (-.55, .60, .45), (-.45, -.62, .64), (.35, .75, .55), (-.4, .9, -.1), None, legen=(6, -5), **{**_BX, 'anR': (-.10, .20, .05)})
BX_CEK = _sp((-.125, .045, .358), 14, -13, -74, -46, (.05, .96, -.30), (-.25, .90, -.05), (-.80, -.52, .28), (-.45, .80, .40), (-.7, .7, -.2), ((-.80, .10, -.30), (-.55, .55, .30)), legen=(8, -6), **_BX)
BX_HIT = _sp((-.15, .065, .340), 16, -16, -64, -40, (.18, .93, -.38), (.08, .98, -.18), (-.93, .34, .08), (.33, .86, .38), (-.8, .6, -.25), ((-.95, -.20, .10), (-.75, .0, .45)), legen=(8, -7), fpL=-24, **_BX)
BX_FOL = _sp((-.145, .075, .350), 15, -11, -48, -30, (.35, .92, -.10), (.22, .95, .15), (-.40, .82, .40), (.55, -.15, .82), (-.5, .9, 0), ((-.95, -.30, .15), (-.75, -.05, .50)), legen=(7, -5), **{**_BX, 'anL': (-.15, -.05, .09), 'fpL': -38})
bh_stretch = akis([(0, TR), (2 / 7, BX_BACK), (3 / 7, BX_CEK), (4 / 7, BX_HIT), (5 / 7, BX_FOL), (6 / 7, D(_B_DON, root=(-.09, .05, .37), twist=-14, pelvis=-8, anR=(-.05, .21, .05), anL=(-.16, .0, .05), rk=(-.3, .7, .64), wrR=(.0, .30, .56), el2=.45, uz=SAP)), (1, TR)], 8, hit=3, hold=1, lead=.3)

# ================= VOLE: kısa blok. Geri salınım yok denecek kadar az, raket başı bileğin üstünde, karşı ayak adım atar =================
# 7 kare: adım hazırlık (1) ile temas (3) arasında, dönüş takip (4) ile hazır (6) arasında; komşu karede ayak yer değiştirmez.
# 2026-12-23 fizik turu: omuz dönüşü kısa, raket hep görüş alanında ve bileğin üstünde; karşı ayak temasla birlikte basar, gövde ağırlığı topun
# içine taşınır (kol savurmaz, bilek kilitli), dizler alçak kalır. Eskiden adım 10–14 cm kalkıyordu, dirsek temasta 93° büküktü.
def _vp(kok, il, yn, tw, pel, ust, on, rk, yuz, bak, sol, **k):
    p = D(TR, root=kok, lean=egil(il, yn), twist=tw, pelvis=pel, burgu=1., look=bak, **k); p = kol(p, 'R', ust, on)
    return D(kol(p, 'L', *sol) if sol else D(p, el2=1., uz=BOGAZ), rk=rk, rkFace=yuz)
VF_PREP = _vp((.02, .015, .402), 17, 2, 36, 18, (.62, .35, -.70), (.42, .62, .66), (.28, .12, .95), (-.15, .98, 0), (.3, 1, .1), ((-.35, .85, -.35), (.50, .70, .50)), legen=(5, 1))
VF_HIT = _vp((.02, .075, .376), 21, 2, 16, 6, (.48, .62, -.72), (.36, .92, -.06), (.72, .28, .63), (-.28, .95, -.08), (.4, .9, .05), ((-.85, .25, -.40), (-.15, .75, .60)), legen=(8, 1), anL=(-.10, .20, .05), fpR=-16)
VF_FOL = _vp((.02, .09, .392), 21, 1, 8, 2, (.40, .74, -.62), (.22, .96, -.10), (.64, .50, .58), (-.40, .86, .25), (.3, 1, 0), ((-.88, .15, -.40), (-.25, .75, .55)), legen=(8, 0), anL=(-.10, .20, .05), fpR=-22)
fh_volley = akis([(0, TR), (1 / 6, VF_PREP), (3 / 6, VF_HIT), (4 / 6, VF_FOL), (1, TR)], 7, hit=2, hold=1)
VB_PREP = _vp((-.02, .015, .402), 17, -2, -46, -24, (-.05, .85, -.50), (-.62, .50, .55), (-.32, .05, .94), (.2, .97, 0), (-.3, 1, .1), None, legen=(5, -1), elL=(-1, -.4, -.4))
VB_HIT = _vp((-.02, .08, .376), 21, -2, -36, -18, (.22, .78, -.62), (-.05, .98, -.06), (-.72, .28, .63), (.28, .95, .0), (-.4, .9, .05), ((-.90, .10, -.40), (-.60, .55, .35)), legen=(8, -1), anR=(.06, .22, .05), ftR=(-.2, 1, 0), fpL=-16)
VB_FOL = _vp((-.02, .095, .392), 21, -1, -30, -14, (.30, .82, -.52), (.06, .98, -.10), (-.62, .52, .58), (.40, .86, .30), (-.3, 1, 0), ((-.92, -.05, -.38), (-.70, .45, .35)), legen=(8, 0), anR=(.06, .22, .05), ftR=(-.2, 1, 0), fpL=-22)
bh_volley = akis([(0, TR), (1 / 6, VB_PREP), (3 / 6, VB_HIT), (4 / 6, VB_FOL), (1, TR)], 7, hit=2, hold=1)

# ================= SERVİS: sallanma → atış → kupa → raket düşüşü → tam uzanmış temas → kort içine iniş =================
# Duruş çizgiye yan: sol ayak önde, omuz çizgisi fileye ~45–60°. Atışta sol kol tam uzar ve temasa kadar yukarıda kalır
# (topu işaret eder), sağ kol aşağıdan geriye sarkaçla kupa pozuna çıkar. Dizler kupada bükülür, bacak itişi raket düşerken
# başlar; temas parmak ucunda tam boy (bilek 2,2 m, raket yüzü ~2,65 m), iniş sol ayakla kortun içinde, sağ bacak geride.
# 20 kare: 0 duruş, 3 geri sallanma, 6 atış, 9 kupa (bekleme karesi), 11 düşüş, 13 temas, 16 iniş, 19 hazır.
# 2026-12-23 fizik turu: gövde yana ve öne yatar (temasta ~40°, omuz omuzun üstünde), kol gövdeye ~115° açıyla uzanır, raket kupadan
# sonra sırtın arkasında ~1,1 m'ye düşer, itiş dizlerden başlar (kupada ~70°, temasta ~20°), sol ayak kortun içine iner, sağ bacak geride
# karşı denge olur. Kovacs ve Ellenbecker 2011 (PMC3445225): diz 65 ± 13°, omuz abdüksiyonu 101 ± 13°, dirsek kupada 104 ± 12°, temasta 20 ± 4°,
# gövde yatayın 48° üstünde. 20 kare: 0 duruş, 3 geri sallanma, 6 atış, 9 kupa (bekleme), 11 düşüş, 12 çıkış, 13 temas, 14 pronasyon, 16 iniş.
_SV_AYAK = dict(anL=(-0.05, 0.13, 0.05), ftL=(0.55, 0.85, 0), knL=(0.4, 0.9, 0), anR=(0.13, -0.13, 0.05), ftR=(0.9, 0.4, 0), knR=(0.8, 0.6, 0))
SV_SET = _sol_el(D(TR, root=(0.02, 0.0, 0.43), lean=(0, 0.05, 0), twist=55, pelvis=45, wrR=(0.02, 0.24, 0.56), elR=(1, -0.5, -0.6), rk=(-0.50, 0.70, 0.50), rkFace=(0.6, 0.6, 0.5),
                   look=(-0.5, 1, 0), **_SV_AYAK), .17); SV_SET['sol'] = (0., SAP)   # servis: sol elde top, rakete yalnız yaklaşır
SV_ROCK = D(SV_SET, root=(0.05, -0.04, 0.42), lean=(0.01, 0.02, 0), twist=62, wrR=(0.15, 0.10, 0.44), rk=(0.3, 0.55, -0.83), wrL=(-0.04, 0.22, 0.46), elL=(-1, -0.2, -0.4), fpL=10,
            look=(-0.5, 1, -0.05))
SV_TOSS = D(SV_ROCK, root=(0.03, 0.0, 0.415), lean=egil(-4, 3), legen=(-3, 2), twist=74, pelvis=46, wrR=(0.31, -0.18, 0.50), elR=(1, -0.6, 0.2), rk=(0.75, -0.65, -0.50), rkFace=(-1, 0, 0.2),
            wrL=(-0.02, 0.26, 0.96), elL=(-1, 0.2, -0.2), fpL=0, look=(-0.3, 0.7, 0.7))
# 2026-12-24: raket kolu kısa yoldan kalkar (kısaltılmış geri salınım: el kalça yanından geriye, raket başı hep elin üstünde). Eski tam sarkaçta istenen
# raket yönü bileğin sınırını 40° aşıyor, raket bacağın yanında kare kare zıplıyordu (bir karede 96°).
SV_ROCK = D(SV_ROCK, twist=60, pelvis=46); SV_ROCK = D(kol(SV_ROCK, 'R', (.62, .22, -.75), (.16, .86, .34)), rk=gv(SV_ROCK, (.16, .72, .62)), rkFace=(1, .35, .10))
SV_TOSS = D(kol(SV_TOSS, 'R', (.90, -.22, -.52), (.18, .55, .78)), rk=(.30, .08, .95), rkFace=(1, .20, .10))
def _kupa(ileri=-17, yan=3, z=.366, y=.045):
    p = D(SV_TOSS, root=(0.02, y, z), lean=egil(ileri, yan), legen=(-6, 1), twist=80, pelvis=44, burgu=1., fpR=-12, look=(-0.15, 0.45, 1), rkFace=(1, .12, .10))
    p = kol(p, 'R', (1, -.12, -.06), (-.16, .22, 1)); p = kol(p, 'L', (-.25, .28, 1), (-.10, .22, 1)); return D(p, rk=(-.12, .02, .99))
SV_KUPA = _kupa()
def _dus(ileri=-9, yan=-12, twist=50):
    p = D(SV_KUPA, root=(0.0, 0.07, 0.425), lean=egil(ileri, yan), legen=(0, -6), twist=twist, pelvis=8, fpR=-24, fpL=-16, look=(-0.1, 0.5, 0.95))
    p = kol(p, 'R', (1, .02, .22), (-.30, -.95, .02)); p = kol(p, 'L', (-.55, .55, .35), (.45, .75, .25)); return D(p, rk=gv(p, (.05, -.40, -.92)), rkFace=gv(p, (1, -.2, 0)))
SV_DUS = _dus()
def _cikis():
    p = D(SV_DUS, root=(-0.01, 0.07, 0.466), lean=egil(3, -25), legen=(5, -8), twist=20, pelvis=-14, fpR=-32, fpL=-28, look=(0, 0.6, 0.85))
    p = kol(p, 'R', (.85, .30, .62), (-.05, -.35, .94)); p = kol(p, 'L', (-.45, .60, -.55), (.65, .65, .30)); return D(p, rk=gv(p, (.35, -.88, .05)), rkFace=gv(p, (.9, .4, 0)))
SV_CIK = _cikis()
def _temas(yan=-31, ileri=11, twist=-2, y=.075, ust=(.44, .10, .88), on=(.30, .16, .94), rk=(.02, .16, .985), yuz=(0.05, 0.97, -0.20)):
    p = D(SV_CIK, root=(-0.02, y, 0.487), lean=egil(ileri, yan), legen=(8, -9), twist=twist, pelvis=-22, anL=(-0.05, 0.13, 0.062), fpL=-30, anR=(0.13, -0.09, 0.085), fpR=-38, look=(0.12, 0.60, 0.78))
    p = kol(p, 'R', ust, on, True); p = kol(p, 'L', (-.35, .55, -.75), (.75, .60, .10)); return D(p, rk=rk, rkFace=yuz)
SV_HIT = _temas()
def _pron():
    p = D(SV_HIT, root=(-0.02, 0.15, 0.462), lean=egil(24, -26), legen=(12, -10), twist=-30, pelvis=-32, anL=(-0.05, 0.19, 0.075), fpL=-26, anR=(0.13, -0.12, 0.14), fpR=-46, look=(0, 0.95, 0.25))
    p = kol(p, 'R', (.05, .88, .45), (-.12, .92, .10), True); p = kol(p, 'L', (-.40, .30, -.85), (.55, .75, .15)); return D(p, rk=(-.10, .72, -.68), rkFace=(.80, .45, .35))
SV_PRO = _pron()
SV_INIS = D(TR, root=(-0.03, 0.22, 0.392), lean=egil(33, -8), legen=(14, -4), twist=-62, pelvis=-46, wrR=(-0.22, 0.38, 0.42), elR=(1, 0.5, -0.3), rk=(-0.70, 0.22, -0.66), rkFace=(.45, .45, -.77), burgu=1.,
            wrL=(-0.26, 0.14, 0.52), elL=(-1, -0.5, -0.3), anL=(-0.06, 0.28, 0.05), ftL=(0.1, 1, 0), knL=(0, 1, 0), anR=(0.12, -0.12, 0.21), ftR=(0.3, 0.95, 0), knR=(0.2, 1, 0), fpR=-45,
            look=(0, 1, -0.05))
SV_INIS = D(kol(SV_INIS, 'R', (-.10, .86, -.50), (-.62, .55, -.56), True), rk=(-.72, .02, -.69), rkFace=(.45, .45, -.77))   # raket sol kalçanın dışına tek yayla iner
SV_TOPAR = D(TR, root=(0.0, 0.15, 0.395), lean=egil(22, -2), legen=(6, 0), twist=-28, pelvis=-14, wrR=(-0.10, 0.36, 0.46), elR=(1, 0, -0.5), rk=(-0.60, 0.72, -0.10), wrL=(-0.24, 0.20, 0.52), elL=(-1, -0.4, -0.4),
             anL=(-0.10, 0.28, 0.05), anR=(0.16, 0.10, 0.05), look=(0, 1, 0), el2=.3, uz=SAP)
SV = lambda k: k / 19
# 2026-12-26, yasin: "servis vuruş anında oyuncunun raket tutuş vücut ve bacakların duruşu servis kullandığı alana uygun durmalı".
# Ölçüm (servis_olc.py): arka ayak ön ayağın 30 cm SAĞINDAydı (gerçekte solunda: kapalı, yan duruş), top ön ayağın 17 cm gerisinde vuruluyordu
# (gerçekte 50 cm önünde, kortun içinde), sağ ve sol yarıdan aynı klip aynı yöne oynuyordu. Kaynak: Fett ve ark. 2021, PLoS One 16(7)
# (PMC8297898), aynı oyuncuların iki yarıdan servisi, taban çizgisine göre: ön ayak 40° / 31°, arka ayak 12°, ayak topları arası yan
# uzaklık 16 / 26 cm, omuz çizgisi başta 61 / 70° kapalı, en geride 106 / 120°, temasta 25 / 6° açılmış, top ön ayağın 30 / 10 cm solunda.
# Tür farkı: Whiteside ve ark. 2020 (s40798-020-00295-2): kick'te top ~19 cm daha solda ve ~17 cm daha az önde; bacaklar aynı (Kovacs 2011).
# Poz iki yarının ORTASINA yazılır, don() her anahtarı hedefe doğru çevirir: sağdan (+1) sola, soldan (-1) sağa; ayaklar az, omuzlar çok.
def don(p, g, a=None):
    """pozu düşey eksen çevresinde sola g° çevirir (ayaklar a°; verilmezse g)"""
    a = g if a is None else a; R = lambda v, d: tuple(round(c, 5) for c in Matrix.Rotation(math.radians(d), 3, 'Z') @ Vector(v)); q = dict(p)
    for k in ('root', 'lean', 'wrR', 'wrL', 'elR', 'elL', 'rk', 'rkFace', 'look'): q[k] = R(p[k], g)
    for k in ('anR', 'anL', 'ftR', 'ftL', 'knR', 'knL'): q[k] = R(p[k], a)
    if 'legen' in p: x = R((p['legen'][1], p['legen'][0], 0), g); q['legen'] = (x[1], x[0])
    q['twist'] = p['twist'] - g; q['pelvis'] = p.get('pelvis', .35 * p['twist']) - g; return D(q)
_yon = lambda d: (math.cos(math.radians(d)), math.sin(math.radians(d)), 0)   # ayak ucunun yönü: taban çizgisinden açı
_SY = dict(anL=(.035, .125, .05), ftL=_yon(33), knL=(.80, .60, 0), anR=(-.005, -.125, .05), ftR=_yon(8), knR=(1, .15, 0))
def kita(p, d=45.):
    """kıta tutuşu: el aynı yerde, raket yüzü sapın çevresinde 45° dönük (forehand tutuşuna göre yazılmış yüz yönünden)"""
    return D(p, rkFace=tuple(round(c, 4) for c in Matrix.Rotation(math.radians(d), 3, Vector(p['rk']).normalized()) @ Vector(p['rkFace']).normalized()))
def _servis(yari, tip='duz'):
    """yari: +1 sağdan (eşitlik yarısı), -1 soldan (avantaj yarısı); tip: duz, kick, slice. Kupaya kadar üç tür aynıdır (kick'te top biraz geride): karşılayan okuyamaz."""
    K, S = tip == 'kick', tip == 'slice'
    set_ = _sol_el(D(SV_SET, **_SY, root=(.03, 0, .43), twist=65, pelvis=55, wrR=(.07, .27, .56), elR=(1, -.5, -.6)), .17); set_['sol'] = (0., SAP); set_['wrL'] = tuple(a + b for a, b in zip(set_['wrL'], (0, 0, .03)))   # top avuçta, el raketin önünde: atışa kalkarken tele değmesin
    rock = D(SV_ROCK, **_SY, root=(.02, -.035, .42), twist=74, pelvis=58, fpL=10); rock = D(kol(rock, 'R', (.68, .32, -.66), (-.08, .92, .33)), rk=gv(rock, (-.22, .74, .62)), rkFace=gv(rock, (1, .35, .10)))
    toss = D(SV_TOSS, **_SY, root=(.03, .01, .412), twist=94, pelvis=62, fpL=0); toss = D(kol(toss, 'R', (.90, -.22, -.52), (.18, .55, .78)), rk=(.44, -.24, .86), rkFace=gv(toss, (.85, .5, .1)))
    toss = kol(toss, 'L', (-.62, .38, .62), (-.45, .42, .80))
    # kupa: dizler ~70°, kalça ön ayağın üstüne itilir, sol kol topu gösterir, raket başı dik
    kupa = D(SV_KUPA, **_SY, root=(.03, .055, .362), lean=egil(-19 if K else -15, 0), legen=(-7, 1), twist=115 if K else 113, pelvis=68, fpR=-12)
    kupa = kol(kupa, 'R', (1, -.12, -.06), (-.16, .22, 1)); kupa = kol(kupa, 'L', (-.55, .15, 1), (-.35, .15, 1)); kupa = D(kupa, rk=(-.05, .06, .99), rkFace=gv(kupa, (1, .3, .1)))
    dus = D(SV_DUS, **_SY, root=(.0, .158, .430), lean=egil(-13 if K else -8, -15 if K else -12), legen=(0, -6), twist=56 if K else 46, pelvis=8, fpR=-26, fpL=-14); dus = D(dus, ftR=_yon(40), knR=(.85, .55, 0))
    dus = kol(dus, 'R', (1, .02, .22), (-.30, -.95, .02)); dus = kol(dus, 'L', (-.55, .55, .35), (.45, .75, .25)); dus = D(dus, rk=gv(dus, (.05, -.40, -.92)), rkFace=gv(dus, (1, -.2, 0)))
    cik = D(SV_CIK, **_SY, root=(-.015, .222 if K else .238, .468), lean=egil(-2 if K else 4, -27 if K else -24), legen=(6, -8), twist=22 if K else 12, pelvis=-12 if K else -20, fpR=-36, fpL=-26); cik = D(cik, ftR=_yon(58), knR=(.6, .8, 0))
    cik = kol(cik, 'R', (.85, .30, .62), (-.05, -.35, .94)); cik = kol(cik, 'L', (-.45, .60, -.55), (.65, .65, .30)); cik = D(cik, rk=gv(cik, (.35, -.88, .05)), rkFace=gv(cik, (.9, .4, 0)))
    # temas: iki ayak yerden kesik, gövde sola ve öne yatar, kol gövdeye ~115°, dirsek ~18° bükük, top kortun içinde
    hit = D(SV_HIT, **_SY, root=(-.06, .29 if K else .305, .478), lean=egil(9, -42) if K else egil(15, -37 if S else -39), legen=(8, -9), twist=-4 if K else -14 if S else -18, pelvis=-20 if K else -30, fpL=-34, fpR=-44)
    hit = D(hit, anL=(.0, .20, .105), ftL=_yon(50), anR=(-.03, -.03, .115), ftR=_yon(72), knR=(.35, .95, 0), knL=(.55, .85, 0))
    hit = kol(hit, 'R', *(((.62, .20, .76), (.30, .26, .92)) if K else ((.74, .14, .66), (.50, .26, .83)) if S else ((.72, .16, .68), (.48, .24, .845))), True); hit = D(hit, wrR=tuple(a + b * .022 for a, b in zip(hit['wrR'], (.5, .2, .84))));   # el, iki gövdenin gerçek kol boyuna kadar uzanır (dirsek ~18°)
    hit = kol(hit, 'L', (-.35, .55, -.75), (.75, .60, .10))
    hit = D(hit, rk=(-.32, .34, .885) if K else (-.08, .32, .945) if S else (-.24, .32, .915), rkFace=(.26, .95, -.02) if K else (-.30, .92, -.20) if S else (.03, .97, -.22))
    pro = D(SV_PRO, **_SY, root=(-.05, .35 if K else .375, .455), lean=egil(18 if K else 26, -24), legen=(12, -9), twist=-26 if K else -44, pelvis=-34 if K else -40, fpL=-20, fpR=-50)
    pro = D(pro, anL=(-.005, .33, .105), ftL=_yon(70), anR=(-.03, .02, .17), ftR=_yon(78), knR=(.25, 1, 0), knL=(.3, .95, 0))
    if K: pro = kol(pro, 'R', (.62, .50, .60), (.62, .66, .42), True); pro = D(pro, rk=(.76, .58, .28), rkFace=(.10, .35, .93))
    else: pro = kol(pro, 'R', (.22, .80, .56), (.0, .92, .38), True); pro = D(pro, rk=(-.05, .93, -.35), rkFace=(.72, .25, .64))
    pro = kol(pro, 'L', (-.40, .30, -.85), (.55, .75, .15))
    # iniş: sol ayak kortun içinde, hedefe dönük; gövde öne yatık, sağ bacak geride karşı denge
    inis = D(SV_INIS, root=(-.03, .43, .392), lean=egil(28, -8), legen=(12, -4), twist=-44 if K else -66, pelvis=-38 if K else -48, anL=(-.01, .46, .05), ftL=_yon(82), knL=(.1, 1, 0), anR=(.06, .13, .21), ftR=_yon(75), knR=(.2, 1, 0), fpL=0, fpR=-45)
    if K: inis = kol(inis, 'R', (.55, .45, -.70), (.30, .90, -.10), True); inis = D(inis, rk=(.35, .60, -.70), rkFace=(1, .1, .3))
    else: inis = kol(inis, 'R', (-.10, .86, -.50), (-.62, .55, -.56), True); inis = D(inis, rk=(-.72, .02, -.69), rkFace=(.45, .45, -.77))
    inis = D(inis, wrL=tuple(a + b for a, b in zip(SV_INIS['wrL'], (0, .25, 0))))
    # toparlanma kortun içinde biter: gövdeyi yerine SporcuView'in adımları götürür (eskiden klibin son iki karesinde 40 cm geri kayıyordu)
    top = D(SV_TOPAR, root=(.01, .42, .400), anL=(-.02, .46, .05), ftL=_yon(86), anR=(.17, .38, .05), ftR=_yon(78)); top = D(top, wrR=tuple(a + b for a, b in zip(SV_TOPAR['wrR'], (0, .31, 0))), wrL=tuple(a + b for a, b in zip(SV_TOPAR['wrL'], (0, .31, 0))))
    son = _kaydir(TR, (.10, .42)); don_ = lambda p, g, a=5.: don(p, yari * g, yari * a)
    rock, toss, kupa, dus, cik = map(kita, (rock, toss, kupa, dus, cik)); ara = kita(_devril(kupa, dus, .10 if K else -.12))
    return akis([(0, don_(set_, 4.5)), (SV(3), don_(rock, 5)), (SV(6), don_(toss, 6.5)), (SV(9), don_(kupa, 7.5)), (SV(10), don_(ara, 7.8)), (SV(11), don_(dus, 8.2)), (SV(12), don_(cik, 8.8)),
                 (SV(13), don_(hit, 9.5, 7)), (SV(14), don_(pro, 9.5, 9)), (SV(16), don_(inis, 9.5, 9.5)), (SV(17), don_(top, 6, 6)), (1, don_(son, 0, 0))], 20, hit=7, hold=3, lead=.6, once={10: 'R'})
def _kaydir(p, d):
    """pozu yatayda taşır (kök, eller, ayaklar)"""
    return D(p, **{k: (p[k][0] + d[0], p[k][1] + d[1], p[k][2]) for k in ('root', 'wrR', 'wrL', 'anR', 'anL')})
def _devril(k, d, x=-.12):   # kupadan düşüşe: raket başı arkadan tek yayla devrilir (orta anahtar; karşıt yönler arasında yol yoktu, bir karede dönüyordu)
    o = lambda a, u=.45: tuple(x + (y - x) * u for x, y in zip(k[a], d[a]))
    p = D(d, root=o('root'), lean=o('lean'), legen=o('legen'), twist=k['twist'] * .55 + d['twist'] * .45, pelvis=k['pelvis'] * .55 + d['pelvis'] * .45, look=o('look'), ftR=o('ftR'), knR=o('knR'), fpR=(k['fpR'] + d['fpR']) / 2, fpL=(k['fpL'] + d['fpL']) / 2)
    p = kol(p, 'R', (1, -.06, .10), (-.30, -.30, .90)); p = kol(p, 'L', (-.42, .42, .68), (.18, .50, .80)); return D(p, rk=gv(p, (x, -.93, .34)), rkFace=gv(p, (1, -.1, .1)))
# …: sağdan, …_av: soldan (avantaj yarısı). SporcuView.ServisKlip seçer. Kıta tutuşu (tenis_tip.KLIP_KITA): forehand tutuşundan ~45° backhand'e doğru.
serve_flat, serve_flat_av = _servis(1), _servis(-1); serve_kick, serve_kick_av = _servis(1, 'kick'), _servis(-1, 'kick'); serve_slice, serve_slice_av = _servis(1, 'slice'), _servis(-1, 'slice')
# servis duruşu (döngü): topu raketin boğazında tutar, ağırlık öne arkaya hafif sallanır
def _servis_durus(yari):
    a = serve_flat[0] if yari > 0 else serve_flat_av[0]; b = D(_sol_el(D(a, root=(a['root'][0] + .01, a['root'][1] - .015, .428), wrR=(a['wrR'][0] + .008, a['wrR'][1] - .012, a['wrR'][2] - .01)), .17), sol=(0., SAP)); b['wrL'] = tuple(a + b for a, b in zip(b['wrL'], (0, 0, .03))); return sample([(0, a), (.5, b), (1, a)], 6, loop=True)
serve_setup, serve_setup_av = _servis_durus(1), _servis_durus(-1)

# ================= SMAÇ (ayakta): servisin kısaltılmışı; sol kol topu işaret eder, yan duruş =================
# 2026-12-23 fizik turu: servisle aynı zincir (yan yatış, raket düşüşü, pronasyon); ayaklar yerde kalır, ağırlık arka ayaktan öne geçer.
_OH_AY = dict(anL=(-0.10, 0.12, 0.05), anR=(0.15, -0.12, 0.05))
OH_PREP = D(_kupa(-11, 2, .392, .0), **_OH_AY, twist=74, pelvis=42, fpR=0); OH_PREP = D(kol(kol(OH_PREP, 'R', (1, -.12, .02), (-.10, .25, 1)), 'L', (-.25, .35, 1), (-.10, .30, 1)), rk=(-.10, -.02, .99))
OH_DUS = D(_dus(-4, -10, 48), root=(0.0, .03, .418), **_OH_AY, fpL=0, fpR=-16)
OH_CIK = D(SV_CIK, root=(-.01, .045, .440), **_OH_AY, fpL=-6, fpR=-26)
OH_HIT = D(_temas(-24, 10, 0, .055), root=(-.02, .055, .452), legen=(6, -7), **_OH_AY, fpL=-12, fpR=-32)
OH_PRO = D(SV_PRO, root=(-.02, .075, .436), lean=egil(20, -18), **_OH_AY, fpL=-6, fpR=-36)
OH_FOL = D(SV_INIS, root=(-.02, .10, .400), lean=egil(24, -6), legen=(8, -2), twist=-50, pelvis=-34, **_OH_AY, fpR=-30, ftL=(.3, .95, 0), ftR=(.25, 1, 0))
_OH_DON = D(SV_TOPAR, root=(0, .06, .400), lean=egil(20, -1), anL=(-.10, .12, .05), anR=(.16, .0, .05), twist=-24, pelvis=-14, el2=.35, uz=SAP)
OH = lambda k: k / 11
OH_ARA = D(kol(D(OH_PREP, root=(0, .01, .408), twist=42, pelvis=24, lean=egil(4, 1), look=(-.1, .7, .8)), 'R', (1, .02, -.62), (.12, .50, .86)), rk=(-.10, .22, .97), rkFace=(.4, .1, .3))
OH_ARA = kol(OH_ARA, 'L', (-.30, .75, .30), (.15, .60, .80))   # el gövdeden uzak kalkar: doğrudan geçişte üst kol formanın içinden geçiyordu
overhead = akis([(0, TR), (OH(2), OH_ARA), (OH(3), OH_PREP), (OH(5), OH_DUS), (OH(6), OH_CIK), (OH(7), OH_HIT), (OH(8), OH_PRO), (OH(9), OH_FOL), (OH(10), _OH_DON), (1, TR)], 12, hit=5, hold=2, lead=.4, once={0: 'L'})

# ---- ayak işi ikinci tur (2026-12-10, yasin TestFlight 1: "Hareketler zemine göre değil, kayıyor zeminde") ----
# SporcuView artık evreyi KAT EDİLEN YOLLA sürer (yol / ölçülmüş adım boyu). Tek yana kayma klibi (döngü ~1 m) 5,2 m/s'lik
# yan koşuda 5 döngü/sn isterdi (pırpır) ya da tavanda kayardı; tek öne koşu klibi (döngü ~2,2 m) yavaş yaklaşmada ağır çekim
# dev adımlar atardı. Birdie'deki çözümün tenis üst gövdeli karşılığı: hızlı yan koşuda çapraz adım (leğen gidişe 50° döner,
# göğüs 25°, baş ve raket fileye/topa yarı dönük), yavaş öne yaklaşmada kısa adım (uçuşsuz, iki el raketi tutar).
# SporcuView hıza göre karıştırır; basış fazı 0'da hizalı (dongu once), karışımda bacaklar çaprazlanmaz.
def _kros(sgn):
    ust = D(TR, root=(0, 0, .41), twist=25 * sgn, pelvis=50 * sgn, look=(-0.3 * sgn, 1, 0.05))
    if sgn < 0: ust = D(ust, wrR=tuple(a + b for a, b in zip(ust['wrR'], (-.035, -.02, 0))))   # göğüs sola dönünce eller de sola: sol kol sapa yetişir
    yon = ((sgn * 1, 0.75, 0), (sgn * 1, 0.75, 0))
    k = _dongu(True, 8, (sgn, 0), .72, .42, .5, .07, {'R': (0.0, -0.05), 'L': (0.0, 0.08)}, ust, root=.408, bob=.016, once='R' if sgn > 0 else 'L', kn=yon, ft=yon, pel=9, ayk=(-30., -38., 4.))
    return yuru(k, 17, 11 * sgn, zip_=.006, dus=4., don=6., once='R' if sgn > 0 else 'L')
kros_r = _kros(1); kros_l = _kros(-1)
step_fwd = yuru(_dongu(True, 8, (0, 1), .62, .55, .5, .05, {'R': (0.11, 0.0), 'L': (-0.11, 0.02)}, D(TR, root=(0, 0.02, .408)), root=.408, bob=.010, tw=6, pel=6, ayk=(-26., -30., 6.)), 22, 0, zip_=.005, dus=4., don=0.)

# ---- menü duruşu (2026-12-17, yasin: "Karakterin duruşu çok garip oyna sayfasında daha özgüvenli ve cool bir pozda dursun") ----
# Menüde maç saati durur ve oyuncu servisçi olduğu için serve_setup (yan dönük, top sektirme hazırlığı) döngüsü oynuyordu.
# Vitrin duruşu: dik gövde, göğüs açık, ağırlık sağ bacakta (leğen o yana kayık, sol diz gevşek, sol ayak dışa açık),
# raket sağ omza yaslı (el omzun önünde, kafa omzun arkasında), sol el belde (dirsek dışa), baş hafif yukarı ve kameraya.
# Leğen ve göğüs ters yöne hafif döner (kontrapost): tek uzuv pozu değil, bütün beden duruşa katılır. Nefes: göğüs ve
# omuzlar 4 mm kalkar, kök 3 mm iner; SporcuView döngüyü yavaş oynatır (~3 sn).
VT = D(TR, root=(0.03, 0.0, 0.458), lean=(-0.012, -0.012, 0), twist=-8, pelvis=10, head=(0, 0, 0), look=(0.12, 1, 0.08),
       anR=(0.10, -0.01, 0.05), knR=(0, 1, 0), ftR=(0.25, 0.97, 0), fpR=0,
       anL=(-0.12, 0.10, 0.05), knL=(-0.25, 1, 0), ftL=(-0.45, 0.89, 0), fpL=0,
       wrR=(0.18, 0.15, 0.655), elR=(0.55, 0.35, -1), rk=(0.28, -0.78, 0.75), rkFace=(0.9, 0.3, 0.3), burgu=0.,
       wrL=(-0.165, -0.015, 0.50), elL=(-1, -0.65, 0.15), sol=(0., SAP))
# 2026-12-17 (yasin: "Raket içinden geçmemeli fizik buna göre yapılmalı"): ilk sürümde raket boğazı forma ve omzun içinden
# geçiyordu (ICTEN=1 ölçümü: 20 kesişen üçgen). El 7 cm öne, raket daha dik (rk z .56 → .75): sap omzun üstünde, ~1 cm boşlukla
# yaslanır; 36 denemelik taramada kesişmeyen ve omza en yakın duran seçildi.
VT_NEFES = D(VT, root=(0.03, 0.0, 0.455), lean=(-0.012, -0.016, 0.004), wrR=(0.18, 0.148, 0.659), wrL=(-0.167, -0.015, 0.502), look=(0.12, 1, 0.1))
vitrin = sample([(0, VT), (0.5, VT_NEFES), (1, VT)], 8, loop=True)

# Düzeltme tabloları (2026-12-22/23: SAP_ITME, RAKET_DIS, KOL_DIS, YUZ_DON) kalktı: bütün vuruşlar akis() ile yeniden çizildi, içten geçme ve
# savrulma anahtar pozların kendisinde çözülür (ölçüm: fbx_icten.py, gecis_icten.py, savrul.py; iki gövdede 0). Yalnız menü duruşunun sap payı
# durur: raket sapı omuzdaki formaya 3 cm mesafede yaslanır.
_ort = __import__('os').environ.get
vitrin[:] = [D(p, wrR=tuple(a + b for a, b in zip(p['wrR'], (0, .032, .004)))) for p in vitrin]

# Sıra: ilk klip idle_ready olmalı (hat ilk klibin ilk karesiyle iskeleti kurar). Yeni klip SONA eklenir.
TENIS_CLIPS = dict(idle_ready=idle_ready, ready_return=ready_return, split=split, shuffle_r=shuffle_r, shuffle_l=shuffle_l, sprint_fwd=sprint_fwd, backpedal=backpedal,
                   fh_open=fh_open, fh_topspin=fh_topspin, fh_slice=fh_slice, fh_stretch=fh_stretch, bh2_drive=bh2_drive, bh1_slice=bh1_slice, bh_stretch=bh_stretch,
                   fh_volley=fh_volley, bh_volley=bh_volley, overhead=overhead, serve_setup=serve_setup, serve_flat=serve_flat,
                   serve_kick=serve_kick,   # 2026-12-09 ikinci tur
                   kros_r=kros_r, kros_l=kros_l, step_fwd=step_fwd,   # 2026-12-10 ayak işi turu
                   vitrin=vitrin,   # 2026-12-17 menü duruşu
                   **BEKLE_KLIP,   # 2026-12-17 bekleme duruşları (rakip maç başına birini seçer)
                   serve_setup_av=serve_setup_av, serve_flat_av=serve_flat_av, serve_kick_av=serve_kick_av, serve_slice=serve_slice, serve_slice_av=serve_slice_av)   # 2026-12-26 soldan servis ve slice
TENIS_LOOP = {*BEKLE_KLIP, 'vitrin', 'idle_ready', 'ready_return', 'shuffle_r', 'shuffle_l', 'sprint_fwd', 'backpedal', 'serve_setup', 'serve_setup_av', 'kros_r', 'kros_l', 'step_fwd'}
# Adım boyu ölçülen ayak işi döngüleri (tenis.py → atlet_clips.json "adim"; SporcuView evreyi yol / adim ile sürer).
TENIS_ADIM = ('shuffle_r', 'shuffle_l', 'sprint_fwd', 'backpedal', 'kros_r', 'kros_l', 'step_fwd')
# Önizleme (tenis.py onizle): gözle denetlenen anahtar pozlar
TENIS_KEYS = dict(hazir=[TR, TR_BEKLE, ready_return[0]], durus=[_DUR[t](0) for t in BEKLE_TIP], zp=[_DUR['zipla'](0, .02)], fh=[F_UNIT, F_BACK, F_DROP, F_HIT, F_FOL], ft=[fh_topspin[5], fh_topspin[7], fh_topspin[9]], fx=[FX_HIT], fs=[FS_BACK, FS_HIT, FS_FOL],
                  bh=[B_UNIT, B_BACK, B_DROP, B_HIT, B_FOL], sl=[SL_BACK, SL_HIT, SL_FOL], bx=[BX_HIT],
                  vf=[VF_PREP, VF_HIT], vb=[VB_PREP, VB_HIT], sv=[SV_SET, SV_ROCK, SV_TOSS, SV_KUPA, SV_DUS, SV_HIT, SV_INIS], oh=[OH_PREP, OH_HIT, OH_FOL], sk=[SV_CIK, SV_PRO],
                  kr=[kros_r[0], kros_r[3]], kl=[kros_l[0], kros_l[3]], sf=[step_fwd[0], step_fwd[3]], vt=[VT, VT_NEFES], sv0=[SV_SET])
