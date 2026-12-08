// Tenis maçı (tekler): servis, ralli, sayı kararı, kaydırmayla vuruş, yardım kademeleri, rakip.
// Neden Birdie'nin Match'i kopyalanmadı (2026-12-08): o dosya tüy topa, ralli skoruna ve havada vuruşa gömülü. Taşınan
// şey mekaniklerin hissi (yasin 8 Ara: "oyun mekanikleri benzer olsun, zevk alma açısından"): kaydırmanın yönü hedef,
// hızı vuruş türü; vuruş anında ağır çekim penceresi; Yardımlı / Yarı yardımlı / Pro koşu kademeleri; her olay görünüme
// GameEvent ile gider (ses + titreşim + görsel üç kanal). Tenise özel olan: top sekince vurulur, iki servis hakkı, kare
// kuralı, let, 15-30-40 (Skor.cs).
// Taraflar: 0 = ben (y ≈ L, kameraya yakın), 1 = rakip (y ≈ 0). Gerçek teniste taraf değişir; telefonda oyuncu hep
// yakında kalır, Skor'un TarafDegis olayı yalnız görünüme bilgi (2026-12-08; kamera ve okuma tutarlı kalsın).
// Sabit adım (2026-12-08): Update gelen süreyi 1/240'lık Tik'lere böler. Birdie değişken dt'yi Core'a geçiriyordu;
// burada sekme ve vuruş penceresi kare hızından bağımsız olsun diye baştan sabit (takılma kuralı: sonuç fps'e bağlı olamaz).
using System;
using System.Collections.Generic;

namespace TennisSmash.Core
{
    public enum Faz { Servis, Ralli, Ara, Bitti }
    public enum Kip { Yardimli, YariYardimli, Pro }
    public enum Vurus { Guvenli, Topspin, Sert, Slice, Kisa, Lob, Vole, Smac, Servis }
    public enum Ev { Vurus, Sekme, File, Bant, Servis, Hata, CiftHata, Let, Sayi, Oyun, Set, MacSonu, Split, Mukemmel, Ace, Yetisemedi, Disari }

    // Görünüme giden olay (değer tipi, sabit tampon: Update içinde tahsis yok).
    public struct GameEvent { public Ev tip; public int taraf; public float x, y, z, guc; public Vurus vurus; }

    public struct SwipeInput { public float dx, dy, speed, dist; public bool tap; }   // px, px/ms; ekranda yukarı = dy < 0

    public class Athlete
    {
        public float x, y, vx, vy, hx, hy;       // konum, hız, koşu hedefi
        public float hiz = 5.2f, tepkiT, split, manualT;
        public string klip = "idle_ready"; public float klipT; public bool bh;
        public float prepT = float.NaN;           // temasa kalan süre (sn); NaN = hazırlık yok
        public float Surat { get { return (float)Math.Sqrt(vx * vx + vy * vy); } }
    }

    // Rakip karakteri: Birdie Style'ın tenis karşılığı (hız, hata, hücum, tepki). Üretilmiş rakipler (Rakipler) bunu doldurur.
    public class Style
    {
        public string ad = "Rakip";
        public float hiz = 4.8f, hata = 1f, hucum = .35f, tepki = .22f, servis = .6f;
        public Style Clone() { return (Style)MemberwiseClone(); }
    }

    public class MatchOptions
    {
        public Kip kip = Kip.Yardimli; public Surface zemin = Surface.Sert; public SkorAyar skor; public Style stil = new Style();
        public int ilkServis = 0;
    }

    // Karşılayanın topu nerede karşılayacağı: vuruş anında bir kez hesaplanır (tahmin = canlı uçuş).
    public struct Gelen
    {
        public bool gecerli, yetisir, vole, bh;
        public float x, y, z, t, sx, sy;          // temas noktası, maç saatiyle temas zamanı, duruş noktası
        public float ix, iy;                       // ilk sekme (görünüm: iniş işareti)
        public float baski;                        // bu topa yetişmek için gereken ortalama hız (m/s): koşturulan oyuncu kötü vurur
    }

    public class Match
    {
        // Vuruş tablosu (2026-12-08, başlangıç değerleri; BotMac bantlarıyla ayarlanır). v m/s, dönüş rpm, derinlik = hedefin
        // fileden uzaklığı / yarı kort, pay = bandın üstünden istenen boşluk (m). Kaynak ölçek: FizikOlc (topspin 33 m/s 2800 rpm
        // fileyi ~1 m üstten geçer; slice süzülür). Lob ve kısa top açı sabit, hız çözülür (Court.AimAci).
        struct Tablo { public float v, top, derin, pay, aci, sapma; public Tablo(float v, float top, float derin, float pay, float aci, float sapma) { this.v = v; this.top = top; this.derin = derin; this.pay = pay; this.aci = aci; this.sapma = sapma; } }
        static readonly Tablo[] TABLO = {
            new Tablo(24f, 1600f, .72f, .45f, 0f, .7f),     // Guvenli
            new Tablo(29f, 2800f, .84f, .40f, 0f, 1f),      // Topspin
            new Tablo(36f, 900f, .88f, .15f, 0f, 1.45f),    // Sert
            new Tablo(21f, -2400f, .72f, .25f, 0f, .9f),    // Slice
            new Tablo(0f, -1800f, .20f, .25f, .38f, 1.1f),  // Kisa
            new Tablo(0f, 1500f, .88f, 1.5f, .85f, 1.1f),   // Lob
            new Tablo(21f, -600f, .66f, .20f, 0f, .8f),     // Vole
            new Tablo(38f, 300f, .62f, .15f, 0f, 1.1f),     // Smac
        };
        public const float TEMAS_YAN = .75f, TEMAS_YAN_BH = .6f, ERISIM = 1.15f, UZAN = .7f, Z_MIN = .15f, Z_MAX = 2.9f, Z_IDEAL = .95f;
        public const float BASKI_ESIK = 1.5f, BASKI_OLCEK = 2.6f, SAPMA_TABAN = 1.0f, SAPMA_KALITE = 1.8f;
        public const float YUKSELIS_TABAN = .55f, YUKSELIS_KALITE = 1.3f, RAKIP_ERISIM = .8f, IVME = 11f;
        public const float SERVIS_Z = 2.7f, ARA_SURE = 1.15f, HATA_SURE = .8f, TAMPON = .3f;
        // Ağır çekim penceresi (Birdie Pencereler(): hız tek karede inmez, ~0,12 sn'de iner, ~0,15 sn'de çıkar).
        public const float PENCERE_ON = .30f, PENCERE_IN = .12f, PENCERE_OUT = .15f;
        static readonly float[] PENCERE_TABAN = { .45f, .55f, .7f };   // Yardımlı, Yarı, Pro
        static readonly float[] KIP_SAPMA = { .7f, .85f, 1f };

        public readonly Skor skor = new Skor();
        public readonly Ball b = new Ball();
        public readonly Athlete me = new Athlete(), op = new Athlete();
        public readonly MatchOptions o; public readonly Style stil; public readonly Surface zemin;
        public Faz faz; public float t, zamanK = 1f, araT, servisT;
        public int sonVuran = -1, sekme, ralli, servisHata; public bool servis, topCanli, letAday;
        public Gelen gelen; public int gelenTaraf = -1;
        public Vurus sonVurus; public string sonNeden = "";
        public readonly GameEvent[] ev = new GameEvent[32]; public int evN;
        // İstatistik (maç sonu özeti ve BotMac)
        public readonly int[] ace = new int[2], ciftHata = new int[2], kazanan = new int[2], hataSayi = new int[2];
        public int ilkServisAtilan, ilkServisIceri, enUzunRalli, sayiAdet, ralliToplam;

        readonly Random rng; float birikim, vurusT; SwipeInput tampon; float tamponT = -9f; bool dokundu;

        public Match(int seed, MatchOptions opt)
        {
            o = opt ?? new MatchOptions(); stil = o.stil ?? new Style(); zemin = o.zemin ?? Surface.Sert; rng = new Random(seed);
            skor.Sifirla(o.skor ?? new SkorAyar { ciftler = false }, o.ilkServis);
            op.hiz = stil.hiz; me.x = op.x = Court.MID; me.y = Court.L + .8f; op.y = -.8f;
            ServisKur();
        }

        Athlete A(int taraf) { return taraf == 0 ? me : op; }
        static int Taraf(float y) { return y > Court.NET ? 0 : 1; }
        static float Sag(int taraf) { return taraf == 0 ? 1f : -1f; }   // oyuncunun sağı +x mi (raket hep sağ elde)
        float Rnd() { return (float)rng.NextDouble(); }
        float Gauss() { double u = 1.0 - rng.NextDouble(), v = rng.NextDouble(); return (float)(Math.Sqrt(-2.0 * Math.Log(u)) * Math.Cos(2.0 * Math.PI * v)); }
        static float Clamp(float v, float a, float c) { return v < a ? a : v > c ? c : v; }
        static float Hyp(float a, float c) { return (float)Math.Sqrt(a * a + c * c); }
        void Emit(Ev tip, int taraf, float x, float y, float z, float guc = 0, Vurus v = Vurus.Guvenli)
        { if (evN < ev.Length) ev[evN++] = new GameEvent { tip = tip, taraf = taraf, x = x, y = y, z = z, guc = guc, vurus = v }; }

        // ---------- servis ----------
        public int Servisci { get { return skor.ServisciTaraf; } }
        public bool IkinciServis { get { return servisHata >= 1; } }
        // Servis karesinin orta x'i: sağdan (deuce) atan ben isem kare x < MID, rakipse x > MID (Court.InServiceBox ile aynı).
        float KareX(int sv, bool sagdan) { bool buyuk = sv == 0 ? !sagdan : sagdan; return buyuk ? Court.MID * 1.5f : Court.MID * .5f; }

        void ServisKur()
        {
            int sv = Servisci, al = 1 - sv; bool sag = skor.ServisSagdan; Athlete s = A(sv), r = A(al);
            float yan = sag ? 1f : -1f;
            s.hx = Court.MID + Sag(sv) * yan * 1.0f; s.hy = sv == 0 ? Court.L + .35f : -.35f;
            r.hx = KareX(sv, sag) + (KareX(sv, sag) - Court.MID) * .35f; r.hy = al == 0 ? Court.L + 1.5f : -1.5f;
            s.manualT = r.manualT = 0; s.prepT = r.prepT = float.NaN; s.klip = "serve_setup"; r.klip = "ready_return";
            faz = Faz.Servis; servis = true; topCanli = false; sekme = 0; ralli = 0; letAday = false; sonVuran = -1; gelenTaraf = -1; gelen = new Gelen();
            servisT = 1.3f + Rnd() * .5f; tamponT = -9f;
            b.vx = b.vy = b.vz = b.wx = b.wy = b.wz = 0;
        }

        public bool ServisHazir { get { Athlete s = A(Servisci); return faz == Faz.Servis && Hyp(s.x - s.hx, s.y - s.hy) < .25f; } }

        // Benim servisim: kaydırma hızı = güç, yatay yön = nişan (Birdie SwipeServe ile aynı fikir). Dokunma = güvenli servis.
        public bool SwipeServe(SwipeInput sw)
        {
            if (faz != Faz.Servis || Servisci != 0 || !ServisHazir) return false;
            tampon = sw; tamponT = t; return true;   // girdi bir sonraki Tik'te işlenir: olaylar Update'in olay tamponuna düşsün
        }
        void BenServis(SwipeInput sw)
        {
            float guc = sw.tap ? .3f : Clamp((sw.speed - .4f) / 1.8f, 0f, 1f), nisan = sw.tap ? 0f : Clamp(sw.dx / Math.Max(40f, Math.Abs(sw.dy)), -1f, 1f);
            tamponT = -9f; ServisAt(0, guc, nisan);
        }

        // İki servis hakkı (ITF Kural 15–16): ilk servis düz ve hızlı (38–55 m/s), ikinci kick (30–36 m/s, yoğun üst + yan dönüş):
        // FizikOlc'ta kick fileyi ~0,5 m üstten geçip karede kalıyor, bu yüzden ikinci servis kendiliğinden güvenli.
        void ServisAt(int sv, float guc, float nisan)
        {
            Athlete s = A(sv); bool ikinci = IkinciServis, sag = skor.ServisSagdan;
            float cx = KareX(sv, sag), tx = cx + nisan * (Court.MID * .5f - .3f);
            float d = Court.SERVIS * (.80f + .17f * guc), ty = sv == 0 ? Court.NET - d : Court.NET + d;
            float sig = (.48f + 2.0f * guc * guc) * (ikinci ? .9f : 1f) * (sv == 0 ? KIP_SAPMA[(int)o.kip] : stil.hata);
            tx += Gauss() * sig; ty += Gauss() * sig * .9f;
            float v = ikinci ? 30f + 6f * guc : 38f + 17f * guc, top = ikinci ? 3600f : 600f, yan = ikinci ? 1400f * Sag(sv) : 0f;
            b.x = s.x + Sag(sv) * .25f; b.y = s.y + (sv == 0 ? -.3f : .3f); b.z = SERVIS_Z;
            float vx, vy, vz; AimInfo info;
            Court.Aim(b.x, b.y, b.z, tx, ty, v, top, yan, ikinci ? .25f : .06f, out vx, out vy, out vz, out info);
            b.vx = vx; b.vy = vy; b.vz = vz; b.wx = info.wx; b.wy = info.wy; b.wz = info.wz;
            faz = Faz.Ralli; topCanli = true; servis = true; sekme = 0; sonVuran = sv; sonVurus = Vurus.Servis; vurusT = t; letAday = false;
            if (!ikinci) ilkServisAtilan++;
            s.klip = ikinci ? "serve_kick" : "serve_flat"; s.klipT = 0; Toparlan(sv, tx);
            GelenHesapla(1 - sv);
            Emit(Ev.Servis, sv, b.x, b.y, b.z, v / 55f, Vurus.Servis);
        }

        // ---------- karşılama tahmini ----------
        void GelenHesapla(int al)
        {
            Athlete a = A(al); gelenTaraf = al; gelen = new Gelen();
            var sim = Court.Simulate(b, zemin, true);
            a.tepkiT = al == 0 ? (o.kip == Kip.YariYardimli ? .15f : .08f) : stil.tepki; a.split = 1f; Emit(Ev.Split, al, a.x, a.y, 0);
            if (!sim.net.var || !sim.net.ok || !sim.sekti || sim.disari || Taraf(sim.y) != al) return;   // dışarı / file: karşılayan bırakır
            if (servis && !Court.InServiceBox(sim.x, sim.y, sonVuran == 0, skor.ServisSagdan)) return;
            gelen.ix = sim.x; gelen.iy = sim.y;
            bool filede = !servis && Math.Abs(a.y - Court.NET) < 5f;
            float sag = Sag(al), enIyi = -1e9f, pz = 0; int n = sim.path.Count;
            for (int i = 0; i < n; i++)
            {
                PathPt p = sim.path[i]; bool cikiyor = p.z > pz; pz = p.z;
                if (Taraf(p.y) != al) continue;
                bool once = p.t < sim.t;
                if (once) { if (!filede || p.z < .7f || p.z > 2.6f) continue; }
                else if (p.z < .3f || p.z > 2.4f) continue;
                if (al == 0 ? p.y > Court.L + 5f : p.y < -5f) continue;
                bool bh = (p.x - a.x) * sag < -.2f;
                float sx = p.x - sag * (bh ? -TEMAS_YAN_BH : TEMAS_YAN), need = a.tepkiT + Hyp(sx - a.x, p.y - a.y) / a.hiz * 1.05f, pay = p.t - need;
                float puan = -Math.Abs(p.z - Z_IDEAL) - (!once && cikiyor ? .3f : 0f) + (pay < 0 ? pay * 6f : 0f) + (once ? .15f : 0f);
                if (puan > enIyi) { enIyi = puan; gelen.gecerli = true; gelen.x = p.x; gelen.y = p.y; gelen.z = p.z; gelen.t = t + p.t; gelen.sx = sx; gelen.sy = p.y; gelen.bh = bh; gelen.vole = once; gelen.yetisir = pay > -.2f; gelen.baski = Hyp(sx - a.x, p.y - a.y) / Math.Max(.2f, p.t - a.tepkiT); }
            }
        }

        // ---------- vuruş ----------
        // Topa erişim: oyuncu merkezinden değil ideal temas noktasından (gövdenin yanında) ölçülür; böylece "topun içinden
        // geçen" vuruş değil, doğru mesafede karşılanan top iyi vuruştur (tenisin doğası: ayak işi vuruşun yarısı).
        public bool ErisimBilgi(int taraf, out float uzak, out bool bh)
        {
            Athlete a = A(taraf); uzak = 99; bh = false;
            if (faz != Faz.Ralli || !topCanli || sonVuran == taraf || sekme > 1 || (servis && sekme == 0)) return false;
            if (b.z < Z_MIN || b.z > Z_MAX || Taraf(b.y) != taraf) return false;
            float sag = Sag(taraf); bh = (b.x - a.x) * sag < 0f;
            float cx = a.x + sag * (bh ? -TEMAS_YAN_BH : TEMAS_YAN);
            uzak = Hyp(b.x - cx, b.y - a.y);
            return uzak <= ERISIM;
        }
        public bool HitWindow() { float u; bool bh; return ErisimBilgi(0, out u, out bh); }
        public float BenKalan { get { return gelenTaraf == 0 && gelen.gecerli ? gelen.t - t : float.NaN; } }

        public static Vurus SwipeTur(SwipeInput s)
        {
            if (s.tap) return Vurus.Guvenli;
            if (s.dy > 30 && s.dy > Math.Abs(s.dx) * .7f) return Vurus.Slice;
            if (s.dist < 60 && s.speed < .5f) return Vurus.Kisa;
            if (s.dy < -60 && s.speed < .45f) return Vurus.Lob;
            return s.speed > 1.5f ? Vurus.Sert : Vurus.Topspin;
        }

        public void OnTouchDown() { dokundu = true; }

        // Kaydırma: top erişimdeyse hemen vurur; biraz erken geldiyse TAMPON süresince bekler (Birdie "bekle" tamponu).
        public bool SwipeShot(SwipeInput sw)
        {
            if (faz == Faz.Servis) return SwipeServe(sw);
            if (faz != Faz.Ralli || sonVuran == 0) return false;
            float u; bool bh;
            tampon = sw; tamponT = t; return ErisimBilgi(0, out u, out bh);   // vuruş bir sonraki Tik'te (≤ 4 ms): olay sırası tek yerden
        }

        void BenVur(SwipeInput sw, float uzak, bool bh)
        {
            Vurus tip = SwipeTur(sw); if (sekme == 0) tip = b.z > 2f ? Vurus.Smac : Vurus.Vole;
            float nisan = sw.tap ? (me.x < Court.MID ? .35f : -.35f) : Clamp(sw.dx / Math.Max(40f, Math.Abs(sw.dy)), -1.2f, 1.2f);
            float tx = Clamp(Court.MID + nisan * (Court.MID - .5f), .35f, Court.CW - .35f);
            tamponT = -9f; Vur(0, tip, tx, Kalite(0, uzak), bh);
        }

        // Vuruş kalitesi 0..1: temas noktasına uzaklık, yükseklik ve koşarken vurma. Hata ve hız buna bağlanır.
        float Kalite(int taraf, float uzak)
        {
            Athlete a = A(taraf);
            float q = 1f - Clamp(uzak / ERISIM, 0, 1) * .55f - Clamp(Math.Abs(b.z - Z_IDEAL) / 2.2f, 0, .3f) - Clamp((a.Surat - 2.5f) / 6f, 0, .25f);
            // Baskı (2026-12-08): rakibi koşturmak hata getirir. Bot ölçümü: bu terim yokken iki taraf da her topa rahat yetişip
            // hatasız vuruyordu (sayı başına 25 vuruş); tenisin sayıları zorlanmış hatadan gelir.
            if (gelenTaraf == taraf && gelen.gecerli) q -= Clamp((gelen.baski - BASKI_ESIK) / BASKI_OLCEK, 0, .45f);
            return Clamp(q, .1f, 1f);
        }

        void Vur(int taraf, Vurus tip, float tx, float q, bool bh)
        {
            Athlete a = A(taraf); Tablo T = TABLO[(int)tip];
            float yon = taraf == 0 ? -1f : 1f, ty = Court.NET + yon * T.derin * (Court.NET - .6f);
            float sig = (SAPMA_TABAN + (1f - q) * SAPMA_KALITE) * T.sapma * (taraf == 0 ? KIP_SAPMA[(int)o.kip] : stil.hata);
            tx += Gauss() * sig; ty += Gauss() * sig * .5f;
            float vx, vy, vz; AimInfo info; float v = T.v * (.82f + .18f * q);
            if (T.aci > 0) Court.AimAci(b.x, b.y, b.z, tx, ty, T.aci, T.top, 0, T.pay, out vx, out vy, out vz, out info);
            else Court.Aim(b.x, b.y, b.z, tx, ty, v, T.top * (.7f + .3f * q), 0, T.pay * (.5f + .5f * q), out vx, out vy, out vz, out info);
            // Yükseliş hatası (2026-12-08): nişan fileyi hep geçirir (Court.Aim), fileye takmak ve uzun atmak kötü vuruşun
            // sonucudur. Raket yüzü açısındaki küçük sapma dikey hıza eklenir; aynı sapma hem file hem uzun hatayı üretir.
            vz += Gauss() * (YUKSELIS_TABAN + (1f - q) * YUKSELIS_KALITE) * T.sapma * (taraf == 0 ? KIP_SAPMA[(int)o.kip] : stil.hata);
            b.vx = vx; b.vy = vy; b.vz = vz; b.wx = info.wx; b.wy = info.wy; b.wz = info.wz;
            sonVuran = taraf; sonVurus = tip; servis = false; sekme = 0; ralli++; vurusT = t; a.bh = bh; a.prepT = float.NaN; a.klipT = 0;
            a.klip = tip == Vurus.Smac ? "overhead" : tip == Vurus.Vole ? (bh ? "bh_volley" : "fh_volley") : tip == Vurus.Slice || tip == Vurus.Kisa ? (bh ? "bh1_slice" : "fh_slice") : q < .45f ? (bh ? "bh_stretch" : "fh_stretch") : bh ? "bh2_drive" : (tip == Vurus.Topspin || tip == Vurus.Lob ? "fh_topspin" : "fh_open");
            Toparlan(taraf, tx);
            Emit(Ev.Vurus, taraf, b.x, b.y, b.z, info.v / 38f, tip);
            if (q > .88f) Emit(Ev.Mukemmel, taraf, b.x, b.y, b.z, q, tip);
            GelenHesapla(1 - taraf);
        }

        // Vuruştan sonra toparlanma: rakibin açılarının açıortayı (çapraz vurduysan ortaya tam dönmezsin).
        void Toparlan(int taraf, float tx)
        {
            Athlete a = A(taraf); if (taraf == 0 && o.kip == Kip.Pro) return;
            a.hx = Court.MID - (tx - Court.MID) * .28f; a.hy = taraf == 0 ? Court.L + .8f : -.8f;
        }

        // Rakibin vuruş seçimi: yükseklik ve konuma göre tür, benden uzağa hedef; hata stil.hata ve kaliteyle büyür.
        void RakipVur(float uzak, bool bh)
        {
            float q = Kalite(1, uzak); Vurus tip; float r = Rnd();
            if (sekme == 0) tip = b.z > 2f ? Vurus.Smac : Vurus.Vole;
            else if (q < .45f) tip = r < .5f ? Vurus.Slice : Vurus.Guvenli;
            else if (Math.Abs(me.y - Court.NET) < 4.5f && r < .45f) tip = Vurus.Lob;
            else if (me.y > Court.L + 1.5f && r < .05f + stil.hucum * .1f) tip = Vurus.Kisa;
            else if (r < stil.hucum * .5f && q > .6f) tip = Vurus.Sert;
            else tip = r < .6f + stil.hucum * .3f ? Vurus.Topspin : Vurus.Guvenli;
            float kenar = 1.1f + stil.hata * .5f, tx = Rnd() < .45f + stil.hucum * .4f ? (me.x < Court.MID ? Court.CW - kenar : kenar) : Court.MID + (Rnd() - .5f) * 4f;
            Vur(1, tip, tx, q, bh);
        }

        // ---------- hareket ----------
        public void RunTo(float x, float y, float manualFor) { me.hx = x; me.hy = y; me.manualT = manualFor; }

        void Kos(Athlete a, int taraf, float dt)
        {
            if (a.tepkiT > 0) a.tepkiT -= dt; if (a.manualT > 0) a.manualT -= dt; if (a.split > 0) a.split -= dt * 3f; a.klipT += dt;
            bool oto = taraf == 1 || o.kip != Kip.Pro;
            if (faz == Faz.Ralli && gelenTaraf == taraf && gelen.gecerli && oto && a.manualT <= 0 && a.tepkiT <= 0) { a.hx = gelen.sx; a.hy = gelen.sy; }
            a.prepT = faz == Faz.Ralli && gelenTaraf == taraf && gelen.gecerli && sonVuran != taraf ? gelen.t - t : float.NaN;
            float dx = a.hx - a.x, dy = a.hy - a.y, d = Hyp(dx, dy), hiz = a.hiz * (taraf == 0 && o.kip == Kip.YariYardimli && a.manualT <= 0 ? .9f : 1f);
            // Hedef hız mesafeyle yumuşar (son 0,12 sn'de fren), ivme sınırlı: ışınlanma ve titreme olmaz.
            float ist = a.tepkiT > 0 && faz == Faz.Ralli && gelenTaraf == taraf ? 0f : Math.Min(hiz, d / .12f), ivme = IVME * dt;
            float ivx = d > 1e-4f ? dx / d * ist : 0f, ivy = d > 1e-4f ? dy / d * ist : 0f, ex = ivx - a.vx, ey = ivy - a.vy, e = Hyp(ex, ey);
            if (e > ivme) { ex *= ivme / e; ey *= ivme / e; }
            a.vx += ex; a.vy += ey; a.x += a.vx * dt; a.y += a.vy * dt;
            a.x = Clamp(a.x, -3.5f, Court.CW + 3.5f);
            a.y = taraf == 0 ? Clamp(a.y, Court.NET + .6f, Court.L + 5f) : Clamp(a.y, -5f, Court.NET - .6f);
        }

        // ---------- sayı ----------
        void Sayi(int kim, string neden, Ev ek)
        {
            if (faz != Faz.Ralli) return;
            sonNeden = neden; kazanan[kim]++; sayiAdet++; ralliToplam += ralli; if (ralli > enUzunRalli) enUzunRalli = ralli;
            if (ek != Ev.Sayi) Emit(ek, kim, b.x, b.y, b.z);
            Olay ol = skor.SayiVer(kim);
            Emit(Ev.Sayi, kim, b.x, b.y, b.z);
            if ((ol & Olay.Oyun) != 0) Emit(Ev.Oyun, skor.OlayTaraf, 0, 0, 0);
            if ((ol & Olay.Set) != 0) Emit(Ev.Set, skor.OlayTaraf, 0, 0, 0);
            if ((ol & Olay.Mac) != 0) Emit(Ev.MacSonu, skor.OlayTaraf, 0, 0, 0);
            servisHata = 0; faz = Faz.Ara; araT = ARA_SURE; gelenTaraf = -1; me.prepT = op.prepT = float.NaN;
        }

        void ServisHatasi(string neden)
        {
            int sv = sonVuran; servisHata++; Emit(Ev.Hata, sv, b.x, b.y, b.z);
            if (servisHata >= 2) { ciftHata[sv]++; Sayi(1 - sv, "Çift hata", Ev.CiftHata); return; }
            sonNeden = neden; faz = Faz.Ara; araT = HATA_SURE; gelenTaraf = -1;
        }

        void TopOlayi(BallEv e)
        {
            int v = sonVuran;
            if (e.Has(TopOlay.FileSiyirdi)) { Emit(Ev.Bant, v, e.fx, Court.NET, e.fz); if (servis) letAday = true; }
            if (e.Has(TopOlay.FileyeTakildi)) { Emit(Ev.File, v, e.fx, Court.NET, e.fz); if (servis) ServisHatasi("File"); else { hataSayi[v]++; Sayi(1 - v, "File", Ev.Sayi); } return; }
            if (!e.Has(TopOlay.Sekti)) return;
            sekme++; Emit(Ev.Sekme, v, e.sx, e.sy, 0, e.vIn / 40f);
            if (sekme == 1)
            {
                bool yanlis = e.disari || Taraf(e.sy) == v;
                if (servis)
                {
                    bool kare = !yanlis && Court.InServiceBox(e.sx, e.sy, v == 0, skor.ServisSagdan);
                    if (!kare) { ServisHatasi(e.disari ? "Aut" : "Kare dışı"); return; }
                    if (letAday) { Emit(Ev.Let, v, e.sx, e.sy, 0); sonNeden = "Let"; faz = Faz.Ara; araT = HATA_SURE; gelenTaraf = -1; return; }   // Kural 22: tekrar, hak yanmaz
                    if (servisHata == 0) ilkServisIceri++;
                }
                else if (yanlis) { hataSayi[v]++; Sayi(1 - v, e.disari ? "Aut" : "File", Ev.Disari); }
            }
            else
            {   // ikinci sekme: sayı vuranın. Karşılayan hiç dokunamadıysa servis ace'tir.
                if (servis) { ace[v]++; Sayi(v, "Ace", Ev.Ace); }
                else Sayi(v, "Yetişemedi", Ev.Yetisemedi);
            }
        }

        // ---------- döngü ----------
        public void Update(float dt)
        {
            evN = 0; if (faz == Faz.Bitti) return;
            // Ağır çekim: top bana geliyor ve temasa PENCERE_ON'dan az kaldıysa taban hıza iner (gerçek süreyle rampalanır).
            float kalan = BenKalan; bool pencere = faz == Faz.Ralli && !float.IsNaN(kalan) && kalan < PENCERE_ON && kalan > -.15f && sonVuran == 1;
            float hedef = pencere ? PENCERE_TABAN[(int)o.kip] : 1f, hizK = (1f - PENCERE_TABAN[(int)o.kip]) / (hedef < zamanK ? PENCERE_IN : PENCERE_OUT) * dt;
            zamanK = hedef < zamanK ? Math.Max(hedef, zamanK - hizK) : Math.Min(hedef, zamanK + hizK);
            birikim += Math.Min(dt, .05f) * zamanK;
            while (birikim >= Ball.DT && faz != Faz.Bitti) { birikim -= Ball.DT; Tik(Ball.DT); }
            dokundu = false;
        }

        void Tik(float dt)
        {
            t += dt; Kos(me, 0, dt); Kos(op, 1, dt);
            if (faz == Faz.Servis)
            {
                Athlete s = A(Servisci); b.x = s.x + Sag(Servisci) * .3f; b.y = s.y; b.z = 1f;
                if (Servisci == 0 && tamponT > -1f && ServisHazir) { BenServis(tampon); return; }
                if (Servisci == 1 && ServisHazir) { servisT -= dt; if (servisT <= 0) ServisAt(1, IkinciServis ? .3f : Clamp(stil.servis + (Rnd() - .5f) * .4f, .1f, 1f), Rnd() * 1.8f - .9f); }
                return;
            }
            if (topCanli) { var e = Court.Adim(b, zemin, dt); if (faz == Faz.Ralli && e.olay != TopOlay.Yok) TopOlayi(e); }
            if (faz == Faz.Ara)
            {
                araT -= dt; if (araT > 0) return;
                if (skor.MacBitti) { faz = Faz.Bitti; return; }
                ServisKur(); return;
            }
            if (faz != Faz.Ralli) return;
            float u; bool bh;
            // Benim tamponlu kaydırmam
            if (tamponT > -1f) { if (t - tamponT > TAMPON) tamponT = -9f; else if (ErisimBilgi(0, out u, out bh)) BenVur(tampon, u, bh); }
            // Rakip: planlanan temas anında (ya da top uzaklaşmaya başladıysa) vurur
            if (faz == Faz.Ralli && gelenTaraf == 1 && gelen.gecerli && t >= gelen.t - dt && ErisimBilgi(1, out u, out bh) && u <= RAKIP_ERISIM) RakipVur(u, bh);
            // Güvenlik: sekip duran / çok uzun süren top
            if (faz == Faz.Ralli && t - vurusT > 7f) { if (servis && sekme == 0) ServisHatasi("Aut"); else if (sekme >= 1 && !servis) Sayi(sonVuran, "Yetişemedi", Ev.Yetisemedi); else if (servis) { ace[sonVuran]++; Sayi(sonVuran, "Ace", Ev.Ace); } else Sayi(1 - sonVuran, "Aut", Ev.Disari); }
        }
    }
}
