// Kumaş, ayakkabı ve raket görünüşü (2026-12-24, yasin: "oyuncuları ve skinleri blenderla üret"). Ağlar FBX'te (tool/karakter/kumas.py
// Blender'ın kumaş benzetimiyle, kort_ayakkabisi.py); burada yalnız ikinci açılımın dokuları malzemeye bağlanır: gri doku (.5 = etkisiz:
// gölge, dikiş, yaka fitili, örgü) ve kıvrım normali, Standard shader'ın "detail" yuvası. Renk ve desen eskisi gibi UV0'dan gelir:
// Dükkan'ın bütün parçaları aynı yoldan çalışır (Giy, DesenDoku değişmedi). Oyuncu ve rakip aynı dokuyu paylaşır, ek katman yok.
// Raket tool/karakter/raket_agi.py'nin yazdığı raket.bytes ağıdır: parça adları eski (tutus, bogaz, cerceve, kordaj), renk skinden, desen
// (sarma bandı, koruyucu bant, tel oluğu) gri dokudan. Dosyalar yoksa eski görünüş sürer.
using System.Collections.Generic;
using UnityEngine;

namespace TennisSmash.Game
{
    public partial class SporcuView
    {
        public static int KumasSay;   // ekran turu: son kurulan sporcuda kumaş dokusu bağlanan parça (forma, şort, ayakkabı = 3)
        static readonly int DET = Shader.PropertyToID("_DetailAlbedoMap"), DETN = Shader.PropertyToID("_DetailNormalMap"), DETK = Shader.PropertyToID("_DetailNormalMapScale");
        void KumasKur()
        {
            KumasSay = 0;
            foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                bool ayk = r.name.EndsWith("__ayakkabi", System.StringComparison.Ordinal);
                if (!ayk && !r.name.EndsWith("__forma", System.StringComparison.Ordinal) && !r.name.EndsWith("__sort", System.StringComparison.Ordinal)) continue;
                var ag = r.sharedMesh; if (ag == null || !ag.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1)) continue;   // eski FBX
                string k = ayk ? "karakter/ayakkabi" : KAYNAK[beden]; var a = Resources.Load<Texture2D>(k + "_kumas"); var n = Resources.Load<Texture2D>(k + "_kivrim"); if (a == null) continue;
                var ms = r.materials; if (ms.Length == 0 || !ms[0].HasProperty(DET)) continue; var m = ms[0];   // ayakkabıda yuva 0 = saya
                m.SetTexture(DET, a); if (n != null) { m.SetTexture(DETN, n); m.SetFloat(DETK, 1f); m.EnableKeyword("_NORMALMAP"); }
                m.SetFloat("_UVSec", 1f); m.EnableKeyword("_DETAIL_MULX2"); r.materials = ms; KumasSay++;
            }
        }

        // ---------- raket ----------
        class RaketParca { public string ad; public Mesh ag; }
        static List<RaketParca> raketAg;
        static List<RaketParca> RaketOku()
        {
            if (raketAg != null) return raketAg; raketAg = new List<RaketParca>(); var ta = Resources.Load<TextAsset>("karakter/raket"); if (ta == null) return raketAg;
            using (var o = new System.IO.BinaryReader(new System.IO.MemoryStream(ta.bytes)))
            {
                int n = o.ReadInt32();
                for (int i = 0; i < n; i++)
                {
                    string ad = System.Text.Encoding.ASCII.GetString(o.ReadBytes(o.ReadInt32())); int nv = o.ReadInt32(), ni = o.ReadInt32(); var v = new Vector3[nv]; var nr = new Vector3[nv]; var uv = new Vector2[nv]; var ix = new int[ni];   // yüz yönü dönüşümsüz: aynı sayılar sol elli uzayda da dışarı bakar
                    for (int j = 0; j < nv; j++) { v[j] = new Vector3(o.ReadSingle(), o.ReadSingle(), o.ReadSingle()); nr[j] = new Vector3(o.ReadSingle(), o.ReadSingle(), o.ReadSingle()); uv[j] = new Vector2(o.ReadSingle(), o.ReadSingle()); }
                    for (int j = 0; j < ni; j++) ix[j] = o.ReadInt32();
                    var m = new Mesh { name = "raket_" + ad }; m.vertices = v; m.normals = nr; m.uv = uv; m.triangles = ix; m.RecalculateBounds(); raketAg.Add(new RaketParca { ad = ad, ag = m });
                }
            }
            return raketAg;
        }
        // Ölçüler eski raketle aynı (baş merkezi .52, yarı eksenler .13 ve .165): temas, el ve içten geçme ölçümü değişmez.
        bool RaketYeni(Transform kok)
        {
            var l = RaketOku(); if (l.Count == 0) return false; var doku = Resources.Load<Texture2D>("karakter/raket_doku");
            var koyu = Kit.Lit(Kit.Hex("#14213D"), .5f); var tutus = Kit.Lit(Kit.Hex("#F6F1E7"), .2f); koyu.mainTexture = doku; tutus.mainTexture = doku;
            foreach (var p in l) Kit.MeshObj(p.ad, kok, p.ag, p.ad == "tutus" ? tutus : koyu, true);
            Kit.MeshObj("kordaj", kok, Disk(.126f, .160f, .0166f), Kit.Clear(new Color(1f, 1f, 1f, .7f), Kordaj())).transform.localPosition = new Vector3(0, 0, .52f); return true;
        }
        // Kordaj: 16 dikey, 19 yatay ince tel (eski doku 2 cm'lik kalın file gibiydi); bir hücre 1,66 cm (Disk).
        static Texture2D kordajDoku;
        static Texture2D Kordaj()
        {
            if (kordajDoku != null) return kordajDoku; const int n = 32; kordajDoku = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4, name = "kordaj" };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { bool d = x < 3, e = y < 3; byte t = (byte)(d && e ? 225 : x == 1 || y == 1 ? 255 : 235); px[y * n + x] = new Color32(t, t, t, (byte)(d || e ? 255 : 0)); }
            kordajDoku.SetPixels32(px); kordajDoku.Apply(true, true); return kordajDoku;
        }
    }
}
