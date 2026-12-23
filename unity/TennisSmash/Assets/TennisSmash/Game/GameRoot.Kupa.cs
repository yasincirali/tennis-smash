// Özel kupa akışı (2026-12-23, Core/OzelKupa.cs). Arkadaş maçıyla aynı kalıp (GameRoot.Arkadas.cs): aynı maç, aynı rakip görünümü; fark
// yalnız kort, sahne ve rakibin nereden geldiği. Dünya turunun turnuvası, turu ve sıralaması değişmez; Top, XP ve görevler her maçtaki
// gibi yazılır. Maçtan sonra Özel kupalar ekranına dönülür.
// Doğrudan bağlantı (App Store etkinliği): tennissmash://kupa/iki-yaka kupanın ekranını açar, maçı başlatmaz. Şema Info.plist'e
// Editor/CiBuild.PlistBaglanti ile yazılır. Telefonda denenmedi.
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public partial class GameRoot
    {
        int kupaNo = -1, bekleyenKupa = -1;   // kupaNo -1: özel kupa maçı değil. bekleyenKupa: gelen bağlantı (OzelKupa.N = yalnız liste)
        public bool KupaMaci { get { return kupaNo >= 0; } }
        public int KupaNo { get { return kupaNo; } }

        public void KupaOyna(int k)
        {
            if (k < 0 || k >= OzelKupa.N || !OzelKupa.Acik(k, Kayit.KupaGun())) return;
            var t = OzelKupa.T[k]; kupaNo = k; antAyar = null; stil = Kayit.O.SimdiRakip(k, Kayit.K); sahne = t.sahne; zeminSira = t.zemin;
            Reklam.Hazirla();   // Oyna ile aynı: maç sonunda teklif edilebilecek video (kapalıyken boş)
            MacKur(); KortKur();
            menu.rakip = stil.TamAd; menu.rakipNo = Kayit.O.KadroNo(k, Kayit.O.d[k].tur, Kayit.K); menu.kariyer = new Kariyer.Sonuc();
            menu.Kapat(); hud.Goster(true); hud.Duyuru(match.stil.ipucu);
        }

        // Kupa maçından dönüş (Devam, Çık): sıradaki Dünya turu maçı kurulur, Özel kupalar ekranı açılır.
        void KupaBitir()
        {
            int k = kupaNo; kupaNo = -1; menu.odulSonraki = "";
            KariyerUygula(true); menu.siradaki = Siradaki(); menu.KupaAc(k); hud.Goster(false);
            if (Kayit.I.mac >= 2) Reklam.Baslat();   // Devam ile aynı kural
        }

        void KupaMacBitti(bool kazandi)
        {
            var O = Kayit.O; int son = match.skor.TamamlananSet - 1;
            menu.odulArkadas = ""; menu.odulTurnuva = OzelKupa.T[kupaNo].ad; menu.odulTur = Kariyer.TUR_AD[O.d[kupaNo].tur];
            menu.kariyer = O.MacBitti(kupaNo, kazandi, match.o.kip == Kip.Pro, Kayit.K, son >= 0 ? match.skor.SetSkoru(0, son) : -1, son >= 0 ? match.skor.SetSkoru(1, son) : -1);
            menu.odulSonraki = Kariyer.TUR_AD[O.d[kupaNo].tur]; Kayit.I.top += menu.kariyer.ekTop;
        }

        // ---------- doğrudan bağlantı ----------
        void BaglantiKur()
        {
            Application.deepLinkActivated += BaglantiGeldi;
            if (!string.IsNullOrEmpty(Application.absoluteURL)) BaglantiGeldi(Application.absoluteURL);   // uygulama bağlantıyla açıldı
        }
        void OnDestroy() { Application.deepLinkActivated -= BaglantiGeldi; }
        public void BaglantiGeldi(string url) { int k = OzelKupa.Baglanti(url); if (k < 0) return; bekleyenKupa = k; if (OzelKupa.Deneme(url)) Kayit.kupaDeneme = true; }
        // Açılış perdesi ya da menü açıkken uygulanır; maç, maç sonu paneli ve duraklatmada bekler (süren maçı bozmaz).
        void KupaBaglantiAc()
        {
            if (AcilisAcik) { if (Time.frameCount < 10) return; AcilisKapat(); }
            if (!KayitBos) return;
            int k = bekleyenKupa; bekleyenKupa = -1; menu.KupaAc(k);
        }
    }
}
