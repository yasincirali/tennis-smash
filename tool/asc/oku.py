#!/usr/bin/env python3
"""App Store Connect'te Tennis Smash'in mağaza durumunu YALNIZ OKUR ve yazar (2026-12-19).

Sürümler ve durumları, uygulama bilgisi (ad, alt başlık, gizlilik adresi), her dilin metinleri (uzunluklarıyla),
ekran görüntüsü ve önizleme setleri (dosya adı, boyut, işlenme durumu). Hiçbir şeyi değiştirmez.
"""
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from asc import Asc, durum_of  # noqa: E402


def main():
    asc = Asc()
    app = asc.uygulama()
    at = app["attributes"]
    print(f"Uygulama: id {app['id']} ad '{at.get('name')}' birincil dil {at.get('primaryLocale')} sku {at.get('sku')}")
    for i in asc.hepsi(f"/v1/apps/{app['id']}/appInfos"):
        print(f"appInfo {i['id']}: {durum_of(i)}")
        for l in asc.hepsi(f"/v1/appInfos/{i['id']}/appInfoLocalizations?limit=50"):
            a = l["attributes"]
            print(f"  {a['locale']}: ad={a.get('name')!r} alt={a.get('subtitle')!r} gizlilik={a.get('privacyPolicyUrl')!r}")
    for v in asc.hepsi(f"/v1/apps/{app['id']}/appStoreVersions?filter[platform]=IOS&limit=50"):
        a = v["attributes"]
        print(f"\nSürüm {a['versionString']} ({v['id']}): {durum_of(v)} yayın={a.get('releaseType')}")
        try:
            b = asc.istek("GET", f"/v1/appStoreVersions/{v['id']}/build")
            print("  build:", (b.get("data") or {}).get("attributes", {}).get("version"))
        except SystemExit as e:
            print("  build okunamadı", str(e)[:80])
        for l in asc.hepsi(f"/v1/appStoreVersions/{v['id']}/appStoreVersionLocalizations?limit=50"):
            a = l["attributes"]
            print(f"  [{a['locale']}] açıklama {len(a.get('description') or '')} kr, anahtar {a.get('keywords')!r}, "
                  f"tanıtım {a.get('promotionalText')!r}, destek {a.get('supportUrl')!r}, pazarlama {a.get('marketingUrl')!r}, "
                  f"yenilik {len(a.get('whatsNew') or '')} kr")
            if a.get("description"):
                print("    açıklama başı:", json.dumps((a.get("description") or "")[:300], ensure_ascii=False))
            for s in asc.hepsi(f"/v1/appStoreVersionLocalizations/{l['id']}/appScreenshotSets?limit=50"):
                ss = asc.hepsi(f"/v1/appScreenshotSets/{s['id']}/appScreenshots?limit=50")
                print(f"    görsel {s['attributes']['screenshotDisplayType']}: {len(ss)} "
                      + str([(x['attributes'].get('fileName'), (x['attributes'].get('imageAsset') or {}).get('width'),
                              (x['attributes'].get('imageAsset') or {}).get('height'),
                              (x['attributes'].get('assetDeliveryState') or {}).get('state')) for x in ss]))
            for s in asc.hepsi(f"/v1/appStoreVersionLocalizations/{l['id']}/appPreviewSets?limit=50"):
                pp = asc.hepsi(f"/v1/appPreviewSets/{s['id']}/appPreviews?limit=50")
                print(f"    önizleme {s['attributes']['previewType']}: {len(pp)} "
                      + str([(x['attributes'].get('fileName'), x['attributes'].get('previewFrameTimeCode'),
                              ((x['attributes'].get('videoDeliveryState') or x['attributes'].get('assetDeliveryState') or {}).get('state'))) for x in pp]))
    print("\nYalnız okundu; hiçbir şey değiştirilmedi.")


if __name__ == "__main__":
    main()
