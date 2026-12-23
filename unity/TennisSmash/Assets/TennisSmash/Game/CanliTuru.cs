// Canlı maç turu (2026-12-23, Game/GameRoot.Canli.cs, Game/Menu.Canli.cs). Kısa ayrı tur: `-tscanli <klasör>`. Game Center yerine sahte
// arkadaş: kendi CanliOturum'u ve kendi Match'i olan ikinci bir "telefon", paketler gecikme ve kayıpla gider gelir.
//  • Menü kareleri: Arkadaş ekranı (canlı maç kartı), canlı maç ekranı boşta / oda / tanışma / hata, beş boy, iki dil; Menu.TurCakisma.
//  • Maç kareleri: iki kamera, dört boy; servis saati, zayıf bağlantı, arkadaş bekleniyor satırları; Hud.CakismaRaporu.
//  • Kural: maç boyunca saat yavaşlamaz ve donmaz, panel açıkken maç sürer, iki "telefonun" skoru her sayıda aynıdır, kariyer değişmez,
//    yarım kalan maç yazılmaz, biten maç arkadaşı listeye ekler, rövanş iki taraf isteyince başlar.
// Gerçek Game Center'ı (davet, eşleşme, iki telefon) sınamaz. Yalnız argümanla açılır; kalıcı kayda dokunmaz (Kayit.gecici).
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public class CanliTuru : MonoBehaviour
    {
        sealed class Arkadasim : ICanliTasiyici
        {
            struct P { public double t; public byte[] d; }
            readonly Queue<P> bana = new Queue<P>(), ona = new Queue<P>(); readonly Queue<CanliBag.Olay> olay = new Queue<CanliBag.Olay>(); readonly System.Random rng = new System.Random(11);
            public double gec = .045; public float kayip = .02f; public bool sus, gelir = true, vurma; public CanliOturum ot; public Match M; public readonly ArkadasKod kod; int no = -1; double baglan = -1; public int istek;
            public Arkadasim(ArkadasKod k) { kod = k; }
            static double An { get { return Time.time; } }
            public void Davet(int grup) { istek = grup; if (gelir) baglan = An + 1.0; }
            public void Oda(int grup) { istek = grup; if (gelir) baglan = An + 1.0; }
            public void DavetKabul() { baglan = An + 1.0; }
            public void Kes() { baglan = -1; bana.Clear(); ona.Clear(); }
            public void Olay_(CanliBag.Olay o) { olay.Enqueue(o); }
            public CanliBag.Olay Oku() { return olay.Count > 0 ? olay.Dequeue() : CanliBag.Olay.Yok; }
            public void Yolla(byte[] d) { if (!sus && rng.NextDouble() >= kayip) ona.Enqueue(new P { t = An + gec, d = d }); }
            void Bana(byte[] d) { if (!sus && rng.NextDouble() >= kayip) bana.Enqueue(new P { t = An + gec, d = d }); }
            public byte[] Al() { return bana.Count > 0 && bana.Peek().t <= An ? bana.Dequeue().d : null; }
            public void Kare(float dt)
            {
                double an = An;
                if (baglan >= 0 && an >= baglan) { baglan = -1; no = -1; M = null; bana.Clear(); ona.Clear(); ot = new CanliOturum(kod, 77, 0, false, Bana); olay.Enqueue(CanliBag.Olay.Baglandi); }
                if (ot == null) return; while (ona.Count > 0 && ona.Peek().t <= an) ot.PaketAl(ona.Dequeue().d, an);
                ot.Kare(an, M);
                if (ot.Basladi && ot.Durum < CanliDurum.Koptu && ot.MacNo != no) { no = ot.MacNo; M = new Match(500 + no, ot.MacAyar(ot.O.Stil(), new[] { Surface.Toprak, Surface.Sert, Surface.Cim }[ot.Zemin])); }
                if (M == null) return;
                if (M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir) M.SwipeServe(new SwipeInput { dx = (float)(rng.NextDouble() * 120 - 60), dy = -160, speed = 1.7f, dist = 186, ms = 120 });
                if (!vurma && M.faz == Faz.Ralli && M.sonVuran == 1 && M.HitWindow() && (float.IsNaN(M.BenKalan) || M.BenKalan <= .02f)) M.SwipeShot(new SwipeInput { dx = (float)(rng.NextDouble() * 180 - 90), dy = -146, speed = 1.33f, dist = 200, ms = 150 });
                M.Update(dt); ot.Sonra(an, M);
            }
        }

        string dir; GameRoot root; Arkadasim ark; readonly StringBuilder rap = new StringBuilder(); readonly System.Random rng = new System.Random(5);
        int bulgu, macKare, yavas, ara, sayi, farkli; bool servisYok, birak; int sonSayi = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs(); string d = null; for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-tscanli") d = a[i + 1];
            if (d == null) return; var g = new GameObject("canli_turu"); g.AddComponent<CanliTuru>().dir = d; DontDestroyOnLoad(g);
        }
        void Awake() { QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; Time.captureFramerate = 30; Saat.Sabit = true; }
        void Update()
        {
            if (ark == null) return; ark.Kare(Time.deltaTime);
            if (root == null || !root.CanliMacta || ark.M == null) return; var M = root.Mac; macKare++; if (M.zamanK != 1f || M.Donma > 0f) yavas++; if (M.Degisim) ara++;
            // Sayı arasında iki telefonun skoru (ikisi de Ara'dayken) aynı olmalı.
            if (M.faz == Faz.Ara && ark.M.faz == Faz.Ara && M.sayiAdet != sonSayi) { sonSayi = M.sayiAdet; sayi++; if (!Ayni(M, ark.M)) farkli++; }
        }
        static bool Ayni(Match a, Match b)
        { for (int i = 0; i < 2; i++) if (a.skor.SetOyunu(i) != b.skor.SetOyunu(1 - i) || a.skor.EkranIndeksi(i) != b.skor.EkranIndeksi(1 - i) || a.skor.SetKazanilan(i) != b.skor.SetKazanilan(1 - i)) return false; return true; }

        void Bot(Match M)
        {
            if (!servisYok && M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir) M.SwipeServe(new SwipeInput { dx = (float)(rng.NextDouble() * 120 - 60), dy = -160, speed = 1.7f, dist = 186, ms = 120 });
            if (!birak && M.faz == Faz.Ralli && M.sonVuran == 1 && M.HitWindow() && (float.IsNaN(M.BenKalan) || M.BenKalan <= .02f)) M.SwipeShot(new SwipeInput { dx = (float)(rng.NextDouble() * 180 - 90), dy = -146, speed = 1.33f, dist = 200, ms = 150 });
        }

        static ArkadasKod Kod(int kimlik, string ad)
        {
            var k = new ArkadasKod { kimlik = kimlik, mac = 6, ad = ad, seviye = 9, tarz = new TarzSayac().Ozet() }; k.tarz.vurus[(int)Vurus.Topspin] = 20; k.tarz.serit[0, 0] = 20; k.tarz.servisYon[0] = 20;
            for (int i = 0; i < 6; i++) for (int j = 0; j < Kayit.P.Length; j++) if ((int)Kayit.P[j].kat == i && Kayit.P[j].bastan) { k.giyili[i] = j; break; }
            for (int i = 0; i < Kayit.P.Length; i++) if (Kayit.P[i].takim == 2) k.giyili[(int)Kayit.P[i].kat] = i;
            var p = Kisi.Ilk; p.beden = Kisi.KADIN; p.ten = 1; p.renk = 4; k.kisi = p.Kod(); return k;
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir);
            yield return null; root = FindFirstObjectByType<GameRoot>(); if (root == null) { File.WriteAllText(Path.Combine(dir, "rapor.txt"), "GameRoot yok\n"); Application.Quit(1); yield break; }
            GameRoot.Bot = Bot; Kayit.gecici = true; Kayit.Yukle(); Kayit.I.xp = 760; Kayit.I.top = 1240; Kayit.I.mac = 7; Kayit.G.Tohum(7, 4, 0); Hud.PtZorla = 1f;
            var D = Kayit.AD; D.ad = "Yasin"; D.kimlik = 4242; var ts = new TarzSayac(); for (int i = 0; i < 60; i++) ts.Vurdu(i % 3 == 0 ? Vurus.Sert : Vurus.Topspin, i % 2 == 0, -.4f, -1f); D.tarz.MacEkle(ts);
            ark = new Arkadasim(Kod(9, "Muhammed A")); CanliBag.Sahte = ark; root.AcilisKapat(); yield return Gec(1f); int a0 = Kamera.Aci;

            // Menü: beş boy, iki dil.
            ark.gelir = false; int[,] boy = { { 390, 845 }, { 375, 667 }, { 440, 956 }, { 320, 568 }, { 768, 1024 } };
            foreach (var dil in new[] { Lisan.Turkce, Lisan.Ingilizce })
                for (int b = 0; b < boy.GetLength(0); b++)
                {
                    string et = boy[b, 0] + (dil == Lisan.Turkce ? "_tr" : "_en"); Dil.Secili = dil; Screen.SetResolution(boy[b, 0], boy[b, 1], false); yield return Gec(.4f);
                    root.Men.Ac(Menu.Ekran.Arkadas); yield return Gec(.4f); yield return MenuCek("arkadas_" + et);
                    root.Men.canliMesaj = ""; root.Men.Ac(Menu.Ekran.Canli); yield return Gec(.4f); yield return MenuCek("bosta_" + et);
                    root.Men.canliMesaj = "Canlı maç için Game Center gerekli. Telefonun Ayarlar ekranında Game Center'a giriş yap."; root.Men.CanliYenile(); yield return Gec(.3f); yield return MenuCek("hata_" + et);
                    root.CanliOdaKur(); yield return Gec(1.2f); yield return MenuCek("oda_" + et); Say(root.CanliFaz == GameRoot.CanliAsama.OdaKur && ark.istek == Canli.OdaGrup(root.CanliKod), "oda " + root.CanliKod + ", grup " + ark.istek);
                    root.CanliIptal(); root.CanliOdaKatil(48213); yield return Gec(1.2f); if (b == 0 || b == 3) yield return MenuCek("katil_" + et); root.CanliIptal(); yield return Gec(.2f);
                }
            Dil.Secili = Lisan.Turkce; Screen.SetResolution(390, 845, false); yield return Gec(.4f);
            rap.AppendLine("mesaj: " + ArkadasKayit.OdaMesaj(48213));
            root.Men.KodYazildi("48 21"); yield return Gec(.3f); yield return MenuCek("kod_eksik"); Say(root.CanliFaz == GameRoot.CanliAsama.Yok, "eksik kodla arama başlamadı");
            root.CanliOdaKur(); yield return Gec(.3f); root.Men.Ac(Menu.Ekran.Ana); yield return Gec(.2f); Say(root.CanliFaz == GameRoot.CanliAsama.Yok, "ekrandan çıkınca bekleme bitti");

            // Maç: davetle başlar.
            string kar0 = Kayit.K.Kaydet(); ark.gelir = true; root.Men.Ac(Menu.Ekran.Canli); yield return Gec(.2f); root.CanliDavet(); yield return Gec(1.15f); yield return MenuCek("tanisma"); yield return Bekle(() => root.CanliMacta, 5f);
            Say(root.CanliMacta && root.Mac.o.canli && ark.M != null, "maç kuruldu: rakip '" + root.Mac.stil.ad + "', kort " + root.Mac.zemin.ad + ", ilk servis " + root.Mac.Servisci); if (!root.CanliMacta) { rap.AppendLine("canli bitti, bulgu " + (bulgu + 1)); Yaz(); Application.Quit(0); yield break; }
            yield return Gec(.5f); yield return MacCek("mac_basla_390");
            int[,] mb = { { 390, 845, 1 }, { 390, 845, 0 }, { 375, 667, 1 }, { 440, 956, 0 }, { 320, 568, 1 }, { 768, 1024, 0 } };
            for (int i = 0; i < mb.GetLength(0); i++)
            {
                Dil.Secili = i % 2 == 0 ? Lisan.Turkce : Lisan.Ingilizce; Kamera.AciAyarla(mb[i, 2]); Screen.SetResolution(mb[i, 0], mb[i, 1], false); yield return Gec(.3f); string et = mb[i, 0] + (mb[i, 2] == 1 ? "_yayin" : "_genis") + (i % 2 == 0 ? "_tr" : "_en");
                yield return Bekle(() => root.Mac.faz == Faz.Ralli && root.Mac.ralli >= 2 && root.Mac.sonVuran == 1, 15f); yield return MacCek("ralli_" + et);
                ark.sus = true; yield return Gec(1.7f); yield return MacCek("zayif_" + et); Say(root.HudG.canliYazi == "Bağlantı zayıf", "zayıf bağlantı satırı " + et); ark.sus = false; yield return Bekle(() => root.HudG.canliYazi == null, 3f);
                Say(root.HudG.canliYazi == null, "bağlantı dönünce satır kalktı " + et);
            }
            Dil.Secili = Lisan.Turkce; Kamera.AciAyarla(1); Screen.SetResolution(390, 845, false); yield return Gec(.3f);
            // Arkadaş arka planda.
            ark.ot.Arkaplan(true, Time.time, 0f); yield return Bekle(() => root.HudG.canliYazi != null, 2f); yield return Gec(.2f); yield return MacCek("arkadas_yok"); ark.ot.Arkaplan(false, Time.time, 2f); yield return Bekle(() => root.HudG.canliYazi == null, 3f);
            // Servis saati ve kendiliğinden servis.
            servisYok = true; ark.vurma = true; yield return Bekle(() => root.HudG.canliYazi != null, 300f); ark.vurma = false;   /* ilk servis zarla: arkadaş başladıysa oyunu çabuk bitsin (iki bot hiç kaçırmıyor), sıra bana gelsin */ yield return Gec(1f); yield return MacCek("servis_saati"); Say(root.HudG.canliYazi != null && root.HudG.canliYazi.StartsWith("Servisini"), "servis saati: " + root.HudG.canliYazi);
            yield return Bekle(() => root.Mac.faz == Faz.Ralli, 8f); Say(root.Mac.faz == Faz.Ralli, "servis kendiliğinden atıldı"); servisYok = false;
            // Panel açıkken maç sürer.
            foreach (var dil in new[] { Lisan.Turkce, Lisan.Ingilizce }) { Dil.Secili = dil; float t0 = root.Mac.t; root.Duraklat(); yield return Gec(1f); yield return MenuCek("panel_" + (dil == Lisan.Turkce ? "tr" : "en")); Say(root.Mac.t - t0 > .8f, "panel açıkken maç saati ilerledi: " + (root.Mac.t - t0).ToString("0.00") + " sn"); root.Men.SurdurIstendi(); yield return Gec(.2f); }
            Dil.Secili = Lisan.Turkce; Screen.SetResolution(320, 568, false); yield return Gec(.3f); root.Duraklat(); yield return Gec(.6f); yield return MenuCek("panel_320"); root.Men.SurdurIstendi(); Screen.SetResolution(390, 845, false); yield return Gec(.3f);

            // Bitir: iki tarafta da aynı anda sayı arasıyken skor ilerletilir; ilk maçı ben, rövanşı arkadaş alır.
            for (int m = 0; m < 2; m++)
            {
                birak = m == 1; ark.vurma = m == 0; yield return Bitir(m); yield return Gec(1.4f); yield return MenuCek("mac_sonu_" + (m + 1));
                Say(root.Mac.faz == Faz.Bitti && ark.M.faz == Faz.Bitti && Ayni(root.Mac, ark.M), "maç sonu " + (m + 1) + ": kazanan " + root.Mac.skor.MacKazanan + ", arkadaşta " + ark.M.skor.MacKazanan + ", kurdele '" + root.Men.odulArkadas + "'");
                if (m == 1) break;
                ark.ot.Rovans(); yield return Gec(.6f); Say(root.CanliRovansDurum == 2, "arkadaş rövanş istiyor"); yield return MenuCek("rovans_istek"); var eski = root.Mac; root.Men.YenidenIstendi(); yield return Bekle(() => root.Mac != eski, 3f);
                Say(root.Mac != eski && root.CanliMacta && !root.Men.Acik, "rövanş başladı, ilk servis " + root.Mac.Servisci + " (önce " + (1 - root.Mac.Servisci) + ")"); sonSayi = -1;
            }
            root.Men.YenidenIstendi(); yield return Gec(.4f); Say(root.CanliRovansDurum == 1, "rövanş istedim, bekleniyor"); yield return MenuCek("rovans_bekle"); ark.ot.Ayril(Time.time); yield return Gec(.6f); Say(root.CanliRovansDurum == 3, "arkadaş ayrıldı"); yield return MenuCek("rovans_ayrildi");
            Dil.Secili = Lisan.Ingilizce; Screen.SetResolution(320, 568, false); yield return Gec(.4f); yield return MenuCek("rovans_ayrildi_320_en"); Dil.Secili = Lisan.Turkce; Screen.SetResolution(390, 845, false); yield return Gec(.3f);
            root.Men.DevamIstendi(); yield return Gec(.5f); yield return MenuCek("donus"); var y = D.Bul(9);
            Say(y != null && y.gal == 1 && y.yen == 1 && Kayit.K.Kaydet() == kar0 && !root.ArkadasMaci && !root.Mac.o.canli, "arkadaş listeye eklendi, 1–1 yazıldı; kariyer değişmedi");

            // Kariyer maçındayken davet kabulü, sonra yarım kalan maç: ayrılma ve kopma.
            root.MacaGir(); yield return Gec(1f); ark.Olay_(CanliBag.Olay.Davet); yield return Gec(.6f); yield return MenuCek("davet_kabul"); yield return Bekle(() => root.CanliMacta, 5f); Say(root.CanliMacta, "davet kabulüyle maç başladı"); yield return Gec(4f);
            ark.ot.Ayril(Time.time); yield return Bekle(() => !root.CanliMacta, 3f); yield return Gec(.5f); yield return MenuCek("yarim_ayrildi"); Say(root.Men.canliMesaj.StartsWith("Arkadaşın maçtan"), "ileti: " + root.Men.canliMesaj);
            root.CanliDavet(); yield return Bekle(() => root.CanliMacta, 5f); yield return Gec(2f); ark.sus = true; float s0 = Time.time; yield return Bekle(() => !root.CanliMacta, 30f); Say(!root.CanliMacta && Time.time - s0 > 18f && Time.time - s0 < 23f, "kopma " + (Time.time - s0).ToString("0.0") + " sn sonra bitti"); yield return Gec(.5f); yield return MenuCek("yarim_koptu"); ark.sus = false;
            Say(D.Bul(9).gal == 1 && D.Bul(9).yen == 1 && Kayit.K.Kaydet() == kar0, "yarım kalan maçlar yazılmadı");
            root.MacaGir(); yield return Gec(.6f); yield return Cek("kariyer"); Say(root.HudG.canliYazi == null && !root.Mac.o.canli, "kariyer maçına dönüldü");

            Say(farkli == 0 && sayi > 3, "iki telefonun skoru: " + sayi + " sayıda " + farkli + " fark"); Say(yavas == 0 && ara == 0 && macKare > 900, "canlı: " + macKare + " kare, yavaş ya da donmuş " + yavas + ", taraf arası " + ara);
            foreach (var e in Dil.Eksik) { if (!e.EndsWith("\nOynamak için dokun") && !e.StartsWith("Muhammed")) bulgu++;   /* oyuncu adı çevrilmez */ rap.AppendLine("  eksik çeviri: " + e.Replace("\n", " / ")); }
            Kamera.AciAyarla(a0); rap.AppendLine("canli bitti, bulgu " + bulgu); Yaz(); Application.Quit(0);
        }

        IEnumerator Bitir(int kim)
        {
            for (float t = 0; t < 240f && root.Mac.faz != Faz.Bitti; t += 1f / 30f)
            {
                var A = root.Mac; var B = ark.M;
                if (A.faz == Faz.Ara && B.faz == Faz.Ara && Ayni(A, B) && !A.skor.MacBitti && (A.skor.MacNoktaMaske & (1 << kim)) == 0)
                    for (int i = 0; i < 40 && !A.skor.MacBitti && (A.skor.MacNoktaMaske & (1 << kim)) == 0; i++) { A.skor.SayiVer(kim); B.skor.SayiVer(1 - kim); }
                yield return null;
            }
        }
        IEnumerator Bekle(System.Func<bool> k, float sn) { for (float t = 0; t < sn && !k(); t += 1f / 30f) yield return null; }
        IEnumerator MenuCek(string ad) { yield return Cek(ad); string c = root.Men.TurCakisma(); Say(c == "taşma yok", ad + ": " + c); }
        IEnumerator MacCek(string ad)
        { yield return Cek(ad); var o = root.HudG.RakipAdOlcu(); string c = root.HudG.CakismaRaporu(); Say(c.StartsWith("çakışma yok") && o.x <= o.y + 1f, ad + ": ad " + o.x.ToString("0") + "/" + o.y.ToString("0") + " pt, satır '" + root.HudG.canliYazi + "', " + c); }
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
