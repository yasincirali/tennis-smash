#!/usr/bin/env python3
# Ses kaynaklarını indirir (uret.py'nin girdisi): python3 tool/ses/indir.py <klasör>
# Freesound'un asıl WAV dosyaları giriş ister; burada sitenin herkese açık yüksek kaliteli önizlemesi (Ogg, ~190 kb/sn) alınır.
# Lisanslar her sesin kendi sayfasından okundu (README.md). Yeni ses eklerken önce sayfasındaki lisansa bak: CC0 ya da CC BY dışında olan eklenmez.
# Lisans yetmez: kaydı yükleyenin kendisinin çektiği sayfadan anlaşılmalı; yayından, videodan ya da oyundan alınmış görünen eklenmez.
import os, subprocess, sys, urllib.request
FS = {
    88502: '88502_357009-hq.ogg',
    170505: '170505_1480854-hq.ogg',
    171462: '171462_1648170-hq.ogg',
    245428: '245428_2733790-hq.ogg',
    264469: '264469_1042839-hq.ogg',
    270402: '270402_5123851-hq.ogg',
    270403: '270403_5123851-hq.ogg',
    270404: '270404_5123851-hq.ogg',
    270405: '270405_5123851-hq.ogg',
    277019: '277019_1402315-hq.ogg',
    277021: '277021_1402315-hq.ogg',
    277022: '277022_1402315-hq.ogg',
    319209: '319209_3443504-hq.ogg',
    324594: '324594_2506290-hq.ogg',
    333387: '333387_5884138-hq.ogg',
    338122: '338122_2527347-hq.ogg',
    379996: '379996_138-hq.ogg',
    394355: '394355_7456140-hq.ogg',
    462362: '462362_9159316-hq.ogg',
    594449: '594449_12596088-hq.ogg',
    654083: '654083_12932169-hq.ogg',
    654085: '654085_12932169-hq.ogg',
    662258: '662258_4980667-hq.ogg',
    662263: '662263_4980667-hq.ogg',
    662264: '662264_4980667-hq.ogg',
    662265: '662265_4980667-hq.ogg',
    662266: '662266_4980667-hq.ogg',
    662267: '662267_4980667-hq.ogg',
    662268: '662268_4980667-hq.ogg',
    662269: '662269_4980667-hq.ogg',
    662270: '662270_4980667-hq.ogg',
    788265: '788265_16382061-hq.ogg',
    800337: '800337_17220861-hq.ogg',
}
GIT = {'Meta-open-sound': ('https://github.com/facebookincubator/Meta-open-sound', 'a35af6c'), 'VCSL': ('https://github.com/sgossner/VCSL', '7f9e4b5')}
if __name__ == '__main__':
    k = sys.argv[1]; os.makedirs(os.path.join(k, 'fs'), exist_ok=True)
    for no, ad in FS.items():
        f = os.path.join(k, 'fs', '%d.ogg' % no)
        if not os.path.exists(f): print(no); urllib.request.urlretrieve('https://cdn.freesound.org/previews/%d/%s' % (no // 1000, ad), f + '.t'); os.rename(f + '.t', f)
    for ad, (url, surum) in GIT.items():
        d = os.path.join(k, ad)
        if not os.path.exists(d): subprocess.run(['git', 'clone', '--filter=blob:none', url, d], check=True); subprocess.run(['git', '-C', d, 'checkout', '-q', surum], check=True)
