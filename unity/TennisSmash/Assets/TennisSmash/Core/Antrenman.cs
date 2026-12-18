// Antrenman modu (2026-12-17, yasin: "Antrenman modu da olmalı"; üç seçenekten "Serbest de olmalı drill de"): skor yok, ödül
// yok, maç bitmez. Üç kip, hepsi var olan maç kurallarının üstünde (yeni fizik yok; top, vuruş, sekme aynı):
//  • Top makinesi (Makine): rakibin yerinde bir makine seçilen vuruşa uygun top atar. Yer vuruşu için derin topu sırayla
//    forehand ve backhand tarafına, vole için fileye çıkmış oyuncuya alçak düz topu, smaç için yüksek lobu atar. Servis
//    seçilince makine top atmaz, oyuncu servis atar (sağ ve sol kare sırayla). Her top sonucu hemen yazılır: içeride, aut, file,
//    ya da istenen vuruş çıkmadıysa çıkan vuruşun adı.
//  • Hedefli drill (Drill): makinenin üstüne kuruludur. Karşı kortta bir hedef çıkar; 10 topluk sette içeride 1, hedefe 3,
//    mükemmel zamanlama +1 puan. Seçilen vuruş çıkmazsa top puan almaz. Set bitince puan yazılır, yenisi kendiliğinden başlar.
//  • Serbest ralli (Serbest): normal rakiple ralli, skor tutulmaz. Sayı bitince rakip hemen yeni top atar (servis beklenmez);
//    en uzun ralli sayılır.
// Neden ayrı dosya: Match büyük; antrenman kancaları Match'te tek satırlık sapmalar (Antrenman bayrağı), mantık burada.
// Ödül: Core ödül vermez; Game katmanı maç sonunda ödül hesaplar ve antrenman hiç Faz.Bitti'ye varmadığı için ödül yoktur.
using System;

namespace TennisSmash.Core
{
    public enum AntKip { Yok, Makine, Drill, Serbest }

    public class AntAyar
    {
        public AntKip kip = AntKip.Makine;
        public bool karisik = true;          // true: her vuruş sayılır, makine çeşitli top atar
        public Vurus tip = Vurus.Topspin;    // karisik false iken çalışılan vuruş
    }

    // Ekranın okuduğu sayaçlar. sonucNo her sonuçta artar (görünüm yeni sonucu bununla anlar; aynı yazı art arda gelebilir).
    public class AntIstat
    {
        public int top, vurdu, iceri, dogru, mukemmel, hedef, puan;
        public int sonucNo, sonPuan; public bool sonIceri;
        public int setNo, setTop, setPuan, sonSetPuan = -1, enIyiSet = -1;
        public int ralli, enUzun;
    }

    public partial class Match
    {
        public const float ANT_ARA = .75f, ANT_SET_ARA = 2.2f, ANT_SERBEST_ARA = .9f, HEDEF_R = 1.5f, HEDEF_R_SERVIS = 1.1f;
        public const int DRILL_TOP = 10;
        // Makinenin yeri: rakip arka çizgisinin biraz gerisi, orta (gerçek top makineleri de oraya konur).
        public const float MAKINE_Y = -1.2f, MAKINE_Z = 1.0f;

        public readonly AntIstat ant = new AntIstat();
        public bool Antrenman { get { return o.ant != null && o.ant.kip != AntKip.Yok; } }
        public AntKip AntMod { get { return o.ant != null ? o.ant.kip : AntKip.Yok; } }
        // Makineli: top makinesi ya da drill (rakip vurmaz, sonuç ilk sekmede yazılır).
        public bool Makineli { get { return AntMod == AntKip.Makine || AntMod == AntKip.Drill; } }
        public bool Karisik { get { return o.ant == null || o.ant.karisik; } }
        public Vurus AntTip { get { return o.ant != null ? o.ant.tip : Vurus.Topspin; } }
        // Servis çalışması: makine top atmaz, servisi ben atarım.
        public bool AntServis { get { return Makineli && !Karisik && AntTip == Vurus.Servis; } }
        bool AntFile { get { return Makineli && !Karisik && (AntTip == Vurus.Vole || AntTip == Vurus.Smac); } }

        // Drill hedefi (görünüm halka çizer). hedefNo her yeni hedefte artar.
        public float hedefX, hedefY; public bool hedefVar; public int hedefNo;
        public float HedefR { get { return AntServis ? HEDEF_R_SERVIS : HEDEF_R; } }

        bool antSag = true, antVurdu, antMuk; Vurus antVurus; int antSira;

        // Servisin hangi kareden atılacağı: maçta skordan, servis çalışmasında her serviste değişir.
        bool Sagdan { get { return AntServis ? antSag : skor.ServisSagdan; } }

        void AntBaslat() { antSira = 0; AntSonraki(true); }

        // Ara bitti: bir sonraki top (ya da servis).
        void AntSonraki(bool ilk = false)
        {
            if (AntServis)
            {
                if (!ilk) antSag = !antSag;
                servisHata = 0; ServisKur();
                me.x = me.hx; me.y = me.hy; op.x = op.hx; op.y = op.hy; me.vx = me.vy = op.vx = op.vy = 0f;   // yürüyüş beklenmez
                me.px = me.gx = me.x; me.py = me.gy = me.y; op.px = op.gx = op.x; op.py = op.gy = op.y;
                if (AntMod == AntKip.Drill) HedefSec();
                return;
            }
            if (AntMod == AntKip.Serbest) { RakipBesle(); return; }
            MakineAt(ilk);
            antSira++;
        }

        // Ara başında oyuncuların hazır yeri (sayı arası yürüyüşün yerine).
        void AntHazirYer()
        {
            if (AntServis) return;
            float x = Court.MID, y = Court.L + .8f; bool file = false;
            if (AntFile) { y = Court.NET + (AntTip == Vurus.Smac ? 4f : FILE_Y); file = true; }
            me.hx = me.thx = x; me.hy = me.thy = y; me.toparT = 0f; me.manualT = 0f; me.file = file;
            op.hx = op.thx = Court.MID; op.hy = op.thy = AntMod == AntKip.Serbest ? -.8f : MAKINE_Y - .6f; op.toparT = 0f; op.file = false;
        }

        // Makinenin bu topu: seçilen vuruşa göre nereye, ne hızla. Karışıkta dört topta bir kısa top, kalanlar sırayla iki yana.
        void MakineAt(bool ilk)
        {
            float mx = Court.MID, my = MAKINE_Y, mz = MAKINE_Z, yan = antSira % 2 == 0 ? 1f : -1f;
            float tx, ty, v, top, pay = .55f, aci = 0f;
            float benX = Court.MID, benY = Court.L + .8f; bool file = false;
            Vurus t0 = Karisik ? Vurus.Topspin : AntTip;
            if (t0 == Vurus.Vole)
            {   // fileye çıkmış oyuncuya alçak, düz top: sekmeden önce bel hizasında geçer
                benY = Court.NET + FILE_Y; file = true;
                tx = Court.MID + yan * 1.0f; ty = Court.NET + 6.5f; v = 19f; top = 300f; pay = .25f;
            }
            else if (t0 == Vurus.Smac)
            {   // yüksek lob: oyuncunun hemen arkasına iner, düşerken baş üstünde vurulur
                benY = Court.NET + 4f; file = true;
                tx = Court.MID + yan * .8f; ty = Court.NET + 5.6f; v = 0f; top = 1200f; aci = 1.0f;
            }
            else if (Karisik && antSira % 4 == 3)
            {   // kısa top: oyuncu öne gelir (drop, hücum ya da fileye çıkış için)
                tx = Court.MID + yan * 1.2f; ty = Court.NET + 5.2f; v = 15f; top = 800f; pay = .5f;
            }
            else
            {   // derin yer topu: arka çizginin ~4,5 m içine seker, oyuncuya bel hizasında gelir
                tx = Court.MID + yan * 1.8f; ty = Court.L - 5.6f; v = 19f; top = 1600f;
            }
            float vx, vy, vz; AimInfo info;
            if (aci > 0f) Court.AimAci(mx, my, mz, tx, ty, aci, top, 0f, pay, out vx, out vy, out vz, out info);
            else Court.Aim(mx, my, mz, tx, ty, v, top, 0f, pay, out vx, out vy, out vz, out info);
            if (ilk)
            {
                me.x = me.px = me.gx = benX; me.y = me.py = me.gy = benY; me.vx = me.vy = 0f;
                op.x = op.px = op.gx = Court.MID; op.y = op.py = op.gy = MAKINE_Y - .6f; op.vx = op.vy = 0f;
            }
            me.hx = me.thx = benX; me.hy = me.thy = benY; me.toparT = 0f; me.manualT = 0f; me.file = file;
            TopVer(mx, my, mz, vx, vy, vz, info, 1);
            if (AntMod == AntKip.Drill) HedefSec();
        }

        // Serbest rallide sayı bitince rakip yeni top atar (servis yok): rakibin yerinden derin, ortaya yakın.
        void RakipBesle()
        {
            float yan = antSira++ % 2 == 0 ? 1f : -1f, tx = Court.MID + yan * 1.4f, ty = Court.L - 4.8f;
            float x = op.x, y = Math.Min(op.y, -.2f), vx, vy, vz; AimInfo info;
            Court.Aim(x, y, MAKINE_Z, tx, ty, 20f, 1600f, 0f, .6f, out vx, out vy, out vz, out info);
            op.klip = "fh_topspin"; op.klipT = 0f;
            TopVer(x, y, MAKINE_Z, vx, vy, vz, info, 1);
        }

        // Hazır topu oyuna koyar (rakip vurmuş gibi; Besle'nin ışınlamasız hâli).
        void TopVer(float x, float y, float z, float vx, float vy, float vz, AimInfo info, int kim)
        {
            b.x = x; b.y = y; b.z = z; b.vx = vx; b.vy = vy; b.vz = vz; b.wx = info.wx; b.wy = info.wy; b.wz = info.wz;
            faz = Faz.Ralli; topCanli = true; servis = false; sekme = 0; ralli = 0; sonVuran = kim; sonVurus = Vurus.Topspin; vurusT = t; tamponT = -9f; letAday = false;
            servisHata = 0; antVurdu = false; antMuk = false;
            var g = new GameEvent { tip = Ev.Vurus, taraf = kim, x = x, y = y, z = z, guc = Clamp(info.v / 42f, 0f, 1f), vurus = Vurus.Topspin, hiz = info.v, donus = b.TopRpm, aci = info.elev * 57.29578f, vx = vx, vy = vy, zemin = zemin, zamanlama = float.NaN, cizgi = float.NaN };
            Emit(g); sonVurusEv = g;
            GelenHesapla(1 - kim);
        }

        // Drill hedefi: vuruşa uygun bölge (drop kısa köşe, servis kare köşesi, öteki vuruşlar derin köşe ya da orta).
        void HedefSec()
        {
            int r = rng.Next(3);
            float sol = 1.4f, sag = Court.CW - 1.4f;
            if (AntServis)
            {
                float cx = KareX(0, antSag), ic = Math.Sign(Court.MID - cx), w = Court.MID * .5f - .9f;
                hedefX = r == 0 ? cx + ic * w : r == 1 ? cx - ic * w : cx; hedefY = Court.NET - Court.SERVIS + 1.2f;
            }
            else
            {
                Vurus t0 = Karisik ? Vurus.Topspin : AntTip;
                hedefX = r == 0 ? sol : r == 1 ? sag : Court.MID;
                if (t0 == Vurus.Kisa) { hedefX = r == 0 ? sol + .4f : r == 1 ? sag - .4f : Court.MID; hedefY = Court.NET - 2.2f; }
                else if (t0 == Vurus.Vole || t0 == Vurus.Smac) { hedefX = r == 2 ? sol : hedefX; hedefY = Court.NET - 5f; }
                else hedefY = 2.6f;
            }
            hedefVar = true; hedefNo++;
        }

        // Vole ve smaç çalışmasında karşılama noktası (GelenHesapla): oyuncu topu sektirmeden alır, smaçta baş üstü yükseklikte.
        // Maçtaki puan bel hizasını ve sekmeden sonrasını yeğler; çalışılan vuruş çıkmazdı (bot ölçümü: 10 voleye 0 vole).
        float AntPuan(bool once, float z, float pt, float pay)
        {
            float hz = AntTip == Vurus.Smac ? 2.35f : Z_IDEAL + .2f;
            return -Math.Abs(z - hz) - pt * .2f + (once ? .8f : 0f) + (pay < 0 ? pay * 6f : 0f);
        }

        // Benim vuruşum (Vur ve ServisAt sonunda): tür ve zamanlama sonuç için saklanır.
        void AntVurdu(Vurus tip, bool muk)
        {
            antVurdu = true; antVurus = tip; antMuk = muk; ant.vurdu++; if (muk) ant.mukemmel++;
            if (!Makineli) { ant.ralli++; if (ant.ralli > ant.enUzun) ant.enUzun = ant.ralli; }
        }

        // Makineli kipte benim topumun ilk sekmesi: sonuç hemen yazılır (rakip vurmaz). true = olay işlendi.
        bool AntSekme(BallEv e)
        {
            if (!Makineli || sonVuran != 0 || sekme != 1) return false;
            bool yanlis = e.disari || Taraf(e.sy) == 0;
            if (servis)
            {
                bool kare = !yanlis && Court.InServiceBox(e.sx, e.sy, true, Sagdan);
                if (kare && letAday) { Emit(Ev.Let, 0, e.sx, e.sy, 0); sonNeden = "Let"; faz = Faz.Ara; araT = HATA_SURE; gelenTaraf = -1; ant.sonucNo++; return true; }
                if (servisHata == 0 && kare) ilkServisIceri++;
                AntSonuc(kare, e.disari ? "Aut" : "Kare dışı", e.sx, e.sy);
                return true;
            }
            AntSonuc(!yanlis, e.disari ? "Aut" : "File", e.sx, e.sy);
            return true;
        }

        // Sayı yerine (antrenmanda skor yok). Makineli: benim topum file/aut olduysa ya da makinenin topunu kaçırdıysam.
        void AntSayi(int kim, string neden, Ev ek)
        {
            if (faz != Faz.Ralli) return;
            if (Makineli)
            {
                if (sonVuran == 0) { AntSonuc(kim == 0, neden, b.x, b.y); return; }
                if (kim == 1) { AntSonuc(false, "Kaçırdın", b.x, b.y); return; }
                sonNeden = ""; faz = Faz.Ara; araT = ANT_ARA; gelenTaraf = -1;   // makinenin topu kendisi dışarı: sayılmaz
                return;
            }
            // Serbest ralli
            if (ek != Ev.Sayi) Emit(ek, kim, b.x, b.y, b.z);
            ant.top++; if (kim == 0) ant.iceri++;
            ant.ralli = 0; sonNeden = neden; ant.sonIceri = kim == 0; ant.sonPuan = 0; ant.sonucNo++;
            faz = Faz.Ara; araT = ANT_SERBEST_ARA; gelenTaraf = -1; me.prepT = op.prepT = float.NaN; servisHata = 0;
        }

        // Servis hatası antrenmanda hak yakmaz: her servis ilk servistir, sonuç yazılır.
        void AntServisHatasi(string neden)
        {
            Emit(Ev.Hata, sonVuran, b.x, b.y, b.z);
            if (Makineli && sonVuran == 0) { AntSonuc(false, neden, b.x, b.y); return; }
            sonNeden = neden; faz = Faz.Ara; araT = ANT_SERBEST_ARA; gelenTaraf = -1; servisHata = 0;
        }

        void AntSonuc(bool iceri, string neden, float x, float y)
        {
            ant.top++;
            bool dogru = Karisik || antVurus == AntTip;
            int p = 0;
            if (iceri && antVurdu)
            {
                ant.iceri++; if (!Karisik && dogru) ant.dogru++;
                bool hedef = hedefVar && Hyp(x - hedefX, y - hedefY) <= HedefR;
                p = hedef ? 3 : 1; if (hedef && AntMod == AntKip.Drill) ant.hedef++;
                if (antMuk) p++;
                if (!dogru) p = 0;
                neden = !dogru ? Dil.F("{0} çıktı", Dil.T(VurusTablo.Ad(antVurus))) : AntMod == AntKip.Drill ? (hedef ? Dil.F("Hedef! +{0}", p) : Dil.F("İçeride +{0}", p)) : "İçeride";   // 2026-12-18 dil: birleşik metin burada çevrilir, tek sözcükler HUD'da
            }
            ant.sonIceri = iceri; ant.sonPuan = AntMod == AntKip.Drill ? p : 0; ant.sonucNo++;
            sonNeden = neden; faz = Faz.Ara; araT = ANT_ARA; gelenTaraf = -1; me.prepT = op.prepT = float.NaN; servisHata = 0;
            antVurdu = false; antMuk = false;
            if (AntMod != AntKip.Drill) return;
            ant.puan += p; ant.setPuan += p; ant.setTop++;
            if (ant.setTop >= DRILL_TOP)
            {
                ant.sonSetPuan = ant.setPuan; if (ant.setPuan > ant.enIyiSet) ant.enIyiSet = ant.setPuan;
                ant.setNo++; ant.setTop = 0; ant.setPuan = 0; araT = ANT_SET_ARA; hedefVar = false;
                sonNeden = Dil.F("Set bitti: {0} puan", ant.sonSetPuan);
            }
        }
    }
}
