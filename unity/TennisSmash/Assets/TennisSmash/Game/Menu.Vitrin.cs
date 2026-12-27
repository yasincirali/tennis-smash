// Dükkan ve Oyuncum'un sahnesi ve kart görselleri (2026-12-26, yasin: "skin kısmı daha göze hitap eder olmalı, burada yine diğer
// oyunları düşün best practiceleri uygula"). Yöntem (kaynaklar tool/skin/README.md): ürün büyük ve ışıklı, oyuncunun kendi üstünde;
// seçince kamera parçaya yaklaşır ve oyuncu bir tur döner (maçta sırt görünür); parmakla çevrilir. Takım tek dokunuşla bütün alınır:
// fiyat eksik parçaların toplamıdır, indirim ve süre yok. Hareket Azalt'ta dönüş ve kamera geçişi yok, parmakla çevirme sürer.
using TennisSmash.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace TennisSmash.Game
{
    public partial class Menu
    {
        bool Sahneli { get { return Durum == Ekran.Oyuncum || Durum == Ekran.Dukkan; } }
        // Takım sahne renkleri (Katalog.T sırası); takımsız parçada sınıf rengi.
        static readonly Color[] TAKIM_RENK = { Kit.Hex("#3F8F68"), Kit.Hex("#D8693A"), Kit.Hex("#7B4FD0"), Kit.Hex("#E8774A"), Kit.Hex("#E8508F"), Kit.Hex("#FF5A1F"), Kit.Hex("#6CC4F2"), Kit.Hex("#E3B64C"), Kit.Hex("#2FA37C") };
        static readonly Color[] SINIF_SAHNE = { Kit.Hex("#4F8F74"), Kit.Hex("#5FA9D0"), Kit.Hex("#E3B64C") };
        static Color ParcaRenk(int i) { var p = Kayit.P[i]; return p.takim >= 0 ? TAKIM_RENK[p.takim] : SINIF_SAHNE[Mathf.Clamp(p.sinif, 0, 2)]; }

        void SahneAc(bool hemen)
        {
            bool a = Sahneli; int i = secili >= 0 ? secili : Durum == Ekran.Dukkan && takimAcik >= 0 ? -1 : onizle[(int)Kategori.Forma];
            Color c = i >= 0 ? ParcaRenk(i) : takimAcik >= 0 ? TAKIM_RENK[takimAcik] : SINIF_SAHNE[0]; int s = i >= 0 ? Kayit.P[i].sinif : takimAcik >= 0 ? Katalog.T[takimAcik].sinif : 0;
            if (cevirEl != null) cevirEl.style.display = secili >= 0 || karakterSekme && sacOdak ? DisplayStyle.None : DisplayStyle.Flex;   // parçaya yaklaşınca yazı oyuncunun üstüne düşer
            root.VitrinAc(a, c, s >= Katalog.EFSANE ? 1f : s == Katalog.NADIR ? .45f : .12f, hemen); if (!a) { SporcuView.VitrinDon = donus = donHiz = 0f; donT = -1f; }
        }

        // ---------- kamera odağı ----------
        // Oyuncu boyunun (KAM_BOY: raket ucu dahil) oranıyla: kadraj yüksekliği ve ortası. Kategori sırası Core Kategori.
        static readonly Vector2 TAM = new Vector2(1.21f, .56f); static readonly Vector2[] ODAK = { new Vector2(.76f, .65f), new Vector2(.64f, .44f), new Vector2(.76f, .80f), new Vector2(.42f, .12f), new Vector2(.42f, .83f), TAM, new Vector2(.40f, .84f), new Vector2(.34f, .83f), new Vector2(.40f, .55f), new Vector2(.34f, .82f) };
        Vector2 odak = TAM;
        void OdakAdim(float dt)
        {
            Vector2 h = TAM; if (secili >= 0 && !karakterSekme && !yetenekSekme) h = ODAK[(int)Kayit.P[secili].kat]; else if (karakterSekme && sacOdak && Durum == Ekran.Oyuncum) h = ODAK[(int)Kategori.Bas];
            odak = Kamera.HareketAzalt || Saat.Sabit && kamGecis >= 1f && dt <= 0f ? h : Vector2.Lerp(odak, h, 1f - Mathf.Exp(-7f * dt));
            root.MenuDuzeyi(!Sahneli ? 2 : h != TAM || odak.x < TAM.x - .06f ? 0 : 1);
        }

        // ---------- üst şerit ----------
        // Üst düğmelerin (seviye, top, Vuruşlar) arkası kapalı: yaklaşınca bacak ya da raket düğmelerin arkasından geçmez, şeridin altında
        // yumuşak biter (2026-12-26, koordinatör notu; yasin'in kuralı: ekranda üst üste binen öğe olmasın). Bütün boyda raket ucu şeridin altına sığar (TAM).
        static Texture2D seritDoku;
        VisualElement UstSerit(VisualElement ust)
        {
            if (seritDoku == null) { const int N = 64; seritDoku = new Texture2D(1, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; for (int i = 0; i < N; i++) { float y = 1f - (float)i / (N - 1); seritDoku.SetPixel(0, i, new Color(KOYU.r, KOYU.g, KOYU.b, 1f - Mathf.SmoothStep(0f, 1f, y))); } seritDoku.Apply(false, true); }
            var k = Kutu(); k.style.position = Position.Absolute; k.style.left = k.style.right = k.style.top = 0f; k.style.height = 0f; var d = Kutu(); d.style.flexGrow = 1; d.style.backgroundColor = KOYU; k.Add(d); var g = Kutu(); g.style.height = Pt(16); g.style.flexShrink = 0; Zemin(g, seritDoku, ScaleMode.StretchToFill); k.Add(g);
            ust.RegisterCallback<GeometryChangedEvent>(e => k.style.height = ust.worldBound.yMax + Pt(12)); return k;
        }
        // Ekran turu: oyuncunun (raket dahil) ekrandaki üst ucu ile üst düğmelerin altı arasındaki boşluk, pt (eksi = arkasına giriyor).
        public float TurUstBosluk()
        {
            float en = -1f; foreach (var r in root.Ben.GetComponentsInChildren<Renderer>(false)) { if (r.name != "cerceve" && !r.name.Contains("sac")) continue; var mf = r.GetComponent<MeshFilter>(); if (mf != null) { var v = mf.sharedMesh.vertices; for (int i = 0; i < v.Length; i += 3) en = Mathf.Max(en, root.Cam.WorldToViewportPoint(r.transform.TransformPoint(v[i])).y); } else en = Mathf.Max(en, root.Cam.WorldToViewportPoint(r.bounds.center + Vector3.up * r.bounds.extents.y * .9f).y); }
            float H = doc.rootVisualElement.worldBound.height; return ((1f - en) * H - bandUst) / Mathf.Max(.01f, Pt(1));
        }
        public void TurKaydir(float pt) { ScrollView s = null; doc.rootVisualElement.Query<ScrollView>().ForEach(x => s = x); if (s != null) s.scrollOffset = new Vector2(0f, Pt(pt)); }

        // ---------- çevirme ----------
        const float DON_GIT = .75f, DON_DUR = 1.25f, DON_GEL = .85f; float donus, donHiz, donT = -1f; int tutan = -1; float tutX; static bool cevirdi;
        void DonBaslat(Kategori k) { if (Kamera.HareketAzalt || k == Kategori.Bant || k >= Kategori.Sevinc && k != Kategori.Bas) { if (k == Kategori.Sevinc) donus = 0f; return; } donT = 0f; donus = 0f; donHiz = 0f; }
        void DonAdim(float dt)
        {
            if (donT >= 0f)
            {   // öne bakıştan sırta, sırtta kısa duruş, aynı yönde öne
                donT += dt; donus = donT < DON_GIT ? 180f * Yumus(donT / DON_GIT) : donT < DON_GIT + DON_DUR ? 180f : 180f + 180f * Yumus((donT - DON_GIT - DON_DUR) / DON_GEL);
                if (donT >= DON_GIT + DON_DUR + DON_GEL) { donT = -1f; donus = 0f; }
            }
            else if (tutan < 0 && Mathf.Abs(donHiz) > 1f) { donus += donHiz * dt; donHiz *= Mathf.Exp(-4f * dt); }
            SporcuView.VitrinDon = donus;
        }
        static float Yumus(float u) { u = Mathf.Clamp01(u); return u * u * (3f - 2f * u); }
        Label cevirEl;
        void CevirKur(VisualElement sahne)
        {
            sahne.pickingMode = PickingMode.Position; cevirEl = null;
            if (!cevirdi && !buyuk && !(dar && cokKisa)) { cevirEl = Yazi("Çevirmek için sürükle", Y_DIP, SOLUK); cevirEl.style.position = Position.Absolute; cevirEl.style.left = Pt(16); cevirEl.style.bottom = Pt(8); sahne.Add(cevirEl); }
            sahne.RegisterCallback<PointerDownEvent>(e => { if (tutan >= 0) return; tutan = e.pointerId; tutX = e.position.x; donHiz = 0f; donT = -1f; sahne.CapturePointer(e.pointerId); });
            sahne.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (e.pointerId != tutan) return; float d = (e.position.x - tutX) / Mathf.Max(1f, Pt(1)) * .9f; tutX = e.position.x; donus -= d; donHiz = Mathf.Lerp(donHiz, -d / Mathf.Max(.004f, Saat.Dt), .4f); donHiz = Mathf.Clamp(donHiz, -540f, 540f);
                if (!cevirdi && Mathf.Abs(d) > .5f) { cevirdi = true; if (cevirEl != null) cevirEl.RemoveFromHierarchy(); }
            });
            sahne.RegisterCallback<PointerUpEvent>(e => { if (e.pointerId == tutan) { tutan = -1; sahne.ReleasePointer(e.pointerId); } });
            sahne.RegisterCallback<PointerCaptureOutEvent>(e => tutan = -1);
        }
        // Sahne yazısı oyuncunun solunda kalır: dar sütun, sözcük arasından kırılır (r277: tek satır oyuncunun üstünden geçiyordu; r290: yaklaşınca raket sütuna değiyordu).
        Label SahneYazi(Label l) { l.style.maxWidth = Pt(secili >= 0 ? 98 : dar ? 118 : 142); l.style.whiteSpace = WhiteSpace.Normal; return l; }
        // Ekran turu: oyuncuyu verilen açıya çevir (sırt kareleri).
        public void TurDon(float derece) { donT = -1f; donHiz = 0f; donus = derece; }

        // ---------- kart zeminleri ----------
        static readonly Texture2D[] sinifZ = new Texture2D[3]; static readonly Texture2D[] takimZ = new Texture2D[TAKIM_RENK.Length];
        // Sınıf zemini: ortası aydınlık, kenarı koyu; Efsane'de ince huzme. Ürün resmi saydam zeminlidir, bunun üstünde durur.
        static Texture2D SinifZemin(int s)
        {
            s = Mathf.Clamp(s, 0, 2); if (sinifZ[s] != null) return sinifZ[s];
            Color ic = s == 2 ? Kit.Hex("#C98A2E") : s == 1 ? Kit.Hex("#4C93BD") : Kit.Hex("#4B7F69"), dis = s == 2 ? Kit.Hex("#3A1E12") : s == 1 ? Kit.Hex("#152B44") : Kit.Hex("#16342A");
            const int W = 96, H = 68; var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var px = new Color32[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float dx = (x + .5f) / W - .5f, dy = ((y + .5f) / H - .5f) * H / W, d = Mathf.Sqrt(dx * dx + dy * dy) / .56f, k = Mathf.Clamp01(1f - d); k = k * k * (3f - 2f * k);
                if (s == 2) k *= 1f + .16f * Mathf.Cos(Mathf.Atan2(dy, dx) * 14f) * Mathf.Clamp01(d * 2f); px[y * W + x] = Color.Lerp(dis, ic, Mathf.Clamp01(k));
            }
            t.SetPixels32(px); t.Apply(false, true); return sinifZ[s] = t;
        }
        // Takım kartının zemini: solda koyu (yazı okunur), sağda takımın rengi (resim orada).
        static Texture2D TakimZemin(int n)
        {
            if (takimZ[n] != null) return takimZ[n]; const int W = 96, H = 34; var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var px = new Color32[W * H]; Color c = Color.Lerp(TAKIM_RENK[n], Color.black, .22f), k0 = Color.Lerp(KART, Color.Lerp(TAKIM_RENK[n], Color.black, .75f), .5f);
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { float dx = (x + .5f) / W - .76f, dy = ((y + .5f) / H - .5f) * .55f, k = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) / .46f); px[y * W + x] = Color.Lerp(k0, c, k * k * (3f - 2f * k)); }
            t.SetPixels32(px); t.Apply(false, true); return takimZ[n] = t;
        }
        static void Zemin(VisualElement e, Texture2D t, ScaleMode m)
        {
#pragma warning disable 618
            e.style.backgroundImage = new StyleBackground(t); e.style.unityBackgroundScaleMode = m;
#pragma warning restore 618
        }
        // Ürün kutusu: sınıf zemini, üstünde parçanın saydam resmi. Resim yoksa false (çağıran renk ya da simge koyar).
        static bool UrunResim(VisualElement or, int i, bool kilit)
        {
            var gr = Resim(i); if (gr == null) return false; Zemin(or, SinifZemin(Kayit.P[i].sinif), ScaleMode.StretchToFill);
            var r = Kutu(); r.style.position = Position.Absolute; r.style.left = r.style.right = r.style.top = r.style.bottom = 0f; Zemin(r, gr, ScaleMode.ScaleToFit);
            if (kilit) { r.style.unityBackgroundImageTintColor = new Color(.42f, .45f, .55f, 1f); or.style.unityBackgroundImageTintColor = new Color(.6f, .62f, .68f, 1f); }
            or.Add(r); return true;
        }

        // ---------- takım çubuğu ----------
        // Eksik parçaların toplamı tek düğmede (indirim yok, tek tek almakla aynı). Büyük harcama: ilk dokunuş sorar, ikincisi alır.
        int takimOnay = -1;
        int TakimEksik(int t, out int adet, out bool kapali)
        {
            int n = Katalog.TakimParca(t, takimTmp), top = 0; adet = 0; kapali = false;
            for (int j = 0; j < n; j++) { int i = takimTmp[j]; var p = Kayit.P[i]; if (Kayit.Acik(i)) continue; if (p.fiyat > 0 && p.seviye == 0) { top += p.fiyat; adet++; } else kapali = true; }
            return top;
        }
        VisualElement TakimCubugu(int t)
        {
            var T = Katalog.T[t]; int adet; bool kapali; int tutar = TakimEksik(t, out adet, out kapali), n = Katalog.TakimParca(t, takimTmp), sahip = Katalog.TakimSahip(t, Kayit.Acik), giyen = 0; var I = Kayit.I;
            for (int j = 0; j < n; j++) if (Kayit.giyili[(int)Kayit.P[takimTmp[j]].kat] == takimTmp[j]) giyen++;
            var cb = Kutu(true); cb.style.paddingTop = Pt(8); cb.style.paddingBottom = Pt(12); cb.style.borderTopWidth = Pt(1); cb.style.borderTopColor = new Color(1, 1, 1, .08f);
            var bil = Kutu(); bil.style.flexGrow = 1; bil.style.flexShrink = 1; bil.style.flexBasis = 0; bil.style.marginRight = Pt(12); bil.Add(Yazi(Dil.F("{0} takımı", Dil.T(T.ad)), Y_GOVDE, KREM, true));
            string alt; VisualElement dg;
            if (giyen == n) { alt = "Beş parça da üzerinde"; dg = SagSimge(Pasif("Giyili", D_ORTA, null, Y_GOVDE), "simge_onay", PASIF_YAZI, 18); }
            else if (sahip == n) { alt = "Hepsi senin"; dg = Birincil("Takımı giy", D_ORTA, null, () => { TakimGiy(t); SatinSonra(false); }); }
            else if (adet == 0) { int k = -1; for (int j = 0; j < n && k < 0; j++) if (!Kayit.Acik(takimTmp[j])) k = takimTmp[j]; alt = Kayit.P[k].seviye > 0 ? Dil.F("Seviye {0} olunca açılır, satılmaz", Kayit.P[k].seviye) : KaynakCumle(k); dg = Pasif(Kayit.P[k].seviye > 0 ? Dil.F("Seviye {0}", Kayit.P[k].seviye) : KaynakKisa(k), D_ORTA, "simge_kilit"); }
            else if (I.top < tutar) { alt = Dil.F("Eksik {0} parça {1} top", adet, Bin(tutar)); dg = Pasif(Dil.F("{0} top eksik", Bin(tutar - I.top)), D_ORTA, null); }
            else if (takimOnay == t) { alt = Dil.F("Alınca giyersin, {0} topun kalır", Bin(I.top - tutar)); dg = Birincil(Dil.F("Onayla · {0}", Bin(tutar)), D_ORTA, "top", () => { TakimSatinAl(t); }); }
            else { alt = Dil.F("Eksik {0} parça birlikte", adet); dg = Birincil(Dil.F("Takımı al · {0}", Bin(tutar)), D_ORTA, "top", () => { takimOnay = t; CubukTazele(TakimCubugu(t)); }); }
            bil.Add(Yazi(alt, Y_YARDIM, SOLUK)); cb.Add(bil); dg.style.minWidth = Pt(124); dg.style.flexShrink = 0; cb.Add(dg); return cb;
        }
        void CubukTazele(VisualElement yeni) { if (eylemEl == null || eylemEl.parent == null) { Kur(); return; } var ust = eylemEl.parent; int s = ust.IndexOf(eylemEl); ust.RemoveAt(s); eylemEl = yeni; ust.Insert(s, eylemEl); }
        void TakimGiy(int t) { int n = Katalog.TakimParca(t, takimTmp); for (int j = 0; j < n; j++) Kayit.Giy(takimTmp[j]); }
        void TakimSatinAl(int t)
        {
            int adet; bool kapali; int tutar = TakimEksik(t, out adet, out kapali); if (adet == 0 || Kayit.I.top < tutar) return;
            int n = Katalog.TakimParca(t, takimTmp); for (int j = 0; j < n; j++) if (!Kayit.Acik(takimTmp[j])) Kayit.SatinAl(takimTmp[j]);
            TakimGiy(t); SatinSonra(true);
        }
        // Alınca (tek parça da takım da): giyilir, ses ve titreşim, sahnede bir ışık dalgası ve bir tur dönüş.
        void SatinSonra(bool alindi)
        {
            var k = secili >= 0 ? Kayit.P[secili].kat : Kategori.Forma; secili = -1; takimOnay = -1; OnizleSifirla(); root.Giydir(Kayit.giyili); if (alindi) { root.His_Satin(); root.VitrinParla(); } Kur(); DonBaslat(k);
        }
    }
}
