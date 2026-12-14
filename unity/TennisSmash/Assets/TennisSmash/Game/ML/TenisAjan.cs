// Unity ML-Agents eğitim ortamı (2026-12-13, yasin: "ml-agents'ı ekleyelim ve rapor çıkarttıralım").
//
// Neden TS_ML ardında: ML-Agents paketi (com.unity.ml-agents 4.1.0 + com.unity.ai.inference) mağaza derlemesine girmez.
// Paket yalnız eğitim hattında (.github/workflows/ml-egitim.yml) manifest'e eklenir ve CiBuild.LinuxEgitim bu dosyayı
// TS_ML ile derler. Böylece iOS boyutu ve TestFlight hattı değişmez; eğitilmiş bir model oyuna girdiğinde (rakip YZ)
// paket ana manifest'e alınır ve IPA boyutu ölçülür (docs/ml_agents.md).
//
// Ortam görüntüsüz: Core/Match saf C#, BotMac ile aynı döngü. Her ortam bir Match, ajan "ben" tarafını oynar,
// koşuyu kip yardımı yapar (Pro'da BotMac gibi temas noktasına koşar; ajanın işi kaydırma). Ajan her gelen topta ve her servisimde bir karar verir:
// yön (dx), hız, yukarı/aşağı (vuruş türü tablosu: Core/VurusTablo) ve parmağın kalkış anı. Rakip Style.Rakipler'den.
#if TS_ML
using System.Collections.Generic;
using TennisSmash.Core;
using TennisSmash.Game;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Policies;
using Unity.MLAgents.Sensors;
using UnityEngine;

namespace TennisSmash.ML
{
    public class TenisAjan : Agent
    {
        public const int GOZLEM = 18, EYLEM = 4;
        const int SAYI_BOLUM = 8;                 // bölüm = 8 sayı: ödül seyrek kalmasın, rakip ve zemin sık değişsin
        const float DT = 1f / 60f, ZAMAN_ORTA = .02f, ZAMAN_YAYILIM = .12f, SERVIS_YAYILIM = .15f;
        static readonly Surface[] ZEMIN = { Surface.Toprak, Surface.Sert, Surface.Cim };
        const float ODUL_SAYI = 1f, ODUL_DONUS = .05f;   // dönüş ödülü küçük: sayıyı kazanmak hep baskın kalsın

        public int tohum; public static Kip kip = Kip.YariYardimli;   // -tskip 0/1/2; Yarı yardımlı varsayılan: Yardımlı'da sabit orta kaydırma bile ~%67 kazanıyor
        Match M; System.Random rng;
        enum Bekle { Yok, Karar }
        Bekle bekle; bool karar, vuracak, servisBekle; float zHedef, sHedef; SwipeInput sw;
        int sayi, kazanilan, rakip;
        public bool Hazir { get { return M != null; } }
        public float Oran { get { return sayi > 0 ? (float)kazanilan / sayi : 0f; } }

        int sonVurus = -1;   // sayıyı kazandıran son vuruşum (2026-12-13: ajan sömürü mü, genel üstünlük mü)

        public override void OnEpisodeBegin()
        {
            rng ??= new System.Random(tohum * 7919 + 1);
            rakip = rng.Next(Style.Rakipler.Length); var stil = Style.Rakipler[rakip];
            var zemin = ZEMIN[rng.Next(ZEMIN.Length)];
            M = new Match(rng.Next(), new MatchOptions { kip = kip, zemin = zemin, stil = stil, skor = new SkorAyar { kazanilacakSet = 1 } });
            bekle = Bekle.Yok; karar = vuracak = servisBekle = false; sayi = kazanilan = 0;
        }

        // Gözlem 18: top (6), ben (2), rakip (2), gelen temas (3), servis/ikinci servis/rakip tipi, kalan süre, ralli.
        public override void CollectObservations(VectorSensor s)
        {
            var b = M.b;
            s.AddObservation(b.x / Court.CW); s.AddObservation(b.y / Court.L); s.AddObservation(b.z / 3f);
            s.AddObservation(b.vx / 40f); s.AddObservation(b.vy / 40f); s.AddObservation(b.vz / 40f);
            s.AddObservation(M.me.x / Court.CW); s.AddObservation(M.me.y / Court.L);
            s.AddObservation(M.op.x / Court.CW); s.AddObservation(M.op.y / Court.L);
            bool g = M.gelenTaraf == 0 && M.gelen.gecerli;
            s.AddObservation(g ? M.gelen.x / Court.CW : 0f); s.AddObservation(g ? M.gelen.y / Court.L : 0f); s.AddObservation(g ? M.gelen.z / 3f : 0f);
            s.AddObservation(M.faz == Faz.Servis ? 1f : 0f); s.AddObservation(M.IkinciServis ? 1f : 0f);
            s.AddObservation(rakip / 2f);
            float k = M.BenKalan; s.AddObservation(float.IsNaN(k) ? 0f : Mathf.Clamp(k, 0f, 2f) / 2f);
            s.AddObservation(Mathf.Min(M.ralli, 20) / 20f);
        }

        // Eylem 4 (sürekli, -1..1): yön, hız, dikey (+1 güçlü yukarı = topspin/lob, -1 aşağı = slice), zamanlama.
        public override void OnActionReceived(ActionBuffers a)
        {
            var c = a.ContinuousActions;
            float yon = Mathf.Clamp(c[0], -1f, 1f), hiz = Mathf.Clamp(c[1], -1f, 1f), dik = Mathf.Clamp(c[2], -1f, 1f), zam = Mathf.Clamp(c[3], -1f, 1f);
            float dy = Mathf.Lerp(130f, -200f, (dik + 1f) * .5f);
            sw = new SwipeInput { dx = yon * 133f, dy = dy, speed = .35f + (hiz + 1f) * 1.3f, ms = 150 };
            sw.dist = Mathf.Max(40f, Mathf.Sqrt(sw.dx * sw.dx + dy * dy));
            if (dik > .6f && hiz < -.3f) sw.bekle = 150f;   // 2026-12-15 vuruş standardı: lob = güçlü yukarı, yavaş, bırakmadan önce durak
            if (M.faz == Faz.Servis) { M.OnTouchDown(); sHedef = zam * SERVIS_YAYILIM; servisBekle = true; }
            else { zHedef = ZAMAN_ORTA + zam * ZAMAN_YAYILIM; vuracak = true; }
            bekle = Bekle.Yok;
        }

        // Elle sınama (Behavior Type = Heuristic Only): EkranTuru botunun topspin'i.
        public override void Heuristic(in ActionBuffers a)
        {
            var c = a.ContinuousActions; c[0] = Random.Range(-.8f, .8f); c[1] = -.25f; c[2] = .6f; c[3] = 0f;
        }

        // Ortamı bir sonraki karara (ya da en çok bir dakikalık oyun zamanına) kadar ilerletir. Karar gerekirse true.
        public bool Ilerle()
        {
            // Academy ilk adımından önce OnEpisodeBegin çağrılmamış olur (2026-12-13 r3: her karede NullReference); ilk adımı bekle.
            if (M == null) return false;
            if (bekle == Bekle.Karar) return true;
            for (int i = 0; i < 3600; i++)
            {
                if (M.faz == Faz.Servis && M.Servisci == 0 && M.ServisHazir)
                {
                    if (M.atisT < 0f && !servisBekle) { bekle = Bekle.Karar; RequestDecision(); return true; }
                    float ak = M.AtisKalan;
                    if (servisBekle && !float.IsNaN(ak) && ak <= sHedef) { M.SwipeServe(sw); servisBekle = false; }
                }
                if (M.faz == Faz.Ralli && M.sonVuran == 1)
                {
                    if (!karar && M.gelenTaraf == 0) { karar = true; bekle = Bekle.Karar; RequestDecision(); return true; }
                    if (kip == Kip.Pro && M.gelenTaraf == 0 && M.gelen.gecerli) M.RunTo(M.gelen.sx, M.gelen.sy, .2f);
                    float k = M.BenKalan;
                    if (vuracak && (M.HitWindow() || (!float.IsNaN(k) && k <= .3f)) && (float.IsNaN(k) || k <= zHedef)) { M.SwipeShot(sw); vuracak = false; }
                }
                else { karar = false; vuracak = false; }
                if (M.faz != Faz.Servis) servisBekle = false;

                M.Update(DT);
                for (int e = 0; e < M.evN; e++)
                {
                    var ev = M.ev[e];
                    if (ev.tip == Ev.Vurus && ev.taraf == 0) { sonVurus = (int)ev.vurus; Egitim.Say(Egitim.tumVurus, sonVurus); }
                    if (ev.tip == Ev.Vurus && ev.taraf == 0 && !servisBekle) AddReward(ODUL_DONUS);
                    if ((ev.tip == Ev.Disari || ev.tip == Ev.Yetisemedi || ev.tip == Ev.Hata || ev.tip == Ev.File || ev.tip == Ev.CiftHata) && ev.taraf >= 0 && ev.taraf <= 1) Egitim.Say(ev.taraf == 0 ? Egitim.benimOlay : Egitim.rakipOlay, (int)ev.tip);
                    if (ev.tip == Ev.Sayi) { sayi++; if (ev.taraf == 0) { kazanilan++; AddReward(ODUL_SAYI); if (sonVurus >= 0) Egitim.Say(Egitim.kazananVurus, sonVurus); } else AddReward(-ODUL_SAYI); sonVurus = -1; }
                }
                if (sayi >= SAYI_BOLUM || M.faz == Faz.Bitti) { Egitim.Kaydet(this); EndEpisode(); return false; }
            }
            return false;
        }
    }

    // -tsegitim ile açılan oyuncu: oyun sahnesini kapatır, N ortam kurar ve Academy'yi elle adımlar (görüntü yok, en hızlı döngü).
    public class Egitim : MonoBehaviour
    {
        public const string DAVRANIS = "Tenis";
        readonly List<TenisAjan> ajan = new List<TenisAjan>();
        static int bolum; static float oranToplam;
        // Vuruş/olay sayaçları her 1.000 bölümde günlüğe yazılır ve sıfırlanır (ml-sonuc oyuncu_ozet.txt "ML vuruş" satırları).
        public static readonly int[] tumVurus = new int[16], kazananVurus = new int[16], benimOlay = new int[32], rakipOlay = new int[32];
        public static void Say(int[] d, int i) { if (i >= 0 && i < d.Length) d[i]++; }
        static string Yaz<T>(int[] d) where T : System.Enum
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < d.Length; i++) if (d[i] > 0) { sb.Append(' ').Append(System.Enum.GetName(typeof(T), i) ?? i.ToString()).Append('=').Append(d[i]); d[i] = 0; }
            return sb.ToString();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs(); int n = 0;
            for (int i = 0; i < a.Length; i++) if (a[i] == "-tsegitim") n = i + 1 < a.Length && int.TryParse(a[i + 1], out int v) ? v : 8;
            if (n <= 0) return;
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-tskip" && int.TryParse(a[i + 1], out int k) && k >= 0 && k <= 2) TenisAjan.kip = (Kip)k;
            var g = new GameObject("ml_egitim"); g.AddComponent<Egitim>().Kur(n); DontDestroyOnLoad(g);
        }

        void Kur(int n)
        {
            foreach (var r in FindObjectsByType<GameRoot>(FindObjectsSortMode.None)) Destroy(r.gameObject);   // menü ve görünüm koşmasın
            Application.targetFrameRate = -1; QualitySettings.vSyncCount = 0;
            Academy.Instance.AutomaticSteppingEnabled = false;
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("ajan_" + i); go.transform.SetParent(transform);
                var bp = go.AddComponent<BehaviorParameters>();   // Agent eklenmeden önce kurulmalı: Agent.OnEnable bunları okur
                bp.BehaviorName = DAVRANIS;
                bp.BrainParameters.VectorObservationSize = TenisAjan.GOZLEM;
                bp.BrainParameters.ActionSpec = ActionSpec.MakeContinuous(TenisAjan.EYLEM);
                var ag = go.AddComponent<TenisAjan>(); ag.tohum = i; ag.MaxStep = 0;
                ajan.Add(ag);
            }
            Debug.Log("ML eğitim ortamı: " + n + " ajan, kip " + TenisAjan.kip + ", iletişimci " + Academy.Instance.IsCommunicatorOn);
        }

        void Update()
        {
            for (int tur = 0; tur < 64; tur++)
            {
                for (int i = 0; i < ajan.Count; i++) { int guvenlik = 0; while (!ajan[i].Hazir ? false : !ajan[i].Ilerle() && ++guvenlik < 4) { } }
                Academy.Instance.EnvironmentStep();
            }
        }

        public static void Kaydet(TenisAjan a)
        {
            bolum++; oranToplam += a.Oran;
            if (bolum % 200 == 0) { Debug.Log("ML bölüm " + bolum + " ortalama sayı kazanma %" + Mathf.RoundToInt(100f * oranToplam / 200f)); oranToplam = 0f; }
            if (bolum % 1000 == 0)
            {
                Debug.Log("ML vuruş tüm:" + Yaz<Vurus>(tumVurus));
                Debug.Log("ML vuruş kazandıran:" + Yaz<Vurus>(kazananVurus));
                Debug.Log("ML olay ajan:" + Yaz<Ev>(benimOlay) + " | rakip:" + Yaz<Ev>(rakipOlay));
            }
        }
    }
}
#endif
