// Nefes göstergesi (2026-12-24, kural Core/Nefes.cs). yasin: "Gösterge olmalı ama animasyonları adımlama ve vuruşları etkilememeli",
// "Başka yer yok mu, skor tablosu ... dışı bir yerde olacak", "Daha optimal bir çözüm bul". Oyuncunun yanında, onunla giden kısa çubuk:
// gözün zaten baktığı yer. Yalnız ekran katmanı: iskelete, kliplere, ayak işine dokunmaz, yalnız kemik yerini okur.
//  • Yer: Ayak = ekranda ayağın BOSLUK pt altı; Bas = başın BOSLUK pt üstü (servis, smaç ve el başın üstündeyken söner).
//  • Yalnız gerektiğinde: nefes GOSTER'in altına inince belirir (etkinin başladığı yer), GIZLE'yi geçince söner. Kısa ralli temiz kalır.
//  • İki oyuncuda aynı çubuk. Koyu zemin üstünde renk: çim, toprak, sert kortta aynı okunur; uzunluk da renk de azalmayı söyler.
//  • Ayak basıp kalkarken titremez: yer oyuncunun köküne bağlıdır, ayağın payı yumuşatılır (açılırken hızlı, kapanırken yavaş).
using TennisSmash.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public enum NefesYer { Ayak, Bas }

    public class NefesGosterge
    {
        public static NefesYer Yer = NefesYer.Ayak; public static bool Hemen;   // Hemen: yalnız ekran turu (belirme süresi yok)
        public const float GOSTER = .62f, GIZLE = .74f, BOSLUK = 7f, BOY = 8f, SURE = .25f; static readonly float[] EN = { 48f, 40f };
        static readonly Color DINC = Kit.Hex("#D9F03A"), ORTA = Kit.Hex("#FFD84A"), BITIK = Kit.Hex("#FF6A3C"), KAP = new Color(.04f, .06f, .09f, .82f);

        class Yan { public VisualElement kap, dolu; public Transform model, bas, elR; public readonly Transform[] ayak = new Transform[4]; public float payA, payB, a; public bool ac, hazir; public int n = -1; public Rect alt, ust; }
        readonly Yan[] y = { new Yan(), new Yan() };
        public Rect Alan(int t, NefesYer yer) { return yer == NefesYer.Ayak ? y[t].alt : y[t].ust; }   // panel pikseli; ekran turu ölçer
        public bool Acik(int t) { return y[t].a > .05f; }

        void Kur(int t, VisualElement kok)
        {
            var s = y[t]; var k = new VisualElement(); k.pickingMode = PickingMode.Ignore; k.style.position = Position.Absolute; k.style.left = 0f; k.style.top = 0f; k.style.backgroundColor = KAP;
            float p = Hud.Pt(1.5f), b = Hud.Pt(BOY); k.style.width = Hud.Pt(EN[t]); k.style.height = b; k.style.paddingLeft = k.style.paddingRight = k.style.paddingTop = k.style.paddingBottom = p; Kose(k, b * .5f);
            var d = new VisualElement(); d.pickingMode = PickingMode.Ignore; d.style.height = Length.Percent(100); Kose(d, b * .5f - p); k.Add(d); k.style.display = DisplayStyle.None; kok.Insert(0, k); s.kap = k; s.dolu = d; s.n = -1; s.a = 0f;
        }
        static void Kose(VisualElement e, float r) { e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = r; }
        static void Kemik(Yan s, Transform m)
        {
            s.model = m; s.bas = s.elR = null; for (int i = 0; i < 4; i++) s.ayak[i] = null; s.hazir = false; if (m == null) return;
            foreach (var t in m.GetComponentsInChildren<Transform>(true)) switch (t.name) { case "head": s.bas = t; break; case "hand_r": s.elR = t; break; case "foot_l": s.ayak[0] = t; break; case "foot_r": s.ayak[1] = t; break; case "ball_l": s.ayak[2] = t; break; case "ball_r": s.ayak[3] = t; break; }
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
                s.alt = new Rect(x, H - (kok3.y - s.payA) + bos, w, h); s.ust = new Rect(x, H - (kok3.y + s.payB) - bos - h, w, h);
                bool elUst = Yer == NefesYer.Bas && (M.servis && M.Servisci == t && M.ralli <= 1 || s.elR != null && s.elR.position.y > s.bas.position.y);
                s.a = Mathf.MoveTowards(s.a, s.ac && !elUst ? 1f : 0f, Hemen ? 1f : dt / SURE); if (gizle) s.a = 0f;
                bool ciz = s.a > .01f && kok3.z > 0f; s.kap.style.display = ciz ? DisplayStyle.Flex : DisplayStyle.None; if (!ciz) continue;
                var r = Alan(t, Yer); var g = Hud.Guvenli; s.kap.style.translate = new Translate(r.x - g.xMin, r.y - (H - g.yMax)); s.kap.style.opacity = s.a;
                int k = Mathf.RoundToInt(n * 50f); if (k == s.n) continue; s.n = k; float v = k / 50f, e = Match.NEFES_ESIK;
                s.dolu.style.width = Length.Percent(Mathf.Max(6f, k * 2f)); s.dolu.style.backgroundColor = v >= e ? Color.Lerp(ORTA, DINC, (v - e) / (1f - e)) : Color.Lerp(BITIK, ORTA, v / e);
            }
        }
    }
}
