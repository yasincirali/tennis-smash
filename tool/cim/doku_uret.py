#!/usr/bin/env python3
"""Çim kort dokuları (2026-12-24, yasin: "Çim hissi çok daha gerçekçi olmalı").

Fotoğraf kullanılmaz: iki doku da burada tel tel çizilir, sonuç Assets/Resources/cim/ altına yazılır.
  tel.png    1024², 1,5 m'lik karo (dikişsiz). R: yeşil çimin parlaklığı, G: kuru (saman) çimin parlaklığı,
             B: çıplak toprağın parlaklığı, A: yeşil telin yüksekliği (aşınma önce alçak telleri söker).
             Renk dokuda değil shader'da verilir: tek örnekle üç katman birden okunur.
  harita.png 512×1024, kortun haritası (dikişsiz değil). R: saman payı, G: çıplak toprak payı, B: ton (sarı-koyu yeşil),
             A: öbek (15-60 cm'lik açık koyu dalga; tel karosunun tekrarını bozar, geçişleri yırtar).
Kullanım: python3 tool/cim/doku_uret.py [cikti_klasoru]   (numpy, numba, Pillow)
"""
import sys, os
import numpy as np
from numba import njit
from PIL import Image

N, KARO = 1024, 1.5                       # karo kenarı (px, m)
CW, L = 8.23, 23.77; MID = CW / 2
HX0, HX1, HY0, HY1 = -4.0, CW + 4.0, -5.0, L + 5.0      # haritanın kapladığı alan (Game/CimKort.cs ile aynı)


@njit(cache=True)
def tel(ton, yuk, n, x0, y0, aci, boy, en, egri, taban, h0, h1, t0):
    """Bir tel: (x0,y0) dibinden aci yönünde boy px; ucu sivrilir, ortasında açık damar. yuk: z tamponu."""
    adim = int(boy * 1.6) + 2
    for i in range(adim):
        t = i / (adim - 1.0)
        a = aci + egri * t
        x = x0 + np.sin(a) * boy * t; y = y0 + np.cos(a) * boy * t
        w = en * (1.0 - t * t * .85) * .5
        z = h0 + (h1 - h0) * np.sin(min(1.0, t * 1.25) * 1.5708)
        nx, ny = np.cos(a), -np.sin(a)
        r = int(w + 1.5)
        for dy in range(-r, r + 1):
            for dx in range(-r, r + 1):
                px = int(np.floor(x)) + dx; py = int(np.floor(y)) + dy
                ex = px + .5 - x; ey = py + .5 - y
                k = ex * nx + ey * ny; b = -ex * ny + ey * nx
                if abs(b) > 1.0 or abs(k) > w + .35: continue
                u = k / (w + .35)
                zz = z - .06 * u * u
                qx = px % n; qy = py % n
                if zz <= yuk[qy, qx]: continue
                yuk[qy, qx] = zz
                # Dip gölgede, uç ışıkta; telin bir yanı öbüründen açık (V kıvrımı).
                ton[qy, qx] = taban * (.62 + .50 * t) * (1.0 + .16 * u) + t0 * t


def degerg(n, hx, hy, rng):
    """Sarmal değer gürültüsü: hx × hy hücre, 0..1."""
    k = rng.random((hy, hx)); y = np.arange(n) * hy / n; x = np.arange(n) * hx / n
    xi = x.astype(int); yi = y.astype(int); fx = x - xi; fy = y - yi; fx = fx * fx * (3 - 2 * fx); fy = (fy * fy * (3 - 2 * fy))[:, None]
    a = k[yi][:, xi]; b = k[yi][:, (xi + 1) % hx]; c = k[(yi + 1) % hy][:, xi]; d = k[(yi + 1) % hy][:, (xi + 1) % hx]
    return (a + (b - a) * fx) * (1 - fy) + (c + (d - c) * fx) * fy


@njit(cache=True)
def cim_kat(ton, yuk, n, say, tutam, yon, tohum, boy0, boy1, en0, en1, dag, parlak0, parlak1, h_en):
    np.random.seed(tohum)
    for i in range(say):
        x = np.random.random() * n; y = np.random.random() * n; qx = int(x) % n; qy = int(y) % n
        s = i / say                                      # sonra gelen tel daha yüksekte: katman katman
        tt = tutam[qy, qx]
        a = (yon[qy, qx] - .5) * 1.6 + np.random.normal() * dag
        tb = parlak0 + (parlak1 - parlak0) * s + (tt - .5) * .34 + np.random.normal() * .075
        boy = boy0 + (boy1 - boy0) * np.random.random(); en = en0 + (en1 - en0) * np.random.random()
        h1 = .12 + .70 * s * (.55 + .9 * tt) + .16 * np.random.random()
        if h1 > h_en: h1 = h_en
        tel(ton, yuk, n, x, y, a, boy, en, np.random.normal() * .5, tb, h1 * .35, h1, .06)


def tel_dokusu():
    r = np.random.default_rng(7); px = N / KARO         # px / m
    # Tutam: çim düz halı değildir; 4-12 cm'lik öbekler ton, yön ve yükseklik paylaşır (oyun kamerasında okunan ölçek budur).
    tutam = .50 * degerg(N, 26, 15, r) + .32 * degerg(N, 52, 30, r) + .18 * degerg(N, 11, 7, r); tutam = np.clip((tutam - .5) * 1.7 + .5, 0, 1)
    yon = .6 * degerg(N, 14, 10, r) + .4 * degerg(N, 40, 30, r)
    ton = np.full((N, N), .20); yuk = np.full((N, N), .0)
    cim_kat(ton, yuk, N, 62000, tutam, yon, 11, .026 * px, .060 * px, .0040 * px, .0072 * px, .30, .34, .66, 1.0)
    yesil = ton; h = yuk

    # Kuru çim: kısa, ince, her yöne yatmış saman telleri; altta tozlu keçe.
    t2 = .5 * degerg(N, 30, 24, r) + .5 * degerg(N, 70, 60, r); y2 = degerg(N, 20, 20, r)
    ton2 = .40 + .16 * (degerg(N, 256, 256, r) - .5) + .14 * (t2 - .5); yuk2 = np.full((N, N), .05)
    cim_kat(ton2, yuk2, N, 30000, t2, y2, 23, .016 * px, .040 * px, .0022 * px, .0042 * px, 1.15, .42, .74, 1.0)
    saman = ton2

    # Toprak: sıkışmış, düz; ince tane, küçük kesekler, sürtünme izleri (kort boyunca), tek tük saman kırıntısı.
    def tane(p, tohum):                                  # yumuşak nokta gürültüsü: p px'lik taneler (sarmal, Fourier'de süzülür)
        f = np.fft.fft2(np.random.default_rng(tohum).random((N, N)) - .5); k = np.fft.fftfreq(N); k2 = k[None] ** 2 + k[:, None] ** 2
        g = np.fft.ifft2(f * np.exp(-k2 * (p * p * 2.0))).real; return g / g.std()
    top = .035 * tane(1.2, 1) + .035 * tane(3.5, 2) + .030 * tane(11, 3) + .030 * tane(38, 4)
    f = np.fft.fft2(np.random.default_rng(5).random((N, N)) - .5); k = np.fft.fftfreq(N); iz_ = np.fft.ifft2(f * np.exp(-(k[None] ** 2) * 30 - (k[:, None] ** 2) * 2500)).real; top += .030 * iz_ / iz_.std()
    kes = tane(5.0, 6); top += .10 * np.clip(kes - 1.5, 0, 1.2) - .10 * np.clip(-1.6 - kes, 0, 1.2); top += .5
    yt = np.full((N, N), .2); cim_kat(top, yt, N, 1100, t2, y2, 31, .012 * px, .030 * px, .0022 * px, .0036 * px, 1.5, .58, .72, 1.0)

    def oturt(a, ort, sap):                              # ortalama ve sapma sabit: renk ayarı shader'da kalsın
        a = (a - a.mean()) / a.std() * sap + ort; return np.clip(a, 0, 1)
    out = np.stack([oturt(yesil, .5, .17), oturt(saman, .5, .17), oturt(top, .5, .11), np.clip(h / np.percentile(h, 99.5), 0, 1)], -1)
    return (out * 255 + .5).astype(np.uint8)


KAFES = np.random.default_rng(2026).random((256, 256))


def vn(x, y, t):
    """Değer gürültüsü (harita); kafes 256 hücrede bir döner, kort bundan küçüktür."""
    x = x + 37.7 * t; y = y + 71.3 * t; xi = np.floor(x).astype(np.int64); yi = np.floor(y).astype(np.int64); fx = x - xi; fy = y - yi; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy)
    def k(i, j): return KAFES[j & 255, i & 255]
    return (k(xi, yi) * (1 - fx) + k(xi + 1, yi) * fx) * (1 - fy) + (k(xi, yi + 1) * (1 - fx) + k(xi + 1, yi + 1) * fx) * fy


def fbm(x, y, t, s=.55):
    a, top, f = 1., 0., 1.; o = np.zeros_like(x)
    for i in range(5): o += a * vn(x * f + 17 * i, y * f + 31 * i, t + i); top += a; a *= s; f *= 2.03
    return o / top


def harita():
    W, H = 512, 1024
    X, Y = np.meshgrid(HX0 + (np.arange(W) + .5) / W * (HX1 - HX0), HY0 + (np.arange(H) + .5) / H * (HY1 - HY0))
    g = np.exp
    kuru = np.zeros((H, W)); cip = np.zeros((H, W))
    for yan in (0, 1):
        # y: arka çizgiden içeri (+). İki uç farklı tohum: yarılar ayna gibi durmasın.
        y = Y if yan == 0 else L - Y; x = X - MID if yan == 0 else MID - X; t = 40 + 20 * yan
        n1 = fbm(x / 1.1 + 40, y / .8 + 40, t); n2 = fbm(x / .35 + 40, y / .30 + 40, t + 7)
        # Oyuncunun en çok bastığı yer: çizginin 0-2 m gerisi, kort eninin tamamı; içeri ve yanlara doğru seyrelir. Geçiş
        # geniştir: çim önce sararır, sonra seyrelir, en ortada toprak çıkar.
        d = np.where(y < -.7, (y + .7) / 1.35, (y + .7) / 1.25); band = g(-d * d) * g(-(np.abs(x) / 4.3) ** 4)
        k = band * 1.02 + (n1 - .5) * 1.25 * (.25 + band) + (n2 - .5) * .55 * (.2 + band) - .16
        kuru = np.maximum(kuru, np.clip(k, 0, 1) * np.clip(band * 5, 0, 1))
        # Çıplak toprak: iki dip vuruşu yeri ve servis noktası; kenarı yırtık.
        for sx, sy, ex, ey, gu in ((-1.15, -.70, 1.95, .50, .92), (1.75, -.50, 1.05, .36, .80), (.35, -.95, 1.5, .42, .74), (-2.5, -1.05, .9, .30, .60), (-.5, .35, .9, .22, .56)):
            c = g(-((x - sx) / ex) ** 2 - ((y - sy) / ey) ** 2) * gu
            cip = np.maximum(cip, np.clip(c * 1.30 + (n1 - .5) * 2.6 * c ** .5 + (n2 - .5) * 2.0 * c ** .5 - .56, 0, 1))
        # Servis kutusunda ve file önünde vole ayağı: dağınık, seyrek sararma.
        s = g(-((y - 6.2) / 2.6) ** 2) * g(-(x / 2.8) ** 2) * .30 + g(-((y - 10.2) / 1.0) ** 2) * g(-(x / 2.6) ** 2) * .30 + g(-((y - 2.2) / 1.6) ** 2) * g(-(x / 3.2) ** 2) * .24
        kuru = np.maximum(kuru, np.clip(s + (n1 - .5) * 1.0 + (n2 - .5) * .7 - .16, 0, 1) * .62 * np.clip(s * 6, 0, 1))
    ton = .5 + .9 * (fbm(X / 2.6 + 9, Y / 3.4 + 9, 90) - .5) + .55 * (fbm(X / .5 + 9, Y / .7 + 9, 95) - .5)
    genel = np.clip((fbm(X / .9 + 5, Y / 1.2 + 5, 99) - .60) * 2.2, 0, .5)      # kortun her yerinde tek tük sararma
    kuru = np.maximum(kuru, genel * .8)
    # Haritanın kenarında (kortun 4-5 m dışı) her şey ortalamaya iner: dışarıda kenar pikseli uzar, leke çizgiye dönüşmesin.
    kn = np.clip(np.minimum(np.minimum(X - HX0, HX1 - X), np.minimum(Y - HY0, HY1 - Y)) / 1.2, 0, 1); kuru *= kn; ton = .5 + (ton - .5) * kn
    obek = fbm(X / .42 + 3, Y / .62 + 3, 103, .8); obek = .5 + (obek - obek.mean()) / obek.std() * .16
    out = np.stack([kuru, np.clip(cip * 1.15, 0, 1), np.clip(ton, 0, 1), np.clip(obek, 0, 1)], -1)
    return (out * 255 + .5).astype(np.uint8)


if __name__ == "__main__":
    yer = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), "../../unity/TennisSmash/Assets/Resources/cim")
    os.makedirs(yer, exist_ok=True)
    # Unity'de v yukarı: görüntünün alt satırı v = 0.
    Image.fromarray(tel_dokusu()[::-1], "RGBA").save(os.path.join(yer, "tel.png"), optimize=True)
    Image.fromarray(harita()[::-1], "RGBA").save(os.path.join(yer, "harita.png"), optimize=True)
    for f in ("tel.png", "harita.png"): print(f, os.path.getsize(os.path.join(yer, f)) // 1024, "KB")
