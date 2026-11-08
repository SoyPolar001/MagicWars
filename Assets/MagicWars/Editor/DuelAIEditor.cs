using UnityEditor;
using UnityEngine;

namespace MagicWars.Editor
{
    /// <summary>
    /// Muestra los ajustes del rival dentro de su componente <see cref="DuelAI"/> para poder cambiarlos
    /// durante el juego sin buscar el archivo. Los cambios se guardan en DuelAISettings.asset.
    /// </summary>
    [CustomEditor(typeof(DuelAI))]
    public sealed class DuelAIEditor : UnityEditor.Editor
    {
        UnityEditor.Editor settingsEditor;

        public override void OnInspectorGUI()
        {
            var ai = (DuelAI)target;
            DrawDefaultInspector();
            if (!ai.Settings && Application.isPlaying) ai.Settings = DuelAISettings.Load();
            if (ai.Settings)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Ajustes del rival (se guardan en el archivo)", EditorStyles.boldLabel);
                CreateCachedEditor(ai.Settings, null, ref settingsEditor);
                settingsEditor.OnInspectorGUI();
            }
            if (Application.isPlaying)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Ahora mismo", ai.State);
                EditorGUILayout.LabelField("Ataques / esquivas / sellos", $"{ai.AttacksStarted} / {ai.DodgesTried} / {ai.SealsCast}");
                var t = ai.Tuning;
                EditorGUILayout.LabelField("Dificultad (menú Ajustes)", GameSettings.Name(GameSettings.Difficulty));
                EditorGUILayout.LabelField("Valores efectivos", $"vel. {t.Velocidad:0.00} · ataque cada {t.IntervaloDeAtaque:0.00} s · aviso {t.AvisoDeDisparo:0.00} s");
                EditorGUILayout.LabelField(" ", $"error {t.ErrorDePunteria:0.#}° · reacción {t.TiempoDeReaccion:0.00} s · esquiva {t.ProbabilidadDeEsquiva:0.00} · sello {t.ProbabilidadDeSello:0.00}");
                Repaint();
            }
        }

        [MenuItem("Magic Wars/Ajustes del rival")]
        static void SelectSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<DuelAISettings>("Assets/MagicWars/Resources/DuelAISettings.asset");
            if (!settings) settings = ArenaAssetBuilder.Generate() ? AssetDatabase.LoadAssetAtPath<DuelAISettings>("Assets/MagicWars/Resources/DuelAISettings.asset") : null;
            Selection.activeObject = settings;
            EditorGUIUtility.PingObject(settings);
        }
    }
}
