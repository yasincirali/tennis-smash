// Çim turnuva kortu (2026-12-23, yasin: "çim saha da ekleyelim"; 2026-12-24: "Çim hissi çok daha gerçekçi olmalı").
// İlk sürüm (r231-r240) zemini kodla boyanmış tek dokuydu: şerit iki yeşil arasında renk farkı, aşınma kahverengi leke gibi duruyordu,
// yakından tel yoktu. Şimdi zemin kendi shader'ıyla çizilir (Resources/cim/CimZemin.shader, renk kuralları CimRenk.cginc'te):
//  • Teller tek tek çizilmiş bir dokudan gelir (tool/cim/doku_uret.py; fotoğraf yok). Biçme makinesi telleri bir ileri bir geri
//    yatırır: şerit boya değil yatış yönüdür, ışığa ve bakış yönüne göre açılıp koyulur.
//    Şerit CW / 8 (1,03 m): tekler kortuna tam sekiz şerit düşer, yan çizgiler ve orta çizgi hep şerit sınırında durur; şeritler
//    topun gidiş yönüyle aynı olduğu için top bir vuruşta şerit değiştirip titreşmez.
//  • Aşınma haritadan (harita.png): arka çizginin gerisinde çim önce sararır, sonra seyrelir, en çok basılan yerde toprak çıkar;
//    alçak tel önce gider. Servis kutusunda ve file önünde tek tük sararma.
//  • Çizgi çimin üstüne sürülmüş boyadır: aradan tel görünür, oyuncunun gölgesi üstüne düşer.
//  • Maç sonu çekiminde (kamera oyuncuya yaklaşınca) ayağın çevresinde gerçek üçgen teller çıkar (Teller). Oyun sırasında çizilmez.
//  • Çevre (Cevre.Cim.cs): çitin önünde budanmış çalı ve çiçekler, tribünün arkasında ağaç tepeleri; renkler oyunun kendi kulüp paleti
//    (orman yeşili, altın, krem). Gerçek bir turnuvanın adı, logosu ya da renk düzeni kullanılmaz.
// Fizik Surface.Cim'den gelir ve değişmedi; Core bu dosyayı bilmez.
// Maliyet: tek düzlem, tek geçiş, piksel başına üç doku örneği (hafif telefonda iki; eski sürüm üst üste iki yüzeyi Standard ile çiziyordu); kort kurulurken
// doku hesabı yok. Telefonda süre ölçülmedi.
using System.Collections.Generic;
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public static class CimKort
    {
        static Texture2D tel, harita; static Shader zeminS, telS;   // Resources varlıkları: kortla silinmez
        static bool Yukle()
        {
            if (zeminS == null) { zeminS = Resources.Load<Shader>("cim/CimZemin"); telS = Resources.Load<Shader>("cim/CimTel"); tel = Resources.Load<Texture2D>("cim/tel"); harita = Resources.Load<Texture2D>("cim/harita"); }
            return zeminS != null && zeminS.isSupported && tel != null && harita != null;
        }
        // Belleği 3 GB'ın altındaki telefon: zeminde bir doku örneği eksik, yakın plan telleri yok (aynı renk ve şerit).
        public const int HAFIF_MB = 3000; public static bool Hafif { get { return SystemInfo.systemMemorySize < HAFIF_MB; } }
        // cizgi: çimin üstüne sürülmüş beyaz boya. Shader yoksa (beklenmez) düz yeşil / düz beyaz: kort yine oynanır.
        public static Material Malzeme(bool cizgi)
        {
            if (!Yukle()) { Debug.LogWarning("Tennis Smash: çim shader'ı yok, düz renk"); return cizgi ? Kit.Unlit(new Color(.95f, .96f, .97f)) : Kit.Lit(Kit.Hex("#5a7c33"), .05f); }
            var m = new Material(zeminS); m.SetTexture("_Tel", tel); m.SetTexture("_Harita", harita); m.SetFloat("_Cizgi", cizgi ? 1f : 0f); if (Hafif) { m.EnableKeyword("CIM_HAFIF"); tel.anisoLevel = 1; } return m;
        }

        public static void Zemin(Transform kort)
        {
            var v = new List<Vector3>(); var ix = new List<int>(); Kit.Rect(v, ix, -30f, Court.CW + 30f, -60f, Court.L + 12f, 0f);
            Kit.MeshObj("cim_zemin", kort, Kit.FromLists("cim_zemin", v, ix), Malzeme(false), true).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // ---------- yakın plandaki teller ----------
        // 1 m²'lik tek mesh (TEL_N tel, tel başına bir üçgen) dünyanın metre ızgarasına oturur: kamera ya da oyuncu yürüse de tel yerinde
        // durur. Yalnız merkezin DIS yarıçapındaki parçalar açılır; kenarda tel boyu sıfıra iner (shader), sınır görünmez.
        const int TEL_N = 3000, PARCA = 6; const float IC = 1.5f, DIS = 2.6f;
        public sealed class Teller
        {
            readonly Transform kok; readonly Transform[] p = new Transform[PARCA * PARCA]; readonly Material m;
            Teller(Transform kort)
            {
                kok = new GameObject("cim_teller").transform; kok.SetParent(kort, false); m = new Material(telS); m.SetTexture("_Harita", harita);
                var r = new System.Random(3); var v = new List<Vector3>(TEL_N * 3); var uv = new List<Vector2>(TEL_N * 3); var ix = new List<int>(TEL_N * 3);
                for (int i = 0; i < TEL_N; i++)
                {
                    float x = (float)r.NextDouble(), z = (float)r.NextDouble(), t = (float)r.NextDouble();
                    v.Add(new Vector3(x, 0f, z)); v.Add(new Vector3(x, 0f, z)); v.Add(new Vector3(x, 1f, z));
                    uv.Add(new Vector2(-1f, t)); uv.Add(new Vector2(1f, t)); uv.Add(new Vector2(0f, t)); ix.Add(i * 3); ix.Add(i * 3 + 1); ix.Add(i * 3 + 2);
                }
                var mesh = Kit.FromLists("cim_teli", v, ix, uv); mesh.bounds = new Bounds(new Vector3(.5f, .02f, .5f), new Vector3(1.1f, .1f, 1.1f));
                for (int i = 0; i < p.Length; i++) { var o = Kit.MeshObj("cim_teli", kok, mesh, m, true); o.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; p[i] = o.transform; }
                kok.gameObject.SetActive(false);
            }
            public static Teller Kur(Transform kort) { return Yukle() && telS != null && telS.isSupported && !Hafif ? new Teller(kort) : null; }
            public void Goster(bool acik, Vector3 merkez)
            {
                if (kok.gameObject.activeSelf != acik) kok.gameObject.SetActive(acik); if (!acik) return;
                m.SetVector("_Merkez", new Vector4(merkez.x, merkez.z, IC, DIS)); int x0 = Mathf.FloorToInt(merkez.x) - PARCA / 2 + 1, z0 = Mathf.FloorToInt(merkez.z) - PARCA / 2 + 1;
                for (int i = 0; i < p.Length; i++)
                {
                    float x = x0 + i % PARCA, z = z0 + i / PARCA; float dx = Mathf.Max(0f, Mathf.Abs(merkez.x - x - .5f) - .5f), dz = Mathf.Max(0f, Mathf.Abs(merkez.z - z - .5f) - .5f);
                    bool a = dx * dx + dz * dz < DIS * DIS; if (p[i].gameObject.activeSelf != a) p[i].gameObject.SetActive(a); if (a) p[i].localPosition = new Vector3(x, 0f, z);
                }
            }
        }

        // ---------- çevre dokuları (Cevre.Cim.cs) ----------
        public static Texture2D Doku(Color32[] px, int w, int h, TextureWrapMode sar)
        {
            // Trilinear + anizotropi: yaprak dokusu uzakta kaynamasın.
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = sar, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            t.SetPixels32(px); t.Apply(true, true); return t;
        }

        static float Karma(int x, int y, int t)
        {
            unchecked { uint n = (uint)x * 374761393u + (uint)y * 668265263u + (uint)t * 1274126177u; n = (n ^ (n >> 13)) * 1274126177u; return ((n ^ (n >> 16)) & 0xffff) / 65535f; }
        }
        // Değer gürültüsü; kafes sx × sy'de sarar (karo dikişsiz tekrar etsin).
        public static float Gurultu(float x, float y, int sx, int sy, int t)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y); float fx = x - xi, fy = y - yi; fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            int x0 = ((xi % sx) + sx) % sx, x1 = (x0 + 1) % sx, y0 = ((yi % sy) + sy) % sy, y1 = (y0 + 1) % sy;
            float a = Karma(x0, y0, t), b = Karma(x1, y0, t), c = Karma(x0, y1, t), d = Karma(x1, y1, t);
            return (a + (b - a) * fx) * (1f - fy) + (c + (d - c) * fx) * fy;
        }
    }
}
