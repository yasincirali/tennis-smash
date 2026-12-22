#!/usr/bin/env python3
# AdMob eklentisini derlemeye ekler (2026-12-22, yasin: "AdMob'u ekle"; "kimlik gelene kadar reklam kapalı"). ios-testflight.yml
# Unity adımından önce çağırır. Game/ReklamKimlik.cs'teki iki kimlik de doluysa Packages/manifest.json'a Google Mobile Ads 11.6.0'ı
# (OpenUPM, Birdie Smash ile aynı sürüm) ve kaynağını, Assets/csc.rsp'ye TS_ADMOB tanımını yazar; boşsa hiçbir şey değişmez.
# Neden manifest'te sabit değil: eklenti uygulama kimliği olmadan açılışta uygulamayı kapatır ve boşuna boyut ekler.
# Biri dolu biri boş ya da biçimi yanlışsa hata verir (yarım ayarla derleme çıkmasın).
import json, os, re, sys
K = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'unity', 'TennisSmash')
src = open(os.path.join(K, 'Assets/TennisSmash/Game/ReklamKimlik.cs'), encoding='utf8').read()
def al(ad): return re.search(r'const string ' + ad + r' = "([^"]*)"', src).group(1)
uyg, odul = al('UYGULAMA'), al('ODULLU')
if not uyg and not odul: print('Reklam kimlikleri boş: eklenti eklenmedi, reklam kapalı.'); sys.exit(0)
if not re.fullmatch(r'ca-app-pub-\d+~\d+', uyg) or not re.fullmatch(r'ca-app-pub-\d+/\d+', odul):
    print('::error::Reklam kimlikleri eksik ya da biçimi yanlış (Game/ReklamKimlik.cs)'); sys.exit(1)
m = os.path.join(K, 'Packages/manifest.json'); d = json.load(open(m, encoding='utf8'))
d['dependencies']['com.google.ads.mobile'] = '11.6.0'
d['scopedRegistries'] = [r for r in d.get('scopedRegistries', []) if r.get('url') != 'https://package.openupm.com'] + [
    {'name': 'package.openupm.com', 'url': 'https://package.openupm.com', 'scopes': ['com.google.ads.mobile', 'com.google.external-dependency-manager']}]
json.dump(d, open(m, 'w', encoding='utf8'), indent=2, ensure_ascii=False)
rsp = os.path.join(K, 'Assets/csc.rsp'); t = open(rsp, encoding='utf8').read() if os.path.exists(rsp) else ''
if 'TS_ADMOB' not in t: open(rsp, 'w', encoding='utf8').write(t + '-define:TS_ADMOB\n')
print('AdMob eklentisi eklendi (com.google.ads.mobile 11.6.0), TS_ADMOB tanımlı.')
