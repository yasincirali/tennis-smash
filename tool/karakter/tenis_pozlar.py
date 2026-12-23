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
_SPU = dict(wrR=TR['wrR'], rk=TR['rk'], rkFace=TR['rkFace'], wrL=TR['wrL'], twist=0)
# 2026-12-12 (klip taraması): split artık oyunda oynanıyor (SporcuView); inişi bekleme duruşuna (TR_BEKLE, atletik, ayaklar ±0,18) biter.
split = sample([(0, TR_BEKLE), (1 / 6, D(SP_HAVA, root=(0, 0, 0.44), anR=(0.15, -0.01, ZEMIN + .02), anL=(-0.15, 0.03, ZEMIN + .02), **_SPU)),
                (2 / 6, D(SP_HAVA, anR=(0.17, -0.01, ZEMIN + .03), anL=(-0.17, 0.03, ZEMIN + .03), **_SPU)),
                (3 / 6, D(SP_INIS, anR=(0.20, -0.01, ZEMIN), anL=(-0.20, 0.03, ZEMIN), **_SPU)),
                (4 / 6, D(SP_INIS, root=(0, -0.01, 0.40), anR=(0.185, -0.01, ZEMIN), anL=(-0.185, 0.02, ZEMIN), **_SPU)), (1, TR_BEKLE)], 7)

# ---- ayak işi (dongu: basan ayak sabit hızla geri gider, oyunda kayma olmaz) ----
def _kayma(sgn):   # yan kayma: omuz fileye açık, ayaklar çaprazlanmaz, kalça alçak ve sabit
    ust = D(TR, root=(0, 0, 0.405), lean=(sgn * 0.02, 0.09, 0))
    return dongu(8, (sgn, 0), .46, .5, .3, .04, {'R': (0.16, -0.01), 'L': (-0.16, 0.03)}, ust, root=.405, bob=.008,
                 once='R' if sgn > 0 else 'L', kn=((0.25, 1, 0), (-0.25, 1, 0)), ft=((0.2, 1, 0), (-0.2, 1, 0)))
shuffle_r = _kayma(1); shuffle_l = _kayma(-1)
# öne koşu: raket tek elde, gövdeye yakın; kollar karşıt sallanır
_KOS = D(TR, root=(0, 0, .41), lean=(0, 0.13, 0), wrR=(0.24, 0.16, 0.56), rk=(0.1, 0.55, 0.83), wrL=(-0.21, 0.06, 0.46))
sprint_fwd = dongu(8, (0, 1), 1.0, .38, .5, .09, {'R': (0.10, 0.0), 'L': (-0.10, 0.0)}, _KOS, root=.41, bob=.02, kol=.12, tw=10, pel=8)
# geri adım: yüz fileye dönük kısa adımlar (lob takibi için dön-koş ayrı klip, P1)
backpedal = dongu(8, (0, -1), .46, .55, .5, .045, {'R': (0.13, -0.02), 'L': (-0.13, 0.02)}, D(TR, root=(0, 0, .41), lean=(0, 0.06, 0)), root=.41, bob=.01)

# ================= FOREHAND (açık duruş): birim dönüş → yükleme → düşüş (raket gecikir) → temas önde → karşı omuza =================
# Zincir: sağ ayak dışa basar ve yüklenir, kalça göğüsten önce açılır (lead=1), raket başı temastan önce elin altına düşer,
# temas gövdenin sağ önünde kalça hizasında, takipte raket sol omzun üstünde biter, sağ ayak dönerek öne gelir.
# Ayaklar birim dönüşte YERİNDE (2026-12-10, yasin TestFlight 1: "kayıyor zeminde"): TR (kare 0) ile birim dönüş (kare 1)
# komşu karelerdir, arada adım yayı kurulamaz; sağ ayağın dışa açılışı birim dönüşteyken iki ayak 14–16 cm kayıyordu
# (tenis.py KAYMA ölçümü). Yükleme adımı (_F_AYAK) geri çekişe (kare 3) taşındı: 1→3 arasında ara kare var, ayak yerden kalkar.
_F_AYAK = dict(anR=(0.20, -0.04, 0.05), ftR=(0.65, 0.75, 0), knR=(0.6, 0.8, 0), anL=(-0.13, 0.05, 0.05))
F_UNIT = D(TR, root=(0.03, 0, 0.41), lean=(0.02, 0.07, 0), twist=64, pelvis=28, wrR=(0.27, 0.06, 0.68), elR=(1, -0.4, -0.5), rk=(0.15, -0.15, 0.97),
           rkFace=(1, 0.2, 0), wrL=(0.17, 0.12, 0.70), elL=(-0.6, 0.4, -0.7), look=(0.25, 1, 0))
F_BACK = D(F_UNIT, root=(0.05, -0.01, 0.38), lean=(0.03, 0.04, 0), twist=85, pelvis=48, wrR=(0.27, -0.22, 0.70), elR=(1, -0.7, 0.1), rk=(0.30, -0.45, 0.84),
           rkFace=(1, 0.5, 0), wrL=(0.20, 0.20, 0.68), elL=(-0.3, 0.6, -0.7), fpL=-10, look=(0.4, 1, -0.05), **_F_AYAK)
F_DROP = D(F_BACK, root=(0.05, 0.0, 0.375), twist=58, pelvis=15, wrR=(0.31, -0.10, 0.44), elR=(1, -0.8, 0.2), rk=(0.35, -0.85, -0.38), rkFace=(0.1, 0.4, -0.9),
           burgu=1., wrL=(0.02, 0.24, 0.62), elL=(-0.8, 0.2, -0.6), fpL=-12, look=(0.45, 1, -0.15))
F_HIT = bukuk(D(TR, root=(0.03, 0.04, 0.405), lean=(0.02, 0.06, 0), twist=-12, pelvis=-25, wrR=(0.29, 0.28, 0.54), elR=(1, 0.1, -0.5), rk=(0.82, 0.50, 0.18),
                rkFace=(-0.5, 0.86, 0), burgu=1., wrL=(-0.17, 0.08, 0.58), elL=(-1, -0.5, -0.2), anR=(0.20, -0.04, 0.05), ftR=(0.4, 0.9, 0), knR=(0.3, 1, 0), fpR=-14,
                anL=(-0.13, 0.05, 0.05), look=(0.55, 0.8, -0.25)), 158)
# 2026-12-17 (yasin: "Raket içinden geçmemeli fizik buna göre yapılmalı"): fh_open'ın 8. karesinde (temas → bitiriş arası)
# raket saçın içinden geçiyordu (ICTEN_KLIP=1 ölçümü). Bitirişte bilek 7 cm aşağıda (z .79 → .72); raket başın önünden ≥6 cm geçer.
F_FOL = D(TR, root=(0.0, 0.06, 0.41), lean=(-0.01, 0.07, 0), twist=-68, pelvis=-45, wrR=(-0.15, 0.17, 0.72), elR=(0.3, 1, 0.1), rk=(-0.55, -0.55, 0.62),
          rkFace=(-0.6, 0.6, 0.5), burgu=1., wrL=(-0.17, 0.12, 0.70), elL=(-1, -0.2, -0.4), anR=(0.17, 0.10, 0.05), ftR=(-0.2, 1, 0), fpR=-22,
          anL=(-0.13, 0.05, 0.05), look=(0.1, 1, 0))
FH = lambda k: k / 11
fh_open = sample([(0, TR), (FH(1), F_UNIT), (FH(3), F_BACK), (FH(5), F_DROP), (FH(7), F_HIT), (FH(9), F_FOL), (1, TR)], 12, hit=4, hold=2, lead=1)
# topspin: diz hizası topa alçaktan yükseğe. Kalça daha alçak, raket topun altına düşer, takip başın üstünden dolanır.
FT_BACK = D(F_BACK, root=(0.05, -0.01, 0.355))
FT_DROP = D(F_DROP, root=(0.05, 0.0, 0.34), wrR=(0.31, -0.08, 0.34), rk=(0.30, -0.70, -0.65), wrL=(0.0, 0.24, 0.58))
FT_HIT = bukuk(D(F_HIT, root=(0.03, 0.04, 0.38), wrR=(0.29, 0.28, 0.46), rk=(0.86, 0.48, -0.12), rkFace=(-0.48, 0.86, 0.12), look=(0.55, 0.8, -0.4)), 158)
FT_FOL = D(F_FOL, root=(0.0, 0.06, 0.425), wrR=(-0.10, 0.14, 0.90), elR=(0.5, 1, 0.5), rk=(-0.75, -0.50, 0.42))
fh_topspin = sample([(0, TR), (FH(1), F_UNIT), (FH(3), FT_BACK), (FH(5), FT_DROP), (FH(7), FT_HIT), (FH(9), FT_FOL), (1, TR)], 12, hit=4, hold=2, lead=1)
# savunma uzanması: sağa geniş adım, alçak, kol tam açık; boş kol geride denge (Core topa %45'ten az yetiştiğinde seçer)
FX_BACK = D(F_BACK, root=(0.10, -0.01, 0.37), anR=(0.30, -0.02, 0.05), wrR=(0.33, -0.16, 0.62))
FX_HIT = bukuk(D(F_HIT, root=(0.17, 0.02, 0.33), lean=(0.07, 0.05, -0.02), twist=18, pelvis=5, wrR=(0.50, 0.20, 0.46), rk=(0.90, 0.38, 0.05), rkFace=(-0.38, 0.92, 0),
                 anR=(0.42, 0.02, 0.05), ftR=(0.8, 0.6, 0), knR=(0.8, 0.6, 0), fpR=0, anL=(-0.14, 0.02, 0.05), fpL=-18, wrL=(-0.22, -0.10, 0.52), look=(0.8, 0.6, -0.25)), 168)
# Koşarak/uzanarak forehand bitişi (2026-12-12, ATP videosu tekrar kare 25): arka (sol) ayak arkada ve havada kalır;
# durağan vuruşlarda (fh_open, FT_FOL) iki ayak yerde kalır. Omuz birim dönüşü 50 → 64: omuz kalçanın önünde gider (video kare 13-16).
FX_FOL = D(FX_HIT, root=(0.15, 0.03, 0.35), twist=-5, wrR=(0.40, 0.34, 0.60), rk=(0.45, 0.80, 0.40), anL=(-0.18, -0.10, 0.15), fpL=-35)
fh_stretch = sample([(0, TR), (2 / 7, FX_BACK), (4 / 7, FX_HIT), (5 / 7, FX_FOL), (1, TR)], 8, hit=2, hold=1)
# forehand slice: raket yukarıdan aşağı-ileri iner, yüz açık (20–30°), takip uzun ve ileri
FS_BACK = D(F_UNIT, **_F_AYAK, twist=62, pelvis=30, wrR=(0.27, -0.08, 0.82), elR=(1, -0.6, -0.1), rk=(0.25, -0.35, 0.90), wrL=(0.10, 0.20, 0.66))
FS_HIT = bukuk(D(F_HIT, twist=12, pelvis=-5, wrR=(0.29, 0.27, 0.55), rk=(0.86, 0.45, 0.10), rkFace=(-0.38, 0.80, 0.46), burgu=1., look=(0.55, 0.8, -0.2)), 155)
FS_FOL = D(FS_HIT, root=(0.02, 0.06, 0.40), twist=-10, wrR=(0.14, 0.40, 0.50), rk=(0.45, 0.85, 0.20), rkFace=(-0.3, 0.3, 0.9), look=(0.2, 1, -0.1))
fh_slice = sample([(0, TR), (2 / 9, FS_BACK), (5 / 9, FS_HIT), (7 / 9, FS_FOL), (1, TR)], 10, hit=2, hold=1)

# ================= İKİ ELLİ BACKHAND (varsayılan): sağ el altta sapı tutar, sol el üstte güç verir =================
# Zincir: sola birim dönüş (sağ omuz çenenin altına), sağ ayak fileye doğru adım atar (adım hazırlıkta biter, temasta yerde),
# raket düşer, kalça açılır, temas sağ kalçanın önünde; iki el birlikte sağ omzun üstünde biter, sol ayak sürüklenerek gelir.
# Ayaklar birim dönüşte yerinde (2026-12-10, forehand notu): komşu karede iki ayak 17–22 cm kayıyordu. Sol (arka) ayak artık
# geri çekilmeye kadar TR yerinde kalır, yalnız ucu dışa döner (topuk–taban dönüşü, kayma değil); sağ ayak öne adımını
# 1→3 arasında yerden kalkarak atar. Sol ayağın eski geri açılışı (−0,20, −0,03) kaldırıldı: iki ayağın aynı ara karede
# havaya kalkması sıçrama gibi görünürdü.
B_UNIT = D(TR, root=(-0.03, 0, 0.41), lean=(-0.02, 0.07, 0), twist=-48, pelvis=-26, wrR=(-0.10, 0.12, 0.62), elR=(0.6, 0.6, -0.6), rk=(-0.30, -0.10, 0.95),
           rkFace=(0, 1, 0), elL=(-1, -0.2, -0.5), look=(-0.2, 1, 0))
B_BACK = D(B_UNIT, root=(-0.05, 0.02, 0.385), lean=(-0.03, 0.05, 0), twist=-95, pelvis=-52, wrR=(-0.21, -0.07, 0.58), elR=(0.2, 1, -0.5), rk=(-0.28, -0.72, 0.63),
           elL=(-0.6, -1, -0.2), anR=(0.02, 0.21, 0.05), ftR=(-0.35, 0.95, 0), knR=(-0.3, 1, 0), ftL=(-0.65, 0.75, 0), knL=(-0.6, 0.8, 0), look=(0.35, 1, -0.05))
B_DROP = D(B_BACK, root=(-0.04, 0.04, 0.375), twist=-72, pelvis=-24, wrR=(-0.21, 0.00, 0.44), elR=(0.3, 1, -0.3), rk=(-0.25, -0.88, -0.40), elL=(-0.8, -0.8, 0),
           look=(0.3, 1, -0.15))
B_HIT = D(B_BACK, root=(-0.02, 0.09, 0.40), lean=(-0.01, 0.07, 0), twist=-22, pelvis=2, wrR=(-0.15, 0.27, 0.52), elR=(0.5, 0.6, -0.6), rk=(-0.82, 0.50, 0.16),
          elL=(-1, -0.2, -0.4), fpL=-16, ftL=(-0.3, 1, 0), knL=(-0.2, 1, 0), look=(-0.5, 0.85, -0.25))
B_FOL = D(B_HIT, root=(0.0, 0.11, 0.415), lean=(0.01, 0.06, 0), twist=42, pelvis=24, wrR=(0.15, 0.16, 0.80), elR=(1, 0.3, -0.2), rk=(0.45, -0.55, 0.70),
          elL=(-0.2, 1, 0.3), anL=(-0.13, 0.10, 0.05), fpL=-22, ftL=(0.1, 1, 0), look=(-0.1, 1, 0))
BH = lambda k: k / 11
bh2_drive = sample(_iki_el([(0, TR), (BH(1), B_UNIT), (BH(3), B_BACK), (BH(5), B_DROP), (BH(7), B_HIT), (BH(9), B_FOL)]) + [(1, TR)], 12, hit=4, hold=2, lead=1)

# ================= TEK ELLİ BACKHAND SLICE: raket omuz hizasında açılır, aşağı-ileri keser; sol kol geriye açılıp dengeler =================
# Sol ayağın geri açılışı burada kalır (2026-12-10): slice'ta TR → SL_BACK arası iki kare, adım yerden kalkarak atılır.
# 2026-12-17 (yasin: "Raket içinden geçmemeli ..."): slice geri çekişinde raket sol omzun ve gövdenin içinden geçiyordu (1-3.
# kareler, bh_stretch 2. kare). Bilek 7 cm dışa, 12 cm öne: raket omzun önünde açılır, en dar boşluk ≥3 cm (12 denemelik tarama).
SL_BACK = _sol_el(D(B_BACK, anL=(-0.20, -0.03, 0.05), root=(-0.04, 0.02, 0.40), twist=-82, pelvis=-40, wrR=(-0.24, 0.10, 0.80), elR=(0.3, 1, 0.1), rk=(-0.30, -0.50, 0.81), look=(0.3, 1, 0)), .17)
SL_HIT = bukuk(D(B_BACK, root=(-0.03, 0.08, 0.395), lean=(-0.01, 0.07, 0), twist=-58, pelvis=-30, wrR=(-0.15, 0.37, 0.55), elR=(0.3, 0.8, -0.5), rk=(-0.88, 0.40, 0.10),
                 rkFace=(0.36, 0.82, 0.44), wrL=(-0.12, -0.30, 0.60), elL=(-1, -0.6, -0.3), fpL=-10, look=(-0.5, 0.85, -0.2)), 160)
SL_FOL = D(SL_HIT, root=(-0.02, 0.10, 0.40), twist=-48, wrR=(-0.02, 0.46, 0.58), rk=(-0.35, 0.88, 0.32), rkFace=(0.3, 0.3, 0.9), wrL=(-0.18, -0.36, 0.66), fpL=-20, look=(-0.2, 1, -0.1))
bh1_slice = sample([(0, TR), (2 / 9, SL_BACK), (5 / 9, SL_HIT), (7 / 9, SL_FOL), (1, TR)], 10, hit=2, hold=1)
# backhand uzanması: tek el, sola geniş adım (sağ ayak çapraz öne), alçak
BX_BACK = _sol_el(D(SL_BACK, root=(-0.10, 0.02, 0.385), anR=(-0.06, 0.20, 0.05), wrR=(-0.29, 0.14, 0.70)), .17)
BX_HIT = bukuk(D(SL_HIT, root=(-0.20, 0.06, 0.33), lean=(-0.07, 0.06, -0.02), twist=-70, wrR=(-0.48, 0.26, 0.46), rk=(-0.92, 0.36, 0.05), rkFace=(0.33, 0.85, 0.42),
                 anR=(-0.30, 0.22, 0.05), ftR=(-0.75, 0.65, 0), knR=(-0.7, 0.7, 0), anL=(-0.10, -0.08, 0.05), fpL=-22, wrL=(0.02, -0.26, 0.56), look=(-0.8, 0.6, -0.25)), 168)
BX_FOL = D(BX_HIT, root=(-0.18, 0.07, 0.35), wrR=(-0.36, 0.40, 0.56), rk=(-0.50, 0.80, 0.33))
bh_stretch = sample([(0, TR), (2 / 7, BX_BACK), (4 / 7, BX_HIT), (5 / 7, BX_FOL), (1, TR)], 8, hit=2, hold=1)

# ================= VOLE: kısa blok. Geri salınım yok denecek kadar az, raket başı bileğin üstünde, karşı ayak adım atar =================
# 7 kare: adım hazırlık (1) ile temas (3) arasında, dönüş takip (4) ile hazır (6) arasında; komşu karede ayak yer değiştirmez.
VF_PREP = D(TR, root=(0.01, 0.02, 0.41), twist=24, pelvis=10, wrR=(0.27, 0.14, 0.74), elR=(1, -0.3, -0.7), rk=(0.35, 0.05, 0.94), rkFace=(-0.2, 0.97, 0),
            wrL=(-0.10, 0.22, 0.62), look=(0.3, 1, 0.1))
VF_HIT = D(VF_PREP, anL=(-0.10, 0.22, 0.05), root=(0.01, 0.07, 0.395), lean=(0.01, 0.11, 0), twist=8, pelvis=0, wrR=(0.28, 0.33, 0.71), rk=(0.50, 0.22, 0.84), rkFace=(-0.25, 0.95, -0.1), burgu=1.,
           wrL=(-0.18, 0.14, 0.58), fpR=-14, look=(0.4, 0.9, 0.1))
VF_FOL = D(VF_HIT, wrR=(0.25, 0.38, 0.64), rk=(0.50, 0.35, 0.79))
fh_volley = sample([(0, TR), (1 / 6, VF_PREP), (3 / 6, VF_HIT), (4 / 6, VF_FOL), (1, TR)], 7, hit=2, hold=1)
VB_PREP = _sol_el(D(TR, root=(-0.01, 0.02, 0.41), twist=-36, pelvis=-16, wrR=(-0.09, 0.15, 0.74), elR=(0.4, 0.7, -0.7), rk=(-0.35, 0.05, 0.94), rkFace=(0.2, 0.97, 0),
                    look=(-0.3, 1, 0.1)), .17)
VB_HIT = D(VB_PREP, anR=(0.07, 0.24, 0.05), ftR=(-0.2, 1, 0), root=(-0.01, 0.08, 0.395), lean=(-0.01, 0.11, 0), twist=-30, wrR=(-0.13, 0.36, 0.71), rk=(-0.50, 0.22, 0.84), rkFace=(0.25, 0.95, 0.1),
           wrL=(-0.20, -0.06, 0.60), elL=(-1, -0.6, -0.2), fpL=-14, look=(-0.4, 0.9, 0.1))
VB_FOL = D(VB_HIT, wrR=(-0.10, 0.41, 0.64), rk=(-0.50, 0.35, 0.79), wrL=(-0.22, -0.12, 0.62))
bh_volley = sample([(0, TR), (1 / 6, VB_PREP), (3 / 6, VB_HIT), (4 / 6, VB_FOL), (1, TR)], 7, hit=2, hold=1)

# ================= SERVİS: sallanma → atış → kupa → raket düşüşü → tam uzanmış temas → kort içine iniş =================
# Duruş çizgiye yan: sol ayak önde, omuz çizgisi fileye ~45–60°. Atışta sol kol tam uzar ve temasa kadar yukarıda kalır
# (topu işaret eder), sağ kol aşağıdan geriye sarkaçla kupa pozuna çıkar. Dizler kupada bükülür, bacak itişi raket düşerken
# başlar; temas parmak ucunda tam boy (bilek 2,2 m, raket yüzü ~2,65 m), iniş sol ayakla kortun içinde, sağ bacak geride.
# 20 kare: 0 duruş, 3 geri sallanma, 6 atış, 9 kupa (bekleme karesi), 11 düşüş, 13 temas, 16 iniş, 19 hazır.
_SV_AYAK = dict(anL=(-0.05, 0.13, 0.05), ftL=(0.55, 0.85, 0), knL=(0.4, 0.9, 0), anR=(0.13, -0.13, 0.05), ftR=(0.9, 0.4, 0), knR=(0.8, 0.6, 0))
SV_SET = _sol_el(D(TR, root=(0.02, 0.0, 0.43), lean=(0, 0.05, 0), twist=55, pelvis=45, wrR=(0.02, 0.24, 0.56), elR=(1, -0.5, -0.6), rk=(-0.50, 0.70, 0.50), rkFace=(0.6, 0.6, 0.5),
                   look=(-0.5, 1, 0), **_SV_AYAK), .17)
SV_ROCK = D(SV_SET, root=(0.05, -0.04, 0.42), lean=(0.01, 0.02, 0), twist=62, wrR=(0.12, 0.10, 0.44), rk=(0.0, 0.55, -0.83), wrL=(-0.04, 0.22, 0.46), elL=(-1, -0.2, -0.4), fpL=10,
            look=(-0.5, 1, -0.05))
SV_TOSS = D(SV_ROCK, root=(0.03, 0.0, 0.425), lean=(0.01, 0.0, 0), twist=68, pelvis=42, wrR=(0.22, -0.18, 0.48), elR=(1, -0.6, 0.2), rk=(0.25, -0.75, -0.60), rkFace=(-1, 0, 0.2),
            wrL=(-0.02, 0.26, 0.96), elL=(-1, 0.2, -0.2), fpL=0, look=(-0.3, 0.7, 0.7))
SV_KUPA = D(SV_TOSS, root=(0.02, 0.02, 0.37), lean=(0.02, -0.07, 0.01), twist=72, pelvis=30, wrR=(0.21, -0.21, 0.84), elR=(1, -0.5, 0.3), rk=(-0.2, -0.3, 0.93), rkFace=(-1, 0, 0.2),
            burgu=1., wrL=(-0.05, 0.22, 1.02), elL=(-1, 0.2, 0), fpR=-12, look=(-0.15, 0.45, 1))
SV_DUS = D(SV_KUPA, root=(0.01, 0.04, 0.44), lean=(0.01, -0.03, 0.015), twist=42, pelvis=4, wrR=(0.22, -0.05, 0.88), elR=(1, 0.6, -0.1), rk=(0.22, -0.48, -0.85), rkFace=(-1, -0.5, 0),
           wrL=(-0.12, 0.20, 0.78), elL=(-1, 0, -0.2), fpR=-25, fpL=-18, look=(-0.1, 0.5, 0.95))
SV_HIT = D(SV_DUS, root=(0.0, 0.08, 0.47), lean=(0, 0.06, 0.02), twist=-12, pelvis=-22, wrR=(0.10, 0.28, 1.26), elR=(1, 0.2, 0.3), rk=(0.03, 0.50, 0.87), rkFace=(0.25, 0.85, -0.45),
           wrL=(-0.10, 0.20, 0.62), elL=(-1, -0.4, -0.3), anL=(-0.05, 0.13, 0.065), fpL=-32, anR=(0.13, -0.11, 0.075), fpR=-35, look=(0.05, 0.6, 0.8))
SV_INIS = D(TR, root=(-0.01, 0.20, 0.375), lean=(0, 0.15, -0.02), twist=-48, pelvis=-40, wrR=(-0.20, 0.36, 0.42), elR=(1, 0.5, -0.3), rk=(-0.42, 0.40, -0.81), rkFace=(1, 0.2, 0), burgu=1.,
            wrL=(-0.20, 0.14, 0.50), elL=(-1, -0.5, -0.3), anL=(-0.06, 0.30, 0.05), ftL=(0.1, 1, 0), knL=(0, 1, 0), anR=(0.12, -0.06, 0.20), ftR=(0.3, 0.95, 0), knR=(0.2, 1, 0), fpR=-40,
            look=(0, 1, -0.1))
SV = lambda k: k / 19
serve_flat = sample([(0, SV_SET), (SV(3), SV_ROCK), (SV(6), SV_TOSS), (SV(9), SV_KUPA), (SV(11), SV_DUS), (SV(13), SV_HIT), (SV(16), SV_INIS), (1, TR)], 20, hit=5, hold=3, lead=1)
# kick (ikinci servis): atış başın üstünde ve hafif solda-geride, gövde daha çok yay yapar, raket topa alttan yukarı fırçalar;
# temas düz servisten alçak ve geride, takip sağ yana açılır (düz serviste karşı kalçaya iner). Kupaya kadar pozlar aynı:
# karşılayan servisin türünü atıştan önce okuyamaz.
SK_TOSS = D(SV_TOSS, wrL=(-0.07, 0.17, 0.97), look=(-0.35, 0.5, 0.8))
SK_KUPA = D(SV_KUPA, root=(0.02, 0.01, 0.36), lean=(0.0, -0.10, 0.01), wrL=(-0.09, 0.14, 1.02), look=(-0.2, 0.25, 1))
SK_DUS = D(SV_DUS, lean=(-0.02, -0.06, 0.015), wrR=(0.20, -0.08, 0.86), rk=(0.30, -0.40, -0.87), look=(-0.15, 0.3, 1))
SK_HIT = D(SV_HIT, root=(0.0, 0.05, 0.465), lean=(-0.04, 0.0, 0.02), twist=18, pelvis=-8, wrR=(0.06, 0.12, 1.24), rk=(-0.30, 0.25, 0.92), rkFace=(0.55, 0.80, -0.05),
           look=(-0.05, 0.4, 0.9))
SK_INIS = D(SV_INIS, root=(0.0, 0.16, 0.385), twist=-25, pelvis=-30, wrR=(0.26, 0.30, 0.50), elR=(1, 0.2, -0.3), rk=(0.55, 0.35, -0.75))
serve_kick = sample([(0, SV_SET), (SV(3), SV_ROCK), (SV(6), SK_TOSS), (SV(9), SK_KUPA), (SV(11), SK_DUS), (SV(13), SK_HIT), (SV(16), SK_INIS), (1, TR)], 20, hit=5, hold=3, lead=1)
# servis duruşu (döngü): topu raketin boğazında tutar, ağırlık öne arkaya hafif sallanır
serve_setup = sample([(0, SV_SET), (0.5, _sol_el(D(SV_SET, root=(0.03, -0.015, 0.428), wrR=(0.03, 0.23, 0.55)), .17)), (1, SV_SET)], 6, loop=True)

# ================= SMAÇ (ayakta): servisin kısaltılmışı; sol kol topu işaret eder, yan duruş =================
OH_PREP = D(SV_KUPA, root=(0.02, -0.02, 0.40), anL=(-0.07, 0.12, 0.05), anR=(0.15, -0.14, 0.05), fpR=0)
OH_DUS = D(SV_DUS, root=(0.01, 0.0, 0.43), anL=(-0.07, 0.12, 0.05), anR=(0.15, -0.14, 0.05))
OH_HIT = D(SV_HIT, root=(0.0, 0.03, 0.455), anL=(-0.07, 0.12, 0.05), anR=(0.15, -0.12, 0.05), fpL=-10, fpR=-28)
OH_FOL = D(SV_INIS, root=(0.0, 0.08, 0.39), lean=(0, 0.12, -0.02), anL=(-0.07, 0.12, 0.05), ftL=(0.3, 0.95, 0), anR=(0.13, 0.16, 0.05), fpR=6, ftR=(0.1, 1, 0))
OH = lambda k: k / 11
overhead = sample([(0, TR), (OH(3), OH_PREP), (OH(5), OH_DUS), (OH(7), OH_HIT), (OH(9), OH_FOL), (1, TR)], 12, hit=3, hold=1, lead=1)

# ---- ayak işi ikinci tur (2026-12-10, yasin TestFlight 1: "Hareketler zemine göre değil, kayıyor zeminde") ----
# SporcuView artık evreyi KAT EDİLEN YOLLA sürer (yol / ölçülmüş adım boyu). Tek yana kayma klibi (döngü ~1 m) 5,2 m/s'lik
# yan koşuda 5 döngü/sn isterdi (pırpır) ya da tavanda kayardı; tek öne koşu klibi (döngü ~2,2 m) yavaş yaklaşmada ağır çekim
# dev adımlar atardı. Birdie'deki çözümün tenis üst gövdeli karşılığı: hızlı yan koşuda çapraz adım (leğen gidişe 50° döner,
# göğüs 25°, baş ve raket fileye/topa yarı dönük), yavaş öne yaklaşmada kısa adım (uçuşsuz, iki el raketi tutar).
# SporcuView hıza göre karıştırır; basış fazı 0'da hizalı (dongu once), karışımda bacaklar çaprazlanmaz.
def _kros(sgn):
    ust = D(TR, root=(0, 0, .41), twist=25 * sgn, pelvis=50 * sgn, lean=(sgn * .03, .06, 0), look=(-0.3 * sgn, 1, 0.05))
    yon = ((sgn * 1, 0.75, 0), (sgn * 1, 0.75, 0))
    return dongu(8, (sgn, 0), .72, .42, .5, .08, {'R': (0.0, -0.05), 'L': (0.0, 0.08)}, ust, root=.41, bob=.018, once='R' if sgn > 0 else 'L', kn=yon, ft=yon)
kros_r = _kros(1); kros_l = _kros(-1)
step_fwd = dongu(8, (0, 1), .62, .55, .5, .05, {'R': (0.11, 0.0), 'L': (-0.11, 0.02)}, D(TR, root=(0, 0.02, .41), lean=(0, 0.11, 0)), root=.41, bob=.012, tw=6, pel=5)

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
    for _i, _d in _kareler.items():
        _p = globals()[_ad]; _p[_i] = D(_p[_i], wrR=tuple(a + b for a, b in zip(_p[_i]['wrR'], _d)))

# Pozlar arası raket (2026-12-23): ICTEN yalnız anahtar pozları ölçüyordu; FBX'in ara karelerinde raket servis atışında kasığa ve sağ
# bacağa (Unity turu r210, r217), forehand savurmasında baldıra, uzanmada ve bitişte başa, kick bitişinde ayağa giriyordu. Yol gövdenin
# dışına açılır: {klip: {poz: (bilek farkı, raket yönü farkı)}}. Temas pozları değişmez. Ölçüm: tool/karakter/fbx_icten.py, iki gövdede 0.
_SERVIS = {3: ((.03, 0, 0), (.3, 0, 0)), 4: ((.07, 0, 0), (.55, 0, 0)), 5: ((.08, 0, 0), (.6, 0, 0)), 6: ((.06, 0, 0), (.5, 0, 0)), 7: ((.05, 0, 0), (.35, 0, 0)), 8: ((.03, 0, 0), (.15, 0, 0))}
_KICK = {**_SERVIS, 15: ((-.05, .10, .04), (-.3, .4, 0)), 16: ((-.05, .10, .04), (-.3, .4, 0)), 17: ((-.03, .08, .03), (-.2, .3, 0))}
RAKET_DIS = {
    'serve_flat': _SERVIS, 'serve_kick': _KICK,
    'fh_open': {4: ((.10, 0, 0), (.9, 0, 0)), 5: ((.06, 0, 0), (.5, 0, 0)), 6: ((.12, 0, .02), (.9, 0, 0)), 8: ((.02, .18, 0), (.2, .9, 0))},
    'fh_topspin': {4: ((.07, 0, .02), (.6, 0, 0)), 5: ((.05, 0, .02), (.4, 0, 0)), 6: ((.12, 0, .02), (.9, 0, 0)), 8: ((-.02, .14, 0), (-.2, .8, 0))},
    'fh_stretch': {2: ((.05, 0, -.04), (.3, 0, -.2)), 3: ((.14, .02, -.08), (.9, 0, -.3))},
    'bh2_drive': {8: ((.05, .12, -.02), (.1, .4, 0))},
}
if _ort('BS_OY_TIP') == 'tenisci_kadin':
    RAKET_DIS['fh_open'] = {**RAKET_DIS['fh_open'], 8: ((.06, .20, -.04), (.3, 1.3, -.2))}
    RAKET_DIS['fh_stretch'] = {2: ((.08, -.02, -.06), (.7, 0, -.3)), 3: ((.14, .02, -.12), (.9, 0, -.6))}
for _ad, _k in __import__('json').loads(_ort('RAKET_DENE', '{}')).items(): RAKET_DIS[_ad] = {**RAKET_DIS.get(_ad, {}), **{int(i): d for i, d in _k.items()}}   # deneme
for _ad, _k in RAKET_DIS.items():
    _p = globals()[_ad]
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
    for _i in range(1, len(_p) - 1): _p[_i] = _dirsek(_p[_i])
KOL_DIS = {
    'fh_stretch': {3: dict(wrL=(-.05, .05, 0))}, 'fh_slice': {4: dict(wrL=(-.02, .015, 0))},   # 1,5 cm pay
    'bh1_slice': {8: dict(wrL=(-.20, .06, -.13))}, 'bh_stretch': {6: dict(wrL=(-.38, .05, -.10))},   # sol kol arkadan öne gövdenin dışından
    'bh_volley': {1: dict(wrR=(0, .04, 0), wrL=(.015, .04, -.035)), 3: dict(wrL=(-.05, 0, 0)), 5: dict(wrL=(-.07, 0, 0))},
    'fh_topspin': {9: dict(wrR=(0, .03, -.02)), 10: dict(wrR=(.03, .10, -.08), wrL=(-.09, .02, -.06))},   # bitişten hazıra: kol çenenin önünden
    'serve_flat': {14: dict(wrR=(.03, .05, 0)), 18: dict(wrL=(-.04, .03, 0))},
    'bh2_drive': {1: dict(wrR=(0, .04, 0), wrL=(0, .04, 0)), 2: dict(wrR=(0, .06, 0), wrL=(0, .06, 0)), 3: dict(wrR=(-.03, 0, 0), wrL=(-.03, 0, 0))},   # iki el birlikte: sol kol boynun önünden
}
for _ad, _k in __import__('json').loads(_ort('KOL_DENE', '{}')).items(): KOL_DIS[_ad] = {**KOL_DIS.get(_ad, {}), **{int(i): d for i, d in _k.items()}}   # deneme
for _ad, _k in KOL_DIS.items():
    _p = globals()[_ad]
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
TENIS_KEYS = dict(hazir=[TR, TR_BEKLE, ready_return[0]], durus=[_DUR[t](0) for t in BEKLE_TIP], zp=[_DUR['zipla'](0, .02)], fh=[F_UNIT, F_BACK, F_DROP, F_HIT, F_FOL], ft=[FT_DROP, FT_HIT, FT_FOL], fx=[FX_HIT], fs=[FS_BACK, FS_HIT, FS_FOL],
                  bh=[p for _, p in _iki_el([(0, B_UNIT), (0, B_BACK), (0, B_DROP), (0, B_HIT), (0, B_FOL)])], sl=[SL_BACK, SL_HIT, SL_FOL], bx=[BX_HIT],
                  vf=[VF_PREP, VF_HIT], vb=[VB_PREP, VB_HIT], sv=[SV_SET, SV_ROCK, SV_TOSS, SV_KUPA, SV_DUS, SV_HIT, SV_INIS], oh=[OH_PREP, OH_HIT, OH_FOL], sk=[SK_KUPA, SK_DUS, SK_HIT, SK_INIS],
                  kr=[kros_r[0], kros_r[3]], kl=[kros_l[0], kros_l[3]], sf=[step_fwd[0], step_fwd[3]], vt=[VT, VT_NEFES], sv0=[SV_SET])
