using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using MagicWars.Testing;

namespace MagicWars.Editor
{
    [InitializeOnLoad]
    public static class CatalogPlaySmokeTest
    {
        const string Key = "MagicWars.CatalogSmoke";
        static bool passed;
        static CatalogPlaySmokeTest() { EditorApplication.playModeStateChanged += OnState; }
        [MenuItem("Magic Wars/Prueba del catálogo de 40 hechizos en Play")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) return;
            SessionState.SetBool(Key, true);
            SessionState.SetInt(Key + ".input", (int)InputSystem.settings.editorInputBehaviorInPlayMode);
            EditorSceneManager.OpenScene("Assets/Scenes/MagicArena.unity");
            EditorApplication.EnterPlaymode();
        }
        static void OnState(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Key, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                passed = false;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                BattleAutoPilot.Finished = ok => { passed = ok; EditorApplication.delayCall += EditorApplication.ExitPlaymode; };
                BattleAutoPilot.Suite = BattleAutoPilot.TestSuite.Catalog;
                BattleAutoPilot.Output = "PrototypeChecks/catalogo";
                new GameObject("Prueba automática · catálogo").AddComponent<BattleAutoPilot>();
            }
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool(Key, false);
                BattleAutoPilot.Finished = null;
                BattleAutoPilot.CupSuite = false;
                BattleAutoPilot.Output = "PrototypeChecks/batalla";
                InputSystem.settings.editorInputBehaviorInPlayMode = (InputSettings.EditorInputBehaviorInPlayMode)SessionState.GetInt(Key + ".input", 0);
                Debug.Log(passed ? "CATALOG_SMOKE_PASSED" : "CATALOG_SMOKE_FAILED");
                if (Application.isBatchMode) EditorApplication.Exit(passed ? 0 : 1);
            }
        }
    }
}
