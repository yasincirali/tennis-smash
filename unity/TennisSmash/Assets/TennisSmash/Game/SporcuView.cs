// Rig'li sporcu görünümü (2026-12-08, yasin: "neden kutularla geliştirdik, free modellerden bir oyuncu modeli bulalım" → adaylardan
// "A ile ilerleyelim"). Model A · Atlet: Mesh2Motion mankeni (CC0) + UE adlı iskelet, Birdie'nin karakter hattından FBX
// (Resources/karakter/atlet.fbx, klip aralıkları atlet_clips.json; üretim tool/karakter/README.md).
// KLİPLER TENİSE ÖZGÜ (2026-12-09, yasin: "animasyonlar o sporun doğasına uygun olmalı"): FBX artık tool/karakter/tenis_pozlar.py
// kliplerini taşır ve adlar Core/Match.cs'in yazdığı adlardır (fh_open, fh_topspin, bh2_drive iki elli, bh1_slice, fh/bh_volley,
// overhead, serve_flat, serve_setup, ready_return…). Henüz çizilmemiş ad (serve_kick, karşılama bloğu) Yedek() ile en yakın klibe düşer.
// Zamanlama Core'dan (prosedürel yay ile aynı sözleşme, PlayerView notu): temas klibin hitK karesidir; hazırlıkta klip zamanı
// = temas − prepT (geri çekiş pozunda bekler), temastan sonra temas + klipT. Böylece raket topa tam temas karesinde değer.
// Legacy Animation elle örneklenir (Sample): ağır çekimde Core saati yavaşlayınca klip de yavaşlar, Time.timeScale'e dokunulmaz.
// Klip değişiminde 0,12 sn karışım (iki durum ağırlıkla): poz sıçramaz. Karede ayırma yok (durumlar kurulumda önbelleğe alınır).
// Ölçü ve yön çalışma anında iskeletten çıkarılır (boy = baş–ayak, ileri = topuk→parmak): FBX birimi/ekseni ne gelirse gelsin
// sporcu 1,85 m ve fileye dönük durur. Raket HEP sağ elde: badminton raketi gizlenir, ekseninden tenis raketi kurulur.
using System.Collections.Generic;
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public class SporcuView : MonoBehaviour
    {
        [System.Serializable] class Klip { public string name; public int first, last; public bool loop; public int poses, hitK, hold; }
        [System.Serializable] class Meta { public int fps; public float scale; public Klip[] clips; }

        const float BOY = 1.85f, POZ_SN = .1f, KARISIM = .12f, GERI_BASLA = .9f, BITIR = .55f;
        static Meta meta;

        int taraf; float yaw0; Animation anim; Transform model;
        readonly Dictionary<string, AnimationState> durum = new Dictionary<string, AnimationState>(); readonly Dictionary<string, Klip> klip = new Dictionary<string, Klip>();
        AnimationState simdi, onceki; float tSimdi, tOnceki, karisim, faz, hop; Vector3 egim;

        public static bool Var() { return Resources.Load<GameObject>("karakter/atlet") != null; }

        public static SporcuView Build(GameObject g, int taraf, Color forma, Color sort, Color vurgu)
        {
            var kaynak = Resources.Load<GameObject>("karakter/atlet"); if (kaynak == null) return null;
            if (meta == null) { var ta = Resources.Load<TextAsset>("karakter/atlet_clips"); if (ta != null) meta = JsonUtility.FromJson<Meta>(ta.text); }
            if (meta == null || meta.clips == null) { Debug.LogWarning("Tennis Smash: atlet_clips.json yok; kutu sporcuya dönülüyor"); return null; }
            var sv = g.AddComponent<SporcuView>(); sv.taraf = taraf; sv.yaw0 = taraf == 0 ? 0f : 180f;
            var m = Instantiate(kaynak); m.name = "atlet"; sv.model = m.transform; sv.model.SetParent(g.transform, false);
            sv.anim = m.GetComponent<Animation>(); if (sv.anim == null) sv.anim = m.GetComponentInChildren<Animation>();
            if (sv.anim == null) { Debug.LogWarning("Tennis Smash: atlet.fbx Animation taşımıyor (Editor/KarakterImport çalışmadı mı?)"); Destroy(m); Destroy(sv); return null; }
            sv.anim.playAutomatically = false; sv.anim.Stop(); sv.anim.cullingType = AnimationCullingType.AlwaysAnimate;
            foreach (var c in meta.clips) { var st = sv.anim[c.name]; if (st == null) continue; st.enabled = false; st.weight = 0f; st.wrapMode = c.loop ? WrapMode.Loop : WrapMode.ClampForever; sv.durum[c.name] = st; sv.klip[c.name] = c; }
            if (!sv.durum.ContainsKey("idle_ready")) { Debug.LogWarning("Tennis Smash: atlet.fbx klipleri bölünmemiş (idle yok)"); Destroy(m); Destroy(sv); return null; }
            sv.Ornekle(sv.durum["idle_ready"], 0f, null, 0f, 0f);
            sv.Olc(); sv.Boya(forma, sort, vurgu); sv.RaketKur();
            sv.simdi = sv.durum["idle_ready"];
            return sv;
        }

        Transform Bul(string ad)
        {
            foreach (var t in model.GetComponentsInChildren<Transform>(true)) if (t.name == ad) return t;
            foreach (var t in model.GetComponentsInChildren<Transform>(true)) if (t.name.EndsWith(ad, System.StringComparison.OrdinalIgnoreCase)) return t;
            return null;
        }

        // Boy ve yön iskeletten: baş kemiği kafatası tabanındadır (boyun ~%90'ı), ball kemiği taban hizasında.
        void Olc()
        {
            Transform bas = Bul("head"), bl = Bul("ball_l"), br = Bul("ball_r"), fl = Bul("foot_l"), fr = Bul("foot_r");
            if (bas == null || bl == null || fl == null) { Debug.LogWarning("Tennis Smash: atlet iskeletinde head/ball_l/foot_l yok; ölçek 1"); return; }
            Vector3 ileri = bl.position - fl.position; if (br != null && fr != null) ileri += br.position - fr.position; ileri.y = 0f;
            if (ileri.sqrMagnitude > 1e-8f) model.localRotation = Quaternion.Inverse(Quaternion.LookRotation(ileri.normalized, Vector3.up)) * model.localRotation;
            float h = (bas.position.y - bl.position.y) / .90f; if (h > 1e-4f) model.localScale *= BOY / h;
            model.localPosition += new Vector3(0f, -(bl.position.y - transform.position.y) + .02f, 0f);
            Debug.Log("Tennis Smash: atlet ölçü h=" + h.ToString("0.000") + " ölçek=" + model.localScale.x.ToString("0.000"));
        }

        // Parça adı "<ad>__<etiket>": forma/şort/bant takım rengine boyanır, ten ve saç FBX'in kendi rengini korur.
        void Boya(Color forma, Color sort, Color vurgu)
        {
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                string ad = r.name; int k = ad.LastIndexOf("__", System.StringComparison.Ordinal); string et = k >= 0 ? ad.Substring(k + 2) : "";
                if (ad.StartsWith("raket_", System.StringComparison.Ordinal)) { r.enabled = false; continue; }
                if (et == "forma") r.material.color = forma; else if (et == "sort") r.material.color = sort;
                else if (et == "bant" || et == "bilek") r.material.color = vurgu; else if (et == "beyaz" || et == "taban") r.material.color = Kit.Hex("#F6F1E7");
                else if (et == "isaret" || et == "tuy" || et == "mantar") r.enabled = false;   // yön işaretleri ve Birdie servis klibinin tüy topu
            }
        }

        // Tenis raketi (68,5 cm): sap + iki boyun çubuğu + oval çerçeve + kordaj. Eksen ve yüz normali badminton raketinin
        // parçalarından okunur (sap merkezi → kafa merkezi; kafa ağının en ince ekseni), el kemiğine bağlı raket_pivot altında kurulur.
        void RaketKur()
        {
            Transform pivot = Bul("raket_pivot"); if (pivot == null) { Debug.LogWarning("Tennis Smash: raket_pivot yok; raket kurulmadı"); return; }
            Renderer kafa = null, sap = null;
            foreach (var r in pivot.GetComponentsInChildren<Renderer>(true)) { if (r.name.StartsWith("raket_kafa", System.StringComparison.Ordinal)) kafa = r; else if (r.name.StartsWith("raket_sap", System.StringComparison.Ordinal)) sap = r; }
            Vector3 eksen = Vector3.up, normal = Vector3.forward, merkez = Vector3.zero;
            if (kafa != null && sap != null)
            {
                merkez = pivot.InverseTransformPoint(sap.bounds.center); eksen = (pivot.InverseTransformPoint(kafa.bounds.center) - merkez).normalized;
                var mf = kafa.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    var b = mf.sharedMesh.bounds.size; Vector3 ince = b.x <= b.y && b.x <= b.z ? Vector3.right : b.y <= b.z ? Vector3.up : Vector3.forward;
                    normal = pivot.InverseTransformDirection(kafa.transform.TransformDirection(ince));
                }
                normal = (normal - eksen * Vector3.Dot(normal, eksen)); if (normal.sqrMagnitude < 1e-6f) normal = Vector3.Cross(eksen, Vector3.right); normal.Normalize();
            }
            var kok = new GameObject("tenis_raketi").transform; kok.SetParent(pivot, false);
            kok.localPosition = merkez; kok.localRotation = Quaternion.LookRotation(eksen, normal);   // yerel z = sap ekseni, y = yüz normali
            float ls = pivot.lossyScale.x; kok.localScale = Vector3.one / (Mathf.Abs(ls) > 1e-6f ? ls : 1f);   // parçalar dünya metresinde
            var koyu = Kit.Lit(Kit.Hex("#14213D"), .5f); var tutus = Kit.Lit(Kit.Hex("#F6F1E7"), .2f); var cyl = Kit.Cylinder(8);
            Cubuk(kok, cyl, tutus, new Vector3(0, 0, -.10f), new Vector3(0, 0, .10f), .034f);   // tutuş bandı
            Cubuk(kok, cyl, koyu, new Vector3(0, 0, .10f), new Vector3(0, 0, .26f), .026f);
            Cubuk(kok, cyl, koyu, new Vector3(0, 0, .26f), new Vector3(.075f, 0, .375f), .018f); Cubuk(kok, cyl, koyu, new Vector3(0, 0, .26f), new Vector3(-.075f, 0, .375f), .018f);
            Kit.MeshObj("cerceve", kok, Halka(.13f, .165f, .011f), koyu, true).transform.localPosition = new Vector3(0, 0, .52f);
            Kit.MeshObj("kordaj", kok, Disk(.122f, .157f), Kit.Clear(new Color(1f, 1f, 1f, .7f), Kit.NetTex())).transform.localPosition = new Vector3(0, 0, .52f);
        }
        static void Cubuk(Transform p, Mesh cyl, Material m, Vector3 a, Vector3 b, float cap)
        {
            var g = Kit.MeshObj("cubuk", p, cyl, m, true); Vector3 d = b - a; g.transform.localPosition = a;
            g.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d.normalized); g.transform.localScale = new Vector3(cap * .5f, d.magnitude, cap * .5f);
        }
        // Oval boru (xz düzleminde elips, yarı eksenler a = x, b = z; boru yarıçapı r).
        static Mesh Halka(float a, float b, float r)
        {
            const int N = 28, K = 6; var v = new List<Vector3>(); var ix = new List<int>();
            for (int i = 0; i < N; i++)
            {
                float t = i * Mathf.PI * 2f / N; var c = new Vector3(Mathf.Cos(t) * a, 0, Mathf.Sin(t) * b); var dis = new Vector3(Mathf.Cos(t) * b, 0, Mathf.Sin(t) * a).normalized;
                for (int k = 0; k < K; k++) { float u = k * Mathf.PI * 2f / K; v.Add(c + (dis * Mathf.Cos(u) + Vector3.up * Mathf.Sin(u)) * r); }
            }
            for (int i = 0; i < N; i++) for (int k = 0; k < K; k++)
            {
                int p0 = i * K + k, p1 = i * K + (k + 1) % K, q0 = ((i + 1) % N) * K + k, q1 = ((i + 1) % N) * K + (k + 1) % K;
                ix.Add(p0); ix.Add(p1); ix.Add(q0); ix.Add(p1); ix.Add(q1); ix.Add(q0); ix.Add(p0); ix.Add(q0); ix.Add(p1); ix.Add(p1); ix.Add(q0); ix.Add(q1);   // çift taraflı
            }
            return Kit.FromLists("halka", v, ix);
        }
        static Mesh Disk(float a, float b)
        {
            const int N = 28; var v = new List<Vector3>(); var ix = new List<int>(); var uv = new List<Vector2>();
            v.Add(Vector3.zero); uv.Add(Vector2.zero);
            for (int i = 0; i < N; i++) { float t = i * Mathf.PI * 2f / N; var p = new Vector3(Mathf.Cos(t) * a, 0, Mathf.Sin(t) * b); v.Add(p); uv.Add(new Vector2(p.x, p.z) / .02f); }
            for (int i = 0; i < N; i++) { ix.Add(0); ix.Add(1 + i); ix.Add(1 + (i + 1) % N); }
            return Kit.FromLists("kordaj", v, ix, uv);
        }

        // Core'un klip adı → FBX'teki klip. Ad FBX'te varsa kendisi; yoksa aynı ailenin çizilmiş klibi (şartnamenin P1/P2 klipleri
        // gelene kadar). Hazırlıkta vuruş türü henüz bilinmez (oyuncu kaydırmadı): yalnız taraf ve vole bilgisiyle seçilir.
        string Yedek(string k, bool bh)
        {
            if (k != null && durum.ContainsKey(k)) return k;
            if (k == null) return null;
            if (k.StartsWith("serve", System.StringComparison.Ordinal)) return "serve_flat";
            if (k.StartsWith("overhead", System.StringComparison.Ordinal)) return "overhead";
            if (k.IndexOf("volley", System.StringComparison.Ordinal) >= 0 || k.StartsWith("return_block", System.StringComparison.Ordinal)) return bh ? "bh_volley" : "fh_volley";
            if (k.IndexOf("slice", System.StringComparison.Ordinal) >= 0 || k.IndexOf("drop", System.StringComparison.Ordinal) >= 0) return bh ? "bh1_slice" : "fh_slice";
            if (k.StartsWith("fh", System.StringComparison.Ordinal) || k.StartsWith("bh", System.StringComparison.Ordinal)) return bh ? "bh2_drive" : "fh_open";
            return null;
        }
        static string Hazirlik(bool vole, bool bh) { return vole ? (bh ? "bh_volley" : "fh_volley") : (bh ? "bh2_drive" : "fh_open"); }

        void Ornekle(AnimationState a, float ta, AnimationState b, float tb, float wb)
        {
            a.enabled = true; a.weight = 1f - wb; a.time = ta;
            if (b != null && wb > 0f) { b.enabled = true; b.weight = wb; b.time = tb; }
            anim.Sample();
            a.enabled = false; if (b != null) b.enabled = false;
        }

        void Gec(AnimationState yeni, float t)
        {
            if (!ReferenceEquals(yeni, simdi)) { onceki = simdi; tOnceki = tSimdi; simdi = yeni; karisim = KARISIM; }
            tSimdi = t;
        }

        public void Sync(Match M, float dtGercek)
        {
            var a = taraf == 0 ? M.me : M.op; float dt = dtGercek * M.zamanK;
            var vW = new Vector3(a.vx, 0, -a.vy); float sur = vW.magnitude;
            string k = a.klip ?? "";
            bool bekliyor = M.faz == Faz.Servis && M.Servisci == taraf;
            AnimationState st = null; float t = 0f;

            if (bekliyor)
            {   // servis bekleyişi: hazırken kupa pozu (serve_flat'in bekleme karesi), değilken servis duruşu döngüsü
                bool trofi = M.ServisHazir && (taraf == 0 || M.servisT < .6f);
                if (trofi && durum.TryGetValue("serve_flat", out st)) t = klip["serve_flat"].hold * POZ_SN;
                else if (durum.TryGetValue("serve_setup", out st)) { faz += dt; if (faz > 1000f) faz -= 1000f; t = faz % Mathf.Max(.1f, st.length); }
            }
            else if (!float.IsNaN(a.prepT) && a.prepT < GERI_BASLA && M.gelenTaraf == taraf)
            {   // hazırlık: geri çekiş pozunda bekle, temasa prepT kala savur
                string ad = Hazirlik(M.gelen.vole, M.gelen.bh);
                if (durum.TryGetValue(ad, out st)) { var c = klip[ad]; t = Mathf.Clamp(c.hitK * POZ_SN - a.prepT, c.hold * POZ_SN, c.hitK * POZ_SN); }
            }
            else if (k.Length > 0 && k != "serve_setup" && a.klipT < BITIR)
            {   // temas sonrası bitiriş
                string ad = k == "idle_ready" || k == "ready_return" ? null : Yedek(k, a.bh);
                if (ad != null && durum.TryGetValue(ad, out st) && klip[ad].hitK >= 0) t = klip[ad].hitK * POZ_SN + a.klipT; else st = null;
            }
            if (st == null)
            {   // yer değiştirme: fileye dönük kalır; yana kayma (chassé), ileri, geri ya da dinlenme
                // Dururken: servisi karşılayan alçak karşılama duruşunda, diğer zamanlarda hazır duruş (sol el raketin boğazında).
                var yerel = Quaternion.Euler(0, -yaw0, 0) * vW; string ad = M.faz == Faz.Servis && k == "ready_return" ? "ready_return" : "idle_ready";
                bool durur = sur <= .35f;
                if (!durur) ad = Mathf.Abs(yerel.x) >= Mathf.Abs(yerel.z) ? (yerel.x > 0f ? "shuffle_r" : "shuffle_l") : (yerel.z > 0f ? "sprint_fwd" : "backpedal");
                if (!durum.TryGetValue(ad, out st)) st = durum["idle_ready"];
                float uzun = Mathf.Max(.1f, st.length);
                faz += dt * (durur ? 1f : Mathf.Clamp(sur / 2.6f, .7f, 2.2f)); if (faz > 1000f) faz -= 1000f;
                t = faz % uzun;
            }
            Gec(st, t);
            if (karisim > 0f) karisim = Mathf.Max(0f, karisim - dtGercek);
            Ornekle(simdi, tSimdi, karisim > 0f ? onceki : null, tOnceki, karisim / KARISIM);

            // Split step ve hıza doğru eğilme: kutu sporcudaki ile aynı (PlayerView), üstel sönümle.
            float hedefHop = a.split > 0f ? Mathf.Sin(Mathf.PI * (1f - Mathf.Clamp01(a.split))) * .1f : 0f;
            hop += (hedefHop - hop) * (1f - Mathf.Exp(-30f * dt));
            var hedefEgim = sur > .05f ? vW / sur * Mathf.Min(8f, sur * 1.6f) : Vector3.zero;
            egim += (hedefEgim - egim) * (1f - Mathf.Exp(-7f * dt));
            transform.localPosition = Kit.W(a.x, a.y, 0) + new Vector3(0, hop, 0);
            float aci = egim.magnitude; var yuz = Quaternion.Euler(0, yaw0, 0);
            transform.localRotation = aci > .01f ? Quaternion.AngleAxis(aci, Vector3.Cross(Vector3.up, egim / aci)) * yuz : yuz;
        }
    }
}
