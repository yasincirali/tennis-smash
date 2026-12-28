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
        const float GIRIS = VurusHis.GIRIS, KARISIM_VURUS = .05f;          // sn (gerçek süre)
        const float YERLES = .8f, HAMLE = .22f, HAMLE_UZAN = .42f, KOL_EK = .28f;   // m: hazırlıkta yerleşme, vuruşta kısa hamle (uzanma, vole ve smaçta adım), kolun ek erişimi üst sınırları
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

        // Servis atışı: kupa pozu top yükselirken (gerçekte top tepeye varmadan), sonra diz itişi ve raketin sırtın arkasına düşüşü. Rakibin
        // vuruş anı belli (ATIS_IDEAL): klip temasa kendi hızında akar. Benim oyuncum düşüşte bekler, dokunuşumla vurur.
        float AtisPoz(Klip c, float at)
        {
            float son = taraf == 0 ? c.hitK - 1.6f : c.hitK, bas = Match.ATIS_IDEAL - (c.hitK - c.hold) * POZ_SN;
            if (at < bas) return Mathf.Lerp(ATIS_KARE, c.hold, at / bas);
            return Mathf.Min(son, c.hold + (at - bas) / POZ_SN);
        }

        // ---------- Servis: yarı, tür ve yer (2026-12-26) ----------
        // yasin: "servis vuruş anında oyuncunun raket tutuş vücut ve bacakların duruşu servis kullandığı alana uygun durmalı". Her servis klibi iki
        // yarı için ayrı çizilir (tool/karakter/tenis_pozlar.py _servis): ad sağdan (eşitlik), ad_av soldan (avantaj). Slice kupaya kadar düz servisle aynıdır.
        // SERVIS_GOR: Core servisi çizginin 5 cm gerisinde vurdurur; gerçekte top kortun içinde, ön ayağın ~50 cm önünde vurulur. Yalnız çizim: atılan top ve
        // temas o kadar önde görünür, vuruştan sonra 0,13 sn'de Core'un yoluna girer (BallView). Core'da kaydırmak servis dengesini değiştiriyordu (BotMac).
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
        }
        // Servis klibi kortun içinde biter (iniş ~80 cm önde). Klipten çıkarken gövde orada kalır, sonra yerine adımlarla döner; yoksa 0,12 sn'lik
        // karışımda geri ışınlanırdı.
        static Quaternion R0(float y) { return Quaternion.Euler(0f, y, 0f); }
        // Temas sıçraması: Core servisi 2,7 m'de vurdurur, kliplerin raket kafası 2,64 / 2,50 m'de ve kol zaten uzanmış. Kalan fark kolla değil
        // sıçramayla kapanır (ayaklar klipte zaten havada): 0,05 sn'de kalkar, temas karesinde gerçek farka oturur, inişe kadar söner.
        const float SERVIS_KALK = .2f, SERVIS_DON = .5f; Vector3 kalk; bool servisDon;   // servisDon: inişten sonra çizginin gerisine acele etmeden adımlar
        Vector3 ServisKalk(float klipT) { return girisAd == null || kalk == Vector3.zero ? Vector3.zero : kalk * (girisT < GIRIS ? Duz(0f, 1f, girisT / GIRIS) : 1f - Duz(.05f, .27f, klipT)); }
        void ServisOturt()
        {
            if (!temasBekle || girisT < GIRIS || girisAd == null || !girisAd.StartsWith("serve_", System.StringComparison.Ordinal)) return;
            Vector3 e = Vector3.ClampMagnitude(sonVurusYer - RaketKafa, SERVIS_KALK); if (kalk.y + e.y < 0f) e.y = -kalk.y;   // yere batmaz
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
            Vector3[] p; if (ad == null || !temasYol.TryGetValue(ad, out p)) { yerlesHedef = Vector3.zero; return; }
            yerlesHedef = Vector3.ClampMagnitude(Duzlem(temas - durus - Yon * p[YOL_GERI]), YERLES) * Duz(YERLES_BAS, .08f, kalan);
        }

        // Vuruş anı: temas pozunu seç, hamleyi ve kol erişimini hesapla. basla = klibin şu anki anı (sn), top = temas noktası (dünya, yerel zemin).
        void VurusBasla(string ad, float basla, Vector3 top, Vector3 kok)
        {
            girisT = 0f; girisAd = ad; girisBas = basla; temasT = klip[ad].hitK * POZ_SN; kolEk = Vector3.zero; kolSonra = 0f; kolIki = ad == "bh2_drive";
            Vector3[] p; if (!temasYol.TryGetValue(ad, out p)) return;
            Quaternion R = transform.localRotation; float hamle = ad.EndsWith("stretch", System.StringComparison.Ordinal) || ad.EndsWith("volley", System.StringComparison.Ordinal) || ad == "overhead" ? HAMLE_UZAN : HAMLE, enIyi = 1e9f; Vector3 ham = Vector3.zero, kal = Vector3.zero; int sec = YOL_GERI;
            for (int i = 0; i < p.Length; i++)
            {
                Vector3 e = top - (kok + yerles + R * p[i]), h = Vector3.ClampMagnitude(Duzlem(e), hamle), k = e - h;
                float m = Mathf.Max(0f, k.magnitude - KOL_EK) * 3f + k.magnitude + h.magnitude * .35f + Mathf.Abs(i - YOL_GERI) * .012f;
                if (m < enIyi) { enIyi = m; ham = h; kal = k; sec = i; }
            }
            temasT += (sec - YOL_GERI) * YOL_SN; yerlesHedef = yerles + ham; kalk = ad.StartsWith("serve_", System.StringComparison.Ordinal) ? new Vector3(0f, Mathf.Clamp(kal.y, 0f, SERVIS_KALK), 0f) : Vector3.zero; kolEk = Vector3.ClampMagnitude(kal, KOL_EK);
        }

        // Klip anı: girişte basladığı yerden temasa (ivmelenerek), sonra kendi hızında. klipT = temastan beri maç sn.
        float VurusAni(float klipT, float dtGercek)
        {
            if (girisT < GIRIS) { girisT += dtGercek; float u = Mathf.Clamp01(girisT / GIRIS); return Mathf.Lerp(girisBas, temasT, u * (.55f + .45f * u)); }
            return temasT + Mathf.Max(0f, klipT - GIRIS * .5f);
        }

        // Her kare: yerleşmeyi sür. Yavaş kısım (hazırlık, dönüş) ayak işine yol olarak girer; hamle girişte kısa bir adımdır.
        void YerlesSur(bool vurusta, float klipT, float dt, float dtGercek)
        {
            if (vurusta && girisT < GIRIS + .001f) { Vector3 o = yerles; yerles = Vector3.Lerp(yerles, yerlesHedef, Mathf.Clamp01(dtGercek / Mathf.Max(.001f, GIRIS - girisT + dtGercek))); px += yerles.x - o.x; py -= yerles.z - o.z; return; }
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

        // Temasta kalan farkı kol kapatır: el (iki elli backhandde iki el) kolEk kadar uzanır, raketin yönü değişmez; takipte KOL_IN'de söner.
        void KolErisim(float dtGercek)
        {
            if (kolEk.sqrMagnitude < 1e-6f && !temasBekle) return;
            // Temas karesi: kalan fark örneklenmiş iskeletten yeniden ölçülür (koşarken bacak katmanı leğeni bir miktar değiştirir).
            if (temasBekle && girisT >= GIRIS) kolEk = Vector3.ClampMagnitude(sonVurusYer - RaketKafa, KOL_EK);
            float w = girisT < GIRIS ? Duz(0f, 1f, girisT / GIRIS) : temasBekle ? 1f : 1f - Duz(0f, 1f, (kolSonra += dtGercek) / KOL_IN);
            if (w <= 0f) { kolEk = Vector3.zero; return; }
            KemikBul(); if (ustR == null || onR == null || elR == null) return;
            ElKaydir(ustR, onR, elR, kolEk * w);
            if (kolIki && ustL != null && onL != null && elL != null) ElKaydir(ustL, onL, elL, kolEk * w);
        }
        static void ElKaydir(Transform ust, Transform on, Transform el, Vector3 d)
        {
            Vector3 S = ust.position, E = on.position, H = el.position, h = H + d; Quaternion q = el.rotation;
            float l1 = (E - S).magnitude, l2 = (H - E).magnitude; if (l1 < 1e-4f || l2 < 1e-4f) return;
            Vector3 v = h - S; float L = Mathf.Clamp(v.magnitude, Mathf.Abs(l1 - l2) + .02f, (l1 + l2) * .995f); if (v.sqrMagnitude < 1e-8f) return;
            Vector3 n = v.normalized, kut = Vector3.ProjectOnPlane(E - S, n); if (kut.sqrMagnitude < 1e-8f) return; kut.Normalize();
            float ca = Mathf.Clamp((l1 * l1 + L * L - l2 * l2) / (2f * l1 * L), -1f, 1f);
            KemikYon(ust, on, (n * ca + kut * Mathf.Sqrt(1f - ca * ca)).normalized, 1f);
            KemikYon(on, el, (S + n * L - on.position).normalized, 1f); el.rotation = q;
        }
    }
}
