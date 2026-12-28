#!/usr/bin/env python3
"""App Store Connect'te Tennis Smash 1.0'ın boş kalan alanlarını YALNIZ OKUR (2026-12-28; inceleme_oku.py'den kısaltıldı).

Repo ve Actions günlüğü herkese açık: sonuç tek kullanımlık açık anahtarla (bosluk_acik.pem) şifrelenir. İletişim bilgisi hiç
okunmaz, yalnız dolu/boş yazılır. Aynı hesaptaki yayındaki oyunların yaş, hak, fiyat ve ülke seçimi örnek diye okunur.
"""
import base64
import json
import sys
from pathlib import Path

from cryptography.fernet import Fernet
from cryptography.hazmat.primitives import hashes, serialization
from cryptography.hazmat.primitives.asymmetric import padding

sys.path.insert(0, str(Path(__file__).resolve().parent))
from asc import Asc, durum_of  # noqa: E402

R = {"okunamadi": {}}


def sifrele(metin):
    a = serialization.load_pem_public_key((Path(__file__).resolve().parent / "bosluk_acik.pem").read_bytes())
    k = Fernet.generate_key()
    zarf = a.encrypt(k, padding.OAEP(mgf=padding.MGF1(hashes.SHA256()), algorithm=hashes.SHA256(), label=None))
    return base64.b64encode(zarf).decode() + "." + Fernet(k).encrypt(metin.encode()).decode()


def al(asc, ad, yol):
    try:
        return asc.istek("GET", yol)
    except SystemExit as e:
        R["okunamadi"][ad] = str(e)[:300]
        return {}


def ortak(asc, app, ad):
    u = app["id"]
    o = {"ozellik": app["attributes"]}
    f = al(asc, ad + ".fiyat", f"/v1/apps/{u}/appPriceSchedule?include=manualPrices,baseTerritory")
    o["fiyat"] = {"var": bool(f.get("data")), "dahil": [(x["type"], x["id"], x.get("attributes")) for x in f.get("included", [])][:10]}
    if f.get("data"):
        m = al(asc, ad + ".fiyat2", f"/v1/appPriceSchedules/{f['data']['id']}/manualPrices?include=appPricePoint,territory&limit=20")
        o["fiyat"]["puan"] = [(x["type"], x["id"][:60], x.get("attributes")) for x in m.get("included", [])]
    b = al(asc, ad + ".ulke", f"/v1/apps/{u}/appAvailabilityV2").get("data")
    o["ulke"] = b and b.get("attributes")
    if b:
        t = asc.hepsi(f"/v2/appAvailabilities/{b['id']}/territoryAvailabilities?limit=200&include=territory")
        acik = [x for x in t if x["attributes"].get("available")]
        kapali = [x for x in t if not x["attributes"].get("available")]
        o["ulke_acik"] = len(acik)
        o["ulke_kapali"] = [(x.get("relationships", {}).get("territory", {}).get("data") or {}).get("id") for x in kapali]
    o["bilgi"] = []
    for i in asc.hepsi(f"/v1/apps/{u}/appInfos"):
        k = {"durum": durum_of(i), "ozellik": i["attributes"]}
        for n, y in (("kategori", "primaryCategory"), ("alt1", "primarySubcategoryOne"), ("alt2", "primarySubcategoryTwo"),
                     ("kategori2", "secondaryCategory"), ("yas", "ageRatingDeclaration")):
            x = al(asc, f"{ad}.{n}", f"/v1/appInfos/{i['id']}/{y}").get("data")
            k[n] = x and (x.get("attributes") if n == "yas" else x["id"])
        k["diller"] = [x["attributes"] for x in asc.hepsi(f"/v1/appInfos/{i['id']}/appInfoLocalizations?limit=50")]
        o["bilgi"].append(k)
    return o


def oku(asc):
    app = asc.uygulama(); u = app["id"]
    R["tennis"] = ortak(asc, app, "tennis")
    R["iap"] = [x["attributes"] for x in al(asc, "iap", f"/v1/apps/{u}/inAppPurchasesV2?limit=50").get("data", [])]
    R["eula"] = al(asc, "eula", f"/v1/apps/{u}/endUserLicenseAgreement").get("data") is not None
    R["erisilebilirlik"] = [x["attributes"] for x in al(asc, "eris", f"/v1/apps/{u}/accessibilityDeclarations").get("data", [])]
    g = al(asc, "gc", f"/v1/apps/{u}/gameCenterDetail").get("data")
    R["gameCenter"] = g and g.get("attributes")
    if g:
        for n in ("gameCenterAchievements", "gameCenterLeaderboards"):
            R[n] = [x["attributes"] for x in al(asc, n, f"/v1/gameCenterDetails/{g['id']}/{n}?limit=50").get("data", [])]
    R["build"] = [{k: x["attributes"].get(k) for k in ("version", "processingState", "expired", "usesNonExemptEncryption", "uploadedDate", "minOsVersion")}
                  for x in al(asc, "build", f"/v1/builds?filter[app]={u}&sort=-uploadedDate&limit=4").get("data", [])]
    R["onSurum"] = [x["attributes"] for x in al(asc, "on", f"/v1/apps/{u}/preReleaseVersions?limit=10").get("data", [])]
    R["gonderim"] = [x["attributes"] for x in al(asc, "gonderim", f"/v1/reviewSubmissions?filter[app]={u}&limit=10").get("data", [])]
    R["surum"] = []
    for v in asc.hepsi(f"/v1/apps/{u}/appStoreVersions?filter[platform]=IOS&limit=20"):
        s = {"ozellik": v["attributes"]}
        x = al(asc, "surum_build", f"/v1/appStoreVersions/{v['id']}/build").get("data"); s["build"] = x and x["attributes"].get("version")
        x = al(asc, "inceleme", f"/v1/appStoreVersions/{v['id']}/appStoreReviewDetail").get("data")
        a = (x or {}).get("attributes", {})
        s["inceleme"] = {k: (bool(w) if k != "notes" else len(w or "")) for k, w in a.items()}
        s["gc"] = al(asc, "surum_gc", f"/v1/appStoreVersions/{v['id']}/gameCenterAppVersion").get("data")
        s["diller"] = []
        for l in asc.hepsi(f"/v1/appStoreVersions/{v['id']}/appStoreVersionLocalizations?limit=50"):
            a = dict(l["attributes"]); a["gorsel"] = {}; a["onizleme"] = {}
            for g in asc.hepsi(f"/v1/appStoreVersionLocalizations/{l['id']}/appScreenshotSets?limit=50"):
                a["gorsel"][g["attributes"]["screenshotDisplayType"]] = len(asc.hepsi(f"/v1/appScreenshotSets/{g['id']}/appScreenshots?limit=50"))
            for g in asc.hepsi(f"/v1/appStoreVersionLocalizations/{l['id']}/appPreviewSets?limit=50"):
                a["onizleme"][g["attributes"]["previewType"]] = len(asc.hepsi(f"/v1/appPreviewSets/{g['id']}/appPreviews?limit=50"))
            s["diller"].append(a)
        R["surum"].append(s)
    R["oteki"] = {}
    for o in asc.hepsi("/v1/apps?limit=50"):
        if o["id"] != u and "smash" in (o["attributes"].get("name") or "").lower():
            R["oteki"][o["attributes"]["name"]] = ortak(asc, o, o["attributes"]["name"])


if __name__ == "__main__":
    try:
        oku(Asc())
    except SystemExit as e:
        R["hata"] = str(e)[:1500]
    except Exception as e:  # günlük herkese açık: ayrıntı yalnız şifreli raporda
        R["hata"] = repr(e)[:1500]
    print("RAPOR " + sifrele(json.dumps(R, ensure_ascii=False)))
    print("Yalnız okundu; hiçbir şey değiştirilmedi." + (" Okuma yarım kaldı." if "hata" in R else ""))
