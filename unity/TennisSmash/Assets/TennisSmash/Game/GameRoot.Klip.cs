// Sayı klibi akışı (2026-12-19, Core/SayiKlibi.cs): maç bitince en iyi sayı seçilir, maç sonu panelinde "En iyi sayını
// paylaş" görünür. Basınca panel kapanır, sayı kendi Match'iyle yeniden oynar (aynı kort, oyuncular, kamera yönetmeni, ses,
// vuruş efektleri; HUD gizli, titreşim yok) ve oynarken videoya çekilir (KlipKayit). Bitince iOS paylaşım sayfası açılır;
// arkada maç sonu paneli geri gelir (seviye çubuğu yeniden dolmaz). Tekrar sırasında ekrana dokunmak iptal eder.
//  • Kare sırası tekrar için: kaydedilmiş kareler gerçek süreye yetişecek kadar oynatılır (ekran yavaşsa tekrar ekranda yavaş
//    akar, videonun zaman damgası yine kaydın süresidir: video hep gerçek hızda). Bir çizim karesinde en çok bir video karesi
//    sınırı geçilir, böylece videoya giren her kare ekranda gerçekten çizilmiş karedir.
//  • Maçın akışına dokunmaz: kayıt yalnız girdileri yazar (Match.Kaydi), tekrar yalnız maç bittikten sonra ve oyuncu isterse.
using TennisSmash.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public partial class GameRoot
    {
        enum KlipFaz { Yok, Oynuyor, Bitiriliyor, Mesaj }
        KlipFaz kfaz; SayiTekrari tekrar; KlipKayit klip; UIDocument klipDoc; float tekrarSaat, mesajT; int klipSayi = -1, bitisKare; bool klipBasildi; string klipAdi; ITitresim titSakla; Hud hudSakla;
        public bool KlipAcik { get { return kfaz != KlipFaz.Yok; } }
        public SayiTekrari Tekrar { get { return tekrar; } }   // ekran turu
        public KlipKayit Klip { get { return klip; } }

        void KlipKur()
        {
            klip = KlipKayit.Build(transform);
            var g = new GameObject("klip_katman"); g.SetActive(false); g.transform.SetParent(transform, false);
            klipDoc = g.AddComponent<UIDocument>(); klipDoc.panelSettings = Hud.Panel(); klipDoc.sortingOrder = 30; g.SetActive(true);
            menu.KlipIstendi = KlipBasla;
        }

        // Maç bitti (ödül bloğu, panel açılmadan önce): paylaşılacak sayı.
        void KlipSec()
        {
            var k = match.Kaydi; klipSayi = k != null ? k.EnIyi() : -1;
            menu.klipEtiket = klipSayi >= 0 ? Menu.KlipAd(k.sayilar[klipSayi]) : null;
        }
        void KlipSifirla() { klipSayi = -1; if (menu != null) menu.klipEtiket = null; }

        public void KlipBasla() { KlipBasla(klipSayi); }
        // Ekran turu belirli bir sayıyı da oynatabilir.
        public void KlipBasla(int sayiNo)
        {
            var k = match.Kaydi;
            if (kfaz != KlipFaz.Yok || k == null || sayiNo < 0 || sayiNo >= k.sayilar.Count) return;
            tekrar = new SayiTekrari(k, sayiNo); tekrar.Sar();
            klipAdi = Menu.KlipAd(k.sayilar[sayiNo]);
            menu.Kapat(); hud.Goster(false);
            if (rakip != null) rakip.gameObject.SetActive(!tekrar.M.Makineli);
            Menu.KlipKatman(klipDoc.rootVisualElement, klipAdi, null);
            titSakla = his.titresim; his.titresim = new TitresimYok();   // tekrar titreşmez (oyuncu izliyor, oynamıyor)
            hudSakla = his.hud; his.hud = null;   // koç ipucu ve skor bandı tekrarda kurulmasın (HUD gizli; sayaçlar gerçek maçın kalır)
            tekrarSaat = 0f; kfaz = KlipFaz.Oynuyor; klipBasildi = false;   // düğmeye basan parmağın kalkışı iptal sayılmasın: yalnız tekrar başladıktan sonra basılan
            if (!klip.Basla(cam)) KlipMesaj("Video kaydedilemedi");
        }

        // GameRoot.Update tekrar açıkken yalnız bunu çağırır (girdi okunduktan sonra).
        void KlipKare(float dt)
        {
            switch (kfaz)
            {
                case KlipFaz.Oynuyor:
                    if (girdi.Basti) klipBasildi = true;
                    if (klipBasildi && girdi.Birakti) { KlipIptal(); return; }
                    tekrarSaat = Mathf.Min(tekrarSaat + dt, tekrar.KlipZaman + .25f);
                    int n = 0;
                    while (!tekrar.Bitti && tekrar.KlipZaman < tekrarSaat && n < 12)
                    {
                        if (n > 0 && tekrar.KlipZaman + 1e-4f >= klip.Sonraki) break;   // bu sınır videoya girmeli: önce çiz
                        float d; if (!tekrar.Adim(out d)) break; KlipGorunum(d); n++;
                    }
                    if (n > 0) klip.Kare(tekrar.KlipZaman);
                    if (tekrar.Bitti) { klip.Bitir(); kfaz = KlipFaz.Bitiriliyor; bitisKare = Time.frameCount; }
                    break;
                case KlipFaz.Bitiriliyor:
                    // Durum yazısı son kare videoya alındıktan sonraki karede (videoya girmesin).
                    if (Time.frameCount == bitisKare + 2 && klip.Oku() == KlipKayit.Durum.Bitiriliyor) Menu.KlipKatman(klipDoc.rootVisualElement, klipAdi, Dil.T("Video hazırlanıyor"));
                    var o = klip.Oku();
                    if (o == KlipKayit.Durum.Paylasim || o == KlipKayit.Durum.Bitti || o == KlipKayit.Durum.Bos) KlipKapat();
                    else if (o == KlipKayit.Durum.Hata) KlipMesaj("Video kaydedilemedi");
                    break;
                case KlipFaz.Mesaj:
                    if (girdi.Basti) klipBasildi = true;
                    mesajT -= dt; if (mesajT <= 0f || (klipBasildi && girdi.Birakti)) KlipKapat();
                    break;
            }
        }

        void KlipGorunum(float d)
        {
            var M = tekrar.M;
            ben.Sevinc(sevincNo, -1);
            top.Sync(M, d); ben.Sync(M, d); rakip.Sync(M, d);
            his.Isle(M);
            kamera.sevincTur = sevincNo; kamera.bantAlt = -1f; kamera.Sync(M, d, his.Sarsinti); CekimIsik();
        }

        void KlipMesaj(string metin)
        {
            klip.Iptal(); kfaz = KlipFaz.Mesaj; mesajT = 2.2f; klipBasildi = false;
            Menu.KlipKatman(klipDoc.rootVisualElement, klipAdi, Dil.T(metin));
        }

        void KlipIptal() { klip.Iptal(); KlipKapat(); }

        void KlipKapat()
        {
            kfaz = KlipFaz.Yok; tekrar = null;
            if (titSakla != null) { his.titresim = titSakla; titSakla = null; }
            if (hudSakla != null) { his.hud = hudSakla; hudSakla = null; }
            if (klipDoc != null && klipDoc.rootVisualElement != null) klipDoc.rootVisualElement.Clear();
            // Sahne maçın son haline döner (arkada maç sonu paneli): görünümler gerçek maçı bir kez okur.
            top.Sync(match, 0f); ben.Sync(match, 0f); rakip.Sync(match, 0f);
            if (rakip != null) rakip.gameObject.SetActive(!match.Makineli);
            if (match.faz == Faz.Bitti) menu.OdulDon();
            else { menu.Kapat(); hud.Goster(true); }   // yalnız ekran turu: tekrar süren maçın ortasında açıldı
        }

        // Ekran turu kancaları.
        public void KlipSecTur() { KlipSec(); }
        public void KlipIptalTur() { if (kfaz != KlipFaz.Yok) KlipIptal(); }
        public VisualElement KlipKok { get { return klipDoc != null ? klipDoc.rootVisualElement : null; } }
    }
}
