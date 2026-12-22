// Metin paylaşımı (2026-12-22, arkadaş kodu; Game/ArkadasKayit.cs): iOS paylaşım sayfası, tek metin. Hesap, izin ya da üçüncü taraf
// SDK yok; oyuncu sayfada kişiyi kendisi seçer, seçmezse hiçbir yere gitmez. Telefonda denenmedi (bulutta Xcode yok).
#import <UIKit/UIKit.h>

static UIViewController *tpUstEkran(void)
{
    UIWindow *w = nil;
    for (UIScene *s in [UIApplication sharedApplication].connectedScenes)
    {
        if (![s isKindOfClass:[UIWindowScene class]]) continue;
        for (UIWindow *x in ((UIWindowScene *)s).windows) if (x.isKeyWindow) { w = x; break; }
        if (w != nil) break;
    }
    if (w == nil) w = [UIApplication sharedApplication].delegate.window;
    UIViewController *v = w.rootViewController;
    while (v.presentedViewController != nil) v = v.presentedViewController;
    return v;
}

extern "C" void TenisMetinPaylas(const char *metin)
{
    if (metin == NULL) return;
    NSString *s = [NSString stringWithUTF8String:metin]; if (s == nil) return;
    dispatch_async(dispatch_get_main_queue(), ^{
        UIViewController *ust = tpUstEkran(); if (ust == nil) return;
        UIActivityViewController *p = [[UIActivityViewController alloc] initWithActivityItems:@[s] applicationActivities:nil];
        // iPad: açılır pencere ekranın ortasından (kaynak görünüm şart, yoksa çöker; TenisKlip.mm ile aynı).
        UIPopoverPresentationController *pp = p.popoverPresentationController;
        if (pp != nil) { pp.sourceView = ust.view; pp.sourceRect = CGRectMake(CGRectGetMidX(ust.view.bounds), CGRectGetMidY(ust.view.bounds), 1, 1); pp.permittedArrowDirections = 0; }
        [ust presentViewController:p animated:YES completion:nil];
    });
}
