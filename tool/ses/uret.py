#!/usr/bin/env python3
# Oyun sesleri (2026-12-26, yasin: "oyundaki sesleri profesyonel şekilde kullanmalıyız"): açık lisanslı gerçek kayıtlardan
# Assets/Resources/ses/ altındaki klipleri üretir. Kaynak klipler depoda durmaz; adresleri ve lisansları Resources/ses/LISANSLAR.md.
#   git clone --filter=blob:none kaynakları bir klasöre al, sonra:  python3 tool/ses/uret.py <kaynak klasörü> [küme ...]
# Gerekenler: numpy, scipy, soundfile, ffmpeg (servis videolarının sesi). Rastgelelik sabit tohumlu: aynı kaynak aynı klibi verir.
# Adlandırma: <küme>_<n>.wav (kısa) ya da .ogg (uzun ve döngü). Oyun kümeyi bankadan okur, aynı klip art arda gelmez (Game/SesBanka.cs).
# Düzey: kümedeki bütün klipler aynı algılanan güçte (K süzgeci, 50 ms pencerenin en yükseği), tepe en çok -1 dBFS. Oyundaki denge kodda.
import glob, math, os, subprocess, sys, tempfile
import numpy as np, soundfile as sf
from scipy.ndimage import uniform_filter
from scipy.signal import butter, sosfilt, sosfiltfilt, resample_poly, fftconvolve, stft, istft, lfilter

SR = 48000
KAYNAK = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else ''
SECIM = set(sys.argv[2:])
CIKIS = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'unity', 'TennisSmash', 'Assets', 'Resources', 'ses')
ESC, OCU = 'ESC-50/audio/', 'Meta-open-sound/corpora/oculus-audio-pack/ogg/'
VIB, MAR = 'VCSL/Idiophones/Struck Idiophones/Vibraphone/', 'VCSL/Idiophones/Struck Idiophones/Marimba/'
rng = np.random.default_rng(26)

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
def temizle(x, gurultu, kat=1.6, taban=.14):   # gürültü kapısı (tayfta): gürültü örneğinin altında kalan dilimler kısılır
    _, _, N = stft(gurultu, SR, nperseg=512, noverlap=384); n = np.sqrt((np.abs(N) ** 2).mean(1))[:, None]
    _, _, X = stft(x, SR, nperseg=512, noverlap=384); g = np.clip(1 - (kat * n / (np.abs(X) + 1e-9)) ** 2, taban, 1)
    g = uniform_filter(g, (5, 3))   # komşu dilimlerle yumuşar: noktalı artık ses kalmasın
    _, y = istft(X * g, SR, nperseg=512, noverlap=384); return boy(y, len(x) / SR * 1000)
def firca(n_ms, f1, f2, cikis_ms, sonum_ms):   # tel fırçası: bantlı gürültü (kayıtlarda ayrı duran fırça sesi yok, bu katman sentez)
    n = int(SR * n_ms / 1000); x = suz(rng.standard_normal(n), 'bandpass', [f1, f2], 3); t = np.arange(n) / SR * 1000
    return bir(x * (1 - np.exp(-t / cikis_ms)) * np.exp(-t / sonum_ms))
def oda(sure, tau, lpf, erken):   # yankı tepkisi: erken yansımalar (ms, dB) + sönen süzülmüş gürültü
    n = int(SR * sure); h = suz(rng.standard_normal(n), 'lowpass', lpf) * np.exp(-np.arange(n) / SR / tau); h /= np.sqrt((h ** 2).sum()); h[:int(.012 * SR)] *= np.linspace(0, 1, int(.012 * SR))
    for ms, g in erken: h[int(SR * ms / 1000)] += db(g)
    return suz(h, 'lowpass', lpf * 1.4)   # yansımalar da havadan ve duvardan geçer: tizi azalır
def yankila(x, h, oran_db): y = fftconvolve(x, h); return topla((x, 0, 0), (y, oran_db, 0))

def sik(x, hedef, pencere, en=8.0):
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

# ---------- gerçek servis kayıtları ----------
SERVIS = {}
def servis(ad):   # 'good5' → (ses, temas örneği)
    if ad not in SERVIS:
        kl = 'good' if ad.startswith('good') else 'bad'
        f = [g for g in sorted(glob.glob(os.path.join(KAYNAK, 'TennisServeSound/video_data/serve', kl, '*.mp4'))) if os.path.basename(g).split(' ')[0] == ad][-1]
        with tempfile.TemporaryDirectory() as d:
            w = os.path.join(d, 'a.wav'); subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', f, '-vn', '-ac', '1', '-ar', str(SR), w], check=True); x, _ = sf.read(w)
        p = int(np.abs(x).argmax()); e = np.abs(x[p - 480:p + 1]); SERVIS[ad] = (x, p - 480 + int(np.argmax(e > .08 * abs(x[p]))))
    return SERVIS[ad]
def temas(ad, ms=260, once=1.0):
    x, i = servis(ad); a = i - int(SR * once / 1000); y = suz(x[a:a + int(SR * ms / 1000)], 'highpass', 70); return bir(bas(y, .5))
def an(ad, t, ms, once=4, kat=1.6):   # kayıtta başka bir an (file, sekme): gürültüden arındırılır, en dik yükselişe hizalanır
    x, _ = servis(ad); a = int(t * SR); y = x[a - int(.25 * SR):a + int(SR * (ms + 60) / 1000)]; g = np.concatenate([y[:int(.16 * SR)]] * 2)
    y = temizle(y, g, kat); b = int(.2 * SR) + int(np.abs(y[int(.2 * SR):int(.32 * SR)]).argmax()); e = np.abs(y[b - 480:b + 1]); b = b - 480 + int(np.argmax(e > .1 * e.max()))
    return bir(bas(suz(y[b - int(SR * once / 4000):b + int(SR * ms / 1000)], 'highpass', 90), .5))
TEL = {}
def tel(i, ms=140):   # gerçek raket teline tık (get-tension, tenis raketi): saf tel tınısı
    if not TEL:
        fs = [f for f in sorted(glob.glob(os.path.join(KAYNAK, 'get-tension/tmp/*/*_T_*.wav')))]; k = 0
        for f in fs:
            x = oku(os.path.relpath(f, KAYNAK)); a = np.abs(x); q = int(a[:int(1.2 * SR)].argmax()); e = a[max(0, q - 480):q + 1]
            if q < 480 or len(x) < q + SR // 4: continue
            TEL[k] = x[q - 480 + int(np.argmax(e > .1 * e.max())):][:SR // 4]; k += 1
    return bir(bas(sonum(boy(TEL[i % len(TEL)], ms), 20, 45), .3))

def vur(ad, ys=0., govde=0., parlak=0., tut=25, tau=45, ms=200, fren=None, telk=None, lpf=None):
    x = perde(temas(ad, ms + 60), ys); x = raf(x, 320, govde, False); x = raf(x, 1300, parlak, True)
    if lpf: x = suz(x, 'lowpass', lpf)
    x = bir(sonum(boy(x, ms), tut, tau)); p = [(x, 0, 0)]
    if fren: p.append((firca(ms, *fren[1:]), fren[0], 1.5))
    if telk: p.append((perde(tel(telk[0]), telk[2] if len(telk) > 2 else 0), telk[1], 0))
    return son(boy(topla(*p), ms), 12)

def vuruslar():
    # Yardım: telefon hoparlörü ~350 Hz altını veremez; hepsi 1,3 kHz üstünde 3–7 dB parlatılır, gövde kulaklıkta kalır.
    yaz('vurus_guvenli', [vur(a, 0, -2, 4, 22, 40, 170) for a in ('good10', 'good11', 'bad10', 'good13')], -10.5)
    yaz('vurus_topspin', [vur(a, y, -3, 4, 20, 38, 190, (-20, 2400, 6400, 7, 38)) for a, y in (('good6', .5), ('good7', 0), ('bad9', .3), ('bad15', 0), ('bad16', -.4))], -10.5)
    yaz('vurus_sert', [vur(a, y, -2, 7, 16, 34, 180, None, (i, -13)) for i, (a, y) in enumerate((('bad6', .8), ('bad1', .6), ('bad3', .8), ('good5', 1), ('good12', .6)))], -9)
    yaz('vurus_slice', [vur(a, y, -5, 1, 12, 26, 260, (-18, 1700, 5200, 10, 75)) for a, y in (('good3', -2), ('bad5', -1.6), ('bad13', -2.2), ('bad14', -1.8))], -11.5)
    yaz('vurus_drop', [vur(a, -1, -4, -4, 8, 20, 130, None, (i + 4, -5, -1), 1500) for i, a in enumerate(('good1', 'good8', 'bad7', 'good4'))], -14.5)
    yaz('vurus_lob', [vur(a, y, -2, 0, 20, 40, 190, (-24, 1600, 4400, 9, 45), None, 3600) for a, y in (('good2', -2.5), ('good12', -3), ('bad8', -2.6), ('bad12', -3.2))], -12.5)
    yaz('vurus_vole', [vur(a, y, -4, 5, 9, 16, 110, None, (i + 8, -9, 1)) for i, (a, y) in enumerate((('good9', 2), ('bad2', 1.6), ('good4', 2.2), ('bad11', 1.8)))], -10.5)
    acik = oda(.5, .10, 2600, [(21, -13), (34, -17), (58, -20)])
    yaz('vurus_smac', [son(boy(yankila(vur(a, y, 3, 7, 26, 60, 260, None, (i, -12)), acik, -13), 420), 60) for i, (a, y) in enumerate((('bad6', -.8), ('good8', -.4), ('bad12', -1), ('good5', -.6)))], -8.5)
    yaz('servis', [son(boy(yankila(vur(a, y, -1, 5, 30, 60, 300), acik, -16), 420), 60) for a, y in (('good2', 0), ('good5', .3), ('good9', 0), ('good13', -.2), ('bad1', .2), ('good6', 0))], -9)
    # Uzak taraf (rakip, ~24 m): aynı gerçek vuruşlar hava ve kort süzgecinden; tizi azalır, ilk yansımalar ve kuyruk öne çıkar.
    uzak = oda(.45, .085, 2400, [(17, -7), (29, -11), (47, -14), (71, -18)])
    def uz(a, y, lpf, par, ms=230): return son(boy(yankila(suz(suz(vur(a, y, -4, par, 24, 45, 200), 'lowpass', lpf, 1), 'highpass', 180), uzak, -6), ms + 90), 70)
    yaz('uzak_sert', [uz(a, y, 4200, 5) for a, y in (('bad6', .5), ('good5', .7), ('bad3', .4), ('good12', .4))], -11.5)
    yaz('uzak_vurus', [uz(a, y, 3300, 2) for a, y in (('good7', 0), ('good10', -.3), ('bad16', .2), ('bad15', -.5), ('good11', .3))], -12.5)
    yaz('uzak_yumusak', [uz(a, y, 2200, -2, 170) for a, y in (('good1', -1.5), ('bad7', -1), ('good4', -2))], -15.5)
    yaz('uzak_servis', [uz(a, y, 3800, 4, 280) for a, y in (('good2', 0), ('good13', 0), ('bad1', .2), ('good9', -.3))], -11)

def cerceve():
    # Temiz oturmayan vuruşun üstüne binen çerçeve teması: hafif tahta darbesi (Kenney Impact Sounds), telsiz ve kısa.
    p = 'free-sfx-library/sounds/lavender-cc0-sounds/kenney_impactsounds/Audio/impactWood_light_00%d.ogg'; k = []
    for i in range(4): x = oku(p % i); a = np.abs(x); k.append(son(sonum(boy(suz(perde(x[max(0, int(np.argmax(a > .15 * a.max())) - 24):], 3), 'highpass', 350), 90), 8, 16), 20))
    yaz('cerceve', [bir(x) for x in k], -15)

# ---------- top yerde ----------

def sekme():
    # Gerçek tenis topu sekmesi (servisin indiği an, telefondan ~18 m uzakta; gürültüsü alındı) + yakın top sekmesi (656112) = yakın sekme.
    uz = [an('bad13', 3.60, 110), an('good9', 3.79, 110)]; yk = bir(bas(oku('MinimumTennis/Assets/Sound Effects/CC BY 4.0 DEED/Bound Sound/bound.wav'), .3))
    lastik = []
    for f, t in (('1', .785), ('2', .225), ('3', .14), ('3', .26)):
        x = oku('free-sfx-library/sounds/lavender-cc0-sounds/BB_Retail Therapy Sample Pack/Bouncy Ball %s.wav' % f); a = int((t - .02) * SR); p = a + int(np.abs(x[a:a + int(.06 * SR)]).argmax())
        lastik.append(bir(bas(x[p - 60:p + int(.07 * SR)], .5)))
    def kat(i, ys, par, lpf, kuy):
        a = sonum(perde(uz[i % 2], ys), 14, kuy); b = sonum(perde(yk, ys - 1 + (i % 3) * .5), 8, kuy * .8); c = sonum(perde(lastik[i % 4], ys - 3), 6, 12)
        return suz(raf(topla((bir(a), 0, 0), (bir(boy(b, 120)), -5, 0), (bir(c), -9, 0)), 1200, par, True), 'lowpass', lpf)
    ayak = lambda z, i: suz(bir(oku(OCU + 'FEETHmn_Shoe%sRun_OS_0%d.ogg' % (z, i + 1))), 'highpass', 500)
    yaz('sekme_sert', [son(boy(kat(i, y, 6, 9000, 22), 120), 20) for i, y in enumerate((1, .4, 1.5, .8, 0))], -12.5)
    yaz('sekme_toprak', [son(boy(topla((kat(i, y, 3, 3600, 26), 0, 0), (sonum(boy(ayak('Dirt', i), 170), 10, 45), -11, 2)), 180), 40) for i, y in enumerate((-2, -2.6, -1.6, -2.3, -3))], -13)
    yaz('sekme_cim', [son(boy(topla((kat(i, y, 1, 2300, 20), 0, 0), (sonum(boy(ayak('Grass', i), 150), 8, 40), -13, 2)), 150), 40) for i, y in enumerate((-3, -3.6, -2.6, -3.3, -4))], -14.5)
    yaz('file', [son(boy(an(a, t, 330), 330), 90) for a, t in (('bad3', 2.99), ('bad11', 2.74), ('bad14', 2.83), ('bad15', 2.54), ('bad4', 3.10))], -12)
    # Bant: gerçek file çarpmasının ilk anı tizleştirilir (gergin kablo ve bant) + kısa tel.
    yaz('bant', [son(boy(topla((sonum(raf(perde(an(a, t, 200), 5), 1500, 4, True), 14, 30), 0, 0), (perde(tel(i + 3), -4), -12, 0)), 150), 30) for i, (a, t) in enumerate((('bad4', 3.10), ('bad14', 2.83), ('bad15', 2.54)))], -13)

# ---------- oyuncu ----------
def oyuncu():
    for z, ad, g in (('Concrete', 'sert', -19), ('Dirt', 'toprak', -20), ('Grass', 'cim', -21.5)):
        def k(tur, i): x = oku(OCU + 'FEETHmn_Shoe%s%s_OS_0%d.ogg' % (z, tur, i)); a = np.abs(x); b = max(0, int(np.argmax(a > .15 * a.max())) - 60); return bir(son(boy(suz(x[b:], 'highpass', 120), 190), 60))
        yaz('ayak_' + ad, [k('Run', i) for i in range(1, 6)], g); yaz('inis_' + ad, [k('Land', i) for i in (1, 2)], g + 3)
    # Kayma: gerçek çakıl / asfalt adımının sürtünmesi, tane tane uzatılır.
    def kay(f, t0, t1, ms, lo, hi, i):
        x = suz(oku(f)[int(t0 * SR):int(t1 * SR)], 'bandpass', [lo, hi]); n = int(SR * ms / 1000); y = np.zeros(n + 4096); w = np.hanning(2048); r = np.random.default_rng(100 + i)
        for a in range(0, n, 512): b = r.integers(0, len(x) - 2048); y[a:a + 2048] += bir(x[b:b + 2048]) * w
        t = np.linspace(0, 1, n); return y[:n] * np.minimum(1, t / .12) * (1 - t) ** 1.4
    yaz('kayma_toprak', [kay(ESC + '3-94344-A-25.wav', .4, 4.6, m, 700, 7500, i) for i, m in enumerate((420, 520, 360))], -21)
    yaz('kayma_sert', [kay(ESC + '3-94343-A-25.wav', .3, 4.6, m, 1500, 8000, 10 + i) for i, m in enumerate((190, 240, 160))], -26)
    sw = [oku(OCU + 'SWSH_Swoosh_OS_0%d.ogg' % i) for i in range(1, 7)]
    yaz('savurma', [son(bas(boy(suz(x[max(0, int(np.abs(x).argmax()) - int(.09 * SR)):], 'highpass', 250), 230), 40), 90) for x in sw[:5]], -19)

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

# ---------- tribün ----------
def seyirci():
    e = lambda n: bir(suz(oku(ESC + n + '-22.wav'), 'highpass', 140)); r = np.random.default_rng(7)
    def st(p):   # (ses, dB, gecikme ms, pan -1..1) → stereo
        n = max(len(s) + int(SR * d / 1000) for s, _, d, _ in p); y = np.zeros((n, 2))
        for s, g, d, q in p: a = int(SR * d / 1000); k = (q + 1) * math.pi / 4; y[a:a + len(s), 0] += s * db(g) * math.cos(k); y[a:a + len(s), 1] += s * db(g) * math.sin(k)
        return y
    def zarf(y, cik, tut, tau, ms): t = np.arange(int(SR * ms / 1000)) / SR; y = y[:len(t)] if len(y) >= len(t) else np.pad(y, ((0, len(t) - len(y)), (0, 0))); g = np.minimum(1, t / cik) * np.where(t < tut, 1, np.exp(-(t - tut) / tau)); return son(y * g[:, None], 250)
    def d(x, a, b): return x[int(a * SR):int(b * SR)]
    kib, kuc, ort, ort2, uz, cos1, cos2, kal = e('3-130330-A'), e('1-115920-B'), e('3-138114-A'), e('3-149465-A'), e('3-181278-A'), e('5-221567-A'), e('5-221568-A'), e('2-25292-A')
    uzak1 = e('1-115921-A'); sld = e('2-25293-A')
    trib = lambda y: np.stack([yankila(y[:, i], oda(.7, .16, 3200, [(23 + 9 * i, -10), (41 + 7 * i, -13)]), -9) for i in (0, 1)], 1)
    yaz('alkis_kibar', [zarf(trib(st([(perde(d(kib, a, a + 2.4), y), -2, 0, -.5), (perde(d(kuc, b, b + 2.4), -y), -4, 40, .5), (d(uzak1, a, a + 2.6), -3, 0, 0)])), .06, .75, .42, 2400) for a, b, y in ((.1, .3, 0), (.4, 1.2, .8), (.6, 2.0, -.8))], -19, True, 400)
    yaz('alkis_orta', [zarf(trib(st([(perde(d(ort, a, a + 3.2), y), -1, 0, -.6), (perde(d(ort2, b, b + 3.2), -y), -1, 30, .6), (d(sld, 0, 2.7), -6, 0, .1), (d(uz, .2, 3.6), -4, 0, -.2)])), .10, 1.15, .55, 3200) for a, b, y in ((.2, .1, 0), (1.0, .7, .7), (1.6, 1.2, -.7))], -18, True, 400)
    yaz('alkis_buyuk', [zarf(trib(st([(perde(d(cos1, 0, 4.2), y), 0, 0, -.6), (perde(d(cos2, 0, 4.4), -y), 0, 60, .6), (perde(d(ort, .1, 4.8), y * .5), -3, 0, .2)])), .09, 1.9, .75, 4600) for y in (0, .8)], -17, True, 400)
    # Coşku: tezahüratlı kayıtların ıslık ve "yeee" bandı; büyük alkışın üstüne biner.
    yaz('cosku', [zarf(trib(st([(suz(perde(d(cos1, a, a + 3), y), 'bandpass', [300, 4200]), 0, 0, -.4), (suz(perde(d(cos2, b, b + 3), -y), 'bandpass', [300, 4200]), 0, 50, .4), (suz(d(kal, 2.2, 4.9), 'bandpass', [350, 4500]), -4, 80, 0)])), .14, 1.1, .6, 2900) for a, b, y in ((.2, .1, 0), (.9, 1.2, .9), (1.4, .6, -.9))], -18.5, True, 400)
    # Uğultu (uzun ralli, maç sonu): kalabalık kayıtlarından tane tane örülen kesintisiz gürleme; tek tek alkış seçilmez.
    def orgu(kay, sn, lo, hi, tane, tohum):
        q = np.random.default_rng(tohum); n = int(sn * SR); g = int(tane * SR); w = np.hanning(g); y = np.zeros(n + g); kay = [suz(k, 'bandpass', [lo, hi]) for k in kay]
        for a in range(0, n, g // 4): k = kay[q.integers(len(kay))]; b = q.integers(0, len(k) - g); y[a:a + g] += k[b:b + g] / (np.sqrt((k[b:b + g] ** 2).mean()) + 1e-6) * w
        y[:g] += y[n:n + g]; return y[:n]   # dikişsiz döngü
    d1 = [d(cos1, .1, 4), d(cos2, .1, 4), d(kal, .2, 4.8), d(ort, .2, 4.8)]
    dongu('ugultu', np.stack([orgu(d1, 9, 180, 1700, .5, 1), orgu(d1, 9, 180, 1700, .5, 2)], 1), -20)
    # Tribün mırıltısı (kupa ve gösteri kortları): gerçek kalabalık konuşması, uzaktan; tek tek söz seçilmez.
    kon = oku(OCU + 'CRWDConv_Restaurant_LOOP_01.ogg'); mk = [kon[i:i + 6 * SR] for i in range(0, len(kon) - 6 * SR, 4 * SR)]
    dongu('mirilti', np.stack([orgu(mk, 14, 160, 1300, .9, 3), orgu(mk, 14, 160, 1300, .9, 4)], 1), -26)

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
    # Salon kuyruğu: her temasın ve sekmenin üstüne binen kapalı alan yankısı (gerçek zamanlı yankı süzgeci yok: telefonda bedava).
    h = oda(1.1, .26, 3400, [(19, -4), (31, -6), (46, -8), (73, -10)]); yaz('kuyruk_salon', [son(boy(fftconvolve(suz(temas(a, 60), 'bandpass', [220, 4200]), h), 950), 300) for a in ('good5', 'good9', 'bad6')], -19)

# ---------- menü, skor ve ödül: gerçek vibrafon ve marimba ----------
NOTA = {'C': 0, 'C#': 1, 'D': 2, 'D#': 3, 'E': 4, 'F': 5, 'F#': 6, 'G': 7, 'G#': 8, 'A': 9, 'A#': 10, 'B': 11}
def no(s): return NOTA[s[:-1]] + 12 * int(s[-1])
def cal(alet, nota, ms, tau=None):
    if alet == 'mar': d = {n: MAR + 'Marimba_hit_Outrigger_%s_med_01.wav' % n for n in ('C2', 'G2', 'B2', 'F3', 'C4', 'G4', 'B4', 'F5', 'C6')}; kay = 0
    else: s = 'soft' if alet == 'vib' else 'hard'; d = {n: VIB + ('Soft Mallets/Vibes_soft_%s_v2_rr1_Main.wav' if s == 'soft' else 'Hard Mallets/Vibes_hard_%s_v2_rr1_Main.wav') % n for n in ('F2', 'A2', 'C3', 'E3', 'G3', 'B3', 'D4', 'F4', 'A4', 'C5', 'E5')}
    d = {k: v for k, v in d.items() if os.path.exists(os.path.join(KAYNAK, v))}
    y = min(d, key=lambda k: abs(no(k) - no(nota))); x = oku(d[y]); a = np.abs(x); x = x[max(0, int(np.argmax(a > .06 * a.max())) - 48):][:int(SR * (ms / 1000 + .5) * 2 ** ((no(nota) - no(y)) / 12)) + 9]
    x = boy(perde(x, no(nota) - no(y)), ms); return bir(son(sonum(bas(x, .5), 30, tau or ms / 3), min(160, ms * .5), 1.5))
def ezgi(p, ms): return son(boy(topla(*[(cal(a, n, sure), g, t) for a, n, t, g, sure in p]), ms), 80)
def skor():
    D = {}
    D['tik'] = ([boy(topla((sonum(cal('mar', n, 90), 6, 16), 0, 0)), 90) for n in ('D6', 'D6', 'C#6')][:1], -23)
    D['satin'] = ([ezgi([('vibs', 'D5', 0, -3, 500), ('vibs', 'F#5', 70, -3, 500), ('vibs', 'A5', 140, -1, 700), ('vibs', 'D6', 230, -4, 900), ('mar', 'D4', 0, -8, 300)], 1100)], -17)
    D['mukemmel'] = ([ezgi([('vibs', 'A5', 0, -2, 450), ('vibs', 'E6', 45, 0, 600)], 620)], -22)
    D['super'] = ([ezgi([('mar', 'D2', 0, 0, 500), ('mar', 'A2', 0, -4, 500), ('vibs', 'D5', 20, -8, 700), ('vibs', 'A5', 60, -9, 700)], 800)], -16)
    D['kazan'] = ([ezgi([('vib', 'A4', 0, -2, 420), ('vib', 'D5', 110, 0, 650)], 720)], -20)
    D['kaybet'] = ([ezgi([('mar', 'A4', 0, -1, 380), ('mar', 'F#4', 130, 0, 560), ('mar', 'F#3', 130, -7, 560)], 640)], -22)
    D['oyun'] = ([ezgi([('vib', 'D5', 0, -2, 420), ('vib', 'F#5', 120, -1, 420), ('vib', 'A5', 240, 0, 900), ('mar', 'D4', 240, -9, 500)], 1050)], -18)
    D['set'] = ([ezgi([('vib', 'D5', 0, -3, 380), ('vib', 'F#5', 110, -2, 380), ('vib', 'A5', 220, -1, 480), ('vib', 'D6', 350, 0, 1200), ('mar', 'D3', 350, -6, 700), ('vib', 'F#5', 350, -8, 1000)], 1500)], -17)
    D['mac'] = ([ezgi([('vib', 'D5', 0, -4, 350), ('vib', 'A5', 130, -3, 350), ('vib', 'F#5', 260, -3, 350), ('vib', 'A5', 390, -2, 350), ('vib', 'D6', 540, 0, 1900), ('vib', 'F#5', 540, -5, 1700), ('vib', 'A5', 540, -5, 1700), ('mar', 'D3', 540, -5, 900), ('mar', 'D2', 540, -5, 900)], 2500)], -16)
    D['mac_kayip'] = ([ezgi([('vib', 'A4', 0, -2, 450), ('vib', 'F#4', 170, -2, 450), ('vib', 'D4', 340, 0, 1300)], 1600)], -21)
    D['hata'] = ([ezgi([('mar', 'E4', 0, 0, 200), ('mar', 'C#4', 120, 0, 340), ('mar', 'E3', 0, -6, 200), ('mar', 'C#3', 120, -6, 340)], 420)], -19)
    D['disari'] = ([ezgi([('mar', 'B4', 0, 0, 180), ('mar', 'E4', 90, 0, 380), ('mar', 'E3', 90, -7, 380)], 460)], -19)
    D['let'] = ([ezgi([('vib', 'B4', 0, -1, 260), ('vib', 'B4', 150, 0, 420)], 560)], -20)
    D['ace'] = ([ezgi([('vibs', 'D5', 0, -3, 350), ('vibs', 'A5', 80, -2, 400), ('vibs', 'D6', 160, 0, 900), ('mar', 'D3', 0, -6, 400)], 1000)], -17)
    for k, (kl, h) in D.items(): yaz('t_' + k, kl, h)

if __name__ == '__main__':
    for f in (vuruslar, cerceve, sekme, oyuncu, soluklar, seyirci, ortam, skor): f()
    top = 0
    for k, (g, p, s) in sorted(yazilan.items()): b = os.path.getsize(os.path.join(CIKIS, k)); top += b; print('%-22s güç %6.1f  tepe %5.1f dBFS  %5.2f sn  %6d B' % (k, g, p, s, b))
    print('toplam %d klip, %.2f MB' % (len(yazilan), top / 1e6))
