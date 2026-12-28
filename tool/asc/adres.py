#!/usr/bin/env python3
"""Gizlilik ve destek adreslerini App Store Connect'teki düzenlenebilir sürüme yazar (2026-12-28, yasin: "Siteye koy").

Gizlilik adresi uygulama bilgisine (appInfoLocalizations.privacyPolicyUrl), destek adresi sürüme
(appStoreVersionLocalizations.supportUrl). Alanda başka bir adres varsa üstüne YAZMAZ, durur. Sonunda geri okur.
İncelemeye GÖNDERMEZ, build bağlamaz, başka alana dokunmaz. --kuru: yalnız okur.
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from asc import Asc, DUZENLENEBILIR, durum_of  # noqa: E402

S = "https://murphysoft.app/tennis-smash/"
ADRES = {"tr": (S + "gizlilik/", S + "destek/"), "en-US": (S + "privacy/", S + "support/")}


def main():
    kuru = "--kuru" in sys.argv; asc = Asc(); uyg = asc.uygulama()["id"]
    v = [s for s in asc.hepsi(f"/v1/apps/{uyg}/appStoreVersions?filter[platform]=IOS&limit=50") if durum_of(s) in DUZENLENEBILIR]
    b = [i for i in asc.hepsi(f"/v1/apps/{uyg}/appInfos") if durum_of(i) in DUZENLENEBILIR]
    if len(v) != 1 or len(b) != 1:
        raise SystemExit(f"Düzenlenebilir sürüm ya da uygulama bilgisi tek değil: {len(v)}, {len(b)}")
    yerler = [("appInfoLocalizations", f"/v1/appInfos/{b[0]['id']}/appInfoLocalizations?limit=50", "privacyPolicyUrl", 0),
              ("appStoreVersionLocalizations", f"/v1/appStoreVersions/{v[0]['id']}/appStoreVersionLocalizations?limit=50", "supportUrl", 1)]
    is_ = []
    for tip, yol, alan, k in yerler:   # önce hepsini denetle, sonra yaz
        loc = {x["attributes"]["locale"]: x for x in asc.hepsi(yol)}
        for d, a in ADRES.items():
            if d not in loc:
                raise SystemExit(f"{tip}: {d} dili yok")
            var = (loc[d]["attributes"].get(alan) or "").strip(); print(f"[{d}] {alan}: {var!r} -> {a[k]!r}")
            if var and var != a[k]:
                raise SystemExit(f"[{d}] {alan} dolu, üstüne yazılmadı: {var!r}")
            if not var:
                is_.append((tip, loc[d]["id"], alan, a[k]))
    if kuru:
        return
    for tip, no, alan, deger in is_:
        asc.istek("PATCH", f"/v1/{tip}/{no}", {"data": {"type": tip, "id": no, "attributes": {alan: deger}}})
    for tip, yol, alan, k in yerler:
        loc = {x["attributes"]["locale"]: x["attributes"].get(alan) for x in asc.hepsi(yol)}
        for d, a in ADRES.items():
            if loc.get(d) != a[k]:
                raise SystemExit(f"[{d}] {alan} geri okuma tutmadı: {loc.get(d)!r}")
            print(f"[{d}] {alan} yazıldı: {loc[d]}")
    print("İncelemeye GÖNDERİLMEDİ, build bağlanmadı.")


if __name__ == "__main__":
    main()
