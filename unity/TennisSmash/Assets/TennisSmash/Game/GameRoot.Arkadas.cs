// Arkadaş maçı akışı (2026-12-22, yol haritası madde 18: "arkadaşın kayıtlı oyun tarzına karşı eşzamansız maç"). Aynı maç, aynı kort ve
// aynı rakip sistemi; fark yalnız MatchOptions (online: saat hiç yavaşlamaz ve donmaz, taraf değişimi arası yok) ve Style'ın
// arkadaşın kodundan gelmesi. Rakip, oyuncumla aynı görünüm yolundan (PlayerView.Giy) arkadaşın giydiklerini giyer; ek katman yok.
// Kariyer, turnuva ve karşılaşma geçmişi değişmez; Top, XP ve görevler her maçtaki gibi yazılır.
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public partial class GameRoot
    {
        Arkadas arkadas; bool arkadasKendin;   // arkadas null: kariyer maçı. arkadasKendin: kendi tarzıma karşı deneme (skor yazılmaz)
        public bool ArkadasMaci { get { return arkadas != null; } }
        public PlayerView Rakip { get { return rakip; } }   // ekran turu: rakibin içten geçme ölçümü
        static readonly Color RAKIP_FORMA = Kit.Hex("#14213D");   // Awake'teki rakip forması (lacivert)

        public void ArkadasOyna(Arkadas a, int zemin, bool kendin)
        {
            if (a == null) return;
            arkadas = a; arkadasKendin = kendin; antAyar = null; stil = a.kod.Stil(); sahne = Sahne.Zemin; zeminSira = Mathf.Clamp(zemin, 0, ZEMINLER.Length - 1);
            Reklam.Hazirla();   // Oyna ile aynı: maç sonunda teklif edilebilecek video (kapalıyken boş)
            MacKur(); KortKur(); if (rakip != null) { rakip.KisiKur(Kisi.KodOku(a.kod.kisi)); rakip.Giy(Cozumle(a.kod.Giyim())); }   // önce gövde (Giydir ile aynı sıra)
            menu.rakip = Dil.Ad(stil.TamAd); menu.rakipNo = -1; menu.kariyer = new Kariyer.Sonuc();
            menu.Kapat(); hud.Goster(true); hud.Duyuru(match.stil.ipucu);
        }

        // Arkadaş maçından kariyere dönüş (Devam, Çık): sıradaki kariyer maçı kurulur, rakip kendi kıyafetine döner, Arkadaş ekranı açılır.
        void ArkadasBitir()
        {
            arkadas = null; arkadasKendin = false;
            if (rakip != null) { Destroy(rakip.gameObject); rakip = PlayerView.Build(transform, 1, RAKIP_FORMA); }   // ilk kurulan rakibin aynısı; menüde bir kez
            KariyerUygula(true); menu.siradaki = Siradaki(); menu.odulArkadas = ""; menu.ArkadasTemizle(); menu.Ac(Menu.Ekran.Arkadas); hud.Goster(false);
        }

        // Maç bitti: aradaki skor. Ödül panelinin kurdelesi kariyer cümlesi yerine bunu yazar.
        void ArkadasMacBitti(bool kazandi, int ben, int o)
        {
            menu.odulTurnuva = menu.odulTur = ""; menu.kariyer = new Kariyer.Sonuc { elendi = !kazandi };   // elendi: kurdele koyu (kayıp); kariyere yazılmaz
            string ad = Dil.Ad(arkadas.kod.ad);
            CanliDefter();   // canlı maç: arkadaş listede yoksa eklenir
            if (arkadasKendin) { menu.odulArkadas = Dil.T(kazandi ? "Kendi tarzını yendin" : "Kendi tarzın seni yendi"); return; }
            ArkadasDefter.MacYaz(arkadas, kazandi, ben, o);
            menu.odulArkadas = Dil.F("{0} ile aranızda {1}–{2}", ad, arkadas.gal, arkadas.yen);
        }
    }
}
