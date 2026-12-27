#!/usr/bin/env python3
"""Tennis Smash 1.0'ın App Review Information bölümünü doldurur ve geri okur (2026-12-27).

yasin: "asc de review sayfasını proper şekilde doldur".
- Not: tool/asc/inceleme_notu.txt. Giriş: gerekmiyor (oyunda hesap yok).
- İletişim: aynı hesaptaki Birdie Smash 1.0.2'nin inceleme iletişimi koşucunun içinde kopyalanır; repoya ve günlüğe yazılmaz.
- Dolu alanın üstüne yazmaz: başka bir değer varsa durur. İncelemeye GÖNDERMEZ, build bağlamaz, başka alana dokunmaz.
Ayrıntı ve hata yalnız şifreli raporda (inceleme_oku.sifrele).
"""
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from asc import Asc, DUZENLENEBILIR, durum_of  # noqa: E402
from inceleme_oku import ILETISIM, ayrinti, sifrele  # noqa: E402

R = {}
KAYNAK = ("com.birdiesmash.app", "1.0.2")


def detay(asc, vid):
    return asc.istek("GET", f"/v1/appStoreVersions/{vid}/appStoreReviewDetail").get("data")


def main():
    asc = Asc()
    notlar = (Path(__file__).resolve().parent / "inceleme_notu.txt").read_text(encoding="utf-8").strip()
    assert len(notlar.encode()) <= 4000
    b = asc.hepsi(f"/v1/apps?filter[bundleId]={KAYNAK[0]}")[0]
    adaylar = [x for v in asc.hepsi(f"/v1/apps/{b['id']}/appStoreVersions?limit=10") if v["attributes"]["versionString"] == KAYNAK[1]
               for x in [detay(asc, v["id"])] if x and all(x["attributes"].get(k) for k in ILETISIM)]
    assert adaylar, "kaynak iletişim yok"
    ilet = {k: adaylar[0]["attributes"][k] for k in ILETISIM}
    s = asc.hepsi("/v1/apps?filter[bundleId]=com.sandik.app")[0]
    yayin = [v for v in asc.hepsi(f"/v1/apps/{s['id']}/appStoreVersions?limit=10") if durum_of(v) == "READY_FOR_DISTRIBUTION"]
    R["sandikIleAyni"] = bool(yayin) and all((detay(asc, yayin[0]["id"]) or {}).get("attributes", {}).get(k) == v for k, v in ilet.items())

    app = asc.uygulama()
    acik = [v for v in asc.hepsi(f"/v1/apps/{app['id']}/appStoreVersions?filter[platform]=IOS&limit=20") if durum_of(v) in DUZENLENEBILIR]
    assert len(acik) == 1 and acik[0]["attributes"]["versionString"] == "1.0", "hedef sürüm tek değil"
    vid = acik[0]["id"]
    hedef = dict(ilet, demoAccountRequired=False, notes=notlar)
    var = detay(asc, vid)
    if var is None:
        asc.istek("POST", "/v1/appStoreReviewDetails", {"data": {"type": "appStoreReviewDetails", "attributes": hedef,
            "relationships": {"appStoreVersion": {"data": {"type": "appStoreVersions", "id": vid}}}}})
        R["islem"] = "eklendi"
    else:
        a = var["attributes"]
        dolu = [k for k in ILETISIM + ("notes",) if a.get(k) and a[k] != hedef[k]]
        assert not dolu, f"dolu alan var, dokunulmadı: {dolu}"
        asc.istek("PATCH", f"/v1/appStoreReviewDetails/{var['id']}", {"data": {"type": "appStoreReviewDetails", "id": var["id"], "attributes": hedef}})
        R["islem"] = "güncellendi"
    son = detay(asc, vid)
    R["esit"] = {k: son["attributes"].get(k) == v for k, v in hedef.items()}
    R["geri"] = ayrinti(son)
    v = asc.istek("GET", f"/v1/appStoreVersions/{vid}")["data"]
    R["durum"] = durum_of(v)
    R["build"] = (asc.istek("GET", f"/v1/appStoreVersions/{vid}/build").get("data") or {}).get("id")


if __name__ == "__main__":
    try:
        main()
    except (SystemExit, Exception) as e:  # günlük herkese açık: ayrıntı yalnız şifreli raporda
        R["hata"] = repr(e)[:2500]
    print("RAPOR " + sifrele(json.dumps(R, ensure_ascii=False)))
    tamam = "hata" not in R and all(R.get("esit", {"": False}).values())
    print("Geri okuma " + ("yazılanla aynı." if tamam else "SORUNLU.") + " İncelemeye GÖNDERİLMEDİ, build bağlanmadı.")
    sys.exit(0 if tamam else 1)
