#!/usr/bin/env python3
"""Mağaza metinlerini okur ve denetler (2026-12-23). Saf Python: ağ ve ek paket yok; magaza.py bunu kullanır, tool/core_test.sh (CI) da çalıştırır.

"Reklam yok, satın alma yok" ödüllü video ya da paketler açılınca yanlış olur. İki hali de hazır durur, tek anahtar seçer:
  store_listing/odeme.txt = kapali  -> <dil>/odeme_kapali.txt + promotional_text_kapali.txt  ("Reklam yok, satın alma yok")
  store_listing/odeme.txt = acik    -> <dil>/odeme_acik.txt   + promotional_text_acik.txt    ("zorunlu reklam yok")
description.txt içindeki {ODEME} satırına seçilen paragraf girer. Mağazaya giden sürümde ödüllü video ya da paketlerden biri bile
açıksa anahtar "acik" olmalı. Reklam kimliği doluyken (Game/ReklamKimlik.cs) "kapali" kalırsa denetim durur; paketler App Store
Connect'te açıldığı için oradan anlaşılmaz, anahtar elle çevrilir.
Kullanım: python3 tool/asc/metin.py   (iki halin ikisini de ölçer, geçerli olanı yazar)
"""
import re
import sys
from pathlib import Path

DEPO = Path(__file__).resolve().parents[2]
KOK = DEPO / "store_listing"
KIMLIK = DEPO / "unity/TennisSmash/Assets/TennisSmash/Game/ReklamKimlik.cs"
DILLER = ("tr", "en")
HALLER = ("kapali", "acik")
SINIR = {"name": 30, "subtitle": 30, "keywords": 100, "promotional_text": 170, "description": 4000}
YOK_SOZU = re.compile(r"reklam yok, satın alma yok|no ads, no purchases", re.I)


def _dosya(d, ad):
    return (KOK / d / f"{ad}.txt").read_text(encoding="utf-8").strip()


def hal():
    h = (KOK / "odeme.txt").read_text(encoding="utf-8").strip()
    if h not in HALLER:
        raise SystemExit(f"store_listing/odeme.txt {HALLER} dışında: {h!r}")
    return h


def reklam_acik():
    """Reklam kimliklerinden biri dolu mu (dosya yoksa reklam kodu da yok)."""
    if not KIMLIK.is_file():
        return False
    return any(v for v in re.findall(r'const string (?:UYGULAMA|ODULLU)\s*=\s*"([^"]*)"', KIMLIK.read_text(encoding="utf-8")))


def oku(d, ad, h=None):
    h = h or hal()
    if ad == "promotional_text":
        return _dosya(d, f"promotional_text_{h}")
    m = _dosya(d, ad)
    return m.replace("{ODEME}", _dosya(d, f"odeme_{h}")) if ad == "description" else m


def denetle():
    """Hataları döndürür: sınırlar, unutulan işaret, reklam açıkken 'reklam yok' sözü."""
    hata = []
    for h in HALLER:
        for d in DILLER:
            if _dosya(d, "description").count("{ODEME}") != 1:
                hata.append(f"{d}/description: {{ODEME}} tam bir kez geçmeli")
            for k, s in SINIR.items():
                m = oku(d, k, h); n = len(m.encode("utf-8")) if k == "keywords" else len(m)
                if not 0 < n <= s:
                    hata.append(f"{h} {d}/{k}: {n} (sınır {s})")
                if "{" in m or "}" in m:
                    hata.append(f"{h} {d}/{k}: metinde işaret kaldı")
                if k in ("promotional_text", "description") and bool(YOK_SOZU.search(m)) != (h == "kapali"):
                    hata.append(f"{h} {d}/{k}: 'reklam yok, satın alma yok' sözü bu hale uymuyor")
    if reklam_acik() and hal() == "kapali":
        hata.append("Reklam kimliği dolu ama store_listing/odeme.txt 'kapali': 'acik' yap")
    return hata


if __name__ == "__main__":
    hatalar = denetle()
    for x in hatalar:
        print("HATA", x)
    for h in HALLER:
        print(h + (" (geçerli)" if h == hal() else ""), {d: {k: len(oku(d, k, h)) for k in SINIR} for d in DILLER})
    sys.exit(1 if hatalar else 0)
