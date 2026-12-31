// Ekran turu: tur yolu, ödüllü video ve paketler (2026-12-22; Menu.TurYolu.cs, Menu.Video.cs, Menu.Magaza.cs). yasin kuralı:
// üst üste binen gösterge yok, farklı ekran boylarında ölç. Dört boy (390, SE, 320, Pro Max), her karede Menu.TurCakisma ölçümü
// rapor.txt'ye "yol_cakisma" satırıyla. Video ve mağaza bulutta yok: TurZorla ile düğmeli hâl çizilir, sonra kapatılır ve
// kapalıyken hiçbir düğmenin çizilmediği ayrıca sayılır ("kapali_kontrol", hepsi 0 olmalı).
// Tur şampiyonu takımı iki kamera açısında maçta çekilir (56h_genis, 56h_yayin; küçük ve büyük ekran).
using System.Collections;
using TennisSmash.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public partial class EkranTuru
    {
        IEnumerator YolCek(string ad) { yield return Bekle(.6f); yield return Cek(ad); rap.AppendLine("yol_cakisma " + ad + " " + root.Men.TurCakisma()); }
        int Say(string ad) { var d = root.Men.GetComponent<UIDocument>(); return d == null || d.rootVisualElement == null ? -1 : d.rootVisualElement.Query<VisualElement>(ad).ToList().Count; }

        IEnumerator YolKareleri()
        {
            int[] gw = { 390, 375, 320, 440 }, gh = { 845, 667, 568, 956 }; string[] gs = { "", "_se", "_320", "_promax" };
            int xp0 = Kayit.I.xp, top0 = Kayit.I.top, gal0 = Kayit.I.galibiyet; int gun = Kayit.Gun();
            // Kapalı hâl: kimlik ve ürün yokken (mağaza derlemesinin bugünkü hâli) düğme, paket bölümü ve gizlilik satırı yok.
            Kayit.I.galibiyet = 12; Kayit.HediyeAl(); Reklam.TurZorla = false; Magaza.TurZorla = false;
            root.Men.Ac(Menu.Ekran.Dukkan); yield return Bekle(.4f); int kd = Say("video_dugme"), ks = Say("video_satir"); bool pk = Magaza.Acik;
            { var od = Kayit.I.Hesapla(true, 30, 2, 9, 7, gun); root.Men.OdulGoster(od, "2 – 0"); } yield return Bekle(.4f);
            rap.AppendLine("kapali_kontrol dukkan_video " + kd + " satir " + ks + " paket " + (pk ? 1 : 0) + " mac_sonu_video " + Say("video_dugme") + " (hepsi 0 olmalı)");
            Hud.PtZorla = 1f;
            for (int gi = 0; gi < gw.Length; gi++)
            {
                Screen.SetResolution(gw[gi], gh[gi], false); yield return Bekle(1f);
                // 9. seviyenin ortası geçilmiş: iki ödül toplanmış, üçü hazır (Topla düğmesi ve haptaki nokta).
                Kayit.I.xp = TurYolu.Esik(4) + 20; Kayit.Y.alinan = 2;
                root.Men.Ac(Menu.Ekran.Yol); yield return YolCek("56_tur_yolu" + gs[gi]);
                if (gi == 0) { rap.AppendLine("yol hazir=" + Kayit.YolHazir + " (3 olmalı) nokta=" + Say("yol_nokta") + " topla=" + Kayit.YolTopla() + " sonra hazir=" + Kayit.YolHazir); root.Men.Ac(Menu.Ekran.Yol); yield return YolCek("56b_tur_yolu_toplandi"); }
                // Yolun sonu: 30. seviye, üçüncü şampiyon basamağı geçilmiş, ikisi toplanmış.
                Kayit.I.xp = TurYolu.Esik(TurYolu.ARA_N + 2) + 640; Kayit.Y.alinan = TurYolu.ARA_N + 2;
                root.Men.Ac(Menu.Ekran.Yol); yield return Bekle(.3f); root.Men.TurYolSonu(); yield return YolCek("56c_sampiyon" + gs[gi]);
                Kayit.I.xp = xp0; Kayit.Y.alinan = TurYolu.Gecilen(xp0);
                // Maç sonu: video düğmesi, izlendikten sonra ayrı satır.
                Reklam.TurZorla = true; Kayit.V.Yukle("1;0;0;0;0;0;0");
                { var od = Kayit.I.Hesapla(true, 30, 2, 9, 7, gun); root.Men.OdulGoster(od, "2 – 0"); } yield return YolCek("56d_mac_sonu_video" + gs[gi]);
                int t1 = Kayit.I.top; root.Men.TurVideoIzle(); yield return YolCek("56e_mac_sonu_video_alindi" + gs[gi]);
                if (gi == 0) rap.AppendLine("video ek=" + (Kayit.I.top - t1) + " dugme=" + Say("video_dugme") + " satir=" + Say("video_satir") + " (dugme 0, satir 1 olmalı)");
                root.Men.Ac(Menu.Ekran.Dukkan); yield return YolCek("56f_dukkan_video" + gs[gi]);
                if (gi == 0) { root.Men.TurVideoHediye(); yield return YolCek("56f2_dukkan_video_alindi"); root.Men.Ac(Menu.Ekran.Ayarlar); yield return YolCek("56i_ayarlar_reklam"); }
                Reklam.TurZorla = false;
                // Bekleyen günlük ödüller (2026-12-31, Ilerleme.BIRIK): dört gün girmemiş oyuncunun hediyesi ve bekleyen galibiyet ödülü.
                {
                    var I = Kayit.I; int hg = I.hediyeGun, hs = I.hediyeSira, sg = I.sonGun, gk = I.galStok; var d4 = System.DateTime.Now.AddDays(-4);
                    I.hediyeGun = d4.Year * 10000 + d4.Month * 100 + d4.Day; I.hediyeSira = 2; root.Men.Ac(Menu.Ekran.Dukkan); yield return YolCek("56l_bekleyen_hediye" + gs[gi]);
                    I.sonGun = gun; I.galStok = 2; { var od = I.Hesapla(true, 30, 2, 9, 7, gun); root.Men.OdulGoster(od, "2 – 0"); } yield return YolCek("56m_bekleyen_galibiyet" + gs[gi]);
                    I.hediyeGun = hg; I.hediyeSira = hs; I.sonGun = sg; I.galStok = gk;
                }
                // Paketler (örnek fiyatla).
                Magaza.TurZorla = true; root.Men.Ac(Menu.Ekran.Dukkan); yield return Bekle(.3f); root.Men.TurPaketler(); yield return YolCek("56g_paketler" + gs[gi]);
                Magaza.TurZorla = false;
            }
            Hud.PtZorla = 0f; Screen.SetResolution(390, 845, false); yield return Bekle(1f);
            root.Men.TurAc(false, 0, Katalog.TUR_ILK); yield return Bekle(.6f); yield return YolCek("56j_oyuncum_tur_sampiyonu");
            root.Men.TurAc(false, 0, Katalog.DESTEK_ILK); yield return Bekle(.6f); yield return Cek("56k_oyuncum_destekci");
            Kayit.I.xp = xp0; Kayit.I.top = top0; Kayit.I.galibiyet = gal0; Kayit.V.Yukle("1;0;0;0;0;0;0"); root.Men.Ac(Menu.Ekran.Ana); yield return Bekle(.3f);
        }

        // Maçta: Tur şampiyonu takımı iki kamera açısında, küçük ve büyük ekranda (desen_olcum satırı Cek içinde yazılır).
        IEnumerator YolMacKareleri()
        {
            var eski = (int[])Kayit.giyili.Clone(); int a0 = Kamera.Aci; for (int k = 0; k < 5; k++) Kayit.giyili[k] = Katalog.TUR_ILK + k;
            root.Giydir(Kayit.giyili); string[] ek = { "genis", "yayin" }; int[] w = { 375, 430 }, h = { 667, 932 }; string[] s = { "_se", "_promax" };
            for (int i = 0; i < Kadraj.ACILAR.Length && i < ek.Length; i++)
                for (int b = 0; b < 2; b++)
                {
                    Kamera.AciAyarla(i); Screen.SetResolution(w[b], h[b], false); yield return Bekle(1.2f);
                    yield return Kadar(() => root.Mac.faz == Faz.Ralli && root.Mac.sonVuran == 1 && root.Mac.BenKalan < .25f, 60);
                    yield return KamCek("56h_" + ek[i] + s[b]);
                }
            Kamera.AciAyarla(a0); Screen.SetResolution(390, 845, false); eski.CopyTo(Kayit.giyili, 0); root.Giydir(Kayit.giyili); yield return Bekle(1f);
        }
    }
}
