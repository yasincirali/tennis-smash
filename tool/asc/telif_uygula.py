#!/usr/bin/env python3
"""Tennis Smash 1.0: telif satırı ve kategori (2026-12-27, yasin: "Gir"). Yalnız bu iki alan; doluysa dokunmaz.

Kategori: birincil Oyunlar, alt kategori Spor. İncelemeye GÖNDERMEZ, build bağlamaz.
"""
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from asc import Asc, DUZENLENEBILIR, durum_of  # noqa: E402
from inceleme_oku import sifrele  # noqa: E402

R = {}
TELIF, KAT = "2026 Yasin Çıralı", {"primaryCategory": "GAMES", "primarySubcategoryOne": "GAMES_SPORTS"}
HEPSI = ("primaryCategory", "primarySubcategoryOne", "primarySubcategoryTwo", "secondaryCategory")


def kategori(asc, i):
    return {k: (asc.istek("GET", f"/v1/appInfos/{i}/{k}").get("data") or {}).get("id") for k in HEPSI}


def main():
    asc = Asc(); u = asc.uygulama()["id"]
    b = asc.hepsi("/v1/apps?filter[bundleId]=com.birdiesmash.app")[0]["id"]
    R["birdie"] = [kategori(asc, i["id"]) for i in asc.hepsi(f"/v1/apps/{b}/appInfos")]
    v = [x for x in asc.hepsi(f"/v1/apps/{u}/appStoreVersions?filter[platform]=IOS&limit=20") if durum_of(x) in DUZENLENEBILIR]
    i = [x for x in asc.hepsi(f"/v1/apps/{u}/appInfos") if durum_of(x) in DUZENLENEBILIR]
    assert len(v) == len(i) == 1 and v[0]["attributes"]["versionString"] == "1.0", "hedef tek değil"
    vid, iid = v[0]["id"], i[0]["id"]
    eski, eskikat = v[0]["attributes"].get("copyright"), kategori(asc, iid); R["once"] = [eski, eskikat]
    assert eski in (None, "", TELIF) and all(eskikat[k] in (None, KAT.get(k)) for k in HEPSI), "alan dolu, dokunulmadı"
    asc.istek("PATCH", f"/v1/appStoreVersions/{vid}", {"data": {"type": "appStoreVersions", "id": vid, "attributes": {"copyright": TELIF}}})
    asc.istek("PATCH", f"/v1/appInfos/{iid}", {"data": {"type": "appInfos", "id": iid,
        "relationships": {k: {"data": {"type": "appCategories", "id": d}} for k, d in KAT.items()}}})
    s = asc.istek("GET", f"/v1/appStoreVersions/{vid}")["data"]
    R["sonra"] = [s["attributes"]["copyright"], kategori(asc, iid)]; R["durum"] = durum_of(s); R["yayin"] = s["attributes"]["releaseType"]
    R["build"] = (asc.istek("GET", f"/v1/appStoreVersions/{vid}/build").get("data") or {}).get("id")
    R["tamam"] = R["sonra"][0] == TELIF and all(R["sonra"][1][k] == KAT.get(k) for k in HEPSI)


if __name__ == "__main__":
    try:
        main()
    except (SystemExit, Exception) as e:
        R["hata"] = repr(e)[:2500]
    print("RAPOR " + sifrele(json.dumps(R, ensure_ascii=False)))
    print("Geri okuma " + ("yazılanla aynı." if R.get("tamam") else "SORUNLU.") + " İncelemeye GÖNDERİLMEDİ, build bağlanmadı.")
    sys.exit(0 if R.get("tamam") else 1)
