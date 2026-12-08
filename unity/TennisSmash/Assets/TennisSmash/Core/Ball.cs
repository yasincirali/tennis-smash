// Tenis topu: uçuş (yerçekimi + sürüklenme + Magnus) ve bir düzleme çarpma (sekme).
// Neden saf C# (UnityEngine yok, 2026-12-08): kurallar ve fizik Unity'siz mono ile derlenip
// tool/unity_test/FizikOlc.cs ile gerçek tenis sayılarına karşı ölçülsün (Birdie Smash Core ile aynı yol).
// Neden kort bilmiyor (2026-12-08): padel oyunu bu dosyayı olduğu gibi kopyalayıp camdan duvara aynı Sek'i
// çağıracak; kort, file, çizgi ve zemin türü Court.cs'tedir. Burada yalnız top ve "normali n olan düzlem" var.
// Koordinatlar oyunla aynı: x kort eni, y kort boyu, z yukarı (m, m/s, rad/s). Durum float; deterministik.
using System;

namespace TennisSmash.Core
{
    public class Ball
    {
        // ITF Tenis Kuralları Ek I (tip 2 top): kütle 56,0–59,4 g, çap 6,54–6,86 cm. Ortası alındı: 57,7 g, R 33,5 mm.
        // Hava yoğunluğu 1,21 kg/m³ (deniz seviyesi, ~20 °C). DT 1/240: Birdie ile aynı sabit adım; tahmin canlı uçuşla
        // aynı Step'i çağırır (Court.Simulate → Court.Adim → Step), böylece ön görülen iniş noktası canlıyla birebir aynıdır.
        public const float GR = 9.81f, M = .0577f, R = .0335f, RHO = 1.21f, DT = 1f / 240f;
        public const float A = 3.14159265f * R * R;
        // K = ρA/(2m) ≈ 0,0370 1/m: a_sürüklenme = K·Cd·|v|·v. Hız mesafeyle e^(−K·Cd·s) düşer.
        public const float K = RHO * A / (2f * M);

        // Sürüklenme katsayısı (2026-12-08): Štěpánek (1988, "The aerodynamics of tennis balls — the topspin lob",
        // Am. J. Phys. 56:138) ölçümü Cd = 0,508 + [22,053 + 4,196·(v/Rω)^2,5]^(−0,4). Spin oranı S = Rω/v; dönmeyen
        // topta 0,508, S 0,3'te ~0,66, tavanı ~0,80. Pow her adımda pahalı olduğu için aynı eğri Cd = 0,508 + 0,428·S/(S+0,585)
        // ile yaklaşıldı (S 0,05–1 aralığında fark ≤ 0,02). Goodwill, Chin, Haake (2004, J. Wind Eng. Ind. Aerodyn. 92:935)
        // rüzgâr tüneli ölçümleri de Cd'nin dönmeyen yeni topta ~0,5–0,6 olduğunu ve dönüşle arttığını gösterir.
        // Dönmeyen topta 0,508 seçimi FizikOlc'taki servis ölçümüyle de tutar: 55 m/s düz servis sekmeden önce hızının
        // ~%27–30'unu kaybeder (Cross & Lindsey, "Technical Tennis", 2005: servis havada hızının yaklaşık üçte birine
        // yakınını kaybeder; yaklaşık, sayfa doğrulanmadı).
        public const float CD0 = .508f, CDS = .428f, CDB = .585f;
        // Magnus kaldırma katsayısı: Štěpánek (1988) Cl = 1/(2 + v/(Rω)) = Rω/(2Rω + v) (Cross & Lindsey de bu biçimi
        // kullanır). Kuvvet/m = K·Cl·v²·(ω̂ × v̂) = K·v·R/(2Rω + v)·(ω × v): ω = 0'da da tanımlı, bölme yok.
        // Dönüşün havada sönmesi (2026-12-08): dω/dt = −KW·|v|·ω, KW 1,0e-3 1/m: 30 m/s'de saniyede ~%3. Tenis topunun
        // uçuşta dönüşünü az kaybettiği bilinir ama tek bir ölçülmüş sayı bulamadım (yaklaşık, doğrulanmadı); bir rally
        // uçuşunda (≤ 1,5 s) etkisi Magnus'un %5'inden küçük.
        public const float KW = 1.0e-3f;
        // Eylemsizlik momenti I = ALFA·m·R²: içi boş kalın kabuk + keçe. Cross (2002, "Grip-slip behavior of a bouncing
        // ball", Am. J. Phys. 70:1093) tenis topu için ≈ 0,55 m R² kullanır (ince kabuk 2/3, dolu küre 0,4).
        public const float ALFA = .55f;
        public const float RPM = 2f * 3.14159265f / 60f;   // rpm → rad/s

        public float x, y, z, vx, vy, vz, wx, wy, wz, t;

        public Ball Clone() { return (Ball)MemberwiseClone(); }
        public float Speed { get { return (float)Math.Sqrt(vx * vx + vy * vy + vz * vz); } }
        public float SpinRad { get { return (float)Math.Sqrt(wx * wx + wy * wy + wz * wz); } }
        // Toplam kinetik enerji (öteleme + dönme), J. Sekmede bu asla artmamalı (FizikOlc ölçer).
        public float Enerji { get { return .5f * M * (vx * vx + vy * vy + vz * vz) + .5f * ALFA * M * R * R * (wx * wx + wy * wy + wz * wz); } }

        public static void Step(ref float x, ref float y, ref float z, ref float vx, ref float vy, ref float vz,
                                ref float wx, ref float wy, ref float wz, float dt)
        {
            float v = (float)Math.Sqrt(vx * vx + vy * vy + vz * vz);
            float rw = R * (float)Math.Sqrt(wx * wx + wy * wy + wz * wz);
            float s = v > 1e-4f ? rw / v : 0f;
            float kd = K * (CD0 + CDS * s / (s + CDB)) * v;
            float km = 2f * rw + v > 1e-6f ? K * v * R / (2f * rw + v) : 0f;
            float cx = wy * vz - wz * vy, cy = wz * vx - wx * vz, cz = wx * vy - wy * vx;
            // Yarı örtük Euler (Birdie Shuttle.Step ile aynı sıra: önce hız, sonra konum); 1/240 s'de enerji kayması ihmal edilir.
            vx += (-kd * vx + km * cx) * dt;
            vy += (-kd * vy + km * cy) * dt;
            vz += (-GR - kd * vz + km * cz) * dt;
            float d = 1f - KW * v * dt; wx *= d; wy *= d; wz *= d;
            x += vx * dt; y += vy * dt; z += vz * dt;
        }

        public void Step(float dt) { Step(ref x, ref y, ref z, ref vx, ref vy, ref vz, ref wx, ref wy, ref wz, dt); t += dt; }

        // Düzleme çarpma (2026-12-08): n birim normal (yer 0,0,1; padel camı yatay normal). Çağıran deliği bulur, burası
        // yalnız hız ve dönüşü değiştirir; top düzlemden uzaklaşıyorsa (v·n ≥ 0) hiçbir şey yapmaz, false döner.
        // Model Cross (2002, Am. J. Phys. 70:1093 "Grip-slip behavior of a bouncing ball"; Cross & Lindsey 2005) dürtü biçimi:
        //  • Normal: v_n' = −e·v_n (e düşey geri sekme katsayısı, zemin türünden gelir).
        //  • Teğet: temas noktasının kayma hızı u = v_t + ω × (−R n). Sürtünme dürtüsü u'ya karşı, büyüklüğü en fazla
        //    μ(1+e)·m·|v_n| (Coulomb, temas boyunca kayma). Kaymayı sıfırlamaya yetecek dürtü m·|u|·α/(1+α)'dan büyükse
        //    kayma ters dönmez: top tutunur, temas noktası durur (yuvarlanma). Tenis topunun tutunduktan sonra hafif ters
        //    "overspin" yapması (Cross 2002) modelde yok: teğet geri sekme 0.
        //  • Dönüş aynı dürtüden: Δω = (−R n × J)/I. Sonuç: dönmeyen top topspin'le çıkar; topspin'de u küçük olduğu için
        //    top az yavaşlar ve öne fırlar; backspin'de u büyük, tutunan zeminde (toprak) çok yavaşlar ve dikleşir.
        //  • Normal eksen etrafındaki dönüş (ω·n) değişmez. Enerji: sürtünme yalnız kaymaya karşı ve kaymayı ters
        //    çevirmeden çalıştığı için toplam kinetik enerji hiç artmaz (FizikOlc rastgele 100 bin çarpmayla ölçer).
        // Ayırma yok: tüm hesap yerel float.
        public bool Sek(float nx, float ny, float nz, float geriSekme, float surtunme)
        {
            float vn = vx * nx + vy * ny + vz * nz;
            if (vn >= 0f) return false;
            float tx = vx - vn * nx, ty = vy - vn * ny, tz = vz - vn * nz;
            float ox = wy * nz - wz * ny, oy = wz * nx - wx * nz, oz = wx * ny - wy * nx;   // ω × n
            float ux = tx - R * ox, uy = ty - R * oy, uz = tz - R * oz;                    // temas noktası kayma hızı
            float u = (float)Math.Sqrt(ux * ux + uy * uy + uz * uz);
            float k = ALFA / (1f + ALFA);
            float jmax = surtunme * (1f + geriSekme) * -vn;                                   // birim kütle başına
            float jx, jy, jz;
            if (u * k <= jmax) { jx = -k * ux; jy = -k * uy; jz = -k * uz; }                    // tutunma
            else { float f = jmax / u; jx = -f * ux; jy = -f * uy; jz = -f * uz; }            // kayma
            vx = tx + jx - geriSekme * vn * nx;
            vy = ty + jy - geriSekme * vn * ny;
            vz = tz + jz - geriSekme * vn * nz;
            float c = 1f / (ALFA * R);
            wx -= c * (ny * jz - nz * jy);
            wy -= c * (nz * jx - nx * jz);
            wz -= c * (nx * jy - ny * jx);
            return true;
        }

        // Dönüşü vuruş diliyle kur (2026-12-08): topRpm yatay gidiş yönüne göre; ekseni yatay ve gidişe dik, pozitif =
        // topspin (üst yüzey öne döner, Magnus aşağı iter), negatif = backspin/slice. yanRpm düşey z ekseni etrafında,
        // pozitif = yukarıdan bakınca saat yönünün tersi: Magnus topu gidişin SOLUNA eğer (ω × v, ẑ × ŷ = −x̂).
        // Yatay hız ~0 ise (dik top) topspin ekseni tanımsızdır; yalnız yan dönüş yazılır.
        public void SpinVer(float topRpm, float yanRpm) { SpinVektor(vx, vy, topRpm, yanRpm, out wx, out wy, out wz); }

        public static void SpinVektor(float dx, float dy, float topRpm, float yanRpm, out float wx, out float wy, out float wz)
        {
            float h = (float)Math.Sqrt(dx * dx + dy * dy);
            float top = topRpm * RPM;
            if (h > 1e-5f) { wx = -top * dy / h; wy = top * dx / h; }   // ẑ × d̂: d = ŷ iken −x̂ (topspin)
            else { wx = 0f; wy = 0f; }
            wz = yanRpm * RPM;
        }

        // Gidiş yönüne göre topspin rpm'i (pozitif = topspin); ölçüm ve görünüm (dönüş efekti) okur.
        public float TopRpm
        {
            get
            {
                float h = (float)Math.Sqrt(vx * vx + vy * vy);
                if (h < 1e-5f) return 0f;
                return (-wx * vy + wy * vx) / h / RPM;
            }
        }
    }
}
