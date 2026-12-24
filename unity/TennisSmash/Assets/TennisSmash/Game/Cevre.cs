// Kort çevresi (2026-12-08, yasin: "atmosfer de yaratabiliriz oyun alanı dışındaki yerlere"). Açılış görselindeki "gün batımı
// toprak kortu" havası oyuna taşınır: lacivert rüzgâr brandalı çit, arkada ve yanlarda basamaklı tribün + seyirci, hakem
// kulesi, oyuncu bankları, aydınlatma direkleri ve sol dışta uzun gölge düşüren ağaçlar. Hepsi oyun alanının DIŞINDA
// (CourtView.ARKA / YAN payının ötesinde): top, oyuncu ve çizgi okunurluğuna dokunmaz; Core bunların hiçbirini bilmez.
// Neden kodla ve kutularla: Birdie düzeni (sahne koddan, .meta yok); hazır model seçilene kadar siluet yeter, kamera 40° yukarıdan
// baktığı için çevre zaten küçük ve ayrıntısız görünür. Maliyet: malzeme başına TEK birleşik mesh (7 çizim çağrısı + 5 ağaç),
// hepsi durağan, karede iş yok. Yüzler çift taraflı üretilir (sarım yönü tek tek doğrulanmak zorunda kalmasın; ~9 bin üçgen).
// Renkler marka paletinden: lacivert #14213D, toprak turuncusu #E2703A, top sarısı #D7F23C, kırık beyaz #F6F1E7.
using System.Collections.Generic;
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public static partial class Cevre
    {
        const float CIT_Y = 8f, CIT_X = 7f, CIT_H = 3f;   // çit: arka çizginin 8 m, yan çizginin 7 m dışı (oyun payı 6,5 / 4 m)

        sealed class Yigin { public readonly List<Vector3> v = new List<Vector3>(); public readonly List<int> ix = new List<int>(); }

        // Sahne paleti (2026-12-20, yol haritası madde 17 "Yeni kort görselleri ve gece ışığı"; Core/Kariyer.cs Sahne). Kamera çevreden
        // çoğunlukla çit, uzak tribün ve zemin payını görür (gök neredeyse hiç görünmez), bu yüzden fark renk ve ışıktan gelir:
        //  • İstanbul: kırmızı rüzgâr brandası, beyaz şerit; tribün kırmızı-beyaz ağırlıklı (seyirci aynı dört renkten).
        //  • Gece: koyu lacivert çit; ağaç yok (gece gölgesi düşürmez); direklerin lambaları yanar, lamba başlarında ve uzak tribünün
        //    üstünde ışık halesi (toplamalı saydam kart; gerçek ışık kaynağı eklenmez, maliyet tek çizim çağrısı).
        //  • Salon: kapalı salon; koyu duvar, mavi tabela şeridi, ağaç ve ışık direği yok (tavan kameraya girmez).
        //  • İki Yaka (2026-12-23, özel kupa): mor-lacivert çit, kayısı şerit; güneş sağdan alçakta, ağaç yok (gölgesi korta düşmesin).
        //  • Projektör (2026-12-23, özel kupa): Gece gibi haleli ve ağaçsız; çit çivit, şerit parlak mavi.
        //  • Çim (2026-12-23, Game/CimKort.cs): orman yeşili çit, altın şerit, krem ve gül kurusu seyirci; çalı, çiçek ve ağaç tepeleri (Cevre.Cim.cs).
        // Mevcut üç kort (Sahne.Zemin) eskisi gibi: renkler ve nesneler aynı.
        struct Palet { public string cit, tribun, beyaz, turuncu, sari, yaprak; public bool agac, direk, hale; }
        static Palet Pal(Sahne s)
        {
            switch (s)
            {
                case Sahne.Istanbul: return new Palet { cit = "#8E1B2A", tribun = "#3e3036", beyaz = "#F6F1E7", turuncu = "#F6F1E7", sari = "#D7F23C", agac = true, direk = true };
                case Sahne.Gece: return new Palet { cit = "#0E1626", tribun = "#1d1a24", beyaz = "#F6F1E7", turuncu = "#E2703A", sari = "#D7F23C", agac = false, direk = true, hale = true };
                case Sahne.Salon: return new Palet { cit = "#1C1F25", tribun = "#26272d", beyaz = "#D9D6CF", turuncu = "#3A8FB7", sari = "#D7F23C", agac = false, direk = false };
                case Sahne.IkiYaka: return new Palet { cit = "#2E2348", tribun = "#40303f", beyaz = "#F6E7DA", turuncu = "#F0A05D", sari = "#D7F23C", agac = false, direk = true };
                case Sahne.Projektor: return new Palet { cit = "#0B1230", tribun = "#191a2b", beyaz = "#F6F1E7", turuncu = "#3D6BFF", sari = "#D7F23C", agac = false, direk = true, hale = true };
                case Sahne.Cim: return new Palet { cit = "#123d2c", tribun = "#4c4a43", beyaz = "#F4EEDF", turuncu = "#D8B75E", sari = "#C9788F", yaprak = "#2c5a30", agac = true, direk = false };
                default: return new Palet { cit = "#14213D", tribun = "#3a2f3a", beyaz = "#F6F1E7", turuncu = "#E2703A", sari = "#D7F23C", agac = true, direk = true };
            }
        }

        public static void Kur(Transform parent, Sahne sahne = Sahne.Zemin)
        {
            var pal = Pal(sahne);
            var root = new GameObject("cevre_sus").transform; root.SetParent(parent, false);
            Yigin lacivert = new Yigin(), beton = new Yigin(), beyaz = new Yigin(), turuncu = new Yigin(), sari = new Yigin(), lamba = new Yigin();
            float L = Court.L, CW = Court.CW, N = Court.NET;

            // Çit (uzak arka + iki yan) ve üstünde ince turuncu şerit.
            Kutu(lacivert, -CIT_X, CW + CIT_X, -CIT_Y - .15f, -CIT_Y, 0, CIT_H); Kutu(turuncu, -CIT_X, CW + CIT_X, -CIT_Y - .17f, -CIT_Y + .02f, CIT_H, CIT_H + .12f);
            for (int s = 0; s < 2; s++)
            {
                float x = s == 0 ? -CIT_X : CW + CIT_X, d = s == 0 ? -.15f : .15f;
                Kutu(lacivert, Mathf.Min(x, x + d), Mathf.Max(x, x + d), -CIT_Y, L + 6f, 0, CIT_H);
                Kutu(turuncu, Mathf.Min(x, x + d) - .01f, Mathf.Max(x, x + d) + .01f, -CIT_Y, L + 6f, CIT_H, CIT_H + .12f);
            }

            // Tribünler: uzak arkada 6, yanlarda 4 basamak; her basamak 1,3 m derin, 0,75 m yükselir (çitin üstünden görünür).
            var rng = new System.Random(11);
            for (int k = 0; k < 6; k++)
            {
                float y1 = -CIT_Y - .6f - k * 1.3f, z = CIT_H - .4f + k * .75f;
                Kutu(beton, -CIT_X - 2f, CW + CIT_X + 2f, y1 - 1.3f, y1, 0, z);
                for (float x = -CIT_X - 1.5f; x < CW + CIT_X + 1.5f; x += .62f) Seyirci(rng, x, y1 - .75f, z, true, lacivert, beyaz, turuncu, sari);
            }
            for (int s = 0; s < 2; s++) for (int k = 0; k < 4; k++)
            {
                float x1 = s == 0 ? -CIT_X - .6f - k * 1.3f : CW + CIT_X + .6f + k * 1.3f, z = CIT_H - .4f + k * .75f;
                Kutu(beton, Mathf.Min(x1, x1 + (s == 0 ? -1.3f : 1.3f)), Mathf.Max(x1, x1 + (s == 0 ? -1.3f : 1.3f)), -CIT_Y + 1f, L + 2f, 0, z);
                for (float y = -CIT_Y + 1.5f; y < L + 1.5f; y += .62f) Seyirci(rng, x1 + (s == 0 ? -.75f : .75f), y, z, false, lacivert, beyaz, turuncu, sari);
            }

            // Hakem kulesi (sol direğin dışında, file hizasında): dört ayak, oturak, sırtlık.
            float hx = -Court.DIREK - 1.1f;
            for (int i = 0; i < 4; i++) { float ax = hx + (i % 2 == 0 ? -.3f : .3f), ay = N + (i < 2 ? -.3f : .3f); Kutu(lacivert, ax - .04f, ax + .04f, ay - .04f, ay + .04f, 0, 1.85f); }
            Kutu(beyaz, hx - .38f, hx + .38f, N - .38f, N + .38f, 1.85f, 1.93f); Kutu(lacivert, hx - .38f, hx - .30f, N - .38f, N + .38f, 1.93f, 2.6f);
            Kutu(turuncu, hx - .22f, hx + .18f, N - .2f, N + .2f, 1.93f, 2.45f);   // hakem gövdesi (siluet)
            Kutu(beyaz, hx - .14f, hx + .10f, N - .12f, N + .12f, 2.45f, 2.72f);

            // Oyuncu bankları: kulenin iki yanında, üstünde havlu (top sarısı) ve çanta (lacivert).
            for (int s = 0; s < 2; s++)
            {
                float y0 = s == 0 ? N - 4.6f : N + 2.6f;
                Kutu(beyaz, hx - .25f, hx + .25f, y0, y0 + 2f, .38f, .46f); Kutu(lacivert, hx - .2f, hx + .2f, y0 + .1f, y0 + .2f, 0, .38f); Kutu(lacivert, hx - .2f, hx + .2f, y0 + 1.8f, y0 + 1.9f, 0, .38f);
                Kutu(sari, hx - .18f, hx + .18f, y0 + .3f, y0 + .75f, .46f, .5f); Kutu(lacivert, hx - .2f, hx + .2f, y0 + 1.1f, y0 + 1.7f, .46f, .78f);
            }

            // Aydınlatma direkleri (dört köşe, çitin dışında) ve lamba kutuları (ışık vermez, yalnız parlak yüzey).
            if (pal.direk)
                for (int i = 0; i < 4; i++)
                {
                    float x = i % 2 == 0 ? -CIT_X - 1f : CW + CIT_X + 1f, y = i < 2 ? -CIT_Y - 1f : L + 5f;
                    Kutu(lacivert, x - .12f, x + .12f, y - .12f, y + .12f, 0, 11f); Kutu(lamba, x - .9f, x + .9f, y - .25f, y + .25f, 11f, 11.9f);
                }

            if (sahne == Sahne.Cim) { Cicek(beyaz, sari); CimSus(root); }
            Ekle(root, "cit", lacivert, Kit.Lit(Kit.Hex(pal.cit), .1f)); Ekle(root, "tribun", beton, Kit.Lit(Kit.Hex(pal.tribun), .05f));
            Ekle(root, "beyaz", beyaz, Kit.Lit(Kit.Hex(pal.beyaz), .1f)); Ekle(root, "turuncu", turuncu, Kit.Lit(Kit.Hex(pal.turuncu), .1f));
            Ekle(root, "sari", sari, Kit.Lit(Kit.Hex(pal.sari), .1f)); Ekle(root, "lamba", lamba, Kit.Unlit(Kit.Hex(pal.hale ? "#FFFDF2" : "#FFE9B8")), false);
            if (pal.hale) Hale(root);
            if (!pal.agac) return;

            // Ağaçlar: sol dışta (tribünün arkasında) sıra; alçak güneşte gölgeleri korta doğru uzar (açılış görselindeki çizgiler).
            var kure = Kit.Sphere(12, 8); var yesil = Kit.Lit(Kit.Hex(pal.yaprak ?? "#1f3a2c"), 0f);
            for (int i = 0; i < 5; i++)
            {
                // İlk tur (r4): 6,5 m'lik taçlar kortun yarısını gölgeye boğuyor, top ve çizgi okunurluğunu düşürüyordu. Taçlar küçüldü ve
                // uzaklaştı: gölge sol payı ve sol yan çizgiyi yalar, oyun alanının ortası güneşte kalır.
                var g = Kit.MeshObj("agac", root, kure, yesil, true); float r = 4.2f + (i * 37 % 5) * .35f;
                g.transform.localPosition = Kit.W(-CIT_X - 12f - (i % 2) * 2f, -4f + i * 7.5f, 6.2f + (i % 3) * .6f); g.transform.localScale = new Vector3(r, r * 1.25f, r);
            }
        }

        // Gece ışık halesi: dört lamba başında büyük, uzak tribünün üstünde (ışık rampası) beş küçük toplamalı kart. Kartlar kameraya
        // dönük (kamera kortun gerisinden ~40° aşağı bakar). Tek doku, tek malzeme, kurulumda bir kez; karede iş yok.
        static void Hale(Transform root)
        {
            var duz = Kit.FlatQuad(); var m = Kit.Additive(new Color(1f, .96f, .84f, .55f), Kit.RadialTex());
            float L = Court.L, CW = Court.CW;
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -CIT_X - 1f : CW + CIT_X + 1f, y = i < 2 ? -CIT_Y - 1f : L + 5f;
                var g = Kit.MeshObj("hale", root, duz, m); g.transform.localPosition = Kit.W(x, y, 11.45f); g.transform.localRotation = Quaternion.Euler(-55f, 0f, 0f); g.transform.localScale = new Vector3(4.2f, 1f, 4.2f);
            }
            float zr = CIT_H - .4f + 5 * .75f + 1.2f, yr = -CIT_Y - .6f - 5 * 1.3f;
            for (int k = 0; k < 5; k++)
            {
                var g = Kit.MeshObj("hale_rampa", root, duz, m); g.transform.localPosition = Kit.W(-CIT_X + (CW + 2f * CIT_X) * (k + .5f) / 5f, yr, zr);
                g.transform.localRotation = Quaternion.Euler(-55f, 0f, 0f); g.transform.localScale = new Vector3(3.2f, 1f, 1.6f);
            }
        }

        // Seyirci: gövde + baş kutusu; koltukların ~%78'i dolu, renk paletten rastgele (tohum sabit: her açılışta aynı tribün).
        static void Seyirci(System.Random rng, float x, float y, float z, bool arka, Yigin lacivert, Yigin beyaz, Yigin turuncu, Yigin sari)
        {
            int r = rng.Next(100); if (r < 22) return;
            Yigin g = r < 50 ? lacivert : r < 74 ? beyaz : r < 92 ? turuncu : sari;
            float w = .22f, d = .16f; float gx = arka ? w : d, gy = arka ? d : w;
            Kutu(g, x - gx, x + gx, y - gy, y + gy, z, z + .55f);
            Kutu(r % 3 == 0 ? lacivert : beyaz, x - .11f, x + .11f, y - .11f, y + .11f, z + .58f, z + .8f);
        }

        // Kort koordinatında kutu (x enine, y boyuna, z yukarı); taban yüzü yok. Her yüz çift taraflı, kendi köşeleriyle (düz gölgeleme).
        static void Kutu(Yigin m, float x0, float x1, float y0, float y1, float z0, float z1)
        {
            Vector3 a = Kit.W(x0, y0, z0), b = Kit.W(x1, y0, z0), c = Kit.W(x1, y1, z0), d = Kit.W(x0, y1, z0);
            Vector3 e = Kit.W(x0, y0, z1), f = Kit.W(x1, y0, z1), g = Kit.W(x1, y1, z1), h = Kit.W(x0, y1, z1);
            Yuz(m, e, f, g, h); Yuz(m, a, b, f, e); Yuz(m, b, c, g, f); Yuz(m, c, d, h, g); Yuz(m, d, a, e, h);
        }
        static void Yuz(Yigin m, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int k = m.v.Count; m.v.Add(a); m.v.Add(b); m.v.Add(c); m.v.Add(d); m.ix.Add(k); m.ix.Add(k + 1); m.ix.Add(k + 2); m.ix.Add(k); m.ix.Add(k + 2); m.ix.Add(k + 3);
            k = m.v.Count; m.v.Add(a); m.v.Add(b); m.v.Add(c); m.v.Add(d); m.ix.Add(k); m.ix.Add(k + 2); m.ix.Add(k + 1); m.ix.Add(k); m.ix.Add(k + 3); m.ix.Add(k + 2);
        }
        static void Ekle(Transform root, string ad, Yigin m, Material mt, bool golge = true)
        {
            if (m.v.Count == 0) return;
            var mesh = Kit.FromLists(ad, m.v, m.ix);
            if (m.v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            Kit.MeshObj(ad, root, mesh, mt, golge);
        }
    }
}
