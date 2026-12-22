// Oyun tarzı kaydı (2026-12-22, yol haritası madde 18 "Online: önce arkadaşın kayıtlı oyun tarzına karşı eşzamansız maç";
// yasin: "ikinci, üçüncü fazları bulunan geliştirmelerin hepsini de tamamla"). Oyuncu maç oynadıkça vuruş seçimi, yönü ve servisi
// sayılır (TarzSayac); paylaşılınca 0..31'lik küçük bir özete iner (TarzOzet, Core/ArkadasKod.cs taşır) ve arkadaşın telefonunda
// mevcut rakip sisteminin (Style + Match.RakipVur) karar tablosu olur. Yeni bir yapay zekâ ya da fizik yok: aynı vuruşlar, aynı
// erişim ve hata modeli; yalnız "hangi vuruş, hangi yöne" sorusunu arkadaşın alışkanlığı yanıtlar.
// Kurallar:
//  • Yalnız gerçek maç sayılır (kariyer ve arkadaş maçı), antrenman sayılmaz. Her yeni maçta eski sayılar UNUT ile küçülür: özet
//    son ~6 maçın oyuncusudur, ilk günkü acemi değil.
//  • Az veriyle uç değer çıkmaz: her pay ONCEL kadar "dengeli oyuncu" vuruşuyla karıştırılır.
//  • Güç satılmaz ve şişirilmez: özetten çıkan Style her zaman kariyer rakiplerinin bandında kalır (StilYap'taki sınırlar), yani her
//    arkadaş yenilebilir ve yenebilir. BotMac "Arkadaş maçı" satırları ölçer.
//  • Yönler vuranın kendi sağına göre yazılır (raket hep sağ elde). Rakip kortun öbür yanında olduğu için işaret ters çevrilir.
// Saf C# (UnityEngine yok).
using System;

namespace TennisSmash.Core
{
    // Paylaşılan özet. Bütün alanlar 0..31 (ArkadasKod beş bit yazar); pay = değer / 31.
    public class TarzOzet
    {
        public const int YER = 6, SERIT = 5, YON = 3, UST = 31;
        public readonly int[] vurus = new int[YER];           // yer vuruşları, Vurus sırası: Güvenli, Topspin, Sert, Slice, Drop, Lob
        public readonly int[,] serit = new int[2, SERIT];     // [0 forehand, 1 backhand][kendi solundaki çizgi .. sağındaki çizgi]
        public readonly int[] servisYon = new int[YON];       // dışa, gövdeye, T'ye
        public int acik, servisGuc, servisSlice, file, hata;  // açık korta oynama payı, ilk servis gücü, slice servis payı, fileye çıkış, hata payı (×HATA_KAT)
        public const float HATA_KAT = 3f, FILE_KAT = 2f;

        public static float Pay(int v) { return Math.Max(0, Math.Min(UST, v)) / (float)UST; }
        public static int Kod(float pay) { return Math.Max(0, Math.Min(UST, (int)Math.Round(pay * UST))); }
        public float VurusPay(Vurus v) { int i = (int)v; if (i >= YER) return 0f; int top = 0; for (int k = 0; k < YER; k++) top += vurus[k]; return top > 0 ? vurus[i] / (float)top : 0f; }
        public Vurus EnSik { get { int en = 0; for (int i = 1; i < YER; i++) if (vurus[i] > vurus[en]) en = i; return (Vurus)en; } }
        public bool Ayni(TarzOzet o)
        {
            if (o == null || acik != o.acik || servisGuc != o.servisGuc || servisSlice != o.servisSlice || file != o.file || hata != o.hata) return false;
            for (int i = 0; i < YER; i++) if (vurus[i] != o.vurus[i]) return false;
            for (int k = 0; k < 2; k++) for (int i = 0; i < SERIT; i++) if (serit[k, i] != o.serit[k, i]) return false;
            for (int i = 0; i < YON; i++) if (servisYon[i] != o.servisYon[i]) return false;
            return true;
        }
    }

    public class TarzSayac
    {
        public const float UNUT = .85f, ONCEL = 24f, ONCEL_SERVIS = 8f;
        // Dengeli oyuncunun payları (öncel): Güvenli, Topspin, Sert, Slice, Drop, Lob; şeritler ortadan çapraza yakın; servis üç yöne eşit.
        static readonly float[] ILK_VURUS = { .18f, .46f, .16f, .12f, .04f, .04f }, ILK_SERIT = { .16f, .26f, .16f, .26f, .16f };
        const float ILK_ACIK = .55f, ILK_GUC = .5f, ILK_SLICE = .15f, ILK_FILE = .08f, ILK_HATA = .12f;

        public readonly float[] vurus = new float[TarzOzet.YER], servisYon = new float[TarzOzet.YON];
        public readonly float[,] serit = new float[2, TarzOzet.SERIT];
        public float acikN, acikVar, servisN, servisGuc, servisSlice, sayi, file, ralliVurus, hata;
        public int mac;   // özeti besleyen maç sayısı (hiç azalmaz; kodun hangisinin yeni olduğunu da bu söyler)

        // ---------- maç içi (Match'ten) ----------
        public static int SeritNo(float nisan) { return nisan <= -.6f ? 0 : nisan < -.1f ? 1 : nisan <= .1f ? 2 : nisan < .6f ? 3 : 4; }
        public static float SeritNisan(int no) { return no == 0 ? -VurusTablo.SERIT_DIS : no == 1 ? -VurusTablo.SERIT_IC : no == 2 ? 0f : no == 3 ? VurusTablo.SERIT_IC : VurusTablo.SERIT_DIS; }
        // nisan: kendi sağına göre (+ sağ); acikYon: rakibin boş bıraktığı yan, aynı işaretle (0 = rakip ortada).
        public void Vurdu(Vurus tip, bool bh, float nisan, float acikYon)
        {
            ralliVurus++; int i = (int)tip; if (i >= TarzOzet.YER) return;   // vole ve smaç konumdan çıkar, tercih değil: file payına yansır
            vurus[i]++; serit[bh ? 1 : 0, SeritNo(nisan)]++;
            if (nisan != 0f && acikYon != 0f) { acikVar++; if (nisan * acikYon > 0f) acikN++; }
        }
        // dis: dışa +, T'ye − (nişan büyüklüğüyle); yalnız ilk servis (ikinci servis hep kick, tercih az).
        public void Servis(float guc, float dis, bool slice) { servisN++; servisGuc += guc; if (slice) servisSlice++; servisYon[dis > .1f ? 0 : dis < -.1f ? 2 : 1]++; }

        // ---------- maçlar arası ----------
        // Biten (ya da bırakılan) maçın sayaçlarını ekler; eski maçlar UNUT kadar küçülür.
        public void MacEkle(TarzSayac m)
        {
            if (m == null || m.ralliVurus + m.servisN < 1f) return;
            float u = UNUT; mac++;
            for (int i = 0; i < vurus.Length; i++) vurus[i] = vurus[i] * u + m.vurus[i];
            for (int i = 0; i < servisYon.Length; i++) servisYon[i] = servisYon[i] * u + m.servisYon[i];
            for (int k = 0; k < 2; k++) for (int i = 0; i < TarzOzet.SERIT; i++) serit[k, i] = serit[k, i] * u + m.serit[k, i];
            acikN = acikN * u + m.acikN; acikVar = acikVar * u + m.acikVar; servisN = servisN * u + m.servisN; servisGuc = servisGuc * u + m.servisGuc;
            servisSlice = servisSlice * u + m.servisSlice; sayi = sayi * u + m.sayi; file = file * u + m.file; ralliVurus = ralliVurus * u + m.ralliVurus; hata = hata * u + m.hata;
        }

        static float Top(float[] a) { float s = 0; foreach (float v in a) s += v; return s; }
        static float Karis(float n, float var, float ilk, float oncel) { return (n + ilk * oncel) / (var + oncel); }
        public TarzOzet Ozet()
        {
            var o = new TarzOzet(); float tv = Top(vurus);
            for (int i = 0; i < TarzOzet.YER; i++) o.vurus[i] = TarzOzet.Kod(Karis(vurus[i], tv, ILK_VURUS[i], ONCEL));
            for (int k = 0; k < 2; k++)
            {
                float ts = 0; for (int i = 0; i < TarzOzet.SERIT; i++) ts += serit[k, i];
                for (int i = 0; i < TarzOzet.SERIT; i++) o.serit[k, i] = TarzOzet.Kod(Karis(serit[k, i], ts, ILK_SERIT[i], ONCEL * .5f));
            }
            float ty = Top(servisYon); for (int i = 0; i < TarzOzet.YON; i++) o.servisYon[i] = TarzOzet.Kod(Karis(servisYon[i], ty, 1f / 3f, ONCEL_SERVIS));
            o.acik = TarzOzet.Kod(Karis(acikN, acikVar, ILK_ACIK, ONCEL)); o.servisGuc = TarzOzet.Kod(Karis(servisGuc, servisN, ILK_GUC, ONCEL_SERVIS));
            o.servisSlice = TarzOzet.Kod(Karis(servisSlice, servisN, ILK_SLICE, ONCEL_SERVIS));
            o.file = TarzOzet.Kod(Math.Min(1f, TarzOzet.FILE_KAT * Karis(file, sayi, ILK_FILE, ONCEL)));
            o.hata = TarzOzet.Kod(Math.Min(1f, TarzOzet.HATA_KAT * Karis(hata, ralliVurus, ILK_HATA, ONCEL)));
            return o;
        }

        // Kalıcılık: tam sayı ×10, virgülle; eksik ya da bozuk alan 0. İlk alan maç sayısı.
        float[] Dizi()
        {
            var a = new float[TarzOzet.YER + TarzOzet.YON + 2 * TarzOzet.SERIT + 9]; int n = 0;
            foreach (float v in vurus) a[n++] = v; foreach (float v in servisYon) a[n++] = v;
            for (int k = 0; k < 2; k++) for (int i = 0; i < TarzOzet.SERIT; i++) a[n++] = serit[k, i];
            a[n++] = acikN; a[n++] = acikVar; a[n++] = servisN; a[n++] = servisGuc; a[n++] = servisSlice; a[n++] = sayi; a[n++] = file; a[n++] = ralliVurus; a[n++] = hata; return a;
        }
        public string Kaydet() { var a = Dizi(); var s = new string[a.Length + 1]; s[0] = mac.ToString(); for (int i = 0; i < a.Length; i++) s[i + 1] = ((int)Math.Round(a[i] * 10f)).ToString(); return string.Join(",", s); }
        public void Yukle(string s)
        {
            var p = (s ?? "").Split(','); int v; mac = p.Length > 0 && int.TryParse(p[0], out v) ? Math.Max(0, v) : 0;
            var a = new float[Dizi().Length]; for (int i = 0; i < a.Length && i + 1 < p.Length; i++) if (int.TryParse(p[i + 1], out v)) a[i] = Math.Max(0, Math.Min(1000000, v)) / 10f;
            int n = 0; for (int i = 0; i < vurus.Length; i++) vurus[i] = a[n++]; for (int i = 0; i < servisYon.Length; i++) servisYon[i] = a[n++];
            for (int k = 0; k < 2; k++) for (int i = 0; i < TarzOzet.SERIT; i++) serit[k, i] = a[n++];
            acikN = a[n++]; acikVar = a[n++]; servisN = a[n++]; servisGuc = a[n++]; servisSlice = a[n++]; sayi = a[n++]; file = a[n++]; ralliVurus = a[n++]; hata = a[n++];
        }
    }

    public static class Tarz
    {
        static float Sinir(float v, float a, float b) { return v < a ? a : v > b ? b : v; }

        // Özet + yetenek kademeleri → mevcut rakip karakteri. Sınırlar kariyer kadrosunun uçlarıdır (Core/Kadro.cs + Kariyer.Rakip gücü):
        // en zayıf arkadaş ilk turnuvanın, en güçlüsü dünya finalinin rakibi kadardır.
        public const float HIZ_ALT = 4.6f, HIZ_UST = 5.35f, HATA_ALT = .74f, HATA_UST = 1.02f, HUCUM_UST = .75f, SERVIS_ALT = .38f, SERVIS_UST = 1.04f;
        // Denge (2026-12-22, ArkadasTest, 60 maçlık ölçüm): hep güvenli vuran arkadaşın rakibi hiç kaçırmıyor (bot 11/60, 4,6 dk), hep sert
        // vuranınki kolay yeniliyordu (45/60). Hata payı seçilen vuruşların ortalama riskine göre düzeltilir: alışkanlık kalır, güç eşitlenir.
        public const float RISK_REF = .95f, RISK_US = .8f;
        public static float Risk(TarzOzet z) { float r = 0f; for (int i = 0; i < TarzOzet.YER; i++) r += z.VurusPay((Vurus)i) * VurusTablo.P[i].sapma; return Math.Max(.5f, r); }
        static int Kad(int[] k, Yetenek y) { return k != null && k.Length > (int)y ? Math.Max(1, Math.Min(Ilerleme.KADEME_MAX, k[(int)y])) - 1 : 0; }   // 0..4
        public static Style StilYap(TarzOzet z, int[] kademe, int seviye, Kip kip, string ad, string tamAd)
        {
            float sv = Sinir((seviye - 1) / 29f, 0f, 1f), kp = kip == Kip.Pro ? 1f : kip == Kip.YariYardimli ? .5f : 0f, sert = z.VurusPay(Vurus.Sert), hp = TarzOzet.Pay(z.hata) / TarzOzet.HATA_KAT;
            var s = new Style { tarz = z, tip = -1, ad = ad, tamAd = tamAd };
            s.hiz = Sinir(4.7f + .1f * Kad(kademe, Yetenek.Ayak) + .2f * sv, HIZ_ALT, HIZ_UST);
            s.hata = Sinir((.90f - .0125f * (Kad(kademe, Yetenek.Forehand) + Kad(kademe, Yetenek.Backhand)) - .04f * sv - .04f * kp + (hp - .12f) * .8f) * (float)Math.Pow(RISK_REF / Risk(z), RISK_US), HATA_ALT, HATA_UST);
            s.tepki = Sinir(.225f - .02f * sv - .015f * kp, .18f, .24f);
            s.hucum = Sinir(.08f + 1.3f * sert + .6f * TarzOzet.Pay(z.file) / TarzOzet.FILE_KAT, .08f, HUCUM_UST);
            s.servis = Sinir(.3f + .65f * TarzOzet.Pay(z.servisGuc) + .03f * Kad(kademe, Yetenek.Servis), SERVIS_ALT, SERVIS_UST);
            s.kesme = z.VurusPay(Vurus.Slice) >= KESEN ? Sinir(z.VurusPay(Vurus.Slice), 0f, .5f) : 0f;   // yalnız gerçekten kesen oyuncu "kesen rakip" sayılır (ilk planı file, RakipTaktik.cs)
            s.kisa = 0f;   // drop payı zaten tarz tablosunda; genel drop kuralı arkadaş maçında kapalı (Match.RakipVur)
            s.ipucu = Ipucu(z); return s;
        }
        public const float KESEN = .22f, DROPCU = .1f, SERTCI = .26f, LOBCU = .12f, FILECI = .16f;
        // Tek satır: arkadaşın en belirgin yanı ve nasıl yenilir. Sıra belirginliğe göre; hiçbiri değilse genel cümle.
        public static string Ipucu(TarzOzet z)
        {
            if (z.VurusPay(Vurus.Kisa) >= DROPCU) return "Sık sık kısa top atıyor. Öne hazır bekle, kısa topu derine it.";
            if (z.VurusPay(Vurus.Slice) >= KESEN) return "Çok kesiyor, top alçak gelir. Dizlerini kır, topu kaldır.";
            if (z.VurusPay(Vurus.Sert) >= SERTCI) return "Sert vuruyor. Derin oyna, hata yapmasını bekle.";
            if (TarzOzet.Pay(z.file) / TarzOzet.FILE_KAT >= FILECI) return "Fileye sık geliyor. Lobla üstünden geç ya da yanından pas at.";
            if (z.VurusPay(Vurus.Lob) >= LOBCU) return "Topu yükseltip zaman kazanıyor. Kısa kalan lobu smaçla bitir.";
            return "Topspinle sabırlı oynuyor. Köşeleri aç, onu koştur.";
        }
        // Yön cümlesi (arkadaş kartı): elin en sevdiği taraf. Sağ elli oyuncunun forehand'i kendi soluna giderse çapraz, sağına giderse paralel.
        public static string Yon(TarzOzet z, bool bh)
        {
            int k = bh ? 1 : 0; int sol = z.serit[k, 0] + z.serit[k, 1], sag = z.serit[k, 3] + z.serit[k, 4], capraz = bh ? sag : sol, paralel = bh ? sol : sag;
            return capraz >= paralel + 4 ? "çapraz" : paralel >= capraz + 4 ? "paralel" : "iki yana";
        }
        public static string ServisYon(TarzOzet z)
        {
            int d = z.servisYon[0], g = z.servisYon[1], t = z.servisYon[2];
            return d > g + 2 && d > t + 2 ? "dışa" : t > g + 2 && t > d + 2 ? "T'ye" : g > d + 2 && g > t + 2 ? "gövdeye" : "her yöne";
        }
    }

    public partial class Match
    {
        public readonly TarzSayac tarzim = new TarzSayac();   // benim bu maçtaki tarzım; Kayit maç sonunda (ya da maç bırakılınca) toplar
        void TarzVur(Vurus tip, bool bh, float nisan)
        { if (Antrenman) return; float d = op.x - Court.MID; tarzim.Vurdu(tip, bh, nisan, Math.Abs(d) < .4f ? 0f : d > 0f ? -1f : 1f); }
        // Sağdan (deuce) atarken dışa = kendi soluna, soldan atarken sağına (KareX).
        void TarzServis(float guc, float nisan, bool slice) { if (!Antrenman && !IkinciServis) tarzim.Servis(guc, Sagdan ? -nisan : nisan, slice); }
        // Maç sonunda okunur: hata ve fileye çıkış sayıları mevcut istatistikten gelir (ikinci sayım yok).
        public TarzSayac TarzTopla() { tarzim.sayi = sayiAdet; tarzim.file = fileCikis[0]; tarzim.hata = hataSayi[0]; return tarzim; }

        // Arkadaşın tablosundan vuruş: zar + temasın izin verdiği. Zorlandığı topta sert ya da drop denemez (öteki rakiplerle aynı eşikler).
        const float TARZ_DROP_MAX = .17f, TARZ_LOB_MAX = .15f;
        Vurus TarzVurus(float q)
        {
            var z = stil.tarz; float top = 0f; var w = tarzW;
            for (int i = 0; i < TarzOzet.YER; i++) { w[i] = z.VurusPay((Vurus)i); if (i == (int)Vurus.Kisa) w[i] = Math.Min(w[i], TARZ_DROP_MAX); else if (i == (int)Vurus.Lob) w[i] = Math.Min(w[i], TARZ_LOB_MAX); }
            if (q <= .6f) w[(int)Vurus.Sert] = 0f; if (q < TAKTIK_KISA_Q || me.y < Court.L) w[(int)Vurus.Kisa] = 0f;
            for (int i = 0; i < TarzOzet.YER; i++) top += w[i];
            if (top <= 0f) return Vurus.Topspin;
            float r = Rnd() * top; for (int i = 0; i < TarzOzet.YER; i++) { r -= w[i]; if (r < 0f) return (Vurus)i; } return Vurus.Topspin;
        }
        readonly float[] tarzW = new float[TarzOzet.YER];
        // Yön: önce "açık korta mı" (arkadaşın payı), sonra o yandaki şeritlerden alışkanlığına göre biri. Dönen kort x'i.
        float TarzHedef(bool bh)
        {
            var z = stil.tarz; float d = me.x - Court.MID, acikYon = Math.Abs(d) < .4f ? 0f : d > 0f ? 1f : -1f;   // rakibin sağı −x: boş yan me.x'in tersi, onun gözünden +
            bool ac = Rnd() < Clamp(TarzOzet.Pay(z.acik), .3f, .85f) && acikYon != 0f; float top = 0f; int k = bh ? 1 : 0;
            for (int g = 0; g < 2; g++)
            {
                float r = g == 0 ? 0f : Rnd() * top;
                for (int i = 0; i < TarzOzet.SERIT; i++)
                {
                    float n = TarzSayac.SeritNisan(i); bool acikSerit = n * acikYon > 0f; if (acikYon != 0f && acikSerit != ac) continue;
                    float w = z.serit[k, i] + 1f; if (g == 0) top += w; else { r -= w; if (r < 0f) return SeritX(-n); }
                }
            }
            return Court.MID;
        }
        // Servis nişanı (rakibin gözünden dışa / gövdeye / T'ye), ServisAt'ın beklediği kort işaretine çevrilir.
        float TarzServisNisan()
        {
            var z = stil.tarz; int a = z.servisYon[0] + 1, b_ = z.servisYon[1] + 1, c = z.servisYon[2] + 1; float r = Rnd() * (a + b_ + c), u = Rnd();
            float dis = r < a ? .5f + .35f * u : r < a + b_ ? (u - .5f) * .5f : -(.5f + .35f * u);
            return Sagdan ? dis : -dis;
        }
    }
}
