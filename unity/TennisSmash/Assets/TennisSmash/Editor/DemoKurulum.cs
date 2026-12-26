// Proje ilk açıldığında demo sahnesini ve oyuncu ayarlarını kurar (Birdie Smash Editor/DemoKurulum.cs'ten uyarlandı, 2026-12-08):
// boş Demo sahnesi (GameRoot her şeyi koddan kurar), dikey ekran, kimlik değerleri CiBuild.Marka'dan, kullanılan yerleşik
// shader'lar "her zaman dahil" listesinde (Shader.Find cihazda null dönmesin), eski Input Manager açık (Input System paketi yok).
// UI Toolkit (Game/Hud): Assets/Resources/ui/PanelSettings.asset yoksa üretilir. Neden (Birdie 2026-10-26 kararı): çalışma
// zamanında CreateInstance ile kurulan PanelSettings UIE çalışma zamanı shader'larını Editor'de bağlanmış olarak taşımaz;
// hiçbir varlık başvurmazsa shader yapıdan atılabilir ve HUD çizilmez. Ek güvence: Hidden/UIE-* "her zaman dahil" listesinde.
// Tür yansımayla alınır: eski Editor DLL'iyle yapılan derleme denetimi de geçsin (Birdie ile aynı).
// Shader listesi = Game/Kit.cs'in kullandıkları, fazlası yok (yapı boyutu): Standard, Unlit/Color, Sprites/Default,
// Legacy Shaders/Particles/Additive.
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TennisSmash.EditorTools
{
    [InitializeOnLoad]
    public static class DemoKurulum
    {
        const string Scene = "Assets/Scenes/Demo.unity";
        static DemoKurulum() { EditorApplication.delayCall += () => { if (!File.Exists(Scene)) Kur(); }; }

        [MenuItem("Tennis Smash/Demo kurulumunu yenile")]
        public static void Kur()
        {
            Directory.CreateDirectory("Assets/Scenes");
            if (!File.Exists(Scene))
            {
                var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(s, Scene);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
            if (SceneManager.GetActiveScene().path != Scene) EditorSceneManager.OpenScene(Scene);
            PlayerSettings.productName = CiBuild.UrunAdi; PlayerSettings.companyName = CiBuild.Sirket;
#pragma warning disable 618   // BuildTargetGroup imzaları Unity 6'da uyarı (hata değil); 2021+ derler
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, CiBuild.Bundle);
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, CiBuild.Bundle);
#pragma warning restore 618
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            ShaderEkle("Standard"); ShaderEkle("Unlit/Color"); ShaderEkle("Sprites/Default"); ShaderEkle("Legacy Shaders/Particles/Additive");
            ShaderEkle("Hidden/UIE-Runtime"); ShaderEkle("Hidden/UIE-AtlasBlit"); ShaderEkle("Hidden/UIE-RuntimeWorld");
            InputEski();
            PanelAyari();
            SesAyari();
            AssetDatabase.SaveAssets();
            Debug.Log(CiBuild.UrunAdi + " demo hazır: " + Scene + " açık, Play'e bas.");
        }

        static void ShaderEkle(string name)
        {
            var sh = Shader.Find(name); if (sh == null) { Debug.LogWarning("Tennis Smash: shader yok: " + name); return; }
            var gs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (gs == null || gs.Length == 0) return;
            var so = new SerializedObject(gs[0]); var arr = so.FindProperty("m_AlwaysIncludedShaders"); if (arr == null) return;
            for (int i = 0; i < arr.arraySize; i++) if (arr.GetArrayElementAtIndex(i).objectReferenceValue == sh) return;
            arr.InsertArrayElementAtIndex(arr.arraySize); arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = sh; so.ApplyModifiedProperties();
        }

        // Ses gecikmesi (2026-12-26): Unity'nin varsayılan tamponu 1024 örnek (~21 ms, birkaç katı kuyrukta). 512 örnek vuruşun sesini temasa
        // yaklaştırır; 256 daha hızlı ama eski telefonda çıtırtı riski var. ProjectSettings depoda yok, değer her derlemede buradan yazılır.
        static void SesAyari()
        {
            var a = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset"); if (a == null || a.Length == 0) { Debug.LogWarning("Tennis Smash: AudioManager yok"); return; }
            var so = new SerializedObject(a[0]); foreach (var ad in new[] { "m_RequestedDSPBufferSize", "m_DSPBufferSize" }) { var p = so.FindProperty(ad); if (p != null) p.intValue = 512; }
            var v = so.FindProperty("m_RealVoiceCount"); if (v != null && v.intValue < 32) v.intValue = 32; so.ApplyModifiedProperties();
        }

        static void PanelAyari()
        {
            const string yol = "Assets/Resources/ui/PanelSettings.asset";
            if (File.Exists(yol)) return;
            var t = typeof(UnityEngine.UIElements.ThemeStyleSheet).Assembly.GetType("UnityEngine.UIElements.PanelSettings");
            if (t == null) { Debug.LogWarning("Tennis Smash: PanelSettings türü bulunamadı; HUD çalışma zamanında kurulur"); return; }
            Directory.CreateDirectory("Assets/Resources/ui");
            var ps = ScriptableObject.CreateInstance(t); ps.name = "PanelSettings";
            var tema = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.ThemeStyleSheet>("Assets/Resources/ui/tema.tss");
            var tp = t.GetProperty("themeStyleSheet"); if (tema != null && tp != null) tp.SetValue(ps, tema, null);
            AssetDatabase.CreateAsset(ps, yol); Debug.Log("Tennis Smash: " + yol + " üretildi");
        }

        // Kod UnityEngine.Input kullanır (Game/Girdi.cs); Input System paketi kurulu değil, eski girdi açık olmalı.
        static void InputEski()
        {
            var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (ps == null || ps.Length == 0) return;
            var so = new SerializedObject(ps[0]); var p = so.FindProperty("activeInputHandler");
            if (p != null && p.intValue == 1) { p.intValue = 2; so.ApplyModifiedProperties(); Debug.LogWarning("Tennis Smash: girdi 'Both' yapıldı; Unity yeniden başlatmanı isteyebilir."); }
        }
    }
}
