// His (feel): her Core olayı üç kanal: ses + titreşim + görsel (CLAUDE.md, Birdie'den alınan kural).
// Ses (2026-12-26): gerçek kayıtlar, Game/Ses.cs (banka, çeşit, yön, uzaklık, döngüler). 2026-12-08'den beri kodla sentezleniyordu.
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
//  • Ses (tür, 2026-12-26 gerçek kayıt): her tür kendi kaydından: servis, forehand ve slice kortta ayrı ayrı çekilmiş,
//    drop ve güvenli = rakete yumuşak değen top, vole = kısa "pok", smaç = en dolgun servis teması. Düzey
//    normalize güçten (dB). Mükemmel vuruş 1,5 dB dolgun; zamanı kaçan ya da zorlanan vuruş kısık, kalın ve çerçeveye değmiş duyulur.
//    Rakibin vuruşu ayrı küme (uzak_*).
//  • Ses (zemin sekmesi): gerçek top sekmesi; toprakta kum, çimde ot katmanı. Düzey çarpma hızından, karşı alanda 5 dB kısık.
//  • Titreşim (benim vuruşum): sert/smaç Guclu, topspin/vole Orta, slice/drop/lob/güvenli Hafif; mükemmel Basari (Yerel aynı
//    karede yalnız güçlüyü geçirir). Rakip vuruşu Hafif (üç kanal kuralı; rakip split step istisnası aşağıda).
//  • Görsel: halka rengi türden (topspin turuncu, slice/drop camgöbeği, sert beyaz, smaç altın); smaç ve mükemmelde kısa sarsıntı
//    (ekran parlaması 2026-12-28'de kalktı). Donma (hit-stop)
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
// Temas anı ve üç sınıf (2026-12-28, yasin: "vuruş hissinden haz almalıyım"; ölçüm ve sıra Core/VurusHis.cs):
//  • Benim vuruşumun üç kanalı parmağın karesinde değil raket topa girince gelir (TemasSur): vurma sesi bir kare önden istenir (ses donanımı
//    geç duyurur), titreşim, halka, kıvılcım ve etiket temas karesinde; donma bitip top çıkarken mükemmelin çanı ve ikinci küçük darbe.
//  • Zayıf: kısık ve kalın ses + çerçeve, boğuk titreşim, küçük soluk halka, kıvılcım yok. Temiz: türün kendi sesi, titreşimi, halkası ve birkaç
//    kıvılcım. Mükemmel: altına ikinci kayıt katmanı (dolgun gövde), en keskin darbe, altın halka, ışın ve kıvılcım; top karşıda yere değince altın halka.
//  • Mükemmel, smaç ve süperdeki tam ekran parlama kalktı: vuruş karesinde ekran bembeyaz oluyor, oyuncu ve vuruşu görünmüyordu (video-sonuc r9).
//  • Öteki olayların titreşimi kısıldı (rakibin vuruşu, sekmeler, split): elde en belirgin an kendi vuruşum olsun.
using TennisSmash.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public enum Tit { Hafif, Orta, Guclu, Basari, Hata }
    // Vuruş darbesi (2026-12-28): UIKit'in beş darbe tipi ve şiddeti (0..1). Yumusak boğuk, Kati en keskin.
    public enum Darbe { Yumusak, Hafif, Orta, Agir, Kati }
    public interface ITitresim { void Titret(Tit t); void Vur(Darbe d, float siddet); }
    public sealed class TitresimYok : ITitresim { public void Titret(Tit t) { } public void Vur(Darbe d, float siddet) { } }

    public class His : MonoBehaviour
    {
        // Tür rengi (Vurus sırası: Guvenli, Topspin, Sert, Slice, Kisa, Lob, Vole, Smac, Servis): darbe halkası, ışın, parmak
        // izi, korttaki hedef (VurusOnizle) ve top izi (BallView) aynı tabloyu okur (2026-12-17: önce üç ayrı tablo vardı).
        public static readonly Color[] TUR_RENK = { new Color(.96f, .95f, .91f), Kit.Hex("#ffb347"), Kit.Hex("#ff5a3c"), Kit.Hex("#7fe6ff"), Kit.Hex("#c7b2ff"), Kit.Hex("#ffe066"), Kit.Hex("#e8ffd0"), Kit.Hex("#ffd84a"), new Color(.96f, .95f, .91f) };
        public static readonly Color MUK_HALKA = new Color(1f, .847f, .29f), SUPER_HALKA = new Color(.886f, .439f, .227f);
        public static bool hareketAzalt;
        public ITitresim titresim = new TitresimYok();
        public CourtView kort; public Hud hud; public Camera cam; public VurusOnizle onizle; public BallView top;
        public float Sarsinti { get; private set; }   // GameRoot kameraya uygular (hareketAzalt'ta 0)

        const int KAYNAK_N = 18, HALKA_N = 8;
        public const float ETIKET_SURE = .9f;
        AudioSource[] kaynak; int kaynakSira;
        SesKume[] turSes, uzakSes, adimS, inisS; SesKume cUzakServis, cCerceve, cFile, cBant, cHata, cDisari, cLet, cKazan, cKaybet, cOyun, cSet, cMac, cMacKayip, cMukemmel, cSuper, cAce, cSavur, cTik, cSatin;
        SesKume cSekmeSert, cSekmeToprak, cSekmeCim, cKaymaToprak, cKaymaSert, cAlkisKibar, cAlkisOrta, cAlkisBuyuk, cCoskun; readonly SesKume[] cSolukAl = new SesKume[2], cSolukVer = new SesKume[2];
        SesDongu ortam, mirilti, ugultu; AudioClip oGunduz, oGece, oSalon;
        Darbe[] turDarbe; float[] turSiddet; Color[] turRenk;

        Transform[] halka; Material[] halkaM; float[] halkaT, halkaOmur, halkaBoy; Color[] halkaC; int halkaSira;
        int sonHalka = -1, sonHalkaKare = -1;   // bu karede açılan son darbe halkası (Mükemmel / Süper onu günceller)
        // Güçlü darbe (2026-12-17): ışın havuzu (LineRenderer, 2 nokta) ve kıvılcım havuzu (dörtgen). Kurulumda bir kez.
        public const float ISIN_SURE = .1f, ISIN_BOY = 1.6f, ISIN_SMAC = 2.3f, ISIN_EN = .11f, KIV_OMUR = .24f, KIV_BOY = .085f, KIV_HIZ = 4.5f;
        public const int ISIN_N = 3, KIV_N = 18, KIV_PATLAMA = 7, KIV_SMAC = 10, KIV_TEMIZ = 3;
        LineRenderer[] isin; float[] isinT, isinBoy; Vector3[] isinBas, isinYon; Color[] isinC; int isinSira;
        readonly Vector3[] isinNokta = new Vector3[2];
        Transform[] kiv; Material[] kivM; Vector3[] kivV; float[] kivT; Color[] kivC; bool[] kivTint; int kivSira;
        System.Random rnd = new System.Random(17);
        static readonly int TINT = Shader.PropertyToID("_TintColor");
        UIDocument etiketDoc; VisualElement etiketKap, etiketKutu; Label etiketAd, etiketMuk; float etiketT; bool etiketKuruldu;

        public static His Build(Transform parent, Transform dinleyici)
        {
            var g = new GameObject("his"); g.transform.SetParent(parent, false); var h = g.AddComponent<His>();
            h.titresim = Yerel.Titresim();   // iOS: UIKit darbeleri; başka yerde boş
            h.kaynak = new AudioSource[KAYNAK_N];
            // Kaynaklar ayrı nesnede: aynı nesnede olurlarsa Unity SesSinir ve KlipSes'i toplam karışıma değil tek bir kaynağa bağlar (çekim günlüğünde görüldü).
            var sg = new GameObject("ses"); sg.transform.SetParent(dinleyici, false);
            for (int i = 0; i < KAYNAK_N; i++) { var s = sg.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0f; h.kaynak[i] = s; }
            dinleyici.gameObject.AddComponent<SesSinir>(); h.SesKur(sg);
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
            h.turDarbe = new[] { Darbe.Hafif, Darbe.Orta, Darbe.Agir, Darbe.Hafif, Darbe.Hafif, Darbe.Hafif, Darbe.Orta, Darbe.Agir, Darbe.Orta };
            h.turSiddet = new[] { .8f, .8f, .9f, .9f, .65f, .75f, .85f, 1f, .85f };
            h.turRenk = TUR_RENK;
            var eg = new GameObject("vurus_etiketi"); eg.SetActive(false); eg.transform.SetParent(g.transform, false);
            h.etiketDoc = eg.AddComponent<UIDocument>(); h.etiketDoc.panelSettings = Hud.Panel(); h.etiketDoc.sortingOrder = 1; eg.SetActive(true);
            return h;
        }

        // ---------- olay → üç kanal ----------
        public void Isle(Match M)
        {
            M.hitStopKapali = hareketAzalt;   // donma ve ek ağır çekim Core'da; Hareketi Azalt'ta kapalı
            DonguHedefle(M); CekimSes(M);
            if (hud != null && M.faz == Faz.Ralli && M.ralli >= KOC_RALLI) hud.Koc(4, KOC_DROP);
            for (int i = 0; i < M.evN; i++)
            {
                var e = M.ev[i]; bool ben = e.taraf == 0; var p = Kit.W(e.x, e.y, e.z) + (e.tip == Ev.Servis ? SporcuView.ServisOn(e.taraf) : Vector3.zero);
                if (hud != null) Koc(e, ben);
                switch (e.tip)
                {
                    case Ev.Vurus:
                        if (ben && !e.mukemmel) muSeri = 0;   // seri yalnız mükemmel olmayan kendi vuruşumda biter (sayı arası sürer)
                        if (ben) TemasBasla(e, p); else { VurusSes(e, false, p); titresim.Vur(Darbe.Hafif, .45f); VurusGorsel(e, false, p); }
                        break;
                    case Ev.Servis:
                        if (ben) { TemasBasla(e, p); break; }
                        ServisRadar(e, false); VurusSes(e, false, p); titresim.Vur(Darbe.Hafif, .45f); Halka(p, Color.white, .8f, .25f); break;
                    case Ev.Sekme: Sekme(e); break;
                    case Ev.File: Cal(cFile, Mathf.Lerp(-9f, 0f, e.hiz / 28f), 1f, p, 50); titresim.Titret(Tit.Orta); if (kort != null) kort.Darbele(e.x, e.z, e.hiz, e.vy, e.guc > .5f, hareketAzalt ? .3f : 1f); Halka(p, Kit.Hex("#ffb0a0"), .7f, .3f); break;
                    case Ev.Bant: Cal(cBant, Mathf.Lerp(-6f, 0f, e.hiz / 28f), 1f, p, 50); titresim.Titret(Tit.Hafif); if (kort != null) kort.Darbele(e.x, e.z, e.hiz, e.vy, true, hareketAzalt ? .3f : 1f); Halka(p, Kit.Hex("#fff2a0"), .5f, .25f); break;
                    case Ev.Hata: Cal(cHata, 0f); titresim.Titret(Tit.Orta); Halka(p, Kit.Hex("#ff6a5a"), .9f, .4f); if (hud != null) hud.Vurgu(); break;
                    case Ev.CiftHata: Nota(M, e, cHata, .84f); titresim.Titret(Tit.Guclu); Halka(p, Kit.Hex("#ff6a5a"), 1.2f, .45f); if (hud != null) hud.Vurgu(); break;
                    case Ev.Let: Cal(cLet, 0f); titresim.Titret(Tit.Hafif); Halka(p, Kit.Hex("#fff2a0"), .9f, .4f); if (hud != null) hud.Vurgu(); break;
                    case Ev.Disari: Nota(M, e, cDisari); titresim.Titret(Tit.Orta); Halka(Kit.W(e.x, e.y, .02f), Kit.Hex("#ff6a5a"), 1f, .45f); break;
                    case Ev.Yetisemedi: Cal(cSavur, -4f, .85f, p); titresim.Titret(Tit.Hafif); Halka(p, new Color(.8f, .8f, .8f), .8f, .4f); break;
                    case Ev.Ace: Nota(M, e, cAce); titresim.Titret(Tit.Guclu); Halka(p, Kit.Hex("#ffd84a"), 1.4f, .5f); Sars(.12f); break;
                    case Ev.Mukemmel:
                        if (ben) { muSeri = Mathf.Min(muSeri + 1, MUK_SERI.Length - 1); temasMuk = true; }   // üç kanalı TemasSur'da
                        else HalkaGuclendir(p, MUK_HALKA, .8f, .3f);   // rakibin kusursuz teması: yalnız halka (ses/titreşim benim anlarıma)
                        break;
                    case Ev.Atis: Cal(cSavur, ben ? -8f : -16f, 1.25f, p); if (ben) titresim.Titret(Tit.Hafif); break;   // top atışı: kısa hava sesi + hafif darbe (görsel: top yükselir, halka)
                    // Fileye çıkış (2026-12-12): oyuncu neden öne koştuğunu bilsin. Benim çıkışımda etiket + hafif titreşim; rakipte yalnız etiket yok, koşusu görünür.
                    case Ev.FileCikis: if (ben) temasFile = true; break;   // etiketi TemasSur'da (vuruşun adından sonra)
                    // Süper vuruş (2026-12-12): güç çubuğu dolunca gelen sert vuruş. Üç kanal: kalın ses, güçlü titreşim, halka + ışın + etiket.
                    case Ev.Super: temasSuper = true; break;   // üç kanalı TemasSur'da
                    case Ev.Savur: Cal(cSavur, -1f, 1f, p); titresim.Titret(Tit.Hafif); break;   // boş savurma: hava sesi + hafif darbe (görsel: SporcuView savurması)
                    case Ev.Split: Cal(inisS[zeminNo], ben ? -3f : -14f, 1f, p, 160); if (ben) titresim.Vur(Darbe.Hafif, .35f); break;   // görsel: PlayerView sıçraması
                    case Ev.Sayi: if (kort != null) kort.IzleriSoldur(); Nota(M, e, ben ? cKazan : cKaybet); titresim.Titret(ben ? Tit.Basari : Tit.Hata); if (hud != null) { hud.Vurgu(); hud.SkorBandi(M, e.taraf, 0); } Seyirci(M, ben, 0); break;
                    case Ev.Oyun: case Ev.Set: Nota(M, e, !ben ? cKaybet : e.tip == Ev.Set ? cSet : cOyun); titresim.Titret(ben ? Tit.Basari : Tit.Orta); if (hud != null) { hud.Vurgu(); hud.SkorBandi(M, e.taraf, e.tip == Ev.Set ? 2 : 1); } Seyirci(M, ben, e.tip == Ev.Set ? 2 : 1); if (ben) Sars(.06f); break;
                    case Ev.MacSonu: Nota(M, e, ben ? cMac : cMacKayip); titresim.Titret(ben ? Tit.Basari : Tit.Hata); if (hud != null) hud.Vurgu(); Seyirci(M, ben, 3); if (ben) Sars(.1f); break;
                }
            }
            TemasSur(M);
        }

        // ---------- benim temas anım (2026-12-28, sıra ve sınıflar Core/VurusHis.cs) ----------
        // Olay parmağın karesinde gelir; üç kanal raket topa girince. Sayaç gerçek süreyle akar, BallView ve Match.Donma ile aynı kareleri sayar.
        // Sert servis (e.guc, hız / 55 m/sn): sert vuruş gibi hissettirir. Serviste 2026-12-28'e kadar görsel tek beyaz halkaydı; zayıf, temiz ve mükemmel
        // servis ayırt edilmiyordu. Şimdi rallideki aynı üç sınıf. Temas baş üstünde olduğu için halka oyuncuyu örtmez.
        public const float SERVIS_SERT = .85f;
        public const float ZAYIF_DB = -6f, KATMAN_DB = -1.5f, KATMAN_GUC = 8f, KATMAN_DROP = -2.5f, KATMAN_PERDE = .62f, INIS_DB = 3.5f;
        GameEvent temasE; Vector3 temasP; float temasT; int temasAdim = -1; bool temasMuk, temasSuper, temasFile; TemasSinif temasS; Match temasM; bool guzelTop; float temasGir = VurusHis.GIRIS;
        void TemasBasla(GameEvent e, Vector3 p)
        {
            if (temasAdim >= 0) TemasSur(null, true);   // önceki bitmeden yenisi: kalan kanallar hemen
            temasE = e; temasP = p; temasT = 0f; temasAdim = 0; temasMuk = temasSuper = temasFile = false; temasS = VurusHis.Sinif(e); guzelTop = temasS == TemasSinif.Mukemmel || e.super;
        }
        void TemasSur(Match M, bool hemen = false)
        {
            if (temasAdim < 0) return; if (M != null) { if (temasT <= 0f) temasM = M; else if (temasM != M) { temasAdim = -1; return; } temasGir = M.GirisSure; } if (!hemen) temasT += Saat.Dt; var e = temasE; var p = temasP; bool servis = e.tip == Ev.Servis, smac = e.vurus == Core.Vurus.Smac;
            if (temasAdim == 0 && (hemen || temasT >= temasGir - VurusHis.SES_ON - 1e-4f)) { temasAdim = 1; VurusSes(e, true, p); if (temasSuper) Cal(cSuper, 0f); }
            if (temasAdim == 1 && (hemen || temasT >= temasGir - 1e-4f))
            {
                temasAdim = 2; if (top != null) p = top.TemasYer; int t = Mathf.Clamp((int)e.vurus, 0, turDarbe.Length - 1);
                if (temasSuper) titresim.Vur(Darbe.Agir, 1f);
                else if (temasMuk) titresim.Vur(Darbe.Kati, 1f);   // smaçta da: mükemmeli temizden (Agir) ayrılsın
                else if (temasS == TemasSinif.Zayif) titresim.Vur(Darbe.Yumusak, .5f);
                else titresim.Vur(servis && e.guc > SERVIS_SERT ? Darbe.Agir : turDarbe[t], turSiddet[t]);
                if (servis) ServisRadar(e, true); VurusGorsel(e, true, p);
                if (temasMuk)
                {
                    HalkaGuclendir(p, MUK_HALKA, 1.1f, .35f); Sars(.05f);
                    // Mükemmel servis: radar yazısı (tür + hız) kalır, altına yalnız "Mükemmel" gelir.
                    if (servis) { DilKontrol(); EtiketNot(MUK_SERI[muSeri], MUK_RENK); } else Etiket(e.vurus, true, null, e.kavis, e.falso);
                }
                // Erken / Geç (2026-12-10, yasin: "tam ne zaman vurmalıyım oyuncu bunu anlayabilmeli"): zamanlama cezası
                // başladığında (|fark| > ZAMAN_KOTU) yön yazıyla söylenir; oyuncu bir sonraki vuruşta neyi düzelteceğini bilir.
                else if (!servis && !float.IsNaN(e.zamanlama) && Mathf.Abs(e.zamanlama) > Match.ZAMAN_KOTU) Etiket(e.vurus, false, e.zamanlama < 0f ? "Erken" : "Geç", e.kavis, e.falso);
                // Zayıf vuruşun nedeni (2026-12-13): zamanlama iyiyse kalitenin baskın cezası (Uzandın, Koşarken, Zorlandın...).
                else if (!servis && e.neden != null) Etiket(e.vurus, false, e.neden, e.kavis, e.falso);
                if (temasFile && !temasMuk) Etiket(e.vurus, false, "Fileye çıkış");
                if (temasSuper) { HalkaGuclendir(p, SUPER_HALKA, 1.5f, .4f); Sars(.1f); Etiket(e.vurus, false, "Süper vuruş"); }
            }
            else if (temasAdim == 2 && (hemen || M == null || M.Donma <= 0f))
            {   // top raketten çıkıyor: çan vurma sesinin üstüne binmez
                temasAdim = -1;
                if (temasMuk) Cal(cMukemmel, 0f, Mathf.Pow(2f, SERI_NOTA[Mathf.Clamp(muSeri - 1, 0, SERI_NOTA.Length - 1)] / 12f));   // seri uzadıkça nota yükselir
                if (temasMuk || temasSuper) titresim.Vur(Darbe.Hafif, .7f);
            }
        }

        // Vurma sesi: tür kendi kaydından; düzey ve perde normalize güçten (e.guc = çıkış hızı / 42 m/s; serviste / 55), sınıf farkı üstüne.
        void VurusSes(GameEvent e, bool ben, Vector3 p)
        {
            bool servis = e.tip == Ev.Servis; int t = servis ? (int)Core.Vurus.Servis : Mathf.Clamp((int)e.vurus, 0, turSes.Length - 1); float g = Mathf.Clamp01(e.guc);
            if (!ben) { Cal(uzakSes[t], (servis ? Mathf.Lerp(-5f, 0f, g) : Mathf.Lerp(-7f, 0f, g) + (e.mukemmel ? 1.5f : 0f)) - UZAK_DB, .97f + .06f * g, p, 40); return; }
            var s = VurusHis.Sinif(e); bool zayif = s == TemasSinif.Zayif, dolgun = s == TemasSinif.Mukemmel || e.super;
            Cal(turSes[t], Mathf.Lerp(servis ? -5f : -7f, 0f, g) + (zayif ? ZAYIF_DB : dolgun ? 1.5f : 0f), (zayif ? .93f : .97f) + .06f * g, p, 40);
            if (zayif) Cal(cCerceve, Mathf.Lerp(-11f, -7f, g), 1f, p, 60);
            // Dolgun gövde: altta bir servis teması, kalın perdeyle. Tek kayıt tavana dayandığı için yalnız düzeyle fark duyulmuyordu (+1 dB); hesapla
            // (kayıtlar + SesSinir) mükemmel temizden 2,2–3,2 dB güçlü, zayıf temizden ~4–5 dB kısık. Gövde vuruşun gücüyle kısılır: sabit düzeyde mükemmel
            // drop temizinden 6 dB gürültülüydü, yumuşak dokunuş servis gibi patlıyordu. Kulakla telefonda denenmedi.
            if (dolgun) Cal(turSes[(int)Core.Vurus.Servis], KATMAN_DB - KATMAN_GUC * (1f - g) + (e.vurus == Core.Vurus.Kisa ? KATMAN_DROP : 0f), KATMAN_PERDE, p, 45);
        }

        void VurusGorsel(GameEvent e, bool ben, Vector3 p)
        {
            int t = Mathf.Clamp((int)e.vurus, 0, turRenk.Length - 1); float g = Mathf.Clamp01(e.guc);
            bool servis = e.tip == Ev.Servis, smac = e.vurus == Core.Vurus.Smac, sert = smac || e.vurus == Core.Vurus.Sert || servis && e.guc > SERVIS_SERT, zayif = ben && VurusHis.Sinif(e) == TemasSinif.Zayif;
            if (zayif) Halka(p, new Color(.78f, .78f, .76f, .55f), .42f, .16f);
            else Halka(p, turRenk[t], (sert ? .75f : .5f) + .3f * g, sert ? .26f : .22f);
            if (ben && smac) Sars(.08f);
            // Güçlü darbe: yalnız benim sert, smaç, mükemmel, süper vuruşumda ve sert servisimde (rakipte ekran sakin kalır); öteki temiz temasta birkaç küçük kıvılcım.
            if (ben && !zayif)
            {
                bool guclu = sert || e.mukemmel || e.super;
                var c = e.super ? SUPER_HALKA : e.mukemmel && (!sert || servis) ? MUK_HALKA : turRenk[t]; var yon = BallView.CikisYon(e);
                if (guclu) Isin(p, yon, c, smac || e.super || servis && e.mukemmel ? ISIN_SMAC : ISIN_BOY);
                if (!hareketAzalt) Kivilcim(p, yon, c, !guclu ? KIV_TEMIZ : smac || e.super ? KIV_SMAC : KIV_PATLAMA);
            }
            // Tür adı bir kez: parmak üstünde göründüyse üst etiket yok. Mükemmel ve süperde etiket TemasSur'dan gelir (aynı karede).
            if (ben && !servis && !e.mukemmel && !e.super && (onizle == null || !onizle.AdGosterdi(e.vurus))) Etiket(e.vurus, false, null, e.kavis, e.falso);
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
            float g = Mathf.Clamp01(e.hiz / 30f); int z = ZeminNo(e.zemin); var yer = Kit.W(e.x, e.y, 0f);
            // Güzel topun karşılığı (2026-12-28): mükemmel ya da süper vuruşum karşı alanda içeri düşünce sekme daha dolgun duyulur, yerde altın halka açılır.
            bool guzel = guzelTop && e.taraf == 0 && !float.IsNaN(e.cizgi) && e.cizgi >= 0f; if (e.taraf == 0) guzelTop = false;
            Cal(z == 1 ? cSekmeToprak : z == 2 ? cSekmeCim : cSekmeSert, Mathf.Lerp(-13f, 0f, Mathf.Sqrt(g)) - (yer.z > 0f ? KARSI_DB : 0f) + (guzel ? INIS_DB : 0f), .96f + .08f * g, yer, 60);
            if (guzel) { titresim.Vur(Darbe.Orta, .5f); Halka(Kit.W(e.x, e.y, .05f), MUK_HALKA, 1.3f, .4f); } else titresim.Vur(Darbe.Hafif, yer.z > 0f ? .3f : .5f);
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
        public const float ETIKET_UST = .34f, ETIKET_ARALIK = 8f; float etiketYer = -1f; int etiketBant = -1; bool etiketUstte = true; float etiketKay;
        void EtiketYerlestir()
        {
            if (!etiketKuruldu || etiketKap == null) return;
            var r = etiketDoc.rootVisualElement; float h = r.layout.height; if (!(h > 1f)) return;
            float ust = h * ETIKET_UST, ba = hud != null ? hud.BantAltY : -1f;
            // 2026-12-29: bant geniş çekimde kort ortasında; yazı o zaman bandın üstünde kalır (altında oyuncu durur). Yakın çekimde bant üstte, yazı altında.
            // Üstte rakibi, altta oyuncuyu örtebilir: bant başına bir kez iki yan, gerekirse biraz sola ya da sağa kaydırılarak denenir; en az örten kalır.
            float k0 = r.worldBound.yMin, ara = Hud.Pt(ETIKET_ARALIK), eh = etiketKutu.layout.height, ew = etiketKutu.layout.width, yu = ba > 0f && hud.BantOrtada ? hud.BantUstY - k0 - ara - eh : -1f;
            bool altta = ba + ara + eh < r.worldBound.yMax - Hud.Pt(Hud.ALT_PT + 50f);   // alt yazıya ve Güç'e değmesin
            if (yu >= 0f && !etiketUstte && !altta) etiketBant = -1;   // bant oyuncunun önünden aşağı çekildi, altta yer kalmadı: yan yeniden seçilir
            if (yu >= 0f && etiketBant != hud.BantNo && eh > 1f)
            {
                etiketBant = hud.BantNo; float W = r.worldBound.width, cx = r.worldBound.center.x - ew * .5f, u = Mathf.Min(ust, yu), en = float.MaxValue, say = W * .5f - ew * .5f - ara;
                bool ustte = u > hud.TabloAlan.yMax - k0 + ara;
                for (int y = 0; y < 2; y++)
                {
                    if (y == 0 ? !ustte : !altta && ustte) continue;
                    for (int k = -3; k <= 3; k++)
                    {
                        float d = Mathf.Clamp(k * ew * .3f, -say, say), c = hud.KisiOrtu(new Rect(cx + d, y == 0 ? u + k0 : ba + ara, ew, eh)) + Mathf.Abs(k) * .04f + y * .03f;
                        if (c < en - 1e-4f) { en = c; etiketUstte = y == 0; etiketKay = d; }
                    }
                }
            }
            if (yu < 0f && ba > 0f || etiketT >= ETIKET_SURE - 1e-4f && ba <= 0f) etiketKay = 0f;
            etiketKutu.style.translate = new Translate(etiketKay, 0f);
            if (yu >= 0f && etiketUstte) ust = Mathf.Min(ust, yu);
            else if (ba > 0f) ust = Mathf.Max(ust, ba - r.worldBound.yMin + Hud.Pt(ETIKET_ARALIK));
            else if (etiketT < ETIKET_SURE - 1e-4f && etiketYer >= 0f) ust = etiketYer;   // bant kapanınca aynı gösterimde zıplamaz
            if (Mathf.Abs(ust - etiketYer) > .5f) { etiketYer = ust; etiketKap.style.top = ust; }
        }
        // Ekran turu için: çizgi kararı etiketini elle göster (bantla aynı anda ölçülsün).
        public void CizgiEtiketDene(int cm) { EtiketYaz("Aut", CIZGI_CM[Mathf.Clamp(cm, 1, CIZGI_CM.Length - 1)], CIZGI_RENK); }

        // Soluk sesi (2026-12-24, Core/Nefes.cs): nefes azaldıkça duyulan alış ve veriş; yalnız ses, bedene ve kliplere dokunmaz. Tempo dinçken
        // ~0,35 Hz (dakikada 21), nefes bitince ~0,95 Hz (57). Dinçken sessiz; rakibinki RAKIP_SOLUK_DB kısık. Vuruş ve seyircinin altında kalır.
        public const float SOLUK_DB = 0f, RAKIP_SOLUK_DB = 10f, SOLUK_BAS = .85f, SOLUK_ESIK = .12f, SOLUK_HZ0 = .35f, SOLUK_HZ1 = .95f, SOLUK_AL = .4f;
        readonly float[] solukFaz = new float[2], solukGuc = new float[2];
        public void Soluk(Match M, float dt, bool erkekBen, bool erkekRakip)
        {
            for (int t = 0; t < 2; t++)
            {
                solukGuc[t] += ((M.Antrenman ? 0f : Mathf.Clamp01((SOLUK_BAS - M.Nefes(t)) / SOLUK_BAS)) - solukGuc[t]) * (1f - Mathf.Exp(-3f * dt)); float once = solukFaz[t], f = once + Mathf.Lerp(SOLUK_HZ0, SOLUK_HZ1, solukGuc[t]) * dt; int olay = 0;
                if (f >= 1f) { f -= 1f; olay = 1; } else if (once < SOLUK_AL && f >= SOLUK_AL) olay = 2; solukFaz[t] = f;
                float g = (solukGuc[t] - SOLUK_ESIK) / (1f - SOLUK_ESIK); if (olay == 0 || g <= 0f) continue; bool al = olay == 1;
                int kim = (t == 0 ? erkekBen : erkekRakip) ? 0 : 1;   // erkek ve kadın soluğu ayrı kayıt (2026-12-26)
                Cal((al ? cSolukAl : cSolukVer)[kim], SOLUK_DB - (t == 0 ? 0f : RAKIP_SOLUK_DB) - (al ? 3f : 0f) + Mathf.Lerp(-11f, 0f, g), .96f + .1f * g, null, 170);
            }
        }

        public void Tik() { Cal(cTik, 0f); titresim.Titret(Tit.Hafif); }
        public void Satin() { Cal(cSatin, 0f); titresim.Titret(Tit.Basari); }   // 2026-12-26: satın alma, hediye, görev ödülü (önce yalnız titreşimdi)
        // Tanıtım videosu (VideoTuru, yalnız -tsvideo): çalınan her klibi kayda bildirir; normal oyunda null, hiçbir şey yapmaz.
        internal static System.Action<AudioClip, float, float> SesKaydi;
        // Düzeyler dB. UZAK_DB: rakibin vuruşu (küme zaten süzülmüş; rakibin temasını duymak zamanlama ipucudur, daha kısılmaz).
        public const float UZAK_DB = 4f, KARSI_DB = 5f; static readonly float[] SERI_NOTA = { 0f, 2f, 5f, 7f, 9f, 12f };   // mükemmel serisi: majör beşli dizi
        // onem: AudioSource.priority (0 en önemli). Boş kaynak yoksa en önemsiz ve en eski olan kesilir; vuruş ve sekme hiç kesilmez.
        void Cal(SesKume k, float db, float perde = 1f, Vector3? yer = null, int onem = 100)
        {
            var c = k != null ? k.Sec() : null; if (c == null) return; bool cesit = k.k.Length > 1;
            float vol = Mathf.Clamp01(Ses.Db(db + (cesit ? SesKume.Oyna(1f) : 0f))), pit = perde * (cesit ? 1f + SesKume.Oyna(.025f) : 1f);
            if (SesKaydi != null) SesKaydi(c, vol, pit);
            int sec = -1, zayif = -1;
            for (int n = 0; n < KAYNAK_N; n++) { int i = (kaynakSira + n) % KAYNAK_N; if (!kaynak[i].isPlaying) { sec = i; break; } if (kaynak[i].priority >= onem && (zayif < 0 || kaynak[i].priority > kaynak[zayif].priority)) zayif = i; }
            if (sec < 0) sec = zayif; if (sec < 0) return; kaynakSira = (sec + 1) % KAYNAK_N;
            var s = kaynak[sec]; s.Stop(); s.pitch = pit; s.volume = vol; s.priority = onem; s.panStereo = yer.HasValue ? Pan(yer.Value) : 0f; s.clip = c; s.Play();
        }
        float Pan(Vector3 p) { if (cam == null) return 0f; var v = cam.WorldToViewportPoint(p); return v.z <= 0f ? 0f : Mathf.Clamp((v.x - .5f) * 2f, -1f, 1f) * Ses.PAN_EN; }

        // Skor notası: aynı karede sayı, oyun, set ve ace birlikte gelir; üst üste iki ezgi çalmasın, yalnız en önemlisi duyulur (2026-12-26). Rakibin
        // dışarı attığı top benim sayımdır: dışarı notası yerine kazanç notası.
        static int NotaSira(Ev t, int taraf) { switch (t) { case Ev.MacSonu: return 7; case Ev.Set: return 6; case Ev.Oyun: return 5; case Ev.Ace: return 4; case Ev.Sayi: return taraf == 0 ? 3 : 1; case Ev.Disari: case Ev.CiftHata: return 2; default: return 0; } }
        void Nota(Match M, GameEvent e, SesKume k, float perde = 1f) { int sira = NotaSira(e.tip, e.taraf); for (int i = 0; i < M.evN; i++) if (NotaSira(M.ev[i].tip, M.ev[i].taraf) > sira) return; Cal(k, 0f, perde, null, 30); }

        // Kurulum: banka bir kez okunur (karede ayırma yok).
        void SesKur(GameObject g)
        {
            System.Func<string, SesKume> K = Ses.Kume; int kip = Ses.Kip;   // kayıtlı ses ayarını uygular
            SesKume us = K("uzak_sert"), uv = K("uzak_vurus"), uy = K("uzak_yumusak"); cUzakServis = K("uzak_servis"); cCerceve = K("cerceve");
            // Tür tabloları (Vurus sırası: Guvenli, Topspin, Sert, Slice, Kisa, Lob, Vole, Smac, Servis).
            turSes = new[] { K("vurus_guvenli"), K("vurus_topspin"), K("vurus_sert"), K("vurus_slice"), K("vurus_drop"), K("vurus_lob"), K("vurus_vole"), K("vurus_smac"), K("servis") };
            uzakSes = new[] { uv, uv, us, uy, uy, uy, uv, us, cUzakServis };
            cSekmeSert = K("sekme_sert"); cSekmeToprak = K("sekme_toprak"); cSekmeCim = K("sekme_cim"); cFile = K("file"); cBant = K("bant");
            adimS = new[] { K("ayak_sert"), K("ayak_toprak"), K("ayak_cim") }; inisS = new[] { K("inis_sert"), K("inis_toprak"), K("inis_cim") }; cKaymaToprak = K("kayma_toprak"); cKaymaSert = K("kayma_sert"); cSavur = K("savurma");
            cSolukAl[0] = K("soluk_al_erkek"); cSolukAl[1] = K("soluk_al_kadin"); cSolukVer[0] = K("soluk_ver_erkek"); cSolukVer[1] = K("soluk_ver_kadin");
            cAlkisKibar = K("alkis_kibar"); cAlkisOrta = K("alkis_orta"); cAlkisBuyuk = K("alkis_buyuk"); cCoskun = K("cosku");
            cTik = K("t_tik"); cSatin = K("t_satin"); cHata = K("t_hata"); cDisari = K("t_disari"); cLet = K("t_let"); cKazan = K("t_kazan"); cKaybet = K("t_kaybet"); cOyun = K("t_oyun"); cSet = K("t_set");
            cMac = K("t_mac"); cMacKayip = K("t_mac_kayip"); cMukemmel = K("t_mukemmel"); cSuper = K("t_super"); cAce = K("t_ace");
            oGunduz = K("ortam_gunduz").Sec(); oGece = K("ortam_gece").Sec(); oSalon = K("ortam_salon").Sec();
            ortam = new SesDongu(g.AddComponent<AudioSource>(), oGunduz, .5f, .8f); mirilti = new SesDongu(g.AddComponent<AudioSource>(), K("mirilti").Sec(), .5f, .9f); ugultu = new SesDongu(g.AddComponent<AudioSource>(), K("ugultu").Sec(), UGULTU_YUKSEL, UGULTU_SON);
        }
        static int ZeminNo(Surface z) { string id = z != null ? z.id : "hard"; return id == "clay" ? 1 : id == "grass" ? 2 : 0; }

        // Kortun ortamı (GameRoot.Hava): gündüz kuş ve hafif rüzgâr, gece cırcır, salonda havalandırma ve kapalı alan kuyruğu.
        // Tribün kalabalığı: kulüp kortunda az, turnuva ve kupa kortunda dolu, finalde en dolu (KALABALIK_*; dB olarak alkışa da işler).
        bool salon; float kalabalik = KALABALIK_KULUP; int zeminNo; public const float KALABALIK_KULUP = .5f, KALABALIK_KUPA = .8f;
        public void Ortam(Sahne sahne, Surface zemin, bool kupa)
        {
            salon = sahne == Sahne.Salon; zeminNo = ZeminNo(zemin); kalabalik = kupa || sahne != Sahne.Zemin ? KALABALIK_KUPA : KALABALIK_KULUP;
            ortam.Klip(salon ? oSalon : sahne == Sahne.Gece || sahne == Sahne.Projektor ? oGece : oGunduz);
        }

        // Ayak sesleri (2026-12-26): görünen ayağın yere bastığı karede (SporcuView.AyakBasti), zeminin kendi kaydıyla. Düzey koşu hızından;
        // rakibinki 13 dB kısık. Sert duruşta kayma: toprakta her zaman, sert kortta kısa bir gıcırtı, çimde yok.
        public const float ADIM_HIZ = 1.1f, RAKIP_ADIM_DB = 13f, KAYMA_BAS = 3.4f, KAYMA_SON = 1.5f; readonly float[] hizTepe = new float[2], adimT = new float[2];
        public int AdimSayisi { get; private set; }   // ekran turu ölçer
        public void Adimlar(Match M, SporcuView ben, SporcuView rakip, float dt)
        {
            for (int t = 0; t < 2; t++)
            {
                var v = t == 0 ? ben : rakip; var a = t == 0 ? M.me : M.op; adimT[t] += dt; if (v == null) continue;
                int n = v.AyakBasti(dt); float hiz = a.Surat, uz = t == 0 ? 0f : RAKIP_ADIM_DB; var yer = Kit.W(a.gx, a.gy, 0f);
                if (n > 0 && hiz > ADIM_HIZ && adimT[t] > .09f) { adimT[t] = 0f; AdimSayisi++; Cal(adimS[zeminNo], Mathf.Lerp(-11f, 0f, (hiz - ADIM_HIZ) / 3.6f) - uz, 1f, yer, 190); }
                hizTepe[t] = Mathf.Max(hiz, hizTepe[t] - 7f * dt);   // son ~0,3 sn'nin en yüksek hızı
                if (hizTepe[t] > KAYMA_BAS && hiz < KAYMA_SON) { hizTepe[t] = 0f; if (zeminNo != 2) Cal(zeminNo == 1 ? cKaymaToprak : cKaymaSert, -uz, 1f, yer, 180); }
            }
        }
        // Seyirci (2026-12-17, yasin: sayı sonrası "çok sessiz oluyor sıkıcı olabilir"; seçim: "Seyirci ve skor bandı"). Her sayıda alkış,
        // gücü sayının değerinden: ralli uzadıkça artar, ace'te yükselir; rakibin sayısında kibar (daha kısık). Oyun, set, maç ve uzun
        // rallide alkışın üstüne coşku (kalabalık "yeee") gelir. Sesler gerçek tribün kayıtları (2026-12-26): kibar / orta / büyük alkış güce göre seçilir, süreleri servisten önce söner.
        // Perde her sayıda biraz oynar: aynı alkış art arda tekrar gibi duyulmasın. tur: 0 sayı, 1 oyun, 2 set, 3 maç.
        public const float ALKIS_TABAN = .3f, ALKIS_RALLI = .04f, ALKIS_TAVAN = .75f, ALKIS_RAKIP = .55f;
        int seyirciKare = -1; float seyirciGuc;
        void Seyirci(Match M, bool ben, int tur)
        {
            if (M.Antrenman || !Ses.Tribun) return;   // antrenmanda tribün yok sayılır (top makinesi); ayarda Seyircisiz
            float v = Mathf.Clamp(ALKIS_TABAN + ALKIS_RALLI * M.ralli, ALKIS_TABAN, ALKIS_TAVAN);
            if (M.UzunRalli) v = Mathf.Max(v, ALKIS_UZUN);   // uzun ralli (aşağıdaki uğultu notu): tribün ayağa kalkar
            for (int i = 0; i < M.evN; i++) if (M.ev[i].tip == Ev.Ace) v = Mathf.Max(v, .85f);
            // 2026-12-17: alınan break puanının oyunu set gibi coşkulu (önemli sayı; Match.SonKritik). Set ve maç zaten yüksek.
            if (tur == 1 && M.SonKritikAlindi && M.SonKritik == Kritik.Break) tur = 2;
            if (tur >= 1) v = Mathf.Max(v, tur == 1 ? .8f : 1f);
            if (!ben) v *= ALKIS_RAKIP;
            float perde = .94f + .12f * UnityEngine.Random.value;
            if (Time.frameCount != seyirciKare) { seyirciKare = Time.frameCount; seyirciGuc = 0f; }
            float yer = (M.o.final ? 0f : (kalabalik - 1f) * 6f) - (ben ? 0f : 3f);   // boş tribün ve rakibin sayısı daha kısık
            if (v > seyirciGuc + .05f) { Cal(v < .5f ? cAlkisKibar : v < .85f ? cAlkisOrta : cAlkisBuyuk, Mathf.Lerp(-5f, 0f, v) + yer, perde, null, 20); seyirciGuc = v; }   // aynı karede sayı + oyun: alkış bir kez, güçlüsü
            float c = tur == 3 ? (ben ? 1f : .35f) : tur == 2 ? .75f : tur == 1 ? .55f : M.UzunRalli ? COSKU_UZUN : M.ralli >= Hud.RALLI_UZUN ? .45f : 0f;
            if (M.UzunRalli && tur >= 1 && tur < 3) c = Mathf.Max(c, COSKU_UZUN);
            if (!ben) c *= ALKIS_RAKIP;
            if (c > 0f) Cal(cCoskun, Mathf.Lerp(-14f, 0f, c) + yer, perde, null, 20);
        }
        // Uzun ralli uğultusu (2026-12-17, yasin: "10 vuruşu geçen rallilerde ... seyirci sesi yükselsin"). Match.UzunRalli açılınca
        // (görünen sayaç 10'u geçti) tribünden sürekli bir uğultu yükselir ve her karşılıkla biraz daha artar (UGULTU_ADIM, tavan
        // UGULTU_TAVAN); sayı bitince alkış ve coşku bu rallide en güçlü düzeyden (ALKIS_UZUN, COSKU_UZUN) çalar, uğultu .7 sn'de söner.
        // Kendi kaynağı (döngü) var: vuruş sesleri havuzu (KAYNAK_N) bunu kesmez. Duraklatınca (Isle çağrılmaz) ve antrenmanda susar.
        public const float UGULTU_TABAN = .36f, UGULTU_ADIM = .07f, UGULTU_TAVAN = .85f, UGULTU_YUKSEL = .9f, UGULTU_SON = 1.4f, ALKIS_UZUN = .9f, COSKU_UZUN = .8f;
        // Maç sonu çekimi (2026-12-22, Game/SonCekim.cs): sesi de plan kurar. Son topta alkış ve coşku zaten çalar (Seyirci); sevinç
        // sürerken tribün uğultusu altta kalır, kahraman planının kesmesinde ikinci coşku, finalde selamda uzun alkış gelir. Kaybedince
        // uğultu kısık, kendi oyuncuma kesilince kısa bir saygı alkışı. Kesmede tür / çizgi etiketi kapanır: yüzün üstünde yazı kalmasın.
        public const float UGULTU_KAZANC = .6f, UGULTU_KAYIP = .25f; SonPlan cekim;
        public void EtiketKapat() { if (etiketT > 0f) { etiketT = 0f; if (etiketKuruldu) etiketKutu.style.display = DisplayStyle.None; } }   // yeni maçta da: önceki maçın son yazısı taşınmasın (GameRoot.MacKur)
        void CekimSes(Match M)
        {
            var p = SonCekim.Plan(M); if (p == cekim) return; cekim = p; if (p == SonPlan.Genel) return;
            EtiketKapat();
            if (p == SonPlan.Kahraman) { titresim.Titret(Tit.Orta); if (Ses.Tribun) { Cal(cCoskun, 0f, 1.04f, null, 20); Cal(cAlkisOrta, -1f, 1f, null, 20); } }
            else if (!Ses.Tribun) return;
            else if (p == SonPlan.Selam) { Cal(cAlkisBuyuk, 0f, .97f, null, 20); Cal(cCoskun, -5f, .95f, null, 20); }
            else if (p == SonPlan.Kaybeden) Cal(cAlkisKibar, -3f, .96f, null, 20);
        }
        int donguKare = -1;
        // Ekran turu: çizgi/tür etiketi kabının üst kenarı (panel pikseli; etiket gizliyken de yeri sabit, ekranın %34'ü).
        public Rect EtiketAlan { get { return etiketKutu != null && etiketKutu.resolvedStyle.display != DisplayStyle.None ? etiketKutu.worldBound : Rect.zero; } }
        public float EtiketUst { get { return etiketKutu != null && etiketKutu.parent != null ? etiketKutu.parent.worldBound.yMin : float.NaN; } }
        public float Ugultu { get { return ugultu.Duzey; } }   // ekran turu ölçer
        public Vector3 DonguOlcum { get { return new Vector3(ortam.Duzey, mirilti.Duzey, ugultu.Duzey); } }
        // Döngüler (2026-12-26). Mırıltı gerçek tenis seyircisi gibi davranır: sayı arasında konuşur, servisçi yerine geçince susar, rallide
        // neredeyse yok, önemli sayıdan (oyun, set, maç) önce biraz daha kabarır. Önemli sayının ağır çekiminde hepsi geri çekilir.
        public const float MIR_ARA = 1f, MIR_BEKLE = .75f, MIR_ONEMLI = 1f, MIR_SERVIS = .12f, MIR_RALLI = .16f, AGIR_KIS = .45f;
        void DonguHedefle(Match M)
        {
            donguKare = Time.frameCount; float odak = M.AgirKalan > 0f ? AGIR_KIS : 1f;
            ugultu.hedef = !Ses.Tribun ? 0f : !M.Antrenman && M.faz == Faz.Ralli && M.UzunRalli ? Mathf.Min(UGULTU_TAVAN, UGULTU_TABAN + UGULTU_ADIM * (M.ralli - Match.UZUN_RALLI)) * odak
                : M.faz == Faz.Ara && M.MacSonuT >= 0f ? (M.skor.MacKazanan == 0 ? UGULTU_KAZANC : UGULTU_KAYIP) : 0f;
            bool onemli = (M.skor.MacNoktaMaske | M.skor.SetNoktaMaske | M.skor.OyunNoktaMaske) != 0;
            float m = M.Antrenman || !Ses.Tribun ? 0f : M.faz == Faz.Ralli ? MIR_RALLI : M.faz == Faz.Servis ? (M.ServisHazir ? MIR_SERVIS : onemli ? MIR_ONEMLI : MIR_BEKLE) : MIR_ARA;
            mirilti.hedef = m * odak * (M.o.final ? 1f : kalabalik); ortam.hedef = odak;
        }
        void DonguIlerle(float dt) { bool acik = Time.frameCount - donguKare <= 1; ortam.Ilerle(dt, acik); mirilti.Ilerle(dt, acik); ugultu.Ilerle(dt, acik); }   // bu ya da önceki karede Isle yoksa (duraklat, menü) sus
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
            DonguIlerle(dt);
            Quaternion yuz = cam != null ? Quaternion.LookRotation(cam.transform.forward, cam.transform.up) * Quaternion.Euler(-90, 0, 0) : Quaternion.identity;
            for (int i = 0; i < HALKA_N; i++)
            {
                if (!halka[i].gameObject.activeSelf) continue;
                halkaT[i] += dt; float u = halkaT[i] / halkaOmur[i];
                if (u >= 1f) { halka[i].gameObject.SetActive(false); continue; }
                float s = halkaBoy[i] * (.4f + .6f * (1f - (1f - u) * (1f - u)));
                halka[i].localScale = new Vector3(s, 1, s); halka[i].localRotation = yuz;   // düz dörtgen kameraya dönük
                var c = halkaC[i]; c.a *= 1f - u; halkaM[i].color = c;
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
    }
}
