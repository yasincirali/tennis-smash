#!/usr/bin/env python3
"""Mağazadaki 6. ekran görüntüsünü (Dünya turu) yeni adlı haliyle değiştirir (2026-12-23, yasin: "Evet, görseli yükle").

Tek seferlik; birleştirilmez. Yalnız tr ve en-US, iPhone 6,9" ve iPad 13" setlerindeki 06.jpg değişir. Metinlere, öteki
görsellere, önizlemelere dokunmaz; incelemeye göndermez, build bağlamaz. --kuru yalnız okur.
Eskisi, yenisi işlenip 6. sıraya geçmeden silinmez. Yüklü dosyanın MD5'i yedekteki dosyayla aynı değilse hiç başlamaz.
"""
import hashlib
import json
import sys
import time
from pathlib import Path

from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parent))
from asc import Asc, DUZENLENEBILIR, durum_of  # noqa: E402
from magaza import DIL, GORSEL, parca_yukle  # noqa: E402

G = Path(__file__).resolve().parent / "gorsel6"
YEDEK = {}
for satir in (G / "eski.md5").read_text().split("\n"):
    if satir.strip():
        h, ad = satir.split()
        YEDEK[ad] = h


def md5(x):
    return x["attributes"].get("sourceFileChecksum")


def oku(asc, v):
    """Sürümün bütün dilleri: metin, görsel setleri, önizlemeler."""
    o = {}
    for l in asc.hepsi(f"/v1/appStoreVersions/{v['id']}/appStoreVersionLocalizations?limit=50"):
        e = {"id": l["id"], "metin": l["attributes"], "gorsel": {}, "onizleme": {}}
        for s in asc.hepsi(f"/v1/appStoreVersionLocalizations/{l['id']}/appScreenshotSets?limit=50"):
            e["gorsel"][s["attributes"]["screenshotDisplayType"]] = (s["id"], asc.hepsi(f"/v1/appScreenshotSets/{s['id']}/appScreenshots?limit=50"))
        for s in asc.hepsi(f"/v1/appStoreVersionLocalizations/{l['id']}/appPreviewSets?limit=50"):
            e["onizleme"][s["attributes"]["previewType"]] = [(p["id"], md5(p), p["attributes"].get("previewFrameTimeCode"))
                                                              for p in asc.hepsi(f"/v1/appPreviewSets/{s['id']}/appPreviews?limit=50")]
        o[l["attributes"]["locale"]] = e
    return o


def ozet(o, haric=()):
    """Değişmemesi gerekenlerin karşılaştırılabilir hali; haric: 6. sırası dışarıda bırakılacak (dil, tip) setleri."""
    r = {}
    for loc, e in o.items():
        g = {}
        for tip, (sid, ss) in e["gorsel"].items():
            g[tip] = [None if (loc, tip) in haric and i == 5 else (x["id"], x["attributes"].get("fileName"), md5(x)) for i, x in enumerate(ss)]
        r[loc] = {"metin": e["metin"], "gorsel": g, "onizleme": e["onizleme"]}
    return json.dumps(r, sort_keys=True, ensure_ascii=False)


def yaz(o):
    for loc, e in o.items():
        print(f"[{loc}] açıklama {len(e['metin'].get('description') or '')} kr; önizleme {e['onizleme']}")
        for tip, (_, ss) in e["gorsel"].items():
            print(f"  {tip}: " + ", ".join(f"{i + 1}:{x['attributes'].get('fileName')}/{(md5(x) or '?')[:8]}/"
                                             f"{(x['attributes'].get('assetDeliveryState') or {}).get('state')}" for i, x in enumerate(ss)))


def main():
    kuru = "--kuru" in sys.argv
    asc = Asc(); uyg = asc.uygulama()["id"]
    surum = [s for s in asc.hepsi(f"/v1/apps/{uyg}/appStoreVersions?filter[platform]=IOS&limit=50") if durum_of(s) in DUZENLENEBILIR]
    if len(surum) != 1 or surum[0]["attributes"]["versionString"] != "1.0":
        raise SystemExit(f"Beklenen tek düzenlenebilir sürüm 1.0 değil: {[(s['attributes']['versionString'], durum_of(s)) for s in surum]}")
    v = surum[0]; print("Sürüm 1.0", durum_of(v))
    once = oku(asc, v); print("ÖNCE"); yaz(once)

    # Bütün denetimler, ilk yazmadan önce
    isler, hata = [], []
    for d, loc in DIL.items():
        for boy, (tip, olcu) in GORSEL.items():
            f = G / d / boy / "06.jpg"; b = f.read_bytes(); y = hashlib.md5(b).hexdigest()
            assert Image.open(f).size == olcu, f
            sid, ss = once[loc]["gorsel"].get(tip, (None, []))
            if len(ss) != 9:
                hata.append(f"{loc} {tip}: {len(ss)} görsel var, 9 bekleniyordu"); continue
            if md5(ss[5]) == y:
                print(f"{loc} {tip}: 6. sıra zaten yeni"); continue
            for i, x in enumerate(ss):
                ad = f"{d}/{boy}/0{i + 1}.jpg"
                if md5(x) != YEDEK[ad]:
                    (hata if i == 5 else []).append(f"{loc} {tip} {i + 1}. sıra yedekteki {ad} değil ({md5(x)})")
                    print(f"UYARI {loc} {tip} {i + 1}. sıra yedekten farklı")
            isler.append((loc, tip, sid, ss, b, y))
    if hata:
        raise SystemExit("DURDU, hiçbir şey yazılmadı:\n" + "\n".join(hata))
    print("Değişecek set:", [(i[0], i[1]) for i in isler])
    if kuru:
        print("KURU: yalnız okundu."); return

    # 1) Dördünü de yükle, işlenmesini bekle; eskiler yerinde
    yeni = []
    for loc, tip, sid, ss, b, y in isler:
        j = asc.istek("POST", "/v1/appScreenshots", {"data": {"type": "appScreenshots", "attributes": {"fileName": "06.jpg", "fileSize": len(b)},
            "relationships": {"appScreenshotSet": {"data": {"type": "appScreenshotSets", "id": sid}}}}})["data"]
        yeni.append(j["id"]); print("yüklendi", loc, tip, j["id"])
        parca_yukle(j["attributes"].get("uploadOperations"), b, f"{loc} {tip}")
        asc.istek("PATCH", f"/v1/appScreenshots/{j['id']}", {"data": {"type": "appScreenshots", "id": j["id"],
            "attributes": {"uploaded": True, "sourceFileChecksum": y}}})
    son, bekle = time.time() + 25 * 60, set(yeni)
    while bekle and time.time() < son:
        time.sleep(15)
        for i in list(bekle):
            st = asc.istek("GET", f"/v1/appScreenshots/{i}")["data"]["attributes"].get("assetDeliveryState") or {}
            if st.get("state") == "COMPLETE":
                bekle.remove(i)
            elif st.get("state") == "FAILED":
                raise SystemExit(f"DURDU: {i} işlenemedi {st.get('errors')}; eskiler yerinde, yeniler setin sonunda")
    if bekle:
        raise SystemExit(f"DURDU: işlenmesi bitmedi {bekle}; eskiler yerinde, yeniler setin sonunda")

    # 2) Yeniyi 6. sıraya koy, eskisini sona al, sonra yalnız eskisini sil
    for (loc, tip, sid, ss, b, y), n in zip(isler, yeni):
        sira = [x["id"] for x in ss]; eski = sira[5]; sira[5] = n
        asc.istek("PATCH", f"/v1/appScreenshotSets/{sid}/relationships/appScreenshots",
                  {"data": [{"type": "appScreenshots", "id": i} for i in sira + [eski]]})
        gercek = [x["id"] for x in asc.hepsi(f"/v1/appScreenshotSets/{sid}/appScreenshots?limit=50")]
        if gercek != sira + [eski]:
            raise SystemExit(f"DURDU: {loc} {tip} sırası beklenen değil, eskisi silinmedi: {gercek}")
        asc.istek("DELETE", f"/v1/appScreenshots/{eski}"); print("değişti", loc, tip)

    # 3) Geri oku
    sonra = oku(asc, v); print("SONRA"); yaz(sonra)
    haric = {(i[0], i[1]) for i in isler}
    if ozet(once, haric) != ozet(sonra, haric):
        raise SystemExit("HATA: 6. görsel dışında bir şey değişti")
    for loc, tip, sid, ss, b, y in isler:
        x = sonra[loc]["gorsel"][tip][1]
        st = (x[5]["attributes"].get("assetDeliveryState") or {}).get("state")
        if len(x) != 9 or md5(x[5]) != y or st != "COMPLETE":
            raise SystemExit(f"HATA: {loc} {tip} 6. sıra beklenen değil ({len(x)}, {md5(x[5])}, {st})")
    print(f"TAMAM: {len(isler)} sette 6. görsel yeni ve işlenmiş; metinler, öteki sekiz görsel ve önizlemeler aynı. İncelemeye GÖNDERİLMEDİ, build bağlanmadı.")


if __name__ == "__main__":
    main()
