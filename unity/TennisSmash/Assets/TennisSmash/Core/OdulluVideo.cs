// İsteğe bağlı ödüllü video kuralı (2026-12-22, yol haritası madde 15; yasin 2026-12-20: "Birdie den örnek alıp doğru şekilde
// kararları ver", "para kazanmamız da önemli ama oyuncunun sıkılmaması da önemli. O dengeyi kurman gerekiyor"). Birdie Smash
// Core/OdulluReklam.cs düzeninden uyarlandı. Saf C#: videoyu yükleyip gösteren Game/Reklam.cs, düğmeler Game/Menu.Video.cs.
// Kurallar:
//  • Video yalnız oyuncu düğmeye basınca açılır. Banner, geçiş reklamı ve kendiliğinden açılan video yok.
//  • İki yer: maç sonu (maç Top'unun %50'si kadar ek) ve günlük hediyeden sonra bir kez daha hediye (HEDIYE_TOP).
//  • Günlük tavan: maç sonunda MAC_GUNLUK, hepsi birlikte TOPLAM_GUNLUK izleme. Ödül ayrı satırda, maç toplamına karışmaz.
//  • İlk ILK_GALIBIYET galibiyete kadar hiç çıkmaz (yeni oyuncu önce oyunu tanır). Ödül ESIK'in altındaysa çıkmaz: birkaç Top
//    için video izletmek oyuncuyu bıktırır (çoğu yenilgi bu yüzden teklifsiz).
//  • Oyuncu üst üste RET_SERI maçta düğmeyi görüp basmazsa SUS_MAC maç boyunca düğme çizilmez.
//  • Yarıda kapanan video ödül vermez, hakkı da yakmaz. Video yüklü değilse düğme hiç çizilmez.
//  • Ek ödül yalnız Top; XP, kupa, görev ve yol değişmez.
// Ölçü (tool/unity_test/YolTest.cs): günde 6 maç oynayan ve her hakkını kullanan oyuncuda video geliri günlük gelirin ~%20'si.
using System;

namespace TennisSmash.Core
{
    public class OdulluVideo
    {
        public const int ILK_GALIBIYET = 3, MAC_GUNLUK = 4, TOPLAM_GUNLUK = 5, RET_SERI = 3, SUS_MAC = 3, ESIK = 40, HEDIYE_TOP = 60;

        public int gun, mac, toplam, hediye, ret, sus;   // gun: yyyymmdd; mac / toplam / hediye o günün sayaçları

        // Maç Top'unun yarısı (maç, sayı, beceri, zorluk payı). Günün ilki, seviye, kupa ve uzun ralli tabana girmez.
        public static int Taban(MacOdul o) { return o.topMac + o.topSayi + o.topBeceri + o.topZorluk; }
        public static int Ek(int taban) { return taban <= 0 ? 0 : (taban + 1) / 2; }

        int Bugun(int sayac, int g) { return g == gun ? sayac : 0; }
        public int Kalan(int g) { return Math.Max(0, TOPLAM_GUNLUK - Bugun(toplam, g)); }
        bool Ortak(int g, int galibiyet, bool hazir) { return hazir && galibiyet >= ILK_GALIBIYET && Kalan(g) > 0; }

        public bool MacUygun(int g, int galibiyet, int ek, bool hazir)
        { return Ortak(g, galibiyet, hazir) && sus <= 0 && ek >= ESIK && Bugun(mac, g) < MAC_GUNLUK; }
        // hediyeAlindi: bugünün bedava hediyesi alındı (video hediyesi onun yerine geçmez, üstüne gelir).
        public bool HediyeUygun(int g, int galibiyet, bool hediyeAlindi, bool hazir)
        { return Ortak(g, galibiyet, hazir) && hediyeAlindi && Bugun(hediye, g) == 0; }
        public bool HediyeIzlendi(int g) { return Bugun(hediye, g) > 0; }

        void Gunle(int g) { if (gun == g) return; gun = g; mac = toplam = hediye = 0; }
        // Video sonuna kadar izlendi. Ödülü çağıran yazar.
        public void MacIzlendi(int g) { Gunle(g); toplam++; mac++; ret = 0; }
        public void HediyeSay(int g) { Gunle(g); toplam++; hediye++; }
        // Maç sonu paneli kapandı. goruldu: düğme çizildi.
        public void PanelKapandi(bool goruldu, bool izlendi)
        {
            if (sus > 0) { sus--; return; }
            if (!goruldu || izlendi) return;
            if (++ret >= RET_SERI) { ret = 0; sus = SUS_MAC; }
        }

        // Kalıcılık: "1;gun;mac;toplam;hediye;ret;sus". Telefona özel (iCloud'a gitmez).
        public string Kaydet() { return "1;" + gun + ";" + mac + ";" + toplam + ";" + hediye + ";" + ret + ";" + sus; }
        public bool Yukle(string s)
        {
            if (string.IsNullOrEmpty(s)) return false; var p = s.Split(';'); if (p.Length < 7 || p[0] != "1") return false;
            var v = new int[6]; for (int i = 0; i < 6; i++) if (!int.TryParse(p[i + 1], out v[i]) || v[i] < 0) return false;
            gun = v[0]; mac = v[1]; toplam = v[2]; hediye = v[3]; ret = v[4]; sus = v[5]; return true;
        }
    }
}
