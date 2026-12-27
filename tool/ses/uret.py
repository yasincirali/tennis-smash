#!/usr/bin/env python3
# Oyun sesleri (2026-12-26, yasin: "oyundaki sesleri profesyonel şekilde kullanmalıyız", "Sen üretme, kaliteli ücretsiz kaynaklardan bul"):
# açık lisanslı gerçek kayıtlardan Assets/Resources/ses/ altındaki klipleri keser. Kodla üretilen ses, yankı ya da gürültü katmanı YOK;
# yapılan tek iş kesme, süzme (alt ve üst dengesi), perde, düzey ve yumuşak giriş/çıkış. Kaynak kayıtlar depoda durmaz (README.md).
#   python3 tool/ses/indir.py <klasör>   (Freesound önizlemeleri + iki git deposu), sonra:  python3 tool/ses/uret.py <klasör> [küme ...]
# Gerekenler: numpy, scipy, soundfile.
# Adlandırma: <küme>_<n>.wav (kısa) ya da .ogg (uzun ve döngü). Oyun kümeyi bankadan okur, aynı klip art arda gelmez (Game/Ses.cs).
# Düzey: kümedeki bütün klipler aynı algılanan güçte (K süzgeci, 50 ms pencerenin en yükseği), tepe en çok -1 dBFS. Oyundaki denge kodda.
import glob, math, os, sys
import numpy as np, soundfile as sf
from scipy.signal import butter, sosfilt, sosfiltfilt, resample_poly, lfilter

SR = 48000
KAYNAK = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else ''
SECIM = set(sys.argv[2:])
CIKIS = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'unity', 'TennisSmash', 'Assets', 'Resources', 'ses')
OCU = 'Meta-open-sound/corpora/oculus-audio-pack/ogg/'
VIB, MAR = 'VCSL/Idiophones/Struck Idiophones/Vibraphone/', 'VCSL/Idiophones/Struck Idiophones/Marimba/'

# ---------- temel araçlar ----------
def oku(yol, stereo=False):
    x, r = sf.read(os.path.join(KAYNAK, yol), always_2d=True)
    if not stereo: x = x.mean(1, keepdims=True)
    if r != SR: g = math.gcd(r, SR); x = resample_poly(x, SR // g, r // g, axis=0)
    return x if stereo else x[:, 0]
def db(v): return 10 ** (v / 20)
def suz(x, tip, f, n=2): return sosfilt(butter(n, f, tip, fs=SR, output='sos'), x, axis=0)
def raf(x, f, kazanc, yuksek):   # raf süzgeci: f'nin üstünü ya da altını kazanc dB oynatır (faz kaydırmadan)
    y = sosfiltfilt(butter(1, f, 'highpass' if yuksek else 'lowpass', fs=SR, output='sos'), x, axis=0)
    return x + y * (db(kazanc) - 1)
def perde(x, yarim):   # yarım ses; süre de değişir (gerçek raket ve top gibi: küçük olan tiz ve kısa)
    if abs(yarim) < 1e-6: return x
    k = 2 ** (yarim / 12); n = int(len(x) / k); return np.interp(np.arange(n) * k, np.arange(len(x)), x)
def son(x, ms, us=1.0):   # sonu yumuşat
    n = min(len(x), int(SR * ms / 1000)); x = x.copy(); r = np.linspace(1, 0, n) ** us
    x[-n:] *= r if x.ndim == 1 else r[:, None]; return x
def bas(x, ms):
    n = min(len(x), int(SR * ms / 1000)); x = x.copy(); r = np.linspace(0, 1, n); x[:n] *= r if x.ndim == 1 else r[:, None]; return x
def sonum(x, tut_ms, tau_ms):   # tut_ms sonra üstel sönüm: açık havadaki kuyruğu ve kayıt gürültüsünü kapatır
    t = np.arange(len(x)) / SR * 1000; return x * np.where(t < tut_ms, 1, np.exp(-(t - tut_ms) / tau_ms))
def boy(x, ms): n = int(SR * ms / 1000); return x[:n] if len(x) >= n else np.pad(x, (0, n - len(x)))
def topla(*parca):   # (ses, dB, gecikme ms)
    n = max(len(p[0]) + int(SR * p[2] / 1000) for p in parca); y = np.zeros(n)
    for s, g, d in parca: a = int(SR * d / 1000); y[a:a + len(s)] += s * db(g)
    return y
def tepe(x): return np.abs(x).max() + 1e-12
def bir(x): return x / tepe(x)
def k_suz(x):   # ITU-R BS.1770 K ağırlığı (48 kHz)
    b1, a1 = [1.53512485958697, -2.69169618940638, 1.19839281085285], [1, -1.69065929318241, 0.73248077421585]
    b2, a2 = [1, -2, 1], [1, -1.99004745483398, 0.99007225036621]
    return lfilter(b2, a2, lfilter(b1, a1, x, axis=0), axis=0)
def guc(x, ms=50):   # algılanan güç: K ağırlıklı en yüksek pencere (dB)
    y = k_suz(np.atleast_2d(x.T).T); e = (y ** 2).mean(1); n = max(1, int(SR * ms / 1000)); c = np.cumsum(np.pad(e, (n, n)))
    return 10 * math.log10(((c[n:] - c[:-n]) / n).max() + 1e-12)
def yumusak(x, esik=.7):   # yumuşak sınırlayıcı: tepeleri bükerek indirir, kırpmaz
    a = np.abs(x); return np.where(a > esik, np.sign(x) * (esik + (1 - esik) * np.tanh((a - esik) / (1 - esik))), x)
def sik(x, hedef, pencere, en=6.0):
    # Hedef güce getirir. Darbe sesinin tepesi çok kısa, gücü azdır: tepe .45'in üstünde yumuşak bükülerek (doyum) güç kazanılır, kuyruk
    # öne çıkar; telefon hoparlöründe vuruş böyle dolu duyulur. Büküm en çok `en` dB, kırpma yok.
    x = x / tepe(x) * .89; ek = 0.0
    if guc(x, pencere) >= hedef: return x * db(hedef - guc(x, pencere))
    y = x
    while guc(y, pencere) < hedef and ek < en: ek += .5; y = yumusak(x * db(ek), .45) ; y = y / tepe(y) * .89
    return y * db(min(0, hedef - guc(y, pencere)))

# ---------- yazma ----------
yazilan = {}
def yaz(ad, klipler, hedef, ogg=False, pencere=50):
    if SECIM and ad not in SECIM: return
    os.makedirs(CIKIS, exist_ok=True)
    for f in glob.glob(os.path.join(CIKIS, ad + '_[0-9]*.*')): os.remove(f)
    for i, x in enumerate(klipler):
        x = sik(x, hedef, pencere)
        x = x / max(1, tepe(x) / .89); f = os.path.join(CIKIS, '%s_%d.%s' % (ad, i + 1, 'ogg' if ogg else 'wav'))
        if ogg: OGG(f, x)
        else: sf.write(f, x, SR, subtype='PCM_16')
        yazilan[os.path.basename(f)] = (guc(x, pencere), 20 * math.log10(tepe(x)), len(x) / SR)
def OGG(f, x, kalite=.45):
    with sf.SoundFile(f, 'w', SR, 1 if x.ndim == 1 else x.shape[1], format='OGG', subtype='VORBIS', compression_level=1 - kalite) as s:
        for a in range(0, len(x), 65536): s.write(x[a:a + 65536])

# ---------- Freesound kayıtları ----------
FS = {}
def fs(no, stereo=False):   # fs/<numara>.ogg
    if (no, stereo) not in FS: FS[no, stereo] = oku('fs/%d.ogg' % no, stereo)
    return FS[no, stereo]
def kes(no, t, ms, alt=90, once=2.0, cikis=None):
    # t yakınındaki teması bulur, temasın ilk anına hizalar (vuruştan önceki savurma havası kesilir: ses topla aynı anda duyulur).
    x = fs(no); a = int((t - .03) * SR); h = suz(x[max(0, a - 2400):a + int((ms + 90) / 1000 * SR)], 'highpass', 500); k = min(a, 2400); p = k + int(np.abs(h[k:k + int(.07 * SR)]).argmax())
    e = np.abs(h[max(0, p - 384):p + 1]); b = max(0, a - 2400) + max(0, p - 384) + int(np.argmax(e > .18 * e.max())); o = int(once * SR / 1000)
    y = suz(x[max(0, b - o - 4800):b + int(ms / 1000 * SR)], 'highpass', alt)[min(b - o, 4800) if b > o else 0:]
    return bir(son(bas(y, once), cikis or ms * .6, 1.4))
def parca(no, t0, t1, alt=90, gir=8, cik=60, stereo=False): return son(bas(suz(fs(no, stereo)[int(t0 * SR):int(t1 * SR)], 'highpass', alt), gir), cik)
def ton(x, govde, parlak): return raf(raf(x, 250, govde, False), 1600, parlak, True)   # telefon hoparlörü 350 Hz altını veremez: gövde kısılır, üst açılır

def vuruslar():
    # jamesdrake89'un kort kaydı (48 kHz / 24 bit): servis, forehand ve slice ayrı ayrı çekilmiş; rasskot rakete vuran top.
    v = lambda no, ts, ms, gv, pr, y=0: [ton(perde(kes(no, t, ms), y), gv, pr) for t in ts]
    yaz('servis', v(662264, (.07, 1.80, 3.71, 6.00, 8.48, 11.66, 14.30), 330, -1, 4), -9.5)
    yaz('vurus_smac', v(662266, (.11, 1.07, 5.75, 7.68, 10.93, 14.04), 170, 0, 4), -9)
    yaz('vurus_topspin', v(662263, (.13, .68, 1.34, 1.99, 2.79, 3.39), 200, -2, 4), -10.5)
    yaz('vurus_sert', v(662265, (.92, 1.69, 2.61, 3.08, 3.66, 4.54), 230, -1, 5), -9.5)
    yaz('vurus_slice', v(662269, (.24, 1.59, 2.70, 4.04), 260, -3, 3) + v(662270, (1.97, 2.71), 260, -3, 3), -11.5)
    yaz('vurus_lob', v(662268, (.17, 1.40, 2.47, 3.28, 3.97), 240, -1, 0), -12.5)
    # Vole: başka yerde kullanılmayan slice temasları (aynı kıta tutuşu, kısa vuruş); iki yarım ses tiz ve 150 ms. Eski kaynağı (379335) kendi çekimi olduğu belli olmadığı için çıktı.
    yaz('vurus_vole', v(662270, (3.80, 4.53, 5.26), 150, -4, 4, 2) + v(662268, (5.01,), 150, -5, 4, 2), -11)
    yaz('vurus_drop', [suz(x, 'lowpass', 3500) for x in v(245428, (13.29, 19.35, 24.46, 32.44, 39.95), 150, 0, -2)], -14.5)   # rasskot: aynı kayıtta elle tutma sesleri de var, yalnız rakete değenler alındı
    yaz('vurus_guvenli', v(245428, (5.37, 10.62, 16.52, 22.39, 30.68), 210, -1, 3), -11.5)
    # Uzak taraf: gerçekten uzaktan ve açık havada çekilmiş vuruşlar (jacklilley: profesyonel oyuncu; drewhalasz: Sennheiser 416).
    yaz('uzak_sert', v(338122, (4.05, 7.86, 11.74), 420, -2, 2), -11.5)
    yaz('uzak_servis', v(338122, (4.05, 7.86, 11.74), 460, 0, 1, -.6), -11)
    yaz('uzak_vurus', v(379996, (21.03, 33.09, 59.59, 66.32, 71.22, 74.70), 210, -2, 2), -12.5)
    yaz('uzak_yumusak', v(379996, (.45, 5.66, 7.71, 9.29), 200, -2, 0), -15.5)

def cerceve():   # raket çerçevesine değen top (GH0STY_XD): madeni tınısı olan temaslar
    yaz('cerceve', [kes(594449, t, 150, 400) for t in (5.20, 23.93, 28.93, 1.95)], -15)

# ---------- top yerde ----------
def sekme():
    ts = (2.38, 3.06, 3.56, 3.94, 4.23)
    yaz('sekme_sert', [ton(kes(394355, t, 130), -3, 5) for t in ts], -12.5)   # Negraovictor: sert zeminde seken tenis topu
    yaz('sekme_cim', [ton(kes(662258, t, 150, 80), -1, 3) for t in (5.01, 8.87, 11.98, 15.14, 25.52, 31.28)], -14.5)   # jamesdrake89: çimde seken tenis topu
    # Toprak: temiz bir toprak kort sekmesi kaydı bulunamadı; gerçek top sekmesinin altına aynı anda gerçek toprak sürtünmesi (worthahep88) konur.
    def kum(t):   # sürtünmenin en dolu anı topla aynı anda gelsin
        x = suz(fs(319209)[int(t * SR):int((t + .3) * SR)], 'highpass', 300); p = int(np.convolve(np.abs(x), np.ones(480), 'same')[:int(.2 * SR)].argmax()); return son(bas(sonum(boy(x[max(0, p - 240):], 150), 15, 45), 3), 80)
    yaz('sekme_toprak', [son(boy(topla((ton(perde(kes(662258, t, 150, 80), -1.5), 0, 2), 0, 0), (bir(kum(k)), -8, 1)), 170), 60) for t, k in ((6.67, 3.30), (10.42, 4.10), (13.54, 9.06), (16.75, 6.95), (36.08, 4.55))], -13)
    # File ve bant: tenis kortunda fileye vurulan top (amsaenz03). Bant ayrı kaydedilmemiş: aynı çarpmanın tiz ve kısa hâli.
    yaz('file', [ton(kes(788265, t, 260), -1, 2) for t in (.66, 2.02, 3.56)], -13.5)
    yaz('bant', [ton(perde(kes(788265, t, 170), 4), -4, 5) for t in (.66, 2.02, 3.56)], -14)

# ---------- oyuncu ----------
def oyuncu():
    ad = lambda no, ts, ms, alt=130: [kes(no, t, ms, alt, 3) for t in ts]
    yaz('ayak_sert', ad(170505, (.97, 1.73, 2.53, 4.50, 6.07, 8.41), 190), -19)          # SpliceSound: spor ayakkabıyla koşu
    yaz('inis_sert', ad(170505, (2.91, 6.46, 8.82), 240, 100), -16)
    yaz('ayak_toprak', ad(264469, (7.46, 8.09, 9.14, 6.34, 5.19, 3.51), 210), -20)        # aglinder: toprakta koşu
    yaz('inis_toprak', ad(264469, (8.62, 9.67, 5.76), 260, 100), -17)
    yaz('ayak_cim', ad(800337, (.44, 1.48, 2.53, 3.65, 4.25, 4.81), 230), -21.5)          # FoleyMakers: çimde spor ayakkabı
    yaz('inis_cim', ad(800337, (.44, 1.48), 280, 100), -18.5)
    yaz('kayma_toprak', [parca(319209, a, b, 250, 15, 160) for a, b in ((3.20, 3.56), (4.02, 4.36), (8.94, 9.36), (6.84, 7.22))], -21)
    yaz('kayma_sert', [suz(parca(88502, a, b, 400, 6, 60), 'lowpass', 9000) for a, b in ((2.10, 2.34), (3.40, 3.60), (5.76, 5.96), (8.64, 8.86))], -26)   # shakaharu: lastik taban gıcırtısı
    yaz('savurma', [ton(parca(662267, t - .05, t + .12, 200, 18, 70), -3, 2) for t in (1.97, 7.25, 9.13, 10.97, 12.73, 14.50)], -19)   # jamesdrake89: raketle boş savurma

def soluklar():
    for kim, ad, dosya in (('Male', 'erkek', None), ('Female', 'kadin', None)):
        x = suz(oku(OCU + 'HMNBrth_%sBreathing_OS_01.ogg' % kim), 'highpass', 200); n = int(.03 * SR); e = np.sqrt(np.convolve(x ** 2, np.ones(n) / n, 'same')); es = .22 * np.percentile(e, 98); ac = e > es
        d = np.flatnonzero(np.diff(np.r_[0, ac.astype(int), 0])); par = [(a, b) for a, b in zip(d[::2], d[1::2]) if .15 * SR < b - a < 2.5 * SR]
        def ce(a, b, ms): s = x[max(0, a - 600):b + 600]; k = len(s) / (SR * ms / 1000); s = s if k <= 1 else s[:int(SR * ms / 1000)]; return son(bas(s, 40), 120)
        def cen(p): S = np.abs(np.fft.rfft(x[p[0]:p[1]])) ** 2; F = np.fft.rfftfreq(p[1] - p[0], 1 / SR); return (F * S).sum() / S.sum()
        c = [cen(p) for p in par]; print('soluk', kim, [(round(a / SR, 2), round(b / SR, 2), int(q)) for (a, b), q in zip(par, c)])
        tek, cift = par[::2], par[1::2]; ct, cc = np.mean(c[::2]), np.mean(c[1::2]) if cift else 0
        al, ver = (tek, cift) if ct > cc else (cift, tek)   # alış daha tiz
        yaz('soluk_al_' + ad, [ce(a, b, 420) for a, b in al[:3]], -21); yaz('soluk_ver_' + ad, [ce(a, b, 520) for a, b in ver[:3]], -20)

# ---------- tribün: konser salonunda yükleyenin kendi çektiği alkışlar (Sandermotions, Jormarp), konser öncesi salon uğultusu (klankbeeld) ----------
# 2026-12-27'ye kadar orta ve büyük alkış ile mırıltı bir ATP maçının yayın miksindendi (114052); yükleyenin yayın sesini verme hakkı belirsizdi, çıktı.
def seyirci():
    def al(no, a, sn, gir, cik, alt=160, ust=None): x = parca(no, a, a + sn, alt, gir, cik, True); x = x if x.shape[1] == 2 else np.repeat(x, 2, 1); return suz(x, 'lowpass', ust) if ust else x
    yaz('alkis_kibar', [al(462362, 0, 2.6, 30, 1500), al(333387, .1, 2.6, 40, 1600), al(333387, 2.6, 2.6, 60, 1600), al(462362, 1.6, 2.6, 60, 1500)], -19, True, 400)
    yaz('alkis_orta', [al(277019, .9, 3.6, 120, 1700, ust=15000), al(277021, .9, 3.8, 120, 1800, ust=15000), al(324594, 26, 3.8, 150, 1900, ust=15000)], -19, True, 400)
    yaz('alkis_buyuk', [al(277022, .7, 5.9, 150, 2600, ust=15000), al(324594, 12.4, 4.7, 120, 2200, ust=15000)], -19, True, 400)
    yaz('cosku', [al(654085, .9, 3.6, 60, 2000), al(654085, 2.2, 3.4, 120, 2000), al(654083, 1.0, 3.4, 60, 2000)], -18.5, True, 400)   # Dan_AudioFile: tribünden tezahürat
    dongu('ugultu', dik(suz(suz(fs(654083, True)[int(2.9 * SR):int(9.9 * SR)], 'highpass', 160), 'lowpass', 5000), 1.2), -20)
    dongu('mirilti', dik(suz(suz(fs(171462, True)[int(5 * SR):int(18.2 * SR)], 'highpass', 150), 'lowpass', 7000), 1.2), -26)

def dongu(ad, x, hedef):
    if SECIM and ad not in SECIM: return
    # Döngüler K ağırlıklı ortalama güce getirilir (kısa seslerdeki en yüksek pencere değil).
    o = 10 * math.log10((k_suz(x) ** 2).mean() + 1e-12); x = x * db(hedef - o); x = x / max(1, tepe(x) / .89); f = os.path.join(CIKIS, ad + '.ogg'); os.makedirs(CIKIS, exist_ok=True); OGG(f, x, .3)
    yazilan[ad + '.ogg'] = (hedef, 20 * math.log10(tepe(x)), len(x) / SR)
def dik(x, g_sn): g = int(g_sn * SR); r = np.sqrt(np.linspace(0, 1, g))[:, None]; y = x[:-g].copy(); y[:g] = y[:g] * r + x[-g:] * r[::-1]; return y   # sonu başa eşit güçlü çapraz geçer

def ortam():
    f = oku(OCU + 'AMBForst_Forest_LOOP_01.ogg', True); dongu('ortam_gunduz', dik(suz(f[:int(31 * SR)], 'highpass', 220), 1.), -34)
    g = oku(OCU + 'AMBForst_Night_LOOP_01.ogg', True); g = suz(suz(g[:int(21 * SR)], 'highpass', 200), 'lowpass', 5200); dongu('ortam_gece', dik(g, 1.), -38)
    s = oku(OCU + 'MACHHvac_HVAC_LOOP_01.ogg', True); s = s if s.shape[1] == 2 else np.repeat(s, 2, 1); dongu('ortam_salon', dik(suz(s[:int(13 * SR)], 'lowpass', 1800), 1.), -35)

# ---------- menü, skor ve ödül ----------
# Maç, set, kayıp ve ödül: hazır bestelenmiş kayıtlar (LittleRobotSoundFactory). Kısa işaretler: gerçek vibrafon ve marimbadan tek vuruş (VCSL).
NOTA = {'C': 0, 'C#': 1, 'D': 2, 'D#': 3, 'E': 4, 'F': 5, 'F#': 6, 'G': 7, 'G#': 8, 'A': 9, 'A#': 10, 'B': 11}
def no(s): return NOTA[s[:-1]] + 12 * int(s[-1])
def cal(alet, nota, ms, tau=None):
    if alet == 'mar': d = {n: MAR + 'Marimba_hit_Outrigger_%s_med_01.wav' % n for n in ('C2', 'G2', 'B2', 'F3', 'C4', 'G4', 'B4', 'F5', 'C6')}; kay = 0
    else: s = 'soft' if alet == 'vib' else 'hard'; d = {n: VIB + ('Soft Mallets/Vibes_soft_%s_v2_rr1_Main.wav' if s == 'soft' else 'Hard Mallets/Vibes_hard_%s_v2_rr1_Main.wav') % n for n in ('F2', 'A2', 'C3', 'E3', 'G3', 'B3', 'D4', 'F4', 'A4', 'C5', 'E5')}
    d = {k: v for k, v in d.items() if os.path.exists(os.path.join(KAYNAK, v))}
    y = min(d, key=lambda k: abs(no(k) - no(nota))); x = oku(d[y]); a = np.abs(x); x = x[max(0, int(np.argmax(a > .06 * a.max())) - 48):][:int(SR * (ms / 1000 + .5) * 2 ** ((no(nota) - no(y)) / 12)) + 9]
    x = boy(perde(x, no(nota) - no(y)), ms); return bir(son(sonum(bas(x, .5), 30, tau or ms / 3), min(160, ms * .5), 1.5))
def skor():
    fsb = lambda no, a, b, cik: bir(parca(no, a, b, 60, 1, cik, True))
    yaz('t_mac', [fsb(270402, 0, 7.6, 1500)], -18, True, 400); yaz('t_set', [fsb(270404, 0, 2.6, 1200)], -17, True, 400)
    yaz('t_mac_kayip', [fsb(270403, .7, 5.0, 1200)], -21, True, 400); yaz('t_satin', [fsb(270405, 0, .3, 40)], -17)
    for k, (alet, nota, ms, h) in dict(tik=('mar', 'D6', 90, -23), mukemmel=('vibs', 'E6', 600, -22), super=('mar', 'A2', 500, -16), kazan=('vib', 'D5', 650, -20), kaybet=('mar', 'F#4', 480, -22),
        oyun=('vib', 'A5', 1000, -18), hata=('mar', 'C#4', 340, -19), disari=('mar', 'E4', 380, -19), let=('vib', 'B4', 480, -20), ace=('vibs', 'D6', 900, -17)).items(): yaz('t_' + k, [cal(alet, nota, ms)], h)

if __name__ == '__main__':
    for f in (vuruslar, cerceve, sekme, oyuncu, soluklar, seyirci, ortam, skor): f()
    top = 0
    for k, (g, p, s) in sorted(yazilan.items()): b = os.path.getsize(os.path.join(CIKIS, k)); top += b; print('%-22s güç %6.1f  tepe %5.1f dBFS  %5.2f sn  %6d B' % (k, g, p, s, b))
    print('toplam %d klip, %.2f MB' % (len(yazilan), top / 1e6))
