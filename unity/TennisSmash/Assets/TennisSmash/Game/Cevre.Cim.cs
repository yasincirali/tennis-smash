// Çim turnuva kortunun çevresi (2026-12-23, Game/CimKort.cs): çitin önünde budanmış çalı, dibinde çiçek öbekleri, uzak tribünün
// arkasında ağaç tepeleri. Hepsi oyun payının (CourtView.ARKA / YAN) dışında. Çiçekler var olan krem ve gül yığınlarına yazılır (ek çizim
// çağrısı yok), çalı ve ağaç tepeleri birer mesh. Işık direği yok: gündüz bahçe kortu, ayrıca direğin gölgesi arka çizgiye uzanıyordu. Çiçek rengi top sarısından uzak seçildi: arka çizginin gerisinde top aransın istemiyoruz.
using System.Collections.Generic;
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public static partial class Cevre
    {
        const float CALI_H = 1.15f, CALI_ADIM = .35f;

        static void CimSus(Transform root)
        {
            float L = Court.L, CW = Court.CW; var v = new List<Vector3>(); var ix = new List<int>(); var uv = new List<Vector2>();
            // Yön: korttan bakana göre soldan sağa (yüz sarımı ona göre), içeri bakan normal ayrı verilir.
            Cali(v, ix, uv, -CIT_X, -CIT_Y + .05f, 1f, 0f, 0f, 1f, CW + 2f * CIT_X, 1);
            Cali(v, ix, uv, -CIT_X + .05f, L + 6f, 0f, -1f, 1f, 0f, L + 6f + CIT_Y, 2);
            Cali(v, ix, uv, CW + CIT_X - .05f, -CIT_Y, 0f, 1f, -1f, 0f, L + 6f + CIT_Y, 3);
            const int n = 64; var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            { float a = .6f * CimKort.Gurultu(x / 4f, y / 4f, n / 4, n / 4, 21) + .4f * CimKort.Gurultu(x / 2f, y / 2f, n / 2, n / 2, 22); a = Mathf.Clamp01((a - .2f) / .6f); px[y * n + x] = new Color32((byte)(26 + 44 * a), (byte)(62 + 62 * a), (byte)(26 + 26 * a), 255); }
            var m = Kit.Lit(Color.white, 0f); m.mainTexture = CimKort.Doku(px, n, n, TextureWrapMode.Repeat);
            Kit.MeshObj("cali", root, Kit.FromLists("cali", v, ix, uv), m, true).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // gölgesi çitin üstüne düşerdi, geçişe girmesin

            // Ağaç tepeleri: tek mesh, gölge düşürmez (korta uzak; gölge geçişine girmesin).
            v.Clear(); ix.Clear(); int k = 0;
            for (float x = -16f; x < CW + 16f; x += 2.9f, k++) Tepe(v, ix, Kit.W(x, -CIT_Y - 11.5f - (k % 2) * 1.4f, 7f + (k * 53 % 7) * .22f), 2.3f + (k * 37 % 5) * .28f, k);
            Kit.MeshObj("agac_tepe", root, Kit.FromLists("agac_tepe", v, ix), Kit.Lit(Kit.Hex("#2c5a30"), 0f));
        }

        // Ağaç tepesi: pürüzlü yarım küre (alt yarı tribünün arkasında, çizilmez). Kit.Sphere'in ekvatorunda çift sıra var, ışıkta kuşak gibi görünüyordu.
        static void Tepe(List<Vector3> v, List<int> ix, Vector3 o, float r, int tohum)
        {
            const int D = 14, S = 6; int b = v.Count;
            for (int j = 0; j <= S; j++) for (int i = 0; i <= D; i++)
            {
                float a = 2f * Mathf.PI * i / D + Mathf.PI * .5f, e = Mathf.PI * .5f * (1f - 1.35f * j / S), q = r * (1f + (j == 0 ? 0f : .22f * (CimKort.Gurultu(i * .55f, j * .8f, D * 11 / 20 + 1, 97, 40 + tohum) - .5f)));
                if (i == D) { v.Add(v[v.Count - D]); continue; }   // dikiş kapalı ve arkada
                v.Add(o + new Vector3(Mathf.Cos(a) * Mathf.Cos(e) * q, Mathf.Sin(e) * q * .9f, Mathf.Sin(a) * Mathf.Cos(e) * q));
            }
            for (int j = 0; j < S; j++) for (int i = 0; i < D; i++) { int p = b + j * (D + 1) + i; ix.Add(p); ix.Add(p + 1); ix.Add(p + D + 1); ix.Add(p + 1); ix.Add(p + D + 2); ix.Add(p + D + 1); }
        }

        // Budanmış çalı: (x, y)'den (dx, dy) yönünde `boy` m; kesiti dikdörtgene yakın, köşesi yuvarlak, yüzeyi hafif pürüzlü.
        // Kesit noktaları içeri uzaklık ve yükseklik: ön dip, ön karın, ön omuz, tepe, arka omuz.
        static readonly float[] KES_I = { .78f, .84f, .74f, .40f, .05f }, KES_Z = { 0f, .55f, 1.02f, CALI_H, 1.05f }, KES_V = { 0f, .6f, 1.1f, 1.5f, 1.9f };
        static void Cali(List<Vector3> v, List<int> ix, List<Vector2> uv, float x, float y, float dx, float dy, float nx, float ny, float boy, int tohum)
        {
            int S = KES_I.Length, kol = Mathf.CeilToInt(boy / CALI_ADIM), b = v.Count;
            for (int i = 0; i <= kol; i++) for (int j = 0; j < S; j++)
            {
                float t = boy * i / kol, puruz = CimKort.Gurultu(i * .8f, j * 1.7f, 997, 997, 30 + tohum) - .5f, ic = KES_I[j] + .14f * puruz, z = j == 0 ? 0f : KES_Z[j] + .10f * puruz;
                v.Add(Kit.W(x + dx * t + nx * ic, y + dy * t + ny * ic, z)); uv.Add(new Vector2(t / 1.1f, KES_V[j] / 1.1f));
            }
            for (int i = 0; i < kol; i++) for (int j = 0; j < S - 1; j++) { int k = b + i * S + j; ix.Add(k); ix.Add(k + 1); ix.Add(k + S + 1); ix.Add(k); ix.Add(k + S + 1); ix.Add(k + S); }
        }

        // Çiçek öbekleri: uzak çalının dibinde beş yatak; krem ve gül kurusu.
        static void Cicek(Yigin krem, Yigin gul)
        {
            var rng = new System.Random(23); float en = Court.CW + 2f * CIT_X;
            for (int b = 0; b < 5; b++) for (int i = 0; i < 16; i++)
            {
                float x = -CIT_X + en * (b + .5f) / 5f + ((float)rng.NextDouble() - .5f) * 2.4f, y = -CIT_Y + .98f + (float)rng.NextDouble() * .3f, z = .10f + (float)rng.NextDouble() * .28f, r = .055f + (float)rng.NextDouble() * .035f;
                Kutu(rng.Next(100) < 55 ? krem : gul, x - r, x + r, y - r, y + r, z, z + 2f * r);
            }
        }
    }
}
