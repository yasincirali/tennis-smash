// Ekran turu: rakip temposu (2026-12-28, Core/Tempo.cs). Maç sonu kartındaki satır (kayıp, galibiyet, sertleşme, zorluk önerisi) ve
// ana ekrandaki açıklama; dört boy, her karede Menu.TurCakisma ölçümü rapor.txt'ye "tempo_cakisma" satırıyla. İngilizce turda aynı kareler.
using System.Collections;
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public partial class EkranTuru
    {
        IEnumerator TempoCek(string ad) { yield return Bekle(.6f); yield return Cek(ad); rap.AppendLine("tempo_cakisma " + ad + " " + root.Men.TurCakisma()); }

        IEnumerator TempoKareleri()
        {
            int[] gw = { 390, 375, 320, 440 }, gh = { 845, 667, 568, 956 }; string[] gs = { "", "_se", "_320", "_promax" };
            string k0 = Kayit.K.Kaydet(); int xp0 = Kayit.I.xp, top0 = Kayit.I.top; int gun = Kayit.Gun(); Hud.PtZorla = 1f;
            for (int gi = 0; gi < gw.Length; gi++)
            {
                Screen.SetResolution(gw[gi], gh[gi], false); yield return Bekle(1f);
                yield return TempoMac("58a_tempo_kayip" + gs[gi], 0, -1, false, gun);        // yardım başlıyor: iki satıra inen uzun cümle
                yield return TempoMac("58b_tempo_galibiyet" + gs[gi], -3, 0, true, gun);     // yardım azalıyor
                yield return TempoMac("58c_tempo_sert" + gs[gi], 1, 4, true, gun);           // sertleşiyor
                yield return TempoMac("58d_tempo_oneri" + gs[gi], Tempo.UST, 9, true, gun);  // en uzun metin
                Kayit.K.Yukle("1;0;0;0;0;0,0,0,0"); Kayit.K.tempo = -2; root.Men.odulTurnuva = root.Men.odulTur = ""; root.Men.kariyer = new Kariyer.Sonuc();
                root.KariyerSec(0); root.Men.Ac(Menu.Ekran.Ana); yield return TempoCek("58e_ana_tempo" + gs[gi]);
            }
            Hud.PtZorla = 0f; Kayit.I.xp = xp0; Kayit.I.top = top0; Kayit.K.Yukle(k0); root.KariyerSec(Kayit.K.turnuva);
            Screen.SetResolution(390, 845, false); root.Men.Ac(Menu.Ekran.Ana); yield return Bekle(1f);
        }

        IEnumerator TempoMac(string ad, int tempo, int seri, bool kazandi, int gun)
        {
            Kayit.K.Yukle("1;0;0;0;0;0,0,0,0"); Kayit.K.tempo = tempo; Kayit.K.seri = seri;
            root.Men.odulTurnuva = Kayit.K.Simdi.ad; root.Men.odulTur = Kariyer.TUR_AD[Kayit.K.tur]; root.Men.odulSonraki = "";
            root.Men.kariyer = Kayit.K.MacBitti(kazandi);
            var od = Kayit.I.Hesapla(kazandi, kazandi ? 30 : 14, 1, 6, 7, gun); root.Men.OdulGoster(od, kazandi ? "2 – 0" : "0 – 2"); yield return TempoCek(ad);
            root.Men.kariyer = new Kariyer.Sonuc(); root.Men.odulTurnuva = root.Men.odulTur = "";
        }
    }
}
