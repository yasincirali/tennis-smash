// Sayı klibi videosu (2026-12-19, Game/KlipKayit.cs): yalnız Apple çerçeveleri (AVFoundation, UIKit). Üçüncü taraf SDK, hesap
// ya da ekran kaydı izni yok. Oyun en iyi sayıyı yeniden oynatırken her 1/30 sn'lik kareyi BGRA olarak verir (Unity okuma
// düzeni: alttaki satır önce; burada ters çevrilir), dinleyicinin karışımını PCM float olarak verir. AVAssetWriter H.264 +
// AAC .mp4 yazar; bitince iOS paylaşım sayfası (UIActivityViewController) açılır. Oyuncu paylaşmazsa hiçbir yere gitmez.
// Neden ReplayKit değil: her kayıtta sistem izni sorar, HUD ve düğmeler de videoya girer, kaydı oyunun kendisi yeniden
// oynatırken almak gerekir (maç sırasında kayıt maçı yavaşlatmasın). Durum C#'ta her kare okunur (UnitySendMessage yok).
// Bellek: ARC açık ya da kapalı derlenmeye uygun yazıldı (retain/release yok; statiklere yalnız alloc/init ile sahip olunan
// nesneler konur). Telefonda denenmedi (2026-12-19): bulutta Xcode yok; ilk TestFlight derlemesi bu dosyanın derleme sınavıdır.
#import <AVFoundation/AVFoundation.h>
#import <UIKit/UIKit.h>

// 0 boş, 1 kayıt, 2 bitiriliyor, 3 paylaşım sayfası açık, 4 bitti (sayfa kapandı), -1 hata
static volatile int tkDurum = 0;
static AVAssetWriter *tkYazici = nil;
static AVAssetWriterInput *tkVideo = nil, *tkSes = nil;
static AVAssetWriterInputPixelBufferAdaptor *tkAdaptor = nil;
static dispatch_queue_t tkKuyruk = NULL;
static CMAudioFormatDescriptionRef tkSesBicim = NULL;
static NSURL *tkUrl = nil;
static int tkW = 0, tkH = 0, tkKanal = 0, tkOrnek = 0;
static int64_t tkSesN = 0;
static double tkSonT = -1.0;

static UIViewController *tkUstEkran(void)
{
    UIWindow *w = nil;
    if (@available(iOS 13.0, *))
    {
        for (UIScene *s in [UIApplication sharedApplication].connectedScenes)
        {
            if (![s isKindOfClass:[UIWindowScene class]]) continue;
            for (UIWindow *x in ((UIWindowScene *)s).windows) if (x.isKeyWindow) { w = x; break; }
            if (w != nil) break;
        }
    }
    if (w == nil) w = [UIApplication sharedApplication].delegate.window;
    UIViewController *v = w.rootViewController;
    while (v.presentedViewController != nil) v = v.presentedViewController;
    return v;
}

static void tkTemizle(void)
{
    tkVideo = nil; tkSes = nil; tkAdaptor = nil; tkYazici = nil;
    if (tkSesBicim != NULL) { CFRelease(tkSesBicim); tkSesBicim = NULL; }
}

extern "C" int TenisKlipBasla(int w, int h, int ornek, int kanal)
{
    if (tkDurum == 1 || tkDurum == 2 || tkDurum == 3) return 0;
    if (tkKuyruk == NULL) tkKuyruk = dispatch_queue_create("tennis.klip", DISPATCH_QUEUE_SERIAL);
    tkTemizle();
    tkW = w & ~1; tkH = h & ~1; tkOrnek = ornek; tkKanal = (kanal == 1 || kanal == 2) ? kanal : 0; tkSesN = 0; tkSonT = -1.0;
    if (tkW < 64 || tkH < 64) { tkDurum = -1; return 0; }
    NSString *yol = [NSTemporaryDirectory() stringByAppendingPathComponent:@"TennisSmash.mp4"];
    [[NSFileManager defaultManager] removeItemAtPath:yol error:nil];
    tkUrl = [[NSURL alloc] initFileURLWithPath:yol];
    NSError *hata = nil;
    tkYazici = [[AVAssetWriter alloc] initWithURL:tkUrl fileType:AVFileTypeMPEG4 error:&hata];
    if (tkYazici == nil) { tkDurum = -1; return 0; }
    NSDictionary *sikistirma = @{ AVVideoAverageBitRateKey: @(6000000), AVVideoMaxKeyFrameIntervalKey: @(30),
                                  AVVideoProfileLevelKey: AVVideoProfileLevelH264HighAutoLevel };
    NSDictionary *vAyar = @{ AVVideoCodecKey: AVVideoCodecTypeH264, AVVideoWidthKey: @(tkW), AVVideoHeightKey: @(tkH),
                             AVVideoCompressionPropertiesKey: sikistirma };
    tkVideo = [[AVAssetWriterInput alloc] initWithMediaType:AVMediaTypeVideo outputSettings:vAyar];
    tkVideo.expectsMediaDataInRealTime = YES;
    NSDictionary *pb = @{ (NSString *)kCVPixelBufferPixelFormatTypeKey: @(kCVPixelFormatType_32BGRA),
                          (NSString *)kCVPixelBufferWidthKey: @(tkW), (NSString *)kCVPixelBufferHeightKey: @(tkH) };
    tkAdaptor = [[AVAssetWriterInputPixelBufferAdaptor alloc] initWithAssetWriterInput:tkVideo sourcePixelBufferAttributes:pb];
    if (![tkYazici canAddInput:tkVideo]) { tkTemizle(); tkDurum = -1; return 0; }
    [tkYazici addInput:tkVideo];
    if (tkKanal > 0 && tkOrnek > 0)
    {
        NSDictionary *sAyar = @{ AVFormatIDKey: @(kAudioFormatMPEG4AAC), AVSampleRateKey: @(tkOrnek),
                                 AVNumberOfChannelsKey: @(tkKanal), AVEncoderBitRateKey: @(128000) };
        tkSes = [[AVAssetWriterInput alloc] initWithMediaType:AVMediaTypeAudio outputSettings:sAyar];
        tkSes.expectsMediaDataInRealTime = YES;
        AudioStreamBasicDescription a = {0};
        a.mSampleRate = tkOrnek; a.mFormatID = kAudioFormatLinearPCM; a.mFormatFlags = kAudioFormatFlagIsFloat | kAudioFormatFlagIsPacked;
        a.mChannelsPerFrame = tkKanal; a.mBitsPerChannel = 32; a.mBytesPerFrame = 4 * tkKanal; a.mFramesPerPacket = 1; a.mBytesPerPacket = 4 * tkKanal;
        if (CMAudioFormatDescriptionCreate(kCFAllocatorDefault, &a, 0, NULL, 0, NULL, NULL, &tkSesBicim) != noErr || ![tkYazici canAddInput:tkSes]) { tkSes = nil; tkKanal = 0; }
        else [tkYazici addInput:tkSes];
    }
    if (![tkYazici startWriting]) { tkTemizle(); tkDurum = -1; return 0; }
    [tkYazici startSessionAtSourceTime:kCMTimeZero];
    tkDurum = 1;
    return 1;
}

// Bir video karesi: BGRA, w*h*4 bayt, alt satır önce (Unity okuma düzeni). t: klip içindeki saniye (artan).
extern "C" void TenisKlipKare(const unsigned char *bgra, int uzunluk, double t)
{
    if (tkDurum != 1 || bgra == NULL || uzunluk < tkW * tkH * 4) return;
    dispatch_sync(tkKuyruk, ^{
        if (tkDurum != 1 || !tkVideo.readyForMoreMediaData || t <= tkSonT) return;
        CVPixelBufferPoolRef havuz = tkAdaptor.pixelBufferPool; if (havuz == NULL) return;
        CVPixelBufferRef px = NULL;
        if (CVPixelBufferPoolCreatePixelBuffer(kCFAllocatorDefault, havuz, &px) != kCVReturnSuccess || px == NULL) return;
        CVPixelBufferLockBaseAddress(px, 0);
        unsigned char *hedef = (unsigned char *)CVPixelBufferGetBaseAddress(px); size_t satir = CVPixelBufferGetBytesPerRow(px);
        size_t kaynakSatir = (size_t)tkW * 4;
        for (int y = 0; y < tkH; y++) memcpy(hedef + (size_t)y * satir, bgra + (size_t)(tkH - 1 - y) * kaynakSatir, kaynakSatir);
        CVPixelBufferUnlockBaseAddress(px, 0);
        if ([tkAdaptor appendPixelBuffer:px withPresentationTime:CMTimeMakeWithSeconds(t, 600)]) tkSonT = t;
        CVPixelBufferRelease(px);
    });
}

// Dinleyicinin karışımı (ses iş parçacığından): n float, kanal sayısı ch, iç içe.
extern "C" void TenisKlipSes(const float *pcm, int n, int ch)
{
    if (tkDurum != 1 || tkSes == nil || pcm == NULL || n <= 0 || ch != tkKanal) return;
    NSData *veri = [NSData dataWithBytes:pcm length:(NSUInteger)n * sizeof(float)];
    dispatch_async(tkKuyruk, ^{
        if (tkDurum != 1 || tkSes == nil) return;
        int kare = (int)(veri.length / (sizeof(float) * tkKanal)); if (kare <= 0) return;
        int64_t bas = tkSesN; tkSesN += kare;
        if (!tkSes.readyForMoreMediaData) return;
        CMBlockBufferRef blok = NULL;
        if (CMBlockBufferCreateWithMemoryBlock(kCFAllocatorDefault, NULL, veri.length, kCFAllocatorDefault, NULL, 0, veri.length, 0, &blok) != kCMBlockBufferNoErr) return;
        CMBlockBufferReplaceDataBytes(veri.bytes, blok, 0, veri.length);
        CMSampleBufferRef ornek = NULL;
        if (CMAudioSampleBufferCreateReadyWithPacketDescriptions(kCFAllocatorDefault, blok, tkSesBicim, kare, CMTimeMake(bas, tkOrnek), NULL, &ornek) == noErr && ornek != NULL)
        { [tkSes appendSampleBuffer:ornek]; CFRelease(ornek); }
        CFRelease(blok);
    });
}

static void tkPaylas(void)
{
    UIViewController *ust = tkUstEkran();
    if (ust == nil || tkUrl == nil) { tkDurum = -1; return; }
    UIActivityViewController *p = [[UIActivityViewController alloc] initWithActivityItems:@[tkUrl] applicationActivities:nil];
    p.completionWithItemsHandler = ^(UIActivityType tur, BOOL tamam, NSArray *donen, NSError *hata) { tkDurum = 4; };
    // iPad: paylaşım sayfası açılır pencere olarak ekranın ortasından açılır (kaynak görünüm şart, yoksa çöker).
    UIPopoverPresentationController *pp = p.popoverPresentationController;
    if (pp != nil) { pp.sourceView = ust.view; pp.sourceRect = CGRectMake(CGRectGetMidX(ust.view.bounds), CGRectGetMidY(ust.view.bounds), 1, 1); pp.permittedArrowDirections = 0; }
    tkDurum = 3;
    [ust presentViewController:p animated:YES completion:nil];
}

extern "C" void TenisKlipBitir(void)
{
    if (tkDurum != 1) return;
    tkDurum = 2;
    dispatch_async(tkKuyruk, ^{
        if (tkSonT < 0.0) { [tkYazici cancelWriting]; tkTemizle(); tkDurum = -1; return; }
        [tkVideo markAsFinished]; if (tkSes != nil) [tkSes markAsFinished];
        [tkYazici endSessionAtSourceTime:CMTimeMakeWithSeconds(tkSonT + 1.0 / 30.0, 600)];
        [tkYazici finishWritingWithCompletionHandler:^{
            BOOL ok = tkYazici.status == AVAssetWriterStatusCompleted;
            dispatch_async(dispatch_get_main_queue(), ^{ tkTemizle(); if (ok) tkPaylas(); else tkDurum = -1; });
        }];
    });
}

extern "C" void TenisKlipIptal(void)
{
    if (tkDurum != 1 && tkDurum != 2) return;
    tkDurum = 0;
    dispatch_async(tkKuyruk, ^{ if (tkYazici != nil && tkYazici.status == AVAssetWriterStatusWriting) [tkYazici cancelWriting]; tkTemizle(); });
}

extern "C" int TenisKlipDurum(void) { return tkDurum; }
