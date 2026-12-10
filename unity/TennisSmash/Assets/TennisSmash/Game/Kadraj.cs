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

        // aspect = ekran genişlik / yükseklik. Güvenli alan NDC sınırları (−1..1): sol, sağ, alt, üst. ustBos: üstte skor için
        // ayrılan NDC payı (güvenli alanın içinden düşülür).
        // ekPay (2026-12-10): kamera yönetmenine ayrılan ek kenar payı (NDC). Yönetmen açıkken taban poz bu kadar geri durur ki
        // yanal takip, vuruş yakınlaşması ve sayı sonu itişi koruma sınırına çarpmadan görünsün; hareketi azalt açıkken 0 (kort en büyük).
        public static KadrajSonuc Hesapla(float aspect, float ndcSol, float ndcSag, float ndcAlt, float ndcUst, float ustBos, float ekPay = 0f)
        {
            const float L = 23.77f, CW = 8.23f; float hz = L * .5f, hx = CW * .5f, zp = -hz - OYUNCU_GERI;
            float th = (float)Math.Tan(FOV * .5 * Math.PI / 180.0), tw = th * aspect, e = Egim * (float)Math.PI / 180f;
            float sn = (float)Math.Sin(e), cs = (float)Math.Cos(e);
            float p = PAY + ekPay, x0 = ndcSol + p, x1 = ndcSag - p, y0 = ndcAlt + p, y1 = ndcUst - p - ustBos;
            var r = new KadrajSonuc { egim = Egim, fov = FOV };
            if (x1 <= x0 || y1 <= y0) return r;
            float enIyiD = float.MaxValue, enIyiZ = 0;
            for (float hzT = -hz; hzT <= hz; hzT += .25f)
            {
                float lo = 2f, hi = 120f;
                if (!Sigar(hi, hzT, sn, cs, tw, th, x0, x1, y0, y1, hx, hz, zp)) continue;
                for (int i = 0; i < 30; i++) { float m = (lo + hi) * .5f; if (Sigar(m, hzT, sn, cs, tw, th, x0, x1, y0, y1, hx, hz, zp)) hi = m; else lo = m; }
                if (hi < enIyiD) { enIyiD = hi; enIyiZ = hzT; }
            }
            if (enIyiD == float.MaxValue) return r;
            r.y = enIyiD * sn; r.z = enIyiZ - enIyiD * cs; r.ok = true; return r;
        }

        static bool Sigar(float D, float hzT, float sn, float cs, float tw, float th, float x0, float x1, float y0, float y1, float hx, float hz, float zp)
        {
            float cy = D * sn, cz = hzT - D * cs;
            return Nokta(-hx, 0, hz, cy, cz, sn, cs, tw, th, x0, x1, y0, y1) && Nokta(hx, 0, hz, cy, cz, sn, cs, tw, th, x0, x1, y0, y1)
                && Nokta(-hx, 0, -hz, cy, cz, sn, cs, tw, th, x0, x1, y0, y1) && Nokta(hx, 0, -hz, cy, cz, sn, cs, tw, th, x0, x1, y0, y1)
                && Nokta(-OYUNCU_YAN, 0, zp, cy, cz, sn, cs, tw, th, x0, x1, y0, y1) && Nokta(OYUNCU_YAN, 0, zp, cy, cz, sn, cs, tw, th, x0, x1, y0, y1)
                && Nokta(0, OYUNCU_BOY, zp, cy, cz, sn, cs, tw, th, x0, x1, y0, y1)
                // Rakip (2026-12-08, ilk ekran turu r2): yalnız kort köşeleri sığdırılınca uzak arka çizginin gerisinde duran rakip
                // skor tablosunun altında kalıyor, ekranın alt %30'u da boş duruyordu. Rakibin başı da (yan adım payıyla) kadraja girer.
                && Nokta(-OYUNCU_YAN, OYUNCU_BOY, -zp, cy, cz, sn, cs, tw, th, x0, x1, y0, y1) && Nokta(OYUNCU_YAN, OYUNCU_BOY, -zp, cy, cz, sn, cs, tw, th, x0, x1, y0, y1);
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
