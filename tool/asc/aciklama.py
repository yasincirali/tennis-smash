#!/usr/bin/env python3
"""App Store Connect 1.0'ın YALNIZ açıklamasını (tr, en-US) store_listing'deki metinle değiştirir (2026-12-23, yasin: "Evet, değiştir").

Tek seferlik; birleştirilmez. Yüklü açıklama bilinen eski metin değilse hiç yazmaz. Başka alana, görsele, önizlemeye dokunmaz;
incelemeye göndermez, build bağlamaz. --kuru yalnız okur."""
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from asc import Asc, DUZENLENEBILIR, durum_of  # noqa: E402
from metin import denetle, hal, oku  # noqa: E402

DIL = {"tr": "tr", "en": "en-US"}
A = Path(__file__).resolve().parent


def main():
    kuru = "--kuru" in sys.argv
    if denetle() or hal() != "kapali":
        raise SystemExit(f"DURDU: metin denetimi {denetle()}, hal {hal()}")
    asc = Asc(); uyg = asc.uygulama()["id"]
    def surumler():
        return asc.hepsi(f"/v1/apps/{uyg}/appStoreVersions?filter[platform]=IOS&limit=50")
    s = [x for x in surumler() if durum_of(x) in DUZENLENEBILIR]
    if len(s) != 1 or s[0]["attributes"]["versionString"] != "1.0":
        raise SystemExit("DURDU: tek düzenlenebilir sürüm 1.0 değil")
    v = s[0]; print("Sürüm 1.0", durum_of(v))
    def lok():
        return {x["attributes"]["locale"]: x for x in asc.hepsi(f"/v1/appStoreVersions/{v['id']}/appStoreVersionLocalizations?limit=50")}
    once = lok(); print("Diller:", sorted(once))
    print("ÖNCE " + json.dumps({k: x["attributes"] for k, x in once.items()}, ensure_ascii=False))
    isler = []
    for d, loc in DIL.items():
        var = (once[loc]["attributes"].get("description") or "").strip(); yeni = oku(d, "description")
        if var == yeni:
            print(loc, "zaten yeni"); continue
        if var != (A / f"eski_aciklama_{d}.txt").read_text(encoding="utf-8").strip():
            raise SystemExit(f"DURDU: {loc} açıklaması bilinen eski metin değil; hiçbir şey yazılmadı")
        isler.append((loc, yeni)); print(loc, f"eski metin doğrulandı, {len(var)} -> {len(yeni)} kr")
    if kuru:
        print("KURU: yalnız okundu."); return
    for loc, yeni in isler:
        asc.istek("PATCH", f"/v1/appStoreVersionLocalizations/{once[loc]['id']}", {"data": {"type": "appStoreVersionLocalizations",
            "id": once[loc]["id"], "attributes": {"description": yeni}}})
    sonra = lok()
    for d, loc in DIL.items():
        if (sonra[loc]["attributes"].get("description") or "").strip() != oku(d, "description"):
            raise SystemExit(f"HATA: {loc} geri okunan açıklama yeni metin değil")
    def kalan(o):
        return json.dumps({k: {a: b for a, b in x["attributes"].items() if a != "description" or k not in DIL.values()} for k, x in o.items()}, sort_keys=True)
    if kalan(once) != kalan(sonra):
        raise SystemExit("HATA: açıklama dışında bir alan değişti")
    print("TAMAM: tr ve en-US açıklaması yeni metin; öteki alanlar aynı. Sürüm", durum_of([x for x in surumler() if x["id"] == v["id"]][0]),
          "- İncelemeye GÖNDERİLMEDİ, build bağlanmadı.")


if __name__ == "__main__":
    main()
