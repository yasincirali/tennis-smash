// CI derleme yöntemleri (Birdie Smash Editor/CiBuild.cs ~1–215'ten uyarlandı, 2026-12-08). game-ci/unity-builder
// `buildMethod` ile çağırır: iOS() Xcode projesi üretir (imza/yükleme fastlane'de, burada değil), Linux() ekran görüntüsü
// hattı için Mono oyuncusu. Neden ayarlar kodda: ProjectSettings.asset depoda yok (Unity ilk açılışta üretir); elle yazılmış
// asset sürümle uyuşmazsa sessizce bozulur. Build anında PlayerSettings koddan yazılır, CI kopyası ile Editor aynı sonucu verir.
// Bilinçli olarak YOK (graybox): reklam (AdMob), UGS, satın alma (IAP), Game Center, ATT metni,
// yerelleştirme tabloları. Hepsi ad/bundle/mağaza kararından sonra (aşağıdaki TODO'lar Birdie satırlarını gösterir).
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TennisSmash.EditorTools
{
    public static class CiBuild
    {
        // ======================= MARKA / MAĞAZA DEĞERLERİ (tek yer) =======================
        // Ad, bundle id ve mağaza kaydı yasin'in kararı (CLAUDE.md). "Tennis Smash" çalışma adıdır; bundle yer tutucudur,
        // gerçek değer belirlenince yalnız burası değişir (DemoKurulum da buradan okur).
        public const string UrunAdi = "Tennis Smash";
        public const string Sirket = "Tennis Smash";
        public const string Bundle = "com.example.tennissmash";   // TODO(yasin): gerçek bundle id
        const string IosMinSurum = "15.0";                         // Birdie ile aynı alt sınır (App Store Nisan 2027 kuralı)
        // Simge (2026-12-08, yasin'in gönderdiği "Topspin": lacivert zemin, top, turuncu yay; 1024, alfa yok).
        public const string Icon = "Assets/TennisSmash/Icon/AppIcon.png";
        // Açılış perdesinin gök rengi (#122244, Game/Acilis.cs): sistem açılışından perdeye renk sıçraması olmaz (HIG).
        static readonly Color AcilisRengi = new Color(0x12 / 255f, 0x22 / 255f, 0x44 / 255f);
        // ==================================================================================

        public static void iOS()
        {
            string path = Arg("-customBuildPath") ?? "build/iOS/iOS";
            try
            {
                DemoKurulum.Kur();   // sahne + build listesi + shader/girdi/panel ayarları (CI kopyası taze)
                Ayarla(Arg("-buildVersion"));
                var opt = new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                    locationPathName = path, target = BuildTarget.iOS, targetGroup = BuildTargetGroup.iOS, options = BuildOptions.None
                };
                if (opt.scenes.Length == 0) throw new Exception("Build listesinde sahne yok (DemoKurulum.Kur)");
                var rep = BuildPipeline.BuildPlayer(opt);
                if (rep.summary.result != BuildResult.Succeeded) throw new Exception("BuildPlayer: " + rep.summary.result + ", hata " + rep.summary.totalErrors);
                PlistSifreleme(Path.Combine(path, "Info.plist"));
                // TODO: ProMotion (Birdie CiBuild PlistProMotion), oyun modu (PlistOyunModu), yerelleştirme (IosYerellestirme),
                // IL2CPP çökme yeniden denemesi (Birdie CiBuild ~23–31, ~59–66) gerekirse buraya.
                Debug.Log(UrunAdi + " iOS Xcode projesi: " + path);
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogError(UrunAdi + " iOS build kırıldı: " + e); EditorApplication.Exit(1); }
        }

        // Ekran görüntüsü / duman testi oyuncusu (Birdie unity-ekran.yml yolu): Mono, pencereli, arka planda koşar. Mağazaya gitmez.
        public static void Linux()
        {
            try
            {
                string path = Arg("-customBuildPath") ?? "build/StandaloneLinux64/TennisSmash";
                DemoKurulum.Kur();
                PlayerSettings.productName = UrunAdi; PlayerSettings.companyName = Sirket;
#pragma warning disable 618
                PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.Mono2x);
#pragma warning restore 618
                PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.resizableWindow = true;
                PlayerSettings.runInBackground = true;   // xvfb'de odak gelmez; yoksa oyuncu ilk karede durur (Birdie notu)
                PlayerSettings.defaultScreenWidth = 590; PlayerSettings.defaultScreenHeight = 1278;   // ~9:19.5
                var opt = new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                    locationPathName = path, target = BuildTarget.StandaloneLinux64, targetGroup = BuildTargetGroup.Standalone, options = BuildOptions.None
                };
                var rep = BuildPipeline.BuildPlayer(opt);
                if (rep.summary.result != BuildResult.Succeeded) throw new Exception("BuildPlayer: " + rep.summary.result + ", hata " + rep.summary.totalErrors);
                Debug.Log(UrunAdi + " Linux oyuncusu: " + path);
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogError(UrunAdi + " Linux build kırıldı: " + e); EditorApplication.Exit(1); }
        }

#pragma warning disable 618   // BuildTargetGroup imzaları Unity 6'da eski sayılır (uyarı); 2021+ derler
        static void Ayarla(string surum)
        {
            PlayerSettings.productName = UrunAdi; PlayerSettings.companyName = Sirket;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, Bundle);
            // Sürüm adı/build numarası fastlane'de Info.plist'e yeniden yazılır; buradaki yalnız yerel Editor build'i için.
            if (!string.IsNullOrEmpty(surum) && surum != "none") PlayerSettings.bundleVersion = surum;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.iOS, ScriptingImplementation.IL2CPP);   // iOS'ta zorunlu
            // Master C++ yapılandırması (Birdie 2026-11-11): Core simülasyonu (Court.Simulate/Aim her vuruşta) hızlanır.
            PlayerSettings.SetIl2CppCompilerConfiguration(BuildTargetGroup.iOS, Il2CppCompilerConfiguration.Master);
            // Kod küçültme Low + motor budama (Birdie 2026-11-29). Yansımayla çağrılan paket yok (IAP/AdMob/UGS yok), link.xml gerekmiyor.
            PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.iOS, ManagedStrippingLevel.Low);
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true; PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false; PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.iOS.targetOSVersionString = IosMinSurum;
            PlayerSettings.iOS.requiresFullScreen = true;   // iPad'de dikey kilit için şart (çoklu pencere tüm yönleri ister)
            PlayerSettings.accelerometerFrequency = 0;      // eğim okunmuyor; sensör ve pil boşa gitmesin
            PlayerSettings.gcIncremental = true;            // tek toplama birkaç kareyi yutmasın (vuruş penceresi kaçmasın)
            PlayerSettings.enableCrashReportAPI = true;
            // Evrensel ikili: Kadraj iPad 3:4'ü de çözüyor (Game/Kadraj.cs). Aile sonradan kaldırılamaz; mağaza kararı yasin'de.
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
            PlayerSettings.iOS.appleEnableAutomaticSigning = false;   // imza fastlane match'ten
            PlayerSettings.statusBarHidden = true;
            PlayerSettings.muteOtherAudioSources = false;   // oyuncunun kendi müziği susmasın
            PlayerSettings.SplashScreen.show = false; PlayerSettings.SplashScreen.showUnityLogo = false; PlayerSettings.SplashScreen.backgroundColor = AcilisRengi;
            // Unknown grubu = "Default Icon": Unity tüm iOS boylarını bu 1024'lükten üretir (Birdie ~207–214).
            var ikon = AssetDatabase.LoadAssetAtPath<Texture2D>(Icon);
            if (ikon != null) PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { ikon });
            else Debug.LogWarning("Tennis Smash: ikon yok (" + Icon + ")");
            // TODO: iOS sistem açılış ekranı (LaunchScreen) rengi (Birdie CiBuild IosAcilisRengi ~230–240) TestFlight hattıyla birlikte.
            // TODO: ATT / izin metinleri yalnız reklam ya da izleme gelirse (Birdie PlistReklam).
        }
#pragma warning restore 618

        // Plist metin olarak düzenlenir: UnityEditor.iOS.Xcode yalnız iOS modülü kuruluyken derlenir (Birdie notu).
        // ITSAppUsesNonExemptEncryption=false: yoksa build App Store Connect'te "Missing Compliance"ta bekler.
        static void PlistSifreleme(string plist)
        {
            if (!File.Exists(plist)) { Debug.LogWarning("Info.plist yok: " + plist); return; }
            var t = File.ReadAllText(plist);
            if (t.Contains("ITSAppUsesNonExemptEncryption")) return;
            int i = t.LastIndexOf("</dict>", StringComparison.Ordinal);
            if (i < 0) return;
            File.WriteAllText(plist, t.Substring(0, i) + "\t<key>ITSAppUsesNonExemptEncryption</key>\n\t<false/>\n" + t.Substring(i));
        }

        static string Arg(string name)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            return null;
        }
    }
}
