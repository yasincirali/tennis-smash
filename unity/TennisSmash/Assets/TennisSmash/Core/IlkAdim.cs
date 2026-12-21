// İlk adımlar: yeni oyuncunun ilk üç günü (2026-12-20, yasin: yol haritası madde 4 "İlk 3 gün yolu: ilk maçta galibiyet,
// oyuncuyu 8–10 maça taşıyan küçük hedefler"; "İyileştirmelere devam et tüm planı tamamlaman lazım"). Neden: Google Play'in
// tutma yazısında Head Ball 2 için 1–3. günde 8–10 maç oynayan oyuncunun uzun süre kaldığı söyleniyor (yol haritası kaynağı).
// Saf C#; kalıcılık metni Game katmanında (Kayit) PlayerPrefs'e yazılır. Görev defterinin (Core/Gorev.cs) üstünde, ayrı:
// zincirler aylarca sürer, bu yol bir kez biter.
// Kurallar:
//  • Süre yok (yasin kalıcı kuralı: "süreli teklif ya da kaçırılınca giden ödül yok"). "3 gün" tasarım hedefidir, sayaç değil:
//    gün, saat, seri, "bugün" yok. Adımın ödülü oyuncu "Topla"ya basana kadar bekler.
//  • Sekiz adım sırayla. Her adım oyunun bir parçasını tanıtır (ilk galibiyet, servis, yetenek, uzun ralli, görev defteri,
//    görünüm, ilk kupa, ikinci turnuva). Koşullar oyuncunun mevcut durumundan okunur (IlkDurum) ve bir kez sağlanınca
//    işaretli kalır (giyilen parça çıkarılsa da adım geri gitmez). Sıradaki adımdan önce sağlanan koşul boşa gitmez: o adıma
//    gelince hemen hazırdır.
//  • Ödül yalnız Top (toplam 460; görev defterinin dokuz zincirinin ilk kademeleri 9 × 60 = 540) ve yol bitince bir görünüm
//    parçası (Altın raket, satılmaz; güç vermez). XP yok: seviye eğrisi (BotMac 6. bölüm) değişmesin.
//  • Bot ölçümü (BotMac "İlk adımlar"): normal bot yolun sonuna 8–12 maçta varır. Gerçek oyuncu verisi yok, telefonda denenmedi.
// İlk galibiyet desteği (Destek): ilk galibiyete kadar, en çok ilk DESTEK_MAC kariyer maçında ve yalnız Yardımlı'da rakip
// biraz daha çok hata yapar ve biraz daha geç koşar. İlk maçı kaybeden yeni oyuncu turnuvadan elenir (Kariyer) ve oyunu
// orada bırakabilir; destek bunu azaltır. Rakibin kişiliği (tip, taktik, servis türü) değişmez. Oyuncu ilk galibiyetini
// alınca destek biter ve bir daha gelmez. Değerler BotMac "İlk galibiyet desteği" ölçümüyle seçildi (acemi bot).
// Yeni adım = BURADA sona eklenir (kayıt sırayla tutulur) + Dil.cs EN satırı + BotMac kontrol satırı.
using System;

namespace TennisSmash.Core
{
    public enum IlkTur { IlkGalibiyet, Ace, Yetenek, UzunRalli, GorevOdul, Parca, IlkKupa, SehirGalibiyet }

    // Oyuncunun o anki durumu: Game (Kayit) doldurur. Sayılar birikimlidir.
    public struct IlkDurum
    {
        public int galibiyet, ace, yetenekArtis, uzunRalli, gorevAlinan, kupa, sehirGalibiyet;
        public bool yeniParca;   // giyili parçalardan biri baştan verilen değil (sevinç dahil)
    }

    public struct IlkTanim
    {
        public IlkTur tur; public string cumle, ipucu, simge; public int odul;
        public IlkTanim(IlkTur tur, string cumle, string ipucu, string simge, int odul) { this.tur = tur; this.cumle = cumle; this.ipucu = ipucu; this.simge = simge; this.odul = odul; }
    }

    public class IlkAdim
    {
        // cumle: hedef, ipucu: nasıl yapılır (Görev defterindeki kartta hedefin altında, tek satır).
        public static readonly IlkTanim[] T = {
            new IlkTanim(IlkTur.IlkGalibiyet, "İlk maçını kazan", "Ana ekranda OYNA'ya bas.", "simge_kupa", 50),
            new IlkTanim(IlkTur.Ace, "Servisle bir ace at", "Top tepedeyken kaydır, rakibin uzağına.", "simge_servis", 40),
            new IlkTanim(IlkTur.Yetenek, "Bir yeteneğini geliştir", "Oyuncum'da Yetenek sekmesi.", "simge_yukari", 40),
            new IlkTanim(IlkTur.UzunRalli, "Uzun bir ralli kazan", "10 vuruşu geçen bir sayıyı al.", "simge_top_dikis", 40),
            new IlkTanim(IlkTur.GorevOdul, "Görev defterinden bir ödül topla", "Aşağıdaki görevlerden birini bitir.", "simge_onay", 50),
            new IlkTanim(IlkTur.Parca, "Oyuncum'da yeni bir parça giy", "Satın al ya da seviyeyle aç.", "simge_oyuncum", 60),
            new IlkTanim(IlkTur.IlkKupa, "Kulüp turnuvasını kazan", "Çeyrek final, yarı final ve finali geç.", "simge_defne", 100),
            new IlkTanim(IlkTur.SehirGalibiyet, "Şehir açıkta iki maç kazan", "Yeni turnuva sert kortta.", "simge_konum", 80),
        };
        // Son adım iki Şehir açık galibiyeti (2026-12-20): ilk ölçümde tek galibiyetle normal bot yolu medyan 6 maçta bitiriyordu,
        // hedef 8–10 (yol haritası). Kupa en az 3, Şehir'de iki galibiyet en az 2 maç daha ister.
        public const int SEHIR_HEDEF = 2;
        public static int N { get { return T.Length; } }
        public static int ToplamOdul { get { int t = 0; foreach (var d in T) t += d.odul; return t; } }

        public int alinan;   // ödülü alınmış adım sayısı (0..N); sıradaki adım = alinan
        public int gordu;    // koşulu bir kez sağlanmış adımlar (bit i = adım i), işaret geri alınmaz

        public bool Bitti { get { return alinan >= T.Length; } }
        public int Sira { get { return Math.Min(alinan, T.Length - 1); } }
        public bool Saglandi(int i) { return i >= 0 && i < T.Length && (gordu & (1 << i)) != 0; }
        public bool Hazir { get { return !Bitti && Saglandi(alinan); } }
        public int HazirAdet { get { return Hazir ? 1 : 0; } }   // rozet: sırayla toplandığı için en çok bir

        public static bool Kosul(IlkTur t, IlkDurum d)
        {
            switch (t)
            {
                case IlkTur.IlkGalibiyet: return d.galibiyet >= 1;
                case IlkTur.Ace: return d.ace >= 1;
                case IlkTur.Yetenek: return d.yetenekArtis >= 1;
                case IlkTur.UzunRalli: return d.uzunRalli >= 1;
                case IlkTur.GorevOdul: return d.gorevAlinan >= 1;
                case IlkTur.Parca: return d.yeniParca;
                case IlkTur.IlkKupa: return d.kupa >= 1;
                case IlkTur.SehirGalibiyet: return d.sehirGalibiyet >= SEHIR_HEDEF;
            }
            return false;
        }
        // Durumu okur, sağlanan adımları işaretler. Dönen: bu çağrıyla sıradaki adım hazır oldu mu (maç sonu satırı).
        public bool Guncelle(IlkDurum d)
        {
            bool once = Hazir;
            for (int i = 0; i < T.Length; i++) if (Kosul(T[i].tur, d)) gordu |= 1 << i;
            return !once && Hazir;
        }
        // Sıradaki adımın ödülünü al: Top bakiyeye, yol bir adım ilerler. Hazır değilse 0. Son adım alınınca yol biter
        // (Altın raket Game katmanında, Kayit.IlkAl verir).
        public int Al(Ilerleme I)
        {
            if (!Hazir) return 0;
            int t = T[alinan].odul; I.top += t; alinan++; return t;
        }

        // İlk galibiyet desteği. kariyer: kariyer maçı (antrenman ve ölçüm maçı değil).
        public const int DESTEK_MAC = 3;
        // İlk ölçüm (2026-12-20, CI): ×1,45 / −,45 / +,03 acemi botu ilk maçta yalnız %11 → %33 taşıyordu. Şimdi rakip BotMac'in
        // "Zayıf" ölçüm rakibi bandında (hata ~1,7, hız ~4,2, tepki ~,30): normal bot onu 16 maçta en az 13 kez yener.
        public const float DESTEK_HATA = 1.9f, DESTEK_HIZ = 1.0f, DESTEK_TEPKI = .08f, DESTEK_SERVIS = .7f;
        public static bool DestekVar(int mac, int galibiyet, Kip kip, bool kariyer) { return kariyer && kip == Kip.Yardimli && galibiyet == 0 && mac < DESTEK_MAC; }
        public static Style Destek(Style s, int mac, int galibiyet, Kip kip, bool kariyer)
        {
            if (!DestekVar(mac, galibiyet, kip, kariyer)) return s;
            var d = s.Clone(); d.hata *= DESTEK_HATA; d.hiz = Math.Max(3.6f, d.hiz - DESTEK_HIZ); d.tepki += DESTEK_TEPKI; d.servis *= DESTEK_SERVIS;
            return d;
        }

        public void Sifirla() { alinan = 0; gordu = 0; }
        // İki telefonun kaydı (iCloud, Core/Bulut.cs): alınan adım ve işaretler hiç geri gitmez; ödül iki kez alınmaz (çok olan kazanır).
        public static string Birlestir(string a, string b)
        {
            var x = new IlkAdim(); var y = new IlkAdim(); bool vx = x.Yukle(a), vy = y.Yukle(b);
            if (!vx && !vy) return ""; if (!vx) return b; if (!vy) return a;
            x.alinan = Math.Max(x.alinan, y.alinan); x.gordu |= y.gordu; return x.Kaydet();
        }
        // Kalıcılık: "1;alinan;gordu". Bilinmeyen sürüm ya da boş metin false (Kayit o zaman durumdan başlatır: eski oyuncu
        // yaptıklarının ödülünü sırayla toplar).
        public string Kaydet() { return "1;" + alinan + ";" + gordu; }
        public bool Yukle(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            var p = s.Split(';'); if (p.Length < 3 || p[0] != "1") return false; int v;
            if (int.TryParse(p[1], out v)) alinan = Math.Max(0, Math.Min(T.Length, v));
            if (int.TryParse(p[2], out v)) gordu = v & ((1 << T.Length) - 1);
            return true;
        }
    }
}
