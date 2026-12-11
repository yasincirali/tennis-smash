# Tenis oyuncusu görünümü (2026-12-11, yasin: "karakterimizi modelini iyileştirmeliyiz ... eklem yerleri ve customizable
# alanları aynı kalacak şekilde modeli güncelleyeceksin"; konsept /mnt/project-files/tennis-smash/karakter-konsept/konsept_sade.png).
# Birdie'nin sade.py'si mankeni keser, boyar ve iskelete bağlar (yüzsüz, küçük baş). Bu dosya o kurulumdan SONRA çalışır ve
# yalnız görünümü değiştirir:
#   - baş büyür (yaklaşık 6,5 baş boyu; telefonda yüz okunsun), eller biraz büyür
#   - yüz: gözler, kaşlar, burun, ağız, kulaklar (baş kemiğine bağlı ayrı küçük parçalar)
#   - saç: hacimli, öne-yukarı taranmış tutamlar; geniş beyaz saç bandı; iki bilekte bileklik
#   - ayakkabı dolgun, tabanında ince vurgu şeridi; çorap bileğin üstünde (BS_SADE_CORAP, tenis.py verir)
#   - kol, bacak, omuz hafif dolgun (atletik siluet)
# DEĞİŞMEYEN: iskelet (kemik adları, eklem yerleri, ölçü), klipler, boyanabilir parça etiketleri (forma, sort, taban, bant,
# bilek; raket çerçevesi Unity'de). Yeni etiketler (yuz, tabanalt) Unity'de boyanmaz, FBX rengini korur.
# Koordinat: sade.py figürü 180° döndürüp ölçekler; burada kaynak (paket) metresiyle düşünülür: yüz -y, sağ kol -x, z yukarı.
# K(x, y, z) kaynak noktasını sahne uzayına çevirir.
import bpy, bmesh, math, os
from mathutils import Vector, Matrix

BAS = float(os.environ.get('TS_BAS', '1.24'))     # baş ölçeği (boyun ekleminin çevresinde)
EL = float(os.environ.get('TS_EL', '1.12'))       # el ölçeği (bilek ekleminin çevresinde)
SRGB = lambda h: tuple(((int(h[i:i + 2], 16) / 255 + .055) / 1.055) ** 2.4 if int(h[i:i + 2], 16) / 255 > .04045 else int(h[i:i + 2], 16) / 255 / 12.92 for i in (1, 3, 5))
TEN, SAC, GOZ, AK, AGIZ, VURGU = SRGB('#E0A070'), SRGB('#5B341F'), SRGB('#2A1A12'), SRGB('#F7F4EE'), SRGB('#A8604A'), SRGB('#D7F23C')


def _mat(ad, c, r=.6):
    m = bpy.data.materials.new(ad); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*c, 1); b.inputs['Roughness'].default_value = r; return m


def _renk(m, c):
    m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (*c, 1)


def _yum(a, b, x):
    t = max(0., min(1., (x - a) / (b - a))); return t * t * (3 - 2 * t)


def guncelle(s):
    ao = s.ao; olc = s.olc; kem = ao.data.bones
    K = lambda x, y, z: Vector((-x * olc, -y * olc, z * olc))
    par = {o['tag']: o for o in s.kalici}
    ten = par['ten']
    _renk(ten.data.materials[0], TEN); _renk(par['taban'].data.materials[0], AK); _renk(par['sort'].data.materials[0], SRGB('#14213D'))

    # ---- 1. gövde dolgunluğu: normal boyunca hafif şişirme (kaynak mm). Eklem çevresinde (diz, dirsek, bilek) azalır ki
    # bükülmede ağ iç içe geçmesin.
    def sisir(o, f):
        bm = bmesh.new(); bm.from_mesh(o.data); bm.normal_update()
        for v in bm.verts:
            p = v.co / olc; d = f(-p.x, -p.y, p.z)
            if d: v.co += v.normal * d * olc
        bm.to_mesh(o.data); bm.free()
    diz, dirsek = .53, .47
    def kas(x, y, z):
        ax = abs(x)
        if z > 1.25 and ax > .20:   # kol: pazı ve ön kol
            return .010 * _yum(.20, .26, ax) * (1 - _yum(.29, .34, ax)) + .008 * _yum(.47, .54, ax) * (1 - _yum(.62, .70, ax))
        if z < .98:                 # bacak: uyluk ve baldır
            return .009 * _yum(.66, .76, z) * (1 - _yum(.86, .98, z)) + .010 * _yum(.29, .36, z) * (1 - _yum(.42, .50, z))
        if z > 1.30: return .008 * _yum(1.30, 1.38, z) * (1 - _yum(1.42, 1.49, z))   # göğüs ve omuz
        # (bölge sınırlarında, kol ağzı .35, paça .64, çorap, yaka, şişirme sıfırdır: parçalar arasında yarık açılmaz)
        return 0.
    for t in ('ten', 'forma', 'sort'): sisir(par[t], kas)
    # ayakkabı: dolgun spor ayakkabı (ayak ağı çıplak ayak kalınlığında)
    sisir(par['taban'], lambda x, y, z: .012 * (1 - .5 * _yum(.09, .115, z)))
    sisir(par['beyaz'], lambda x, y, z: .004)

    # ---- 2. baş ve eller büyür (kemikler yerinde kalır)
    boyun = kem['head'].head_local.copy()
    zN = boyun.z / olc
    def olcekle(o, merkez, k, agirlik):
        for v in o.data.vertices:
            w = agirlik(v.co)
            if w > 0: v.co = merkez + (v.co - merkez) * (1 + (k - 1) * w)
    for t in ('ten',): olcekle(par[t], boyun, BAS, lambda c: _yum(zN - .015, zN + .035, c.z / olc) if abs(c.x / olc) < .13 else 0.)
    for k in 'rl':
        w = kem[f'hand_{k}'].head_local.copy(); d = (w - kem[f'lowerarm_{k}'].head_local).normalized()
        olcekle(ten, w, EL, lambda c, w=w, d=d: _yum(-.01 * olc, .03 * olc, (c - w).dot(d)) if (c - w).length < .30 * olc else 0.)
    ten.data.update(); bpy.context.view_layer.update()

    # ---- baş ölçüleri (büyütülmüş ağdan)
    bas = [v.co for v in ten.data.vertices if v.co.z > boyun.z + .03 * olc and abs(v.co.x) < .16 * olc]
    zt = max(c.z for c in bas); zb = boyun.z; xr = max(abs(c.x) for c in bas)
    yon = max(c.y for c in bas); yar = min(c.y for c in bas); H = zt - zb
    print(f'tenis_model: baş gen {2 * xr / olc:.3f} der {(yon - yar) / olc:.3f} yük {H / olc:.3f} (kaynak m), ölçek {olc:.4f}')

    def yuzey(x, z):
        """yüz yüzeyinde nokta ve normal: önden (+y) başa ışın"""
        ok, loc, nor, _ = ten.ray_cast(Vector((x, yon + 1, z)), Vector((0, -1, 0)))
        if not ok: raise SystemExit(f'tenis_model: yüz yüzeyi bulunamadı x={x:.3f} z={z:.3f}')
        return loc, nor

    yeni = []
    def parca(o, tag, mat, kemik='head'):
        o.name = 'sade_' + tag + ('' if tag not in [p['tag'] for p in yeni] else '_%d' % len(yeni)); o.data.materials.clear(); o.data.materials.append(mat)
        o['tag'] = tag; yeni.append(o); return o
    def kure(merkez, olcek, eksen=None, seg=16, hal=10):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=hal, radius=1, location=(0, 0, 0)); o = bpy.context.object
        R = Vector((0, 0, 1)).rotation_difference(Vector(eksen).normalized()).to_matrix().to_4x4() if eksen is not None else Matrix()
        o.data.transform(Matrix.Translation(merkez) @ R @ Matrix.Diagonal((*olcek, 1))); bpy.ops.object.shade_smooth(); return o
    def birlestir(nes):
        bpy.ops.object.select_all(action='DESELECT')
        for o in nes: o.select_set(True)
        bpy.context.view_layer.objects.active = nes[0]; bpy.ops.object.join(); return bpy.context.object

    mGoz, mAk, mKas, mAgiz = _mat('ts_goz', GOZ, .35), _mat('ts_gozak', AK, .5), _mat('ts_kas', tuple(c * .7 for c in SAC), .7), _mat('ts_agiz', AGIZ, .6)
    mSac = par['sac'].data.materials[0]; _renk(mSac, SAC)

    # ---- 3. yüz. Oranlar baş yüksekliğine göre (H = boyun eklemi → tepe): göz %47, kaş %56, burun %36, ağız %24.
    gx = xr * .40; r = xr * .22
    zg, zbu, za = zb + H * .47, zb + H * .36, zb + H * .24; zk = zg + r * 1.95
    ak, goz, kas_ = [], [], []
    for sx in (-1, 1):
        p, n = yuzey(sx * gx, zg)
        ak.append(kure(p - n * r * .66, (r * 1.18, r * 1.05, r * 1.22), None))
        goz.append(kure(p - n * r * .02 + Vector((-sx * r * .08, 0, 0)), (r * .95, r * .5, r * 1.02)))
        pk, nk = yuzey(sx * gx * 1.02, zk)
        b = kure(pk + nk * r * .12, (r * 1.35, r * .5, r * .36), None, 12, 6)
        b.data.transform(Matrix.Translation(pk) @ Matrix.Rotation(sx * math.radians(-14), 4, 'Y') @ Matrix.Translation(-pk)); kas_.append(b)
    parca(birlestir(ak), 'gozak', mAk); parca(birlestir(goz), 'goz', mGoz); parca(birlestir(kas_), 'kas', mKas)
    pb, nb = yuzey(0, zbu)
    burun = kure(pb + nb * r * .1 + Vector((0, 0, r * .25)), (r * .62, r * .85, r * .95)); parca(burun, 'ten', ten.data.materials[0]); burun.name = 'sade_burun'
    # ağız: hafif gülümseme, yüzeye oturan ince yay
    pts = []
    for i in range(-4, 5):
        x = i / 4 * xr * .30; p, n = yuzey(x, za + (i / 4) ** 2 * r * .32); pts.append(p + n * r * .04)
    cu = bpy.data.curves.new('agiz', 'CURVE'); cu.dimensions = '3D'; sp = cu.splines.new('POLY'); sp.points.add(len(pts) - 1)
    for q, p in zip(sp.points, pts): q.co = (*p, 1)
    cu.bevel_depth = r * .11; cu.bevel_resolution = 2
    co = bpy.data.objects.new('agiz', cu); bpy.context.scene.collection.objects.link(co)
    bpy.ops.object.select_all(action='DESELECT'); co.select_set(True); bpy.context.view_layer.objects.active = co; bpy.ops.object.convert(target='MESH')
    parca(bpy.context.object, 'agiz', mAgiz)
    # kulaklar
    kul = []
    for sx in (-1, 1):
        ok, loc, nor, _ = ten.ray_cast(Vector((sx * (xr + 1), (yon + yar) / 2 - (yon - yar) * .06, zg - H * .03)), Vector((-sx, 0, 0)))
        if ok: kul.append(kure(loc + Vector((sx * r * .5, 0, 0)), (r * .45, r * .7, r * 1.1)))
    if kul: k_ = parca(birlestir(kul), 'ten', ten.data.materials[0]); k_.name = 'sade_kulak'

    # ---- 4. saç: baş yüzeyinden kabuk (saç çizgisinin üstü) + tutamlar. Eski kabuk ve ince bant silinir.
    for t in ('sac', 'bant'):
        s.kalici.remove(par[t]); bpy.data.objects.remove(par[t])
    orta = Vector((0, (yon + yar) / 2, zb + H * .55))
    bm = bmesh.new(); bm.from_mesh(ten.data)
    # saç çizgisi: alında yüksek (%72), ensede alçak (%30); eğik düzlem
    a = Vector((0, yon, zb + H * .74)); e = Vector((0, yar, zb + H * .30)); dn = Vector((0, -(a.z - e.z), (a.y - e.y))).normalized()
    if dn.z < 0: dn = -dn
    sil = [f for f in bm.faces if not (f.calc_center_median().z > zb + H * .2 and abs(f.calc_center_median().x) < xr * 1.05)]
    bmesh.ops.delete(bm, geom=sil, context='FACES')
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=a, plane_no=dn, dist=1e-5, clear_inner=True)
    bm.normal_update()
    for v in bm.verts: v.co += v.normal * .012 * olc * BAS
    me = bpy.data.meshes.new('sade_sac'); bm.to_mesh(me); bm.free()
    kabuk = bpy.data.objects.new('sade_sac', me); bpy.context.scene.collection.objects.link(kabuk)
    bpy.ops.object.select_all(action='DESELECT'); kabuk.select_set(True); bpy.context.view_layer.objects.active = kabuk
    sm = kabuk.modifiers.new('k', 'SOLIDIFY'); sm.thickness = .010 * olc; sm.offset = -1; bpy.ops.object.modifier_apply(modifier=sm.name); bpy.ops.object.shade_smooth()
    # tutamlar: damla biçimli, öne-yukarı ve yana taranmış (konsept: dağınık, hacimli üst saç). (x, y, z) baş oranlarıyla;
    # x: ±xr, y: 0 = orta, +1 = alın; z: 1 = tepe. Yön: (yana, öne, yukarı).
    TUTAM = [(.05, .70, .92, (.10, .75, .65), 1.15), (-.42, .58, .90, (-.30, .65, .70), 1.0), (.48, .55, .90, (.40, .60, .70), 1.0),
             (-.15, .25, 1.00, (-.10, .35, .95), 1.2), (.30, .20, 1.00, (.30, .30, .90), 1.15), (-.60, .10, .92, (-.65, .15, .75), .95),
             (.68, .05, .90, (.70, .10, .70), .9), (.05, -.25, 1.00, (.05, -.25, .97), 1.15), (-.40, -.40, .94, (-.40, -.45, .80), 1.0),
             (.42, -.42, .94, (.40, -.45, .80), 1.0), (.0, -.72, .84, (.0, -.80, .45), .95)]
    tut = [kabuk]; yd = (yon - yar) / 2; yo = (yon + yar) / 2; tb = xr * .56
    for x, y, z, yn, k in TUTAM:
        d = Vector(yn).normalized(); m = Vector((x * xr, yo + y * yd, zb + H * (.50 + .44 * z)))
        bpy.ops.mesh.primitive_uv_sphere_add(segments=14, ring_count=9, radius=1, location=(0, 0, 0)); o = bpy.context.object
        for v in o.data.vertices:   # damla: uca doğru incelir, ucu hafif yana kıvrılır
            t = max(0., v.co.z); v.co.x *= 1 - .6 * t * t; v.co.y *= 1 - .6 * t * t; v.co.z = v.co.z * (1.55 if v.co.z > 0 else .8); v.co.y += .45 * t * t
        R = Vector((0, 0, 1)).rotation_difference(d).to_matrix().to_4x4()
        o.data.transform(Matrix.Translation(m) @ R @ Matrix.Diagonal((tb * k, tb * k, tb * k, 1))); bpy.ops.object.shade_smooth(); tut.append(o)
    parca(birlestir(tut), 'sac', mSac)

    # ---- 5. saç bandı: geniş kumaş bant, baş yüzeyine oturur (shrinkwrap), saçın altında alında
    zbant = zb + H * .72
    bpy.ops.mesh.primitive_cylinder_add(vertices=40, radius=1, depth=1, end_fill_type='NOTHING', location=(0, 0, 0)); bt = bpy.context.object
    egim = math.atan2((a.z - e.z) * .55, (a.y - e.y))
    bt.data.transform(Matrix.Translation((0, yo, zbant - H * .02)) @ Matrix.Rotation(egim, 4, 'X') @ Matrix.Diagonal((xr * 1.5, yd * 1.5, H * .12, 1)))
    sw = bt.modifiers.new('s', 'SHRINKWRAP'); sw.target = ten; sw.wrap_method = 'NEAREST_SURFACEPOINT'; sw.offset = .006 * olc * BAS
    bpy.ops.object.modifier_apply(modifier=sw.name)
    sm = bt.modifiers.new('k', 'SOLIDIFY'); sm.thickness = .009 * olc * BAS; sm.offset = 1; bpy.ops.object.modifier_apply(modifier=sm.name); bpy.ops.object.shade_smooth()
    parca(bt, 'bant', s.M['bant'].copy())

    # ---- 6. bileklikler: sağdaki genişler, sola eşi eklenir
    bil = par['bilek']; mb = bil.data.materials[0]; s.kalici.remove(bil); bpy.data.objects.remove(bil)
    for k in 'rl':
        w = kem[f'hand_{k}'].head_local; el = kem[f'lowerarm_{k}'].head_local; d = w - el
        bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=.047 * olc, depth=.062 * olc, location=w - d * .13); h = bpy.context.object
        h.rotation_mode = 'QUATERNION'; h.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(d.normalized())
        bpy.ops.object.transform_apply(rotation=True, scale=True)
        bv = h.modifiers.new('b', 'BEVEL'); bv.width = .008 * olc; bv.segments = 2; bpy.ops.object.modifier_apply(modifier=bv.name); bpy.ops.object.shade_smooth()
        parca(h, 'bilek', mb, f'lowerarm_{k}')

    # ---- 7. ayakkabı tabanı: en alttaki şerit ayrı parça (vurgu rengi; ayakkabı rengi değişse de kalır)
    tb_ = par['taban']; zalt = min(v.co.z for v in tb_.data.vertices)
    bm = bmesh.new(); bm.from_mesh(tb_.data)
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, zalt + .022 * olc), plane_no=(0, 0, 1), dist=1e-5)
    bm.to_mesh(tb_.data); bm.free()
    tb_.data.materials.append(_mat('ts_tabanalt', VURGU, .5))
    for f in tb_.data.polygons: f.material_index = 1 if f.center.z < zalt + .022 * olc else 0
    bpy.ops.object.select_all(action='DESELECT'); tb_.select_set(True); bpy.context.view_layer.objects.active = tb_
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.separate(type='MATERIAL'); bpy.ops.object.mode_set(mode='OBJECT')
    for o in [o for o in bpy.context.scene.objects if o.type == 'MESH' and o.name.startswith('sade_taban')]:
        m = o.data.materials[min(f.material_index for f in o.data.polygons)]; o.data.materials.clear(); o.data.materials.append(m)
        for f in o.data.polygons: f.material_index = 0
        alt = m.name.startswith('ts_tabanalt'); o['tag'] = 'tabanalt' if alt else 'taban'; o.name = 'sade_tabanalt' if alt else 'sade_taban'; o.data.name = o.name
        if o not in s.kalici: s.kalici.append(o)

    # ---- yeni parçaları iskelete bağla (tek kemik)
    for o in yeni:
        kemik = 'head'
        if o['tag'] == 'bilek': kemik = 'lowerarm_r' if sum((v.co.x for v in o.data.vertices)) > 0 else 'lowerarm_l'
        vg = o.vertex_groups.new(name=kemik); vg.add(list(range(len(o.data.vertices))), 1, 'REPLACE')
        m = o.modifiers.new('a', 'ARMATURE'); m.object = ao; o.data.name = o.name; s.kalici.append(o)
    print('tenis_model: parçalar', sorted((o.name, o['tag'], len(o.data.vertices)) for o in s.kalici))

    # ---- parça sayısını azalt (2026-12-11, ekran turu r19: kare hızı 29 → 18 fps, parça başına ayrı derili çizim). Burun ve
    # kulak gövde ağına, iki bileklik tek ağa, yüz parçaları (göz akı, göz, kaş, ağız) dört malzemeli tek "yuz" ağına girer.
    # Köşe grupları ada göre birleşir; boyanabilir etiketler değişmez.
    def kat(hedef, digerleri, tag=None):
        bpy.ops.object.select_all(action='DESELECT')
        for o in digerleri: s.kalici.remove(o); o.select_set(True)
        hedef.select_set(True); bpy.context.view_layer.objects.active = hedef; bpy.ops.object.join()
        if tag: hedef['tag'] = tag; hedef.name = 'sade_' + tag; hedef.data.name = hedef.name
    ad = lambda n: [o for o in s.kalici if o.name == n or o.name.startswith(n + '_')]
    kat(ten, ad('sade_burun') + ad('sade_kulak'))
    bl = ad('sade_bilek'); kat(bl[0], bl[1:])
    kat(ad('sade_gozak')[0], ad('sade_goz') + ad('sade_kas') + ad('sade_agiz'), 'yuz')
    print('tenis_model: birleşik parçalar', sorted((o.name, o['tag'], len(o.data.vertices), len(o.data.materials)) for o in s.kalici))
