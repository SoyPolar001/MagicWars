using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using MagicWars.Testing;

namespace MagicWars.Editor
{
    /// <summary>
    /// Entra en Play y deja que <see cref="AutoPilot"/> juegue: entrenamiento, pausa, menú y duelo
    /// (cuenta atrás, combate, victoria, derrota, revanchas). Informe en PrototypeChecks/editor/informe.txt.
    /// </summary>
    [InitializeOnLoad]
    public static class PlayModeSmokeTest
    {
        const string Key = "MagicWars.PlaySmokeTest";
        static bool passed;

        static PlayModeSmokeTest() { EditorApplication.playModeStateChanged += OnState; }

        [MenuItem("Magic Wars/Prueba automática en Play")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) return;
            ShaderUtil.allowAsyncCompilation = false;
            SessionState.SetBool(Key, true);
            EditorSceneManager.OpenScene("Assets/Scenes/MagicArena.unity");
            EditorApplication.EnterPlaymode();
        }

        static void OnState(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Key, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                passed = false;
                // Sin ventana de juego enfocada, el editor no entrega la entrada al juego salvo con esta opción.
                UnityEngine.InputSystem.InputSystem.settings.editorInputBehaviorInPlayMode =
                    UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                AutoPilot.Finished = ok => { passed = ok; EditorApplication.delayCall += EditorApplication.ExitPlaymode; };
                AutoPilot.Launch("PrototypeChecks/editor", false, true, "");
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool(Key, false);
                AutoPilot.Finished = null;
                Debug.Log(passed ? "MAGIC_WARS_PLAYTEST_PASSED" : "MAGIC_WARS_PLAYTEST_FAILED");
                if (Application.isBatchMode) EditorApplication.Exit(passed ? 0 : 1);
            }
        }
    }
}
