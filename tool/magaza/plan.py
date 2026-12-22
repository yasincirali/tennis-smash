#!/usr/bin/env python3
"""Mağaza görsel seti (2026-12-19): sıra, kaynak sahne karesi ve üst yazı (TR / EN).
Kullanım: python3 plan.py <aday klasörü (r?/<boy>_<dil>)> <boy> <dil> <çıktı klasörü> <font klasörü>
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from kare import yap  # noqa: E402

# Kaynak kare her çekimde ayrı seçilir (çekimler kare kare aynı değil): SECIM[<boy>_<dil>] varsa onun sırası kullanılır.
PLAN = [
    ("01", "k_uzun_ralli_00470", "Tek başparmakla gerçek tenis", "Real tennis with one thumb"),
    ("02", "k01_smac_00258", "Kaydır: topspin, slice, lob, smaç", "Swipe: topspin, slice, lob, smash"),
    ("03", "k11_mac_sonu_01140", "Kısa maçlar: 2 oyunu alan kazanır", "Short matches: first to 2 games"),
    ("04", "k11_mac_sonu_00030", "TV yayını gibi: maç sayısı, servis hızı", "Like on TV: match point, serve speed"),
    ("05", "k08_sert_mac_00451", "Toprak, sert ve çim kortlar", "Clay, hard and grass courts"),
    ("06", "k10_dunya_turu_00070", "Dünya turunda kupaları topla", "Collect trophies on the world tour"),
    ("07", "k14_drill_00174", "Her vuruşu ayrı çalış", "Practice every shot"),
    ("08", "k13_oyuncum_00066", "Görünüm güç vermez", "Looks, not power"),
    ("09", "k12_menu_00060", "Reklam yok. Satın alma yok. Enerji yok.", "No ads. No purchases. No energy."),
]

SECIM = {
    "ipad13_en": ["k_uzun_ralli_01142", "k01_smac_00258", "k11_mac_sonu_00270", "k11_mac_sonu_00030", "k08_sert_mac_00570",
                  "k10_dunya_turu_00070", "k14_drill_00174", "k13_oyuncum_00066", "k12_menu_00060"],
    "ipad13_tr": ["k_uzun_ralli_00387", "k01_smac_00258", "k11_mac_sonu_01530", "k11_mac_sonu_00030", "k08_sert_mac_00437",
                  "k10_dunya_turu_00070", "k14_drill_00174", "k13_oyuncum_00066", "k12_menu_00060"],
    "iphone69_tr": ["k_uzun_ralli_01457", "k01_smac_00258", "k11_mac_sonu_00450", "k11_mac_sonu_00030", "k08_sert_mac_00384",
                    "k10_dunya_turu_00070", "k14_drill_00174", "k13_oyuncum_00066", "k12_menu_00060"],
}

if __name__ == "__main__":
    src, boy, dil, out, font = Path(sys.argv[1]), sys.argv[2], sys.argv[3], Path(sys.argv[4]), sys.argv[5]
    out.mkdir(parents=True, exist_ok=True)
    secim = SECIM.get(f"{boy}_{dil}")
    for i, (no, kaynak, tr, en) in enumerate(PLAN):
        if secim:
            kaynak = secim[i]
        yazi = tr if dil == "tr" else en
        yap(src / f"{kaynak}.jpg", boy, yazi, out / f"{no}.jpg", font)
        print(out / f"{no}.jpg", yazi)
