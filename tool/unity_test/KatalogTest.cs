// Katalog ve ekonomi kapısı (2026-12-22, yasin: "marketi, level dizaynı ve top kazanma mekanizmasını inşa edelim. Marketi de
// dolduralım kaliteli skinlerle"). Core/Katalog.cs ve Core/Ilerleme.cs kurallarını ölçer: eski parçalar değişmez, her seviyede
// bir şey açılır, takımlar beş parça, fiyat bantları, takım ödülü, XP eğrisi ve zorluk payı. Unity'siz (tool/core_test.sh).
using System;
using System.Collections.Generic;
using TennisSmash.Core;

public static class KatalogTest
{
    static int gecen, kalan;
    static void Kontrol(string ad, bool ok, string olcum)
    {
        if (ok) gecen++; else kalan++;
        Console.WriteLine((ok ? "PASS  " : "FAIL  ") + ad.PadRight(70) + olcum);
    }

    // 2026-12-22 öncesi 31 parça (ad, renk, fiyat, seviye): kayıt kimlikle tutulur, bunlar değişirse eski oyuncunun dolabı kayar.
    static readonly string ESKI = "Klasik beyaz#F6F1E70/0 Toprak#E2703A400/0 Gece#1B2A52300/0 Çim kulübü#2F7D4F0/6 Kaptan#B3262E900/0 Şampiyon#D7F23C0/12 " +
        "Lacivert#14213D0/0 Beyaz#F6F1E7250/0 Toprak#C25A2B350/0 Kömür#2B2F360/4 Klasik#14213D0/0 Toprak#E2703A500/0 Neon#D7F23C650/0 Beyaz#F6F1E70/8 " +
        "Beyaz#F6F1E70/0 Kırmızı#D0342C300/0 Neon#D7F23C300/0 Lacivert#14213D0/3 Beyaz#F6F1E70/0 Limon#D7F23C200/0 Toprak#E2703A200/0 Lacivert#14213D0/5 " +
        "Kırmızı#D0342C350/0 Siyah#22252B0/10 Yumruk#D8B75E0/0 Selam#4D8F6A300/0 Raket selamı#2F6E8F400/0 Hadi!#C25A2B500/0 Raket çevirme#7A4E9E650/0 " +
        "Zafer#B3262E800/0 Altın#D8B75E0/0";

    public static int Main()
    {
        var P = Katalog.P;
        // 1. Eski parçalar aynen.
        var es = new List<string>(); for (int i = 0; i < Katalog.ESKI_N; i++) es.Add(P[i].ad + P[i].renk + P[i].fiyat + "/" + P[i].seviye);
        Kontrol("Eski 31 parça kimliği, adı, rengi, fiyatı ve seviyesi aynı", string.Join(" ", es.ToArray()) == ESKI && Katalog.ESKI_N == 31 && P[Katalog.ALTIN_RAKET].ad == "Altın", P.Length + " parça");

        // 2. Kategori içinde ad tek; satılan seviyesiz, seviye parçası fiyatsız; renkler okunur.
        bool tek = true, kural = true, renk = true; var gor = new HashSet<string>();
        for (int i = 0; i < P.Length; i++)
        {
            if (!gor.Add((int)P[i].kat + "|" + P[i].ad)) tek = false;
            if (P[i].fiyat > 0 && P[i].seviye > 0) kural = false;
            if (P[i].bastan && (P[i].fiyat > 0 || P[i].seviye > 0)) kural = false;
            foreach (var r in new[] { P[i].renk, P[i].renk2, P[i].renk3 }) if (r != null && (r.Length != 7 || r[0] != '#')) renk = false;
            if (P[i].desen != Desen.Duz && (P[i].renk2 == null || (P[i].kat != Kategori.Forma && P[i].kat != Kategori.Sort))) kural = false;
        }
        Kontrol("Kategori içinde ad tek, satılan parça seviyesiz, desen yalnız forma ve şortta", tek && kural && renk, "");

        // 3. Seviye yolu: 2..30 her seviyede bir parça ya da yetenek kademesi açılır.
        var bos = new List<int>(); var tmp = new int[16];
        for (int n = 2; n <= Ilerleme.SEVIYE_MAX; n++)
        {
            bool var_ = Katalog.SeviyeParca(n, tmp) > 0;
            for (int k = 1; k < Ilerleme.KADEME_MAX; k++) if (Ilerleme.Kapi(k) == n) var_ = true;
            if (!var_) bos.Add(n);
        }
        Kontrol("Seviye yolu: 2–30 her seviyede bir parça ya da yetenek kademesi açılır", bos.Count == 0, bos.Count == 0 ? "boş seviye yok" : "boş: " + string.Join(",", bos.ConvertAll(x => x.ToString()).ToArray()));

        // 4. Takımlar: beş parça, beş ayrı kategori, sınıfı takımınki; satılan takım tamamen satılır, satılmayan takım tamamen tur yolundan (seviye ya da şampiyon basamağı).
        bool tk = true; string tiz = "";
        for (int t = 0; t < Katalog.T.Length; t++)
        {
            int n = Katalog.TakimParca(t, tmp); var kat = new HashSet<Kategori>(); bool sat = true, sev = true, sin = true;
            for (int j = 0; j < n; j++) { var p = P[tmp[j]]; kat.Add(p.kat); if (!Katalog.Satilir(tmp[j])) sat = false; if (p.seviye == 0 && p.kaynak != Kaynak.TurYolu) sev = false; if (p.sinif != Katalog.T[t].sinif) sin = false; }
            bool ok = n == 5 && kat.Count == 5 && !kat.Contains(Kategori.Sevinc) && sin && (Katalog.T[t].satilir ? sat : sev);
            if (Katalog.T[t].satilir) ok &= Katalog.T[t].odul <= Katalog.TakimFiyat(t) * .12f && Katalog.T[t].odul >= Katalog.TakimFiyat(t) * .05f;
            if (!ok) tk = false;
            tiz += Katalog.T[t].ad + " " + (Katalog.T[t].satilir ? Katalog.TakimFiyat(t) + "/" : "sv/") + Katalog.T[t].odul + "  ";
        }
        Kontrol("Takımlar: beş kategori, tek sınıf, ödül satılan takımın fiyatının %5–12'si", tk, tiz);

        // 5. Fiyat bantları (yeni satılan parçalar) ve sınıf sırası.
        bool bant = true; int[] sinifN = new int[3];
        for (int i = Katalog.ESKI_N; i < P.Length; i++)
        {
            sinifN[P[i].sinif]++;
            if (Katalog.Satilir(i) && (P[i].fiyat < Katalog.BANT_ALT[P[i].sinif] || P[i].fiyat > Katalog.BANT_UST[P[i].sinif])) bant = false;
        }
        Kontrol("Yeni satılan parçalar sınıf bandında (Klasik 200–900, Nadir 700–2500, Efsane 1800–6000)", bant, "yeni Klasik " + sinifN[0] + ", Nadir " + sinifN[1] + ", Efsane " + sinifN[2]);

        // 6. Harcama derinliği: bot 60 kariyer maçında ~237 Top/maç (BotMac görev bölümü, 2026-12-22 ölçümü). Önce her şey ~60
        //    maçta alınıyordu; hedef: Dükkan + yetenekler en az 180 maç (seviye 30 ~220 maç) ve ilk takım ilk günlerde (≤ 15 maç).
        int satilik = 0, eski = 0, yetenek = 0; for (int i = 0; i < P.Length; i++) if (Katalog.Satilir(i)) { satilik += P[i].fiyat; if (i < Katalog.ESKI_N) eski += P[i].fiyat; }
        for (int k = 1; k < Ilerleme.KADEME_MAX; k++) yetenek += Ilerleme.Bedel(k) * Ilerleme.YETENEK_N;
        const float MAC_TOP = 237f; float mac = (satilik + yetenek) / MAC_TOP, ilk = Katalog.TakimFiyat(0) / MAC_TOP;
        Kontrol("Harcama derinliği: her şey ≥ 180 maç, ilk takım ≤ 15 maç (237 Top/maç)", mac >= 180f && ilk <= 15f,
            "satılık " + satilik + " (eski " + eski + ") + yetenek " + yetenek + " = " + (satilik + yetenek) + " Top ≈ " + mac.ToString("0") + " maç; Kulüp takımı " + ilk.ToString("0.0") + " maç");

        // 6b. Aksesuarlar (2026-12-26): dört yuva sonda; her yuvada baştan gelen en az iki seçenek (biri "yok" ya da varsayılan), seviye ve takım bağı yok, kimlik 8 bite sığar.
        bool ak = Katalog.AKSESUAR_ILK == 6 && P.Length <= 256; int akN = 0, akTop = 0; for (int k = Katalog.AKSESUAR_ILK; k < Katalog.KATEGORI_N; k++) { int bas = 0, yok = 0; for (int i = 0; i < P.Length; i++) { if ((int)P[i].kat != k) continue; akN++; akTop += P[i].fiyat; if (i < Katalog.AKS_ILK || P[i].seviye > 0 || P[i].takim >= 0) ak = false; if (P[i].bastan) bas++; else if (P[i].fiyat <= 0) ak = false; if (P[i].model == null) { yok++; if (!P[i].bastan) ak = false; } } if (bas < 1 || yok != 1) ak = false; }
        Kontrol("Aksesuarlar: dört yuva, her yuvada bedava 'yok' seçeneği, satılanlar bantta", ak, akN + " parça, satılık toplam " + akTop + " Top");

        // 7. Seviye eğrisi: 5. ve 10. seviye eskisiyle aynı, geç seviyeler tavanda, 30. seviyeye toplam XP.
        int top30 = 0; for (int s = 1; s < Ilerleme.SEVIYE_MAX; s++) top30 += Ilerleme.SeviyeXp(s);
        int top10 = 0; for (int s = 1; s < 10; s++) top10 += Ilerleme.SeviyeXp(s);
        Kontrol("Seviye eğrisi: ilk 15 seviye eskisi gibi, sonra 1.500 XP tavanı", Ilerleme.SeviyeXp(1) == 150 && Ilerleme.SeviyeXp(15) == 1410 && Ilerleme.SeviyeXp(16) == 1500 && Ilerleme.SeviyeXp(29) == 1500 && top10 == 4590,
            "30. seviyeye " + top30 + " XP (eski 40.890), ~" + (top30 / 150) + " maç (150 XP/maç)");
        Kontrol("Seviye ödülü: beşin katında +100 kilometre taşı", Ilerleme.SeviyeOdulu(4) == 80 && Ilerleme.SeviyeOdulu(5) == 190 && Ilerleme.SeviyeOdulu(30) == 440, "sv5 " + Ilerleme.SeviyeOdulu(5) + ", sv6 " + Ilerleme.SeviyeOdulu(6));
        var Y = new Ilerleme(); Y.xp = 40890; var Y2 = new Ilerleme(); Y2.xp = 30000;
        Kontrol("Eski oyuncu tavanla geri gitmez (aynı XP, eşit ya da yüksek seviye)", Y.Seviye == 30 && Y2.Seviye >= 26, "40.890 XP sv " + Y.Seviye + ", 30.000 XP sv " + Y2.Seviye);

        // 8. Zorluk payı: Yardımlı 0, Yarı yardımlı %25, Pro %50 (maç + sayı + beceri), XP aynı, günün ilki ve uzun ralli girmez.
        var I = new Ilerleme();
        var a = I.Hesapla(true, 10, 2, 5, 9, 20261222, 1, Kip.Yardimli); var b = I.Hesapla(true, 10, 2, 5, 9, 20261222, 1, Kip.YariYardimli); var c = I.Hesapla(true, 10, 2, 5, 9, 20261222, 1, Kip.Pro);
        int taban = a.topMac + a.topSayi + a.topBeceri;
        Kontrol("Zorluk payı: Yarı yardımlı +%25, Pro +%50 Top; XP aynı", a.topZorluk == 0 && b.topZorluk == (int)Math.Round(taban * .25) && c.topZorluk == (int)Math.Round(taban * .5) && c.xp == a.xp && c.top - a.top == c.topZorluk && c.topGun == a.topGun,
            "taban " + taban + ": +" + b.topZorluk + " / +" + c.topZorluk + ", XP " + a.xp);

        // 9. Takım ödülü kuralı (Core yüzü): tamam olmadan hazır değil, parça sırası bağımsız.
        var acik = new bool[P.Length]; int n0 = Katalog.TakimParca(0, tmp);
        bool once = Katalog.TakimTamam(0, i => acik[i]); for (int j = 0; j < n0 - 1; j++) acik[tmp[j]] = true;
        bool eksik = Katalog.TakimTamam(0, i => acik[i]); int sah = Katalog.TakimSahip(0, i => acik[i]); acik[tmp[n0 - 1]] = true;
        Kontrol("Takım: beşi de açılınca tamam, dördüyle değil", !once && !eksik && sah == 4 && Katalog.TakimTamam(0, i => acik[i]), "");

        // 10. Sıralama: her kategoride önce baştan gelen, sınıf artan, aynı sınıfta bedel artan; her parça bir kez.
        bool sr = true; int toplam = 0; var sira = new int[P.Length];
        for (int k = 0; k < Katalog.KATEGORI_N; k++)
        {
            int n = Katalog.Sirala(k, sira); toplam += n;
            if (n > 0 && !P[sira[0]].bastan) sr = false;
            for (int j = 1; j < n; j++) if (!P[sira[j]].bastan && P[sira[j]].sinif < P[sira[j - 1]].sinif && !P[sira[j - 1]].bastan) sr = false;
        }
        Kontrol("Oyuncum sırası: baştan gelen önde, sınıf artan, her parça bir kez", sr && toplam == P.Length, toplam + " / " + P.Length);

        // 11. Baskılı skinler (2026-12-26, Core/Skin.cs): satılan her takımın beş parçasında baskı var ve dosyası depoda; hücre renkleri çizen betikle aynı.
        {
            string kok = "unity/TennisSmash/Assets/Resources/skin/", eksikD = ""; int dn = 0, tb = 0;
            for (int i = 0; i < P.Length; i++) { string d = Skin.Dosya(i); if (d == null) { if (P[i].takim >= 0) eksikD += " anahtar:" + i; continue; } dn++; if (P[i].takim >= 0) tb++; if (!System.IO.File.Exists(kok + d + ".png")) eksikD += " " + d; if (P[i].kat == Kategori.Raket && !System.IO.File.Exists(kok + Skin.Anahtar(i) + "_kordaj.png")) eksikD += " " + d + "/kordaj"; }
            Kontrol("Skin baskıları: her takım parçasının baskısı var, dosyalar yerinde", eksikD == "" && tb == Katalog.T.Length * 5, dn + " parça baskılı" + eksikD);
            string py = System.IO.File.ReadAllText("tool/skin/takimlar.py"); py = py.Substring(py.IndexOf("EK = {")); py = py.Substring(0, py.IndexOf("\n}")); string farkE = ""; int en = 0;
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(py, @"'(\w+)': *\(([^)]*)\)"))
            {
                en++; var e = Skin.EkRenk(m.Groups[1].Value); var py5 = m.Groups[2].Value.Split(','); var cs5 = new[] { e.biye, e.corap, e.taban, e.lastik, e.bagcik };
                for (int j = 0; j < 5; j++) { string v = py5[j].Trim().Trim('\''); if (v == "None") v = null; if (!string.Equals(v, cs5[j], StringComparison.OrdinalIgnoreCase)) farkE += " " + m.Groups[1].Value + "." + j; }
            }
            string kk = "unity/TennisSmash/Assets/Resources/kesim/", eksikK = ""; int kn = 0;   // her saç ve aksesuarın Blender ağı oyunda (tool/karakter/oyuna.py)
            foreach (var h in Kisi.SAC) { kn++; if (!System.IO.File.Exists(kk + "sac_" + h + ".bytes")) eksikK += " sac_" + h; } foreach (var p in Katalog.P) if (p.model != null) { kn++; if (!System.IO.File.Exists(kk + "ak_" + p.model + ".bytes")) eksikK += " ak_" + p.model; }
            Kontrol("Saç ve aksesuar ağları eksiksiz", eksikK == "", kn + " ağ" + eksikK);
            Kontrol("Skin hücre renkleri: Core/Skin.cs ile tool/skin/takimlar.py aynı", farkE == "" && en >= 10, en + " takım" + farkE);
            Kontrol("Kor ışıması sınırda (0,8–1,35), Hareket Azalt'ta sabit", Skin.Isi(.3f, 40, false) <= 1.351f && Skin.Isi(2f, 0, false) >= .79f && Skin.Isi(1f, 0, true) == Skin.Isi(5f, 0, true), "");
        }

        Console.WriteLine((kalan == 0 ? "KATALOG OK" : "KATALOG FAIL") + " (" + gecen + "/" + (gecen + kalan) + ")");
        return kalan == 0 ? 0 : 1;
    }
}
