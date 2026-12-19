// Zorluk seçimi (2026-12-19, yol haritası "Zorluk seçimi: kodda hazır olan Yarı yardımlı ve Pro kiplerini menüye açmak";
// yasin: "Hepsini yap paralelde"). Core.Kip üç kademeyi zaten taşıyordu ama GameRoot.MacKur kip vermediği için her maç
// Yardımlı'ydı. Seçim Ayarlar'da (Kamera açısı ve Dil gibi kalıcı bir tercih; Oyna ekranı ödül kutuları ve kariyer kartıyla
// dolu, orada yeni satır binme riski taşıyordu). PlayerPrefs "ts_zorluk" = Kip sırası; okunamayan ya da kapalı kip Yardımlı'ya
// düşer. Maç ve antrenman MacKur'da kurulurken okunur: değişiklik bir sonraki maçta geçerli (Ayarlar maç içinde açılmaz).
// Pro: Core'da Pro eskiden oyuncunun topa koşusunu kapatıyordu ve elle koşu girdisi yoktu (Girdi.cs TODO); açılsa oyuncu
// yerinde dururdu. yasin (2026-12-19): "Koşu otomatik, geç başlar" → Pro da otomatik koşar, en geç ve en yavaş başlar
// (Match.KIP_TEPKI, KIP_KOSU). Kariyerde üç turu da Pro'da kazanılan turnuva ayrıca Pro kupası sayılır (Kariyer.proKupaT).
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public static class Zorluk
    {
        const string ANAHTAR = "ts_zorluk";
        // Menüde seçilebilen kademeler, sırasıyla.
        public static readonly Kip[] SECENEK = { Kip.Yardimli, Kip.YariYardimli, Kip.Pro };
        public static readonly string[] AD = { "Yardımlı", "Yarı yardımlı", "Pro" };
        public static readonly string[] ACIKLAMA = {
            "Koşuyu oyun yapar, zamanlama ve erişim payı geniş.",
            "Koşuyu oyun yapar ama geç ve yavaş başlar. Zamanlama ve erişim payı dar.",
            "Koşu en geç başlar, zamanlama en dar, erişim gerçek. Kariyer kupası ayrıca Pro kupası sayılır.",
        };
        static int sira = -1;

        // Seçili kademenin SECENEK sırası. Okuma ilk erişimde bir kez (PlayerPrefs ana iş parçacığında).
        public static int Sira
        {
            get
            {
                if (sira < 0)
                {
                    int k = PlayerPrefs.GetInt(ANAHTAR, (int)Kip.Yardimli); sira = 0;
                    for (int i = 0; i < SECENEK.Length; i++) if ((int)SECENEK[i] == k) sira = i;
                }
                return sira;
            }
        }
        public static Kip Kip { get { return SECENEK[Sira]; } }
        public static void Sec(int i)
        {
            sira = Mathf.Clamp(i, 0, SECENEK.Length - 1); PlayerPrefs.SetInt(ANAHTAR, (int)SECENEK[sira]); PlayerPrefs.Save();
        }
    }
}
