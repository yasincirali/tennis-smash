// Nefes göstergesi (2026-12-24, kural Core/Nefes.cs). yasin: "Gösterge olmalı ama animasyonları adımlama ve vuruşları etkilememeli",
// "Başka yer yok mu, skor tablosu ... dışı bir yerde olacak", "Daha optimal bir çözüm bul". Oyuncunun yanında, onunla giden kısa çubuk:
// gözün zaten baktığı yer. Yalnız ekran katmanı: iskelete, kliplere, ayak işine dokunmaz, yalnız kemik yerini okur.
//  • Yer: ekranda ayağın BOSLUK pt altı. Başın üstü de denendi (ekran turu r269, 1320 anlık ölçüm, iki kamera × üç telefon): orada çubuk
//    benim raketimle anların %72'sinde, rakipte skor tablosuyla %44'ünde buluşuyordu; ayağın altında ayak, gövde ve raket %0.
//  • Öteki göstergelerle buluşmaz: rakipteki çubuk skor tablosunun ve hapların altına iner; yine de yer yoksa söner. Alt kutu (Güç)
//    oyuncunun önüne gelince karşı köşeye geçer (Hud.GucKac). Ayağın altında ekran bitiyorsa (375 pt telefon, dip çizginin gerisi) çubuk
//    ayağın yanına, ekranın ortasına doğru kayar.
//  • Yalnız gerektiğinde: nefes GOSTER'in altına inince belirir (etkinin başladığı yer), GIZLE'yi geçince söner. Kısa ralli temiz kalır.
//  • İki oyuncuda aynı çubuk. Koyu zemin üstünde renk: çim, toprak, sert kortta aynı okunur; uzunluk da renk de azalmayı söyler.
//  • Ayak basıp kalkarken titremez: yer oyuncunun köküne bağlıdır, ayağın payı yumuşatılır (açılırken hızlı, kapanırken yavaş).
using TennisSmash.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public class NefesGosterge
    {
        public static bool Hemen;   // Hemen: yalnız ekran turu (belirme süresi yok)
        public const float GOSTER = .62f, GIZLE = .74f, BOSLUK = 7f, BOY = 9f, SURE = .25f, KISI_EN = 52f; static readonly float[] EN = { 52f, 42f };
        static readonly Color DINC = Kit.Hex("#D9F03A"), ORTA = Kit.Hex("#FFD84A"), BITIK = Kit.Hex("#FF6A3C"), KAP = new Color(.04f, .06f, .09f, .82f), KENAR = new Color(1f, 1f, 1f, .6f);   // kenar: nefes bitince de boş bir çubuk olarak okunur

        class Yan { public VisualElement kap, dolu; public Transform model, bas; public readonly Transform[] ayak = new Transform[4]; public float payA, payB, it, yan, a; public bool ac, hazir; public int n = -1; public Rect alt; }
        readonly Yan[] y = { new Yan(), new Yan() };
        public Rect Alan(int t) { return y[t].alt; }   // panel pikseli; ekran turu ölçer
        public bool Acik(int t) { return y[t].a > .05f; }

        void Kur(int t, VisualElement kok)
        {
            var s = y[t]; var k = new VisualElement(); k.pickingMode = PickingMode.Ignore; k.style.position = Position.Absolute; k.style.left = 0f; k.style.top = 0f; k.style.backgroundColor = KAP;
            float p = Hud.Pt(1.25f), b = Hud.Pt(BOY); k.style.width = Hud.Pt(EN[t]); k.style.height = b; k.style.borderLeftWidth = k.style.borderRightWidth = k.style.borderTopWidth = k.style.borderBottomWidth = Hud.Pt(.75f); k.style.borderLeftColor = k.style.borderRightColor = k.style.borderTopColor = k.style.borderBottomColor = KENAR; k.style.paddingLeft = k.style.paddingRight = k.style.paddingTop = k.style.paddingBottom = p; Kose(k, b * .5f);
            var d = new VisualElement(); d.pickingMode = PickingMode.Ignore; d.style.height = Length.Percent(100); Kose(d, b * .5f - p - Hud.Pt(.75f)); k.Add(d); k.style.display = DisplayStyle.None; kok.Insert(0, k); s.kap = k; s.dolu = d; s.n = -1; s.a = 0f;
        }
        static void Kose(VisualElement e, float r) { e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = r; }
        static void Kemik(Yan s, Transform m)
        {
            s.model = m; s.bas = null; for (int i = 0; i < 4; i++) s.ayak[i] = null; s.hazir = false; if (m == null) return;
            foreach (var t in m.GetComponentsInChildren<Transform>(true)) switch (t.name) { case "head": s.bas = t; break; case "foot_l": s.ayak[0] = t; break; case "foot_r": s.ayak[1] = t; break; case "ball_l": s.ayak[2] = t; break; case "ball_r": s.ayak[3] = t; break; }
        }

        // Kamera bu karede yerine oturduktan sonra çağrılır. gizle: menü, yakın çekim.
        public void Sync(Match M, Hud hud, Camera cam, SporcuView ben, SporcuView rakip, bool gizle, float dt)
        {
            var kok = hud.Kok; if (kok == null || cam == null) return;
            for (int t = 0; t < 2; t++)
            {
                var s = y[t]; var sv = t == 0 ? ben : rakip; if (s.kap == null || s.kap.parent != kok) Kur(t, kok);
                float n = M.Nefes(t); bool oyun = !gizle && !M.Antrenman && sv != null && (M.faz == Faz.Ralli || M.faz == Faz.Ara && !M.skor.MacBitti); s.ac = oyun && (s.ac ? n < GIZLE : n < GOSTER);
                if (sv == null || sv.Model == null) { s.kap.style.display = DisplayStyle.None; continue; } if (s.model != sv.Model) Kemik(s, sv.Model); if (s.bas == null || s.ayak[0] == null) continue;
                // y yukarı ekran pikseli. Ayak: ayakkabının ucu ve tabanı için kemikten zemine ve kameraya 10 cm pay.
                Vector3 ku = sv.transform.position; ku.y = 0f; Vector3 kok3 = cam.WorldToScreenPoint(ku), one = cam.transform.forward; one.y = 0f; one = -one.normalized * .1f; float az = kok3.y;
                for (int i = 0; i < 4; i++) if (s.ayak[i] != null) { var p = s.ayak[i].position + one; p.y = Mathf.Max(0f, p.y - .09f); az = Mathf.Min(az, cam.WorldToScreenPoint(p).y); }
                float ust = cam.WorldToScreenPoint(s.bas.position + Vector3.up * .26f).y, pa = kok3.y - az, pb = ust - kok3.y;
                if (!s.hazir || Hemen) { s.payA = pa; s.payB = pb; s.hazir = true; } else { s.payA += (pa - s.payA) * (1f - Mathf.Exp(-(pa > s.payA ? 30f : 3f) * dt)); s.payB += (pb - s.payB) * (1f - Mathf.Exp(-(pb > s.payB ? 30f : 3f) * dt)); }
                float w = Hud.Pt(EN[t]), h = Hud.Pt(BOY), bos = Hud.Pt(BOSLUK), H = Screen.height, x = kok3.x - w * .5f;
                s.alt = new Rect(x, H - (kok3.y - s.payA) + bos, w, h);
                if (t == 1) { float rh = s.payA + s.payB, rw = rh * .45f; hud.sonRakip = !gizle && kok3.z > 0f ? new Rect(kok3.x - rw * .5f, H - (kok3.y + s.payB), rw, rh) : Rect.zero; }
                float it = t == 1 ? hud.UsttenIt(s.alt) : 0f; s.it = Hemen ? it : s.it + (it - s.it) * (1f - Mathf.Exp(-14f * dt)); if (s.it > .5f) s.alt.y += s.it;
                if (t == 0)
                {
                    float kw = Hud.Pt(KISI_EN), ky = H - (kok3.y + s.payB), son = H - Hud.Pt(3f), yh = s.alt.yMax > son ? 1f : 0f; s.yan = Hemen ? yh : Mathf.MoveTowards(s.yan, yh, dt / .12f);
                    s.alt.y = Mathf.Min(s.alt.y, son - h); s.alt.x += s.yan * (kok3.x < Screen.width * .5f ? 1f : -1f) * (kw + w) * .5f;
                    float x0 = Mathf.Min(kok3.x - kw * .5f, s.ac ? s.alt.x : 9999f), x1 = Mathf.Max(kok3.x + kw * .5f, s.ac ? s.alt.xMax : -9999f); hud.GucKac(new Rect(x0, ky, x1 - x0, s.alt.yMax - ky), !gizle && kok3.z > 0f, Hemen ? 1f : dt);
                }
                bool sig = s.alt.yMax < H - Hud.Pt(2f) && s.alt.x > 0f && s.alt.xMax < Screen.width && !hud.Orter(s.alt);
                s.a = Mathf.MoveTowards(s.a, s.ac && sig ? 1f : 0f, Hemen ? 1f : dt / SURE); if (gizle) s.a = 0f;
                bool ciz = s.a > .01f && kok3.z > 0f; s.kap.style.display = ciz ? DisplayStyle.Flex : DisplayStyle.None; if (!ciz) continue;
                var r = s.alt; var g = Hud.Guvenli; s.kap.style.translate = new Translate(r.x - g.xMin, r.y - (H - g.yMax)); s.kap.style.opacity = s.a;
                int k = Mathf.RoundToInt(n * 50f); if (k == s.n) continue; s.n = k; float v = k / 50f, e = Match.NEFES_ESIK;
                s.dolu.style.width = Length.Percent(Mathf.Max(6f, k * 2f)); s.dolu.style.backgroundColor = v >= e ? Color.Lerp(ORTA, DINC, (v - e) / (1f - e)) : Color.Lerp(BITIK, ORTA, v / e);
            }
        }
    }
}
