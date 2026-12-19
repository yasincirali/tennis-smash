// Sayı klibinin videoya çekilmesi (2026-12-19, Core/SayiKlibi.cs). Tekrar oynarken GameRoot her kare klip saatini verir; her
// 1/FPS sn'de bir kare kare sonunda ekrandan alınır (ScreenCapture.CaptureScreenshotIntoRenderTexture: sahne + tekrar katmanı),
// GEN genişliğine küçültülür, GPU'dan eşzamansız okunur (AsyncGPUReadback) ve iOS'ta Plugins/iOS/TenisKlip.mm'e verilir
// (AVAssetWriter, H.264 + AAC). Ses: dinleyicinin karışımı (KlipSes, OnAudioFilterRead; sesi değiştirmez).
//  • Ekrandan alınan görüntü bazı grafik arayüzlerinde baş aşağı gelir (Metal / D3D: SystemInfo.graphicsUVStartsAtTop);
//    küçültme blit'i o zaman dikey çevirir. GL'de (Linux ekran turu) çevirmez. iPhone'da (Metal) yönü telefonda denenmedi.
//  • iOS dışında (Editor, Linux ekran turu) video yazılmaz; PngKlasor verilmişse 0., 15. ve 45. kare PNG yazılır (ekran turu
//    54_klip_video_* : yön, katman ve kadraj videoya giren görüntüden denetlenir).
//  • Maç sırasında hiçbir şey yapılmaz: yalnız oyuncu "En iyi sayını paylaş"a basınca, maç bittikten sonra çalışır.
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace TennisSmash.Game
{
    public sealed class KlipKayit : MonoBehaviour
    {
        public const int GEN = 720, FPS = 30;
        public enum Durum { Bos, Kayit, Bitiriliyor, Paylasim, Bitti, Hata }
        public static string PngKlasor;   // ekran turu (-tsekran) verir
        public int W { get; private set; }
        public int H { get; private set; }
        public int Alinan { get; private set; }   // okunan kare sayısı (ekran turu raporu)
        public bool Cevir { get; private set; }
        public float Sonraki { get { return kayit ? sonraki : float.MaxValue; } }   // sıradaki video karesinin klip saati

        RenderTexture tam, kucuk; Texture2D okuma; byte[] tampon; float sonraki; int istenen; bool kayit, bitti, bitiyor;
        KlipSes ses; Durum yerel = Durum.Bos;

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int TenisKlipBasla(int w, int h, int ornek, int kanal);
        [DllImport("__Internal")] static extern void TenisKlipKare(byte[] bgra, int uzunluk, double t);
        [DllImport("__Internal")] internal static extern void TenisKlipSes(float[] pcm, int n, int ch);
        [DllImport("__Internal")] static extern void TenisKlipBitir();
        [DllImport("__Internal")] static extern void TenisKlipIptal();
        [DllImport("__Internal")] static extern int TenisKlipDurum();
        const bool YEREL = true;
#else
        const bool YEREL = false;
#endif

        public static KlipKayit Build(Transform parent) { var g = new GameObject("klip_kayit"); g.transform.SetParent(parent, false); return g.AddComponent<KlipKayit>(); }

        public bool Basla(Camera cam)
        {
            Birak();
            int sw = Mathf.Max(2, Screen.width), sh = Mathf.Max(2, Screen.height);
            W = Mathf.Min(GEN, sw) & ~1; H = Mathf.RoundToInt((float)W * sh / sw) & ~1;
            tam = new RenderTexture(sw, sh, 0, RenderTextureFormat.ARGB32); tam.Create();
            kucuk = new RenderTexture(W, H, 0, RenderTextureFormat.ARGB32); kucuk.Create();
            tampon = new byte[W * H * 4]; Cevir = SystemInfo.graphicsUVStartsAtTop;
            sonraki = 0f; istenen = 0; Alinan = 0; bitti = false;
#if UNITY_IOS && !UNITY_EDITOR
            int kanal; switch (AudioSettings.speakerMode) { case AudioSpeakerMode.Mono: kanal = 1; break; case AudioSpeakerMode.Stereo: kanal = 2; break; default: kanal = 0; break; }
            if (TenisKlipBasla(W, H, AudioSettings.outputSampleRate, kanal) == 0) { Birak(); return false; }
            ses = cam.GetComponent<KlipSes>(); if (ses == null) ses = cam.gameObject.AddComponent<KlipSes>(); ses.kanal = kanal; ses.acik = kanal > 0;
#endif
            kayit = true; yerel = Durum.Kayit; return true;
        }

        // Tekrarın her karesinde: t klip içindeki saniye (bu karenin başı). Kare sırası gelince kare sonunda alınır.
        public void Kare(float t)
        {
            if (!kayit || t + 1e-4f < sonraki) return;
            sonraki = (Mathf.Floor(t * FPS + 1e-3f) + 1f) / FPS;
            StartCoroutine(Al(t, istenen++));
        }

        IEnumerator Al(float t, int no)
        {
            yield return new WaitForEndOfFrame();
            if (!kayit || tam == null) yield break;
            if (tam.width != Screen.width || tam.height != Screen.height) { tam.Release(); tam.width = Mathf.Max(2, Screen.width); tam.height = Mathf.Max(2, Screen.height); tam.Create(); }   // ekran turu çözünürlük değiştirir
            ScreenCapture.CaptureScreenshotIntoRenderTexture(tam);
            if (Cevir) Graphics.Blit(tam, kucuk, new Vector2(1f, -1f), new Vector2(0f, 1f)); else Graphics.Blit(tam, kucuk);
            var bicim = YEREL ? TextureFormat.BGRA32 : TextureFormat.RGBA32;
            if (SystemInfo.supportsAsyncGPUReadback) AsyncGPUReadback.Request(kucuk, 0, bicim, r => { if (!r.hasError && kayit) { r.GetData<byte>().CopyTo(tampon); Teslim(t, no); } });
            else
            {
                if (okuma == null) okuma = new Texture2D(W, H, bicim, false);
                var onceki = RenderTexture.active; RenderTexture.active = kucuk; okuma.ReadPixels(new Rect(0, 0, W, H), 0, 0, false); RenderTexture.active = onceki;
                okuma.GetRawTextureData<byte>().CopyTo(tampon); Teslim(t, no);
            }
        }

        void Teslim(float t, int no)
        {
            Alinan++;
#if UNITY_IOS && !UNITY_EDITOR
            TenisKlipKare(tampon, tampon.Length, t);
#else
            if (PngKlasor != null && (no == 0 || no == 15 || no == 45))
            {
                var tx = new Texture2D(W, H, TextureFormat.RGBA32, false); tx.LoadRawTextureData(tampon); tx.Apply(false);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(PngKlasor, "54_klip_video_" + no.ToString("00") + ".png"), tx.EncodeToPNG()); Destroy(tx);
            }
#endif
        }

        // Son kare alındıktan sonra: bekleyen okumalar biter, video kapanır, iOS'ta paylaşım sayfası açılır.
        public void Bitir() { if (kayit && !bitiyor) { bitiyor = true; StartCoroutine(BitirSonra()); } }
        IEnumerator BitirSonra()
        {
            yield return new WaitForEndOfFrame(); yield return null;   // son karenin Al'ı (kare sonu) bitsin
            bitiyor = false; if (!kayit) yield break;
            AsyncGPUReadback.WaitAllRequests();
            kayit = false; if (ses != null) ses.acik = false;
#if UNITY_IOS && !UNITY_EDITOR
            TenisKlipBitir();
#endif
            yerel = Durum.Bitti; bitti = true; Birak();
        }

        public void Iptal()
        {
            kayit = false; if (ses != null) ses.acik = false;
#if UNITY_IOS && !UNITY_EDITOR
            TenisKlipIptal();
#endif
            yerel = Durum.Bos; Birak();
        }

        public Durum Oku()
        {
#if UNITY_IOS && !UNITY_EDITOR
            switch (TenisKlipDurum()) { case 1: return Durum.Kayit; case 2: return Durum.Bitiriliyor; case 3: return Durum.Paylasim; case 4: return Durum.Bitti; case -1: return Durum.Hata; default: return Durum.Bos; }
#else
            return bitti ? Durum.Bitti : yerel;
#endif
        }

        void Birak()
        {
            StopAllCoroutines(); bitiyor = false;
            if (tam != null) { tam.Release(); Destroy(tam); tam = null; }
            if (kucuk != null) { kucuk.Release(); Destroy(kucuk); kucuk = null; }
            if (okuma != null) { Destroy(okuma); okuma = null; }
        }
    }

    // Dinleyicinin karışımını video sesine verir (yalnız kayıt sürerken; sesi değiştirmez). Ses iş parçacığında çalışır.
    public sealed class KlipSes : MonoBehaviour
    {
        internal volatile bool acik; internal int kanal;
        void OnAudioFilterRead(float[] data, int ch)
        {
#if UNITY_IOS && !UNITY_EDITOR
            if (acik && ch == kanal) KlipKayit.TenisKlipSes(data, data.Length, ch);
#endif
        }
    }
}
