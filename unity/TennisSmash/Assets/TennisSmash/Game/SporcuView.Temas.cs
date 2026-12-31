// Raket topa temas anında değer (2026-12-23, yasin: "fizikleri düzelt servis ve vuruş ve adımlamalarda"). Yalnız görünüm; Core'un zamanı,
// topu ve oyuncu konumu değişmez.
// Ölçüm (4.299 bot vuruşu, Core): top temas anında oyuncunun ortalama 0,73 m sağında (backhand 0,57 m solunda), 0,95 m yüksekte; benim
// vuruşumda zamanlamaya göre 0,3–0,8 m öne ya da arkaya kayar. Ekran turlarında raket başı ile topun arası ortalama 1,0–1,4 m'ydi: üç neden.
//  1. Klip bekleme karesinden temas karesine tek karede atlıyordu (aynı klipte karışım yok): raket yolunu hiç göstermiyordu.
//     → Giris: GIRIS sn'de (gerçek süre; mükemmel vuruşun donması bu sürede akar) düşüş ve ivmelenme pozlarından geçerek temasa.
//  2. Kliplerin temas noktası Core'un temas noktasıyla aynı değildi. → Hazırlıkta gövde topun planlı yerine göre yavaşça yerleşir
//     (yerles; ayak işi bu yolu da adımlar, ayak kaymaz).
//  3. Oyuncu erken ya da geç vurunca top planlı yerde değildir. → Temas pozu salınım yolunda topa en yakın andan seçilir (erken vuruşta raket
//     biraz daha önde, geç vuruşta biraz daha geride: gerçek tenisteki gibi), kalan fark kısa hamle (HAMLE) ve kol erişimiyle (KOL_EK) kapanır.
using System.Collections.Generic;
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public partial class SporcuView
    {
        const float GIRIS = VurusHis.GIRIS, GIRIS_UZUN = .07f, GIRIS_KISA = .016f, GIRIS_YOL = 1.3f / 30f, KARISIM_VURUS = .05f;          // sn (gerçek süre)
        const float YERLES = .8f, YERLES_UZAN = 1.35f, HAMLE = .22f, HAMLE_UZAN = .42f, KOL_EK = .28f;   // m: hazırlıkta yerleşme, vuruşta kısa hamle (uzanma, vole ve smaçta adım), kolun ek erişimi üst sınırları
        const float YERLES_BAS = .55f, DONUS_BAS = .18f, DONUS_TAU = .22f, KOL_IN = .12f;   // sn
        const int YOL_GERI = 6, YOL_ILERI = 4;                   // temas karesinin çevresinde aranan yol (1/30 sn adım)
        const float BEKLE_DUS = .3f, SPLIT_ON = .16f, SPLIT_TEPE = .33f, HIZ_EGIM = .8f, IVME_EGIM = 1.1f, EGIM_MAX = 13f;
        const float YOL_SN = 1f / 30f;
        public const float KAFA_UZ = .52f;                       // raket kafasının merkezi, sap merkezinden (RaketKur)

        readonly Dictionary<string, Vector3[]> temasYol = new Dictionary<string, Vector3[]>();
        Vector3 yerles, yerlesHedef, kolEk; float girisT = 9f, girisBas, temasT; string girisAd;
        float kolSonra, vurusKlipT = -1f; bool kolIki, temasBekle, kesmeEgim; Vector3 sonVurusYer, ivme, oncekiHiz;
        public Vector3 RaketKafa { get { return raketKok != null ? raketKok.TransformPoint(0f, 0f, KAFA_UZ) : transform.position; } }
        public float TemasUzak { get; private set; } = -1f; public int TemasSay { get; private set; }   // ekran turu: son vuruşta raket kafası–top (m)
        public Vector3 GovdeKaydi { get { return yerles; } }

        // Kurulumda: her vuruş klibinde raket kafasının temas çevresindeki yolu (gövde yerelinde). Klip başına 11 örnek, bir kez.
        void TemasOlc()
        {
            if (raketKok == null) return;
            foreach (var kv in klip)
            {
                if (kv.Value.hitK < 0) continue;
                var st = durum[kv.Key]; var p = new Vector3[YOL_GERI + YOL_ILERI + 1];
                for (int i = 0; i < p.Length; i++) { Tekil(st, Mathf.Clamp(kv.Value.hitK * POZ_SN + (i - YOL_GERI) * YOL_SN, 0f, st.length)); p[i] = transform.InverseTransformPoint(RaketKafa); }
                temasYol[kv.Key] = p;
            }
            Tekil(durum["idle_ready"], 0f); kalcaK = Bul("pelvis"); if (kalcaK == null) return; kokHazir = Duzlem(transform.InverseTransformPoint(kalcaK.position));
            foreach (var kv in klip)
            {   // servis klibinde leğenin yatay yolu (KokTasi)
                if (kv.Value.hitK < 0 || !kv.Key.StartsWith("serve_", System.StringComparison.Ordinal)) continue;
                var st = durum[kv.Key]; var y = new Vector3[Mathf.CeilToInt(st.length / KOK_SN) + 1];
                for (int i = 0; i < y.Length; i++) { Tekil(st, Mathf.Min(i * KOK_SN, st.length)); y[i] = Duzlem(transform.InverseTransformPoint(kalcaK.position)) - kokHazir; }
                kokYol[kv.Key] = y;
            }
            Tekil(durum["idle_ready"], 0f);
        }

        Vector3 TemasNokta(string ad) { Vector3[] p; return temasYol.TryGetValue(ad, out p) ? p[YOL_GERI] : Vector3.zero; }

        // Servis atışı (2026-12-28, yasin: "servislerde bir sorun var ... süper gerçekçi olmasını istiyorum"). Oynandığı gibi kare kare ölçülen kusurlar:
        // sol kol yukarıdayken top belden kendi kendine kalkıyor, kolun içinden geçiyordu; raket sırtın arkasında ~0,15 sn donup bekliyor, sonra 3 karede
        // 73 m/s ile temasa atlıyordu (gerçekte ~35–45); gövde 12 m/s fırlıyordu; top 3,10 m'den bir karede 2,70'e iniyordu. Şimdi klip atış saatiyle durmadan
        // akar: kol iner ve kalkar, top elden ATIS_BIRAK'ta çıkar, kupa, diz itişi, düşüş. Vuracağı an belliyse (rakip, dokunuş, tek hareketle kaydırma:
        // Core AtisPlan) temasa kendi hızında varır. Değilse düşüşte ağırlaşır ama durmaz; parmağım vurunca kalan yol GIRIS_SERVIS sn'dir.
        public const float ATIS_BIRAK = .33f, GIRIS_SERVIS = .10f; const float ATIS_POZ0 = .6f, KALKIS_POZ = 3.8f, KALKIS_AN = .17f, ATIS_POZ_BIRAK = 5.4f, KUPA_AN = .52f, DUSUS_AN = .73f, DUSUS_POZ = 11.3f, BEKLE_POZ = 11.9f, GIRIS_ORAN = .52f;
        float AtisPoz(Klip c, float at, float plan)
        {
            if (at < KALKIS_AN) return Mathf.Lerp(ATIS_POZ0, KALKIS_POZ, at / KALKIS_AN);   // iki kol birlikte açılır
            if (at < ATIS_BIRAK) return Mathf.Lerp(KALKIS_POZ, ATIS_POZ_BIRAK, (at - KALKIS_AN) / (ATIS_BIRAK - KALKIS_AN));   // sol kol topu kendi hızında kaldırır
            if (at < KUPA_AN) return Mathf.Lerp(ATIS_POZ_BIRAK, c.hold, (at - ATIS_BIRAK) / (KUPA_AN - ATIS_BIRAK));
            if (!float.IsNaN(plan)) { if (at < planBas || float.IsNaN(planBas)) { planBas = at; planPoz = Mathf.Max(c.hold, atisPoz); } return Mathf.Lerp(planPoz, c.hitK, Mathf.Clamp01((at - planBas) / Mathf.Max(.01f, plan - planBas))); }
            planBas = float.NaN;
            return at < DUSUS_AN ? Mathf.Lerp(c.hold, DUSUS_POZ, (at - KUPA_AN) / (DUSUS_AN - KUPA_AN)) : Mathf.Lerp(DUSUS_POZ, BEKLE_POZ, 1f - Mathf.Exp(-(at - DUSUS_AN) / .10f));
        }
        float planBas = float.NaN, planPoz, atisPoz;
        // Atılan top (yalnız çizim; Core servisi kendi noktasından yola çıkarır). ATIS_BIRAK'a kadar avuçta; oradan yerçekimiyle tam ATIS_IDEAL'de raketin temas
        // noktasından geçer (tepesi vuruştan hemen önce, gerçekteki gibi), geç kalınırsa düşmeye devam eder.
        string servisAd = "serve_flat"; Vector3 atisP0, atisV, atisHedef; float atisT0 = -1f, atisD, atisSonT, atisPlan = float.NaN; bool servisTemas;   // servisTemas: raket bu karede topa değdi (top o karede hâlâ temas noktasında çizilir)
        // Vuruş olayı geldiğinde temas yeri: top, raket yetişene kadar (GIRIS_SERVIS) yolunda sürer.
        Vector3 AtisTemas(float hitK) { return AtisTop(atisSonT + Mathf.Clamp((hitK - atisPoz) * POZ_SN * GIRIS_ORAN, 0f, GIRIS_SERVIS), atisHedef); }
        Vector3 AtisHedef(Athlete a, string ad) { float sg = taraf == 0 ? 1f : -1f; Vector3 h = Kit.W(a.x + sg * Match.SERVIS_SAG, a.y - sg * Match.SERVIS_ON, 0f) + ServisOn(taraf); h.y = transform.position.y + TemasNokta(ad).y; return h; }
        Vector3 AtisTop(float at, Vector3 hedef)
        {
            if (at < ATIS_BIRAK) { atisT0 = -1f; Vector3 el = Avuc(); return sonSerbest ? Vector3.Lerp(sonTop, el, Duz(0f, ATIS_BIRAK * .5f, at)) : el; }
            if (atisT0 < 0f) { atisT0 = at; atisP0 = Avuc(); float d = Mathf.Max(.1f, (float.IsNaN(atisPlan) ? Match.ATIS_IDEAL : atisPlan) - at); atisD = d; atisV = (hedef - atisP0) / d; atisV.y += 4.905f * d; }
            float u = at - atisT0, h = u <= atisD ? u : atisD + .04f * (1f - Mathf.Exp(-(u - atisD) / .04f));   // geç vuruşta top öne kaçmaz, yalnız düşer (oyuncu 10 m/s ile atılmasın)
            return atisP0 + new Vector3(atisV.x * h, atisV.y * u - 4.905f * u * u, atisV.z * h);
        }

        // ---------- Servis: yarı, tür ve yer (2026-12-26) ----------
        // yasin: "servis vuruş anında oyuncunun raket tutuş vücut ve bacakların duruşu servis kullandığı alana uygun durmalı". Her servis klibi iki
        // yarı için ayrı çizilir (tool/karakter/tenis_pozlar.py _servis): ad sağdan (eşitlik), ad_av soldan (avantaj). Slice kupaya kadar düz servisle aynıdır.
        // SERVIS_GOR: Core servisi çizginin 5 cm gerisinde vurdurur; gerçekte top kortun içinde, ön ayağın ~50 cm önünde vurulur. Yalnız çizim: atılan top ve
        // temas o kadar önde görünür, vuruştan sonra 0,2 sn'de Core'un yoluna girer (BallView). Core'da kaydırmak servis dengesini değiştiriyordu (BotMac).
        public const float SERVIS_GOR = .6f; public static Vector3 ServisOn(int taraf) { return new Vector3(0f, 0f, taraf == 0 ? SERVIS_GOR : -SERVIS_GOR); }
        bool servisSag = true, servisSlice; Vector3 kokHazir, kokSon, kokTas; Transform kalcaK;
        string ServisKlip(string ad, bool slice)
        {
            if (ad == null || !ad.StartsWith("serve_", System.StringComparison.Ordinal)) return ad;
            if (slice && ad == "serve_flat" && durum.ContainsKey("serve_slice")) ad = "serve_slice";
            return !servisSag && durum.ContainsKey(ad + "_av") ? ad + "_av" : durum.ContainsKey(ad) ? ad : "serve_flat";
        }
        // Gövde baştan beri vuruş noktasına göre durur: atışta ayaklar yerinden oynamaz (eskiden atış boyunca 27 cm yana kayıyordu).
        void ServisYeri(string ad, Athlete a)
        {
            float sg = taraf == 0 ? 1f : -1f;
            yerlesHedef = Vector3.ClampMagnitude(Duzlem(Kit.W(a.x + sg * Match.SERVIS_SAG, a.y - sg * Match.SERVIS_ON, 0f) + ServisOn(taraf) - Kit.W(a.x, a.y, 0f) - Yon * TemasNokta(ad)), YERLES);
            if (kesme) { yerles = yerlesHedef; px = a.gx + yerles.x; py = a.gy - yerles.z; }
            dikeyHedef = 0f;
        }
        // Geç kalan servis (2026-12-28): top tepeden sonra düşer, ATIS_SON'a yakın vurulan top temas pozunun 60-80 cm altındaydı; raket 1,00 sn'den sonra topun
        // 8-33 cm üstünden geçiyordu. Gerçekte oyuncu topla birlikte çöker ve dirseği bükük vurur: dizler düşen topu beklerken izler (ServisGec), vuruşta kol da
        // iner (KOL_EK_SERVIS). Son birkaç santimi top bekler (servisEk). Zamanında vurulan serviste hepsi 0'dır.
        const float SERVIS_ALT = .34f, KOL_EK_SERVIS = .40f, SERVIS_KOL_RAHAT = .20f; Vector3 servisEk;
        void ServisGec(string ad, float at)
        {
            if (atisT0 < 0f || !float.IsNaN(atisPlan) || at < Match.ATIS_IDEAL) return;
            float eksik = atisHedef.y - AtisTop(at + GIRIS_SERVIS, atisHedef).y - SERVIS_KOL_RAHAT;   // şimdi vurulsa raketin inmesi gereken yol, kolun rahatça aldığından fazlası
            dikeyHedef = -Mathf.Clamp(eksik, 0f, SERVIS_ALT);
        }
        float KolEn { get { return GirisServis ? KOL_EK_SERVIS : KOL_EK; } }
        // Servis klibi kortun içinde biter (iniş ~80 cm önde). Klipten çıkarken gövde orada kalır, sonra yerine adımlarla döner; yoksa 0,12 sn'lik
        // karışımda geri ışınlanırdı.
        static Quaternion R0(float y) { return Quaternion.Euler(0f, y, 0f); }
        // Temas sıçraması: Core servisi 2,7 m'de vurdurur, kliplerin raket kafası 2,64 / 2,50 m'de ve kol zaten uzanmış. Kalan fark kolla değil
        // sıçramayla kapanır (ayaklar klipte zaten havada): 0,05 sn'de kalkar, temas karesinde gerçek farka oturur, inişe kadar söner.
        const float SERVIS_KALK = .2f, SERVIS_DON = .5f; Vector3 kalk; bool servisDon;   // servisDon: inişten sonra çizginin gerisine acele etmeden adımlar
        Vector3 ServisKalk(float klipT) { return girisAd == null || kalk == Vector3.zero ? Vector3.zero : kalk * (girisT < girisSure ? Duz(0f, 1f, girisT / girisSure) : 1f - Duz(.05f, .27f, klipT)); }
        void ServisOturt()
        {
            if (!temasBekle || girisT < girisSure || girisAd == null || !girisAd.StartsWith("serve_", System.StringComparison.Ordinal)) return;
            Vector3 e = sonVurusYer - RaketKafa; e = Vector3.ClampMagnitude(Duzlem(e), .05f) + Vector3.up * Mathf.Clamp(e.y, -SERVIS_KALK, SERVIS_KALK);   // yatay farkı kol kapatır (gövde bir karede 20 cm atlıyordu)
            if (kalk.y + e.y < 0f) e.y = -kalk.y;   // yere batmaz
            kalk += e; transform.position += e;
        }
        // Bacak katmanı koşuda leğeni ayak işi klibinden alır (yatay yeri 0): servis bitmeden koşu başlarsa gövde 80 cm geri sıçrıyordu. Leğenin olması
        // gereken yer servis klibinden bilinir (kokYol), örneklenen iskeletle farkı köke eklenir.
        Vector3 kokEk; readonly Dictionary<string, Vector3[]> kokYol = new Dictionary<string, Vector3[]>(); const float KOK_SN = .05f;
        Vector3 KlipKok(string ad, float t) { Vector3[] y; if (!kokYol.TryGetValue(ad, out y)) return Vector3.zero; float u = Mathf.Clamp(t / KOK_SN, 0f, y.Length - 1.001f); int i = (int)u; return Vector3.Lerp(y[i], y[i + 1], u - i); }
        void KokTasi(Quaternion R, bool vurusta, float t)
        {
            kokEk = Vector3.zero; if (kesmeEgim || kalcaK == null) { kokTas = kokSon = Vector3.zero; return; }   // servis kesmesi: yeni yerine taşınmaz
            Vector3 h = R * (Duzlem(transform.InverseTransformPoint(kalcaK.position)) - kokHazir);
            if (vurusta && girisAd != null && kokYol.ContainsKey(girisAd)) { kokSon = R * KlipKok(girisAd, t); kokTas = Vector3.zero; kokEk = (kokSon - h) * (karisim > 0f ? 1f - karisim / karisimSure : 1f); return; }
            if (kokSon != Vector3.zero) { kokTas = kokSon; kokSon = Vector3.zero; }
            if (kokTas == Vector3.zero) return;
            if (karisim > 0f) { kokEk = kokTas - h; return; }
            Vector3 k = kokTas - h; servisDon = true; yerles += k; px += k.x; py -= k.z; kokTas = Vector3.zero;
        }

        Quaternion Yon { get { return Quaternion.Euler(0f, yaw0, 0f); } }
        static Vector3 Duzlem(Vector3 v) { v.y = 0f; return v; }

        // Hazırlık ve servis atışı: gövdenin top planına göre yerleşmesi. kalan = temasa kalan süre (maç sn), durus = Core'un duruş noktası.
        void YerlesPlan(string ad, Vector3 temas, Vector3 durus, float kalan)
        {
            Vector3[] p; if (ad == null || !temasYol.TryGetValue(ad, out p)) { yerlesHedef = Vector3.zero; dikeyHedef = 0f; return; }
            dikeyHedef = Mathf.Clamp(temas.y - p[YOL_GERI].y, -DikeyAlt(ad), 0f) * Duz(YERLES_BAS, .1f, kalan);   // alçak topa dizler bükülür
            yerlesHedef = Vector3.ClampMagnitude(Duzlem(temas - durus - Yon * (p[YOL_GERI] - KatmanPay(ad))), uzanir ? YERLES_UZAN : YERLES) * Duz(uzanir ? .7f : YERLES_BAS, .08f, kalan);
        }

        // Topun yüksekliği (2026-12-28): klibin temas noktasıyla fark eskiden yalnız kolla kapanıyordu, uzanma ve volede raket topun 30–60 cm üstünden ya da
        // altından geçiyordu. Alçak topta gövde iner (ayaklar yerde kalır: AyakKilitle dizleri büker), yüksek topta vuruş anında kısa sıçrama.
        const float DIKEY_ALT = .26f, DIKEY_UST = .22f; float dikey, dikeyHedef; Vector3 vurusKok, kokSimdi;
        static float DikeyAlt(string ad) { return ad.EndsWith("stretch", System.StringComparison.Ordinal) ? .08f : ad.EndsWith("volley", System.StringComparison.Ordinal) ? .13f : DIKEY_ALT; }   // uzanma ve vole klibi zaten alçak: daha inerse diz yere çöker
        // Çok erken ya da son anda vurulan topta hamle, dizler ve kol yetmezse kalan yolu top gelir: raket savrulurken top bana doğru uçmayı sürdürür, raketin olduğu
        // yerde buluşurlar (BallView, yalnız benim vuruşum; Core'un topu ve saati değişmez).
        const float TOP_GEL = .7f; public Vector3 TemasEk { get; private set; }
        bool GirisServis { get { return girisAd != null && girisAd.StartsWith("serve_", System.StringComparison.Ordinal); } }
        public bool ServisVurdu { get { return GirisServis; } }   // ekran turu: sayılan temas servis mi
        public bool TopTut { get; private set; }   // vuruş olayından raketin değdiği kareye kadar (o kare dahil): rakibin topu orada bekler (BallView)
        public float GirisSure { get { return girisSure; } }   // BallView: top, raket yetişene kadar bekler
        float girisSure = GIRIS;   // temasa kalan yolun süresi (gerçek sn)
        // Koşarken bacaklar ve leğen ayak işi klibinden gelir (HamleBacak'ın almadığı pay): gövdenin öne yatışı kaybolur, raket temasta klipteki yerinin 8 (yavaş)
        // - 20 cm (koşu) gerisinde kalıyordu; kolun erişimi buna gidiyor, alçak topa yetmiyordu. Gövde bu payı baştan öne yerleşerek verir.
        const float KATMAN_ON = .16f, KATMAN_ON0 = .03f;
        Vector3 KatmanPay(string ad) { return ad.StartsWith("serve_", System.StringComparison.Ordinal) ? Vector3.zero : new Vector3(0f, 0f, (KATMAN_ON0 + KATMAN_ON * ayakW) * (1f - HamlePay(ad))); }
        // Salınım yolunda topa en yakın an: ham gövdenin hamlesi, kal kola kalan yol, sec yoldaki an. Dönen: kolun da yetişemediği yol (m).
        float TemasAra(string ad, Vector3[] p, Vector3 top, Vector3 kok, out Vector3 ham, out Vector3 kal, out int sec)
        {
            bool servis = ad.StartsWith("serve_", System.StringComparison.Ordinal); Quaternion R = transform.localRotation; float hamle = ad.EndsWith("stretch", System.StringComparison.Ordinal) || ad.EndsWith("volley", System.StringComparison.Ordinal) || ad == "overhead" ? HAMLE_UZAN : HAMLE, en = servis ? KOL_EK_SERVIS : KOL_EK, enIyi = 1e9f; Vector3 kat = KatmanPay(ad); ham = kal = Vector3.zero; sec = YOL_GERI;
            for (int i = 0; i < p.Length; i++)
            {
                Vector3 e = top - (kok + yerles + R * (p[i] - kat)), h = Vector3.ClampMagnitude(Duzlem(e), hamle); h.y = servis ? Mathf.Clamp(e.y + SERVIS_KOL_RAHAT * .5f, -SERVIS_ALT, 0f) : Mathf.Clamp(e.y, -DikeyAlt(ad), DIKEY_UST); Vector3 k = e - h;
                float m = Mathf.Max(0f, k.magnitude - en) * 3f + k.magnitude + Duzlem(h).magnitude * .35f + Mathf.Abs(h.y) * .2f + Mathf.Abs(i - YOL_GERI) * .012f;
                if (m < enIyi) { enIyi = m; ham = h; kal = k; sec = i; }
            }
            return Mathf.Max(0f, kal.magnitude - en);
        }
        // Uzanarak vurulan top (2026-12-29): uzanma hazırlığından vuruşta slice ya da drive klibine geçiliyordu. O kliplerin temas noktası daha yüksekte ve gövdeye
        // yakın; alçak topta raket topun 30-60 cm üstünden geçiyordu. Yetişmiyorsa vuruş, hazırlandığı uzanma hareketiyle biter (gerçekte de savunma slice'ı budur).
        const float UZAN_PAY = .12f; string uzanVurus;   // m: vuruş klibinde kola bundan fazla yol kalıyorsa uzanmada kal
        string UzanSec(string ad, Vector3 top, Vector3 kok)
        {
            if (hazirSt == null || !hazirSt.name.EndsWith("stretch", System.StringComparison.Ordinal) || ad == hazirSt.name || ad.EndsWith("volley", System.StringComparison.Ordinal) || ad == "overhead") return null;
            Vector3[] p, u; Vector3 h, k, h2, k2; int i; if (!temasYol.TryGetValue(ad, out p) || !temasYol.TryGetValue(hazirSt.name, out u)) return null;
            TemasAra(ad, p, top, kok, out h, out k, out i); TemasAra(hazirSt.name, u, top, kok, out h2, out k2, out i);
            return k.magnitude > UZAN_PAY && k2.magnitude < k.magnitude ? hazirSt.name : null;
        }
        // Vuruş anı: temas pozunu seç, hamleyi ve kol erişimini hesapla. basla = klibin şu anki anı (sn), top = temas noktası (dünya, yerel zemin).
        void VurusBasla(string ad, float basla, Vector3 top, Vector3 kok)
        {
            girisT = 0f; temasKlipT = -1f; girisAd = ad; girisBas = basla; girisSure = GIRIS; temasT = klip[ad].hitK * POZ_SN; kolEk = Vector3.zero; bilekAci = 0f; kolSonra = 0f; kolIki = ad == "bh2_drive";
            Vector3[] p; if (!temasYol.TryGetValue(ad, out p)) return;
            bool servis = GirisServis; Vector3 ham, kal; int sec; TemasAra(ad, p, top, kok, out ham, out kal, out sec);
            if (!servis) girisSure = Mathf.Clamp((RaketKafa - top).magnitude * GIRIS_YOL, Mathf.Clamp(ham.magnitude / 8f, GIRIS_KISA, GIRIS), GIRIS_UZUN);   // raket uzaktaysa savurma biraz uzar
            else { sec = YOL_GERI; girisSure = Mathf.Clamp((temasT - basla) * GIRIS_ORAN, .001f, GIRIS_SERVIS); }   // plan belliyse raket zaten temasta
            temasT += (sec - YOL_GERI) * YOL_SN; yerlesHedef = yerles + Duzlem(ham); vurusKok = servis ? Vector3.zero : kok; dikeyHedef = ham.y; kalk = servis ? new Vector3(0f, Mathf.Clamp(kal.y, 0f, SERVIS_KALK), 0f) : Vector3.zero; kolEk = Vector3.ClampMagnitude(kal, KolEn); servisEk = Vector3.zero; if (servis && kal.y < 0f) { servisEk = Vector3.ClampMagnitude(kal, KolEn - .12f) - kal; sonVurusYer += servisEk; } TemasEk = servis || taraf != 0 ? Vector3.zero : Vector3.ClampMagnitude(kolEk - kal, TOP_GEL);
        }

        // Klip anı: girişte basladığı yerden temasa (ivmelenerek), sonra kendi hızında. klipT = temastan beri maç sn.
        float VurusAni(float klipT, float dtGercek)
        {
            girisBuKare = girisT < girisSure; if (girisBuKare) { girisT += dtGercek; float u = Mathf.Clamp01(girisT / girisSure); return Mathf.Lerp(girisBas, temasT, u * (.55f + .45f * u)); }
            float son = KlipSon(klipT); if (temasKlipT >= 0f) son -= temasFark * (1f - Duz(0f, TUT_YETIS, klipT - temasKlipT)); return GirisServis ? temasT + son : temasT - klip[girisAd].hitK * POZ_SN + RitimSonra(girisAd, son);
        }

        // Tutuşta raket topta durur (2026-12-28): klip, girişte geçen maç süresini temastan sonraki ilk karede topluca atlıyordu; raket donmanın ilk karesinde toptan
        // .5 m (forehand), 1,6 m (smaç) uzağa sıçrayıp orada donuyordu. Artık temas karesindeki pozdan sürer, atlanan süreyi TUT_YETIS sn'de geri alır.
        const float TUT_YETIS = .1f; float temasKlipT = -1f, temasFark; bool girisBuKare;
        float KlipSon(float klipT) { return Mathf.Max(0f, klipT - girisSure * (GirisServis ? 1f : .5f)); }
        void TemasTut(float klipT) { temasKlipT = klipT; temasFark = girisBuKare ? KlipSon(klipT) : 0f; }   // savurma topu yolda karşıladıysa klip zaten kendi anında

        // Her kare: yerleşmeyi sür. Yavaş kısım (hazırlık, dönüş) ayak işine yol olarak girer; hamle girişte kısa bir adımdır.
        void YerlesSur(bool vurusta, float klipT, float dt, float dtGercek)
        {
            if (yerlesHedef.sqrMagnitude < 1e-6f) dikeyHedef = 0f; if (!vurusta || klipT > .1f) dikey += ((vurusta ? 0f : dikeyHedef) - dikey) * (1f - Mathf.Exp(-dt / .09f));
            if (vurusta && girisT < girisSure + .001f) { Vector3 o = yerles; if (vurusKok != Vector3.zero) { yerlesHedef -= kokSimdi - vurusKok; vurusKok = kokSimdi; }   // Core girişte koşmayı sürdürür: temas yeri dünyada sabit
                float u = Mathf.Clamp01(dtGercek / Mathf.Max(.001f, girisSure - girisT + dtGercek)); yerles = Vector3.Lerp(yerles, yerlesHedef, u); dikey = Mathf.Lerp(dikey, dikeyHedef, u); px += yerles.x - o.x; py -= yerles.z - o.z; return; }
            if (vurusta && (klipT < DONUS_BAS || girisAd != null && girisAd.StartsWith("serve_", System.StringComparison.Ordinal))) return;   // servis: iniş bitene kadar yerinde
            if (vurusta || yerlesHedef.sqrMagnitude < 1e-6f) { yerlesHedef = Vector3.zero; yerles *= Mathf.Exp(-dt / (servisDon ? SERVIS_DON : DONUS_TAU)); if (yerles.sqrMagnitude < 1e-3f) servisDon = false; }
            else { servisDon = false; yerles = Vector3.Lerp(yerles, yerlesHedef, 1f - Mathf.Exp(-dt / .09f)); }
        }

        // Ekran turu (2026-12-24): bekleme ve karşılama duruşunda sol elin orta parmağının sap eksenine uzaklığı (cm); başka klipte ya da karışımda -1.
        Transform solParmak;
        public float SolElSap()
        {
            if (raketKok == null || karisim > 0f || !sSerbest || ayakW > .05f || sSt == null) return -1f;   // duruş serbest kaynaktan oynar; koşarken ayak işi karışır
            string n = sSt.name; if (n != "idle_ready" && n != "ready_return" && !n.StartsWith("bekle_", System.StringComparison.Ordinal) && !n.StartsWith("karsi_", System.StringComparison.Ordinal)) return -1f;
            if (solParmak == null) solParmak = Bul("middle_02_l"); if (solParmak == null) return -1f;
            Vector3 y = raketKok.InverseTransformPoint(solParmak.position); y.z = 0f; return y.magnitude * 100f;
        }

        const float BILEK_MAX = 24f, BILEK_IKI = 34f, KOL_IKI_ALT = .12f, KOL_IKI_UST = .08f, KOL_IKI_GERI = .05f; float bilekAci; Vector3 bilekEksen;   // derece: temasta raketin topa dönebileceği en büyük açı
        // Temasta kalan farkı kol kapatır: el (iki elli backhandde iki el) kolEk kadar uzanır, raketin yönü değişmez; takipte KOL_IN'de söner.
        void KolErisim(float dtGercek, bool tut)   // tut: temastan sonra maç saati henüz akmadı (donma)
        {
            if (kolEk.sqrMagnitude < 1e-6f && !temasBekle && !tut) return;
            // Temas karesi: kalan fark örneklenmiş iskeletten yeniden ölçülür (koşarken bacak katmanı leğeni bir miktar değiştirir).
            if (tut || temasBekle && girisT >= girisSure) kolEk = Vector3.ClampMagnitude(sonVurusYer - RaketKafa, KolEn);
            float w = girisT < girisSure ? Duz(0f, 1f, girisT / girisSure) : temasBekle || tut ? 1f : 1f - Duz(0f, 1f, (kolSonra += dtGercek) / KOL_IN);
            if (w <= 0f) { kolEk = Vector3.zero; return; }
            KemikBul(); if (ustR == null || onR == null || elR == null) return;
            bool bilekten = kolIki || girisAd == "bh_volley"; Vector3 uzan = kolEk; if (bilekten)
            {
                uzan.y = Mathf.Clamp(uzan.y, -KOL_IKI_ALT, KOL_IKI_UST); Vector3 on = transform.localRotation * Vector3.forward; on.y = 0f; float g = Vector3.Dot(uzan, on); if (g < -KOL_IKI_GERI) uzan -= on * (g + KOL_IKI_GERI);
            }   // iki elli vuruşta ve backhand volede kollar uyluğun önünden geçer: el dizlere inmez, raketin başı iner; göğüs hizasındaki topta da kollar göğse çekilmez
            bool iki = kolIki && ustL != null && onL != null && elL != null; Vector3 sol = iki ? raketKok.InverseTransformPoint(elL.position) : Vector3.zero;
            ElKaydir(ustR, onR, elR, uzan * w, GirisServis);
            if (!GirisServis)
            {   // kol uzandı, top hâlâ uzakta: raketin başı bilekten topa döner (alçak topta baş bileğin altına iner, gerçekteki gibi)
                if (girisT >= girisSure && (tut || temasBekle)) { Vector3 v0 = RaketKafa - elR.position, v1 = sonVurusYer - elR.position; bilekEksen = Vector3.Cross(v0, v1); bilekAci = bilekEksen.sqrMagnitude < 1e-8f ? 0f : Mathf.Min(bilekten ? BILEK_IKI : BILEK_MAX, Vector3.Angle(v0, v1)); bilekEksen.Normalize(); }
                if (girisT >= girisSure && bilekAci > .1f) elR.rotation = Quaternion.AngleAxis(bilekAci * w, bilekEksen) * elR.rotation;
            }
            if (iki) ElKaydir(ustL, onL, elL, raketKok.TransformPoint(sol) - elL.position);
        }
        // onKol: dirsek, ön kol kendi yönünde kalacak yana bükülür. Serviste el inince dirsek geriye açılıyor, raketin yönü sabit olduğu için bilek 130-145° bükülüyordu.
        static void ElKaydir(Transform ust, Transform on, Transform el, Vector3 d, bool onKol = false)
        {
            Vector3 S = ust.position, E = on.position, H = el.position, h = H + d; Quaternion q = el.rotation;
            float l1 = (E - S).magnitude, l2 = (H - E).magnitude; if (l1 < 1e-4f || l2 < 1e-4f) return;
            Vector3 v = h - S; float L = Mathf.Clamp(v.magnitude, Mathf.Abs(l1 - l2) + .02f, (l1 + l2) * .995f); if (v.sqrMagnitude < 1e-8f) return;
            Vector3 n = v.normalized, kut = Vector3.ProjectOnPlane(onKol ? E + d - S : E - S, n); if (onKol && kut.sqrMagnitude < 1e-4f) kut = Vector3.ProjectOnPlane(E - S, n); if (kut.sqrMagnitude < 1e-8f) return; kut.Normalize();
            float ca = Mathf.Clamp((l1 * l1 + L * L - l2 * l2) / (2f * l1 * L), -1f, 1f);
            KemikYon(ust, on, (n * ca + kut * Mathf.Sqrt(1f - ca * ca)).normalized, 1f);
            KemikYon(on, el, (S + n * L - on.position).normalized, 1f); el.rotation = q;
        }
    }
}
