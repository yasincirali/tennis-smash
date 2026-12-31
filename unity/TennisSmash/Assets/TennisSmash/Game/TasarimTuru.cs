// Menü tasarımı turu (2026-12-26, tasarım şartnamesinin Tennis Smash'e uygulanması). Ana ekran turundan ayrı ve kısa: `-tstasarim <klasör>`.
// Saat kareye kilitli (KupaTuru yöntemi). Bütün menü ekranları telefon ve tablet boylarında, iki dilde, normal ve iki kat yazıda açılır.
// Her karede ölçülür:
//  • Menu.TurCakisma: taşan yazı ve kesişen kardeş öğe yok;
//  • kesik yazı: hiçbir yazı kutusundan uzun ya da geniş değil;
//  • sekme çubuğu: aynı boyda her ekranda aynı yerde, altı ekranın altında;
//  • ekran okuyucu listesi (Erisim.Topla): adsız düğme yok, dokunma alanı en az 44 pt (kaydırma kenarında kalanlar sayılmaz).
// Kareler yalnız 390 pt ve iki kat yazıda bütün ekranlar için, öteki boylarda ana ekran, duraklat ve maç sonu için yazılır.
// Yalnız argümanla açılır; mağaza derlemesinde hiç çalışmaz, kalıcı kayda dokunmaz (Kayit.gecici).
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TennisSmash.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public class TasarimTuru : MonoBehaviour
    {
        string dir; int dilim = -1; GameRoot root; readonly StringBuilder rap = new StringBuilder(); int bulgu, kare; float sekmeY = -1f; readonly List<Erisim.Dugum> liste = new List<Erisim.Dugum>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs(); string d = null; int dl = -1; for (int i = 0; i < a.Length - 1; i++) { if (a[i] == "-tstasarim") d = a[i + 1]; if (a[i] == "-tsdilim") int.TryParse(a[i + 1], out dl); }
            if (d == null) return; var g = new GameObject("tasarim_turu"); var t = g.AddComponent<TasarimTuru>(); t.dir = d; t.dilim = dl; DontDestroyOnLoad(g);
        }
        const int DILIM_N = 3;   // `-tsdilim 0..2`: boylar üç sürece bölünür, tur üçte bir sürede biter (dilimsiz hepsi)
        void Awake() { QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; Time.captureFramerate = 30; Saat.Sabit = true; }

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir);
            yield return null; root = FindFirstObjectByType<GameRoot>(); if (root == null) { File.WriteAllText(Path.Combine(dir, "rapor.txt"), "GameRoot yok\n"); Application.Quit(1); yield break; }
            Kayit.gecici = true; Kayit.Yukle(); Kayit.I.xp = 760; Kayit.I.top = 1240; Kayit.I.mac = 7; Kayit.I.galibiyet = 4; Kayit.G.Tohum(7, 4, 0); Kayit.K.Yukle("2;1;1;1;1;1,0,0,0,0,0,0"); Kayit.K.gal[0] = 1; Kayit.K.yen[4] = 3; Hud.PtZorla = 1f;
            yield return Gec(.5f); root.AcilisKapat(); yield return Gec(.6f); int a0 = Kamera.Aci; Kamera.AciAyarla(1);

            // En, boy, üst ve alt güvenli pay (pt), yazı katı, dil, ad. İlk ve son iki satırda bütün kareler yazılır.
            var P = new (int w, int h, int ust, int alt, float yazi, Lisan dil, string et, bool hepsi)[] {
                (393, 852, 59, 34, 1f, Lisan.Turkce, "390", true), (375, 667, 20, 0, 1f, Lisan.Turkce, "se", false), (320, 568, 20, 0, 1f, Lisan.Turkce, "320", false),
                (440, 956, 62, 34, 1f, Lisan.Turkce, "440", false), (768, 1024, 24, 20, 1f, Lisan.Turkce, "ipad", false), (393, 852, 59, 34, 1f, Lisan.Ingilizce, "390_en", false),
                (320, 568, 20, 0, 1f, Lisan.Ingilizce, "320_en", false), (393, 852, 59, 34, 1.3f, Lisan.Turkce, "390_yazi13", false), (393, 852, 59, 34, 2f, Lisan.Turkce, "390_yazi2", true), (375, 667, 20, 0, 2f, Lisan.Ingilizce, "se_en_yazi2", false) };
            for (int pi = 0; pi < P.Length; pi++)
            {
                if (dilim >= 0 && pi % DILIM_N != dilim) continue; var p = P[pi];
                Dil.Secili = p.dil; Yerel.YaziZorla = p.yazi; Hud.GuvenliZorla = new Rect(0f, p.alt, p.w, p.h - p.ust - p.alt); Screen.SetResolution(p.w, p.h, false); yield return Gec(.4f); root.AyarYenile(); sekmeY = -1f;
                var M = root.Men; string e = "_" + p.et; bool h = p.hepsi;
                M.Ac(Menu.Ekran.Ana); yield return Al("01_ana" + e, true);
                M.Ac(Menu.Ekran.Modlar); yield return Al("02_modlar" + e, h);
                M.Ac(Menu.Ekran.Gorev); yield return Al("03_gorev" + e, h);
                M.TurAc(false, 0, -1); yield return Al("04_gorunum" + e, h || p.et == "se" || p.et == "320");
                { int kr = -1; for (int i = 0; i < Kayit.P.Length; i++) if (Kayit.P[i].kat == Kategori.Forma && !Kayit.Acik(i)) { kr = i; break; } if (kr >= 0) { M.TurAc(false, 0, kr); yield return Al("04b_onizleme" + e, h || p.et == "se" || p.et == "320"); } }   // önizlemede başlık ve durum satırı biniyordu (r324, r340)
                M.TurKarakter(Kayit.kisi, true); yield return Al("05_karakter" + e, h);
                M.TurAc(true, 0, -1); yield return Al("06_yetenek" + e, h);
                M.TurAc(false, (int)Kategori.Sevinc, -1); yield return Al("07_sevinc" + e, h);
                M.Ac(Menu.Ekran.Dukkan); yield return Al("08_dukkan" + e, h); M.TurKaydir(420f); yield return Al("08_dukkan_alt" + e, h);
                M.Ac(Menu.Ekran.Ayarlar); yield return Al("09_ayarlar" + e, h); M.TurKaydir(420f); yield return Al("09_ayarlar_alt" + e, h); M.TurKaydirAlt(); yield return Al("09_ayarlar_son" + e, true);   // en altta gizlilik, destek ve istatistik: her boyda kare
                M.Ac(Menu.Ekran.Yol); yield return Al("10_yol" + e, h);
                M.Ac(Menu.Ekran.Kariyer); yield return Al("11_kariyer" + e, h); M.TurRakiplereKaydir(); yield return Al("11_rakipler" + e, h);
                Kayit.GunZorla = 20280110; M.KupaAc(-1); yield return Al("12_kupa" + e, h); Kayit.GunZorla = 0;
                M.Ac(Menu.Ekran.Antrenman); yield return Al("13_antrenman" + e, h);
                M.Ac(Menu.Ekran.Arkadas); yield return Al("14_arkadas" + e, h);
                M.Ac(Menu.Ekran.Canli); yield return Al("15_canli" + e, h);
                M.RehberAc(Menu.Ekran.Modlar); yield return Al("16_rehber" + e, h);
                // Maç: bir oyun ve üç sayı oynanmış, sonra duraklat, maç sonu ve istatistik.
                M.Ac(Menu.Ekran.Ana); root.MacaGir(); yield return Gec(.6f); var sk = root.Mac.skor; int[] sy = { 0, 0, 0, 0, 1, 0, 0 }; foreach (int t in sy) sk.SayiVer(t); yield return Gec(.2f);
                root.Duraklat(); yield return Al("17_duraklat" + e, true); M.SurdurIstendi(); yield return Gec(.2f);
                if (p.et == "390") { Yerel.HareketZorla = true; root.AyarYenile(); yield return Al("18_duraklat_telefon_hareket" + e, true); M.Ac(Menu.Ekran.Ayarlar); yield return Al("18_ayarlar_telefon_hareket" + e, true); Say(Kamera.HareketAzalt, "telefonun Hareketi Azalt ayarı oyunda da açık"); Yerel.HareketZorla = false; root.AyarYenile(); }
                M.istat = MacIstat.Al(root.Mac); M.gorevYeni = 2;
                { var od = Kayit.I.Hesapla(true, 34, 2, 11, 9, 20261210); root.HudG.Goster(false); M.OdulGoster(od, "2 – 1"); } yield return Al("19_mac_sonu" + e, true);
                // Kayıp (2026-12-31, Menu.Kayip.cs): neden, çare ve en yakın hedef; ikinci karede belirgin neden yok, rakibin ipucu yazar.
                {
                    var A = Kayit.A.Kaydet(); int s1 = Kayit.G.sayac[1], al1 = Kayit.G.alinan[1]; Kayit.A.alinan = IlkAdim.N; Kayit.G.sayac[1] = 13; Kayit.G.alinan[1] = 1;
                    var im = new MacIstat(); im.neden[MacIstat.N_GEC] = 5; im.neden[2] = 2; im.hataFile = 4; im.hataAut = 5; im.darbe[0] = 30; im.ilkAtilan[0] = 14; im.ilkIceri[0] = 9; M.istat = im; M.gorevYeni = 0;
                    var ok = Kayit.I.Hesapla(false, 21, 1, 6, 8, 20261210); M.OdulGoster(ok, "1 – 2"); yield return Al("19b_kayip" + e, true);
                    M.istat = new MacIstat(); M.OdulGoster(ok, "1 – 2"); yield return Al("19c_kayip_nedensiz" + e, h); Kayit.A.Sifirla(); Kayit.A.Yukle(A); Kayit.G.sayac[1] = s1; Kayit.G.alinan[1] = al1; M.istat = MacIstat.Al(root.Mac);
                }
                M.Ac(Menu.Ekran.Istatistik); yield return Al("20_istatistik" + e, h); M.istat = null; M.gorevYeni = 0; root.Men.CikIstendi(); yield return Gec(.2f);
            }
            if (dilim <= 0)
            {
            // Hepsini topla: bütün hazır ödüller bir dokunuşta, Top düğmede yazan kadar artar.
            Dil.Secili = Lisan.Turkce; Yerel.YaziZorla = 1f; root.AyarYenile(); root.Men.Ac(Menu.Ekran.Gorev); yield return Gec(.3f);
            { int n = Kayit.G.HazirAdet + Kayit.A.HazirAdet, once = Kayit.I.top, bek = Kayit.A.Hazir ? IlkAdim.T[Kayit.A.Sira].odul : 0; for (int i = 0; i < Gorev.N; i++) if (Kayit.G.Hazir(i)) bek += Kayit.G.Odul(i); root.Men.HepsiniTopla(); yield return Gec(.3f); Say(n >= 2 && Kayit.I.top - once == bek, "Hepsini topla: " + n + " ödül, " + bek + " top beklenen, " + (Kayit.I.top - once) + " geldi"); }
            yield return Cek("21_gorev_toplandi");
            }
            foreach (var s in Dil.Eksik) { if (!s.EndsWith("\nOynamak için dokun")) bulgu++; rap.AppendLine("  eksik çeviri: " + s.Replace("\n", " / ")); }
            Yerel.YaziZorla = 0f; Hud.GuvenliZorla = default(Rect); Kamera.AciAyarla(a0); rap.AppendLine("tasarim bitti, ekran " + kare + ", bulgu " + bulgu); Yaz(); Application.Quit(0);
        }

        IEnumerator Al(string ad, bool yaz) { yield return Gec(.4f); if (yaz) yield return Cek(ad); Olc(ad); }
        void Olc(string ad)
        {
            kare++; var k = root.Men.Acik ? root.Men.Kok : null; if (k == null) return; var sb = new StringBuilder(); string c = root.Men.TurCakisma(); if (c != "taşma yok") sb.Append(c).Append(' ');
            int kes = 0; k.Query<Label>().ForEach(l =>
            {
                if (string.IsNullOrEmpty(l.text) || !Gorunur(l)) return; var kt = l.contentRect; bool tek = l.resolvedStyle.whiteSpace == WhiteSpace.NoWrap;
                float ge = l.MeasureTextSize(l.text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x, yu = l.MeasureTextSize(l.text, kt.width + .5f, tek ? VisualElement.MeasureMode.Undefined : VisualElement.MeasureMode.Exactly, 0f, VisualElement.MeasureMode.Undefined).y;
                if ((tek && ge > kt.width + 2f) || yu > kt.height + 3f) { if (kes++ < 5) sb.Append("kesik '" + (l.text.Length > 28 ? l.text.Substring(0, 28) + "…" : l.text) + "' " + ge.ToString("0") + "x" + yu.ToString("0") + " / " + kt.width.ToString("0") + "x" + kt.height.ToString("0") + "; "); }
            });
            var s = k.Q<VisualElement>("sekme"); if (s != null)
            {
                var b = s.worldBound; if (sekmeY < 0f) sekmeY = b.yMin; if (Mathf.Abs(b.yMin - sekmeY) > 1f || Mathf.Abs(b.yMax - Screen.height) > 1.5f) sb.Append("sekme çubuğu " + b.yMin.ToString("0") + "–" + b.yMax.ToString("0") + ", beklenen " + sekmeY.ToString("0") + "–" + Screen.height + "; ");
            }
            liste.Clear(); Erisim.Topla(k, liste); int dg = 0;
            // Düğmeler ekran kenarından en az 8 pt içeride, komşular arasında en az 4 pt (sekme çubuğu ve yana kayan çipler dışında).
            for (int i = 0; i < liste.Count; i++)
            {
                var a = liste[i]; if (a.rol != ErisimRol.Dugme || s != null && s.Contains(a.oge) || a.liste != null && a.liste.mode == ScrollViewMode.Horizontal) continue; var ra = a.oge.worldBound;
                if (s != null && a.liste == null && ra.yMax > s.worldBound.yMin + 1f) sb.Append("sekmenin altında kalan '" + a.ad + "' " + ra.yMax.ToString("0") + " > " + s.worldBound.yMin.ToString("0") + "; ");
                if (ra.xMin < 7.5f || ra.xMax > Screen.width - 7.5f) sb.Append("kenara taşan '" + a.ad + "' " + ra.xMin.ToString("0") + "–" + ra.xMax.ToString("0") + "; ");
                for (int j = i + 1; j < liste.Count; j++)
                {
                    var b = liste[j]; if (b.rol != ErisimRol.Dugme || a.liste != b.liste || a.oge.Contains(b.oge) || b.oge.Contains(a.oge) || s != null && s.Contains(b.oge)) continue; var rb = b.oge.worldBound;
                    float dx = Mathf.Max(ra.xMin, rb.xMin) - Mathf.Min(ra.xMax, rb.xMax), dy = Mathf.Max(ra.yMin, rb.yMin) - Mathf.Min(ra.yMax, rb.yMax);
                    if ((dx < 3.5f && dy < -1f || dy < 3.5f && dx < -1f) && !(a.oge.parent == b.oge.parent && Secmeli(a.oge.parent))) sb.Append("yapışık '" + a.ad + "' / '" + b.ad + "' " + dx.ToString("0") + "," + dy.ToString("0") + "; ");
                }
            } foreach (var d in liste)
            {
                if (d.rol != ErisimRol.Dugme) continue; dg++; var r = d.oge.worldBound; if (string.IsNullOrEmpty(d.ad)) sb.Append("adsız düğme " + r + "; ");
                if (!d.pasif && d.tik != null && (r.height < 43.5f || r.width < 43.5f)) sb.Append("küçük dokunma '" + d.ad + "' " + r.width.ToString("0") + "x" + r.height.ToString("0") + "; ");
            }
            // Ana düğme (OYNA, Devam et, BİR MAÇ DAHA) kaydırmadan bütünüyle görünür; Oyuncum'da ilk kart satırı kesilmez (320×568 dışında: orada satırın fiyatı kaydırınca).
            foreach (var d in liste)
            {
                if (d.rol != ErisimRol.Dugme) continue; var r = d.oge.worldBound; float son = d.liste != null ? d.liste.contentViewport.worldBound.yMax : Screen.height;
                if ((d.ad == Dil.T("BİR MAÇ DAHA") || d.ad == Dil.T("Devam et") || d.ad == "OYNA" || d.ad == Dil.T("OYNA")) && r.yMax > son + 1f) sb.Append("ana düğme görünmüyor '" + d.ad + "' " + r.yMax.ToString("0") + " > " + son.ToString("0") + "; ");
                if (ad.StartsWith("04_gorunum") && ad.IndexOf("yazi") < 0 && ad.IndexOf("320") < 0 && d.secili && d.ad.Contains(Dil.T("Giyili")) && r.yMax > son + 1f) sb.Append("ilk kart satırı kesik " + r.yMax.ToString("0") + " > " + son.ToString("0") + "; ");
            }
            Say(sb.Length == 0, ad + ": " + (sb.Length == 0 ? "düzgün, " + dg + " düğme, sekme " + (s != null ? sekmeY.ToString("0") : "yok") : sb.ToString()));
            if (ad.EndsWith("_390")) { rap.Append("    okuyucu:"); foreach (var d in liste) rap.Append(" [" + (d.rol == ErisimRol.Dugme ? "düğme " : d.rol == ErisimRol.Baslik ? "başlık " : "") + d.ad + (d.secili ? ", seçili" : "") + (d.pasif ? ", pasif" : "") + "]"); rap.AppendLine(); }
        }
        // Bölümlü seçicinin (Kapalı / Açık) bölümleri bilerek bitişik.
        static bool Secmeli(VisualElement p) { foreach (var c in p.Children()) { var b = c.userData as ErisimBilgi; if (b != null && b.secili) return true; } return false; }
        static bool Gorunur(VisualElement e) { for (var p = e; p != null; p = p.parent) if (p.resolvedStyle.display == DisplayStyle.None || p.resolvedStyle.visibility == Visibility.Hidden) return false; return e.worldBound.width > 0f; }
        void Say(bool ok, string s) { if (!ok) bulgu++; rap.AppendLine((ok ? "tamam  " : "BULGU  ") + s); Yaz(); }
        void Yaz() { File.WriteAllText(Path.Combine(dir, dilim < 0 ? "rapor.txt" : "rapor" + dilim + ".txt"), rap.ToString()); }
        IEnumerator Gec(float sn) { for (int i = 0, n = Mathf.CeilToInt(sn * 30f); i < n; i++) yield return null; }
        IEnumerator Cek(string ad)
        {
            yield return new WaitForEndOfFrame(); var t = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); t.Apply();
            File.WriteAllBytes(Path.Combine(dir, ad + ".png"), t.EncodeToPNG()); Destroy(t);
        }
    }
}
