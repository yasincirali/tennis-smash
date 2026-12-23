// Canlı maç akışı (2026-12-23, yol haritası madde 18'in ikinci yarısı): arkadaşla aynı anda oynanan maç. Kural ve ağ Core'da (Canli.cs,
// CanliOturum.cs, Match.Canli.cs), taşıyıcı CanliBag'de; burada yalnız sıra var:
//  giriş (Game Center) → davet ya da oda → bağlantı → tanışma → maç → maç sonu ve rövanş.
//  • Oyunu durduran bir şey yok: duraklat düğmesi maçı durdurmaz, yalnız "Maça dön / Maçtan çık" panelini açar; ağır çekim ve
//    taraf değişimi arası zaten kapalı (online). Uygulama arka plana giderse arkadaşta "bekleniyor" yazar, oyunu donmaz.
//  • Maç yarım kalırsa (kopma, çıkma) kimseye galibiyet ya da yenilgi yazılmaz; biten maç arkadaş defterine yazılır ve arkadaş
//    listede yoksa eklenir. Kariyer değişmez. Top, XP ve görevler her maçtaki gibi gelir.
//  • Rakip, kayıtlı arkadaş maçıyla aynı yoldan arkadaşın kişisini ve kıyafetini giyer (ek görünüm katmanı yok).
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public partial class GameRoot
    {
        public enum CanliAsama { Yok, Giris, Davet, OdaKur, OdaAra, Baglaniyor, Tanisma, Mac }
        public CanliAsama CanliFaz { get; private set; }
        public int CanliKod { get; private set; }               // oda kodu (kuran üretir, katılan yazar)
        public CanliOturum Oturum { get { return oturum; } }
        const double GIRIS_MAX = 60, KATIL_MAX = 60, ODA_TAZELE = 2; const float KAPAN_SURE = .6f;
        CanliOturum oturum, kapanan; int canliNo = -1, canliRov = -1, canliSn = -1; bool canliKuran; double canliT0, kapanT, odaT = -1, canliYok; string canliSnYazi; bool davetBekler; System.DateTime arkaT;
        static double CanliAn { get { return Saat.Sabit ? (double)Time.time : Time.realtimeSinceStartupAsDouble; } }
        public bool CanliMacta { get { return CanliFaz == CanliAsama.Mac; } }
        bool CanliSuruyor { get { return CanliMacta && match.faz != Faz.Bitti; } }
        // Duraklat paneli ve rehber canlı maçı durdurmaz.
        bool CanliAkar { get { return CanliSuruyor && menu.Katman; } }

        public void CanliDavet() { CanliBasla(CanliAsama.Davet, 0); }
        public void CanliOdaKur() { CanliBasla(CanliAsama.OdaKur, Random.Range(Canli.ODA_MIN, Canli.ODA_MAX + 1)); }
        public void CanliOdaKatil(int kod) { CanliBasla(CanliAsama.OdaAra, kod); }
        void CanliBasla(CanliAsama hedef, int kod)
        {
            if (CanliFaz != CanliAsama.Yok) return;
            KapananBitir(); menu.canliMesaj = ""; CanliKod = kod; CanliGec(CanliAsama.Giris);
            OyunMerkezi.GirisIste(ok =>
            {
                if (CanliFaz != CanliAsama.Giris) return;   // bu arada vazgeçildi
                if (!ok) { CanliDur("Canlı maç için Game Center gerekli. Telefonun Ayarlar ekranında Game Center'a giriş yap."); return; }
                if (CanliBag.Kisitli) { CanliDur("Bu telefonda çok oyunculu oyun kapalı. Ekran Süresi ayarından açılır."); return; }
                canliKuran = hedef != CanliAsama.OdaAra; CanliGec(hedef);
                if (hedef == CanliAsama.Davet) CanliBag.Davet(Canli.DAVET_GRUP); else CanliBag.Oda(Canli.OdaGrup(kod));
            });
        }
        void CanliGec(CanliAsama a) { CanliFaz = a; canliT0 = CanliAn; odaT = -1; if (menu.Durum == Menu.Ekran.Canli) menu.CanliYenile(); }
        // Beklerken vazgeçme (düğme ya da ekrandan çıkma).
        public void CanliIptal() { if (CanliFaz == CanliAsama.Yok || CanliMacta) return; CanliKapat(); if (menu.Durum == Menu.Ekran.Canli) menu.CanliYenile(); }
        void CanliDur(string mesaj) { CanliKapat(); menu.canliMesaj = mesaj; if (menu.Durum == Menu.Ekran.Canli) menu.CanliYenile(); }

        // Oturumu bırakır. Ayrıldığım arkadaşıma ulaşsın diye bağlantı KAPAN_SURE sn daha açık kalır.
        void CanliKapat()
        {
            if (oturum != null) { double an = CanliAn; oturum.Ayril(an); kapanan = oturum; kapanT = an + KAPAN_SURE; oturum = null; } else CanliBag.Kes();
            CanliFaz = CanliAsama.Yok; canliNo = -1; canliRov = -1; odaT = -1; if (hud != null) hud.canliYazi = null;
        }
        void KapananBitir() { if (kapanan == null) return; kapanan = null; CanliBag.Kes(); }

        // Update'in başında, girdi ve klipten önce; klip oynarken ve menüde de çalışır.
        void CanliKare()
        {
            double an = CanliAn;
            if (kapanan != null) { kapanan.Kare(an, null); if (an >= kapanT) KapananBitir(); }
            if (CanliFaz == CanliAsama.Yok) { if (!CanliBag.Hazir || an < canliYok) return; canliYok = an + .25; }   // yalnız davet kabulü beklenir
            for (int i = 0; i < 8; i++) { var o = CanliBag.Oku(); if (o == CanliBag.Olay.Yok) break; CanliOlayi(o); }
            // Kabul edilen davet: maç bu karede bittiyse ödülü yazılsın diye bir kare bekler.
            if (davetBekler && !(match.faz == Faz.Bitti && !odulVerildi && !match.Antrenman && !menu.Acik)) { davetBekler = false; CanliDavetGeldi(); }
            if (CanliFaz == CanliAsama.Yok) return;
            if (!CanliMacta)
            {
                if (menu.Durum != Menu.Ekran.Canli) { CanliIptal(); return; }   // bekleme bu ekranda sürer
                double sure = an - canliT0;
                if (CanliFaz == CanliAsama.Giris && sure > GIRIS_MAX) { CanliDur("Game Center yanıt vermedi. Biraz sonra yeniden dene."); return; }
                if (CanliFaz == CanliAsama.OdaAra && sure > KATIL_MAX) { CanliDur("Bu kodla bekleyen oda bulunamadı. Kodu arkadaşınla karşılaştır."); return; }
                if (CanliFaz == CanliAsama.Baglaniyor && sure > KATIL_MAX) { CanliDur("Bağlantı kurulamadı. İkinizin de interneti açıkken yeniden dene."); return; }
                if (odaT >= 0 && an >= odaT) { odaT = -1; CanliBag.Oda(Canli.OdaGrup(CanliKod)); }
            }
            if (oturum == null) return;
            byte[] d; while ((d = CanliBag.Al()) != null) oturum.PaketAl(d, an);
            oturum.Kare(an, CanliMacta ? match : null);
            if (oturum.Basladi && oturum.Durum < CanliDurum.Koptu && oturum.MacNo != canliNo) { if (KlipAcik) KlipIptal(); CanliMacKur(); return; }
            if (oturum.Durum >= CanliDurum.Koptu && !(CanliMacta && match.faz == Faz.Bitti)) { CanliYarim(oturum.Durum, oturum.KarsiArka); return; }
            if (CanliMacta) CanliGoster();
        }
        void CanliSonra() { if (oturum != null && CanliMacta) oturum.Sonra(CanliAn, match); }

        void CanliOlayi(CanliBag.Olay o)
        {
            bool ara = CanliFaz == CanliAsama.Davet || CanliFaz == CanliAsama.OdaKur || CanliFaz == CanliAsama.OdaAra || CanliFaz == CanliAsama.Baglaniyor;
            switch (o)
            {
                case CanliBag.Olay.Baglandi:
                    if (!ara) return;   // geç gelen bağlantı: istek bırakılmıştı
                    oturum = new CanliOturum(ArkadasKayit.KendiKod(), Random.Range(int.MinValue, int.MaxValue), menu.CanliKort, canliKuran, CanliBag.Yolla); CanliGec(CanliAsama.Tanisma); break;
                case CanliBag.Olay.Koptu: if (oturum != null) oturum.TasiyiciKoptu(); break;   // Dustu: bekleme kararı oturumun (KOPMA sn)
                case CanliBag.Olay.Vazgecti: if (CanliFaz == CanliAsama.Davet) CanliIptal(); break;
                case CanliBag.Olay.Hata:
                    // Oda beklerken Game Center aramayı kendisi bırakabilir: aynı kodla yeniden aranır.
                    if (CanliFaz == CanliAsama.OdaKur || CanliFaz == CanliAsama.OdaAra) odaT = CanliAn + ODA_TAZELE;
                    else if (ara) CanliDur("Bağlantı kurulamadı. İkinizin de interneti açıkken yeniden dene."); break;
                case CanliBag.Olay.Davet: davetBekler = true; break;
            }
        }

        // Oyuncu gelen daveti kabul etti (Game Center bildirimi). Süren kariyer maçı "Maçtan çık" gibi bırakılır; canlı maçtaysa yok sayılır.
        void CanliDavetGeldi()
        {
            if (CanliMacta || oturum != null) return;
            if (AcilisAcik) AcilisKapat(); if (KlipAcik) KlipIptal();
            if (match.faz != Faz.Bitti && (!menu.Acik || menu.Katman)) Cik(); else if (menu.Durum == Menu.Ekran.Odul || menu.Durum == Menu.Ekran.Istatistik) Devam();
            KapananBitir(); CanliFaz = CanliAsama.Yok; menu.canliMesaj = ""; CanliKod = 0; canliKuran = false; menu.Ac(Menu.Ekran.Canli); CanliGec(CanliAsama.Baglaniyor); CanliBag.DavetKabul();
        }

        // Tanışma bitti ya da rövanş: maçı kurar (MacKur, oturumun ortak ayarıyla).
        void CanliMacKur()
        {
            bool ilk = !CanliMacta; canliNo = oturum.MacNo; canliRov = -1; canliSn = -1;
            if (ilk)
            {
                arkadas = Kayit.AD.Bul(oturum.O.kimlik) ?? new Arkadas(); arkadas.kod = oturum.O; arkadasKendin = false; antAyar = null; CanliFaz = CanliAsama.Mac;
                stil = arkadas.kod.Stil(); stil.rutin = ServisRutini.BEN; sahne = Sahne.Zemin; zeminSira = Mathf.Clamp(oturum.Zemin, 0, ZEMINLER.Length - 1);   // servis öncesi duruşu benim oyuncumunki gibi: karşıda da insan var
            }
            Reklam.Hazirla(); MacKur();
            if (ilk) { KortKur(); if (rakip != null) { rakip.KisiKur(Kisi.KodOku(arkadas.kod.kisi)); rakip.Giy(Cozumle(arkadas.kod.giyili)); } }
            menu.rakip = Dil.Ad(stil.TamAd); menu.rakipNo = -1; menu.kariyer = new Kariyer.Sonuc(); menu.canliMesaj = "";
            menu.Kapat(); hud.Goster(true); hud.canliYazi = null; hud.Rakip(match.stil.ad); hud.Duyuru(Dil.F("{0} karşında. İyi maçlar!", menu.rakip)); his.titresim.Titret(Tit.Basari);
        }
        MatchOptions CanliAyar() { return CanliMacta && oturum != null ? oturum.MacAyar(stil, ZEMINLER[zeminSira]) : null; }

        // HUD satırı (sayı nedeni ve duyurunun yeri; yeni gösterge yok) ve maç sonu panelindeki rövanş düğmesinin durumu.
        void CanliGoster()
        {
            string y = null;
            if (match.faz != Faz.Bitti)
            {
                float k = match.ServisSaatKalan;
                if (oturum.KarsiYok) y = oturum.KarsiArka ? "Arkadaşın bir an ayrıldı, bekleniyor" : "Bağlantı zayıf, bekleniyor";
                else if (!float.IsNaN(k)) { int sn = Mathf.Max(1, Mathf.CeilToInt(k)); if (sn != canliSn) { canliSn = sn; canliSnYazi = Dil.F("Servisini at: {0}", sn); } y = canliSnYazi; }
            }
            else if (menu.Durum == Menu.Ekran.Duraklat || menu.Durum == Menu.Ekran.Rehber) menu.Kapat();   // panel açıkken maç bitti: maç sonu görünsün
            hud.canliYazi = y;
            int r = CanliRovansDurum; if (r != canliRov) { canliRov = r; menu.CanliRovansYenile(); }
        }
        // 0 istenebilir, 1 ben istedim, 2 arkadaş istiyor, 3 arkadaş gitti.
        public int CanliRovansDurum { get { return oturum == null || oturum.Durum >= CanliDurum.Koptu ? 3 : oturum.BenRovans ? 1 : oturum.ORovans ? 2 : 0; } }
        void CanliRovans() { if (oturum != null) oturum.Rovans(); CanliGoster(); }

        // Maç bitmeden kopma, ayrılma ya da sürüm farkı.
        void CanliYarim(CanliDurum d, bool arka)
        {
            bool macta = CanliMacta; if (KlipAcik) KlipIptal(); CanliKapat();
            string m = d == CanliDurum.SurumEski ? "Arkadaşının oyunu daha yeni. Oyununu güncelle, sonra yeniden deneyin." : d == CanliDurum.SurumYeni ? "Arkadaşının oyunu eski. Güncellesin, sonra yeniden deneyin."
                : !macta ? "Bağlantı kurulamadı. İkinizin de interneti açıkken yeniden dene."
                : d == CanliDurum.Ayrildi ? "Arkadaşın maçtan ayrıldı. Maç yarım kaldı, kimseye yazılmadı." : "Bağlantı koptu. Maç yarım kaldı, kimseye yazılmadı.";
            if (macta) ArkadasBitir(); menu.canliMesaj = m; menu.Ac(Menu.Ekran.Canli); hud.Goster(false);
        }

        // Biten canlı maç arkadaş defterine: listede yoksa eklenir (liste doluysa yalnız bu oturumda sayılır).
        void CanliDefter()
        {
            if (!CanliMacta) return; Arkadas k; var s = Kayit.AD.Ekle(arkadas.kod.Yaz(), out k); if (k != null && s != ArkadasDefter.EkleSonuc.Kendin) arkadas = k;
        }

        // Uygulama arka plana gidince maç duraklamaz: arkadaşa söylenir. Dönüşte geçen süre duvar saatinden (askıda sayaç durabilir).
        void CanliArka(bool git)
        {
            if (git) { arkaT = System.DateTime.UtcNow; if (oturum != null) oturum.Arkaplan(true, CanliAn, 0f); return; }
            if (arkaT == default(System.DateTime)) return; double sn = System.Math.Max(0, (System.DateTime.UtcNow - arkaT).TotalSeconds); arkaT = default(System.DateTime);
            if (oturum != null) { oturum.Arkaplan(false, CanliAn, (float)System.Math.Min(sn, 3600)); if (sn > CanliOturum.KOPMA && CanliSuruyor) oturum.TasiyiciKoptu(); }
            else if (CanliFaz == CanliAsama.OdaKur || CanliFaz == CanliAsama.OdaAra) odaT = CanliAn + ODA_TAZELE;   // kodu mesajla göndermek için çıkıldı: arama askıda düşmüş olabilir
        }
        public void CanliArkaTur(bool git, float sn) { CanliArka(git); if (git) arkaT = System.DateTime.UtcNow.AddSeconds(-sn); }   // ekran turu: sn saniye önce gitmiş gibi
    }
}
