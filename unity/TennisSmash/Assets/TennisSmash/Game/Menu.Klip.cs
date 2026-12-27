// Sayı klibi arayüzü (2026-12-19, Core/SayiKlibi.cs): maç sonu panelinde "En iyi sayını paylaş" düğmesi ve tekrar sırasında
// videoya da giren ince katman. Menu'nun yapı taşlarıyla (aynı yazı tipleri, renkler, ölçek) ayrı dosyada: Menu.cs'e yalnız
// iki satır dokunur (partial, OdulKur'daki düğme satırı).
//  • Düğme ikincil (krem): birincil "BİR MAÇ DAHA" yerinde ve tek ana eylem kalır. Altında klibin ne olduğu tek satır yazar.
//    Panel kaydırılabilir (OrtaKaydir): kısa ekranda düğme aşağı iner, hiçbir şeyin üstüne binmez.
//  • Katman: sol üstte altın "TEKRAR" hapı ve klibin adı, altta oyunun adı. Başka gösterge yok (HUD tekrar boyunca gizli).
//    Vuruş etiketleri (His, ekranın üst üçte biri) hapın altında kalır; ekran turu 54_* görüntüleri ve rapor satırı ölçer.
//    Dokunma almaz: tekrar sırasında ekrana dokunmak tekrarı iptal eder (GameRoot.Klip), düğme videoya girmesin diye yok.
using TennisSmash.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public partial class Menu
    {
        public string klipEtiket;               // null: paylaşılacak sayı yok (düğme çizilmez). GameRoot maç bitince yazar.
        public System.Action KlipIstendi;

        // Tekrar bitti: maç sonu paneli geri gelir; seviye çubuğu yeniden dolmaz (ödül bir kez verildi).
        public void OdulDon()
        {
            Ac(Ekran.Odul); OdulCubukDolu();
        }

        void KlipDugmesi(VisualElement kt)
        {
            if (KlipIstendi == null || string.IsNullOrEmpty(klipEtiket)) return;
            var d = Ikincil("En iyi sayını paylaş", D_ORTA, "simge_kamera", () => { if (KlipIstendi != null) KlipIstendi(); }); d.style.marginTop = Pt(12); kt.Add(d);
            var a = Yazi(klipEtiket, Y_YARDIM, SOLUK); a.style.unityTextAlign = TextAnchor.MiddleCenter; a.style.marginTop = Pt(4); kt.Add(a);
        }

        // Klibin adı (Core/SayiKlibi KlipNeden): oyuncunun okuyacağı tek satır.
        public static string KlipAd(SayiBilgi s)
        {
            switch (s.neden)
            {
                case KlipNeden.Mac: return Dil.T("Maçı bitiren sayı");
                case KlipNeden.Smac: return Dil.T("Smaçla biten sayı");
                case KlipNeden.Ace: return Dil.T("Ace");
                case KlipNeden.Super: return Dil.T("Süper vuruşla biten sayı");
                case KlipNeden.Set: return Dil.T("Set puanında kazanılan sayı");
                case KlipNeden.Break: return Dil.T("Break puanında kazanılan sayı");
                case KlipNeden.UzunRalli: case KlipNeden.Ralli: return Dil.F("{0} vuruşluk ralli", s.ralli);
                default: return Dil.T("Maçın en iyi sayısı");
            }
        }

        // Tekrar katmanı: verilen köke (KlipKayit'in kendi UIDocument'i) kurulur. durum boş değilse altta durum yazısı (videoya girmez:
        // son kare çekildikten sonra yazılır).
        public static VisualElement KlipKatman(VisualElement r, string ad, string durum)
        {
            OlcekHesapla(); yaziK = 1f; buyuk = false;   // videoya çizilen yazı telefonun yazı ayarıyla büyümez (menü açılınca yeniden hesaplanır)
            r.Clear(); r.pickingMode = PickingMode.Ignore;
            r.style.position = Position.Absolute; r.style.left = 0f; r.style.top = 0f; r.style.right = 0f; r.style.bottom = 0f;
            var s = Hud.Guvenli;
            var kok = Kutu(); kok.style.position = Position.Absolute; kok.style.left = 0f; kok.style.top = 0f; kok.style.right = 0f; kok.style.bottom = 0f;
            kok.style.paddingLeft = s.xMin + Pt(16); kok.style.paddingRight = Screen.width - s.xMax + Pt(16);
            kok.style.paddingTop = Screen.height - s.yMax + Pt(10); kok.style.paddingBottom = s.yMin + Pt(14);
            kok.style.justifyContent = Justify.SpaceBetween; r.Add(kok);
            var ust = Kutu(true); ust.name = "klip_ust";
            var hap = Kutu(true); hap.style.backgroundColor = ALTIN_P; Kose(hap, 10); Dolgu(hap, 3, 10); hap.style.flexShrink = 0;
            hap.style.borderBottomWidth = Pt(3); hap.style.borderBottomColor = ALTIN_KOYU;
            var nokta = Kutu(); nokta.style.width = nokta.style.height = Pt(8); Kose(nokta, 4); nokta.style.backgroundColor = KIRMIZI; nokta.style.marginRight = Pt(6); hap.Add(nokta);
            hap.Add(Baslik(Ust("Tekrar"), Y_YARDIM, ORMAN)); ust.Add(hap);
            var adL = Parlak(ad, Y_GOVDE, KREM, 1.2f); adL.style.marginLeft = Pt(10); adL.style.flexShrink = 1; adL.style.whiteSpace = WhiteSpace.Normal; ust.Add(adL);
            kok.Add(ust);
            var alt = Kutu(); alt.style.alignItems = Align.Center; alt.name = "klip_alt";
            if (!string.IsNullOrEmpty(durum)) { var d = Yazi(durum, Y_GOVDE, KREM, true); d.style.backgroundColor = new Color(KOYU.r, KOYU.g, KOYU.b, .85f); Kose(d, 10); Dolgu(d, 6, 14); d.style.marginBottom = Pt(10); alt.Add(d); }
            var marka = Serif("", Y_BASLIK3, KREM, false, 1f); marka.text = Application.productName;   // ürün adı çevrilmez (Dil.T'den geçmez) marka.style.textShadow = new TextShadow { offset = new Vector2(0f, Pt(2f)), blurRadius = Pt(3f), color = new Color(0f, 0f, 0f, .6f) };
            alt.Add(marka); kok.Add(alt);
            return kok;
        }
    }
}
