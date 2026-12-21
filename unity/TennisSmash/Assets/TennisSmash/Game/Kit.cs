// Görünüm yardımcıları: Core → dünya çevirisi, malzeme ve kodla üretilen mesh'ler (graybox).
// Neden kendi mesh üreticimiz (2026-12-08): GameObject.CreatePrimitive her nesneye çarpıştırıcı ekler ve fizik modülü ister;
// tenis graybox'ında fizik yok (top ve oyuncular Core'da), manifest'e physics modülü girmesin. Mesh'ler kurulumda bir kez
// üretilir ve paylaşılır, karede ayırma yok.
// Çeviri Birdie Kit.W ile birebir (2026-12-08): dünya = (x − MID, z, NET − y). Kamera benim arkamda +Z'ye bakar; ekranda sağ
// = x büyük = benim sağım (Court.InServiceBox notu aynı kabulü yapar).
using System.Collections.Generic;
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public static class Kit
    {
        public static Vector3 W(float x, float y, float z) { return new Vector3(x - Court.MID, z, Court.NET - y); }

        // Yalnız DemoKurulum'un "her zaman dahil" listesindeki shader'lar (Standard, Unlit/Color, Sprites/Default,
        // Legacy Shaders/Particles/Additive): cihazda Shader.Find null dönmesin.
        static Shader std, unl, spr, add;
        public static Material Lit(Color c, float smooth = .2f)
        {
            if (std == null) std = Shader.Find("Standard");
            var m = new Material(std != null ? std : Shader.Find("Sprites/Default")); m.color = c;
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            return m;
        }
        public static Material Unlit(Color c) { if (unl == null) unl = Shader.Find("Unlit/Color"); var m = new Material(unl != null ? unl : Shader.Find("Sprites/Default")); m.color = c; return m; }
        // Saydam, iki yüzlü (Sprites/Default Cull Off): gölge lekesi, iniş halkası, file ağı.
        public static Material Clear(Color c, Texture t = null) { if (spr == null) spr = Shader.Find("Sprites/Default"); var m = new Material(spr); m.color = c; if (t != null) m.mainTexture = t; return m; }
        public static Material Additive(Color c, Texture t = null)
        {
            if (add == null) add = Shader.Find("Legacy Shaders/Particles/Additive");
            var m = new Material(add != null ? add : Shader.Find("Sprites/Default"));
            if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", c); else m.color = c;
            if (t != null) m.mainTexture = t; return m;
        }

        public static Color Hex(string h) { Color c; return ColorUtility.TryParseHtmlString(h, out c) ? c : Color.magenta; }

        public static GameObject MeshObj(string name, Transform parent, Mesh mesh, Material m, bool shadows = false)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m;
            r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = shadows;
            return g;
        }

        // ---------- dokular (kurulumda bir kez) ----------
        public static Texture2D RadialTex(int n = 64)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false); t.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[n * n]; float h = (n - 1) * .5f;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            { float d = Mathf.Sqrt((x - h) * (x - h) + (y - h) * (y - h)) / h, a = Mathf.Clamp01(1f - d); px[y * n + x] = new Color32(255, 255, 255, (byte)(a * a * 255)); }
            t.SetPixels32(px); t.Apply(false, true); return t;
        }
        // Kenar karartması (2026-12-20, gece ve salon kortu): ortası saydam, iç yarıçaptan dışa doğru koyulaşan doku (alfa = karanlık).
        public static Texture2D KenarTex(int n = 64, float ic = .45f)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false); t.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[n * n]; float h = (n - 1) * .5f;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            { float d = Mathf.Sqrt((x - h) * (x - h) + (y - h) * (y - h)) / h, a = Mathf.Clamp01((d - ic) / (1f - ic)); a = a * a * (3f - 2f * a); px[y * n + x] = new Color32(0, 0, 0, (byte)(a * 255)); }
            t.SetPixels32(px); t.Apply(false, true); return t;
        }
        public static Texture2D RingTex(int n, float kalin)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false); t.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[n * n]; float h = (n - 1) * .5f;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            { float d = Mathf.Sqrt((x - h) * (x - h) + (y - h) * (y - h)) / h, a = Mathf.Clamp01(1f - Mathf.Abs(d - (1f - kalin)) / kalin); px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255)); }
            t.SetPixels32(px); t.Apply(false, true); return t;
        }
        public static Texture2D NetTex()
        {
            const int n = 16; var t = new Texture2D(n, n, TextureFormat.RGBA32, false); t.wrapMode = TextureWrapMode.Repeat;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) px[y * n + x] = (x < 2 || y < 2) ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
            t.SetPixels32(px); t.Apply(true, true); return t;
        }

        // Kort filesi dokusu (2026-12-17, yasin: "file gerçekçi değil"): bir hücre = bir file gözü (4,5 cm, ITF Kural 3: top
        // geçemeyecek kadar sık). Örgü ipi ~4 mm (32 piksellik hücrede 3 px), kenarı yumuşak; düğüm noktası biraz kalın, ipin
        // ortası kenarından açık (yuvarlak ipin parlaklığı; renk malzemeden, burada yalnız ton ve saydamlık). Mip zinciri elle:
        // uzakta göz hücresi pikselden küçülünce ortalama saydamlık ipi neredeyse siler (gerçek filede ip gölgesi ve kalınlığı
        // uzaktan koyu bir tül gibi görünür), bu yüzden alt mip'lerde saydamlık biraz güçlendirilir. Kurulumda bir kez.
        public static Texture2D FileTex()
        {
            const int n = 32; var t = new Texture2D(n, n, TextureFormat.RGBA32, true); t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Trilinear; t.anisoLevel = 8;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                // ipin eksenine (hücre kenarına) uzaklık, piksel merkezinden
                float dx = Mathf.Min(x + .5f, n - x - .5f), dy = Mathf.Min(y + .5f, n - y - .5f);
                float ip = 1.5f, dugum = (dx < 3f && dy < 3f) ? .9f : 0f;   // ip yarı kalınlığı (px), düğümde ek
                float ax = Mathf.Clamp01(ip + dugum + .5f - dx), ay = Mathf.Clamp01(ip + dugum + .5f - dy), a = Mathf.Max(ax, ay);
                float ton = 1f - .35f * Mathf.Clamp01(Mathf.Min(dx, dy) / (ip + dugum));   // ipin ortası açık, kenarı koyu
                byte c = (byte)(255 * ton); px[y * n + x] = new Color32(c, c, c, (byte)(a * 255));
            }
            t.SetPixels32(px, 0);
            int w = n;
            for (int m = 1; m < t.mipmapCount; m++)
            {   // ham ortalama zinciri px'te sürer; çıktı mip'i saydamlığı güçlendirilmiş kopyadır
                int w2 = Mathf.Max(1, w / 2); var ham = new Color32[w2 * w2]; var cik = new Color32[w2 * w2]; float guclen = Mathf.Min(1.7f, 1f + .18f * (m - 1));
                for (int y = 0; y < w2; y++) for (int x = 0; x < w2; x++)
                {
                    float r = 0, a = 0;
                    for (int k = 0; k < 4; k++) { var c = px[Mathf.Min(w - 1, y * 2 + k / 2) * w + Mathf.Min(w - 1, x * 2 + k % 2)]; r += c.r; a += c.a; }
                    byte rb = (byte)(r / 4f); ham[y * w2 + x] = new Color32(rb, rb, rb, (byte)(a / 4f)); cik[y * w2 + x] = new Color32(rb, rb, rb, (byte)Mathf.Min(255f, a / 4f * guclen));
                }
                t.SetPixels32(cik, m); px = ham; w = w2;
            }
            t.Apply(false, true); return t;
        }

        // ---------- mesh'ler ----------
        static Mesh Bitir(string ad, List<Vector3> v, List<int> i, List<Vector2> uv = null)
        {
            var m = new Mesh { name = ad }; m.SetVertices(v); m.SetTriangles(i, 0); if (uv != null) m.SetUVs(0, uv);
            m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }

        // Kapsül: y ekseni boyunca, merkez orijinde; yarıçap r, toplam boy h (h ≥ 2r). Küre halkaları ortadan ikiye ayrılıp
        // üst yarı +, alt yarı − kaydırılır.
        public static Mesh Capsule(float r, float h, int seg = 16, int ring = 8)
        {
            var v = new List<Vector3>(); var ix = new List<int>(); float yarim = Mathf.Max(0, h * .5f - r);
            int rows = ring * 2 + 1;
            for (int j = 0; j <= rows; j++)
            {
                int k = j <= ring ? j : j - 1; float a = Mathf.PI * k / (ring * 2), y = Mathf.Cos(a) * r + (j <= ring ? yarim : -yarim), rr = Mathf.Sin(a) * r;
                for (int s = 0; s <= seg; s++) { float b = 2 * Mathf.PI * s / seg; v.Add(new Vector3(Mathf.Cos(b) * rr, y, Mathf.Sin(b) * rr)); }
            }
            for (int j = 0; j < rows; j++) for (int s = 0; s < seg; s++)
            { int a0 = j * (seg + 1) + s, a1 = a0 + seg + 1; ix.Add(a0); ix.Add(a0 + 1); ix.Add(a1); ix.Add(a0 + 1); ix.Add(a1 + 1); ix.Add(a1); }
            return Bitir("kapsul", v, ix);
        }
        public static Mesh Sphere(int seg = 16, int ring = 10) { return Capsule(.5f, 1f, seg, ring / 2 < 2 ? 2 : ring / 2); }

        // Silindir: taban y = 0, tepe y = 1, yarıçap 1 (ölçekle boyutlandırılır), kapaklı.
        public static Mesh Cylinder(int seg = 12)
        {
            var v = new List<Vector3>(); var ix = new List<int>();
            for (int s = 0; s <= seg; s++) { float b = 2 * Mathf.PI * s / seg; var p = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)); v.Add(p); v.Add(p + Vector3.up); }
            for (int s = 0; s < seg; s++) { int a = s * 2; ix.Add(a); ix.Add(a + 1); ix.Add(a + 2); ix.Add(a + 1); ix.Add(a + 3); ix.Add(a + 2); }
            int c0 = v.Count; v.Add(Vector3.zero); int c1 = v.Count; v.Add(Vector3.up);
            for (int s = 0; s < seg; s++) { int a = s * 2; ix.Add(c0); ix.Add(a); ix.Add(a + 2); ix.Add(c1); ix.Add(a + 3); ix.Add(a + 1); }
            return Bitir("silindir", v, ix);
        }

        // Yatay dörtgen (y = 0 düzleminde, yukarı bakar), merkez orijin, 1 × 1. Halka, leke, işaret için.
        public static Mesh FlatQuad()
        {
            var v = new List<Vector3> { new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f) };
            var uv = new List<Vector2> { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            return Bitir("duz", v, new List<int> { 0, 1, 2, 0, 2, 3 }, uv);
        }

        // Core koordinatında yatay dikdörtgeni (x0..x1, y0..y1) yükseklik h'de listeye ekler (çizgiler tek mesh'te birleşir).
        public static void Rect(List<Vector3> v, List<int> ix, float x0, float x1, float y0, float y1, float h)
        {
            int b = v.Count; v.Add(W(x0, y0, h)); v.Add(W(x0, y1, h)); v.Add(W(x1, y1, h)); v.Add(W(x1, y0, h));
            // W y'yi ters çevirir (z = NET − y): yukarı bakan sıra için üçgenler buna göre.
            ix.Add(b); ix.Add(b + 2); ix.Add(b + 1); ix.Add(b); ix.Add(b + 3); ix.Add(b + 2);
        }
        public static Mesh FromLists(string ad, List<Vector3> v, List<int> ix, List<Vector2> uv = null) { return Bitir(ad, v, ix, uv); }
    }
}
