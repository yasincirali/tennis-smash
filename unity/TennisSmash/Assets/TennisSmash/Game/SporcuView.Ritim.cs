// Vuruşun ritmi (2026-12-28, yasin: "forehand, backhand, overhead, servisler hepsinin süper gerçekçi olmasını istiyorum"). Yalnız görünüm.
// Ölçüm (klipler kare kare): raket temasa ~16 m/s ile yavaş giriyor, asıl hızına (26–28 m/s) topa vurduktan SONRA omuza dolanırken çıkıyordu; hız kareden
// kareye 7 → 18 → 7 dalgalanıyordu. Gerçekte en hızlı an temastır: üst düzey forehandde raket kafasının yatay hızı 33,1 ± 2,4 m/s ile temastan 2 ms önce
// tepe yapar (Landlinger ve ark. 2010, PMC3761808). Öbür vuruşların hedef hızları (backhand 24, slice ve uzanma 20, vole 11, smaç 34 m/s) bu değere göre
// bizim tahminimizdir. Pozlar doğru, saatleri yanlıştı: her klibin temas çevresi, raketin aldığı yola göre
// yeniden saatlenir. Klip dosyası değişmez; eğri kurulumda bir kez, gövde başına çıkarılır (karede iş yok).
using System.Collections.Generic;
using UnityEngine;

namespace TennisSmash.Game
{
    public partial class SporcuView
    {
        const float RITIM_SN = 1f / 60f, RITIM_TABAN = 6f;   // örnek adımı; TABAN: raket dururken de gövde akar (m/s karşılığı)
        const float BEKLE_YOL = 1.15f;   // m: parmağımı beklerken raketin temasa bıraktığı yol (düşüşte bekler, oradan vurur)
        // Parmak kaymaya başlayınca (vuruş tanınmadan) raket de düşüşten temasa doğru yola çıkar: savurma parmağımla başlar, tanınınca kalan yolu tamamlar.
        const float PARMAK_YOL = .6f, PARMAK_TAU = .025f; public float Parmak; float parmakW;   // Parmak: 0–1, GameRoot her kare yazar (Girdi.Canli)
        class Ritim { public float hit, t1, t2; public float[] once, sonra; public float bekle, basla; }   // once[i]: temastan i·RITIM_SN önce klip anı; sonra[i]: temastan sonra
        static readonly Dictionary<string, Ritim>[] ritimler = new Dictionary<string, Ritim>[2];
        // Temasta raket kafasının hızı (m/s) ve sönmenin bittiği poz (temastan kaç poz sonra).
        static void RitimHedef(string ad, out float v, out int son)
        {
            son = 3; v = 28f;
            if (ad.EndsWith("volley", System.StringComparison.Ordinal)) { v = 11f; son = 2; }
            else if (ad.EndsWith("slice", System.StringComparison.Ordinal)) v = 20f;
            else if (ad.EndsWith("stretch", System.StringComparison.Ordinal)) { v = 20f; son = 2; }
            else if (ad == "bh2_drive") v = 24f;
            else if (ad == "overhead") v = 34f;
            else if (ad == "fh_topspin") v = 30f;
        }
        void RitimKur()
        {
            if (ritimler[beden] != null) return; var D = ritimler[beden] = new Dictionary<string, Ritim>();
            foreach (var kv in klip)
            {
                var c = kv.Value; if (c.hitK < 0 || kv.Key.StartsWith("serve_", System.StringComparison.Ordinal)) continue;
                var st = durum[kv.Key]; float v; int son; RitimHedef(kv.Key, out v, out son); v += RITIM_TABAN;
                float t0 = c.hold * POZ_SN, th = c.hitK * POZ_SN, te = Mathf.Min((c.hitK + son) * POZ_SN, st.length); int n = Mathf.CeilToInt((te - t0) / RITIM_SN) + 1;
                var S = new float[n]; Vector3 r0 = Vector3.zero; int nh = Mathf.RoundToInt((th - t0) / RITIM_SN);
                for (int i = 0; i < n; i++) { Tekil(st, Mathf.Min(t0 + i * RITIM_SN, te)); Vector3 r = transform.InverseTransformPoint(RaketKafa); if (i > 0) S[i] = S[i - 1] + (r - r0).magnitude + RITIM_TABAN * RITIM_SN; r0 = r; }
                float l1 = S[nh], l2 = S[n - 1] - S[nh], ve = 6f + RITIM_TABAN; var R = new Ritim { hit = th, t1 = Mathf.Clamp(2f * l1 / v, .10f, .55f), t2 = Mathf.Clamp(2f * l2 / (v + ve), .10f, .45f) };
                R.once = new float[Mathf.CeilToInt(R.t1 / RITIM_SN) + 1]; R.sonra = new float[Mathf.CeilToInt(R.t2 / RITIM_SN) + 1];
                for (int i = 0; i < R.once.Length; i++) { float u = Mathf.Clamp01(1f - i * RITIM_SN / R.t1); R.once[i] = t0 + RITIM_SN * YolBul(S, 0, nh, l1 * u * u); }   // sabit ivme: hız temasa doğru artar
                for (int i = 0; i < R.sonra.Length; i++) { float u = Mathf.Clamp01(i * RITIM_SN / R.t2), k = v * R.t2 / Mathf.Max(1e-3f, l2); k = Mathf.Clamp(k, 1f, 2f); R.sonra[i] = th + RITIM_SN * (YolBul(S, nh, n - 1, l1 + l2 * (k * u + (1f - k) * u * u)) - nh); }
                R.bekle = t0 + RITIM_SN * YolBul(S, 0, nh, Mathf.Max(0f, l1 - BEKLE_YOL)); R.basla = t0 + RITIM_SN * YolBul(S, 0, nh, Mathf.Max(0f, l1 - PARMAK_YOL)); D[kv.Key] = R;
            }
            Tekil(durum["idle_ready"], 0f);
        }
        static float YolBul(float[] S, int a, int b, float y)
        {
            int i = a; while (i < b - 1 && S[i + 1] < y) i++;
            return i + Mathf.Clamp01((y - S[i]) / Mathf.Max(1e-5f, S[i + 1] - S[i]));
        }
        Ritim RitimAl(string ad) { Ritim r; var D = ritimler[beden]; return ad != null && D != null && D.TryGetValue(ad, out r) ? r : null; }
        static float Dizi(float[] a, float t) { float u = Mathf.Clamp(t / RITIM_SN, 0f, a.Length - 1f); int i = Mathf.Min((int)u, a.Length - 2); return a.Length < 2 ? a[0] : Mathf.Lerp(a[i], a[i + 1], u - i); }
        // kalan: temasa kalan süre (maç sn). Savurma başlamadıysa klip kalan < t1 olunca temasa akar.
        float RitimOnce(string ad, float kalan, float bekle) { var r = RitimAl(ad); if (r == null) return Mathf.Max(bekle, klip[ad].hitK * POZ_SN - kalan); return kalan >= r.t1 ? bekle : Mathf.Max(bekle, Dizi(r.once, kalan)); }
        float RitimSonra(string ad, float t) { var r = RitimAl(ad); if (r == null) return klip[ad].hitK * POZ_SN + t; return t <= r.t2 ? Dizi(r.sonra, t) : r.sonra[r.sonra.Length - 1] + (t - r.t2); }

        // Hamle adımı: koşuda bacaklar ve leğen ayak işi klibinden gelir; uzanma, vole ve smaçta bu yüzden leğen dik kalıyor, hamle hiç görünmüyor ve raket topa
        // 40–60 cm yetişmiyordu. Son adım artık vuruşun kendi adımıdır: temastan önce bacaklar vuruş klibine geçer, basar, vuruştan sonra koşuya döner.
        float hamleW; readonly Dictionary<AnimationState, float> hamlePay = new Dictionary<AnimationState, float>();   // durum adı okumak karede dizgi ayırır: bir kez kurulur
        static float HamlePay(string ad) { return ad.EndsWith("stretch", System.StringComparison.Ordinal) || ad.EndsWith("volley", System.StringComparison.Ordinal) || ad == "overhead" ? 1f : ad.EndsWith("slice", System.StringComparison.Ordinal) ? .6f : 0f; }
        void HamleBacak(bool hazirlik, bool vurusta, AnimationState st, Core.Athlete a, float hazT, float dt)
        {
            float w = 0f, h; if (st != null && (hazirlik || vurusta) && hamlePay.TryGetValue(st, out h)) w = h * (hazirlik ? Duz(.18f, .02f, hazT) : 1f - Duz(.12f, .32f, a.klipT));
            hamleW += (w - hamleW) * (1f - Mathf.Exp(-dt / .035f));
            w = st != null && (hazirlik || vurusta) && hamlePay.ContainsKey(st) ? hazirlik ? Duz(.4f, .25f, hazT) : 1f - Duz(.2f, .4f, a.klipT) : 0f; tabanW += (w - tabanW) * (1f - Mathf.Exp(-dt / .035f));
        }

        // Omuz dönüşü: vuruş klibinde leğen de döner (forehandde yan durulur). Koşarken leğen ayak işinden geldiği için bu pay kayboluyor, gövde fileye dönük
        // kalıp yalnız kol geri gidiyordu. Kaybolan leğen dönüşü bele eklenir: bacaklar koşar, omuzlar yan döner (gerçekteki gibi, omuz–kalça ayrımı).
        const float OMUZ_MAX = 50f, YAW_SN = .05f; readonly Dictionary<AnimationState, float[]> legenYaw = new Dictionary<AnimationState, float[]>(); static readonly Dictionary<string, float[]>[] yawlar = new Dictionary<string, float[]>[2]; Transform bel; float omuzD;
        float LegenYaw() { Vector3 y = Duzlem(transform.InverseTransformPoint(kilitR.uyluk.position) - transform.InverseTransformPoint(kilitL.uyluk.position)); return Mathf.Atan2(-y.z, y.x) * Mathf.Rad2Deg; }
        void OmuzKur()
        {
            kilitL = Kilit("_l"); kilitR = Kilit("_r"); bel = Bul("spine_01"); if (kilitL.uyluk == null || kilitR.uyluk == null) { bel = null; return; }
            Tekil(durum["idle_ready"], 0f); 
            if (yawlar[beden] == null) yawlar[beden] = new Dictionary<string, float[]>(); var D = yawlar[beden];   // gövde başına bir kez örneklenir
            foreach (var kv in klip)
            {
                if (kv.Value.hitK < 0 || kv.Key.StartsWith("serve_", System.StringComparison.Ordinal)) continue; var st = durum[kv.Key]; float[] y; hamlePay[st] = HamlePay(kv.Key);
                if (D.TryGetValue(kv.Key, out y)) { legenYaw[st] = y; continue; } y = new float[Mathf.CeilToInt(st.length / YAW_SN) + 1];
                for (int i = 0; i < y.Length; i++) { Tekil(st, Mathf.Min(i * YAW_SN, st.length)); y[i] = LegenYaw(); if (i > 0) y[i] = y[i - 1] + Mathf.DeltaAngle(y[i - 1], y[i]); }
                legenYaw[st] = D[kv.Key] = y;
            }
            Tekil(durum["idle_ready"], 0f);
        }
        void OmuzDon(AnimationState st, float t, float dt)
        {
            if (bel == null) return; float h = 0f; float[] y;
            if (st != null && legenYaw.TryGetValue(st, out y)) { float u = Mathf.Clamp(t / YAW_SN, 0f, y.Length - 1.001f); int i = (int)u; h = Mathf.Clamp(Mathf.DeltaAngle(LegenYaw(), Mathf.Lerp(y[i], y[i + 1], u - i)), -OMUZ_MAX, OMUZ_MAX) * ayakW * (1f - hamleW); }
            omuzD += (h - omuzD) * (1f - Mathf.Exp(-dt / .03f)); if (Mathf.Abs(omuzD) > .2f) bel.rotation = Quaternion.AngleAxis(omuzD, transform.up) * bel.rotation;
        }

        // Core dışarı gidecek topa plan yapmaz (gelen.gecerli değil), ama parmağım yine vurabilir: oyuncu dimdik beklerken raket son anda yetişemiyordu. Top bana
        // doğru uçuyorsa hangi yandan ve ne yükseklikte geçeceği hızından bulunur, oyuncu voleye ya da vuruşa hazırlanır; bırakırsam hazır duruşa döner.
        const float BOS_SN = .5f, BOS_YAN = 1.9f;
        bool BosTop(Core.Match M, Core.Athlete a, out string ad, out Vector3 temas, out float kalan)
        {
            ad = null; temas = Vector3.zero; kalan = 0f; var b = M.b;
            if (taraf != 0 || M.faz != Core.Faz.Ralli || !M.topCanli || M.sonVuran != 1 || a.savur || M.gelen.gecerli && M.gelenTaraf == 0 || b.vy < 3f) return false;
            float on = a.y - Core.Match.SERVIS_ON - b.y; kalan = on / b.vy; if (kalan < 0f || kalan > BOS_SN) return false;
            float x = b.x + b.vx * kalan, z = b.z + b.vz * kalan - 4.905f * kalan * kalan, yan = x - a.x; if (Mathf.Abs(yan) > BOS_YAN || z < .3f || z > 2.7f) return false;
            bool bh = yan < .15f, hava = M.sekme == 0; ad = z > (hava ? Core.VurusTablo.SMAC_Z : Core.VurusTablo.SMAC_Z_SEKME) ? "overhead" : hava ? (bh ? "bh_volley" : "fh_volley") : bh ? "bh2_drive" : "fh_open";
            temas = Kit.W(x, a.y - Core.Match.SERVIS_ON, z); uzanir = false; return durum.ContainsKey(ad);
        }

        // ---------- Doğru hazırlık ----------
        // Eskiden hazırlık hep düz forehand, iki elli backhand ya da voleydi; uzanma ve smaç ancak vuruş anında seçiliyor, gövde koşu duruşundan yere yakın
        // hamleye 0,05 sn'de atlıyor (8–13 m/s), smaçta raket önde bekliyordu. Uzanılacağı ve topun baş üstünde olacağı Core'un planından önceden bellidir.
        bool uzanir; float hazirPlanT;
        string HazirKlip(Core.Match M, Core.Athlete a)
        {
            var g = M.gelen; if (g.z > (g.vole ? Core.VurusTablo.SMAC_Z : Core.VurusTablo.SMAC_Z_SEKME) && durum.ContainsKey("overhead")) return "overhead";
            if (g.vole) return g.bh ? "bh_volley" : "fh_volley";
            if (hazirPlanT != g.t) { hazirPlanT = g.t; uzanir = false; }
            if (a.prepT > .2f) uzanir = M.TahminKalite(taraf) < (uzanir ? .58f : .5f);   // son 0,2 sn'de karar değişmez
            string ad = uzanir ? (g.bh ? "bh_stretch" : "fh_stretch") : g.bh ? "bh2_drive" : "fh_open"; return durum.ContainsKey(ad) ? ad : g.bh ? "bh2_drive" : "fh_open";
        }
    }
}
