// Maç sonu çekimi (2026-12-22, yasin: "Maç sonu sevinç için sevince yaklaşan bir plan çalış, profesyonel spor yayın yönetmeni gibi
// davran"). Sabit geniş kamera (2026-12-15) maç bitince de kıpırdamıyordu: sevinç telefonda ~50 pt'lik bir figürde kalıyordu.
// Yayın kuralları ve buradaki karşılıkları:
//  • Son top geniş planda biter: sayı okunmadan kesilmez (KES; ağır çekim sürerken ~0,6 gerçek sn).
//  • Yakın plana kayarak değil KESMEYLE geçilir; yaklaşma kesmeden sonra, sevinç boyunca yavaş zoom'la sürer. Kamera uzun
//    odakla uzaktan bakar (6-9 m, 20-40° dikey görüş): yüz bozulmaz, tribün oyuncunun arkasında büyür.
//  • Her planın bir işi var: Yakin (kendi sevinci, zoom), Kahraman (iki kol havada, yer hizasından bütün boy), Selam (yalnız
//    kariyer finalini kazanınca: seyirciyi selamlarken vinç yükselir, kort açılır). Kaybedince önce kazanan (RakipYakin), sonra
//    başı önde benim oyuncum hafif yukarıdan (Kaybeden). Seyirciye kesilmez: tribün kutulardan kurulu, yakından bakılmaz.
//  • 180° kuralı: kazanan planların hepsi oyuncunun -z yanından çekilir (benimki kameraya döner, rakip zaten bakar); sağ el
//    raketi her planda ekranın solunda kalır. Kaybeden planı karşı yandan: oyuncu fileye dönük kalır.
//  • Yakın planlarda baş tepesi ekranın üstten KAFA payında durur: o sırada açık olan skor bandı yüzü örtmez.
//  • Zaman Core'dan (Match.MacSonuT, oyun saati): ağır çekimde çekim de yavaşlar, sayı klibi tekrarında aynı kurgu çıkar.
//  • Hareketi azalt: kesmeler kalır, zoom / yay / vinç yoktur (her plan son kadrajında durur).
// Saf matematik (UnityEngine yok, Kadraj.cs gibi): tool/unity_test/SonCekimTest.cs dört ekran oranında kadrajı, file ve zemin
// payını, plan sürelerini sınar. Dünya koordinatı Kit.W: x sağ, y yukarı, z fileye doğru (yakın yarı z < 0).
using System;
using TennisSmash.Core;

namespace TennisSmash.Game
{
    public enum SonPlan { Genel, Yakin, Kahraman, Selam, RakipYakin, Kaybeden }

    public struct SonPoz { public float x, y, z, yaw, pitch, fov; }   // açılar derece; Quaternion.Euler(pitch, yaw, 0)

    public static class SonCekim
    {
        // Kurgu (oyun sn, maçı bitiren sayıdan). SEV: bir sevinç hareketinin boyu (SporcuView.SEVINC_SURE); ikinci plan ikinci hareketle
        // aynı karede başlar, iki hareket arasındaki kol inişi kesmenin altında kalır.
        public const float KES = .22f, SEV = 1.1f, SELAM = 2.5f, KAYBEDEN = 1.9f;
        public const float BOY = 2f, KAFA = .36f, RAKET_TEPE = 3.05f;   // BOY: saçın tepesi (ölçüldü)
        // Baş payı: yakın plan "MAÇ" bandı açıkken başlar; band küçük ekranda daha aşağı iner (ekran turu: 845'te %33, SE 667'de %42).
        // bantAlt: bandın alt kenarı / ekran boyu (kapalıysa ≤ 0). Kamera plan başında bir kez sorar, plan içinde değişmez.
        public static float Kafa(float bantAlt) { float f = bantAlt + .03f; return f < KAFA ? KAFA : f > .48f ? .48f : f; }
        const float D2R = (float)(Math.PI / 180.0);

        public static SonPlan Plan(float t, bool kazandim, bool final)
        {
            if (t < KES) return SonPlan.Genel;
            if (!kazandim) return t < KAYBEDEN ? SonPlan.RakipYakin : SonPlan.Kaybeden;
            if (t < SEV) return SonPlan.Yakin;
            return final && t >= SELAM ? SonPlan.Selam : SonPlan.Kahraman;
        }

        // Maçın şu anki planı: kamera, HUD, ses ve top aynı karede aynı planı okur (kesme her yerde aynı anda).
        public static bool Kapali;   // yalnız ekran turu: "önce" kareleri
        public static SonPlan Plan(Match M)
        { float t = M.MacSonuT; return t < 0f || Kapali ? SonPlan.Genel : Plan(t, M.skor.MacKazanan == 0, M.o.final); }

        // Sevinç sırası (SporcuView numaraları): önce oyuncunun kendi hareketi, sonra Zafer, finalde raket selamı. Kendi hareketi
        // bunlardan biriyse aynısı üst üste gelmesin diye yerine başka hareket geçer.
        public static int Hareket(int kendi, int sira)
        {
            if (sira <= 0) return kendi;
            if (sira == 1) return kendi == 5 ? 2 : 5;
            return kendi == 2 || kendi == 5 ? 1 : 2;
        }

        static float Yumusak(float u) { u = u < 0f ? 0f : u > 1f ? 1f : u; return u * u * (3f - 2f * u); }
        static float Ara(float a, float b, float u) { return a + (b - a) * u; }

        // Yakın planın son kadraj yüksekliği (m, oyuncunun uzaklığında): genişlik hareketin kollarını, raketi göğe kaldıran
        // hareketlerde (2 Raket selamı, 5 Zafer) yükseklik raketin tepesini alır.
        static float SonBoy(int tur, float oran)
        {
            float w = tur == 1 ? 1.65f : 1.4f, h = w / oran, en = tur == 2 || tur == 5 ? 3.6f : 2.3f;
            return h > en ? h : en;
        }

        // Baş tepesi ekranın üstten f payında (0 üst, 1 alt) duracak eğim; kamera yk yüksekte, d uzakta, dikey görüş v.
        static float BasEgim(float yk, float d, float v, float f)
        { return -((float)Math.Atan((BOY - yk) / d) - (float)Math.Atan((1f - 2f * f) * Math.Tan(v * .5f))) / D2R; }

        // p planının t anındaki pozu. sx, sz: çekilen oyuncunun şimdiki yeri; sx0, sz0: plan başladığında durduğu yer (yan ve file
        // kararı plan içinde değişmesin, kamera sıçramasın); oran: ekran en/boy; tur: ilk sevinç hareketi.
        public static SonPoz Poz(SonPlan p, float t, float sx, float sz, float sx0, float sz0, float oran, int tur, bool azalt, float kafa = KAFA)
        {
            var o = new SonPoz(); float az, d, yk, v, yon = -1f, u, h;
            float iceri = sx0 > 0f ? -1f : 1f;   // rakibin planı kortun ortasından açılır (hakem kulesi ve banklar arada kalmaz)
            switch (p)
            {
                case SonPlan.Yakin:
                {
                    u = azalt ? 1f : Yumusak((t - KES) / (SEV - KES)); d = 6.4f; yk = 1.35f; az = Ara(7f, 15f, u);
                    h = Ara(SonBoy(tur, oran) * 1.45f, SonBoy(tur, oran), u); v = 2f * (float)Math.Atan(h * .5f / d);
                    o.pitch = BasEgim(yk, d, v, kafa); break;
                }
                case SonPlan.RakipYakin:
                {
                    u = azalt ? 1f : Yumusak((t - KES) / (KAYBEDEN - KES)); d = 6.4f; yk = 1.35f; az = Ara(4f, 12f, u) * iceri;
                    // File: kamera file düzleminin üstüne düşmesin; öteki yanda kalıyorsa bandın üstünden baksın.
                    float kz = sz0 - d; if (Math.Abs(kz) < 1.4f) { d += 1.45f + kz; kz = -1.45f; }   // uzaklık plan boyunca sabit
                    if (kz < 0f) yk = 1.95f;
                    h = Ara(SonBoy(5, oran) * 1.4f, SonBoy(5, oran), u); v = 2f * (float)Math.Atan(h * .5f / d);
                    o.pitch = BasEgim(yk, d, v, kafa); break;
                }
                case SonPlan.Kahraman:
                {
                    u = azalt ? 1f : Yumusak((t - SEV) / 1.6f); d = 9f; yk = Ara(.4f, .55f, u); az = Ara(1f, 13f, u);
                    // Ayak alttan %9'da, zıplayan oyuncunun raketi üstten en az %4 içeride; dar ekranda kolların eni (1,6 m) yeter.
                    v = Ara(26.5f, 23f, u) * D2R; float en = 2f * (float)Math.Atan(1.6f / oran * .5f / d); if (v < en) v = en;
                    o.pitch = -((float)Math.Atan(-yk / d) + (float)Math.Atan(.82 * Math.Tan(v * .5f))) / D2R; break;
                }
                case SonPlan.Selam:
                {
                    u = azalt ? 0f : Yumusak((t - SELAM) / 2.1f); d = Ara(7.5f, 11f, u); yk = Ara(1.5f, 4.6f, u); az = Ara(13f, -9f, u);
                    h = Ara(3.5f, 5.6f, u); float en = Ara(1.7f, 2.6f, u) / oran; if (h < en) h = en; v = 2f * (float)Math.Atan(h * .5f / d);
                    o.pitch = BasEgim(yk, d, v, Ara(.40f, .47f, u)); break;
                }
                case SonPlan.Kaybeden:
                {
                    u = azalt ? 1f : Yumusak((t - KAYBEDEN) / 2.2f); d = 5.4f; yk = 2.35f; az = 14f * iceri; yon = 1f;
                    float kz = sz0 + d; if (Math.Abs(kz) < 1.4f) d += 1.45f - kz;
                    h = Ara(3f, 2.55f, u); float en = 1.25f / oran; if (h < en) h = en; v = 2f * (float)Math.Atan(h * .5f / d);
                    o.pitch = BasEgim(yk, d, v, KAFA); break;
                }
                default: return o;
            }
            float a = az * D2R;
            o.x = sx + d * (float)Math.Sin(a); o.y = yk; o.z = sz + yon * d * (float)Math.Cos(a); o.fov = v / D2R;
            o.yaw = (float)(Math.Atan2(sx - o.x, sz - o.z) / D2R);
            return o;
        }

        // Dünya noktasının ekrandaki yeri: nx, ny −1..1 (sol-alt −1); kamera arkasındaysa false. Test ve ekran turu kullanır.
        public static bool Izdus(SonPoz k, float oran, float x, float y, float z, out float nx, out float ny)
        {
            double yw = k.yaw * D2R, pt = k.pitch * D2R, dx = x - k.x, dy = y - k.y, dz = z - k.z;
            double x1 = dx * Math.Cos(yw) - dz * Math.Sin(yw), z1 = dx * Math.Sin(yw) + dz * Math.Cos(yw);
            double y2 = dy * Math.Cos(pt) + z1 * Math.Sin(pt), z2 = z1 * Math.Cos(pt) - dy * Math.Sin(pt), th = Math.Tan(k.fov * .5 * D2R);
            nx = (float)(x1 / (z2 * th * oran)); ny = (float)(y2 / (z2 * th)); return z2 > .3;
        }
    }
}
