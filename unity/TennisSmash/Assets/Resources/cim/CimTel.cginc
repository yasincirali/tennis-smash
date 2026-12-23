// Telin yeri ve rengi (CimTel.shader ve tool/cim/onizle.py). uc: 0 dip, 1 uç; r.x eninde −1..1, r.y telin rastgelesi 0..1.
float CimAra(float a, float b, float v) { return step(a, v) * step(v, b); }
// Boyalı çizginin üstünde mi (Game/CourtView.cs çizgi ölçüleri).
float CimCizgi(float2 p)
{
    float x = p.x, y = p.y, icx = CimAra(0.0, 8.23, x), icy = CimAra(0.0, 23.77, y);
    float c = icx * (CimAra(0.0, 0.10, y) + CimAra(23.67, 23.77, y) + CimAra(5.485, 5.535, y) + CimAra(18.235, 18.285, y));
    c += icy * (CimAra(0.0, 0.05, x) + CimAra(8.18, 8.23, x));
    c += CimAra(4.09, 4.14, x) * (CimAra(5.485, 18.285, y) + CimAra(0.0, 0.20, y) + CimAra(23.57, 23.77, y));
    return saturate(c);
}
float3 CimTelYer(float3 w, float2 p, float uc, float2 r, float3 h, float4 merkez, float3 goz, out float yatis, out float boy)
{
    float kenar, yon = CimYon(p.x, 0.0, kenar); yatis = yon * kenar;
    float r2 = frac(r.y * 37.7), r3 = frac(r.y * 91.3), d = distance(w.xz, merkez.xy);
    boy = (0.009 + 0.012 * r2) * saturate(1.15 - h.r * 0.9 - r3 * h.r * 0.8) * step(h.g * 1.6, r3 + 0.15) * (1.0 - smoothstep(merkez.z, merkez.w, d));
    float en = 0.0017 * (0.7 + 0.6 * r3) * step(0.002, boy);
    float2 k = normalize(goz.xz - w.xz); w.xz += float2(k.y, -k.x) * r.x * en * (1.0 - uc);   // tel hep kameraya enini gösterir
    w.xz += float2((r2 - 0.5) * 1.3, 0.45 * yatis + (r3 - 0.5) * 0.9) * boy * uc; w.y += boy * uc; return w;
}
float3 CimTelRenk(float2 p, float uc, float rast, float3 h, float yatis, float3 V, float3 L, out float parlak)
{
    float r2 = frac(rast * 53.1), r3 = frac(rast * 17.9);
    float3 a = CimYesil(0.24 + 0.34 * uc + 0.26 * r2, h, yatis, (r3 - 0.5) * 0.8, V, L, parlak);
    float3 saman = lerp(float3(0.40, 0.355, 0.235), float3(0.86, 0.79, 0.59), 0.2 + 0.4 * uc + 0.3 * r2);
    a = lerp(a, saman, step(r3 + 0.12, h.r * 1.3));
    return lerp(a, float3(0.95, 0.96, 0.95) * (0.78 + 0.22 * uc), CimCizgi(p) * step(0.08, r2));
}
