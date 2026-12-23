// Çim renginin tek yeri (2026-12-24, yasin: "Çim hissi çok daha gerçekçi olmalı"). Zemin (CimZemin.shader) ve yakın plandaki teller
// (CimTel.shader) aynı işlevi okur: telin dibi ile zemin aynı renkte durur. tool/cim/onizle.py bu dosyayı GLSL olarak da derler
// (ekran kartsız önizleme); bu yüzden yalnız iki dilin ortak işlevleri kullanılır.
// Gerçek çim kort fotoğraflarından çıkan kurallar:
//  • Şerit boya farkı değildir. Biçme makinesi telleri bir ileri bir geri yatırır; öteye yatan tel yüzünü gösterir (açık), bize yatan
//    tel dibindeki gölgeyi (koyu). Bu yüzden şerit ışığa ve bakış yönüne göre açılıp koyulur, yandan bakınca kaybolur.
//  • Aşınma leke değildir: tel önce sararır, sonra seyrelir (alçak tel önce gider), en çok basılan yerde sıkışmış toprak kalır.
#define CIM_SERIT 1.02875   // Court.CW / 8
#define CIM_KARO  1.2       // tel dokusunun kapladığı yer (m)

float2 CimUzakUV(float2 p) { return p.yx * 0.13 + 0.37; }
// p: Core noktası (x enine, y boyuna). Harita: r saman, g toprak, b ton, a öbek.
float2 CimHaritaUV(float2 p) { return float2((p.x + 4.0) / 16.23, (p.y + 5.0) / 33.77); }
// Telin yattığı yön: +1 fileye doğru yatık şerit, −1 kameraya doğru; oyna: kenar cetvelle çizilmiş gibi durmasın.
float CimYon(float x, float oyna, out float kenar)
{
    float k = x / CIM_SERIT + oyna, f = frac(k);
    kenar = smoothstep(0.0, 0.07, min(f, 1.0 - f));
    return frac(k * 0.5) < 0.5 ? 1.0 : -1.0;
}
// Açık şeridin tavanı topa göre: sarı top (parlaklık ~0,7) ve beyaz çizgi üstünde seçilsin (Game/CimTuru.cs ölçer, r250'de açık fazlaydı).
// Yeşil telin rengi. ton: telin parlaklığı (0..1), h: harita, yon·kenar: yatış, V: göze giden yön, L: güneşe giden yön.
float3 CimYesil(float ton, float3 h, float yatis, float yan, float3 V, float3 L, out float parlak)
{
    float3 T = normalize(float3(yan, 0.85, 0.55 * yatis)), H = normalize(L + V);
    float th = dot(T, H), s = saturate(1.0 - th * th); s *= s; s *= s;
    parlak = s * s * s;
    float yuz = 0.5 - 0.9 * dot(T.xz, V.xz);               // 1: yüzü görünen tel, 0: dibi görünen
    float3 r = lerp(float3(0.160, 0.272, 0.108), float3(0.388, 0.568, 0.295), ton);
    r *= lerp(float3(0.88, 0.99, 0.96), float3(1.03, 1.00, 0.99), h.b) * (0.90 + 0.21 * yuz);
    return lerp(r, r * float3(1.20, 0.99, 1.15) + float3(0.035, 0.010, 0.022), saturate(h.r * 1.6));   // önce sararma
}
// Zeminin rengi: t tel dokusu, b aynı dokunun büyük ölçeği (karonun tekrarını bozar; hafif sürümde haritanın öbeği), h harita, cizgi: 1 ise boyalı çizgi.
float3 CimZemin(float2 p, float4 t, float4 b, float3 h, float yatis, float3 V, float3 L, float cizgi, out float parlak)
{
    float3 a = CimYesil(t.r + (b.r - 0.5) * 0.26, h, yatis, (b.g - 0.5) * 0.6, V, L, parlak);
    float3 saman = lerp(float3(0.38, 0.335, 0.235), float3(0.75, 0.68, 0.52), t.g);
    float3 toprak = lerp(float3(0.37, 0.320, 0.260), float3(0.60, 0.530, 0.435), t.b + (b.b - 0.5) * 0.6);
    float seyrek = smoothstep(-0.42, 0.42, h.r * 1.35 - 0.17 - t.a * 0.85 + (b.a - 0.5) * 0.5) * saturate(h.r * 8.0);
    float ciplak = smoothstep(-0.40, 0.40, h.g * 1.25 - 0.10 - t.g * 0.8) * saturate(h.g * 6.0);
    a = lerp(lerp(a, saman, seyrek), toprak, ciplak); parlak *= t.a * (1.0 - seyrek);
    // Kortun dışı bir ton koyu: oyun alanı seçilsin.
    float ic = step(0.0, p.x) * step(p.x, 8.23) * step(0.0, p.y) * step(p.y, 23.77); a *= lerp(float3(0.92, 0.95, 0.93), float3(1.0, 1.0, 1.0), ic);
    // Çizgi boyadır, şerit değil: teller arada görünür, ton tele göre oynar.
    float boya = 0.95 - 0.30 * smoothstep(0.6, 0.95, t.a) * (1.0 - seyrek);
    parlak *= 1.0 - cizgi * boya;
    return lerp(a, float3(0.95, 0.96, 0.95) * (0.90 + 0.14 * t.r), cizgi * boya);
}
