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

    public static class Kadraj
    {
        // Eğim 40° (2026-12-08, graybox başlangıcı): daha düz açıda uzak yarı ekranda çok incelir (uzak çizgiler 1 px'in altına),
        // daha dikte yakın oyuncunun gövdesi kısalır, vuruş pozu okunmaz. Dikey FOV 46°: ekran kenarında germe görünmez.
        public const float EGIM = 40f, FOV = 46f, PAY = .04f, OYUNCU_GERI = 1.5f, OYUNCU_BOY = 2.3f, OYUNCU_YAN = .9f;

        // aspect = ekran genişlik / yükseklik. Güvenli alan NDC sınırları (−1..1): sol, sağ, alt, üst. ustBos: üstte skor için
        // ayrılan NDC payı (güvenli alanın içinden düşülür).
        public static KadrajSonuc Hesapla(float aspect, float ndcSol, float ndcSag, float ndcAlt, float ndcUst, float ustBos)
        {
            const float L = 23.77f, CW = 8.23f; float hz = L * .5f, hx = CW * .5f, zp = -hz - OYUNCU_GERI;
            float th = (float)Math.Tan(FOV * .5 * Math.PI / 180.0), tw = th * aspect, e = EGIM * (float)Math.PI / 180f;
            float sn = (float)Math.Sin(e), cs = (float)Math.Cos(e);
            float x0 = ndcSol + PAY, x1 = ndcSag - PAY, y0 = ndcAlt + PAY, y1 = ndcUst - PAY - ustBos;
            var r = new KadrajSonuc { egim = EGIM, fov = FOV };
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

        // Kamera uzayı: ileri f = (0, −sinθ, cosθ), yukarı u = (0, cosθ, sinθ), sağ = +x.
        static bool Nokta(float px, float py, float pz, float cy, float cz, float sn, float cs, float tw, float th, float x0, float x1, float y0, float y1)
        {
            float dy = py - cy, dz = pz - cz, f = -dy * sn + dz * cs; if (f < .3f) return false;
            float u = dy * cs + dz * sn, nx = px / (f * tw), ny = u / (f * th);
            return nx >= x0 && nx <= x1 && ny >= y0 && ny <= y1;
        }
    }
}
