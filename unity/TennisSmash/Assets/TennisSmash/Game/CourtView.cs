// Tenis kortu görünümü (graybox): zemin, çizgiler, file. Mesh'ler kurulumda bir kez üretilir; karede iş yok.
// Ölçüler Court.cs'ten (ITF Kural 1). Çizgi yerleşimi Court.Out ile aynı kabul (2026-12-08): ölçü çizginin DIŞ kenarına,
// çizgi kortun içinde kalır (yan çizgi x ∈ [0, 0,05], arka çizgi y ∈ [0, 0,10]); orta servis çizgisi MID'in iki yanına
// 2,5 cm. Böylece ekranda çizgiye değen top Core'da da içeridir.
// Çevre (2026-12-08): arka çizgilerin 6,5 m, yanların 4 m gerisine kadar zemin (ITF önerisi 6,40 / 3,66 m); kamera arka
// çizginin gerisinde olduğu için yakın oyuncu ve gölgesi zeminde kalır.
// Sekme izi ve toz (2026-12-10, yasin TestFlight 1: "zemin ve top hissi çok kritik"): zemin türü sekmede görünür olsun.
//  • Toprak: topun kaydığı oval iz (gerçek toprakta hakem izi okur), sayı bitene kadar kalır, sayı bitince IZ_SOL sn'de
//    solar; uzunluğu sekme sonrası yatay hızdan (kayan top uzun iz). Küçük toz bulutu (TOZ_SURE sn: büyür, yükselir, solar).
//  • Sert: hafif açık leke, IZ_SERT sn. Çim: hafif koyu leke (ezilmiş çim), IZ_CIM sn, toz yerine çok soluk tutam.
//  • Havuz: IZ_N iz + TOZ_N toz, kurulumda bir kez; en eskinin yerine yazılır (üst sınır), karede ayırma yok.
//  • Görsel büyütme: top ×3 çizildiği için (BallView.GORSEL_K) iz de gerçek boyunun (~5 × 10–20 cm) ~2 katı; yoksa seçilmez.
using System.Collections.Generic;
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public class CourtView : MonoBehaviour
    {
        public const float ARKA = 6.5f, YAN = 4f, CIZGI = .05f, ARKA_CIZGI = .10f;
        public const int IZ_N = 14, TOZ_N = 8;
        public const float IZ_TOPRAK_MAX = 20f, IZ_SOL = .8f, IZ_SERT = 1.0f, IZ_CIM = 1.6f, TOZ_SURE = .55f;
        string zeminId = "hard";
        Transform[] iz, toz; Material[] izM, tozM; float[] izT, izOmur, izA, tozT, tozBoy; Color izRenk, tozRenk; int izSira, tozSira;

        // Zemin rengi Surface.id'den (2026-12-08): sert = ABD açığı gibi iç mavi, dış yeşil; toprak tek ton; çim iki ton yeşil.
        // Sahne (2026-12-20, yol haritası madde 17): yeni turnuvaların kortu kendi renginde, fizik yine zeminden (Core bilmez).
        //  • İstanbul (toprak): öğle güneşinde daha açık tuğla toprağı; iç ve dış iki ton (kort çizgisi dışı biraz koyu).
        //  • Gece (sert): gece mavisi kort, çevre koyu yeşil-gri; ışık havuzları ve kenar karartması IsikKur'da.
        //  • Salon (sert): petrol mavisi kort, kapalı salonların siyaha yakın çevresi.
        static void Renk(string id, Sahne sahne, out Color ic, out Color dis, out Color arka)
        {
            switch (sahne)
            {
                case Sahne.Istanbul: ic = Kit.Hex("#c25a32"); dis = Kit.Hex("#a64a2b"); arka = Kit.Hex("#8fb8d8"); return;
                case Sahne.Gece: ic = Kit.Hex("#2d5590"); dis = Kit.Hex("#233c40"); arka = Kit.Hex("#05070d"); return;
                case Sahne.Salon: ic = Kit.Hex("#1f6a80"); dis = Kit.Hex("#1b1e24"); arka = Kit.Hex("#0b0c0f"); return;
                // 2026-12-23 özel kupalar: İki Yaka gün batımında koyu kızıl toprak; Projektör kobalt mavi kort, çivit çevre (Gece mat gece mavisi, yeşil-gri çevre).
                case Sahne.IkiYaka: ic = Kit.Hex("#b04a34"); dis = Kit.Hex("#8c3a33"); arka = Kit.Hex("#3b2450"); return;
                case Sahne.Projektor: ic = Kit.Hex("#2a4fc4"); dis = Kit.Hex("#1c2350"); arka = Kit.Hex("#03040a"); return;
                // 2026-12-23 çim turnuva kortu: zemin dokulu (Game/CimKort.cs); ic yalnız sekme izinin rengi için (iki şeridin ortası).
                case Sahne.Cim: ic = Kit.Hex("#5a7c33"); dis = Kit.Hex("#4f7030"); arka = Kit.Hex("#a9cbe2"); return;
            }
            switch (id)
            {
                case "clay": ic = Kit.Hex("#b4502a"); dis = Kit.Hex("#9a4224"); arka = Kit.Hex("#14213D"); break;   // 2026-12-08: açılış görselinin koyu turuncusu; ilk tur (r3) soluk pembeydi
                case "grass": ic = Kit.Hex("#4f8a3c"); dis = Kit.Hex("#457c35"); arka = Kit.Hex("#16241a"); break;
                default: ic = Kit.Hex("#33669e"); dis = Kit.Hex("#3c7a5c"); arka = Kit.Hex("#141c24"); break;
            }
        }

        public static CourtView Build(Transform parent, Surface zemin, out Color arkaplan) { return Build(parent, zemin, Sahne.Zemin, out arkaplan); }
        public static CourtView Build(Transform parent, Surface zemin, Sahne sahne, out Color arkaplan)
        {
            var g = new GameObject("kort"); g.transform.SetParent(parent, false); var cv = g.AddComponent<CourtView>();
            Color ic, dis; Renk(zemin != null ? zemin.id : "hard", sahne, out ic, out dis, out arkaplan);
            var v = new List<Vector3>(); var ix = new List<int>();
            // Görünen zemin oyun alanından (ARKA/YAN) geniş çizilir (2026-12-08, ekran turu r2): kamera uzak tarafın ötesini de
            // görüyor, zemin 6,5 m'de bitince üstte koyu bant ve köşe üçgenleri çıkıyordu. Tribün/arka plan gelene kadar düz zemin.
            if (sahne == Sahne.Cim) CimKort.Zemin(g.transform);
            else
            {
            Kit.Rect(v, ix, -30f, Court.CW + 30f, -60f, Court.L + 12f, 0f);
            Kit.MeshObj("cevre", g.transform, Kit.FromLists("cevre", v, ix), Kit.Lit(dis, .1f), true).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            v.Clear(); ix.Clear();
            Kit.Rect(v, ix, 0, Court.CW, 0, Court.L, .002f);
            Kit.MeshObj("kort_ic", g.transform, Kit.FromLists("kort_ic", v, ix), Kit.Lit(ic, .15f), true).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // Çizgiler tek mesh (tek çizim çağrısı).
            v.Clear(); ix.Clear(); const float h = .004f; float s1 = Court.NET - Court.SERVIS, s2 = Court.NET + Court.SERVIS, m = Court.MID;
            Kit.Rect(v, ix, 0, Court.CW, 0, ARKA_CIZGI, h); Kit.Rect(v, ix, 0, Court.CW, Court.L - ARKA_CIZGI, Court.L, h);
            Kit.Rect(v, ix, 0, CIZGI, 0, Court.L, h); Kit.Rect(v, ix, Court.CW - CIZGI, Court.CW, 0, Court.L, h);
            Kit.Rect(v, ix, 0, Court.CW, s1, s1 + CIZGI, h); Kit.Rect(v, ix, 0, Court.CW, s2 - CIZGI, s2, h);
            Kit.Rect(v, ix, m - CIZGI * .5f, m + CIZGI * .5f, s1, s2, h);
            Kit.Rect(v, ix, m - CIZGI * .5f, m + CIZGI * .5f, ARKA_CIZGI, ARKA_CIZGI + .10f, h);                  // orta işaret (10 cm)
            Kit.Rect(v, ix, m - CIZGI * .5f, m + CIZGI * .5f, Court.L - ARKA_CIZGI - .10f, Court.L - ARKA_CIZGI, h);
            Kit.MeshObj("cizgiler", g.transform, Kit.FromLists("cizgiler", v, ix), sahne == Sahne.Cim ? CimKort.Malzeme(true) : Kit.Unlit(new Color(.95f, .96f, .97f)), sahne == Sahne.Cim).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (sahne == Sahne.Cim) cv.teller = CimKort.Teller.Kur(g.transform);

            cv.FileKur(g.transform);
            cv.zeminId = zemin != null ? zemin.id : "hard"; cv.IzKur(g.transform, ic);
            Cevre.Kur(g.transform, sahne);   // oyun alanı dışı süs (çit, tribün, hakem kulesi); Core bilmez
            IsikKur(g.transform, sahne);
            return cv;
        }

        // Projektör ışığı (2026-12-20, yol haritası madde 17 "gece ışığı"). Gerçek nokta ya da spot ışık eklenmez (telefonda her biri
        // ayrı geçiş ve gölge maliyeti): kortun üstüne dört yumuşak toplamalı ışık havuzu (köşe direklerinin düştüğü yerler, kortun
        // ortasında birleşir) ve çevre zemine kenar karartması (ortası saydam). Sonuç: kort aydınlık, çevre karanlığa iner.
        // Salon: tek geniş, soluk havuz ve hafif karartma (tavan ışıkları düz yayar). Havuzlar çizgilerin ve topun okunurluğunu
        // bozmasın diye soluk tutulur (toplam katkı en çok ~%18); oyuncu ve top zeminden yukarıda olduğu için onları örtmez.
        static void IsikKur(Transform parent, Sahne sahne)
        {
            if (sahne != Sahne.Gece && sahne != Sahne.Salon && sahne != Sahne.Projektor) return;
            var root = new GameObject("projektor").transform; root.SetParent(parent, false);
            var duz = Kit.FlatQuad(); bool gece = sahne != Sahne.Salon;
            var kenar = Kit.MeshObj("kenar_karanlik", root, duz, Kit.Clear(new Color(0f, 0f, 0f, gece ? .78f : .55f), Kit.KenarTex(64, gece ? .38f : .5f)));
            kenar.transform.localPosition = Kit.W(Court.MID, Court.L * .5f, .003f); kenar.transform.localScale = new Vector3(Court.CW + 2f * (YAN + 7f), 1f, Court.L + 2f * (ARKA + 7f));
            var havuz = Kit.Additive(gece ? new Color(.16f, .16f, .14f, 1f) : new Color(.08f, .09f, .1f, 1f), Kit.RadialTex());
            if (gece)
                for (int i = 0; i < 4; i++)
                {
                    float x = i % 2 == 0 ? Court.CW * .2f : Court.CW * .8f, y = i < 2 ? Court.L * .22f : Court.L * .78f;
                    var h = Kit.MeshObj("isik_havuzu", root, duz, havuz); h.transform.localPosition = Kit.W(x, y, .0035f); h.transform.localScale = new Vector3(15f, 1f, 22f);
                }
            else { var h = Kit.MeshObj("isik_havuzu", root, duz, havuz); h.transform.localPosition = Kit.W(Court.MID, Court.L * .5f, .0035f); h.transform.localScale = new Vector3(22f, 1f, 40f); }
        }

        // File (2026-12-17, yasin: "file gerçekçi değil, bunu da gerçekçi doku ve fizikte olmalı"). Eskiden tek parça düz şerit
        // ve 16 px'lik ızgaraydı; çarpmada bütün file bir kalas gibi öne arkaya dönüyordu. Şimdi:
        //  • Ağ ızgara mesh'tir (KOL_ADIM aralıklı sütun × SAT_N satır, ~550 köşe). Üst kenar Court.NetLimit(x) (kayışta 0,914,
        //    tekler çubuğunda ve dışında 1,07); kırık noktaları (direk, çubuk, orta) sütun olarak kesin yerinde. Doku
        //    Kit.FileTex: 4,5 cm göz, ~4 mm ip, düğüm.
        //  • Duruşta hafif sarkma: ağ kayış ile direkler arasında iki küçük göbek yapar (alt kenarda en çok SARKMA); kayış ve
        //    direkler ağı tutar, orada göbek sıfır. Çarpmayı değiştirmez (Core düzlemi düz kabul eder; 3 cm görünüm farkı).
        //  • Çarpma (Darbe): ağa gömülen top cep açar (topun gidiş yönüne, geliş hızıyla derinleşir, en çok CEP_MAX), cep
        //    yanlara yayılarak söner; banda çarpan ya da bandı sıyıran top kabloyu titretir (kayış ile direk arası yarım dalga,
        //    yüksek frekans, hızlı söner). Kayış, direkler ve kablo üstü ağı tutar: cep oralarda sıfıra iner.
        //  • Bant (5 cm beyaz, kablonun iki yanına katlanır) ağın üst satırıyla birlikte oynar. Orta kayış (5 cm) sabit.
        //  • Direk ITF Kural 1/2: çiftler direği 1,07 m, en çok 15 cm çap (burada 9 cm, koyu yeşil, kapaklı, birinde vinç);
        //    tekler çubuğu en çok 7,5 cm (4 cm). Ağın iki ucunda koyu kenar şeridi. Fileye zeminde hafif gölge.
        //  Performans: köşeler yalnız bir darbe sürerken (≤ DARBE_OMUR) her karede yeniden yazılır; duruşta karede iş yok.
        public const float KOL_ADIM = .2f, SARKMA = .03f, CEP_MAX = .32f, DARBE_OMUR = 1.4f;
        public const int SAT_N = 8, DARBE_N = 3;
        Mesh agMesh, bantMesh; Vector3[] agTaban, agDin, bantTaban, bantDin; float[] kolX, kolLim, kolPin; int kolN; bool oynuyor;
        struct Darbe { public float x, z, a, t; public bool kablo; }
        readonly Darbe[] darbe = new Darbe[DARBE_N]; int darbeSira;

        static List<float> Sutunlar()
        {
            float[] kir = { -Court.DIREK, -Court.CUBUK, Court.MID, Court.CW + Court.CUBUK, Court.CW + Court.DIREK };
            var l = new List<float> { kir[0] };
            for (int i = 0; i < kir.Length - 1; i++) { int n = Mathf.CeilToInt((kir[i + 1] - kir[i]) / KOL_ADIM); for (int k = 1; k <= n; k++) l.Add(kir[i] + (kir[i + 1] - kir[i]) * k / n); }
            return l;
        }
        static float Lim(float x) { float lim = Court.NetLimit(x); return lim <= 0 ? Court.NETP : lim; }   // direğin tam üstü: NetLimit sınırda 0 dönebilir
        // Ağın tutulduğu yerler (direk, kayış): 0 tutulu, 1 serbest (30 cm'de açılır).
        static float Pin(float x) { float d = Mathf.Min(Mathf.Min(Mathf.Abs(x + Court.DIREK), Mathf.Abs(x - Court.CW - Court.DIREK)), Mathf.Abs(x - Court.MID)); return Mathf.Clamp01(d / .3f); }
        // Yarım açıklık içindeki yer (0 direkte, 1 kayışta): sarkma ve kablo dalgası bu yarım dalgayla çizilir.
        static float Yarim(float x) { return x < Court.MID ? (x + Court.DIREK) / (Court.MID + Court.DIREK) : (Court.CW + Court.DIREK - x) / (Court.CW + Court.DIREK - Court.MID); }

        void FileKur(Transform parent)
        {
            var root = new GameObject("file").transform; root.SetParent(parent, false);
            var xs = Sutunlar(); kolN = xs.Count; kolX = xs.ToArray(); kolLim = new float[kolN]; kolPin = new float[kolN];
            for (int i = 0; i < kolN; i++) { kolLim[i] = Lim(kolX[i]); kolPin[i] = Pin(kolX[i]); }
            // Ağ: sütun i, satır j (0 zemin, SAT_N kablo altı = üst kenar).
            var v = new List<Vector3>(); var ix = new List<int>(); var uv = new List<Vector2>();
            for (int i = 0; i < kolN; i++) for (int j = 0; j <= SAT_N; j++)
            {
                float zf = (float)j / SAT_N, z = kolLim[i] * zf, gobek = SARKMA * (1f - zf) * (1f - zf) * Mathf.Sin(Mathf.PI * Yarim(kolX[i]));
                v.Add(Kit.W(kolX[i], Court.NET - gobek, z)); uv.Add(new Vector2(kolX[i] / .045f, z / .045f));   // 4,5 cm göz
            }
            int S = SAT_N + 1;
            for (int i = 0; i < kolN - 1; i++) for (int j = 0; j < SAT_N; j++) { int k = i * S + j; ix.Add(k); ix.Add(k + 1); ix.Add(k + S); ix.Add(k + 1); ix.Add(k + S + 1); ix.Add(k + S); }
            agMesh = Kit.FromLists("ag", v, ix, uv); agMesh.MarkDynamic(); agTaban = v.ToArray(); agDin = (Vector3[])agTaban.Clone();
            agMesh.bounds = new Bounds(agMesh.bounds.center, agMesh.bounds.size + new Vector3(0f, .2f, CEP_MAX * 2.5f));
            Kit.MeshObj("ag", root, agMesh, Kit.Clear(new Color(.07f, .075f, .085f, .95f), Kit.FileTex()));
            // Bant: her sütunda iki köşe (kablonun 5 cm altı, kablo üstü), iki yüzlü (Unlit/Color arka yüzü çizmez).
            v.Clear(); ix.Clear();
            for (int i = 0; i < kolN; i++) { v.Add(Kit.W(kolX[i], Court.NET, kolLim[i] - .05f)); v.Add(Kit.W(kolX[i], Court.NET, kolLim[i] + .006f)); }
            for (int i = 0; i < kolN - 1; i++) IkiYuz(ix, i * 2, i * 2 + 1, i * 2 + 2, i * 2 + 3);
            bantMesh = Kit.FromLists("bant", v, ix); bantMesh.MarkDynamic(); bantTaban = v.ToArray(); bantDin = (Vector3[])bantTaban.Clone();
            bantMesh.bounds = new Bounds(bantMesh.bounds.center, bantMesh.bounds.size + new Vector3(0f, .2f, .3f));
            var beyaz = Kit.Unlit(new Color(.96f, .96f, .96f));
            Kit.MeshObj("bant", root, bantMesh, beyaz);
            // Orta kayış ve ağın iki ucundaki koyu kenar şeridi (sabit).
            float m = Court.MID; v.Clear(); ix.Clear();
            v.Add(Kit.W(m - .025f, Court.NET, 0)); v.Add(Kit.W(m - .025f, Court.NET, Court.NETH - .045f)); v.Add(Kit.W(m + .025f, Court.NET, 0)); v.Add(Kit.W(m + .025f, Court.NET, Court.NETH - .045f));
            IkiYuz(ix, 0, 1, 2, 3);
            Kit.MeshObj("kayis", root, Kit.FromLists("kayis", v, ix), beyaz);
            v.Clear(); ix.Clear();
            foreach (float x0 in new[] { -Court.DIREK + .045f, Court.CW + Court.DIREK - .105f })
            { int c = v.Count; v.Add(Kit.W(x0, Court.NET, 0)); v.Add(Kit.W(x0, Court.NET, Court.NETP - .05f)); v.Add(Kit.W(x0 + .06f, Court.NET, 0)); v.Add(Kit.W(x0 + .06f, Court.NET, Court.NETP - .05f)); IkiYuz(ix, c, c + 1, c + 2, c + 3); }
            var kenarRenk = Kit.Unlit(Kit.Hex("#1c2024"));
            Kit.MeshObj("kenar", root, Kit.FromLists("kenar", v, ix), kenarRenk);
            // Direkler (çiftler, 1,07 m; kapak), tekler çubukları, vinç kolu (sağ direkte, yan tarafta küçük kutu).
            var cyl = Kit.Cylinder(14); var yesil = Kit.Lit(Kit.Hex("#1e3b2f"), .45f);
            Direk(root, cyl, yesil, -Court.DIREK, .045f, 0f, Court.NETP); Direk(root, cyl, yesil, Court.CW + Court.DIREK, .045f, 0f, Court.NETP);
            Direk(root, cyl, yesil, -Court.DIREK, .052f, Court.NETP - .01f, .035f); Direk(root, cyl, yesil, Court.CW + Court.DIREK, .052f, Court.NETP - .01f, .035f);
            Direk(root, cyl, beyaz, -Court.CUBUK, .02f, 0f, Court.NETP); Direk(root, cyl, beyaz, Court.CW + Court.CUBUK, .02f, 0f, Court.NETP);
            var kutu = Kit.Cylinder(4); var vinc = Kit.MeshObj("vinc", root, kutu, yesil, true);
            vinc.transform.localPosition = Kit.W(Court.CW + Court.DIREK + .07f, Court.NET, .55f); vinc.transform.localScale = new Vector3(.045f, .1f, .045f);
            vinc.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            // Zeminde file gölgesi (ortam kapanması): file hattı boyunca yumuşak koyu leke.
            var golge = Kit.MeshObj("file_golge", root, Kit.FlatQuad(), Kit.Clear(new Color(0f, 0f, 0f, .22f), Kit.RadialTex()));
            golge.transform.localPosition = Kit.W(m, Court.NET, .004f); golge.transform.localScale = new Vector3(Court.CW + 2f * Court.DIREK + .6f, 1f, .7f);
        }
        static void IkiYuz(List<int> ix, int a, int b, int c, int d) { ix.Add(a); ix.Add(b); ix.Add(c); ix.Add(b); ix.Add(d); ix.Add(c); ix.Add(a); ix.Add(c); ix.Add(b); ix.Add(b); ix.Add(c); ix.Add(d); }
        static void Direk(Transform p, Mesh cyl, Material mt, float x, float r, float z0, float boy)
        {
            var g = Kit.MeshObj("direk", p, cyl, mt, true); g.transform.localPosition = Kit.W(x, Court.NET, z0); g.transform.localScale = new Vector3(r, boy, r);
        }

        // Kort her maçta yeniden kurulur (GameRoot.KortKur); GameObject silinince koddan üretilen Mesh/Material/Texture
        // bellekte kalıyordu (2026-12-12, performans taraması bulgu 1: her maç ~40 mesh + malzeme + doku birikiyordu).
        // Hepsi Kit'te maç başına yeni üretilir, önbellek yok; o yüzden kortun altındaki her şey burada silinir.
        // Yalnız kort değişirken (maç sonu perdesinin arkasında) çalışır, rallide iş yok.
        // Maç sonu çekimi (GameRoot): kamera yaklaşınca çim kortta ayağın çevresinde gerçek teller. Başka kortta iş yok.
        CimKort.Teller teller;
        public void Yakin(bool acik, Vector3 merkez) { if (teller != null) teller.Goster(acik, merkez); }
        void OnDestroy()
        {
            var silinen = new HashSet<Object>();
            foreach (var mf in GetComponentsInChildren<MeshFilter>(true)) Sil(silinen, mf.sharedMesh);
            foreach (var r in GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials) { if (m == null) continue; if (m.HasProperty("_MainTex")) Sil(silinen, m.mainTexture); Sil(silinen, m); }
        }
        static void Sil(HashSet<Object> s, Object o) { if (o != null && s.Add(o)) Destroy(o); }

        void IzKur(Transform parent, Color ic)
        {
            var duz = Kit.FlatQuad(); var radial = Kit.RadialTex();
            switch (zeminId)
            {
                case "clay": izRenk = new Color(ic.r * .62f, ic.g * .55f, ic.b * .5f, .6f); tozRenk = new Color(.86f, .55f, .38f, .55f); break;
                case "grass": izRenk = new Color(ic.r * .7f, ic.g * .75f, ic.b * .6f, .35f); tozRenk = new Color(.55f, .75f, .45f, .18f); break;
                default: izRenk = new Color(1f, 1f, 1f, .18f); tozRenk = new Color(1f, 1f, 1f, 0f); break;
            }
            iz = new Transform[IZ_N]; izM = new Material[IZ_N]; izT = new float[IZ_N]; izOmur = new float[IZ_N]; izA = new float[IZ_N];
            for (int i = 0; i < IZ_N; i++) { izM[i] = Kit.Clear(izRenk, radial); var o = Kit.MeshObj("top_izi", parent, duz, izM[i]); iz[i] = o.transform; o.SetActive(false); }
            toz = new Transform[TOZ_N]; tozM = new Material[TOZ_N]; tozT = new float[TOZ_N]; tozBoy = new float[TOZ_N];
            for (int i = 0; i < TOZ_N; i++) { tozM[i] = Kit.Clear(tozRenk, radial); var o = Kit.MeshObj("toz", parent, duz, tozM[i]); toz[i] = o.transform; o.SetActive(false); }
        }

        // Sekme: (x, y) Core noktası, (vx, vy) sekme sonrası yatay hız, hiz çarpma hızı (m/s). His çağırır (Sekme olayı).
        public void Sekme(float x, float y, float vx, float vy, float hiz)
        {
            float h = Mathf.Sqrt(vx * vx + vy * vy);
            int i = izSira; izSira = (izSira + 1) % IZ_N;
            bool toprak = zeminId == "clay";
            float boy = (toprak ? .22f : .16f) + Mathf.Clamp(h, 0f, 25f) * (toprak ? .012f : .004f), en = toprak ? .13f : .11f;
            iz[i].localPosition = Kit.W(x, y, .006f + i * .0002f);   // aynı yere düşen izler z-savaşı yapmasın
            iz[i].localRotation = h > .1f ? Quaternion.LookRotation(new Vector3(vx, 0f, -vy)) : Quaternion.identity;
            iz[i].localScale = new Vector3(en, 1f, boy);
            izOmur[i] = toprak ? IZ_TOPRAK_MAX : zeminId == "grass" ? IZ_CIM : IZ_SERT; izT[i] = izOmur[i]; izA[i] = izRenk.a * Mathf.Clamp01(.5f + hiz / 30f);
            izM[i].color = new Color(izRenk.r, izRenk.g, izRenk.b, izA[i]); iz[i].gameObject.SetActive(true);
            if (tozRenk.a <= 0f) return;
            int k = tozSira; tozSira = (tozSira + 1) % TOZ_N;
            tozBoy[k] = (toprak ? .5f : .25f) * Mathf.Clamp(.4f + hiz / 25f, .4f, 1.4f) * (His.hareketAzalt ? .6f : 1f); tozT[k] = TOZ_SURE;
            toz[k].localPosition = Kit.W(x, y, .05f); toz[k].localRotation = Quaternion.Euler(-75f, 0f, 0f);   // kameraya (−z, hafif yukarıdan) dönük dik dörtgen
            toz[k].gameObject.SetActive(true);
        }

        // Sayı bitti: toprak izleri IZ_SOL sn'de solar (yeni sayıya temiz kort).
        public void IzleriSoldur() { for (int i = 0; i < IZ_N; i++) if (izT[i] > IZ_SOL) izT[i] = IZ_SOL; }

        void LateUpdate()
        {
            float dt = Saat.Dt;
            for (int i = 0; i < IZ_N; i++)
            {
                if (izT[i] <= 0f) continue;
                izT[i] -= dt; if (izT[i] <= 0f) { iz[i].gameObject.SetActive(false); continue; }
                if (izT[i] < IZ_SOL || izOmur[i] < IZ_SOL * 2f) izM[i].color = new Color(izRenk.r, izRenk.g, izRenk.b, izA[i] * Mathf.Clamp01(izT[i] / Mathf.Min(IZ_SOL, izOmur[i])));
            }
            for (int k = 0; k < TOZ_N; k++)
            {
                if (tozT[k] <= 0f) continue;
                tozT[k] -= dt; if (tozT[k] <= 0f) { toz[k].gameObject.SetActive(false); continue; }
                float u = 1f - tozT[k] / TOZ_SURE, s = tozBoy[k] * (.35f + .65f * (1f - (1f - u) * (1f - u)));
                var p = toz[k].localPosition; p.y = .05f + .25f * u * tozBoy[k]; toz[k].localPosition = p;
                toz[k].localScale = new Vector3(s, 1f, s * .7f); tozM[k].color = new Color(tozRenk.r, tozRenk.g, tozRenk.b, tozRenk.a * (1f - u) * (1f - u));
            }
        }

        // File darbesi (görsel kanal; His çağırır, Match File / Bant olayı). x, z: Core temas noktası; hiz: geliş hızı (m/s);
        // vy: geliş hızının boyuna bileşeni (işareti cebin yönü); kablo: banda çarptı ya da bandı sıyırdı; olcek: Hareketi
        // Azalt'ta çağıran küçültür. Ağa gömülen top cep açar; banda çarpan kabloyu titretir, ağda da küçük bir cep bırakır.
        public void Darbele(float x, float z, float hiz, float vy, bool kablo, float olcek)
        {
            if (agMesh == null) return;
            float yon = vy < 0f ? -1f : 1f;   // top y'yi azaltarak geliyorsa ağı da o yöne iter
            Ekle(x, z, yon * olcek * (kablo ? Mathf.Clamp(hiz * .0025f, .015f, .08f) : Mathf.Clamp(hiz * .011f, .05f, CEP_MAX)), kablo);
            if (kablo && z < Lim(x)) Ekle(x, z, yon * olcek * Mathf.Clamp(hiz * .004f, .02f, .1f), false);   // banda gömülen top altındaki ağı da iter
        }
        void Ekle(float x, float z, float a, bool kablo)
        {
            darbe[darbeSira] = new Darbe { x = x, z = z, a = a, t = 0f, kablo = kablo }; darbeSira = (darbeSira + 1) % DARBE_N; oynuyor = true;
        }
        // Eski çağrı (File olayı konumsuz): kayışın önüne orta bir darbe.
        public void Salla(float guc) { Darbele(Court.MID, .5f, 20f * Mathf.Clamp01(guc), -1f, false, 1f); }

        void Update()
        {
            if (!oynuyor) return;
            float dt = Saat.Dt; bool canli = false;
            for (int k = 0; k < DARBE_N; k++) if (darbe[k].a != 0f) { darbe[k].t += dt; if (darbe[k].t >= DARBE_OMUR) darbe[k].a = 0f; else canli = true; }
            int S = SAT_N + 1;
            for (int i = 0; i < kolN; i++)
            {
                float x = kolX[i], lim = kolLim[i], pin = kolPin[i], yarim = Mathf.Sin(Mathf.PI * Yarim(x)), kablo = 0f;
                for (int k = 0; k < DARBE_N; k++)
                {
                    if (darbe[k].a == 0f || !darbe[k].kablo) continue;
                    var d = darbe[k]; bool ayniYan = (x < Court.MID) == (d.x < Court.MID);   // kayış kabloyu ikiye böler
                    float dx = x - d.x; float yerel = Mathf.Exp(-dx * dx / .5f) * pin;
                    kablo += d.a * (ayniYan ? .6f * yarim + .4f * yerel : .15f * yarim) * Mathf.Exp(-d.t / .28f) * Mathf.Sin(2f * Mathf.PI * 7f * d.t + 1.2f);
                }
                for (int j = 0; j <= SAT_N; j++)
                {
                    float zf = (float)j / SAT_N, z = lim * zf, ust = Mathf.Clamp01((lim - z) / .18f), y = kablo * zf * Mathf.Sqrt(zf);
                    for (int k = 0; k < DARBE_N; k++)
                    {
                        if (darbe[k].a == 0f || darbe[k].kablo) continue;
                        var d = darbe[k]; float t = d.t, sx = .35f + 1.6f * t, sz = .3f + .5f * t, dx = x - d.x, dz = z - d.z;
                        // cep: 50 ms'de en derine iner, sonra ağın yaylanmasıyla söner (3 Hz); yayıldıkça sığlaşır
                        float zarf = t < .05f ? Mathf.Sin(t / .05f * Mathf.PI * .5f) : Mathf.Exp(-(t - .05f) / .3f) * Mathf.Cos(2f * Mathf.PI * 3f * (t - .05f));
                        y += d.a * zarf * Mathf.Sqrt(.35f / sx) * Mathf.Exp(-dx * dx / (sx * sx) - dz * dz / (sz * sz)) * ust * pin;
                    }
                    var b0 = agTaban[i * S + j]; agDin[i * S + j] = new Vector3(b0.x, b0.y, b0.z - y);   // Kit.W: dünya z = NET − y
                }
                float yb = kablo; var t0 = bantTaban[i * 2]; var t1 = bantTaban[i * 2 + 1];
                bantDin[i * 2] = new Vector3(t0.x, t0.y, t0.z - yb); bantDin[i * 2 + 1] = new Vector3(t1.x, t1.y, t1.z - yb);
            }
            if (!canli) { System.Array.Copy(agTaban, agDin, agDin.Length); System.Array.Copy(bantTaban, bantDin, bantDin.Length); oynuyor = false; }
            agMesh.vertices = agDin; bantMesh.vertices = bantDin;
        }
    }
}
