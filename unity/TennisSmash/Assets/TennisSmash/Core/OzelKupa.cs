// Özel kupalar (2026-12-23, yasin: "Burada bekleyen geliştirme varsa hepsini biritir"; yol haritası madde 10 "App Store etkinlikleri").
// Dünya turundan ayrı, herkese baştan açık, kendi rakipleri olan üç turluk kupalar. App Store etkinliği yalnız duyurudur: kupa açılış
// gününde gelir ve bir daha kapanmaz. Saf C#; kalıcılık metni Game katmanında (Kayit).
// Kurallar:
//  • Süreli ödül yok (yasin kalıcı kuralı): açılış gününden sonra kupa hep oynanır, ödülü azalmaz. Bitiş tarihi, geri sayım, "son
//    gün" yazılmaz. `onde` yalnız ana ekrandaki "Yeni" etiketinin kalktığı gündür; kupa ondan sonra da aynı yerde durur.
//  • Herkese açık olduğu için gücü sabit değildir: oyuncunun Dünya turunda açtığı en ileri turnuvaya denktir (Denk). Rakip gücü, tur
//    Top'u ve kupa Top'u o turnuvanınkidir; böylece özel kupa ne kolay Top kapısı ne de yeni oyuncuya duvar olur.
//  • Kaybedince kupa baştan başlar (Dünya turuyla aynı); turlar arasında bırakılırsa kaldığı yerden sürer. Dünya turunun turnuvası, turu,
//    sıralama puanı ve kupa rafı değişmez.
//  • Kariyer'in dizilerine (T, Kadro.U) eklenmez: kayıt ayrı metindir ve kupayı koduyla tutar, sıra değişse de bozulmaz.
//  • Rakipler uydurmadır (Core/Kadro.cs kuralı): soyad ≤ 5 harf, tipten en çok Kadro.FARK_MAX sapma, ek görünüm katmanı yok.
//  • Salon Sezonu Kupası'nın kendi rakibi yoktur: Dünya turunda seni en çok yenen üç kişi gelir (en çok yenen finalde). Yenilgin yoksa ya
//    da üçten azsa yerini hazır üçlü doldurur. Üçlü ilk turda seçilir, kupa boyunca değişmez; sonuçlar karşılaşma geçmişine de yazılır.
// Adlar gerçek bir turnuvanın adı değildir. Yeni kupa = burada T'ye ek + Dil.cs EN satırları + tool/unity_test/KupaTest.cs.
using System;

namespace TennisSmash.Core
{
    public class KupaTanim
    {
        public string kod, baglanti;       // kod: kayıttaki kimlik (değişmez); baglanti: doğrudan bağlantının son parçası (tennissmash://kupa/<baglanti>)
        public string ad, tanitim, acilisAd; public int zemin; public Sahne sahne;
        public int acilis, onde;           // yyyymmdd: açıldığı gün; "Yeni" etiketinin göründüğü son gün
        public Style[] rakip;              // üç tur sırasıyla; null = seni en çok yenenler
    }

    public class KupaDurum
    {
        public int kupa, proKupa, tur; public bool proSeri;
        public readonly int[] uclu = { -1, -1, -1 };             // süren kupanın kadro sıraları (yalnız rakip == null kupada)
        public readonly int[] gal = new int[3], yen = new int[3]; // kendi rakipleriyle karşılaşma (tur sırasıyla)
    }

    public class OzelKupa
    {
        static Style Y(int tip, string tamAd, string ad, string ipucu, Rutin rutin, Action<Style> fark) { var s = Kadro.Yap(tip, tamAd, ad, ipucu, fark); s.rutin = rutin; return s; }

        public static readonly KupaTanim[] T = {
            new KupaTanim { kod = "iki", baglanti = "iki-yaka", ad = "İki Yaka Kupası", tanitim = "Gün batımında toprak kort. Üç rakip, üç ayrı oyun tarzı.", zemin = 0, sahne = Sahne.IkiYaka, acilis = 20270503, acilisAd = "3 Mayıs 2027", onde = 20270516, rakip = new[] {
                Y(0, "Arda Boran", "Boran", "Boran her topu geri yollar ama servisi yumuşaktır. Servisini karşıla, açığı bekle.", new Rutin(2, 3, .9f, .2f, 7f), s => { s.servis = .36f; s.hiz = 5.3f; }),
                Y(2, "Teo Lanza", "Lanza", "Lanza topu keser ve sık kısa atar. Öne hazır bekle, kısa topu derine it.", new Rutin(1, 2, .78f, .05f, 13f), s => { s.kisa = .165f; s.kesme = .48f; }),
                Y(1, "Viktor Hane", "Hane", "Hane sert vurur ama ayağı ağırdır. Köşeden köşeye oynat.", new Rutin(2, 1, 1.05f, .3f, 4f), s => { s.hucum = .76f; s.hiz = 4.5f; s.hata = .78f; }) } },
            new KupaTanim { kod = "maraton", baglanti = "toprak-maratonu", ad = "Toprak Maratonu", tanitim = "Toprakta uzun ralliler. Üç rakip de her topu geri yollar.", zemin = 0, sahne = Sahne.Zemin, acilis = 20270521, acilisAd = "21 Mayıs 2027", onde = 20270606, rakip = new[] {
                Y(0, "Hugo Perle", "Perle", "Perle ralliyi hiç bırakmaz ama saldırmaz. Sayıyı sen aç, sert vuruşla bitir.", new Rutin(3, 3, .82f, .1f, 9f), s => { s.hucum = .085f; s.hiz = 4.8f; s.hata = 1.03f; }),
                Y(0, "Mert Ozan", "Ozan", "Ozan çok hızlı koşar, servisi zayıftır. Servisini karşıla, ters köşeye oyna.", new Rutin(2, 2, .8f, 0f, 11f), s => { s.hiz = 5.5f; s.servis = .34f; s.hata = 1.05f; }),
                Y(0, "Anton Veld", "Veld", "Veld az hata yapar ve erken hazırlanır. Sabırlı ol, kısa topla öne çek.", new Rutin(3, 2, .95f, .3f, 6f), s => { s.hata = .9f; s.tepki = .2f; s.hucum = .12f; }) } },
            new KupaTanim { kod = "vole", baglanti = "cim-ve-vole", ad = "Çim ve Vole Kupası", tanitim = "Hızlı çim kort. Üç rakip de fırsat bulunca fileye gelir.", zemin = 2, sahne = Sahne.Cim, acilis = 20270625, acilisAd = "25 Haziran 2027", onde = 20270711, rakip = new[] {
                Y(2, "Ewan Pryce", "Pryce", "Pryce keserek fileye yaklaşır. Lobla üstünden geç ya da yanından pas at.", new Rutin(0, 1, .92f, .15f, 0f), s => { s.fileci = true; s.hucum = .36f; s.kesme = .5f; }),
                Y(1, "Colin Thorp", "Thorp", "Thorp servisten sonra fileye koşar. Servisi alçak karşıla, ayaklarına indir.", new Rutin(1, 1, 1.05f, .1f, 4f), s => { s.fileci = true; s.hucum = .84f; s.servis = 1.0f; }),
                Y(2, "Niels Bergh", "Bergh", "Bergh fileye hızlı gelir ve az hata yapar. Lobu derin at, sabırlı ol.", new Rutin(0, 2, .85f, .2f, 0f), s => { s.fileci = true; s.hucum = .36f; s.hiz = 5.2f; s.hata = .84f; }) } },
            new KupaTanim { kod = "projektor", baglanti = "projektor", ad = "Projektör Kupası", tanitim = "Işıklar altında mavi sert kort. Üç rakip de sert servis atar.", zemin = 1, sahne = Sahne.Projektor, acilis = 20270827, acilisAd = "27 Ağustos 2027", onde = 20270912, rakip = new[] {
                Y(1, "Stefan Kranz", "Kranz", "Kranz sert servis atar, rallide yavaştır. İlk topu geri yolla, koştur.", new Rutin(1, 2, 1.0f, .35f, 3f), s => { s.servis = 1.06f; s.hiz = 4.4f; }),
                Y(1, "Baran Uluç", "Uluç", "Uluç servisle ve ilk vuruşla sayı arar. Servisi derin karşıla.", new Rutin(2, 0, 1.08f, .1f, 5f), s => { s.servis = 1.1f; s.hucum = .78f; }),
                Y(1, "Grant Locke", "Locke", "Locke'un servisi çok hızlıdır ve az hata yapar. Topu oyunda tut, ralliyi uzat.", new Rutin(0, 1, 1.02f, .5f, 0f), s => { s.servis = 1.15f; s.hata = .74f; }) } },
            new KupaTanim { kod = "salon", baglanti = "salon-sezonu", ad = "Salon Sezonu Kupası", tanitim = "Kapalı salonda rövanş. Turda seni en çok yenenler burada karşına çıkar.", zemin = 1, sahne = Sahne.Salon, acilis = 20271112, acilisAd = "12 Kasım 2027", onde = 20271128 },
        };
        public static int N { get { return T.Length; } }
        public const int TUR_N = Kariyer.TUR_N;

        public readonly KupaDurum[] d = new KupaDurum[T.Length];
        public OzelKupa() { for (int i = 0; i < d.Length; i++) d[i] = new KupaDurum(); }

        // ---------- açılış ----------
        public static bool Acik(int k, int gun) { return gun >= T[k].acilis; }
        // Ana ekranda ve listenin başında öne çıkar: açık, etkinliği sürüyor ve kupası henüz alınmadı.
        public bool Yeni(int k, int gun) { return Acik(k, gun) && gun <= T[k].onde && d[k].kupa == 0; }
        public int YeniKupa(int gun) { for (int k = 0; k < N; k++) if (Yeni(k, gun)) return k; return -1; }
        public static int AcikAdet(int gun) { int n = 0; for (int k = 0; k < N; k++) if (Acik(k, gun)) n++; return n; }
        // Henüz açılmamışların ilki (listede tek satır); hepsi açıksa -1.
        public static int Siradaki(int gun) { int en = -1; for (int k = 0; k < N; k++) if (!Acik(k, gun) && (en < 0 || T[k].acilis < T[en].acilis)) en = k; return en; }
        // Listenin sırası: yeni kupa en üstte, sonra açılmışlar en son açılandan geriye.
        public int[] Sira(int gun)
        {
            var l = new System.Collections.Generic.List<int>(); for (int k = 0; k < N; k++) if (Acik(k, gun)) l.Add(k);
            l.Sort((a, b) => { int c = Yeni(b, gun).CompareTo(Yeni(a, gun)); return c != 0 ? c : T[b].acilis.CompareTo(T[a].acilis); }); return l.ToArray();
        }
        // Doğrudan bağlantı: tennissmash://kupa/<baglanti>. -1 = kupa bağlantısı değil, N = kupa ekranı ama kupası tanınmadı (yalnız liste açılır).
        public const string SEMA = "tennissmash";
        public static int Baglanti(string url)
        {
            if (string.IsNullOrEmpty(url) || url.Length > 200) return -1; string bas = SEMA + "://kupa"; if (!url.StartsWith(bas, StringComparison.OrdinalIgnoreCase)) return -1;
            string s = url.Substring(bas.Length); int q = s.IndexOfAny(new[] { '?', '#' }); if (q >= 0) s = s.Substring(0, q);
            if (s.Length > 0 && s[0] != '/') return -1; s = s.Trim('/');
            for (int k = 0; k < N; k++) if (string.Equals(T[k].baglanti, s, StringComparison.OrdinalIgnoreCase)) return k;
            return N;
        }

        // Deneme: tennissmash://kupa/<baglanti>?deneme o oturumda bütün kupaları açık sayar (TestFlight'ta açılış gününden önce bakmak için;
        // telefonun tarihini ileri almak günlük hediyeyi bozardı). Mağaza sürümünde de zararsız: kupanın ödülü turdakiyle aynıdır, süreli değildir.
        public const int DENEME_GUN = 20991231;
        public static bool Deneme(string url) { return Baglanti(url) >= 0 && url.IndexOf("?deneme", StringComparison.OrdinalIgnoreCase) > 0; }

        // ---------- güç ve ödül: oyuncunun açtığı en ileri turnuvaya denk ----------
        public static int Denk(Kariyer K) { return Math.Max(0, Math.Min(Kariyer.T.Length - 1, K.acik)); }
        public static int TurTop(Kariyer K) { return Kariyer.TurTop(Denk(K)); }
        public static int KupaTop(Kariyer K) { return Kariyer.T[Denk(K)].kupaTop; }

        // ---------- rakipler ----------
        static readonly int[] HAZIR = { 18, 20, 19 };   // Rusu, Erol, Brand: Salon şampiyonasının üçlüsü (Kadro blok 6)
        // Seni en çok yenen üç kadro sırası, azdan çoğa (en çok yenen finalde). Eşitlikte senin daha az yendiğin öne geçer.
        public static int[] EnCokYenen(Kariyer K)
        {
            var l = new System.Collections.Generic.List<int>(); for (int i = 0; i < Kadro.N; i++) if (K.yen[i] > 0) l.Add(i);
            l.Sort((a, b) => { int c = K.yen[b].CompareTo(K.yen[a]); if (c != 0) return c; c = K.gal[a].CompareTo(K.gal[b]); return c != 0 ? c : a.CompareTo(b); });
            if (l.Count > 3) l.RemoveRange(3, l.Count - 3);
            for (int h = HAZIR.Length - 1; h >= 0 && l.Count < 3; h--) if (!l.Contains(HAZIR[h])) l.Add(HAZIR[h]);
            l.Reverse(); return l.ToArray();
        }
        static bool Gecerli(int[] u) { for (int i = 0; i < 3; i++) if (u[i] < 0 || u[i] >= Kadro.N) return false; return u[0] != u[1] && u[1] != u[2] && u[0] != u[2]; }
        public int[] Uclu(int k, Kariyer K) { return d[k].tur > 0 && Gecerli(d[k].uclu) ? d[k].uclu : EnCokYenen(K); }
        // Kadro sırası (karşılaşma geçmişi için); kupanın kendi rakibiyse -1.
        public int KadroNo(int k, int tur, Kariyer K) { return T[k].rakip != null ? -1 : Uclu(k, K)[tur]; }
        public Style HamRakip(int k, int tur, Kariyer K) { return T[k].rakip != null ? T[k].rakip[tur] : Kadro.U[Uclu(k, K)[tur]]; }
        public Style Rakip(int k, int tur, Kariyer K) { return Kariyer.Finalist(Kariyer.Guclendir(HamRakip(k, tur, K), Kariyer.T[Denk(K)].guc + tur * .25f), tur); }
        public Style SimdiRakip(int k, Kariyer K) { return Rakip(k, d[k].tur, K); }

        // ---------- maç sonu ----------
        public Kariyer.Sonuc MacBitti(int k, bool kazandi, bool pro, Kariyer K, int benOyun = -1, int oOyun = -1)
        {
            var q = d[k]; var r = new Kariyer.Sonuc(); int no = KadroNo(k, q.tur, K); var uclu = T[k].rakip == null ? (int[])Uclu(k, K).Clone() : null;
            r.siraOnce = r.siraSonra = K.SiraNo; K.TempoMac(kazandi, ref r);   // rakip temposu ortak (Core/Tempo.cs)
            q.proSeri = (q.tur == 0 || q.proSeri) && pro;
            if (no >= 0) { if (kazandi) K.gal[no]++; else K.yen[no]++; K.sonBen[no] = benOyun; K.sonO[no] = oOyun; }
            else if (kazandi) q.gal[q.tur]++; else q.yen[q.tur]++;
            if (!kazandi) { r.elendi = true; Bastan(q); return r; }
            r.ekTop = TurTop(K);
            if (q.tur < TUR_N - 1) { q.tur++; if (uclu != null) Array.Copy(uclu, q.uclu, 3); return r; }
            r.kupaAldi = true; q.kupa++; r.ekTop += KupaTop(K); if (q.proSeri) { r.proKupa = true; q.proKupa++; }
            Bastan(q); return r;
        }
        static void Bastan(KupaDurum q) { q.tur = 0; q.proSeri = false; q.uclu[0] = q.uclu[1] = q.uclu[2] = -1; }

        // ---------- kayıt ----------
        // "1;kod:kupa:pro:tur:seri:u0.u1.u2:g0.y0.g1.y1.g2.y2;…" Kupa koduyla bulunur; bilinmeyen kod ve bozuk alan atlanır.
        public string Kaydet()
        {
            var sb = new System.Text.StringBuilder("1");
            for (int k = 0; k < N; k++)
            {
                var q = d[k]; bool bos = q.kupa == 0 && q.tur == 0; for (int i = 0; i < 3; i++) if (q.gal[i] + q.yen[i] > 0) bos = false; if (bos) continue;
                sb.Append(';').Append(T[k].kod).Append(':').Append(q.kupa).Append(':').Append(q.proKupa).Append(':').Append(q.tur).Append(':').Append(q.proSeri ? 1 : 0)
                  .Append(':').Append(q.uclu[0]).Append('.').Append(q.uclu[1]).Append('.').Append(q.uclu[2]).Append(':');
                for (int i = 0; i < 3; i++) sb.Append(i > 0 ? "." : "").Append(q.gal[i]).Append('.').Append(q.yen[i]);
            }
            return sb.ToString();
        }
        static int Say(string s, int alt, int ust) { int v; return int.TryParse(s, out v) ? Math.Max(alt, Math.Min(ust, v)) : alt; }
        public bool Yukle(string s)
        {
            for (int k = 0; k < N; k++) d[k] = new KupaDurum();
            if (string.IsNullOrEmpty(s)) return false; var p = s.Split(';'); if (p[0] != "1") return false;
            for (int a = 1; a < p.Length; a++)
            {
                var f = p[a].Split(':'); if (f.Length < 7) continue; int k = -1; for (int i = 0; i < N; i++) if (T[i].kod == f[0]) k = i; if (k < 0) continue;
                var q = d[k]; q.kupa = Say(f[1], 0, int.MaxValue); q.proKupa = Say(f[2], 0, q.kupa); q.tur = Say(f[3], 0, TUR_N - 1); q.proSeri = q.tur > 0 && f[4] == "1";
                var u = f[5].Split('.'); if (u.Length == 3) for (int i = 0; i < 3; i++) q.uclu[i] = Say(u[i], -1, int.MaxValue);
                if (T[k].rakip == null && q.tur > 0 && !Gecerli(q.uclu)) Bastan(q);   // üçlüsü bilinmeyen yarım kupa: baştan (ödül kaybı yok, kupalar durur)
                var g = f[6].Split('.'); if (g.Length == 6) for (int i = 0; i < 3; i++) { q.gal[i] = Say(g[2 * i], 0, int.MaxValue); q.yen[i] = Say(g[2 * i + 1], 0, int.MaxValue); }
            }
            return true;
        }
        // iCloud (Core/Bulut.cs): kupalar ve karşılaşmalar hiç geri gitmez (büyüğü); süren tur öndeki kayıttan, onda kupa hiç yoksa öbüründen.
        public static string Birlestir(string on, string arka)
        {
            var r = new OzelKupa(); var o = new OzelKupa(); bool vr = r.Yukle(on), vo = o.Yukle(arka);
            if (!vr && !vo) return ""; if (!vr) return arka; if (!vo) return on;
            for (int k = 0; k < N; k++)
            {
                var a = r.d[k]; var b = o.d[k]; bool bos = a.kupa == 0 && a.tur == 0 && a.gal[0] + a.yen[0] == 0;
                if (bos) { a.tur = b.tur; a.proSeri = b.proSeri; Array.Copy(b.uclu, a.uclu, 3); }
                a.kupa = Math.Max(a.kupa, b.kupa); a.proKupa = Math.Max(a.proKupa, b.proKupa);
                for (int i = 0; i < 3; i++) { a.gal[i] = Math.Max(a.gal[i], b.gal[i]); a.yen[i] = Math.Max(a.yen[i], b.yen[i]); }
            }
            return r.Kaydet();
        }
    }
}
