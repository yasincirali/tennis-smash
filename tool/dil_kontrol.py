#!/usr/bin/env python3
# Dil denetimi (2026-12-18, yasin: "Oyuncuya görünen her yeni metin oyunun desteklediği tüm dillerde olsun").
# Oyuncuya görünen kaynak dosyalarındaki her metin dizgesinin Core/Dil.cs EN sözlüğünde İngilizce karşılığı olmalı.
# Metin sayılan dizge: harfli ve teknik ad biçiminde değil (simge_*, kimlik, yol, renk kodu değil), Debug / PlayerPrefs /
# Resources satırında değil, aşağıdaki YOK listesinde değil. Ayrıca: EN değerleri boş değil, {n} yer tutucuları Türkçe
# anahtarla aynı, "tekil|çoğul" değerinin iki yanı da aynı yer tutucuları taşır ve İngilizce değerler anahtar olarak
# geri gelirse kendine eşlenir (Dil.T idempotent; Menu.Yazi her metni bir daha T'den geçirir).
# Kullanım: python3 tool/dil_kontrol.py          (kapı; tool/core_test.sh çağırır)
#           python3 tool/dil_kontrol.py --liste  (eksik anahtarları C# satırı olarak yazar)
import re, sys, os
KOK = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'unity', 'TennisSmash', 'Assets', 'TennisSmash')
DOSYALAR = ['Game/Menu.cs', 'Game/Hud.cs', 'Game/His.cs', 'Game/GameRoot.cs', 'Game/AntrenmanView.cs', 'Game/Kadraj.cs',
            'Game/Kayit.cs', 'Game/VurusOnizle.cs', 'Game/Acilis.cs', 'Game/Zorluk.cs', 'Game/Menu.Klip.cs', 'Game/GameRoot.Klip.cs', 'Game/KlipKayit.cs',
            'Game/MenuGorev.cs', 'Game/OyunMerkezi.cs', 'Core/Gorev.cs', 'Core/IlkAdim.cs', 'Game/Menu.Istatistik.cs', 'Core/MacIstat.cs', 'Game/Menu.Takim.cs', 'Game/Menu.Vitrin.cs', 'Game/Menu.Karakter.cs', 'Game/Menu.Ses.cs', 'Core/Kisi.cs',
            'Core/Match.cs', 'Core/Antrenman.cs', 'Core/Court.cs', 'Core/Kariyer.cs', 'Core/Tempo.cs', 'Core/Kadro.cs', 'Core/VurusTablo.cs', 'Core/Ilerleme.cs', 'Core/Katalog.cs',
            'Core/Tarz.cs', 'Game/ArkadasKayit.cs', 'Game/GameRoot.Arkadas.cs', 'Game/Menu.Arkadas.cs',
            'Game/Menu.TurYolu.cs', 'Game/Menu.Video.cs', 'Game/Menu.Magaza.cs', 'Game/Magaza.cs', 'Core/Paket.cs',
            'Game/Erisim.cs', 'Game/Menu.Canli.cs', 'Game/GameRoot.Canli.cs', 'Core/Match.Canli.cs', 'Core/CanliOturum.cs', 'Core/OzelKupa.cs', 'Game/GameRoot.Kupa.cs', 'Game/Menu.Kupa.cs', 'Game/Menu.Gizlilik.cs', 'Core/KayipSoz.cs', 'Game/Menu.Kayip.cs']
# Oyuncuya görünmeyen ya da çevrilmeyen dizgeler (dosya: dizge). Çevrilmeyenin nedeni yanında.
YOK = {
    'Game/Menu.Kayip.cs': {'kayip_kart'},  # öğe adı
    'Core/OzelKupa.cs': {'://kupa', '?deneme'},  # doğrudan bağlantının yolu
    'Game/Hud.cs': {'kurulmadı', 'tablo', 'duraklat', 'baskı', 'ralli', 'alt yazı', 'güç', 'skor bandı',
                    'değişim kartı', 'çakışma yok', 'ÇAKIŞMA: ', 'ÇAKIŞMA ', ' bant ', ' bant yok', ' etiket ', 'bant kapalı'},  # CakismaRaporu: ekran turu ölçümü, oyuncu görmez
    'Core/Court.cs': {'Rijit (ITF test)'},  # yalnız fizik sınamasında; oyunda kort değil
    'Game/Menu.Istatistik.cs': {'kök yok', 'kaydırma yok', 'görünen ', ' istat_satir ', ' görünür', ' kaydırınca', ' istat_satir yok', 'istat_satir'},  # TurOdulOlcum: ekran turu ölçümü, oyuncu görmez
    'Game/Menu.Gizlilik.cs': {'https://murphysoft.app/tennis-smash/'},  # site adresi
    'Game/MenuGorev.cs': {'kök yok', 'taşma yok', ' bulgu: ', "taşan yazı '", 'kesişen kardeşler ('},  # TurCakisma: ekran turu ölçümü, oyuncu görmez
}

def literals(path):
    src = open(path, encoding='utf8').read(); i = 0; line = 1; out = []; n = len(src)
    while i < n:
        c = src[i]
        if c == '\n': line += 1; i += 1; continue
        if src.startswith('//', i):
            j = src.find('\n', i); i = n if j < 0 else j; continue
        if src.startswith('/*', i):
            j = src.find('*/', i); line += src[i:j].count('\n'); i = j + 2; continue
        if c == "'":
            j = i + 1
            while src[j] != "'": j += 2 if src[j] == '\\' else 1
            i = j + 1; continue
        if c == '"' or (c in '$@' and i + 1 < n and src[i + 1] == '"'):
            if c != '"': i += 1
            j = i + 1; buf = ''
            while src[j] != '"':
                if src[j] == '\\': buf += src[j:j + 2]; j += 2
                else: buf += src[j]; j += 1
            satir = src[src.rfind('\n', 0, i) + 1: src.find('\n', j)]
            out.append((line, buf.replace('\\n', '\n'), satir)); i = j + 1; continue
        i += 1
    return out

def metin_mi(s, satir):
    if not re.search(r'[A-Za-zçğıöşüÇĞİÖŞÜ]{2,}', re.sub(r'<[^>]*>', '', s)): return False   # yalnız biçim etiketi (<b><color=…>)
    if re.fullmatch(r'_\w+', s): return False                       # shader özelliği (_TintColor)
    if re.fullmatch(r'[a-z0-9_/\-\.]+', s): return False          # kimlik, kaynak yolu, ses adı
    if re.fullmatch(r'#[0-9A-Fa-f]{6,8}', s): return False
    if re.fullmatch(r'-ts\w+', s): return False
    if re.search(r'Debug\.|PlayerPrefs\.|Resources\.Load|new GameObject\(|MeshObj\(|Shader\.Find|LogWarning', satir): return False
    if re.fullmatch(r'<[^>]*>|</?\w+>', s): return False
    return True

def tablo():
    src = open(os.path.join(KOK, 'Core/Dil.cs'), encoding='utf8').read()
    t = {}; hata = []
    for m in re.finditer(r'\{\s*"((?:[^"\\]|\\.)*)"\s*,\s*"((?:[^"\\]|\\.)*)"\s*\}', src):
        k = m.group(1).replace('\\n', '\n').replace('\\"', '"'); v = m.group(2).replace('\\n', '\n').replace('\\"', '"')
        if k in t: hata.append('çift anahtar: ' + k)
        t[k] = v
    return t, hata

def main():
    t, hata = tablo(); eksik = []
    for d in DOSYALAR:
        yok = YOK.get(d, set())
        for line, s, satir in literals(os.path.join(KOK, d)):
            if not metin_mi(s, satir) or s in yok: continue
            if s not in t: eksik.append((d, line, s))
    ph = re.compile(r'\{\d+\}')
    degerler = set()
    for k, v in t.items():
        if not v.strip(): hata.append('boş karşılık: ' + k); continue
        kph = sorted(set(ph.findall(k)))
        parcalar = v.split('|') if ('|' in v and kph) else [v]
        for p in parcalar:
            if sorted(set(ph.findall(p))) != kph: hata.append('yer tutucu farklı: %r → %r' % (k, v))
            degerler.add(p)
    for v in degerler:
        if v in t and t[v] != v: hata.append('idempotent değil: %r → %r' % (v, t[v]))
    if '--liste' in sys.argv:
        for d, l, s in sorted(set((x[2], x[0], x[1]) for x in eksik)):
            pass
        goruldu = set()
        for d, l, s in eksik:
            if s in goruldu: continue
            goruldu.add(s); print('            { "%s", "" },   // %s:%d' % (s.replace('\n', '\\n').replace('"', '\\"'), d, l))
        return 0
    for d, l, s in eksik: hata.append('çevirisi yok: %s:%d %r' % (d, l, s))
    if hata:
        print('Dil denetimi: %d sorun' % len(hata)); [print('  ' + h) for h in hata[:80]]; return 1
    print('Dil denetimi: %d anahtar, eksik yok.' % len(t)); return 0

if __name__ == '__main__': sys.exit(main())
