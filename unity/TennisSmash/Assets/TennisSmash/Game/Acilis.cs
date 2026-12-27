// Açılış perdesi (2026-12-08, yasin'in gönderdiği "Gün batımı kortu" görseli: toprak kort, lacivert gök, topspin yayı).
// Kural (Birdie görsel üretim kuralı 2026-11-29, bu uygulamada da geçerli): görsel yalnız süs katmanıdır; uygulama adı ve
// "dokun" ipucu KODDA durur (yerelleştirilir, büyük yazıda sarılır, ekran okuyucu okur), PNG'ye yazı gömülmez.
// Görsel Resources/acilis/acilis.jpg (1290×2796, yazısız); ekranı kırparak doldurur (ScaleAndCrop): top ve ağ ortada
// olduğu için 3:4 iPad'de de 9:19,5 telefonda da kadrajda kalır. Görsel yoksa düz lacivert zemin (çökmez).
// HIG: tüm ekran dokunma hedefi (≥ 44 pt); başlık göğün düz lacivertinde (#122244 üstünde #F6F1E7 ≈ 14:1), ipucu %72 koyu
// zeminli hap içinde (kort turuncusu üstünde de ≥ 7:1); güvenli alan içinde; Hareketi Azalt'ta solma yok, anında kapanır.
// Canlılık (2026-12-08, yasin: "canlı bir loading hissi veren bir gif ... zekice bir şey"): GIF değil kod, ve yeni nesne yok.
// İlk deneme ön kortta seken ikinci bir toptu; yasin: "zaten bir top görseli var, 2. top tezat yaratıyor". Bu yüzden görseldeki
// büyük topun KENDİSİ döner (yükleme göstergesi = topspin): top görselden iki katmana ayrıldı (tool yok, tek seferlik kesim):
// acilis/top.png = ışığı düzlenmiş keçe + dikiş (döner), acilis/top_isik.png = topun kendi gölgesi (dönmez; ışık yönü sabit
// kalır, yoksa gölge de döner ve top kâğıt disk gibi görünür). Katman, görseldeki topun tam üstüne oturur (1,5 px taşar).
// Dokununca dönüş hızlanır ve perde solar: maç senin servisinle açılır. Neden GIF değil: Unity GIF oynatmaz, kare dizisi
// ağırdır; tek rotate dönüşümü yerleşim tetiklemez, ayırma yapmaz. Sahte bekleme YOK (oyun hazır); gerçek yükleme gelirse
// aynı dönüş onun göstergesi olur. Hareketi Azalt: katman hiç çizilmez, görsel olduğu gibi durur.
// Maç perde açıkken ilerlemez (GameRoot); kapanınca görsel bellekten atılır (≈ 14 MB ham, oyunda gerekmez).
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public class Acilis : MonoBehaviour
    {
        const float SOLMA = .25f;   // sn; çıkış kısa ve ease-out (giriş animasyonu yok: ilk kare tam görünür)
        const float GW = 1290f, GH = 2796f, TX = 595f, TY = 968f, TN = 452f;   // görsel boyu ve top katmanının görseldeki kutusu (px)
        const float DONUS = 180f;   // °/sn, saat yönü; 2 sn'de bir tur: sakin, "çalışıyor" hissi (hızlı dönüş telaş okunur)
        UIDocument doc; VisualElement perde, icerik, topE, isikE; Texture2D gorsel, topDoku, isikDoku; bool kuruldu; float kapanT = -1f, aci;
        Rect sonGuvenli; int sonW, sonH;
        public bool Acik { get; private set; }
        public System.Action Dokun; public VisualElement Kok { get { return perde; } }   // ekran okuyucu (Game/Erisim.cs)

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
            var ipucu = new Label(Core.Dil.T("Başlamak için dokun")); ipucu.pickingMode = PickingMode.Ignore;
            ipucu.style.color = Color.white; ipucu.style.fontSize = Hud.Pt(17); ipucu.style.unityTextAlign = TextAnchor.MiddleCenter; ipucu.style.whiteSpace = WhiteSpace.Normal;
            ipucu.style.backgroundColor = new Color(.06f, .08f, .11f, .72f); float k = Hud.Pt(22);
            ipucu.style.borderTopLeftRadius = ipucu.style.borderTopRightRadius = ipucu.style.borderBottomLeftRadius = ipucu.style.borderBottomRightRadius = k;
            ipucu.style.paddingTop = ipucu.style.paddingBottom = Hud.Pt(12); ipucu.style.paddingLeft = ipucu.style.paddingRight = Hud.Pt(20);
            ipucu.style.marginBottom = Hud.Pt(40); ipucu.style.marginLeft = ipucu.style.marginRight = Hud.Pt(24);
            Erisim.Isle(baslik, ErisimRol.Baslik); Erisim.Isle(ipucu, ErisimRol.Dugme, () => { if (Dokun != null) Dokun(); });
            icerik.Add(ipucu);
            // Dönen top katmanı (perdenin ilk çocukları; yazıların altında). Yalnız arka plan görseli varsa ve Hareketi Azalt kapalıysa.
            if (gorsel != null && !His.hareketAzalt)
            {
                topDoku = Resources.Load<Texture2D>("acilis/top"); isikDoku = Resources.Load<Texture2D>("acilis/top_isik");
                if (topDoku != null && isikDoku != null)
                {
                    topE = new VisualElement(); topE.pickingMode = PickingMode.Ignore; topE.style.position = Position.Absolute; topE.style.backgroundImage = new StyleBackground(topDoku);
                    isikE = new VisualElement(); isikE.pickingMode = PickingMode.Ignore; isikE.style.position = Position.Absolute; isikE.style.backgroundImage = new StyleBackground(isikDoku);
                    perde.Insert(0, topE); perde.Insert(1, isikE);
                }
            }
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
            if (topE != null) { topE.style.backgroundImage = StyleKeyword.None; isikE.style.backgroundImage = StyleKeyword.None; }
            if (topDoku != null) { Resources.UnloadAsset(topDoku); topDoku = null; }
            if (isikDoku != null) { Resources.UnloadAsset(isikDoku); isikDoku = null; }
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
                if (topE != null)
                {   // ScaleAndCrop eşlemesi: görsel ekranı kırparak doldurur, ortalanır → katman görseldeki topla çakışır (her oranda)
                    float o = Mathf.Max(Screen.width / GW, Screen.height / GH), n = TN * o;
                    float x = Screen.width * .5f + (TX - GW * .5f) * o, y = Screen.height * .5f + (TY - GH * .5f) * o;
                    topE.style.left = x; topE.style.top = y; topE.style.width = n; topE.style.height = n;
                    isikE.style.left = x; isikE.style.top = y; isikE.style.width = n; isikE.style.height = n;
                }
            }
            if (topE != null)
            {   // kapanırken dönüş 3 katına hızlanır (vuruş öncesi gerilim), perdeyle birlikte solar
                float hiz = kapanT >= 0f ? DONUS * (1f + 2f * (1f - Mathf.Clamp01(kapanT / SOLMA))) : DONUS;
                aci += hiz * Mathf.Min(.05f, Saat.Dt); if (aci >= 360f) aci -= 360f;
                topE.style.rotate = new Rotate(aci);
            }
            if (kapanT >= 0f)
            {
                kapanT -= Saat.Dt; float u = Mathf.Clamp01(kapanT / SOLMA);
                perde.style.opacity = u * u;   // 1→0, sona doğru yavaşlar
                if (kapanT <= 0f) Bitir();
            }
        }
    }
}
