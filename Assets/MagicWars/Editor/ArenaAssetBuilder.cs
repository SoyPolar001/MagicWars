using System.IO;
using UnityEditor;
using UnityEngine;

namespace MagicWars.Editor
{
    /// <summary>
    /// Guarda como archivos los materiales y la textura que el juego antes creaba solo por código.
    /// Así Unity los incluye (con sus shaders y variantes) al exportar el ejecutable.
    /// </summary>
    public static class ArenaAssetBuilder
    {
        const string MaterialsFolder = "Assets/MagicWars/Materials";
        const string ResourcesFolder = "Assets/MagicWars/Resources";

        [MenuItem("Magic Wars/Generar recursos del prototipo")]
        public static void GenerateMenu()
        {
            var assets = Generate();
            Selection.activeObject = assets;
            Debug.Log("Recursos del prototipo generados en " + MaterialsFolder);
        }

        public static ArenaAssets Generate()
        {
            Directory.CreateDirectory(MaterialsFolder);
            Directory.CreateDirectory(ResourcesFolder);
            AssetDatabase.Refresh();

            string assetsPath = ResourcesFolder + "/ArenaAssets.asset";
            var assets = AssetDatabase.LoadAssetAtPath<ArenaAssets>(assetsPath);
            if (!assets)
            {
                assets = ScriptableObject.CreateInstance<ArenaAssets>();
                AssetDatabase.CreateAsset(assets, assetsPath);
            }

            var lit = Shader.Find("Universal Render Pipeline/Lit");
            foreach (var spec in ArenaWorld.MaterialSpecs)
            {
                var material = LoadOrCreate(MaterialsFolder + "/" + spec.Key + ".mat", lit);
                ArenaWorld.ConfigureLit(material, spec.Value.color, spec.Value.glow);
                EditorUtility.SetDirty(material);
                typeof(ArenaAssets).GetField(spec.Key).SetValue(assets, material);
            }

            string texturePath = MaterialsFolder + "/BrilloSuave.asset";
            var glow = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (!glow)
            {
                var source = BuildSoftTexture();
                AssetDatabase.CreateAsset(source, texturePath);
                glow = source;
            }
            assets.SoftGlow = glow;

            var sprites = Shader.Find("Sprites/Default");
            assets.FxSolid = LoadOrCreate(MaterialsFolder + "/EfectoSolido.mat", sprites);
            assets.FxSolid.renderQueue = 3100;
            assets.FxSoft = LoadOrCreate(MaterialsFolder + "/EfectoSuave.mat", sprites);
            assets.FxSoft.renderQueue = 3100;
            assets.FxSoft.mainTexture = glow;
            EditorUtility.SetDirty(assets.FxSolid);
            EditorUtility.SetDirty(assets.FxSoft);
            EditorUtility.SetDirty(assets);

            // Ajustes del rival: solo se crean si no existen, para no pisar lo que hayas cambiado.
            string settingsPath = ResourcesFolder + "/DuelAISettings.asset";
            if (!AssetDatabase.LoadAssetAtPath<DuelAISettings>(settingsPath))
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<DuelAISettings>(), settingsPath);
            // Ajustes de fuego y hielo: igual, solo si no existen.
            string elementsPath = ResourcesFolder + "/ElementSettings.asset";
            var elements = AssetDatabase.LoadAssetAtPath<ElementSettings>(elementsPath);
            if (!elements) AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<ElementSettings>(), elementsPath);
            else EditorUtility.SetDirty(elements); // vuelve a guardarlo con los apartados nuevos (agua) sin cambiar fuego ni hielo

            AssetDatabase.SaveAssets();
            ArenaAssets.Forget();
            return assets;
        }

        static Material LoadOrCreate(string path, Shader shader)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material)
            {
                if (material.shader != shader) material.shader = shader;
                return material;
            }
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static Texture2D BuildSoftTexture()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Brillo suave", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + .5f) / size * 2 - 1, dy = (y + .5f) / size * 2 - 1;
                    float a = Mathf.Clamp01(1 - Mathf.Sqrt(dx * dx + dy * dy));
                    a = a * a * (3 - 2 * a);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }
    }
}
