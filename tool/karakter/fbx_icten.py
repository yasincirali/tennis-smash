# Üretilen FBX'te raketin gövdeye girmesi (2026-12-23). tenis.py ICTEN anahtar pozları ölçer; bu betik FBX'i oyundaki gibi iki poz
# arasında da örnekler ve oyunun raketini (Game/SporcuView.RaketKur ölçüsü; Game/IctenOlc.cs çizgileri) bütün parçalara karşı sınar.
#   python3 -I tool/karakter/fbx_icten.py -- <fbx> <clips.json> <boy m> <saç> [klip,klip|-] [kare başına örnek] [poz-poz]
#   erkek: 1.85 anime · kadın: 1.76 atkuyrugu. Her klip 0 olmalı; yeni ya da değişen klipte iki gövdede çalıştır.
import bpy,sys,json,math
from mathutils import Vector,Matrix
from mathutils.bvhtree import BVHTree
a=sys.argv[sys.argv.index('--')+1:]; f,cj,boy,hair=a[0],a[1],float(a[2]),a[3]; adlar=a[4].split(',') if len(a)>4 and a[4]!='-' else None; ALT=int(a[5]) if len(a)>5 else 2; ar_=[float(x) for x in a[6].split('-')] if len(a)>6 else None
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f); sc=bpy.context.scene
for ac in bpy.data.actions:
    try:
        for fc in ac.fcurves:
            for k in fc.keyframe_points: k.interpolation='LINEAR'
    except AttributeError:
        for l in ac.layers:
            for st in l.strips:
                for cb in st.channelbags:
                    for fc in cb.fcurves:
                        for k in fc.keyframe_points: k.interpolation='LINEAR'
O=bpy.data.objects; ms=[o for o in O if o.type=='MESH' and not o.name.startswith('raket') and 'isaret' not in o.name and not (o.name.startswith('sac_') and o.name!='sac_'+hair+'__sac')]
kafa=next(o for o in O if o.name.startswith('raket_kafa')); sap=next(o for o in O if o.name.startswith('raket_sap'))
clips=json.load(open(cj))['clips']
def orta(o,W): return sum((W@Vector(c) for c in o.bound_box),Vector())/8
sc.frame_set(clips[0]['first']); dg=bpy.context.evaluated_depsgraph_get()
gv=next(o for o in O if o.name.startswith('oy_govde')); e=gv.evaluated_get(dg); m=e.to_mesh(); zs=[(e.matrix_world@v.co).z for v in m.vertices]; 
rest=max(max(zs)-min(zs),1e-6); e.to_mesh_clear()
ar=next(o for o in O if o.type=='ARMATURE'); ar.data.pose_position='REST'; bpy.context.view_layer.update(); dg=bpy.context.evaluated_depsgraph_get(); e=gv.evaluated_get(dg); m=e.to_mesh(); zs=[(e.matrix_world@v.co).z for v in m.vertices]; H=max(zs)-min(zs); e.to_mesh_clear(); ar.data.pose_position='POSE'
u=H/boy   # 1 oyun metresi = u
print('boy',round(H,3),'u',round(u,3))
bb=kafa.data.vertices; sz=[max(v.co[i] for v in bb)-min(v.co[i] for v in bb) for i in range(3)]; ince=Vector((0,0,0)); ince[sz.index(min(sz))]=1
S=[]
def E(p,q,ad): S.append((Vector(p),Vector(q),ad))
E((0,0,.20),(0,0,.26),'boğaz'); E((0,0,.26),(.075,0,.375),'boğaz'); E((0,0,.26),(-.075,0,.375),'boğaz')
N=20
for i in range(N):
    t,w=i*2*math.pi/N,(i+1)*2*math.pi/N; E((math.cos(t)*.13,0,.52+math.sin(t)*.165),(math.cos(w)*.13,0,.52+math.sin(w)*.165),'çerçeve')
for i in range(-2,3):
    z=i*.06; x=.13*math.sqrt(1-z*z/.165**2); E((-x,0,.52+z),(x,0,.52+z),'tel')
for i in(-1,0,1):
    x=i*.06; z=.165*math.sqrt(1-x*x/.13**2); E((x,0,.52-z),(x,0,.52+z),'tel')
top=0; n=0
for c in clips:
    if adlar and c['name'] not in adlar: continue
    b0,b1=c['first'],c['last']
    if ar_: b0,b1=c['first']+ar_[0]*3,c['first']+ar_[1]*3
    kot=[]
    for i in range(int((b1-b0)*ALT)+1):
        fr=b0+i/ALT; sc.frame_set(int(fr),subframe=fr-int(fr)); dg=bpy.context.evaluated_depsgraph_get(); n+=1
        Wk=kafa.evaluated_get(dg).matrix_world; Ws=sap.evaluated_get(dg).matrix_world; mer=orta(sap,Ws); ez=(orta(kafa,Wk)-mer).normalized(); nr=(Wk.to_3x3()@ince); nr=(nr-ez*nr.dot(ez)).normalized(); ex=nr.cross(ez)
        R=Matrix((ex,nr,ez)).transposed(); seg=[(mer+R@(p*u),mer+R@(q*u),ad) for p,q,ad in S]; k={}; dar=9
        for o in ms:
            e=o.evaluated_get(dg); me=e.to_mesh(); W=e.matrix_world; T=BVHTree.FromPolygons([W@v.co for v in me.vertices],[tuple(p.vertices) for p in me.polygons]); e.to_mesh_clear()
            for p,q,ad in seg:
                d=q-p; h=T.ray_cast(p,d.normalized(),d.length)
                if h[0] is not None: k[ad+'×'+o.name.split('__')[0]]=k.get(ad+'×'+o.name.split('__')[0],0)+1
                r=T.find_nearest(p); 
                if r[3] is not None: dar=min(dar,r[3])
        if k: kot.append((round((fr-c['first'])/3,2),sum(k.values()),k))
        elif ar_: print('  poz',round((fr-c['first'])/3,2),'boşluk cm',round(dar/u*100,1))
    top+=len(kot); print(c['name'],'kare',int((b1-b0)*ALT)+1,'kesişen',len(kot),kot[:9])
print('TOPLAM',n,'kare, kesişen',top)
