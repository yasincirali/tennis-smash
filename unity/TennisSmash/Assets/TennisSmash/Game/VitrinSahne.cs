// Dükkan ve Oyuncum sahnesi (2026-12-26, yasin: "skin kısmı daha göze hitap eder olmalı ... diğer oyunları düşün best practiceleri
// uygula"). Eskiden oyuncu çim kulüp kortunda, köşede küçük ve arkadan ışıklı duruyordu (r274: Dükkan'da ~110 pt boy). Şimdi kendi
// sahnesinde: kaide, arkasında takımın renginde ışık, önden ana ışık ve arkadan kenar ışığı. Sahne açıkken kort çizilmez (iş azalır).
// Sınıf ışıkla da okunur: Klasik düz ışık, Nadir ışık + hafif huzme, Efsane belirgin huzme. Hareket Azalt'ta huzme dönmez.
// Oyuncu, raket ve parçalar maçtakiyle aynı ağ ve malzemedir; burada yalnız ışık ve zemin değişir.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TennisSmash.Game
{
    public class VitrinSahne : MonoBehaviour
    {
        const float KAIDE_ALT = -.24f; const float PARLA_SN = .9f;
        Material isik, huzme, halka, zemin; Transform fon, fonHuzme; Light kenar, dolgu; Color renk = Color.white, hedef = Color.white; float huz, huzHedef, parla, aci;

        public static VitrinSahne Kur(Transform ust)
        {
            var g = new GameObject("vitrin_sahne"); g.transform.SetParent(ust, false); var s = g.AddComponent<VitrinSahne>(); s.Yap(); g.SetActive(false); return s;
        }
        void Yap()
        {
            var tas = Kit.Lit(Kit.Hex("#15191F"), .22f); var kaide = Kit.MeshObj("kaide", transform, Torna(new[] { new Vector2(0f, 0f), new Vector2(.70f, 0f), new Vector2(.735f, -.03f), new Vector2(.735f, -.12f), new Vector2(.93f, -.12f), new Vector2(.96f, -.145f), new Vector2(.96f, KAIDE_ALT) }, 56), tas, true);
            kaide.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            halka = Kit.Additive(Color.white, Kit.RingTex(512, .026f)); var h = Kit.MeshObj("halka", kaide.transform, Kit.FlatQuad(), halka); h.transform.localPosition = Vector3.up * .004f; h.transform.localScale = Vector3.one * 1.36f;
            var h2 = Kit.MeshObj("halka_alt", kaide.transform, Kit.FlatQuad(), halka); h2.transform.localPosition = Vector3.up * -.115f; h2.transform.localScale = Vector3.one * 1.90f;
            zemin = Kit.Clear(Color.white, Kit.RadialTex(128)); var z = Kit.MeshObj("zemin", transform, Kit.FlatQuad(), zemin); z.transform.localPosition = Vector3.up * KAIDE_ALT; z.transform.localScale = Vector3.one * 7f;
            isik = Kit.Clear(Color.white, Kit.RadialTex(128)); fon = Kit.MeshObj("fon", transform, Dik(), isik).transform;
            huzme = Kit.Additive(Color.clear, HuzmeTex()); fonHuzme = Kit.MeshObj("huzme", transform, Dik(), huzme).transform;
            isik.renderQueue = 2900; huzme.renderQueue = 2901; zemin.renderQueue = 2902;   // saydamların en arkası: raket teli ve saç bunların önünde
            kenar = Isik("kenar", 1.25f, LightRenderMode.ForcePixel); dolgu = Isik("dolgu", .35f, LightRenderMode.ForceVertex);
        }
        Light Isik(string ad, float s, LightRenderMode m) { var g = new GameObject("vitrin_" + ad); g.transform.SetParent(transform, false); var l = g.AddComponent<Light>(); l.type = LightType.Directional; l.shadows = LightShadows.None; l.intensity = s; l.renderMode = m; return l; }
        static Mesh Dik() { return Kit.FromLists("dik", new List<Vector3> { new Vector3(-.5f, -.5f, 0), new Vector3(-.5f, .5f, 0), new Vector3(.5f, .5f, 0), new Vector3(.5f, -.5f, 0) }, new List<int> { 0, 1, 2, 0, 2, 3 }, new List<Vector2> { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) }); }
        // Torna: profil (yarıçap, yükseklik) y ekseninde döner; her dilim kendi normaliyle (kenarlar keskin).
        static Mesh Torna(Vector2[] p, int seg)
        {
            var v = new List<Vector3>(); var ix = new List<int>();
            for (int k = 0; k + 1 < p.Length; k++) for (int s = 0; s <= seg; s++)
            {
                float b = 2f * Mathf.PI * s / seg, c = Mathf.Cos(b), d = Mathf.Sin(b); int n = v.Count; v.Add(new Vector3(p[k].x * c, p[k].y, p[k].x * d)); v.Add(new Vector3(p[k + 1].x * c, p[k + 1].y, p[k + 1].x * d));
                if (s < seg) { ix.Add(n); ix.Add(n + 2); ix.Add(n + 1); ix.Add(n + 1); ix.Add(n + 2); ix.Add(n + 3); }
            }
            return Kit.FromLists("kaide", v, ix);
        }
        // Işık huzmesi: ortadan dışa on iki yumuşak ışın (kenara doğru söner). Bir kez üretilir.
        static Texture2D HuzmeTex()
        {
            const int N = 256; var t = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp }; var px = new Color32[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float dx = (x - 127.5f) / 127.5f, dy = (y - 127.5f) / 127.5f, d = Mathf.Sqrt(dx * dx + dy * dy), a = Mathf.Atan2(dy, dx), k = Mathf.Pow(.5f + .5f * Mathf.Cos(a * 12f), 3f) * (.65f + .35f * Mathf.Cos(a * 5f + 1f));
                byte b = (byte)(255f * Mathf.Clamp01(k * Mathf.SmoothStep(0f, 1f, d / .22f) * Mathf.Clamp01(1f - d) * 1.3f)); px[y * N + x] = new Color32(b, b, b, 255);
            }
            t.SetPixels32(px); t.Apply(true, true); return t;
        }

        // Takımın (ya da sınıfın) rengi ve huzme payı; yumuşak geçer.
        public void Renk(Color c, float h, bool hemen) { hedef = c; huzHedef = h; if (hemen) { renk = c; huz = h; } }
        public void Parla() { parla = 1f; }   // alınca bir kez ışık dalgası

        // Sahne ışığı: ana ışık kameranın sol üstünden (kumaş baskısı düz ve okunur), kenar ışığı arkadan.
        public void Isikla(Light gunes, Camera cam)
        {
            gunes.color = new Color(1f, .97f, .92f); gunes.intensity = 1.02f; gunes.shadowStrength = .55f; gunes.transform.rotation = Quaternion.LookRotation(new Vector3(-.42f, -.62f, -.78f));
            RenderSettings.ambientLight = new Color(.40f, .41f, .44f); kenar.transform.rotation = Quaternion.LookRotation(new Vector3(.62f, -.40f, .72f)); dolgu.transform.rotation = Quaternion.LookRotation(new Vector3(.7f, -.1f, -.7f));
        }

        // Her menü karesinde kameradan sonra: fon kameraya döner ve oyuncunun arkasında durur.
        public void Yerles(Camera cam, Vector3 oyuncu, float dt)
        {
            float u = 1f - Mathf.Exp(-6f * dt); renk = Color.Lerp(renk, hedef, u); huz = Mathf.Lerp(huz, huzHedef, u); parla = Mathf.Max(0f, parla - dt / PARLA_SN); if (!Kamera.HareketAzalt) aci += dt * 3.5f; float p = parla * parla;
            transform.position = oyuncu; var t = cam.transform; float uz = Vector3.Dot(oyuncu - t.position, t.forward), arka = 2.6f, boy = 1.6f + .4f * p; Vector3 yon = (oyuncu + Vector3.up * .85f - t.position).normalized, m = t.position + yon * (uz + arka);
            fon.SetPositionAndRotation(m, t.rotation); fon.localScale = Vector3.one * 4.6f * boy * .75f; fonHuzme.SetPositionAndRotation(m, t.rotation * Quaternion.Euler(0f, 0f, aci)); fonHuzme.localScale = Vector3.one * 6.4f;
            float gri = renk.grayscale; var ac = Color.Lerp(renk, Color.white, Mathf.Clamp01(.30f - gri * .2f)); isik.color = new Color(ac.r, ac.g, ac.b, .62f + .3f * p);
            huzme.SetColor(TINT, new Color(ac.r, ac.g, ac.b, 1f) * (.30f * huz + .35f * p)); halka.SetColor(TINT, new Color(ac.r, ac.g, ac.b, 1f) * (1.0f + .8f * p)); zemin.color = new Color(ac.r * .5f, ac.g * .5f, ac.b * .5f, .55f);
            kenar.color = Color.Lerp(ac, Color.white, .45f); dolgu.color = Color.Lerp(ac, Color.white, .6f); cam.backgroundColor = Color.Lerp(new Color(.035f, .055f, .055f), renk, .10f);
        }
        static readonly int TINT = Shader.PropertyToID("_TintColor");
    }
}
