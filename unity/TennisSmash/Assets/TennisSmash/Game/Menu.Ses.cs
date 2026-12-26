// Ses ayarı ve kayıt sahipleri (2026-12-26, yasin: "oyundaki sesleri profesyonel şekilde kullanmalıyız"; Game/Ses.cs).
//  • Sesler: Açık / Seyircisiz / Kapalı. Tribünü sevmeyen vuruş ve sekmeyi duymayı sürdürür. Seçim telefonda kalır, hemen geçerli.
//  • Ses kayıtları: kayıtların sahipleri ve lisans metni (Resources/ses/LISANSLAR.txt). CC BY 4.0 bunu uygulamanın içinde ister;
//    metin lisansın kendi dilinde (İngilizce) kalır. Satırın altında açılır, ayrı ekran yok.
using TennisSmash.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public partial class Menu
    {
        static readonly string[] SES_AD = { "Açık", "Seyircisiz", "Kapalı" };
        static readonly string[] SES_ACIKLAMA = { "Vuruş, sekme, kort ve tribün.", "Vuruş, sekme ve kort. Alkış ve uğultu yok.", "Oyun sessiz. Titreşim kalır." };
        bool sesKaynakAcik; internal void TurSesKaynak() { sesKaynakAcik = true; Kur(); }
        void SesSatiri(VisualElement ak)
        {
            AyarSatir(ak, "simge_ses", "Sesler", SES_ACIKLAMA[Ses.Kip], null, true);
            var s = Secici(SES_AD, Ses.Kip, i => { Ses.Ayarla(i); Kur(); }); s.style.marginBottom = Pt(8); ak.Add(s);
            foreach (var d in s.Children()) d.style.flexBasis = StyleKeyword.Auto;   // "Seyircisiz" / "No crowd" dilimine sığsın
        }
        void SesKaynakSatiri(VisualElement ak)
        {
            AyarSatir(ak, "simge_bilgi", "Ses kayıtları", "Kayıtların sahipleri ve lisansları.", AyarDugme(Ikincil(sesKaynakAcik ? "Kapat" : "Aç", D_KUCUK, null, () => { sesKaynakAcik = !sesKaynakAcik; Kur(); }, Y_YARDIM)), true);
            if (!sesKaynakAcik) return; var t = Resources.Load<TextAsset>("ses/LISANSLAR"); if (t == null) return;
            var y = Yazi("", Y_DIP, SOLUK); y.text = t.text; y.enableRichText = false; y.style.whiteSpace = WhiteSpace.Normal; y.style.marginBottom = Pt(8); ak.Add(y);
        }
    }
}
