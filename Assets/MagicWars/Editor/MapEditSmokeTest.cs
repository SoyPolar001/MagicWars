using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MagicWars.Editor
{
    /// <summary>
    /// Prueba del mapa editable (Magic Wars → Prueba del mapa editable): pone una marca en el Patio de la escena y otra en el prefab del
    /// Claustro, mueve un brasero, ejecuta la preparación (que no debe tocarlos), entra en Play (el Patio de la escena se reutiliza sin
    /// duplicarse, con la marca; el Claustro sale del prefab con la suya y se puede volver al Patio), sale de Play y comprueba que las
    /// ediciones siguen. Al final deja la escena y el prefab como estaban. Informe en PrototypeChecks/mapa/informe.txt.
    /// </summary>
    [InitializeOnLoad]
    public static class MapEditSmokeTest
    {
        const string Key = "MagicWars.MapEdit";
        const string Mark = "Marca de prueba (edición)";
        static readonly Vector3 BrazierMove = new Vector3(.37f, 0, -.21f);
        static MapEditSmokeTest() { EditorApplication.playModeStateChanged += OnState; EditorApplication.update += Tick; }

        static readonly List<string> lines = new List<string>();
        static int stage, frames;
        static bool ok = true;

        [MenuItem("Magic Wars/Prueba del mapa editable")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) return;
            lines.Clear(); ok = true;
            try
            {
                ArenaPrefabs.EnsureScene();
                var patio = ScenePatio();
                Check(patio && !patio.Spawned, "La escena MagicArena contiene el Patio editable (sin pulsar Play)");
                Check(Count(patio, "Cobertura") == 4 && Count(patio, "Muro sur (barrera de disparos)") == 1 && patio.GetComponentsInChildren<Light>(true).Length == 1,
                    "El Patio de la escena tiene sus 4 coberturas, el muro sur con su barrera y su luz");
                Check(Camera.main && Camera.main.GetComponent<ArenaCamera>(), "La escena tiene la cámara del juego");
                // Ediciones: una marca nueva en el Patio de la escena, un brasero movido y una marca dentro del prefab del Claustro.
                var mark = GameObject.CreatePrimitive(PrimitiveType.Cube);
                mark.name = Mark;
                mark.transform.SetParent(patio.transform, false);
                mark.transform.localPosition = new Vector3(0, .5f, -8.2f);
                mark.transform.localScale = new Vector3(.4f, .4f, .4f);
                Object.DestroyImmediate(mark.GetComponent<Collider>());
                var brazier = patio.transform.Cast<Transform>().First(t => t.name == "Brasero");
                SessionState.SetString(Key + ".brasero", JsonUtility.ToJson(brazier.localPosition));
                brazier.localPosition += BrazierMove;
                EditorSceneManager.SaveScene(patio.gameObject.scene);
                string claustroPath = ArenaPrefabs.PrefabPath(ArenaMapId.Claustro);
                var contents = PrefabUtility.LoadPrefabContents(claustroPath);
                var m = new GameObject(Mark);
                m.transform.SetParent(contents.transform, false);
                PrefabUtility.SaveAsPrefabAsset(contents, claustroPath);
                PrefabUtility.UnloadPrefabContents(contents);
                AssetDatabase.SaveAssets();
                // La preparación (la que usan las pruebas) no debe sobrescribir nada.
                ArenaPrefabs.EnsureScene();
                patio = ScenePatio();
                Check(patio.transform.Find(Mark) && Vector3.Distance(patio.transform.Cast<Transform>().First(t => t.name == "Brasero").localPosition, JsonUtility.FromJson<Vector3>(SessionState.GetString(Key + ".brasero", "")) + BrazierMove) < .001f,
                    "Tras la preparación siguen la marca y el brasero movido en la escena");
                Check(AssetDatabase.LoadAssetAtPath<GameObject>(ArenaPrefabs.PrefabPath(ArenaMapId.Claustro)).transform.Find(Mark), "Tras la preparación sigue la marca dentro del prefab del Claustro");
                SessionState.SetBool(Key, true);
                SessionState.SetString(Key + ".lines", string.Join("\n", lines));
                SessionState.SetBool(Key + ".ok", ok);
                stage = 0; frames = 0;
                EditorApplication.EnterPlaymode();
            }
            catch (System.Exception e) { lines.Add("FAIL: " + e); ok = false; Finish(); }
        }

        static ArenaMapView ScenePatio() => Object.FindObjectsByType<ArenaMapView>(FindObjectsInactive.Include).FirstOrDefault(v => v.Id == ArenaMapId.Patio && !v.Spawned && v.gameObject.scene.IsValid());
        static int Count(Component root, string name) => root.GetComponentsInChildren<Transform>(true).Count(t => t.name == name);

        static void Check(bool condition, string message)
        {
            lines.Add((condition ? "PASS: " : "FAIL: ") + message);
            ok &= condition;
        }

        static void OnState(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Key, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                lines.Clear();
                lines.AddRange(SessionState.GetString(Key + ".lines", "").Split('\n'));
                ok = SessionState.GetBool(Key + ".ok", true);
                stage = 1; frames = 0;
            }
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                lines.Clear();
                lines.AddRange(SessionState.GetString(Key + ".lines", "").Split('\n'));
                ok = SessionState.GetBool(Key + ".ok", true);
                SessionState.SetBool(Key, false);
                try
                {
                    var scene = EditorSceneManager.OpenScene(ArenaPrefabs.ScenePath);
                    var patio = ScenePatio();
                    Check(patio && patio.gameObject.activeSelf && patio.transform.Find(Mark), "Al salir de Play, el Patio de la escena sigue activo y con la marca");
                    var brazier = patio.transform.Cast<Transform>().First(t => t.name == "Brasero");
                    var original = JsonUtility.FromJson<Vector3>(SessionState.GetString(Key + ".brasero", ""));
                    Check(Vector3.Distance(brazier.localPosition, original + BrazierMove) < .001f, "Al salir de Play, el brasero sigue donde lo moviste");
                    Check(Object.FindObjectsByType<ArenaMapView>(FindObjectsInactive.Include).Length == 1 && !Object.FindAnyObjectByType<Wizard>(), "Al salir de Play no queda ningún mapa duplicado ni ningún mago en la escena");
                    // Limpieza: la escena y el prefab vuelven a como estaban.
                    Object.DestroyImmediate(patio.transform.Find(Mark).gameObject);
                    brazier.localPosition = original;
                    EditorSceneManager.SaveScene(scene);
                    using (var edit = new PrefabUtility.EditPrefabContentsScope(ArenaPrefabs.PrefabPath(ArenaMapId.Claustro)))
                    {
                        var m = edit.prefabContentsRoot.transform.Find(Mark);
                        if (m) Object.DestroyImmediate(m.gameObject);
                    }
                    lines.Add("  (se quitaron la marca y el cambio del brasero de la escena y del prefab)");
                }
                catch (System.Exception e) { lines.Add("FAIL: " + e); ok = false; }
                Finish();
            }
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying || stage == 0 || !SessionState.GetBool(Key, false)) return;
            frames++;
            if (frames < 30) return;
            try
            {
                switch (stage)
                {
                    case 1:
                    {
                        var views = Object.FindObjectsByType<ArenaMapView>(FindObjectsInactive.Include);
                        var active = views.Where(v => v.gameObject.activeInHierarchy).ToList();
                        Check(ArenaWorld.Root && ArenaWorld.Session && active.Count == 1 && !active[0].Spawned && active[0].Id == ArenaMapId.Patio,
                            "En Play se reutiliza el Patio de la escena: un solo mapa activo, sin construir otro");
                        Check(active.Count == 1 && active[0].transform.Find(Mark), "En Play se ve la marca que pusiste en la escena");
                        Check(Object.FindObjectsByType<Light>().Count(l => l.type == LightType.Directional && l.isActiveAndEnabled) == 1, "Una sola luz direccional encendida: la del mapa");
                        var cover = GameObject.Find("Cobertura");
                        Check(cover && cover.GetComponent<Collider>() && ArenaMaps.GroundBlocked(new Vector3(4, 0, -1)), "Las coberturas conservan su colisión y las reglas siguen igual");
                        // A la Batalla en el Claustro: sale del prefab (con su marca) y el Patio de la escena se oculta.
                        BattleRoster.Reset();
                        BattleRoster.JoinKeyboard();
                        BattleRoster.AddBot();
                        BattleRoster.SetMap(ArenaMapId.Claustro);
                        ArenaWorld.Restart(ArenaMode.Battle);
                        stage = 2; frames = 0;
                        break;
                    }
                    case 2:
                    {
                        var active = Object.FindObjectsByType<ArenaMapView>(FindObjectsInactive.Include).Where(v => v.gameObject.activeInHierarchy).ToList();
                        Check(active.Count == 1 && active[0].Id == ArenaMapId.Claustro && active[0].Spawned && active[0].transform.Find(Mark),
                            "En la Batalla del Claustro: un solo mapa activo, creado desde su prefab y con la marca del prefab");
                        Check(ScenePatio() && !ScenePatio().gameObject.activeSelf, "El Patio de la escena queda oculto (no destruido)");
                        BattleRoster.SetMap(ArenaMapId.Patio);
                        ArenaWorld.Restart(ArenaMode.Battle);
                        stage = 3; frames = 0;
                        break;
                    }
                    case 3:
                    {
                        var views = Object.FindObjectsByType<ArenaMapView>(FindObjectsInactive.Include);
                        var active = views.Where(v => v.gameObject.activeInHierarchy).ToList();
                        Check(active.Count == 1 && !active[0].Spawned && active[0].transform.Find(Mark) && views.Count(v => v.Id == ArenaMapId.Claustro) == 0,
                            "De vuelta al Patio: vuelve el de la escena con su marca y el Claustro de la partida se ha destruido");
                        SessionState.SetString(Key + ".lines", string.Join("\n", lines));
                        SessionState.SetBool(Key + ".ok", ok);
                        stage = 0;
                        EditorApplication.ExitPlaymode();
                        break;
                    }
                }
            }
            catch (System.Exception e)
            {
                lines.Add("FAIL: " + e); ok = false;
                SessionState.SetString(Key + ".lines", string.Join("\n", lines));
                SessionState.SetBool(Key + ".ok", false);
                stage = 0;
                EditorApplication.ExitPlaymode();
            }
        }

        static void Finish()
        {
            Directory.CreateDirectory("PrototypeChecks/mapa");
            lines.Add(ok ? "RESULT: PASS" : "RESULT: FAIL");
            File.WriteAllLines("PrototypeChecks/mapa/informe.txt", lines);
            Debug.Log(ok ? "MAP_EDIT_PASSED" : "MAP_EDIT_FAILED");
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
