// Karakter FBX içe aktarımı (Resources/karakter/<model>.fbx). Birdie Smash Editor/KarakterImport.cs'ten uyarlandı (2026-12-08),
// oradaki kararlar aynen: Legacy animasyon (Game/SporcuView elle örnekler), yeniden örnekleme AÇIK (Euler ±180° sınırında
// kollar savruluyordu), Optimal sıkıştırma ve 0,2 hata payı (bellek), malzeme FBX'ten (InPrefab), ağ sıkıştırması Low.
// Klipler tool/karakter/README.md'deki dışa aktarımın yazdığı <model>_clips.json kare aralıklarından bölünür;
// bölme OnPreprocessAnimation'da (defaultClipAnimations OnPreprocessModel'de henüz dolu olmayabilir).
// Alınmayanlar: klip paylaşımı, doku ayarları (bu modelde doku yok, düz renk).
// Forma deseni UV'si (2026-12-22, desenli skinler): Birdie'nin 2026-11-21 yöntemi alındı (OnPostprocessModel aşağıda). Forma ve
// şort ağının UV0'ı silindirik desen koordinatı olur: u = 0 göğüs ortası … 1 sırt ortası (sağ ve sol yan aynı u), v = 0 etek …
// 1 yaka. Bu iki ağın malzemesi dokusuz düz renkti (UV0 kullanılmıyordu); gövde atlası (oy_body) ayrı ağda, ona dokunulmaz.
// Ayakkabı alınmadı: ikinci yuvası atlası UV0 ile okur. Oyuncu ve rakip aynı ağı paylaşır: desen ikisinde de aynı yoldan.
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

        public override uint GetVersion() { return 3; }   // 3: kumaş açılımının teğetleri (2026-12-24); 2: desen UV'si (2026-12-22)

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

        void OnPostprocessModel(GameObject g)
        {
            if (!Karakter()) return;
            var agl = new System.Collections.Generic.List<(Mesh m, Matrix4x4 w)>(); Vector3 ayak = Vector3.zero; int ayakN = 0, kumasAg = 0;
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                Mesh m = r is SkinnedMeshRenderer sk ? sk.sharedMesh : r.GetComponent<MeshFilter>() != null ? r.GetComponent<MeshFilter>().sharedMesh : null;
                if (m == null) continue; string ad = r.name;
                // Kumaş (2026-12-24): kıvrım haritası ikinci açılımda (UV1); teğetler de ondan kurulur (UV0 desenindir ya da atlasın).
                if ((ad.EndsWith("__forma") || ad.EndsWith("__sort") || ad.EndsWith("__ayakkabi")) && m.uv2 != null && m.uv2.Length == m.vertexCount) { var uv0 = m.uv; m.uv = m.uv2; m.RecalculateTangents(); m.uv = uv0; kumasAg++; }
                if (ad.EndsWith("__forma") || ad.EndsWith("__sort")) agl.Add((m, r.transform.localToWorldMatrix));
            }
            // Ön yönü: ayak kemiğinden parmak (ball) kemiğine; bağlanma pozunda ayak ucu öndedir (Birdie r238/r239). Yoksa -Z.
            foreach (var t in g.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLowerInvariant(); if (n.Contains("__") || !n.StartsWith("foot")) continue;
                foreach (Transform ch in t) { string cn = ch.name.ToLowerInvariant(); if (cn.Contains("toe") || cn.Contains("ball")) { var d = ch.position - t.position; d.y = 0; if (d.sqrMagnitude > 1e-8f) { ayak += d.normalized; ayakN++; } break; } }
            }
            foreach (var (m, w) in agl)
            {
                var v = m.vertices; if (v.Length == 0) continue; var p = new Vector3[v.Length]; Vector3 mn = Vector3.positiveInfinity, mx = Vector3.negativeInfinity;
                for (int i = 0; i < v.Length; i++) { p[i] = w.MultiplyPoint3x4(v[i]); mn = Vector3.Min(mn, p[i]); mx = Vector3.Max(mx, p[i]); }
                Vector3 c = (mn + mx) * .5f; Vector3 ileri = ayakN > 0 && ayak.sqrMagnitude > 1e-6f ? ayak.normalized : Vector3.back, yan = Vector3.Cross(Vector3.up, ileri); float h = Mathf.Max(1e-4f, mx.y - mn.y);
                var uv = new Vector2[v.Length];
                for (int i = 0; i < v.Length; i++)
                {
                    Vector3 d = p[i] - c; float a = Mathf.Abs(Mathf.Atan2(Vector3.Dot(d, yan), Vector3.Dot(d, ileri))) / Mathf.PI;
                    uv[i] = new Vector2(a, (p[i].y - mn.y) / h);
                }
                m.uv = uv;
            }
            string yuva = ""; foreach (var (m, w) in agl) yuva += " " + m.name + ":" + m.subMeshCount;
            if (agl.Count > 0) Debug.Log("Tennis Smash: desen UV " + Path.GetFileNameWithoutExtension(assetPath) + " · " + agl.Count + " ağ (alt ağ" + yuva + ") · ön " + (ayakN > 0 ? "ayak kemiğinden (" + ayakN + ")" : "-Z") + " · kumaş açılımı " + kumasAg + " ağ");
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
