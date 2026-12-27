# Servis duruşu ölçüsü (2026-12-26, yasin: "servis vuruş anında oyuncunun raket tutuş vücut ve bacakların duruşu servis kullandığı alana uygun
# durmalı"). vucut_olc.py'nin json çıktısından, sağ ve sol yarıdan servisi yayımlanmış ölçümle karşılaştırır: Fett ve ark. 2021, PLoS One
# 16(7) (PMC8297898): 14 elit genç, aynı oyuncu iki yarıdan; açılar taban çizgisine göre (0 = göğüs fileye, + = sola dönük).
#   python3 -I tool/karakter/vucut_olc.py -- <fbx> <clips.json> 1.85 serve_flat,serve_flat_av,… /tmp/v.json && python3 -I tool/karakter/servis_olc.py -- /tmp/v.json <clips.json>
import json, sys, math
a = sys.argv[sys.argv.index('--') + 1:]; V = json.load(open(a[0])); C = {c['name']: c for c in json.load(open(a[1], encoding='utf-8'))['clips']}
OLCU = [('ön ayak °', 39.7, 31.1, 17.5), ('arka ayak °', 12, 12, 8), ('ayak yanal cm', 16.3, 26.2, 12.5), ('omuz başta °', -60.9, -69.6, 15), ('omuz en geri °', -105.6, -120.5, 10),
        ('diz ön kupa °', 71.6, 69.5, 15), ('diz arka kupa °', 77.6, 75.0, 10), ('omuz temas °', 24.9, 6.2, 16.5), ('diz ön temas °', 29.1, 26.2, 10), ('diz arka temas °', 6.7, 5.6, 8),
        ('dirsek temas °', 18, 18, 8), ('kol temas °', 114, 114.5, 6.4), ('temas sol cm', 30, 10.3, 24), ('temas ön cm', 51.6, 49.9, 20), ('kalça başta °', None, None, 0), ('kalça kupa °', None, None, 0), ('kalça temas °', None, None, 0),
        ('ayak ucu çizgisi °', None, None, 0), ('iniş ayağı ön cm', None, None, 0), ('iniş ayak yönü °', None, None, 0), ('temas boy m', None, None, 0)]
def say(ad):
    K = V[ad]; c = C[ad]; h = c['hitK'] * 3; k = c['hold'] * 3; o = K[0]; fy = lambda p, s: math.degrees(math.atan2(p['ball_' + s][1] - p['foot_' + s][1], p['ball_' + s][0] - p['foot_' + s][0]))
    t = K[h]; L, R = o['ball_l'], o['ball_r']; i = next((j for j in range(h + 1, len(K)) if K[j]['ball_l'][2] < .02), h)
    dz = lambda p, s: p['diz_' + s]; om = [-q['omz'] for q in K[:h + 1]]
    for j in range(1, len(om)): om[j] += 360 * round((om[j - 1] - om[j]) / 360)
    return [fy(o, 'l'), fy(o, 'r'), (L[0] - R[0]) * 100, om[0], min(om), max(dz(q, 'l') for q in K[:h]), max(dz(q, 'r') for q in K[:h]), om[h], dz(t, 'l'), dz(t, 'r'), t['dir_r'], t['kalkis_r'],
            (L[0] - t['raket'][0]) * 100, (t['raket'][1] - L[1]) * 100, -o['kal'], -K[k]['kal'], -t['kal'], 90 - math.degrees(math.atan2(L[1] - R[1], L[0] - R[0])), (K[i]['ball_l'][1] - L[1]) * 100, fy(K[i], 'l') , t['raket'][2]]
ads = [k for k in V if k.startswith('serve') and C[k]['hitK'] >= 0]; S = {k: say(k) for k in ads}
print(f"{'':20s}{'sağ':>8s}{'sol':>8s}{'±':>6s} | " + ' '.join(f'{k:>14s}' for k in ads)); kotu = 0
for i, (ad, d, s, sd) in enumerate(OLCU):
    h = ''
    for k in ads:
        x = S[k][i]; m = None if d is None else (s if k.endswith('_av') else d); kt = m is not None and abs(x - m) > max(sd, 1) * 1.5; kotu += kt; h += f'{x:14.1f}' + ('!' if kt else ' ')
    print(f"{ad:20s}" + (f'{d:8.1f}{s:8.1f}{sd:6.1f}' if d is not None else ' ' * 22) + ' | ' + h)
print('1,5 sapmadan uzak ölçü sayısı', kotu)
