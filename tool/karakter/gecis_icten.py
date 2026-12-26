# Hareketler arası geçişte içten geçme (2026-12-23). SporcuView kaynak değişince 0,12 sn'de önceki pozdan yenisine karışır (Kaynak,
# KARISIM); erkekte hazır duruştan backhand voleye geçerken raketin boğazı sol ön kola değiyordu (Unity turu r222) ve tek klip taraması
# bunu görmez. Bu betik aynı karışımı FBX'te kurar: bekleme ve ayak işi döngülerinden (üç evre) her vuruşa ve vuruş bitişinden beklemeye.
#   python3 -I tool/karakter/gecis_icten.py -- <fbx> <clips.json> <boy m> <saç> [hedef,hedef|-]
import sys,json
a=sys.argv[sys.argv.index('--')+1:]; HEDEF=a[4].split(',') if len(a)>4 and a[4][0]!='-' else None
import importlib.util; sp=importlib.util.spec_from_file_location('fbx_icten',__file__.replace('gecis_icten.py','fbx_icten.py')); I=importlib.util.module_from_spec(sp); sp.loader.exec_module(I)
bpy,sc,ar,clips=I.bpy,I.sc,I.ar,I.clips
KL={c['name']:c for c in clips}; KARISIM=.12; ADIM=.02
def poz(ad,t):   # t: sn (30 kare/sn; döngüde sarar)
    c=KL[ad]; L=c['last']-c['first']; f=t*30; f=f%L if ad in DONGU else max(0,min(L,f)); f+=c['first']; sc.frame_set(int(f),subframe=f-int(f)); return {b.name:b.matrix_basis.decompose() for b in ar.pose.bones}
SU=lambda s: (KL[s]['last']-KL[s]['first'])/30 if s in KL else 0
DONGU={'idle_ready','ready_return','bekle_alcak','bekle_dik','bekle_zipla','karsi_alcak','karsi_dik','shuffle_r','shuffle_l','sprint_fwd','backpedal','kros_r','kros_l','step_fwd','serve_setup','serve_setup_av'}
VURUS=['fh_open','bh2_drive','fh_volley','bh_volley','overhead']   # hazırlık dalının başlattığı klipler 0'dan; öteki vuruşlar temastan
BITIS=['fh_open','fh_topspin','fh_slice','fh_stretch','bh2_drive','bh1_slice','bh_stretch','fh_volley','bh_volley','overhead','serve_flat','serve_kick','serve_slice','serve_flat_av','serve_kick_av','serve_slice_av']

IS=[]
for s in ('idle_ready','bekle_alcak','bekle_dik','bekle_zipla','ready_return'):
    for e in (0,.2,.4,.6,.8):
        for h in VURUS: IS.append((s,e*(SU(s)),h,0.))
        for h in BITIS:
            for bt in (.3,.55): IS.append((h,-bt,s,e*(SU(s))))
for s in ('shuffle_r','shuffle_l','sprint_fwd','backpedal','kros_r','kros_l','step_fwd','split'):   # ayak işinden hazırlığa
    for e in (0,.25,.5,.75):
        for h in VURUS: IS.append((s,e*(SU(s)),h,0.))
for h in VURUS:   # hazırlıkta beklerken temas: hazırlık klibinden vuruşun temas karesine
    for g in BITIS:
        if h[:2]==g[:2] and h!=g and not (h.endswith('volley')!=g.endswith('volley')): IS.append((h,'hold',g,'hit'))
for y in ('','_av'):   # servis duruşundan atışa (ATIS_KARE), sektirme döngüsünün her evresinden
    for h in ('serve_flat','serve_kick'):
        for e in (0,.25,.5,.75): IS.append(('serve_setup'+y,e*SU('serve_setup'+y),h+y,.5))
from collections import defaultdict
if '-sina' in a:   # yöntem sınaması: bilinen poz iki yoldan aynı sonucu vermeli
    for ad,t in (('fh_open',.678),('bh_stretch',.633),('serve_flat',1.411),('bh2_drive',.156)):
        P=poz(ad,t); k0=I.olc()[0]; ak=ar.animation_data.action; ar.animation_data.action=None
        for b in ar.pose.bones: b.rotation_mode='QUATERNION'; b.location,b.rotation_quaternion,_=P[b.name]
        bpy.context.view_layer.update(); print('sına',ad,k0,I.olc()[0]); ar.animation_data.action=ak
    IS=[]
top=n=0; ozet=defaultdict(list)
for s,ts,h,th in IS:
    if s not in KL or h not in KL: continue
    if HEDEF and h not in HEDEF and s not in HEDEF: continue
    f=lambda ad,v: v if not isinstance(v,str) else (KL[ad].get({'hit':'hitK'}.get(v,v)) or 0)*.1
    if isinstance(ts,(int,float)) and ts<0: ts=(KL[s].get('hitK') or 0)*.1-ts
    P0=poz(s,f(s,ts))
    for i in range(1,int(KARISIM/ADIM)):
        d=i*ADIM; w=d/KARISIM; P1=poz(h,f(h,th)+d)
        ak=ar.animation_data.action; ar.animation_data.action=None
        for b in ar.pose.bones:
            l0,q0,_=P0[b.name]; l1,q1,_=P1[b.name]; b.rotation_mode='QUATERNION'
            if q0.dot(q1)<0: q1=-q1
            b.location=l0.lerp(l1,w); q=q0*(1-w)+q1*w; q.normalize(); b.rotation_quaternion=q
        bpy.context.view_layer.update(); k=I.olc()[0]; ar.animation_data.action=ak; n+=1
        if k: top+=1; ozet[s+'→'+h].append((round(f(s,ts),2),round(d,2),k))
for z,v in sorted(ozet.items(),key=lambda x:-len(x[1])): print(z,len(v),v[:3])
print('TOPLAM geçiş karesi',n,'kesişen',top)
