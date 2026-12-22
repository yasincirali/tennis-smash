// App Store satın alma köprüsü (2026-12-22, yol haritası madde 15; Game/Magaza.cs, Core/Paket.cs). Yalnız Apple'ın StoreKit
// çerçevesi: üçüncü taraf SDK, hesap ya da sunucu yok. StoreKit'in Objective-C arayüzü (SKPaymentQueue) kullanılır, çünkü
// StoreKit 2 yalnız Swift'tir ve Unity projesine Swift hedefi eklemek gerekir; bu arayüz iOS 18'de "eskimiş" uyarısı verir, çalışır.
// Unity'ye haber yöntemi: olaylar bir kuyruğa satır olarak yazılır, C# maç yokken okur (UnitySendMessage yok, rallide iş yok).
// Alanlar sekmeyle ayrılır; biçimleri Game/Magaza.cs Isle notunda. İşlem, C# kaydı diske yazıp TenisMagazaBitir çağırana kadar
// kapatılmaz: uygulama arada kapanırsa App Store aynı işlemi sonraki açılışta yeniden verir.
// Bellek: ARC açık ya da kapalı derlenmeye uygun (statiklere yalnız alloc/init ile sahip olunan nesneler konur; TenisKlip.mm ile
// aynı kural). Telefonda ve Xcode'da denenmedi (2026-12-22): ilk TestFlight derlemesi bu dosyanın derleme sınavıdır.
#import <Foundation/Foundation.h>
#import <StoreKit/StoreKit.h>

#pragma clang diagnostic push
#pragma clang diagnostic ignored "-Wdeprecated-declarations"

@interface TenisMagazaGozcu : NSObject <SKProductsRequestDelegate, SKPaymentTransactionObserver>
@end

static TenisMagazaGozcu *tmGozcu = nil;
static NSMutableArray *tmOlay = nil;            // NSString satırları
static NSMutableDictionary *tmUrun = nil;       // kimlik → SKProduct
static NSMutableDictionary *tmIslem = nil;      // işlem kimliği → SKPaymentTransaction (kapatılmayı bekleyen)
static SKProductsRequest *tmIstek = nil;
static int tmGeriAdet = 0;

static void tmYaz(NSString *s) { @synchronized (tmOlay) { [tmOlay addObject:s]; } }

static NSString *tmFiyat(SKProduct *p)
{
    NSNumberFormatter *f = [[NSNumberFormatter alloc] init];
    [f setNumberStyle:NSNumberFormatterCurrencyStyle]; [f setLocale:p.priceLocale];
    NSString *s = [f stringFromNumber:p.price];
#if !__has_feature(objc_arc)
    [f release];
#endif
    return s;
}

@implementation TenisMagazaGozcu
- (void)productsRequest:(SKProductsRequest *)request didReceiveResponse:(SKProductsResponse *)response
{
    for (SKProduct *p in response.products)
    {
        NSString *f = tmFiyat(p); if (f == nil || p.productIdentifier == nil) continue;
        @synchronized (tmOlay) { [tmUrun setObject:p forKey:p.productIdentifier]; }
        tmYaz([NSString stringWithFormat:@"urun\t%@\t%@", p.productIdentifier, f]);
    }
}
- (void)request:(SKRequest *)request didFailWithError:(NSError *)error { NSLog(@"Tennis Smash magaza: urun listesi gelmedi (%@)", error.localizedDescription); }

- (void)paymentQueue:(SKPaymentQueue *)queue updatedTransactions:(NSArray<SKPaymentTransaction *> *)transactions
{
    for (SKPaymentTransaction *t in transactions)
    {
        NSString *u = t.payment.productIdentifier;
        switch (t.transactionState)
        {
            case SKPaymentTransactionStatePurchased:
            case SKPaymentTransactionStateRestored:
            {
                BOOL geri = t.transactionState == SKPaymentTransactionStateRestored; NSString *k = t.transactionIdentifier;
                if (k == nil) { [queue finishTransaction:t]; break; }
                if (geri) tmGeriAdet++;
                @synchronized (tmOlay) { [tmIslem setObject:t forKey:k]; }
                tmYaz([NSString stringWithFormat:@"tamam\t%@\t%@\t%d", u, k, geri ? 1 : 0]);
                break;
            }
            case SKPaymentTransactionStateFailed:
            {
                BOOL iptal = [t.error.domain isEqualToString:SKErrorDomain] && t.error.code == SKErrorPaymentCancelled;
                tmYaz([NSString stringWithFormat:@"%@\t%@", iptal ? @"iptal" : @"hata", u]);
                [queue finishTransaction:t];
                break;
            }
            case SKPaymentTransactionStateDeferred: tmYaz([NSString stringWithFormat:@"bekliyor\t%@", u]); break;   // aile onayı
            default: break;
        }
    }
}
- (void)paymentQueueRestoreCompletedTransactionsFinished:(SKPaymentQueue *)queue { tmYaz([NSString stringWithFormat:@"geritamam\t%d", tmGeriAdet]); tmGeriAdet = 0; }
- (void)paymentQueue:(SKPaymentQueue *)queue restoreCompletedTransactionsFailedWithError:(NSError *)error { tmGeriAdet = 0; tmYaz(@"gerihata"); }
@end

extern "C" void TenisMagazaBasla(const char *urunler)
{
    if (tmGozcu != nil || urunler == NULL) return;
    tmOlay = [[NSMutableArray alloc] init]; tmUrun = [[NSMutableDictionary alloc] init]; tmIslem = [[NSMutableDictionary alloc] init];
    tmGozcu = [[TenisMagazaGozcu alloc] init];
    [[SKPaymentQueue defaultQueue] addTransactionObserver:tmGozcu];
    NSSet *s = [NSSet setWithArray:[[NSString stringWithUTF8String:urunler] componentsSeparatedByString:@","]];
    tmIstek = [[SKProductsRequest alloc] initWithProductIdentifiers:s]; tmIstek.delegate = tmGozcu; [tmIstek start];
}

// 1: istek mağazaya gitti. 0: ürün yok ya da bu telefonda satın alma kapalı (Ekran Süresi kısıtı).
extern "C" int TenisMagazaAl(const char *urun)
{
    if (tmGozcu == nil || urun == NULL || ![SKPaymentQueue canMakePayments]) return 0;
    SKProduct *p = nil; @synchronized (tmOlay) { p = [tmUrun objectForKey:[NSString stringWithUTF8String:urun]]; }
    if (p == nil) return 0;
    [[SKPaymentQueue defaultQueue] addPayment:[SKPayment paymentWithProduct:p]]; return 1;
}

extern "C" void TenisMagazaGeriYukle(void) { if (tmGozcu == nil) return; tmGeriAdet = 0; [[SKPaymentQueue defaultQueue] restoreCompletedTransactions]; }

extern "C" void TenisMagazaBitir(const char *kimlik)
{
    if (tmGozcu == nil || kimlik == NULL) return;
    NSString *k = [NSString stringWithUTF8String:kimlik]; SKPaymentTransaction *t = nil;
    @synchronized (tmOlay)
    {
        t = [tmIslem objectForKey:k];
#if !__has_feature(objc_arc)
        [[t retain] autorelease];
#endif
        [tmIslem removeObjectForKey:k];
    }
    if (t != nil) [[SKPaymentQueue defaultQueue] finishTransaction:t];
}

// Sıradaki olay ya da NULL. Unity dönen char*'ı kendi free ile bırakır: malloc'la kopyalanır (TenisBulut.mm ile aynı).
extern "C" char *TenisMagazaOlay(void)
{
    if (tmOlay == nil) return NULL; char *k = NULL;
    @synchronized (tmOlay)
    {
        if (tmOlay.count == 0) return NULL;
        const char *u = [[tmOlay objectAtIndex:0] UTF8String];
        if (u != NULL) { size_t n = strlen(u) + 1; k = (char *)malloc(n); if (k != NULL) memcpy(k, u, n); }
        [tmOlay removeObjectAtIndex:0];
    }
    return k;
}

#pragma clang diagnostic pop
