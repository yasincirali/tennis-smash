// Ödüllü video düğmeleri (2026-12-22, kural Core/OdulluVideo.cs, video Game/Reklam.cs). İki yer, ikisi de ikincil (krem) düğme:
//  • Maç sonu: ödül tablosunun hemen altında "Video izle: +N top". İzlenince düğmenin yerine ayrı bir "Video ödülü" satırı gelir;
//    tablodaki Toplam değişmez (yasin kuralı: reklamdan gelen ödül ayrı gösterilir). BİR MAÇ DAHA yerini ve rengini korur.
//  • Dükkan, günlük hediye kartı: bedava hediye alındıktan sonra bir kez. İzlenince yine ayrı satır.
// Video yüklü değilse, hak bittiyse ya da oyuncu yeniyse düğme hiç çizilmez; yerinde boşluk ya da pasif düğme kalmaz.
using TennisSmash.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public partial class Menu
    {
        bool videoAcik, videoGoruldu, videoIzlendi; int videoEk;

        // Yeni maç sonu paneli: önceki panelin sonucu (gördü mü, izledi mi) sayılır, bu maçın eki hesaplanır.
        void VideoMacSonu(MacOdul o)
        {
            if (videoAcik) Kayit.V.PanelKapandi(videoGoruldu, videoIzlendi);
            videoAcik = true; videoGoruldu = videoIzlendi = false; videoEk = OdulluVideo.Ek(OdulluVideo.Taban(o));
        }
        void VideoMacDugmesi(VisualElement kt)
        {
            if (videoIzlendi) { kt.Add(VideoSatir(videoEk)); return; }
            if (!Kayit.V.MacUygun(Kayit.Gun(), Kayit.I.galibiyet, videoEk, Reklam.Hazir)) return;
            videoGoruldu = true;
            var d = Ikincil(Dil.F("Video izle: +{0} top", videoEk), D_KUCUK, "simge_video", () => VideoAc(() => { videoIzlendi = true; Kayit.VideoMac(videoEk); }), Y_YARDIM);
            d.name = "video_dugme"; d.style.marginTop = Pt(12); kt.Add(d);
        }
        // Dükkan, günlük hediye kartının altı.
        void VideoHediyeDugmesi(VisualElement hk)
        {
            int g = Kayit.Gun(); bool alindi = !Kayit.I.HediyeHazir(g);
            if (Kayit.V.HediyeIzlendi(g)) { hk.Add(VideoSatir(OdulluVideo.HEDIYE_TOP)); return; }
            if (!Kayit.V.HediyeUygun(g, Kayit.I.galibiyet, alindi, Reklam.Hazir)) return;
            var d = Ikincil(Dil.F("Video izle: +{0} top", OdulluVideo.HEDIYE_TOP), D_KUCUK, "simge_video", () => VideoAc(Kayit.VideoHediye), Y_YARDIM);
            d.name = "video_dugme"; d.style.marginTop = Pt(8); hk.Add(d);
        }
        static VisualElement VideoSatir(int top)
        {
            var s = Kutu(true); s.name = "video_satir"; s.style.marginTop = Pt(12); s.style.backgroundColor = KART_SEC; Kose(s, 12); Dolgu(s, 8, 12); Cerceve(s, 1.5f, LIMON);
            var sm = Simge("simge_video", 18, LIMON); sm.style.marginRight = Pt(8); s.Add(sm);
            var l = Yazi("Video ödülü", Y_YARDIM, KREM, true); l.style.flexGrow = 1; l.style.flexShrink = 1; l.style.flexBasis = 0; s.Add(l);
            s.Add(TopSimge(14)); s.Add(Yazi("+" + top, Y_GOVDE, KREM, true)); return s;
        }
        // Video bitince panel yerinde yeniden kurulur; ödül çubuğu baştan dolmaz.
        bool videoSuruyor;
        void VideoAc(System.Action odul)
        {
            if (videoSuruyor) return; videoSuruyor = true;
            Reklam.Goster(ok => { videoSuruyor = false; if (ok) { odul(); root.His_Satin(); } if (Acik) { Kur(); OdulCubukDolu(); } });
        }
        void OdulCubukDolu() { odulT = 1f; if (odulCubuk != null) odulCubuk.style.width = Length.Percent(Mathf.Clamp01(odulHedef) * 100f); }

        // Ekran turu: düğmenin yolundan izle.
        public void TurVideoIzle() { VideoAc(() => { videoIzlendi = true; Kayit.VideoMac(videoEk); }); }
        public void TurVideoHediye() { VideoAc(Kayit.VideoHediye); }
    }
}
