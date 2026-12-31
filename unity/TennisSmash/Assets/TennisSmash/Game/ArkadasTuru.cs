// Arkadaş maçı turu (2026-12-22, Game/Menu.Arkadas.cs, GameRoot.Arkadas.cs). Uzun ekran turundan ayrı ve kısa: `-tsarkadas <klasör>`.
// Saat kareye kilitli (MacSonuTuru / VideoTuru yöntemi: 30 kare/sn), yazılım GL yavaş olsa da maç oyun hızında akar.
//  • Menü kareleri: ana ekran (üç düğme) ve Arkadaş ekranı beş boyda, iki dilde; boş liste, dolu liste, hata iletisi, silme sorusu.
//    Her karede Menu.TurCakisma: taşan yazı ve kesişen kardeş öğe sayısı 0 olmalı.
//  • Maç kareleri: iki kamera açısı, dört boy; Hud.CakismaRaporu, rakip adının skor kutusuna sığması, rakibin ekrandaki yeri.
//  • Online kuralı: maç boyunca saat hiç yavaşlamaz ve donmaz, taraf değişimi arası çıkmaz (kare sayılır). Maç sonu paneli ve
//    arkadaş ekranına dönüş; dönünce kariyer (turnuva, tur, geçmiş) değişmemiş olmalı.
// Yalnız argümanla açılır; mağaza derlemesinde hiç çalışmaz, kalıcı kayda dokunmaz (Kayit.gecici).
using System.Collections;
using System.IO;
using System.Text;
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public class ArkadasTuru : MonoBehaviour
    {
        string dir; GameRoot root; readonly StringBuilder rap = new StringBuilder(); readonly System.Random rng = new System.Random(5); int bulgu, macKare, yavasKare, araKare; bool birak, servisTut;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs(); string d = null; for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-tsarkadas") d = a[i + 1];
            if (d == null) return; var g = new GameObject("arkadas_turu"); g.AddComponent<ArkadasTuru>().dir = d; DontDestroyOnLoad(g);
        }
        void Awake() { QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; Time.captureFramerate = 30; Saat.Sabit = true; SporcuView.HepTam = true; }   // içten geçme tam ağda ölçülür

        void Bot(Match M)
        {
            if (M.o.online) { macKare++; if (M.zamanK != 1f || M.Donma > 0f) yavasKare++; if (M.Degisim) araKare++; }
            if (!servisTut && M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir) M.SwipeServe(new SwipeInput { dx = (float)(rng.NextDouble() * 120 - 60), dy = -160, speed = 1.7f, dist = 186, ms = 120 });
            if (!birak && M.faz == Faz.Ralli && M.sonVuran == 1 && M.HitWindow() && (float.IsNaN(M.BenKalan) || M.BenKalan <= .02f)) M.SwipeShot(new SwipeInput { dx = (float)(rng.NextDouble() * 180 - 90), dy = -146, speed = 1.33f, dist = 200, ms = 150 });
        }

        static ArkadasKod Kod(int kimlik, string ad, int seviye, int takim, int sevinc, Vurus cok, int pay, int file)
        {
            var k = new ArkadasKod { kimlik = kimlik, mac = 9, ad = ad, seviye = seviye, tarz = new TarzSayac().Ozet() }; k.tarz.vurus[(int)cok] = pay; k.tarz.file = file; k.tarz.serit[0, 0] = 20; k.tarz.servisYon[0] = 20;
            for (int i = 0; i < 6; i++) for (int j = 0; j < Kayit.P.Length; j++) if ((int)Kayit.P[j].kat == i && Kayit.P[j].bastan) { k.giyili[i] = j; break; }
            for (int i = 0; i < Kayit.P.Length; i++) if (Kayit.P[i].takim == takim) k.giyili[(int)Kayit.P[i].kat] = i;
            return k;
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir);
            yield return null; root = FindFirstObjectByType<GameRoot>(); if (root == null) { File.WriteAllText(Path.Combine(dir, "rapor.txt"), "GameRoot yok\n"); Application.Quit(1); yield break; }
            GameRoot.Bot = Bot; Kayit.gecici = true; Kayit.Yukle(); Kayit.I.xp = 760; Kayit.I.top = 1240; Kayit.I.mac = 7; Kayit.G.Tohum(7, 4, 0); Hud.PtZorla = 1f;
            root.AcilisKapat(); yield return Gec(1f); int a0 = Kamera.Aci; var D = Kayit.AD;

            // Boş liste ve tarzsız oyuncu.
            yield return Ekran("390_bos_tr", 390, 845, Lisan.Turkce, 0f);
            // Dolu liste: kısa, uzun ve boşluklu adlar; aradaki skorlar.
            D.ad = "Yasin"; D.kimlik = 4242; var ts = new TarzSayac(); for (int i = 0; i < 60; i++) ts.Vurdu(i % 3 == 0 ? Vurus.Sert : Vurus.Topspin, i % 2 == 0, i % 2 == 0 ? -.8f : .45f, -1f); for (int i = 0; i < 12; i++) ts.Servis(.7f, .5f, false); D.tarz.MacEkle(ts);
            var kodlar = new[] { Kod(1, "Muhammed A", 14, 3, 0, Vurus.Slice, 26, 6), Kod(2, "Ece", 5, 1, 0, Vurus.Kisa, 9, 4), Kod(3, "Wolfgang W", 28, 5, 0, Vurus.Sert, 24, 14) };
            { var e = Kisi.Ilk; e.beden = Kisi.KADIN; e.ten = 1; e.renk = 4; kodlar[1].kisi = e.Kod(); var w = Kisi.Ilk; w.ten = 5; w.renk = 1; kodlar[2].kisi = w.SacSec(4).Kod(); }   // Ece kadın, Wolfgang koyu ten ve örgü
            Arkadas k; foreach (var c in kodlar) ArkadasKayit.Ekle("Merhaba\n" + c.Yaz(), out k);
            ArkadasDefter.MacYaz(D.Bul(1), true, 2, 1); ArkadasDefter.MacYaz(D.Bul(1), false, 0, 2); ArkadasDefter.MacYaz(D.Bul(3), false, 1, 2);
            rap.AppendLine("mesaj: " + ArkadasKayit.Mesaj().Replace("\n", " / "));
            int[,] boy = { { 390, 845 }, { 375, 667 }, { 440, 956 }, { 320, 568 }, { 768, 1024 } };
            foreach (var dil in new[] { Lisan.Turkce, Lisan.Ingilizce })
                for (int b = 0; b < boy.GetLength(0); b++)
                {
                    string et = boy[b, 0] + (dil == Lisan.Turkce ? "_tr" : "_en"); Dil.Secili = dil; Screen.SetResolution(boy[b, 0], boy[b, 1], false); yield return Gec(.4f);
                    root.Men.Ac(Menu.Ekran.Ana); yield return Gec(.4f); yield return MenuCek("ana_" + et);
                    root.Men.Ac(Menu.Ekran.Arkadas); yield return Gec(.4f); yield return MenuCek("arkadas_" + et);
                    root.Men.TurArkadasKaydir(260f); yield return Gec(.2f); yield return MenuCek("arkadas_liste_" + et);
                }
            Dil.Secili = Lisan.Turkce; Screen.SetResolution(390, 845, false); yield return Gec(.4f); root.Men.Ac(Menu.Ekran.Arkadas); yield return Gec(.3f);
            root.Men.TurKodEkle("Akşam maç var mı?"); yield return Gec(.2f); yield return MenuCek("ileti_kod_yok");
            root.Men.TurKodEkle(kodlar[0].Yaz().Substring(0, 30)); yield return Gec(.2f); yield return MenuCek("ileti_eksik");
            root.Men.TurKodEkle(Kod(8, "Deniz", 9, 2, 0, Vurus.Topspin, 20, 5).Yaz()); yield return Gec(.2f); yield return MenuCek("ileti_eklendi");

            // Maç: iki kamera, dört boy, üç arkadaş.
            string kar0 = Kayit.K.Kaydet(); int gal0 = D.Bul(1).Oynanan;
            int[,] mb = { { 390, 845, 0 }, { 440, 956, 0 }, { 375, 667, 0 }, { 390, 845, 0 }, { 440, 956, 0 }, { 320, 568, 0 }, { 390, 845, 0 }, { 440, 956, 0 }, { 390, 845, 1 }, { 440, 956, 1 }, { 375, 667, 1 }, { 320, 568, 1 } };
            for (int i = 0; i < mb.GetLength(0); i++)
            {
                Kamera.AciAyarla(mb[i, 2]); Screen.SetResolution(mb[i, 0], mb[i, 1], false); yield return Gec(.3f);
                var ar = D.Bul(1 + i % 3); root.ArkadasOyna(ar, i % 3, false); yield return Gec(.4f); string et = mb[i, 0] + (mb[i, 2] == 1 ? "_yayin_" : "_genis_") + (i + 1);
                yield return MacCek("mac_servis_" + et);
                if (i > 99) yield return IpucuOlc(et);
                for (float t = 0; t < 12f && !(root.Mac.faz == Faz.Ralli && root.Mac.ralli >= 2); t += 1f / 30f) yield return null;
                yield return MacCek("mac_ralli_" + et);
                if (i > 99) yield return RakipOlc(ar.kod, et);
                yield return BantOlc(et);
            }
            // Son maçı bitir: sayı arasında skor maç sayısına getirilir, bot oynar. Panel, rövanş ve dönüş.
            Kamera.AciAyarla(1); Screen.SetResolution(390, 845, false); yield return Gec(.3f); root.ArkadasOyna(D.Bul(1), 1, false);
            for (int m = 0; m < 2; m++)
            {
                var M = root.Mac; int kim = m == 0 ? 0 : 1; birak = m == 1;   // ikinci maçı arkadaş alsın: bot topa vurmaz
                for (float t = 0; t < 150f && M.faz != Faz.Bitti; t += 1f / 30f)
                { if (M.faz == Faz.Ara && !M.skor.MacBitti && (M.skor.MacNoktaMaske & (1 << kim)) == 0) for (int i = 0; i < 40 && !M.skor.MacBitti && (M.skor.MacNoktaMaske & (1 << kim)) == 0; i++) M.skor.SayiVer(kim); yield return null; }
                yield return Gec(1.2f); yield return MenuCek("mac_sonu_" + (m + 1)); rap.AppendLine("maç sonu " + (m + 1) + ": bitti " + (M.faz == Faz.Bitti) + ", kazanan " + M.skor.MacKazanan + ", kurdele '" + root.Men.odulArkadas + "'");
                if (m == 0) { root.Men.YenidenIstendi(); yield return Gec(.4f); rap.AppendLine("rövanş: arkadaş maçı " + root.ArkadasMaci + ", online " + root.Mac.o.online); }
            }
            birak = false; root.Men.DevamIstendi(); yield return Gec(.5f); yield return MenuCek("donus_arkadas");
            Say(Kayit.K.Kaydet() == kar0 && !root.ArkadasMaci && D.Bul(1).Oynanan == gal0 + 2 && !root.Mac.o.online, "kariyer değişmedi, iki maç arkadaşa yazıldı (" + gal0 + " → " + D.Bul(1).Oynanan + "), sıradaki maç kariyer");
            root.MacaGir(); yield return Gec(.6f); yield return MacCek("kariyer_rakibi");
            Say(yavasKare == 0 && araKare == 0 && macKare > 300, "online: " + macKare + " kare, yavaş " + yavasKare + ", taraf arası " + araKare);
            // Turnuva ipucu (GameRoot.SonrakiIpucu) dil değişince bir kez hazır cümleyle yeniden sorulur; bu işten önce de vardı, yazılır ama sayılmaz.
            // Arkadaş adları çevrilmez: ipucu ölçümü maç içinde dil değiştirdiği için sözlüğe sorulurlar.
            var adlar = new System.Collections.Generic.HashSet<string>(); foreach (var c in kodlar) { adlar.Add(c.ad); adlar.Add(c.ad.Split(' ')[0]); }
            foreach (var e in Dil.Eksik) { if (adlar.Contains(e)) continue; if (!e.EndsWith("\nOynamak için dokun")) bulgu++; rap.AppendLine("  eksik çeviri: " + e.Replace("\n", " / ")); }
            Kamera.AciAyarla(a0); rap.AppendLine("arkadas bitti, bulgu " + bulgu); Yaz(); Application.Quit(0);
        }

        IEnumerator Ekran(string ad, int w, int h, Lisan dil, float y)
        { Dil.Secili = dil; Screen.SetResolution(w, h, false); yield return Gec(.4f); root.Men.Ac(Menu.Ekran.Arkadas); yield return Gec(.4f); if (y > 0f) root.Men.TurArkadasKaydir(y); yield return Gec(.2f); yield return MenuCek("arkadas_" + ad); }
        IEnumerator MenuCek(string ad) { yield return Cek(ad); string c = root.Men.TurCakisma(); Say(c == "taşma yok", ad + ": " + c); }
        IEnumerator MacCek(string ad)
        {
            yield return Cek(ad); var o = root.HudG.RakipAdOlcu(); string c = root.HudG.CakismaRaporu(); var M = root.Mac;
            Vector3 b = root.Cam.WorldToScreenPoint(Kit.W(M.op.gx, M.op.gy, 1.8f)), a = root.Cam.WorldToScreenPoint(Kit.W(M.op.gx, M.op.gy, 0f)); bool ic = b.x > 0 && b.x < Screen.width && a.y > 0 && b.y < Screen.height;
            Say(c.StartsWith("çakışma yok") && o.x <= o.y + 1f && ic, ad + ": ad '" + M.stil.ad + "' " + o.x.ToString("0") + "/" + o.y.ToString("0") + " pt, rakip boyu " + (b.y - a.y).ToString("0") + " px, ekranda " + ic + ", " + c);
        }
        // İpucu kutusu (2026-12-29, yasin: "Kort ortasında"): en uzun ipuçları iki dilde; kutu servis beklenirken hiçbir göstergeye, oyuncuya ve
        // rakibe değmez, top oyuna girdikten sonraki hiçbir karede açık değildir.
        IEnumerator IpucuOlc(string et)
        {
            string[] dn = { "tr", "en" }; var dil = new[] { Lisan.Turkce, Lisan.Ingilizce }; int kare = 0, ben = 0, op = 0, rallide = 0; string ck = ""; servisTut = true; var H = root.HudG;
            for (float t = 0; t < 8f && root.Mac.faz == Faz.Servis; t += 1f / 30f) yield return null;   // bot bu servisi çoktan atmış olabilir: yenisi beklenir
            for (float t = 0; t < 60f && !(root.Mac.faz == Faz.Servis && root.Mac.Servisci == 0 && root.Mac.ServisHazir); t += 1f / 30f) { if (root.Mac.faz == Faz.Ralli && H.IpucuYer.width > 0f) rallide++; yield return null; }
            for (int d = 0; d < 2; d++)
                for (int m = 0; m < 3; m++)
                {
                    Dil.Secili = dil[d]; H.IpucuDene(m == 0 ? root.Mac.stil.ipucu : m == 1 ? Hud.SERVIS_IPUCU : Hud.RALLI_IPUCU);
                    for (int f = 0; f < 20; f++)
                    {
                        yield return new WaitForEndOfFrame(); var r = H.IpucuYer; if (r.width < 1f) continue; kare++; var h = root.Cam.WorldToScreenPoint(Kit.W(root.Mac.me.gx, root.Mac.me.gy, 2.2f)); if (r.yMax > Screen.height - h.y || H.sonOyuncu.width > 0f && r.Overlaps(H.sonOyuncu)) ben++;
                        var a = root.Cam.WorldToScreenPoint(Kit.W(root.Mac.op.gx, root.Mac.op.gy, 0f)); if (r.yMin < Screen.height - a.y) op++; string c = H.CakismaRaporu(); if (!c.StartsWith("çakışma yok")) ck = c;
                    }
                    if (m != 1) yield return Cek("ipucu_" + et + "_" + dn[d] + "_" + (m == 0 ? "tarz" : "vurus"));
                }
            Dil.Secili = Lisan.Turkce; H.IpucuDene(root.Mac.stil.ipucu); yield return Gec(.5f); bool acikti = H.IpucuYer.width > 0f; servisTut = false;
            for (int f = 0; f < 90; f++) { yield return new WaitForEndOfFrame(); if (root.Mac.faz == Faz.Ralli && H.IpucuYer.width > 0f) rallide++; }
            Say(kare > 60 && acikti && ben == 0 && op == 0 && rallide == 0 && ck == "", "ipucu " + et + ": kare " + kare + ", oyuncuya değen " + ben + ", rakibe değen " + op + ", rallide açık " + rallide + (ck == "" ? "" : ", " + ck));
        }
        // Skor tablosu ve bant (2026-12-29, yasin: "Tek satır"): tek satır duraklat düğmesine değmez; sayı bandı tam açıkken rakibe, oyuncuya,
        // çizgi yazısına ve göstergelere binmez. Sayılar sırayla bana ve rakibe yazılır, her ikincisinde "Aut" yazısı da açılır.
        Rect Kisi2(Athlete a) { var y = root.Cam.WorldToScreenPoint(Kit.W(a.gx, a.gy, 0f)); var b = root.Cam.WorldToScreenPoint(Kit.W(a.gx, a.gy, 1.9f)); float w = (b.y - y.y) * .45f; return new Rect(y.x - w * .5f, Screen.height - b.y, w, b.y - y.y); }
        IEnumerator BantOlc(string et)
        {
            var H = root.HudG; var M = root.Mac; var tb = H.TabloAlan; float bos = Screen.safeArea.xMax - Hud.Pt(56f) - tb.xMax; int n = 0, op = 0, ben = 0, etk = 0, etkAcik = 0; string ck = "", nerede = "";
            for (int s = 0; s < 8; s++)
            {
                for (float t = 0; t < 14f && !(M.faz == Faz.Ralli && M.ralli >= 2); t += 1f / 30f) yield return null; if (M.faz != Faz.Ralli) break;
                M.TurSayi(s % 2); for (int f = 0; f < 20 && H.BantT < .05f; f++) yield return null; if (s >= 2) root.HisG.CizgiEtiketDene(23);
                for (int f = 0; f < 24 && H.BantT >= 0f && H.BantT < Hud.BANT_KAL; f++)
                {
                    yield return new WaitForEndOfFrame(); if (H.BantT < Hud.BANT_GIRIS + .07f) continue; var b = H.BantAlan; n++; if (b.Overlaps(Kisi2(M.op))) op++; { var o = Kisi2(M.me); float gw = Mathf.Min(b.xMax, o.xMax) - Mathf.Max(b.x, o.x), gh = Mathf.Min(b.yMax, o.yMax) - Mathf.Max(b.y, o.y); if (gw > 0f && gh > 0f && gw * gh > .1f * o.width * o.height) { ben++; if (nerede == "") nerede = " (sayı " + s + ", t " + H.BantT.ToString("0.00") + ", bant " + b.yMin.ToString("0") + "–" + b.yMax.ToString("0") + ", oyuncu " + o.yMin.ToString("0") + "–" + o.yMax.ToString("0") + ")"; } }
                    var e = root.HisG.EtiketAlan; if (e.height > 0f) { etkAcik++; if (e.Overlaps(b) || H.Kesisenler(e) != "yok" || e.Overlaps(H.NedenAlan)) etk++; } string c = H.BantCakisma(); if (c != "yok") ck = c;
                    if (f == 12 && s != 1) yield return Cek("bant_" + et + "_" + s);
                }
                yield return Gec(1.2f); if (M.skor.MacBitti) break;
            }
            Say(n > 20 && bos >= Hud.Pt(6f) && op == 0 && ben == 0 && etk == 0 && ck == "", "bant " + et + ": tablo " + tb.width.ToString("0") + "x" + tb.height.ToString("0") + ", duraklata " + bos.ToString("0") + " pt, kare " + n + ", rakibe binen " + op + ", oyuncuya " + ben + nerede + ", yazıya " + etk + "/" + etkAcik + (ck == "" ? "" : ", " + ck));
        }
        // Rakip arkadaşın kişisiyle (Core/Kisi.KodOku) kuruldu mu ve 12 sn'de raket ya da kol vücuduna giriyor mu (IctenOlc, her ikinci kare).
        IEnumerator RakipOlc(ArkadasKod kod, string et)
        {
            var k = Kisi.KodOku(kod.kisi); int n = 0, raket = 0, kol = 0; float bak = 0f; string iz = ""; Rect g, r;
            for (int f = 0; f < 360 && root.ArkadasMaci && root.Mac.faz != Faz.Bitti; f++)
            {
                yield return new WaitForEndOfFrame();
                if ((f & 1) == 0)
                {
                    var sv = root.Rakip.GetComponentInChildren<SporcuView>(); var nr = new StringBuilder(); int ic = IctenOlc.Olc(sv, root.Cam, nr, out g, out r); n++; bak += sv.Bakis;
                    if (ic > 0) { string s = nr.ToString().Trim(); bool rk = s.Contains("boğaz") || s.Contains("çerçeve") || s.Contains("tel"); if (rk) raket++; else kol++; if (iz.Length == 0 || rk) iz = s + " <" + sv.KaynakIz + ">"; }
                }
                yield return null;
            }
            var son = root.Rakip.GetComponentInChildren<SporcuView>();
            bak /= Mathf.Max(1, n);   // rakip fileye mi bakıyor (r236: yeniden kurulan gövde tersti)
            Say(son.Beden == k.beden && raket == 0 && bak > .3f, "rakip_kisi " + et + ": '" + kod.ad + "' gövde " + son.Beden + " (beklenen " + k.beden + "), bakış " + bak.ToString("0.00") + ", kare " + n + ", raket içten " + raket + ", kol değmesi " + kol + (iz.Length > 0 ? " (" + iz + ")" : ""));
        }
        void Say(bool ok, string s) { if (!ok) bulgu++; rap.AppendLine((ok ? "tamam  " : "BULGU  ") + s); Yaz(); }
        void Yaz() { File.WriteAllText(Path.Combine(dir, "rapor.txt"), rap.ToString()); }
        IEnumerator Gec(float sn) { for (int i = 0, n = Mathf.CeilToInt(sn * 30f); i < n; i++) yield return null; }
        IEnumerator Cek(string ad)
        {
            yield return new WaitForEndOfFrame(); var t = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); t.Apply();
            File.WriteAllBytes(Path.Combine(dir, ad + ".png"), t.EncodeToPNG()); Destroy(t);
        }
    }
}
