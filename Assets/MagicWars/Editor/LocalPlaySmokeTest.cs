using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using MagicWars.Testing;

namespace MagicWars.Editor
{
    [InitializeOnLoad]
    public static class LocalPlaySmokeTest
    {
        const string Key = "MagicWars.LocalSmoke";
        static bool passed;
        static LocalPlaySmokeTest() { EditorApplication.playModeStateChanged += OnState; }
        [MenuItem("Magic Wars/Prueba de duelo local en Play")]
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
                LocalAutoPilot.Finished = ok => { passed = ok; EditorApplication.delayCall += EditorApplication.ExitPlaymode; };
                new GameObject("Prueba de duelo local").AddComponent<LocalAutoPilot>();
            }
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool(Key, false);
                LocalAutoPilot.Finished = null;
                InputSystem.settings.editorInputBehaviorInPlayMode = (InputSettings.EditorInputBehaviorInPlayMode)SessionState.GetInt(Key + ".input", 0);
                Debug.Log(passed ? "LOCAL_SMOKE_PASSED" : "LOCAL_SMOKE_FAILED");
                if (Application.isBatchMode) EditorApplication.Exit(passed ? 0 : 1);
            }
        }
    }
}
