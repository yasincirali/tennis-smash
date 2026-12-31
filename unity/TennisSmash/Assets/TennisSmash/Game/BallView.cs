// Top görünümü: küre, zemin gölgesi, iz, bana gelen topun iniş işareti. Konum her kare Core görünüm konumundan (M.gbx, gby, gbz: Tik arası ara değer, 2026-12-10; ham b.x ağır çekimde titriyordu).
// Karede ayırma yok: iz noktaları sabit dizide halka tampon, LineRenderer'a aynı dizi verilir.
// Vuruş türü okunurluğu (2026-12-10, yasin TestFlight 1: "topspin, slice, drop, smaç ayırt edilebilmeli", "top hissi kritik"):
//  • İz rengi son vuruş olayının türünden (2026-12-17'ye kadar dönüşten; tek renk tablosu His.TUR_RENK): oyuncunun
//    okuyacağı şey "ne vuruldu"dur; sekmeden sonra iz soluklaşır (top ölüyor okuması).
//  • İz uzunluğu ve kalınlığı hızdan: 15 m/s'de 6 nokta, 40 m/s'de IZ_HIZ_N (0,27 sn). Smaç ve sert vuruş uzun, drop kısa.
//    Topspin, slice, lob ve falsoda iz KAVIS_IZ_N (~0,6 sn): yay okunsun (2026-12-17).
//  • Sekmede ezilme/gerilme (squash & stretch): EZIL_SURE boyunca dikeyde ezilir, yatayda yayılır; uçuşta hızla orantılı
//    hafif uzama (hız yönünde). Yalnız ölçek ve dönüş: maliyeti bir Quaternion.
//  • Hareketi Azalt açıkken ezilme ve uzama kapalı (His.hareketAzalt); iz rengi kalır (anlam taşır, hareket değil).
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public class BallView : MonoBehaviour
    {
        // Görsel büyütme (2026-12-08): gerçek top (Ball.R = 3,35 cm) portre ekranda uzak yarıda 2–3 px kalıyor, okunmuyor.
        // ×1,8 yakın yarıda hâlâ top boyunda görünür, uzakta seçilir. Fizik (Core) gerçek yarıçapla kalır.
        public const float GORSEL_K = 3f;   // 1,8 ilk ekran turunda (r2) telefonda ~4 px kaldı, top seçilmiyordu
        public const float YAKIN_K = 1.2f;   // 2026-12-22 maç sonu çekimi: ×3 top oyuncunun yanında kavun boyunda duruyordu (hesap: 20 cm)
        const int IZ_HIZ_N = 16;   // hızdan iz: en uzun ~0,27 sn (60 fps); 2026-12-08'de sabit 10'du
        // Kavisli iz (2026-12-17, yasin "İkisi de": "kavisi görünür yap"): oyun kamerası topun gittiği yöne baktığı için 23 m'lik
        // yol ekranda ~290 pt, topspin kavisi ise yalnız 5–16 pt bombe yapıyordu (Kadraj.Geniş ölçümü); 0,1–0,27 sn'lik iz yayın
        // ancak küçük bir parçasını taşıyordu. Topspin, slice, lob ve falsolu vuruşta iz KAVIS_IZ_N noktaya (~0,6 sn, yolun yarısı)
        // uzar ve biraz parlar: yay iz üstünde okunur. Düz vuruş (sert, drop, vole, smaç) eski hız kuralında kalır. Yalnız görünüm.
        const int KAVIS_IZ_N = 36, IZ_N = KAVIS_IZ_N;
        const float GOLGE_ALFA = .62f, GOLGE_BUYU = .15f;
        const float KAVIS_IZ_ALFA = .5f;
        const int IZ_MIN = 6;
        // Servis topu raket değene kadar SporcuView'dedir (ElTop, SporcuView.AtisTop); temas noktası Core'unkinden önde olduğu için aradaki fark top
        // raketten çıktıktan sonra SERVIS_AK sn'de söner ((1 − u)²: top en hızlı hâliyle çıkar). İki tarafta aynı.
        // Rallide çok erken ya da geç vurulan topta raket yetişemezse kalan yolu top gelir (SporcuView.TemasEk); aynı fark orada RALLI_AK sn'de söner.
        const float SERVIS_AK = .3f, RALLI_AK = .2f; float farkT = 9f, farkAk = SERVIS_AK; Vector3 fark, sonEl; SporcuView benSv;
        // Benim vuruşumun temas anı (2026-12-28, Core/VurusHis.cs): top raket girene (Match.GirisSure) ve donma bitene kadar temas noktasında, raketin
        // üstünde ezilir; bırakıldığı kareden tam hızla çıkar, Core yolundaki yerine VurusHis.Ak sn'de yetişir. Çıkış izi sınıfı söyler: zayıfta
        // ince ve soluk, temizde türün rengi, mükemmelde altın, kalın ve parlak. İz topla birlikte gider, oyuncuyu örtmez.
        bool temasta, birakti; float gecen, geri, sonra; Vector3 tutYer, tutYon = Vector3.forward; int sinif = 1; GameEvent temasEv;
        const float UZA_SURE = .12f; static readonly float[] SINIF_EZ = { .22f, .38f, .52f }, SINIF_UZA = { .1f, .3f, .7f }, SINIF_IZ_ALFA = { .22f, .5f, .85f }, SINIF_IZ_EN = { .65f, 1f, 1.4f };
        float izEn = 1f;
        // Temas anı bu karede çiziliyor mu (ekran turu ölçer).
        public bool Temasta { get { return Temasta1 && sonra <= 0f; } }
        bool Temasta1 { get { return temasta && gecen >= giris - 1e-4f; } } float giris = VurusHis.GIRIS;
        public const float EZIL_SURE = .07f, EZIL_K = .38f, UZAMA_K = .25f;   // sekme ezilmesi (dikeyde %38), uçuşta 40 m/s'de %25 uzama
        // Tek renk dili (2026-12-17, yasin seçimi "Sadeleştir ve güçlü darbe"): iz rengi artık dönüşten değil vuruş türünden,
        // parmak izi ve darbe halkasıyla aynı tablo (His.TUR_RENK). Önce aynı vuruş üç yerde üç renkti (sert izde beyaz-yeşil,
        // parmakta kırmızı, halkada beyaz); oyuncu türü renkten okuyamıyordu. Servis: krem (tablonun Servis satırı).
        static readonly Color IZ_DUZ = new Color(.9f, 1f, .7f);

        // Zamanlama halkası (2026-12-10, yasin: "tam ne zaman vurmalıyım oyuncu bunu anlayabilmeli"): bana gelen topun çevresinde
        // kameraya dönük halka, ideal temasa ZH_SURE maç sn kala ZH_BAS çapında belirir ve temas anında topun hemen dışına
        // (ZH_SON) kapanır: "halka topa kapanınca bırak". Kaynak Core'un kendi ideal temas anı (BenKalan), yani Mükemmel
        // ölçüsüyle aynı saat. Göz zaten topta olduğu için işaret yerde değil topun üstünde. Mükemmel penceresinde halka top
        // sarısına döner ve kalınlaşır (renk + biçim: yalnız renkle anlam yok); temas geçtiyse söner. Ağır çekim maç saatini
        // yavaşlattığı için kapanış son anda kendiliğinden yavaşlar. Hareketi Azalt'ta da kalır (süs değil, bilgi).
        // Karede ayırma yok: iki hazır malzeme, renk MaterialPropertyBlock'suz tek Color ataması (kendi malzemesi).
        // Boy dünya metresinde (ekran turu r16: top çapına bağlı ilk sürüm telefonda 14 px'lik 1 px çizgiydi, görünmüyordu):
        // 2,4 m'den 0,55 m'ye kapanır; 0,55 m'lik sabit ince "hedef" halkası kapanışın nereye varacağını baştan gösterir.
        public const float ZH_SURE = .55f, ZH_BAS = 2.4f, ZH_SON = .55f, ZH_GEC = .15f;
        static readonly Color ZH_UZAK = new Color(.96f, .945f, .906f, .7f), ZH_TAM = new Color(.843f, .949f, .235f, 1f);
        public Camera cam;
        Transform zh, zhHedef; Renderer zhR, zhHedefR; Material zhInce, zhKalin;
        Transform top, golge, isaret; LineRenderer iz; Renderer isaretR;
        readonly Vector3[] izNokta = new Vector3[IZ_N]; int izDolu; Vector3 sonPos; bool vardi;
        Color izRenk = IZ_DUZ; float izAlfa = .35f, ezilT; float cap; bool izKavis;

        public static BallView Build(Transform parent)
        {
            var g = new GameObject("top"); g.transform.SetParent(parent, false); var bv = g.AddComponent<BallView>();
            float cap = Ball.R * 2f * GORSEL_K; bv.cap = cap;
            bv.top = Kit.MeshObj("kure", g.transform, Kit.Sphere(14, 10), Kit.Lit(Kit.Hex("#d9f03a"), .35f), true).transform;
            bv.top.localScale = Vector3.one * cap;
            var duz = Kit.FlatQuad();
            bv.golge = Kit.MeshObj("golge", g.transform, duz, Kit.Clear(new Color(0, 0, 0, GOLGE_ALFA), Kit.RadialTex())).transform;
            bv.golge.localScale = Vector3.one * cap * 1.6f;
            var isaretGo = Kit.MeshObj("inis", g.transform, duz, Kit.Clear(new Color(1f, .95f, .55f, .85f), Kit.RingTex(64, .14f)));
            bv.isaret = isaretGo.transform; bv.isaret.localScale = Vector3.one * .55f; bv.isaretR = isaretGo.GetComponent<Renderer>(); bv.isaretR.enabled = false;
            bv.zhInce = Kit.Clear(ZH_UZAK, Kit.RingTex(96, .12f)); bv.zhKalin = Kit.Clear(ZH_TAM, Kit.RingTex(96, .28f));
            var zhH = Kit.MeshObj("zaman_hedef", g.transform, duz, Kit.Clear(new Color(ZH_UZAK.r, ZH_UZAK.g, ZH_UZAK.b, .45f), Kit.RingTex(96, .1f))); bv.zhHedef = zhH.transform; bv.zhHedefR = zhH.GetComponent<Renderer>(); bv.zhHedefR.enabled = false;
            var zhGo = Kit.MeshObj("zaman_halkasi", g.transform, duz, bv.zhInce); bv.zh = zhGo.transform; bv.zhR = zhGo.GetComponent<Renderer>(); bv.zhR.enabled = false;
            var ig = new GameObject("iz"); ig.transform.SetParent(g.transform, false); bv.iz = ig.AddComponent<LineRenderer>();
            bv.iz.useWorldSpace = true; bv.iz.positionCount = 0; bv.iz.widthMultiplier = cap * .8f;
            bv.iz.widthCurve = new AnimationCurve(new Keyframe(0, 1), new Keyframe(1, 0));   // dizi yeni→eski: baş kalın, kuyruk sivri
            bv.iz.sharedMaterial = Kit.Additive(Color.white);   // renk köşe renginden (startColor/endColor): türe göre, malzeme tek
            bv.iz.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; bv.iz.receiveShadows = false;
            return bv;
        }

        // Servis rutini (2026-12-19, Core/Match.cs SEKTIR_SURE, SporcuView.Rutin): servisçinin elindeki, sektirdiği ya da atışın
        // başında elden çıkan top sporcunun sol avucunda çizilir (eskiden Core'un servis noktası: sağ kalçanın yanında, havada).
        // Elde top EL_OLCEK ile küçülür (görsel büyütme ×3 elde kafa boyunda görünüyordu), atışta tam boya döner. Ele geçişte
        // (tutulan atış, kesme) ELE_GECIS sn yumuşak geçiş. İlk servis hatasının arasında cepten çıkan ikinci top ayrı küre (cep).
        public const float ELE_GECIS = .15f;
        Transform cep; float eleT = 1f; bool eldeydi;
        public void ElTop(Match M, PlayerView ben, PlayerView rakip, float dt)
        {
            if (cep == null) { cep = Kit.MeshObj("cep_topu", transform, Kit.Sphere(14, 10), top.GetComponent<Renderer>().sharedMaterial, true).transform; cep.gameObject.SetActive(false); }
            benSv = ben != null ? ben.Sporcu : null; var pv = M.Servisci == 0 ? ben : rakip; var sv = pv != null ? pv.Sporcu : null;
            RakipTut(M, rakip != null ? rakip.Sporcu : null, dt);
            bool cepVar = sv != null && sv.CepVar; if (cep.gameObject.activeSelf != cepVar) cep.gameObject.SetActive(cepVar);
            if (cepVar) { cep.position = sv.CepPos; cep.localScale = Vector3.one * cap * SporcuView.EL_OLCEK; }
            bool elde = sv != null && sv.TopMod == 1;
            if (!elde)
            {   // servis vuruldu: raketten çıkan top bulunduğu yerden Core yoluna yetişir (Sync ile aynı kural)
                // Benimki Sync'te: tutuş bitene kadar rakette, sonra yola. Rakibinki burada başlar (o tutulmaz).
                if (eldeydi && M.faz == Faz.Ralli && M.sonVuran == 1) { fark = sonEl - vurusYer; farkT = dt; farkAk = SERVIS_AK; top.localPosition = izNokta[0] = Kit.W(M.gbx, M.gby, M.gbz) + fark * FarkSon(); }
                eldeydi = false; return;
            }
            if (!eldeydi) { eleT = 0f; eldeydi = true; }
            Vector3 hedef = sv.TopPos; sonEl = transform.InverseTransformPoint(hedef); if (M.faz == Faz.Ralli) { if (temasta) { tutYer = sonEl; if (birakti) fark = tutYer - vurusYer; } izDolu = 0; iz.positionCount = 0; }
            if (eleT < ELE_GECIS) { eleT += dt; hedef = Vector3.Lerp(top.position, hedef, Mathf.Clamp01(eleT / ELE_GECIS)); }
            float olcek = M.atisT >= 0f ? Mathf.Lerp(SporcuView.EL_OLCEK, 1f, Mathf.Clamp01((M.atisT - SporcuView.ATIS_BIRAK) / SporcuView.ATIS_KARIS)) : M.faz == Faz.Ralli ? 1f : SporcuView.EL_OLCEK;
            top.position = hedef; top.localRotation = Quaternion.identity; top.localScale = Vector3.one * cap * olcek;
            float yer = transform.TransformPoint(Vector3.zero).y, yuks = Mathf.Max(0f, hedef.y - yer), k = 1f + yuks * GOLGE_BUYU;
            golge.position = new Vector3(hedef.x, yer + .006f, hedef.z); golge.localScale = new Vector3(k, 1, k) * cap * 1.6f;
            if (zhR.enabled) { zh.position = hedef; zhHedef.position = hedef; }
        }

        // Rakibin vuruşu (2026-12-29): Core topu vuruş anında yola çıkarır, rakibin raketi temasa 1-3 kare sonra girer; top raketten 30-75 cm uzaktayken yön
        // değiştiriyordu. Benimkindeki gibi top raket değene kadar temas noktasında durur, sonra RALLI_AK sn'de Core yoluna yetişir. Yalnız çizim.
        bool rakipTuttu;
        void RakipTut(Match M, SporcuView rs, float dt)
        {
            bool tut = rs != null && rs.TopTut && M.faz == Faz.Ralli && M.sonVuran == 1 && M.topCanli; if (!tut && !rakipTuttu) return;
            Vector3 c = Kit.W(M.gbx, M.gby, M.gbz), p = vurusYer;
            if (!tut) { rakipTuttu = false; if (M.faz != Faz.Ralli || M.sonVuran != 1) return; fark = vurusYer - c; farkT = dt; farkAk = RALLI_AK; p = c + fark * FarkSon(); izNokta[0] = p; }
            else { rakipTuttu = true; izDolu = 0; iz.positionCount = 0; }
            top.localPosition = sonPos = p; golge.localPosition = new Vector3(p.x, .006f, p.z);
        }

        Vector3 vurusYer; float FarkSon() { float u = Mathf.Clamp01(farkT / farkAk); return (1f - u) * (1f - u); }
        public Vector3 TemasYer { get { return tutYer; } }   // topun raketle buluştuğu yer (yerel; serviste Core noktası değil, görünen top)
        // Topun raketten çıkış yönü, dünya ekseninde (Core (vx, vy, vz) → (vx, vz, −vy)); dikey bileşen kalkış açısından.
        public static Vector3 CikisYon(GameEvent e)
        {
            float yat = Mathf.Sqrt(e.vx * e.vx + e.vy * e.vy); var y = new Vector3(e.vx, yat * Mathf.Tan(Mathf.Clamp(e.aci, -60f, 60f) * Mathf.Deg2Rad), -e.vy);
            return y.sqrMagnitude < 1e-4f ? Vector3.forward : y.normalized;
        }
        // Vuruşta iz: renk türden (His.TUR_RENK), mükemmel altın, süper turuncu; en ve parlaklık temas sınıfından (yalnız benim vuruşum).
        void IzKur(GameEvent e)
        {
            int t = e.tip == Ev.Servis ? (int)Vurus.Servis : (int)e.vurus; bool ben = e.taraf == 0, muk = ben && e.mukemmel;
            izRenk = e.super ? His.SUPER_HALKA : muk ? His.MUK_HALKA : t >= 0 && t < His.TUR_RENK.Length ? His.TUR_RENK[t] : IZ_DUZ;
            izKavis = e.tip == Ev.Vurus && (e.vurus == Vurus.Topspin || e.vurus == Vurus.Slice || e.vurus == Vurus.Lob || e.falso != 0f);
            int s = ben ? (int)VurusHis.Sinif(e) : 1; if (ben && (e.super || e.vurus == Vurus.Smac && s == 1)) s = 2;
            izAlfa = ben ? SINIF_IZ_ALFA[s] : izKavis ? KAVIS_IZ_ALFA : .4f; izEn = ben ? SINIF_IZ_EN[s] : 1f;
        }

        public void Sync(Match M, float dt)
        {
            var b = M.b; var p = Kit.W(M.gbx, M.gby, M.gbz);
            cap = Ball.R * 2f * (SonCekim.Plan(M) != SonPlan.Genel ? YAKIN_K : GORSEL_K);   // maç sonu yakın planında top gerçek boyuna yakın
            // Raket topa değsin (2026-12-23, SporcuView.Temas.cs): Core topu dokunuş anında yola çıkarır, raket temasa GIRIS sn'de girer. Top o
            // sürede raketin buluştuğu noktada görünür, sonra gerçek yoluna yetişir. Yalnız çizim: saat, yol ve sekme değişmez.
            for (int i = 0; i < M.evN; i++)
            {
                var e = M.ev[i];
                if ((e.tip == Ev.Vurus || e.tip == Ev.Servis) && e.taraf == 0)
                {
                    temasta = true; birakti = false; gecen = sonra = 0f; temasEv = e; sinif = (int)VurusHis.Sinif(e);
                    tutYer = Kit.W(e.x, e.y, e.z); tutYon = CikisYon(e);
                }
                if (e.tip == Ev.Servis || e.tip == Ev.Vurus) { farkT = 9f; fark = Vector3.zero; vurusYer = Kit.W(e.x, e.y, e.z); }
            }
            if (temasta && M.sonVuran != 0) temasta = false;
            if (temasta && !birakti)
            {
                if (gecen > 0f && temasEv.tip == Ev.Vurus && benSv != null) tutYer = vurusYer + benSv.TemasEk * Mathf.Min(1f, (gecen + dt) / Mathf.Max(.001f, M.GirisSure));   // vuruş karesinde henüz bilinmez
                gecen += dt; giris = M.GirisSure; p = tutYer;
                if (gecen >= M.GirisSure - 1e-4f && M.Donma <= 0f) { birakti = true; fark = tutYer - vurusYer; farkT = 0f; farkAk = temasEv.tip == Ev.Servis ? SERVIS_AK : RALLI_AK; geri = M.VurusGecen; sonra = 0f; izDolu = 0; IzKur(temasEv); }
            }
            else if (temasta) { sonra += dt; float ak = VurusHis.Ak((TemasSinif)sinif, geri); p = Vector3.Lerp(vurusYer, p, VurusHis.TopPay(M.VurusGecen, geri, sonra, ak)); if (sonra >= Mathf.Max(UZA_SURE, ak)) temasta = false; }
            if ((!temasta || sonra > 0f) && farkT < farkAk) { farkT += dt; p += fark * FarkSon(); }
            top.localPosition = p;
            // Olaylar: vuruşta iz rengi türün dönüşünden; sekmede ezilme başlar ve iz söner (olay tamponu bu karede geçerli).
            for (int i = 0; i < M.evN; i++)
            {
                var e = M.ev[i];
                if (e.tip == Ev.Vurus || e.tip == Ev.Servis) { if (e.taraf != 0) IzKur(e); }   // benimki top raketten çıkınca (yukarıda)
                else if (e.tip == Ev.Sekme) { ezilT = His.hareketAzalt ? 0f : EZIL_SURE; izAlfa *= .55f; }
            }
            // Gölge: top yükseldikçe büyür ve solar (yükseklik okuması; graybox'ta tek ışık gölgesi de var).
            // Gölge (2026-12-17, "kavisi görünür yap"): koyu (.45 → GOLGE_ALFA) ve yükseldikçe daha az büyür (.25 → GOLGE_BUYU): top ile
            // gölgesi arasındaki açıklık topspinin yükselip düşüşünü ve slice'ın alçak süzülüşünü gösterir; büyük soluk gölge kayboluyordu.
            float yuks = Mathf.Max(0f, p.y), k = 1f + yuks * GOLGE_BUYU;
            golge.localPosition = new Vector3(p.x, .006f, p.z); golge.localScale = new Vector3(k, 1, k) * cap * 1.6f;

            // Ezilme / uzama. Dünya ekseni Kit.W ile: Core (vx, vy, vz) → (vx, vz, −vy).
            float hiz = b.Speed;
            if (Temasta1 && !His.hareketAzalt)
            {   // rakette ezilir (çıkış yönünde basık), çıkarken uzar
                float ez = sonra > 0f ? 0f : SINIF_EZ[sinif], uz = sonra > 0f ? SINIF_UZA[sinif] * (1f - Mathf.Clamp01(sonra / UZA_SURE)) + UZAMA_K * Mathf.Clamp01((hiz - 8f) / 32f) : 0f;
                top.localRotation = Quaternion.LookRotation(tutYon); top.localScale = new Vector3(1f + ez * .35f - uz * .3f, 1f + ez * .35f - uz * .3f, 1f - ez + uz) * cap;
            }
            else if (ezilT > 0f)
            {
                ezilT -= dt; float u = Mathf.Clamp01(ezilT / EZIL_SURE), s = EZIL_K * u * u;   // hızlı ezil, yumuşak geri dön
                top.localRotation = Quaternion.identity; top.localScale = new Vector3(1f + s * .6f, 1f - s, 1f + s * .6f) * cap;
            }
            else if (!His.hareketAzalt && hiz > 8f && M.topCanli)
            {
                var v = new Vector3(b.vx, b.vz, -b.vy); float uz = UZAMA_K * Mathf.Clamp01((hiz - 8f) / 32f);
                top.localRotation = Quaternion.LookRotation(v / hiz); top.localScale = new Vector3(1f - uz * .3f, 1f - uz * .3f, 1f + uz) * cap;
            }
            else { top.localRotation = Quaternion.identity; top.localScale = Vector3.one * cap; }

            // İz yalnız top uçarken; servis bekleyişinde ve sayı arasında toplanır. Uzunluk ve kalınlık hızdan.
            bool ucuyor = M.topCanli && M.faz == Faz.Ralli;
            if (!ucuyor || !vardi || (p - sonPos).sqrMagnitude > 4f) izDolu = 0;
            if (ucuyor && M.Donma > 0f) { }   // donma (hit-stop): iz olduğu gibi kalır, yoksa top durduğu için noktaya büzülürdü
            else if (ucuyor)
            {
                int hedefN = izKavis ? KAVIS_IZ_N : IZ_MIN + (int)((IZ_HIZ_N - IZ_MIN) * Mathf.Clamp01((hiz - 15f) / 25f));
                if (izDolu < hedefN) izDolu++; else if (izDolu > hedefN) izDolu--;   // kısalma da yumuşak (karede bir nokta)
                for (int i = izDolu - 1; i > 0; i--) izNokta[i] = izNokta[i - 1];
                izNokta[0] = p;
                iz.positionCount = izDolu; iz.SetPositions(izNokta);
                var c = izRenk; c.a = izAlfa; iz.startColor = c; c.a = 0f; iz.endColor = c;
                iz.widthMultiplier = cap * (.6f + .5f * Mathf.Clamp01(hiz / 40f)) * izEn;
            }
            else iz.positionCount = 0;
            vardi = ucuyor; sonPos = p;

            // Zamanlama halkası: top bana geliyor, ben henüz vurmadım, temasa ZH_SURE'den az kaldı.
            // Servis atışı (2026-12-12): aynı halka atılan topun tepe anına kapanır (Core AtisKalan), pencere SERVIS_MUK.
            float atis = M.AtisKalan; bool atista = !float.IsNaN(atis);
            float kalan = atista ? atis : M.BenKalan;
            bool zhGoster = atista ? atis > -ZH_GEC : M.faz == Faz.Ralli && M.topCanli && M.sonVuran == 1 && !float.IsNaN(kalan) && kalan < ZH_SURE && kalan > -ZH_GEC;
            zhR.enabled = zhGoster; zhHedefR.enabled = zhGoster;
            if (zhGoster)
            {
                bool tam = Mathf.Abs(kalan) <= (atista ? Match.SERVIS_MUK[(int)M.o.kip] : Match.MUKEMMEL_PENCERE[(int)M.o.kip]);
                float u = Mathf.Clamp01(kalan / ZH_SURE), boy = Mathf.Lerp(ZH_SON, ZH_BAS, u);
                zhR.sharedMaterial = tam ? zhKalin : zhInce;
                if (!tam) { var c = ZH_UZAK; c.a = kalan < 0f ? ZH_UZAK.a * Mathf.Clamp01(1f + kalan / ZH_GEC) : ZH_UZAK.a * Mathf.Clamp01((1f - u) * 4f); zhInce.color = c; }
                zh.localPosition = p; zh.localScale = new Vector3(boy, 1, boy);
                zhHedef.localPosition = p; zhHedef.localScale = new Vector3(ZH_SON, 1, ZH_SON); zhHedefR.enabled = !tam;
                if (cam != null) { zh.localRotation = Quaternion.LookRotation(cam.transform.forward, cam.transform.up) * Quaternion.Euler(-90, 0, 0); zhHedef.localRotation = zh.localRotation; }
            }

            // İniş işareti: top bana geliyor ve tahmin geçerli (Core gelen.ix, iy = ilk sekme).
            // Zamanlama halkası görünürken iniş işareti söner (2026-12-17, sadeleştirme): top artık sekmiş ya da sekmek üzere,
            // göz topta; temas anında topta yalnız bir işaret kalır.
            bool goster = M.faz == Faz.Ralli && M.gelenTaraf == 0 && M.gelen.gecerli && !zhGoster;
            isaretR.enabled = goster;
            if (goster) { isaret.localPosition = Kit.W(M.gelen.ix, M.gelen.iy, .008f); float n = 1f + .08f * Mathf.Sin(Saat.T * 9f); isaret.localScale = new Vector3(.55f * n, 1, .55f * n); }
        }
    }
}
