// Antrenman görünümü (2026-12-17, yasin: "Antrenman modu da olmalı", seçim "Serbest de olmalı drill de"). Kurallar Core'da
// (Core/Antrenman.cs); burada yalnız iki şey çizilir:
//  • Top makinesi: karşı arka çizginin gerisinde (Match.MAKINE_Y), koyu yeşil gövde, altın bant, üstte top haznesi ve namlu.
//    Makine kiplerinde (Top makinesi, Hedefli drill) görünür; servis çalışırken makine yok (topu ben atarım).
//  • Hedef halkası: drillde Core'un seçtiği hedef (hedefX/Y, yarıçap HedefR) kortta altın halka, içi hafif dolu. Yavaşça
//    nabız atar (Hareketi azalt açıkken durur). Hedef yokken (set arası) görünmez.
// Mesh'ler kurulumda bir kez üretilir, karede ayırma yok.
// AntKayit: drill rekoru cihazda (PlayerPrefs, vuruş türü başına); kayıt dosyasına ve Top / XP hesabına girmez.
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public class AntrenmanView : MonoBehaviour
    {
        GameObject makine; Transform halka, dolgu; Material halkaM, dolguM; float zaman;
        static readonly Color ALTIN = Kit.Hex("#D8B75E");

        public static AntrenmanView Build(Transform parent)
        {
            var g = new GameObject("antrenman"); g.transform.SetParent(parent, false);
            var v = g.AddComponent<AntrenmanView>();
            // Makine: gövde silindiri (r .38, boy .75), altın bant, küre hazne, öne eğik namlu. Dünya +Z bana doğru.
            var m = new GameObject("top_makinesi"); m.transform.SetParent(g.transform, false); m.transform.position = Kit.W(Court.MID, Match.MAKINE_Y, 0f);
            var govde = Kit.MeshObj("govde", m.transform, Kit.Cylinder(16), Kit.Lit(Kit.Hex("#164A34"), .35f), true);
            govde.transform.localScale = new Vector3(.38f, .75f, .38f);
            var bant = Kit.MeshObj("bant", m.transform, Kit.Cylinder(16), Kit.Lit(ALTIN, .5f));
            bant.transform.localPosition = new Vector3(0f, .52f, 0f); bant.transform.localScale = new Vector3(.40f, .07f, .40f);
            var hazne = Kit.MeshObj("hazne", m.transform, Kit.Sphere(16, 10), Kit.Lit(Kit.Hex("#ECE6CF"), .3f), true);
            hazne.transform.localPosition = new Vector3(0f, .98f, -.05f); hazne.transform.localScale = new Vector3(.62f, .5f, .62f);
            var namlu = Kit.MeshObj("namlu", m.transform, Kit.Cylinder(12), Kit.Lit(Kit.Hex("#0A2A1E"), .4f));
            namlu.transform.localPosition = new Vector3(0f, .86f, .18f); namlu.transform.localRotation = Quaternion.Euler(70f, 0f, 0f); namlu.transform.localScale = new Vector3(.09f, .34f, .09f);
            m.SetActive(false); v.makine = m;
            // Hedef: altın halka ve içinde hafif dolgu (yalnız halka çizgisi uzak kortta ince kalıyordu).
            v.halkaM = Kit.Clear(ALTIN, Kit.RingTex(64, .16f));
            var h = Kit.MeshObj("hedef", g.transform, Kit.FlatQuad(), v.halkaM); v.halka = h.transform; h.SetActive(false);
            v.dolguM = Kit.Clear(new Color(ALTIN.r, ALTIN.g, ALTIN.b, .22f), Kit.RadialTex(64));
            var d = Kit.MeshObj("hedef_dolgu", g.transform, Kit.FlatQuad(), v.dolguM); v.dolgu = d.transform; d.SetActive(false);
            return v;
        }

        public bool MakineAcik { get { return makine != null && makine.activeSelf; } }
        public bool HalkaAcik { get { return halka != null && halka.gameObject.activeSelf; } }
        public void Sync(Match M, float dt)
        {
            bool mk = M.Makineli && !M.AntServis;
            if (makine.activeSelf != mk) makine.SetActive(mk);
            bool hd = M.AntMod == AntKip.Drill && M.hedefVar;
            if (halka.gameObject.activeSelf != hd) { halka.gameObject.SetActive(hd); dolgu.gameObject.SetActive(hd); }
            if (!hd) return;
            zaman += dt;
            float nabiz = Kamera.HareketAzalt ? 1f : 1f + .05f * Mathf.Sin(zaman * 4f), boy = M.HedefR * 2f;
            halka.position = Kit.W(M.hedefX, M.hedefY, .03f); halka.localScale = Vector3.one * boy * nabiz;
            dolgu.position = Kit.W(M.hedefX, M.hedefY, .028f); dolgu.localScale = Vector3.one * boy * .95f;
        }
    }

    public static class AntKayit
    {
        static string Anahtar(bool karisik, Vurus tip) { return "ts_ant_rekor_" + (karisik ? "karisik" : ((int)tip).ToString()); }
        public static int Rekor(bool karisik, Vurus tip) { return PlayerPrefs.GetInt(Anahtar(karisik, tip), -1); }
        // Yeni rekorsa yazar ve true döner.
        public static bool Kaydet(bool karisik, Vurus tip, int puan)
        {
            if (puan <= Rekor(karisik, tip)) return false;
            PlayerPrefs.SetInt(Anahtar(karisik, tip), puan); PlayerPrefs.Save(); Kayit.Kaydet(); return true;   // Kaydet: rekor iCloud'a da gitsin (2026-12-20)
        }
        // iCloud paketi (2026-12-20, Core/Bulut.cs "a="): "ad:puan,…", ad = anahtarın "ts_ant_rekor_" sonrası. Rekoru olmayan yazılmaz.
        const string ONEK = "ts_ant_rekor_";
        public static string Metin()
        {
            var m = new System.Collections.Generic.SortedDictionary<string, int>(System.StringComparer.Ordinal);
            int r = PlayerPrefs.GetInt(ONEK + "karisik", -1); if (r >= 0) m["karisik"] = r;
            foreach (Vurus v in System.Enum.GetValues(typeof(Vurus))) { r = PlayerPrefs.GetInt(Anahtar(false, v), -1); if (r >= 0) m[((int)v).ToString()] = r; }
            return Bulut.AntrenmanYaz(m);
        }
        // Birleşmiş rekorlardan büyük olanları yazar (rekor hiç düşmez). Ad yalnız bilinen biçimde (karisik ya da sayı).
        public static void Birlestir(string metin)
        {
            foreach (var kv in Bulut.AntrenmanOku(metin))
            {
                int n; if (kv.Key != "karisik" && !int.TryParse(kv.Key, out n)) continue;
                if (kv.Value > PlayerPrefs.GetInt(ONEK + kv.Key, -1)) PlayerPrefs.SetInt(ONEK + kv.Key, kv.Value);
            }
        }
        public static string TipAd(bool karisik, Vurus tip) { return karisik ? "Karışık" : VurusTablo.Ad(tip); }
        public static string Baslik(AntAyar a)
        {
            if (a.kip == AntKip.Serbest) return "Serbest ralli";
            return Dil.F("{0} · {1}", Dil.T(a.kip == AntKip.Drill ? "Hedefli drill" : "Top makinesi"), Dil.T(TipAd(a.karisik, a.tip)));
        }
        // Ekrandaki kısa yol tarifi: hareketler Hud'un ralli ipucuyla ve Vuruş rehberiyle aynı.
        public static string Ipucu(bool karisik, Vurus tip)
        {
            if (karisik) return "Makine derin, kısa ve yüksek top karıştırır. Her vuruşun sayılır.";
            switch (tip)
            {
                case Vurus.Guvenli: return "Ekrana dokun: güvenli top derine ve ortaya gider.";
                case Vurus.Topspin: return "Yukarı kaydır: topspin.";
                case Vurus.Sert: return "Yukarı hızlı kaydır: sert vuruş.";
                case Vurus.Slice: return "Aşağı kaydır: slice.";
                case Vurus.Kisa: return "Kısa kaydır: drop, top filenin hemen arkasına düşer.";
                case Vurus.Lob: return "Yukarı itip dur, sonra bırak: lob.";
                case Vurus.Vole: return "Fileye çıkarsın. Top yere değmeden kaydır: vole.";
                case Vurus.Smac: return "Makine yüksek top atar. Top tepedeyken kaydır: smaç.";
                case Vurus.Servis: return "Servisi sen atarsın: bas, top tepedeyken kaydır. Sağ ve sol kare sırayla.";
            }
            return "";
        }
    }
}
