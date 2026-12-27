// Arkadaş maçının Game tarafı (2026-12-22, yol haritası madde 18; Core/Tarz.cs, Core/ArkadasKod.cs, Core/Arkadas.cs): benim kodum, mesajla
// gönderme, panodan ekleme. Defterin kendisi Kayit.AD (PlayerPrefs + iCloud, diğer kayıtlarla aynı yol).
// Pano yalnız oyuncu "Kodu yapıştır"a basınca okunur (iOS 16+ kendi iznini sorar); açılışta ya da arka planda hiç okunmaz.
using TennisSmash.Core;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace TennisSmash.Game
{
    public static class ArkadasKayit
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void TenisMetinPaylas(string metin);
        static void Paylas(string s) { try { TenisMetinPaylas(s); } catch (System.Exception) { GUIUtility.systemCopyBuffer = s; } }
#else
        static void Paylas(string s) { GUIUtility.systemCopyBuffer = s; }
#endif
        // Tarz en az bir maçtan sonra vardır; ondan önce gönderilecek bir şey yok.
        public static bool TarzVar { get { return Kayit.AD.tarz.mac > 0; } }

        public static ArkadasKod KendiKod()
        {
            var D = Kayit.AD; if (D.kimlik == 0) { D.kimlik = Random.Range(1, 1 << 24); Kayit.Kaydet(); }
            var k = new ArkadasKod { kimlik = D.kimlik, mac = D.tarz.mac, ad = D.ad, seviye = Kayit.I.Seviye, kip = Zorluk.Kip, tarz = D.tarz.Ozet(), kisi = Kayit.kisi.Kod() };
            for (int i = 0; i < k.kademe.Length; i++) k.kademe[i] = Kayit.I.kademe[i];
            for (int i = 0; i < k.giyili.Length; i++) k.giyili[i] = Kayit.giyili[i]; for (int i = 0; i < ArkadasKod.AKS_N; i++) k.aksesuar[i] = Kayit.giyili[Katalog.AKSESUAR_ILK + i];
            return k;
        }
        // Mesajın tamamı kopyalanıp yapıştırılabilir: ArkadasKod.Bul kodu metnin içinde bulur.
        public static string Mesaj() { return Dil.F("{0} seni Tennis Smash'te maça çağırıyor. Bu mesajı kopyala, oyunda Arkadaş ekranında Kodu yapıştır'a dokun.", Dil.Ad(Kayit.AD.ad)) + "\n\n" + KendiKod().Yaz(); }
        public static void Gonder() { Paylas(Mesaj()); }
        // Canlı maç odası (2026-12-23, Game/Menu.Canli.cs): kod mesajın içinde; arkadaş rakamları kendi oyununda yazar.
        public static string OdaMesaj(int kod) { return Dil.F("{0} seni Tennis Smash'te canlı maça çağırıyor. Oyunda Arkadaş maçı ekranında Canlı maç, sonra Odaya katıl'a dokun ve bu kodu yaz: {1}", Dil.Ad(Kayit.AD.ad), kod); }
        public static void OdaGonder(int kod) { Paylas(OdaMesaj(kod)); }

        public static ArkadasDefter.EkleSonuc Yapistir(out Arkadas kim) { return Ekle(GUIUtility.systemCopyBuffer, out kim); }
        public static ArkadasDefter.EkleSonuc Ekle(string metin, out Arkadas kim)
        {
            var s = Kayit.AD.Ekle(metin, out kim);
            if (s == ArkadasDefter.EkleSonuc.Eklendi || s == ArkadasDefter.EkleSonuc.Yenilendi) Kayit.Kaydet(); return s;
        }
        // Biten ya da bırakılan maçın tarzı deftere (Kaydet çağıranda; antrenman sayılmaz).
        public static void TarzEkle(Match m) { if (m != null && !m.Antrenman && m.sayiAdet > 0) Kayit.AD.tarz.MacEkle(m.TarzTopla()); }
    }
}
