// Tennis Smash iCloud köprüsü (2026-12-20, yol haritası madde 9 "iCloud kaydı"; Game/BulutKopru.cs, Core/Bulut.cs).
// iCloud anahtar-değer deposu (NSUbiquitousKeyValueStore): kayıt birkaç KB, depo sınırı 1 MB; CloudKit ya da belge kabı
// gerekmez. Yetki: com.apple.developer.ubiquity-kvstore-identifier (ios/fastlane/Fastfile, yalnız imza profili taşıyorsa).
// Yetki yoksa synchronize NO döner (Apple belgesi: "returns NO if an app was not built with the proper entitlement
// requests"); o zaman TenisBulutBasla 0 döner ve oyun buluta hiç yazmaz, yerel kayıtla çalışır.
// Başka bir cihaz yazınca (ya da yeni kurulumda ilk eşitleme gelince) sistem bildirim gönderir; burada yalnız bayrak kalkar,
// birleştirme Unity tarafında maç dışındayken yapılır (ralli karesinde iş yok).
#import <Foundation/Foundation.h>

static volatile int tbDegisti = 0;
static id tbGozcu = nil;

extern "C" int TenisBulutBasla(void)
{
    NSUbiquitousKeyValueStore *s = [NSUbiquitousKeyValueStore defaultStore];
    if (tbGozcu == nil)
    {
        tbGozcu = [[NSNotificationCenter defaultCenter] addObserverForName:NSUbiquitousKeyValueStoreDidChangeExternallyNotification
                                                                    object:s queue:[NSOperationQueue mainQueue]
                                                                usingBlock:^(NSNotification *n) { tbDegisti = 1; }];
#if !__has_feature(objc_arc)
        [tbGozcu retain];
#endif
    }
    return [s synchronize] ? 1 : 0;
}

// Unity dönen char*'ı kendi free ile bırakır: malloc'la kopyalanır. Değer yoksa NULL (C# tarafında null).
extern "C" char *TenisBulutOku(const char *anahtar)
{
    if (anahtar == NULL) return NULL;
    NSString *v = [[NSUbiquitousKeyValueStore defaultStore] stringForKey:[NSString stringWithUTF8String:anahtar]];
    if (v == nil) return NULL;
    const char *u = [v UTF8String]; if (u == NULL) return NULL;
    size_t n = strlen(u) + 1; char *k = (char *)malloc(n); if (k != NULL) memcpy(k, u, n);
    return k;
}

extern "C" void TenisBulutYaz(const char *anahtar, const char *deger)
{
    if (anahtar == NULL || deger == NULL) return;
    NSUbiquitousKeyValueStore *s = [NSUbiquitousKeyValueStore defaultStore];
    [s setString:[NSString stringWithUTF8String:deger] forKey:[NSString stringWithUTF8String:anahtar]];
    [s synchronize];
}

// Bildirim geldiyse 1 döner ve bayrağı indirir.
extern "C" int TenisBulutDegisti(void) { int d = tbDegisti; tbDegisti = 0; return d; }
