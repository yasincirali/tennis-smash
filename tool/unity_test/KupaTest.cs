// Özel kupa testi (2026-12-23, Core/OzelKupa.cs). Maçları BotMac'in Yardımlı botu oynar (aynı bot, aynı zamanlama). Unity'siz:
//   mcs -main:KupaTest -out:/tmp/ts_kupa.exe tool/unity_test/KupaTest.cs tool/unity_test/BotMac.cs unity/TennisSmash/Assets/TennisSmash/Core/*.cs && mono /tmp/ts_kupa.exe
// Kontroller: tanımlar (ad, tip, sapma), açılış gününden sonra hiç kapanmama, akış ve ödül, Dünya turuna dokunmama, kayıt ve iCloud,
// en çok yenenler üçlüsü, doğrudan bağlantı, maç süresi (yasin: en çok 3–4 dakika) ve denge.
using System;
using System.Collections.Generic;
using System.Linq;
using TennisSmash.Core;

public static class KupaTest
{
    static int hata, adet;
    static void Kontrol(string ad, bool ok, string olcum) { adet++; if (!ok) hata++; Console.WriteLine((ok ? "PASS  " : "FAIL  ") + ad.PadRight(66) + olcum); }
    static bool Yakin(float a, float tip) { return Math.Abs(a - tip) <= Math.Abs(tip) * Kadro.FARK_MAX + 1e-4f; }
    static readonly Surface[] ZEM = { Surface.Toprak, Surface.Sert, Surface.Cim };

    public static int Main(string[] arg)
    {
        // 1) Tanımlar
        var adlar = new HashSet<string>(Kadro.U.Select(u => u.ad)); var rutinler = new HashSet<string>(); string kot = ""; var kodlar = new HashSet<string>();
        foreach (var t in OzelKupa.T)
        {
            if (!kodlar.Add("k:" + t.kod) || !kodlar.Add("b:" + t.baglanti) || t.kod.IndexOfAny(new[] { ':', ';' }) >= 0) kot += t.kod + " kod; ";
            var ac = new DateTime(t.acilis / 10000, t.acilis / 100 % 100, t.acilis % 100); if (t.onde < t.acilis) kot += t.kod + " tarih; ";
            string[] ay = { "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran", "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık" };
            if (t.acilisAd != ac.Day + " " + ay[ac.Month - 1] + " " + ac.Year) kot += t.kod + " açılış yazısı; ";
            if (t.rakip == null) continue; if (t.rakip.Length != 3) { kot += t.kod + " rakip sayısı; "; continue; }
            foreach (var r in t.rakip)
            {
                var b = Style.Rakipler[r.tip];
                if (r.ad.Length > 5 || !r.tamAd.EndsWith(r.ad) || !adlar.Add(r.ad) || r.ipucu.IndexOf(r.ad) < 0) kot += r.tamAd + " ad; ";
                if (!Yakin(r.hiz, b.hiz) || !Yakin(r.hata, b.hata) || !Yakin(r.hucum, b.hucum) || !Yakin(r.tepki, b.tepki) || !Yakin(r.servis, b.servis) || !Yakin(r.kesme, b.kesme) || !Yakin(r.kisa, b.kisa)) kot += r.tamAd + " sapma; ";
                var ru = r.Rutin; if (!rutinler.Add(ru.sayi + "/" + ru.sayi2 + "/" + ru.bel + "/" + ru.bekle + "/" + ru.egil)) kot += r.tamAd + " rutin; ";
            }
        }
        Kontrol("Tanımlar: kod tek, soyad ≤ 5 harf ve tek, tipten ≤ %20 sapma", kot.Length == 0, OzelKupa.N + " kupa, " + rutinler.Count + " yeni rakip " + kot);

        // 2) Açılış günü: önce kapalı, sonra yıllarca açık; "Yeni" yalnız etkinlik günlerinde ve kupa alınana kadar
        {
            var o = new OzelKupa(); bool ok = true; int once = 0;
            for (int k = 0; k < OzelKupa.N; k++)
            {
                var t = OzelKupa.T[k]; ok &= !OzelKupa.Acik(k, t.acilis - 1) && OzelKupa.Acik(k, t.acilis) && OzelKupa.Acik(k, t.onde + 1) && OzelKupa.Acik(k, 20991231) && t.acilis > once; once = t.acilis;
                ok &= o.Yeni(k, t.acilis) && o.Yeni(k, t.onde) && !o.Yeni(k, t.acilis - 1) && !o.Yeni(k, 20991231);
                o.d[k].kupa = 1; ok &= !o.Yeni(k, t.acilis); o.d[k].kupa = 0;
            }
            var ko = new Kariyer(); ok &= OzelKupa.KupaTop(ko) == OzelKupa.KupaTop(ko);
            Kontrol("Açılınca bir daha kapanmaz; 'Yeni' yalnız etkinlikte ve kupa alınana dek", ok && OzelKupa.AcikAdet(20270201) == 0 && OzelKupa.AcikAdet(20991231) == OzelKupa.N && OzelKupa.Siradaki(20270201) == 0 && OzelKupa.Siradaki(20270601) == 2 && OzelKupa.Siradaki(20991231) == -1, "şubat " + OzelKupa.AcikAdet(20270201));
            Kontrol("Liste sırası: yeni kupa üstte, sonra en son açılan", string.Join(",", o.Sira(20270525)) == "1,0" && string.Join(",", o.Sira(20280101)) == "4,3,2,1,0", string.Join(",", o.Sira(20280101)));
        }

        // 3) Akış, ödül, Dünya turu değişmez
        {
            var K = new Kariyer(); K.Yukle("2;1;1;1;1;1,0,0,0,0,0,0"); string kar0 = K.Kaydet(); var o = new OzelKupa();
            var r1 = o.MacBitti(0, true, true, K); var r2 = o.MacBitti(0, true, true, K); int turda = o.d[0].tur; var r3 = o.MacBitti(0, true, true, K); var r4 = o.MacBitti(0, true, false, K); var r5 = o.MacBitti(0, false, true, K);
            Kontrol("Üç galibiyet kupa, yenilgi baştan; Pro kupası ayrı", !r1.kupaAldi && !r2.kupaAldi && turda == 2 && r3.kupaAldi && r3.proKupa && o.d[0].kupa == 1 && o.d[0].proKupa == 1 && o.d[0].tur == 0 && r5.elendi && !r4.kupaAldi && !r3.sonrakiAcildi && r3.puanArti == 0, "kupa " + o.d[0].kupa);
            Kontrol("Ödül açılan en ileri turnuvaya denk", r1.ekTop == Kariyer.TurTop(1) && r3.ekTop == Kariyer.TurTop(1) + Kariyer.T[1].kupaTop, r1.ekTop + " / " + r3.ekTop);
            // 2026-12-28: rakip temposu ("h=", kaydın son alanı; Core/Tempo.cs) iki yerde ortaktır, bilerek değişir; gerisi aynı kalmalı.
            Kontrol("Kendi rakipli kupa Dünya turu kaydına dokunmaz (ortak tempo dışında)", K.Kaydet().Split(new[] { ";h=" }, 0)[0] == kar0.Split(new[] { ";h=" }, 0)[0] && K.seri == -1, K.Kaydet().Split(new[] { ";h=" }, 0)[1]);
            var yeniK = new Kariyer(); var son = new Kariyer(); son.acik = Kariyer.T.Length - 1;
            Kontrol("Güç: yeni oyuncuda Kulüp, sona gelende Dünya finali", Math.Abs(o.Rakip(0, 0, yeniK).hiz - OzelKupa.T[0].rakip[0].hiz) < 1e-4f && Math.Abs(o.Rakip(0, 0, son).hiz - (OzelKupa.T[0].rakip[0].hiz + Kariyer.GUC_HIZ * 3f)) < 1e-4f, "");
        }

        // 4) Salon Sezonu: seni en çok yenenler, eksikse hazır üçlü, kupa boyunca değişmez, geçmişe yazılır
        {
            const int S = 4; var o = new OzelKupa(); var K = new Kariyer(); var bos = o.Uclu(S, K);
            Kontrol("Yenilgin yoksa hazır üçlü", string.Join(",", bos) == "18,20,19", string.Join(",", bos));
            K.yen[4] = 3; K.yen[9] = 1; var iki = o.Uclu(S, K); K.yen[7] = 2; K.yen[1] = 1; K.gal[1] = 1; var uc = (int[])o.Uclu(S, K).Clone();
            Kontrol("En çok yenen finalde, eksik yer hazır üçlüden", iki.Length == 3 && iki[2] == 4 && iki[1] == 9 && iki.Distinct().Count() == 3 && uc[2] == 4 && uc[1] == 7 && uc[0] == 9, string.Join(",", iki) + " | " + string.Join(",", uc));
            o.MacBitti(S, true, false, K, 2, 0); K.yen[12] = 9; var ayni = o.Uclu(S, K); var o2 = new OzelKupa(); o2.Yukle(o.Kaydet());
            Kontrol("Üçlü kupa sürerken değişmez ve kayıtta kalır", ayni.SequenceEqual(uc) && o2.Uclu(S, K).SequenceEqual(uc) && o2.d[S].tur == 1 && K.gal[9] == 1 && K.sonBen[9] == 2, string.Join(",", ayni));
            o.MacBitti(S, false, false, K); Kontrol("Elenince üçlü yeniden seçilir", o.Uclu(S, K)[2] == 12 && K.yen[7] == 3, string.Join(",", o.Uclu(S, K)));
            var h = new HashSet<int>(); foreach (var u in new[] { 18, 19, 20 }) { var K2 = new Kariyer(); K2.yen[u] = 1; var l = new OzelKupa().Uclu(S, K2); if (l.Distinct().Count() == 3 && l[2] == u) h.Add(u); }
            Kontrol("Hazır üçlüden biri seni yendiyse iki kez gelmez", h.Count == 3, "");
        }

        // 5) Kayıt ve iCloud
        {
            var rg = new Random(4); int bozuk = 0, geri = 0, simetri = 0; var K = new Kariyer();
            for (int i = 0; i < 400; i++)
            {
                var a = new OzelKupa(); var b = new OzelKupa(); foreach (var x in new[] { a, b }) for (int n = rg.Next(25); n > 0; n--) x.MacBitti(rg.Next(OzelKupa.N), rg.Next(3) > 0, rg.Next(2) == 0, K);
                string sa = a.Kaydet(), sb = b.Kaydet(); var c = new OzelKupa(); if (!c.Yukle(sa) || c.Kaydet() != sa) bozuk++;
                var m = new OzelKupa(); string sm = OzelKupa.Birlestir(sa, sb); m.Yukle(sm);
                for (int k = 0; k < OzelKupa.N; k++) if (m.d[k].kupa < Math.Max(a.d[k].kupa, b.d[k].kupa) || m.d[k].proKupa > m.d[k].kupa) geri++;
                if (OzelKupa.Birlestir(sm, sb) != sm || OzelKupa.Birlestir(sm, sa) != sm) simetri++;
            }
            Kontrol("Kayıt gidip gelir; iki telefon birleşince kupa azalmaz, ikinci kez değişmez", bozuk == 0 && geri == 0 && simetri == 0, bozuk + "/" + geri + "/" + simetri);
            var y = new OzelKupa(); bool kotu = y.Yukle("1;yok:3:1:1:1:0.0.0:1.1.1.1.1.1;iki:-4:9:77:1:a.b:;vole:2:5:1:1:-1.-1.-1:1.x.3.4.5.6;salon:1:0:2:1:99.1.2:0.0.0.0.0.0;;") && y.d[0].kupa == 0 && y.d[0].tur == 2 && y.d[2].kupa == 2 && y.d[2].proKupa == 2 && y.d[4].tur == 0 && y.d[4].kupa == 1;
            Kontrol("Bozuk ve bilinmeyen alanlar sınırda kalır", kotu && !y.Yukle("") && !y.Yukle("9;iki:1:0:0:0:0.0.0:0.0.0.0.0.0") && y.d[0].kupa == 0, "");
            var pk = new BulutPaket { ilerleme = new Ilerleme().Kaydet(), kupa = "1;iki:2:0:0:0:-1.-1.-1:2.0.2.0.2.0" }; var pe = BulutPaket.Oku("v=1\nz=5\ni=" + new Ilerleme().Kaydet());
            Kontrol("iCloud paketi: 'o' satırı gider gelir, eski paket kupayı silmez", BulutPaket.Oku(pk.Yaz()).Ayni(pk) && Bulut.Birlestir(pe, pk).kupa == pk.kupa && Bulut.Birlestir(pk, pe).kupa == pk.kupa, "");
        }

        // 6) Doğrudan bağlantı
        {
            bool ok = true; for (int k = 0; k < OzelKupa.N; k++) ok &= OzelKupa.Baglanti("tennissmash://kupa/" + OzelKupa.T[k].baglanti) == k && OzelKupa.Baglanti("TennisSmash://KUPA/" + OzelKupa.T[k].baglanti.ToUpperInvariant() + "/?x=1") == k;
            Kontrol("Bağlantı kupayı bulur, tanımadığı liste açar, başkasını yok sayar", ok && OzelKupa.Baglanti("tennissmash://kupa") == OzelKupa.N && OzelKupa.Baglanti("tennissmash://kupa/yok") == OzelKupa.N && OzelKupa.Baglanti("tennissmash://kupalar") == -1 && OzelKupa.Baglanti("https://ornek.com/kupa/iki-yaka") == -1 && OzelKupa.Baglanti(null) == -1 && OzelKupa.Baglanti("tennissmash://dukkan") == -1, "");
            Kontrol("Deneme bağlantısı bütün kupaları açar, düz bağlantı açmaz", OzelKupa.Deneme("tennissmash://kupa/iki-yaka?deneme") && !OzelKupa.Deneme("tennissmash://kupa/iki-yaka") && !OzelKupa.Deneme("https://ornek.com/kupa?deneme") && OzelKupa.AcikAdet(OzelKupa.DENEME_GUN) == OzelKupa.N, "");
        }

        // Toprak Maratonu üç Duvar'la oynanır, en uzun kupa odur: tek başına %90'ı ≤ 5,5 dk (ölçüm 2026-12-23: 3,63 / 5,13).
        // 7) Maç süresi, denge ve file: her kupa × 3 tur × üç oyuncu (yeni / orta / ileri: açtığı turnuva ve yetenek kademesi) × tohum
        {
            int TN = arg.Length > 0 ? int.Parse(arg[0]) : 8; int[] acik = { 0, 3, 6 }; int[][] yet = { null, new[] { 3, 3, 3, 3, 3 }, new[] { 5, 5, 5, 5, 5 } };
            var tum = new List<double>(); var fin = new List<double>(); bool denge = true, uzunKupa = false; string kaz = ""; var fileN = new double[OzelKupa.N];
            for (int k = 0; k < OzelKupa.N; k++)
            {
                var sn = new List<double>(); int w = 0, n = 0, vur = 0, cik = 0, bitmeyen = 0; int[] sev = new int[3];
                for (int a = 0; a < 3; a++) for (int tur = 0; tur < 3; tur++) for (int i = 0; i < TN; i++)
                {
                    var K = new Kariyer(); K.acik = acik[a]; BotMac.botSkor = Kariyer.Bicim(0, tur); BotMac.botYetenek = yet[a];
                    var r = BotMac.Oyna(41000 + k * 2000 + a * 500 + tur * 100 + i, new OzelKupa().Rakip(k, tur, K), ZEM[OzelKupa.T[k].zemin], Kip.Yardimli, .03f); BotMac.botSkor = null; BotMac.botYetenek = null;
                    if (!r.bitti) { bitmeyen++; continue; } n++; if (r.kazanan == 0) { w++; sev[a]++; } double dk = r.gercekSn / 60; sn.Add(dk); tum.Add(dk); if (tur == 2) fin.Add(dk); vur += r.M.sayiAdet; cik += r.M.fileBitti[1];
                }
                sn.Sort(); Console.WriteLine("     SÜRE " + OzelKupa.T[k].ad + ": medyan " + sn[sn.Count / 2].ToString("0.00") + " dk, %90 " + sn[(int)(sn.Count * .9)].ToString("0.00") + ", bot " + w + "/" + n + " (yeni/orta/ileri " + string.Join("/", sev) + "), rakip sayıların %" + (100.0 * cik / Math.Max(1, vur)).ToString("0") + "'inde filede"); fileN[k] = 100.0 * cik / Math.Max(1, vur);
                uzunKupa |= sn[sn.Count / 2] > 4.0 || sn[(int)(sn.Count * .9)] > 5.5; denge &= bitmeyen == 0 && w > n * .2 && w < n * .92; kaz += w + "/" + n + " ";
            }
            tum.Sort(); fin.Sort(); double md = tum[tum.Count / 2], d9 = tum[(int)(tum.Count * .9)], fm = fin[fin.Count / 2];
            Kontrol("Süre Dünya turuyla aynı sınırda: her kupada medyan ≤ 4 dk; hepsinin %90'ı ≤ 5 dk", !uzunKupa && md <= 4.0 && fm <= 4.5 && d9 <= 5.0, "medyan " + md.ToString("0.00") + ", final " + fm.ToString("0.00") + ", %90 " + d9.ToString("0.00"));
            Kontrol("Çim ve Vole rakipleri öteki kupalardan çok fileye gelir", fileN[2] >= 1.3 * fileN.Where((x, i) => i != 2).Max(), string.Join(" / ", fileN.Select(x => x.ToString("0.0"))));
            Kontrol("Her kupa kazanılabilir ve kaybedilebilir (bot)", denge, kaz);
        }
        Console.WriteLine(hata == 0 ? "KUPA OK (" + adet + ")" : "KUPA HATA " + hata + "/" + adet); return hata == 0 ? 0 : 1;
    }
}
