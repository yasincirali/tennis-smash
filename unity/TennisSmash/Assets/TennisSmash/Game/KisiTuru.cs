// Kişi turu (2026-12-22, yol haritası 13; Core/Kisi.cs, Game/Menu.Karakter.cs). Uzun ekran turundan ayrı ve kısa: `-tskisi <klasör>`.
//  • Menü: Oyuncum › Karakter dört ekran boyunda, iki gövdeyle, üstte ve altta kaydırılmış; kesişen öğe sayısı (Menu.TurCakisma).
//  • Föyler (PNG): iki gövde önden, yandan, arkadan, çapraz; her saç üç yönden; her ten ve saç rengi; sekiz takım kadın gövdede.
//  • Maç: iki gövde × iki kamera açısı, bot oynar, altı sevinç sırayla. Her ikinci karede içten geçme (IctenOlc: raket ve ön kol;
//    saçın sarkan ucu formaya), klip başına toplanır; benim vuruşumda raket kafası ile topun uzaklığı (kısa gövde topa yetişiyor
//    mu, erkekle karşılaştırmalı). Saat kareye kilitli (MacSonuTuru yöntemi).
//  • Sevinç: altı hareketin her karesi, kadında sarkan üç saçla. Maç sonu: kadın oyuncuyla iki galibiyet
//    çekimi, iki kamerada, kadrajla. Servis: sektirme, atış ve cepten ikinci top iki gövdede.
// Yalnız argümanla açılır; mağaza derlemesinde hiç çalışmaz, kalıcı kayda dokunmaz (Kayit.gecici).
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public class KisiTuru : MonoBehaviour
    {
        const int KATMAN = 30, EN = 300, BOY = 400; const float MAC_SN = 50f;
        string dir; GameRoot root; readonly StringBuilder rap = new StringBuilder(); System.Random rng; Texture2D tex;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs(); string d = null; for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-tskisi") d = a[i + 1];
            if (d == null) return; var g = new GameObject("kisi_turu"); g.AddComponent<KisiTuru>().dir = d; DontDestroyOnLoad(g);
        }
        // -tskisibolum menu,sevinc,mac,vurus,servis,yari,macsonu: yalnız bu bölümler (kısa deneme turu); yoksa hepsi.
        static bool Bolum(string ad) { var a = System.Environment.GetCommandLineArgs(); for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-tskisibolum") return System.Array.IndexOf(a[i + 1].Split(','), ad) >= 0; return true; }
        void Awake() { QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; Time.captureFramerate = 30; Saat.Sabit = true; SporcuView.HepTam = true; }   // içten geçme tam ağda ölçülür
        IEnumerator Gec(float sn) { int n = Mathf.CeilToInt(sn * 30f); for (int i = 0; i < n; i++) yield return null; }
        void Kaydet() { File.WriteAllText(Path.Combine(dir, "rapor.txt"), rap.ToString()); }

        static Kisi K(int beden, int ten = Kisi.TEN_ILK, int sac = -1, int renk = 0) { var k = Kisi.Ilk; k.beden = beden; k.ten = ten; k.renk = renk; return sac >= 0 ? k.SacSec(sac) : k; }

        bool servisTut;   // Servis(): vuruşu tur kendi yapar
        void Bot(Match M)
        {
            if (!servisTut && M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir) M.SwipeServe(new SwipeInput { dx = (float)(rng.NextDouble() * 120 - 60), dy = -160, speed = 1.7f, dist = 186, ms = 120 });
            if (M.faz == Faz.Ralli && M.sonVuran == 1 && M.HitWindow() && (float.IsNaN(M.BenKalan) || M.BenKalan <= .02f)) M.SwipeShot(new SwipeInput { dx = (float)(rng.NextDouble() * 180 - 90), dy = -146, speed = 1.33f, dist = 200, ms = 150 });
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir); yield return null; root = FindFirstObjectByType<GameRoot>(); if (root == null) { rap.AppendLine("GameRoot yok"); Kaydet(); Application.Quit(1); yield break; }
            GameRoot.Bot = Bot; rng = new System.Random(7); Kayit.gecici = true; Kayit.Yukle(); Kayit.I.xp = 760; Kayit.I.top = 1240; Hud.PtZorla = 1f;
            root.AcilisKapat(); yield return Gec(1f);
            if (Bolum("menu")) { yield return Menuler(); Kaydet(); yield return Foyler(); Kaydet(); }
            if (Bolum("sevinc")) { yield return Sevincler(); Kaydet(); }
            int a0 = Kamera.Aci;
            if (Bolum("mac")) for (int b = 0; b < 2; b++) for (int aci = 0; aci < 2; aci++) { yield return Mac(b, aci); Kaydet(); }
            if (Bolum("vurus")) for (int b = 0; b < 2; b++) for (int aci = 0; aci < 2; aci++) { yield return Vuruslar(b, aci); Kaydet(); }
            if (Bolum("servis")) for (int b = 0; b < 2; b++) for (int aci = 0; aci < 2; aci++) { yield return Servis(b, aci); Kaydet(); }
            if (Bolum("servis")) for (int b = 0; b < 2; b++) for (int aci = 0; aci < 2; aci++) { yield return RakipServis(b, aci); Kaydet(); }
            if (Bolum("yari")) for (int b = 0; b < 2; b++) for (int aci = 0; aci < 2; aci++) { yield return Yari(b, aci); Kaydet(); }
            if (Bolum("macsonu")) for (int aci = 0; aci < 2; aci++) { yield return MacSonu(6, 0, false, aci); Kaydet(); yield return MacSonu(7, 3, true, aci); Kaydet(); }
            Kamera.AciAyarla(a0); rap.AppendLine("kisi bitti"); Kaydet(); Application.Quit(0);
        }

        // ---------- menü ----------
        IEnumerator Menuler()
        {
            int[,] ek = { { 390, 845 }, { 375, 667 }, { 320, 568 }, { 440, 956 } };
            for (int e = 0; e < 4; e++)
            {
                Screen.SetResolution(ek[e, 0], ek[e, 1], false); yield return Gec(.6f);
                for (int b = 0; b < 2; b++) for (int alt = 0; alt < 2; alt++)
                {
                    root.Men.TurKarakter(K(b), alt == 1); yield return Gec(.8f);
                    string ad = "menu_" + ek[e, 0] + (b == 1 ? "_kadin" : "_erkek") + (alt == 1 ? "_alt" : ""); yield return new WaitForEndOfFrame(); Png(ad);
                    rap.AppendLine("menu_cakisma " + ad + " " + root.Men.TurCakisma());
                }
            }
            Screen.SetResolution(390, 845, false); yield return Gec(.6f);
            root.Men.TurKarakter(K(1)); root.Men.Ac(Menu.Ekran.Ana); yield return Gec(.8f); yield return new WaitForEndOfFrame(); Png("ana_kadin");
            root.Men.TurAc(false, 0, 46); yield return Gec(.6f); yield return new WaitForEndOfFrame(); Png("gorunum_kadin");
        }

        // ---------- föyler ----------
        Camera kam; RenderTexture rt; Texture2D kare, foy; int foyS;
        void FoyAc(int sutun, int satir) { foyS = satir; foy = new Texture2D(EN * sutun, BOY * satir, TextureFormat.RGB24, false); }
        // yon: 0 ön, 90 oyuncunun solu, 180 arka (derece). yakin: baş ve omuz; değilse bütün boy.
        void FoyKare(int sutun, int satir, float yon, bool yakin)
        {
            var sv = root.Ben.GetComponentInChildren<SporcuView>(); foreach (var t in root.Ben.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = KATMAN;
            Transform bas = null; foreach (var t in sv.Model.GetComponentsInChildren<Transform>(true)) if (t.name == "head") { bas = t; break; }
            Vector3 p = root.Ben.transform.position, c = yakin && bas != null ? bas.position + Vector3.up * .07f : p + Vector3.up * 1.02f; float uz = yakin ? 1.75f : 6.4f;
            Vector3 on = root.Cam.transform.position - p; on.y = 0f; on.Normalize();   // vitrin duruşu menü kamerasına bakar
            kam.transform.position = c + Quaternion.Euler(0f, yon, 0f) * on * uz + Vector3.up * uz * .05f; kam.transform.LookAt(c); kam.Render();
            var once = RenderTexture.active; RenderTexture.active = rt; kare.ReadPixels(new Rect(0, 0, EN, BOY), 0, 0); kare.Apply(); RenderTexture.active = once;
            foy.SetPixels32(sutun * EN, (foyS - 1 - satir) * BOY, EN, BOY, kare.GetPixels32());
        }
        void FoyYaz(string ad) { foy.Apply(); File.WriteAllBytes(Path.Combine(dir, "foy_" + ad + ".png"), foy.EncodeToPNG()); Destroy(foy); }
        IEnumerator Giy(Kisi k, int[] parca = null) { Kayit.kisi = k; root.Giydir(parca ?? Kayit.giyili); yield return null; yield return null; }

        IEnumerator Foyler()
        {
            root.Men.TurAc(false, 0, -1); yield return Gec(1f);
            var go = new GameObject("kisi_kamera"); kam = go.AddComponent<Camera>(); kam.enabled = false; kam.clearFlags = CameraClearFlags.SolidColor; kam.backgroundColor = Kit.Hex("#2B4B63"); kam.cullingMask = 1 << KATMAN; kam.fieldOfView = 22f; kam.nearClipPlane = .03f; kam.farClipPlane = 50f;
            rt = new RenderTexture(EN, BOY, 24) { antiAliasing = 4 }; kam.targetTexture = rt; kare = new Texture2D(EN, BOY, TextureFormat.RGB24, false);
            float[] yon = { 0f, 45f, 90f, 180f };
            FoyAc(4, 2); for (int b = 0; b < 2; b++) { yield return Giy(K(b)); for (int i = 0; i < 4; i++) FoyKare(i, b, yon[i], false); } FoyYaz("govde");
            FoyAc(4, 2); for (int b = 0; b < 2; b++) { yield return Giy(K(b)); for (int i = 0; i < 4; i++) FoyKare(i, b, yon[i], true); } FoyYaz("yuz");
            for (int b = 0; b < 2; b++)
            {
                var sl = Kisi.Saclar(b); FoyAc(sl.Length, 3);
                for (int s = 0; s < sl.Length; s++) { yield return Giy(K(b, Kisi.TEN_ILK, sl[s])); for (int i = 0; i < 3; i++) FoyKare(s, i, yon[i == 0 ? 0 : i + 1], true); }
                FoyYaz(b == 1 ? "sac_kadin" : "sac_erkek");
            }
            FoyAc(Kisi.RENK.Length, 2); for (int b = 0; b < 2; b++) for (int r = 0; r < Kisi.RENK.Length; r++) { yield return Giy(K(b, r % Kisi.TEN.Length, -1, r)); FoyKare(r, b, 0f, true); } FoyYaz("ten_renk");
            FoyAc(Katalog.T.Length, 2); var tmp = new int[8];
            for (int t = 0; t < Katalog.T.Length; t++)
            {
                var g = (int[])Kayit.giyili.Clone(); int n = Katalog.TakimParca(t, tmp); for (int j = 0; j < n; j++) g[(int)Kayit.P[tmp[j]].kat] = tmp[j];
                yield return Giy(K(1), g); FoyKare(t, 0, 0f, false); FoyKare(t, 1, 180f, false);
            }
            FoyYaz("takim_kadin");
            foreach (var t in root.Ben.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0; Destroy(go);
        }

        // ---------- sevinç ----------
        // Altı sevincin her karesi, menü önizleme döngüsünde (oyundaki SporcuView.Sevinc yolu): erkek varsayılan saç, kadın sarkan üç saç.
        static int SevincParca(int no) { int n = 0; for (int i = 0; i < Kayit.P.Length; i++) if (Kayit.P[i].kat == Kategori.Sevinc && n++ == no) return i; return -1; }
        IEnumerator Sevincler()
        {
            int[,] ks = { { 0, 0 }, { 1, 6 }, { 1, 5 }, { 1, 7 } };
            for (int k = 0; k < 4; k++) for (int no = 0; no < SporcuView.SEVINC_N; no++)
            {
                Kayit.kisi = K(ks[k, 0], Kisi.TEN_ILK, ks[k, 1]); root.Men.TurAc(false, (int)Kategori.Sevinc, SevincParca(no)); yield return Gec(.4f);
                var o = new Klp(); string ad = (ks[k, 0] == 1 ? "kadin_" : "erkek_") + Kisi.SAC[ks[k, 1]] + "_" + no;
                for (int f = 0; f < 54; f++)
                {
                    yield return new WaitForEndOfFrame(); var sv = root.Ben.GetComponentInChildren<SporcuView>(); Olc(sv, o); if (k == 1 && f % 18 == 6) Png("sevinc_" + ad + "_" + f.ToString("00")); yield return null;
                }
                rap.AppendLine("SEVINC " + ad + " " + Ozet(o));
            }
        }
        Rect govde, raket;   // son ölçülen karede ekrandaki yer (0–1)
        void Olc(SporcuView sv, Klp k)
        {
            var nr = new StringBuilder(); int ic = IctenOlc.Olc(sv, root.Cam, nr, out govde, out raket); k.n++; if (ic > 0) { k.ic++; if (ic > k.en) { k.en = ic; k.nerede = nr.ToString().Trim() + " <" + sv.KaynakIz + ">"; } }
            int sc = IctenOlc.SacForma(sv); if (sc > k.sac) k.sac = sc;
        }
        static string Ozet(Klp k) { return "kare " + k.n + " içten " + k.ic + (k.ic > 0 ? " (en çok " + k.en + ": " + k.nerede + ")" : "") + " saç×forma " + k.sac; }

        // Bütün vuruş klipleri (2026-12-23), poz başına altı örnek, iki gövdede ve iki kamerada: maçta seyrek gelen vuruş da ölçülür.
        // Geri çekiş, temas ve bitiş kareleri yakın kamerayla yazılır (fh_…_vurus_*.png).
        static readonly string[] VURUS = { "fh_open:12:7", "fh_topspin:12:7", "fh_slice:10:5", "fh_stretch:8:4", "bh2_drive:12:7", "bh1_slice:10:5", "bh_stretch:8:4", "fh_volley:7:3", "bh_volley:7:3", "overhead:12:7", "serve_flat:20:13", "serve_kick:20:13", "serve_flat_av:20:13", "serve_kick_av:20:13", "serve_slice:20:13", "serve_slice_av:20:13" };   // ad:poz sayısı:temas pozu
        IEnumerator Vuruslar(int beden, int aci)
        {
            Kamera.AciAyarla(aci); Kayit.kisi = K(beden); servisTut = true; root.ZeminSec(1); if (root.Men.Acik) root.MacaGir(); yield return null; root.Giydir(Kayit.giyili); yield return null; yield return null;
            string et = (beden == 1 ? "kadin" : "erkek") + (aci == 0 ? "_genis" : "_yayin");
            foreach (var v in VURUS)
            {
                var p = v.Split(':'); int n = int.Parse(p[1]), hit = int.Parse(p[2]); var o = new Klp(); int el = 0; SporcuView.TurKlip = p[0];
                for (int j = 0; j <= (n - 1) * 6; j++)   // 60 kare/sn: oyunun çizdiği ara kareler de
                {
                    int i = j / 2; bool tam = j % 2 == 0; SporcuView.TurT = j / 60f; yield return null; yield return new WaitForEndOfFrame(); var sv = root.Ben.GetComponentInChildren<SporcuView>(); if (sv == null) continue;
                    Olc(sv, o); if (IctenOlc.El > 0) el++; if (tam && (p[0] == "fh_open" || p[0] == "serve_flat") && i >= hit * 3 && i <= hit * 3 + 6) Yakin(et + "_bitis_" + p[0] + "_" + i.ToString("00"));   // temastan sonra kare kare: raketin yolu
                    if (tam && i % 3 == 0 && (i / 3 == hit - 2 || i / 3 == hit || i / 3 == hit + 2 || i / 3 == n - 2)) { Yakin(et + "_vurus_" + p[0] + "_" + (i / 3).ToString("00")); if (i / 3 == hit) Png(et + "_vurus_oyun_" + p[0]); }
                }
                rap.AppendLine("VURUS " + et + " " + p[0] + " " + Ozet(o) + " iki elli tutuşta el teması " + el);
            }
            SporcuView.TurKlip = null; servisTut = false; yield return null;
        }

        // Servis rutini (SporcuView.Rutin: sektirme, atış, cepten ikinci top) iki gövdede ve iki kamerada, her karede: IctenOlc (kol ve
        // raket, gerçek ağa karşı) ve rutinin kendi kapsül ölçümü (en dar boşluk, cm). Yakın kareler ayrı kamerayla sol önden.
        IEnumerator Servis(int beden, int aci)
        {
            string ad = "servis_" + (beden == 1 ? "kadin" : "erkek") + (aci == 0 ? "_genis" : "_yayin"); Kamera.AciAyarla(aci); Kayit.kisi = K(beden); servisTut = true; SporcuView.EkranOlcum = true;
            SporcuView.SkEl = SporcuView.SkKol = SporcuView.SkTop = SporcuView.CpEl = SporcuView.CpKol = 9f; SporcuView.SkEn = SporcuView.CpEn = "";
            root.ZeminSec(1); if (root.Men.Acik) root.MacaGir(); yield return null; Match M = root.Mac; root.Giydir(Kayit.giyili); yield return null; yield return null; Klp sk = new Klp(), at = new Klp(), cp = new Klp(); int zip = 0;
            for (int d = 0; d < 8 && cp.n == 0; d++)
            {
                for (int f = 0; f < 1200 && !(M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir && M.atisT < 0f); f++) yield return null;
                if (M.faz != Faz.Servis || M.Servisci != 0) break;
                var sv = root.Ben.GetComponentInChildren<SporcuView>(); bool ilk = d == 0; if (sv == null) { rap.AppendLine("SERVIS " + ad + ": sporcu yok"); break; }
                for (int f = 0; f < (ilk ? 200 : 6); f++) { yield return new WaitForEndOfFrame(); Olc(sv, sk); if (sv.SektirK >= 0) zip++; if (ilk && f < 33 && f % 4 == 1) Yakin(ad + "_sektirme_" + f.ToString("00")); if (ilk && (f == 10 || f == 20)) Png(ad + "_oyun_" + f.ToString("00")); yield return null; }
                M.OnTouchDown(); for (int f = 0; f < 90 && M.faz == Faz.Servis && M.atisT < .95f; f++) { yield return new WaitForEndOfFrame(); Olc(sv, at); if (ilk && f % 6 == 2) Yakin(ad + "_atis_" + f.ToString("00")); yield return null; }
                M.SwipeServe(new SwipeInput { dx = 150f, dy = -160, speed = 3f, dist = 220, ms = 60 });   // geç, sert, geniş: hata olasılığı yüksek
                for (int f = 0; f < 240 && float.IsNaN(M.CepT) && !(M.faz == Faz.Ara && M.servisHata == 0); f++) yield return null;
                for (int f = 0; f < 60 && !float.IsNaN(M.CepT); f++) { yield return new WaitForEndOfFrame(); Olc(sv, cp); if (f % 4 == 1) Yakin(ad + "_cep_" + f.ToString("00")); yield return null; }
            }
            // Geç kalan servis (2026-12-28): top düştükten sonra vurulan serviste raket topa değiyor mu, çökerken içten geçme var mı.
            foreach (float gecT in new[] { 1.02f, 1.08f, 1.12f })
            {
                for (int f = 0; f < 1500 && !(M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir && M.atisT < 0f); f++) yield return null;
                var sv = root.Ben.GetComponentInChildren<SporcuView>(); if (M.faz != Faz.Servis || M.Servisci != 0 || sv == null) break;
                var ge = new Klp(); int say = sv.TemasSay; bool vur = false; string ga = ad + "_gec_" + Mathf.RoundToInt(gecT * 100f); float son = -1f; M.OnTouchDown();
                for (int f = 0, v = 0; f < 90 && v < 24; f++)
                {
                    if (!vur && M.faz == Faz.Servis && M.atisT >= gecT - .017f) { son = M.atisT; vur = true; M.SwipeServe(new SwipeInput { dx = 0f, dy = -160, speed = 1.7f, dist = 186, ms = 120 }); }
                    yield return new WaitForEndOfFrame(); if (M.atisT > .8f || vur) { Olc(sv, ge); if (!vur ? f % 4 == 0 : v < 4) Yakin(ga + "_" + f.ToString("00")); } if (vur) v++; yield return null;
                }
                rap.AppendLine("GECSERVIS " + ad + " atış " + son.ToString("0.00") + " sn: raket kafası–top " + (sv.TemasSay > say ? sv.TemasUzak.ToString("0.00") : "-") + " m | " + Ozet(ge));
            }
            servisTut = false; System.Func<float, string> cm = v => (v * 100f).ToString("0.0");
            rap.AppendLine("SERVIS " + ad + " | sektirme " + Ozet(sk) + " (top sekerken " + zip + ") | atış " + Ozet(at) + " | cep " + Ozet(cp) + " | kapsül cm: sektirme el " + cm(SporcuView.SkEl) + " kol " + cm(SporcuView.SkKol) + " top " + cm(SporcuView.SkTop) + "; cep el " + cm(SporcuView.CpEl) + " kol " + cm(SporcuView.CpKol));
        }
        // Rakibin servis rutini (2026-12-23, Core/ServisRutini.cs, #73): kadronun uçları (en alçak ve hızlı, en eğik, en yüksek, en uzun) iki
        // gövdeli rakipte ve iki kamerada, rutinin ve atışın her karesinde. Arkadaş maçında rakip kadın olabilir.
        static readonly Rutin[] UC = { new Rutin(3, 2, .75f, 0f, 12f), new Rutin(2, 2, .75f, 0f, 15f), new Rutin(1, 1, 1.05f, .35f, 3f), new Rutin(3, 3, .92f, .25f, 8f) };
        IEnumerator RakipServis(int beden, int aci)
        {
            string ad = "rakip_servis_" + (beden == 1 ? "kadin" : "erkek") + (aci == 0 ? "_genis" : "_yayin"); Kamera.AciAyarla(aci); servisTut = false; SporcuView.EkranOlcum = true;   // benim servisimi Bot atar: TurSayi ancak rallide işlenir (r230: tutulunca rakibin servisine hiç geçilmedi)
            SporcuView.SkEl = SporcuView.SkKol = SporcuView.SkTop = 9f; root.ZeminSec(1); if (root.Men.Acik) root.MacaGir(); yield return null;
            Match M = root.Mac; M.stil.rutin = UC[0]; root.Rakip.KisiKur(K(beden)); root.Rakip.Giy(GameRoot.Cozumle(Kayit.giyili)); yield return null; yield return null;
            for (int g = 0; g < 8 && M.Servisci == 0 && M.faz != Faz.Bitti; g++)
            {
                for (int f = 0; f < 600 && !(M.faz == Faz.Servis && M.ServisHazir); f++) yield return null;
                if (M.Servisci != 0) break; int kes = M.Kesme; M.TurSayi(0); for (int f = 0; f < 600 && M.Kesme == kes && M.faz != Faz.Bitti; f++) yield return null;
            }
            int kn = 0; float kt = 0f, ke = 0f;
            for (int i = 0; i < UC.Length && M.Servisci == 1 && M.faz != Faz.Bitti; i++)
            {
                var o = new Klp(); int zip = 0; var sv = root.Rakip.GetComponentInChildren<SporcuView>(); if (sv == null || sv.Beden != beden) { rap.AppendLine("SERVIS " + ad + ": gövde kurulamadı"); break; }
                for (int f = 0; f < 600 && float.IsNaN(M.RakipRutinT); f++) yield return null;
                for (int f = 0; f < 150 && M.faz == Faz.Servis && M.Servisci == 1; f++)
                {
                    yield return new WaitForEndOfFrame(); Olc(sv, o); if (sv.SektirK >= 0) { if (zip++ == 8) Png(ad + "_" + i); }
                    var ben = root.Ben.GetComponentInChildren<SporcuView>(); float d = ben != null ? ben.SolElSap() : -1f; if (d >= 0f) { kn++; kt += d; ke = Mathf.Max(ke, d); }   // karşılayan benim: sol el sapta mı
                    if (i == 0 && f == 40) { Yakin(ad + "_karsilama_on", new Vector3(-1.0f, 1.25f, 1.9f), 1.0f, 34f); Yakin(ad + "_karsilama_arka", new Vector3(1.5f, 1.5f, -1.7f), 1.0f, 34f); }
                    yield return null;
                }
                rap.AppendLine("SERVIS " + ad + " bakış " + sv.Bakis.ToString("0.00") + " rutin " + UC[i].sayi + "×" + UC[i].bel.ToString("0.00") + " eğim " + UC[i].egil.ToString("0") + " | " + Ozet(o) + " (top sekerken " + zip + ")");
                if (i + 1 < UC.Length) { M.stil.rutin = UC[i + 1]; int kes = M.Kesme; M.TurSayi(i % 2); for (int f = 0; f < 600 && M.Kesme == kes && M.faz != Faz.Bitti; f++) yield return null; }
            }
            rap.AppendLine("TUTUS " + ad + " karşılayan duruş kare " + kn + ", sol el–sap uzaklığı ort " + (kn > 0 ? kt / kn : 0f).ToString("0.0") + " en çok " + ke.ToString("0.0") + " cm");
            if (M.Servisci != 1) rap.AppendLine("SERVIS " + ad + ": rakibin servisine geçilemedi");
            System.Func<float, string> cm = v => (v * 100f).ToString("0.0"); rap.AppendLine("SERVIS " + ad + " kapsül cm: el " + cm(SporcuView.SkEl) + " kol " + cm(SporcuView.SkKol) + " top " + cm(SporcuView.SkTop));
            root.Rakip.KisiKur(Kisi.Ilk); root.Rakip.Giy(GameRoot.Cozumle(Kayit.giyili));
        }
        // Servisin yarısı (2026-12-26, yasin: "servis vuruş anında oyuncunun raket tutuş vücut ve bacakların duruşu servis kullandığı alana uygun durmalı"):
        // sağdan ve soldan, ben ve rakip, iki kamerada. Oyunun kendi karelerinde ölçülür: omuz çizgisinin taban çizgisine açısı (başta, kupada, temasta;
        // + = servisçinin soluna açık), ön ayak ucunun çizgiye uzaklığı (vuruşa kadar en az, + = çizginin gerisinde), atışta ayağın kayması, temasta raket–top,
        // içten geçme. Kareler: duruş, kupa, temas, iniş; oyun kamerası ve servisçinin arkasından yakın kamera.
        IEnumerator Yari(int beden, int aci)
        {
            string et = (beden == 1 ? "kadin" : "erkek") + (aci == 0 ? "_genis" : "_yayin"); Kamera.AciAyarla(aci); Kayit.kisi = K(beden); servisTut = false; rng = new System.Random(3);
            root.ZeminSec(1); if (root.Men.Acik) root.MacaGir(); yield return null; Match M = root.Mac; root.Giydir(Kayit.giyili); root.Rakip.KisiKur(K(beden)); root.Rakip.Giy(GameRoot.Cozumle(Kayit.giyili)); yield return null; yield return null;
            var alindi = new HashSet<string>(); int ks0 = M.Kesme; for (int f = 0; f < 900 && M.Kesme == ks0 && M.faz != Faz.Bitti; f++) { if (M.faz == Faz.Ralli) M.TurSayi(0); yield return null; }   // gövde değişti: yeni servisten başla
            for (int g = 0; g < 14 && alindi.Count < 4 && M.faz != Faz.Bitti; g++)
            {
                for (int f = 0; f < 900 && !(M.faz == Faz.Servis && M.ServisHazir); f++) yield return null;
                if (M.faz != Faz.Servis) break;
                int kim = M.Servisci; bool sag = M.ServisSagdan; string ad = "yari_" + et + (kim == 0 ? "_ben" : "_rakip") + (sag ? "_sag" : "_sol"); bool yaz = alindi.Add(ad);
                var pv = kim == 0 ? root.Ben : root.Rakip; var sv = pv.GetComponentInChildren<SporcuView>(); if (sv == null) { rap.AppendLine("YARI " + ad + ": sporcu yok"); break; }
                float sg = kim == 0 ? 1f : -1f, cizgi = Kit.W(0f, kim == 0 ? Court.L : 0f, 0f).z, uc = 9f, kay = 0f, o0 = Omuz(sv, sg), oK = 0f, oT = 0f; Transform tl = Kem(sv, "ball_l"), fl = Kem(sv, "foot_l"); Vector3 a0 = tl.position; int ts = sv.TemasSay, son = -1, kn = 0; bool kupa = false, vur = false; string klip = ""; var o = new Klp(); Transform kalca = Kem(sv, "pelvis"); Vector3 h0 = Vector3.zero; float inis = 0f, adimMax = 0f; int adimF = 0;
                for (int f = 0; f < 420; f++)
                {
                    yield return new WaitForEndOfFrame(); if (M.faz == Faz.Servis || vur) Olc(sv, o); kn++;
                    if (yaz && f == 0) YariKare(ad + "_1durus", sv, sg);
                    if (!vur && M.faz == Faz.Servis)   // vuruştan sonra atisT sıfırlanır, sıçrayan ayak kayma sayılmasın
                    {
                        Vector3 yon = tl.position - fl.position; yon.y = 0f; Vector3 ucu = tl.position + yon.normalized * .10f; if (tl.position.y < a0.y + .03f) uc = Mathf.Min(uc, (cizgi - ucu.z) * sg);   // yalnız yere basan ayak: sıçrarken çizgiyi geçmek serbest
                        if (M.atisT < .36f) { Vector3 d = tl.position - a0; d.y = 0f; kay = Mathf.Max(kay, d.magnitude); }
                        if (!kupa && M.atisT >= .22f) { kupa = true; oK = Omuz(sv, sg); if (yaz) YariKare(ad + "_2kupa", sv, sg); }
                    }
                    if (!vur && sv.TemasSay != ts) { vur = true; son = f + 4; oT = Omuz(sv, sg); klip = sv.KaynakIz; if (yaz) YariKare(ad + "_3temas", sv, sg); }
                    if (vur && f == son) { inis = (tl.position.z - cizgi) * sg; if (yaz) YariKare(ad + "_4inis", sv, sg); }
                    if (vur) { Vector3 h = kalca.position; h.y = 0f; if (f > son - 4) { float s = (h - h0).magnitude; if (s > adimMax) { adimMax = s; adimF = f - son; } } h0 = h; if (f >= son + 12) break; }
                    if (!vur && M.faz == Faz.Ara) break;
                    yield return null;
                }
                if (yaz) rap.AppendLine("YARI " + ad + " klip " + klip + " | omuz ° başta " + o0.ToString("0") + " kupa " + oK.ToString("0") + " temas " + oT.ToString("0") + " | ayak ucu–çizgi en az " + (uc * 100f).ToString("0.0") + " cm, atışta ayak kayması " + (kay * 100f).ToString("0.0") + " cm | raket–top " + sv.TemasUzak.ToString("0.00") + " m | iniş ayağı çizginin " + (inis * 100f).ToString("0") + " cm önünde, sonra gövde en çok " + (adimMax * 50f).ToString("0.0") + " cm/kare (inişten " + adimF * 2 + " kare sonra) | " + Ozet(o));
                int kes = M.Kesme; for (int f = 0; f < 900 && M.Kesme == kes && M.faz != Faz.Bitti; f++) { if (f % 10 == 0 && M.faz == Faz.Ralli) M.TurSayi(kim == 0 && alindi.Contains("yari_" + et + "_ben_sol") ? 0 : g % 2); yield return null; }
            }
            if (alindi.Count < 4) rap.AppendLine("YARI " + et + ": yalnız " + alindi.Count + " servis yakalandı");
            root.Rakip.KisiKur(Kisi.Ilk); root.Rakip.Giy(GameRoot.Cozumle(Kayit.giyili));
        }
        static Transform Kem(SporcuView sv, string ad) { foreach (var t in sv.Model.GetComponentsInChildren<Transform>(true)) if (t.name == ad) return t; return null; }
        // Omuz çizgisinin yönü (°): 0 = göğüs fileye, eksi = sağa kapalı (yan duruş), artı = sola açılmış.
        static float Omuz(SporcuView sv, float sg) { Vector3 v = (Kem(sv, "upperarm_r").position - Kem(sv, "upperarm_l").position) * sg; return Mathf.Atan2(v.z, v.x) * Mathf.Rad2Deg; }
        void YariKare(string ad, SporcuView sv, float sg)
        {
            Png(ad + "_oyun"); Vector3 p = sv.transform.position; p.y = 0f;
            Yakin(ad + "_arka", new Vector3(.9f * sg, 1.7f, -4.6f * sg), 1.35f, 34f, p); Yakin(ad + "_yan", new Vector3(5.4f * sg, 1.5f, 0f), 1.45f, 34f, p + new Vector3(0f, 0f, .7f * sg));
        }
        Camera yk; RenderTexture yrt; Texture2D yt;
        void Yakin(string ad) { Yakin(ad, new Vector3(-2.1f, 1.4f, 2.9f), .95f, 34f); }
        void Yakin(string ad, Vector3 goz, float bakis, float fov) { var a = root.Mac.me; Yakin(ad, goz, bakis, fov, Kit.W(a.x, a.y, 0f)); }
        void Yakin(string ad, Vector3 goz, float bakis, float fov, Vector3 p)
        {
            if (yk == null) { yk = new GameObject("servis_kamera").AddComponent<Camera>(); yk.enabled = false; yk.fieldOfView = 34f; yrt = new RenderTexture(EN, BOY, 24) { antiAliasing = 4 }; yk.targetTexture = yrt; yt = new Texture2D(EN, BOY, TextureFormat.RGB24, false); yk.cullingMask = ~0; }
            yk.fieldOfView = fov; yk.transform.position = p + goz; yk.transform.LookAt(p + new Vector3(0f, bakis, 0f)); yk.Render();
            var once = RenderTexture.active; RenderTexture.active = yrt; yt.ReadPixels(new Rect(0, 0, EN, BOY), 0, 0); yt.Apply(); RenderTexture.active = once; File.WriteAllBytes(Path.Combine(dir, ad + ".png"), yt.EncodeToPNG());
        }

        // Maç sonu çekimi (Core/SonCekim.cs) kadın oyuncuyla: yakın planda yüz, kol ve sarkan saç. Yöntem MacSonuTuru.Oyna'nın aynısı.
        IEnumerator MacSonu(int sac, int sevinc, bool final, int aci)
        {
            string ad = "macsonu_kadin_" + Kisi.SAC[sac] + (aci == 0 ? "_genis" : "_yayin"); Kamera.AciAyarla(aci); Kayit.kisi = K(1, Kisi.TEN_ILK, sac); Kayit.giyili[(int)Kategori.Sevinc] = SevincParca(sevinc); Match M = null;
            for (int d = 0; d < 8 && (M == null || !M.skor.MacBitti || M.skor.MacKazanan != 0); d++)
            {
                root.ZeminSec(1); if (root.Men.Acik) root.MacaGir(); yield return null; M = root.Mac; root.Giydir(Kayit.giyili); M.o.final = final; M.TurMacSayisi(0); yield return Gec(.5f);
                for (float t = 0; t < 40f && !M.skor.MacBitti; t += 1f / 30f)
                {
                    if (M.faz == Faz.Ralli && M.ralli >= 3 && M.sonVuran == 0 && M.b.y < 1.5f) M.TurSayi(0); if (M.skor.MacBitti) break;
                    if (M.faz == Faz.Servis && (M.skor.MacNoktaMaske & 1) == 0) M.TurMacSayisi(0); yield return null;
                }
            }
            if (M == null || !M.skor.MacBitti || M.skor.MacKazanan != 0) { rap.AppendLine("MACSONU " + ad + ": yakalanamadı"); yield break; }
            var o = new Klp(); int yakin = 0, bant = 0; float ust = -9f, alt = 9f, sol = 9f, sag = -9f, rust = -9f, rsol = 9f, rsag = -9f;
            for (int f = 0; f < 240 && M.faz != Faz.Bitti; f++)
            {
                yield return new WaitForEndOfFrame(); var sv = root.Ben.GetComponentInChildren<SporcuView>(); Olc(sv, o); if (f % 12 == 6) Png(ad + "_" + f.ToString("000"));
                if (SonCekim.Plan(M) != SonPlan.Genel)
                {   // kadraj (MacSonuTuru ile aynı ölçü): gövde ve raketin ekrandaki yeri 0–1, "MAÇ" bandı yüzün üstüne geliyor mu
                    yakin++; ust = Mathf.Max(ust, govde.yMax); alt = Mathf.Min(alt, govde.yMin); sol = Mathf.Min(sol, govde.xMin); sag = Mathf.Max(sag, govde.xMax); rust = Mathf.Max(rust, raket.yMax); rsol = Mathf.Min(rsol, raket.xMin); rsag = Mathf.Max(rsag, raket.xMax);
                    var hud = root.HudG; var b = hud.BantAlan; Transform bas = null; foreach (var t in sv.Model.GetComponentsInChildren<Transform>(true)) if (t.name == "head") { bas = t; break; }
                    if (bas != null && hud.BantT >= 0f && b.height > 1f && Screen.height - root.Cam.WorldToScreenPoint(bas.position + Vector3.up * .24f).y < b.yMax) bant++;
                }
                yield return null;
            }
            rap.AppendLine("MACSONU " + ad + " " + Ozet(o) + " | yakın kare " + yakin + " gövde üst " + ust.ToString("0.00") + " alt " + alt.ToString("0.00") + " yan " + sol.ToString("0.00") + ".." + sag.ToString("0.00") + " raket üst " + rust.ToString("0.00") + " yan " + rsol.ToString("0.00") + ".." + rsag.ToString("0.00") + " bant×yüz " + bant);
        }

        // ---------- maç ----------
        class Klp { public int n, ic, en, sac; public string nerede = ""; }
        IEnumerator Mac(int beden, int aci)
        {
            string et = (beden == 1 ? "kadin_" : "erkek_") + (aci == 0 ? "genis" : "yayin"); Kamera.AciAyarla(aci); Kayit.kisi = K(beden); rng = new System.Random(7); int sev = 0;
            var kl = new SortedDictionary<string, Klp>(System.StringComparer.Ordinal); var uz = new List<float>(); var uzR = new List<float>(); var topR = new List<float>(); var kure = root.GetComponentInChildren<BallView>(true).transform.Find("kure"); int tSay = -1, rSay = -1, son = -1, png = 0, sevKare = 0; Faz of = Faz.Bitti; float pngT = -9f; Match M = null; var tutN = new int[2]; var tutT = new float[2]; var tutE = new float[2];
            for (float t = 0f; t < MAC_SN; t += 1f / 30f)
            {
                if (M == null || M.faz == Faz.Bitti) { root.ZeminSec(1); if (root.Men.Acik) root.MacaGir(); yield return null; M = root.Mac; root.Giydir(Kayit.giyili); of = Faz.Bitti; }
                if (M.faz == Faz.Servis && of != Faz.Servis) { int n = 0; for (int i = 0; i < Kayit.P.Length; i++) if (Kayit.P[i].kat == Kategori.Sevinc && n++ == sev % 6) Kayit.giyili[(int)Kategori.Sevinc] = i; sev++; root.Giydir(Kayit.giyili); }
                of = M.faz; yield return new WaitForEndOfFrame();
                var sv = root.Ben.GetComponentInChildren<SporcuView>(); bool vurdu = M.sonVuran == 0 && son == 1; son = M.sonVuran;
                // Raket–top (2026-12-23): raketin temasa girdiği karede (SporcuView.GIRIS sonrası) kafa merkezi ile temas noktası; top o ana kadar orada çizilir (BallView.VURUS_TUT).
                var rv = root.Rakip.GetComponentInChildren<SporcuView>();
                if (sv.TemasSay != tSay) { tSay = sv.TemasSay; if (tSay > 0) { uz.Add(sv.TemasUzak); if (png < 40 && t - pngT > 1.2f) { pngT = t; Png("mac_" + et + "_" + (png++).ToString("00") + "_temas_" + M.me.klip); } } }
                if (rv != null && rv.TemasSay != rSay) { bool ilk = rSay < 0 || M.sonVuran != 1; rSay = rv.TemasSay; if (rSay > 0 && !ilk) { uzR.Add(rv.TemasUzak); if (!rv.ServisVurdu) topR.Add((rv.RaketKafa - kure.position).magnitude); } }   // topR: çizilen top ile raket (2026-12-29)
                // Hazır ve karşılama duruşu (2026-12-24, yasin: "Karşılama pozisyonunda raket el ve diğer el sporun doğasına uygun olmalı"): sol elin orta
                // parmağı sap eksenine ne kadar yakın (cm); iki oyuncuda da. Karşılama: RakipServis.
                foreach (var h in new[] { sv, rv }) if (h != null) { float d = h.SolElSap(); if (d >= 0f) { int q = h == sv ? 0 : 1; tutN[q]++; tutT[q] += d; tutE[q] = Mathf.Max(tutE[q], d); } }
                bool sevinc = M.faz == Faz.Ara && Time.frameCount > 0;
                if ((Time.frameCount & 1) == 0 || vurdu)
                {
                    string ad = sevinc ? "ara_sevinc" + (sev + 5) % 6 : M.me.klip ?? "?"; Klp k; if (!kl.TryGetValue(ad, out k)) kl[ad] = k = new Klp();
                    Olc(sv, k);
                    if (rv != null && !sevinc && M.faz == Faz.Ralli) { ad = "rakip_" + (M.op.klip ?? "?"); if (!kl.TryGetValue(ad, out k)) kl[ad] = k = new Klp(); Olc(rv, k); }
                }
                if (sevinc) { if (++sevKare % 14 == 0 && png < 40) { Png("mac_" + et + "_" + (png++).ToString("00") + "_sevinc" + (sev + 5) % 6); } }
                else if (vurdu && t - pngT > 2.5f && png < 40) { pngT = t; Png("mac_" + et + "_" + (png++).ToString("00") + "_" + M.me.klip); }
                yield return null;
            }
            float ort = 0f, enb = 0f; foreach (var u in uz) { ort += u; enb = Mathf.Max(enb, u); }
            float ortR = 0f, enbR = 0f; foreach (var u in uzR) { ortR += u; enbR = Mathf.Max(enbR, u); } rap.AppendLine("MAC " + et + " rakip vuruş " + uzR.Count + ", raket kafası–top uzaklığı ort " + (uzR.Count > 0 ? ortR / uzR.Count : 0f).ToString("0.00") + " en çok " + enbR.ToString("0.00") + " m");
            float ortT = 0f, enbT = 0f; int uzakT = 0; foreach (var u in topR) { ortT += u; enbT = Mathf.Max(enbT, u); if (u > .2f) uzakT++; } rap.AppendLine("MAC " + et + " rakip temas karesi " + topR.Count + ", çizilen top–raket ort " + (topR.Count > 0 ? ortT / topR.Count : 0f).ToString("0.00") + " en çok " + enbT.ToString("0.00") + " m, 20 cm üstü " + uzakT);
            for (int q = 0; q < 2; q++) rap.AppendLine("TUTUS " + et + (q == 0 ? "" : " rakip") + " hazır duruş kare " + tutN[q] + ", sol el–sap uzaklığı ort " + (tutN[q] > 0 ? tutT[q] / tutN[q] : 0f).ToString("0.0") + " en çok " + tutE[q].ToString("0.0") + " cm");
            rap.AppendLine("KESİM " + et + " " + SporcuView.KesimIz);
            rap.AppendLine("MAC " + et + " vuruş " + uz.Count + ", raket kafası–top uzaklığı ort " + (uz.Count > 0 ? ort / uz.Count : 0f).ToString("0.00") + " en çok " + enb.ToString("0.00") + " m");
            foreach (var kv in kl) rap.AppendLine("  " + kv.Key + " " + Ozet(kv.Value));
        }

        void Png(string ad)
        {
            if (tex == null || tex.width != Screen.width || tex.height != Screen.height) { if (tex != null) Destroy(tex); tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false); }
            tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); tex.Apply(); File.WriteAllBytes(Path.Combine(dir, ad + ".png"), tex.EncodeToPNG());
        }
    }
}
