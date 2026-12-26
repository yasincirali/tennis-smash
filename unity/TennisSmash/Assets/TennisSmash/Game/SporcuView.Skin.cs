// Baskılı skinler (2026-12-26, yasin: "skin kısmı daha göze hitap eder olmalı"; Core/Skin.cs, Resources/skin). Parçanın baskısı varsa
// ağın malzemesi TennisSmash/Skin'e geçer (renk baskısı + maske: metal, ışıma, parlaklık); yoksa eski malzeme geri gelir. Ağ, yüzey
// sayısı ve çizim çağrısı aynı kalır; oyuncu ve rakip aynı yoldan giyinir (ek katman yok). Dokular anahtar başına bir kez yüklenir.
// Kor ışıması (yalnız ışıyan maskeli parça) karede tek sayı yazar: Isit().
using System.Collections.Generic;
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public partial class SporcuView
    {
        static Shader skinS; static bool skinArandi;
        static readonly int S_MASKE = Shader.PropertyToID("_Maske"), S_DETK = Shader.PropertyToID("_DetayK"), S_BUV = Shader.PropertyToID("_BaskiUv"), S_DUV = Shader.PropertyToID("_DetayUv"), S_ISI = Shader.PropertyToID("_Isi"), S_KENAR = Shader.PropertyToID("_Kenar"), S_PAR = Shader.PropertyToID("_Glossiness");
        readonly Dictionary<Renderer, Material> skinM = new Dictionary<Renderer, Material>(), asilM = new Dictionary<Renderer, Material>();
        readonly List<Material> isili = new List<Material>();
        string ekBiye, ekCorap, ekTaban, ekLastik, ekBagcik; Kisi kisiSon = Kisi.Ilk; Mesh kordajDuz; static Mesh kordajSkin;
        public static float VitrinDon;   // Dükkan ve Oyuncum'da parmakla ya da seçince dönüş (Menu.Vitrin.cs), derece
        public static int SkinSay;   // ekran turu: son Giy'de baskı giyen yüzey

        static Texture2D SkinDoku(string ad) { return Resources.Load<Texture2D>("skin/" + ad); }

        // Baskıyı giydirir; true = bu yüzey bitti. Baskısı olmayan yüzeyde eski malzemeye döner ve false verir (eski boyama sürer).
        bool SkinGiy(Renderer r, string ad, string et, Gorunus g)
        {
            string an = null; int parca = -1; float baski = 0f, detay = 1f, detayK = 2f, par = .18f, kenar = .10f;
            if (et == "forma") { an = g.formaSkin; parca = 0; baski = 2f; }
            else if (et == "sort") { an = g.sortSkin; parca = 1; baski = 2f; }
            else if (et == "ayakkabi") { an = g.ayakkabiSkin; parca = 3; baski = 1f; par = .30f; }
            else if (et == "bant" || et == "bilek") { an = g.bantSkin; parca = 4; detay = 0f; kenar = .06f; }
            else if (ad == "tutus" || ad == "bogaz" || ad == "cerceve") { an = g.raketSkin; parca = 2; detay = 0f; detayK = 1f; par = ad == "tutus" ? .15f : .55f; kenar = .04f; }
            else if (ad == "kordaj") return KordajGiy(r, g.raketSkin);
            else return false;
            if (!skinArandi) { skinArandi = true; skinS = Resources.Load<Shader>("skin/Skin"); if (skinS == null || !skinS.isSupported) { Debug.LogWarning("Tennis Smash: skin shader yok ya da desteklenmiyor; düz renkler sürüyor"); skinS = null; } }
            string dosya = an != null ? an + "_" + Skin.KAT_DOSYA[parca] : null; Texture2D b = dosya != null && skinS != null ? SkinDoku(dosya) : null;
            if (b != null && baski > 1.5f) { var ag = (r as SkinnedMeshRenderer) != null ? ((SkinnedMeshRenderer)r).sharedMesh : null; if (ag == null || !ag.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord2)) b = null; }   // kalıpsız eski ağ
            var ms = r.sharedMaterials; if (ms.Length == 0) return false; Material asil;
            if (!asilM.TryGetValue(r, out asil)) { ms = r.materials; asil = ms[0]; asilM[r] = asil; }
            if (b == null) { if (ms[0] != asil) { ms[0] = asil; r.sharedMaterials = ms; } return false; }
            Material m; if (!skinM.TryGetValue(r, out m)) { m = new Material(skinS) { name = "skin_" + (et.Length > 0 ? et : ad) }; skinM[r] = m; m.SetFloat(S_BUV, baski); m.SetFloat(S_DUV, detay); m.SetFloat(S_DETK, detayK); m.SetFloat(S_PAR, par); m.SetFloat(S_KENAR, kenar);
                if (asil.HasProperty(DET)) { if (parca == 2) m.SetTexture(DET, asil.mainTexture); else { var d = asil.GetTexture(DET); if (d != null) m.SetTexture(DET, d); var n = asil.GetTexture(DETN); if (n != null) m.SetTexture(DETN, n); } } }
            var mk = SkinDoku(dosya + "_m"); m.mainTexture = b; m.SetTexture(S_MASKE, mk != null ? mk : Texture2D.blackTexture); m.SetFloat(S_ISI, 1f); if (mk != null) isili.Add(m);
            ms[0] = m; r.sharedMaterials = ms; SkinSay++; return true;
        }

        // Kordaj: baskılı rakette 504×640'lık tek resim (tel + şablon baskısı); düz rakette eski karo doku. Disk aynı, yalnız açılımı değişir.
        bool KordajGiy(Renderer r, string an)
        {
            var mf = r.GetComponent<MeshFilter>(); Texture2D t = an != null ? SkinDoku(an + "_kordaj") : null; if (mf == null) return false; if (kordajDuz == null) kordajDuz = mf.sharedMesh;
            if (t == null) { mf.sharedMesh = kordajDuz; if (r.material.mainTexture != Kordaj()) r.material.mainTexture = Kordaj(); return false; }
            if (kordajSkin == null)
            {
                kordajSkin = Instantiate(kordajDuz); kordajSkin.name = "kordaj_skin"; var v = kordajSkin.vertices; var b = kordajSkin.bounds; var uv = new Vector2[v.Length];
                for (int i = 0; i < v.Length; i++) uv[i] = new Vector2((v[i].x - b.min.x) / b.size.x, (v[i].z - b.min.z) / b.size.z); kordajSkin.uv = uv;
            }
            mf.sharedMesh = kordajSkin; r.material.mainTexture = t; r.material.color = new Color(1f, 1f, 1f, .95f); return true;
        }

        // Gövde atlasında parçaların boyadığı hücreler (biye, çorap; ayakkabının tabanı, lastiği, bağcığı). Yalnız değişince.
        void GovdeBoya(string biye, string corap, string taban, string lastik, string bagcik)
        {
            SkinSay = 0; if (biye == ekBiye && corap == ekCorap && taban == ekTaban && lastik == ekLastik && bagcik == ekBagcik) return;
            ekBiye = biye; ekCorap = corap; ekTaban = taban; ekLastik = lastik; ekBagcik = bagcik; KisiGiy(kisiSon);
        }

        // Kor ışıması: ışıyan parça yoksa iş yok (karede en çok 8 sayı).
        public void Isit(int ralli) { if (isili.Count == 0) return; float k = Skin.Isi(Saat.T, ralli, Kamera.HareketAzalt); for (int i = 0; i < isili.Count; i++) isili[i].SetFloat(S_ISI, k); }
        void OnDestroy() { foreach (var m in skinM.Values) if (m != null) Destroy(m); }
    }
}
