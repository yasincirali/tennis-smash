#!/usr/bin/env python3
"""App Store Connect'te Tennis Smash 1.0'ın inceleme bölümünü ve gönderime engel alanları YALNIZ OKUR (2026-12-27).

Repo ve Actions günlüğü herkese açık: sonuç günlüğe açık yazılmaz, tek kullanımlık açık anahtarla (inceleme_acik.pem) şifrelenir.
İletişim bilgisi şifreli raporda bile maskelidir. Hiçbir şeyi değiştirmez.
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

R = {}
ILETISIM = ("contactFirstName", "contactLastName", "contactPhone", "contactEmail")


def sifrele(metin):
    a = serialization.load_pem_public_key((Path(__file__).resolve().parent / "inceleme_acik.pem").read_bytes())
    k = Fernet.generate_key()
    zarf = a.encrypt(k, padding.OAEP(mgf=padding.MGF1(hashes.SHA256()), algorithm=hashes.SHA256(), label=None))
    return base64.b64encode(zarf).decode() + "." + Fernet(k).encrypt(metin.encode()).decode()


def maske(k, v):
    if not v:
        return None
    if k == "contactPhone":
        return f"{v[:3]}…{v[-2:]} ({len(v)} hane)"
    if k == "contactEmail":
        return v[:2] + "…@" + v.split("@")[-1]
    return v


def al(asc, ad, yol):
    try:
        return asc.istek("GET", yol)
    except SystemExit as e:
        R.setdefault("okunamadi", {})[ad] = str(e)[:400]
        return {}


def ayrinti(d):
    if not d:
        return None
    a = dict(d.get("attributes", {}))
    for k in ILETISIM:
        a[k] = maske(k, a.get(k))
    a["demoAccountPassword"] = bool(a.get("demoAccountPassword"))
    return a


def oku(asc):
    app = asc.uygulama(); u = app["id"]; R["app"] = app["attributes"]
    d = al(asc, "beta", f"/v1/apps/{u}/betaAppReviewDetail").get("data"); R["beta_inceleme"] = ayrinti(d)
    R["fiyat"] = al(asc, "fiyat", f"/v1/apps/{u}/appPriceSchedule?include=manualPrices,baseTerritory")
    R["bulunurluk"] = al(asc, "bulunurluk", f"/v1/apps/{u}/appAvailabilityV2")
    R["iap"] = [x["attributes"] for x in al(asc, "iap", f"/v1/apps/{u}/inAppPurchasesV2?limit=50").get("data", [])]
    R["gameCenter"] = al(asc, "gc", f"/v1/apps/{u}/gameCenterDetail").get("data")
    R["build"] = [{k: x["attributes"].get(k) for k in ("version", "processingState", "expired", "usesNonExemptEncryption", "uploadedDate", "minOsVersion")}
                  for x in al(asc, "build", f"/v1/builds?filter[app]={u}&sort=-uploadedDate&limit=4").get("data", [])]
    R["onSurum"] = [x["attributes"] for x in al(asc, "on", f"/v1/apps/{u}/preReleaseVersions?limit=10").get("data", [])]
    R["gonderim"] = [x["attributes"] for x in al(asc, "gonderim", f"/v1/reviewSubmissions?filter[app]={u}&limit=10").get("data", [])]
    R["bilgi"] = []
    for i in asc.hepsi(f"/v1/apps/{u}/appInfos"):
        b = {"id": i["id"], "ozellik": i["attributes"]}
        for ad, yol in (("kategori", "primaryCategory"), ("kategori2", "secondaryCategory"), ("yas", "ageRatingDeclaration")):
            x = al(asc, ad, f"/v1/appInfos/{i['id']}/{yol}").get("data"); b[ad] = {"id": x["id"], "a": x.get("attributes")} if x else None
        b["diller"] = [x["attributes"] for x in asc.hepsi(f"/v1/appInfos/{i['id']}/appInfoLocalizations?limit=50")]
        R["bilgi"].append(b)
    R["surum"] = []
    for v in asc.hepsi(f"/v1/apps/{u}/appStoreVersions?filter[platform]=IOS&limit=20"):
        s = {"id": v["id"], "ozellik": v["attributes"]}
        x = al(asc, "surum_build", f"/v1/appStoreVersions/{v['id']}/build").get("data"); s["build"] = x and x["attributes"].get("version")
        x = al(asc, "inceleme", f"/v1/appStoreVersions/{v['id']}/appStoreReviewDetail").get("data"); s["inceleme"] = ayrinti(x)
        if x:
            s["ek"] = [y["attributes"].get("fileName") for y in al(asc, "ek", f"/v1/appStoreReviewDetails/{x['id']}/appStoreReviewAttachments").get("data", [])]
        s["gc"] = al(asc, "surum_gc", f"/v1/appStoreVersions/{v['id']}/gameCenterAppVersion").get("data")
        s["diller"] = []
        for l in asc.hepsi(f"/v1/appStoreVersions/{v['id']}/appStoreVersionLocalizations?limit=50"):
            a = dict(l["attributes"]); a["gorsel"] = {}
            for g in asc.hepsi(f"/v1/appStoreVersionLocalizations/{l['id']}/appScreenshotSets?limit=50"):
                a["gorsel"][g["attributes"]["screenshotDisplayType"]] = len(asc.hepsi(f"/v1/appScreenshotSets/{g['id']}/appScreenshots?limit=50"))
            s["diller"].append(a)
        R["surum"].append(s)
    # Hesaptaki öteki uygulamalarda dolu inceleme iletişimi var mı (maskeli).
    R["oteki"] = []
    for o in asc.hepsi("/v1/apps?limit=50"):
        if o["id"] == u:
            continue
        for v in asc.hepsi(f"/v1/apps/{o['id']}/appStoreVersions?limit=10")[:4]:
            x = al(asc, "oteki", f"/v1/appStoreVersions/{v['id']}/appStoreReviewDetail").get("data"); a = ayrinti(x) or {}
            R["oteki"].append({"app": o["attributes"].get("name"), "bundle": o["attributes"].get("bundleId"), "surum": v["attributes"].get("versionString"), "durum": durum_of(v),
                               **{k: a.get(k) for k in ILETISIM}, "demo": a.get("demoAccountRequired"), "telif": v["attributes"].get("copyright")})


if __name__ == "__main__":
    try:
        oku(Asc())
    except SystemExit as e:
        R["hata"] = str(e)[:1500]
    except Exception as e:  # günlük herkese açık: ayrıntı yalnız şifreli raporda
        R["hata"] = repr(e)[:1500]
    print("RAPOR " + sifrele(json.dumps(R, ensure_ascii=False)))
    print("Yalnız okundu; hiçbir şey değiştirilmedi." + (" Okuma yarım kaldı." if "hata" in R else ""))
