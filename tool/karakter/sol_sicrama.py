# Sol el raketi tutarken kare kare sıçrama (2026-12-24): elin raket çerçevesindeki dönüşü (°/kare) ve dirseğin gövdeye göre yolu (cm/kare).
#   python3 -I tool/karakter/sol_sicrama.py -- <fbx> [klip,klip|-]
import bpy,sys,json,math
from mathutils import Matrix,Vector
a=sys.argv[sys.argv.index('--')+1:]; kl=a[1].split(',') if len(a)>1 and a[1]!='-' else None
f=a[0]; bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f); sc=bpy.context.scene
ar=next(o for o in bpy.data.objects if o.type=='ARMATURE'); W=ar.matrix_world; p=ar.pose.bones
for c in json.load(open(f.replace('.fbx','_clips.json')))['clips']:
    if kl and c['name'] not in kl: continue
    L=[]
    for fr in range(c['first'],c['last']+1):
        sc.frame_set(fr); hr=(W@p['hand_r'].matrix).to_3x3().normalized(); hl=(W@p['hand_l'].matrix).to_3x3().normalized(); G=(W@p['spine_03'].matrix); s=(W@p['upperarm_l'].head-W@p['lowerarm_l'].head).length
        L.append((hr.inverted()@hl, G.inverted()@(W@p['lowerarm_l'].head), G.to_scale()[0], s, ((W@p['hand_l'].head)-(W@p['hand_r'].head)).length/s))
    J=[]
    for i in range(1,len(L)):
        A,B=L[i-1],L[i]; q=(A[0].inverted()@B[0]).to_quaternion(); d=math.degrees(q.angle); d=min(d,360-d); e=(A[1]-B[1]).length*A[2]/A[3]*28
        J.append((round(d),round(e,1),i,round(B[4],2)))
    t=[j for j in J if j[3]<.75]   # iki el yakın (tutuş)
    print('%-13s'%c['name'],'el en çok',sorted(t,reverse=True)[:3],'dirsek cm en çok',sorted([(j[1],j[2]) for j in t],reverse=True)[:3])
