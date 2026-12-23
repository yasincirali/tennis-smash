// Canlı maçın taşıyıcı kapısı (2026-12-23): iPhone'da Game Center (Plugins/iOS/TenisCanli.mm), başka yerde yok. Ekran turu kendi
// sahte arkadaşını Sahte'ye takar (Game/CanliTuru.cs); oyun kodu ikisini ayırt etmez.
// Maç kuralı, sıra, tekrar ve kopma kararı burada değil: Core/Canli.cs, Core/CanliOturum.cs, Core/Match.Canli.cs.
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace TennisSmash.Game
{
    public interface ICanliTasiyici { void Davet(int grup); void Oda(int grup); void DavetKabul(); void Kes(); void Yolla(byte[] d); byte[] Al(); CanliBag.Olay Oku(); }

    public static class CanliBag
    {
        public enum Olay { Yok = 0, Baglandi = 1, Koptu = 2, Vazgecti = 3, Hata = 4, Davet = 5, Dustu = 6 }   // sıra TenisCanli.mm ile aynı
        public static ICanliTasiyici Sahte;
        public static bool Destekli { get { return Sahte != null || Application.platform == RuntimePlatform.IPhonePlayer; } }
        public static bool Hazir { get; private set; }   // gözcü kuruldu: davet kabulü gelebilir
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void TenisCanliHazirla();
        [DllImport("__Internal")] static extern int TenisCanliKisitli();
        [DllImport("__Internal")] static extern void TenisCanliDavet(int grup);
        [DllImport("__Internal")] static extern void TenisCanliOda(int grup);
        [DllImport("__Internal")] static extern void TenisCanliDavetKabul();
        [DllImport("__Internal")] static extern void TenisCanliKes();
        [DllImport("__Internal")] static extern void TenisCanliGonder(byte[] d, int n);
        [DllImport("__Internal")] static extern int TenisCanliAl([Out] byte[] buf, int kap);
        [DllImport("__Internal")] static extern int TenisCanliOlay();
        static readonly byte[] tampon = new byte[1024];
#endif
        // Game Center girişi tamamlanınca (OyunMerkezi).
        public static void Hazirla()
        {
            if (Sahte != null) { Hazir = true; return; }
#if UNITY_IOS && !UNITY_EDITOR
            try { TenisCanliHazirla(); Hazir = true; } catch (System.Exception) { }
#endif
        }
        public static bool Kisitli
        {
            get
            {
                if (Sahte != null) return false;
#if UNITY_IOS && !UNITY_EDITOR
                try { return TenisCanliKisitli() != 0; } catch (System.Exception) { return false; }
#else
                return false;
#endif
            }
        }
        public static void Davet(int grup)
        {
            if (Sahte != null) { Sahte.Davet(grup); return; }
#if UNITY_IOS && !UNITY_EDITOR
            TenisCanliDavet(grup);
#endif
        }
        public static void Oda(int grup)
        {
            if (Sahte != null) { Sahte.Oda(grup); return; }
#if UNITY_IOS && !UNITY_EDITOR
            TenisCanliOda(grup);
#endif
        }
        public static void DavetKabul()
        {
            if (Sahte != null) { Sahte.DavetKabul(); return; }
#if UNITY_IOS && !UNITY_EDITOR
            TenisCanliDavetKabul();
#endif
        }
        public static void Kes()
        {
            if (Sahte != null) { Sahte.Kes(); return; }
#if UNITY_IOS && !UNITY_EDITOR
            if (Hazir) TenisCanliKes();
#endif
        }
        public static void Yolla(byte[] d)
        {
            if (Sahte != null) { Sahte.Yolla(d); return; }
#if UNITY_IOS && !UNITY_EDITOR
            TenisCanliGonder(d, d.Length);
#endif
        }
        public static byte[] Al()
        {
            if (Sahte != null) return Sahte.Al();
#if UNITY_IOS && !UNITY_EDITOR
            int n = TenisCanliAl(tampon, tampon.Length); if (n <= 0) return null;
            var d = new byte[n]; System.Buffer.BlockCopy(tampon, 0, d, 0, n); return d;
#else
            return null;
#endif
        }
        public static Olay Oku()
        {
            if (Sahte != null) return Sahte.Oku();
#if UNITY_IOS && !UNITY_EDITOR
            return Hazir ? (Olay)TenisCanliOlay() : Olay.Yok;
#else
            return Olay.Yok;
#endif
        }
    }
}
