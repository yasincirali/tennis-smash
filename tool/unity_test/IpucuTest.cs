// İpucu sırası testi (2026-12-29, Core/IpucuSira.cs): ipucu yalnız servis beklenirken açık, top oyuna girince aynı karede kapalı,
// okunmadan kesilen ipucu geri gelir, hiçbir ipucu kaybolmaz ya da iki kez okunmaz.
//   mcs -out:/tmp/ts_ipucu.exe tool/unity_test/IpucuTest.cs unity/TennisSmash/Assets/TennisSmash/Core/*.cs && mono /tmp/ts_ipucu.exe
using System;
using System.Collections.Generic;
using TennisSmash.Core;

public static class IpucuTest
{
    static int hata, adet;
    static void Ok(bool b, string s) { adet++; if (!b) { hata++; Console.WriteLine("FAIL " + s); } }
    const float DT = 1f / 60f;
    static float Kos(IpucuSira s, float sn, bool uygun) { float acik = 0f; for (float t = 0f; t < sn; t += DT) { s.Adim(DT, uygun); if (s.Acik != null) acik += DT; } return acik; }

    public static int Main()
    {
        var s = new IpucuSira(); s.Ekle("tarz"); Ok(Kos(s, 5f, false) == 0f && s.Sayi == 1, "servis yokken açılmaz, bekler");
        s.Adim(DT, true); Ok(s.Acik == "tarz", "servis gelince ilk karede açılır");
        float a = Kos(s, 6f, true); Ok(Math.Abs(a - IpucuSira.SURE) < .1f && s.Sayi == 0 && s.Acik == null, "SURE kadar durur ve biter: " + a);

        s.Ekle("a"); s.Ekle("b"); Kos(s, 1f, true); Ok(s.Adim(DT, false) && s.Acik == null, "top oyuna girince aynı karede kapanır");
        Ok(s.Sayi == 2, "1 sn görünen ipucu okunmuş sayılmaz"); s.Adim(DT, true); Ok(s.Acik == "a", "sonraki serviste baştan");
        a = Kos(s, IpucuSira.OKUNDU + .1f, true); s.Adim(DT, false); Ok(s.Sayi == 1, "OKUNDU'dan uzun görünen ipucu geri gelmez"); s.Adim(DT, true); Ok(s.Acik == "b", "sıradaki gelir"); s.Sil();

        s.Ekle("a"); s.Ekle("b"); a = Kos(s, 9f, true); Ok(Math.Abs(a - 2f * IpucuSira.SURE) < .2f && s.Sayi == 0, "uzun serviste art arda, ikisi de tam süre: " + a);

        s.Ekle("tarz"); s.Ekle("servis", 0); s.Ekle("vurus", 1); var g = new List<string>(); for (int i = 0; i < 1200; i++) if (s.Adim(DT, true) && s.Acik != null) g.Add(s.Acik);
        Ok(string.Join(",", g.ToArray()) == "servis,vurus,tarz", "öne alınan önce: " + string.Join(",", g.ToArray()));
        s.Ekle("tarz"); s.Adim(DT, true); s.Ekle("servis", 0); Ok(s.Acik == "tarz", "açık ipucu değişmez"); Kos(s, IpucuSira.SURE + .5f, true); Ok(s.Acik == "servis", "öne alınan açık olandan sonra gelir"); s.Sil();
        Ok(s.Sayi == 0 && s.Acik == null && !s.Adim(DT, true), "Sil: yeni maça eski ipucu kalmaz");

        s.Ekle("hizli"); s.Ekle("ikinci"); for (int k = 0; k < IpucuSira.EN_COK_ACILIS; k++) { Kos(s, .5f, true); Ok(s.Acik == "hizli", "erken kesilen ipucu " + (k + 1) + ". serviste yine açık"); s.Adim(DT, false); }
        s.Adim(DT, true); Ok(s.Acik == "ikinci", "üç kez erken kesilen ipucu maç boyu dönmez, sıradaki gelir"); s.Sil();
        Ok(s.Ekle("x") && !s.Ekle("x") && !s.Ekle("") && !s.Ekle(null) && s.Sayi == 1, "aynı ve boş cümle girmez"); s.Sil();
        for (int i = 0; i < IpucuSira.EN_COK; i++) s.Ekle("i" + i); Ok(!s.Ekle("fazla") && s.Ekle("onemli", 0) && s.Sayi == IpucuSira.EN_COK && !s.Var("i" + (IpucuSira.EN_COK - 1)), "dolu sıra taşmaz, öne alınan sondakini düşürür");
        Ok(s.Al() == "onemli" && s.Sayi == IpucuSira.EN_COK - 1, "Al: antrenman öndekini alır"); s.Sil(); Ok(s.Al() == null, "boş sıradan Al");

        // Rastgele servis ve ralli araları: her ipucu bir kez okunur, rallide hiç açık kalmaz.
        var r = new Random(4); int okunan = 0, giren = 0; bool rallide = false; string son = null; float sure = 0f;
        for (int k = 0; k < 400; k++)
        {
            if (k < 380 && r.NextDouble() < .4 && s.Ekle("m" + k)) giren++;
            float serv = IpucuSira.OKUNDU * 1.1f + (float)r.NextDouble() * 5f;
            for (float t = 0f; t < serv; t += DT) { s.Adim(DT, true); if (s.Acik != son) { if (son != null && sure >= IpucuSira.OKUNDU) okunan++; son = s.Acik; sure = 0f; } sure += DT; }
            for (int i = 0; i < 30; i++) { s.Adim(DT, false); rallide |= s.Acik != null; } if (son != null && sure >= IpucuSira.OKUNDU + DT) okunan++; son = null; sure = 0f;
        }
        Ok(!rallide, "400 rallinin hiçbirinde ipucu açık değil"); Ok(s.Sayi == 0 && Math.Abs(okunan - giren) <= 2, "giren " + giren + ", okunan " + okunan);
        Console.WriteLine("ipucu: " + adet + " denetim, " + hata + " hata"); return hata == 0 ? 0 : 1;
    }
}
