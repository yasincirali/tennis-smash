// Çim turnuva kortunun çevresi (2026-12-23, Game/CimKort.cs): çitin önünde budanmış çalı, dibinde çiçek öbekleri, uzak tribünün
// arkasında ağaç tepeleri. Hepsi oyun payının (CourtView.ARKA / YAN) dışında. Çiçekler var olan krem ve gül yığınlarına yazılır (ek çizim
// çağrısı yok), çalı ve ağaç tepeleri birer mesh. Çiçek rengi top sarısından uzak seçildi: arka çizginin gerisinde top aransın istemiyoruz.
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
            Kit.MeshObj("cali", root, Kit.FromLists("cali", v, ix, uv), m, true);

            // Ağaç tepeleri: tek mesh, gölge düşürmez (korta uzak; gölge geçişine girmesin).
            v.Clear(); ix.Clear(); var kure = Kit.Sphere(10, 8); var kv = kure.vertices; var kt = kure.triangles; Object.Destroy(kure); int k = 0;
            for (float x = -16f; x < CW + 16f; x += 2.9f, k++)
            {
                float r = 2.3f + (k * 37 % 5) * .28f, z = 7.4f + (k * 53 % 7) * .22f, y = -CIT_Y - 11.5f - (k % 2) * 1.4f; int b = v.Count; var o = Kit.W(x, y, z);
                foreach (var p in kv) v.Add(o + new Vector3(p.x * 2f * r, p.y * 1.7f * r, p.z * 2f * r));
                foreach (int t in kt) ix.Add(b + t);
            }
            Kit.MeshObj("agac_tepe", root, Kit.FromLists("agac_tepe", v, ix), Kit.Lit(Kit.Hex("#2c5a30"), 0f));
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
