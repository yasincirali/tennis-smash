# Raketin savrulması (2026-12-23): çözücü istenen raket yönünü bilek sınırında bozunca raket bir iki karede ileri geri savruluyordu.
# Her vuruşta raket ekseninin kare kare adımı; art arda iki adımın toplamı doğrudan yoldan 60° uzunsa savrulmadır (0 olmalı).
#   python3 -I tool/karakter/savrul.py -- <fbx> <clips.json> <boy m> <saç>     düzeltme: tenis_pozlar.YUZ_DON
import importlib.util,math
s=importlib.util.spec_from_file_location('fi',__file__.replace('savrul.py','fbx_icten.py')); I=importlib.util.module_from_spec(s); s.loader.exec_module(I)
top=0
for c in I.clips:
    if c.get('hitK',-1)<0: continue
    E=[]
    for fr in range(c['first'],c['last']+1):
        I.sc.frame_set(fr); dg=I.bpy.context.evaluated_depsgraph_get(); E.append((I.orta(I.kafa,I.kafa.evaluated_get(dg).matrix_world)-I.orta(I.sap,I.sap.evaluated_get(dg).matrix_world)).normalized())
    ad=[round(math.degrees(E[i].angle(E[i+1]))) for i in range(len(E)-1)]
    f=[(i-1,ad[i-1],ad[i],round(math.degrees(E[i-1].angle(E[i+1])))) for i in range(1,len(E)-1) if ad[i-1]+ad[i]-math.degrees(E[i-1].angle(E[i+1]))>=60]
    top+=len(f); print('SAV',c['name'],'temas kare',c['hitK']*3,'savrulma (kare, adım, adım, doğrudan)',f,'en büyük adım',max(ad))
print('SAV TOPLAM',top)
