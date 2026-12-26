// Graybox sporcu: kapsül gövde + baş + kol/raket (sap + basık elips baş), raket HEP sağ elde. Gerçek rig'li karakter gelene
// kadar yer tutucu (klip sözleşmesi docs/hareket_sartnamesi.md). Konum, hız, klip ve hazırlık süresi Core'dan okunur;
// burada yalnız poz hesaplanır.
// Neden prosedürel yay (2026-12-08): vuruş anı Core'da klipT = 0. Geri çekiş temastan ÖNCE olmalı, bu yüzden hazırlık
// (prepT: temasa kalan süre) geri çekişi, son 0,22 sn öne savuruşu sürer; temastan sonra 0,35 sn bitiriş (follow-through).
// Servis: bekleyişte trofi pozu (raket başın arkasında), temasta yukarı uzanış, sonra sol aşağı bitiriş.
// Akıcılık: her açı hedefe üstel sönümle gider (a = 1 − e^(−k·dt)), kare hızından bağımsız; poz sıçramaz, titremez.
// Ağır çekimde (zamanK) sönüm de yavaşlar, klipT zaten Core saatinde akar: yay ağır çekimle tutarlı kalır.
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public class PlayerView : MonoBehaviour
    {
        enum Tur { Hazir, Forehand, Backhand, Vole, Slice, Servis, Smac }
        const float SAVUR = .22f, BITIR = .35f, GERI_BASLA = .9f;
        const float K_YAY = 26f, K_HAZIR = 9f, K_GOVDE = 12f, K_EGIL = 7f;

        int taraf; Transform govde, bel, omuz; float yaw0; SporcuView sporcu;
        string sonKlip; Tur tur; bool klipBh;
        float rYaw = 30f, rPitch = 25f, belYaw, hop; Vector3 egim;

        public static PlayerView Build(Transform parent, int taraf, Color forma)
        {
            var g = new GameObject(taraf == 0 ? "ben" : "rakip"); g.transform.SetParent(parent, false);
            var pv = g.AddComponent<PlayerView>(); pv.taraf = taraf; pv.yaw0 = taraf == 0 ? 0f : 180f;
            // Rig'li model varsa (Resources/karakter/atlet.fbx) o çizilir; yoksa ya da içe aktarım eksikse kutu sporcu kalır (2026-12-08).
            pv.sporcu = SporcuView.Build(g, taraf, forma, taraf == 0 ? Kit.Hex("#14213D") : Kit.Hex("#F6F1E7"), taraf == 0 ? Kit.Hex("#F6F1E7") : Kit.Hex("#D7F23C"));   // 2026-12-11 konsept karakter: oyuncumun bandı ve bileklikleri beyaz
            if (pv.sporcu != null) return pv;
            pv.govde = new GameObject("govde").transform; pv.govde.SetParent(g.transform, false);
            pv.bel = new GameObject("bel").transform; pv.bel.SetParent(pv.govde, false); pv.bel.localPosition = new Vector3(0, .95f, 0);
            var mForma = Kit.Lit(forma, .2f); var mTen = Kit.Lit(Kit.Hex("#d9a47e"), .3f);
            var mSap = Kit.Lit(Kit.Hex("#1d1f22"), .3f); var mCerceve = Kit.Lit(Kit.Hex("#2a2f36"), .5f);
            var mKol = mTen;
            var gov = Kit.MeshObj("beden", pv.bel, Kit.Capsule(.2f, 1.5f), mForma, true); gov.transform.localPosition = new Vector3(0, -.2f, 0);
            gov.transform.localScale = new Vector3(1.15f, 1f, .8f);   // omuzlar enli, gövde basık
            var bas = Kit.MeshObj("bas", pv.bel, Kit.Sphere(), mTen, true); bas.transform.localPosition = new Vector3(0, .76f, 0); bas.transform.localScale = Vector3.one * .24f;
            pv.omuz = new GameObject("omuz").transform; pv.omuz.SetParent(pv.bel, false); pv.omuz.localPosition = new Vector3(.24f, .45f, 0);   // SAĞ omuz
            var cyl = Kit.Cylinder(8);
            var kol = Kit.MeshObj("kol", pv.omuz, cyl, mKol, true); kol.transform.localRotation = Quaternion.Euler(90, 0, 0); kol.transform.localScale = new Vector3(.045f, .55f, .045f);
            var sap = Kit.MeshObj("sap", pv.omuz, cyl, mSap, true); sap.transform.localPosition = new Vector3(0, 0, .55f); sap.transform.localRotation = Quaternion.Euler(90, 0, 0); sap.transform.localScale = new Vector3(.018f, .28f, .018f);
            // Raket başı: kol ekseninde (+Z) uzun, yerel X'te basık; yüz normali yerel X (yaw 90'da fileye bakar).
            var rb = Kit.MeshObj("raket_bas", pv.omuz, Kit.Sphere(), mCerceve, true); rb.transform.localPosition = new Vector3(0, 0, .83f + .16f); rb.transform.localScale = new Vector3(.025f, .26f, .32f);
            return pv;
        }

        static Tur Sinifla(string k, out bool bh)
        {
            bh = k.StartsWith("bh", System.StringComparison.Ordinal);
            if (k.StartsWith("serve", System.StringComparison.Ordinal)) return k == "serve_setup" ? Tur.Hazir : Tur.Servis;
            if (k == "overhead") return Tur.Smac;
            if (k.IndexOf("volley", System.StringComparison.Ordinal) >= 0) return Tur.Vole;
            if (k.IndexOf("slice", System.StringComparison.Ordinal) >= 0) return Tur.Slice;
            if (k.StartsWith("fh", System.StringComparison.Ordinal) || bh) return bh ? Tur.Backhand : Tur.Forehand;
            return Tur.Hazir;
        }

        // Hedef poz: raket yönü (yaw: yukarı eksen etrafında, 0 = fileye, +90 = sağa; pitch: + aşağı) ve yay hızı.
        void Hedef(Match M, Athlete a, out float yaw, out float pitch, out float k)
        {
            yaw = 30f; pitch = 25f; k = K_HAZIR;   // hazır: raket önde, sağda, hafif aşağı
            bool bekliyor = M.faz == Faz.Servis && M.Servisci == taraf;
            if (bekliyor)
            {   // trofi: ben hazır olunca, rakip servis sayacı bitmeye yakınken
                bool trofi = M.ServisHazir && (taraf == 0 || M.servisT < .6f);
                if (trofi) { yaw = 20f; pitch = -160f; k = 6f; } else { yaw = 40f; pitch = 55f; }
                return;
            }
            float t = a.klipT;
            if (tur == Tur.Servis || tur == Tur.Smac)
            {
                if (t < BITIR) { float u = Ease(t / BITIR); yaw = Mathf.Lerp(20f, -50f, u); pitch = Mathf.Lerp(-95f, 70f, u); k = K_YAY; return; }
            }
            else if (tur != Tur.Hazir && t < BITIR)
            {
                float u = Ease(t / BITIR); float cy, cp, fy, fp; Temas(tur, klipBh, out cy, out cp); Bitis(tur, klipBh, out fy, out fp);
                yaw = Mathf.Lerp(cy, fy, u); pitch = Mathf.Lerp(cp, fp, u); k = K_YAY; return;
            }
            // Hazırlık: top bana geliyor (prepT geçerli) → geri çekiş, son SAVUR sn temasa savuruş.
            if (!float.IsNaN(a.prepT) && a.prepT < GERI_BASLA && M.gelenTaraf == taraf)
            {
                bool bh = M.gelen.bh; Tur pt = M.gelen.vole ? Tur.Vole : (bh ? Tur.Backhand : Tur.Forehand);
                float gy, gp, cy, cp; Geri(pt, bh, out gy, out gp); Temas(pt, bh, out cy, out cp);
                if (a.prepT > SAVUR) { yaw = gy; pitch = gp; k = 8f; }
                else { float u = 1f - Mathf.Clamp01(a.prepT / SAVUR); yaw = Mathf.Lerp(gy, cy, u); pitch = Mathf.Lerp(gp, cp, u); k = K_YAY; }
            }
        }
        static float Ease(float u) { u = Mathf.Clamp01(u); return 1f - (1f - u) * (1f - u); }
        static void Geri(Tur t, bool bh, out float y, out float p)
        {
            if (t == Tur.Vole) { y = bh ? -110f : 110f; p = 0f; return; }
            if (t == Tur.Slice) { y = bh ? -150f : 150f; p = -30f; return; }
            y = bh ? -150f : 160f; p = 10f;
        }
        static void Temas(Tur t, bool bh, out float y, out float p)
        {
            if (t == Tur.Vole) { y = bh ? -50f : 60f; p = 5f; return; }
            y = bh ? -70f : 80f; p = t == Tur.Slice ? 10f : 15f;
        }
        static void Bitis(Tur t, bool bh, out float y, out float p)
        {
            if (t == Tur.Vole) { y = bh ? -20f : 20f; p = 20f; return; }
            if (t == Tur.Slice) { y = bh ? 10f : -10f; p = 45f; return; }
            y = bh ? 60f : -70f; p = -55f;   // üst dönüş: raket karşı omuzun üstüne
        }

        public void Giy(Gorunus g) { if (sporcu != null) sporcu.Giy(g); }
        // Kişi (2026-12-22, Core/Kisi.cs): gövde değiştiyse model yeniden kurulur (öbür FBX), duruş ve sevinç durumu taşınır; ten ve
        // saç aynı modelde değişir. Aynı kişide iş yok (GameRoot.Giydir her seferinde çağırır). Kıyafet ardından Giy ile gelir.
        Kisi kisi = Kisi.Ilk;
        public void KisiKur(Kisi k)
        {
            if (sporcu == null || k.AyniGorunus(kisi)) return;
            if (k.beden != sporcu.Beden)
            {
                var yeni = SporcuView.Build(gameObject, taraf, Kit.Hex("#F6F1E7"), Kit.Hex("#14213D"), Kit.Hex("#F6F1E7"), k.beden);
                if (yeni == null) { Debug.LogWarning("Tennis Smash: gövde " + k.beden + " kurulamadı, eski gövde kalıyor"); return; }
                yeni.Vitrin = sporcu.Vitrin; yeni.sevinc = sporcu.sevinc; yeni.sevincDongu = sporcu.sevincDongu; if (durus >= 0) yeni.DurusSec(durus);
                sporcu.Kaldir(); sporcu = yeni;
            }
            sporcu.KisiGiy(k); kisi = k;
        }
        // Menü duruşu (2026-12-17): menü sahnesi açıkken rig'li sporcu vitrin klibinde durur; kutu sporcuda karşılığı yok.
        public bool Vitrin { set { if (sporcu != null) sporcu.Vitrin = value; } }
        // Sevinç hareketi (2026-12-17): numara (Kayit.Sira) ve menü önizleme döngüsü (-1 kapalı). Kutu sporcuda sevinç yok.
        public void Sevinc(int no, int dongu) { if (sporcu != null) { sporcu.sevinc = no; sporcu.sevincDongu = dongu; } }
        // Bekleme duruşu (2026-12-17): rakip maç başına dört tipten birini rastgele seçer (SporcuView.DURUS); kutu sporcuda yok.
        int durus = -1; public void Durus(int tip) { durus = tip; if (sporcu != null) sporcu.DurusSec(tip); }
        // Servis rutini (2026-12-19): elde / sektirilen / cepten çıkan top SporcuView'dan; kutu sporcuda yok (Core konumu çizilir).
        public SporcuView Sporcu { get { return sporcu; } }

        public void Sync(Match M, float dtGercek)
        {
            if (sporcu != null) { sporcu.Sync(M, dtGercek); sporcu.SacSalla(dtGercek * M.zamanK); return; }
            var a = taraf == 0 ? M.me : M.op; float dt = dtGercek * M.zamanK;
            if (!ReferenceEquals(a.klip, sonKlip)) { sonKlip = a.klip; tur = Sinifla(a.klip ?? "", out klipBh); if (tur == Tur.Forehand || tur == Tur.Backhand || tur == Tur.Vole || tur == Tur.Slice) klipBh = a.bh; }

            float hy, hp, k; Hedef(M, a, out hy, out hp, out k);
            float s = 1f - Mathf.Exp(-k * dt);
            rYaw += (hy - rYaw) * s; rPitch += (hp - rPitch) * s;
            omuz.localRotation = Quaternion.Euler(rPitch, rYaw, 0);
            // Gövde dönüşü (unit turn): raketi geri çeken oyuncu omuzlarını da çevirir; tek uzuv pozu olmasın.
            float hedefBel = Mathf.Clamp((rYaw - 30f) * .4f, -55f, 55f);
            belYaw += (hedefBel - belYaw) * (1f - Mathf.Exp(-K_GOVDE * dt));
            bel.localRotation = Quaternion.Euler(0, belYaw, 0);

            // Split step: Core split 1 → 0 (~0,33 sn); küçük sıçrama.
            float hedefHop = a.split > 0f ? Mathf.Sin(Mathf.PI * (1f - Mathf.Clamp01(a.split))) * .1f : 0f;
            hop += (hedefHop - hop) * (1f - Mathf.Exp(-30f * dt));

            // Konum + hıza doğru hafif eğilme (en çok 12°).
            var vW = new Vector3(a.vx, 0, -a.vy); float sur = vW.magnitude;
            var hedefEgim = sur > .05f ? vW / sur * Mathf.Min(12f, sur * 2.5f) : Vector3.zero;
            egim += (hedefEgim - egim) * (1f - Mathf.Exp(-K_EGIL * dt));
            transform.localPosition = Kit.W(a.gx, a.gy, 0) + new Vector3(0, hop, 0);
            float aci = egim.magnitude; var yuz = Quaternion.Euler(0, yaw0, 0);
            transform.localRotation = aci > .01f ? Quaternion.AngleAxis(aci, Vector3.Cross(Vector3.up, egim / aci)) * yuz : yuz;
        }
    }
}
