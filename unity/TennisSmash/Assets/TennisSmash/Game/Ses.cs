// Ses bankası ve karışımı (2026-12-26, yasin: "oyundaki sesleri profesyonel şekilde kullanmalıyız").
// Önce: 32 ses kodla sentezleniyordu, dosya yoktu; her vuruş türü hep aynı tek klipti, sesin yönü ve uzaklığı yoktu, kort hep sessizdi.
// Şimdi: gerçek kayıtlar (Resources/ses/, üreten tool/ses/uret.py, kaynak ve lisanslar Resources/ses/LISANSLAR.txt).
//  • Çeşit: her sesin 2–6 ayrı kaydı var. Aynı kayıt ve bir önceki art arda gelmez; perde ±%2,5, düzey ±1 dB oynar (Sec, Cal).
//  • Uzaklık: rakip ~24 m ötede. Onun vuruşları ayrı kayıt kümesidir (uzak_*: tizi havada kaybolmuş, kort yansıması öne çıkmış);
//    telefonda çalışan süzgeç ya da yankı yok, işlemci ve pil harcamaz.
//  • Yön: ses, olduğu yerin ekrandaki sağ / sol konumundan gelir, en çok PAN_EN (tek hoparlörde de kaybolmasın).
//  • Salon: temas ve sekmenin üstüne kısa bir kapalı alan kuyruğu biner (kuyruk_salon); açık kortta yok.
//  • Düzey: klipler üretimde algılanan güce getirilmiştir (vuruş −10, sekme −13, ayak −20, tribün −16, ortam −35 dB dolayı); kod yalnız
//    oyunun içindeki farkı dB olarak ekler. Çıkışta SesSinir: 3 dB kazanç ve tepeyi büken yumuşak sınır. Eskiden toplam 0 dBFS'i aşıp
//    kırpılıyordu (2026-12-26 ölçümü: yedi sahnenin altısında tepe 0,0).
//  • Döngüler (kort ortamı, tribün mırıltısı, uzun ralli uğultusu) hedef düzeye yumuşak gider; olay işlenmeyen karede (menü, duraklat) söner.
//  • Ses ayarı (Menu.Ses.cs): Açık / Seyircisiz / Kapalı. iPhone'un sessiz anahtarı ve çalan müzik: Unity'nin ortam oturumu kullanılır
//    (CiBuild: muteOtherAudioSources false), anahtar sesi kapatır, oyuncunun müziği susmaz.
using System.Collections.Generic;
using UnityEngine;

namespace TennisSmash.Game
{
    // Aynı sesin ayrı kayıtları. Sec: son çalınan ve ondan önceki gelmez (iki kayıtlıda yalnız son).
    public sealed class SesKume
    {
        public readonly string ad; public readonly AudioClip[] k; int son = -1, once = -1; static readonly System.Random rnd = new System.Random(26);
        public SesKume(string ad, List<AudioClip> l) { this.ad = ad; k = l != null ? l.ToArray() : new AudioClip[0]; }
        public AudioClip Sec()
        {
            if (k.Length == 0) return null; if (k.Length == 1) return k[0];
            int i; do i = rnd.Next(k.Length); while (i == son || (k.Length > 2 && i == once));
            once = son; son = i; return k[i];
        }
        public static float Oyna(float en) { return (float)(rnd.NextDouble() * 2.0 - 1.0) * en; }
    }

    // Döngü: hedefe saniyede yuk / in kadar yaklaşan düzey; sıfırda durur (boşuna çözülmez).
    public sealed class SesDongu
    {
        readonly AudioSource s; readonly float yuk, inis; public float hedef; public float Duzey { get { return s.isPlaying ? s.volume : 0f; } }
        public SesDongu(AudioSource s, AudioClip c, float yuk, float inis) { this.s = s; this.yuk = yuk; this.inis = inis; s.playOnAwake = false; s.loop = true; s.spatialBlend = 0f; s.priority = 0; s.clip = c; s.volume = 0f; }
        public void Klip(AudioClip c) { if (s.clip == c) return; s.Stop(); s.volume = 0f; s.clip = c; }
        public void Ilerle(float dt, bool acik)
        {
            if (s.clip == null) return; float h = acik ? hedef : 0f, v = s.volume;
            v = h > v ? Mathf.Min(h, v + yuk * dt) : Mathf.Max(h, v - inis * dt); s.volume = v;
            if (v > .001f && !s.isPlaying) { s.time = Random.value * Mathf.Max(0f, s.clip.length - 1f); s.Play(); }   // her maçta başka yerinden başlar
            else if (v <= .001f && s.isPlaying) s.Stop();
        }
    }

    // Ana çıkış: kazanç + yumuşak tepe. ESIK altında ses olduğu gibi geçer, üstünde bükülür ve TAVAN'ı aşamaz (kırpılma yok).
    // Dinleyicinin üstünde, sayı klibinin kaydından (KlipSes) önce durur: klibe de aynı ses girer. Durum yok, ayırma yok.
    public sealed class SesSinir : MonoBehaviour
    {
        public const float KAZANC = 1.41f, ESIK = .55f, TAVAN = .97f;
        public static float Buk(float x) { float a = x < 0f ? -x : x; if (a <= ESIK) return x; a = ESIK + (TAVAN - ESIK) * (float)System.Math.Tanh((a - ESIK) / (TAVAN - ESIK)); return x < 0f ? -a : a; }
        void OnAudioFilterRead(float[] d, int kanal) { for (int i = 0; i < d.Length; i++) d[i] = Buk(d[i] * KAZANC); }
    }

    public static class Ses
    {
        public const string ANAHTAR = "ts_ses"; public const float PAN_EN = .45f;
        // 0 açık, 1 seyircisiz (alkış, coşku, uğultu, mırıltı yok; kort ortamı kalır), 2 kapalı.
        static int kip = -1;
        public static int Kip { get { if (kip < 0) { kip = Mathf.Clamp(PlayerPrefs.GetInt(ANAHTAR, 0), 0, 2); Uygula(); } return kip; } }
        public static void Ayarla(int k) { kip = Mathf.Clamp(k, 0, 2); PlayerPrefs.SetInt(ANAHTAR, kip); PlayerPrefs.Save(); Uygula(); }
        public static bool Tribun { get { return Kip == 0; } }
        static void Uygula() { AudioListener.volume = kip == 2 ? 0f : 1f; }
        public static float Db(float db) { return db <= -60f ? 0f : Mathf.Pow(10f, db * .05f); }

        // Banka: Resources/ses/<küme>_<n>. Açılışta bir kez; küme adı son alt çizgiye kadardır.
        static Dictionary<string, List<AudioClip>> banka;
        public static SesKume Kume(string ad)
        {
            if (banka == null)
            {
                banka = new Dictionary<string, List<AudioClip>>(); var hep = Resources.LoadAll<AudioClip>("ses"); System.Array.Sort(hep, (a, b) => string.CompareOrdinal(a.name, b.name));
                foreach (var c in hep) { int i = c.name.LastIndexOf('_'), n; string k = i > 0 && int.TryParse(c.name.Substring(i + 1), out n) ? c.name.Substring(0, i) : c.name; List<AudioClip> l; if (!banka.TryGetValue(k, out l)) banka[k] = l = new List<AudioClip>(); l.Add(c); }
            }
            List<AudioClip> bul; if (!banka.TryGetValue(ad, out bul)) Debug.LogWarning("Tennis Smash: ses yok: " + ad); return new SesKume(ad, bul);
        }
    }
}
