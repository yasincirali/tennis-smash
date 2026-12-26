// Blender kesimleri (2026-12-26, yasin: "Kaliteyi artıralım blender kullanmalısın"). Üst, şort ya da etek, ayakkabı ve ten artık FBX'teki
// ağlar değil, tool/karakter'de (kesim.py, takim_kesim.py, ayakkabi2.py, deri.py) dikilen parçalardır: Resources/kesim/<parça>_<anahtar>.bytes
// (biçim: tool/karakter/oyuna.py). FBX yalnız iskelet ve hareket verir: klipler, vuruş, adım ve duruş değişmez.
//  • İki gövdede aynı üçgen, açılım ve doku; yalnız köşe yerleri farklıdır. Oyuncu ve rakip aynı yoldan giyinir (ek katman yok).
//  • Kesimin uzayı metredir; iskelete oturtma, eklem yerlerinden bulunan tek ölçek ve dönüşle bağlama matrisine yazılır (Oturt).
//  • Kendi kesimi olmayan forma, şort ve ayakkabı "temel" kesimi giyer (düz renkler, tek parça baskılar). Kadın gövdede şortun yerini
//    aynı parçanın eteği alır; parça, fiyat ve sahiplik aynıdır.
//  • Kıyafetin altında kalan deri çizilmez (gizli üçgenler dosyada): kumaştan deri çıkmaz, boşa çizim olmaz.
// Dosyalar yoksa eski ağlar sürer.
using System.Collections.Generic;
using System.IO;
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public partial class SporcuView
    {
        class KesimAg { public string[] kemik; public Mesh[] ag = new Mesh[2]; public byte[][] gizli = new byte[2][]; public string[] eklem; public int[] eklemUst; public Vector3[][] eklemYer; public ushort[][] sinir; public Vector3[] merkez; public int[] tam, uzak; }
        static readonly Dictionary<string, KesimAg> kesimler = new Dictionary<string, KesimAg>();
        static readonly Dictionary<string, Matrix4x4>[] baglar = new Dictionary<string, Matrix4x4>[2];   // gövde başına: kemik → bağlama (metre uzayından)
        static readonly int S_KN = Shader.PropertyToID("_KesimN"), S_YENI = Shader.PropertyToID("_Yeni"), S_TEN = Shader.PropertyToID("_Ten"), S_KAS = Shader.PropertyToID("_Kas");
        readonly Dictionary<string, Transform> kemikler = new Dictionary<string, Transform>(); readonly SkinnedMeshRenderer[] yeniR = new SkinnedMeshRenderer[9]; readonly string[] yeniAd = new string[9]; Mesh deriAg; int[] deriUc; Bounds kesimKutu; Transform kesimKok;
        const int K_UST = 0, K_ALT = 1, K_AYK = 2, K_TEN = 3, K_SAC = 4, K_BAS = 5, K_GOZ = 6, K_BILEK = 7, K_KULAK = 8; static readonly string[] YENI_AD = { "yeni__forma", "yeni__sort", "yeni__ayakkabi", "yeni__ten", "yeni__sac", "yeni__bas", "yeni__goz", "yeni__bilek", "yeni__kulak" }, KES_DOSYA = { "ust_", "alt_", "ayk_", "deri" };
        public bool Kesimli { get { return deriAg != null; } }
        public static string KesimIz = "";   // ekran turu: son oturtmanın hatası

        static KesimAg KesimOku(string ad)
        {
            KesimAg k; if (kesimler.TryGetValue(ad, out k)) return k; kesimler[ad] = null; var ta = Resources.Load<TextAsset>("kesim/" + ad); if (ta == null) return null; k = new KesimAg();
            using (var o = new BinaryReader(new MemoryStream(ta.bytes)))
            {
                if (o.ReadInt32() != 0x314B5354) { Debug.LogWarning("Tennis Smash: kesim biçimi tanınmadı: " + ad); return null; }
                k.kemik = new string[o.ReadInt32()]; for (int i = 0; i < k.kemik.Length; i++) k.kemik[i] = System.Text.Encoding.ASCII.GetString(o.ReadBytes(o.ReadInt32()));
                int bay = o.ReadInt32(), n = o.ReadInt32(), m = o.ReadInt32(); var V = new Vector3[2][]; var N = new Vector3[2][];
                for (int b = 0; b < 2; b++)
                {
                    if ((bay >> b & 1) == 0) continue; var a = new Vector3(o.ReadSingle(), o.ReadSingle(), o.ReadSingle()); var d = new Vector3(o.ReadSingle(), o.ReadSingle(), o.ReadSingle()) / 65535f; var v = V[b] = new Vector3[n]; var r = N[b] = new Vector3[n];
                    for (int i = 0; i < n; i++) v[i] = new Vector3(a.x + d.x * o.ReadUInt16(), a.y + d.y * o.ReadUInt16(), a.z + d.z * o.ReadUInt16());
                    for (int i = 0; i < n; i++) r[i] = new Vector3(o.ReadSByte(), o.ReadSByte(), o.ReadSByte()).normalized; int g = o.ReadInt32(); k.gizli[b] = o.ReadBytes((g + 7) / 8);
                }
                Vector2[] uv = Uv(o, n), uv2 = o.ReadInt32() != 0 ? Uv(o, n) : null; Color32[] rk = null; if (o.ReadInt32() != 0) { rk = new Color32[n]; for (int i = 0; i < n; i++) rk[i] = new Color32(o.ReadByte(), o.ReadByte(), o.ReadByte(), o.ReadByte()); }
                byte[] ki = o.ReadBytes(4 * n), ka = o.ReadBytes(4 * n); var bw = new BoneWeight[n]; for (int i = 0; i < n; i++) { int j = 4 * i; bw[i] = new BoneWeight { boneIndex0 = ki[j], boneIndex1 = ki[j + 1], boneIndex2 = ki[j + 2], boneIndex3 = ki[j + 3], weight0 = ka[j] / 255f, weight1 = ka[j + 1] / 255f, weight2 = ka[j + 2] / 255f, weight3 = ka[j + 3] / 255f }; }
                var ix = new int[m]; for (int i = 0; i < m; i++) ix[i] = o.ReadUInt16(); var uz = new int[o.ReadInt32()]; for (int i = 0; i < uz.Length; i++) uz[i] = o.ReadUInt16(); k.tam = ix; k.uzak = uz.Length > 0 ? uz : null;
                for (int b = 0; b < 2; b++) { if (V[b] == null) continue; var g = new Mesh { name = "kesim_" + ad + "_" + b }; g.vertices = V[b]; g.normals = N[b]; g.uv = uv; if (uv2 != null) g.uv2 = uv2; if (rk != null) g.colors32 = rk; g.boneWeights = bw; g.triangles = ix; g.RecalculateTangents(); g.RecalculateBounds(); if (kesimUzak && k.uzak != null) g.SetTriangles(k.uzak, 0, false); k.ag[b] = g; }
                if (o.BaseStream.Position + 4 <= o.BaseStream.Length)   // saç: kuyruk ve örgü eklemleri (ad, üst, iki gövdede yeri)
                {
                    int e = o.ReadInt32(); k.eklem = new string[e]; k.eklemUst = new int[e]; k.eklemYer = new[] { new Vector3[e], new Vector3[e] };
                    for (int i = 0; i < e; i++) { int l = o.ReadInt32(); k.eklemUst[i] = o.ReadInt32(); k.eklem[i] = System.Text.Encoding.ASCII.GetString(o.ReadBytes(l)); for (int b = 0; b < 2; b++) k.eklemYer[b][i] = new Vector3(o.ReadSingle(), o.ReadSingle(), o.ReadSingle()); }
                    if (o.BaseStream.Position + 4 <= o.BaseStream.Length && o.ReadInt32() != 0)   // baş parçası: saçın çıkabileceği en uzak yer (SacAgi)
                    { k.sinir = new ushort[2][]; k.merkez = new Vector3[2]; for (int b = 0; b < 2; b++) { k.merkez[b] = new Vector3(o.ReadSingle(), o.ReadSingle(), o.ReadSingle()); var t = k.sinir[b] = new ushort[73 * 37]; for (int i = 0; i < t.Length; i++) t[i] = o.ReadUInt16(); } }
                }
            }
            kesimler[ad] = k; return k;
        }
        // Maçta kamera uzaktadır: aynı köşeler, daha az üçgen (tool/karakter/oyuna.py uzak, sapma en çok 6 mm; ekranda bir pikselden küçük). Menüde ve Dükkan'da tamı.
        static bool kesimUzak;
        public static bool KesimUzakMi { get { return kesimUzak; } }
        public static void KesimUzaklik(bool uzak)
        {
            if (uzak == kesimUzak) return; kesimUzak = uzak; foreach (var k in kesimler.Values) if (k != null && k.uzak != null) foreach (var m in k.ag) if (m != null) m.SetTriangles(uzak ? k.uzak : k.tam, 0, false);
            foreach (var c in basikSac) { if (c.Value == null) continue; var k = KesimOku(c.Key.Substring(0, c.Key.IndexOf('|'))); if (k != null && k.uzak != null) c.Value.SetTriangles(uzak ? k.uzak : k.tam, 0, false); }   // şapka altındaki saç (SacAgi)
        }
        static Vector2[] Uv(BinaryReader o, int n) { var u = new Vector2[n]; for (int i = 0; i < n; i++) u[i] = new Vector2(o.ReadSingle(), o.ReadSingle()); return u; }

        // İskelet: FBX'teki ağların bağlama matrisleri ortak bir uzaya alınır, kesimin metre uzayı eklem yerlerinden (eklem.bytes) ona oturtulur.
        bool Oturt()
        {
            SkinnedMeshRenderer rf = null; foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.sharedMesh != null && (rf == null || r.bones.Length > rf.bones.Length)) rf = r;
            if (rf == null) return false; var bag = new Dictionary<string, Matrix4x4>(); kesimKok = rf.rootBone; kesimKutu = rf.localBounds; var kal = new List<SkinnedMeshRenderer>(model.GetComponentsInChildren<SkinnedMeshRenderer>(true)); kal.Remove(rf); kal.Insert(0, rf);
            foreach (var r in kal)
            {
                if (r.sharedMesh == null) continue; var b = r.bones; var bp = r.sharedMesh.bindposes; Matrix4x4 gec = Matrix4x4.identity; bool var_ = r == rf;
                for (int i = 0; i < b.Length && i < bp.Length && !var_; i++) if (b[i] != null && bag.ContainsKey(b[i].name)) { gec = bp[i].inverse * bag[b[i].name]; var_ = true; }
                if (!var_) continue; for (int i = 0; i < b.Length && i < bp.Length; i++) { if (b[i] == null) continue; kemikler[b[i].name] = b[i]; if (!bag.ContainsKey(b[i].name)) bag[b[i].name] = bp[i] * gec; }
            }
            if (baglar[beden] != null) return true; var ta = Resources.Load<TextAsset>("kesim/eklem"); if (ta == null) return false; var p = new List<Vector3>(); var q = new List<Vector3>(); var ad = new List<string>();
            using (var o = new BinaryReader(new MemoryStream(ta.bytes))) { int n = o.ReadInt32(); for (int i = 0; i < n; i++) { string a = System.Text.Encoding.ASCII.GetString(o.ReadBytes(o.ReadInt32())); var v = new Vector3[2]; for (int b = 0; b < 2; b++) v[b] = new Vector3(o.ReadSingle(), o.ReadSingle(), o.ReadSingle()); Matrix4x4 m; if (!bag.TryGetValue(a, out m)) continue; ad.Add(a); p.Add(v[beden]); q.Add(m.inverse.GetColumn(3)); } }
            Matrix4x4 P, Q; if (!Cerceve(ad, p, out P) || !Cerceve(ad, q, out Q)) { Debug.LogWarning("Tennis Smash: iskelet eklemleri eksik, kesim oturtulamadı"); return false; }
            float s = 0f, t = 0f; Vector3 pm = Vector3.zero, qm = Vector3.zero; foreach (var v in p) pm += v / p.Count; foreach (var v in q) qm += v / q.Count; for (int i = 0; i < p.Count; i++) { s += (q[i] - qm).magnitude; t += (p[i] - pm).magnitude; } s /= t;
            var don = Q * P.transpose; var M = Matrix4x4.Translate(qm) * don * Matrix4x4.Scale(Vector3.one * s) * Matrix4x4.Translate(-pm); float en = 0f; string kim = ""; for (int i = 0; i < p.Count; i++) { float h = (M.MultiplyPoint3x4(p[i]) - q[i]).magnitude / s * 1000f; if (h > en) { en = h; kim = ad[i]; } }
            KesimIz = "kesim oturtma " + (beden == 0 ? "erkek" : "kadın") + ": eklem " + p.Count + ", en büyük hata " + en.ToString("0.0") + " mm (" + kim + "), ölçek " + s.ToString("0.0000") + ", el yönü " + M.determinant.ToString("0.0E+0"); Debug.Log("Tennis Smash: " + KesimIz);
            if (en > 12f) { Debug.LogWarning("Tennis Smash: kesim iskelete oturmadı, eski ağlar sürüyor"); return false; }
            var son = new Dictionary<string, Matrix4x4>(); foreach (var k in bag) son[k.Key] = k.Value * M; baglar[beden] = son; return true;
        }
        // Dik üç yön: omuzlar (sağ), boyun ile kalça (yukarı), ikisine dik (ön).
        static bool Cerceve(List<string> ad, List<Vector3> v, out Matrix4x4 m)
        {
            m = Matrix4x4.identity; int a = ad.IndexOf("upperarm_r"), b = ad.IndexOf("upperarm_l"), c = ad.IndexOf("neck_01"), d = ad.IndexOf("thigh_r"), e = ad.IndexOf("thigh_l"); if (a < 0 || b < 0 || c < 0 || d < 0 || e < 0) return false;
            Vector3 x = (v[a] - v[b]).normalized, y = v[c] - (v[d] + v[e]) * .5f; y = (y - x * Vector3.Dot(x, y)).normalized; Vector3 z = Vector3.Cross(x, y); m.SetColumn(0, x); m.SetColumn(1, y); m.SetColumn(2, z); m.SetColumn(3, new Vector4(0, 0, 0, 1)); return true;
        }

        void KesimKur()
        {
            if (SkinShader() == null || Resources.Load<Shader>("kesim/Deri") == null) return; var t = KesimOku("deri"); if (t == null || t.ag[beden] == null || KesimOku("ust_temel") == null || !Oturt()) return;
            bool sacli = KesimOku("sac_" + Kisi.SAC[0]) != null && Resources.Load<Shader>("kesim/Sac") != null && KesimOku("ak_bant") != null;
            foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { string a = r.name; if (a.EndsWith("__forma") || a.EndsWith("__sort") || a.EndsWith("__ayakkabi") || a.EndsWith("__govde") || sacli && (a.EndsWith("__sac") || a.EndsWith("__bant") || a.EndsWith("__bilek"))) r.gameObject.SetActive(false); }
            for (int i = 0; i < (sacli ? 9 : 4); i++) { var g = new GameObject(YENI_AD[i]); g.layer = model.gameObject.layer; g.transform.SetParent(model, false); var r = g.AddComponent<SkinnedMeshRenderer>(); r.quality = SkinQuality.Bone4; r.updateWhenOffscreen = false; yeniR[i] = r; }
            deriAg = Instantiate(t.ag[beden]); deriAg.name = "ten"; deriUc = deriAg.triangles; Bagla(yeniR[K_TEN], t, deriAg);
            var m = new Material(Resources.Load<Shader>("kesim/Deri")) { name = "ten" }; string d = beden == 0 ? "kesim/deri_e" : "kesim/deri_k"; m.mainTexture = Resources.Load<Texture2D>(d); m.SetTexture(S_KN, Resources.Load<Texture2D>(d + "_n")); yeniR[K_TEN].sharedMaterial = m;
        }
        void Bagla(SkinnedMeshRenderer r, KesimAg k, Mesh m)
        {
            var b = new Transform[k.kemik.Length]; var p = new Matrix4x4[b.Length]; for (int i = 0; i < b.Length; i++) { kemikler.TryGetValue(k.kemik[i], out b[i]); Matrix4x4 x; if (baglar[beden].TryGetValue(k.kemik[i], out x)) p[i] = x; else Debug.LogWarning("Tennis Smash: kesimde bilinmeyen kemik " + k.kemik[i]); }
            m.bindposes = p; r.sharedMesh = m; r.bones = b; // Kutu bütün oyuncuyu alır (leğenin çevresi 1,3 m): FBX parçasının kutusu küçüktü, yalnız baş görünürken kamera teni ve formayı eliyordu (r284).
            Transform leg; if (kemikler.TryGetValue("pelvis", out leg)) { r.rootBone = leg; float o = Mathf.Abs(leg.lossyScale.x); r.localBounds = new Bounds(Vector3.zero, Vector3.one * (2.6f / Mathf.Max(o, 1e-5f))); } else { r.rootBone = kesimKok; r.localBounds = kesimKutu; }
        }

        static Shader SkinShader() { if (!skinArandi) { skinArandi = true; skinS = Resources.Load<Shader>("skin/Skin"); if (skinS == null || !skinS.isSupported) { Debug.LogWarning("Tennis Smash: skin shader yok ya da desteklenmiyor; düz renkler sürüyor"); skinS = null; } } return skinS; }

        void KesimGiy(Gorunus g)
        {
            bool degisti = KesimParca(K_UST, g.formaSkin, "forma", g.forma, g.formaDesen, false, g.forma2, g.forma3, g.formaParlak ? .42f : .16f);
            degisti |= KesimParca(K_ALT, g.sortSkin, "sort", g.sort, g.sortDesen, true, g.sort2, g.sort3, g.sortParlak ? .42f : .16f);
            degisti |= KesimParca(K_AYK, g.ayakkabiSkin, "ayk", g.ayakkabi, Desen.Duz, false, Color.white, Color.white, .30f);
            if (degisti) DeriGizle(); AksesuarGiy(g);
        }
        // Bir parçanın ağı ve dokuları. Dönen: ağ değişti (gizlenen deri yenilensin).
        bool KesimParca(int p, string an, string dosya, Color renk, Desen d, bool sort, Color r2, Color r3, float par)
        {
            string on = p == K_ALT && beden == Kisi.KADIN ? "etek_" : KES_DOSYA[p]; if (on == "etek_") dosya = "etek"; string kes = an != null && KesimOku(on + an) != null ? an : "temel"; var k = KesimOku(on + kes); var r = yeniR[p]; if (k == null || k.ag[beden] == null) return false;
            var m = r.sharedMaterial; if (m == null) { m = new Material(skinS) { name = "kesim_" + dosya }; m.SetFloat(S_YENI, 1f); m.SetFloat(S_BUV, 0f); m.SetFloat(S_DUV, 0f); m.SetFloat(S_KENAR, p == K_AYK ? .06f : .10f); r.sharedMaterial = m; }
            Texture2D b = an != null ? SkinDoku(an + "_" + dosya) : null, mk = b != null ? SkinDoku(an + "_" + dosya + "_m") : null, desen = b == null && p != K_AYK ? DesenDoku.Doku(d, sort, renk, r2, r3) : null; if (b != null) SkinSay++;
            if (b == null && p == K_AYK) b = SkinDoku("temel_ayk"); m.mainTexture = b != null ? b : desen; m.SetFloat(S_BUV, desen != null ? 1f : 0f); m.color = an != null && b != null && !(p == K_AYK && kes == "temel" && SkinDoku(an + "_ayk") == null) || desen != null ? Color.white : renk;
            m.SetTexture(S_MASKE, mk != null ? mk : Texture2D.blackTexture); m.SetTexture(S_KN, SkinDoku(kes + "_" + dosya + "_n")); m.SetFloat(S_PAR, par); m.SetFloat(S_ISI, 1f); if (mk != null) isili.Add(m);
            if (yeniAd[p] == on + kes) return false; yeniAd[p] = on + kes; var ag = k.ag[beden]; Bagla(r, k, ag); return true;
        }
        void DeriGizle()
        {
            var g = new byte[4][]; for (int i = 0; i < 4; i++) { var k = yeniAd[i == 3 ? K_SAC : i] != null ? KesimOku(yeniAd[i == 3 ? K_SAC : i]) : null; g[i] = k != null ? k.gizli[beden] : null; } var al = new List<int>(deriUc.Length);
            for (int t = 0; t * 3 < deriUc.Length; t++) { bool giz = false; for (int i = 0; i < 4 && !giz; i++) giz = g[i] != null && t >> 3 < g[i].Length && (g[i][t >> 3] >> (t & 7) & 1) != 0; if (!giz) { al.Add(deriUc[3 * t]); al.Add(deriUc[3 * t + 1]); al.Add(deriUc[3 * t + 2]); } }
            deriAg.SetTriangles(al, 0, false);
        }
        void KesimKisi(Kisi k) { var m = yeniR[K_TEN].sharedMaterial; m.SetColor(S_TEN, Kit.Hex(Kisi.TEN[k.ten])); m.SetColor(S_KAS, Kit.Hex(Kisi.RENK[k.renk]) * .62f); SacGiy(k); }
        void KesimSil() { foreach (var r in yeniR) if (r != null && r.sharedMaterial != null) Destroy(r.sharedMaterial); if (deriAg != null) Destroy(deriAg); }
    }
}
