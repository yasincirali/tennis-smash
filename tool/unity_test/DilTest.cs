// Dil testi (2026-12-18): Türkçe seçiliyken metin değişmez, İngilizce sözlükten gelir, tekil/çoğul, bağlamlı anahtar,
// idempotentlik ve Türkçe büyük harf. Kullanım: tool/core_test.sh (Core/Dil.cs ile derlenir).
using System;
using TennisSmash.Core;

static class DilTest
{
    static int hata;
    static void K(string ad, string olan, string beklenen) { if (olan != beklenen) { hata++; Console.WriteLine("FAIL " + ad + ": '" + olan + "' ≠ '" + beklenen + "'"); } }
    static int Main()
    {
        Dil.Secili = Lisan.Turkce;
        K("tr aynen", Dil.T("Maç puanı"), "Maç puanı");
        K("tr bağlam atılır", Dil.Zemin("Sert"), "Sert");
        K("tr F", Dil.F("{0} top", 1), "1 top");
        K("tr büyük harf", Dil.Ust("Bir maç dahi"), "BİR MAÇ DAHİ");
        int s0 = Dil.Surum; Dil.Secili = Lisan.Ingilizce;
        K("sürüm artar", (Dil.Surum > s0).ToString(), "True");
        K("en", Dil.T("Beraberlik"), "Deuce");
        K("en Av", Dil.T("Av"), "Ad");
        K("en vuruş Sert", Dil.T("Sert"), "Flat");
        K("en zemin Sert", Dil.Zemin("Sert"), "Hard");
        K("en tekil", Dil.F("{0} top", 1), "1 ball");
        K("en çoğul", Dil.F("{0} top", 5), "5 balls");
        K("en çoğul 0", Dil.F("{0} top", 0), "0 balls");
        K("en yer tutucu", Dil.F("Sen {0} – {1} {2} · {3} kort", 2, 1, Dil.T("Duvar"), Dil.Zemin("Çim")), "You 2 – 1 Wall · Grass court");
        K("en büyük harf", Dil.Ust("final"), "FINAL");
        Dil.Eksik.Clear();
        K("idempotent değer", Dil.T(Dil.T("Mükemmel")), "Perfect");
        K("idempotent F", Dil.T(Dil.F("Seviye {0}", 3)), "Level 3");
        Dil.T(Dil.Ust(Dil.T("Duvar"))); Dil.T(Dil.F("{0} {1}", Dil.T("Neon"), Dil.Kucuk(Dil.T("Raket"))));
        K("büyük harf ve birleşik ad", Dil.F("{0} {1}", Dil.T("Neon"), Dil.Kucuk(Dil.T("Raket"))), "Neon racket");
        K("eksik yok", Dil.Eksik.Count.ToString(), "0");
        K("eksik metin Türkçe kalır", Dil.T("Bilinmeyen yazı"), "Bilinmeyen yazı");
        K("eksik kaydı", Dil.Eksik.Contains("Bilinmeyen yazı").ToString(), "True");
        Dil.Eksik.Clear(); Dil.T("XP"); Dil.T("12"); K("kısa metin eksik sayılmaz", Dil.Eksik.Count.ToString(), "0");
        Dil.Secili = Lisan.Turkce;
        Console.WriteLine(hata == 0 ? "Dil testi: tamam" : "Dil testi: " + hata + " hata");
        return hata == 0 ? 0 : 1;
    }
}
