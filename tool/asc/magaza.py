#!/usr/bin/env python3
"""Tennis Smash mağaza sayfasını App Store Connect'teki düzenlenebilir sürüme yazar (2026-12-19).

yasin: "tennis için oyun içi görseller ve oluşturduğun tanıtım videosunu yükle appstore connecte mağaza metinlerini de doldur".
- Metinler: store_listing/<tr|en>/{name,subtitle,keywords,promotional_text_*,description}.txt; reklam / satın alma sözünün hali
  store_listing/odeme.txt'ten (metin.py). Ad ve alt başlık uygulama bilgisine
  (appInfo), diğerleri sürüme. Dil yoksa eklenir (tr). Gizlilik ve destek adresine DOKUNMAZ (repoda yok, yasin'in kararı).
- Görseller: store_listing/gorsel/<tr|en>/{iphone69,ipad13}/*.jpg -> APP_IPHONE_67 (1320x2868), APP_IPAD_PRO_3GEN_129 (2064x2752).
  Var olan görseller SİLİNMEZ; aynı adlı dosya varsa atlanır, sette 10'dan fazla olacaksa o set hiç yüklenmez.
- Önizleme: store_listing/onizleme/A_<tr|en>.mp4 -> IPHONE_67 (886x1920). Var olan silinmez; sette 3 varsa atlanır.
İncelemeye GÖNDERMEZ, build bağlamaz; fiyat, yaş sınırı, gizlilik etiketi ve yayın ayarına dokunmaz.
--kuru: yalnız okur ve ne yapacağını yazar.
"""
import argparse
import hashlib
import os
import sys
import time
from pathlib import Path

import requests

sys.path.insert(0, str(Path(__file__).resolve().parent))
from asc import Asc, DUZENLENEBILIR, durum_of  # noqa: E402
from metin import SINIR, denetle, hal, oku  # noqa: E402

KOK = Path(__file__).resolve().parents[2] / "store_listing"
DIL = {"tr": "tr", "en": "en-US"}
GORSEL = {"iphone69": ("APP_IPHONE_67", (1320, 2868)), "ipad13": ("APP_IPAD_PRO_3GEN_129", (2064, 2752))}
ONIZLEME_TIP = "IPHONE_67"
POSTER = os.environ.get("POSTER", "00:00:01:00")


def parca_yukle(ops, b, ne):
    for op in ops or []:
        bas, uz = op["offset"], op["length"]
        h = {x["name"]: x["value"] for x in op.get("requestHeaders", [])}
        for deneme in range(4):
            r = requests.request(op["method"], op["url"], data=b[bas:bas + uz], headers=h, timeout=300)
            if r.status_code < 300:
                break
            time.sleep(5 * (deneme + 1))
        if r.status_code >= 300:
            raise SystemExit(f"{ne}: parça yüklenemedi: {r.status_code}")


def main():
    ap = argparse.ArgumentParser(); ap.add_argument("--kuru", action="store_true"); a = ap.parse_args()
    kuru = a.kuru
    from PIL import Image

    # Yerel her şeyi baştan doğrula.
    if denetle():
        raise SystemExit("Mağaza metni hatalı: " + "; ".join(denetle()))
    print("Reklam ve satın alma sözü:", hal())
    metin, gorsel, video = {}, {}, {}
    for d in DIL:
        m = {k: oku(d, k) for k in SINIR}
        for k, s in SINIR.items():
            n = len(m[k].encode("utf-8")) if k == "keywords" else len(m[k])
            assert 0 < n <= s, f"{d}/{k}: {n} (sınır {s})"
        metin[d] = m
        for boy, (_, olcu) in GORSEL.items():
            fl = sorted((KOK / "gorsel" / d / boy).glob("*.jpg")) + sorted((KOK / "gorsel" / d / boy).glob("*.png"))
            for f in fl:
                assert Image.open(f).size == olcu, f"{f}: {Image.open(f).size} != {olcu}"
            assert len(fl) <= 10, f"{d}/{boy}: {len(fl)} > 10"
            gorsel[(d, boy)] = fl
        v = KOK / "onizleme" / f"A_{d}.mp4"
        video[d] = v if v.is_file() else None
    print("Yerel:", {d: {k: len(v) for k, v in m.items()} for d, m in metin.items()},
          {f"{d}/{b}": len(f) for (d, b), f in gorsel.items()}, {d: (v.name if v else None) for d, v in video.items()})

    asc = Asc(); app = asc.uygulama(); uyg = app["id"]
    surumler = asc.hepsi(f"/v1/apps/{uyg}/appStoreVersions?filter[platform]=IOS&limit=50")
    acik = [s for s in surumler if durum_of(s) in DUZENLENEBILIR]
    if len(acik) != 1:
        raise SystemExit(f"Düzenlenebilir sürüm tek değil: {[(s['attributes']['versionString'], durum_of(s)) for s in surumler]}")
    v = acik[0]; print(f"Hedef sürüm {v['attributes']['versionString']} ({durum_of(v)})")
    bilgi = [i for i in asc.hepsi(f"/v1/apps/{uyg}/appInfos") if durum_of(i) in DUZENLENEBILIR]
    if not bilgi:
        raise SystemExit("Düzenlenebilir uygulama bilgisi yok")
    bilgi = bilgi[0]

    # 1) Uygulama bilgisi: ad, alt başlık
    bl = {x["attributes"]["locale"]: x for x in asc.hepsi(f"/v1/appInfos/{bilgi['id']}/appInfoLocalizations?limit=50")}
    for d, loc in DIL.items():
        m = metin[d]; x = bl.get(loc)
        if x is None:
            print(f"[{loc}] uygulama bilgisi dili eklenecek: ad {m['name']!r}, alt başlık {m['subtitle']!r}")
            if not kuru:
                asc.istek("POST", "/v1/appInfoLocalizations", {"data": {"type": "appInfoLocalizations",
                    "attributes": {"locale": loc, "name": m["name"], "subtitle": m["subtitle"]},
                    "relationships": {"appInfo": {"data": {"type": "appInfos", "id": bilgi["id"]}}}}})
        else:
            at = x["attributes"]; deg = {}
            if at.get("name") != m["name"]:
                deg["name"] = m["name"]
            if at.get("subtitle") != m["subtitle"]:
                deg["subtitle"] = m["subtitle"]
            print(f"[{loc}] uygulama bilgisi: ad {at.get('name')!r} -> {m['name']!r}, alt {at.get('subtitle')!r} -> {m['subtitle']!r}"
                  + ("" if deg else " (aynı)"))
            if deg and not kuru:
                asc.istek("PATCH", f"/v1/appInfoLocalizations/{x['id']}",
                          {"data": {"type": "appInfoLocalizations", "id": x["id"], "attributes": deg}})

    # 2) Sürüm metinleri
    def vlok():
        return {x["attributes"]["locale"]: x for x in
                asc.hepsi(f"/v1/appStoreVersions/{v['id']}/appStoreVersionLocalizations?limit=50")}
    vl = vlok()
    for d, loc in DIL.items():
        m = metin[d]
        alan = {"description": m["description"], "keywords": m["keywords"], "promotionalText": m["promotional_text"]}
        x = vl.get(loc)
        if x is None:
            print(f"[{loc}] sürüm dili eklenecek: açıklama {len(m['description'])} kr")
            if not kuru:
                asc.istek("POST", "/v1/appStoreVersionLocalizations", {"data": {"type": "appStoreVersionLocalizations",
                    "attributes": dict(alan, locale=loc),
                    "relationships": {"appStoreVersion": {"data": {"type": "appStoreVersions", "id": v["id"]}}}}})
        else:
            at = x["attributes"]
            deg = {k: val for k, val in alan.items() if (at.get(k) or "").strip() != val}
            dolu = [k for k in deg if (at.get(k) or "").strip()]
            print(f"[{loc}] sürüm metni: değişecek {sorted(deg)}" + (f", ÜZERİNE YAZILACAK DOLU ALAN {dolu}" if dolu else ""))
            if deg and not kuru:
                asc.istek("PATCH", f"/v1/appStoreVersionLocalizations/{x['id']}",
                          {"data": {"type": "appStoreVersionLocalizations", "id": x["id"], "attributes": deg}})
    if not kuru:
        vl = vlok()

    # 3) Görseller ve önizleme
    bekle_g, bekle_p = [], []
    for d, loc in DIL.items():
        x = vl.get(loc)
        if x is None:
            print(f"[{loc}] (kuru) sürüm dili henüz yok; görsel ve önizleme dil eklenince yüklenir")
            continue
        setler = {s["attributes"]["screenshotDisplayType"]: s for s in
                  asc.hepsi(f"/v1/appStoreVersionLocalizations/{x['id']}/appScreenshotSets?limit=50")}
        for boy, (tip, _) in GORSEL.items():
            fl = gorsel[(d, boy)]
            if not fl:
                print(f"[{loc}] {tip}: yerelde görsel yok, atlandı")
                continue
            s = setler.get(tip)
            var = asc.hepsi(f"/v1/appScreenshotSets/{s['id']}/appScreenshots?limit=50") if s else []
            adlar = {e["attributes"].get("fileName") for e in var}
            yeni = [f for f in fl if f.name not in adlar]
            if len(var) + len(yeni) > 10:
                print(f"[{loc}] {tip}: sette {len(var)} var, {len(yeni)} eklenince 10'u aşar, HİÇ YÜKLENMEDİ (silme yasin'in kararı)")
                continue
            print(f"[{loc}] {tip}: sette {len(var)} var, {len(yeni)} eklenecek {[f.name for f in yeni]}")
            if kuru or not yeni:
                continue
            if not s:
                s = asc.istek("POST", "/v1/appScreenshotSets", {"data": {"type": "appScreenshotSets",
                    "attributes": {"screenshotDisplayType": tip},
                    "relationships": {"appStoreVersionLocalization": {"data": {"type": "appStoreVersionLocalizations", "id": x["id"]}}}}})["data"]
            idler = [e["id"] for e in var]
            for f in yeni:
                b = f.read_bytes()
                j = asc.istek("POST", "/v1/appScreenshots", {"data": {"type": "appScreenshots",
                    "attributes": {"fileName": f.name, "fileSize": len(b)},
                    "relationships": {"appScreenshotSet": {"data": {"type": "appScreenshotSets", "id": s["id"]}}}}})
                sid = j["data"]["id"]
                parca_yukle(j["data"]["attributes"].get("uploadOperations"), b, f.name)
                asc.istek("PATCH", f"/v1/appScreenshots/{sid}", {"data": {"type": "appScreenshots", "id": sid,
                    "attributes": {"uploaded": True, "sourceFileChecksum": hashlib.md5(b).hexdigest()}}})
                idler.append(sid); bekle_g.append((loc, tip, f.name, sid))
            asc.istek("PATCH", f"/v1/appScreenshotSets/{s['id']}/relationships/appScreenshots",
                      {"data": [{"type": "appScreenshots", "id": i} for i in idler]})
        f = video[d]
        if not f:
            print(f"[{loc}] önizleme: yerelde video yok")
            continue
        psetler = {s["attributes"]["previewType"]: s for s in
                   asc.hepsi(f"/v1/appStoreVersionLocalizations/{x['id']}/appPreviewSets?limit=50")}
        s = psetler.get(ONIZLEME_TIP)
        var = asc.hepsi(f"/v1/appPreviewSets/{s['id']}/appPreviews?limit=50") if s else []
        ayni = [p for p in var if p["attributes"].get("fileName") == f.name]
        if ayni:
            p = ayni[0]
            if p["attributes"].get("previewFrameTimeCode") != POSTER:
                # Apple ilk işlemede kapağı varsayılan 5. saniyeye koyuyor (2026-12-19 koşusu); işlendikten sonra düzeltilir.
                print(f"[{loc}] önizleme {f.name} zaten var; kapak {p['attributes'].get('previewFrameTimeCode')} -> {POSTER}")
                if not kuru:
                    asc.istek("PATCH", f"/v1/appPreviews/{p['id']}", {"data": {"type": "appPreviews", "id": p["id"],
                        "attributes": {"previewFrameTimeCode": POSTER}}})
            else:
                print(f"[{loc}] önizleme {f.name} zaten var, atlandı")
            continue
        if len(var) >= 3:
            print(f"[{loc}] önizleme setinde 3 video var, yer yok, atlandı")
            continue
        print(f"[{loc}] önizleme {f.name} ({f.stat().st_size // 1048576} MB) {ONIZLEME_TIP} setine {len(var) + 1}. olarak eklenecek, kapak {POSTER}")
        if kuru:
            continue
        if not s:
            s = asc.istek("POST", "/v1/appPreviewSets", {"data": {"type": "appPreviewSets", "attributes": {"previewType": ONIZLEME_TIP},
                "relationships": {"appStoreVersionLocalization": {"data": {"type": "appStoreVersionLocalizations", "id": x["id"]}}}}})["data"]
        b = f.read_bytes()
        j = asc.istek("POST", "/v1/appPreviews", {"data": {"type": "appPreviews",
            "attributes": {"fileName": f.name, "fileSize": len(b), "mimeType": "video/mp4", "previewFrameTimeCode": POSTER},
            "relationships": {"appPreviewSet": {"data": {"type": "appPreviewSets", "id": s["id"]}}}}})
        pid = j["data"]["id"]
        parca_yukle(j["data"]["attributes"].get("uploadOperations"), b, f.name)
        asc.istek("PATCH", f"/v1/appPreviews/{pid}", {"data": {"type": "appPreviews", "id": pid,
            "attributes": {"uploaded": True, "sourceFileChecksum": hashlib.md5(b).hexdigest()}}})
        bekle_p.append((loc, f.name, pid))

    # 4) İşlenmeyi bekle (en çok 25 dk)
    son = time.time() + 25 * 60
    while (bekle_g or bekle_p) and time.time() < son:
        time.sleep(20)
        for t in list(bekle_g):
            st = asc.istek("GET", f"/v1/appScreenshots/{t[3]}")["data"]["attributes"].get("assetDeliveryState") or {}
            if st.get("state") in ("COMPLETE", "FAILED"):
                print(f"  görsel {t[0]} {t[1]} {t[2]}: {st.get('state')} {st.get('errors') or ''}"); bekle_g.remove(t)
        for t in list(bekle_p):
            at = asc.istek("GET", f"/v1/appPreviews/{t[2]}")["data"]["attributes"]
            st = at.get("videoDeliveryState") or at.get("assetDeliveryState") or {}
            if st.get("state") in ("COMPLETE", "FAILED"):
                print(f"  önizleme {t[0]} {t[1]}: {st.get('state')} {st.get('errors') or ''}"); bekle_p.remove(t)
    for t in bekle_g + bekle_p:
        print("  hâlâ işleniyor:", t[:3])
    print("İncelemeye GÖNDERİLMEDİ, build bağlanmadı.")


if __name__ == "__main__":
    main()
