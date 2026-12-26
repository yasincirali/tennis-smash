// His (feel): her Core olayı üç kanal: ses + titreşim + görsel (CLAUDE.md, Birdie'den alınan kural).
// Ses (2026-12-08): kodla bir kez sentezlenen AudioClip'ler, dosya yok (graybox; gerçek kayıtlar gelince yalnız Sentez değişir).
// Titreşim: ITitresim arayüzü; iOS'ta Game/Yerel.cs → Plugins/iOS/TenisYerel.mm (UIKit darbeleri, 2026-12-09), başka yerde boş.
// + C# tarafında [DllImport("__Internal")]; TODO: tenis için aynı köprü (ad/bundle kararı sonrası).
// Görsel: vuruş halkası (topta, kameraya dönük), sekme izi ve toz (CourtView.Sekme, 2026-12-10), file cebi ve kablo titreşimi (CourtView.Darbele, 2026-12-17), HUD vurgusu, kamera sarsıntısı.
// hareketAzalt (Apple HIG "Reduce Motion"): sarsıntı ve ölçek patlaması kapanır, ses ve titreşim kalır. TODO: iOS'tan
// UIAccessibilityIsReduceMotionEnabled okuyan yerel köprü; şimdilik bayrak elle.
// Bilinçli istisna (2026-12-08): RAKİBİN split step'i titreşim vermez (her vuruşta iki kez titreşim yorucu); ses ve sıçrama kalır.
// Karede ayırma yok: kaynaklar, halkalar ve izler kurulumda havuzlanır.
// Vuruş türü hissi (2026-12-10, yasin TestFlight 1: "topspin, slice, backhand, drop, smaç ayırt edilebilmeli", "arcade",
// "zemin ve top hissi çok kritik"): her tür kendi sesini, titreşimini ve halka rengini alır; tür ve dönüş Core olayından
// (GameEvent.vurus / donus / mukemmel), His tahmin etmez.
//  • Ses (tür): topspin = fırçalanan tel (yükselen tiz hışırtı + gövde), sert = kuru çatırtı (çok kısa, parlak), slice = kesik
//    "tok" + uzun hışırtı, drop = yumuşak boğuk dokunuş, lob = hafif fırça, vole = kısa "pop", smaç = patlama (alçalan gövde +
//    çatırtı), güvenli = eski orta vuruş. Perde ve ses düzeyi normalize güçten; rakibin vuruşu %70 düzeyde (uzak taraf).
//  • Ses (zemin sekmesi): toprak = boğuk "tup" + kum çıtırtısı, sert = keskin "tak" + hafif boş kort çınlaması, çim = yumuşak
//    "puf". Düzey çarpma hızından (Sekme.hiz).
//  • Titreşim (benim vuruşum): sert/smaç Guclu, topspin/vole Orta, slice/drop/lob/güvenli Hafif; mükemmel Basari (Yerel aynı
//    karede yalnız güçlüyü geçirir). Rakip vuruşu Hafif (üç kanal kuralı; rakip split step istisnası aşağıda).
//  • Görsel: halka rengi türden (topspin turuncu, slice/drop camgöbeği, sert beyaz, smaç altın); smaç ve mükemmelde ekran
//    parlaması (FLAS_SURE, düşük opaklık: ışığa duyarlılık; Hareketi Azalt'ta FLAS_AZALT) ve kısa sarsıntı. Donma (hit-stop)
//    Core'dadır (Match.Donma); His her kare Match.hitStopKapali = hareketAzalt yazar.
//  • Tür etiketi: benim vuruşumda kısa ad ("Slice", "Drop", "Smaç"; güvenli gösterilmez) ekranın üst üçte birinde ETIKET_SURE
//    sn, mükemmelde altında altın "Mükemmel". Yazı ≥ 17 pt, koyu zemin üstünde beyaz (Hud ile aynı kontrast), dokunma almaz.
//    Hud dosyasına dokunmamak için kendi UIDocument'i (aynı PanelSettings: Hud.Panel()).
//  • Sekme izi ve toz: CourtView.Sekme (zemine göre); sayı bitince izler solar (CourtView.IzleriSoldur).
// Sadeleştir ve güçlü darbe (2026-12-17, yasin: "vuruşlarda animasyon ışın halka kullanımı nasıl etki eder", seçim
// "Sadeleştir ve güçlü darbe"). İnceleme: aynı vuruş parmak izinde, darbe halkasında ve top izinde üç ayrı renkti; temas
// çevresinde dörde kadar halka (zamanlama + hedefi, iniş, kortta nişan, darbe, mükemmelde ikinci halka) ve iki kez tür adı.
//  • Tek renk tablosu TUR_RENK (parmak izi, darbe halkası, top izi; eski VurusOnizle tablosu: her tür ayrı renk).
//  • Tür adı bir kez: parmak üstünde göründüyse üst etiket yazılmaz (VurusOnizle.AdGosterdi); notlu etiketler kalır.
//  • Temasta tek halka: Mükemmel ve Süper ayrı halka açmaz, aynı karedeki darbe halkasını altına / turuncuya çevirip büyütür.
//  • Güçlü darbe: benim sert, smaç, mükemmel ve süper vuruşumda ISIN_SURE sn'lik ışık çizgisi (topun çıkış yönünde,
//    toplamalı LineRenderer) ve küçük kıvılcım patlaması (KIV_N havuz, kameraya dönük toplamalı dörtgen, yerçekimli).
//    Tam ekran parlama (bloom) yok: mobilde pahalı. Hareketi Azalt: kıvılcım yok, ışın kısa.
using TennisSmash.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public enum Tit { Hafif, Orta, Guclu, Basari, Hata }
    public interface ITitresim { void Titret(Tit t); }
    public sealed class TitresimYok : ITitresim { public void Titret(Tit t) { } }

    public class His : MonoBehaviour
    {
        // Tür rengi (Vurus sırası: Guvenli, Topspin, Sert, Slice, Kisa, Lob, Vole, Smac, Servis): darbe halkası, ışın, parmak
        // izi, korttaki hedef (VurusOnizle) ve top izi (BallView) aynı tabloyu okur (2026-12-17: önce üç ayrı tablo vardı).
        public static readonly Color[] TUR_RENK = { new Color(.96f, .95f, .91f), Kit.Hex("#ffb347"), Kit.Hex("#ff5a3c"), Kit.Hex("#7fe6ff"), Kit.Hex("#c7b2ff"), Kit.Hex("#ffe066"), Kit.Hex("#e8ffd0"), Kit.Hex("#ffd84a"), new Color(.96f, .95f, .91f) };
        public static readonly Color MUK_HALKA = new Color(1f, .847f, .29f), SUPER_HALKA = new Color(.886f, .439f, .227f);
        public static bool hareketAzalt;
        public ITitresim titresim = new TitresimYok();
        public CourtView kort; public Hud hud; public Camera cam; public VurusOnizle onizle;
        public float Sarsinti { get; private set; }   // GameRoot kameraya uygular (hareketAzalt'ta 0)

        const int KAYNAK_N = 10, HALKA_N = 8, SR = 44100;
        public const float FLAS_SURE = .12f, FLAS_SMAC = .45f, FLAS_MUKEMMEL = .3f, FLAS_AZALT = .12f, ETIKET_SURE = .9f, RAKIP_SES = .7f;
        AudioSource[] kaynak; int kaynakSira;
        AudioClip cVurus, cServis, cSekme, cFile, cBant, cHata, cDisari, cLet, cKazan, cKaybet, cOyun, cMac, cAlkis, cCoskun, cSplit, cMukemmel, cAce, cKacti, cSavur, cTik, cSolukAl, cSolukVer;
        AudioClip cTopspin, cSert, cSlice, cDrop, cLob, cVole, cSmac, cSekmeToprak, cSekmeCim;
        AudioClip[] turSes; Tit[] turTit; Color[] turRenk;

        Transform[] halka; Material[] halkaM; float[] halkaT, halkaOmur, halkaBoy; Color[] halkaC; int halkaSira;
        int sonHalka = -1, sonHalkaKare = -1;   // bu karede açılan son darbe halkası (Mükemmel / Süper onu günceller)
        // Güçlü darbe (2026-12-17): ışın havuzu (LineRenderer, 2 nokta) ve kıvılcım havuzu (dörtgen). Kurulumda bir kez.
        public const float ISIN_SURE = .1f, ISIN_BOY = 1.6f, ISIN_SMAC = 2.3f, ISIN_EN = .11f, KIV_OMUR = .24f, KIV_BOY = .085f, KIV_HIZ = 4.5f;
        public const int ISIN_N = 3, KIV_N = 18, KIV_PATLAMA = 7, KIV_SMAC = 10;
        LineRenderer[] isin; float[] isinT, isinBoy; Vector3[] isinBas, isinYon; Color[] isinC; int isinSira;
        readonly Vector3[] isinNokta = new Vector3[2];
        Transform[] kiv; Material[] kivM; Vector3[] kivV; float[] kivT; Color[] kivC; bool[] kivTint; int kivSira;
        System.Random rnd = new System.Random(17);
        Transform flas; Material flasM; float flasT, flasGuc; bool flasTint; static readonly int TINT = Shader.PropertyToID("_TintColor");
        UIDocument etiketDoc; VisualElement etiketKap, etiketKutu; Label etiketAd, etiketMuk; float etiketT; bool etiketKuruldu;

        public static His Build(Transform parent, Transform dinleyici)
        {
            var g = new GameObject("his"); g.transform.SetParent(parent, false); var h = g.AddComponent<His>();
            h.titresim = Yerel.Titresim();   // iOS: UIKit darbeleri; başka yerde boş
            h.kaynak = new AudioSource[KAYNAK_N];
            for (int i = 0; i < KAYNAK_N; i++) { var s = dinleyici.gameObject.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0f; h.kaynak[i] = s; }
            h.Sentezle();
            h.ugultuK = dinleyici.gameObject.AddComponent<AudioSource>(); h.ugultuK.playOnAwake = false; h.ugultuK.spatialBlend = 0f; h.ugultuK.loop = true; h.ugultuK.clip = h.cUgultu; h.ugultuK.volume = 0f;
            var duz = Kit.FlatQuad(); var ring = Kit.RingTex(64, .16f);
            h.halka = new Transform[HALKA_N]; h.halkaM = new Material[HALKA_N]; h.halkaT = new float[HALKA_N]; h.halkaOmur = new float[HALKA_N]; h.halkaBoy = new float[HALKA_N]; h.halkaC = new Color[HALKA_N];
            for (int i = 0; i < HALKA_N; i++)
            {
                h.halkaM[i] = Kit.Clear(Color.white, ring);
                var o = Kit.MeshObj("halka", g.transform, duz, h.halkaM[i]); h.halka[i] = o.transform; o.SetActive(false);
            }
            h.isin = new LineRenderer[ISIN_N]; h.isinT = new float[ISIN_N]; h.isinBoy = new float[ISIN_N]; h.isinBas = new Vector3[ISIN_N]; h.isinYon = new Vector3[ISIN_N]; h.isinC = new Color[ISIN_N];
            var isinEgri = new AnimationCurve(new Keyframe(0f, .15f), new Keyframe(.75f, 1f), new Keyframe(1f, .05f));   // çıkışta ince, öne doğru kalın, ucu sivri
            for (int i = 0; i < ISIN_N; i++)
            {
                var o = new GameObject("isin"); o.transform.SetParent(g.transform, false); var lr = o.AddComponent<LineRenderer>();
                lr.useWorldSpace = true; lr.positionCount = 2; lr.widthCurve = isinEgri; lr.widthMultiplier = ISIN_EN;
                lr.sharedMaterial = Kit.Additive(Color.white); lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; lr.receiveShadows = false;
                lr.numCapVertices = 2; lr.enabled = false; h.isin[i] = lr;
            }
            var kivTex = Kit.RadialTex(32);
            h.kiv = new Transform[KIV_N]; h.kivM = new Material[KIV_N]; h.kivV = new Vector3[KIV_N]; h.kivT = new float[KIV_N]; h.kivC = new Color[KIV_N]; h.kivTint = new bool[KIV_N];
            for (int i = 0; i < KIV_N; i++)
            {
                h.kivM[i] = Kit.Additive(Color.clear, kivTex); h.kivTint[i] = h.kivM[i].HasProperty(TINT);
                var o = Kit.MeshObj("kivilcim", g.transform, duz, h.kivM[i]); h.kiv[i] = o.transform; o.SetActive(false);
            }
            // Tür tabloları (Vurus sırası: Guvenli, Topspin, Sert, Slice, Kisa, Lob, Vole, Smac, Servis).
            h.turSes = new[] { h.cVurus, h.cTopspin, h.cSert, h.cSlice, h.cDrop, h.cLob, h.cVole, h.cSmac, h.cServis };
            h.turTit = new[] { Tit.Hafif, Tit.Orta, Tit.Guclu, Tit.Hafif, Tit.Hafif, Tit.Hafif, Tit.Orta, Tit.Guclu, Tit.Orta };
            h.turRenk = TUR_RENK;
            var eg = new GameObject("vurus_etiketi"); eg.SetActive(false); eg.transform.SetParent(g.transform, false);
            h.etiketDoc = eg.AddComponent<UIDocument>(); h.etiketDoc.panelSettings = Hud.Panel(); h.etiketDoc.sortingOrder = 1; eg.SetActive(true);
            return h;
        }

        // ---------- olay → üç kanal ----------
        public void Isle(Match M)
        {
            M.hitStopKapali = hareketAzalt;   // donma ve ek ağır çekim Core'da; Hareketi Azalt'ta kapalı
            UgultuHedefle(M); CekimSes(M);
            if (hud != null && M.faz == Faz.Ralli && M.ralli >= KOC_RALLI) hud.Koc(4, KOC_DROP);
            for (int i = 0; i < M.evN; i++)
            {
                var e = M.ev[i]; bool ben = e.taraf == 0; var p = Kit.W(e.x, e.y, e.z) + (e.tip == Ev.Servis ? SporcuView.ServisOn(e.taraf) : Vector3.zero);
                if (hud != null) Koc(e, ben);
                switch (e.tip)
                {
                    case Ev.Vurus:
                        if (ben && !e.mukemmel) muSeri = 0;   // seri yalnız mükemmel olmayan kendi vuruşumda biter (sayı arası sürer)
                        VurusCal(e, ben, p);
                        // Erken / Geç (2026-12-10, yasin: "tam ne zaman vurmalıyım oyuncu bunu anlayabilmeli"): zamanlama cezası
                        // başladığında (|fark| > ZAMAN_KOTU) yön yazıyla söylenir; oyuncu bir sonraki vuruşta neyi düzelteceğini bilir.
                        if (ben && !e.mukemmel && !float.IsNaN(e.zamanlama) && Mathf.Abs(e.zamanlama) > Match.ZAMAN_KOTU) Etiket(e.vurus, false, e.zamanlama < 0f ? "Erken" : "Geç", e.kavis, e.falso);
                        // Zayıf vuruşun nedeni (2026-12-13): zamanlama iyiyse kalitenin baskın cezası (Uzandın, Koşarken, Zorlandın...).
                        else if (ben && e.neden != null) Etiket(e.vurus, false, e.neden, e.kavis, e.falso);
                        break;
                    case Ev.Servis: ServisRadar(e, ben); Cal(cServis, (.75f + .25f * Mathf.Clamp01(e.guc)) * (ben ? 1f : RAKIP_SES), .9f + .25f * Mathf.Clamp01(e.guc)); titresim.Titret(ben ? (e.guc > .85f ? Tit.Guclu : Tit.Orta) : Tit.Hafif); Halka(p, Color.white, .8f, .25f); break;
                    case Ev.Sekme: Sekme(e); break;
                    case Ev.File: Cal(cFile, .9f, 1f); titresim.Titret(Tit.Orta); if (kort != null) kort.Darbele(e.x, e.z, e.hiz, e.vy, e.guc > .5f, hareketAzalt ? .3f : 1f); Halka(p, Kit.Hex("#ffb0a0"), .7f, .3f); break;
                    case Ev.Bant: Cal(cBant, .8f, 1f); titresim.Titret(Tit.Hafif); if (kort != null) kort.Darbele(e.x, e.z, e.hiz, e.vy, true, hareketAzalt ? .3f : 1f); Halka(p, Kit.Hex("#fff2a0"), .5f, .25f); break;
                    case Ev.Hata: Cal(cHata, .8f, 1f); titresim.Titret(Tit.Orta); Halka(p, Kit.Hex("#ff6a5a"), .9f, .4f); if (hud != null) hud.Vurgu(); break;
                    case Ev.CiftHata: Cal(cHata, .9f, .8f); titresim.Titret(Tit.Guclu); Halka(p, Kit.Hex("#ff6a5a"), 1.2f, .45f); if (hud != null) hud.Vurgu(); break;
                    case Ev.Let: Cal(cLet, .7f, 1f); titresim.Titret(Tit.Hafif); Halka(p, Kit.Hex("#fff2a0"), .9f, .4f); if (hud != null) hud.Vurgu(); break;
                    case Ev.Disari: Cal(cDisari, .8f, 1f); titresim.Titret(Tit.Orta); Halka(Kit.W(e.x, e.y, .02f), Kit.Hex("#ff6a5a"), 1f, .45f); break;
                    case Ev.Yetisemedi: Cal(cKacti, .6f, 1f); titresim.Titret(Tit.Hafif); Halka(p, new Color(.8f, .8f, .8f), .8f, .4f); break;
                    case Ev.Ace: Cal(cAce, .9f, 1f); titresim.Titret(Tit.Guclu); Halka(p, Kit.Hex("#ffd84a"), 1.4f, .5f); Sars(.12f); break;
                    case Ev.Mukemmel:
                        if (ben)
                        {
                            Cal(cMukemmel, .6f, 1f); titresim.Titret(Tit.Basari); HalkaGuclendir(p, MUK_HALKA, 1.1f, .35f); Sars(.05f); Flas(FLAS_MUKEMMEL);
                            muSeri = Mathf.Min(muSeri + 1, MUK_SERI.Length - 1);
                            // Mükemmel servis: radar yazısı (tür + hız) kalır, altına yalnız "Mükemmel" gelir.
                            if (e.vurus == Core.Vurus.Servis) { DilKontrol(); EtiketNot(MUK_SERI[muSeri], MUK_RENK); } else Etiket(e.vurus, true, null, e.kavis, e.falso);
                        }
                        else HalkaGuclendir(p, MUK_HALKA, .8f, .3f);   // rakibin kusursuz teması: yalnız halka (ses/titreşim benim anlarıma)
                        break;
                    case Ev.Atis: Cal(cSavur, ben ? .22f : .1f, 1.35f); if (ben) titresim.Titret(Tit.Hafif); break;   // top atışı: kısa hava sesi + hafif darbe (görsel: top yükselir, halka)
                    // Fileye çıkış (2026-12-12): oyuncu neden öne koştuğunu bilsin. Benim çıkışımda etiket + hafif titreşim; rakipte yalnız etiket yok, koşusu görünür.
                    case Ev.FileCikis: if (ben) { titresim.Titret(Tit.Hafif); Etiket(e.vurus, false, "Fileye çıkış"); } break;
                    // Süper vuruş (2026-12-12): güç çubuğu dolunca gelen sert vuruş. Üç kanal: kalın ses, güçlü titreşim, flaş + sarsıntı + etiket.
                    case Ev.Super: Cal(cMukemmel, .8f, .7f); titresim.Titret(Tit.Guclu); HalkaGuclendir(p, SUPER_HALKA, 1.5f, .4f); Sars(.1f); Flas(FLAS_SMAC); Etiket(e.vurus, false, "Süper vuruş"); break;
                    case Ev.Savur: Cal(cSavur, .35f, 1f); titresim.Titret(Tit.Hafif); break;   // boş savurma: hava sesi + hafif darbe (görsel: SporcuView savurması)
                    case Ev.Split: Cal(cSplit, ben ? .25f : .12f, ben ? 1f : .9f); if (ben) titresim.Titret(Tit.Hafif); break;   // görsel: PlayerView sıçraması
                    case Ev.Sayi: if (kort != null) kort.IzleriSoldur(); Cal(ben ? cKazan : cKaybet, .7f, 1f); titresim.Titret(ben ? Tit.Basari : Tit.Hata); if (hud != null) { hud.Vurgu(); hud.SkorBandi(M, e.taraf, 0); } Seyirci(M, ben, 0); break;
                    case Ev.Oyun: case Ev.Set: Cal(cOyun, .8f, e.tip == Ev.Set ? .85f : 1f); titresim.Titret(ben ? Tit.Basari : Tit.Orta); if (hud != null) { hud.Vurgu(); hud.SkorBandi(M, e.taraf, e.tip == Ev.Set ? 2 : 1); } Seyirci(M, ben, e.tip == Ev.Set ? 2 : 1); if (ben) Sars(.06f); break;
                    case Ev.MacSonu: Cal(ben ? cMac : cKaybet, 1f, ben ? 1f : .8f); titresim.Titret(ben ? Tit.Basari : Tit.Hata); if (hud != null) hud.Vurgu(); Seyirci(M, ben, 3); if (ben) Sars(.1f); break;
                }
            }
        }

        // Vuruş: ses, titreşim ve halka türden; düzey ve perde normalize güçten (e.guc = çıkış hızı / 42 m/s).
        void VurusCal(GameEvent e, bool ben, Vector3 p)
        {
            int t = Mathf.Clamp((int)e.vurus, 0, turSes.Length - 1); float g = Mathf.Clamp01(e.guc);
            Cal(turSes[t], (.6f + .4f * g) * (ben ? 1f : RAKIP_SES), .9f + .2f * g);
            titresim.Titret(ben ? turTit[t] : Tit.Hafif);
            bool smac = e.vurus == Core.Vurus.Smac, sert = smac || e.vurus == Core.Vurus.Sert;
            Halka(p, turRenk[t], (sert ? .75f : .5f) + .3f * g, sert ? .26f : .22f);
            if (ben && smac) { Flas(FLAS_SMAC); Sars(.08f); }
            // Güçlü darbe: yalnız benim sert, smaç, mükemmel ve süper vuruşumda (rakipte ekran sakin kalır).
            if (ben && (sert || e.mukemmel || e.super))
            {
                var c = e.super ? SUPER_HALKA : e.mukemmel && !sert ? MUK_HALKA : turRenk[t];
                float yat = Mathf.Sqrt(e.vx * e.vx + e.vy * e.vy), dik = yat * Mathf.Tan(Mathf.Clamp(e.aci, -60f, 60f) * Mathf.Deg2Rad);
                var yon = new Vector3(e.vx, dik, -e.vy);   // Core (vx, vy, vz) → dünya (vx, vz, −vy), Kit.W ile aynı eksen
                if (yon.sqrMagnitude < 1e-4f) yon = Vector3.back; else yon.Normalize();
                Isin(p, yon, c, smac || e.super ? ISIN_SMAC : ISIN_BOY);
                if (!hareketAzalt) Kivilcim(p, yon, c, smac || e.super ? KIV_SMAC : KIV_PATLAMA);
            }
            // Tür adı bir kez: parmak üstünde göründüyse üst etiket yok. Mükemmelde etiket Mukemmel olayıyla gelir (aynı karede).
            if (ben && !e.mukemmel && !e.super && (onizle == null || !onizle.AdGosterdi(e.vurus))) Etiket(e.vurus, false, null, e.kavis, e.falso);
        }

        // Işın: temas noktasından topun çıkış yönüne uzayan, ISIN_SURE'de sönen ışık çizgisi.
        void Isin(Vector3 p, Vector3 yon, Color c, float boy)
        {
            int i = isinSira; isinSira = (isinSira + 1) % ISIN_N;
            isinBas[i] = p; isinYon[i] = yon; isinBoy[i] = hareketAzalt ? boy * .6f : boy; isinT[i] = ISIN_SURE; isinC[i] = c; isin[i].enabled = true;
        }

        // Kıvılcım: çıkış yönünde koni + rastgele saçılım; yerçekimiyle düşer, küçülerek söner.
        void Kivilcim(Vector3 p, Vector3 yon, Color c, int n)
        {
            for (int k = 0; k < n; k++)
            {
                int i = kivSira; kivSira = (kivSira + 1) % KIV_N;
                var r = new Vector3((float)rnd.NextDouble() * 2f - 1f, (float)rnd.NextDouble() * 1.4f - .2f, (float)rnd.NextDouble() * 2f - 1f);
                kivV[i] = (yon * .7f + r * .6f) * (KIV_HIZ * (.6f + .6f * (float)rnd.NextDouble()));
                kivT[i] = KIV_OMUR * (.7f + .3f * (float)rnd.NextDouble()); kivC[i] = Color.Lerp(c, Color.white, .35f);
                kiv[i].localPosition = p; kiv[i].gameObject.SetActive(true);
            }
        }

        // Sekme: zemin sesi, iz ve toz. Düzey çarpma hızından (30 m/s ≈ tam).
        void Sekme(GameEvent e)
        {
            string id = e.zemin != null ? e.zemin.id : "hard"; float g = Mathf.Clamp01(e.hiz / 30f);
            var c = id == "clay" ? cSekmeToprak : id == "grass" ? cSekmeCim : cSekme;
            Cal(c, .3f + .6f * g, .92f + .16f * g);
            titresim.Titret(Tit.Hafif);
            if (kort != null) kort.Sekme(e.x, e.y, e.vx, e.vy, e.hiz);
            // Çizgi kararı (2026-12-13, yasin: "muhteşem vuruşu nasıl yapacağını bilebilmeli oyuncu"): ilk sekme çizgiye
            // CIZGI_YAKIN'dan yakınsa ne kadar içeride / dışarıda olduğu söylenir. Kaçan topu oyuncu "biraz kısalt" diye okur.
            // Değer Core'dan (GameEvent.cizgi, Court.SahaPayi/KarePayi), His hesaplamaz. Dizgeler önceden üretilmiş: ayırma yok.
            if (!float.IsNaN(e.cizgi) && e.cizgi > -CIZGI_YAKIN && e.cizgi < CIZGI_ICERI)
            {
                int cm = Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(e.cizgi) * 100f), 1, CIZGI_CM.Length - 1);
                DilKontrol(); if (e.cizgi < 0f) EtiketYaz("Aut", CIZGI_CM[cm], CIZGI_RENK); else EtiketYaz("Çizgide", "İçeride", MUK_RENK);
            }
        }

        // Koç ipuçları (2026-12-13): yeri geldiği ilk anda, her biri bir kez (Hud.Koc kalıcı bayrakla tutar). Metin vuruşun
        // gerçek kuralından (VurusTablo.Hareket / Sec, Match zamanlama ve kalite), oyuncu ne yapacağını tek cümlede okur.
        const int KOC_RALLI = 6, KOC_SERVIS = 3; int benServis;
        const string KOC_ZAMAN = "Mükemmel vuruş: halka topa kapandığı an parmağını kaldır. Erken yazarsa bekle, Geç yazarsa daha önce kaydır.";
        const string KOC_SMAC = "Yüksek top geliyor: düşmeden hızlı kaydır, smaç vurursun.";
        const string KOC_LOB = "Rakip filede: yukarı it, bırakmadan önce bir an dur; lob başının üstünden geçer.";
        const string KOC_SLICE = "Servisi yana kaydırırsan slice servis olur: top sekince kortun dışına kaçar.";
        const string KOC_DROP = "Kısa kaydır: drop filenin dibine düşer, arkadaki rakip yetişemez.";
        const string KOC_KALITE = "Topun yanına erken git: koşarken ya da uzanarak vurulan top zayıf gider ve mükemmel olmaz.";
        void Koc(GameEvent e, bool ben)
        {
            switch (e.tip)
            {
                case Ev.Vurus:
                    if (ben && !e.mukemmel && !float.IsNaN(e.zamanlama) && Mathf.Abs(e.zamanlama) > Match.ZAMAN_KOTU) hud.Koc(0, KOC_ZAMAN);
                    else if (ben && e.neden != null) hud.Koc(5, KOC_KALITE);
                    else if (!ben && e.vurus == Core.Vurus.Lob) hud.Koc(1, KOC_SMAC);
                    break;
                case Ev.FileCikis: if (!ben) hud.Koc(2, KOC_LOB); break;
                case Ev.Servis: if (ben && e.servisK == 0 && ++benServis >= KOC_SERVIS) hud.Koc(3, KOC_SLICE); break;
            }
        }

        // Servis radarı (2026-12-13): servis türü ve hızı ("Slice servis · 178 km/sa"). Oyuncu kick / slice / düz servisi
        // ayırdığını ve hızını görür. Tür GameEvent.servisK'den (Core), hız e.hiz (m/s) × 3,6. Dizgeler ilk kullanımda bir kez
        // kurulur ve saklanır (aynı tür ve hız yeniden yazılmaz; kare başına ayırma yok).
        void ServisRadar(GameEvent e, bool ben)
        {
            int k = Mathf.Clamp(e.servisK, 0, 2), kmh = Mathf.Clamp(Mathf.RoundToInt(e.hiz * 3.6f), 0, RADAR_MAX);
            DilKontrol(); var s = radar[k, kmh]; if (s == null) { s = Dil.F("{0} · {1} km/sa", Dil.T(SERVIS_AD[k]), kmh); radar[k, kmh] = s; }
            EtiketYaz(s, ben ? null : "Rakip", NOT_RENK);
        }

        void Flas(float guc) { flasGuc = Mathf.Max(flasGuc * (flasT / FLAS_SURE), hareketAzalt ? Mathf.Min(guc, FLAS_AZALT) : guc); flasT = FLAS_SURE; }

        // Tür etiketi (yalnız benim vuruşum, güvenli hariç). Metinler sabit dizgeler (VurusTablo.Ad): ayırma yok.
        static readonly Color MUK_RENK = new Color(1f, .847f, .29f), NOT_RENK = new Color(.96f, .945f, .906f), CIZGI_RENK = new Color(1f, .55f, .48f);
        public const float CIZGI_YAKIN = .30f, CIZGI_ICERI = .04f; const int RADAR_MAX = 260;
        static string[] CIZGI_CM = CizgiDizge(), MUK_SERI = SeriDizge(); static readonly string[] SERVIS_AD = { "Düz servis", "Kick servis", "Slice servis" };
        static string[] CizgiDizge() { var a = new string[31]; for (int i = 1; i < a.Length; i++) a[i] = Dil.F("{0} cm dışarıda", i); return a; }
        // Mükemmel serisi (2026-12-13): üst üste mükemmel vuruşlar "Mükemmel ×3" olur; oyuncu tutarlılığını sayıyla görür.
        static string[] SeriDizge() { var a = new string[21]; a[0] = a[1] = Dil.T("Mükemmel"); for (int i = 2; i < a.Length; i++) a[i] = Dil.F("Mükemmel ×{0}", i); return a; }
        readonly string[,] radar = new string[3, RADAR_MAX + 1]; int muSeri;
        // Dil (2026-12-18): önbellekli dizgeler (cm, seri, radar) dil değişince bir kez yeniden kurulur; tek tek etiketler yazılırken Dil.T.
        static int hisSurum;
        void DilKontrol()
        {
            if (hisSurum == Dil.Surum) return; hisSurum = Dil.Surum;
            CIZGI_CM = CizgiDizge(); MUK_SERI = SeriDizge(); System.Array.Clear(radar, 0, radar.Length);
        }
        public int MukemmelSeri { get { return muSeri; } }
        void Etiket(Core.Vurus v, bool muk, string not = null, float kavis = 0f, float falso = 0f)
        {
            if (v == Core.Vurus.Guvenli && !muk && not == null) return;
            if (!etiketKuruldu) EtiketKur(); if (!etiketKuruldu) return;
            DilKontrol(); etiketAd.text = Dil.T(VurusTablo.Ad(v, kavis, falso)); etiketMuk.text = muk ? MUK_SERI[muSeri] : Dil.T(not); etiketMuk.style.color = muk ? MUK_RENK : NOT_RENK;
            etiketMuk.style.display = muk || not != null ? DisplayStyle.Flex : DisplayStyle.None;
            etiketT = ETIKET_SURE; etiketKutu.style.display = DisplayStyle.Flex;
        }
        // Serbest etiket: üst satır ve alt not doğrudan (çizgi kararı, servis radarı). Dizgeler çağıranın sabitlerinden.
        void EtiketYaz(string ad, string not, Color notRenk)
        {
            if (!etiketKuruldu) EtiketKur(); if (!etiketKuruldu) return;
            etiketAd.text = Dil.T(ad); etiketMuk.text = Dil.T(not); etiketMuk.style.color = notRenk;
            etiketMuk.style.display = not != null ? DisplayStyle.Flex : DisplayStyle.None;
            etiketT = ETIKET_SURE; etiketKutu.style.display = DisplayStyle.Flex;
        }
        // Yalnız alt notu değiştirir (üst satır aynı karede yazılmış olanda kalır).
        void EtiketNot(string not, Color renk)
        {
            if (!etiketKuruldu) EtiketKur(); if (!etiketKuruldu) return;
            etiketMuk.text = Dil.T(not); etiketMuk.style.color = renk; etiketMuk.style.display = DisplayStyle.Flex;
            etiketT = ETIKET_SURE; etiketKutu.style.display = DisplayStyle.Flex;
        }
        void EtiketKur()
        {
            if (etiketDoc == null || etiketDoc.rootVisualElement == null) return;
            var r = etiketDoc.rootVisualElement; r.pickingMode = PickingMode.Ignore;
            r.style.position = Position.Absolute; r.style.left = 0f; r.style.right = 0f; r.style.top = 0f; r.style.bottom = 0f;
            var kap = new VisualElement(); kap.pickingMode = PickingMode.Ignore; kap.style.position = Position.Absolute;
            kap.style.left = 0f; kap.style.right = 0f; kap.style.top = Length.Percent(ETIKET_UST * 100f); kap.style.alignItems = Align.Center; r.Add(kap); etiketKap = kap;
            etiketKutu = new VisualElement(); etiketKutu.pickingMode = PickingMode.Ignore; etiketKutu.style.alignItems = Align.Center;
            etiketKutu.style.backgroundColor = new Color(.06f, .08f, .11f, .72f);
            float k = Hud.Pt(12); etiketKutu.style.borderTopLeftRadius = etiketKutu.style.borderTopRightRadius = etiketKutu.style.borderBottomLeftRadius = etiketKutu.style.borderBottomRightRadius = k;
            etiketKutu.style.paddingTop = etiketKutu.style.paddingBottom = Hud.Pt(6); etiketKutu.style.paddingLeft = etiketKutu.style.paddingRight = Hud.Pt(16);
            etiketAd = new Label(); etiketAd.pickingMode = PickingMode.Ignore; etiketAd.style.color = Color.white; etiketAd.style.fontSize = Hud.Pt(26);
            etiketAd.style.unityFontStyleAndWeight = FontStyle.Bold; etiketAd.style.unityTextAlign = TextAnchor.MiddleCenter;
            etiketMuk = new Label(); etiketMuk.pickingMode = PickingMode.Ignore; etiketMuk.text = Dil.T("Mükemmel"); etiketMuk.style.color = Kit.Hex("#ffd84a");
            etiketMuk.style.fontSize = Hud.Pt(17); etiketMuk.style.unityTextAlign = TextAnchor.MiddleCenter;
            etiketKutu.Add(etiketAd); etiketKutu.Add(etiketMuk); etiketKutu.style.display = DisplayStyle.None; kap.Add(etiketKutu);
            etiketKuruldu = true; if (hud != null) hud.cizgiEtiket = etiketKutu;
        }
        // Etiket konumu (2026-12-18, yasin: "Yazıyı bandın altına indir"; kural: "Ekranda üst üste binen göstergeler olmasın"):
        // normalde ekranın %34'ünde; skor bandı açıkken bandın alt kenarının ETIKET_ARALIK pt altına iner (bant kapanınca geri).
        // Bant tablonun altına indiğinden (Hud.BantYerlestir) çizgi kararı ("Aut / 23 cm dışarıda") bantla aynı anda çıkıyordu.
        public const float ETIKET_UST = .34f, ETIKET_ARALIK = 8f; float etiketYer = -1f;
        void EtiketYerlestir()
        {
            if (!etiketKuruldu || etiketKap == null) return;
            var r = etiketDoc.rootVisualElement; float h = r.layout.height; if (!(h > 1f)) return;
            float ust = h * ETIKET_UST, ba = hud != null ? hud.BantAltY : -1f;
            if (ba > 0f) ust = Mathf.Max(ust, ba - r.worldBound.yMin + Hud.Pt(ETIKET_ARALIK));
            if (etiketT < ETIKET_SURE - 1e-4f && ust < etiketYer) ust = etiketYer;   // bir gösterim içinde yalnız aşağı (bant kapanınca zıplamaz)
            if (Mathf.Abs(ust - etiketYer) > .5f) { etiketYer = ust; etiketKap.style.top = ust; }
        }
        // Ekran turu için: çizgi kararı etiketini elle göster (bantla aynı anda ölçülsün).
        public void CizgiEtiketDene(int cm) { EtiketYaz("Aut", CIZGI_CM[Mathf.Clamp(cm, 1, CIZGI_CM.Length - 1)], CIZGI_RENK); }

        // Soluk sesi (2026-12-24, Core/Nefes.cs): nefes azaldıkça duyulan alış ve veriş; yalnız ses, bedene ve kliplere dokunmaz. Tempo dinçken
        // ~0,35 Hz (dakikada 21), nefes bitince ~0,95 Hz (57). Dinçken sessiz; rakibinki RAKIP_SOLUK katı. Vuruş ve seyircinin altında kalır.
        public const float SOLUK_SES = .34f, RAKIP_SOLUK = .4f, SOLUK_BAS = .85f, SOLUK_ESIK = .12f, SOLUK_HZ0 = .35f, SOLUK_HZ1 = .95f, SOLUK_AL = .4f;
        readonly float[] solukFaz = new float[2], solukGuc = new float[2];
        public void Soluk(Match M, float dt, bool erkekBen, bool erkekRakip)
        {
            for (int t = 0; t < 2; t++)
            {
                solukGuc[t] += ((M.Antrenman ? 0f : Mathf.Clamp01((SOLUK_BAS - M.Nefes(t)) / SOLUK_BAS)) - solukGuc[t]) * (1f - Mathf.Exp(-3f * dt)); float once = solukFaz[t], f = once + Mathf.Lerp(SOLUK_HZ0, SOLUK_HZ1, solukGuc[t]) * dt; int olay = 0;
                if (f >= 1f) { f -= 1f; olay = 1; } else if (once < SOLUK_AL && f >= SOLUK_AL) olay = 2; solukFaz[t] = f;
                float g = (solukGuc[t] - SOLUK_ESIK) / (1f - SOLUK_ESIK); if (olay == 0 || g <= 0f) continue; bool al = olay == 1;
                Cal(al ? cSolukAl : cSolukVer, SOLUK_SES * (t == 0 ? 1f : RAKIP_SOLUK) * (al ? .55f : 1f) * (.25f + .75f * g), .92f + .16f * g + ((t == 0 ? erkekBen : erkekRakip) ? 0f : .14f));
            }
        }

        public void Tik() { if (cTik != null) Cal(cTik, .22f, 1f); titresim.Titret(Tit.Hafif); }
        // Tanıtım videosu (VideoTuru, yalnız -tsvideo): çalınan her klibi kayda bildirir; normal oyunda null, hiçbir şey yapmaz.
        internal static System.Action<AudioClip, float, float> SesKaydi;
        void Cal(AudioClip c, float vol, float pitch)
        {
            if (SesKaydi != null) SesKaydi(c, vol, pitch);
            var s = kaynak[kaynakSira]; kaynakSira = (kaynakSira + 1) % KAYNAK_N;
            s.pitch = pitch; s.volume = vol; s.clip = c; s.Play();
        }
        // Seyirci (2026-12-17, yasin: sayı sonrası "çok sessiz oluyor sıkıcı olabilir"; seçim: "Seyirci ve skor bandı"). Her sayıda alkış,
        // gücü sayının değerinden: ralli uzadıkça artar, ace'te yükselir; rakibin sayısında kibar (daha kısık). Oyun, set, maç ve uzun
        // rallide alkışın üstüne coşku (kalabalık "yeee") gelir. Sesler sentez (Sentezle: cAlkis, cCoskun); süreleri servisin altında söner.
        // Perde her sayıda biraz oynar: aynı alkış art arda tekrar gibi duyulmasın. tur: 0 sayı, 1 oyun, 2 set, 3 maç.
        public const float ALKIS_TABAN = .3f, ALKIS_RALLI = .04f, ALKIS_TAVAN = .75f, ALKIS_RAKIP = .55f;
        int seyirciKare = -1; float seyirciGuc;
        void Seyirci(Match M, bool ben, int tur)
        {
            if (M.Antrenman) return;   // antrenmanda tribün yok sayılır (top makinesi)
            float v = Mathf.Clamp(ALKIS_TABAN + ALKIS_RALLI * M.ralli, ALKIS_TABAN, ALKIS_TAVAN);
            if (M.UzunRalli) v = Mathf.Max(v, ALKIS_UZUN);   // uzun ralli (aşağıdaki uğultu notu): tribün ayağa kalkar
            for (int i = 0; i < M.evN; i++) if (M.ev[i].tip == Ev.Ace) v = Mathf.Max(v, .85f);
            // 2026-12-17: alınan break puanının oyunu set gibi coşkulu (önemli sayı; Match.SonKritik). Set ve maç zaten yüksek.
            if (tur == 1 && M.SonKritikAlindi && M.SonKritik == Kritik.Break) tur = 2;
            if (tur >= 1) v = Mathf.Max(v, tur == 1 ? .8f : 1f);
            if (!ben) v *= ALKIS_RAKIP;
            float perde = .94f + .12f * UnityEngine.Random.value;
            if (Time.frameCount != seyirciKare) { seyirciKare = Time.frameCount; seyirciGuc = 0f; }
            if (v > seyirciGuc + .05f) { Cal(cAlkis, v, perde); seyirciGuc = v; }   // aynı karede sayı + oyun: alkış bir kez, güçlüsü
            float c = tur == 3 ? (ben ? 1f : .35f) : tur == 2 ? .75f : tur == 1 ? .55f : M.UzunRalli ? COSKU_UZUN : M.ralli >= Hud.RALLI_UZUN ? .45f : 0f;
            if (M.UzunRalli && tur >= 1 && tur < 3) c = Mathf.Max(c, COSKU_UZUN);
            if (!ben) c *= ALKIS_RAKIP;
            if (c > 0f) Cal(cCoskun, c, perde);
        }
        // Uzun ralli uğultusu (2026-12-17, yasin: "10 vuruşu geçen rallilerde ... seyirci sesi yükselsin"). Match.UzunRalli açılınca
        // (görünen sayaç 10'u geçti) tribünden sürekli bir uğultu yükselir ve her karşılıkla biraz daha artar (UGULTU_ADIM, tavan
        // UGULTU_TAVAN); sayı bitince alkış ve coşku bu rallide en güçlü düzeyden (ALKIS_UZUN, COSKU_UZUN) çalar, uğultu .7 sn'de söner.
        // Kendi kaynağı (döngü) var: vuruş sesleri havuzu (KAYNAK_N) bunu kesmez. Duraklatınca (Isle çağrılmaz) ve antrenmanda susar.
        public const float UGULTU_TABAN = .28f, UGULTU_ADIM = .05f, UGULTU_TAVAN = .6f, UGULTU_YUKSEL = .9f, UGULTU_SON = 1.4f, ALKIS_UZUN = .9f, COSKU_UZUN = .8f;
        // Maç sonu çekimi (2026-12-22, Game/SonCekim.cs): sesi de plan kurar. Son topta alkış ve coşku zaten çalar (Seyirci); sevinç
        // sürerken tribün uğultusu altta kalır, kahraman planının kesmesinde ikinci coşku, finalde selamda uzun alkış gelir. Kaybedince
        // uğultu kısık, kendi oyuncuma kesilince kısa bir saygı alkışı. Kesmede tür / çizgi etiketi kapanır: yüzün üstünde yazı kalmasın.
        public const float UGULTU_KAZANC = .42f, UGULTU_KAYIP = .18f; SonPlan cekim;
        void CekimSes(Match M)
        {
            var p = SonCekim.Plan(M); if (p == cekim) return; cekim = p; if (p == SonPlan.Genel) return;
            if (etiketT > 0f) { etiketT = 0f; if (etiketKuruldu) etiketKutu.style.display = DisplayStyle.None; }
            if (p == SonPlan.Kahraman) { Cal(cCoskun, 1f, 1.05f); Cal(cAlkis, .85f, .97f); titresim.Titret(Tit.Orta); }
            else if (p == SonPlan.Selam) { Cal(cAlkis, 1f, .93f); Cal(cCoskun, .7f, .92f); }
            else if (p == SonPlan.Kaybeden) Cal(cAlkis, .35f, .92f);
        }
        AudioSource ugultuK; AudioClip cUgultu; float ugultuHedef; int ugultuKare = -1;
        // Ekran turu: çizgi/tür etiketi kabının üst kenarı (panel pikseli; etiket gizliyken de yeri sabit, ekranın %34'ü).
        public Rect EtiketAlan { get { return etiketKutu != null && etiketKutu.resolvedStyle.display != DisplayStyle.None ? etiketKutu.worldBound : Rect.zero; } }
        public float EtiketUst { get { return etiketKutu != null && etiketKutu.parent != null ? etiketKutu.parent.worldBound.yMin : float.NaN; } }
        public float Ugultu { get { return ugultuK != null && ugultuK.isPlaying ? ugultuK.volume : 0f; } }   // ekran turu ölçer
        void UgultuHedefle(Match M)
        {
            ugultuKare = Time.frameCount;
            ugultuHedef = !M.Antrenman && M.faz == Faz.Ralli && M.UzunRalli ? Mathf.Min(UGULTU_TAVAN, UGULTU_TABAN + UGULTU_ADIM * (M.ralli - Match.UZUN_RALLI))
                : M.faz == Faz.Ara && M.MacSonuT >= 0f ? (M.skor.MacKazanan == 0 ? UGULTU_KAZANC : UGULTU_KAYIP) : 0f;
        }
        void UgultuIlerle(float dt)
        {
            if (ugultuK == null) return;
            float h = Time.frameCount - ugultuKare <= 1 ? ugultuHedef : 0f;   // bu ya da önceki karede Isle yoksa (duraklat, menü) sus
            float v = ugultuK.volume; v = h > v ? Mathf.Min(h, v + UGULTU_YUKSEL * dt) : Mathf.Max(h, v - UGULTU_SON * dt);
            ugultuK.volume = v;
            if (v > .001f && !ugultuK.isPlaying) ugultuK.Play(); else if (v <= .001f && ugultuK.isPlaying) ugultuK.Stop();
        }
        void Sars(float g) { if (!hareketAzalt) Sarsinti = Mathf.Max(Sarsinti, g); }

        void Halka(Vector3 p, Color c, float boy, float omur)
        {
            int i = halkaSira; halkaSira = (halkaSira + 1) % HALKA_N;
            halka[i].localPosition = p; halkaT[i] = 0; halkaOmur[i] = omur; halkaBoy[i] = hareketAzalt ? boy * .6f : boy; halkaC[i] = c;
            halka[i].gameObject.SetActive(true); sonHalka = i; sonHalkaKare = Time.frameCount;
        }
        // Mükemmel / Süper: aynı karede açılan darbe halkası varsa onu çevirir ve büyütür (temasta tek halka); yoksa yeni halka.
        void HalkaGuclendir(Vector3 p, Color c, float boy, float omur)
        {
            int i = sonHalka;
            if (i < 0 || sonHalkaKare != Time.frameCount || !halka[i].gameObject.activeSelf) { Halka(p, c, boy, omur); return; }
            halkaC[i] = c; halkaBoy[i] = Mathf.Max(halkaBoy[i], hareketAzalt ? boy * .6f : boy); halkaOmur[i] = Mathf.Max(halkaOmur[i], omur);
        }

        void Update()
        {
            float dt = Saat.Dt;
            Sarsinti = Mathf.Max(0f, Sarsinti - dt * .6f);
            UgultuIlerle(dt);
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
            // Işın: baştan çıkış yönüne hızla uzar (ilk %40), sonra sabit boyda söner.
            for (int i = 0; i < ISIN_N; i++)
            {
                if (!isin[i].enabled) continue;
                isinT[i] -= dt; if (isinT[i] <= 0f) { isin[i].enabled = false; continue; }
                float u = 1f - isinT[i] / ISIN_SURE, uz = Mathf.Clamp01(u / .4f), a = 1f - Mathf.Clamp01((u - .3f) / .7f);
                isinNokta[0] = isinBas[i]; isinNokta[1] = isinBas[i] + isinYon[i] * (isinBoy[i] * uz); isin[i].SetPositions(isinNokta);
                var c = isinC[i]; c.a = a; isin[i].startColor = c; c.a = a * .9f; isin[i].endColor = c;
            }
            // Kıvılcım: kameraya dönük, yerçekimli, küçülerek söner.
            for (int i = 0; i < KIV_N; i++)
            {
                if (!kiv[i].gameObject.activeSelf) continue;
                kivT[i] -= dt; if (kivT[i] <= 0f) { kiv[i].gameObject.SetActive(false); continue; }
                kivV[i].y -= 9.8f * dt; kiv[i].localPosition += kivV[i] * dt; kiv[i].localRotation = yuz;
                float u = Mathf.Clamp01(kivT[i] / KIV_OMUR), s = KIV_BOY * (.3f + .7f * u); kiv[i].localScale = new Vector3(s, 1, s);
                var c = kivC[i]; c.a = u; if (kivTint[i]) kivM[i].SetColor(TINT, c); else kivM[i].color = c;
            }
            // Parlama: kameranın önünde ekranı kaplayan toplamalı dörtgen (cam GameRoot'ta Build'den sonra atanır: ilk kullanımda kurulur).
            if (flasT > 0f)
            {
                if (flas == null && cam != null)
                {
                    flasM = Kit.Additive(Color.clear); flasTint = flasM.HasProperty(TINT);
                    var o = Kit.MeshObj("flas", cam.transform, Kit.FlatQuad(), flasM); flas = o.transform;
                    flas.localPosition = new Vector3(0f, 0f, cam.nearClipPlane + .02f); flas.localRotation = Quaternion.Euler(-90f, 0f, 0f); flas.localScale = new Vector3(4f, 1f, 4f);
                }
                flasT = Mathf.Max(0f, flasT - dt);
                if (flas != null)
                {
                    float u = flasT / FLAS_SURE; var c = new Color(1f, .97f, .85f, flasGuc * u * u);
                    if (flasTint) flasM.SetColor(TINT, c); else flasM.color = c;
                    flas.gameObject.SetActive(flasT > 0f);
                }
            }
            // Tür etiketi: kısa büyüme (Hareketi Azalt'ta yok) ve sonda solma.
            if (etiketT > 0f && etiketKuruldu)
            {
                EtiketYerlestir();
                etiketT = Mathf.Max(0f, etiketT - dt); float gecen = ETIKET_SURE - etiketT;
                etiketKutu.style.opacity = Mathf.Clamp01(etiketT / .25f);
                float s = hareketAzalt ? 1f : 1f + .15f * Mathf.Clamp01(1f - gecen / .12f);
                etiketKutu.style.scale = new Scale(new Vector3(s, s, 1f));
                if (etiketT <= 0f) etiketKutu.style.display = DisplayStyle.None;
            }
        }

        // ---------- sentez (bir kez) ----------
        void Sentezle()
        {
            cVurus = Klip("vurus", .14f, (t, r) => Gurultu(r) * Mathf.Exp(-60 * t) * .7f + Mathf.Sin(2 * Mathf.PI * 520 * t) * Mathf.Exp(-28 * t) * .6f + Mathf.Sin(2 * Mathf.PI * 1250 * t) * Mathf.Exp(-45 * t) * .25f);
            cServis = Klip("servis", .2f, (t, r) => Gurultu(r) * Mathf.Exp(-40 * t) * .8f + Mathf.Sin(2 * Mathf.PI * 440 * t) * Mathf.Exp(-22 * t) * .7f);
            // Sert kort sekmesi (2026-12-10): keskin "tak" (çok kısa tık) + alçalan gövde + hafif boş kort çınlaması.
            cSekme = Klip("sekme", .14f, (t, r) => Mathf.Sin(2 * Mathf.PI * (190 - 260 * t) * t) * Mathf.Exp(-30 * t) * .8f + Gurultu(r) * Mathf.Exp(-160 * t) * .5f + Mathf.Sin(2 * Mathf.PI * 1100 * t) * Mathf.Exp(-50 * t) * .15f);
            float lp = 0; cFile = Klip("file", .32f, (t, r) => { lp += (Gurultu(r) - lp) * .08f; return lp * Mathf.Exp(-11 * t) * 2.2f; });
            cBant = Klip("bant", .08f, (t, r) => Mathf.Sin(2 * Mathf.PI * 1900 * t) * Mathf.Exp(-70 * t) * .7f);
            cHata = Klip("hata", .42f, (t, r) => Ton(t, 0f, .18f, 330f) + Ton(t, .2f, .2f, 262f));
            cDisari = Klip("disari", .3f, (t, r) => Ton(t, 0f, .26f, 880f) * .8f);
            cLet = Klip("let", .3f, (t, r) => Ton(t, 0f, .12f, 660f) + Ton(t, .14f, .14f, 660f));
            cKazan = Klip("kazan", .36f, (t, r) => Ton(t, 0f, .14f, 523f) + Ton(t, .12f, .22f, 784f));
            cKaybet = Klip("kaybet", .36f, (t, r) => Ton(t, 0f, .14f, 392f) + Ton(t, .12f, .22f, 294f));
            cOyun = Klip("oyun", .6f, (t, r) => Ton(t, 0f, .16f, 523f) + Ton(t, .14f, .16f, 659f) + Ton(t, .28f, .3f, 784f));
            cMac = Klip("mac", 1f, (t, r) => Ton(t, 0f, .2f, 523f) + Ton(t, .18f, .2f, 659f) + Ton(t, .36f, .2f, 784f) + Ton(t, .54f, .45f, 1046f));
            // Alkış (2026-12-17): saniyede ~260 el çırpışı (her biri ~6 ms sönen, yüksek geçirilmiş gürültü patlaması); yoğunluk .09 sn'de
            // dolar, .5 sn'den sonra söner (~1,8 sn'de sessiz). Coşku: 280 Hz–1,1 kHz bantlı gürültü, yavaş dalgalanan kalabalık sesi.
            float ae = 0, alp = 0, abp = 0; cAlkis = Klip("alkis", 1.9f, (t, r) => { float zarf = Mathf.Min(1f, t / .09f) * (t < .5f ? 1f : Mathf.Exp(-(t - .5f) * 2.4f));
                if (r.NextDouble() < 260.0 * zarf / SR) ae += .5f + .5f * (float)r.NextDouble(); ae *= .9962f;
                float n = Gurultu(r); alp += (n - alp) * .3f; abp += ((n - alp) - abp) * .55f; return abp * ae + n * .05f * zarf; });
            float c1 = 0, c2 = 0, cm = .5f; cCoskun = Klip("coskun", 1.6f, (t, r) => { float n = Gurultu(r); c1 += (n - c1) * .16f; c2 += (c1 - c2) * .04f;
                cm += ((float)r.NextDouble() - cm) * .0004f; return (c1 - c2) * Mathf.Min(1f, t / .15f) * Mathf.Exp(-t * 1.6f) * (.6f + .8f * cm); });
            // Uğultu (2026-12-17, uzun ralli): 160–900 Hz bantlı kalabalık gürültüsü, ~.35 ve ~.9 sn'lik yavaş dalgalanma (nefes alan
            // tribün). Döngü dikişsiz olsun diye sonu başına çapraz geçer (KlipDongu); dalgalanma döngü boyuna tam oturan frekanslarda.
            float u1 = 0, u2 = 0; cUgultu = KlipDongu("ugultu", 3f, .25f, (t, r) => { float n = Gurultu(r); u1 += (n - u1) * .12f; u2 += (u1 - u2) * .025f;
                float dal = .75f + .15f * Mathf.Sin(2 * Mathf.PI * t / .375f) + .1f * Mathf.Sin(2 * Mathf.PI * t / 1f + 1.1f); return (u1 - u2) * dal; });
            cSplit = Klip("split", .07f, (t, r) => Mathf.Sin(2 * Mathf.PI * (2400 + 6000 * t) * t) * Mathf.Sin(Mathf.PI * t / .07f) * .5f);
            cMukemmel = Klip("mukemmel", .3f, (t, r) => Ton(t, 0f, .3f, 1568f) * .6f + Ton(t, .05f, .25f, 2093f) * .4f);
            cAce = Klip("ace", .5f, (t, r) => Gurultu(r) * Mathf.Exp(-20 * t) * .3f + Ton(t, .05f, .4f, 988f) + Ton(t, .15f, .3f, 1319f));
            // Tür sesleri (2026-12-10). f = tel/gövde tonu, Gurultu = keçe ve tel hışırtısı; süzgeçler tek kutuplu (closure durumu).
            float hp1 = 0; cTopspin = Klip("topspin", .18f, (t, r) => { float n = Gurultu(r); hp1 += (n - hp1) * .25f; float firca = (n - hp1) * (1f - Mathf.Exp(-t / .012f)) * Mathf.Exp(-22 * t);
                return firca * .55f + Mathf.Sin(2 * Mathf.PI * 470 * t) * Mathf.Exp(-30 * t) * .5f + n * Mathf.Exp(-150 * t) * .35f; });
            cSert = Klip("sert", .13f, (t, r) => Gurultu(r) * Mathf.Exp(-110 * t) * .9f + Mathf.Sin(2 * Mathf.PI * 980 * t) * Mathf.Exp(-35 * t) * .5f + Mathf.Sin(2 * Mathf.PI * 2400 * t) * Mathf.Exp(-60 * t) * .3f + Mathf.Sin(2 * Mathf.PI * 180 * t) * Mathf.Exp(-40 * t) * .4f);
            float hp2 = 0; cSlice = Klip("slice", .28f, (t, r) => { float n = Gurultu(r); hp2 += (n - hp2) * .3f; float hisir = t < .005f ? 0f : (n - hp2) * Mathf.Exp(-9 * t) * .32f;
                return Mathf.Sin(2 * Mathf.PI * (380 - 120 * t) * t) * Mathf.Exp(-40 * t) * .55f + hisir + n * Mathf.Exp(-180 * t) * .25f; });
            float lp1 = 0; cDrop = Klip("drop", .11f, (t, r) => { lp1 += (Gurultu(r) - lp1) * .1f; return Mathf.Sin(2 * Mathf.PI * 300 * t) * Mathf.Exp(-45 * t) * .6f + lp1 * Mathf.Exp(-70 * t) * .9f; });
            float hp3 = 0; cLob = Klip("lob", .2f, (t, r) => { float n = Gurultu(r); hp3 += (n - hp3) * .25f; return Mathf.Sin(2 * Mathf.PI * 420 * t) * Mathf.Exp(-25 * t) * .5f + (n - hp3) * (1f - Mathf.Exp(-t / .02f)) * Mathf.Exp(-15 * t) * .25f; });
            cVole = Klip("vole", .07f, (t, r) => Mathf.Sin(2 * Mathf.PI * 680 * t) * Mathf.Exp(-75 * t) * .7f + Gurultu(r) * Mathf.Exp(-200 * t) * .5f);
            float faz = 0; cSmac = Klip("smac", .32f, (t, r) => { faz += 2 * Mathf.PI * (55f + 95f * Mathf.Exp(-14 * t)) / SR;
                return Gurultu(r) * Mathf.Exp(-60 * t) * .9f + Mathf.Sin(faz) * Mathf.Exp(-9 * t) * .9f + Mathf.Sin(2 * Mathf.PI * 700 * t) * Mathf.Exp(-25 * t) * .4f; });
            // Zemin sekmeleri: sert = cSekme'nin yerine keskin "tak" (aşağıda), toprak boğuk + kum, çim yumuşak.
            float lp2 = 0; cSekmeToprak = Klip("sekme_toprak", .2f, (t, r) => { float n = Gurultu(r); lp2 += (n - lp2) * .05f; float kum = r.NextDouble() < .02 * Mathf.Exp(-12 * t) ? n * .6f : 0f;
                return lp2 * Mathf.Exp(-30 * t) * 2.2f + Mathf.Sin(2 * Mathf.PI * 105 * t) * Mathf.Exp(-28 * t) * .7f + kum; });
            float lp3 = 0; cSekmeCim = Klip("sekme_cim", .14f, (t, r) => { lp3 += (Gurultu(r) - lp3) * .04f; return Mathf.Sin(2 * Mathf.PI * 120 * t) * Mathf.Exp(-35 * t) * .7f + lp3 * Mathf.Exp(-40 * t) * 1.6f; });
            float sv1 = 0; cSavur = Klip("savur", .16f, (t, r) => { float n = Gurultu(r); sv1 += (n - sv1) * (.08f + 1.6f * t); return sv1 * Mathf.Sin(Mathf.PI * t / .16f) * .9f; });   // raketin havayı kesmesi: süzülmüş gürültü, açılıp kapanan zarf
            // Soluk: bantlı gürültü (ağız boşluğu); alış daha tiz ve kısa, veriş daha tok ve uzun kuyruklu.
            float sa1 = 0, sa2 = 0; cSolukAl = Klip("soluk_al", .34f, (t, r) => { float n = Gurultu(r); sa1 += (n - sa1) * .22f; sa2 += (sa1 - sa2) * .1f; float u = t / .34f; return (sa1 - sa2) * Mathf.Sin(Mathf.PI * u) * (.4f + .6f * u); });
            float sb1 = 0, sb2 = 0; cSolukVer = Klip("soluk_ver", .46f, (t, r) => { float n = Gurultu(r); sb1 += (n - sb1) * .14f; sb2 += (sb1 - sb2) * .045f; return (sb1 - sb2) * Mathf.Min(1f, t / .05f) * Mathf.Exp(-t * 6f); });
            cTik = Klip("tik", .035f, (t, r) => Mathf.Sin(2 * Mathf.PI * 1500 * t) * Mathf.Exp(-110 * t));   // menü dokunuşu: kısa, tok
            cKacti = Klip("kacti", .25f, (t, r) => Mathf.Sin(2 * Mathf.PI * (300 - 400 * t) * t) * Mathf.Exp(-10 * t) * .5f);
        }

        static float Ton(float t, float bas, float sure, float f)
        {
            float u = t - bas; if (u < 0 || u > sure) return 0;
            float env = Mathf.Min(1f, u / .008f) * Mathf.Exp(-4f * u / sure);
            return (Mathf.Sin(2 * Mathf.PI * f * u) + .3f * Mathf.Sin(4 * Mathf.PI * f * u)) * env * .45f;
        }
        static float Gurultu(System.Random r) { return (float)(r.NextDouble() * 2.0 - 1.0); }

        // Döngü klibi: sure + gecis üretilir, son gecis kadarı başa doğrusal çapraz geçer (dikişte tık ve boşluk yok); tepe .9'a ölçeklenir.
        static AudioClip KlipDongu(string ad, float sure, float gecis, System.Func<float, System.Random, float> f)
        {
            int n = Mathf.CeilToInt(sure * SR), g = Mathf.CeilToInt(gecis * SR); var d = new float[n + g]; var r = new System.Random(ad.Length * 7919);
            for (int i = 0; i < n + g; i++) d[i] = f(i / (float)SR, r);
            var o = new float[n]; float tepe = 1e-4f;
            for (int i = 0; i < n; i++) { float x = d[i]; if (i < g) { float a = i / (float)g; x = d[i] * a + d[n + i] * (1f - a); } o[i] = x; tepe = Mathf.Max(tepe, Mathf.Abs(x)); }
            float k = .9f / tepe; for (int i = 0; i < n; i++) o[i] *= k;
            var c = AudioClip.Create(ad, n, 1, SR, false); c.SetData(o, 0); return c;
        }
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
