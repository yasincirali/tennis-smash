// Karakter FBX içe aktarımı (Resources/karakter/<model>.fbx). Birdie Smash Editor/KarakterImport.cs'ten uyarlandı (2026-12-08),
// oradaki kararlar aynen: Legacy animasyon (Game/SporcuView elle örnekler), yeniden örnekleme AÇIK (Euler ±180° sınırında
// kollar savruluyordu), Optimal sıkıştırma ve 0,2 hata payı (bellek), malzeme FBX'ten (InPrefab), ağ sıkıştırması Low.
// Klipler tool/karakter/README.md'deki dışa aktarımın yazdığı <model>_clips.json kare aralıklarından bölünür;
// bölme OnPreprocessAnimation'da (defaultClipAnimations OnPreprocessModel'de henüz dolu olmayabilir).
// Alınmayanlar: forma deseni UV'si, klip paylaşımı, doku ayarları (bu modelde doku yok, düz renk).
// GetVersion: ayar değişince Unity (CI Library önbelleği dahil) FBX'i yeniden içe aktarsın.
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TennisSmash.EditorTools
{
    public class KarakterImport : AssetPostprocessor
    {
        [System.Serializable] class Clip { public string name; public int first, last; public bool loop; }
        [System.Serializable] class Meta { public int fps; public float scale; public Clip[] clips; }

        public override uint GetVersion() { return 1; }

        bool Karakter() { var p = assetPath.Replace('\\', '/'); return p.Contains("Resources/karakter/") && p.EndsWith(".fbx"); }

        void OnPreprocessModel()
        {
            if (!Karakter()) return;
            var mi = (ModelImporter)assetImporter;
            mi.animationType = ModelImporterAnimationType.Legacy;
            mi.importAnimation = true; mi.resampleCurves = true; mi.animationCompression = ModelImporterAnimationCompression.Optimal;
            mi.animationRotationError = .2f; mi.animationPositionError = .2f; mi.animationScaleError = .2f;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            mi.useFileScale = true; mi.globalScale = 1;
            mi.importBlendShapes = false; mi.importCameras = false; mi.importLights = false;
            mi.meshCompression = ModelImporterMeshCompression.Low;
        }

        void OnPreprocessAnimation()
        {
            if (!Karakter()) return;
            var mi = (ModelImporter)assetImporter;
            string json = Path.Combine(Path.GetDirectoryName(assetPath), Path.GetFileNameWithoutExtension(assetPath) + "_clips.json");
            if (!File.Exists(json)) { Debug.LogWarning("Tennis Smash: " + json + " yok, klipler bölünmedi"); return; }
            var meta = JsonUtility.FromJson<Meta>(File.ReadAllText(json)); if (meta == null || meta.clips == null) return;
            var def = mi.defaultClipAnimations; string take = def.Length > 0 ? def[0].takeName : null;
            var arr = new ModelImporterClipAnimation[meta.clips.Length];
            for (int i = 0; i < arr.Length; i++)
            {
                var c = meta.clips[i];
                arr[i] = new ModelImporterClipAnimation { name = c.name, takeName = take ?? c.name, firstFrame = c.first, lastFrame = c.last, loopTime = c.loop, wrapMode = c.loop ? WrapMode.Loop : WrapMode.ClampForever };
            }
            mi.clipAnimations = arr;
        }
    }
}
