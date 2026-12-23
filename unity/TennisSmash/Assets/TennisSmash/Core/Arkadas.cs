// Arkadaş listesi (2026-12-22, yol haritası madde 18): eklenen kodlar, aradaki maçlar, benim adım, kimliğim ve tarz sayacım. Saf C#;
// kalıcılık metni Game/Kayit'ta, iCloud birleştirmesi burada (Core/Bulut.cs çağırır).
// Kurallar: arkadaş maçı kariyeri ve turnuvayı etkilemez; aradaki maç sayısı yalnız artar. Silinen arkadaş listede gizlenir, kaydı
// durur: kodu yeniden eklenince aradaki skor geri gelir, öbür telefondaki kayıt da onu diriltmez (degis sayacı büyük olan geçerli).
using System;
using System.Collections.Generic;
using System.Text;

namespace TennisSmash.Core
{
    public class Arkadas
    {
        public ArkadasKod kod; public int gal, yen, sonBen = -1, sonO = -1, degis; public bool silindi;
        public int Oynanan { get { return gal + yen; } }
        public string Kaydet() { return kod.Yaz() + ":" + gal + ":" + yen + ":" + sonBen + ":" + sonO + ":" + degis + ":" + (silindi ? 1 : 0); }
        public static Arkadas Oku(string s)
        {
            var p = (s ?? "").Split(':'); ArkadasKod k; if (p.Length < 7 || ArkadasKod.Bul(p[0], out k) != ArkadasKod.Sonuc.Tamam) return null;
            int v; var a = new Arkadas { kod = k }; if (int.TryParse(p[1], out v)) a.gal = Math.Max(0, v); if (int.TryParse(p[2], out v)) a.yen = Math.Max(0, v);
            if (int.TryParse(p[3], out v)) a.sonBen = Math.Max(-1, v); if (int.TryParse(p[4], out v)) a.sonO = Math.Max(-1, v); if (int.TryParse(p[5], out v)) a.degis = Math.Max(0, v); a.silindi = p[6] == "1"; return a;
        }
    }

    public class ArkadasDefter
    {
        public const int MAX = 20;
        public int kimlik; public string ad = ""; public readonly TarzSayac tarz = new TarzSayac(); public readonly List<Arkadas> liste = new List<Arkadas>();

        public Arkadas Bul(int kim) { foreach (var a in liste) if (a.kod.kimlik == kim) return a; return null; }
        public List<Arkadas> Gorunen() { var l = new List<Arkadas>(); foreach (var a in liste) if (!a.silindi) l.Add(a); return l; }

        public enum EkleSonuc { Eklendi, Yenilendi, Ayni, Eski, Kendin, KodYok, Bozuk, YeniSurum, Dolu }
        public EkleSonuc Ekle(string metin, out Arkadas kim)
        {
            kim = null; ArkadasKod k; var s = ArkadasKod.Bul(metin, out k);
            if (s == ArkadasKod.Sonuc.Yok) return EkleSonuc.KodYok; if (s == ArkadasKod.Sonuc.Bozuk) return EkleSonuc.Bozuk; if (s == ArkadasKod.Sonuc.YeniSurum) return EkleSonuc.YeniSurum;
            if (kimlik != 0 && k.kimlik == kimlik) return EkleSonuc.Kendin;
            kim = Bul(k.kimlik);
            if (kim == null) { if (Gorunen().Count >= MAX) return EkleSonuc.Dolu; kim = new Arkadas { kod = k }; liste.Insert(0, kim); return EkleSonuc.Eklendi; }
            bool geri = kim.silindi; if (geri && Gorunen().Count >= MAX) { kim = null; return EkleSonuc.Dolu; }
            if (geri) { kim.silindi = false; kim.degis++; }
            if (k.mac < kim.kod.mac) return geri ? EkleSonuc.Eklendi : EkleSonuc.Eski;
            bool ayni = k.Yaz() == kim.kod.Yaz(); kim.kod = k; return geri ? EkleSonuc.Eklendi : ayni ? EkleSonuc.Ayni : EkleSonuc.Yenilendi;
        }
        public void Sil(Arkadas a) { if (a != null && !a.silindi) { a.silindi = true; a.degis++; } }
        public static void MacYaz(Arkadas a, bool kazandim, int ben, int o) { if (a == null) return; if (kazandim) a.gal++; else a.yen++; a.sonBen = ben; a.sonO = o; }

        // "1;kimlik;ad;tarz;arkadaş|arkadaş|…": ad ve kod bu ayraçları içeremez (ArkadasKod.ABECE).
        public string Kaydet()
        {
            var sb = new StringBuilder("1;"); sb.Append(kimlik).Append(';').Append(ArkadasKod.Temizle(ad)).Append(';').Append(tarz.Kaydet()).Append(';');
            for (int i = 0; i < liste.Count; i++) { if (i > 0) sb.Append('|'); sb.Append(liste[i].Kaydet()); } return sb.ToString();
        }
        public bool Yukle(string s)
        {
            kimlik = 0; ad = ""; liste.Clear(); tarz.Yukle("");
            var p = (s ?? "").Split(';'); if (p.Length < 5 || p[0] != "1") return false;
            int v; if (int.TryParse(p[1], out v)) kimlik = v & 0xFFFFFF; ad = ArkadasKod.Temizle(p[2]); tarz.Yukle(p[3]);
            foreach (var q in p[4].Split('|')) { var a = Arkadas.Oku(q); if (a != null && Bul(a.kod.kimlik) == null) liste.Add(a); } return true;
        }
        // on = önde olan kayıt (Core/Bulut.cs). Kimlik, ad ve tarz: tarzı daha çok maç görmüş kayıttan (eşitse öndekinden); arkadaşlar birleşir.
        public static string Birlestir(string on, string arka)
        {
            var r = new ArkadasDefter(); var o = new ArkadasDefter(); bool vr = r.Yukle(on), vo = o.Yukle(arka); if (!vr) return vo ? arka : on ?? ""; if (!vo) return on;
            if (o.tarz.mac > r.tarz.mac) { r.tarz.Yukle(o.tarz.Kaydet()); if (o.kimlik != 0) r.kimlik = o.kimlik; if (o.ad.Length > 0) r.ad = o.ad; }
            if (r.kimlik == 0) r.kimlik = o.kimlik; if (r.ad.Length == 0) r.ad = o.ad;
            foreach (var a in o.liste)
            {
                var b = r.Bul(a.kod.kimlik); if (b == null) { r.liste.Add(a); continue; }
                if (a.kod.mac > b.kod.mac) b.kod = a.kod; if (a.Oynanan > b.Oynanan) { b.sonBen = a.sonBen; b.sonO = a.sonO; }
                b.gal = Math.Max(b.gal, a.gal); b.yen = Math.Max(b.yen, a.yen); if (a.degis > b.degis) { b.degis = a.degis; b.silindi = a.silindi; }
            }
            return r.Kaydet();
        }
    }
}
