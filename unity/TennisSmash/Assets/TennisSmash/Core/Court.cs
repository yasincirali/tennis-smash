// Tenis kortu, zemin türleri, canlı adım (Adim), tahmin (Simulate) ve nişan (Aim).
// Neden saf C# (UnityEngine yok, 2026-12-08): Birdie Smash Core ile aynı karar; kural ve fizik Unity'siz mono ile
// derlenip tool/unity_test/FizikOlc.cs ile gerçek tenis sayılarına karşı ölçülür. Koordinatlar Birdie ile aynı:
// x kort eni (0..CW), y kort boyu (0 = rakibin arka çizgisi, L = benim arka çizgim, NET = L/2), z yukarı.
// Top (Ball.cs) kortu bilmez; kort, file, çizgi ve zemin burada. Sayı kararı maç katmanındadır: Adim yalnız olay bildirir.
using System;
using System.Collections.Generic;

namespace TennisSmash.Core
{
    public static class Court
    {
        // ITF Tenis Kuralları Kural 1: tekler kortu 23,77 × 8,23 m; servis çizgisi fileden 6,40 m; orta servis çizgisi
        // kortu boyuna ikiye böler (x = MID). File ortada 0,914 m (orta kayışla), direkte 1,07 m. Tekler maçı çiftler
        // filesiyle oynanıyorsa file tekler çubuklarıyla tutulur: çubuk tekler yan çizgisinin 0,914 m dışında, orada file
        // 1,07 m. Çiftler kortu 10,97 m (yan çizgiler tekler çizgisinin 1,37 m dışında), direkler çiftler çizgisinin 0,914 m
        // dışında: tekler çizgisinden 2,284 m.
        public const float L = 23.77f, CW = 8.23f, NET = L / 2f, MID = CW / 2f, SERVIS = 6.40f;
        public const float NETH = .914f, NETP = 1.07f, CUBUK = .914f, DIREK = .914f + 1.37f;

        // Bant yüksekliği (2026-12-08): orta kayış kordonu ortada 0,914'e çeker; gergin kordon iki tekil yük noktası
        // (kayış ve çubuk) arasında neredeyse doğrudur, bu yüzden ortadan çubuğa doğrusal (V). Birdie'de kayış olmadığı için
        // parabol seçilmişti; tenis filesinde parabol ortada eğimi sıfır yapardı, gerçekte kayışta kırık vardır.
        // Çubuk ile direk arası (tekler maçında oyun dışı ama fiziksel olarak var) 1,07 m sabit; direğin dışı file yok (0):
        // top direğin yanından file yüksekliğinin altından geçebilir (Kural 24'ün istisnası, maç katmanı karar verir).
        public static float NetLimit(float x)
        {
            float d = Math.Abs(x - MID), h = MID + CUBUK;
            if (d <= h) return NETH + (NETP - NETH) * d / h;
            if (d <= MID + DIREK) return NETP;
            return 0f;
        }

        // Çizgi içeridir (Kural 1, çizgiler kortun parçası): top merkezinin çizginin dış kenarında ya da içinde olması.
        // Gerçekte topun temas izi çizgiye değerse içeridir, yani merkez birkaç cm dışarıda da "in" olabilir; merkez
        // kuralı bunu birkaç cm sıkı tutar (2026-12-08, okunur ve görünümdeki gölge noktasıyla aynı karar).
        // 2026-12-10 (yasin: "sporların kuralları uygulanmalı"): merkez kuralı çizgiyi sıyıran topu aut sayıyordu. Kural 12:
        // topun bir parçası çizgiye değdiyse top içeridir. Sıkışmış topun temas izi yarıçapı ~R (33,5 mm; hızlı topta daha
        // geniş, yaklaşık): merkez çizginin dış kenarından CIZGI kadar dışarıdayken de iz çizgiye değer.
        public const float CIZGI = Ball.R;
        public static bool Out(float x, float y) { return x < -CIZGI || x > CW + CIZGI || y < -CIZGI || y > L + CIZGI; }

        // Servis karesi (2026-12-08). serverNear: servisi atan y≈L tarafında (ben), kare karşı tarafta y ∈ [NET−6,40, NET].
        // deuce: servisi atanın SAĞ yarısından atılır, top çapraz karşıdaki kareye gider (karşılayanın sağ yarısı).
        // Sağ/sol görünümle aynı olmalı (2026-12-08 düzeltme): görünüm Birdie gibi (x−MID, z, NET−y) çevirir, kamera benim
        // arkamda +Z'ye bakar, yani ekranda sağ = x büyük. İlk sürüm sağımı x < MID sayıyordu; servis ekranda ters kareye giderdi.
        //  • Ben (y≈L): sağım x > MID. Deuce'ta x > MID'den atarım, hedef kare x ∈ [0, MID]. Avantajda hedef x ∈ [MID, CW].
        //  • Rakip (y≈0, bana bakıyor): sağı x < MID. Deuce'ta hedef kare benim tarafımda y ∈ [NET, NET+6,40], x ∈ [MID, CW];
        //    avantajda x ∈ [0, MID].
        // Çizgiler dahil, temas izi payıyla (CIZGI; Out ile aynı kural).
        public static bool InServiceBox(float x, float y, bool serverNear, bool deuce)
        {
            bool sagYari = serverNear ? !deuce : deuce;   // hedef kare x ∈ [MID, CW] mi
            if (serverNear) { if (y < NET - SERVIS - CIZGI || y > NET) return false; }
            else { if (y < NET || y > NET + SERVIS + CIZGI) return false; }
            return sagYari ? (x >= MID - CIZGI && x <= CW + CIZGI) : (x >= -CIZGI && x <= MID + CIZGI);
        }

        // Çizgi payı (2026-12-13, çizgi kararı): sekme noktasının en yakın geçerli çizgiye işaretli uzaklığı (m). + içeride, − dışarıda.
        // Out/InServiceBox ile aynı kural (çizgiye değen top içeri: CIZGI payı dahil), böylece işaret karar ile hep aynıdır.
        // Fileye bakan kenar sayılmaz (orada top karşılayanın sahasına düşmüştür, çizgi kararı değil). Görünüm (His) yakın
        // kararı yazar: "Aut · 4 cm", "Çizgide". Karar değil yalnız bilgi; kurallar Out ve InServiceBox'ta kalır.
        public static float SahaPayi(float x, float y, bool vuranYakin)
        {
            float yan = Math.Min(x + CIZGI, CW + CIZGI - x), dip = vuranYakin ? y + CIZGI : L + CIZGI - y;
            return Math.Min(yan, dip);
        }
        public static float KarePayi(float x, float y, bool serverNear, bool deuce)
        {
            bool sagYari = serverNear ? !deuce : deuce;
            float a = sagYari ? x - (MID - CIZGI) : x + CIZGI, c = sagYari ? CW + CIZGI - x : MID + CIZGI - x;
            float d = serverNear ? y - (NET - SERVIS - CIZGI) : NET + SERVIS + CIZGI - y;
            return Math.Min(Math.Min(a, c), d);
        }

        // File teması (2026-12-08). pay = top ALT yüzeyinin bant üstünden yüksekliği (merkez − NetLimit − R); pay ≥ 0
        // temas yok. −NICK ≤ pay < 0: bant sıyırması (let cord): top bandı sıyırıp karşıya geçer, yatay hızının bir kısmını
        // kaybeder ve biraz yukarı sapar; temas derinleştikçe kayıp artar (yaklaşık; bant sıyırması ölçümü bulamadım,
        // doğrulanmadı — oyun hissi için seçildi). pay < −NICK: fileye takıldı, top karşıya geçmez; nereye çarptığına göre
        // iki tepki (2026-12-17, yasin: "file gerçekçi değil, bunu da gerçekçi doku ve fizikte olmalı"). Eskiden her temasta
        // top file düzleminde durup dikine düşüyordu; bant da ağ da aynı davranıyordu.
        //  • Bant (merkez bant üstünün BANT içinde): bandın içinden çelik kablo geçer ve direk vinciyle gerilir, sert yüzeydir.
        //    Top vuranın tarafına geri seker; bant üstüne yakın çarpan daha çok seker (BANT_E_UST), bandın altına yakın
        //    çarpan ağın gevşekliğini de duyar (BANT_E_ALT). Kablo topun merkezinin üstüne değdiği için top biraz aşağı da
        //    itilir. Geri dönüş BANT_GERI_MAX ile sınırlı: bandı ıskalayan sert vuruş bile vurana birkaç metre döner.
        //  • Ağ (bandın altı): gevşek örgü cep yapar ve enerjinin çoğunu yutar; top fileye dibine düşer, ağ geri yaylanırken
        //    vuranın tarafına en çok AG_GERI_MAX iter.
        //  Sayılar yaklaşıktır (file çarpması için ölçüm bulamadım, maç videolarındaki davranışa göre seçildi; doğrulanmadı).
        //  Temas türü sayıyı değiştirmez (iki durumda da fileye takılan kaybeder), yalnız topun sonraki yolunu: bot dengesi oynamaz.
        public const float NICK = .03f;
        public const float BANT = .05f, BANT_E_UST = .25f, BANT_E_ALT = .12f, BANT_GERI_MAX = 5f, AG_GERI = .05f, AG_GERI_MAX = 1.2f;
        // Yerde dikey hız bundan küçükse sekme sayılmaz (top yuvarlanıyor): sonsuz minik sekme olayı çıkmasın.
        public const float YUVARLAN = .3f;
        // Simulate en çok 8 s ilerler (1920 adım): en yüksek lob bile iki sekmesini bu sürede yapar.
        public const int MAX_ADIM = 1920;

        // Bir sabit adım: hem canlı maç hem Simulate hem Aim bunu çağırır (Birdie kuralı: tahmin = canlı uçuş).
        // Ayırma yok (BallEv değer tipidir). Olaylar: file düzlemi geçişi (temiz / sıyırma / takılma), yerde sekme.
        public static BallEv Adim(Ball b, Surface s, float dt)
        {
            var e = new BallEv();
            float px = b.x, py = b.y, pz = b.z;
            b.Step(dt);
            if ((py > NET) != (b.y > NET))
            {
                float f = (py - NET) / (py - b.y);
                float xc = px + f * (b.x - px), zc = pz + f * (b.z - pz);
                float pay = zc - NetLimit(xc) - Ball.R;
                e.fx = xc; e.fz = zc; e.pay = pay; e.fv = b.Speed; e.fvy = b.vy;
                if (pay >= 0f) e.olay |= TopOlay.FileGecti;
                else if (pay >= -NICK)
                {
                    e.olay |= TopOlay.FileGecti | TopOlay.FileSiyirdi;
                    float k = .45f + .5f * (pay + NICK) / NICK;   // derin temas .45, kılpayı .95
                    float vh = (float)Math.Sqrt(b.vx * b.vx + b.vy * b.vy);
                    b.vx *= k; b.vy *= k; b.vz = b.vz * k + (1f - k) * .3f * vh;
                    b.wx *= .5f; b.wy *= .5f; b.wz *= .5f;
                }
                else
                {
                    e.olay |= TopOlay.FileyeTakildi;
                    float yan = py > NET ? 1f : -1f, gelen = Math.Abs(b.vy), d = pay + Ball.R;   // d: merkezin bant üstünden yüksekliği
                    b.x = xc; b.y = NET + yan * (Ball.R + .005f); b.z = zc;
                    if (d >= -BANT)
                    {   // bant: kablo geri iter (yön vuranın tarafı = yan), biraz da aşağı
                        e.olay |= TopOlay.BanttanDondu;
                        float k = BANT_E_UST + (BANT_E_ALT - BANT_E_UST) * Math.Min(1f, Math.Max(0f, -d / BANT));
                        float geri = Math.Min(gelen * k, BANT_GERI_MAX);
                        b.vy = yan * geri; b.vx *= .5f; b.vz = b.vz * .4f - .1f * geri;
                        b.wx *= .3f; b.wy *= .3f; b.wz *= .3f;
                    }
                    else
                    {   // ağ: cep enerjiyi yutar, geri yaylanma küçük
                        b.vy = yan * Math.Min(gelen * AG_GERI, AG_GERI_MAX); b.vx *= .2f; b.vz = Math.Min(b.vz, 0f) * .25f;
                        b.wx *= .2f; b.wy *= .2f; b.wz *= .2f;
                    }
                    px = b.x; py = b.y; pz = b.z;
                }
            }
            if (b.z <= Ball.R && b.vz < 0f)
            {
                if (-b.vz < YUVARLAN) { b.z = Ball.R; b.vz = 0f; return e; }
                // Temas anı adım içinde doğrusal ara değerle bulunur; kalan süre sekme sonrası hızla yürünür
                // (iniş noktası adım boyundan, 30 m/s'de 12,5 cm, bağımsız olsun).
                float f = pz > Ball.R ? (pz - Ball.R) / (pz - b.z) : 0f;
                float cx = px + f * (b.x - px), cy = py + f * (b.y - py);
                float vh = (float)Math.Sqrt(b.vx * b.vx + b.vy * b.vy);
                e.olay |= TopOlay.Sekti;
                e.sx = cx; e.sy = cy; e.kesir = f; e.disari = Out(cx, cy);
                e.vIn = b.Speed; e.aciIn = (float)(Math.Atan2(-b.vz, vh) * 180.0 / Math.PI);
                b.Sek(0f, 0f, 1f, s.e, s.mu);
                float kalan = (1f - f) * dt;
                b.x = cx + b.vx * kalan; b.y = cy + b.vy * kalan; b.z = Ball.R + b.vz * kalan;
            }
            return e;
        }

        // Tahmin (2026-12-08): ilk sekme (yer, zaman, gelen hız/açı, in/out), file geçişi, sekmeden hemen sonraki durum,
        // sekme sonrası tepe ve ikinci sekme: maç katmanı "vuruş fırsatı"nı (topu nerede, ne yükseklikte karşılarım) buradan
        // okur. Aynı Adim çağrıldığı için canlı uçuş birebir aynı yoldan gider. keep: görünüm önizlemesi için 4 adımda bir nokta.
        public static SimResult Simulate(Ball start, Surface s, bool keep)
        {
            var r = new SimResult(); if (keep) r.path = new List<PathPt>(256);
            var b = start.Clone();
            int sek = 0;
            for (int i = 0; i < MAX_ADIM; i++)
            {
                var e = Adim(b, s, Ball.DT);
                float t = (i + 1) * Ball.DT;
                if (keep && (i & 3) == 0) r.path.Add(new PathPt { t = t, x = b.x, y = b.y, z = b.z });
                if (!r.net.var && (e.olay & (TopOlay.FileGecti | TopOlay.FileyeTakildi)) != 0)
                    r.net = new NetPass { var = true, x = e.fx, z = e.fz, pay = e.pay, lim = NetLimit(e.fx), t = t, ok = (e.olay & TopOlay.FileGecti) != 0, siyirdi = (e.olay & TopOlay.FileSiyirdi) != 0 };
                if ((e.olay & TopOlay.Sekti) != 0)
                {
                    sek++;
                    float ts = (i + e.kesir) * Ball.DT;
                    if (sek == 1)
                    {
                        r.sekti = true; r.x = e.sx; r.y = e.sy; r.t = ts; r.vIn = e.vIn; r.aciIn = e.aciIn; r.disari = e.disari;
                        r.sonra = b.Clone(); r.xTepe = b.x; r.yTepe = b.y; r.zTepe = b.z; r.tTepe = t;
                    }
                    else { r.sekti2 = true; r.x2 = e.sx; r.y2 = e.sy; r.t2 = ts; break; }
                }
                else if (sek == 1 && b.z > r.zTepe) { r.xTepe = b.x; r.yTepe = b.y; r.zTepe = b.z; r.tTepe = t; }
            }
            return r;
        }

        // Nişan (2026-12-08). Hız ve dönüş vuruştan gelir (oyuncunun kolu); çözücü yükselme açısını ve yönü bulur.
        //  • Menzil = vuruş noktasından İLK sekmeye yatay mesafe. Alçak (doğrudan) kolda açı arttıkça menzil artar.
        //    Kök Illinois (kıskaçlı regula falsi) ile bulunur: menzil açıda pürüzsüz olduğu için 4–8 uçuşta 1 mm'ye iner;
        //    ilk sürümdeki 16 adımlık ikiye bölme 2000 rastgele vuruşta ortalama 0,43 ms idi, Illinois ile 0,15 ms / 16 uçuş
        //    (FizikOlc ölçümü, 2026-12-08).
        //    Kıskaç her adımda korunur, bu yüzden en kötü durumda ikiye bölme kadar güvenlidir (en çok KOK_ADIM uçuş).
        //  • Fileye değen deneme (bant sıyırması dahil) "kısa" sayılır: sıyırma topu yukarı saptırıp hedefin ötesine
        //    düşürebildiği için menzil fileye yakın açılarda sıçrar; arama yalnız temiz geçen uçuşlarda kök arar.
        //  • File payı (Birdie FILE_PAY dersi, 2026-10-26): alçak çözüm bandı filePay'den az geçiyorsa açı, payı filePay olan
        //    en düşük değere çıkarılır; top hedeften derine düşer, gerçek iniş info'da. Oyuncu da fileyi geçmeyen vuruşu
        //    kendiliğinden kaldırır; fileye takmak kötü vuruşun sonucudur (isabet hatası çağıranda), nişanın değil.
        //  • Yan dönüş topu yana eğer: yön 3 sabit nokta yinelemesiyle düzeltilir (her turda iniş açısı ile hedef açısı farkı
        //    yöne eklenir). 2. ve 3. turda açı kıskacı önceki çözümün ±0,03 rad'ı (tutmazsa tam aralık). Yan dönüş yoksa tek tur.
        //  • Maliyet sınırı: tur başına ≤ 2 + 2·KOK_ADIM + 2 uçuş, her uçuş yalnız ilk sekmeye kadar (FizikOlc ortalamayı basar).
        // true: iniş hedefe ISABET'ten yakın VE pay ≥ filePay. false: hedefe bu hızla fileyi geçerek ulaşılamıyor; çıktılar
        // yine oynanabilir en iyi vuruştur (info.raised ya da menzil yetmedi).
        public const float EL_MIN = -.6f, EL_MAX = .6f, EL_TAVAN = .9f, ISABET = .05f, KOK_TOL = .0005f;
        public const int KOK_ADIM = 24;

        public static bool Aim(float fx, float fy, float fz, float tx, float ty, float v0, float topRpm, float yanRpm, float filePay,
                               out float vx, out float vy, out float vz, out AimInfo info)
        {
            var c = Ctx(fx, fy, fz, topRpm, yanRpm);
            float dx = tx - fx, dy = ty - fy;
            c.R = (float)Math.Sqrt(dx * dx + dy * dy); c.filePay = filePay;
            float phiT = (float)Math.Atan2(dy, dx), az = phiT, el = 0f;
            bool raised = false, menzil = true, ilk = true;
            int tur = yanRpm == 0f ? 1 : 3;
            for (int it = 0; it < tur; it++)
            {
                raised = false; menzil = true; c.az = az; c.v = v0;
                float lo = EL_MIN, hi = EL_MAX, glo = 0f, ghi = 0f;
                bool dar = false;
                if (!ilk)
                {   // önceki çözümün çevresi: yön az değişti, açı az değişir
                    lo = Math.Max(EL_MIN, el - .03f); hi = el + .03f;
                    glo = c.G(MOD_MENZIL, lo); ghi = c.G(MOD_MENZIL, hi);
                    dar = glo < 0f && ghi >= 0f;
                    if (!dar) { lo = EL_MIN; hi = EL_MAX; }
                }
                if (!dar)
                {
                    glo = c.G(MOD_MENZIL, lo); ghi = c.G(MOD_MENZIL, hi);
                    if (ghi < 0f)
                    {   // menzil tepesi EL_MAX'ın üstünde olabilir (yavaş top): tavana kadar iki deneme
                        float onceki = ghi; menzil = false;
                        for (float a = .75f; a <= EL_TAVAN + 1e-4f; a += .15f)
                        {
                            float g = c.G(MOD_MENZIL, a); if (g < onceki) break;
                            onceki = g; lo = hi; glo = ghi; hi = a; ghi = g; if (g >= 0f) { menzil = true; break; }
                        }
                    }
                }
                el = menzil ? (glo >= 0f ? lo : c.Kok(MOD_MENZIL, lo, glo, hi, ghi)) : hi;
                c.Sim(v0, el, az);
                if (c.pay < filePay)
                {
                    float gt = c.G(MOD_PAY, EL_TAVAN);
                    if (gt >= 0f) { el = c.Kok(MOD_PAY, el, c.pay - filePay, EL_TAVAN, gt); raised = true; }
                    c.Sim(v0, el, az);
                }
                ilk = false;
                if (it < tur - 1) az += AciFark(phiT, (float)Math.Atan2(c.ly - fy, c.lx - fx));
            }
            return Bitir(c, v0, el, az, tx, ty, filePay, raised, menzil, out vx, out vy, out vz, out info);
        }

        // Açı sabit, hız çözülür (lob, ikinci servis, drop): menzil hızla artar, kök [V_MIN, V_MAX]'ta aynı Illinois ile.
        // Pay yetmezse açı, payı filePay olan en düşük değere çıkar (her denemede hız yeniden çözülür: en çok 12 dış adım,
        // ikiye bölme; nadir yol). Yön düzeltmesi Aim ile aynı.
        public const float V_MIN = 2f, V_MAX = 75f;

        public static bool AimAci(float fx, float fy, float fz, float tx, float ty, float elev, float topRpm, float yanRpm, float filePay,
                                  out float vx, out float vy, out float vz, out AimInfo info)
        {
            var c = Ctx(fx, fy, fz, topRpm, yanRpm);
            float dx = tx - fx, dy = ty - fy;
            c.R = (float)Math.Sqrt(dx * dx + dy * dy); c.filePay = filePay;
            float phiT = (float)Math.Atan2(dy, dx), az = phiT, el = elev, v = V_MAX;
            bool raised = false, menzil = true;
            int tur = yanRpm == 0f ? 1 : 3;
            for (int it = 0; it < tur; it++)
            {
                el = elev; raised = false; c.az = az;
                v = HizBul(c, el, out menzil);
                c.Sim(v, el, az);
                if (c.pay < filePay)
                {
                    bool m2; float h2 = 1.3f, l2 = el;
                    float vh = HizBul(c, h2, out m2); c.Sim(vh, h2, az);
                    if (m2 && c.pay >= filePay)
                    {
                        for (int k = 0; k < 12; k++)
                        {
                            float m = (l2 + h2) * .5f, vm = HizBul(c, m, out m2); c.Sim(vm, m, az);
                            if (!m2 || c.pay < filePay) l2 = m; else h2 = m;
                        }
                        el = h2; raised = true; v = HizBul(c, el, out menzil);
                    }
                    c.Sim(v, el, az);
                }
                if (it < tur - 1) az += AciFark(phiT, (float)Math.Atan2(c.ly - fy, c.lx - fx));
            }
            return Bitir(c, v, el, az, tx, ty, filePay, raised, menzil, out vx, out vy, out vz, out info);
        }

        static float HizBul(AimCtx c, float el, out bool menzil)
        {
            c.el = el;
            float ghi = c.G(MOD_HIZ, V_MAX); menzil = ghi >= 0f;
            if (!menzil) return V_MAX;
            float glo = c.G(MOD_HIZ, V_MIN);
            return glo >= 0f ? V_MIN : c.Kok(MOD_HIZ, V_MIN, glo, V_MAX, ghi);
        }

        static bool Bitir(AimCtx c, float v, float el, float az, float tx, float ty, float filePay, bool raised, bool menzil,
                          out float vx, out float vy, out float vz, out AimInfo info)
        {
            c.Sim(v, el, az);
            float ce = (float)Math.Cos(el);
            vx = v * ce * (float)Math.Cos(az); vy = v * ce * (float)Math.Sin(az); vz = v * (float)Math.Sin(el);
            info = new AimInfo();
            Ball.SpinVektor(vx, vy, c.top, c.yan, out info.wx, out info.wy, out info.wz);
            info.x = c.lx; info.y = c.ly; info.t = c.lt; info.pay = c.pay; info.elev = el; info.az = az; info.v = v;
            info.raised = raised; info.ucus = c.sayac;
            float ex = c.lx - tx, ey = c.ly - ty;
            info.hata = (float)Math.Sqrt(ex * ex + ey * ey);
            return menzil && !raised && c.pay >= filePay && info.hata < ISABET;
        }

        static float AciFark(float a, float b)
        {
            float d = a - b;
            while (d > 3.14159265f) d -= 6.2831853f;
            while (d < -3.14159265f) d += 6.2831853f;
            return d;
        }

        // Nişan çalışma alanı: Unity ana iş parçacığında tek kopya, ayırma yok (ThreadStatic: bot/test paralel koşarsa da güvenli).
        [ThreadStatic] static AimCtx ctx;
        static AimCtx Ctx(float fx, float fy, float fz, float top, float yan)
        {
            if (ctx == null) ctx = new AimCtx();
            ctx.fx = fx; ctx.fy = fy; ctx.fz = fz; ctx.top = top; ctx.yan = yan; ctx.sayac = 0; return ctx;
        }

        const int MOD_MENZIL = 0, MOD_PAY = 1, MOD_HIZ = 2;

        sealed class AimCtx
        {
            public float fx, fy, fz, top, yan, lx, ly, lt, pay, R, filePay, v, el, az;
            public int sayac;
            readonly Ball w = new Ball();
            public float Range { get { float dx = lx - fx, dy = ly - fy; return (float)Math.Sqrt(dx * dx + dy * dy); } }

            // Kökü aranan işaretli fonksiyon. MENZIL: açı p, menzil − R (fileye değen uçuş en az −5 cm: "kısa").
            // PAY: açı p, pay − filePay. HIZ: hız p (açı el), menzil − R (aynı file kuralı).
            public float G(int mod, float p)
            {
                if (mod == MOD_HIZ) Sim(p, el, az); else Sim(v, p, az);
                if (mod == MOD_PAY) return pay - filePay;
                float g = Range - R;
                return pay < 0f && pay > -9f && g > -.05f ? -.05f : g;
            }

            // Illinois (kıskaçlı regula falsi): g(a) < 0 ≤ g(b). Dönüş her zaman g ≥ 0 tarafındaki gerçek bir noktadır
            // (menzilde hedefin en çok KOK_TOL ötesi, payda filePay'in en çok KOK_TOL üstü) ya da adım biterse b.
            public float Kok(int mod, float a, float ga, float b, float gb)
            {
                int yan = 0;
                for (int k = 0; k < KOK_ADIM; k++)
                {
                    float x = (a * gb - b * ga) / (gb - ga);
                    if (!(x > a && x < b)) x = (a + b) * .5f;
                    float gx = G(mod, x);
                    if (gx >= 0f && gx < KOK_TOL) return x;
                    if (gx < 0f) { a = x; ga = gx; if (yan == -1) gb *= .5f; yan = -1; }
                    else { b = x; gb = gx; if (yan == 1) ga *= .5f; yan = 1; }
                    if (b - a < 1e-6f * (1f + Math.Abs(b))) break;
                }
                return b;
            }

            // Yalnız ilk sekmeye kadar uçar. İlk sekmenin kendisi zemin türünden bağımsızdır (sekme sonrası okunmaz), bu yüzden
            // Adim'e Sert verilir. File düzlemine varmadan sekerse pay −9 (fileyi hiç geçmedi).
            public void Sim(float v, float el, float az)
            {
                sayac++;
                float ce = (float)Math.Cos(el);
                w.x = fx; w.y = fy; w.z = fz; w.t = 0f;
                w.vx = v * ce * (float)Math.Cos(az); w.vy = v * ce * (float)Math.Sin(az); w.vz = v * (float)Math.Sin(el);
                Ball.SpinVektor(w.vx, w.vy, top, yan, out w.wx, out w.wy, out w.wz);
                pay = -9f;
                for (int i = 0; i < MAX_ADIM; i++)
                {
                    var e = Adim(w, Surface.Sert, Ball.DT);
                    if ((e.olay & (TopOlay.FileGecti | TopOlay.FileyeTakildi)) != 0 && pay == -9f) pay = e.pay;
                    if ((e.olay & TopOlay.Sekti) != 0) { lx = e.sx; ly = e.sy; lt = (i + e.kesir) * Ball.DT; return; }
                }
                lx = w.x + 1e4f; ly = w.y; lt = MAX_ADIM * Ball.DT;   // sekmedi: menzil "çok uzun" sayılır
            }
        }
    }

    // Zemin (2026-12-08). e: düşey geri sekme katsayısı (eğik çarpmada), mu: kayma sürtünmesi.
    // ITF Court Pace Rating: CPR = 100(1 − μ) + 150(0,81 − e); sınıflar 1 yavaş ≤ 29, 2 orta-yavaş 30–34, 3 orta 35–39,
    // 4 orta-hızlı 40–44, 5 hızlı ≥ 45 (ITF Court Pace Classification Programme). Kort başına tek bir ölçülmüş değer
    // yayımlı değil; sayılar iki ölçüye göre seçildi (yaklaşık):
    //  1. CPR sınıfı (sezgi: toprak yavaş, çim hızlı).
    //  2. Radar ölçümü ("Pace of tennis courts measured by speed guns", ITF/spor bilimi kaydı; yazar ve yıl doğrulanmadı):
    //     200 km/h üstü servis zemine ~130 km/h yatay hızla varır, sekmeden 90–110 km/h çıkar; sekmede yatay hızın
    //     korunan payı yavaş toprakta %70'in altı, çimde %80'in üstü. FizikOlc bunu düz servisin sekmesinde ölçer.
    //     Kayan sekmede korunan pay ≈ 1 − μ(1+e)·tan(geliş); servis ~12° gelir. Çimde %80 için μ ≤ ~0,53 gerekti
    //     (ilk seçim .57 ile %79'du), toprakta %70 altı için μ ≥ ~0,77 (ilk seçim .74 ile %71); 2026-12-08 düzeltildi.
    //  • Toprak: yüksek sürtünme + yüksek sekme (yavaş): e .84, μ .78 → CPR ≈ 17,5 (sınıf 1).
    //  • Sert:  e .80, μ .62 → CPR ≈ 39,5 (sınıf 3).
    //  • Çim:   düşük sürtünme + alçak sekme (hızlı): e .74, μ .52 → CPR ≈ 58,5 (sınıf 5).
    // Rijit: ITF top onay düzeneği (beton blok): 254 cm'den bırakılan top 135–147 cm sekmeli (ITF Kuralları Ek I).
    // Havasız hesap e = √(h/H) ≈ .73–.76 verir; ama düşüşte ve çıkışta sürüklenme de enerji alır (dipte 7 m/s'de
    // ~0,9 m/s², g'nin %9'u), bu yüzden modelde .75 ile 1,33 m çıktı; bandın ortasına (1,40 m) e .77 gerekti.
    // Kort e'leri bundan büyük çünkü CPR e'si eğik çarpmada ölçülür; tenis topunun düşey geri sekmesi eğik gelişte dik
    // gelişten büyüktür (Cross 2002, yaklaşık). Model e'yi açıdan bağımsız tutar: dik düşüş testi Rijit ile, oyun
    // Sert/Toprak/Cim ile.
    public class Surface
    {
        public string id, ad; public float e, mu;
        public Surface(string id, string ad, float e, float mu) { this.id = id; this.ad = ad; this.e = e; this.mu = mu; }
        public float Cpr { get { return 100f * (1f - mu) + 150f * (.81f - e); } }
        public static readonly Surface Sert = new Surface("hard", "Sert", .80f, .62f);
        public static readonly Surface Toprak = new Surface("clay", "Toprak", .84f, .78f);
        public static readonly Surface Cim = new Surface("grass", "Çim", .74f, .52f);
        public static readonly Surface Rijit = new Surface("rigid", "Rijit (ITF test)", .77f, .6f);
    }

    // BanttanDondu (2026-12-17) yalnız FileyeTakildi ile gelir: top bandın kablosuna çarpıp geri sekti (yoksa ağa gömüldü).
    [Flags] public enum TopOlay { Yok = 0, Sekti = 1, FileGecti = 2, FileSiyirdi = 4, FileyeTakildi = 8, BanttanDondu = 16 }

    // Adim'in bildirdiği olay (değer tipi, ayırma yok). FileSiyirdi her zaman FileGecti ile birlikte gelir.
    // sx, sy: sekme noktası; kesir: temasın adım içindeki yeri (0..1); vIn, aciIn: gelen hız (m/s) ve yatayla açı (°).
    // fx, fz: file düzlemini geçiş noktası; pay: top alt yüzeyinin bant üstünden yüksekliği (negatif = temas).
    // fv, fvy: file düzlemine gelişte hız (m/s) ve boyuna bileşeni, temastan önce (görünüm filenin ne kadar oynayacağını buradan alır).
    public struct BallEv
    {
        public TopOlay olay;
        public float sx, sy, kesir, vIn, aciIn, fx, fz, pay, fv, fvy;
        public bool disari;
        public bool Has(TopOlay o) { return (olay & o) != 0; }
    }

    public struct PathPt { public float t, x, y, z; }
    // ok: top karşıya geçti (temiz ya da bant sıyırması); siyirdi: let cord; pay = z − lim − R.
    public struct NetPass { public bool var, ok, siyirdi; public float x, z, lim, pay, t; }

    public class SimResult
    {
        public bool sekti, disari;
        public float x, y, t, vIn, aciIn;          // ilk sekme
        public NetPass net;
        public Ball sonra;                          // ilk sekmeden hemen sonraki durum
        public float xTepe, yTepe, zTepe, tTepe;    // sekme sonrası tepe (vuruş fırsatı)
        public bool sekti2; public float x2, y2, t2; // ikinci sekme
        public List<PathPt> path;
    }

    // Aim çıktısı: dönüş vektörü, gerçek ilk sekme (x, y, t), file payı, açı/yön/hız, hedeften sapma ve açının file için
    // yükseltilip yükseltilmediği.
    public struct AimInfo
    {
        public float wx, wy, wz, x, y, t, pay, elev, az, v, hata;
        public bool raised;
        public int ucus;   // çözücünün koşturduğu uçuş sayısı (maliyet ölçümü)
    }
}
