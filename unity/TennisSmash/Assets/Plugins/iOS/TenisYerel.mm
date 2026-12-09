// Tennis Smash yerel iOS köprüsü (2026-12-09, Birdie Smash BirdieYerel.mm titreşim kısmından uyarlandı).
// Titreşim: oyun bir darbe türü gönderir (0 hafif, 1 orta, 2 güçlü, 3 başarı, 4 hata); UIKit üreteçlerine çevrilir.
// Core Haptics yok (Birdie 7 Kas kararı): tek UIKit çağrısı yeter, sistemin "Sistem Dokunuşları" ayarına kendiliğinden uyar.
// Üreteçler bir kez ayrılır ve hiç bırakılmaz. prepare Taptic motorunu birkaç saniye hazır tutar; hazır değilken ilk darbe
// bir kare geç gelebiliyor (Birdie 2026-11-05 ölçümü), ralli vuruşları birkaç saniye arayla geldiği için her darbeden sonra yeniden.
#import <UIKit/UIKit.h>

static UIImpactFeedbackGenerator *tsAgir = nil, *tsOrta = nil, *tsHafif = nil;
static UINotificationFeedbackGenerator *tsBildirim = nil;

static void tsIsit(void) { [tsAgir prepare]; [tsOrta prepare]; [tsHafif prepare]; [tsBildirim prepare]; }

static void tsHazirla(void)
{
    if (tsAgir != nil) return;
    tsAgir = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleHeavy];
    tsOrta = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleMedium];
    tsHafif = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight];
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
