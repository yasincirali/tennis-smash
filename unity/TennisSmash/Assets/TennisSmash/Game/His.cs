// His (feel): her Core olayı üç kanal: ses + titreşim + görsel (CLAUDE.md, Birdie'den alınan kural).
// Ses (2026-12-08): kodla bir kez sentezlenen AudioClip'ler, dosya yok (graybox; gerçek kayıtlar gelince yalnız Sentez değişir).
// Titreşim: ITitresim arayüzü; iOS'ta Game/Yerel.cs → Plugins/iOS/TenisYerel.mm (UIKit darbeleri, 2026-12-09), başka yerde boş.
// + C# tarafında [DllImport("__Internal")]; TODO: tenis için aynı köprü (ad/bundle kararı sonrası).
// Görsel: vuruş halkası (topta, kameraya dönük), sekme izi (zeminde, solar), file sallanması, HUD vurgusu, kamera sarsıntısı.
// hareketAzalt (Apple HIG "Reduce Motion"): sarsıntı ve ölçek patlaması kapanır, ses ve titreşim kalır. TODO: iOS'tan
// UIAccessibilityIsReduceMotionEnabled okuyan yerel köprü; şimdilik bayrak elle.
// Bilinçli istisna (2026-12-08): RAKİBİN split step'i titreşim vermez (her vuruşta iki kez titreşim yorucu); ses ve sıçrama kalır.
// Karede ayırma yok: kaynaklar, halkalar ve izler kurulumda havuzlanır.
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public enum Tit { Hafif, Orta, Guclu, Basari, Hata }
    public interface ITitresim { void Titret(Tit t); }
    public sealed class TitresimYok : ITitresim { public void Titret(Tit t) { } }

    public class His : MonoBehaviour
    {
        public static bool hareketAzalt;
        public ITitresim titresim = new TitresimYok();
        public CourtView kort; public Hud hud; public Camera cam;
        public float Sarsinti { get; private set; }   // GameRoot kameraya uygular (hareketAzalt'ta 0)

        const int KAYNAK_N = 8, HALKA_N = 8, IZ_N = 12, SR = 44100;
        AudioSource[] kaynak; int kaynakSira;
        AudioClip cVurus, cServis, cSekme, cFile, cBant, cHata, cDisari, cLet, cKazan, cKaybet, cOyun, cMac, cSplit, cMukemmel, cAce, cKacti;

        Transform[] halka; Material[] halkaM; float[] halkaT, halkaOmur, halkaBoy; Color[] halkaC; int halkaSira;
        Transform[] iz; Material[] izM; float[] izT; int izSira;

        public static His Build(Transform parent, Transform dinleyici)
        {
            var g = new GameObject("his"); g.transform.SetParent(parent, false); var h = g.AddComponent<His>();
            h.titresim = Yerel.Titresim();   // iOS: UIKit darbeleri; başka yerde boş
            h.kaynak = new AudioSource[KAYNAK_N];
            for (int i = 0; i < KAYNAK_N; i++) { var s = dinleyici.gameObject.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0f; h.kaynak[i] = s; }
            h.Sentezle();
            var duz = Kit.FlatQuad(); var ring = Kit.RingTex(64, .16f); var radial = Kit.RadialTex();
            h.halka = new Transform[HALKA_N]; h.halkaM = new Material[HALKA_N]; h.halkaT = new float[HALKA_N]; h.halkaOmur = new float[HALKA_N]; h.halkaBoy = new float[HALKA_N]; h.halkaC = new Color[HALKA_N];
            for (int i = 0; i < HALKA_N; i++)
            {
                h.halkaM[i] = Kit.Clear(Color.white, ring);
                var o = Kit.MeshObj("halka", g.transform, duz, h.halkaM[i]); h.halka[i] = o.transform; o.SetActive(false);
            }
            h.iz = new Transform[IZ_N]; h.izM = new Material[IZ_N]; h.izT = new float[IZ_N];
            for (int i = 0; i < IZ_N; i++)
            {
                h.izM[i] = Kit.Clear(new Color(1, 1, 1, .5f), radial);
                var o = Kit.MeshObj("sekme_izi", g.transform, duz, h.izM[i]); h.iz[i] = o.transform; o.SetActive(false);
            }
            return h;
        }

        // ---------- olay → üç kanal ----------
        public void Isle(Match M)
        {
            for (int i = 0; i < M.evN; i++)
            {
                var e = M.ev[i]; bool ben = e.taraf == 0; var p = Kit.W(e.x, e.y, e.z);
                switch (e.tip)
                {
                    case Ev.Vurus: Cal(cVurus, .55f + .45f * Mathf.Clamp01(e.guc), .85f + .35f * Mathf.Clamp01(e.guc)); titresim.Titret(ben ? Tit.Orta : Tit.Hafif); Halka(p, Color.white, .5f + .3f * e.guc, .22f); break;
                    case Ev.Servis: Cal(cServis, .9f, .9f + .25f * Mathf.Clamp01(e.guc)); titresim.Titret(ben ? Tit.Orta : Tit.Hafif); Halka(p, Color.white, .8f, .25f); break;
                    case Ev.Sekme: Cal(cSekme, .35f + .5f * Mathf.Clamp01(e.guc), 1f); titresim.Titret(Tit.Hafif); Iz(e.x, e.y); break;
                    case Ev.File: Cal(cFile, .9f, 1f); titresim.Titret(Tit.Orta); if (kort != null) kort.Salla(hareketAzalt ? .25f : 1f); Halka(p, Kit.Hex("#ffb0a0"), .7f, .3f); break;
                    case Ev.Bant: Cal(cBant, .8f, 1f); titresim.Titret(Tit.Hafif); if (kort != null) kort.Salla(hareketAzalt ? .1f : .4f); Halka(p, Kit.Hex("#fff2a0"), .5f, .25f); break;
                    case Ev.Hata: Cal(cHata, .8f, 1f); titresim.Titret(Tit.Orta); Halka(p, Kit.Hex("#ff6a5a"), .9f, .4f); if (hud != null) hud.Vurgu(); break;
                    case Ev.CiftHata: Cal(cHata, .9f, .8f); titresim.Titret(Tit.Guclu); Halka(p, Kit.Hex("#ff6a5a"), 1.2f, .45f); if (hud != null) hud.Vurgu(); break;
                    case Ev.Let: Cal(cLet, .7f, 1f); titresim.Titret(Tit.Hafif); Halka(p, Kit.Hex("#fff2a0"), .9f, .4f); if (hud != null) hud.Vurgu(); break;
                    case Ev.Disari: Cal(cDisari, .8f, 1f); titresim.Titret(Tit.Orta); Halka(Kit.W(e.x, e.y, .02f), Kit.Hex("#ff6a5a"), 1f, .45f); break;
                    case Ev.Yetisemedi: Cal(cKacti, .6f, 1f); titresim.Titret(Tit.Hafif); Halka(p, new Color(.8f, .8f, .8f), .8f, .4f); break;
                    case Ev.Ace: Cal(cAce, .9f, 1f); titresim.Titret(Tit.Guclu); Halka(p, Kit.Hex("#ffd84a"), 1.4f, .5f); Sars(.12f); break;
                    case Ev.Mukemmel: Cal(cMukemmel, .6f, 1f); titresim.Titret(Tit.Orta); Halka(p, Kit.Hex("#ffd84a"), 1.1f, .35f); Sars(.05f); break;
                    case Ev.Split: Cal(cSplit, ben ? .25f : .12f, ben ? 1f : .9f); if (ben) titresim.Titret(Tit.Hafif); break;   // görsel: PlayerView sıçraması
                    case Ev.Sayi: Cal(ben ? cKazan : cKaybet, .7f, 1f); titresim.Titret(ben ? Tit.Basari : Tit.Hata); if (hud != null) hud.Vurgu(); break;
                    case Ev.Oyun: case Ev.Set: Cal(cOyun, .8f, e.tip == Ev.Set ? .85f : 1f); titresim.Titret(ben ? Tit.Basari : Tit.Orta); if (hud != null) hud.Vurgu(); if (ben) Sars(.06f); break;
                    case Ev.MacSonu: Cal(ben ? cMac : cKaybet, 1f, ben ? 1f : .8f); titresim.Titret(ben ? Tit.Basari : Tit.Hata); if (hud != null) hud.Vurgu(); if (ben) Sars(.1f); break;
                }
            }
        }

        void Cal(AudioClip c, float vol, float pitch)
        {
            var s = kaynak[kaynakSira]; kaynakSira = (kaynakSira + 1) % KAYNAK_N;
            s.pitch = pitch; s.volume = vol; s.clip = c; s.Play();
        }
        void Sars(float g) { if (!hareketAzalt) Sarsinti = Mathf.Max(Sarsinti, g); }

        void Halka(Vector3 p, Color c, float boy, float omur)
        {
            int i = halkaSira; halkaSira = (halkaSira + 1) % HALKA_N;
            halka[i].localPosition = p; halkaT[i] = 0; halkaOmur[i] = omur; halkaBoy[i] = hareketAzalt ? boy * .6f : boy; halkaC[i] = c;
            halka[i].gameObject.SetActive(true);
        }
        void Iz(float x, float y)
        {
            int i = izSira; izSira = (izSira + 1) % IZ_N;
            iz[i].localPosition = Kit.W(x, y, .005f); iz[i].localScale = new Vector3(.12f, 1, .16f); izT[i] = 1.2f;
            iz[i].gameObject.SetActive(true);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            Sarsinti = Mathf.Max(0f, Sarsinti - dt * .6f);
            Quaternion yuz = cam != null ? Quaternion.LookRotation(cam.transform.forward, cam.transform.up) * Quaternion.Euler(-90, 0, 0) : Quaternion.identity;
            for (int i = 0; i < HALKA_N; i++)
            {
                if (!halka[i].gameObject.activeSelf) continue;
                halkaT[i] += dt; float u = halkaT[i] / halkaOmur[i];
                if (u >= 1f) { halka[i].gameObject.SetActive(false); continue; }
                float s = halkaBoy[i] * (.4f + .6f * (1f - (1f - u) * (1f - u)));
                halka[i].localScale = new Vector3(s, 1, s); halka[i].localRotation = yuz;   // düz dörtgen kameraya dönük
                var c = halkaC[i]; c.a = 1f - u; halkaM[i].color = c;
            }
            for (int i = 0; i < IZ_N; i++)
            {
                if (izT[i] <= 0f) continue;
                izT[i] -= dt; if (izT[i] <= 0f) { iz[i].gameObject.SetActive(false); continue; }
                izM[i].color = new Color(1, 1, 1, .5f * Mathf.Clamp01(izT[i] / 1.2f));
            }
        }

        // ---------- sentez (bir kez) ----------
        void Sentezle()
        {
            cVurus = Klip("vurus", .14f, (t, r) => Gurultu(r) * Mathf.Exp(-60 * t) * .7f + Mathf.Sin(2 * Mathf.PI * 520 * t) * Mathf.Exp(-28 * t) * .6f + Mathf.Sin(2 * Mathf.PI * 1250 * t) * Mathf.Exp(-45 * t) * .25f);
            cServis = Klip("servis", .2f, (t, r) => Gurultu(r) * Mathf.Exp(-40 * t) * .8f + Mathf.Sin(2 * Mathf.PI * 440 * t) * Mathf.Exp(-22 * t) * .7f);
            cSekme = Klip("sekme", .16f, (t, r) => Mathf.Sin(2 * Mathf.PI * (150 - 200 * t) * t) * Mathf.Exp(-24 * t) * .9f + Gurultu(r) * Mathf.Exp(-90 * t) * .3f);
            float lp = 0; cFile = Klip("file", .32f, (t, r) => { lp += (Gurultu(r) - lp) * .08f; return lp * Mathf.Exp(-11 * t) * 2.2f; });
            cBant = Klip("bant", .08f, (t, r) => Mathf.Sin(2 * Mathf.PI * 1900 * t) * Mathf.Exp(-70 * t) * .7f);
            cHata = Klip("hata", .42f, (t, r) => Ton(t, 0f, .18f, 330f) + Ton(t, .2f, .2f, 262f));
            cDisari = Klip("disari", .3f, (t, r) => Ton(t, 0f, .26f, 880f) * .8f);
            cLet = Klip("let", .3f, (t, r) => Ton(t, 0f, .12f, 660f) + Ton(t, .14f, .14f, 660f));
            cKazan = Klip("kazan", .36f, (t, r) => Ton(t, 0f, .14f, 523f) + Ton(t, .12f, .22f, 784f));
            cKaybet = Klip("kaybet", .36f, (t, r) => Ton(t, 0f, .14f, 392f) + Ton(t, .12f, .22f, 294f));
            cOyun = Klip("oyun", .6f, (t, r) => Ton(t, 0f, .16f, 523f) + Ton(t, .14f, .16f, 659f) + Ton(t, .28f, .3f, 784f));
            cMac = Klip("mac", 1f, (t, r) => Ton(t, 0f, .2f, 523f) + Ton(t, .18f, .2f, 659f) + Ton(t, .36f, .2f, 784f) + Ton(t, .54f, .45f, 1046f));
            cSplit = Klip("split", .07f, (t, r) => Mathf.Sin(2 * Mathf.PI * (2400 + 6000 * t) * t) * Mathf.Sin(Mathf.PI * t / .07f) * .5f);
            cMukemmel = Klip("mukemmel", .3f, (t, r) => Ton(t, 0f, .3f, 1568f) * .6f + Ton(t, .05f, .25f, 2093f) * .4f);
            cAce = Klip("ace", .5f, (t, r) => Gurultu(r) * Mathf.Exp(-20 * t) * .3f + Ton(t, .05f, .4f, 988f) + Ton(t, .15f, .3f, 1319f));
            cKacti = Klip("kacti", .25f, (t, r) => Mathf.Sin(2 * Mathf.PI * (300 - 400 * t) * t) * Mathf.Exp(-10 * t) * .5f);
        }

        static float Ton(float t, float bas, float sure, float f)
        {
            float u = t - bas; if (u < 0 || u > sure) return 0;
            float env = Mathf.Min(1f, u / .008f) * Mathf.Exp(-4f * u / sure);
            return (Mathf.Sin(2 * Mathf.PI * f * u) + .3f * Mathf.Sin(4 * Mathf.PI * f * u)) * env * .45f;
        }
        static float Gurultu(System.Random r) { return (float)(r.NextDouble() * 2.0 - 1.0); }

        static AudioClip Klip(string ad, float sure, System.Func<float, System.Random, float> f)
        {
            int n = Mathf.CeilToInt(sure * SR); var d = new float[n]; var r = new System.Random(ad.Length * 7919);
            float tepe = 1e-4f;
            for (int i = 0; i < n; i++) { d[i] = f(i / (float)SR, r); tepe = Mathf.Max(tepe, Mathf.Abs(d[i])); }
            float k = .9f / tepe, kuyruk = Mathf.Min(n, SR * .01f);
            for (int i = 0; i < n; i++) { d[i] *= k; if (i > n - kuyruk) d[i] *= (n - i) / kuyruk; }   // tık sesi olmasın
            var c = AudioClip.Create(ad, n, 1, SR, false); c.SetData(d, 0); return c;
        }
    }
}
