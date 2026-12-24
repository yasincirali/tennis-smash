#!/usr/bin/env python3
"""Çim zeminini Unity'siz çizer (yazılım OpenGL): python3 tool/cim/onizle.py cikti_klasoru [--hafif]
Renk işlevleri Assets/Resources/cim/*.cginc dosyalarından aynen derlenir. Kareler telefon çözünürlüğünde: geniş ve yayın kamerası,
bir de ayak hizasında yakın plan. (moderngl, numpy, Pillow)"""
import os, re, sys
import moderngl, numpy as np
from PIL import Image
CW, L = 8.23, 23.77; MID, NET = CW / 2, L / 2
KOK = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../unity/TennisSmash/Assets/Resources/cim")
HAFIF = "--hafif" in sys.argv
ON = """#version 330
#define float2 vec2
#define float3 vec3
#define float4 vec4
#define lerp mix
#define frac fract
#define saturate(x) clamp(x, 0.0, 1.0)
const vec3 GL = normalize(vec3(-.52, .76, -.36)), GUN = vec3(1., .95, .83) * .92, ORT = vec3(.30, .33, .34);
uniform mat4 VP; uniform vec3 goz; uniform sampler2D tel, harita;
""" + "const bool HAFIF = %s;\n" % ("true" if HAFIF else "false")
def oku(f): return open(os.path.join(KOK, f), encoding="utf-8").read()
ctx = moderngl.create_standalone_context(backend="egl")
def doku(f, sar, an):
    im = Image.open(os.path.join(KOK, f)).transpose(Image.FLIP_TOP_BOTTOM); t = ctx.texture(im.size, len(im.getbands()), im.tobytes()); t.build_mipmaps()
    t.filter = (moderngl.LINEAR_MIPMAP_LINEAR, moderngl.LINEAR); t.repeat_x = t.repeat_y = sar; t.anisotropy = an; return t
ZV = ON + "in vec2 p; uniform float yuk; out vec3 w; void main(){ w = vec3(p.x, yuk, p.y); gl_Position = VP * vec4(w, 1); }"
ZF = ON + oku("CimRenk.cginc") + """
in vec3 w; out vec4 c; uniform float cizgi; void main(){
 vec2 p = vec2(w.x + 4.115, 11.885 - w.z); vec4 h = texture(harita, CimHaritaUV(p)), t = texture(tel, vec2(p.x, w.z) / CIM_KARO), b = HAFIF ? h.aaaa : texture(tel, CimUzakUV(p)); float kenar, parlak, yon = CimYon(p.x, (b.r - .5) * .10, kenar);
 vec3 a = CimZemin(p, t, b, h.rgb, yon * kenar, normalize(goz - w), GL, cizgi, parlak); c = vec4(a * (GUN * GL.y + ORT) + vec3(.09, .09, .04) * parlak * GUN, 1); }"""
TV = ON + oku("CimRenk.cginc") + oku("CimTel.cginc") + """
in vec3 v; in vec2 r; in vec2 yer; uniform vec4 merkez; out vec3 renk; void main(){
 vec3 w = vec3(v.x + yer.x, 0, v.z + yer.y); vec2 p = vec2(w.x + 4.115, 11.885 - w.z); vec3 h = textureLod(harita, CimHaritaUV(p), 0.).rgb; float yatis, boy, parlak;
 w = CimTelYer(w, p, v.y, r, h, merkez, goz, yatis, boy); vec3 a = CimTelRenk(vec2(w.x + 4.115, 11.885 - w.z), v.y, r.y, h, yatis, normalize(goz - w), GL, parlak);
 renk = a * (GUN * GL.y + ORT) + vec3(.09, .09, .04) * parlak * v.y * GUN; gl_Position = VP * vec4(w, 1); }"""
TF = "#version 330\nin vec3 renk; out vec4 c; void main(){ c = vec4(renk, 1); }"
def bak(cy, cz, egim, fov, oran, cx=0., yaw=0.):
    e, a = np.radians(egim), np.radians(yaw); f = np.array([np.sin(a) * np.cos(e), -np.sin(e), np.cos(a) * np.cos(e)]); r = np.array([np.cos(a), 0, -np.sin(a)]); u = np.cross(f, r)
    g = np.array([cx, cy, cz]); V = np.eye(4); V[0, :3] = r; V[1, :3] = u; V[2, :3] = -f; V[:3, 3] = -V[:3, :3] @ g; n, uz = .3, 300; t = 1 / np.tan(np.radians(fov / 2))
    return (np.array([[t / oran, 0, 0, 0], [0, t, 0, 0], [0, 0, -(uz + n) / (uz - n), -2 * uz * n / (uz - n)], [0, 0, -1, 0]]) @ V).astype("f4"), g
def ciz(w, h, cam, ad, tel=None):
    T, H = doku("tel.png", True, 1 if HAFIF else 2), doku("harita.png", False, 1); T.use(0); H.use(1); VP, g = bak(*cam[:4], w / h, *cam[4:]); s = 4
    fb = ctx.framebuffer([ctx.renderbuffer((w, h), 4, samples=s)], ctx.depth_renderbuffer((w, h), samples=s)); fb.use(); fb.clear(.66, .80, .89, 1); ctx.enable(moderngl.DEPTH_TEST)
    p = ctx.program(vertex_shader=ZV, fragment_shader=ZF)
    def ver(p):
        for k, v in (("VP", VP.T.tobytes()),):
            if k in p: p[k].write(v)
        for k, v in (("goz", tuple(g)), ("tel", 0), ("harita", 1)):
            if k in p: p[k] = v
    ver(p)
    def dik(x0, x1, z0, z1, yuk, cz):
        p["yuk"] = yuk; p["cizgi"] = cz; b = ctx.buffer(np.array([[x0, z0], [x0, z1], [x1, z0], [x1, z1]], "f4").tobytes()); ctx.vertex_array(p, [(b, "2f", "p")]).render(moderngl.TRIANGLE_STRIP)
    dik(-34, 34, -24, 72, 0, 0.); s1, s2 = NET - 6.4, NET + 6.4
    for a in ((0, CW, 0, .1), (0, CW, L - .1, L), (0, .05, 0, L), (CW - .05, CW, 0, L), (0, CW, s1, s1 + .05), (0, CW, s2 - .05, s2), (MID - .025, MID + .025, s1, s2), (MID - .025, MID + .025, .1, .2), (MID - .025, MID + .025, L - .2, L - .1)):
        dik(a[0] - MID, a[1] - MID, NET - a[3], NET - a[2], .004, 1.)
    if tel:
        q = ctx.program(vertex_shader=TV, fragment_shader=TF); ver(q); q["merkez"] = (tel[0], tel[1], 1.5, 2.6); r = np.random.default_rng(3); n = 3000; dip = r.random((n, 2)); ra = r.random(n)
        v = np.zeros((n, 3, 5), "f4")
        for i, (e, uc) in enumerate(((-1, 0), (1, 0), (0, 1))): v[:, i] = np.stack([dip[:, 0], np.full(n, uc), dip[:, 1], np.full(n, e), ra], 1)
        x0, z0 = np.floor(tel[0]), np.floor(tel[1]); yer = np.array([[x0 + i, z0 + j] for i in range(-3, 4) for j in range(-3, 4)], "f4")
        ctx.vertex_array(q, [(ctx.buffer(v.tobytes()), "3f 2f", "v", "r"), (ctx.buffer(yer.tobytes()), "2f/i", "yer")]).render(moderngl.TRIANGLES, instances=len(yer))
    o = ctx.framebuffer([ctx.texture((w, h), 4)]); ctx.copy_framebuffer(o, fb); Image.frombytes("RGB", (w, h), o.read(components=3)).transpose(Image.FLIP_TOP_BOTTOM).save(ad)
if __name__ == "__main__":
    d = sys.argv[1]; os.makedirs(d, exist_ok=True); G = (18.913, -32.665, 33, 46); Y = (32.544, -41.919, 40, 30)
    ciz(1170, 2535, G, d + "/genis.png"); ciz(1170, 2535, Y, d + "/yayin.png")
    ciz(1170, 2535, (1.35, -19., -1, 28), d + "/yakin_telsiz.png"); ciz(1170, 2535, (1.35, -19., -1, 28), d + "/yakin.png", (0., -12.6))
    ciz(1170, 1170, (.5, -17.6, 4, 14), d + "/ayak.png", (0., -12.6))
