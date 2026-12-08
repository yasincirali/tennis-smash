// Açılış perdesi (2026-12-08, yasin'in gönderdiği "Gün batımı kortu" görseli: toprak kort, lacivert gök, topspin yayı).
// Kural (Birdie görsel üretim kuralı 2026-11-29, bu uygulamada da geçerli): görsel yalnız süs katmanıdır; uygulama adı ve
// "dokun" ipucu KODDA durur (yerelleştirilir, büyük yazıda sarılır, ekran okuyucu okur), PNG'ye yazı gömülmez.
// Görsel Resources/acilis/acilis.jpg (1290×2796, yazısız); ekranı kırparak doldurur (ScaleAndCrop): top ve ağ ortada
// olduğu için 3:4 iPad'de de 9:19,5 telefonda da kadrajda kalır. Görsel yoksa düz lacivert zemin (çökmez).
// HIG: tüm ekran dokunma hedefi (≥ 44 pt); başlık göğün düz lacivertinde (#122244 üstünde #F6F1E7 ≈ 14:1), ipucu %72 koyu
// zeminli hap içinde (kort turuncusu üstünde de ≥ 7:1); güvenli alan içinde; Hareketi Azalt'ta solma yok, anında kapanır.
// Canlılık (2026-12-08, yasin: "canlı bir loading hissi veren bir gif ... zekice bir şey"): GIF değil kod. Servis öncesi
// ritüel: top ön kortta sabit yükseklikte seker (oyuncunun servisten önce topu sektirmesi), dokununca top yukarı atılır
// (servis atışı) ve perde solarken maç senin servisinle açılır; bekleme ile oyunun ilk hareketi aynı jest olur. Neden GIF değil:
// Unity GIF oynatmaz, kare dizisi 60 fps'te takılır ve ağırdır; iki dönüşüm (translate/scale/rotate) yerleşim tetiklemez,
// ayırma yapmaz. Top dokusu simgedeki topun kendisi (Resources/acilis/top.png, simgeden kesildi; yeni görsel üretilmedi).
// İleride gerçek yükleme (varlık, çevrimiçi) gelirse aynı sekme onun göstergesi olur; şimdilik sahte bekleme YOK, oyun hazır.
// Hareketi Azalt: top yerde durur, sekme ve atış yok.
// Maç perde açıkken ilerlemez (GameRoot); kapanınca görsel bellekten atılır (≈ 14 MB ham, oyunda gerekmez).
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public class Acilis : MonoBehaviour
    {
        const float SOLMA = .25f;   // sn; çıkış kısa ve ease-out (giriş animasyonu yok: ilk kare tam görünür)
        const float PERIYOT = .62f, EZILME = .07f;   // sn; el sektirmesi temposu (~97/dk). Temasın iki yanında periyodun %7'si ezilir
        UIDocument doc; VisualElement perde, icerik, topE, golge; Texture2D gorsel, topDoku; bool kuruldu; float kapanT = -1f, saat, cap, yer, tepe;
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
            // Gölge + top (perdenin çocuğu, içerikten önce çizilir; yazıların altında kalır). Konum Yerles()'te, hareket Update'te.
            golge = new VisualElement(); golge.pickingMode = PickingMode.Ignore; golge.style.position = Position.Absolute; golge.style.backgroundColor = new Color(.16f, .055f, .024f, .5f);
            topE = new VisualElement(); topE.pickingMode = PickingMode.Ignore; topE.style.position = Position.Absolute;
            topDoku = Resources.Load<Texture2D>("acilis/top");
            if (topDoku != null) topE.style.backgroundImage = new StyleBackground(topDoku); else topE.style.backgroundColor = Kit.Hex("#D7F23C");
            perde.Insert(0, golge); perde.Insert(1, topE);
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
            if (topDoku != null) { topE.style.backgroundImage = StyleKeyword.None; Resources.UnloadAsset(topDoku); topDoku = null; }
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
                // Top: çap genişliğin %13,5'i; zemin, ipucu hapının (alt 40 pt + ~48 pt yükseklik) 16 pt üstü; tepe yüksekliğin %16,5'i.
                cap = Screen.width * .135f; yer = Screen.height - s.yMin - Hud.Pt(104); tepe = Screen.height * .165f;
                topE.style.width = cap; topE.style.height = cap; topE.style.left = Screen.width * .5f - cap * .5f; topE.style.top = yer - cap;
                float k = cap * .5f; if (topDoku == null) topE.style.borderTopLeftRadius = topE.style.borderTopRightRadius = topE.style.borderBottomLeftRadius = topE.style.borderBottomRightRadius = k;
                golge.style.width = cap; golge.style.height = cap * .18f; golge.style.left = Screen.width * .5f - cap * .5f; golge.style.top = yer - cap * .09f;
                golge.style.borderTopLeftRadius = golge.style.borderTopRightRadius = golge.style.borderBottomLeftRadius = golge.style.borderBottomRightRadius = cap * .5f;
            }
            float dt = Mathf.Min(.05f, Time.unscaledDeltaTime);
            if (!His.hareketAzalt)
            {
                saat += dt; float h, sx = 1f, sy = 1f, aci = -150f * saat;
                if (kapanT < 0f)
                {   // sekme: parabol (sabit tepe = el itişi), temasın yanında ezilme (hacim korunur gibi: en genişler, boy kısalır)
                    float u = (saat % PERIYOT) / PERIYOT, p = 2f * u - 1f; h = tepe * (1f - p * p);
                    float e = 1f - Mathf.Clamp01(Mathf.Min(u, 1f - u) / EZILME); sx = 1f + .14f * e; sy = 1f - .20f * e;
                }
                else
                {   // atış: yukarı hızlanarak çıkar (servis atışı), perde solarken ekranın üstünden kaybolur
                    float a = 1f - Mathf.Clamp01(kapanT / SOLMA); h = Screen.height * (.25f * a + 1.2f * a * a); aci -= 500f * a;
                }
                topE.style.translate = new Translate(0f, -h, 0f);
                topE.style.scale = new Scale(new Vector3(sx, sy, 1f)); topE.style.rotate = new Rotate(aci);
                topE.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(sy < 1f ? 100 : 50), 0f);   // ezilirken taban yerde kalır
                float q = Mathf.Clamp01(1f - h / (tepe * 1.6f));   // gölge: top yükseldikçe küçülür ve solar
                golge.style.scale = new Scale(new Vector3(.55f + .45f * q, 1f, 1f)); golge.style.opacity = q;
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
