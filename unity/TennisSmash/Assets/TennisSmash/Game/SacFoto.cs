// Saç seçimi resimle (2026-12-26, yasin: "Yine saç modelleri ve aksesuarlar falan da seçişebilmeli"): on altı saç, oyuncunun KENDİ başında (gövdesi, teni,
// saç rengi) çekilir. Kesim ağları metre uzayında durduğu için iskelet gerekmez: baş ve saç durağan ağ olarak sahnenin altında kurulur, gizli bir kamera
// dörtlü atlasa çizer (640×640, 1,6 MB). Kişi değişince kare başına üç resim yenilenir; menü kapanınca atlas bırakılır.
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public class SacFoto : MonoBehaviour
    {
        const int SUTUN = 4, HUCRE = 160, ADIM = 3; RenderTexture atlas; int an = -1, sira; Camera kam; MeshFilter bas, sac; Kisi kisi;
        public bool Hazir { get { return atlas != null && sira >= Kisi.SAC.Length; } }
        public static SacFoto Kur(Transform ust) { var g = new GameObject("sac_foto"); g.transform.SetParent(ust, false); return g.AddComponent<SacFoto>(); }
        // Saçın atlastaki yeri (uv); kişi değiştiyse çekim baştan başlar.
        public Texture Resim(Kisi k, int s, out Rect uv)
        {
            int a = k.beden * 10000 + k.ten * 100 + k.renk; if (atlas == null) { atlas = new RenderTexture(SUTUN * HUCRE, SUTUN * HUCRE, 16, RenderTextureFormat.ARGB32) { name = "sac_atlas", antiAliasing = 4 }; an = -1; }
            if (a != an) { an = a; kisi = k; sira = 0; } uv = new Rect((s % SUTUN) / (float)SUTUN, (s / SUTUN) / (float)SUTUN, 1f / SUTUN, 1f / SUTUN); return atlas;
        }
        public void Birak() { if (atlas != null) { atlas.Release(); Destroy(atlas); atlas = null; } an = -1; sira = 0; }
        void Update() { if (atlas == null || an < 0) return; if (!atlas.IsCreated()) sira = 0; for (int i = 0; i < ADIM && sira < Kisi.SAC.Length; i++) Cek(sira++); }
        void Cek(int s)
        {
            if (kam == null)
            {
                var k = new GameObject("kamera"); k.transform.SetParent(transform, false); kam = k.AddComponent<Camera>(); kam.enabled = false; kam.clearFlags = CameraClearFlags.SolidColor; kam.backgroundColor = new Color(0, 0, 0, 0); kam.fieldOfView = 15f; kam.nearClipPlane = .2f; kam.farClipPlane = 6f; kam.allowHDR = false;
                bas = Parca("bas"); sac = Parca("sac"); transform.position = new Vector3(0f, -60f, 0f);
            }
            if (!SporcuView.Bust(kisi, s, bas, sac)) return; Vector3 m = new Vector3(0f, 1.735f, .01f), y = Quaternion.Euler(-4f, 28f, 0f) * Vector3.forward; kam.transform.localPosition = m + y * 1.62f; kam.transform.rotation = Quaternion.LookRotation(-y);
            kam.targetTexture = atlas; kam.rect = new Rect((s % SUTUN) / (float)SUTUN, (s / SUTUN) / (float)SUTUN, 1f / SUTUN, 1f / SUTUN); bas.gameObject.SetActive(true); sac.gameObject.SetActive(true); kam.Render(); bas.gameObject.SetActive(false); sac.gameObject.SetActive(false); kam.targetTexture = null;
        }
        MeshFilter Parca(string ad) { var g = new GameObject(ad); g.transform.SetParent(transform, false); var f = g.AddComponent<MeshFilter>(); var r = g.AddComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; g.SetActive(false); return f; }
        void OnDestroy() { Birak(); }
    }
}
