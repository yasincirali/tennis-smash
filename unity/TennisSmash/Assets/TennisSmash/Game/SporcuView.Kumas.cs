// Raket tool/karakter/raket_agi.py'nin yazdığı raket.bytes ağıdır (2026-12-24): parça adları eski (tutus, bogaz, cerceve, kordaj), renk skinden,
// desen (sarma bandı, koruyucu bant, tel oluğu) gri dokudan. Dosya yoksa eski görünüş sürer. Kumaş ve ayakkabı SporcuView.Kesim.cs'te (2026-12-26).
using System.Collections.Generic;
using UnityEngine;

namespace TennisSmash.Game
{
    public partial class SporcuView
    {
        static readonly int DET = Shader.PropertyToID("_DetailAlbedoMap"), DETN = Shader.PropertyToID("_DetailNormalMap");
        // ---------- raket ----------
        class RaketParca { public string ad; public readonly Mesh[] ag = new Mesh[3]; public Mesh Ag(int d) { return ag[d]; } }   // düzeyler: SporcuView.Kesim.cs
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
                    var m = new Mesh { name = "raket_" + ad }; m.vertices = v; m.normals = nr; m.uv = uv; m.triangles = ix; m.RecalculateBounds(); var pr = new RaketParca { ad = ad }; pr.ag[0] = m;
                    for (int d = 1; d < 3; d++) { var uz = new int[o.ReadInt32()]; for (int j = 0; j < uz.Length; j++) uz[j] = o.ReadInt32(); var y = pr.ag[d] = Instantiate(m); y.name = m.name + "_d" + d; Sadele(y, uz); }
                    raketAg.Add(pr);
                }
            }
            return raketAg;
        }
        // Ölçüler eski raketle aynı (baş merkezi .52, yarı eksenler .13 ve .165): temas, el ve içten geçme ölçümü değişmez.
        bool RaketYeni(Transform kok)
        {
            var l = RaketOku(); if (l.Count == 0) return false; var doku = Resources.Load<Texture2D>("karakter/raket_doku");
            var koyu = Kit.Lit(Kit.Hex("#14213D"), .5f); var tutus = Kit.Lit(Kit.Hex("#F6F1E7"), .2f); koyu.mainTexture = doku; tutus.mainTexture = doku;
            foreach (var p in l) Kit.MeshObj(p.ad, kok, p.Ag(Duzey), p.ad == "tutus" ? tutus : koyu, true);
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
