// Sayı klibi (2026-12-19, yasin: yol haritası 4. madde "maçın en iyi sayısını kısa video olarak kaydetmek", "Hepsini yap paralelde").
// Neden ekran kaydı değil, yeniden oynatma: maç sırasında hiçbir şey kaydedilmez, yalnız Match'e giden girdiler (dokunuş,
// kaydırma, koşu, kare süresi) küçük bir listeye yazılır (kare başına bir kayıt; 3 dakikalık maç ≈ 22 bin kayıt, ~1 MB).
// Core sabit adımlı ve kendi zarıyla (System.Random(tohum)) çalıştığı için aynı tohum + aynı girdi dizisi aynı maçı verir
// (TekrarTest bunu kare kare sınar). Maç bitince en iyi sayı seçilir; oyuncu isterse aynı sayı yeniden oynatılır ve o sırada
// videoya çekilir (Game/KlipKayit.cs). Böylece maçın akışı hiç durmaz, kayıt izni sorulmaz, HUD videoya girmez.
//  • Kaydedilen: Match'in dışarıdan çağrılan bütün değiştiricileri (OnTouchDown, SwipeShot, SwipeServe, RunTo, GirisYaz, Update ve
//    Update anındaki hitStopKapali). Onizle yalnız okur (TekrarTest, özgün koşuda her kare Onizle çağırıp tekrarında çağırmaz).
//  • Kaydedilmeyen: antrenman (ödül paneli yok). Online maç gelince de kayıt aynı (girdiler yerel), seçim maç bitince.
//  • Sayı sınırları: sayı, önceki sayının arası bitince başlar; klip son topu atıştan KLIP_ONCE sn önce başlar (ilk servis
//    hatası ve bekleme kesilir), sayıdan sonra sevinç bitince (en çok KLIP_SEVINC / maç sonunda KLIP_MAC_SONU sn) biter.
//    Klip KLIP_EN_UZUN sn'yi aşarsa başı kesilir (sayının sonu hep görünür).
//  • En iyi sayı: önce benim kazandığım sayılar; puan ralli uzunluğu, uzun ralli, ace, smaç/süper vuruşla bitiş, mükemmel
//    vuruşlarım ve alınan önemli sayıdan (break < set < maç). Çift hatayla ya da rakibin hatasıyla biten sayı geriye düşer.
//    Eşitlikte sonraki sayı (maçın sonuna yakın olan) seçilir.
using System;
using System.Collections.Generic;

namespace TennisSmash.Core
{
    public enum KayitOp : byte { Dokun, Kaydir, Servis, Kos, Guncelle, Uzak, Giris }   // Uzak: canlı maçta ağdan gelen olay (Core/Canli.cs)

    public struct KayitAdim
    {
        public KayitOp op; public bool azalt; public float dt, x, y, sure; public SwipeInput sw; public CanliOlay uzak;
    }

    // Klipte öne çıkan şey (Game etiketi buna göre yazar).
    public enum KlipNeden : byte { Sayi, Ralli, UzunRalli, Ace, Smac, Super, Break, Set, Mac }

    public struct SayiBilgi
    {
        public int bas, atis, sayi, son;      // kare numaraları: sayının başı, son atış, Ev.Sayi karesi, klibin son karesi
        public int klipBas;                   // klibin ilk karesi (KlipSinir sonrası)
        public int kazanan, ralli, mukemmel;  // mukemmel: bu sayıdaki mükemmel vuruşlarım
        public bool ace, smac, super, uzun, kritikAlindi, macSonu; public Kritik kritik; public Ev bitis;
        public int puan; public KlipNeden neden;
        public float Sure;                    // klibin gerçek süresi (sn)
    }

    public sealed class MacKaydi
    {
        public const float KLIP_ONCE = .45f, KLIP_SEVINC = 1.9f, KLIP_MAC_SONU = 6.5f, KLIP_EN_UZUN = 20f;
        public readonly int tohum; public readonly MatchOptions secenek;
        public readonly List<KayitAdim> adim = new List<KayitAdim>(8192);
        // Kare k: adim listesinde k. Guncelle'nin yeri ve o kareye kadar biriken gerçek süre (sn, Update'in .05 sınırıyla).
        public readonly List<int> kareAdim = new List<int>(8192); public readonly List<float> kareZaman = new List<float>(8192);
        public readonly List<SayiBilgi> sayilar = new List<SayiBilgi>();
        public int KareSayisi { get { return kareAdim.Count; } }
        float zaman; bool acik, sayiOldu; SayiBilgi s; Faz oncekiFaz = Faz.Servis; int sonVuranTur = -1; Vurus sonTur; bool sonSuper; float sayiZaman;

        public MacKaydi(int tohum, MatchOptions secenek) { this.tohum = tohum; this.secenek = secenek; }

        internal void Ekle(KayitAdim a) { adim.Add(a); }
        internal void Kare(float dt, bool azalt)
        {
            kareAdim.Add(adim.Count); adim.Add(new KayitAdim { op = KayitOp.Guncelle, dt = dt, azalt = azalt });
            zaman += Math.Min(dt, .05f); kareZaman.Add(zaman);
        }

        // Update'ten hemen sonra: olay tamponundan sayının özetini çıkarır (kare = son kaydedilen kare).
        internal void Izle(Match m)
        {
            int k = KareSayisi - 1;
            if (!acik && m.faz != Faz.Bitti && !sayiOldu) { acik = true; s = new SayiBilgi { bas = k, atis = -1, sayi = -1, son = -1, kazanan = -1 }; }
            for (int i = 0; i < m.evN; i++)
            {
                var e = m.ev[i];
                switch (e.tip)
                {
                    case Ev.Atis: if (acik && !sayiOldu) s.atis = k; break;
                    case Ev.Vurus: sonVuranTur = e.taraf; sonTur = e.vurus; sonSuper = false; if (e.taraf == 0 && e.mukemmel) s.mukemmel++; break;
                    case Ev.Super: if (e.taraf == sonVuranTur) sonSuper = true; break;
                    case Ev.Ace: s.ace = true; s.bitis = Ev.Ace; break;
                    case Ev.CiftHata: case Ev.Disari: case Ev.Yetisemedi: s.bitis = e.tip; break;
                    case Ev.Kritik: s.kritik = (Kritik)(int)e.guc; s.kritikAlindi = e.mukemmel; break;
                    case Ev.MacSonu: s.macSonu = true; break;
                    case Ev.Sayi:
                        if (!acik) break;
                        sayiOldu = true; s.sayi = k; s.kazanan = e.taraf; s.ralli = m.ralli; s.uzun = m.ralli >= Match.UZUN_RALLI;
                        if (s.bitis == 0 && s.ace == false) s.bitis = Ev.Sayi;
                        bool vurusla = sonVuranTur == e.taraf && s.bitis != Ev.CiftHata && s.bitis != Ev.Disari && s.bitis != Ev.Sayi;
                        s.smac = vurusla && sonTur == Vurus.Smac; s.super = vurusla && sonSuper; sayiZaman = zaman;
                        break;
                }
            }
            if (sayiOldu)
            {
                bool araBitti = (oncekiFaz == Faz.Ara && m.faz != Faz.Ara) || m.faz == Faz.Bitti;
                bool sevincBitti = zaman - sayiZaman >= (s.macSonu ? KLIP_MAC_SONU : KLIP_SEVINC);
                if (araBitti || sevincBitti) { s.son = araBitti && m.faz != Faz.Bitti ? k - 1 : k; Kapat(); }
            }
            oncekiFaz = m.faz;
        }

        // Sevinç bitmeden kayıt durursa (maç yarıda bırakıldı) açık sayı alınmaz: kesik klip olmasın.
        void Kapat()
        {
            KlipSinir(ref s); Puanla(ref s); sayilar.Add(s);
            acik = false; sayiOldu = false; sonVuranTur = -1; sonSuper = false;
        }

        float Zaman(int k) { return k < 0 ? 0f : kareZaman[k]; }
        void KlipSinir(ref SayiBilgi x)
        {
            int b = x.bas;
            if (x.atis >= 0)
            {   // son atıştan KLIP_ONCE gerçek sn önce (ama sayının başından önce değil)
                float hedef = Zaman(x.atis) - KLIP_ONCE; int k = x.atis; while (k > x.bas && Zaman(k - 1) > hedef) k--; b = k;
            }
            float son = Zaman(x.son);
            while (son - Zaman(b - 1) > KLIP_EN_UZUN && b < x.sayi) b++;
            x.klipBas = b; x.Sure = son - Zaman(b - 1);
        }

        static void Puanla(ref SayiBilgi x)
        {
            int p = x.kazanan == 0 ? 1000 : 0;
            p += Math.Min(x.ralli, 30) * 3 + x.mukemmel * 2;
            if (x.uzun) p += 10; if (x.ace) p += 12; if (x.smac) p += 10; if (x.super) p += 8;
            if (x.kritikAlindi && x.kazanan == 0) p += x.kritik == Kritik.Mac ? 24 : x.kritik == Kritik.Set ? 16 : x.kritik == Kritik.Break ? 10 : 0;
            if (x.bitis == Ev.CiftHata) p -= 40; else if (x.bitis == Ev.Disari || x.bitis == Ev.Sayi) p -= 6;
            x.puan = p;
            // Etiket önceliği: maçı bitiren sayı, smaç, ace, süper vuruş, uzun ralli, set, break, ralli, sayı.
            bool benimKritik = x.kritikAlindi && x.kazanan == 0;
            x.neden = benimKritik && x.kritik == Kritik.Mac ? KlipNeden.Mac : x.smac ? KlipNeden.Smac : x.ace ? KlipNeden.Ace : x.super ? KlipNeden.Super
                : x.uzun ? KlipNeden.UzunRalli : benimKritik && x.kritik == Kritik.Set ? KlipNeden.Set : benimKritik && x.kritik == Kritik.Break ? KlipNeden.Break
                : x.ralli >= 4 ? KlipNeden.Ralli : KlipNeden.Sayi;
        }

        // En iyi sayının sırası (yoksa −1). Eşitlikte sonraki.
        public int EnIyi()
        {
            int en = -1;
            for (int i = 0; i < sayilar.Count; i++) if (en < 0 || sayilar[i].puan >= sayilar[en].puan) en = i;
            return en;
        }
    }

    // Kaydı yeniden oynatır: kendi Match'i, kare kare. Görünüm her Kare() sonrası M'yi okur (olay tamponu da geçerlidir).
    public sealed class SayiTekrari
    {
        public readonly Match M; public readonly MacKaydi kayit; public readonly SayiBilgi sayi;
        int adimNo, kare;   // kare: uygulanmış Guncelle sayısı
        public int Kare_ { get { return kare; } }
        public bool Bitti { get { return kare > sayi.son || adimNo >= kayit.adim.Count; } }
        // Klibin içinde geçen gerçek süre (sn): video zaman damgası.
        public float KlipZaman { get { return kare <= sayi.klipBas ? 0f : kayit.kareZaman[kare - 1] - (sayi.klipBas > 0 ? kayit.kareZaman[sayi.klipBas - 1] : 0f); } }

        public SayiTekrari(MacKaydi k, int sayiNo)
        {
            kayit = k; sayi = k.sayilar[sayiNo]; M = new Match(k.tohum, k.secenek) { girisKayittan = true };
        }

        // Klibin başına kadar görüntüsüz ileri sar (3 dakikalık maç ~0,1–0,3 sn; TekrarTest ölçer).
        public void Sar() { float dt; while (kare < sayi.klipBas && Adim(out dt)) { } }

        // Bir kaydedilmiş kare: araya giren girdiler ve bir Update. dt o karenin süresi. Kayıt bittiyse false.
        public bool Adim(out float dt)
        {
            dt = 0f;
            while (adimNo < kayit.adim.Count)
            {
                var a = kayit.adim[adimNo++];
                switch (a.op)
                {
                    case KayitOp.Dokun: M.OnTouchDown(); break;
                    case KayitOp.Kaydir: M.SwipeShot(a.sw); break;
                    case KayitOp.Servis: M.SwipeServe(a.sw); break;
                    case KayitOp.Kos: M.RunTo(a.x, a.y, a.sure); break;
                    case KayitOp.Uzak: M.Uzak(a.uzak); break;
                    case KayitOp.Giris: M.GirisYaz(a.sure, true); break;
                    case KayitOp.Guncelle: M.hitStopKapali = a.azalt; M.Update(a.dt); dt = a.dt; kare++; return true;
                }
            }
            return false;
        }
    }
}
