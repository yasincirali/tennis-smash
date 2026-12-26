// Kişi testi (2026-12-22, Core/Kisi.cs): varsayılan eski oyuncu, kayıt gidiş dönüşü, bozuk alan, iCloud birleşmesi, kimlik sırası.
using System;
using System.Collections.Generic;
using TennisSmash.Core;

static class KisiTest
{
    static int gecen, kalan;
    static void Kontrol(string ad, bool ok, string iz) { if (ok) gecen++; else kalan++; Console.WriteLine((ok ? "ok   " : "FAIL ") + ad + (iz.Length > 0 ? "  [" + iz + "]" : "")); }

    static int Main()
    {
        var i = Kisi.Ilk;
        Kontrol("Varsayılan 2026-12-22 öncesinin oyuncusu (erkek, #D9996B, dağınık, #5B341F)", i.beden == Kisi.ERKEK && Kisi.TEN[i.ten] == "#D9996B" && Kisi.SAC[i.Sac] == "anime" && Kisi.RENK[i.renk] == "#5B341F" && !i.secildi, i.Yaz());
        // Kimlik sırası donuk: sona eklenebilir, bu önek değişmez.
        string[] onek = { "anime", "kisa", "yan", "kazima", "orgu", "topuz", "atkuyrugu", "iki_orgu" }; bool sira = true; for (int s = 0; s < onek.Length; s++) if (Kisi.SAC[s] != onek[s]) sira = false;
        Kontrol("Saç kimlik sırası değişmedi", sira && Kisi.SAC_AD.Length == Kisi.SAC.Length && Kisi.RENK_AD.Length == Kisi.RENK.Length, Kisi.SAC.Length + " saç, " + Kisi.TEN.Length + " ten, " + Kisi.RENK.Length + " renk");

        int n = 0; bool gd = true;
        for (int b = 0; b < 2; b++) foreach (int s in Kisi.Saclar(b)) for (int t = 0; t < Kisi.TEN.Length; t++) for (int r = 0; r < Kisi.RENK.Length; r++)
        { var k = Kisi.Ilk; k.beden = b; k.ten = t; k.renk = r; k = k.SacSec(s); var o = Kisi.Oku(k.Yaz()); n++; if (!o.AyniGorunus(k) || o.sacE != k.sacE || o.sacK != k.sacK || !o.secildi) gd = false; }
        Kontrol("Kayıt gidiş dönüşü (bütün seçimler)", gd, n + " kişi");

        bool ko = i.Kod() == 0 && Kisi.KodOku(0).AyniGorunus(i); var gor = new HashSet<int>(); int nk = 0;
        for (int b = 0; b < 2; b++) foreach (int s in Kisi.Saclar(b)) for (int t = 0; t < Kisi.TEN.Length; t++) for (int r = 0; r < Kisi.RENK.Length; r++)
        { var k = Kisi.Ilk; k.beden = b; k.ten = t; k.renk = r; k = k.SacSec(s); int v = k.Kod(); nk++; if (v < 0 || v > 4095 || !gor.Add(v) || !Kisi.KodOku(v).AyniGorunus(k)) ko = false; }
        for (int v = 0; v < 4096; v++) { var k = Kisi.KodOku(v); if (k.ten < 0 || k.ten >= Kisi.TEN.Length || k.renk < 0 || k.renk >= Kisi.RENK.Length || Array.IndexOf(Kisi.Saclar(k.beden), k.Sac) < 0) ko = false; }
        Kontrol("Arkadaş kodu: 12 bitte gidiş dönüş, 0 = varsayılan, bilinmeyen değer geçerli kişiye döner", ko, nk + " kişi");

        var kd = Kisi.Ilk; kd.beden = Kisi.KADIN; var e2 = kd.SacSec(5); e2.beden = Kisi.ERKEK;
        Kontrol("Her gövde kendi saçını hatırlar", e2.Sac == Kisi.Ilk.Sac && kd.Sac == Kisi.Saclar(Kisi.KADIN)[0] && e2.sacK == 5, Kisi.SAC[kd.Sac]);

        bool bozuk = Kisi.Oku(null).AyniGorunus(i) && Kisi.Oku("1,2").AyniGorunus(i) && !Kisi.Oku("1,2").secildi && Kisi.Oku("x,y,z,q,w").AyniGorunus(i);
        var ks = Kisi.Oku("1,99,-3,16,2");   // ten ve iki saç bu sürümde yok: yalnız onlar varsayılan
        // 2026-12-26: on altı saç iki gövdede de seçilir; sıra ve kimlik değişmez (eski sekiz önde), kod 4 bite sığar.
        string[] eskiSac = { "anime", "kisa", "yan", "kazima", "orgu", "topuz", "atkuyrugu", "iki_orgu" }; bool sr16 = Kisi.SAC.Length == 16 && Kisi.SAC_AD.Length == 16; for (int j = 0; j < 8; j++) sr16 &= Kisi.SAC[j] == eskiSac[j];
        for (int b = 0; b < 2; b++) { var g = new System.Collections.Generic.HashSet<int>(Kisi.Saclar(b)); sr16 &= g.Count == 16 && Kisi.Saclar(b).Length == 16; }
        Kontrol("Saçlar: ilk sekiz kimlik aynı, on altısı iki gövdede de var", sr16 && Kisi.Saclar(0)[0] == 0 && Kisi.Saclar(1)[0] == 6, Kisi.SAC.Length + " saç");
        Kontrol("Bozuk ya da bilinmeyen değer varsayılana döner, kalanı durur", bozuk && ks.beden == 1 && ks.ten == Kisi.TEN_ILK && ks.sacE == i.sacE && ks.sacK == i.sacK && ks.renk == 2, ks.Yaz());

        const string ESKI = "1,2;0,6,10,14,18,24";
        Kontrol("Eski dolapta alan yok: varsayılan kişi", Kisi.DolapAlani(ESKI) == null && Kisi.DolapAlani("") == null && Kisi.Oku(Kisi.DolapAlani(ESKI)).AyniGorunus(i), "");
        string a = ESKI + ";t=5;b=1,4,0,6,1", c = "3;0,6,10,14,18,24;t=2;b=0,1,2,6,3";
        string ab = Bulut.DolapBirlestir(a, c), ba = Bulut.DolapBirlestir(c, a), eskiOn = Bulut.DolapBirlestir(ESKI, a), eskiArka = Bulut.DolapBirlestir(a, ESKI);
        Kontrol("iCloud: kişi öndekinden; önde yoksa öbüründen; takım ödülü bozulmaz", Kisi.DolapAlani(ab) == "1,4,0,6,1" && Kisi.DolapAlani(ba) == "0,1,2,6,3" && Kisi.DolapAlani(eskiOn) == "1,4,0,6,1" && Kisi.DolapAlani(eskiArka) == "1,4,0,6,1" && Bulut.DolapTakim(ab) == 7 && Bulut.DolapTakim(eskiOn) == 5, ab);
        Kontrol("Birleşme durağan (iki kez aynı sonuç)", Bulut.DolapBirlestir(ab, c) == ab && Bulut.DolapBirlestir(ab, ab) == ab, "");
        // Eski sürüm (alanı bilmeyen) dolabı yazarken ilk iki alanı aynı yerde bulur.
        var p = ab.Split(';'); Kontrol("Alan sırası: sahip;giyili önde kalır (eski sürüm okur)", p[0] == "1,2,3" && p[1] == "0,6,10,14,18,24", "");

        Console.WriteLine((kalan == 0 ? "KISI OK" : "KISI FAIL") + " (" + gecen + "/" + (gecen + kalan) + ")");
        return kalan == 0 ? 0 : 1;
    }
}
