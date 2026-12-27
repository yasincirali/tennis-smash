// Ses dosyalarının içe aktarma ayarı (2026-12-26, tool/ses/uret.py; .meta depoda yok, bkz. GorselIthal).
//  • Temas sesleri (vuruş, servis, sekme, file): sıkıştırmasız. Topa değen an ilk birkaç milisaniyededir; Vorbis bunu öne doğru
//    bulaştırır. Toplam ~2 MB, çalarken işlemci harcamaz.
//  • Öteki kısa sesler: Vorbis, yüklenirken açılır. Uzun olanlar (.ogg: alkış, coşku, döngüler): bellekte sıkıştırılmış kalır.
using UnityEditor;
using UnityEngine;

namespace TennisSmash.EditorTools
{
    public class SesIthal : AssetPostprocessor
    {
        static readonly string[] TEMAS = { "vurus_", "servis_", "uzak_", "sekme_", "file_", "bant_", "cerceve_" };
        public override uint GetVersion() { return 1; }   // ayar değişince artır
        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Resources/ses/")) return;
            var a = (AudioImporter)assetImporter; bool uzun = assetPath.EndsWith(".ogg"), temas = false; string ad = System.IO.Path.GetFileName(assetPath);
            foreach (var t in TEMAS) temas |= ad.StartsWith(t);
            a.forceToMono = false; a.loadInBackground = uzun;
            var o = a.defaultSampleSettings; o.loadType = uzun ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; o.preloadAudioData = true;
            o.compressionFormat = temas ? AudioCompressionFormat.PCM : AudioCompressionFormat.Vorbis; o.quality = uzun ? .45f : .75f; o.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            a.defaultSampleSettings = o;
        }
    }
}
