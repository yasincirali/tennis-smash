// Kamera kadrajı: saf matematik (UnityEngine yok), sonra Core'a taşınıp test edilebilsin.
// Neden hesap (2026-12-08): Birdie'nin kadrajı tek oran için elle ayarlanmıştı, iPad'de ayrıca düzeltilmesi gerekti. Burada
// kamera, tek kortun dört köşesi ve arka çizginin 1,5 m gerisinde duran yakın oyuncu (ayak + baş + raket uzanışı) güvenli
// alanın içinde, kenar payıyla kalacak şekilde en yakın uzaklıkta kurulur. Oran 9:16 .. 9:21 ve iPad 3:4 aynı kodla çözülür.
// Model: düz perspektif (eksen dışı izdüşüm yok), sabit eğim. Kamera kortun ortasından (x = 0) bakar; zemin üstünde bir
// hedef noktası (z = hedefZ) ve uzaklık D ile konumlanır: C = (0, D·sinθ, hedefZ − D·cosθ). Her hedefZ için D ikili aramayla
// en küçük uygun değere iner; en küçük D'yi veren hedefZ seçilir (kort ekranda olabildiğince büyük). Dünya koordinatı
// Kit.W ile aynı: x sağ, y yukarı, z fileye doğru; yakın arka çizgi z = −L/2, uzak arka çizgi z = +L/2.
using System;

namespace TennisSmash.Game
{
    public struct KadrajSonuc { public float y, z, egim, fov; public bool ok; }

    // Kamera yönetmeninin (Kamera.cs) taban pozun üstüne ekleyebileceği sapma kutusu: yanal kayma (m, ±), görüş ekseni boyunca
    // ileri itiş (m, ≥ 0), alçalma (m, ≥ 0), dikey FOV daralması (derece, ≥ 0), sarsıntı genliği (m, yanal ve dikey ±).
    public struct KameraKutu { public float yan, ileri, alcal, fov, sars; }

    // Ekran başına koruma (Kamera.cs her kare yalnız bunu okur; hesap ekran değişince bir kez).
    public struct KameraKoruma { public float olcek; public bool ok; }

    public static class Kadraj
    {
        // Eğim 40° (2026-12-08, graybox başlangıcı): daha düz açıda uzak yarı ekranda çok incelir (uzak çizgiler 1 px'in altına),
        // daha dikte yakın oyuncunun gövdesi kısalır, vuruş pozu okunmaz. Dikey FOV 46°: ekran kenarında germe görünmez.
        // Eğim ayarlanabilir (2026-12-10, yasin: "açı tüm detayları, vuruşları görebileceğimiz gibi ve oynamayı zorlaştırmayan
        // şekilde olmalı", yayın açısı örneğiyle): sabit yerine alan; ekran turu üç adayı (40 / 33 / 27) aynı maçta çeker,
        // seçilen değer buraya varsayılan yazılır. Daha yatık açı oyuncu gövdesini ve vuruş yayını büyütür, uzak yarıyı inceltir.
        public static float Egim = 33f;   // 40 → 33 (2026-12-10): yakın oyuncu ekranda ~%50 büyür (39 → 58 pt, 390x845), uzak arka alan 69 → 60 pt; yasin'in seçimi bekleniyor
        public const float FOV = 46f, PAY = .04f, OYUNCU_GERI = 1.5f, OYUNCU_BOY = 2.3f, OYUNCU_YAN = .9f;
        // Dikey FOV alan oldu (2026-12-17, kamera açıları): Hesapla bunu okur, varsayılan FOV. Açı seçimi (Kamera.AciUygula) yazar.
        public static float Fov = FOV;

        // ---------- kamera açıları (2026-12-17) ----------
        // yasin: "Çeşitli kamera açılarını da bulundur. Şu anda yok uygulamanın içerisinde." Oyuncu Ayarlar'dan ya da maçta
        // Duraklat'tan açı seçer. Kural: her açı aynı taban hesabından (Hesapla) çıkar, kamera hep yakın arka çizginin gerisinden
        // fileye bakar (yaw ve roll yok, düz perspektif). Neden: kaydırma ekran uzayında okunur (Girdi), "yukarı kaydır = rakibe
        // doğru" ve "sağa eğik = sağ şerit" her açıda aynı yöne düşer; yandan bir yayın açısı kortu 90° çevirir, aynı kaydırma
        // ekranda başka yöne giden bir topa dönüşürdü. Açılar yalnız yükseklik (eğim), mercek (FOV) ve yan payla ayrılır; skor ve
        // Güç bantları, rakibin başı, yakın oyuncu ve 3 m geri her açıda Hesapla'nın kurallarıyla ekranda kalır (KadrajTest ölçer).
        // Kamera her açıda sabit durur (2026-12-15 kararı: yalpalama yok); taşma olursa FOV merceğe oranla biraz açılır.
        // Ölçüm (390x845, /tmp python kopyası, oyuncu boyu 1,85 m): Geniş yakın oyuncu 53 pt, uzak 36, uzak yarı 125 pt;
        // Yayın 49 / 43 pt, uzak yarı 195 pt (iki yarı dengeli, TV yayını gibi uzun odak); Yakın (alçak, oyuncu arkası) 74 / 38 pt, uzak yarı
        // 93 pt (vuruş pozu büyük, uzak yarı basık). Üstten (eğim 58) denendi, alınmadı: yakın oyuncu 18 pt'ye iniyor, vuruş okunmuyor.
        public struct Aci { public string ad, aciklama; public float egim, fov, yan; }
        // Yan pay (2026-12-17, ilk Unity turu r75): Yayın .8 ve Yakın .2 m payda sabit kamera yan çizgiye koşan oyuncuyu kaçırdı
        // (rallinin %13 ve %14'ünde biri kadraj dışı; Geniş 1.1 m ile %0). Bütün açılar 1.1 m pay alır; açılar eğim ve FOV ile ayrışır.
        // Yakın çıkarıldı (2026-12-17, r79; yasin: "Yakın'ı çıkar"): bütün kort + iki oyuncu sığsın diye alçak kamera geri çekiliyor,
        // kort Geniş'ten küçük kalıyor ve ekranın altında zeminin bittiği koyu şerit görünüyordu. Gerçek yakınlık yana takip ister
        // (yasin sallanan kamerayı istemedi, 2026-12-15).
        // Varsayılan açı Yayın (2026-12-17, yasin: "kamera açısı defaultta yayın olarak durmalı"). Sıra değişmedi (0 Geniş, 1 Yayın),
        // kayıtlı seçimler aynı açıyı göstermeye devam eder; yalnız hiç seçim yapmamış oyuncu Yayın'la başlar (Kamera.Aci).
        public const int VARSAYILAN_ACI = 1;
        public static readonly Aci[] ACILAR =
        {
            new Aci { ad = "Geniş", aciklama = "Kortun tamamı, oyuncunun arkasından.", egim = 33f, fov = 46f, yan = 1.1f },
            new Aci { ad = "Yayın", aciklama = "TV yayını gibi yüksek ve uzak. Kortun iki yarısı eşit görünür. Varsayılan.", egim = 40f, fov = 30f, yan = 1.1f },
        };
        // Kadraj düzeltmesi (2026-12-13, yasin: "tennis smash de kamera açılarında ... bir sorun var"). Ekran turu r42'de üç kusur:
        // (1) uzak oyuncunun başı skor tablosunun dibine yapışıktı, sayı nedeni ("Aut") onu örtüyordu; (2) yakın arka çizginin altında
        // ~190 pt boş kort kalıyor, arka çizginin 3 m gerisine kaçan oyuncum Güç çubuğunun üstüne iniyordu; (3) dik telefonda bağlayıcı
        // kenar ekran genişliği olduğundan kort gereğinden küçüktü. Çözüm, düz perspektif ve eğim aynı kalarak:
        //  · KOSE_TABAN: yakın arka çizginin iki köşesi taban pozda yanlardan en çok %3 (NDC .06) taşabilir. Top o köşeye inerken
        //    kamera yönetmeni (Kamera.Takip) zaten o yana kayar. Kort 390x845'te ~%10 büyür (uzaklık 29,1 → 26,4 m, /tmp ölçüm).
        //  · GERI_ALT + altBos: arka çizginin 3 m gerisindeki ayak, alttaki Güç çubuğu bandının üstünde kalır.
        //  · Dikey denge: en küçük uzaklık bulunduktan sonra kamera kendi yukarı ekseninde kaydırılır (izdüşüm derinliği değişmez,
        //    yatay sığma bozulmaz) ki üstteki boşluk (skor bandına) ve alttaki boşluk (Güç bandına) eşit olsun. r42'de üst boşluk 0,
        //    alt boşluk ~190 pt idi; şimdi uzak oyuncunun başı skor tablosundan ~25 pt aşağıda.
        public const float KOSE_TABAN = .06f, GERI_ALT = 3f;

        // aspect = ekran genişlik / yükseklik. Güvenli alan NDC sınırları (−1..1): sol, sağ, alt, üst. ustBos: üstte skor için
        // ayrılan NDC payı (güvenli alanın içinden düşülür).
        // ekPay (2026-12-10): kamera yönetmenine ayrılan ek kenar payı (NDC). Yönetmen açıkken taban poz bu kadar geri durur ki
        // yanal takip, vuruş yakınlaşması ve sayı sonu itişi koruma sınırına çarpmadan görünsün; hareketi azalt açıkken 0 (kort en büyük).
        // yanPay (2026-12-15, sabit geniş kamera; yasin: "Dinamik kamera sağa sola çok yalpalıyor. Belki biraz daha geniş bir
        // açıdan oynamayan bir kamerayı tercih edebilirsin"): kortun iki yanına metre cinsinden pay. Yan çizgilerin yanPay
        // dışı (yakın ve uzak arka çizgi hizasında) ve oyuncuların yana açılmış ayakları kadraja tam girer; köşe taşması
        // (KOSE_TABAN) bu kipte yok. Kamera yana kaymadan, kort kenarına koşan oyuncuyu ve kenara açılan topu görür.
        public static KadrajSonuc Hesapla(float aspect, float ndcSol, float ndcSag, float ndcAlt, float ndcUst, float ustBos, float ekPay = 0f, float altBos = 0f, float yanPay = 0f)
        {
            const float L = 23.77f, CW = 8.23f; float hz = L * .5f, hx = CW * .5f, zp = -hz - OYUNCU_GERI;
            float th = (float)Math.Tan(Fov * .5 * Math.PI / 180.0), tw = th * aspect, e = Egim * (float)Math.PI / 180f;
            float sn = (float)Math.Sin(e), cs = (float)Math.Cos(e);
            float p = PAY + ekPay, x0 = ndcSol + p, x1 = ndcSag - p, y0 = ndcAlt + p, y1 = ndcUst - p - ustBos;
            var r = new KadrajSonuc { egim = Egim, fov = Fov };
            if (x1 <= x0 || y1 <= y0 + altBos) return r;
            var g = new Sinir { sn = sn, cs = cs, tw = tw, th = th, x0 = x0, x1 = x1, y0 = y0, y1 = y1, ab = altBos, hx = hx, hz = hz, zp = zp, yp = yanPay };
            float enIyiD = float.MaxValue, enIyiZ = 0;
            for (float hzT = -hz; hzT <= hz; hzT += .25f)
            {
                float lo = 2f, hi = 120f;
                if (!Sigar(hi * sn, hzT - hi * cs, ref g)) continue;
                for (int i = 0; i < 30; i++) { float m = (lo + hi) * .5f; if (Sigar(m * sn, hzT - m * cs, ref g)) hi = m; else lo = m; }
                if (hi < enIyiD) { enIyiD = hi; enIyiZ = hzT; }
            }
            if (enIyiD == float.MaxValue) return r;
            float cy = enIyiD * sn, cz = enIyiZ - enIyiD * cs;
            // Dikey denge: yukarı eksen u = (0, cos, sin) boyunca kayma k; üst boşluk alttakinden büyükse kamera iner (sahne yukarı).
            float klo = -4f, khi = 4f;
            for (int i = 0; i < 32; i++) { float m = (klo + khi) * .5f; float us, al; Bosluk(cy + m * cs, cz + m * sn, ref g, out us, out al); if (us > al) khi = m; else klo = m; }
            float k = (klo + khi) * .5f;
            if (Sigar(cy + k * cs, cz + k * sn, ref g)) { cy += k * cs; cz += k * sn; }
            r.y = cy; r.z = cz; r.ok = true; return r;
        }

        struct Sinir { public float sn, cs, tw, th, x0, x1, y0, y1, ab, hx, hz, zp, yp; }

        static bool Sigar(float cy, float cz, ref Sinir g)
        {
            float sn = g.sn, cs = g.cs, tw = g.tw, th = g.th, x0 = g.x0, x1 = g.x1, y0 = g.y0, y1 = g.y1, hz = g.hz, zp = g.zp;
            float hx = g.hx + g.yp, kt = g.yp > 0f ? 0f : KOSE_TABAN, oy = OYUNCU_YAN + g.yp;   // sabit kamerada köşeler pay dahil tam içeride
            return Nokta(-hx, 0, hz, cy, cz, sn, cs, tw, th, x0, x1, y0, y1) && Nokta(hx, 0, hz, cy, cz, sn, cs, tw, th, x0, x1, y0, y1)
                && Nokta(-hx, 0, -hz, cy, cz, sn, cs, tw, th, x0 - kt, x1 + kt, y0, y1) && Nokta(hx, 0, -hz, cy, cz, sn, cs, tw, th, x0 - kt, x1 + kt, y0, y1)
                && Nokta(-oy, 0, zp, cy, cz, sn, cs, tw, th, x0, x1, y0, y1) && Nokta(oy, 0, zp, cy, cz, sn, cs, tw, th, x0, x1, y0, y1)
                && Nokta(0, OYUNCU_BOY, zp, cy, cz, sn, cs, tw, th, x0, x1, y0, y1)
                && Nokta(0, 0, -hz - GERI_ALT, cy, cz, sn, cs, tw, th, x0, x1, y0 + g.ab, y1)
                // Rakip (2026-12-08, ilk ekran turu r2): yalnız kort köşeleri sığdırılınca uzak arka çizginin gerisinde duran rakip
                // skor tablosunun altında kalıyor, ekranın alt %30'u da boş duruyordu. Rakibin başı da (yan adım payıyla) kadraja girer.
                && Nokta(-OYUNCU_YAN, OYUNCU_BOY, -zp, cy, cz, sn, cs, tw, th, x0, x1, y0, y1) && Nokta(OYUNCU_YAN, OYUNCU_BOY, -zp, cy, cz, sn, cs, tw, th, x0, x1, y0, y1);
        }

        // Üst boşluk: uzak köşeler ve rakibin başı ile y1 arası; alt boşluk: yakın köşeler, oyuncumun ayağı ve 3 m gerisi ile alt sınır arası (NDC).
        static void Bosluk(float cy, float cz, ref Sinir g, out float us, out float al)
        {
            us = float.MaxValue; al = float.MaxValue;
            UstB(-g.hx, 0, g.hz, cy, cz, ref g, ref us); UstB(g.hx, 0, g.hz, cy, cz, ref g, ref us); UstB(0, OYUNCU_BOY, -g.zp, cy, cz, ref g, ref us);
            AltB(-g.hx, 0, -g.hz, cy, cz, ref g, 0f, ref al); AltB(0, 0, g.zp, cy, cz, ref g, 0f, ref al); AltB(0, 0, -g.hz - GERI_ALT, cy, cz, ref g, g.ab, ref al);
        }
        static float Ny(float px, float py, float pz, float cy, float cz, ref Sinir g)
        {
            float dy = py - cy, dz = pz - cz, f = -dy * g.sn + dz * g.cs; if (f < .3f) return float.NaN;
            return (dy * g.cs + dz * g.sn) / (f * g.th);
        }
        static void UstB(float px, float py, float pz, float cy, float cz, ref Sinir g, ref float us) { float y = Ny(px, py, pz, cy, cz, ref g); if (!float.IsNaN(y)) us = Math.Min(us, g.y1 - y); }
        static void AltB(float px, float py, float pz, float cy, float cz, ref Sinir g, float ab, ref float al) { float y = Ny(px, py, pz, cy, cz, ref g); if (!float.IsNaN(y)) al = Math.Min(al, y - (g.y0 + ab)); }

        // Ölçüm (test ve tur raporu): dünya noktasının NDC'si (x, y) verilen taban pozda; görüş arkasındaysa NaN.
        public static void Izdus(KadrajSonuc t, float aspect, float px, float py, float pz, out float nx, out float ny)
        {
            float e = t.egim * (float)Math.PI / 180f, sn = (float)Math.Sin(e), cs = (float)Math.Cos(e), th = (float)Math.Tan(t.fov * .5 * Math.PI / 180.0), tw = th * aspect;
            float dy = py - t.y, dz = pz - t.z, f = -dy * sn + dz * cs; if (f < .3f) { nx = ny = float.NaN; return; }
            nx = px / (f * tw); ny = (dy * cs + dz * sn) / (f * th);
        }

        // ---------- kamera yönetmeni koruması (2026-12-10) ----------
        // Neden (yasin, ilk TestFlight: "Dinamik kamera açıları olmalı", "Arcade olabilmeli"): kamera canlansın ama tek parmakla
        // oynanış bozulmasın. Kural: ralli boyunca yakın arka çizgi, yakın oyuncu (ayak + baş) ve topun inebileceği bütün kort
        // ekranda kalır. Taban poz (Hesapla) bunları PAY kenar payıyla sığdırır; yönetmen yalnız bu payı ve skor bandının altındaki
        // boşluğu harcar. Kontrol noktaları:
        //  · yakın arka çizginin iki köşesi + yakın oyuncunun iki ayağı ve başı: güvenli alanın içinde (pay 0),
        //  · uzak arka çizginin iki köşesi: güvenli alanda ve skor bandının ALTINDA (top karşıya da iner; skor çizgiyi örtmesin).
        // Rakibin başı (Hesapla'daki ek nokta) burada yok: vuruş anında birkaç kare skor bandına girebilir, okunurluk yakın oyuncuda.
        // Kutu köşelerinde (yanal ±, ileri/alçalma/FOV/sarsıntı en büyük, hepsi aynı anda) sığan en büyük ölçek ikili aramayla bulunur;
        // Kamera her sapmayı kutu × ölçek ile kırpar. Ara değerler de sığar: izdüşüm bu küçük aralıkta tekdüze (KameraIzgara ölçer).
        // Köşe taşması (2026-12-10, ekran turu r10): eğim 33'te dik telefonda bağlayıcı kenar ekran genişliği; yakın arka çizginin
        // köşeleri tam içeride kalsın denince ölçek 0,34'e iniyor, yanal takip 0,12 m, FOV darbesi ~1,3° kalıyordu (yasin: "dinamik
        // bi kamera da olmalı"). Yakın köşeler yanal olarak ekran dışına KoseTasma (NDC; 0,12 ≈ genişliğin %6'sı) kadar çıkabilir:
        // çıkan parça takip yönünün tersindeki köşedir, top ve oyuncu o anda öbür yandadır. Oyuncu ve uzak çizgi sınırı aynı kalır.
        public static float KoseTasma = .12f;
        public static KameraKoruma KameraKorumasi(KadrajSonuc taban, float aspect, float ndcSol, float ndcSag, float ndcAlt, float ndcUst, float ustBos, KameraKutu kutu)
        {
            var r = new KameraKoruma(); if (!taban.ok) return r;
            if (!KutuSigar(taban, aspect, ndcSol, ndcSag, ndcAlt, ndcUst, ustBos, kutu, 0f)) return r;   // taban bile sığmıyor: yönetmen kapalı
            r.ok = true; float lo = 0f, hi = 1f;
            if (KutuSigar(taban, aspect, ndcSol, ndcSag, ndcAlt, ndcUst, ustBos, kutu, 1f)) { r.olcek = 1f; return r; }
            for (int i = 0; i < 24; i++) { float m = (lo + hi) * .5f; if (KutuSigar(taban, aspect, ndcSol, ndcSag, ndcAlt, ndcUst, ustBos, kutu, m)) lo = m; else hi = m; }
            r.olcek = lo; return r;
        }

        // Ölçüm: kutunun içindeki n^4 ızgara noktasının (yanal, ileri, alçalma, FOV) hepsi sığıyor mu (yalnız test / tur raporu).
        public static bool KameraIzgara(KadrajSonuc taban, float aspect, float ndcSol, float ndcSag, float ndcAlt, float ndcUst, float ustBos, KameraKutu kutu, float olcek, int n)
        {
            for (int a = 0; a <= n; a++) for (int b = 0; b <= n; b++) for (int c = 0; c <= n; c++) for (int d = 0; d <= n; d++)
            {
                float fa = 2f * a / n - 1f, fb = (float)b / n, fc = (float)c / n, fd = (float)d / n;
                if (!Kritik(taban, aspect, ndcSol, ndcSag, ndcAlt, ndcUst, ustBos, kutu.yan * olcek * fa, kutu.ileri * olcek * fb, kutu.alcal * olcek * fc, kutu.fov * olcek * fd, kutu.sars * olcek)) return false;
            }
            return true;
        }

        static bool KutuSigar(KadrajSonuc t, float aspect, float sl, float sg, float al, float us, float ub, KameraKutu k, float s)
        {
            // Kutunun 16 köşesi: ileri itiş alt kenarı (yakın çizgi), alçalma üst kenarı (uzak çizgi) zorlar; ikisinin de 0 ve en
            // büyük ucu ayrı ayrı denenir (ilk sürüm yalnız "hepsi en büyük" köşesini deniyordu, ızgara aradaki taşmayı yakaladı).
            for (int i = 0; i < 16; i++)
                if (!Kritik(t, aspect, sl, sg, al, us, ub, ((i & 1) == 0 ? -k.yan : k.yan) * s, (i & 2) == 0 ? 0f : k.ileri * s,
                    (i & 4) == 0 ? 0f : k.alcal * s, (i & 8) == 0 ? 0f : k.fov * s, k.sars * s)) return false;
            return true;
        }

        // Tek poz: yanal ox, ileri d (görüş ekseni boyunca), alçalma oy, FOV daralması df, sarsıntı ±sr (her iki eksende en kötü).
        static bool Kritik(KadrajSonuc t, float aspect, float sl, float sg, float al, float us, float ub, float ox, float d, float oy, float df, float sr)
        {
            const float L = 23.77f, CW = 8.23f; float hz = L * .5f, hx = CW * .5f, zp = -hz - OYUNCU_GERI;
            float e = t.egim * (float)Math.PI / 180f, sn = (float)Math.Sin(e), cs = (float)Math.Cos(e);
            float fov = t.fov - df; if (fov < 10f) return false;
            float th = (float)Math.Tan(fov * .5 * Math.PI / 180.0), tw = th * aspect;
            float cy = t.y - d * sn - oy, cz = t.z + d * cs;
            for (int i = 0; i < 4; i++)
            {   // sarsıntının dört köşesi (sinüs sarsıntısı yanal ve dikeyde ayrı fazlı: en kötü köşe)
                float sx = (i & 1) == 0 ? -sr : sr, sy = (i & 2) == 0 ? -sr : sr, cx = ox + sx, cyy = cy + sy;
                if (!Nokta(-hx - cx, 0, -hz, cyy, cz, sn, cs, tw, th, sl - KoseTasma, sg + KoseTasma, al, us) || !Nokta(hx - cx, 0, -hz, cyy, cz, sn, cs, tw, th, sl - KoseTasma, sg + KoseTasma, al, us)) return false;
                if (!Nokta(-OYUNCU_YAN - cx, 0, zp, cyy, cz, sn, cs, tw, th, sl, sg, al, us) || !Nokta(OYUNCU_YAN - cx, 0, zp, cyy, cz, sn, cs, tw, th, sl, sg, al, us)) return false;
                if (!Nokta(-cx, OYUNCU_BOY, zp, cyy, cz, sn, cs, tw, th, sl, sg, al, us)) return false;
                if (!Nokta(-hx - cx, 0, hz, cyy, cz, sn, cs, tw, th, sl, sg, al, us - ub) || !Nokta(hx - cx, 0, hz, cyy, cz, sn, cs, tw, th, sl, sg, al, us - ub)) return false;
            }
            return true;
        }

        // Kamera uzayı: ileri f = (0, −sinθ, cosθ), yukarı u = (0, cosθ, sinθ), sağ = +x.
        static bool Nokta(float px, float py, float pz, float cy, float cz, float sn, float cs, float tw, float th, float x0, float x1, float y0, float y1)
        {
            float dy = py - cy, dz = pz - cz, f = -dy * sn + dz * cs; if (f < .3f) return false;
            float u = dy * cs + dz * sn, nx = px / (f * tw), ny = u / (f * th);
            return nx >= x0 && nx <= x1 && ny >= y0 && ny <= y1;
        }
    }
}
