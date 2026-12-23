# Tenis pozları ve klipleri (2026-12-09, yasin: "animasyonlar o sporun doğasına uygun olmalı"; "geliştirmelere iteratif
# devam edelim"). Birdie Smash tool/karakter/karakter.py'nin ad alanında çalıştırılır (tenis.py): oradaki D, sample, dongu,
# bukuk, READY ve baş üstü pozları (S_PREP/S_DROP/S_HIT/S_FOL) hazır gelir; Birdie dosyası değişmez, yalnız okunur.
# Poz çerçevesi Birdie ile aynı: x sağ, y file yönü, z yukarı; 1 birim ≈ 1,75 m. twist + = göğüs sağa dönük (sağ omuz geride).
# Kaynak: docs/hareket_sartnamesi.md §2 (kinetik zincir) ve §3 (temas geometrisi). Kırmızı çizgiler: raket hep sağ elde,
# backhand ayrı klip (aynalama yok), hiçbir klip tek uzuv pozu değil (kalça, göğüs, boş kol, baş ve ayaklar birlikte).
# Klip adları Core/Match.cs'in yazdığı adlardır (fh_open, bh2_drive, serve_flat…); Game/SporcuView.cs doğrudan bu adı arar.

def _sol_el(p, uzak):
    """Sol eli raketin üstüne koyar: sağ bilekten raket doğrultusunda `uzak` birim (0,055 = sapta üst el, iki elli
    backhand; 0,17 = boğaz, hazır duruş). İki elin ayrı ayrı yazılması karışımda sapı ikiye bölerdi."""
    w = p['wrR']; r = Vector(p['rk']).normalized()
    return D(p, wrL=(round(w[0] + r.x * uzak, 4), round(w[1] + r.y * uzak, 4), round(w[2] + r.z * uzak, 4)))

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
    h.normalize(); p = D(p, el2=0.) if K == 'L' else p
    return D(p, **{'wr' + K: tuple(round(c, 4) for c in w), 'el' + K: tuple(round(c, 4) for c in h)})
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
    den = max(1, n - 1); ks = [(math.floor(t * den + .5) / den, {'el2': 1. if p is TR else 0., 'uz': .17, **_tam(p)}) for t, p in keys]; ts = [t for t, _ in ks]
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
        if w > 1e-3: q = _sol_el(p, uz); p['wrL'] = tuple(a + (b - a) * w for a, b in zip(p['wrL'], q['wrL']))
        ince.append(p)
    out.extend(ince[::3]); out.ince = ince
    fk = lambda k: None if k is None else round(ts[k] * den)
    out.hit, out.hold = fk(hit), fk(hold); return out

# ---- hazır duruş: ayaklar omuzdan geniş, raket gövdenin önünde, sol el boğazda (şartname idle_ready) ----
TR = _sol_el(D(READY, root=(0, 0, 0.42), lean=(0, 0.10, 0), twist=0, wrR=(0.08, 0.27, 0.55), elR=(1, -0.3, -0.6), rk=(-0.22, 0.72, 0.66),
               rkFace=(1, 0.3, 0), elL=(-1, -0.3, -0.6), anR=(0.16, -0.01, 0.05), anL=(-0.16, 0.03, 0.05), knR=(0.2, 1, 0), knL=(-0.2, 1, 0),
               ftR=(0.15, 1, 0), ftL=(-0.15, 1, 0)), .17)

# ---- bekleme duruşları (2026-12-17, yasin: "vuruş bekleme pozisyonu bir garip duruyor"; "serviste veya maç içinde
# karşılama … bekleme duruşları bul, her rakip random şekilde dursun"). Eski _BK sumo çömelmesiydi: kalça ayakların tam
# üstünde, gövde dik, raket sağda yukarı (arka kameradan başın üstünde anten). Ders kaynaklarındaki hazır duruş (head.com,
# NY Tennis Magazine, tacticaltennis): ayaklar omuzdan biraz geniş, ayak bileği/diz/kalça birlikte bükük, kalça GERİDE,
# gövde öne eğik (omurga düz), ağırlık parmak uçlarında, raket gövdenin ORTASINDA önde, sol el boğazda, uç topa/fileye.
# Dört tip (oyuncu üslupları): alçak salınım, atletik (kullanıcının oyuncusu), dik-rahat, zıplayan. Rakip maç başına
# birini rastgele seçer (SporcuView). TR (vuruşların tabanı) değişmez; her duruşun ralli ve karşılama döngüsü ayrı.
def _DU(sx=0., z=.405, y=-.02, ln=.17, ay=.18, kn=.22, wr=(0.06, 0.25, 0.50), rk=(-0.35, 0.88, 0.30), ft=.12, ayz=0., bas=.03):
    """Hazır duruş: sx = ağırlığın yana kayması, z = kalça yüksekliği, y = kalçanın geriye çıkışı, ln = gövdenin öne
    eğimi, ay = ayakların yarı açıklığı, rk = raket ucu öne ve hafif sola (arka maç kamerasından
    öne dik tutulan raket başın üstünde anten gibi görünüyordu; sola yatık uç başın yanında kalır), kn = dizin dışa bakışı, wr = sağ bilek (gövdenin ortasında önde), ft = ayak
    ucunun dışa açısı, ayz = topukların kalkışı (zıplama), bas = bakış yüksekliği."""
    return _sol_el(D(TR, root=(sx, y, z), lean=(sx * .35, ln, 0), twist=0, wrR=(wr[0] + sx * .6, wr[1], wr[2]), elR=(1, -0.5, -0.7),
                     rk=rk, rkFace=(1, 0.25, 0), elL=(-1, -0.5, -0.7), anR=(ay, -0.01, ZEMIN + ayz), anL=(-ay, 0.02, ZEMIN + ayz),
                     knR=(kn, 1, 0), knL=(-kn, 1, 0), ftR=(ft, 1, 0), ftL=(-ft, 1, 0), look=(0, 1, bas)), .17)
_DUR = dict(
    # alçak salınım: geniş ve alçak, ağırlık bir ayaktan ötekine; raket aşağıda iki elle (Nadal, Djokovic karşılaması)
    alcak=lambda sx, z=0: _DU(sx, z=.385 + z, y=-.03, ln=.19, ay=.215, kn=.3, wr=(0.04, 0.25, 0.46), rk=(-0.30, 0.92, 0.18), ft=.18),
    # atletik: dengeli orta yükseklik, raket göğüs önünde öne-yukarı (ders kitabı duruşu, kullanıcının oyuncusu)
    atletik=lambda sx, z=0: _DU(sx, z=.405 + z),
    # dik ve rahat: dizler hafif bükük, gövde dik, raket gevşek önde ve uç yukarı (Federer, Medvedev)
    dik=lambda sx, z=0: _DU(sx, z=.422 + z, y=-.01, ln=.11, ay=.155, kn=.15, wr=(0.06, 0.23, 0.53), rk=(-0.25, 0.78, 0.55), ft=.1, bas=.05),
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
    return D(TR_BEKLE, root=(0, -.012, z), lean=egil(il, 0), legen=(4, 0), wrR=(TR_BEKLE['wrR'][0], TR_BEKLE['wrR'][1], TR_BEKLE['wrR'][2] + wz), el2=1., uz=.17,
             anR=(ay, -.01, ZEMIN + ayz + dz[0]), anL=(-ay, .02, ZEMIN + ayz + dz[1]), fpR=fp, fpL=fp)
split = akis([(0, D(TR_BEKLE, el2=1., uz=.17)), (1 / 6, _spl(.436, .175, .004, 27, wz=.03, fp=-22)), (2 / 6, _spl(.452, .185, .036, 24, wz=.045, fp=-26)),
              (3 / 6, _spl(.424, .205, .0, 26, (.012, 0.), wz=.03, fp=-10)), (4 / 6, _spl(.372, .205, .0, 34, wz=-.025)), (5 / 6, _spl(.388, .195, .0, 32, wz=-.01)), (1, D(TR_BEKLE, el2=1., uz=.17))], 7)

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
        if k.elde: p.update(_sol_el(p, .17))
        else: w = p['wrL']; p['wrL'] = (w[0], w[1], round(w[2] + dw, 4))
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
_KOS = D(TR, root=(0, 0, .41), lean=(0, 0.13, 0), wrR=(0.24, 0.16, 0.56), rk=(0.1, 0.55, 0.83), wrL=(-0.21, 0.06, 0.46))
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
FH = lambda k: k / 11
def _fh(unit=F_UNIT, geri=F_BACK, dus=F_DROP, cek=F_CEK, hit=F_HIT, uza=F_UZA, bit=F_FOL):
    return akis([(0, TR), (FH(1), unit), (FH(3), geri), (FH(5), dus), (FH(6), cek), (FH(7), hit), (FH(8), uza), (FH(9), bit), (FH(10), _F_DON), (1, TR)], 12, hit=5, hold=2, lead=.3)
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
# ~15° (Reid ve Elliott 2002: ileri salınımda omuz ~65°, kalça ~36° döner; eskiden temasta 47° ayrışma). Raket temastan sonra topun
# içinden uzar, sağ omzun üstünde biter; ağırlık adımla sağ (ön) bacağa geçer, sol topuk kalkar.
_B_AYAK = dict(anR=(0.02, 0.20, 0.05), ftR=(-0.35, 0.95, 0), knR=(-0.25, 1, 0), anL=(-0.16, 0.03, 0.05), ftL=(-0.65, 0.75, 0), knL=(-0.6, 0.8, 0))
_B2 = dict(el2=1., uz=.055)
B_UNIT = D(TR, root=(-0.03, 0, 0.41), lean=egil(16, -2), twist=-50, pelvis=-24, wrR=(-0.10, 0.16, 0.62), elR=(0.6, 0.6, -0.6), rk=(-0.30, -0.10, 0.95),
           rkFace=(0, 1, 0), elL=(-1, -0.2, -0.5), look=(-0.2, 1, 0), el2=1., uz=.10)
def _bp(kok, il, yn, tw, pel, ust, on, rk, yuz, bak, elL, **k):
    p = D(B_UNIT, root=kok, lean=egil(il, yn), twist=tw, pelvis=pel, burgu=1., look=bak, elL=elL, **{**_B_AYAK, **_B2, **k}); p = kol(p, 'R', ust, on); return D(p, rk=rk, rkFace=yuz)
B_BACK = _bp((-.055, .01, .388), 10, -5, -92, -58, (-.25, .86, -.42), (-.72, .66, .12), (-.35, -.62, .70), (.5, .75, .4), (.35, 1, -.05), (-.6, -1, -.2), legen=(6, -3))
B_DROP = _bp((-.045, .03, .378), 12, -5, -74, -44, (-.22, .78, -.58), (-.72, .62, -.28), (-.38, -.90, -.20), (.70, .10, -.70), (.3, 1, -.15), (-.8, -.8, 0), legen=(6, -3))
B_CEK = _bp((-.03, .06, .388), 13, -3, -48, -22, (-.22, .80, -.56), (-.52, .84, -.18), (-.70, -.66, -.26), (-.65, .72, -.10), (-.2, .95, -.2), (-1, -.4, -.2), legen=(6, 0), fpL=-8, ftL=(-.45, .9, 0), knL=(-.35, .95, 0))
B_HIT = _bp((-.015, .085, .404), 13, -1, -22, -7, (-.18, .86, -.46), (-.42, .90, .02), (-.93, .36, .03), (.36, .93, .0), (-.5, .85, -.25), (-1, -.2, -.4), legen=(6, 2), fpL=-20, ftL=(-.25, 1, 0), knL=(-.15, 1, 0))
B_UZA = _bp((.0, .10, .414), 13, 0, 10, 12, (.05, .97, -.12), (-.15, .92, .36), (-.42, .82, .40), (.85, .45, -.10), (-.2, 1, -.05), (-1, .3, -.2), legen=(5, 2), fpL=-30, ftL=(-.05, 1, 0), knL=(0, 1, 0))
B_FOL = _bp((.01, .11, .416), 10, 2, 50, 34, (.30, .92, .24), (.22, .30, .93), (.48, -.66, .58), (.2, -.65, -.72), (-.1, 1, 0), (-.2, 1, .3), legen=(4, 2), fpL=-40, ftL=(.1, 1, 0), knL=(.05, 1, 0), uz=.08)
_B_DON = D(TR, root=(.0, .06, .408), twist=20, pelvis=12, wrR=(.10, .27, .60), rk=(-.05, .50, .86), anR=(.06, .16, .05), anL=(-.16, .03, .05), el2=1., uz=.12)
BH = lambda k: k / 11
bh2_drive = akis([(0, TR), (BH(1), B_UNIT), (BH(3), B_BACK), (BH(5), B_DROP), (BH(6), B_CEK), (BH(7), B_HIT), (BH(8), B_UZA), (BH(9), B_FOL), (BH(10), _B_DON), (1, TR)], 12, hit=5, hold=2, lead=.3)

# ================= TEK ELLİ BACKHAND SLICE: raket omuz hizasında açılır, aşağı-ileri keser; sol kol geriye açılıp dengeler =================
def _sp(kok, il, yn, tw, pel, ust, on, rk, yuz, bak, sol, **k):
    p = D(B_UNIT, root=kok, lean=egil(il, yn), twist=tw, pelvis=pel, burgu=1., look=bak, el2=0., **{**_B_AYAK, **k}); p = kol(p, 'R', ust, on)
    return D(kol(p, 'L', *sol) if sol else D(p, el2=1., uz=.17, elL=(-1, -.4, -.2)), rk=rk, rkFace=yuz)
SL_BACK = _sp((-.045, .01, .396), 10, -4, -84, -52, (-.10, .92, .0), (-.62, .42, .62), (-.32, -.52, .79), (.35, .75, .55), (.3, 1, 0), None, legen=(5, -3))
SL_CEK = _sp((-.035, .05, .394), 12, -3, -68, -42, (.05, .97, -.18), (-.45, .82, .30), (-.62, -.42, .66), (-.30, .82, .48), (-.2, .95, -.1), ((-.85, .35, -.25), (-.30, .75, .35)), legen=(6, -1))
SL_HIT = _sp((-.02, .085, .396), 14, -1, -54, -34, (.30, .84, -.62), (.05, .96, -.24), (-.90, .40, .07), (.36, .82, .44), (-.5, .85, -.2), ((-.95, -.25, -.15), (-.80, -.10, .25)), legen=(6, 1), fpL=-14)
SL_FOL = _sp((-.01, .105, .404), 14, 0, -42, -26, (.45, .88, -.15), (.35, .92, .05), (-.30, .88, .36), (.25, -.25, .93), (-.2, 1, -.1), ((-.95, -.30, -.22), (-.85, -.15, .15)), legen=(5, 1), fpL=-26)
bh1_slice = akis([(0, TR), (2 / 9, SL_BACK), (4 / 9, SL_CEK), (5 / 9, SL_HIT), (7 / 9, SL_FOL), (1, TR)], 10, hit=3, hold=1, lead=.3)
# backhand uzanması: tek el, sola geniş adım (sağ ayak çapraz öne), alçak; gövde topa yatar
_BX = dict(anR=(-0.28, 0.21, 0.05), ftR=(-0.8, 0.6, 0), knR=(-0.75, 0.65, 0), anL=(-0.16, 0.0, 0.05))
BX_BACK = _sp((-.09, .02, .384), 12, -10, -84, -52, (-.05, .92, -.15), (-.55, .60, .45), (-.45, -.62, .64), (.35, .75, .55), (-.4, .9, -.1), None, legen=(6, -5), **{**_BX, 'anR': (-.10, .20, .05)})
BX_CEK = _sp((-.125, .045, .358), 14, -13, -74, -46, (.05, .96, -.30), (-.25, .90, -.05), (-.80, -.52, .28), (-.45, .80, .40), (-.7, .7, -.2), ((-.80, .10, -.30), (-.55, .55, .30)), legen=(8, -6), **_BX)
BX_HIT = _sp((-.15, .065, .340), 16, -16, -64, -40, (.18, .93, -.38), (.08, .98, -.18), (-.93, .34, .08), (.33, .86, .38), (-.8, .6, -.25), ((-.95, -.20, .10), (-.75, .0, .45)), legen=(8, -7), fpL=-24, **_BX)
BX_FOL = _sp((-.145, .075, .350), 15, -11, -48, -30, (.35, .92, -.10), (.22, .95, .15), (-.40, .82, .40), (.55, -.15, .82), (-.5, .9, 0), ((-.95, -.30, .15), (-.75, -.05, .50)), legen=(7, -5), **{**_BX, 'anL': (-.15, -.05, .09), 'fpL': -38})
bh_stretch = akis([(0, TR), (2 / 7, BX_BACK), (3 / 7, BX_CEK), (4 / 7, BX_HIT), (5 / 7, BX_FOL), (6 / 7, D(_B_DON, root=(-.09, .05, .37), twist=-14, pelvis=-8, anR=(-.05, .21, .05), anL=(-.16, .0, .05), rk=(-.3, .7, .64), wrR=(.0, .30, .56), uz=.17)), (1, TR)], 8, hit=3, hold=1, lead=.3)

# ================= VOLE: kısa blok. Geri salınım yok denecek kadar az, raket başı bileğin üstünde, karşı ayak adım atar =================
# 7 kare: adım hazırlık (1) ile temas (3) arasında, dönüş takip (4) ile hazır (6) arasında; komşu karede ayak yer değiştirmez.
# 2026-12-23 fizik turu: omuz dönüşü kısa, raket hep görüş alanında ve bileğin üstünde; karşı ayak temasla birlikte basar, gövde ağırlığı topun
# içine taşınır (kol savurmaz, bilek kilitli), dizler alçak kalır. Eskiden adım 10–14 cm kalkıyordu, dirsek temasta 93° büküktü.
def _vp(kok, il, yn, tw, pel, ust, on, rk, yuz, bak, sol, **k):
    p = D(TR, root=kok, lean=egil(il, yn), twist=tw, pelvis=pel, burgu=1., look=bak, **k); p = kol(p, 'R', ust, on)
    return D(kol(p, 'L', *sol) if sol else D(p, el2=1., uz=.17), rk=rk, rkFace=yuz)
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
                   look=(-0.5, 1, 0), **_SV_AYAK), .17)
SV_ROCK = D(SV_SET, root=(0.05, -0.04, 0.42), lean=(0.01, 0.02, 0), twist=62, wrR=(0.15, 0.10, 0.44), rk=(0.3, 0.55, -0.83), wrL=(-0.04, 0.22, 0.46), elL=(-1, -0.2, -0.4), fpL=10,
            look=(-0.5, 1, -0.05))
SV_TOSS = D(SV_ROCK, root=(0.03, 0.0, 0.415), lean=egil(-4, 3), legen=(-3, 2), twist=74, pelvis=46, wrR=(0.31, -0.18, 0.50), elR=(1, -0.6, 0.2), rk=(0.75, -0.65, -0.50), rkFace=(-1, 0, 0.2),
            wrL=(-0.02, 0.26, 0.96), elL=(-1, 0.2, -0.2), fpL=0, look=(-0.3, 0.7, 0.7))
def _kupa(ileri=-17, yan=3, z=.366, y=.045):
    p = D(SV_TOSS, root=(0.02, y, z), lean=egil(ileri, yan), legen=(-6, 1), twist=80, pelvis=44, burgu=1., fpR=-12, look=(-0.15, 0.45, 1), rkFace=(-1, 0, 0.2))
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
SV_INIS = D(TR, root=(-0.03, 0.22, 0.392), lean=egil(33, -8), legen=(14, -4), twist=-62, pelvis=-46, wrR=(-0.24, 0.36, 0.42), elR=(1, 0.5, -0.3), rk=(-0.62, 0.10, -0.78), rkFace=(1, 0.2, 0), burgu=1.,
            wrL=(-0.26, 0.14, 0.52), elL=(-1, -0.5, -0.3), anL=(-0.06, 0.28, 0.05), ftL=(0.1, 1, 0), knL=(0, 1, 0), anR=(0.12, -0.12, 0.21), ftR=(0.3, 0.95, 0), knR=(0.2, 1, 0), fpR=-45,
            look=(0, 1, -0.05))
SV_TOPAR = D(TR, root=(0.0, 0.15, 0.395), lean=egil(22, -2), legen=(6, 0), twist=-28, pelvis=-14, wrR=(-0.10, 0.36, 0.46), elR=(1, 0, -0.5), rk=(-0.60, 0.72, -0.10), wrL=(-0.24, 0.20, 0.52), elL=(-1, -0.4, -0.4),
             anL=(-0.10, 0.28, 0.05), anR=(0.16, 0.10, 0.05), look=(0, 1, 0))
SV = lambda k: k / 19
def _servis(toss=SV_TOSS, kupa=SV_KUPA, dus=SV_DUS, cik=SV_CIK, hit=SV_HIT, pro=SV_PRO, inis=SV_INIS):
    return akis([(0, SV_SET), (SV(3), SV_ROCK), (SV(6), toss), (SV(9), kupa), (SV(11), dus), (SV(12), cik), (SV(13), hit), (SV(14), pro), (SV(16), inis), (SV(17), SV_TOPAR), (1, TR)], 20, hit=6, hold=3, lead=.6, once={9: 'L'})
serve_flat = _servis()
# Kick (ikinci servis): kupaya kadar aynı; top başın üstünde ve hafif solda, gövde daha geride ve daha çok yay, omuzlar temasta daha
# kapalı, raket topa aşağıdan yukarı ve soldan sağa sürer (yüz sağa-yukarı), takip sağ yana açılır.
SK_KUPA = D(_kupa(-21, 1, .360, .05), look=(-0.2, 0.25, 1))
SK_DUS = _dus(-13, -15, 58)
SK_CIK = D(SV_CIK, lean=egil(-3, -28), twist=34, pelvis=-4); SK_CIK = D(kol(SK_CIK, 'R', (.85, .22, .66), (-.10, -.30, .94)), look=(-.05, .4, .9)); SK_CIK = D(SK_CIK, rk=gv(SK_CIK, (.30, -.88, -.10)), rkFace=gv(SK_CIK, (.9, .4, 0)))
SK_HIT = D(_temas(-33, 6, 14, .07, (.42, .04, .90), (.24, .12, .96), (-.08, .12, .985), (.30, .94, -.05)), pelvis=-10, look=(-0.02, 0.45, 0.88))
SK_PRO = D(SV_PRO, lean=egil(16, -24), twist=-6, pelvis=-22); SK_PRO = kol(SK_PRO, 'R', (.62, .55, .50), (.62, .72, .10), True); SK_PRO = D(SK_PRO, rk=(.70, .60, -.25), rkFace=(.45, -.10, .88))
SK_INIS = D(SV_INIS, lean=egil(26, -8), twist=-40, pelvis=-36); SK_INIS = kol(SK_INIS, 'R', (.55, .45, -.70), (.30, .90, -.10), True); SK_INIS = D(SK_INIS, rk=(.35, .60, -.70), rkFace=(1, .1, .3))
serve_kick = _servis(D(SV_TOSS, wrL=(-0.07, 0.19, 0.97), look=(-0.35, 0.5, 0.8)), SK_KUPA, SK_DUS, SK_CIK, SK_HIT, SK_PRO, SK_INIS)
# servis duruşu (döngü): topu raketin boğazında tutar, ağırlık öne arkaya hafif sallanır
serve_setup = sample([(0, SV_SET), (0.5, _sol_el(D(SV_SET, root=(0.03, -0.015, 0.428), wrR=(0.03, 0.23, 0.55)), .17)), (1, SV_SET)], 6, loop=True)

# ================= SMAÇ (ayakta): servisin kısaltılmışı; sol kol topu işaret eder, yan duruş =================
# 2026-12-23 fizik turu: servisle aynı zincir (yan yatış, raket düşüşü, pronasyon); ayaklar yerde kalır, ağırlık arka ayaktan öne geçer.
_OH_AY = dict(anL=(-0.10, 0.12, 0.05), anR=(0.15, -0.12, 0.05))
OH_PREP = D(_kupa(-11, 2, .392, .0), **_OH_AY, twist=74, pelvis=42, fpR=0); OH_PREP = D(kol(kol(OH_PREP, 'R', (1, -.12, .02), (-.10, .25, 1)), 'L', (-.25, .35, 1), (-.10, .30, 1)), rk=(-.10, -.02, .99))
OH_DUS = D(_dus(-4, -10, 48), root=(0.0, .03, .418), **_OH_AY, fpL=0, fpR=-16)
OH_CIK = D(SV_CIK, root=(-.01, .045, .440), **_OH_AY, fpL=-6, fpR=-26)
OH_HIT = D(_temas(-24, 10, 0, .055), root=(-.02, .055, .452), legen=(6, -7), **_OH_AY, fpL=-12, fpR=-32)
OH_PRO = D(SV_PRO, root=(-.02, .075, .436), lean=egil(20, -18), **_OH_AY, fpL=-6, fpR=-36)
OH_FOL = D(SV_INIS, root=(-.02, .10, .400), lean=egil(24, -6), legen=(8, -2), twist=-50, pelvis=-34, **_OH_AY, fpR=-30, ftL=(.3, .95, 0), ftR=(.25, 1, 0))
_OH_DON = D(SV_TOPAR, root=(0, .06, .400), lean=egil(20, -1), anL=(-.10, .12, .05), anR=(.16, .0, .05), twist=-24, pelvis=-14)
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
       wrL=(-0.165, -0.015, 0.50), elL=(-1, -0.65, 0.15))
# 2026-12-17 (yasin: "Raket içinden geçmemeli fizik buna göre yapılmalı"): ilk sürümde raket boğazı forma ve omzun içinden
# geçiyordu (ICTEN=1 ölçümü: 20 kesişen üçgen). El 7 cm öne, raket daha dik (rk z .56 → .75): sap omzun üstünde, ~1 cm boşlukla
# yaslanır; 36 denemelik taramada kesişmeyen ve omza en yakın duran seçildi.
VT_NEFES = D(VT, root=(0.03, 0.0, 0.455), lean=(-0.012, -0.016, 0.004), wrR=(0.18, 0.148, 0.659), wrL=(-0.167, -0.015, 0.502), look=(0.12, 1, 0.1))
vitrin = sample([(0, VT), (0.5, VT_NEFES), (1, VT)], 8, loop=True)

# Sap ölçümü (2026-12-22): ICTEN o güne kadar raketin sapını saymıyordu (onu tutan el kesişirdi). El dışındaki yüzeylere göre
# ölçülünce smacın hazırlık geçişinde sapın başın, menü duruşunda omuzdaki formanın içinden geçtiği görüldü (ORTAK: iki gövde).
# Kadında boyun ince, omuz dar, baş ele yakın: dört geçiş karesi daha (KADIN). Yalnız bilek uzaklaşır; temas kareleri aynı.
SAP_ORTAK = {'bh1_slice': {1: (-.03, .04, 0)}, 'overhead': {2: (.05, .03, 0)}, 'vitrin': {i: (0, .032, .004) for i in range(8)}, 'fh_open': {10: (.03, .06, 0)}}
SAP_KADIN = {'fh_open': {10: (0, .03, -.04)}, 'fh_slice': {1: (.045, .035, 0)}, 'fh_stretch': {1: (.045, .035, 0)}, 'bh2_drive': {10: (.055, .045, 0)}, 'bh1_slice': {1: (-.05, .06, 0)}}
_ort = __import__('os').environ.get
SAP_ITME = {**SAP_ORTAK, **(SAP_KADIN if _ort('BS_OY_TIP') == 'tenisci_kadin' else {}),
            **{k: {int(i): d for i, d in v.items()} for k, v in __import__('json').loads(_ort('SAP_DENE', '{}')).items()}}   # SAP_DENE: tek klibi ortamdan dene
for _ad, _kareler in SAP_ITME.items():
    if hasattr(globals()[_ad], 'ince'): continue   # akis() klipleri: düzeltme anahtarın kendisinde
    for _i, _d in _kareler.items():
        _p = globals()[_ad]; _p[_i] = D(_p[_i], wrR=tuple(a + b for a, b in zip(_p[_i]['wrR'], _d)))

# Pozlar arası raket (2026-12-23): ICTEN yalnız anahtar pozları ölçüyordu; FBX'in ara karelerinde raket servis atışında kasığa ve sağ
# bacağa (Unity turu r210, r217), forehand savurmasında baldıra, uzanmada ve bitişte başa, kick bitişinde ayağa giriyordu. Yol gövdenin
# dışına açılır: {klip: {poz: (bilek farkı, raket yönü farkı)}}. Temas pozları değişmez. Ölçüm: tool/karakter/fbx_icten.py, iki gövdede 0.
_SERVIS = {3: ((.03, 0, 0), (.3, 0, 0)), 4: ((.07, 0, 0), (.55, 0, 0)), 5: ((.08, 0, 0), (.6, 0, 0)), 6: ((.06, 0, 0), (.5, 0, 0)), 7: ((.05, 0, 0), (.35, 0, 0)), 8: ((.03, 0, 0), (.15, 0, 0))}
_KICK = {**_SERVIS, 15: ((-.05, .10, .04), (-.3, .4, 0)), 16: ((-.05, .10, .04), (-.3, .4, 0)), 17: ((-.03, .08, .03), (-.2, .3, 0))}
RAKET_DIS = {
    'fh_stretch': {2: ((.05, 0, -.04), (.3, 0, -.2)), 3: ((.14, .02, -.08), (.9, 0, -.3))},
    'bh2_drive': {8: ((.05, .12, -.02), (.1, .4, 0))},
}
if _ort('BS_OY_TIP') == 'tenisci_kadin':
    RAKET_DIS['fh_stretch'] = {2: ((.08, -.02, -.06), (.7, 0, -.3)), 3: ((.14, .02, -.12), (.9, 0, -.6))}
for _ad, _k in __import__('json').loads(_ort('RAKET_DENE', '{}')).items(): RAKET_DIS[_ad] = {**RAKET_DIS.get(_ad, {}), **{int(i): d for i, d in _k.items()}}   # deneme
for _ad, _k in RAKET_DIS.items():
    _p = globals()[_ad]
    if hasattr(_p, 'ince'): continue
    for _i, (_w, _r) in _k.items():
        _q = _p[_i]; _e = dict(wrR=tuple(a + b for a, b in zip(_q['wrR'], _w)), rk=tuple(a + b for a, b in zip(_q['rk'], _r)))
        if _ad == 'bh2_drive': _e['wrL'] = tuple(a + b for a, b in zip(_q['wrL'], _w))   # iki el sapta birlikte
        _p[_i] = D(_q, **_e)

# Kollar (2026-12-23, maçta kolun gövdeye değmesi; Unity turu r222, r223): (1) boş kol pozlar arasında omza 20–35°'ye kadar katlanıyor,
# ön kol kendi üst kolunun ve formanın içinden geçiyordu; dirsek en az DIRSEK_MIN açık kalır, bilek omuzdan uzağa itilir. (2) Bitişten
# hazıra dönüşte raket kolu çenenin, iki elli hazırlıkta sol kol boynun içinden geçiyordu: KOL_DIS {klip: {poz: {alan: fark}}}.
# Temas pozlarında raket ve sağ bilek değişmez. İki elli backhandde iki el sapta yan yana durur, parmakların öbür bileğe değmesi tutuşun
# kendisidir (fbx_icten.py ayrı sayar); eli sapta yukarı almak denendi, takipte sol el raketten ayrılıyordu. Ölçüm: fbx_icten.py (kol_l, kol_r) ve hareketler arası
# karışım için gecis_icten.py, iki gövdede 0.
DIRSEK_MIN = float(_ort('DIRSEK_MIN', '44'))
def _omuz_l(p):
    a = -math.radians(p.get('twist', 0)); c = Vector(p['root']) + Vector(p.get('lean', (0, 0, 0))) + Vector((0, 0, .26)); return c + Vector((-.13 * math.cos(a), -.13 * math.sin(a), 0))
def _dirsek(p):
    o = _omuz_l(p); v = Vector(p['wrL']) - o; d = math.sqrt(.19 ** 2 + .17 ** 2 - 2 * .19 * .17 * math.cos(math.radians(DIRSEK_MIN)))
    if v.length >= d: return p
    a = -math.radians(p.get('twist', 0)); v = (v + Vector((-.02 * math.cos(a), -.02 * math.sin(a), 0))).normalized() * d; w = o + v; return D(p, wrL=(round(w.x, 4), round(w.y, 4), round(w.z, 4)))
for _ad in ('fh_open', 'fh_topspin', 'fh_slice', 'fh_stretch', 'bh1_slice', 'bh_stretch', 'fh_volley', 'bh_volley'):
    _p = globals()[_ad]
    if hasattr(_p, 'ince'): continue
    for _i in range(1, len(_p) - 1): _p[_i] = _dirsek(_p[_i])
KOL_DIS = {
    'fh_stretch': {3: dict(wrL=(-.05, .05, 0))}, 'fh_slice': {4: dict(wrL=(-.02, .015, 0))},   # 1,5 cm pay
    'bh1_slice': {8: dict(wrL=(-.20, .06, -.13))}, 'bh_stretch': {6: dict(wrL=(-.38, .05, -.10))},   # sol kol arkadan öne gövdenin dışından
    'bh_volley': {1: dict(wrR=(0, .04, 0), wrL=(.015, .04, -.035)), 3: dict(wrL=(-.05, 0, 0)), 5: dict(wrL=(-.07, 0, 0))},
    'fh_topspin': {9: dict(wrR=(0, .03, -.02)), 10: dict(wrR=(.03, .10, -.08), wrL=(-.09, .02, -.06))},   # bitişten hazıra: kol çenenin önünden
    'bh2_drive': {1: dict(wrR=(0, .04, 0), wrL=(0, .04, 0)), 2: dict(wrR=(0, .06, 0), wrL=(0, .06, 0)), 3: dict(wrR=(-.03, 0, 0), wrL=(-.03, 0, 0))},   # iki el birlikte: sol kol boynun önünden
}
for _ad, _k in __import__('json').loads(_ort('KOL_DENE', '{}')).items(): KOL_DIS[_ad] = {**KOL_DIS.get(_ad, {}), **{int(i): d for i, d in _k.items()}}   # deneme
for _ad, _k in KOL_DIS.items():
    _p = globals()[_ad]
    if hasattr(_p, 'ince'): continue
    for _i, _f in _k.items(): _p[_i] = D(_p[_i], **{a: tuple(x + y for x, y in zip(_p[_i][a], d)) for a, d in _f.items()})

# Raketin savrulması (2026-12-23): vuruşun ara karelerinde istenen raket yüzü bilek sınırını aşınca çözücü (tutus.bilek_kirp) raketi
# istenen yönden 50–110° ayırıyor, komşu karede geri geliyordu: raket temastan sonra bir iki karede ileri geri savruluyor, arada başın
# içinden geçiyordu (fbx_icten.py tam karelerde görmez). YUZ_DON {gövde: {klip: {kare (poz × 3): yüzün raket ekseni çevresinde dönüşü °}}}:
# her karede 12 dönüş denendi, istenen yöne en yakın ve komşusuna en az dönen yol seçildi. Temas karesi ve klibin uçları
# değişmez; tek istisna kadının uzanarak forehandi (12): temasta raket yana değil öne bakıyordu (istenenden 65°), şimdi 31°.
YUZ_DON = {
    'erkek': {'fh_open': {22: 30, 23: 60, 24: 60, 25: -60, 26: -30}, 'fh_slice': {13: -30, 14: 30, 16: -30}, 'fh_stretch': {5: -90, 6: -150, 7: 90, 8: -30, 9: -30, 10: -30, 11: 60}, 'fh_topspin': {18: 60, 19: 60, 20: 60, 22: 30, 23: 90, 24: 90, 25: 120, 26: -60, 27: 120, 28: -150}, 'serve_flat': {43: 60, 44: 60}, 'serve_kick': {41: -30, 42: -30, 44: 30}},
    'kadin': {'fh_open': {9: -30, 10: -120, 11: -30, 22: 30, 23: 60, 24: 60, 25: 120, 26: 150}, 'fh_stretch': {5: -90, 6: -150, 7: 30, 8: 30, 9: 30, 10: 30, 11: -30, 12: 30, 14: 30, 15: 30, 16: 30, 17: 30}, 'fh_topspin': {18: 60, 19: 150, 20: 30, 22: 30, 23: 90, 24: 90, 25: 120, 26: 120, 27: 120, 28: 120}, 'serve_flat': {43: 60, 44: 60}},
}
for _g in YUZ_DON.values(): _g.update({k: {int(i): d for i, d in v.items()} for k, v in __import__('json').loads(_ort('YUZ_DENE', '{}')).items()})   # deneme
def TENIS_YUZ(timeline, fklip, tip):
    t = YUZ_DON.get('kadin' if tip == 'tenisci_kadin' else 'erkek', {}); ilk = {}
    for i, (f, p) in enumerate(timeline):
        if hasattr(TENIS_CLIPS[fklip[f]], 'ince'): continue
        d = t.get(fklip[f], {}).get(f - ilk.setdefault(fklip[f], f))
        if d: timeline[i] = (f, D(p, rkFace=tuple(__import__('mathutils').Matrix.Rotation(math.radians(d), 3, Vector(p['rk']).normalized()) @ Vector(p['rkFace']))))

# Sıra: ilk klip idle_ready olmalı (hat ilk klibin ilk karesiyle iskeleti kurar). Yeni klip SONA eklenir.
TENIS_CLIPS = dict(idle_ready=idle_ready, ready_return=ready_return, split=split, shuffle_r=shuffle_r, shuffle_l=shuffle_l, sprint_fwd=sprint_fwd, backpedal=backpedal,
                   fh_open=fh_open, fh_topspin=fh_topspin, fh_slice=fh_slice, fh_stretch=fh_stretch, bh2_drive=bh2_drive, bh1_slice=bh1_slice, bh_stretch=bh_stretch,
                   fh_volley=fh_volley, bh_volley=bh_volley, overhead=overhead, serve_setup=serve_setup, serve_flat=serve_flat,
                   serve_kick=serve_kick,   # 2026-12-09 ikinci tur
                   kros_r=kros_r, kros_l=kros_l, step_fwd=step_fwd,   # 2026-12-10 ayak işi turu
                   vitrin=vitrin,   # 2026-12-17 menü duruşu
                   **BEKLE_KLIP)   # 2026-12-17 bekleme duruşları (rakip maç başına birini seçer)
TENIS_LOOP = {*BEKLE_KLIP, 'vitrin', 'idle_ready', 'ready_return', 'shuffle_r', 'shuffle_l', 'sprint_fwd', 'backpedal', 'serve_setup', 'kros_r', 'kros_l', 'step_fwd'}
# Adım boyu ölçülen ayak işi döngüleri (tenis.py → atlet_clips.json "adim"; SporcuView evreyi yol / adim ile sürer).
TENIS_ADIM = ('shuffle_r', 'shuffle_l', 'sprint_fwd', 'backpedal', 'kros_r', 'kros_l', 'step_fwd')
# Önizleme (tenis.py onizle): gözle denetlenen anahtar pozlar
TENIS_KEYS = dict(hazir=[TR, TR_BEKLE, ready_return[0]], durus=[_DUR[t](0) for t in BEKLE_TIP], zp=[_DUR['zipla'](0, .02)], fh=[F_UNIT, F_BACK, F_DROP, F_HIT, F_FOL], ft=[fh_topspin[5], fh_topspin[7], fh_topspin[9]], fx=[FX_HIT], fs=[FS_BACK, FS_HIT, FS_FOL],
                  bh=[p for _, p in _iki_el([(0, B_UNIT), (0, B_BACK), (0, B_DROP), (0, B_HIT), (0, B_FOL)])], sl=[SL_BACK, SL_HIT, SL_FOL], bx=[BX_HIT],
                  vf=[VF_PREP, VF_HIT], vb=[VB_PREP, VB_HIT], sv=[SV_SET, SV_ROCK, SV_TOSS, SV_KUPA, SV_DUS, SV_HIT, SV_INIS], oh=[OH_PREP, OH_HIT, OH_FOL], sk=[SV_CIK, SV_PRO],
                  kr=[kros_r[0], kros_r[3]], kl=[kros_l[0], kros_l[3]], sf=[step_fwd[0], step_fwd[3]], vt=[VT, VT_NEFES], sv0=[SV_SET])
