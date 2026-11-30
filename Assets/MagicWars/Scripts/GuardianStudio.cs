using System.Collections.Generic;
using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Retratos de los guardianes para la interfaz: el mismo modelo 3D del juego, colocado lejos de la arena y fotografiado con una
    /// cámara propia en una textura (cuerpo entero para la selección y busto para la fila de retratos). Se renderiza una sola vez por
    /// retrato; la interfaz solo dibuja la textura.
    /// </summary>
    public sealed class GuardianStudio : MonoBehaviour
    {
        static GuardianStudio instance;
        static readonly Vector3 Place = new Vector3(400, -300, 400);
        readonly Dictionary<string, RenderTexture> shots = new Dictionary<string, RenderTexture>();
        readonly Dictionary<Element, Transform> models = new Dictionary<Element, Transform>();
        readonly List<(string key, Element e, bool full)> pending = new List<(string, Element, bool)>();
        Camera cam;
        float nextLive;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { instance = null; }

        /// <summary>Retrato del guardián de una clase (nulo si esa clase aún no tiene guardián o si el retrato no está listo).</summary>
        public static Texture Portrait(Element e, bool fullBody)
        {
            if (!Guardians.Has(e) || !Application.isPlaying) return null;
            if (!instance)
            {
                var go = new GameObject("Estudio de retratos de los guardianes") { hideFlags = HideFlags.DontSave };
                DontDestroyOnLoad(go);
                instance = go.AddComponent<GuardianStudio>();
            }
            return instance.Get(e, fullBody);
        }

        Texture Get(Element e, bool full)
        {
            string key = e + (full ? ".entero" : ".busto");
            if (shots.TryGetValue(key, out var rt) && rt && rt.IsCreated())
            {
                if (full && Time.unscaledTime >= nextLive && !pending.Exists(p => p.key == key)) { pending.Add((key,e,full)); nextLive=Time.unscaledTime+.04f; }
                return rt;
            }
            if (!pending.Exists(p => p.key == key)) pending.Add((key, e, full));
            return null;
        }

        void LateUpdate()
        {
            if (pending.Count == 0) return;
            TournamentStage.Render(transform);
            if (!cam)
            {
                cam = new GameObject("Cámara del estudio").AddComponent<Camera>();
                cam.transform.SetParent(transform, false);
                cam.enabled = false;
                cam.orthographic = true;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0, 0, 0, 0);
                cam.allowHDR = false;
                cam.allowMSAA = true;
                cam.nearClipPlane = .1f;
                cam.farClipPlane = 30;
                var fill = new GameObject("Luz de relleno del estudio").AddComponent<Light>();
                fill.transform.SetParent(transform, false);
                fill.type = LightType.Point;
                fill.range = 9;
                fill.intensity = 3.2f;
                fill.color = new Color(.85f, .9f, 1f);
                fill.transform.position = Place + new Vector3(-2, 2.5f, 3);
                // Luz frontal suave (solo alcanza al estudio): el crema y la cara se leen sin brillo.
                var front = new GameObject("Luz frontal del estudio").AddComponent<Light>();
                front.transform.SetParent(transform, false);
                front.type = LightType.Point;
                front.range = 9;
                front.intensity = 2.4f;
                front.color = new Color(1f, .96f, .9f);
                front.transform.position = Place + new Vector3(1.2f, 1.6f, 3.5f);
            }
            foreach (var (key, e, full) in pending)
            {
                if (!models.TryGetValue(e, out var model) || !model)
                {
                    model = new GameObject("Guardián " + e).transform;
                    model.SetParent(transform, false);
                    model.position = Place;
                    model.rotation = Quaternion.Euler(0, -28, 0); // tres cuartos, mirando a la derecha de la pantalla
                    ArenaWorld.EnsureMaterials();
                    Guardians.Build(e, model, null, ArenaWorld.Fire);
                    foreach (var t in model.GetComponentsInChildren<Transform>(true)) if (t.name == "Ascua del bastón") t.gameObject.SetActive(false); // sin magia en reposo
                    models[e] = model;
                }
                foreach (var m in models.Values) if (m) m.gameObject.SetActive(m == model);
                if(!shots.TryGetValue(key,out var rt) || !rt)
                {
                    rt = new RenderTexture(full ? 700 : 256, full ? 840 : 256, 24, RenderTextureFormat.ARGB32) { name = "Retrato " + key, antiAliasing = 4 };
                    rt.Create();
                }
                cam.targetTexture = rt;
                cam.aspect = rt.width / (float)rt.height;
                // Encuadre según la medida de cada guardián. Cuerpo entero: los pies en la misma línea, así se notan las alturas
                // (el ajolote es más bajo que el ciervo); solo se aleja si no cabe. Busto: centrado en la cabeza.
                var all = Measure(model);
                Vector3 look;
                if (full)
                {
                    float size = Mathf.Max(1.12f, all.extents.y * 1.04f, all.extents.x / cam.aspect * 1.06f);
                    cam.orthographicSize = size;
                    look = new Vector3(all.center.x, all.min.y - .1f + size, Place.z);
                }
                else
                {
                    var headPart = FindPart(model, "Cabeza");
                    var head = headPart ? Measure(headPart) : all;
                    cam.orthographicSize = Mathf.Clamp(Mathf.Max(head.extents.x, head.extents.y) * 1.25f + .2f, .5f, .8f);
                    look = new Vector3(head.center.x, head.center.y - .06f, Place.z);
                }
                cam.transform.position = look + new Vector3(0, full ? .35f : .12f, 6);
                cam.transform.LookAt(look);
                var motion=model.GetComponent<GuardianMotion>();
                if(motion)motion.Pose(true);
                cam.Render();
                cam.targetTexture = null;
                shots[key] = rt;
            }
            pending.Clear();
            foreach (var m in models.Values) if (m) m.gameObject.SetActive(false);
        }

        static Bounds Measure(Transform root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(root.position + Vector3.up, Vector3.one * 2);
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        static Transform FindPart(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>()) if (t.name == name) return t;
            return null;
        }

        void OnDestroy()
        {
            foreach (var rt in shots.Values) if (rt) { rt.Release(); Destroy(rt); }
            TournamentStage.Release();
        }
    }
}
