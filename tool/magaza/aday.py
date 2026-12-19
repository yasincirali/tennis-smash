#!/usr/bin/env python3
"""Mağaza görseli adayları (2026-12-19): VideoTuru'nun sahne karelerinden (k*/00001.jpg…, olay.csv) aday kareleri seçer.

Bütün kareler git'e sığmaz (bulut oturumu artifact indiremiyor); her sahneden olaylara (vuruş, mükemmel, süper, sayı) göre en
çok birkaç kare tam çözünürlükte, ve hepsinin küçük bir temas sayfası (temas_<sahne>.jpg) yazılır.
Kullanım: python3 aday.py <kare klasörü> <çıktı klasörü>
"""
import csv
import shutil
import sys
from pathlib import Path

from PIL import Image, ImageDraw

KURAL = {   # sahne: (olay türleri, kare kayması, en çok aday, ek: her N karede bir)
    "k12_menu": ((), 0, 2, 60),
    "k13_oyuncum": ((), 0, 6, 33),
    "k10_dunya_turu": ((), 0, 2, 70),
    "k14_drill": (("Vurus",), 3, 4, 0),
    "k01_smac": (("Vurus",), 2, 6, 0),
    "k05_vole": (("Vurus",), 2, 4, 0),
    "k03_k04_serbest_ralli": (("Super", "Mukemmel"), 3, 8, 0),
    "k07_toprak_mac": (("Vurus",), 4, 5, 0),
    "k08_sert_mac": (("Vurus",), 4, 4, 0),
    "k09_cim_mac": (("Vurus",), 4, 4, 0),
    "k_uzun_ralli": (("Vurus",), 4, 8, 0),
    "k11_mac_sonu": (("Kritik", "Sayi", "MacSonu"), 12, 4, 30),
}


def sec(sahne, kareler, olaylar):
    turler, kay, en_cok, adim = KURAL.get(sahne, ((), 0, 4, 45))
    n = len(kareler)
    adaylar = []
    if turler:
        f = [int(o["kare"]) + kay for o in olaylar if o["olay"] in turler and (sahne not in ("k01_smac", "k05_vole", "k14_drill") or o["taraf"] == "0")]
        if sahne == "k_uzun_ralli":
            f = f[len(f) // 3:]          # rallinin sonu: sayaç yüksek, kamera yakın
        adaylar += f
    if adim:
        adaylar += list(range(adim, n + 1, adim))
    adaylar = sorted({x for x in adaylar if 1 <= x <= n})
    if len(adaylar) > en_cok:   # eşit aralıklı seç
        adaylar = [adaylar[round(i * (len(adaylar) - 1) / (en_cok - 1))] for i in range(en_cok)] if en_cok > 1 else adaylar[:1]
    return sorted(set(adaylar))


def main():
    kare, cik = Path(sys.argv[1]), Path(sys.argv[2])
    cik.mkdir(parents=True, exist_ok=True)
    for d in sorted(p for p in kare.iterdir() if p.is_dir() and p.name.startswith("k")):
        kareler = sorted(d.glob("*.jpg"))
        if not kareler:
            continue
        olaylar = list(csv.DictReader(open(d / "olay.csv"))) if (d / "olay.csv").exists() else []
        secilen = sec(d.name, kareler, olaylar)
        for i in secilen:
            shutil.copy(kareler[i - 1], cik / f"{d.name}_{i:05d}.jpg")
        # temas sayfası: her 15. kare küçük, numaralı
        kucuk = [(i, Image.open(kareler[i - 1])) for i in range(1, len(kareler) + 1, 15)][:48]
        if kucuk:
            w = 180; h = round(w * kucuk[0][1].height / kucuk[0][1].width); sut = 8
            sayfa = Image.new("RGB", (sut * w, ((len(kucuk) + sut - 1) // sut) * (h + 18)), "black")
            dr = ImageDraw.Draw(sayfa)
            for j, (i, im) in enumerate(kucuk):
                x, y = (j % sut) * w, (j // sut) * (h + 18)
                sayfa.paste(im.resize((w, h)), (x, y + 18)); dr.text((x + 4, y + 3), str(i), fill="white")
            sayfa.save(cik / f"temas_{d.name}.jpg", quality=80)
        print(f"{d.name}: {len(kareler)} kare, {len(olaylar)} olay, aday {secilen}")


if __name__ == "__main__":
    main()
