// Kayıp kartının sözleri (2026-12-31, yasin: "kazanma kaybetme satın alma hissi olumlu değişmeli. olumsuz değişmemeli."; üç oyunun
// manifestosu ve Birdie'nin kayıp kartı, Core/KayipKart.cs). Maç sonunda kaybeden oyuncu MAĞLUBİYET ve elenme yazısını görüyor, neden
// kaybettiğini ancak istatistik sayfasını açarsa öğreniyordu. Kart en çok üç kısa satır söyler, sırayla: neden, tek çare, en yakın hedef.
//  • Neden: maçta sayılan hatalardan (Core/MacIstat.cs) en çok sayı götüreni; oyuncunun maçta gördüğü etiketle aynı. En az ESIK sayı ve
//    bütün hatalarının dörtte biri değilse neden yazılmaz (uydurma teşhis yok), yalnız rakibin ipucu yazılır.
//  • Çare: o nedenin Nasıl oynanır'daki karşılığı, tek cümle.
//  • Hedef: Görev defterinin zincirleri ve sıradaki yetenek kademesinden, en az yarısı bitmiş olup bitmesine oranla en az kalan. Sayılar
//    kayıttan gelir; hiçbiri yarıyı geçmediyse satır yok ("az kaldı" uydurulmaz).
// Saf C# (UnityEngine yok); tool/unity_test/KayipTest.cs sınar.
using System;

namespace TennisSmash.Core
{
    public static class KayipSoz
    {
        public const int ESIK = 2; public const float PAY = .25f, YARI = .5f;
        // Sıra: MacIstat.NEDEN_AD (0..6), çift hata, file, aut. {0} = o nedenle giden sayı.
        public const int CIFT = MacIstat.NEDEN_N, FILE = CIFT + 1, AUT = CIFT + 2, N = CIFT + 3;
        public static readonly string[] NEDEN = {
            "Erken vuruştan {0} sayı gitti.", "Geç vuruştan {0} sayı gitti.", "Uzanarak vurduğun toplardan {0} sayı gitti.", "Alçak toplardan {0} sayı gitti.", "Yüksek toplardan {0} sayı gitti.",
            "Koşarken vurduğun toplardan {0} sayı gitti.", "Zor toplardan {0} sayı gitti.", "Çift hatadan {0} sayı gitti.", "{0} vuruşun filede kaldı.", "{0} vuruşun dışarı çıktı." };
        public static readonly string[] CARE = {
            "Biraz bekle, halka topa kapandığı an parmağını kaldır.", "Daha önce kaydır, halka topa kapandığı an parmağını kaldır.", "Topun yanına daha erken git.", "Topu bel hizasında karşıla.", "Topu bel hizasında karşıla.",
            "Topun yanına daha erken git, dururken vur.", "Zor topta lob at, yerine dönmeye zaman kazan.", "Top tepedeyken kaydır, ikinci serviste acele etme.", "Yukarı kaydır, topspin filenin üstünden geçer.", "Köşeye değil, biraz içeriye nişan al." };

        // En çok sayı götüren neden; yoksa -1. Etiketli hatalar önce: file ve aut yalnız etiketli bir neden öne çıkmadıysa söylenir.
        public static int Sec(MacIstat m, out int sayi)
        {
            sayi = 0; if (m == null) return -1; int en = -1;
            for (int i = 0; i < MacIstat.NEDEN_N; i++) if (m.neden[i] > sayi) { sayi = m.neden[i]; en = i; }
            if (m.ciftHata[0] > sayi) { sayi = m.ciftHata[0]; en = CIFT; }
            if (Yeter(sayi, m)) return en;
            en = m.hataFile >= m.hataAut ? FILE : AUT; sayi = Math.Max(m.hataFile, m.hataAut);
            if (Yeter(sayi, m)) return en; sayi = 0; return -1;
        }
        static bool Yeter(int n, MacIstat m) { return n >= ESIK && n >= PAY * m.HataToplam; }

        public enum HedefTur { Yok, Gorev, Yetenek }
        public struct Yakin { public HedefTur tur; public int sira, var_, hedef; public int Kalan { get { return hedef - var_; } } }
        public static Yakin Hedef(Gorev g, Ilerleme I)
        {
            var en = new Yakin(); float eo = 1f - YARI + 1e-4f;
            for (int i = 0; g != null && i < Gorev.N; i++) if (!g.Tamam(i) && !g.Hazir(i)) Dene(ref en, ref eo, new Yakin { tur = HedefTur.Gorev, sira = i, var_ = g.sayac[i], hedef = g.Hedef(i) });
            for (int y = 0; I != null && y < Ilerleme.YETENEK_N; y++)
                if (I.YukseltDurum((Yetenek)y) == Ilerleme.Durum.TopYetmez) Dene(ref en, ref eo, new Yakin { tur = HedefTur.Yetenek, sira = y, var_ = I.YetenekTop, hedef = Ilerleme.Bedel(I.kademe[y]) });
            return en;
        }
        static void Dene(ref Yakin en, ref float eo, Yakin y)
        {
            if (y.hedef <= 0 || y.var_ >= y.hedef) return; float k = y.Kalan / (float)y.hedef; if (k >= eo) return; eo = k; en = y;
        }
    }
}
