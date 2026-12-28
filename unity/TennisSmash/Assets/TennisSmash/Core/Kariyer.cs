// Kariyer: Dünya turu (2026-12-13, yasin: "menü, level gelişimi, coin kazanımı ... geliştir, iteratif olarak durma"; tur kaydı
// /mnt/project-files/tennis-smash/arge/tur-2-menu.md madde 7). Birdie'deki Dünya Turu'nun tenis karşılığı: dört (2026-12-20'den beri yedi) turnuva, her biri
// üç tur (çeyrek final, yarı final, final). Turnuva kendi kortunda oynanır, rakipler turnuva ilerledikçe güçlenir.
// Kurallar:
//  • Maç kaybedilirse turnuvadan elenirsin ve turnuva baştan başlar; başka ceza yok (Top/XP maç ödülü yine gelir).
//  • Finali kazanınca kupa + kupa ödülü, sonraki turnuva açılır. Son turnuva (Dünya finali) tekrar tekrar oynanır; kupa sayısı birikir.
//  • Turnuva açılması yalnız oynayarak olur (Top'la açılmaz; seviye kuralıyla aynı çizgi).
//  • Güç rakibin Style'ını bozmaz, kopyasını sertleştirir: daha az hata, biraz daha hızlı ayak, daha erken tepki. Kişilik aynı kalır.
// Saf C#; kalıcılık metni Game katmanında (Kayit). Yeni kural = burada + tool/unity_test/BotMac.cs satırı.
using System;

namespace TennisSmash.Core
{
    // Sahne (2026-12-20, yol haritası madde 17 "Yeni kort görselleri ve gece ışığı"): turnuvanın kort görünümü ve ışığı. Fizik
    // zeminden gelir (Surface), sahne yalnız görünüştür; Core bilmez, Game/CourtView, Game/Cevre ve GameRoot.Hava okur.
    // 2026-12-23: IkiYaka ve Projektor yalnız özel kupalarda (Core/OzelKupa.cs). Cim: çim turnuva kortu (Game/CimKort.cs); Çim kupası, Çim
    // ve Vole Kupası ve çimde arkadaş maçı. Sahne.Zemin'li düz çim yalnız menünün arkasındaki kulüp kortu.
    public enum Sahne { Zemin = 0, Istanbul = 1, Gece = 2, Salon = 3, IkiYaka = 4, Projektor = 5, Cim = 6 }

    public class Turnuva
    {
        public string ad, kisa; public int zemin; public float guc; public int kupaTop;
        public Sahne sahne; public int kadro, puan;   // kadro: Kadro.U bloğu (3 rakip); puan: sıralama puanı (kupa = tamamı)
        public Turnuva(string ad, string kisa, int zemin, float guc, int kupaTop, Sahne sahne, int kadro, int puan)
        { this.ad = ad; this.kisa = kisa; this.zemin = zemin; this.guc = guc; this.kupaTop = kupaTop; this.sahne = sahne; this.kadro = kadro; this.puan = puan; }
    }

    public class Kariyer
    {
        // zemin: 0 toprak, 1 sert, 2 çim (GameRoot.ZEMINLER sırası).
        // 2026-12-20 (yasin: "İyileştirmelere devam et tüm planı tamamlaman lazım"; yol haritası madde 6 "Kariyer derinliği: yeni
        // turnuvalar (ör. İstanbul toprak, gece maçı, salon) ve botlara karşı puan sıralaması"): dört turnuva yediye çıktı. Eski
        // dördünün gücü, kupa ödülü ve rakipleri aynı; yeniler araya, güç sırasına girer (İstanbul 1,7; Gece 2,4; Salon 2,7).
        // Hepsi kalıcıdır: süre, sezon ya da kaçırılınca giden ödül yok. Adlar gerçek bir turnuvanın markası değildir.
        // 2026-12-23: iki ad gerçek turnuvalara benziyordu. "İstanbul kupası / Istanbul Cup" (İstanbul Cup, WTA) "Toprak kupası /
        // Clay Cup" oldu; "City Open" (Citi Open, Washington) İngilizcede "Downtown Cup" oldu, Türkçesi "Şehir açık" kaldı. Elenen:
        // "Bosphorus Clay Cup" (İstanbul'da Bosphorus Challenger Cup var). Kort yeri "İstanbul" ve Sahne.Istanbul aynı. Kayıt
        // turnuvayı sırasıyla tutar, adla değil: eski kayıtlar etkilenmez.
        // Eski kayıt (sürüm 1, dört turnuva) ESKI_YENI ile taşınır; kadro blokları eski sırayla kalır (karşılaşma geçmişi bozulmaz).
        public static readonly Turnuva[] T = {
            new Turnuva("Kulüp turnuvası", "Kulüp", 0, 0f, 120, Sahne.Zemin, 0, 100),
            new Turnuva("Şehir açık", "Şehir", 1, 1f, 180, Sahne.Zemin, 1, 200),
            new Turnuva("Toprak kupası", "Toprak", 0, 1.7f, 220, Sahne.Istanbul, 4, 300),
            new Turnuva("Çim kupası", "Çim", 2, 2f, 260, Sahne.Cim, 2, 400),
            new Turnuva("Gece kupası", "Gece", 1, 2.4f, 300, Sahne.Gece, 5, 500),
            new Turnuva("Salon şampiyonası", "Salon", 1, 2.7f, 340, Sahne.Salon, 6, 600),
            new Turnuva("Dünya finali", "Dünya", 1, 3f, 400, Sahne.Zemin, 3, 1000),
        };
        static readonly int[] ESKI_YENI = { 0, 1, 3, 6 };   // sürüm 1 kaydındaki turnuva sırası → bugünkü sıra
        public static int Sira(int kadroBlok) { for (int t = 0; t < T.Length; t++) if (T[t].kadro == kadroBlok) return t; return 0; }
        public const int TUR_N = 3;
        public static readonly string[] TUR_AD = { "Çeyrek final", "Yarı final", "Final" };
        // Güç adımı başına: hata çarpanı (küçük = daha az hata), ayak hızı, tepki. BotMac "Kariyer" bölümü ölçer.
        public const float GUC_HATA = .07f, GUC_HIZ = .18f, GUC_TEPKI = .01f;
        // Tur galibiyeti ek Top'u (maç ödülünün üstüne): turnuva güçlendikçe artar.
        public static int TurTop(int t) { return 15 + 10 * t; }

        public int turnuva, tur, kupa;     // açık en ileri turnuva içinde şu anki turnuva ve tur; toplam kupa
        public int acik;                   // açılmış en ileri turnuva
        // Turnuva başına kupa (2026-12-13, kupa vitrini). Toplam `kupa` ile her zaman eşit tutulur.
        public readonly int[] kupaT = new int[T.Length];
        // Pro kupası (2026-12-19, yol haritası "Pro'ya ayrı kupa"): turnuvanın üç turu da Pro zorlukta kazanılırsa kupa ayrıca
        // proKupaT'ye yazılır (kupaT ve toplam kupa her zamanki gibi artar). proSeri: süren turnuvanın turları hep Pro'da mı.
        // proMac: biten maç Pro'da mıydı; GameRoot MacBitti'den hemen önce yazar (imza değişmesin: başka işler de MacBitti'ye
        // parametre ekliyor). Kayıt alanları etiketli ("p=" kupalar, "r=" seri), sıradan bağımsız okunur.
        public readonly int[] proKupaT = new int[T.Length]; public bool proSeri, proMac;

        public Turnuva Simdi { get { return T[turnuva]; } }
        // 2026-12-19: rakip adlı kadrodan (Core/Kadro.cs). deneme 0'da tip sırası eskisiyle aynı ((t + tur) % 3); turnuva her
        // baştan başlayışında (elenme, kupa, başka turnuvaya geçiş) sıra bir kayar, aynı turnuvada her tur başka biri gelir.
        public static Style Rakip(int t, int tur) { return Rakip(t, tur, 0); }
        public static Style Rakip(int t, int tur, int deneme)
        {
            return Atak(Guclendir(Kadro.U[Kadro.No(t, tur, deneme)], T[t].guc + tur * .25f), tur);
        }
        // Kariyer maçında rakip riske girer (2026-12-28, yasin kuralı: "normal maçlar kısa ... finaller ... 3-4 dakikayı aşmasın"): hücum
        // eğilimi artar, topu daha sık açık köşeye oynar; ralli kısalır, maç kolaylaşmaz. Finalde çok (FINAL_*), turlarda az (TUR_*);
        // risk rakibi biraz da kolaylaştırıyordu, *_HATA bunu geri alır: tempo 0'da, yeni servisle birlikte 1.008'er maçta kazanma tur / final
        // main %65 / %66, hatasız payla %63 / %72 (final turdan kolay), bununla %65 / %61; final ortancası 3,1 dk, tur 3,2 dk.
        // Sabırlı rakip (hücumu ve kesmesi az olan, Duvar) ayrıca *_SABIR payı kadar saldırır: 4 dk'yı aşan finallerin yarıya yakını onunlaydı.
        // Duvar yine her turda en az saldıran rakiptir. Üst üste kazananın finalinde tempo onu .5 hücumun üstüne taşır: geride kalırsa kısa top
        // yerine fileye çıkar (RakipTaktik.IlkPlan). Bunu engellemek iyi botta 4 dk'yı aşan finali %13'ten %18'e çıkardı.
        // Ölçüm (tablo tool/unity_test/TempoTest.cs başlığında): 4 dk'yı aşan final orta botta %24 → %15, iyi botta %19 → %12; tur %24 → %14 ve %15 → %16.
        // Denenen sayı düzenleri (mini set yerine, yalnız final; orta bot, o ölçümde mini set %16 ve kazanma %67): 7'lik maç tie-break'i %2
        // ama final turdan belirgin kısa (ortanca 2,4 dk), kazanma %61; 8'lik %6, %56; 10'luk %32; 1–1'de 3'lük karar tie-break'i %11, %60;
        // 1–1'de 5'lik (Fast4) %32. Mini set kaldı. Elenen öbür yollar: iki tarafın yorgunluğunu artırmak (süre aynı), finalde hatayı
        // artırmak (%8–10 ama kazanma %81–87).
        public const float FINAL_HUCUM = 1.5f, FINAL_HUCUM_EK = .2f, FINAL_KOSE = .3f, FINAL_SABIR = .25f, FINAL_HATA = .93f;
        public const float TUR_KOSE = .25f, TUR_SABIR = .1f, TUR_HATA = .97f;
        public static Style Atak(Style s, int tur)   // s kopyadır (Guclendir)
        {
            float sabir = Math.Max(0f, 1f - s.hucum - s.kesme);
            if (!FinalMi(tur)) { s.hucum += sabir * TUR_SABIR; s.kose += TUR_KOSE; s.hata *= TUR_HATA; return s; }
            s.hucum = Math.Max(s.hucum, Math.Min(Tempo.HUCUM_UST, s.hucum + Math.Min(FINAL_HUCUM_EK, s.hucum * (FINAL_HUCUM - 1f)) + sabir * FINAL_SABIR)); s.kose += FINAL_KOSE; s.hata *= FINAL_HATA; return s;
        }
        // Rakibin kopyasını g kadar sertleştirir (kişiliği aynı kalır); özel kupalar da bunu kullanır (Core/OzelKupa.cs).
        public static Style Guclendir(Style ham, float g)
        {
            var s = ham.Clone();
            s.hata *= 1f - GUC_HATA * g; s.hiz += GUC_HIZ * g; s.tepki = Math.Max(.14f, s.tepki - GUC_TEPKI * g);
            return s;
        }
        public Style SimdiRakip { get { return Rakip(turnuva, tur, deneme[turnuva]); } }
        public int SimdiRakipNo { get { return Kadro.No(turnuva, tur, deneme[turnuva]); } }

        // Karşılaşma geçmişi (2026-12-19, yol haritası madde 3): kadro sırasıyla galibiyet, yenilgi ve son maçın oyun skoru
        // (ben – o; -1 = hiç oynanmadı). Yalnız kariyer maçı yazılır (antrenman ve serbest maç değil).
        public readonly int[] deneme = new int[T.Length];
        public readonly int[] gal = new int[Kadro.N], yen = new int[Kadro.N], sonBen = new int[Kadro.N], sonO = new int[Kadro.N];
        public Kariyer() { for (int i = 0; i < Kadro.N; i++) sonBen[i] = sonO[i] = -1; }
        void Dondur(int t) { deneme[t] = (deneme[t] + 1) % Kadro.TURNUVA_BASI; }
        public int Oynanan(int no) { return gal[no] + yen[no]; }
        // Baş rakip: seni en çok yenen; en az BAS_MIN kez yenmiş ve senin onu yendiğinden çok. Eşitlikte farkı büyük, sonra
        // yenilgisi çok olan, sonra kadroda önce gelen. -1 = yok. Ödül ya da ceza bağlı değil, yalnız etiket ve sıradaki maç satırı.
        public const int BAS_MIN = 2;
        public int BasRakip
        {
            get
            {
                int en = -1;
                for (int i = 0; i < Kadro.N; i++)
                {
                    if (yen[i] < BAS_MIN || yen[i] <= gal[i]) continue;
                    if (en < 0 || yen[i] - gal[i] > yen[en] - gal[en] || (yen[i] - gal[i] == yen[en] - gal[en] && yen[i] > yen[en])) en = i;
                }
                return en;
            }
        }

        // Maç biçimi (2026-12-17, yasin: "Kariyerde normal maçlar kısa (tek set ya da kısa set), finaller daha uzun ama 3-4
        // dakikayı aşmasın"; sonra "Minisetler olsun ama daha kısa mini sette tamamlanabilsin"). Mini set: 2 oyunu ilk alan kazanır
        // (2-0 ya da 2-1; oyun farkı aranmaz, tie-break yok), sayılar 15-30-40. 40-40 altın puan (2026-12-20'ye dek finalde avantaj vardı).
        // 2026-12-20 (yol haritası "Kurallara uygunluk": finallerin %10'u 6,5 dk'yı aşıyordu; yasin kararı Claude'a bıraktı,
        // "oyuncunun sıkılmaması da önemli"): finalde de altın puan (avantaj kalktı) ve iki taraf da uzun rallide yorulur (Core/Nefes.cs).
        // Ölçüm (288 maç, Yardımlı bot, medyan / %90 dk): önce tur 3,32 / 4,80, final 3,78 / 6,26; sonra tur 3,17 / 4,54, final
        // 3,34 / 4,83 (bot kazanma %65, önce %66). Elenen: finalde ikinci 40-40'ta altın puan 3,54 / 5,23; yalnız yorulma 3,64 / 5,47; tie-break maçları
        // (tur 5'lik 1,89 / 3,31, final 7'lik 2,67 / 4,00) mini seti kaldırıyordu. Final turdan güçlü rakiple oynanır, bu yüzden
        // biçim aynı olsa da biraz uzun sürer.
        // Eski ölçüm (2026-12-17, sayı başı ~14 sn): tur 3,5 / 5,7 dk, final 3,9 / 5,8 dk.
        // Elenen adaylar: 2 oyunluk set (2 fark, 2-2'de tie-break) 4,7 dk; 3 oyunu ilk alan 5,9 dk; 6 oyunluk set 15 dk.
        public const int MINI_OYUN = 2;
        public static bool FinalMi(int tur) { return tur >= TUR_N - 1; }
        public static SkorAyar Bicim(int turnuva, int tur)
        { return new SkorAyar { ciftler = false, kazanilacakSet = 1, setOyun = MINI_OYUN, setFark = 1, altinPuan = true }; }
        public SkorAyar SimdiBicim { get { return Bicim(turnuva, tur); } }

        // Sıralama (2026-12-20, yol haritası madde 6 "botlara karşı puan sıralaması"). Her turnuvada ulaştığın en iyi aşama
        // (enIyi: 0 yok, 1 çeyrek final geçildi, 2 yarı final geçildi, 3 kupa) turnuva puanının ASAMA payını verir; sıralama puanı
        // bunların toplamıdır. Kalıcıdır: puan hiç düşmez, süresi dolmaz, elenmek puan sildirmez. Aynı turnuvayı tekrar kazanmak
        // puan eklemez (tek turnuvayı tekrar tekrar oynayan zirveye çıkamaz); yeni aşama ve yeni turnuva ekler.
        // Botlar (Kadro.U) sabit puanlıdır: t. turnuvanın rakipleri önceki turnuvaların tam puanı + o turnuvanın %30 / %55 / %80'i.
        // Böylece bir turnuvanın kupasını alan, o turnuvanın üç rakibini de geçer; zirve (1.) yalnız Dünya finali kupasıyla gelir
        // (tüm turnuvalar 3100 puan, en iyi bot 2900). Eşitlikte oyuncu öndedir.
        public static readonly float[] ASAMA = { 0f, .2f, .45f, 1f };
        public readonly int[] enIyi = new int[T.Length];
        public static int AsamaPuan(int t, int asama) { return (int)Math.Round(T[t].puan * ASAMA[Math.Max(0, Math.Min(ASAMA.Length - 1, asama))]); }
        public static int TamPuan { get { int p = 0; for (int t = 0; t < T.Length; t++) p += T[t].puan; return p; } }
        public int Puan { get { int p = 0; for (int t = 0; t < T.Length; t++) p += AsamaPuan(t, enIyi[t]); return p; } }
        public static int RakipPuan(int no)
        {
            int t = Sira(Kadro.Blok(no)), once = 0; for (int j = 0; j < t; j++) once += T[j].puan;
            return once + (int)Math.Round(T[t].puan * (.3f + .25f * (no % Kadro.TURNUVA_BASI)));
        }
        public static int SiraKisi { get { return Kadro.N + 1; } }   // sıralamadaki kişi sayısı (rakipler + sen)
        public static int SiraOf(int puan) { int r = 1; for (int i = 0; i < Kadro.N; i++) if (RakipPuan(i) > puan) r++; return r; }
        public int SiraNo { get { return SiraOf(Puan); } }
        // Sıralama listesi: büyükten küçüğe kadro sırası, -1 = sen. Eşit botlar kadro sırasıyla.
        public int[] Siralama()
        {
            var l = new int[SiraKisi]; int ben = Puan, k = 0; bool yazildi = false;
            var botlar = new int[Kadro.N]; for (int i = 0; i < botlar.Length; i++) botlar[i] = i;
            Array.Sort(botlar, (x, y) => { int c = RakipPuan(y).CompareTo(RakipPuan(x)); return c != 0 ? c : x.CompareTo(y); });
            foreach (int b in botlar) { if (!yazildi && RakipPuan(b) <= ben) { l[k++] = -1; yazildi = true; } l[k++] = b; }
            if (!yazildi) l[k] = -1;
            return l;
        }

        // Rakip temposu (2026-12-28, Core/Tempo.cs): kaybedince sıradaki rakip yavaşlar, kazandıkça hızlanır. seri: üst üste galibiyet (+) / kayıp (−).
        public int tempo = Tempo.ILK, seri;
        public void TempoMac(bool kazandi, ref Sonuc r)
        {
            r.tempoOnce = tempo; seri = kazandi ? Math.Max(0, seri) + 1 : Math.Min(0, seri) - 1;
            tempo = Tempo.Sonra(tempo, seri, kazandi); r.tempoSonra = tempo; r.seri = seri;
        }

        // seri 0 = tempo bu maçta işlenmedi (arkadaş maçı).
        public struct Sonuc { public bool elendi, kupaAldi, sonrakiAcildi, proKupa; public int ekTop, puanArti, siraOnce, siraSonra, tempoOnce, tempoSonra, seri; }
        // benOyun / oOyun: maçın (tek mini set) oyun skoru; bilinmiyorsa -1 (geçmişte yalnız galibiyet/yenilgi yazılır).
        public Sonuc MacBitti(bool kazandi, int benOyun = -1, int oOyun = -1)
        {
            var r = new Sonuc(); TempoMac(kazandi, ref r); proSeri = (tur == 0 || proSeri) && proMac; proMac = false; int no = SimdiRakipNo;
            r.siraOnce = r.siraSonra = SiraNo;
            if (kazandi) gal[no]++; else yen[no]++;
            sonBen[no] = benOyun; sonO[no] = oOyun;
            if (!kazandi) { r.elendi = true; tur = 0; Dondur(turnuva); return r; }
            int asama = tur + 1;
            if (asama > enIyi[turnuva]) { r.puanArti = AsamaPuan(turnuva, asama) - AsamaPuan(turnuva, enIyi[turnuva]); enIyi[turnuva] = asama; r.siraSonra = SiraNo; }
            r.ekTop = TurTop(turnuva);
            if (tur < TUR_N - 1) { tur++; return r; }
            r.kupaAldi = true; kupa++; kupaT[turnuva]++; r.ekTop += T[turnuva].kupaTop; tur = 0; Dondur(turnuva);
            if (proSeri) { r.proKupa = true; proKupaT[turnuva]++; } proSeri = false;
            if (turnuva < T.Length - 1) { if (acik <= turnuva) { acik = turnuva + 1; r.sonrakiAcildi = true; } turnuva++; }
            return r;
        }
        // Açık bir turnuvayı seç (tur baştan). Açık değilse false.
        public bool Sec(int t) { if (t < 0 || t > acik || t >= T.Length) return false; if (t != turnuva) { if (tur > 0) Dondur(turnuva); turnuva = t; tur = 0; } return true; }

        // Kayıt sürüm 2 (2026-12-20): turnuva sırası T ile aynı (yedi turnuva), "e=" en iyi aşamalar (sıralama). Sürüm 1 (dört
        // turnuva) okunur ve ESKI_YENI ile bugünkü sıraya taşınır: kupa, Pro kupası, deneme ve açık turnuva yerini korur; araya
        // giren yeni turnuvalar 0 kupayla gelir (açık turnuvanın gerisindeyseler açık sayılır, hiçbir şey kilitlenmez). En iyi
        // aşama eski kayıtta yok: kupası olan turnuva 3, sürmekte olan turnuva geçilen tur sayısı (bilinenin altına düşmez).
        // Kadro alanları (2026-12-19) etiketli: "d=" deneme, "g=" geçmiş ("g:y:ben:o" kadro sırasıyla). Sıradan bağımsız okunur, bu
        // yüzden başka bir özelliğin sıralı alanlarıyla (ör. alan 6, 7) çakışmaz; hepsi isteğe bağlı, eski kayıt okunur.
        public string Kaydet()
        {
            var g = new string[Kadro.N]; for (int i = 0; i < g.Length; i++) g[i] = gal[i] + ":" + yen[i] + ":" + sonBen[i] + ":" + sonO[i];
            return "2;" + turnuva + ";" + tur + ";" + kupa + ";" + acik + ";" + string.Join(",", kupaT) + ";p=" + string.Join(",", proKupaT) + ";r=" + (proSeri ? 1 : 0) + ";d=" + string.Join(",", deneme) + ";g=" + string.Join(",", g) + ";e=" + string.Join(",", enIyi) + ";h=" + tempo + "," + seri;
        }
        static int[] Dizi(string alan, int n, int ust)
        {
            var d = new int[n]; if (alan == null) return d; var q = alan.Split(','); int v;
            for (int i = 0; i < n && i < q.Length; i++) if (int.TryParse(q[i], out v)) d[i] = Math.Max(0, Math.Min(ust, v));
            return d;
        }
        public bool Yukle(string s)
        {
            if (string.IsNullOrEmpty(s)) return false; var p = s.Split(';'); if (p.Length < 5) return false;
            bool v1 = p[0] == "1"; if (!v1 && p[0] != "2") return false;
            int n = v1 ? ESKI_YENI.Length : T.Length, v;   // kayıttaki turnuva sayısı; aşağıda hepsi önce kaydın kendi sırasında okunur
            int acikK = 0, tK = 0, turK = 0, kupaK = 0;
            if (int.TryParse(p[4], out v)) acikK = Math.Max(0, Math.Min(n - 1, v));
            if (int.TryParse(p[1], out v)) tK = Math.Max(0, Math.Min(acikK, v));
            if (int.TryParse(p[2], out v)) turK = Math.Max(0, Math.Min(TUR_N - 1, v));
            if (int.TryParse(p[3], out v)) kupaK = Math.Max(0, v);
            Array.Clear(gal, 0, gal.Length); Array.Clear(yen, 0, yen.Length);
            for (int i = 0; i < Kadro.N; i++) sonBen[i] = sonO[i] = -1;
            string dAlan = null, gAlan = null, pAlan = null, eAlan = null, hAlan = null; bool rAlan = false;
            for (int a = 6; a < p.Length; a++)
            {
                if (p[a].StartsWith("d=")) dAlan = p[a].Substring(2); else if (p[a].StartsWith("g=")) gAlan = p[a].Substring(2);
                else if (p[a].StartsWith("p=")) pAlan = p[a].Substring(2); else if (p[a].StartsWith("e=")) eAlan = p[a].Substring(2);
                else if (p[a].StartsWith("r=")) rAlan = p[a] == "r=1"; else if (p[a].StartsWith("h=")) hAlan = p[a].Substring(2);
            }
            var dK = Dizi(dAlan, n, int.MaxValue); for (int i = 0; i < n; i++) dK[i] %= Kadro.TURNUVA_BASI;
            if (gAlan != null)
            {
                var q = gAlan.Split(',');
                for (int i = 0; i < Kadro.N && i < q.Length; i++)
                {
                    var f = q[i].Split(':'); if (f.Length < 4) continue;
                    if (int.TryParse(f[0], out v)) gal[i] = Math.Max(0, v); if (int.TryParse(f[1], out v)) yen[i] = Math.Max(0, v);
                    if (int.TryParse(f[2], out v)) sonBen[i] = Math.Max(-1, v); if (int.TryParse(f[3], out v)) sonO[i] = Math.Max(-1, v);
                }
            }
            var kK = Dizi(p.Length > 5 ? p[5] : null, n, int.MaxValue); int top = 0; for (int i = 0; i < n; i++) top += kK[i];
            if (top != kupaK)
            {
                // Eski kayıt (vitrin öncesi) yalnız toplamı tutuyordu: açılan her turnuvanın önceki finali kazanılmıştır (en az bir kupa),
                // artan kupalar en son kazanılabilecek turnuvaya yazılır. Toplam hiç değişmez.
                Array.Clear(kK, 0, kK.Length); int kalan = kupaK;
                for (int i = 0; i < acikK && kalan > 0; i++) { kK[i] = 1; kalan--; }
                if (kalan > 0) kK[acikK == n - 1 ? acikK : Math.Max(0, acikK - 1)] += kalan;
            }
            // Pro kupaları (2026-12-19): eski kayıtta alan yok (hepsi 0). Pro kupası o turnuvanın kupasından çok olamaz.
            var pK = Dizi(pAlan, n, int.MaxValue); for (int i = 0; i < n; i++) pK[i] = Math.Min(pK[i], kK[i]);
            var eK = Dizi(eAlan, n, ASAMA.Length - 1);
            // Bugünkü sıraya taşı (sürüm 2'de birebir).
            Array.Clear(kupaT, 0, kupaT.Length); Array.Clear(proKupaT, 0, proKupaT.Length); Array.Clear(deneme, 0, deneme.Length); Array.Clear(enIyi, 0, enIyi.Length);
            for (int i = 0; i < n; i++) { int y = v1 ? ESKI_YENI[i] : i; kupaT[y] = kK[i]; proKupaT[y] = pK[i]; deneme[y] = dK[i]; enIyi[y] = eK[i]; }
            acik = v1 ? ESKI_YENI[acikK] : acikK; turnuva = v1 ? ESKI_YENI[tK] : tK; tur = turK; kupa = kupaK; proSeri = rAlan;
            for (int t = 0; t < T.Length; t++) if (kupaT[t] > 0) enIyi[t] = ASAMA.Length - 1;
            enIyi[turnuva] = Math.Max(enIyi[turnuva], tur);
            // Tempo (2026-12-28): eski kayıtta alan yok; hiç kazanmamış oyuncu ILK'ten, ötekiler kendi hızındaki rakipten başlar.
            int galT = kupa + acik + tur; for (int i = 0; i < Kadro.N; i++) galT += gal[i];
            tempo = galT > 0 ? 0 : Tempo.ILK; seri = 0;
            if (hAlan != null)
            {
                var h = hAlan.Split(','); if (int.TryParse(h[0], out v)) tempo = Math.Max(Tempo.ALT[0], Math.Min(Tempo.UST, v));
                if (h.Length > 1 && int.TryParse(h[1], out v)) seri = Math.Max(-9999, Math.Min(9999, v));
            }
            return true;
        }
    }
}
