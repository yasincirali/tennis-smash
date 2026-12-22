// Tur yolu arayüzü (2026-12-22, Core/TurYolu.cs; yol haritası madde 12). Seviye yolu ekranının (Menu.cs YolKur) parçası: ayrı
// ekran ve ikinci bir liste yok, seviye satırlarının arasına ince "Ara ödül" satırları, 30. seviyenin altına şampiyon basamakları girer.
//  • Topla: pankartın altında tek limon düğme, hazır bütün basamakları bir kerede toplar; hazır ödül yoksa düğme yok.
//  • Hazır ödül işareti: üst bardaki seviye hapında limon nokta (Dükkan sekmesindekiyle aynı dil); ekranda düğme yazıyla söyler.
//  • Bilerek yok: süre, sezon adı, "kaçırma" uyarısı, ücretli satır, kilitli premium sütunu.
using TennisSmash.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public partial class Menu
    {
        const int SAMPIYON_GOSTER = 10;   // hep görünen şampiyon basamağı sayısı (parçalar bunların içinde); sonrası yalnız sıradaki

        void YolToplaDugmesi(VisualElement gv)
        {
            if (Kayit.YolHazir <= 0) return;
            int top, parca; Kayit.Y.HazirToplam(Kayit.I.xp, out top, out parca);
            string s = parca > 0 ? Dil.F("Topla: {0} top, {1} parça", Bin(top), parca) : Dil.F("Topla: {0} top", Bin(top));
            var d = Birincil(s, D_KUCUK, "top", () => { if (Kayit.YolTopla() > 0) { root.His_Satin(); Kur(); } }, Y_GOVDE);
            d.style.marginTop = Pt(8); gv.Add(d);
        }
        // Seviye hapındaki nokta (UstBar).
        static void YolNokta(VisualElement simge)
        {
            if (Kayit.YolHazir <= 0) return;
            var nk = Kutu(); nk.name = "yol_nokta"; nk.style.position = Position.Absolute; nk.style.right = Pt(-4); nk.style.top = Pt(-4); nk.style.width = nk.style.height = Pt(10); Kose(nk, 5);
            nk.style.backgroundColor = LIMON; Cerceve(nk, 2, KOYU); simge.Add(nk);
        }

        // Ara ödül: seviye satırından içeride, ince. Durum yazıyla: Alındı / Hazır / kalan XP.
        VisualElement AraSatir(int adim)
        {
            var I = Kayit.I; int esik = TurYolu.Esik(adim); bool alindi = adim < Kayit.Y.alinan, hazir = !alindi && I.xp >= esik, sira = !alindi && !hazir && adim == TurYolu.Gecilen(I.xp);
            var s = Kutu(true); s.style.marginLeft = Pt(26); s.style.marginBottom = Pt(5); s.style.backgroundColor = hazir ? KART_SEC : KOYU; Kose(s, 11); Dolgu(s, 5, 10);
            Cerceve(s, hazir || sira ? 1.5f : 1f, hazir ? ALTIN_P : sira ? KREM : CERCEVE);
            var sm = Simge(alindi ? "simge_onay" : "simge_hediye", 16, alindi ? LIMON : hazir ? ALTIN_P : SOLUK); sm.style.marginRight = Pt(8); s.Add(sm);
            var ad = Yazi("Ara ödül", Y_DIP, alindi || hazir || sira ? KREM : SOLUK, hazir); ad.style.whiteSpace = WhiteSpace.NoWrap; s.Add(ad);
            var od = Kutu(true); od.style.marginLeft = Pt(10); od.style.flexGrow = 1; od.Add(TopSimge(12)); od.Add(Yazi("+" + TurYolu.Top(adim), Y_DIP, hazir ? ALTIN_P : alindi || sira ? KREM : SOLUK, true)); s.Add(od);
            string du = alindi ? "Alındı" : hazir ? "yol|Hazır" : sira ? Dil.F("{0} XP kaldı", Bin(esik - I.xp)) : "";
            if (du.Length > 0) { var l = Yazi(du, Y_DIP, alindi ? LIMON : hazir ? ALTIN_P : KREM, true); l.style.whiteSpace = WhiteSpace.NoWrap; s.Add(l); }
            return s;
        }

        // Şampiyon basamakları: 30. seviyeden sonra, sonu yok. Dönen: sıradaki basamağın satırı (30. seviyedeysen kaydırma hedefi).
        VisualElement SampiyonKur(ScrollView sv)
        {
            var I = Kayit.I; int gec = TurYolu.Gecilen(I.xp); bool acik = I.Seviye >= Ilerleme.SEVIYE_MAX; VisualElement hedef = null;
            var hb = Kutu(); hb.style.marginTop = Pt(10); hb.style.marginBottom = Pt(6);
            hb.Add(BolumBaslik("simge_defne", "Şampiyon basamakları", Y_BASLIK3));
            var ac = Yazi("30. seviyeden sonra yol sürer. Süresi ve sonu yok.", Y_DIP, SOLUK); ac.style.whiteSpace = WhiteSpace.Normal; ac.style.marginTop = Pt(2); hb.Add(ac);
            sv.Add(hb);
            int gm = gec - TurYolu.ARA_N, son = Mathf.Max(SAMPIYON_GOSTER, gm + 1);
            for (int m = 1; m <= son; m++)
            {
                int adim = TurYolu.ARA_N + m - 1; bool alindi = adim < Kayit.Y.alinan, hazir = !alindi && adim < gec, sira = acik && adim == gec;
                if (m > SAMPIYON_GOSTER && alindi) continue;               // uzun yolda alınmış eski basamaklar listeyi uzatmasın
                if (m > SAMPIYON_GOSTER && hazir && gm - m >= 3) continue;  // çok birikmişse son üçü; hepsini Topla düğmesi alır
                var s = Kutu(true); s.style.alignItems = Align.Center; Dolgu(s, 7, 8); s.style.marginBottom = Pt(5); Kose(s, 14);
                if (sira) { s.style.backgroundColor = ALTIN_P; s.style.borderBottomWidth = Pt(3); s.style.borderBottomColor = ALTIN_KOYU; hedef = s; }
                else { s.style.backgroundColor = hazir ? KART_SEC : KART; Cerceve(s, hazir ? 2f : 1f, hazir ? ALTIN_P : CERCEVE); }
                var dz = Kutu(); dz.style.width = dz.style.height = Pt(34); Kose(dz, 17); dz.style.alignItems = Align.Center; dz.style.justifyContent = Justify.Center; dz.style.flexShrink = 0; dz.style.marginRight = Pt(10);
                if (alindi) { dz.style.backgroundColor = LIMON; dz.Add(Simge("simge_onay", 18, LIMON_YAZI)); }
                else { dz.style.backgroundColor = sira ? ORMAN : KOYU; Cerceve(dz, 1.5f, sira ? ORMAN : hazir ? ALTIN_P : CERCEVE); dz.Add(Simge("simge_defne", 20, sira || hazir ? ALTIN_P : SOLUK)); }
                s.Add(dz);
                Color yz = sira ? ORMAN : alindi || hazir ? KREM : SOLUK;
                var sag = Kutu(); sag.style.flexGrow = 1; sag.style.flexShrink = 1; sag.style.flexBasis = 0;
                var ust = Kutu(true); ust.style.justifyContent = Justify.SpaceBetween; ust.Add(Yazi(Dil.F("Şampiyon {0}", m), Y_GOVDE, yz, true));
                ust.Add(Yazi(alindi ? "Alındı" : hazir ? "yol|Hazır" : sira ? Dil.F("{0} XP kaldı", Bin(TurYolu.Esik(adim) - I.xp)) : "", Y_DIP, sira ? ORMAN : alindi ? LIMON : ALTIN_P, true)); sag.Add(ust);
                var al = Kutu(true); al.style.flexWrap = Wrap.Wrap; al.style.marginTop = Pt(3);
                var tr = Kutu(true); tr.style.marginRight = Pt(10); tr.style.marginBottom = Pt(2); tr.Add(TopSimge(14)); tr.Add(Yazi(Dil.F("+{0} top", TurYolu.Top(adim)), Y_YARDIM, yz, true)); al.Add(tr);
                int p = TurYolu.Parca(adim);
                if (p >= 0) al.Add(AcHap(KAT_SIMGE[(int)Kayit.P[p].kat], ParcaAd(p), !alindi, sira ? ORMAN : (Color?)null));
                sag.Add(al); s.Add(sag); sv.Add(s);
            }
            return hedef;
        }

        // Satılmayan, seviyesi olmayan parçanın kaynağı: karttaki kısa ad ve alt çubuktaki cümle.
        static string KaynakKisa(int i)
        {
            var p = Kayit.P[i];
            return p.kaynak == Kaynak.TurYolu ? Dil.F("Şampiyon {0}", TurYolu.ParcaSampiyon(i)) : p.kaynak == Kaynak.Destek ? "Destekçi" : "İlk adımlar";
        }
        static string KaynakCumle(int i)
        {
            var p = Kayit.P[i];
            return p.kaynak == Kaynak.TurYolu ? "Tur yolu ödülü, satılmaz" : p.kaynak == Kaynak.Destek ? "Destekçi paketiyle gelir" : "İlk adımlar ödülü";
        }
        // Destekçi parçaları yalnız sendeyse ya da paket satıştaysa listelenir: alınamayacak bir şey gösterilmez.
        static bool Listelenir(int i) { return Kayit.P[i].kaynak != Kaynak.Destek || Kayit.Acik(i) || Magaza.Satilir(PaketDefter.DESTEK); }

        // Ekran turu: yolun sonuna (şampiyon basamakları) kaydır.
        ScrollView yolSv; VisualElement sampiyonBas;
        public void TurYolSonu() { if (yolSv == null || sampiyonBas == null) return; var sv = yolSv; var h = sampiyonBas; sv.schedule.Execute(() => { sv.scrollOffset = new Vector2(0f, h.layout.y); }).ExecuteLater(50); }
    }
}
