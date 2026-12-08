// Açılış perdesi (2026-12-08, yasin'in gönderdiği "Gün batımı kortu" görseli: toprak kort, lacivert gök, topspin yayı).
// Kural (Birdie görsel üretim kuralı 2026-11-29, bu uygulamada da geçerli): görsel yalnız süs katmanıdır; uygulama adı ve
// "dokun" ipucu KODDA durur (yerelleştirilir, büyük yazıda sarılır, ekran okuyucu okur), PNG'ye yazı gömülmez.
// Görsel Resources/acilis/acilis.jpg (1290×2796, yazısız); ekranı kırparak doldurur (ScaleAndCrop): top ve ağ ortada
// olduğu için 3:4 iPad'de de 9:19,5 telefonda da kadrajda kalır. Görsel yoksa düz lacivert zemin (çökmez).
// HIG: tüm ekran dokunma hedefi (≥ 44 pt); başlık göğün düz lacivertinde (#122244 üstünde #F6F1E7 ≈ 14:1), ipucu %72 koyu
// zeminli hap içinde (kort turuncusu üstünde de ≥ 7:1); güvenli alan içinde; Hareketi Azalt'ta solma yok, anında kapanır.
// Maç perde açıkken ilerlemez (GameRoot); kapanınca görsel bellekten atılır (≈ 14 MB ham, oyunda gerekmez).
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public class Acilis : MonoBehaviour
    {
        const float SOLMA = .25f;   // sn; çıkış kısa ve ease-out (giriş animasyonu yok: ilk kare tam görünür)
        UIDocument doc; VisualElement perde, icerik; Texture2D gorsel; bool kuruldu; float kapanT = -1f;
        Rect sonGuvenli; int sonW, sonH;
        public bool Acik { get; private set; }

        public static Acilis Build(Transform parent)
        {
            var g = new GameObject("acilis"); g.SetActive(false); g.transform.SetParent(parent, false);
            var a = g.AddComponent<Acilis>(); a.doc = g.AddComponent<UIDocument>(); a.doc.panelSettings = Hud.Panel(); a.doc.sortingOrder = 10;   // HUD'un üstünde
            a.Acik = true; g.SetActive(true); if (a.doc.rootVisualElement != null) a.Iskelet();
            return a;
        }

        void Iskelet()
        {
            var r = doc.rootVisualElement; r.pickingMode = PickingMode.Ignore; r.Clear();
            r.style.position = Position.Absolute; r.style.left = 0f; r.style.top = 0f; r.style.right = 0f; r.style.bottom = 0f;
            perde = new VisualElement(); perde.pickingMode = PickingMode.Ignore; perde.style.position = Position.Absolute;
            perde.style.left = 0f; perde.style.top = 0f; perde.style.right = 0f; perde.style.bottom = 0f;
            perde.style.backgroundColor = Kit.Hex("#122244");
            gorsel = Resources.Load<Texture2D>("acilis/acilis");
            if (gorsel != null)
            {
#pragma warning disable 618   // Unity 6'da backgroundSize önerilir; derleme kapısının 2021 başvuru DLL'lerinde yok
                perde.style.backgroundImage = new StyleBackground(gorsel); perde.style.unityBackgroundScaleMode = ScaleMode.ScaleAndCrop;
#pragma warning restore 618
            }
            else Debug.LogWarning("Tennis Smash: acilis/acilis görseli yok; düz zemin");
            r.Add(perde);

            icerik = new VisualElement(); icerik.pickingMode = PickingMode.Ignore; icerik.style.position = Position.Absolute;
            icerik.style.justifyContent = Justify.SpaceBetween; icerik.style.alignItems = Align.Center; perde.Add(icerik);
            var baslik = new Label(Application.productName); baslik.pickingMode = PickingMode.Ignore;
            baslik.style.color = Kit.Hex("#F6F1E7"); baslik.style.fontSize = Hud.Pt(40); baslik.style.unityFontStyleAndWeight = FontStyle.Bold;
            baslik.style.unityTextAlign = TextAnchor.MiddleCenter; baslik.style.whiteSpace = WhiteSpace.Normal;   // büyük yazıda iki satıra iner, taşmaz
            baslik.style.marginTop = Hud.Pt(72); baslik.style.marginLeft = baslik.style.marginRight = Hud.Pt(24);
            icerik.Add(baslik);
            var ipucu = new Label("Başlamak için dokun"); ipucu.pickingMode = PickingMode.Ignore;
            ipucu.style.color = Color.white; ipucu.style.fontSize = Hud.Pt(17); ipucu.style.unityTextAlign = TextAnchor.MiddleCenter; ipucu.style.whiteSpace = WhiteSpace.Normal;
            ipucu.style.backgroundColor = new Color(.06f, .08f, .11f, .72f); float k = Hud.Pt(22);
            ipucu.style.borderTopLeftRadius = ipucu.style.borderTopRightRadius = ipucu.style.borderBottomLeftRadius = ipucu.style.borderBottomRightRadius = k;
            ipucu.style.paddingTop = ipucu.style.paddingBottom = Hud.Pt(12); ipucu.style.paddingLeft = ipucu.style.paddingRight = Hud.Pt(20);
            ipucu.style.marginBottom = Hud.Pt(40); ipucu.style.marginLeft = ipucu.style.marginRight = Hud.Pt(24);
            icerik.Add(ipucu);
            kuruldu = true; sonW = 0;
        }

        // Dokunuşla çağrılır (GameRoot). İkinci çağrı etkisiz.
        public void Kapat()
        {
            if (!Acik) return; Acik = false;
            if (His.hareketAzalt || !kuruldu) Bitir(); else kapanT = SOLMA;
        }

        void Bitir()
        {
            kapanT = -1f; if (perde != null) { perde.style.backgroundImage = StyleKeyword.None; perde.style.display = DisplayStyle.None; }
            if (gorsel != null) { Resources.UnloadAsset(gorsel); gorsel = null; }
            gameObject.SetActive(false);
        }

        void Update()
        {
            if (!kuruldu) { if (doc != null && doc.rootVisualElement != null) Iskelet(); if (!kuruldu) return; }
            var s = Screen.safeArea;
            if (s != sonGuvenli || Screen.width != sonW || Screen.height != sonH)
            {   // panel pikselde ve y aşağı; safeArea ekran pikselinde, y yukarı (Hud.GuvenliAlan ile aynı)
                sonGuvenli = s; sonW = Screen.width; sonH = Screen.height;
                icerik.style.left = s.xMin; icerik.style.right = Screen.width - s.xMax; icerik.style.top = Screen.height - s.yMax; icerik.style.bottom = s.yMin;
            }
            if (kapanT >= 0f)
            {
                kapanT -= Time.unscaledDeltaTime; float u = Mathf.Clamp01(kapanT / SOLMA);
                perde.style.opacity = u * u;   // 1→0, sona doğru yavaşlar
                if (kapanT <= 0f) Bitir();
            }
        }
    }
}
