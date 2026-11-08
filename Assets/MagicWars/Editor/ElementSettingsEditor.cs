using UnityEditor;
using UnityEngine;

namespace MagicWars.Editor
{
    /// <summary>Dibuja los campos marcados con <see cref="EtiquetaAttribute"/> con su nombre en español.</summary>
    [CustomPropertyDrawer(typeof(EtiquetaAttribute))]
    public sealed class EtiquetaDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var attr = (EtiquetaAttribute)attribute;
            var content = new GUIContent(attr.Text, label.tooltip);
            if (attr.HasRange && property.propertyType == SerializedPropertyType.Float)
                EditorGUI.Slider(position, property, attr.Min, attr.Max, content);
            else if (attr.HasRange && property.propertyType == SerializedPropertyType.Integer)
                EditorGUI.IntSlider(position, property, Mathf.RoundToInt(attr.Min), Mathf.RoundToInt(attr.Max), content);
            else
                EditorGUI.PropertyField(position, property, content, true);
        }
    }

    /// <summary>Muestra los ajustes de los elementos dentro del componente de habilidades de cada mago.</summary>
    [CustomEditor(typeof(SpellKit), true)]
    public sealed class SpellKitEditor : UnityEditor.Editor
    {
        UnityEditor.Editor settingsEditor;

        public override void OnInspectorGUI()
        {
            var kit = (SpellKit)target;
            DrawDefaultInspector();
            if (!kit.Settings && Application.isPlaying) kit.Settings = ElementSettings.Current;
            if (!kit.Settings) return;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Ajustes de los elementos (se guardan en el archivo)", EditorStyles.boldLabel);
            CreateCachedEditor(kit.Settings, null, ref settingsEditor);
            settingsEditor.OnInspectorGUI();
            if (Application.isPlaying && kit.TryGetComponent<Wizard>(out var wizard))
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Ahora mismo", $"vida {wizard.Health} · recargas {wizard.PrimaryWait:0.00} / {wizard.SecondaryWait:0.00} s · lento {wizard.SlowAmount * 100:0} % ({wizard.SlowRemaining:0.0} s)");
                Repaint();
            }
        }

        public const string AssetPath = "Assets/MagicWars/Resources/ElementSettings.asset";

        [MenuItem("Magic Wars/Ajustes de los elementos")]
        static void SelectSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<ElementSettings>(AssetPath);
            if (!settings) { ArenaAssetBuilder.Generate(); settings = AssetDatabase.LoadAssetAtPath<ElementSettings>(AssetPath); }
            Selection.activeObject = settings;
            EditorGUIUtility.PingObject(settings);
        }
    }
}
