# Üretilen FBX'te raketin ve ön kolların gövdeye girmesi (2026-12-23). tenis.py ICTEN anahtar pozları ölçer; bu betik FBX'i oyundaki gibi iki poz
# arasında da örnekler ve oyunun raketini (Game/SporcuView.RaketKur ölçüsü; Game/IctenOlc.cs çizgileri) bütün parçalara karşı sınar.
# Ön kol IctenOlc.Kol ile aynıdır: dirseğin %30'undan bileğe orta çizgi (gövde ağına) ve çevresinde 3 cm'lik dört çizgi (forma, şort, saç
# yalnız orta). Gövde ağında kesilen üçgenin kemiği yazılır; kolun kendi derisi (aynı taraf ön kol ve el) sayılmaz.
#   python3 -I tool/karakter/fbx_icten.py -- <fbx> <clips.json> <boy m> <saç> [klip,klip|-] [kare başına örnek] [poz-poz]
#   erkek: 1.85 anime · kadın: 1.76 atkuyrugu. Her klip 0 olmalı; yeni ya da değişen klipte iki gövdede çalıştır.
import bpy,sys,json,math,os; R_KOL=float(os.environ.get("KOL_R",".03"))   # KOL_R=.045: 1,5 cm pay ile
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
# Unity dönüşleri kare kare dörteve çevirir (KarakterImport resampleCurves); FBX'teki Euler eğrisi ise kutup yakınında iki kare arasında uzun yoldan döner
# (2026-12-28: serve_flat 5–5,3 arasında raket başın içinden geçiyor görünüyordu, oyunda yok). Raketin nesne eğrileri burada da dörteve alınır.
for o in O:
    if not o.name.startswith('raket') or o.rotation_mode=='QUATERNION' or not o.animation_data or not o.animation_data.action: continue
    L=[]; son=max(c['last'] for c in clips)
    for f_ in range(1,son+1): sc.frame_set(f_); L.append(o.rotation_euler.to_quaternion())
    o.rotation_mode='QUATERNION'
    for i,q in enumerate(L):
        if i and q.dot(L[i-1])<0: q.negate()
        o.rotation_quaternion=q; o.keyframe_insert('rotation_quaternion',frame=i+1)
    for l in o.animation_data.action.layers:
        for st in l.strips:
            for cb in st.channelbags:
                for fc in cb.fcurves:
                    if fc.data_path=='rotation_quaternion':
                        for k in fc.keyframe_points: k.interpolation='LINEAR'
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
KEM={o.name:o for o in O}; GAD={}
for o in ms: GAD[o.name]=[max(((g.weight,o.vertex_groups[g.group].name) for g in v.groups),default=(0,'?'))[1] for v in o.data.vertices]
def kollar():
    for y in 'lr':
        d=ar.pose.bones['lowerarm_'+y]; e=ar.pose.bones['hand_'+y]; A=ar.matrix_world@d.head; B=ar.matrix_world@e.head; f=(B-A).normalized()
        s=f.cross(Vector((0,0,1)) if abs(f.z)<.9 else Vector((1,0,0))).normalized(); w=f.cross(s); A=A.lerp(B,.3)
        yield y,A,B,True
        for o in (s,-s,w,-w): yield y,A+o*R_KOL*u,B+o*R_KOL*u,False
def olc():
    """O anki poz: ({çizgi×parça: kesişim}, iki elli tutuşta el teması, raketin gövdeye en dar boşluğu)."""
    dg=bpy.context.evaluated_depsgraph_get(); k={}; dar=9; ee=0; B_=ar.pose.bones; el_ara=((ar.matrix_world@B_['hand_l'].head)-(ar.matrix_world@B_['hand_r'].head)).length
    Wk=kafa.evaluated_get(dg).matrix_world; Ws=sap.evaluated_get(dg).matrix_world; mer=orta(sap,Ws); ez=(orta(kafa,Wk)-mer).normalized(); nr=(Wk.to_3x3()@ince); nr=(nr-ez*nr.dot(ez)).normalized(); ex=nr.cross(ez)
    R=Matrix((ex,nr,ez)).transposed(); seg=[(mer+R@(p*u),mer+R@(q*u),ad) for p,q,ad in S]
    for o in ms:
        e=o.evaluated_get(dg); me=e.to_mesh(); W=e.matrix_world; T=BVHTree.FromPolygons([W@v.co for v in me.vertices],[tuple(p.vertices) for p in me.polygons]); e.to_mesh_clear()
        for p,q,ad in seg:
            d=q-p; h=T.ray_cast(p,d.normalized(),d.length)
            if h[0] is not None and ad=='boğaz' and o.name.startswith('oy_govde') and GAD[o.name][o.data.polygons[h[2]].vertices[0]].endswith('_l') and GAD[o.name][o.data.polygons[h[2]].vertices[0]].startswith(('hand','thumb','index','middle','ring','pinky')): ee+=1   # sol el raketi boğazından tutar (IctenOlc ile aynı kural)
            elif h[0] is not None: z=ad+'×'+(GAD[o.name][o.data.polygons[h[2]].vertices[0]] if o.name.startswith('oy_govde') else o.name.split('__')[0]); k[z]=k.get(z,0)+1
            r=T.find_nearest(p)
            if r[3] is not None: dar=min(dar,r[3])
        tur=o.name.split('__')[-1]
        if tur=='bilek': continue
        for y,A,B,ort in kollar():
            if tur not in ('forma','sort') and not ort: continue
            d=(B-A); L=d.length; d.normalize(); bas=A; git=0; ob='r' if y=='l' else 'l'
            while git<L:
                h=T.ray_cast(bas,d,L-git)
                if h[0] is None: break
                ad=GAD[o.name][o.data.polygons[h[2]].vertices[0]]
                if tur=='govde' and ad.endswith('_'+y) and not ad.startswith(('upperarm','clavicle','thigh','calf','foot')): pass   # kendi derisi
                elif tur=='govde' and ad.endswith('_'+ob) and ad.startswith(('hand','thumb','index','middle','ring','pinky')) and el_ara<.20*u: ee+=1   # iki elli tutuş: öbür elin parmağı
                else: z='kol_'+y+'×'+(ad if tur=='govde' else tur); k[z]=k.get(z,0)+1
                ek=(h[0]-bas).length+1e-4*u; git+=ek; bas=bas+d*ek
    return k,ee,dar

def main():
    top=n=kt=et=0
    for c in clips:
        if adlar and c['name'] not in adlar: continue
        b0,b1=c['first'],c['last']
        if ar_: b0,b1=c['first']+ar_[0]*3,c['first']+ar_[1]*3
        kot=[]
        for i in range(int((b1-b0)*ALT)+1):
            fr=b0+i/ALT; sc.frame_set(int(fr),subframe=fr-int(fr)); n+=1; k,ee,dar=olc()
            if any(z.startswith('kol') for z in k): kt+=1
            if ee: et+=1
            if k: kot.append((round((fr-c['first'])/3,2),sum(k.values()),k))
            elif ar_: print('  poz',round((fr-c['first'])/3,2),'boşluk cm',round(dar/u*100,1))
        top+=len(kot); print(c['name'],'kare',int((b1-b0)*ALT)+1,'kesişen',len(kot),kot[:40])
    print('TOPLAM',n,'kare, kesişen',top,'(kol',str(kt)+', iki elli tutuşta el teması',str(et)+')')
if __name__=='__main__': main()
