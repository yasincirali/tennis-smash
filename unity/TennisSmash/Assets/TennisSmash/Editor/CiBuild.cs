// CI derleme yöntemleri (Birdie Smash Editor/CiBuild.cs ~1–215'ten uyarlandı, 2026-12-08). game-ci/unity-builder
// `buildMethod` ile çağırır: iOS() Xcode projesi üretir (imza/yükleme fastlane'de, burada değil), Linux() ekran görüntüsü
// hattı için Mono oyuncusu. Neden ayarlar kodda: ProjectSettings.asset depoda yok (Unity ilk açılışta üretir); elle yazılmış
// asset sürümle uyuşmazsa sessizce bozulur. Build anında PlayerSettings koddan yazılır, CI kopyası ile Editor aynı sonucu verir.
// Bilinçli olarak YOK (graybox): UGS, Unity IAP (satın alma Plugins/iOS/TenisMagaza.mm ile), izleme izni (ATT) metni,
// yerelleştirme tabloları. Hepsi ad/bundle/mağaza kararından sonra (aşağıdaki TODO'lar Birdie satırlarını gösterir).
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
#if UNITY_IOS
using UnityEditor.iOS.Xcode;
#endif

namespace TennisSmash.EditorTools
{
    public static class CiBuild
    {
        // ======================= MARKA / MAĞAZA DEĞERLERİ (tek yer) =======================
        // Ad, bundle id ve mağaza kaydı yasin'in kararı (CLAUDE.md). "Tennis Smash" çalışma adıdır; bundle yer tutucudur,
        // gerçek değer belirlenince yalnız burası değişir (DemoKurulum da buradan okur).
        public const string UrunAdi = "Tennis Smash";
        public const string Sirket = "Tennis Smash";
        // 2026-12-09 (yasin: "Tf de göreyim oyunu"): TestFlight hattı için gerçek kimlik gerekir; önerilen değer yazıldı
        // (Birdie'nin com.birdiesmash.app kalıbı). Mağaza adı gibi sonradan değişmez: ilk yüklemeden ÖNCE yasin başka
        // değer seçerse burası ve ios/fastlane (Fastfile BUNDLE_ID, Matchfile, Appfile) birlikte değişir.
        public const string Bundle = "com.tennissmash.app";
        const string IosMinSurum = "15.0";                         // Birdie ile aynı alt sınır (App Store Nisan 2027 kuralı)
        // Simge (2026-12-08, yasin'in gönderdiği "Topspin": lacivert zemin, top, turuncu yay; 1024, alfa yok).
        public const string Icon = "Assets/TennisSmash/Icon/AppIcon.png";
        // Açılış perdesinin gök rengi (#122244, Game/Acilis.cs): sistem açılışından perdeye renk sıçraması olmaz (HIG).
        static readonly Color AcilisRengi = new Color(0x12 / 255f, 0x22 / 255f, 0x44 / 255f);
        // ==================================================================================

        // IL2CPP çökme izi (Birdie 2026-10-29): `il2cpp --convert-to-cpp` runner'da ara sıra SIGSEGV ile düşüyor, aynı commit
        // yeniden denemede geçiyor. Yalnız günlükte "il2cpp" ve "Segmentation fault" aynı iletideyse il2cpp_cokme.txt yazılır;
        // ios-testflight.yml yalnız bu dosya varsa bir kez yeniden dener. C# derleme hatası bu yola girmez.
        static bool il2cppCokme;
        static void GunlukDinle(string msg, string iz, LogType tip)
        {
            if (msg == null) return;
            if (msg.IndexOf("il2cpp", StringComparison.OrdinalIgnoreCase) >= 0 && msg.IndexOf("Segmentation fault", StringComparison.Ordinal) >= 0) il2cppCokme = true;
        }

        public static void iOS()
        {
            string path = Arg("-customBuildPath") ?? "build/iOS/iOS";
            Application.logMessageReceived += GunlukDinle;
            try
            {
                DemoKurulum.Kur();   // sahne + build listesi + shader/girdi/panel ayarları (CI kopyası taze)
                Ayarla(Arg("-buildVersion")); ReklamAyar();
                var opt = new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                    locationPathName = path, target = BuildTarget.iOS, targetGroup = BuildTargetGroup.iOS, options = BuildOptions.None
                };
                if (opt.scenes.Length == 0) throw new Exception("Build listesinde sahne yok (DemoKurulum.Kur)");
                var rep = BuildPipeline.BuildPlayer(opt);
                if (rep.summary.result != BuildResult.Succeeded) throw new Exception("BuildPlayer: " + rep.summary.result + ", hata " + rep.summary.totalErrors);
                PlistSifreleme(Path.Combine(path, "Info.plist"));
                PlistReklam(Path.Combine(path, "Info.plist"));   // 2026-12-22: yalnız eklenti derlemedeyse
                PlistBaglanti(Path.Combine(path, "Info.plist"));   // 2026-12-23: tennissmash:// (Core/OzelKupa.cs)
                IosKlip(path);   // 2026-12-19: sayı klibi (Fotoğraflar'a kaydetme izni metni, dil klasörleri, AVFoundation)
                // TODO: ProMotion (Birdie CiBuild PlistProMotion), oyun modu (PlistOyunModu), yerelleştirme (IosYerellestirme).
                Debug.Log(UrunAdi + " iOS Xcode projesi: " + path);
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError(UrunAdi + " iOS build kırıldı: " + e);
                if (il2cppCokme)
                    try { File.WriteAllText(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path)), "il2cpp_cokme.txt"), "il2cpp Segmentation fault\n"); }
                    catch (Exception e2) { Debug.LogWarning("il2cpp_cokme.txt yazılamadı: " + e2.Message); }
                EditorApplication.Exit(1);
            }
        }

        // ML-Agents eğitim oyuncusu (2026-12-13): yalnız .github/workflows/ml-egitim.yml çağırır; o iş paketi manifest'e ekler.
        // TS_ML yalnız bu derlemede tanımlı (extraScriptingDefines): Game/ML/TenisAjan.cs mağaza derlemesine girmez.
        public static void LinuxEgitim()
        {
            try
            {
                string path = Arg("-customBuildPath") ?? "build/StandaloneLinux64/TennisSmash";
                DemoKurulum.Kur();
                PlayerSettings.productName = UrunAdi; PlayerSettings.companyName = Sirket;
#pragma warning disable 618
                PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.Mono2x);
#pragma warning restore 618
                PlayerSettings.runInBackground = true;
                var opt = new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                    locationPathName = path, target = BuildTarget.StandaloneLinux64, targetGroup = BuildTargetGroup.Standalone,
                    options = BuildOptions.None, extraScriptingDefines = new[] { "TS_ML" }
                };
                var rep = BuildPipeline.BuildPlayer(opt);
                if (rep.summary.result != BuildResult.Succeeded) throw new Exception("BuildPlayer: " + rep.summary.result + ", hata " + rep.summary.totalErrors);
                Debug.Log(UrunAdi + " ML eğitim oyuncusu: " + path);
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogError(UrunAdi + " ML eğitim build kırıldı: " + e); EditorApplication.Exit(1); }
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
            IosAcilisRengi(AcilisRengi);
        }
#pragma warning restore 618

        // iOS sistem açılış ekranının zemini ProjectSettings'te (iOSLaunchScreenBackgroundColor); public API yok, SerializedObject
        // ile yazılır (Birdie kalıbı). Alan bulunamazsa uyarı verir, build sürer. Renk perdenin gök rengi: sıçrama olmaz (HIG).
        static void IosAcilisRengi(Color c)
        {
            var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (ps == null || ps.Length == 0) { Debug.LogWarning("ProjectSettings.asset okunamadı"); return; }
            var so = new SerializedObject(ps[0]); bool ok = false;
            var t = so.FindProperty("iOSLaunchScreenType"); if (t != null) { t.intValue = 0; ok = true; }   // 0 = düz renk
            var b = so.FindProperty("iOSLaunchScreenBackgroundColor"); if (b != null) { b.colorValue = c; ok = true; }
            var bp = so.FindProperty("iOSLaunchScreeniPadBackgroundColor"); if (bp != null) bp.colorValue = c;
            if (!ok) Debug.LogWarning("iOS açılış rengi alanı yok"); so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Plist metin olarak düzenlenir: UnityEditor.iOS.Xcode yalnız iOS modülü kuruluyken derlenir (Birdie notu).
        // ITSAppUsesNonExemptEncryption=false: yoksa build App Store Connect'te "Missing Compliance"ta bekler.
        static void PlistSifreleme(string plist)
        {
            if (!File.Exists(plist)) { Debug.LogWarning("Info.plist yok: " + plist); return; }
            var t = File.ReadAllText(plist);
            int i = t.LastIndexOf("</dict>", StringComparison.Ordinal);
            if (i < 0) return;
            var ek = "";
            if (!t.Contains("ITSAppUsesNonExemptEncryption")) ek += "\t<key>ITSAppUsesNonExemptEncryption</key>\n\t<false/>\n";
            // iPhone'da 60 Hz üstü için gerekli (ProMotion); yoksa Unity'nin 120 hedefi iPhone'da 60'ta kalır.
            if (!t.Contains("CADisableMinimumFrameDurationOnPhone")) ek += "\t<key>CADisableMinimumFrameDurationOnPhone</key>\n\t<true/>\n";
            if (ek.Length == 0) return;
            File.WriteAllText(plist, t.Substring(0, i) + ek + t.Substring(i));
        }

        // Sayı klibi (2026-12-19, Plugins/iOS/TenisKlip.mm). Paylaşım sayfasındaki "Videoyu Kaydet" Fotoğraflar'a yazar; iOS bunun için
        // NSPhotoLibraryAddUsageDescription ister (yoksa o düğmeye basınca uygulama kapanır). Metin her desteklenen dilde (yasin kuralı):
        // Info.plist'te İngilizce taban, en.lproj ve tr.lproj InfoPlist.strings (klasör başvurusu, Xcode projesine göreli yol:
        // proje ubuntu'da üretilip macOS'ta imzalanıyor, mutlak yol orada bozulur). CFBundleLocalizations en + tr: sistem metinleri
        // (izin penceresi, paylaşım sayfası) telefonun diline uyar. AVFoundation, CoreMedia, CoreVideo StoreKit (2026-12-22, TenisMagaza.mm) ve GameKit (2026-12-23, TenisCanli.mm) UnityFramework'e (Unity
        // çoğunu zaten bağlar; yineleme zararsız). Telefonda ve Xcode'da denenmedi: ilk TestFlight derlemesi sınar.
        static readonly string[,] KLIP_IZIN = {
            { "en", "Saves the point clips you choose to share to your Photos." },
            { "tr", "Paylaşmak için seçtiğin sayı kliplerini Fotoğraflar'a kaydeder." } };
        static void IosKlip(string path)
        {
            var plist = Path.Combine(path, "Info.plist");
            if (File.Exists(plist))
            {
                var t = File.ReadAllText(plist); int i = t.LastIndexOf("</dict>", StringComparison.Ordinal); var ek = "";
                if (!t.Contains("NSPhotoLibraryAddUsageDescription")) ek += "\t<key>NSPhotoLibraryAddUsageDescription</key>\n\t<string>" + KLIP_IZIN[0, 1] + "</string>\n";
                if (!t.Contains("CFBundleLocalizations")) ek += "\t<key>CFBundleLocalizations</key>\n\t<array>\n\t\t<string>en</string>\n\t\t<string>tr</string>\n\t</array>\n";
                if (i >= 0 && ek.Length > 0) File.WriteAllText(plist, t.Substring(0, i) + ek + t.Substring(i));
            }
#if UNITY_IOS
            string pp = PBXProject.GetPBXProjectPath(path); var p = new PBXProject(); p.ReadFromFile(pp);
            string ana = p.GetUnityMainTargetGuid(), fw = p.GetUnityFrameworkTargetGuid();
            foreach (var f in new[] { "AVFoundation.framework", "CoreMedia.framework", "CoreVideo.framework", "StoreKit.framework", "GameKit.framework" }) p.AddFrameworkToProject(fw, f, false);
            for (int k = 0; k < KLIP_IZIN.GetLength(0); k++)
            {
                string ad = KLIP_IZIN[k, 0] + ".lproj", klasor = Path.Combine(path, ad); Directory.CreateDirectory(klasor);
                File.WriteAllText(Path.Combine(klasor, "InfoPlist.strings"), "\"NSPhotoLibraryAddUsageDescription\" = \"" + KLIP_IZIN[k, 1] + "\";\n");
                if (p.FindFileGuidByProjectPath(ad) == null) p.AddFileToBuild(ana, p.AddFolderReference(ad, ad, PBXSourceTree.Source));
            }
            p.WriteToFile(pp);
#else
            Debug.LogWarning("IosKlip: iOS modülü yok, yalnız Info.plist yazıldı");
#endif
        }

        // AdMob (2026-12-22, yasin: "AdMob'u ekle"; Birdie Smash CiBuild ReklamAyar / PlistReklam). Eklentinin ayar varlığı depoda yok,
        // derlemede yansımayla yazılır: eklenti yokken (kimlikler boş, tool/reklam_paket.py) bu dosya yine derlenir ve adım atlanır.
        // Kimlik Info.plist'e yazılmazsa SDK açılışta uygulamayı kapatır; fastlane öyle bir derlemeyi yüklemez.
        static Type Tur(string ad) { foreach (var a in AppDomain.CurrentDomain.GetAssemblies()) { var t = a.GetType(ad, false); if (t != null) return t; } return null; }
        static void ReklamAyar()
        {
            if (Game.ReklamKimlik.UYGULAMA.Length == 0) { Debug.Log(UrunAdi + ": reklam kimlikleri boş, reklam kapalı"); return; }
            var t = Tur("GoogleMobileAds.Editor.GoogleMobileAdsSettings");
            if (t == null) throw new Exception("Reklam kimlikleri dolu ama AdMob eklentisi yok (tool/reklam_paket.py koştu mu?)");
            const System.Reflection.BindingFlags B = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            var yukle = t.GetMethod("LoadInstance", B); var o = yukle != null ? yukle.Invoke(null, null) as UnityEngine.Object : null;
            if (o == null) { Debug.LogWarning("GoogleMobileAdsSettings.LoadInstance yok ya da boş döndü; Info.plist PlistReklam'da yazılır"); return; }
            // Alan adı sürümden sürüme değişti: adı "iosappid" içeren ilk yazılabilir üye.
            bool ok = false;
            foreach (var p in o.GetType().GetProperties(B)) if (!ok && p.PropertyType == typeof(string) && p.CanWrite && p.Name.ToLowerInvariant().Contains("iosappid")) { p.SetValue(o, Game.ReklamKimlik.UYGULAMA, null); ok = true; }
            foreach (var f in o.GetType().GetFields(B)) if (!ok && f.FieldType == typeof(string) && f.Name.ToLowerInvariant().Contains("iosappid")) { f.SetValue(o, Game.ReklamKimlik.UYGULAMA); ok = true; }
            EditorUtility.SetDirty(o); AssetDatabase.SaveAssets(); Debug.Log(UrunAdi + ": AdMob ayarı " + (ok ? "yazıldı" : "alanı bulunamadı"));
        }
        static void PlistReklam(string plist)
        {
            if (Game.ReklamKimlik.UYGULAMA.Length == 0 || !File.Exists(plist)) return; var t = File.ReadAllText(plist); string ek = "";
            if (!t.Contains("GADApplicationIdentifier")) ek += "\t<key>GADApplicationIdentifier</key>\n\t<string>" + Game.ReklamKimlik.UYGULAMA + "</string>\n";
            if (!t.Contains("SKAdNetworkItems")) ek += "\t<key>SKAdNetworkItems</key>\n\t<array>\n\t\t<dict>\n\t\t\t<key>SKAdNetworkIdentifier</key>\n\t\t\t<string>cstr6suwn9.skadnetwork</string>\n\t\t</dict>\n\t</array>\n";
            int i = t.LastIndexOf("</dict>", StringComparison.Ordinal); if (i >= 0 && ek.Length > 0) File.WriteAllText(plist, t.Substring(0, i) + ek + t.Substring(i));
        }

        // Etkinlik bağlantısı (2026-12-23, Core/OzelKupa.cs): tennissmash://kupa/<kupa>. App Store etkinliğinin "deep link" alanı bunu ister.
        // Başka bir eklenti CFBundleURLTypes yazdıysa kendi dizisinin başına eklenir (anahtar iki kez olursa plist okunmaz).
        static void PlistBaglanti(string plist)
        {
            if (!File.Exists(plist)) return; var t = File.ReadAllText(plist); if (t.Contains("<string>" + Core.OzelKupa.SEMA + "</string>")) return;
            string tur = "\t\t<dict>\n\t\t\t<key>CFBundleURLName</key>\n\t\t\t<string>" + Bundle + "</string>\n\t\t\t<key>CFBundleURLSchemes</key>\n\t\t\t<array>\n\t\t\t\t<string>" + Core.OzelKupa.SEMA + "</string>\n\t\t\t</array>\n\t\t</dict>\n";
            int a = t.IndexOf("<key>CFBundleURLTypes</key>", StringComparison.Ordinal), d = a < 0 ? -1 : t.IndexOf("<array>", a, StringComparison.Ordinal), bos = a < 0 ? -1 : t.IndexOf("<array/>", a, StringComparison.Ordinal);
            if (bos >= 0 && (d < 0 || bos < d)) t = t.Substring(0, bos) + "<array>\n" + tur + "\t</array>" + t.Substring(bos + 8);
            else if (d >= 0) t = t.Substring(0, d + 7) + "\n" + tur + t.Substring(d + 7);
            else { int i = t.LastIndexOf("</dict>", StringComparison.Ordinal); if (i < 0) return; t = t.Substring(0, i) + "\t<key>CFBundleURLTypes</key>\n\t<array>\n" + tur + "\t</array>\n" + t.Substring(i); }
            File.WriteAllText(plist, t);
        }

        static string Arg(string name)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            return null;
        }
    }
}
