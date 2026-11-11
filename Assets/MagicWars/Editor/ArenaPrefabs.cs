using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MagicWars.Editor
{
    /// <summary>
    /// Arenas editables sin Play: crea (solo si faltan) los prefabs de las cuatro arenas (Patio, Claustro, Aldea y Mercado) en
    /// <c>Assets/MagicWars/Resources/Arenas</c>, con materiales propios en <c>Assets/MagicWars/Arenas/Materiales</c>, y prepara la
    /// escena <c>MagicArena</c> con una instancia del Patio y la cámara del juego. Nunca sobrescribe un prefab, un material ni un mapa
    /// que ya existan: para volver al original hay que borrar el prefab y usar «Magic Wars → Arenas: crear las que falten».
    /// </summary>
    public static class ArenaPrefabs
    {
        public const string PrefabFolder = "Assets/MagicWars/Resources/Arenas";
        public const string MaterialFolder = "Assets/MagicWars/Arenas/Materiales";
        public const string ScenePath = "Assets/Scenes/MagicArena.unity";

        public static string PrefabPath(ArenaMapId id) => PrefabFolder + "/" + ArenaMapView.PrefabName(id) + ".prefab";

        [MenuItem("Magic Wars/Arenas: crear las que falten")]
        public static void EnsurePrefabsMenu()
        {
            int made = EnsurePrefabs();
            Debug.Log(made == 0 ? "Todas las arenas ya existían; no se ha cambiado nada." : "Arenas creadas: " + made + " (en " + PrefabFolder + ")");
        }

        /// <summary>Crea los prefabs que falten. Devuelve cuántos ha creado.</summary>
        public static int EnsurePrefabs()
        {
            Directory.CreateDirectory(PrefabFolder);
            Directory.CreateDirectory(MaterialFolder);
            AssetDatabase.Refresh();
            ArenaWorld.EnsureMaterials();
            int made = 0;
            foreach (var id in ArenaMaps.Every)
            {
                string path = PrefabPath(id);
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path)) continue;
                var root = new GameObject(ArenaMapView.PrefabName(id));
                try
                {
                    ArenaMaps.BuildGeometry(id, root.transform);
                    // Luz de la arena (editable): la misma que creaba el juego al empezar.
                    var sun = new GameObject("Luz de la arena").AddComponent<Light>();
                    sun.transform.SetParent(root.transform, false);
                    sun.type = LightType.Directional;
                    sun.intensity = 1.7f;
                    sun.color = new Color(1, .87f, .71f);
                    sun.shadows = LightShadows.Soft;
                    sun.transform.rotation = Quaternion.Euler(48, -35, 0);
                    var view = root.AddComponent<ArenaMapView>();
                    view.Id = id;
                    SaveMaterials(root, ArenaMapView.PrefabName(id));
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    made++;
                }
                finally { Object.DestroyImmediate(root); }
            }
            AssetDatabase.SaveAssets();
            return made;
        }

        /// <summary>Cada material del mapa pasa a ser un archivo propio de esa arena (así editarlo no cambia a los magos ni a la otra arena).</summary>
        static void SaveMaterials(GameObject root, string arena)
        {
            var copies = new Dictionary<Material, Material>();
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = renderer.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var source = mats[i];
                    if (!source) continue;
                    if (!copies.TryGetValue(source, out var copy))
                    {
                        string label = source.name == "Stone" ? "Piedra" : source.name == "DarkStone" ? "Piedra oscura" : source.name == "Gold" ? "Dorado" : source.name == "Fire" ? "Llama" : source.name;
                        string name = (arena + " · " + label).Replace("/", "-").Replace(":", "-");
                        string path = MaterialFolder + "/" + name + ".mat";
                        copy = AssetDatabase.LoadAssetAtPath<Material>(path);
                        if (!copy)
                        {
                            copy = new Material(source) { name = name };
                            AssetDatabase.CreateAsset(copy, AssetDatabase.GenerateUniqueAssetPath(path));
                        }
                        copies[source] = copy;
                    }
                    mats[i] = copy;
                }
                renderer.sharedMaterials = mats;
            }
        }

        [MenuItem("Magic Wars/Crear escena de práctica")]
        public static void EnsureSceneMenu()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureScene();
        }

        /// <summary>
        /// Abre (o crea si no existe) la escena del juego y le añade solo lo que falte: la instancia del Patio y la cámara. Un mapa que ya
        /// está en la escena no se toca. Guarda la escena solo si ha añadido algo.
        /// </summary>
        public static void EnsureScene()
        {
            EnsurePrefabs();
            var scene = File.Exists(ScenePath)
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            bool changed = !File.Exists(ScenePath);
            if (!Object.FindAnyObjectByType<ArenaMapView>(FindObjectsInactive.Include))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(ArenaMapId.Patio));
                var map = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                map.name = ArenaMapView.PrefabName(ArenaMapId.Patio);
                changed = true;
            }
            var cam = Object.FindAnyObjectByType<Camera>();
            if (!cam)
            {
                cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
                cam.tag = "MainCamera";
                cam.orthographic = true;
                cam.nearClipPlane = .1f;
                cam.farClipPlane = 100;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(.035f, .055f, .09f);
                cam.gameObject.AddComponent<ArenaCamera>().Frame(true);
                changed = true;
            }
            // El objeto antiguo que solo decía «pulsa Play» ya no hace falta: el mapa está en la escena.
            var old = GameObject.Find("Arena - pulsa Play para comenzar");
            if (old) { Object.DestroyImmediate(old); changed = true; }
            if (changed) EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = EditorBuildSettings.scenes;
            if (scenes.Length == 0 || scenes[0].path != ScenePath) EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }
    }
}
