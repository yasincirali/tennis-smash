#!/usr/bin/env python3
"""Mağaza ekran görüntüsü: oyun karesi + üst yazı (2026-12-19). Kort Kulübü renkleri: orman #0F3B29, altın #D8B75E, krem #F4EEDF;
başlık DM Serif Display. Oyun karesi değiştirilmez, yalnız küçültülüp yuvarlak köşeyle ortalanır; yazı karenin üstüne binmez.
Kullanım: python3 kare.py <oyun karesi> <boy: iphone69|ipad13> <yazı> <çıktı.jpg> [<font klasörü>]
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageFont

BOY = {"iphone69": (1320, 2868), "ipad13": (2064, 2752)}
ORMAN, ALTIN, KREM = (15, 59, 41), (216, 183, 94), (244, 238, 223)


def yap(kaynak, boy, yazi, cikis, fontlar):
    W, H = BOY[boy]
    tuval = Image.new("RGB", (W, H), ORMAN)
    # hafif dikey ışık: üst biraz açık
    isik = Image.new("L", (1, H)); [isik.putpixel((0, y), int(40 * max(0, 1 - y / (H * .55)))) for y in range(H)]
    tuval = Image.composite(Image.new("RGB", (W, H), (34, 86, 62)), tuval, isik.resize((W, H)))
    dr = ImageDraw.Draw(tuval)
    ust = int(H * (.17 if boy == "iphone69" else .15))
    fb = ImageFont.truetype(str(Path(fontlar) / "DMSerifDisplay-Regular.ttf"), int(W * (.083 if boy == "iphone69" else .058)))
    # yazıyı satırlara böl (en çok 2 satır)
    sozler, satirlar, s = yazi.split(), [], ""
    for k in sozler:
        t = (s + " " + k).strip()
        if dr.textlength(t, font=fb) > W * .86 and s:
            satirlar.append(s); s = k
        else:
            s = t
    satirlar.append(s)
    if boy == "ipad13" and len(satirlar) == 2:
        # iPad'de geniş satır sona tek söz bırakıyordu ("... servis / hızı"): iki satırı dengele. iPhone setleri ASC'de bu
        # değişiklikten önceki hâliyle (2026-12-19), aynı kalsınlar diye yalnız iPad.
        en_iyi = min(range(1, len(sozler)), key=lambda i: max(dr.textlength(" ".join(sozler[:i]), font=fb),
                                                               dr.textlength(" ".join(sozler[i:]), font=fb)))
        satirlar = [" ".join(sozler[:en_iyi]), " ".join(sozler[en_iyi:])]
    if boy == "ipad13" and len(satirlar) == 2:
        ust = int(H * .19)   # iki satırda altın çizgi ikinci satırın üstüne biniyordu
    lh = fb.size * 1.12; y0 = ust / 2 - lh * len(satirlar) / 2 + fb.size * .08 + H * .012
    for i, sat in enumerate(satirlar):
        dr.text((W / 2, y0 + i * lh), sat, font=fb, fill=KREM, anchor="mt")
    dr.rectangle([W / 2 - W * .05, ust - H * .022, W / 2 + W * .05, ust - H * .022 + max(4, H // 700)], fill=ALTIN)
    # oyun karesi
    oy = Image.open(kaynak).convert("RGB")
    alan_h = H - ust - int(H * .035); alan_w = int(W * .9)
    o = min(alan_w / oy.width, alan_h / oy.height)
    ow, oh = int(oy.width * o), int(oy.height * o)
    oy = oy.resize((ow, oh), Image.LANCZOS)
    r = int(W * .045)
    maske = Image.new("L", (ow, oh), 0); ImageDraw.Draw(maske).rounded_rectangle([0, 0, ow - 1, oh - 1], r, fill=255)
    x, y = (W - ow) // 2, ust
    golge = Image.new("L", (W, H), 0); ImageDraw.Draw(golge).rounded_rectangle([x, y + 18, x + ow, y + oh + 18], r, fill=150)
    golge = golge.filter(ImageFilter.GaussianBlur(28))
    tuval = Image.composite(Image.new("RGB", (W, H), (5, 22, 15)), tuval, golge)
    cer = Image.new("L", (ow + 8, oh + 8), 0); ImageDraw.Draw(cer).rounded_rectangle([0, 0, ow + 7, oh + 7], r + 4, fill=255)
    tuval.paste(Image.new("RGB", (ow + 8, oh + 8), ALTIN), (x - 4, y - 4), cer)
    tuval.paste(oy, (x, y), maske)
    tuval.save(cikis, quality=93, optimize=True)


if __name__ == "__main__":
    yap(sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4], sys.argv[5] if len(sys.argv) > 5 else "fontlar")
