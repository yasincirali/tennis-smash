// Ayarlar'da gizlilik ve destek satırları (2026-12-28, yasin: "Bağlantıyı ekle"). Apple 5.1.1(i) gizlilik metnine uygulamanın
// içinden de ulaşılmasını ister; Birdie Smash Ayarlar'ındaki iki satırın karşılığı.
//  • Metinler sitede durur (yasincirali/murphysoft, legal/tennis-smash): oyunun dili Türkçeyse Türkçe, değilse İngilizce sayfa.
//    Oyuna gömülü kopya yok: metin değişince yeni sürüm beklemesin, iki yerde iki ayrı metin olmasın.
//  • Sayfa telefonun tarayıcısında açılır; oyun adrese hiçbir şey eklemez. Bunu satırın açıklaması önceden söyler.
//  • Adresler App Store Connect'tekilerle aynıdır; biri değişirse öteki de değişmeli.
using TennisSmash.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public partial class Menu
    {
        const string SITE = "https://murphysoft.app/tennis-smash/";
        public static string GizlilikAdres { get { return SITE + (Dil.En ? "privacy/" : "gizlilik/"); } }
        public static string DestekAdres { get { return SITE + (Dil.En ? "support/" : "destek/"); } }

        void GizlilikSatirlari(VisualElement ak)
        {
            AyarSatir(ak, "simge_kilit", "Gizlilik politikası", "Oyunun kullandığı bilgiler. Tarayıcıda açılır.", AyarDugme(SagSimge(Ikincil("Aç", D_KUCUK, null, () => Application.OpenURL(GizlilikAdres), Y_YARDIM), "simge_ileri", ORMAN, 14)), true);
            AyarSatir(ak, "simge_sohbet", "Destek", "Sık sorulanlar ve iletişim. Tarayıcıda açılır.", AyarDugme(SagSimge(Ikincil("Aç", D_KUCUK, null, () => Application.OpenURL(DestekAdres), Y_YARDIM), "simge_ileri", ORMAN, 14)), true);
        }
    }
}
