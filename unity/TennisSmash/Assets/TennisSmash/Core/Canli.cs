// Canlı maç, tel biçimi ve kanal (2026-12-23, yol haritası madde 18'in ikinci yarısı: "Online: önce arkadaşın kayıtlı oyun tarzına
// karşı eşzamansız maç, sonra canlı maç"; yasin: "kalan geliştirmeleri de bitir"). Saf C#: ağ, saat ve GameKit dışarıdadır
// (Game/CanliBag.cs), bu yüzden iki sahte telefon, gecikme ve paket kaybı tool/unity_test/CanliTest.cs'te ölçülür.
//
// Neden kare kilidi (lockstep) ya da geri sarma değil: tenis sıra oyunudur, top bir an yalnız bir oyuncununkidir. Her topu
// KARŞILAYAN telefon karar verir (yetişti mi, içeride mi, let mi), vuran telefon yalnız vuruş anındaki top durumunu yollar.
// Böylece iki telefonun kayan nokta hesabının bit bit aynı çıkması gerekmez (kort aynalandığı için zaten çıkmaz), hiçbir vuruş
// geri alınmaz ve gecikme parmağa binmez: gelen top karşılayanda tam hızında, baştan başlar. Gecikmenin tamamı giden topun
// GÖRÜNEN uçuşuna yayılır (Match.Canli.cs UcusOran): 100 ms gidiş-dönüşte ~1,2 sn'lik uçuş ~%8 uzar.
//
// Taşıma güvenilmez pakettir (GameKit GKMatch, en çok 1000 bayt; Apple: "Limit the size of unreliable messages to 1000 bytes").
// Güvenilir ve sıralı teslimi burası sağlar: onaylanmamış her ileti TEKRAR sn'de bir yeniden gider. GameKit'in kendi güvenilir
// kipi seçilmedi: kayıpta yeniden deneme süresi belgede yok ve test edilemez; bizimkinde kayıp en çok ~TEKRAR sn ekler.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace TennisSmash.Core
{
    // Telde değer olarak gider: sıra DEĞİŞMEZ, yeni tür sona eklenir (ve Canli.PROTOKOL artar).
    public enum CanliOp : byte
    {
        Yok = 0, Selam = 1, Atis = 2, AtisIptal = 3, Vurus = 4, Sonuc = 5, Savur = 6, Rovans = 7, Ayril = 8,
        // Yalnız yerel (telde hiç gitmez; maç kaydı tekrar oynasın diye olay biçiminde): ölçülen gecikme, karşı taraf yok, sayı tekrarı.
        Gecikme = 100, Bekle = 101, Tekrar = 102
    }
    // Bir topun sonu. Match.KararVer uygular; canlı maçta karşılayan telefon yollar. Sıra DEĞİŞMEZ.
    public enum Karar : byte { File, KendiSaha, Aut, ServisFile, ServisAut, ServisKare, Let, Ace, Yetisemedi, Tekrar }

    public sealed class CanliOlay
    {
        public CanliOp op;
        // Vurus: temas anındaki top (atan oyuncunun kendi yönünde; alan taraf Aynala ile çevirir), vuranın yeri ve olay bilgisi.
        public bool servis, bh, havada, muk, super, file; public Vurus tip; public byte servisK, klip;
        public float x, y, z, vx, vy, vz, wx, wy, wz;          // top
        public float ox, oy, ovx, ovy, thx, thy, topar;         // oyuncu ve toparlanma hedefi
        public float q, hiz, donus, aci, guc, kavis, falso, nefes = 1f;   // nefes (2026-12-24, protokol 2): vuranın vuruştan sonraki nefesi (Core/Nefes.cs)
        // Sonuc
        public Karar karar; public ushort skorBen, skorO; public byte ralli;
        // Yerel olaylar: a = gecikme (sn), b = bekle
        public float a; public bool b;
        public byte[] veri;                                    // Selam

        // Kortu 180° döndürür: iki telefonda da oyuncu yakın tarafta (Match.cs "Taraflar"). Yön ve sağ/sol korunur.
        public void Aynala()
        {
            x = Court.CW - x; y = Court.L - y; vx = -vx; vy = -vy; wx = -wx; wy = -wy;
            ox = Court.CW - ox; oy = Court.L - oy; ovx = -ovx; ovy = -ovy; thx = Court.CW - thx; thy = Court.L - thy;
        }

        public static readonly string[] KLIP = { "fh_open", "fh_topspin", "fh_slice", "fh_stretch", "fh_volley", "bh2_drive", "bh1_slice", "bh_stretch", "bh_volley", "overhead", "serve_flat", "serve_kick" };
        public static byte KlipNo(string k) { int i = Array.IndexOf(KLIP, k); return (byte)(i < 0 ? 0 : i); }
        public string Klip { get { return KLIP[klip < KLIP.Length ? klip : 0]; } }

        public byte[] Yaz()
        {
            using (var ms = new MemoryStream(96)) using (var w = new BinaryWriter(ms))
            {
                w.Write((byte)op);
                switch (op)
                {
                    case CanliOp.Vurus:
                        w.Write((byte)((servis ? 1 : 0) | (bh ? 2 : 0) | (havada ? 4 : 0) | (muk ? 8 : 0) | (super ? 16 : 0) | (file ? 32 : 0))); w.Write((byte)tip); w.Write(servisK); w.Write(klip);
                        foreach (float f in new[] { x, y, z, vx, vy, vz, wx, wy, wz, ox, oy, ovx, ovy, thx, thy, topar, q, hiz, donus, aci, guc, kavis, falso, nefes }) w.Write(f);
                        break;
                    case CanliOp.Sonuc: w.Write((byte)karar); w.Write(skorBen); w.Write(skorO); w.Write(ralli); break;
                    case CanliOp.Savur: w.Write((byte)(bh ? 1 : 0)); w.Write(klip); break;
                    case CanliOp.Selam: w.Write((ushort)veri.Length); w.Write(veri); break;
                }
                w.Flush(); return ms.ToArray();
            }
        }

        // Dışarıdan gelen veri: bilinmeyen tür, kısa ileti, sayı olmayan ya da akla sığmayan değer null döner (ileti yok sayılır).
        public static CanliOlay Oku(byte[] d)
        {
            try
            {
                using (var r = new BinaryReader(new MemoryStream(d)))
                {
                    var e = new CanliOlay { op = (CanliOp)r.ReadByte() };
                    switch (e.op)
                    {
                        case CanliOp.Atis: case CanliOp.AtisIptal: case CanliOp.Rovans: case CanliOp.Ayril: return e;
                        case CanliOp.Vurus:
                            int b = r.ReadByte(); e.servis = (b & 1) != 0; e.bh = (b & 2) != 0; e.havada = (b & 4) != 0; e.muk = (b & 8) != 0; e.super = (b & 16) != 0; e.file = (b & 32) != 0;
                            e.tip = (Vurus)r.ReadByte(); e.servisK = r.ReadByte(); e.klip = r.ReadByte(); if (e.tip > Vurus.Servis || e.servisK > 2 || e.klip >= KLIP.Length) return null;
                            e.x = r.ReadSingle(); e.y = r.ReadSingle(); e.z = r.ReadSingle(); e.vx = r.ReadSingle(); e.vy = r.ReadSingle(); e.vz = r.ReadSingle(); e.wx = r.ReadSingle(); e.wy = r.ReadSingle(); e.wz = r.ReadSingle();
                            e.ox = r.ReadSingle(); e.oy = r.ReadSingle(); e.ovx = r.ReadSingle(); e.ovy = r.ReadSingle(); e.thx = r.ReadSingle(); e.thy = r.ReadSingle(); e.topar = r.ReadSingle();
                            e.q = r.ReadSingle(); e.hiz = r.ReadSingle(); e.donus = r.ReadSingle(); e.aci = r.ReadSingle(); e.guc = r.ReadSingle(); e.kavis = r.ReadSingle(); e.falso = r.ReadSingle(); e.nefes = r.ReadSingle();
                            bool ok = Ic(e.x, -8f, Court.CW + 8f) && Ic(e.y, -8f, Court.L + 8f) && Ic(e.z, 0f, 6f) && Ic(e.vx, -90f, 90f) && Ic(e.vy, -90f, 90f) && Ic(e.vz, -60f, 60f)
                                && Ic(e.wx, -1500f, 1500f) && Ic(e.wy, -1500f, 1500f) && Ic(e.wz, -1500f, 1500f) && Ic(e.ox, -8f, Court.CW + 8f) && Ic(e.oy, -8f, Court.L + 8f) && Ic(e.ovx, -15f, 15f) && Ic(e.ovy, -15f, 15f)
                                && Ic(e.thx, -8f, Court.CW + 8f) && Ic(e.thy, -8f, Court.L + 8f) && Ic(e.topar, 0f, 4f) && Ic(e.q, 0f, 1f) && Ic(e.hiz, 0f, 100f) && Ic(e.donus, -9000f, 9000f) && Ic(e.aci, -90f, 90f) && Ic(e.guc, 0f, 2f) && Ic(e.kavis, -1f, 1f) && Ic(e.falso, -1f, 1f) && Ic(e.nefes, 0f, 1f);
                            return ok ? e : null;
                        case CanliOp.Sonuc: e.karar = (Karar)r.ReadByte(); e.skorBen = r.ReadUInt16(); e.skorO = r.ReadUInt16(); e.ralli = r.ReadByte(); return e.karar <= Karar.Tekrar ? e : null;
                        case CanliOp.Savur: e.bh = r.ReadByte() != 0; e.klip = r.ReadByte(); return e.klip < KLIP.Length ? e : null;
                        case CanliOp.Selam: int n = r.ReadUInt16(); if (n > 400) return null; e.veri = r.ReadBytes(n); return e.veri.Length == n ? e : null;
                        default: return null;
                    }
                }
            }
            catch (Exception) { return null; }
        }
        static bool Ic(float v, float a, float b) { return v >= a && v <= b; }   // NaN her karşılaştırmada false
    }

    public static class Canli
    {
        // Paketin ilk 4 baytı HER sürümde aynıdır ('T','C', protokol, bayrak): farklı sürümler birbirini burada tanır, geri kalanı okumaz.
        // Tel biçimi ya da karar kuralı değişince PROTOKOL artar. Vuruş dengesi (VurusTablo) değişince artması gerekmez: top durumu
        // hazır gelir, karşı tarafta yeniden hesaplanmaz.
        // 2 (2026-12-24): vuruş iletisinde nefes; yorgunluk kuralı iki telefonda da olmalı, yoksa eski sürüm hiç yorulmazdı (eşit güç).
        public const byte PROTOKOL = 2; public const int PAKET_MAX = 1000;
        // Oda kodu (5 hane) → GameKit playerGroup: "Game Center only finds players whose GKMatchRequest objects share the same
        // playerGroup value". Protokol bilerek gruba katılmaz: farklı sürümler de buluşsun ve kimin güncelleyeceği yazılsın.
        public const int ODA_MIN = 10000, ODA_MAX = 99999, ODA_TABAN = 7000000, DAVET_GRUP = 7000001;
        public static int OdaGrup(int kod) { return ODA_TABAN + kod; }
        // Metinden oda kodu: rakam dışı atılır, tam 5 hane ve ODA_MIN'den büyük olmalı; yoksa -1.
        public static int OdaOku(string s) { var b = new StringBuilder(); foreach (char c in s ?? "") if (c >= '0' && c <= '9') b.Append(c); int v; return b.Length == 5 && int.TryParse(b.ToString(), out v) && v >= ODA_MIN ? v : -1; }
    }

    // Güvenilmez paketler üstünde güvenilir, sıralı ileti + gecikme ölçümü. Saat dışarıdan (sn, artan).
    public sealed class CanliKanal
    {
        public const double TEKRAR = .05, NABIZ = .1; const int BAS = 21;
        public const int BAYRAK_ARKA = 1;
        readonly Action<byte[]> yolla; readonly List<KeyValuePair<ushort, byte[]>> bekleyen = new List<KeyValuePair<ushort, byte[]>>(); readonly Dictionary<ushort, byte[]> erken = new Dictionary<ushort, byte[]>();
        readonly Queue<CanliOlay> gelen = new Queue<CanliOlay>();
        ushort sonrakiGiden = 1, beklenen = 1; double sonYollama = -1; uint sonOSaat; double sonOVaris = -1; double rttVar; bool acele;
        public double SonAlinan { get; private set; } = -1; public bool Aldi { get { return SonAlinan >= 0; } }
        public int KarsiSurum { get; private set; } = -1; public bool KarsiArka { get; private set; } public bool Arka;
        public double Rtt { get; private set; } = -1;         // yumuşatılmış gidiş-dönüş (sn); ölçülmediyse -1
        public int paketGiden, paketGelen, bozuk;
        // Giden topun uzatılacağı süre: ortalama + 2 × sapma (dalgalanmada yanıt çoğunlukla zamanında gelsin). İlk ölçümden önce .1.
        public float Gecikme { get { return Rtt < 0 ? .1f : (float)Math.Min(.6, Rtt + 2.0 * rttVar); } }
        public int Bekleyen { get { return bekleyen.Count; } }

        public CanliKanal(Action<byte[]> yolla) { this.yolla = yolla; }
        public void Gonder(CanliOlay e) { bekleyen.Add(new KeyValuePair<ushort, byte[]>(sonrakiGiden++, e.Yaz())); acele = true; }
        public bool Al(out CanliOlay e) { if (gelen.Count > 0) { e = gelen.Dequeue(); return true; } e = null; return false; }

        // Her kare: yeni ileti varsa hemen, onaysız varsa TEKRAR sn'de bir, hiçbiri yoksa NABIZ (gecikme ölçümü ve "buradayım").
        public void Kare(double an) { double ara = sonYollama < 0 ? 1e9 : an - sonYollama; if (acele || (bekleyen.Count > 0 && ara >= TEKRAR) || ara >= NABIZ) Paketle(an); }
        public void HemenYolla(double an) { Paketle(an); }

        void Paketle(double an)
        {
            acele = false; sonYollama = an;
            using (var ms = new MemoryStream(256)) using (var w = new BinaryWriter(ms))
            {
                w.Write((byte)'T'); w.Write((byte)'C'); w.Write(Canli.PROTOKOL); w.Write((byte)(Arka ? BAYRAK_ARKA : 0));
                w.Write(Ms(an)); w.Write(sonOSaat); w.Write(sonOVaris < 0 ? uint.MaxValue : (uint)Math.Max(0, (an - sonOVaris) * 1e4)); w.Write((ushort)(beklenen - 1));
                long yer = ms.Position; w.Write((byte)0); byte n = 0;
                foreach (var b in bekleyen) { if (ms.Length + b.Value.Length + 4 > Canli.PAKET_MAX - 2 || n == 60) break; w.Write(b.Key); w.Write((ushort)b.Value.Length); w.Write(b.Value); n++; }
                w.Flush(); var d = ms.GetBuffer(); d[yer] = n; var o = new byte[ms.Length + 2]; Array.Copy(d, o, ms.Length); ushort s = Ozet(o, (int)ms.Length); o[ms.Length] = (byte)s; o[ms.Length + 1] = (byte)(s >> 8);
                paketGiden++; yolla(o);
            }
        }
        static uint Ms(double an) { return (uint)(ulong)Math.Max(0, an * 1e4); }   // 0,1 ms birim
        static ushort Ozet(byte[] d, int n) { uint h = 2166136261u; for (int i = 0; i < n; i++) { h ^= d[i]; h *= 16777619u; } return (ushort)(h ^ (h >> 16)); }

        public void PaketAl(byte[] d, double an)
        {
            if (d == null || d.Length < 4 || d[0] != 'T' || d[1] != 'C') { bozuk++; return; }
            KarsiSurum = d[2]; SonAlinan = an; if (d[2] != Canli.PROTOKOL) return;
            if (d.Length < BAS + 2 || Ozet(d, d.Length - 2) != (ushort)(d[d.Length - 2] | d[d.Length - 1] << 8)) { bozuk++; return; }
            paketGelen++;
            using (var r = new BinaryReader(new MemoryStream(d, 0, d.Length - 2)))
            {
                try
                {
                    r.ReadUInt16(); r.ReadByte(); int bayrak = r.ReadByte(); uint o = r.ReadUInt32(), yanki = r.ReadUInt32(), tutulan = r.ReadUInt32(); ushort onay = r.ReadUInt16(); int n = r.ReadByte();
                    if (sonOVaris < 0 || (int)(o - sonOSaat) >= 0)
                    {   // sıra dışı gelen eski paket saati ve bayrağı geri almasın
                        if (sonOVaris < 0 || o != sonOSaat) { sonOSaat = o; sonOVaris = an; } KarsiArka = (bayrak & BAYRAK_ARKA) != 0;
                    }
                    if (tutulan != uint.MaxValue)
                    {
                        double s = (Ms(an) - yanki - tutulan) / 1e4;   // uint farkı: saat taşsa da doğru
                        if (s >= 0 && s < 5) { if (Rtt < 0) { Rtt = s; rttVar = s * .25; } else { rttVar += (Math.Abs(s - Rtt) - rttVar) * .15; Rtt += (s - Rtt) * .12; } }
                    }
                    while (bekleyen.Count > 0 && (short)(onay - bekleyen[0].Key) >= 0) bekleyen.RemoveAt(0);
                    for (int i = 0; i < n; i++)
                    {
                        ushort no = r.ReadUInt16(); int uz = r.ReadUInt16(); var v = r.ReadBytes(uz); if (v.Length != uz) { bozuk++; break; }
                        short fark = (short)(no - beklenen); if (fark >= 0 && fark < 256) { if (!erken.ContainsKey(no)) erken[no] = v; acele = true; }
                        else if (fark < 0) acele = acele || bekleyen.Count > 0;   // zaten alındı; onay sonraki pakette yeniden gider
                    }
                }
                catch (EndOfStreamException) { bozuk++; }
            }
            byte[] m; while (erken.TryGetValue(beklenen, out m)) { erken.Remove(beklenen); beklenen++; var e = CanliOlay.Oku(m); if (e != null) gelen.Enqueue(e); else bozuk++; }
        }
        // Uygulama geri geldi: sessizlik sayacı ve gecikme ölçümü arka plandaki süreyi saymasın.
        public void Uyandi(double an) { if (SonAlinan >= 0) SonAlinan = an; sonOVaris = -1; acele = true; }
    }
}
