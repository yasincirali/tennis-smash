// App Store köprüsü (2026-12-22, yol haritası madde 15). Üçüncü taraf SDK yok: Plugins/iOS/TenisMagaza.mm Apple'ın StoreKit'iyle
// konuşur, burası olayları okur ve teslimi Core/Paket.cs'e yazdırır. iOS dışında (Editor, Linux ekran turu) köprü yoktur.
// Kurallar:
//  • Ürünler App Store Connect'te tanımlı değilse (bugün) ya da ağ yoksa liste boş gelir: Satilir false, Dükkan'da paket bölümü
//    hiç çizilmez. Fiyat her zaman mağazanın yerel fiyat metni; oyun fiyat yazmaz.
//  • Teslim sırası: Top ve parça kayda ve diske yazılır (Kayit.PaketTeslim), işlem ondan sonra kapatılır (Bitir). Arada uygulama
//    kapanırsa mağaza işlemi yeniden verir; defter aynı kimliğe ikinci kez Top yazmaz.
//  • Olaylar yalnız maç yokken işlenir (GameRoot.Update, menü açıkken): rallide kayıt ve disk işi olmaz.
//  • Satın alma sürerken ikinci dokunuş yok sayılır; mağaza hiç yanıt vermezse BEKLE sn sonra düğmeler yeniden açılır.
using System;
using System.Collections.Generic;
using TennisSmash.Core;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace TennisSmash.Game
{
    public static class Magaza
    {
        public static bool TurZorla;   // ekran turu: paket bölümü örnek fiyatlarla çizilsin
        const float BEKLE = 90f;
        static readonly Dictionary<string, string> fiyat = new Dictionary<string, string>();
        static bool basladi; static float surenT = -1f, yokla;
        public static string Suren { get; private set; }           // satın alınmakta olan ürün ("geri" = geri yükleme)
        public static bool Suruyor { get { return Suren != null && Time.unscaledTime - surenT < BEKLE; } }
        public static string Bildirim = "";                         // Dükkan'daki tek satır durum yazısı (Dil anahtarı)
        public static Action Degisti;                               // liste ya da satın alma durumu değişti: Dükkan yenilensin
        public static Action<int> Verildi;                          // teslim edildi (Top; destekçi geri yüklemede 0)

        public static string Fiyat(string id) { if (TurZorla) return "₺99,99"; string f; return fiyat.TryGetValue(id, out f) ? f : null; }
        public static bool Satilir(string id) { return Fiyat(id) != null; }
        public static bool Acik { get { if (Satilir(PaketDefter.DESTEK)) return true; foreach (var p in PaketDefter.P) if (Satilir(p.id)) return true; return false; } }
        static void Bitti() { Suren = null; }

        public static void Al(string id)
        {
            if (Suruyor || !Satilir(id)) return;
            Bildirim = ""; Suren = id; surenT = Time.unscaledTime; if (Degisti != null) Degisti();
#if UNITY_IOS && !UNITY_EDITOR
            try { if (TenisMagazaAl(id) == 0) { Bitti(); Bildirim = "Bu telefonda satın alma kapalı."; if (Degisti != null) Degisti(); } }
            catch (Exception) { Bitti(); }
#endif
        }
        public static void GeriYukle()
        {
            if (Suruyor) return;
            Bildirim = ""; Suren = "geri"; surenT = Time.unscaledTime; if (Degisti != null) Degisti();
#if UNITY_IOS && !UNITY_EDITOR
            try { TenisMagazaGeriYukle(); } catch (Exception) { Bitti(); }
#endif
        }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void TenisMagazaBasla(string urunler);
        [DllImport("__Internal")] static extern int TenisMagazaAl(string urun);
        [DllImport("__Internal")] static extern void TenisMagazaGeriYukle();
        [DllImport("__Internal")] static extern void TenisMagazaBitir(string kimlik);
        [DllImport("__Internal")] static extern string TenisMagazaOlay();
#endif
        // Açılışta bir kez: işlem gözcüsü (yarım kalmış satın alma burada gelir) ve ürün listesi.
        public static void Basla()
        {
            if (basladi) return; basladi = true;
#if UNITY_IOS && !UNITY_EDITOR
            var ad = new List<string>(); foreach (var p in PaketDefter.P) ad.Add(p.id); ad.Add(PaketDefter.DESTEK);
            try { TenisMagazaBasla(string.Join(",", ad.ToArray())); } catch (Exception) { }
#endif
        }
        // Saniyede dört kez, yalnız maç yokken (GameRoot). Olay satırı alanları sekmeyle ayrılır (TenisMagaza.mm notu).
        public static void Yokla()
        {
#if UNITY_IOS && !UNITY_EDITOR
            if (!basladi || Time.unscaledTime < yokla) return; yokla = Time.unscaledTime + .25f;
            for (int i = 0; i < 8; i++)
            {
                string o; try { o = TenisMagazaOlay(); } catch (Exception) { return; }
                if (string.IsNullOrEmpty(o)) return;
                Isle(o.Split('\t'));
            }
#endif
        }
        // Tek olay: "urun <id> <fiyat>", "tamam <id> <kimlik> <geri 0/1>", "iptal <id>", "hata <id>", "bekliyor <id>",
        // "geritamam <adet>", "gerihata".
        public static void Isle(string[] a)
        {
            switch (a[0])
            {
                case "urun": if (a.Length > 2) fiyat[a[1]] = a[2]; break;
                case "tamam":
                    if (a.Length < 4) return;
                    bool geri = a[3] == "1"; int t = Kayit.PaketTeslim(a[1], a[2], geri, true);
#if UNITY_IOS && !UNITY_EDITOR
                    try { TenisMagazaBitir(a[2]); } catch (Exception) { }
#endif
                    if (Suren == a[1]) Bitti();
                    if (!geri) Bildirim = "Teşekkürler, paketin hesabında.";
                    if (Verildi != null) Verildi(t);
                    break;
                case "iptal": Bitti(); Bildirim = ""; break;
                case "hata": Bitti(); Bildirim = "Satın alma tamamlanmadı."; break;
                case "bekliyor": Bitti(); Bildirim = "Onay bekleniyor. Onaylanınca paketin gelir."; break;
                case "geritamam": Bitti(); Bildirim = a.Length > 1 && a[1] != "0" ? "Satın alımların geri yüklendi." : "Geri yüklenecek satın alma yok."; break;
                case "gerihata": Bitti(); Bildirim = "Geri yükleme tamamlanmadı."; break;
                default: return;
            }
            if (Degisti != null) Degisti();
        }
    }
}
