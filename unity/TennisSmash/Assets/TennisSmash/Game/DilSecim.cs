// Dil seçimi (2026-12-18): ilk açılışta telefon dili (Türkçe telefon → Türkçe, öteki her dil → İngilizce); Ayarlar'da
// "Dil / Language" seçilince PlayerPrefs "ts_dil" (1 Türkçe, 2 İngilizce) kalıcı olur ve telefon dili artık bakılmaz.
// Ekran turu `-tsdil en|tr` ile dili kayda yazmadan zorlar (iki dilde aynı kareler). Core/Dil.cs tabloyu tutar.
using TennisSmash.Core;
using UnityEngine;

namespace TennisSmash.Game
{
    public static class DilSecim
    {
        const string ANAHTAR = "ts_dil";
        static bool kuruldu;

        // GameRoot.Awake'te bir kez (menü ve HUD kurulmadan önce).
        public static void Kur()
        {
            if (kuruldu) return; kuruldu = true;
            var a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-tsdil") { Dil.Secili = a[i + 1] == "en" ? Lisan.Ingilizce : Lisan.Turkce; return; }
            int k = PlayerPrefs.GetInt(ANAHTAR, 0);
            Dil.Secili = k == 1 ? Lisan.Turkce : k == 2 ? Lisan.Ingilizce : Application.systemLanguage == SystemLanguage.Turkish ? Lisan.Turkce : Lisan.Ingilizce;
        }
        public static void Sec(Lisan l)
        {
            Dil.Secili = l; PlayerPrefs.SetInt(ANAHTAR, l == Lisan.Turkce ? 1 : 2); PlayerPrefs.Save();
        }
    }
}
