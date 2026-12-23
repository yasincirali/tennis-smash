// Servis rutinleri (2026-12-23, yasin: "Tüm rakiplerin servis rutini farklılaşmalı. Bizim oyuncumuz da bazen sektirmeli,
// bazen düz kullanmalı, şu an top sektirirken elinde top kalıyor gibi görünüyor zaten").
//
// Eski sektirme (#58) 0,55 sn'lik tek döngüydü: top bunun yalnız 0,25 sn'sinde (yere ve geri) serbestti, gerisinde el topla birlikte
// iniyor ya da topu tutuyordu; benim servisimde döngü 0,5 sn elde bekleyişle dönüyordu (top zamanın ~%75'i elde). Gerçek bir
// sektirmede top bel hizasından itilir, ~0,2 sn'de yere iner, ~0,35 sn'de ele döner (serbest uçuş ~0,5–0,6 sn); bu dosya o
// fiziği (yerçekimi, sekme katsayısı, itiş hızı) saf C# olarak verir. Core süreyi (rakibin servis beklemesi), görünüm hareketi
// (SporcuView sol kol ve top) aynı formülden alır.
//
// Rutin gerçek tenisteki alışkanlıklardan türetilir (adlar uydurmadır, kimseyi taklit etmez):
//  • Sabırlı savunmacılar (Duvar) topu çok ve yavaş sektirir, sonra durup karşıya bakar.
//  • Sert servisçiler (Topçu) az sektirir (1–2), yüksek ve sert iter, uzun bir an tutup bakar.
//  • Kesiciler alçak ve hızlı "dripling" yapar, beklemeden atar; bazıları hiç sektirmez, topu tutup hemen atar.
//  • İkinci serviste kimi bir kez fazla sektirir (sakinleşmek için), kimi aynı kalır, sert servisçi kısaltır.
// Her adlı rakibin rutini Kadro.cs'te sabittir: maçtan maça aynıdır, rakip rutininden tanınır. Süre sınırı: sayı aralarını
// uzatmamak için en çok RUTIN_MAX sn; kadronun ortalaması eski tek sektirmeye yakın (BotMac ölçer).
using System;

namespace TennisSmash.Core
{
    public struct Rutin
    {
        public int sayi, sayi2;   // ilk ve ikinci serviste sektirme sayısı (0 = düz: topu tutar, bakar, atar)
        public float bel;         // topun bırakıldığı ve yakalandığı yükseklik (m, top merkezi zeminden): alçak = hızlı dripling
        public float bekle;       // son sektirmeden sonra topu tutup karşıya bakma (sn)
        public float egil;        // sektirirken gövdenin öne eğilmesi (derece)
        public Rutin(int sayi, int sayi2, float bel, float bekle, float egil) { this.sayi = sayi; this.sayi2 = sayi2; this.bel = bel; this.bekle = bekle; this.egil = egil; }
        public int Sayi(bool ikinci) { return ikinci ? sayi2 : sayi; }
    }

    public static class ServisRutini
    {
        public const float G = 9.81f;
        public const float E = .78f;        // tenis topunun sert zeminde düşük hızda sekme katsayısı (~0,75–0,8)
        public const float TEPE = .05f;     // top yakalandığı yerin ~5 cm üstüne kadar yükselecek hızda itilir (tepeye yakın yakalanır)
        public const float ITIS = .12f;     // elin topu bastırıp bıraktığı süre
        public const float DONUS = .18f;    // son yakalamadan sonra el topu göğüs önüne getirir
        public const float RUTIN_MAX = 2.4f;
        // Tipin varsayılanı (adsız ölçüm rakipleri ve hızlı maç). Adlı kadronun her biri Kadro.cs'te kendi rutinini taşır.
        public static readonly Rutin[] TIP = { new Rutin(3, 3, .92f, .25f, 8f), new Rutin(1, 1, 1.0f, .45f, 4f), new Rutin(2, 2, .80f, .05f, 12f) };
        // Benim oyuncum: orta tempo. Kaç kez sektireceği sayıya göre değişir (BenSayi).
        public static readonly Rutin BEN = new Rutin(2, 1, .92f, .2f, 7f);
        public static readonly Rutin ADSIZ = new Rutin(1, 1, .92f, .2f, 6f);   // tipi olmayan stil (ölçüm, eski kayıt)

        // Bel yüksekliğinden itilen topun itiş hızı (aşağı, m/sn): sektikten sonra tepesi bel + TEPE olur.
        public static float V0(float bel) { float v2 = 2f * G * (bel + TEPE) / (E * E) - 2f * G * bel; return v2 > 0f ? (float)Math.Sqrt(v2) : 0f; }
        // İnişin süresi (bırakıştan zemine) ve çıkışın süresi (zeminden bel yüksekliğine, tepeye varmadan).
        public static float Inis(float bel) { float v0 = V0(bel), vi = (float)Math.Sqrt(v0 * v0 + 2f * G * bel); return (vi - v0) / G; }
        public static float Cikis(float bel) { float v0 = V0(bel), vu = E * (float)Math.Sqrt(v0 * v0 + 2f * G * bel), d = vu * vu - 2f * G * bel; return (vu - (float)Math.Sqrt(Math.Max(0f, d))) / G; }
        public static float Serbest(float bel) { return Inis(bel) + Cikis(bel); }
        public static float Sektirme(float bel) { return ITIS + Serbest(bel); }
        // Rutinin toplam süresi: n sektirme, sonra elin dönüşü, sonra bakış.
        public static float Sure(Rutin r, bool ikinci) { return SureN(r.Sayi(ikinci), r.bel, r.bekle); }
        public static float SureN(int n, float bel, float bekle) { return Math.Min(RUTIN_MAX, n * Sektirme(bel) + (n > 0 ? DONUS : 0f) + bekle); }
        // Serbest uçuşta topun yüksekliği (zeminden, top merkezi): t serbest uçuşun başından (0..Serbest), bas bırakış yüksekliği,
        // son yakalama yüksekliği (gerçek el konumu Core'un nominal belinden biraz farklı olabilir; iniş ve çıkış süresi aynı kalır).
        public static float Yukseklik(float t, float bel, float bas, float son)
        {
            float t1 = Inis(bel), t2 = Cikis(bel);
            if (t < t1) { float v = bas / t1 - G * t1 * .5f; return Math.Max(0f, bas - v * t - G * t * t * .5f); }
            float u = Math.Min(t - t1, t2), vu = son / t2 + G * t2 * .5f; return Math.Max(0f, vu * u - G * u * u * .5f);
        }

        // Benim kaç kez sektireceğim (yasin: "bazen sektirmeli, bazen düz kullanmalı"). Görünüm yalnız; servis süresine eklemez.
        //  • Önemli sayı (break, set, maç sayısı): 3 kez, sakin.
        //  • İkinci servis: 1 kez.
        //  • Oyunun ilk sayısı: 2 kez.
        //  • Öteki sayılar sırayla değişir: düz, 1, 2, düz, 2, 1 … (sayı numarasından; Rnd kullanmaz, maç tekrarı aynı kalır).
        static readonly int[] DIZI = { 0, 1, 2, 0, 2, 1, 0, 1 };
        public static int BenSayi(int sayiNo, bool ikinci, bool onemli, bool oyunBasi)
        {
            if (onemli) return 3; if (ikinci) return 1; if (oyunBasi) return 2;
            return DIZI[((sayiNo % DIZI.Length) + DIZI.Length) % DIZI.Length];
        }
        // Parmağımı beklerken rutin bitip top elde kaldıysa, bu kadar sn sonra iki kez daha sektiririm (bekleyen oyuncunun kıpırdanması).
        public const float BEN_YENIDEN = 3.5f;
    }
}
