// İpucu sırası (2026-12-29, yasin: "Kort ortasında"): maçtaki uzun ipuçları (rakibin tarzı, servis ve vuruş anlatımı, koç cümleleri)
// yalnız servis beklenirken, filenin bu yanında görünür; top oyuna girince kapanır. Eskiden Güç çubuğunun üstünde, top oyundayken de
// dururdu: yayın kamerasında kendi servisinde 320, 375 ve 390 genişlikte, rallide her boyda oyuncuyu örtüyordu (ekran turu r373, r375).
// Kural: aynı anda tek ipucu; SURE kadar durur. OKUNDU'dan önce kesilen ipucu sonraki serviste baştan gösterilir, sonra kesilen
// okunmuş sayılır. EN_COK_ACILIS kez açılıp hep erken kesilen de biter (hızlı servis atan oyuncuya aynı cümle maç boyu dönmez). Karede ayırma yok: dizgeler çağıranın, liste sabit dizi.
namespace TennisSmash.Core
{
    public sealed class IpucuSira
    {
        public const float SURE = 3.5f, OKUNDU = 2f, BOSLUK = .25f; public const int EN_COK = 6, EN_COK_ACILIS = 3;   // SURE: iki kısa cümle rahat okunur
        readonly string[] sira = new string[EN_COK]; float t; int acilis; string acilan;
        public int Sayi { get; private set; }
        public string Acik { get; private set; }
        public bool Var(string s) { for (int i = 0; i < Sayi; i++) if (sira[i] == s) return true; return false; }

        // yer: 0 en öne (açık olan bitince), büyükse o sıraya, −1 sona. Aynı cümle ikinci kez girmez; doluysa sondaki düşer.
        public bool Ekle(string s, int yer = -1)
        {
            if (string.IsNullOrEmpty(s) || Var(s)) return false;
            if (Sayi == EN_COK) { if (yer < 0) return false; Sayi--; }
            int i = yer < 0 || yer > Sayi ? Sayi : yer; if (Acik != null && i == 0) i = 1;
            for (int j = Sayi; j > i; j--) sira[j] = sira[j - 1];
            sira[i] = s; Sayi++; return true;
        }
        public string Al() { if (Sayi == 0) return null; string s = sira[0]; Cikar(); Acik = null; return s; }
        public void Sil() { for (int i = 0; i < Sayi; i++) sira[i] = null; Sayi = 0; Acik = null; t = 0f; acilis = 0; acilan = null; }
        void Cikar() { for (int i = 1; i < Sayi; i++) sira[i - 1] = sira[i]; Sayi--; sira[Sayi] = null; }

        // uygun: servis bekleniyor ve kutu boş. Açık ipucu değiştiyse true.
        public bool Adim(float dt, bool uygun)
        {
            string once = Acik;
            if (!uygun) { if (Acik != null) { if (t >= OKUNDU || acilis >= EN_COK_ACILIS) Cikar(); Acik = null; } t = 0f; return once != null; }
            if (Acik != null) { t += dt; if (t >= SURE) { Cikar(); Acik = null; t = -BOSLUK; } }
            else { if (t < 0f) t += dt; if (t >= 0f && Sayi > 0) { Acik = sira[0]; t = 0f; if (!ReferenceEquals(acilan, Acik)) { acilan = Acik; acilis = 0; } acilis++; } }
            return !ReferenceEquals(once, Acik);
        }
    }
}
