// Rig'li sporcu görünümü (2026-12-08, yasin: "neden kutularla geliştirdik, free modellerden bir oyuncu modeli bulalım" → adaylardan
// "A ile ilerleyelim"). Model A · Atlet: Mesh2Motion mankeni (CC0) + UE adlı iskelet, Birdie'nin karakter hattından FBX
// (Resources/karakter/atlet.fbx, klip aralıkları atlet_clips.json; üretim tool/karakter/README.md).
// KLİPLER TENİSE ÖZGÜ (2026-12-09, yasin: "animasyonlar o sporun doğasına uygun olmalı"): FBX artık tool/karakter/tenis_pozlar.py
// kliplerini taşır ve adlar Core/Match.cs'in yazdığı adlardır (fh_open, fh_topspin, bh2_drive iki elli, bh1_slice, fh/bh_volley,
// overhead, serve_flat, serve_setup, ready_return…). Servis iki yarı için ayrı çizilir (…_av: soldan, ServisKlip). Henüz çizilmemiş ad (karşılama bloğu) Yedek() ile en yakın klibe düşer.
// Zamanlama Core'dan (prosedürel yay ile aynı sözleşme, PlayerView notu): temas klibin hitK karesidir; hazırlıkta klip zamanı
// = temas − prepT (geri çekiş pozunda bekler), temastan sonra temas + klipT. Böylece raket topa tam temas karesinde değer.
// Legacy Animation elle örneklenir (Sample): ağır çekimde Core saati yavaşlayınca klip de yavaşlar, Time.timeScale'e dokunulmaz.
// Klip değişiminde 0,12 sn karışım (iki durum ağırlıkla): poz sıçramaz. Karede ayırma yok (durumlar kurulumda önbelleğe alınır).
// Ölçü ve yön çalışma anında iskeletten çıkarılır (boy = baş–ayak, ileri = topuk→parmak): FBX birimi/ekseni ne gelirse gelsin
// sporcu 1,85 m ve fileye dönük durur. Raket HEP sağ elde: badminton raketi gizlenir, ekseninden tenis raketi kurulur.
// AYAK ZEMİNDE (2026-12-10, yasin TestFlight 1: "Hareketler zemine göre değil, kayıyor zeminde"; "zemin ve top hissi çok kritik").
// Kaymanın üç nedeni vardı: (1) ayak işi evresi hızdan tahminle ilerliyordu (faz += dt · sur/2,6, 0,7–2,2 kırpık); klibin bir
// döngüde taşıdığı yol (1,2 m yan kayma, 2,67 m koşu) hiç bilinmiyordu: 5 m/s'de ayak yerde ~3 m/s kayıyordu. (2) Tek yön klibi
// seçiliyordu: çapraz gidişte dik bileşen olduğu gibi kayıyordu. (3) Vuruş hazırlığında ve bitirişte gövde Core'la koşmaya devam
// ederken TÜM beden vuruş klibindeydi (bacaklar yerinde): koşu hızıyla kayma.
// Şimdi: evre = bu karede KAT EDİLEN YOL (Core konum farkı, hız alanı değil) / ölçülmüş adım boyu (atlet_clips.json "adim",
// tool/karakter/tenis.py ölçer; adim / boy × 1,85 m). Yön klipleri karışım ağacıyla: yan grup (yana kayma → hızlıda çapraz
// koşu) ve ileri grup (kısa adım → koşu; geride geri adım) ağırlıkları, basan ayağın döngü yolu tam gidiş vektörüne eşit olacak
// şekilde (w_i ∝ |v_eksen| / adim_i): doğrusal karışımda ayak yerde durur. Dururken hazır duruşa hız ağırlığıyla (m) geçilir,
// evre 1/m ile telafi edilir (yarım ağırlıklı bacak yarım yol taşır). Vuruşta bacaklar ayrı katmandır: pelvis + iki bacak ayak
// işinden m ağırlığıyla, gövde ve kollar vuruş klibinden (koşarak geri çekiş, toparlanma adımında bitiriş, gerçek tenisteki gibi).
// Hepsi kurulumda önbelleğe alınır; karede ayırma, LINQ, dizgi yok.
using System.Collections.Generic;
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    // Giyilen görünüm (2026-12-22): Kayit'taki parçaların çözülmüş renkleri ve desenleri (GameRoot.Giydir kurar).
    public struct Gorunus
    {
        public Color forma, forma2, forma3, sort, sort2, sort3, ayakkabi, cerceve, bogaz, kordaj, bant;
        public Desen formaDesen, sortDesen; public bool formaParlak, sortParlak, raketParlak;
        public Aksesuar bas, goz, bilek, kulak;   // 2026-12-26 (SporcuView.Aksesuar.cs)
        public string formaSkin, sortSkin, raketSkin, ayakkabiSkin, bantSkin;   // 2026-12-26: baskı anahtarı (Core/Skin.cs), null = düz renk ya da desen
    }

    public partial class SporcuView : MonoBehaviour
    {
        [System.Serializable] class Klip { public string name; public int first, last; public bool loop; public int poses, hitK, hold; public float adim; }
        [System.Serializable] class Meta { public int fps; public float scale; public float boy, boyDik; public Klip[] clips; }

        const float POZ_SN = .1f, KARISIM = .12f, GERI_BASLA = .75f, BITIR = .55f, BITIR_KOSU = .30f, SPLIT_HIZ = 1.2f;
        // Ayak işi eşikleri (2026-12-10, m/s, Core hızı 5,2 m/s'ye kadar). Yan: 2,4–3,4 arasında yana kayma (döngü 1,2 m) → çapraz
        // koşu (1,88 m): 3,4 m/s'de kayma 2,8 döngü/sn, 5,2'de çapraz 2,8 döngü/sn. İleri: 1,8–3,0 arasında kısa adım (1,65 m) →
        // koşu (2,67 m). M0–M1: ayak işi ağırlığı (m) 0 → 1; altında hazır duruş. TUR_MAX: Birdie'nin ölçtüğü üst sınır (3,6 döngü/sn,
        // üstü pırpır); yalnız hızlı geri adımda (> 4,3 m/s) ve küçük m'de devreye girer. ISINLA: servis dizilişi ışınlarsa adım sayılmaz.
        const float KROS0 = 2.4f, KROS1 = 3.4f, ADIM0 = 1.8f, ADIM1 = 3.0f, M0 = .3f, M1 = 1.6f, M_TABAN = .2f, TUR_MAX = 3.6f, ISINLA = 12f;
        const int SR = 0, SL = 1, KR = 2, KL = 3, AF = 4, KF = 5, GR = 6, NL = 7;
        static readonly string[] LOKO = { "shuffle_r", "shuffle_l", "kros_r", "kros_l", "step_fwd", "sprint_fwd", "backpedal" };
        // Yedek adım boyları (m, 1,85 m sporcu): json'da adim yoksa (eski FBX). Değerler 2026-12-10 ölçümü (tenis.py fbx günlüğü).
        static readonly float[] ADIM_YEDEK = { 1.20f, 1.20f, 1.88f, 1.88f, 1.65f, 2.67f, 1.20f };
        static readonly Vector2[] EKSEN = { new Vector2(1, 0), new Vector2(-1, 0), new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -1) };
        // Gövdeler (2026-12-22, yol haritası 13: kadın oyuncu; Core/Kisi.cs). İki FBX aynı kemik adlarını, aynı klip adlarını ve aynı parça
        // etiketlerini taşır (tool/karakter/tenis_tip.py 'tenisci' ve 'tenisci_kadin'); aşağıdaki kodun geri kalanı gövdeyi bilmez.
        // Boy: 1,85 / 1,76 m (WTA ilk 20 ortalaması ~1,75–1,78). Kliplerde temas yüksekliği boyla ölçeklenir: en yüksek temas olan
        // serviste fark ~13 cm, rallide ≤ 5 cm; Core erişimi iki gövdede de aynıdır (görünüş güç vermez).
        static readonly string[] KAYNAK = { "karakter/atlet", "karakter/atlet_kadin" };
        static readonly float[] BOYLAR = { 1.85f, 1.76f };
        static readonly Meta[] metalar = new Meta[2];
        Meta meta; float boyM = 1.85f; int beden; public int Beden { get { return beden; } }

        int taraf; float yaw0; Animation anim; Transform model;
        public Transform Model { get { return model; } }   // ekran turu ölçümleri (IctenOlc)
        readonly Dictionary<string, AnimationState> durum = new Dictionary<string, AnimationState>(); readonly Dictionary<string, Klip> klip = new Dictionary<string, Klip>();
        // Gövde katmanı kaynağı: tek klip (vuruş, servis) ya da serbest (hazır duruş (1 − m) + ayak işi m). Kaynak değişince 0,12 sn
        // karışım: önceki kaynak dondurulmuş zamanında söner (ayak işi kısmı canlı evreyle, iki kaynakta aynı evre).
        AnimationState sSt, oSt; float sT, oT; bool sSerbest, oSerbest, kaynakVar; float karisim, karisimSure = KARISIM, zaman, hop; bool kesme; Vector3 egim;
        public static string TurKlip; public static float TurT;   // yalnız ekran turu (KisiTuru.Vuruslar): benim oyuncum bu klibin bu anında durur
        public string KaynakIz { get { return (sSerbest ? "serbest:" : "") + (sSt != null ? sSt.name : "-") + "@" + sT.ToString("0.00") + (karisim > 0f ? " ← " + (oSerbest ? "serbest:" : "") + (oSt != null ? oSt.name : "-") + "@" + oT.ToString("0.00") + " karışım " + karisim.ToString("0.00") : ""); } }   // ekran turu tanısı
        readonly AnimationState[] lTam = new AnimationState[NL], lAlt = new AnimationState[NL]; readonly float[] lAdim = new float[NL], lW = new float[NL];
        readonly AnimationState[] acik = new AnimationState[24]; int acikN;
        float faz, ayakW, px, py, hazirT; Vector2 sv; bool ilk = true, bacakKatmani; AnimationState hazirSt;

        // Vitrin duruşu (2026-12-17, yasin: "Karakterin duruşu çok garip oyna sayfasında daha özgüvenli ve cool bir pozda dursun").
        // Menüde maç saati durur, oyuncu servisçi olduğu için bekliyor dalı serve_setup döngüsünü (yan dönük, top sektirme
        // hazırlığı) oynatıyordu. Menü sahnesi açıkken (GameRoot.MenuSahnesi) benim oyuncum "vitrin" klibinde durur: dik, raket
        // sağ omuzda, sol el belde, ağırlık sağ bacakta (tool/karakter/tenis_pozlar.py VT). Klip 8 pozluk nefes döngüsü (0,8 sn);
        // VITRIN_HIZ ile ~3 sn'ye yayılır. Baş takibi ve sayı tepkisi bu sırada kapalı: bakış klipten, kameraya. Eski FBX'te
        // klip yoksa eski davranış sürer.
        public bool Vitrin;
        const float VITRIN_HIZ = .27f;

        // Bekleme duruşları (2026-12-17, yasin: "vuruş bekleme pozisyonu bir garip duruyor"; "her rakip random şekilde dursun").
        // tool/karakter/tenis_pozlar.py _DUR: kalça geride, gövde öne eğik, raket gövdenin ortasında önde. Atletik = idle_ready /
        // ready_return (benim oyuncum); öbür üç tip bekle_<tip> (ralli arası) ve karsi_<tip> (servis karşılama) klipleri. Zıplayanın
        // karşılaması da zıplar (aynı klip). Eski FBX'te klip yoksa atletik kalır.
        public static readonly string[] DURUS = { "alcak", "atletik", "dik", "zipla" };
        string bekleAd = "idle_ready", karsiAd = "ready_return";
        public void DurusSec(int tip)
        {
            string t = DURUS[((tip % DURUS.Length) + DURUS.Length) % DURUS.Length];
            bekleAd = t != "atletik" && durum.ContainsKey("bekle_" + t) ? "bekle_" + t : "idle_ready";
            karsiAd = t != "atletik" && durum.ContainsKey("karsi_" + t) ? "karsi_" + t : bekleAd != "idle_ready" ? bekleAd : "ready_return";
        }

        public static bool Var() { return Resources.Load<GameObject>("karakter/atlet") != null; }

        public static SporcuView Build(GameObject g, int taraf, Color forma, Color sort, Color vurgu, int beden = Kisi.ERKEK)
        {
            var kaynak = Resources.Load<GameObject>(KAYNAK[beden]); if (kaynak == null) return null;
            if (metalar[beden] == null) { var ta = Resources.Load<TextAsset>(KAYNAK[beden] + "_clips"); if (ta != null) metalar[beden] = JsonUtility.FromJson<Meta>(ta.text); }
            var meta = metalar[beden];
            if (meta == null || meta.clips == null) { Debug.LogWarning("Tennis Smash: atlet_clips.json yok; kutu sporcuya dönülüyor"); return null; }
            var sv = g.AddComponent<SporcuView>(); sv.meta = meta; sv.beden = beden; sv.boyM = BOYLAR[beden]; sv.taraf = taraf; sv.yaw0 = taraf == 0 ? 0f : 180f;
            var m = Instantiate(kaynak); m.name = "atlet"; sv.model = m.transform; sv.model.SetParent(g.transform, false);
            sv.anim = m.GetComponent<Animation>(); if (sv.anim == null) sv.anim = m.GetComponentInChildren<Animation>();
            if (sv.anim == null) { Debug.LogWarning("Tennis Smash: atlet.fbx Animation taşımıyor (Editor/KarakterImport çalışmadı mı?)"); Destroy(m); Destroy(sv); return null; }
            sv.anim.playAutomatically = false; sv.anim.Stop(); sv.anim.cullingType = AnimationCullingType.AlwaysAnimate;
            foreach (var c in meta.clips) { var st = sv.anim[c.name]; if (st == null) continue; st.enabled = false; st.weight = 0f; st.wrapMode = c.loop ? WrapMode.Loop : WrapMode.ClampForever; sv.durum[c.name] = st; sv.klip[c.name] = c; }
            if (!sv.durum.ContainsKey("idle_ready")) { Debug.LogWarning("Tennis Smash: atlet.fbx klipleri bölünmemiş (idle yok)"); Destroy(m); Destroy(sv); return null; }
            // Ölçü ve yön dünya eksenlerinde okunur (Olc: ayağın ileri yönü, RaketKur: parça kutuları): gövde maç açıldıktan sonra yeniden
            // kurulunca (PlayerView.KisiKur) sahip dönük olur. 2026-12-23, ekran turu r236: arkadaş maçında 180° dönük rakip kadın gövdeyle
            // sırtı fileye dönük kuruluyordu. Kurulum boyunca dönüş sıfırlanır, sonra geri verilir.
            var don0 = g.transform.rotation; g.transform.rotation = Quaternion.identity;
            sv.Tekil(sv.durum["idle_ready"], 0f);
            sv.Olc(); sv.Boya(forma, sort, vurgu); sv.KesimKur(); sv.RaketKur(); sv.TemasOlc(); sv.RitimKur(); sv.OmuzKur(); sv.AyakIsiKur(); var ilkKisi = Kisi.Ilk; ilkKisi.beden = beden; sv.KisiGiy(ilkKisi); g.transform.rotation = don0;
            // Kariyer rakibi parça giymez, kurulduğu düz renklerle oynar: aynı kesimler, aynı yol (2026-12-26; r284'te kıyafetsiz kalıyordu).
            if (sv.Kesimli) sv.Giy(new Gorunus { forma = forma, forma2 = forma, forma3 = forma, sort = sort, sort2 = sort, sort3 = sort, ayakkabi = Kit.Hex("#F6F1E7"), bant = vurgu, cerceve = Kit.Hex("#14213D"), bogaz = Kit.Hex("#14213D"), kordaj = Color.white, bas = new Aksesuar { model = "bant" }, bilek = new Aksesuar { model = "bilek" } });
            return sv;
        }

        // Ayak işi klipleri: tam beden durumu (gövde katmanı) + bacak katmanı kopyası (aynı klip, katman 1, yalnız root/pelvis +
        // iki bacak). Pelvis bacak katmanındadır: bacak açıları pelvise göre çizildi, pelvis yüksekliği vuruş klibinden gelseydi
        // ayak zemine girer ya da havada kalırdı. Adım boyu dünya metresine: adim / boy × 1,85 (boy Olc ile aynı ölçü, tenis.py).
        void AyakIsiKur()
        {
            Transform kok = Bul("root"), pel = Bul("pelvis"), ul = Bul("thigh_l"), ur = Bul("thigh_r");
            bacakKatmani = pel != null && ul != null && ur != null;
            if (!bacakKatmani) Debug.LogWarning("Tennis Smash: pelvis/thigh kemiği yok; vuruşta bacak katmanı kapalı");
            for (int i = 0; i < NL; i++)
            {
                AnimationState st; Klip c; lAdim[i] = ADIM_YEDEK[i] * boyM / 1.85f;
                if (!durum.TryGetValue(LOKO[i], out st)) continue;
                lTam[i] = st;
                if (klip.TryGetValue(LOKO[i], out c) && c.adim > 0f && meta.boy > 0f) lAdim[i] = c.adim / (GERCEK_BOY && meta.boyDik > 0f ? meta.boyDik : meta.boy) * boyM;
                if (!bacakKatmani) continue;
                string ad = LOKO[i] + "__bacak"; anim.AddClip(st.clip, ad); var b = anim[ad]; if (b == null) continue;
                b.enabled = false; b.weight = 0f; b.wrapMode = WrapMode.Loop; b.layer = 1; b.blendMode = AnimationBlendMode.Blend;
                if (kok != null && kok != pel) b.AddMixingTransform(kok, false);
                b.AddMixingTransform(pel, false); b.AddMixingTransform(ul, true); b.AddMixingTransform(ur, true);
                lAlt[i] = b;
            }
            if (lTam[SR] == null || lTam[SL] == null || lTam[KF] == null || lTam[GR] == null) Debug.LogWarning("Tennis Smash: ayak işi klipleri eksik (shuffle/sprint/backpedal)");
            lW[SR] = 1f;   // ilk adıma kadar varsayılan yön; ağırlık toplamı hep 1 kalır
            string s = "Tennis Smash: adım boyu m/döngü"; for (int i = 0; i < NL; i++) s += " " + LOKO[i] + "=" + lAdim[i].ToString("0.00"); Debug.Log(s);
        }

        Transform Bul(string ad)
        {
            foreach (var t in model.GetComponentsInChildren<Transform>(true)) if (t.name == ad) return t;
            foreach (var t in model.GetComponentsInChildren<Transform>(true)) if (t.name.EndsWith(ad, System.StringComparison.OrdinalIgnoreCase)) return t;
            return null;
        }

        // Gerçek boy (2026-12-23): ölçü çömelik bekleme duruşunda alınıyordu (dizler bükük, baş alçak), sporcu ayağa kalkınca 1,85 yerine 2,24 m,
        // kadın 1,76 yerine 2,10 m duruyordu; raket de topun ~40 cm üstünden geçiyordu (Core temas yükseklikleri gerçek boya göre: servis 2,70 m).
        // Seçim yasin'de (yan yana görüntü): false = eski büyük görünüm.
        public static bool GERCEK_BOY = true;
        // Boy ve yön iskeletten: baş kemiği kafatası tabanındadır (boyun ~%90'ı), ball kemiği taban hizasında.
        // Ekran turu: ayakların baktığı yön ile gövdenin baktığı yönün kosinüsü (1 = doğru, −1 = ters kurulmuş).
        public float Bakis { get { Transform bl = Bul("ball_l"), br = Bul("ball_r"), fl = Bul("foot_l"), fr = Bul("foot_r"); if (bl == null || br == null || fl == null || fr == null) return 0f; var v = bl.position - fl.position + br.position - fr.position; v.y = 0f; return Vector3.Dot(v.normalized, transform.forward); } }
        void Olc()
        {
            Transform bas = Bul("head"), bl = Bul("ball_l"), br = Bul("ball_r"), fl = Bul("foot_l"), fr = Bul("foot_r");
            if (bas == null || bl == null || fl == null) { Debug.LogWarning("Tennis Smash: atlet iskeletinde head/ball_l/foot_l yok; ölçek 1"); return; }
            Vector3 ileri = bl.position - fl.position; if (br != null && fr != null) ileri += br.position - fr.position; ileri.y = 0f;
            if (ileri.sqrMagnitude > 1e-8f) model.localRotation = Quaternion.Inverse(Quaternion.LookRotation(ileri.normalized, Vector3.up)) * model.localRotation;
            float h = (bas.position.y - bl.position.y) / .90f; if (GERCEK_BOY && meta.boyDik > 0f && meta.boy > 0f) h *= meta.boyDik / meta.boy; if (h > 1e-4f) model.localScale *= boyM / h;
            model.localPosition += new Vector3(0f, -(bl.position.y - transform.position.y) + .02f, 0f);
            Debug.Log("Tennis Smash: atlet ölçü h=" + h.ToString("0.000") + " ölçek=" + model.localScale.x.ToString("0.000"));
        }

        // Görünüm parçaları (2026-12-10, Oyuncum ekranı): forma, şort, ayakkabı ve raket çerçevesi rengi. Yalnız menüde ve maç
        // başında çağrılır (malzeme rengi yazar; karede değil). Raket koddan kurulduğu için çerçeve adından bulunur.
        // 2026-12-22 (desenli skinler, Core/Katalog.cs): forma ve şort desen dokusu alır (aynı ağ, aynı malzeme: dokusu ve rengi
        // değişir; düz desende doku kalkar, eski görünüş birebir). Raket üç renk: çerçeve, boğaz ve sap ("bogaz"), kordaj.
        // Efsane parça biraz parlak kumaş (PARLAK); diğerleri eski parlaklık. Rakip de aynı ağları ve adları taşır (ek katman yok).
        public const float PARLAK = .5f;
        public void Giy(Gorunus g)
        {
            isili.Clear(); Skin.Ek fe = Skin.EkRenk(g.formaSkin), ae = Skin.EkRenk(g.ayakkabiSkin); GovdeBoya(fe.biye, ae.corap, ae.taban, ae.lastik, ae.bagcik);
            if (Kesimli) KesimGiy(g);
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                if (Kesimli && (r.name.StartsWith("yeni__", System.StringComparison.Ordinal) || !r.gameObject.activeSelf)) continue;   // Blender kesimi: SporcuView.Kesim.cs
                string ad = r.name; int k = ad.LastIndexOf("__", System.StringComparison.Ordinal); string et = k >= 0 ? ad.Substring(k + 2) : "";
                if (SkinGiy(r, ad, et, g)) continue;   // 2026-12-26: baskılı parça (SporcuView.Skin.cs)
                if (et == "forma") Kumas(r, g.formaDesen, false, g.forma, g.forma2, g.forma3, g.formaParlak);
                else if (et == "sort") Kumas(r, g.sortDesen, true, g.sort, g.sort2, g.sort3, g.sortParlak);
                else if (et == "taban" || et == "ayakkabi") r.material.color = g.ayakkabi;   // ayakkabı: yuva 0 = saya
                else if (ad == "cerceve") { r.material.color = g.cerceve; Parla(r.material, g.raketParlak ? .7f : .5f); }
                else if (ad == "bogaz") r.material.color = g.bogaz;
                else if (ad == "kordaj") r.material.color = new Color(g.kordaj.r, g.kordaj.g, g.kordaj.b, .7f);
                else if (et == "bant" || et == "bilek") r.material.color = g.bant;
            }
        }
        static void Kumas(Renderer r, Desen d, bool sort, Color a, Color b, Color c, bool parlak)
        {
            var m = r.material; var tx = DesenDoku.Doku(d, sort, a, b, c);
            if (tx != null) { m.mainTexture = tx; m.color = Color.white; } else { m.mainTexture = null; m.color = a; }
            Parla(m, parlak ? PARLAK : -1f);
        }
        // Parlaklık: ilk çağrıda malzemenin FBX'ten gelen değeri saklanır, -1 onu geri yükler.
        static readonly Dictionary<Material, float> parlak0 = new Dictionary<Material, float>();
        static void Parla(Material m, float g)
        {
            if (!m.HasProperty("_Glossiness")) return; float o;
            if (!parlak0.TryGetValue(m, out o)) { o = m.GetFloat("_Glossiness"); parlak0[m] = o; }
            m.SetFloat("_Glossiness", g < 0f ? o : g);
        }

        // Parça adı "<ad>__<etiket>": forma/şort/bant takım rengine boyanır, ten ve saç FBX'in kendi rengini korur.
        // Gerçek insan gövdesi (2026-12-12, MakeHuman tabanlı atlet): ten, yüz, çorap ve ayakkabı tabanı TEK ağda, tek malzemede
        // ("oy_body") ve renkleri 8×8 hücreli bir atlastan okunur (Birdie'nin performans kararı: figür başına az çizim çağrısı).
        // Atlas FBX'e gömülü gelse de Unity onu her içe aktarımda bağlamıyor; Resources/karakter/atlet_govde açıkça bağlanır.
        // Malzeme iki oyuncuda ortaktır (statik), boyanmaz. Boyananlar ayrı parçalar: forma, şort, ayakkabı sayası, bant, bileklik.
        // 2026-12-22 (Core/Kisi.cs): malzeme (gövde, ten, kaş rengi) başına bir kez kurulur ve paylaşılır. Varsayılan ten ve saçta eski
        // atlas olduğu gibi kullanılır (eski görünüş birebir). Seçimde 8×8'lik kopya: her yüz kendi hücresinin ortasını okuduğu
        // için tek piksel yeter; ten, dudak ve kaş hücreleri yeniden boyanır, göz, çorap, taban ve bağcık aynı kalır.
        // Dudak, varsayılan dudağın tene oranıyla yeni tenden; kaş saç renginden biraz koyu.
        // 2026-12-26 (skinler): biye (yaka ve kol ağzı), çorap, ayakkabının tabanı, alt lastiği ve bağcığı da birer hücredir; parça baskısı
        // boyarsa anahtara girer (GovdeBoya, SporcuView.Skin.cs). Aynı bileşim yine tek malzemedir.
        static readonly Dictionary<string, Material> govdeM = new Dictionary<string, Material>();
        const string GOVDE_AD = "atlet_govde"; const int ATLAS_N = 8;
        static readonly Color TEN0 = Kit.Hex("#D9996B"), DUDAK0 = Kit.Hex("#B9674F"), KAS0 = Kit.Hex("#59483C");
        static readonly Color BIYE0 = Kit.Hex("#F7F7F6"), CORAP0 = Kit.Hex("#F6F1E7"), LASTIK0 = Kit.Hex("#D7F23C"), BAGCIK0 = Kit.Hex("#F9F9F8");
        static Material GovdeMalzeme(int beden, int ten, int renk, string biye = null, string corap = null, string lastik = null, string bagcik = null)
        {
            string an = beden * 10000 + ten * 100 + renk + biye + "/" + corap + "/" + lastik + "/" + bagcik; Material m; if (govdeM.TryGetValue(an, out m) && m != null) return m;
            var tx = Resources.Load<Texture2D>(KAYNAK[beden] + "_govde"); if (tx == null) return null;
            if ((ten != Kisi.TEN_ILK || renk != 0 || biye != null || corap != null || lastik != null || bagcik != null) && tx.isReadable)
            {
                var px = new Color[ATLAS_N * ATLAS_N]; int nt = 0; Color t = Kit.Hex(Kisi.TEN[ten]), sac = Kit.Hex(Kisi.RENK[renk]);
                Color dudak = new Color(Mathf.Min(1f, t.r * DUDAK0.r / TEN0.r), Mathf.Min(1f, t.g * DUDAK0.g / TEN0.g), Mathf.Min(1f, t.b * DUDAK0.b / TEN0.b)), kas = sac * .78f; kas.a = 1f;
                for (int y = 0; y < ATLAS_N; y++) for (int x = 0; x < ATLAS_N; x++)
                {
                    Color c = tx.GetPixelBilinear((x + .5f) / ATLAS_N, (y + .5f) / ATLAS_N);
                    if (biye != null && Hucre(c, BIYE0)) c = Kit.Hex(biye); else if (corap != null && Hucre(c, CORAP0)) c = Kit.Hex(corap); else if (lastik != null && Hucre(c, LASTIK0)) c = Kit.Hex(lastik); else if (bagcik != null && Hucre(c, BAGCIK0)) c = Kit.Hex(bagcik);
                    else if (Yakin(c, TEN0)) { c = t; nt++; } else if (Yakin(c, DUDAK0)) c = dudak; else if (renk != 0 && Yakin(c, KAS0)) c = kas;
                    px[y * ATLAS_N + x] = c;
                }
                if (nt != 1) Debug.LogWarning("Tennis Smash: gövde atlasında ten hücresi " + nt + " (1 olmalı): " + KAYNAK[beden]);
                tx = new Texture2D(ATLAS_N, ATLAS_N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "atlet_govde_" + an };
                tx.SetPixels(px); tx.Apply(false, true);
            }
            m = Kit.Lit(Color.white, .22f); m.name = GOVDE_AD; m.mainTexture = tx; govdeM[an] = m; return m;
        }
        // Biye (#F7F7F6), göz akı ve bağcık (#F9F9F8) birbirine 2 birim yakın: hücre ayrımı 1 birim payla.
        static bool Hucre(Color a, Color b) { return Mathf.Abs(a.r - b.r) < .0045f && Mathf.Abs(a.g - b.g) < .0045f && Mathf.Abs(a.b - b.b) < .0045f; }
        static bool Yakin(Color a, Color b) { return Mathf.Abs(a.r - b.r) < .02f && Mathf.Abs(a.g - b.g) < .02f && Mathf.Abs(a.b - b.b) < .02f; }

        // Kişi (2026-12-22): seçilen saç açılır, diğerleri kapanır (çizim çağrısı artmaz); saç ve gövde renkleri. Gövde burada
        // değişmez (o ayrı FBX: PlayerView.KisiKur yeniden kurar). Yalnız kurulumda ve menüde çağrılır.
        public void KisiGiy(Kisi k)
        {
            string sacAd = "sac_" + Kisi.SAC[k.Sac] + "__sac"; Renderer ilk = null; bool acildi = false; Color renk = Kit.Hex(Kisi.RENK[k.renk]);
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.StartsWith("yeni__", System.StringComparison.Ordinal)) continue;   // Blender saçı SacGiy'in (r289'da adı FBX saçına benzemediği için kapanıyordu)
                if (r.name.EndsWith("__sac", System.StringComparison.Ordinal))
                {
                    r.enabled = r.name == sacAd; if (r.enabled) acildi = true; if (ilk == null) ilk = r;
                    r.material.color = renk; continue;
                }
                var ms = r.sharedMaterials; bool degisti = false;
                for (int i = 0; i < ms.Length; i++) if (ms[i] != null && ms[i].name.StartsWith(GOVDE_AD, System.StringComparison.Ordinal)) { var g = r.name.EndsWith("__ayakkabi", System.StringComparison.Ordinal) ? GovdeMalzeme(beden, k.ten, k.renk, null, ekTaban, ekLastik, ekBagcik) : GovdeMalzeme(beden, k.ten, k.renk, ekBiye, ekCorap); if (g != null) { ms[i] = g; degisti = true; } }
                if (degisti) r.sharedMaterials = ms;
            }
            kisiSon = k; if (Kesimli) KesimKisi(k);
            if (!acildi && ilk != null && yeniR[K_SAC] == null) { ilk.enabled = true; Debug.LogWarning("Tennis Smash: " + sacAd + " FBX'te yok, " + ilk.name + " kullanılıyor"); }
        }
        // Gövde değişiyor: model hemen sahneden çıkar (aynı karede arayan bulmasın), kare sonunda silinir.
        public void Kaldir() { model.SetParent(null, false); model.gameObject.SetActive(false); Destroy(model.gameObject); Destroy(this); }

        void Boya(Color forma, Color sort, Color vurgu)
        {
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                string ad = r.name; int k = ad.LastIndexOf("__", System.StringComparison.Ordinal); string et = k >= 0 ? ad.Substring(k + 2) : "";
                if (ad.StartsWith("raket_", System.StringComparison.Ordinal)) { r.enabled = false; continue; }
                var ms = r.sharedMaterials; bool degisti = false;
                for (int i = 0; i < ms.Length; i++)
                    if (ms[i] != null && ms[i].name.IndexOf("body", System.StringComparison.OrdinalIgnoreCase) >= 0) { var g = GovdeMalzeme(beden, Kisi.TEN_ILK, 0); if (g != null) { ms[i] = g; degisti = true; } }
                if (degisti) r.sharedMaterials = ms;
                if (et == "ayakkabi") { r.material.color = Kit.Hex("#F6F1E7"); continue; }   // yuva 0 = saya (boyanır), yuva 1 = atlas (taban)
                if (et == "forma") r.material.color = forma; else if (et == "sort") r.material.color = sort;
                else if (et == "bant" || et == "bilek") r.material.color = vurgu; else if (et == "beyaz" || et == "taban") r.material.color = Kit.Hex("#F6F1E7");
                else if (et == "isaret" || et == "tuy" || et == "mantar") r.enabled = false;   // yön işaretleri ve Birdie servis klibinin tüy topu
            }
        }

        // Tenis raketi (68,5 cm): sap + iki boyun çubuğu + oval çerçeve + kordaj. Eksen ve yüz normali badminton raketinin
        // parçalarından okunur (sap merkezi → kafa merkezi; kafa ağının en ince ekseni), el kemiğine bağlı raket_pivot altında kurulur.
        Transform raketKok; Quaternion raketRot;
        void RaketKur()
        {
            Transform pivot = Bul("raket_pivot"); if (pivot == null) { Debug.LogWarning("Tennis Smash: raket_pivot yok; raket kurulmadı"); return; }
            Renderer kafa = null, sap = null;
            foreach (var r in pivot.GetComponentsInChildren<Renderer>(true)) { if (r.name.StartsWith("raket_kafa", System.StringComparison.Ordinal)) kafa = r; else if (r.name.StartsWith("raket_sap", System.StringComparison.Ordinal)) sap = r; }
            Vector3 eksen = Vector3.up, normal = Vector3.forward, merkez = Vector3.zero;
            if (kafa != null && sap != null)
            {
                merkez = pivot.InverseTransformPoint(sap.bounds.center); eksen = (pivot.InverseTransformPoint(kafa.bounds.center) - merkez).normalized;
                var mf = kafa.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    var b = mf.sharedMesh.bounds.size; Vector3 ince = b.x <= b.y && b.x <= b.z ? Vector3.right : b.y <= b.z ? Vector3.up : Vector3.forward;
                    normal = pivot.InverseTransformDirection(kafa.transform.TransformDirection(ince));
                }
                normal = (normal - eksen * Vector3.Dot(normal, eksen)); if (normal.sqrMagnitude < 1e-6f) normal = Vector3.Cross(eksen, Vector3.right); normal.Normalize();
            }
            var kok = new GameObject("tenis_raketi").transform; kok.SetParent(pivot, false);
            kok.localPosition = merkez; kok.localRotation = Quaternion.LookRotation(eksen, normal);   // yerel z = sap ekseni, y = yüz normali
            raketKok = kok; raketRot = kok.localRotation;
            float ls = pivot.lossyScale.x; kok.localScale = Vector3.one / (Mathf.Abs(ls) > 1e-6f ? ls : 1f);   // parçalar dünya metresinde
            if (RaketYeni(kok)) return;
            var koyu = Kit.Lit(Kit.Hex("#14213D"), .5f); var tutus = Kit.Lit(Kit.Hex("#F6F1E7"), .2f); var cyl = Kit.Cylinder(8);
            // 2026-12-22: çubuklar adlı ("tutus", "bogaz"): raket skini boğaz ve sap rengini Giy'de adından bulur. Malzeme aynı.
            Cubuk(kok, cyl, tutus, new Vector3(0, 0, -.10f), new Vector3(0, 0, .10f), .034f, "tutus");   // tutuş bandı
            Cubuk(kok, cyl, koyu, new Vector3(0, 0, .10f), new Vector3(0, 0, .26f), .026f, "bogaz");
            Cubuk(kok, cyl, koyu, new Vector3(0, 0, .26f), new Vector3(.075f, 0, .375f), .018f, "bogaz"); Cubuk(kok, cyl, koyu, new Vector3(0, 0, .26f), new Vector3(-.075f, 0, .375f), .018f, "bogaz");
            Kit.MeshObj("cerceve", kok, Halka(.13f, .165f, .011f), koyu, true).transform.localPosition = new Vector3(0, 0, .52f);
            Kit.MeshObj("kordaj", kok, Disk(.122f, .157f), Kit.Clear(new Color(1f, 1f, 1f, .7f), Kit.NetTex())).transform.localPosition = new Vector3(0, 0, .52f);
        }
        static void Cubuk(Transform p, Mesh cyl, Material m, Vector3 a, Vector3 b, float cap, string ad = "cubuk")
        {
            var g = Kit.MeshObj(ad, p, cyl, m, true); Vector3 d = b - a; g.transform.localPosition = a;
            g.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d.normalized); g.transform.localScale = new Vector3(cap * .5f, d.magnitude, cap * .5f);
        }
        // Oval boru (xz düzleminde elips, yarı eksenler a = x, b = z; boru yarıçapı r).
        static Mesh Halka(float a, float b, float r)
        {
            const int N = 28, K = 6; var v = new List<Vector3>(); var ix = new List<int>();
            for (int i = 0; i < N; i++)
            {
                float t = i * Mathf.PI * 2f / N; var c = new Vector3(Mathf.Cos(t) * a, 0, Mathf.Sin(t) * b); var dis = new Vector3(Mathf.Cos(t) * b, 0, Mathf.Sin(t) * a).normalized;
                for (int k = 0; k < K; k++) { float u = k * Mathf.PI * 2f / K; v.Add(c + (dis * Mathf.Cos(u) + Vector3.up * Mathf.Sin(u)) * r); }
            }
            for (int i = 0; i < N; i++) for (int k = 0; k < K; k++)
            {
                int p0 = i * K + k, p1 = i * K + (k + 1) % K, q0 = ((i + 1) % N) * K + k, q1 = ((i + 1) % N) * K + (k + 1) % K;
                ix.Add(p0); ix.Add(p1); ix.Add(q0); ix.Add(p1); ix.Add(q1); ix.Add(q0); ix.Add(p0); ix.Add(q0); ix.Add(p1); ix.Add(p1); ix.Add(q0); ix.Add(q1);   // çift taraflı
            }
            return Kit.FromLists("halka", v, ix);
        }
        static Mesh Disk(float a, float b, float goz = .02f)
        {
            const int N = 28; var v = new List<Vector3>(); var ix = new List<int>(); var uv = new List<Vector2>();
            v.Add(Vector3.zero); uv.Add(Vector2.zero);
            for (int i = 0; i < N; i++) { float t = i * Mathf.PI * 2f / N; var p = new Vector3(Mathf.Cos(t) * a, 0, Mathf.Sin(t) * b); v.Add(p); uv.Add(new Vector2(p.x, p.z) / goz); }
            for (int i = 0; i < N; i++) { ix.Add(0); ix.Add(1 + i); ix.Add(1 + (i + 1) % N); }
            return Kit.FromLists("kordaj", v, ix, uv);
        }

        // Core'un klip adı → FBX'teki klip. Ad FBX'te varsa kendisi; yoksa aynı ailenin çizilmiş klibi (şartnamenin P1/P2 klipleri
        // gelene kadar). Hazırlıkta vuruş türü henüz bilinmez (oyuncu kaydırmadı): yalnız taraf ve vole bilgisiyle seçilir.
        string Yedek(string k, bool bh)
        {
            if (k != null && durum.ContainsKey(k)) return k;
            if (k == null) return null;
            if (k.StartsWith("serve", System.StringComparison.Ordinal)) return "serve_flat";
            if (k.StartsWith("overhead", System.StringComparison.Ordinal)) return "overhead";
            if (k.IndexOf("volley", System.StringComparison.Ordinal) >= 0 || k.StartsWith("return_block", System.StringComparison.Ordinal)) return bh ? "bh_volley" : "fh_volley";
            if (k.IndexOf("slice", System.StringComparison.Ordinal) >= 0 || k.IndexOf("drop", System.StringComparison.Ordinal) >= 0) return bh ? "bh1_slice" : "fh_slice";
            if (k.StartsWith("fh", System.StringComparison.Ordinal) || k.StartsWith("bh", System.StringComparison.Ordinal)) return bh ? "bh2_drive" : "fh_open";
            return null;
        }

        // Kurulumda tek durum örnekleme (Olc idle'ın ilk karesinde ölçer).
        void Tekil(AnimationState a, float ta) { a.enabled = true; a.weight = 1f; a.time = ta; anim.Sample(); a.enabled = false; }

        void Ekle(AnimationState st, float t, float w)
        {
            if (st == null || w <= 1e-4f) return;
            if (st.enabled) { st.weight += w; return; }   // iki kaynakta aynı ayak işi durumu: aynı evre, ağırlık toplanır
            if (acikN >= acik.Length) return;
            st.enabled = true; st.weight = w; st.time = t; acik[acikN++] = st;
        }
        // Kaynağın gövde katmanına katkısı; döndürdüğü: bacaklara giden ayak işi payı (serbest kaynakta m · w).
        float KaynakEkle(bool serbest, AnimationState st, float t, float w)
        {
            if (!serbest) { Ekle(st, t, w); return 0f; }
            Ekle(st, t, w * (1f - ayakW));
            for (int i = 0; i < NL; i++) if (lW[i] > 0f && lTam[i] != null) Ekle(lTam[i], faz * lTam[i].length, w * ayakW * lW[i]);
            return w * ayakW;
        }
        // Bacak katmanı ağırlığı L: üst katman önce alır, kalan (1 − L) gövde katmanına. Gövde katmanında zaten q kadar ayak işi
        // varsa bacaklardaki toplam ayak işi L + (1 − L)·q; bunu m'ye eşitleyen L = (m − q)/(1 − q). Böylece serbest ↔ vuruş geçişinde
        // de bacaklardaki ayak işi payı tam m kalır ve evre telafisi (1/m) her kipte doğru olur.
        void Ornekle()
        {
            float f = karisim > 0f ? karisim / karisimSure : 0f;
            acikN = 0;
            float q = KaynakEkle(sSerbest, sSt, sT, 1f - f);
            if (f > 0f) q += KaynakEkle(oSerbest, oSt, oT, f);
            if (bacakKatmani && ayakW > 1e-3f)
            {
                float m = ayakW * (1f - hamleW), L = q < m - 1e-4f ? (m - q) / Mathf.Max(1e-4f, 1f - q) : 0f;
                for (int i = 0; i < NL; i++) if (lW[i] > 0f && lAlt[i] != null) Ekle(lAlt[i], faz * lAlt[i].length, L * lW[i]);
            }
            anim.Sample();
            for (int i = 0; i < acikN; i++) { acik[i].enabled = false; acik[i] = null; }
            acikN = 0;
        }

        void Kaynak(bool serbest, AnimationState st, float t, float sure = KARISIM)
        {
            if (kaynakVar && (serbest != sSerbest || !ReferenceEquals(st, sSt))) { oSerbest = sSerbest; oSt = sSt; oT = sT; karisim = karisimSure = sure; }
            sSerbest = serbest; sSt = st; sT = t; kaynakVar = true;
        }

        static float Duz(float a, float b, float x) { float u = Mathf.Clamp01((x - a) / (b - a)); return u * u * (3f - 2f * u); }

        // Ayak işi: yön ağırlıkları, ağırlık m ve evre. Yol Core konum farkından (hız alanı ivme sınırlı ama konumla aynı karede
        // değil; ayağın tuttuğu zemin konumdur). Yön, titremesin diye 0,12 sn süzülmüş hızdan; evre süzgeçsiz yoldan (Birdie
        // 2026-10-26 ölçümü: 120 ms süzgeç kalkış/duruşta 1,5–2 m/s geride kalıp kaydırıyordu). Ters gidişte evre geri sarar.
        void AyakIsi(Athlete a, float dt)
        {
            if (dt <= 0f) return;
            float gx = a.gx + yerles.x, gy = a.gy - yerles.z;   // görünen kök (yerleşme dahil, SporcuView.Temas.cs): ayak bu yolu da adımlar
            if (ilk) { px = gx; py = gy; ilk = false; kesme = true; }   // yeni kurulan gövde servis yerine kayarak değil, orada başlar
            float dx = gx - px, dy = gy - py; px = gx; py = gy;   // görünüm konumu (Tik arası ara değer): adım evresi çizilen yolla aynı
            var dL3 = Quaternion.Euler(0, -(yaw0 + yuruYaw), 0) * new Vector3(dx, 0f, -dy);   // Kit.W: dünya z = NET − y; yerel z = gövdenin baktığı yön (yürürken döner)
            var d = new Vector2(dL3.x, dL3.z);
            if (d.magnitude > ISINLA * dt) { kesme = true; d = Vector2.zero; sv = Vector2.zero; ayakW = 0f; yerles = yerlesHedef = kolEk = Vector3.zero; px = a.gx; py = a.gy; }
            float vAn = d.magnitude / dt;
            sv += (d / dt - sv) * (1f - Mathf.Exp(-dt / .12f));
            ayakW += (Duz(M0, M1, vAn) - ayakW) * (1f - Mathf.Exp(-dt / .06f));

            float sx = Mathf.Abs(sv.x), sz = Mathf.Abs(sv.y);
            if (sx + sz > .05f)
            {
                bool sag = sv.x >= 0f, ileri = sv.y >= 0f;
                float kS = lTam[KR] != null && lTam[KL] != null ? Duz(KROS0, KROS1, sx) : 0f;
                float kA = ileri && lTam[AF] != null ? 1f - Duz(ADIM0, ADIM1, sz) : 0f;   // ileri grupta kısa adımın payı
                float Ss = Mathf.Lerp(lAdim[sag ? SR : SL], lAdim[sag ? KR : KL], kS);
                float Sf = ileri ? Mathf.Lerp(lAdim[KF], lAdim[AF], kA) : lAdim[GR];
                float aS = sx / Ss, aF = sz / Sf, gS = aS / (aS + aF), gF = 1f - gS;
                for (int i = 0; i < NL; i++) lW[i] = 0f;
                lW[sag ? SR : SL] = gS * (1f - kS); lW[sag ? KR : KL] += gS * kS;
                if (ileri) { lW[KF] = gF * (1f - kA); lW[AF] = gF * kA; } else lW[GR] = gF;
                for (int i = 0; i < NL; i++) if (lTam[i] == null && lW[i] > 0f) { lW[i] = 0f; }   // eksik klip: payı düşer, aşağıda normalize
                float top = 0f; for (int i = 0; i < NL; i++) top += lW[i];
                if (top > 1e-4f) for (int i = 0; i < NL; i++) lW[i] /= top; else { lW[SR] = 1f; }
            }
            // Basan ayağın bir döngüde gövdeye göre taşıdığı yol F = Σ w_i · adim_i · eksen_i; evre artışı yolun F üstündeki izdüşümü.
            var F = Vector2.zero; for (int i = 0; i < NL; i++) if (lW[i] > 0f) F += EKSEN[i] * (lW[i] * lAdim[i]);
            float F2 = F.sqrMagnitude;
            if (F2 > 1e-6f)
            {
                float df = Vector2.Dot(d, F) / F2 / Mathf.Max(ayakW, M_TABAN), dmax = TUR_MAX * dt;
                faz += Mathf.Clamp(df, -dmax, dmax); faz -= Mathf.Floor(faz);
            }
        }

        public void Sync(Match M, float dtGercek)
        {
            var a = taraf == 0 ? M.me : M.op; float dt = dtGercek * M.zamanK; Isit(M.topCanli ? M.ralli : 0);
            var vW = new Vector3(a.vx, 0, -a.vy); float sur = vW.magnitude;
            string k = a.klip ?? "";
            // Servis yerine yürürken servis duruşu oynamaz (2026-12-13, yasin: servis animasyonu doğal konumdan başlamalı): yürüyüş
            // ayak işiyle akar, servis duruşu oyuncu yerine varıp durunca başlar.
            bool bekliyor = M.faz == Faz.Servis && M.Servisci == taraf && (M.ServisHazir || sur < .35f);
            // Sayı arası yürüyüş yönü (2026-12-13, yasin: "Oyun işi adımlamalar, sayılar arası animasyonlar"): ekran turu r42'de
            // oyuncu sayı bitince fileye dönük kalıp 3,2 m/s ile geri geri ya da yan yan servis yerine gidiyordu (geri adım ve yan
            // kayma klipleri yürüyüşte koşu gibi görünür). Gerçek oyuncu sırtını döner ve yürür. Sayı arasında ve servis yerine
            // giderken gövde gidiş yönüne döner (yuruYaw; adım evresi de bu yönde ölçülür, böylece ileri grup kısa adım klibi
            // oynar, ayak yerde kaymaz), yerine varınca fileye geri döner. Ralli içinde hiç dönmez (kayma ve geri adım tenis ayak işidir).
            bool yuru = (M.faz == Faz.Ara || (M.faz == Faz.Servis && !bekliyor)) && !M.topCanli;
            float hYaw = 0f;
            if (yuru && sur > YURU_DON) { hYaw = Mathf.DeltaAngle(yaw0, Mathf.Atan2(vW.x, vW.z) * Mathf.Rad2Deg); if (Mathf.Abs(hYaw) < YURU_ESIK) hYaw = 0f; }
            bool donuk = Donuk(M); if (donuk) hYaw = SEVINC_DON;   // sevinç: kameraya dön (2026-12-17)
            if (dt > 0f) yuruYaw = Mathf.MoveTowardsAngle(yuruYaw, hYaw, (donuk ? SEVINC_DON_HIZ : YURU_DON_HIZ) * dt * Mathf.Clamp01(.35f + Mathf.Abs(Mathf.DeltaAngle(yuruYaw, hYaw)) / 90f));
            AyakIsi(a, dt);
            Tepki(M, a, dt);
            if (dt > 0f) { zaman += dt; if (zaman > 1000f) zaman -= 1000f; }
            AnimationState st = null; float t = 0f, kSure = KARISIM; bool hazirlik = false, vurusta = false;
            // Vuruş olayı (2026-12-23, SporcuView.Temas.cs): temas noktası olaydan; bu kareden başlayarak raket GIRIS sn'de temasa girer.
            bool vurdu = false; Vector3 vurusYer = Vector3.zero;
            for (int i = 0; i < M.evN; i++) { var e = M.ev[i]; if ((e.tip == Ev.Vurus || e.tip == Ev.Servis) && e.taraf == taraf) { vurdu = true; vurusYer = sonVurusYer = e.tip == Ev.Servis ? AtisTemas(klip[ServisKlip("serve_flat", false)].hitK) : Kit.W(e.x, e.y, e.z); servisSlice = e.tip == Ev.Servis && e.servisK == 2; } }

            // Sevinç önizlemesi (Oyuncum > Sevinç) açıkken vitrin duruşu bırakılır, hareket hazır duruştan oynar (2026-12-17).
            // 2026-12-23: servis rutininden (#58) sonra önizleme servis duruşuna düşüyordu (oyuncu servisçi, maç saati duruyor): raket yüzün
            // önündeyken "Hadi!" raketin boğazını saç bandından geçiriyordu (ekran turu r210). Önizleme maçtaki gibi bekleme duruşundan oynar.
            bool planli = false; string bosAd = null; Vector3 bosTemas = Vector3.zero; float hazT = 0f;
            bool vitrin = Vitrin && taraf == 0 && sevincDongu < 0 && durum.ContainsKey("vitrin"), sevincOniz = taraf == 0 && sevincDongu >= 0;
            if (vitrin)
            {   // menü: vitrin duruşu (yukarıdaki not), ayak işi ve vuruş dalları atlanır
                st = durum["vitrin"]; t = (zaman * VITRIN_HIZ) % Mathf.Max(.1f, st.length);
            }
            else if (bekliyor && !sevincOniz)
            {   // Servis bekleyişi (2026-12-19, servis rutini, Core/Match.cs SEKTIR_SURE notu): eskiden hazır olur olmaz kupa pozunda
                // (serve_flat hold karesi) donup beklerdi; atış kolu ve ağırlık sallanması hiç oynamazdı. Şimdi top elde iken servis
                // duruşu (sektirme Rutin'de, kolun üstüne), atış başlayınca klip atış kolunun kalkışından (ATIS_KARE, bırakmadan hemen
                // önce; Core topu dokunma anında 1,2 m'den bırakır, ekran turu r155'te poz 3'ten başlayınca kol kalçadayken top yüzün
                // önündeydi) kupa pozuna (hold) atış saatiyle akar: kupa pozuna top tepedeyken (ATIS_IDEAL) varılır, sonra vuruşa kadar orada beklenir.
                // İkinci servis kick klibinin atışıyla (top başın arkasına) atılır.
                // 2026-12-26: klip servisin atıldığı yarıya göre seçilir (ServisKlip, SporcuView.Temas.cs) ve gövde baştan vuruş yerine göre durur.
                servisSag = M.ServisSagdan; string sk = ServisKlip(M.IkinciServis ? "serve_kick" : "serve_flat", false); ServisYeri(sk, a); servisAd = sk;
                if (M.ServisHazir && M.atisT >= 0f && durum.TryGetValue(sk, out st)) { t = (atisPoz = AtisPoz(klip[sk], M.atisT, M.AtisPlan)) * POZ_SN; ServisGec(sk, M.atisT); }
                else if (durum.TryGetValue(ServisKlip("serve_setup", false), out st)) t = zaman % Mathf.Max(.1f, st.length);
            }
            else if ((planli = !float.IsNaN(a.prepT) && a.prepT < GERI_BASLA && M.gelenTaraf == taraf && !a.savur) || BosTop(M, a, out bosAd, out bosTemas, out hazT))
            {   // hazırlık: birim dönüşten oynar, geri çekiş pozunda bekler, temasa prepT kala savurur.
                // 2026-12-10 (kayma): eskiden doğrudan bekleme karesine (geri çekiş) 0,12 sn karışımla atlıyordu; hazır duruştan geri
                // çekişe ayak değişimi (forehand yükleme adımı, backhand'de sağ ayağın öne adımı ~25 cm) karışımda yerde kayıyordu.
                // Şimdi klip 0. kareden (hazır duruşla aynı poz) kendi hızında akar; adımlar klipteki yayla, yerden kalkarak atılır.
                string ad = planli ? HazirKlip(M, a) : bosAd; if (planli) hazT = a.prepT;
                if (durum.TryGetValue(ad, out st))
                {
                    hazirlik = true; var c = klip[ad]; if (!ReferenceEquals(st, hazirSt)) { hazirSt = st; hazirT = 0f; } else hazirT += dt;
                    // Birebir savurma (2026-12-11, yasin: "swipe hareketlerimin birebir anında ... oyuncunun yapabilmesi"): benim oyuncum
                    // geri çekişte BEKLER, ileri savurmayı yalnız parmağım başlatır (Core Vur ya da boş savurma → aşağıdaki bitiriş
                    // dalı temas karesinden oynar). Eskiden ileri savurma tahmini temas saatine göre kendiliğinden başlıyordu:
                    // erken kaydırınca raket geride, geç kaydırınca raket çoktan önde oluyor, hareket parmağa ait hissettirmiyordu.
                    // Rakip planlı temas anında vurduğu için onun savurması saatle akmaya devam eder.
                    // 2026-12-23: beklerken raket donmaz; planlı temasa BEKLE_DUS sn kala geri çekişten düşüşe akar (yüklenme, ileri savurma değil),
                    // vuruş oradan başlar. Rakibinki saatle akar; planı kesin olduğu için raketi topa zamanında gelir.
                    float temas = c.hitK * POZ_SN, hold = c.hold * POZ_SN, bekle = Mathf.Min(hazirT, hold);
                    // 2026-12-28 (SporcuView.Ritim.cs): bekleyiş, raketin temasa BEKLE_YOL m kaldığı düşüş anına akar; rakibin savurması temasa hızlanarak varır.
                    var rt = RitimAl(ad); if (bekle >= hold - 1e-4f && taraf == 0) bekle = Mathf.Lerp(hold, rt != null ? rt.bekle : (c.hold + c.hitK) * .5f * POZ_SN, Duz(BEKLE_DUS, 0f, hazT));
                    parmakW += ((taraf == 0 && hazT < BEKLE_DUS ? Mathf.Clamp01(Parmak) : 0f) - parmakW) * (1f - Mathf.Exp(-dtGercek / PARMAK_TAU)); if (rt != null && bekle > hold) bekle = Mathf.Lerp(bekle, Mathf.Max(bekle, rt.basla), parmakW);
                    t = Mathf.Clamp(taraf == 0 ? bekle : RitimOnce(ad, a.prepT, bekle), 0f, temas);
                    if (!planli) YerlesPlan(ad, bosTemas, Kit.W(a.gx, a.gy, 0f), hazT);
                    else if (M.gelen.gecerli) { float ex, ey; M.TahminYer(taraf, out ex, out ey); YerlesPlan(ad, Kit.W(M.gelen.x, M.gelen.y, M.gelen.z), Kit.W(ex, ey, 0f), a.prepT); }
                }
            }
            // Bitiriş süresi hıza bağlı (2026-12-12, klip taraması bulgu 3, ATP videosu kare 7-9): oyuncu temastan 0,3-0,5 sn sonra
            // ittirip koşuya geçer. Sabit .55 sn'de ayaklar basık takip pozundayken gövde 5 m/s ile kayıyordu. Durağanken takip tam görünür.
            // Geri dönüş .9 → .75 sn (video kare 13-18: dönüş temastan .3-.5 sn önce tamam, uzun donuk bekleme yok).
            else if (k.Length > 0 && k != "serve_setup" && a.klipT < Mathf.Lerp(BITIR, BITIR_KOSU, Mathf.InverseLerp(1f, 4f, sur)))
            {   // temas sonrası bitiriş
                string ad = k == "idle_ready" || k == "ready_return" ? null : ServisKlip(Yedek(k, a.bh), servisSlice);
                if (vurdu && ad != null) uzanVurus = UzanSec(ad, vurusYer, Kit.W(a.gx, a.gy, 0f)); if (ad != null && uzanVurus != null) ad = uzanVurus;
                if (ad != null && durum.TryGetValue(ad, out st) && klip[ad].hitK >= 0)
                {
                    vurusta = true; kSure = KARISIM_VURUS;
                    if (vurdu || girisAd != ad || a.klipT + 1e-4f < vurusKlipT)
                    {
                        // Başlangıç anı: önceki kare aynı aileden bir hazırlıktaysa onun evresi (bekleme → temas payı), değilse düşüş.
                        var c = klip[ad]; float u = .5f; Klip o;
                        if (kaynakVar && !sSerbest && sSt != null && klip.TryGetValue(sSt.name, out o) && o.hitK > o.hold && o.hold > 0) u = Mathf.Clamp01((sT / POZ_SN - o.hold) / (o.hitK - o.hold));
                        Vector3 kok = Kit.W(a.gx, a.gy, 0f), top = vurdu ? vurusYer : kok + yerles + transform.localRotation * TemasNokta(ad);
                        if (vurdu && a.klipT > GIRIS * 2f && girisAd == ad && !GirisServis) { kolEk = Vector3.zero; }   // süren boş savurma topu karşıladı: klip baştan başlamaz
                        else VurusBasla(ad, Mathf.Lerp(c.hold, c.hitK, u) * POZ_SN, top, kok);
                    }
                    vurusKlipT = a.klipT; t = VurusAni(a.klipT, dtGercek);
                }
                else st = null;
            }
            if (!hazirlik) { hazirSt = null; parmakW = 0f; }   // hazırlık bitti: sonraki top birim dönüşten başlar
            if (!vurusta) { vurusKlipT = -1f; girisAd = null; uzanVurus = null; if (!hazirlik && !bekliyor) yerlesHedef = Vector3.zero; }
            if (st != null) Kaynak(false, st, t, kSure);
            else
            {   // serbest: fileye dönük hazır duruş (servisi karşılarken alçak karşılama duruşu) + hız ağırlığıyla ayak işi
                string ad = M.faz == Faz.Servis && k == "ready_return" ? karsiAd : macSonu && M.MacSonuT >= 0f && durum.ContainsKey("bekle_dik") ? "bekle_dik" : bekleAd;
                // Split step (2026-12-12, klip taraması + yasin'in ATP videosu): rakip vururken (Core a.split 1 → 0, 1/3 sn) oyuncu
                // yerindeyse split klibi oynar: küçük sıçrama, geniş iniş. Eskiden klip hiç oynamıyor, yalnız gövde 10 cm zıplıyordu.
                // 2026-12-23: sıçrama rakibin temasından SPLIT_ON sn önce başlar, havadaki an temasa denk gelir, iniş hemen sonra (gerçek
                // zamanlama); eskiden temasta başlıyor, iniş top yarı yoldayken geliyordu.
                var rk = taraf == 0 ? M.op : M.me; bool rakipServis = M.faz == Faz.Servis && M.Servisci == 1 - taraf && M.atisT >= 0f && taraf == 0;
                float kala = rakipServis ? Match.ATIS_IDEAL - M.atisT : M.topCanli && taraf == 0 ? rk.prepT : float.NaN;
                float sp = a.split > 0f ? SPLIT_TEPE + (1f - SPLIT_TEPE) * (1f - Mathf.Clamp01(a.split)) : kala >= 0f && kala < SPLIT_ON ? SPLIT_TEPE * (1f - kala / SPLIT_ON) : -1f;
                if (sp >= 0f && sur < SPLIT_HIZ && durum.TryGetValue("split", out st)) Kaynak(false, st, sp * st.length);
                else
                {
                    if (!durum.TryGetValue(ad, out st)) st = durum["idle_ready"];
                    Kaynak(true, st, zaman % Mathf.Max(.1f, st.length));
                }
            }
            bool kesildi = kesme || vitrin; if (kesme) { karisim = 0f; kesme = false; kesmeEgim = true; if (!donuk) yuruYaw = 0f; }   // servis kesmesinde oyuncu yer değiştirir: önceki pozdan karışım kesmenin ötesine taşınmaz (r210: raket bacaktan geçiyordu)
            if (karisim > 0f) karisim = Mathf.Max(0f, karisim - dtGercek);
            if (TurKlip != null && taraf == 0 && durum.TryGetValue(TurKlip, out st)) { Tekil(st, TurT); transform.localPosition = Kit.W(a.gx, a.gy, 0); transform.localRotation = Quaternion.Euler(0, yaw0, 0); return; }
            HamleBacak(hazirlik, vurusta, st, a, hazT, dt); Ornekle(); OmuzDon(hazirlik || vurusta ? st : null, t, dt); KokTasi(R0(yaw0 + yuruYaw), vurusta, t);

            // Split step ve hıza doğru eğilme: kutu sporcudaki ile aynı (PlayerView), üstel sönümle.
            float hedefHop = a.split > 0f ? Mathf.Sin(Mathf.PI * (1f - Mathf.Clamp01(a.split))) * (sur < SPLIT_HIZ ? 0f : .08f) : 0f;   // klip oynarken sıçramayı klip yapar
            hop += (hedefHop - hop) * (1f - Mathf.Exp(-30f * dt));
            // Yatış ivmeden (2026-12-23): gövde kalkışta gidişe, frende geriye yatar (denge: atan(a / g)); sabit koşuda öne eğim klipte.
            if (dt > 0f) { ivme += ((vW - oncekiHiz) / dt - ivme) * (1f - Mathf.Exp(-dt / .07f)); oncekiHiz = vW; }
            if (kesmeEgim) { ivme = Vector3.zero; oncekiHiz = vW; kesmeEgim = false; }
            var hedefEgim = Vector3.ClampMagnitude(vW * HIZ_EGIM + ivme * IVME_EGIM, EGIM_MAX) * (yuru ? .4f : 1f);
            egim += (hedefEgim - egim) * (1f - Mathf.Exp(-9f * dt));
            kokSimdi = Kit.W(a.gx, a.gy, 0f); YerlesSur(vurusta, a.klipT, dt, dtGercek);
            transform.localPosition = Kit.W(a.gx, a.gy, 0) + yerles + kokEk + new Vector3(0, hop + dikey, 0) + (vurusta ? ServisKalk(a.klipT) : Vector3.zero);
            float aci = egim.magnitude; var yuz = Quaternion.Euler(0, yaw0 + yuruYaw + (vitrin || sevincOniz ? VitrinDon : 0f), 0);
            transform.localRotation = aci > .01f ? Quaternion.AngleAxis(aci, Vector3.Cross(Vector3.up, egim / aci)) * yuz : yuz;
            if (vurdu && vurusta) { temasBekle = true; if (taraf == 0) M.GirisYaz(dtGercek + Mathf.Max(0f, girisSure - girisT)); }   // ses, titreşim ve tutuş raketin gerçek temas karesinde (Core/VurusHis.cs)
            ServisOturt();
            if (vurusta) KolErisim(dtGercek, temasKlipT >= 0f && a.klipT <= temasKlipT + 1e-4f); else kolEk = Vector3.zero;
            servisTemas = false; TopTut = temasBekle && vurusta && !GirisServis; if (temasBekle && girisT >= girisSure) { temasBekle = false; servisTemas = vurusta && GirisServis; if (vurusta) { TemasTut(a.klipT); TemasUzak = (RaketKafa - sonVurusYer - TemasEk).magnitude; TemasSay++; } }
            if (!vitrin && !sevincOniz) AyakKilitle(dt, kesildi);
            if (vitrin || sevincOniz) { TopMod = 0; CepVar = false; } else Rutin(M, dt);
            if (!vitrin) { Sevinc(dtGercek); Uzgun(dt); BasTakip(M, a, dtGercek); }
        }

        // ---------- Servis rutini (2026-12-19, yasin "Önerilen paket"; zaman Core/Match.cs SEKTIR_SURE notunda) ----------
        // Kliplerde sektirme ve cepten top yok (yeni klip Blender hattı ister); sevinçlerdeki gibi prosedüreldir: klip örneklendikten
        // sonra sol kol iki kemikli IK ile hedefe gider (dirsek klibin büküm düzleminde kalır), göğüs hafifçe eğilir. Raket hep sağ
        // elde, sağ kola dokunulmaz. Top görünümü BallView.ElTop'ta: TopMod 1 iken ana top TopPos'ta çizilir (elde, sektirirken,
        // atışın ilk ATIS_KARIS sn'sinde elden Core yoluna geçerken); CepVar iken ikinci top (cepten çıkan) CepPos'ta.
        //  Sektirme: 2026-12-23'ten beri RutinSektir (aşağıda) ve Core/ServisRutini.cs; rakibe göre değişen rutin, gerçek
        //  sektirme fiziği. Dokununca atış hemen başlar; top havadaysa atışın başında bulunduğu yerden Core yoluna geçer. Online'da yok.
        //  Cepten top (Core CepT, HATA_SURE içinde): CP_GIT'e kadar sol el sol şort cebine (kalçanın 9 cm yanı, 10 cm altı) gider,
        //  CP_AL'da top elde görünür, sonra el gövdenin önüne gelir; servis kesmesi sahneyi bitirir.
        //  İçten geçme (yasin kuralı): her karede avuç, ön kol ortası ve top yaklaşık gövde kapsüllerine (Bosluk) ölçülür; en dar
        //  boşluk RutinOlcum'da birikir, ekran turu rapor.txt'ye yazar (EkranTuru "servis_rutini icten").
        public const float ATIS_KARE = 5f, ATIS_KARIS = .2f, CP_GIT = .45f, CP_AL = .5f, EL_OLCEK = .62f;
        public int TopMod { get; private set; }
        public int Taraf { get { return taraf; } }
        public float SektirU { get; private set; } = float.NaN;   // sektirme evresi 0–1 (yoksa NaN), ekran turu kareyi buna göre çeker
        public Vector3 TopPos { get; private set; }
        public bool CepVar { get; private set; }
        public Vector3 CepPos { get; private set; }
        public static float SkEl = 9f, SkKol = 9f, SkTop = 9f, CpEl = 9f, CpKol = 9f;   // en dar boşluk (m), ekran turu sıfırlar ve okur
        public static string SkEn = "", CpEn = ""; public string CepIz = "";
        float sektirT; Transform pelvis, sp3, boyun, thL, thR, clL, clR, ftL, ftR; bool rutinArandi;

        Vector3 Avuc() { return elL.position + (elL.position - onL.position).normalized * .07f; }
        public Vector3 AvucPos { get { return elL != null && onL != null ? Avuc() : transform.position; } }

        void Rutin(Match M, float dt)
        {
            TopMod = 0; CepVar = false; SektirU = float.NaN; if (EkranOlcum) CepIz = "dal yok (faz " + M.faz + ", servisci " + M.Servisci + ", CepT " + M.CepT.ToString("0.00") + ")";
            KemikBul();
            if (ustL == null || onL == null || elL == null) return;
            if (!rutinArandi)
            {
                rutinArandi = true; pelvis = Bul("pelvis"); sp3 = Bul("spine_03"); boyun = Bul("neck_01"); thL = Bul("thigh_l"); thR = Bul("thigh_r");
                clL = Bul("calf_l"); clR = Bul("calf_r"); ftL = Bul("foot_l"); ftR = Bul("foot_r");
            }
            bool servisci = M.Servisci == taraf;
            Vector3 f = transform.forward, r = transform.right, u = Vector3.up;

            // Cepten ikinci top: ilk servis hatasının arasında servisçi
            float cep = M.CepT;
            if (servisci && !float.IsNaN(cep) && thL != null && thR != null)
            {
                float c = Mathf.Clamp01(cep / Match.HATA_SURE);
                // Cep (2026-12-22, ekran turu r159: el uyluk kapsülüne 5,7 cm giriyordu): sol yan gövdenin kök yönünden (−right), cep
                // kalça merkezinin 20 cm solunda (uyluk yüzeyi ~17 cm + avuç), 12 cm aşağıda; el cebin dış yüzüne değer, içine girmez.
                Vector3 sol = -r, on_ = f, P = pelvis != null ? pelvis.position : (thL.position + thR.position) * .5f;
                Vector3 cebi = P + sol * .23f + on_ * .03f - u * .08f;   // r203: .20 ile tur boyunca en dar −1,3 cm (yaklaşık kapsül), .23 pay bırakır
                Vector3 one = P + on_ * .32f + sol * .14f + u * .12f;
                Vector3 h0 = Avuc();
                // yol düz çizgi değil, dışa yay: önden cebe giden el uyluğun önünden geçmesin (r183: en dar −7,1 cm, uyluk)
                float g1 = Duz(.15f, CP_GIT, c), g2 = Duz(.55f, 1f, c);
                Vector3 hedef = c < CP_GIT ? Vector3.Lerp(h0, cebi, g1) + sol * (.12f * Mathf.Sin(Mathf.PI * g1)) : c < .55f ? cebi : Vector3.Lerp(cebi, one, g2) + sol * (.08f * Mathf.Sin(Mathf.PI * g2));
                KolIK(hedef);
                if (c >= CP_AL) { CepVar = true; CepPos = Avuc() + sol * .01f + on_ * .02f; }
                if (EkranOlcum) { string e_; CepIz = "h0 " + Yerel(h0) + " cep " + Yerel(cebi) + " el " + Yerel(Avuc()) + " c " + c.ToString("0.00") + " el-hedef " + ((Avuc() - hedef).magnitude * 100f).ToString("0.0") + " cm, el-başlangıç " + ((Avuc() - h0).magnitude * 100f).ToString("0.0") + " cm, boşluk " + (Bosluk(Avuc(), .04f, out e_) * 100f).ToString("0.0") + " cm " + e_; }
                RutinOlc(false, CepVar ? CepPos : Vector3.zero, CepVar);
                return;
            }

            if (GirisServis && servisci && (temasBekle || servisTemas)) { TopMod = 1; TopPos = temasBekle ? AtisTop(atisSonT + girisT, atisHedef) + servisEk * Duz(0f, 1f, girisT / girisSure) : sonVurusYer; return; }   // servis vuruldu, raket topa gidiyor
            if (M.faz != Faz.Servis || !servisci || !M.ServisHazir) { sektirT = 0f; return; }
            if (M.TopElde)
            {
                RutinSektir(M, dt);
                RutinOlc(true, TopPos, true);
                return;
            }
            sektirT = 0f; benKes = -1;
            if (M.atisT >= 0f)
            {   // atış: top avuçta kalkar, ATIS_BIRAK'ta çıkar, raketin temas noktasına uçar (AtisTop, SporcuView.Temas.cs)
                Vector3 h = AtisHedef(taraf == 0 ? M.me : M.op, servisAd);
                atisSonT = M.atisT; atisHedef = h; atisPlan = M.AtisPlan; TopMod = 1; TopPos = AtisTop(M.atisT, h); if (M.atisT >= ATIS_BIRAK) { sonSerbest = false; sonTop = TopPos; }
            }
            else sonSerbest = false;
        }

        // Servis rutini sektirmesi (2026-12-23, Core/ServisRutini.cs; yasin: "şu an top sektirirken elinde top kalıyor gibi
        // görünüyor"). Eski döngüde top 0,55 sn'nin yalnız 0,25 sn'sinde serbestti; el topla 18 cm iniyor, topu yarı yolda
        // karşılıyordu, benim servisimde 0,5 sn de elde bekliyordu. Şimdi her sektirme: ITIS sn el topu ~10 cm bastırır ve bırakır,
        // top yerçekimiyle iner, sekme katsayısıyla zeminden ele döner (serbest ~0,5–0,6 sn), el yakalama noktasında bekler.
        // Sektirme sütunu gövdenin önünde ve sol ayağın dışında: arkadan bakan oyun kamerasında gövde topu saklamasın.
        // Rakip: Core'un RakipRutinT saati ve rakibin rutini (Kadro). Ben: kaç kez sektireceğim Core'dan (BenSektir: 0 = düz),
        // saati bu görünüm tutar; rutin biter de parmağımı hâlâ beklersem BEN_YENIDEN sn sonra iki kez daha sektiririm.
        public const float SK_SUTUN_ON = .30f, SK_SUTUN_SOL = .22f, SK_BASTIR = .10f;   // r216 Yayın: .12'de top yerde sarı ayakkabıyla karışıyordu
        public int SektirK { get; private set; } = -1;          // kaçıncı sektirme (yoksa -1)
        public string SektirEvre { get; private set; } = "";   // itis / inis / cikis / donus / tut (ekran turu)
        public float SerbestU { get; private set; } = float.NaN; // serbest uçuşun 0–1 evresi
        int benKes = -1, benN; Vector3 sonTop; bool sonSerbest;
        void RutinSektir(Match M, float dt)
        {
            SektirK = -1; SektirEvre = "tut"; SerbestU = float.NaN; sonSerbest = false;
            Rutin rt; int n; float t;
            if (!M.Sektirir) { TopMod = 1; TopPos = Avuc(); return; }
            if (taraf == 0)
            {
                rt = ServisRutini.BEN;
                if (benKes != M.Kesme) { benKes = M.Kesme; sektirT = 0f; benN = M.BenSektir; }
                sektirT += dt;
                if (sektirT > ServisRutini.SureN(benN, rt.bel, 0f) + ServisRutini.BEN_YENIDEN) { sektirT = 0f; benN = 2; }
                n = benN; t = sektirT;
            }
            else { rt = M.RakipRutin; n = rt.Sayi(M.IkinciServis); t = M.RakipRutinT; }
            float S = ServisRutini.Sektirme(rt.bel), Tf = ServisRutini.Serbest(rt.bel), T1 = ServisRutini.Inis(rt.bel);
            if (float.IsNaN(t) || n <= 0 || t >= n * S + ServisRutini.DONUS) { TopMod = 1; TopPos = Avuc(); return; }
            Vector3 f = transform.forward, r = transform.right, u = Vector3.up;
            Vector3 h0 = Avuc();
            float zem = transform.position.y + Ball.R * BallView.GORSEL_K * EL_OLCEK;
            Vector3 ayak = ftL != null ? ftL.position : transform.position - r * .15f;
            Vector3 K = ayak + f * SK_SUTUN_ON - r * SK_SUTUN_SOL; K.y = zem;            // topun zemine değdiği yer
            Vector3 R = K - f * .04f; R.y = zem + rt.bel;                                  // bırakış (bel)
            Vector3 C = R + u * SK_BASTIR;                                                 // yakalama: el topu buradan bastırıp R'de bırakır
            int k = Mathf.Min(n - 1, (int)(t / S)); float tau = t - k * S;
            // eğilme: ilk itişte gelir, dönüşte gider
            float w = Duz(0f, .15f, t) * (1f - Duz(n * S, n * S + ServisRutini.DONUS, t));
            if (gogus != null) gogus.rotation = Quaternion.AngleAxis(rt.egil * w, r) * gogus.rotation;
            SektirK = k; SektirU = Mathf.Clamp01(tau / S);
            if (t >= n * S)
            {   // son yakalamadan sonra el topu göğüs önüne getirir
                SektirEvre = "donus"; KolIK(Vector3.Lerp(C, h0, Duz(0f, ServisRutini.DONUS, t - n * S)));
                TopMod = 1; TopPos = Avuc(); return;
            }
            if (tau < ServisRutini.ITIS)
            {   // itiş: ilkinde göğüs önünden, sonrakilerde yakalama noktasından bırakışa
                SektirEvre = "itis"; Vector3 A = k == 0 ? h0 : C;
                KolIK(Vector3.Lerp(A, R, Duz(0f, ServisRutini.ITIS, tau)));
                TopMod = 1; TopPos = Avuc(); return;
            }
            float uu = tau - ServisRutini.ITIS; SerbestU = Mathf.Clamp01(uu / Tf);
            // el: bırakınca biraz izler, yakalama noktasına çıkıp topu bekler
            KolIK(Vector3.Lerp(R, C, Duz(.25f, .8f, SerbestU)));
            Vector3 el = Avuc();
            float y = zem + ServisRutini.Yukseklik(uu, rt.bel, rt.bel, rt.bel + SK_BASTIR);
            Vector3 q = uu < T1 ? Vector3.Lerp(R, K, uu / T1) : Vector3.Lerp(K, C, (uu - T1) / Mathf.Max(1e-4f, Tf - T1)); q.y = y;
            if (uu > T1) q = Vector3.Lerp(q, el, Duz(.8f, 1f, SerbestU));   // son anda gerçek avuca (IK erişimi kırpmış olabilir)
            SektirEvre = uu < T1 ? "inis" : "cikis";
            TopMod = 1; TopPos = q; sonTop = q; sonSerbest = true;
        }

        string Yerel(Vector3 w) { var v = transform.InverseTransformPoint(w); return "(" + v.x.ToString("0.00") + "," + v.y.ToString("0.00") + "," + v.z.ToString("0.00") + ")"; }

        // İki kemikli IK: sol avuç hedefe; dirsek şimdiki büküm düzleminde (klibin dirsek yönü korunur), erişim dışı hedef kırpılır.
        void KolIK(Vector3 avucHedef)
        {
            Vector3 S = ustL.position, E = onL.position, H = elL.position;
            Vector3 hedef = avucHedef - (H - E).normalized * .07f;   // avuçtan bileğe
            float l1 = (E - S).magnitude, l2 = (H - E).magnitude; if (l1 < 1e-4f || l2 < 1e-4f) return;
            Vector3 d = hedef - S; float L = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) + .01f, l1 + l2 - .005f);
            Vector3 dn = d.sqrMagnitude > 1e-8f ? d.normalized : -Vector3.up;
            Vector3 kut = Vector3.ProjectOnPlane(E - S, dn); if (kut.sqrMagnitude < 1e-8f) kut = Vector3.ProjectOnPlane(-transform.right - Vector3.up, dn);
            kut.Normalize();
            float ca = Mathf.Clamp((l1 * l1 + L * L - l2 * l2) / (2f * l1 * L), -1f, 1f), sa = Mathf.Sqrt(1f - ca * ca);
            Vector3 E2 = S + dn * (l1 * ca) + kut * (l1 * sa);
            KemikYon(ustL, onL, (E2 - S).normalized, 1f);
            KemikYon(onL, elL, (S + dn * L - onL.position).normalized, 1f);
        }

        // Yaklaşık gövde kapsülleri (gövde, boyun, uyluk, baldır; yarıçaplar MakeHuman tenisçi ölçüsüne yakın, ölçülmüş değil).
        // Dönüş: noktanın en yakın kapsül yüzeyine uzaklığı eksi kendi yarıçapı (negatif = içinde).
        float Bosluk(Vector3 p, float rp, out string en)
        {
            float b = 9f; en = "";
            Seg(p, rp, pelvis, sp3, .14f, "govde", ref b, ref en); Seg(p, rp, sp3, boyun, .13f, "gogus", ref b, ref en);
            Seg(p, rp, thL, clL, .075f, "uyluk_l", ref b, ref en); Seg(p, rp, thR, clR, .075f, "uyluk_r", ref b, ref en);
            Seg(p, rp, clL, ftL, .05f, "baldir_l", ref b, ref en); Seg(p, rp, clR, ftR, .05f, "baldir_r", ref b, ref en);
            return b;
        }
        static void Seg(Vector3 p, float rp, Transform a, Transform c, float rs, string ad, ref float b, ref string en)
        {
            if (a == null || c == null) return;
            Vector3 A = a.position, ab = c.position - A; float t = ab.sqrMagnitude > 1e-8f ? Mathf.Clamp01(Vector3.Dot(p - A, ab) / ab.sqrMagnitude) : 0f;
            float d = (p - (A + ab * t)).magnitude - rs - rp; if (d < b) { b = d; en = ad; }
        }
        void RutinOlc(bool sektir, Vector3 top, bool topVar)
        {
            if (!EkranOlcum) return;
            string e1, e2, e3 = "";
            float el = Bosluk(Avuc(), .04f, out e1), kol = Bosluk((onL.position + elL.position) * .5f, .035f, out e2);
            float tp = topVar ? Bosluk(top, Ball.R * BallView.GORSEL_K * EL_OLCEK * .5f, out e3) : 9f;
            if (sektir) { if (el < SkEl) { SkEl = el; SkEn = "el " + e1; } if (kol < SkKol) SkKol = kol; if (tp < SkTop) { SkTop = tp; SkEn += " top " + e3; } }
            else { if (el < CpEl) { CpEl = el; CpEn = "el " + e1; } if (kol < CpKol) { CpKol = kol; CpEn += " kol " + e2; } }
        }
        public static bool EkranOlcum;

        // Baş topu izler (2026-12-13, yasin: "oynanış hareketler vuruşlar animasyonlar tenis ... uygun olmalı"): klipler başı
        // gövdeyle birlikte ileri bakar bırakıyordu; gerçek oyuncu topu gözüyle temasa kadar izler, servis atışında yukarı bakar.
        // Klip örneklendikten sonra (Ornekle → anim.Sample, durumlar kapalı: Animation sonradan ezmez) baş kemiğine ek dönüş
        // uygulanır. Fark klibin o anki baş yönünden ölçülür (gövde vuruşta 90° dönmüşken bile baş aşırı dönmez): yatay ±BAS_YAW,
        // dikey −BAS_ASAGI..+BAS_YUKARI, BAS_W ağırlıkla (klibin kendi baş hareketi kalır). Top arkadaysa (|fark| > BAS_ARKA) ya da
        // ölüyse bakış rakibe döner. Baş kemiğinin "ileri" ekseni ilk karede (hazır duruş, fileye dönük) gövdenin ileri yönünden
        // okunur. Üstel süzgeç (BAS_SUZ): titremez.
        // Sayı sonu tepkisi (2026-12-13, yasin: "sayılar arası animasyonlar"): kliplerde sevinç yok (yeni klip için Blender hattı
        // kurulmalı), tepkiler prosedüreldir: kemiklere klip örneklendikten sonra dünya yönüyle ek dönüş (FromToRotation; FBX ekseni
        // ne gelirse gelsin aynı poz, kemik yoksa sessizce atlanır). Sayıyı kaybeden başını öne eğer.
        // Sevinç hareketleri (2026-12-17, yasin: "sayı olduktan sonra yine sevinç hareketi olsun ve bunu coinle alabilsin"): eskiden
        // yalnız büyük sayıda (ace, kazanan, oyun / set) sol kol yumruğu vardı. Şimdi her kazanılan sayıda kazanan SEVINC_SURE
        // boyunca sevinir; Core aynı sayı arasını Match.SEVINC_SURE tutar ve sonra servise keser (yürüyüş yok), hareket kesmeden
        // önce biter. Benim oyuncum dükkandan alınan hareketi yapar (Kayit Kategori.Sevinc; sevinc = sırası), rakip hep yumruk.
        // Benimki kameraya döner (SEVINC_DON; kamera arkamda, sırtım görünmesin), rakip zaten kameraya bakar. Altı hareket, hepsi
        // gövde, iki kol ve baş birlikte (tek uzuv kalas pozu değil); raket hep sağ elde kalır:
        //  0 Yumruk (baştan): sol kol yumruk sıkar, bir kez pompalar, göğüs hafif geride.
        //  1 Selam: sol kol yanda yukarıda, ön kol tribünlere sallanır, baş yukarı.
        //  2 Raket selamı: raket kolu başın üstüne, raket göğe; iki kez kaldırır.
        //  3 Hadi: iki kol önde bükük, yumruklar göğüs hizasında iki kez aşağı çakar, göğüs öne (tenisteki "hadi" bağırışı).
        //  4 Raket çevirme: raket önde bel hizasında, elde iki tur döner, baş rakete bakar.
        //  5 Zafer: iki kol V şeklinde havada, küçük sıçrayış, baş yukarı.
        // Maç sonu (2026-12-17, yasin: "maç sonunda da bir sevinç olacak"): maçı bitiren sayıda (Ev.MacSonu) kazanan önce kendi
        // hareketini (SEVINC_SURE), ardından Zafer'i (iki kol V, sıçrayış) yapar; Core arayı Match.MAC_SONU_SURE tutar. Kaybeden
        // aynı süre başı önde kalır. Maç bitince (Faz.Bitti) benimki kameraya dönük kalır.
        // Maç sonu çekimi (2026-12-22, Game/SonCekim.cs): kamera artık yakından bakar. (1) İkisi de "dik" bekleme duruşuna geçer: alçak
        // hazır duruşta (dizler bükük) kollar havada yakından garip dururdu. (2) İkinci hareket çekim planıyla birlikte başlar ve maç
        // sonu ekranı gelene kadar sürer (kollar inip kalmaz); kariyer finalinde üçüncü hareket seyirciye selamdır
        // (SonCekim.Hareket). (3) Kaybeden, maç sonu ekranı açıkken de başı ve göğsü önde kalır; kaybettiysem kameraya dönmem.
        // Menü önizlemesi: sevincDongu ≥ 0 iken o hareket döngüde (arada DONGU_ARA sn duruş), oyuncu dönmez.
        // Yürüyüş: YURU_DON m/s üstü gidişte dönülür; yön farkı YURU_ESIK'in altındaysa (fileye doğru kısa adım) dönülmez.
        const float YURU_DON = .7f, YURU_ESIK = 35f, YURU_DON_HIZ = 300f, UZGUN_SURE = 1.3f;
        public const int SEVINC_N = 6; public const float SEVINC_SURE = 1.1f, SEVINC_DON = 165f, SEVINC_DON_HIZ = 720f, DONGU_ARA = .7f;
        public int sevinc, sevincDongu = -1;
        bool macSonu; float yuruYaw, uzgunT, sevT = -1f, donguT, sevBas, sevBasW, sonT = -1f; int sevTur, sonKesme = -1, sonDongu = -1;
        bool kolArandi; Transform ustL, onL, elL, ustR, onR, elR, gogus;
        bool Donuk(Match M) { return taraf == 0 && sevincDongu < 0 && (sevT >= 0f && M.faz == Faz.Ara || macSonu && M.faz == Faz.Bitti && M.skor.MacKazanan == 0); }
        void Tepki(Match M, Athlete a, float dt)
        {
            if (macSonu && M.MacSonuT >= 0f)
            {   // maç sonu: hareketin saati çekiminkiyle aynı (kesme ile hareket değişimi aynı karede); geçilirse kaldığı hareket biter
                if (M.faz == Faz.Bitti && sonSure > M.MacSonuT) sonSure = M.MacSonuT;
                if (sevT >= 0f && M.faz == Faz.Ara) sevT = M.MacSonuT - dt;
            }
            if (sevT >= 0f) { sevT += dt; if (sevT > (macSonu ? sonSure + SON_INIS : SEVINC_SURE)) sevT = -1f; }
            if (uzgunT > 0f) uzgunT -= dt;
            if (M.Kesme != sonKesme) { sonKesme = M.Kesme; sevT = -1f; uzgunT = 0f; yuruYaw = 0f; macSonu = false; }   // servis kesmesi: hareket biter, fileye dönük
            if (M.t == sonT) return;   // maç durmuşken (menü) aynı olay tamponu her karede yeniden işlenmesin
            sonT = M.t;
            bool sayi = false, mac = false; int kim = -1;
            for (int i = 0; i < M.evN; i++) { if (M.ev[i].tip == Ev.Sayi) { sayi = true; kim = M.ev[i].taraf; } else if (M.ev[i].tip == Ev.MacSonu) mac = true; }
            if (!sayi) return;
            macSonu = mac; if (mac) { sonSure = M.MacSonuSure; sonFinal = M.o.final && kim == 0; }
            if (kim == taraf) { sevT = 0f; sevTur = taraf == 0 ? Mathf.Clamp(sevinc, 0, SEVINC_N - 1) : 0; }
            else uzgunT = mac ? 600f : UZGUN_SURE;   // maç sonunda servis kesmesine (yeni maç) kadar
        }
        const float SON_INIS = .3f;   // maç sonu ekranı açılırken kollar iner
        float sonSure, uzgunW; bool sonFinal;
        void KemikBul()
        {
            if (kolArandi) return;
            kolArandi = true; ustL = Bul("upperarm_l"); onL = Bul("lowerarm_l"); elL = Bul("hand_l"); ustR = Bul("upperarm_r"); onR = Bul("lowerarm_r"); elR = Bul("hand_r");
            gogus = Bul("spine_03"); if (gogus == null) gogus = Bul("spine_02");
        }
        void Uzgun(float dt)
        {   // maçı kaybeden: göğüs 9° öne düşer (baş BasTakip'te)
            uzgunW = macSonu && uzgunT > 0f ? Mathf.Min(1f, uzgunW + dt * 1.6f) : 0f; if (uzgunW <= 0f) return;
            KemikBul(); if (gogus != null) gogus.rotation = Quaternion.AngleAxis(9f * Duz(0f, 1f, uzgunW), transform.right) * gogus.rotation;
        }
        void Sevinc(float dtGercek)
        {
            sevBasW = 0f; if (raketKok != null) raketKok.localRotation = raketRot;
            int tur; float t, sure = SEVINC_SURE; bool kesik = false, atla = false;
            if (sevincDongu >= 0)
            {
                if (sevincDongu != sonDongu) { sonDongu = sevincDongu; donguT = 0f; }
                donguT += dtGercek; tur = Mathf.Clamp(sevincDongu, 0, SEVINC_N - 1); t = donguT % (SEVINC_SURE + DONGU_ARA);
                if (t > SEVINC_SURE) return;
            }
            else
            {
                sonDongu = -1; if (sevT < 0f) return; tur = sevTur; t = sevT;
                if (macSonu)
                {   // maç sonu: kendi hareketi, Zafer, finalde selam; sınırlar çekim planlarıyla aynı
                    bool selam = sonFinal && sonSure >= SonCekim.SELAM; int sira = t < SEVINC_SURE ? 0 : selam && t >= SonCekim.SELAM ? 2 : 1; float bas0 = sira == 0 ? 0f : sira == 1 ? SEVINC_SURE : SonCekim.SELAM;
                    sure = (sira == 0 ? SEVINC_SURE : sira == 1 && selam ? SonCekim.SELAM : sonSure + SON_INIS) - bas0;
                    kesik = taraf == 0 && sira < (selam ? 2 : 1); atla = taraf == 0 && sira > 0;   // rakibin iki hareketi aynı planda: orada yumuşak geçiş kalır
                    tur = SonCekim.Hareket(sevTur, sira); t -= bas0;
                }
            }
            KemikBul();
            if (ustL == null || onL == null || elL == null) return;
            bool sagVar = ustR != null && onR != null && elR != null;
            // Maç sonunda hareketler kesmede değişir: inen kol ve raket yüzün önünden geçiyordu (ekran turu r180: raket boğazı gövdeye
            // değdi, SE 1,05 sn). Kesmeye giden hareket inmez, kesmeden sonraki ilk karede yeni pozdadır; aradaki yol ekranda yoktur.
            float w = Mathf.Min(atla ? 1f : Duz(0f, .18f, t), kesik ? 1f : 1f - Duz(sure - .3f, sure, t));
            float ti = t * SEVINC_SURE / sure;   // uzun tutulan selamda sallama aynı sayıda, daha ağır
            Vector3 f = transform.forward, r = transform.right, u = Vector3.up;
            sevBasW = w;
            switch (tur)
            {
                case 1:   // selam: kol yanda yukarıda, ön kol tribüne sallanır
                {
                    float dalga = Mathf.Sin(Mathf.Clamp01((ti - .15f) / .8f) * Mathf.PI * 5f) * 28f;
                    KemikYon(ustL, onL, (-r * .8f + u * .5f + f * .3f).normalized, w);
                    KemikYon(onL, elL, Quaternion.AngleAxis(dalga, f) * (u * .95f - r * .1f + f * .2f).normalized, w);
                    sevBas = 12f; break;
                }
                case 2:   // raket selamı: raket kolu başın üstünde, iki kez kaldırır
                {
                    if (!sagVar) goto default;
                    float pompa = Mathf.Sin(Mathf.Clamp01((ti - .25f) / .6f) * Mathf.PI * 4f) * 10f;
                    KemikYon(ustR, onR, Quaternion.AngleAxis(-pompa, r) * (u * .85f + r * .35f + f * .3f).normalized, w);
                    KemikYon(onR, elR, (u * .95f + f * .2f + r * .1f).normalized, w);
                    KemikYon(ustL, onL, (-r * .45f - u * .8f + f * .25f).normalized, w * .6f);
                    sevBas = 20f; break;
                }
                case 3:   // hadi: iki kol önde bükük, yumruklar iki kez aşağı çakar
                {
                    float cak = Mathf.Abs(Mathf.Sin(Mathf.Clamp01((t - .2f) / .7f) * Mathf.PI * 2f)) * 14f;
                    if (gogus != null) gogus.rotation = Quaternion.AngleAxis(8f * w, r) * gogus.rotation;
                    KemikYon(ustL, onL, Quaternion.AngleAxis(cak, r) * (-r * .5f - u * .55f + f * .6f).normalized, w);
                    KemikYon(onL, elL, (f * .45f + u * .85f + r * .2f).normalized, w);
                    if (sagVar)
                    {
                        KemikYon(ustR, onR, Quaternion.AngleAxis(cak, r) * (r * .5f - u * .55f + f * .6f).normalized, w);
                        KemikYon(onR, elR, (f * .45f + u * .85f - r * .2f).normalized, w);
                    }
                    sevBas = 5f; break;
                }
                case 4:   // raket çevirme: raket önde, elde iki tur
                {
                    if (!sagVar) goto default;
                    KemikYon(ustR, onR, (-u * .7f + f * .55f + r * .35f).normalized, w);
                    KemikYon(onR, elR, (f * .92f + u * .3f + r * .1f).normalized, w);
                    // Raket gerçekteki gibi gevşeyen elin içinde, sapının ekseninde döner (2026-12-22). Eskiden el kemiği dönüyordu: bilek
                    // burulup inceliyor, ön kolu kesiyordu (ekran turu r186, .44 sn); uzaktan görünmüyordu, yakın çekimde görünür.
                    float tur2 = 720f * Duz(.2f, .9f, t);   // 720 = tam iki tur: iniş başlarken raket yine eski açısında (sıçrama yok)
                    if (raketKok != null) raketKok.localRotation = raketRot * Quaternion.AngleAxis(tur2, Vector3.forward);
                    KemikYon(ustL, onL, (-r * .45f - u * .8f + f * .2f).normalized, w * .5f);
                    sevBas = -12f; break;
                }
                case 5:   // zafer: iki kol V, küçük sıçrayış
                {
                    float acil = sure > SEVINC_SURE ? 5f * Mathf.Sin(Mathf.PI * 2f * Mathf.Max(0f, t - .62f)) : 0f;   // uzun tutuşta kollar hafif açılıp kapanır (donuk poz değil)
                    KemikYon(ustL, onL, Quaternion.AngleAxis(acil, f) * (-r * .5f + u * .85f + f * .15f).normalized, w);
                    KemikYon(onL, elL, (-r * .2f + u * .97f + f * .05f).normalized, w);
                    if (sagVar)
                    {
                        KemikYon(ustR, onR, Quaternion.AngleAxis(-acil, f) * (r * .5f + u * .85f + f * .15f).normalized, w);
                        KemikYon(onR, elR, (r * .2f + u * .97f + f * .05f).normalized, w);
                    }
                    float zipla = .14f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - .2f) / .42f));
                    transform.localPosition += new Vector3(0f, zipla * w, 0f);
                    sevBas = 25f; break;
                }
                default:   // 0 yumruk: üst kol dışa-öne, dirsek bükük, ön kol dik, bir kez aşağı pompalar, göğüs hafif geride
                {
                    float pompa = Mathf.Sin(Mathf.Clamp01((t - .3f) / .35f) * Mathf.PI) * 18f;
                    if (gogus != null) gogus.rotation = Quaternion.AngleAxis(-7f * w, r) * gogus.rotation;
                    KemikYon(ustL, onL, Quaternion.AngleAxis(pompa, r) * (-r * .55f + u * .3f + f * .4f).normalized, w);
                    KemikYon(onL, elL, (u * .92f + f * .25f - r * .12f).normalized, w);
                    sevBas = 15f; break;
                }
            }
        }
        static void KemikYon(Transform b, Transform cocuk, Vector3 hedef, float w)
        {
            Vector3 d = cocuk.position - b.position; if (d.sqrMagnitude < 1e-8f) return;
            b.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(d.normalized, hedef), w) * b.rotation;
        }

        const float BAS_YAW = 55f, BAS_YUKARI = 45f, BAS_ASAGI = 30f, BAS_ARKA = 120f, BAS_W = .7f, BAS_SUZ = 10f;
        Transform bas; bool basArandi; float basYaw, basPitch; Vector3 basEksen;
        void BasTakip(Match M, Athlete a, float dt)
        {
            if (!basArandi) { basArandi = true; bas = Bul("head"); if (bas != null) basEksen = Quaternion.Inverse(bas.rotation) * transform.forward; }
            if (bas == null) return;
            var o = taraf == 0 ? M.op : M.me;
            Vector3 hedef = TopMod == 1 ? TopPos : M.topCanli || M.faz == Faz.Servis ? Kit.W(M.b.x, M.b.y, M.b.z) : Kit.W(o.gx, o.gy, 1.6f);   // servis rutini: elde / sektirilen top
            Vector3 up = transform.up, f = bas.rotation * basEksen, d = hedef - bas.position;
            Vector3 fy = Vector3.ProjectOnPlane(f, up), dy = Vector3.ProjectOnPlane(d, up);
            if (fy.sqrMagnitude < 1e-6f || dy.sqrMagnitude < 1e-6f) return;
            float yaw = Vector3.SignedAngle(fy, dy, up);
            float pitch = Mathf.Atan2(Vector3.Dot(d, up), dy.magnitude) * Mathf.Rad2Deg - Mathf.Atan2(Vector3.Dot(f, up), fy.magnitude) * Mathf.Rad2Deg;
            if (Mathf.Abs(yaw) > BAS_ARKA) { yaw = 0f; pitch = 0f; }
            if (uzgunT > 0f) { yaw = 0f; pitch = -BAS_ASAGI; }   // sayıyı kaybeden: başı öne eğik, kortta bakar (Tepki)
            if (sevBasW > 0f) { yaw = Mathf.Lerp(yaw, 0f, sevBasW); pitch = Mathf.Lerp(pitch, sevBas, sevBasW); }   // sevinç: baş hareketle birlikte
            yaw = Mathf.Clamp(yaw, -BAS_YAW, BAS_YAW); pitch = Mathf.Clamp(pitch, -BAS_ASAGI, BAS_YUKARI);
            float k = dt > 0f ? 1f - Mathf.Exp(-BAS_SUZ * dt) : 0f;
            basYaw += (yaw - basYaw) * k; basPitch += (pitch - basPitch) * k;
            Vector3 sag = Vector3.Cross(up, fy.normalized);
            bas.rotation = Quaternion.AngleAxis(basYaw * BAS_W, up) * Quaternion.AngleAxis(-basPitch * BAS_W, sag) * bas.rotation;
        }
    }
}
