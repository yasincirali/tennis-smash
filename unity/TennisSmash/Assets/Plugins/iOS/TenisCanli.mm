// Canlı maçın taşıyıcısı (2026-12-23, yol haritası madde 18; Game/CanliBag.cs çağırır): GameKit gerçek zamanlı maçı (GKMatch).
// Sunucu, hesap, ücret ya da üçüncü taraf SDK yok; eşleşmeyi ve bağlantıyı Game Center kurar.
//  • Davet: Apple'ın kendi davet ekranı (GKMatchmakerViewController, yalnız davet kipi). Oda: aynı playerGroup'u arayan iki telefon.
//  • Veri: güvenilmez paket. Sıra, tekrar ve onay Core/Canli.cs'te; burası yalnız taşır.
//  • Olaylar ve paketler kuyruğa yazılır, oyun her karede sorar (UnitySendMessage yok: ralli karesinde dizge ayırma olmasın).
// Olay kodları CanliBag.Olay ile aynı sırada: 1 bağlandı, 2 koptu, 3 vazgeçildi, 4 hata, 5 davet kabul edildi, 6 arkadaş geçici düştü.
// Telefonda denenmedi: bulutta Xcode ve ikinci telefon yok.
#import <GameKit/GameKit.h>
#import <UIKit/UIKit.h>

#if __has_feature(objc_arc)
#define TC_TUT(x) (x)
#define TC_BIRAK(x) do { (x) = nil; } while (0)
#else
#define TC_TUT(x) [(x) retain]
#define TC_BIRAK(x) do { [(x) release]; (x) = nil; } while (0)
#endif

enum { TC_BAGLANDI = 1, TC_KOPTU, TC_VAZGECTI, TC_HATA, TC_DAVET, TC_DUSTU };
static const NSUInteger TC_PAKET_SINIR = 256;   // okunmayan paket birikirse en eskisi atılır (Core kaybı zaten onarır)

@class TenisCanliGozcu;
static TenisCanliGozcu *tcGozcu; static NSMutableArray *tcOlay, *tcPaket; static GKMatch *tcMac; static GKInvite *tcDavet;
static int tcIstek; static BOOL tcBagli;   // tcIstek: iptal edilen isteğin geç gelen yanıtı tanınsın

static void tcYaz(int kod) { @synchronized (tcOlay) { [tcOlay addObject:[NSNumber numberWithInt:kod]]; } }
static void tcMacBirak(void)
{
    if (tcMac != nil) { tcMac.delegate = nil; [tcMac disconnect]; TC_BIRAK(tcMac); }
    tcBagli = NO; @synchronized (tcPaket) { [tcPaket removeAllObjects]; }
}
static UIViewController *tcUstEkran(void)
{
    UIWindow *w = nil;
    for (UIScene *s in [UIApplication sharedApplication].connectedScenes)
    {
        if (![s isKindOfClass:[UIWindowScene class]]) continue;
        for (UIWindow *x in ((UIWindowScene *)s).windows) if (x.isKeyWindow) { w = x; break; }
        if (w != nil) break;
    }
    if (w == nil) w = [UIApplication sharedApplication].delegate.window;
    UIViewController *v = w.rootViewController; while (v.presentedViewController != nil) v = v.presentedViewController;
    return v;
}

@interface TenisCanliGozcu : NSObject <GKMatchDelegate, GKLocalPlayerListener, GKMatchmakerViewControllerDelegate>
@end

static void tcMacKur(GKMatch *m)
{
    if (tcMac != m) { tcMacBirak(); tcMac = TC_TUT(m); }
    m.delegate = tcGozcu;
    if (!tcBagli && m.expectedPlayerCount == 0) { tcBagli = YES; tcYaz(TC_BAGLANDI); }   // öbür oyuncu zaten bağlı; değilse didChangeConnectionState
}

@implementation TenisCanliGozcu
- (void)match:(GKMatch *)match didReceiveData:(NSData *)data fromRemotePlayer:(GKPlayer *)player
{
    if (match != tcMac || data == nil) return;
    @synchronized (tcPaket) { if (tcPaket.count >= TC_PAKET_SINIR) [tcPaket removeObjectAtIndex:0]; [tcPaket addObject:data]; }
}
- (void)match:(GKMatch *)match player:(GKPlayer *)player didChangeConnectionState:(GKPlayerConnectionState)state
{
    if (match != tcMac) return;
    if (state == GKPlayerStateConnected) { if (!tcBagli && match.expectedPlayerCount == 0) { tcBagli = YES; tcYaz(TC_BAGLANDI); } }
    else if (state == GKPlayerStateDisconnected) tcYaz(TC_DUSTU);
}
- (void)match:(GKMatch *)match didFailWithError:(NSError *)error { if (match == tcMac) tcYaz(TC_KOPTU); }
// İki kişilik maçta düşen oyuncuyu Game Center yeniden bağlamayı denesin; ne kadar bekleneceğine Core karar verir.
- (BOOL)match:(GKMatch *)match shouldReinviteDisconnectedPlayer:(GKPlayer *)player { return match == tcMac; }

- (void)player:(GKPlayer *)player didAcceptInvite:(GKInvite *)invite { TC_BIRAK(tcDavet); tcDavet = TC_TUT(invite); tcYaz(TC_DAVET); }

- (void)matchmakerViewControllerWasCancelled:(GKMatchmakerViewController *)vc { [vc dismissViewControllerAnimated:YES completion:nil]; tcYaz(TC_VAZGECTI); }
- (void)matchmakerViewController:(GKMatchmakerViewController *)vc didFailWithError:(NSError *)error { [vc dismissViewControllerAnimated:YES completion:nil]; tcYaz(TC_HATA); }
- (void)matchmakerViewController:(GKMatchmakerViewController *)vc didFindMatch:(GKMatch *)match { [vc dismissViewControllerAnimated:YES completion:nil]; tcMacKur(match); }
@end

// Açık davet ekranı varsa kapanır (bu arada başka bir davet kabul edildi ya da oyuncu vazgeçti).
static void tcDavetKapat(void)
{ UIViewController *u = tcUstEkran(); if ([u isKindOfClass:[GKMatchmakerViewController class]]) [u dismissViewControllerAnimated:NO completion:nil]; }

static GKMatchRequest *tcIstekKur(int grup)
{
    GKMatchRequest *r = [[GKMatchRequest alloc] init]; r.minPlayers = 2; r.maxPlayers = 2; r.playerGroup = (NSUInteger)grup;
#if !__has_feature(objc_arc)
    [r autorelease];
#endif
    return r;
}

// Game Center girişinden sonra bir kez: davet kabulü (uygulama kapalıyken kabul edilen dahil) bu gözcüye gelir.
extern "C" void TenisCanliHazirla(void)
{
    if (tcGozcu != nil || ![GKLocalPlayer localPlayer].isAuthenticated) return;
    tcOlay = [[NSMutableArray alloc] init]; tcPaket = [[NSMutableArray alloc] init]; tcGozcu = [[TenisCanliGozcu alloc] init];
    [[GKLocalPlayer localPlayer] registerListener:tcGozcu];
}
// 1: Ekran Süresi çok oyunculu oyunu kapatmış.
extern "C" int TenisCanliKisitli(void) { return [GKLocalPlayer localPlayer].isMultiplayerGamingRestricted ? 1 : 0; }

extern "C" void TenisCanliDavet(int grup)
{
    if (tcGozcu == nil) return; tcIstek++; tcMacBirak(); [[GKMatchmaker sharedMatchmaker] cancel];
    GKMatchmakerViewController *vc = [[GKMatchmakerViewController alloc] initWithMatchRequest:tcIstekKur(grup)];
    UIViewController *ust = tcUstEkran();
    if (vc == nil || ust == nil) { tcYaz(TC_HATA); return; }
    vc.matchmakerDelegate = tcGozcu; vc.matchmakingMode = GKMatchmakingModeInviteOnly;
    [ust presentViewController:vc animated:YES completion:nil];
#if !__has_feature(objc_arc)
    [vc release];
#endif
}

extern "C" void TenisCanliOda(int grup)
{
    if (tcGozcu == nil) return; int no = ++tcIstek; tcMacBirak(); [[GKMatchmaker sharedMatchmaker] cancel];
    [[GKMatchmaker sharedMatchmaker] findMatchForRequest:tcIstekKur(grup) withCompletionHandler:^(GKMatch *m, NSError *e)
    {
        dispatch_async(dispatch_get_main_queue(), ^{
            if (no != tcIstek) { if (m != nil) [m disconnect]; return; }   // bu arada vazgeçildi
            if (m == nil || e != nil) { tcYaz(TC_HATA); return; }
            tcMacKur(m); [[GKMatchmaker sharedMatchmaker] finishMatchmakingForMatch:m];
        });
    }];
}

// Kabul edilen davet: maç, oyun hazır olunca kurulur (süren maçın üstüne kendiliğinden açılmasın).
extern "C" void TenisCanliDavetKabul(void)
{
    if (tcGozcu == nil || tcDavet == nil) { if (tcOlay != nil) tcYaz(TC_HATA); return; }
    int no = ++tcIstek; tcDavetKapat(); tcMacBirak();
    [[GKMatchmaker sharedMatchmaker] matchForInvite:tcDavet completionHandler:^(GKMatch *m, NSError *e)
    {
        dispatch_async(dispatch_get_main_queue(), ^{
            if (no != tcIstek) { if (m != nil) [m disconnect]; return; }
            if (m == nil || e != nil) { tcYaz(TC_HATA); return; }
            tcMacKur(m);
        });
    }];
    TC_BIRAK(tcDavet);
}

// Aramayı bırak ve bağlantıyı kapat.
extern "C" void TenisCanliKes(void)
{
    if (tcGozcu == nil) return; tcIstek++; tcDavetKapat(); [[GKMatchmaker sharedMatchmaker] cancel]; tcMacBirak();
}

extern "C" void TenisCanliGonder(const unsigned char *d, int n)
{
    if (tcMac == nil || !tcBagli || d == NULL || n <= 0) return;
    [tcMac sendDataToAllPlayers:[NSData dataWithBytes:d length:(NSUInteger)n] withDataMode:GKMatchSendDataUnreliable error:nil];
}

// Sıradaki paket buf'a; boyunu döndürür, yoksa 0. Sığmayan paket atılır.
extern "C" int TenisCanliAl(unsigned char *buf, int kap)
{
    if (tcPaket == nil || buf == NULL) return 0; int n = 0;
    @synchronized (tcPaket)
    {
        while (n == 0 && tcPaket.count > 0)
        {
            NSData *d = [tcPaket objectAtIndex:0];
            if (d.length > 0 && d.length <= (NSUInteger)kap) { n = (int)d.length; memcpy(buf, d.bytes, d.length); }
            [tcPaket removeObjectAtIndex:0];
        }
    }
    return n;
}

extern "C" int TenisCanliOlay(void)
{
    if (tcOlay == nil) return 0; int k = 0;
    @synchronized (tcOlay) { if (tcOlay.count > 0) { k = [[tcOlay objectAtIndex:0] intValue]; [tcOlay removeObjectAtIndex:0]; } }
    return k;
}
