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

        public override uint GetVersion() { return 5; }   // 5: okunur ağ (r277); 4: skin kalıbı uv3 ve bant açılımı (2026-12-26); 3: kumaş açılımının teğetleri (2026-12-24); 2: desen UV'si (2026-12-22)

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
            mi.isReadable = true;   // 2026-12-26 (r277): dikişte köşe ayırırken Mesh.Clear'dan sonra okunmaz ağa yazılamıyor, forma ve şort boş kalıyordu. Bedeli gövde başına ~0,8 MB.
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
            SkinAcilim(g, ayakN > 0 ? ayak.normalized : Vector3.back);
            string yuva = ""; foreach (var (m, w) in agl) yuva += " " + m.name + ":" + m.subMeshCount;
            if (agl.Count > 0) Debug.Log("Tennis Smash: desen UV " + Path.GetFileNameWithoutExtension(assetPath) + " · " + agl.Count + " ağ (alt ağ" + yuva + ") · ön " + (ayakN > 0 ? "ayak kemiğinden (" + ayakN + ")" : "-Z") + " · kumaş açılımı " + kumasAg + " ağ");
        }

        // Skin baskısının açılımları (2026-12-26, Core/Skin.cs): forma ve şort uv3 = dikiş kalıbı (Core/Kalip.cs; ön, arka ve kollar ayrı, dikişte
        // köşe ikiye ayrılır), saç bandı ve bileklik uv0 = halka (u: 0 ön … 1 arka, aynalı; v: alt … üst). Hesap metredir: birim, formanın
        // bilinen boyundan bulunur (tool/skin/kalip.py'nin ölçtüğü ağ: erkek ,617 m, kadın ,636 m).
        const float FORMA_BOY = .617f, FORMA_BOY_KADIN = .636f;
        void SkinAcilim(GameObject g, Vector3 ileri)
        {
            Vector3 yan = Vector3.Cross(Vector3.up, ileri); SkinnedMeshRenderer fr = null; string iz = "";
            foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.name.EndsWith("__forma")) fr = r;
            if (fr == null || fr.sharedMesh == null) return;
            Vector3 or, ol, dr, dl; if (!Kemik(fr, "upperarm_r", out or) || !Kemik(fr, "upperarm_l", out ol) || !Kemik(fr, "lowerarm_r", out dr) || !Kemik(fr, "lowerarm_l", out dl)) { Debug.LogWarning("Tennis Smash: kol kemikleri bulunamadı, skin kalıbı kurulmadı"); return; }
            float ymin = float.MaxValue, ymax = float.MinValue; var w0 = fr.transform.localToWorldMatrix; foreach (var q in fr.sharedMesh.vertices) { float y = w0.MultiplyPoint3x4(q).y; ymin = Mathf.Min(ymin, y); ymax = Mathf.Max(ymax, y); }
            float k = (assetPath.Contains("kadin") ? FORMA_BOY_KADIN : FORMA_BOY) / Mathf.Max(1e-5f, ymax - ymin); float x0 = Vector3.Dot((or + ol) * .5f, yan);
            System.Func<Vector3, float[]> cev = p => new[] { (Vector3.Dot(p, yan) - x0) * k, Vector3.Dot(p, ileri) * k, p.y * k };
            foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var m = r.sharedMesh; if (m == null) continue; var w = r.transform.localToWorldMatrix; bool f = r.name.EndsWith("__forma"), s = r.name.EndsWith("__sort");
                if (r.name.EndsWith("__bant") || r.name.EndsWith("__bilek")) { HalkaUv(m, w, ileri); iz += " " + r.name; continue; }
                if (!f && !s) continue;
                var v = m.vertices; var d = new float[v.Length * 3]; for (int i = 0; i < v.Length; i++) cev(w.MultiplyPoint3x4(v[i])).CopyTo(d, 3 * i);
                var ix = m.triangles; var uv = new float[ix.Length * 2]; var parca = new int[ix.Length / 3];
                if (f) TennisSmash.Core.Kalip.Forma(d, ix, new[] { cev(or), cev(ol) }, new[] { cev(dr), cev(dl) }, uv, parca); else TennisSmash.Core.Kalip.Sort(d, ix, uv, parca);
                int once = v.Length; DikisAyir(m, ix, uv); int say2 = 0; foreach (int q in parca) if (q >= 2) say2++; iz += " " + r.name + " " + once + "→" + m.vertexCount + " köşe (kol " + say2 + " üçgen)";
            }
            Debug.Log("Tennis Smash: skin kalıbı " + Path.GetFileNameWithoutExtension(assetPath) + " · birim " + k.ToString("0.000") + " m ·" + iz);
        }
        static bool Kemik(SkinnedMeshRenderer r, string ad, out Vector3 p)
        {
            var b = r.bones; var bp = r.sharedMesh.bindposes; for (int i = 0; i < b.Length && i < bp.Length; i++) if (b[i] != null && b[i].name == ad) { p = r.transform.localToWorldMatrix.MultiplyPoint3x4(bp[i].inverse.GetColumn(3)); return true; }
            p = Vector3.zero; return false;
        }
        // Üçgen köşesi başına uv → köşe başına: aynı köşe iki parçaya düşüyorsa ikiye ayrılır (dikiş). Tek alt ağ (forma ve şort).
        static void DikisAyir(Mesh m, int[] ix, float[] uv)
        {
            var v = m.vertices; var n = m.normals; var t = m.tangents; var u0 = m.uv; var u1 = m.uv2; var bw = m.boneWeights; var bp = m.bindposes; int alt = m.subMeshCount; if (alt != 1) return;
            var yer = new System.Collections.Generic.Dictionary<(int, int, int), int>(); var kay = new System.Collections.Generic.List<int>(); var u2 = new System.Collections.Generic.List<Vector2>(); var yi = new int[ix.Length];
            for (int c = 0; c < ix.Length; c++)
            {
                var q = new Vector2(uv[2 * c], uv[2 * c + 1]); var an = (ix[c], Mathf.RoundToInt(q.x * 4096f), Mathf.RoundToInt(q.y * 4096f)); int i;
                if (!yer.TryGetValue(an, out i)) { i = kay.Count; yer[an] = i; kay.Add(ix[c]); u2.Add(q); } yi[c] = i;
            }
            int N = kay.Count; var V = new Vector3[N]; var Nn = new Vector3[n.Length > 0 ? N : 0]; var T = new Vector4[t.Length > 0 ? N : 0]; var U0 = new Vector2[N]; var U1 = new Vector2[u1.Length > 0 ? N : 0]; var B = new BoneWeight[bw.Length > 0 ? N : 0];
            for (int i = 0; i < N; i++) { int k = kay[i]; V[i] = v[k]; if (Nn.Length > 0) Nn[i] = n[k]; if (T.Length > 0) T[i] = t[k]; if (u0.Length > 0) U0[i] = u0[k]; if (U1.Length > 0) U1[i] = u1[k]; if (B.Length > 0) B[i] = bw[k]; }
            m.Clear(); m.vertices = V; m.normals = Nn; m.tangents = T; m.uv = U0; if (U1.Length > 0) m.uv2 = U1; m.uv3 = u2.ToArray(); m.boneWeights = B; m.bindposes = bp; m.triangles = yi; m.RecalculateBounds();
        }
        // Halka: eksen en dar yayılım yönü (bant, yüksekliğinden geniş bir halkadır); kovaryansın en küçük özyönü.
        static void HalkaUv(Mesh m, Matrix4x4 w, Vector3 ileri)
        {
            var v = m.vertices; int N = v.Length; if (N == 0) return; var p = new Vector3[N]; Vector3 c = Vector3.zero; for (int i = 0; i < N; i++) { p[i] = w.MultiplyPoint3x4(v[i]); c += p[i]; } c /= N;
            float xx = 0, xy = 0, xz = 0, yy = 0, yz = 0, zz = 0; foreach (var q in p) { var d = q - c; xx += d.x * d.x; xy += d.x * d.y; xz += d.x * d.z; yy += d.y * d.y; yz += d.y * d.z; zz += d.z * d.z; }
            float iz = xx + yy + zz; Vector3 e = new Vector3(.3f, 1f, .2f);
            for (int k = 0; k < 200; k++) e = new Vector3((iz - xx) * e.x - xy * e.y - xz * e.z, -xy * e.x + (iz - yy) * e.y - yz * e.z, -xz * e.x - yz * e.y + (iz - zz) * e.z).normalized;
            if (e.y < 0) e = -e; Vector3 on = (ileri - e * Vector3.Dot(ileri, e)).normalized, yan = Vector3.Cross(e, on); float a = float.MaxValue, b = float.MinValue; foreach (var q in p) { float h = Vector3.Dot(q - c, e); a = Mathf.Min(a, h); b = Mathf.Max(b, h); }
            var uv = new Vector2[N]; for (int i = 0; i < N; i++) { var d = p[i] - c; uv[i] = new Vector2(Mathf.Abs(Mathf.Atan2(Vector3.Dot(d, yan), Vector3.Dot(d, on))) / Mathf.PI, (Vector3.Dot(d, e) - a) / Mathf.Max(1e-6f, b - a)); }
            m.uv = uv;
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
