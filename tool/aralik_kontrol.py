#!/usr/bin/env python3
# Aralık kapısı (2026-12-26, tasarım bulguları, Tennis 10. madde: menüdeki aralıkların %63'ü ölçek dışıydı).
# Menüdeki her boşluk (margin*, padding*, Dolgu) şu ölçekten seçilir: 0 4 8 12 16 24 32 48. Köşe yuvarlaklığı (Kose): 0 8 12 16 24 ya da
# yarım boy (daire ve çubuk). Kenarlık, simge ve yazı boyu bu kapıya girmez. Bilerek dışarıda: Arma (oyun adının harf yerleşimi),
# KlipKatman (videoya çizilen yazılar, piksel oranlı), 10 pt'den küçük çizgi ve noktanın köşesi.
# Kullanım: python3 tool/aralik_kontrol.py   (tool/core_test.sh çağırır; ölçek dışı değer varsa satırını yazar ve 1 döner)
import re, sys, os, glob
G = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'unity', 'TennisSmash', 'Assets', 'TennisSmash', 'Game')
OLCEK = {0, 4, 8, 12, 16, 24, 32, 48}; KOSE = {0, 8, 12, 16, 24}
SAYI = re.compile(r'(?<![\w.])\d+(?:\.\d+)?(?=f?(?![\w.]))')

def ayir(a):
    d = 0; o = []; b = ''
    for c in a:
        d += {'(': 1, ')': -1}.get(c, 0)
        if c == ',' and d == 0: o.append(b); b = ''
        else: b += c
    return o + [b]

def ic(s, i):
    j = i; d = 1
    while j < len(s) and d: d += {'(': 1, ')': -1}.get(s[j], 0); j += 1
    return s[i:j - 1]

def sayilar(e):
    e = re.sub(r'[^?:,]*[<>=]=?\s*[\w.]+(?:\s*\?)', ' ', e)   # koşulun kendisi (k < 3 ?) ölçü değil
    e = re.sub(r'-\s+\d+', ' ', e)   # Length - 1
    return [] if re.search(r'[*/]', e) else [float(x) for x in SAYI.findall(e)]

def main():
    hata = []; n = 0
    for p in sorted(glob.glob(os.path.join(G, 'Menu*.cs'))):
        disari = False
        for no, l in enumerate(open(p, encoding='utf8').read().split('\n'), 1):
            if 'VisualElement Arma()' in l or 'KlipKatman(' in l: disari = True
            elif disari and re.match(r'        \}', l): disari = False
            if disari or l.strip().startswith('//'): continue
            k = l.split('   //')[0]; bul = []
            for m in re.finditer(r'(?<![\w.])Dolgu\(', k):
                a = ayir(ic(k, m.end()))
                if len(a) == 3: bul += [x for y in a[1:] for x in sayilar(y) if x not in OLCEK]; n += 2
            for m in re.finditer(r'\.style\.(?:margin|padding)\w+ = (?:[^;]*?\? )?[^;]*?Pt\(', k):
                s = k[m.start():]; s = s[:s.find(';')] if ';' in s else s
                for q in re.finditer(r'Pt\(', s): bul += [x for x in sayilar(ic(s, q.end())) if x not in OLCEK]; n += 1
            for m in re.finditer(r'(?<![\w.])Kose\(', k):
                a = ayir(ic(k, m.end()))
                if len(a) == 2:
                    n += 1; v = sayilar(a[1]); onc = k[:m.start()]
                    cap = [float(x) for x in re.findall(r'(?:width|height)[^;]*?Pt\((\d+(?:\.\d+)?)', onc)]
                    bul += [x for x in v if x not in KOSE and x > 5 and not any(abs(c / 2 - x) < .6 for c in cap)]
            if bul: hata.append('%s:%d: %s' % (os.path.basename(p), no, ', '.join('%g' % x for x in bul)))
    if hata: print('Aralık: ölçek dışı değer (0 4 8 12 16 24 32 48; köşe 8 12 16 24):\n  ' + '\n  '.join(hata)); return 1
    print('Aralık: %d değer, hepsi ölçekte.' % n); return 0

if __name__ == '__main__': sys.exit(main())
