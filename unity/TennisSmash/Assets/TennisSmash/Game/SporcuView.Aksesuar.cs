// Aksesuarlar (2026-12-26, yasin: "Yine saç modelleri ve aksesuarlar falan da seçişebilmeli"): baş, göz, bilek ve kulak yuvası; birlikte takılır, her biri
// çıkarılabilir (Core/Katalog.cs Kategori.Bas..Kulak). Modeller tool/karakter/aksesuar.py'den (kesim/ak_<model>.bytes), iki gövdede aynı üçgen. Saç bandı ve
// bant bilekliği rengini ve baskısını Bant parçasından alır (Skin.shader), ötekiler üç renkle boyanır (Aksesuar.shader). Oyuncu ve rakip aynı yoldan geçer.
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public struct Aksesuar { public string model; public Color r1, r2, r3; }

    public partial class SporcuView
    {
        static readonly int S_R1 = Shader.PropertyToID("_R1"), S_R2 = Shader.PropertyToID("_R2"), S_R3 = Shader.PropertyToID("_R3");
        void AksesuarGiy(Gorunus g)
        {
            if (yeniR[K_BAS] == null) return; string bas = yeniAd[K_BAS];
            Tak(K_BAS, g.bas, g); Tak(K_GOZ, g.goz, g); Tak(K_BILEK, g.bilek, g); Tak(K_KULAK, g.kulak, g); if (yeniAd[K_BAS] != bas) SacAgi();
            var s = yeniR[K_SAC].sharedMaterial; if (s != null) s.SetColor(S_TOKA, g.bant);   // toka ve örgü bağı bantla aynı renk
        }
        void Tak(int y, Aksesuar a, Gorunus g)
        {
            var r = yeniR[y]; string ad = a.model != null ? "ak_" + a.model : null; var k = ad != null ? KesimOku(ad) : null; if (k == null || k.ag[beden] == null) { r.enabled = false; yeniAd[y] = null; return; }
            bool bant = a.model == "bant" || a.model == "bilek"; var m = r.sharedMaterial; if (m != null && (m.shader == skinS) != bant) { Destroy(m); m = null; }
            if (m == null) { m = new Material(bant ? skinS : Resources.Load<Shader>("kesim/Aksesuar")) { name = YENI_AD[y] }; r.sharedMaterial = m; if (bant) { m.SetFloat(S_BUV, 0f); m.SetFloat(S_DUV, 0f); m.SetFloat(S_KENAR, .08f); } else m.SetTexture(S_KN, Resources.Load<Texture2D>("kesim/ak_kumas_n")); }
            if (bant)
            {
                Texture2D b = g.bantSkin != null ? SkinDoku(g.bantSkin + "_bant") : null, mk = b != null ? SkinDoku(g.bantSkin + "_bant_m") : null; if (b != null && y == K_BAS) SkinSay++;
                m.mainTexture = b; m.color = b != null ? Color.white : g.bant; m.SetTexture(S_MASKE, mk != null ? mk : Texture2D.blackTexture); m.SetFloat(S_ISI, 1f); if (mk != null) isili.Add(m);
            }
            else { m.mainTexture = a.model == "bandana" ? Resources.Load<Texture2D>("kesim/ak_bandana") : a.model.StartsWith("sapka", System.StringComparison.Ordinal) || a.model == "siperlik" || a.model == "kupe_top" ? Resources.Load<Texture2D>("kesim/ak_arma") : Texture2D.blackTexture; m.SetColor(S_R1, a.r1); m.SetColor(S_R2, a.r2); m.SetColor(S_R3, a.r3); }
            r.enabled = true; if (yeniAd[y] == ad) return; yeniAd[y] = ad; Bagla(r, k, k.Ag(beden, Duzey));
        }
    }
}
