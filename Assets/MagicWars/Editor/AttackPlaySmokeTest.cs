using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using MagicWars.Testing;

namespace MagicWars.Editor
{
    [InitializeOnLoad]
    public static class AttackPlaySmokeTest
    {
        const string Key = "MagicWars.AttackSmoke";
        static bool passed;
        static AttackPlaySmokeTest() { EditorApplication.playModeStateChanged += OnState; }
        [MenuItem("Magic Wars/Prueba de los 40 hechizos de ataque en Play")]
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
                BattleAutoPilot.Suite = BattleAutoPilot.TestSuite.Attack;
                BattleAutoPilot.Output = "PrototypeChecks/ataque";
                new GameObject("Prueba automática · ataque").AddComponent<BattleAutoPilot>();
            }
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool(Key, false);
                BattleAutoPilot.Finished = null;
                BattleAutoPilot.CupSuite = false;
                BattleAutoPilot.Output = "PrototypeChecks/batalla";
                InputSystem.settings.editorInputBehaviorInPlayMode = (InputSettings.EditorInputBehaviorInPlayMode)SessionState.GetInt(Key + ".input", 0);
                Debug.Log(passed ? "ATTACK_SMOKE_PASSED" : "ATTACK_SMOKE_FAILED");
                if (Application.isBatchMode) EditorApplication.Exit(passed ? 0 : 1);
            }
        }
    }
}
