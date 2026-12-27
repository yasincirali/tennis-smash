// Ekran okuyucu (VoiceOver) desteği (2026-12-26, yasin: "tenise de başla düzeltmeye"; tasarım bulguları, Tennis 1. madde). UI Toolkit
// çalışma zamanında ekran okuyucuya hiçbir şey söylemez: okuyucu yalnız UnityEngine.Accessibility ağacını (AccessibilityHierarchy)
// görür. Bu dosya menüdeki öğelerden o ağacı kurar. İki parça:
//  • Erisim: dokunulan her öğe rolünü, durumunu ve işini userData'da taşır (Isle). Topla, görünür öğeleri ekrandaki sırayla listeler:
//    düğmenin adı kendi içindeki yazılardır (ayrı metin yazılmaz, çeviri de hazır gelir), düz yazılar ayrı okunur. Unity'siz API
//    kullanmaz: ekran turu aynı listeyi Linux'ta rapora yazar (adsız düğme, 44 pt'den küçük dokunma alanı).
//  • ErisimKopru: yalnız okuyucu açıkken çalışır (kapalıyken karede tek bool okuması). Saniyede dört kez listeye bakar; değiştiyse
//    ağacı baştan kurar ve bildirir. Seçilen düğme öğenin kendi işini yapar; listede görünmeyen öğeye gelince liste oraya kayar.
//    Maçta iki düğüm vardır: Duraklat ve dokunuşları doğrudan oyuna geçiren kort (okuyucu açıkken kaydırma başka türlü maça ulaşmaz).
// API: Unity 6000.0 (AssistiveSupport, AccessibilityNode.selected Func<bool>, frame ekran pikseli, sol üst köken). Derleme kapısının
// 2021 DLL'lerinde bu sınıflar yok: köprü UNITY_6000_0_OR_NEWER ile sarılı, bulutta gerçek Unity derlemesi denetler.
using System.Collections.Generic;
using System.Text;
using TennisSmash.Core;
using UnityEngine;
using UnityEngine.UIElements;
#if UNITY_6000_0_OR_NEWER
using UnityEngine.Accessibility;
#endif

namespace TennisSmash.Game
{
    public enum ErisimRol { Metin, Dugme, Baslik, Gizli, Top }   // Top: para birimi simgesi (yazısı yok, "400" → "400 top" okunur)
    public sealed class ErisimBilgi { public ErisimRol rol; public bool secili, pasif; public System.Action tik; public string ad, ek; }

    public static class Erisim
    {
        public struct Dugum { public string ad; public ErisimRol rol; public bool secili, pasif; public System.Action tik; public VisualElement oge; public ScrollView liste; }

        public static ErisimBilgi Isle(VisualElement e, ErisimRol rol, System.Action tik = null, bool secili = false, bool pasif = false)
        { var b = e.userData as ErisimBilgi ?? new ErisimBilgi(); b.rol = rol; b.tik = tik; b.secili = secili; b.pasif = pasif; e.userData = b; return b; }
        // ad: içindeki yazıların yerine okunur. ek: yazıların sonuna eklenir ("hediye hazır" gibi, ekranda yalnız işaretle duran bilgi).
        public static void Ad(VisualElement e, string ad, string ek = null) { var b = e.userData as ErisimBilgi; if (b == null) b = Isle(e, ErisimRol.Metin); if (ad != null) b.ad = ad; if (ek != null) b.ek = ek; }

        static readonly StringBuilder sb = new StringBuilder();
        public static void Topla(VisualElement e, List<Dugum> l) { Gez(e, l, null, false); }
        static bool Gorunmez(VisualElement e) { return e.resolvedStyle.display == DisplayStyle.None || e.resolvedStyle.visibility == Visibility.Hidden; }
        // icte: üst öğe zaten bir düğme olarak okundu; içinde yalnız ayrı düğmeler aranır, yazılar yeniden okunmaz.
        static void Gez(VisualElement e, List<Dugum> l, ScrollView sv, bool icte)
        {
            if (e == null || Gorunmez(e)) return; var b = e.userData as ErisimBilgi; if (b != null && b.rol == ErisimRol.Gizli) return;
            var s = e as ScrollView; if (s != null) { sv = s; e = s.contentContainer; }
            bool dugme = b != null && b.rol == ErisimRol.Dugme, grup = b != null && b.rol != ErisimRol.Top && !dugme;
            if (dugme || (grup && !icte))
            {
                string ad = Metin(e, b); if (ad.Length > 0 || dugme) l.Add(new Dugum { ad = ad, rol = b.rol, secili = b.secili, pasif = b.pasif, tik = b.tik, oge = e, liste = sv }); icte = true;
            }
            else if (!icte) { var y = e as Label; if (y != null && !string.IsNullOrEmpty(y.text)) { l.Add(new Dugum { ad = y.text, rol = ErisimRol.Metin, oge = e, liste = sv }); return; } }
            for (int i = 0; i < e.childCount; i++) Gez(e[i], l, sv, icte);
        }
        static bool topVar;
        static string Metin(VisualElement e, ErisimBilgi b)
        {
            sb.Clear(); topVar = false; if (b.ad != null) sb.Append(b.ad); else Yazilar(e, true);
            if (b.ek != null) { if (sb.Length > 0) sb.Append(", "); sb.Append(b.ek); }
            return sb.ToString();
        }
        static void Yazilar(VisualElement e, bool kok)
        {
            if (Gorunmez(e)) return; var b = e.userData as ErisimBilgi;
            if (!kok && b != null) { if (b.rol == ErisimRol.Top) { topVar = true; return; } if (b.rol == ErisimRol.Gizli || b.rol == ErisimRol.Dugme) return; if (b.ad != null) { Ekle(b.ad); return; } }
            var y = e as Label; if (y != null && !string.IsNullOrEmpty(y.text)) Ekle(y.text);
            for (int i = 0; i < e.childCount; i++) Yazilar(e[i], false);
        }
        static void Ekle(string s)
        {
            if (sb.Length > 0) sb.Append(", ");
            if (topVar) { topVar = false; bool sayi = true; foreach (char c in s) if (char.IsLetter(c)) { sayi = false; break; } if (sayi) s = Dil.F("{0} top", s); }
            sb.Append(s);
        }
        // Ekrandaki yer (panel pikseli = ekran pikseli, sol üst köken). Listede kaydırılıp görünmeyen öğe, listenin kenarında ince bir şerit
        // sayılır: yoksa alttaki sekme çubuğunun üstüne düşer ve sekmeye dokunan kişi onu seçer.
        public static Rect Yer(Dugum d)
        {
            var r = d.oge.worldBound; if (d.liste == null) return r; var v = d.liste.contentViewport.worldBound;
            float y0 = Mathf.Clamp(r.yMin, v.yMin, v.yMax - 1f), y1 = Mathf.Clamp(r.yMax, y0 + 1f, v.yMax), x0 = Mathf.Clamp(r.xMin, v.xMin, v.xMax - 1f), x1 = Mathf.Clamp(r.xMax, x0 + 1f, v.xMax);
            return Rect.MinMaxRect(x0, y0, x1, y1);
        }
        public static void Kaydir(Dugum d) { if (d.liste != null && d.oge.panel != null) d.liste.ScrollTo(d.oge); }
    }

    public class ErisimKopru : MonoBehaviour
    {
        public static ErisimKopru Kur(Transform ust, System.Func<VisualElement> menu, System.Func<string> skor, System.Action duraklat, System.Func<bool> macta)
        {
            var g = new GameObject("erisim"); g.transform.SetParent(ust, false); var k = g.AddComponent<ErisimKopru>(); k.menu = menu; k.skor = skor; k.duraklat = duraklat; k.macta = macta; return k;
        }
        System.Func<VisualElement> menu; System.Func<string> skor; System.Action duraklat; System.Func<bool> macta;
#if UNITY_6000_0_OR_NEWER
        readonly List<Erisim.Dugum> liste = new List<Erisim.Dugum>(); AccessibilityHierarchy agac; VisualElement eskiKok; int imza; float bekle; bool acik; string eskiSkor;

        void Update()
        {
            bool a = AssistiveSupport.isScreenReaderEnabled;
            if (a != acik) { acik = a; imza = 0; bekle = 0f; if (!a) { agac = null; return; } }
            if (!a || (bekle -= Time.unscaledDeltaTime) > 0f) return; bekle = .25f;
            var k = menu(); if (k == null) { Mac(); return; }
            liste.Clear(); Erisim.Topla(k, liste); int h = 17;
            for (int i = 0; i < liste.Count; i++) { var d = liste[i]; unchecked { h = h * 31 + (d.ad ?? "").GetHashCode(); h = h * 31 + (int)d.rol + (d.secili ? 8 : 0) + (d.pasif ? 16 : 0); } }
            if (h == imza && agac != null && AssistiveSupport.activeHierarchy == agac) { agac.RefreshNodeFrames(); return; }
            // Ağaç: her öğe kökte, ekrandaki sırayla. Aynı ekranda küçük değişiklik "yerleşim", yeni ekran "ekran değişti" diye bildirilir.
            bool yeniEkran = k != eskiKok || agac == null; eskiKok = k; imza = h; agac = new AccessibilityHierarchy();
            foreach (var d0 in liste)
            {
                var d = d0; var n = agac.AddNode(d.ad); n.role = d.rol == ErisimRol.Dugme ? AccessibilityRole.Button : d.rol == ErisimRol.Baslik ? AccessibilityRole.Header : AccessibilityRole.StaticText;
                n.state = (d.secili ? AccessibilityState.Selected : AccessibilityState.None) | (d.pasif ? AccessibilityState.Disabled : AccessibilityState.None);
                n.frameGetter = () => d.oge.panel != null ? Erisim.Yer(d) : Rect.zero;
                n.focusChanged += (dugum, odakta) => { if (odakta) { Erisim.Kaydir(d); bekle = .05f; } };
                if (d.tik != null) n.selected += () => { bekle = .05f; d.tik(); return true; };
            }
            Ver(yeniEkran);
        }
        void Ver(bool yeniEkran)
        {
            agac.RefreshNodeFrames(); AssistiveSupport.activeHierarchy = agac;
            if (yeniEkran) AssistiveSupport.notificationDispatcher.SendScreenChanged(); else AssistiveSupport.notificationDispatcher.SendLayoutChanged();
        }
        // Maç: üstte Duraklat, altında doğrudan dokunulan kort. Skor değişince okunur (ekranda yalnız yazıyla duruyor).
        void Mac()
        {
            string s = macta() ? skor() : null; if (s == null) { if (agac != null) { agac = null; eskiKok = null; imza = 0; eskiSkor = null; AssistiveSupport.activeHierarchy = null; } return; }
            if (eskiSkor != null && agac != null && AssistiveSupport.activeHierarchy == agac) { if (s != eskiSkor) { eskiSkor = s; AssistiveSupport.notificationDispatcher.SendAnnouncement(s); } return; }
            eskiSkor = s; eskiKok = null; imza = 0; agac = new AccessibilityHierarchy(); var g = Hud.Guvenli; float pt = Hud.CihazPt(), H = Screen.height, ust = H - g.yMax + 68f * pt;
            var d = agac.AddNode(Dil.T("Duraklat")); d.role = AccessibilityRole.Button; d.frameGetter = () => new Rect(g.xMax - 60f * pt, H - g.yMax + 4f * pt, 56f * pt, 60f * pt); d.selected += () => { bekle = .05f; duraklat(); return true; };
            var c = agac.AddNode(Dil.T("Kort. Vurmak için doğrudan kaydır.")); c.role = AccessibilityRole.None; c.allowsDirectInteraction = true; c.frameGetter = () => new Rect(0f, ust, Screen.width, H - ust);
            Ver(true);
        }
#endif
    }
}
