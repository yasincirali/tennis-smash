// Canlı maçın kuralları (2026-12-23, yol haritası madde 18: arkadaşla aynı anda oynanan maç; tel biçimi Core/Canli.cs).
// Aynı Match, aynı fizik, aynı girdi; fark yalnız rakibin nereden geldiğidir: yapay rakibin vuruş ve servis kararı kapalıdır,
// onun yerine öbür telefondan gelen olaylar uygulanır.
//  • Yetki: her topun sonunu KARŞILAYAN telefon söyler. Bana gelen topta kararı bu Match verir ve cikis'e yazar; benim vurduğum
//    topta uçuş, sekme ve file yalnız gösterilir, sayı arkadaşın telefonundan gelince yazılır (KararVer / CanliKarar).
//  • Gecikme: arkadaşın vuruşu bana gelince top temas noktasından tam hızda başlar; tepki sürem çevrimdışı maçla aynıdır.
//    Benim topumun arkadaşa varışı ve yanıtı bir gidiş-dönüş geç geleceği için topun görünen uçuşu o kadar uzar (UcusOran): top
//    tam karşıya vardığında yanıt da gelmiş olur, rakip topu "arkasından" vurmaz. Oyun saati yavaşlamaz (zamanK hep 1).
//  • Yanıt tahminden erken ya da geç gelirse top yeni yoluna GECIS sn'de yumuşak bağlanır (yalnız çizim; b hep gerçek yerde).
//  • Rakibin koşusu yerelde öngörülür: koşu otomatik ve güçler eşit olduğundan iki telefon aynı koşuyu hesaplar; vuruş anında
//    gelen gerçek konuma GECIS_OYUNCU sn'de oturur.
//  • Servis saati: oyunu bekletmek yok. SERVIS_SAAT sn atılmayan servis kendiliğinden (dokunma gibi, güvenli) atılır.
//  • Arkadaş yokken (arka plan, kopuk bağlantı) servis atılmaz; dönünce BEKLE_SON sn hazırlanma payı vardır.
//  • Tekrar: karşılayan oyuncunun uygulaması top yoldayken arka plana gittiyse o sayı tekrar oynanır (CanliOp.Tekrar).
// Kayıt (Core/SayiKlibi.cs) ağdan gelen her olayı da yazar: en iyi sayının tekrarı canlı maçta da çalışır.
using System;
using System.Collections.Generic;

namespace TennisSmash.Core
{
    public partial class Match
    {
        public const float ORAN_ALT = .55f, GECIS = .12f, GECIS_OYUNCU = .22f, SERVIS_SAAT = 15f, SERVIS_UYAR = 10f, BEKLE_SON = 1f, UCUS_VARSAYILAN = 1f;
        public const string TEKRAR_YAZI = "Sayı tekrar";
        public readonly List<CanliOlay> cikis = new List<CanliOlay>();   // bu telefondan gidecekler; oturum (Core/CanliOturum.cs) her kare boşaltır
        readonly Queue<CanliOlay> giris = new Queue<CanliOlay>();
        float canliGec = .1f, ucusOran = 1f, ucusKes = 1f, bekleT, servisSaat; bool canliBekle, kararUzak, saatDoldu; CanliOlay kararOlay;
        float kx, ky, kz, v0x, v0y, v0z, v1x, v1y, v1z;                       // görünüm: son iki Tik'in top yeri
        float gecisT = -9f, gpx, gpy, gpz, gvx, gvy, gvz, gox, goy;          // yumuşak geçiş: eski yer, eski hız, oyuncu farkı
        public bool Uyumsuz { get; private set; }                             // iki telefonun skoru ayrıştı (olmamalı; CanliTest)
        public int UzakBekleyen { get { return giris.Count; } } public float UzakBekleT { get; private set; }
        public float UcusOran { get { return ucusOran; } }
        // Ölçüm (CanliTest): arkadaşın son vuruşunda çizilen top ile gerçek temas noktası arasındaki fark (m) ve sayısı.
        public float sonSicrama, sonNefesFark; public int uzakVurus;
        public bool CanliServisAcik { get { return !o.canli || (!canliBekle && bekleT <= 0f); } }
        public float ServisSaatKalan { get { return o.canli && faz == Faz.Servis && Servisci == 0 && servisSaat > SERVIS_UYAR ? SERVIS_SAAT - servisSaat : float.NaN; } }
        bool CanliKarsida { get { return o.canli && sonVuran == 0; } }

        // Ağdan (ya da oturumdan) gelen olay; bir sonraki Tik'te uygulanır ki görünüm olayları Update'in tamponunda görsün.
        // Vurus aynalanmış gelir (CanliOturum çevirir).
        public void Uzak(CanliOlay e)
        {
            if (e == null || !o.canli) return;
            if (Kaydi != null && faz != Faz.Bitti) Kaydi.Ekle(new KayitAdim { op = KayitOp.Uzak, uzak = e });
            switch (e.op)
            {
                case CanliOp.Gecikme: canliGec = e.a < 0f ? 0f : e.a > .6f ? .6f : e.a; break;
                case CanliOp.Bekle: if (canliBekle && !e.b) bekleT = BEKLE_SON; canliBekle = e.b; break;
                default: giris.Enqueue(e); break;
            }
        }

        void CanliTik(float dt)
        {
            if (!canliBekle && bekleT > 0f) bekleT -= dt;
            if (savurOlay && faz == Faz.Ralli) cikis.Add(new CanliOlay { op = CanliOp.Savur, bh = me.bh, klip = CanliOlay.KlipNo(me.klip) });
            while (giris.Count > 0 && CanliUygula(giris.Peek())) { giris.Dequeue(); UzakBekleT = 0f; }
            if (giris.Count > 0) UzakBekleT += dt;
            bool saat = faz == Faz.Servis && Servisci == 0 && atisT < 0f && ServisHazir;
            if (!saat) { if (faz != Faz.Servis) servisSaat = 0f; }
            else if (CanliServisAcik) { servisSaat += dt; if (servisSaat >= SERVIS_SAAT) { servisSaat = 0f; tampon = new SwipeInput { tap = true }; tamponT = t; } }
        }

        // Arkadaşın servisini beklerken: rutin saati (görünüm) akar; attığı top TUTULDU iletisi gelmeden ATIS_SON'u çok aştıysa elde sayılır.
        void CanliAtisBekle(float dt) { servisT -= dt; if (atisT > ATIS_SON + .3f) atisT = -1f; }

        // false: sırası gelmedi, kuyrukta bekler (arkadaşın servisi benim sayı aramdan önce geldiyse ara biter, servis kurulur).
        bool CanliUygula(CanliOlay e)
        {
            bool servisOlayi = e.op == CanliOp.Atis || e.op == CanliOp.AtisIptal || (e.op == CanliOp.Vurus && e.servis);
            if (servisOlayi)
            {
                if (faz == Faz.Ara && !skor.MacBitti) { araT = Math.Min(araT, 0f); return false; }
                if (faz != Faz.Servis || Servisci != 1) { if (faz != Faz.Bitti && !skor.MacBitti) Uyumsuz = true; return true; }
                if (e.op == CanliOp.Atis) { atisT = 0f; atisDokunma = false; atisOlay = true; }
                else if (e.op == CanliOp.AtisIptal) atisT = -1f;
                else UzakServis(e);
                return true;
            }
            bool benimTopum = faz == Faz.Ralli && sonVuran == 0;
            switch (e.op)
            {
                case CanliOp.Vurus: if (benimTopum) UzakVur(e); else Uyumsuz = true; break;
                case CanliOp.Savur: if (benimTopum) { op.savur = true; op.bh = e.bh; op.klipT = 0f; op.klip = e.Klip; } break;
                case CanliOp.Sonuc:
                    if (!benimTopum) { Uyumsuz = true; break; }
                    kararUzak = true; KararVer(e.karar); kararUzak = false;
                    if (e.skorBen != SkorImza(1) || e.skorO != SkorImza(0)) Uyumsuz = true;
                    break;
                case CanliOp.Tekrar: if (faz == Faz.Ralli && sonVuran == 1) KararVer(Karar.Tekrar); break;
            }
            return true;
        }

        ushort SkorImza(int kim) { return (ushort)(skor.PuanHam(kim) + 20 * skor.TieBreakPuan(kim) + 1000 * skor.SetOyunu(kim) + 10000 * skor.SetKazanilan(kim)); }

        // KararVer'in canlı kapısı: benim topumda yerel karar yok; bana gelen topta karar uygulanır ve arkadaşa yazılır.
        bool CanliKarar(Karar k)
        {
            if (kararUzak) { if (servis && k == Karar.Ace) ServisIceri(0); return true; }
            if (sonVuran == 0) return false;
            kararOlay = new CanliOlay { op = CanliOp.Sonuc, karar = k, ralli = (byte)Math.Min(255, ralli) }; return true;
        }
        void CanliKararBitti() { if (kararOlay == null) return; kararOlay.skorBen = SkorImza(0); kararOlay.skorO = SkorImza(1); cikis.Add(kararOlay); kararOlay = null; }

        // Vurdum (servis dahil): temas anındaki top ve oyuncu, benim yönümde. Vur ve ServisAt'ın sonunda, b yeni hızındayken.
        void CanliVurdum(GameEvent g, bool bh, bool havada, float q)
        {
            ucusKes = 1f; kx = b.x; ky = b.y; kz = b.z;
            cikis.Add(new CanliOlay
            {
                op = CanliOp.Vurus, servis = servis, bh = bh, havada = havada, muk = g.mukemmel, super = g.super, file = me.file, tip = g.vurus, servisK = g.servisK, klip = CanliOlay.KlipNo(me.klip),
                x = b.x, y = b.y, z = b.z, vx = b.vx, vy = b.vy, vz = b.vz, wx = b.wx, wy = b.wy, wz = b.wz,
                ox = me.x, oy = me.y, ovx = me.vx, ovy = me.vy, thx = me.thx, thy = me.thy, topar = Math.Max(0f, Math.Min(4f, me.toparT)),
                q = q, hiz = g.hiz, donus = g.donus, aci = g.aci, guc = g.guc, kavis = g.kavis, falso = g.falso, nefes = me.nefes
            });
        }

        void UzakTop(CanliOlay e)
        {
            // çizimde süreklilik: top eski yolunda kısa süre daha akar, yeni yola karışır (CanliGorunum)
            sonSicrama = (float)Math.Sqrt((gbx - e.x) * (gbx - e.x) + (gby - e.y) * (gby - e.y) + (gbz - e.z) * (gbz - e.z)); uzakVurus++;
            gecisT = t; gpx = gbx; gpy = gby; gpz = gbz; gvx = b.vx * ucusOran; gvy = b.vy * ucusOran; gvz = b.vz * ucusOran; gox = op.gx - e.ox; goy = op.gy - e.oy;
            b.x = kx = e.x; b.y = ky = e.y; b.z = kz = e.z; b.vx = e.vx; b.vy = e.vy; b.vz = e.vz; b.wx = e.wx; b.wy = e.wy; b.wz = e.wz; ucusKes = 1f;
            v0x = v1x = pbx = b.x; v0y = v1y = pby = b.y; v0z = v1z = pbz = b.z;
            op.x = op.px = e.ox; op.y = op.py = e.oy; op.vx = e.ovx; op.vy = e.ovy; op.hx = e.ox; op.hy = e.oy; op.thx = e.thx; op.thy = e.thy; op.toparT = e.topar; op.file = e.file; sonNefesFark = op.nefes - e.nefes; op.nefes = op.nefesH = e.nefes;   // yerel öngörü yerine gerçek nefes
           
            op.prepT = float.NaN; op.savur = false; op.klip = e.Klip; op.klipT = 0f; op.bh = e.bh;
            sonVuran = 1; sonVurus = e.tip; sekme = 0; vurusT = t; topCanli = true;
        }

        void UzakServis(CanliOlay e)
        {
            bool ikinci = IkinciServis; UzakTop(e); gecisT = -9f;
            faz = Faz.Ralli; servis = true; letAday = false; atisT = -1f; atisDokunma = false;
            if (!ikinci) { ilkServisAtilan++; ilkAtilan[1]++; }
            GelenHesapla(0);
            var g = UzakOlay(e, Ev.Servis); Emit(g); sonVurusEv = g; if (e.muk) { g.tip = Ev.Mukemmel; g.guc = 1f; Emit(g); }
        }

        void UzakVur(CanliOlay e)
        {
            if (servis) ServisIceri(0);   // servisimi karşıladı: içerideydi
            UzakTop(e); servis = false; ralli++;
            IstatVurus(1, e.tip, e.bh, e.havada, e.muk, float.NaN, e.q);
            var g = UzakOlay(e, Ev.Vurus); Emit(g); sonVurusEv = g;
            if (e.super) { g.tip = Ev.Super; Emit(g); g.tip = Ev.Vurus; }
            if (e.muk) { g.tip = Ev.Mukemmel; g.guc = e.q; Emit(g); }
            GelenHesapla(0);
        }
        GameEvent UzakOlay(CanliOlay e, Ev tip)
        {
            return new GameEvent { tip = tip, taraf = 1, x = e.x, y = e.y, z = e.z, guc = e.guc, vurus = e.tip, hiz = e.hiz, donus = e.donus, aci = e.aci, vx = e.vx, vy = e.vy, kavis = e.kavis, falso = e.falso, mukemmel = e.muk, super = e.super, servisK = e.servisK, zemin = zemin, zamanlama = float.NaN, cizgi = float.NaN };
        }

        // Giden topun görünen hızı: karşılayana varış süresi D, yanıt D + gecikme sonra gelir; oran = D / (D + gecikme).
        void CanliUcus(int al, SimResult sim, bool temas)
        {
            if (al == 0) { ucusOran = 1f; return; }
            float D = temas && gelen.gecerli ? gelen.t - t : Math.Max(UCUS_VARSAYILAN, sim.sekti ? sim.t : 0f);
            ucusOran = Math.Max(ORAN_ALT, D / (D + canliGec));
            if (temas && gelen.gecerli) gelen.t = t + D / ucusOran;   // rakibin hazırlığı da görünen topa göre
        }

        // Bu Tik'te top fiziği bir adım ilerlesin mi. Kesir ucusKes'te birikir; çizim iki fizik adımı arasında (CanliTikSonu).
        bool CanliTopAdim()
        {
            ucusKes += faz == Faz.Ralli && sonVuran == 0 ? ucusOran : 1f;
            if (ucusKes <= 1f) return false;
            ucusKes -= 1f; kx = b.x; ky = b.y; kz = b.z; return true;
        }
        void CanliTikSonu()
        {
            v1x = v0x; v1y = v0y; v1z = v0z;
            if (!topCanli) { v0x = b.x; v0y = b.y; v0z = b.z; ucusKes = 1f; return; }
            v0x = kx + (b.x - kx) * ucusKes; v0y = ky + (b.y - ky) * ucusKes; v0z = kz + (b.z - kz) * ucusKes;
        }
        static float Yumusak(float u) { u = u < 0f ? 0f : u > 1f ? 1f : u; return u * u * (3f - 2f * u); }
        void CanliGorunum(float u)
        {
            Gorunum(u);   // oyuncular; top aşağıda kendi kesirli yolundan
            float dx = v0x - v1x, dy = v0y - v1y, dz = v0z - v1z; if (dx * dx + dy * dy + dz * dz > 4f) u = 1f;
            gbx = v1x + dx * u; gby = v1y + dy * u; gbz = v1z + dz * u;
            float s = t - gecisT + (u - 1f) * Ball.DT; if (s < 0f) s = 0f;
            if (s < GECIS)
            {
                float w = Yumusak(s / GECIS); gbx += (gpx + gvx * s - gbx) * (1f - w); gby += (gpy + gvy * s - gby) * (1f - w); gbz += (Math.Max(Ball.R, gpz + gvz * s) - gbz) * (1f - w);
            }
            if (s < GECIS_OYUNCU) { float w = 1f - Yumusak(s / GECIS_OYUNCU); op.gx += gox * w; op.gy += goy * w; }
        }
    }
}
