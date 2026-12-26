// Skin kalıbı (2026-12-26, yasin: "skin kısmı daha göze hitap eder olmalı ... diğer oyunları düşün best practiceleri uygula").
// Forma ve şort ağının baskı koordinatı: gerçek dikiş kalıbı gibi ön, arka, sağ kol, sol kol ayrı parçalar, her yerde aynı ölçek
// (PXM piksel = 1 m). Neden: eski desen uv'si (UV0) sağı ve solu aynalıyordu, sırta ayrı çizim yapılamıyordu; oysa maçta oyuncu
// arkadan görülür. İki gövde aynı baskıyı paylaşır (tek doku, iki kez üretim yok). Unity'de Editor/KarakterImport.cs içe
// aktarımda çağırır ve sonucu üçüncü açılıma (uv3) yazar; baskıları çizen tool/skin/kalip.py aynı hesabı yapar (sayılar ortak).
// Saf C#: girişler metre, eksenler dinlenme duruşunda x = oyuncunun sağı, y = önü, z = yukarı. Diziler x,y,z sıralı düz float.
using System;

namespace TennisSmash.Core
{
    public static class Kalip
    {
        public const int EN = 1024, BOY = 768, SEN = 512, SBOY = 256;      // forma ve şort dokusu
        const float PXM = 900f, SPXM = 460f, ON_X = 256f, ARKA_X = 768f, GOVDE_Y = 212f, KOL_Y = 8f, S_ON = 128f, S_ARKA = 384f, S_Y = 10f;
        const float PI = (float)Math.PI;

        static float Atan2(float y, float x) { return (float)Math.Atan2(y, x); }
        static float Kok(float x) { return (float)Math.Sqrt(x); }
        // Elipsin (a sin t, b cos t) 0'dan t'ye yay boyu: baskı göğüste ve sırtta enine çekilmesin.
        static float Yay(float t, float a, float b)
        {
            const int N = 16; float h = t / N, o = 0f;
            for (int i = 0; i < N; i++) { float u = h * (i + .5f), c = a * (float)Math.Cos(u), s = b * (float)Math.Sin(u); o += Kok(c * c + s * s) * h; }
            return o;
        }

        // Forma: v (3n), f (3m üçgen köşesi), omuz ve dirsek kemikleri (sağ, sol; 3'er sayı). uv (6m, 0..1) ve parca (m: 0 ön, 1 arka, 2 sağ kol, 3 sol kol).
        public static void Forma(float[] v, int[] f, float[][] omuz, float[][] dirsek, float[] uv, int[] parca)
        {
            int m = f.Length / 3; float zmin = float.MaxValue; for (int i = 2; i < v.Length; i += 3) zmin = Math.Min(zmin, v[i]);
            var d = new float[2][];
            for (int k = 0; k < 2; k++) { var q = new float[3]; float u = 0; for (int j = 0; j < 3; j++) { q[j] = dirsek[k][j] - omuz[k][j]; u += q[j] * q[j]; } u = Kok(u); for (int j = 0; j < 3; j++) q[j] /= u; d[k] = q; }
            var C = new float[3 * m];
            for (int t = 0; t < m; t++) for (int j = 0; j < 3; j++) C[3 * t + j] = (v[3 * f[3 * t] + j] + v[3 * f[3 * t + 1] + j] + v[3 * f[3 * t + 2] + j]) / 3f;
            for (int t = 0; t < m; t++)
            {
                parca[t] = 0;
                for (int k = 0; k < 2; k++)
                {   // kol: omuzdan dirseğe eksenin çevresinde, omuzun dışında
                    float x = C[3 * t] - omuz[k][0], y = C[3 * t + 1] - omuz[k][1], z = C[3 * t + 2] - omuz[k][2], s = x * d[k][0] + y * d[k][1] + z * d[k][2];
                    x -= s * d[k][0]; y -= s * d[k][1]; z -= s * d[k][2]; float yan = C[3 * t] * (k == 0 ? 1f : -1f);
                    if (s > .035f && yan > Math.Abs(omuz[k][0]) - .01f && Kok(x * x + y * y + z * z) < .14f) parca[t] = 2 + k;
                }
            }
            // Gövdenin eni ve derinliği: etekten 12–34 cm yukarısı (kollar hariç).
            float a = 0f, y0 = float.MaxValue, y1 = float.MinValue;
            for (int t = 0; t < m; t++) if (parca[t] < 2) for (int j = 0; j < 3; j++)
            {
                int i = 3 * f[3 * t + j]; if (v[i + 2] <= zmin + .12f || v[i + 2] >= zmin + .34f) continue;
                a = Math.Max(a, Math.Abs(v[i])); y0 = Math.Min(y0, v[i + 1]); y1 = Math.Max(y1, v[i + 1]);
            }
            float b = (y1 - y0) * .5f, cy = (y1 + y0) * .5f;
            for (int t = 0; t < m; t++) if (parca[t] == 0 && Math.Abs(Atan2(C[3 * t] / a, (C[3 * t + 1] - cy) / b)) > PI * .5f) parca[t] = 1;
            // Kol eksenine dik iki yön: üst (dünyada yukarı) ve ön.
            var ust = new float[2][]; var on = new float[2][]; var tu = new[] { float.MinValue, float.MinValue };
            for (int k = 0; k < 2; k++)
            {
                var u = new[] { -d[k][0] * d[k][2], -d[k][1] * d[k][2], 1f - d[k][2] * d[k][2] }; Birim(u); var o = new[] { -d[k][0] * d[k][1], 1f - d[k][1] * d[k][1], -d[k][2] * d[k][1] };
                float g = o[0] * u[0] + o[1] * u[1] + o[2] * u[2]; for (int j = 0; j < 3; j++) o[j] -= u[j] * g; Birim(o); ust[k] = u; on[k] = o;
            }
            for (int t = 0; t < m; t++) if (parca[t] >= 2) for (int j = 0; j < 3; j++) { int k = parca[t] - 2; tu[k] = Math.Max(tu[k], Ic(v, 3 * f[3 * t + j], omuz[k], d[k])); }
            for (int t = 0; t < m; t++)
            {
                int p = parca[t];
                for (int j = 0; j < 3; j++)
                {
                    int i = 3 * f[3 * t + j]; float X, Y;
                    if (p < 2)
                    {   // ön parçaya karşıdan bakınca oyuncunun sağı soldadır; arkada sağdadır
                        float yy = (v[i + 1] - cy) / b * (p == 0 ? 1f : -1f), aci = Math.Max(-1.9f, Math.Min(1.9f, Atan2(v[i] / a, yy)));
                        X = (p == 0 ? ON_X : ARKA_X) + (p == 0 ? -1f : 1f) * Yay(aci, a, b) * PXM; Y = GOVDE_Y + (v[i + 2] - zmin) * PXM;
                    }
                    else
                    {
                        int k = p - 2; float s = Ic(v, i, omuz[k], d[k]), aci = Atan2(Ic(v, i, omuz[k], on[k]), Ic(v, i, omuz[k], ust[k])), orta = Atan2(Ic(C, 3 * t, omuz[k], on[k]), Ic(C, 3 * t, omuz[k], ust[k]));
                        float fark = aci - orta; while (fark > PI) fark -= 2f * PI; while (fark < -PI) fark += 2f * PI;   // kol altı dikişi
                        X = (k == 0 ? ON_X : ARKA_X) + (orta + fark) * .075f * PXM; Y = KOL_Y + (tu[k] - s) * PXM;
                    }
                    uv[6 * t + 2 * j] = X / EN; uv[6 * t + 2 * j + 1] = Y / BOY;
                }
            }
        }

        // Şort: ön ve arka parça; en, etekte ve belde ayrı ölçülür (iç bacak ortanın düz rengini okur).
        public static void Sort(float[] v, int[] f, float[] uv, int[] parca)
        {
            int m = f.Length / 3; float zmin = float.MaxValue, zmax = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue, alt = 0f, ust = 0f;
            for (int i = 0; i < v.Length; i += 3) { zmin = Math.Min(zmin, v[i + 2]); zmax = Math.Max(zmax, v[i + 2]); y0 = Math.Min(y0, v[i + 1]); y1 = Math.Max(y1, v[i + 1]); }
            float h = zmax - zmin, cy = (y0 + y1) * .5f;
            for (int i = 0; i < v.Length; i += 3) { if (v[i + 2] < zmin + .3f * h) alt = Math.Max(alt, Math.Abs(v[i])); if (v[i + 2] > zmax - .3f * h) ust = Math.Max(ust, Math.Abs(v[i])); }
            for (int t = 0; t < m; t++)
            {
                parca[t] = (v[3 * f[3 * t] + 1] + v[3 * f[3 * t + 1] + 1] + v[3 * f[3 * t + 2] + 1]) / 3f < cy ? 1 : 0;
                for (int j = 0; j < 3; j++)
                {
                    int i = 3 * f[3 * t + j]; float k = Math.Max(0f, Math.Min(1f, (v[i + 2] - zmin) / h)), a = alt + (ust - alt) * k, s = (float)Math.Asin(Math.Max(-1f, Math.Min(1f, v[i] / a))) / (PI * .5f);
                    uv[6 * t + 2 * j] = (parca[t] == 0 ? S_ON - s * .245f * SPXM : S_ARKA + s * .245f * SPXM) / SEN; uv[6 * t + 2 * j + 1] = (S_Y + (v[i + 2] - zmin) * SPXM) / SBOY;
                }
            }
        }

        static float Ic(float[] v, int i, float[] o, float[] d) { return (v[i] - o[0]) * d[0] + (v[i + 1] - o[1]) * d[1] + (v[i + 2] - o[2]) * d[2]; }
        static void Birim(float[] u) { float b = Kok(u[0] * u[0] + u[1] * u[1] + u[2] * u[2]); u[0] /= b; u[1] /= b; u[2] /= b; }
    }
}
