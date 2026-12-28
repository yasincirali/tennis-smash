#!/usr/bin/env python3
"""Tennis Smash 1.0'ın dört boş alanını yazar (2026-12-28, yasin: "Hepsini gir"): fiyat ücretsiz, Çin ve Vietnam dışında bütün
ülkeler, elle yayın, Game Center açık.

Her alan önce okunur; dolu ve başka türlüyse üstüne YAZILMAZ. Sonunda bosluk_oku.py ile geri okunur. İncelemeye GÖNDERMEZ, build
bağlamaz; yaş anketi, içerik hakları ve gizlilik etiketine dokunmaz. Günlük herkese açık: ayrıntı yalnız şifreli raporda.
"""
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import bosluk_oku  # noqa: E402
from asc import Asc, DUZENLENEBILIR, durum_of  # noqa: E402

KAPALI = {"CHN", "VNM"}
Y = {}


def veri(asc, yol):
    """Kaynak yoksa (404) None; başka hata olursa durur."""
    try:
        return asc.istek("GET", yol).get("data")
    except SystemExit as e:
        if "-> 404" in str(e).split("\n")[0]:
            return None
        raise


def bag(tip, no):
    return {"data": {"type": tip, "id": no}}


def fiyat(asc, u, v):
    # İlk koşuda (23:45) çizelge kaydı vardı ama içinde fiyat görünmüyordu: boşsa yazılır, içinde herhangi bir fiyat varsa dokunulmaz.
    c = veri(asc, f"/v1/apps/{u}/appPriceSchedule")
    if c:
        ham = {}
        for n in ("manualPrices", "automaticPrices"):
            j = asc.istek("GET", f"/v1/appPriceSchedules/{c['id']}/{n}?include=appPricePoint,territory&limit=200")
            ham[n] = [[x["id"], x["attributes"]] for x in j.get("data", [])][:3]
            ham[n + "_fiyat"] = sorted({x["attributes"].get("customerPrice") for x in j.get("included", []) if x["type"] == "appPricePoints"})
            ham[n + "_adet"] = len(j.get("data", []))
        Y["fiyat_ham"] = json.dumps(ham)
        if ham["manualPrices_adet"] or ham["automaticPrices_adet"]:
            return "çizelgede fiyat var, dokunulmadı"
    p = [x for x in asc.hepsi(f"/v1/apps/{u}/appPricePoints?filter[territory]=USA&limit=200") if float(x["attributes"]["customerPrice"]) == 0]
    if len(p) != 1:
        raise SystemExit(f"ücretsiz fiyat noktası tek değil: {len(p)}")
    asc.istek("POST", "/v1/appPriceSchedules", {
        "data": {"type": "appPriceSchedules", "relationships": {"app": bag("apps", u), "baseTerritory": bag("territories", "USA"),
                 "manualPrices": {"data": [{"type": "appPrices", "id": "${fiyat}"}]}}},
        "included": [{"type": "appPrices", "id": "${fiyat}", "attributes": {"startDate": None, "endDate": None},
                      "relationships": {"appPricePoint": bag("appPricePoints", p[0]["id"])}}]})
    return "yazıldı"


def ulkeler(asc, u, v):
    if veri(asc, f"/v1/apps/{u}/appAvailabilityV2"):
        return "zaten var, dokunulmadı"
    t = [x["id"] for x in asc.hepsi("/v1/territories?limit=200")]
    if not KAPALI <= set(t) or len(t) < 170:
        raise SystemExit(f"ülke listesi beklenen gibi değil: {len(t)}")
    asc.istek("POST", "/v2/appAvailabilities", {
        "data": {"type": "appAvailabilities", "attributes": {"availableInNewTerritories": True},
                 "relationships": {"app": bag("apps", u),
                                   "territoryAvailabilities": {"data": [{"type": "territoryAvailabilities", "id": "${" + k + "}"} for k in t]}}},
        "included": [{"type": "territoryAvailabilities", "id": "${" + k + "}", "attributes": {"available": k not in KAPALI},
                      "relationships": {"territory": bag("territories", k)}} for k in t]})
    return "yazıldı"


def yayin(asc, u, v):
    r = v["attributes"].get("releaseType")
    if r == "MANUAL":
        return "zaten elle"
    if r != "AFTER_APPROVAL":
        return f"beklenmeyen değer, dokunulmadı: {r}"
    asc.istek("PATCH", f"/v1/appStoreVersions/{v['id']}", {"data": {"type": "appStoreVersions", "id": v["id"], "attributes": {"releaseType": "MANUAL"}}})
    return "yazıldı"


def gameCenter(asc, u, v):
    if not veri(asc, f"/v1/apps/{u}/gameCenterDetail"):
        asc.istek("POST", "/v1/gameCenterDetails", {"data": {"type": "gameCenterDetails", "relationships": {"app": bag("apps", u)}}})
    g = veri(asc, f"/v1/appStoreVersions/{v['id']}/gameCenterAppVersion")
    if not g:
        g = asc.istek("POST", "/v1/gameCenterAppVersions", {"data": {"type": "gameCenterAppVersions",
                      "relationships": {"appStoreVersion": bag("appStoreVersions", v["id"])}}})["data"]
    if not g["attributes"].get("enabled"):
        asc.istek("PATCH", f"/v1/gameCenterAppVersions/{g['id']}", {"data": {"type": "gameCenterAppVersions", "id": g["id"], "attributes": {"enabled": True}}})
    return "yazıldı"


def main():
    asc = Asc(); u = asc.uygulama()["id"]
    v = [s for s in asc.hepsi(f"/v1/apps/{u}/appStoreVersions?filter[platform]=IOS&limit=50") if durum_of(s) in DUZENLENEBILIR]
    if len(v) != 1 or v[0]["attributes"]["versionString"] != "1.0":
        raise SystemExit("düzenlenebilir 1.0 sürümü tek değil")
    for is_ in (fiyat, ulkeler, yayin, gameCenter):
        try:
            Y[is_.__name__] = is_(asc, u, v[0])
        except SystemExit as e:   # biri takılırsa ötekiler sürer
            Y[is_.__name__] = "OLMADI " + str(e)[:1500]
    bosluk_oku.R["yazma"] = Y
    bosluk_oku.oku(asc)


if __name__ == "__main__":
    try:
        main()
    except SystemExit as e:
        bosluk_oku.R["hata"] = str(e)[:1500]
    except Exception as e:
        bosluk_oku.R["hata"] = repr(e)[:1500]
    print("RAPOR " + bosluk_oku.sifrele(json.dumps(bosluk_oku.R, ensure_ascii=False)))
    print("İncelemeye GÖNDERİLMEDİ, build bağlanmadı.")
    if "hata" in bosluk_oku.R or any(x.startswith("OLMADI") for x in Y.values()):
        sys.exit("En az bir adım tamamlanmadı (ayrıntı şifreli raporda).")
