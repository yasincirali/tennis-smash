// Tennis Smash yerel iOS köprüsü (2026-12-09, Birdie Smash BirdieYerel.mm titreşim kısmından uyarlandı).
// Titreşim: oyun bir darbe türü gönderir (0 hafif, 1 orta, 2 güçlü, 3 başarı, 4 hata); UIKit üreteçlerine çevrilir.
// Core Haptics yok (Birdie 7 Kas kararı): tek UIKit çağrısı yeter, sistemin "Sistem Dokunuşları" ayarına kendiliğinden uyar.
// Üreteçler bir kez ayrılır ve hiç bırakılmaz. prepare Taptic motorunu birkaç saniye hazır tutar; hazır değilken ilk darbe
// bir kare geç gelebiliyor (Birdie 2026-11-05 ölçümü), ralli vuruşları birkaç saniye arayla geldiği için her darbeden sonra yeniden.
#import <UIKit/UIKit.h>

static UIImpactFeedbackGenerator *tsAgir = nil, *tsOrta = nil, *tsHafif = nil, *tsYumusak = nil, *tsKati = nil;
static UINotificationFeedbackGenerator *tsBildirim = nil;

static void tsIsit(void) { [tsAgir prepare]; [tsOrta prepare]; [tsHafif prepare]; [tsYumusak prepare]; [tsKati prepare]; [tsBildirim prepare]; }

static void tsHazirla(void)
{
    if (tsAgir != nil) return;
    tsAgir = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleHeavy];
    tsOrta = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleMedium];
    tsHafif = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight];
    tsYumusak = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleSoft];
    tsKati = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleRigid];
    tsBildirim = [[UINotificationFeedbackGenerator alloc] init];
    tsIsit();
}

extern "C" void TenisTitresimHazirla(void)
{
    dispatch_async(dispatch_get_main_queue(), ^{ tsHazirla(); });
}

extern "C" void TenisTitresim(int tur)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        tsHazirla();
        switch (tur)
        {
            case 0: [tsHafif impactOccurred]; break;
            case 1: [tsOrta impactOccurred]; break;
            case 2: [tsAgir impactOccurred]; break;
            case 3: [tsBildirim notificationOccurred:UINotificationFeedbackTypeSuccess]; break;
            default: [tsBildirim notificationOccurred:UINotificationFeedbackTypeError]; break;
        }
        tsIsit();
    });
}

// Vuruş darbesi (2026-12-28, yasin: "vuruş hissinden haz almalıyım"): temasın sınıfı elde ayırt edilsin diye tip ve şiddet ayrı verilir.
// 0 yumuşak (zayıf temas), 1 hafif, 2 orta, 3 ağır, 4 katı (mükemmel). Soft, Rigid ve şiddet iOS 13+; alt sınırımız 15.
extern "C" void TenisDarbe(int stil, float siddet)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        tsHazirla();
        UIImpactFeedbackGenerator *g = stil == 0 ? tsYumusak : stil == 1 ? tsHafif : stil == 2 ? tsOrta : stil == 3 ? tsAgir : tsKati;
        [g impactOccurredWithIntensity:(CGFloat)siddet];
        tsIsit();
    });
}

// Ekranın nokta (pt) boyu (2026-12-17, yasin telefonda: "buton büyüklükleri, tab bar butonları, yazı fontu çok küçük").
// Neden: arayüz pt'yi Screen.dpi'dan hesaplıyordu. Unity'nin iOS dpi tablosu yeni iPhone'ları tanımayınca 326 döner
// (Unity forumu "Screen.dpi returning wrong value on latest iPhones": iPhone 15 Plus'ta 460 yerine 326), 3x ekranda her şey
// üçte bir küçük çizilir. UIKit'in kendi nokta boyu kesin: piksel/pt = Screen piksel boyu / bu değer. Unity ana döngüsü iOS'ta
// ana iş parçacığında çalışır, UIScreen buradan doğrudan okunur. Uzun kenar döner (yön fark etmez).
extern "C" float TenisEkranUzunPt(void)
{
    CGSize b = [UIScreen mainScreen].bounds.size;
    return (float)MAX(b.width, b.height);
}

// Telefonun yazı boyu ve Hareketi azalt ayarı (2026-12-26, tasarım bulguları; Birdie BirdieYerel.mm ile aynı tablo). Gövde metni boyu /
// 17 pt (Apple HIG Dynamic Type: xS 14 … xxxL 23, erişilebilirlik 28 … 53). Kaça kadar büyüyeceğine menü karar verir (Menu.OlcekHesapla).
extern "C" float TenisYaziOlcek(void)
{
    NSString *c = [UIApplication sharedApplication].preferredContentSizeCategory;
    if (c == nil) return 1;
    if ([c isEqualToString:UIContentSizeCategoryExtraSmall]) return 14 / 17.0f;
    if ([c isEqualToString:UIContentSizeCategorySmall]) return 15 / 17.0f;
    if ([c isEqualToString:UIContentSizeCategoryMedium]) return 16 / 17.0f;
    if ([c isEqualToString:UIContentSizeCategoryExtraLarge]) return 19 / 17.0f;
    if ([c isEqualToString:UIContentSizeCategoryExtraExtraLarge]) return 21 / 17.0f;
    if ([c isEqualToString:UIContentSizeCategoryExtraExtraExtraLarge]) return 23 / 17.0f;
    if ([c isEqualToString:UIContentSizeCategoryAccessibilityMedium]) return 28 / 17.0f;
    if ([c isEqualToString:UIContentSizeCategoryAccessibilityLarge]) return 33 / 17.0f;
    if ([c isEqualToString:UIContentSizeCategoryAccessibilityExtraLarge]) return 40 / 17.0f;
    if ([c isEqualToString:UIContentSizeCategoryAccessibilityExtraExtraLarge]) return 47 / 17.0f;
    if ([c isEqualToString:UIContentSizeCategoryAccessibilityExtraExtraExtraLarge]) return 53 / 17.0f;
    return 1;
}

extern "C" int TenisHareketAzalt(void)
{
    return UIAccessibilityIsReduceMotionEnabled() ? 1 : 0;
}
