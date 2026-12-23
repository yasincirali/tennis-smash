// Canlı maç oturumu (2026-12-23): iki telefonun tanışması, maçın kurulması, olayların taşınması, kopma ve rövanş. Saf C#.
// Akış: bağlantı kurulunca iki taraf Selam yollar (sürüm, zar, arkadaş kodu, kort) → ikisi de aynı kuralla ortak ayarı çıkarır
// → maç kurulur. Ortak ayarın her satırı iki telefonda aynı sonucu verir (CanliTest sınar):
//  • Kort: odayı kuranın seçtiği. İki taraf da kuran ya da katılan görünürse zarı büyük olanınki.
//  • İlk servis: iki zarın toplamından; rövanşta öbürü.
//  • Güç eşittir: her yetenekte iki oyuncunun yüksek kademesi, zorlukta kolay olan. Arkadaş maçını kademe değil oyun belirlesin,
//    kimse kendi telefonunda alıştığından zayıf hissetmesin.
//  • Biçim: kariyerin mini seti (2 oyunu alan kazanır, 40-40 altın puan).
// Kopma: SESSIZ sn paket gelmezse "bağlantı zayıf"; KOPMA sn sürerse ya da arkadaş ayrılırsa maç yarım biter ve kimseye galibiyet ya da
// yenilgi yazılmaz. Arkadaş o süre içinde dönerse maç kaldığı sayıdan sürer (iletiler onaylanana dek yeniden gider).
using System;
using System.IO;
using System.Text;

namespace TennisSmash.Core
{
    public enum CanliDurum { Tanisma, Oynuyor, Bitti, Koptu, Ayrildi, SurumEski, SurumYeni, Uyumsuz }   // SurumEski: güncellemesi gereken BENİM oyunum

    public sealed class CanliOturum
    {
        public const double SESSIZ = 1.2, KOPMA = 20, KOPMA_SON = 90, TANISMA_MAX = 20;   // KOPMA_SON: maç bitti, rövanş kararı bekleniyor (video izleyen ya da klip paylaşan arkadaş)
        public const float TEKRAR_ESIK = 1f;
        public readonly CanliKanal kanal; public CanliDurum Durum { get; private set; } = CanliDurum.Tanisma;
        public readonly ArkadasKod ben; public ArkadasKod O { get; private set; }
        public int Zemin { get; private set; } public Kip Kip { get; private set; } public readonly int[] kademe = new int[5]; public int IlkServis { get; private set; }
        public bool Basladi { get; private set; }          // tanışma bitti: Game maçı kurabilir (MacAyar)
        public bool KarsiYok { get; private set; }         // arkadaş şu an yok (arka plan ya da sessizlik)
        public bool KarsiArka { get { return kanal.KarsiArka; } }
        public double YokT { get; private set; }           // ne zamandır yok (sn)
        public bool BenRovans { get; private set; } public bool ORovans { get; private set; }
        public int MacNo { get; private set; }             // rövanşta artar: Game yeni maç kurar
        readonly int zar, zemin; readonly bool kuran; double ilk = -1, arkaBas = -1; float sonGec = -1f; bool yokIletildi, arkada; Match mac, eski; readonly System.Collections.Generic.Queue<CanliOlay> oyun = new System.Collections.Generic.Queue<CanliOlay>();

        public CanliOturum(ArkadasKod ben, int zar, int zemin, bool kuran, Action<byte[]> yolla)
        {
            this.ben = ben; this.zar = zar; this.zemin = zemin; this.kuran = kuran; kanal = new CanliKanal(yolla);
            using (var ms = new MemoryStream()) using (var w = new BinaryWriter(ms)) { w.Write(zar); w.Write((byte)(kuran ? 1 : 0)); w.Write((byte)zemin); w.Write(Encoding.ASCII.GetBytes(ben.Yaz())); w.Flush(); kanal.Gonder(new CanliOlay { op = CanliOp.Selam, veri = ms.ToArray() }); }
        }

        void Tanis(byte[] v)
        {
            if (O != null || v.Length < 7) return; ArkadasKod k; if (ArkadasKod.Bul(Encoding.ASCII.GetString(v, 6, v.Length - 6), out k) != ArkadasKod.Sonuc.Tamam) { Durum = CanliDurum.Uyumsuz; return; }
            int z = BitConverter.ToInt32(v, 0); bool ok = v[4] != 0; int oz = v[5] > 2 ? 0 : v[5]; O = k;
            bool benSec = kuran != ok ? kuran : zar != z ? zar > z : ben.kimlik >= k.kimlik;
            Zemin = benSec ? zemin : oz; Kip = (Kip)Math.Min((int)ben.kip, (int)k.kip); for (int i = 0; i < 5; i++) kademe[i] = Math.Max(ben.kademe[i], k.kademe[i]);
            // zarların toplamı iki tarafta aynı; tekse zarı büyük olan başlar, çiftse öbürü
            bool buyuk = zar != z ? zar > z : ben.kimlik >= k.kimlik; IlkServis = (unchecked((uint)zar + (uint)z) & 1) == 1 == buyuk ? 0 : 1;
            Basladi = true; Durum = CanliDurum.Oynuyor;
        }

        public MatchOptions MacAyar(Style stil, Surface kort)
        { return new MatchOptions { kip = Kip, zemin = kort, stil = stil, yetenek = (int[])kademe.Clone(), skor = Kariyer.Bicim(0, 0), online = true, canli = true, degisimArasi = false, taktik = false, ilkServis = MacNo % 2 == 0 ? IlkServis : 1 - IlkServis }; }

        public void PaketAl(byte[] d, double an) { kanal.PaketAl(d, an); }

        // Her kare, match.Update'ten ÖNCE çağrılır (gelen olay aynı karede uygulansın); giden olaylar aynı çağrının başında önceki
        // karenin cikis'inden alınır. Sonra() Update'in hemen ardından çağrılırsa vuruş bir kare beklemeden gider.
        public void Kare(double an, Match m)
        {
            if (ilk < 0) ilk = an; if (m != null) mac = m;
            if (Durum >= CanliDurum.Koptu) { if (Durum == CanliDurum.SurumEski || Durum == CanliDurum.SurumYeni || Durum == CanliDurum.Ayrildi) kanal.Kare(an); return; }
            if (kanal.KarsiSurum >= 0 && kanal.KarsiSurum != Canli.PROTOKOL) { Durum = kanal.KarsiSurum > Canli.PROTOKOL ? CanliDurum.SurumEski : CanliDurum.SurumYeni; kanal.HemenYolla(an); return; }
            CanliOlay e;
            while (kanal.Al(out e))
            {
                switch (e.op)
                {
                    case CanliOp.Selam: Tanis(e.veri); break;
                    case CanliOp.Rovans: ORovans = true; break;
                    case CanliOp.Ayril: Durum = CanliDurum.Ayrildi; break;
                    case CanliOp.Vurus: e.Aynala(); oyun.Enqueue(e); break;
                    default: oyun.Enqueue(e); break;
                }
            }
            // Oyun olayları maçı bekler: tanışmadan ya da rövanştan hemen sonra gelen ilk servis, Game yeni maçı kurana dek kaybolmasın.
            if (m == eski) m = null; else if (m != null && !(BenRovans && ORovans)) while (oyun.Count > 0) m.Uzak(oyun.Dequeue());
            if (Durum >= CanliDurum.Koptu) return;
            double sus = an - (kanal.Aldi ? kanal.SonAlinan : ilk); bool yok = kanal.KarsiArka || sus > SESSIZ;
            if (yok && !KarsiYok) arkaBas = an - Math.Min(sus, SESSIZ); KarsiYok = yok; YokT = yok ? an - arkaBas : 0;
            if (YokT > (!Basladi ? TANISMA_MAX : Durum == CanliDurum.Bitti ? KOPMA_SON : KOPMA)) { Durum = CanliDurum.Koptu; return; }
            if (m != null)
            {
                if (yok != yokIletildi) { yokIletildi = yok; m.Uzak(new CanliOlay { op = CanliOp.Bekle, b = yok }); }
                float g = kanal.Gecikme; if (Math.Abs(g - sonGec) > .004f) { sonGec = g; m.Uzak(new CanliOlay { op = CanliOp.Gecikme, a = g }); }
                if (m.Uyumsuz || m.UzakBekleT > 5f) { Durum = CanliDurum.Uyumsuz; return; }
                if (m.faz == Faz.Bitti && Durum == CanliDurum.Oynuyor) Durum = CanliDurum.Bitti;
            }
            if (BenRovans && ORovans && Durum == CanliDurum.Bitti) { BenRovans = ORovans = false; MacNo++; eski = m; Durum = CanliDurum.Oynuyor; sonGec = -1f; yokIletildi = false; }
            Sonra(an, m);
        }
        public void Sonra(double an, Match m)
        {
            if (m != null && m != eski) { foreach (var c in m.cikis) kanal.Gonder(c); m.cikis.Clear(); }
            kanal.Kare(an);
        }

        public void Rovans() { if (Durum == CanliDurum.Bitti && !BenRovans) { BenRovans = true; kanal.Gonder(new CanliOlay { op = CanliOp.Rovans }); } }
        // Ayrılıyorum: hemen yollanır; taşıyıcı kapanmadan paketin çıkması için birkaç kez (kayba karşı).
        public void Ayril(double an) { if (Durum == CanliDurum.Ayrildi) return; Durum = CanliDurum.Ayrildi; kanal.Gonder(new CanliOlay { op = CanliOp.Ayril }); for (int i = 0; i < 3; i++) kanal.HemenYolla(an); }
        // Uygulama arka plana gidiyor / döndü. Dönüşte top bana geliyorduysa ve ara TEKRAR_ESIK'i geçtiyse sayı tekrar oynanır.
        public void Arkaplan(bool git, double an, float sure)
        {
            if (Durum >= CanliDurum.Koptu || git == arkada) return; arkada = git; kanal.Arka = git; if (!git) kanal.Uyandi(an);
            for (int i = 0; i < (git ? 3 : 1); i++) kanal.HemenYolla(an);
            if (!git && sure > TEKRAR_ESIK && mac != null) mac.Uzak(new CanliOlay { op = CanliOp.Tekrar });
        }
        public void TasiyiciKoptu() { if (Durum < CanliDurum.Koptu) Durum = CanliDurum.Koptu; }
    }
}
