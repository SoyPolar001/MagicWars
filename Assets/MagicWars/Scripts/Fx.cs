using System.Collections.Generic;
using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Efectos visuales provisionales generados por código: discos y anillos planos,
    /// destellos, chispas, números flotantes y parpadeos de color. No usa recursos externos.
    /// </summary>
    public static class Fx
    {
        public static readonly Color Ember = new Color(1f, .55f, .12f);
        public static readonly Color Flame = new Color(1f, .32f, .06f);
        public static readonly Color GoldLight = new Color(1f, .82f, .42f);
        public static readonly Color Danger = new Color(1f, .2f, .26f);
        public static readonly Color Spirit = new Color(.25f, .95f, .9f);

        public sealed class FloatingText
        {
            public Vector3 Position;
            public string Text;
            public Color Color;
            public float Age, Size;
        }

        public static readonly List<FloatingText> Texts = new List<FloatingText>();

        static Material solid, soft;
        static Texture2D softTexture;
        static Mesh disc, ring, dashedRing;
        static ParticleSystem sparks, embers;
        static MaterialPropertyBlock block;

        public static bool Active => Application.isPlaying;

        // ---------- Recursos compartidos ----------

        public static Material Solid
        {
            get
            {
                var saved = ArenaAssets.Load();
                if (saved && saved.FxSolid) return saved.FxSolid;
                if (!solid) solid = MakeMaterial("FX sólido", null);
                return solid;
            }
        }

        public static Material Soft
        {
            get
            {
                var saved = ArenaAssets.Load();
                if (saved && saved.FxSoft) return saved.FxSoft;
                if (!soft) soft = MakeMaterial("FX suave", SoftTexture);
                return soft;
            }
        }

        public static Material MakeMaterial(string name, Texture texture)
        {
            var shader = Shader.Find("Sprites/Default");
            if (!shader) shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var material = new Material(shader) { name = name, renderQueue = 3100 };
            if (texture) material.mainTexture = texture;
            return material;
        }

        public static Texture2D SoftTexture
        {
            get
            {
                if (softTexture) return softTexture;
                var saved = ArenaAssets.Load();
                if (saved && saved.SoftGlow) return softTexture = saved.SoftGlow;
                const int size = 64;
                softTexture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Brillo suave", wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float dx = (x + .5f) / size * 2 - 1, dy = (y + .5f) / size * 2 - 1;
                        float a = Mathf.Clamp01(1 - Mathf.Sqrt(dx * dx + dy * dy));
                        a = a * a * (3 - 2 * a);
                        pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                    }
                softTexture.SetPixels32(pixels);
                softTexture.Apply();
                return softTexture;
            }
        }

        public static Mesh Disc { get { if (!disc) disc = BuildRing(0, 48, 0, .6f, 1); return disc; } }
        public static Mesh Ring { get { if (!ring) ring = BuildRing(.88f, 64, 0, 1, 1); return ring; } }
        public static Mesh DashedRing { get { if (!dashedRing) dashedRing = BuildRing(.9f, 72, 12, 1, 1); return dashedRing; } }
        /// <summary>Hexágono relleno y su borde: el suelo congelado (forma facetada, distinta del agua redonda).</summary>
        public static Mesh Hexagon { get { if (!hexagon) hexagon = BuildRing(0, 6, 0, .75f, 1); return hexagon; } }
        public static Mesh HexRing { get { if (!hexRing) hexRing = BuildRing(.86f, 6, 0, 1, 1); return hexRing; } }
        static Mesh hexagon, hexRing;
        /// <summary>Contornos de los emblemas de equipo: triángulo (▲) y cuadrado (■).</summary>
        public static Mesh TriangleRing { get { if (!triangleRing) triangleRing = BuildRing(.8f, 3, 0, 1, 1); return triangleRing; } }
        public static Mesh SquareRing { get { if (!squareRing) squareRing = BuildRing(.84f, 4, 0, 1, 1); return squareRing; } }
        static Mesh triangleRing, squareRing;

        /// <summary>Malla plana (plano XZ) de radio 1. inner = 0 crea un disco.</summary>
        static Mesh BuildRing(float inner, int segments, int dashes, float innerAlpha, float outerAlpha)
        {
            var vertices = new List<Vector3>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            for (int i = 0; i < segments; i++)
            {
                if (dashes > 0 && (i * dashes * 2 / segments) % 2 == 1) continue;
                float a0 = i * Mathf.PI * 2 / segments, a1 = (i + 1) * Mathf.PI * 2 / segments;
                int start = vertices.Count;
                vertices.Add(new Vector3(Mathf.Cos(a0) * inner, 0, Mathf.Sin(a0) * inner));
                vertices.Add(new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)));
                vertices.Add(new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)));
                vertices.Add(new Vector3(Mathf.Cos(a1) * inner, 0, Mathf.Sin(a1) * inner));
                colors.Add(new Color(1, 1, 1, innerAlpha));
                colors.Add(new Color(1, 1, 1, outerAlpha));
                colors.Add(new Color(1, 1, 1, outerAlpha));
                colors.Add(new Color(1, 1, 1, innerAlpha));
                triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }
            var mesh = new Mesh { name = inner <= 0 ? "Disco" : "Anillo" };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // ---------- Objetos planos ----------

        /// <summary>Crea un objeto plano (disco o anillo) tendido en el suelo.</summary>
        public static MeshRenderer Flat(string name, Mesh mesh, Vector3 position, float radius, Color color, Transform parent = null)
        {
            var obj = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            obj.transform.SetParent(parent ? parent : ArenaWorld.Runtime, false);
            obj.transform.position = position;
            obj.transform.localScale = new Vector3(radius, 1, radius);
            obj.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = obj.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = Solid;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            SetColor(renderer, color);
            return renderer;
        }

        public static void SetColor(Renderer renderer, Color color)
        {
            if (!renderer) return;
            block ??= new MaterialPropertyBlock();
            block.Clear();
            block.SetColor("_Color", color);
            block.SetColor("_BaseColor", color);
            renderer.SetPropertyBlock(block);
        }

        /// <summary>Tiñe temporalmente renderers con material iluminado (parpadeo de daño).</summary>
        public static void Tint(Renderer[] renderers, Color? color)
        {
            if (renderers == null) return;
            block ??= new MaterialPropertyBlock();
            foreach (var renderer in renderers)
            {
                if (!renderer) continue;
                if (color == null) { renderer.SetPropertyBlock(null); continue; }
                block.Clear();
                block.SetColor("_BaseColor", color.Value);
                block.SetColor("_Color", color.Value);
                block.SetColor("_EmissionColor", color.Value * .6f);
                renderer.SetPropertyBlock(block);
            }
        }

        /// <summary>Disco o anillo que se expande y se desvanece solo.</summary>
        public static void Pulse(Vector3 position, Mesh mesh, float fromRadius, float toRadius, Color fromColor, Color toColor, float duration, bool faceCamera = false)
        {
            if (!Active) return;
            var renderer = Flat("Pulso", mesh, position, fromRadius, fromColor);
            var anim = renderer.gameObject.AddComponent<FxPulse>();
            anim.Setup(fromRadius, toRadius, fromColor, toColor, duration, faceCamera);
        }

        // ---------- Partículas ----------

        static ParticleSystem System(ref ParticleSystem field, string name, float gravity, float drag)
        {
            if (field && field.gameObject.activeInHierarchy) return field;
            var obj = new GameObject(name);
            obj.transform.SetParent(ArenaWorld.Runtime, false);
            var system = obj.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = gravity;
            main.maxParticles = 1500;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.85f, .5f), new GradientAlphaKey(0, 1) });
            fade.color = gradient;
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, .15f));
            if (drag > 0)
            {
                var limit = system.limitVelocityOverLifetime;
                limit.enabled = true;
                limit.drag = drag;
            }
            var renderer = obj.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Soft;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            system.Play();
            field = system;
            return system;
        }

        /// <summary>Chispas que salen disparadas en todas direcciones (o en un cono).</summary>
        public static void Sparks(Vector3 position, Color color, int count, float speed, float size = .16f, float life = .45f, Vector3? bias = null)
        {
            if (!Active) return;
            var system = System(ref sparks, "Chispas", 1.1f, 2.5f);
            var p = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = Random.onUnitSphere;
                dir.y = Mathf.Abs(dir.y) * .8f + .2f;
                if (bias.HasValue) dir = (dir + bias.Value * 1.3f).normalized;
                p.position = position;
                p.velocity = dir * speed * Random.Range(.45f, 1.15f);
                p.startColor = Color.Lerp(color, Color.white, Random.Range(0, .35f));
                p.startSize = size * Random.Range(.6f, 1.3f);
                p.startLifetime = life * Random.Range(.6f, 1.2f);
                system.Emit(p, 1);
            }
        }

        /// <summary>Brasas o humo que suben despacio.</summary>
        public static void Embers(Vector3 position, Color color, int count, float spread, float size = .22f, float life = .9f)
        {
            if (!Active) return;
            var system = System(ref embers, "Brasas", -.12f, 1.2f);
            var p = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                Vector2 c = Random.insideUnitCircle * spread;
                p.position = position + new Vector3(c.x, Random.Range(0, .3f), c.y);
                p.velocity = new Vector3(c.x * .6f, Random.Range(.6f, 1.8f), c.y * .6f);
                p.startColor = Color.Lerp(color, Color.white, Random.Range(0, .25f));
                p.startSize = size * Random.Range(.6f, 1.4f);
                p.startLifetime = life * Random.Range(.6f, 1.3f);
                system.Emit(p, 1);
            }
        }

        /// <summary>Destello esférico orientado a la cámara.</summary>
        public static void Flash(Vector3 position, Color color, float radius, float duration = .16f)
        {
            Pulse(position, Disc, radius * .35f, radius, color, new Color(color.r, color.g, color.b, 0), duration, true);
        }

        // ---------- Texto flotante ----------

        public static void Text(Vector3 position, string text, Color color, float size = 1)
        {
            if (!Active) return;
            if (Texts.Count > 40) Texts.RemoveAt(0);
            Texts.Add(new FloatingText { Position = position + new Vector3(Random.Range(-.2f, .2f), 0, 0), Text = text, Color = color, Size = size });
        }

        public static void UpdateTexts(float dt)
        {
            for (int i = Texts.Count - 1; i >= 0; i--)
            {
                Texts[i].Age += dt;
                Texts[i].Position += Vector3.up * dt * 1.4f;
                if (Texts[i].Age > .9f) Texts.RemoveAt(i);
            }
        }

        public static void Reset()
        {
            Texts.Clear();
            sparks = null;
            embers = null;
        }

        /// <summary>Borra efectos de corta duración (textos, chispas, pulsos) sin destruir los sistemas reutilizables.</summary>
        public static void ClearTransient()
        {
            Texts.Clear();
            SpellPresentation.Clear();
            if (sparks) sparks.Clear();
            if (embers) embers.Clear();
            foreach (var pulse in Object.FindObjectsByType<FxPulse>()) ArenaWorld.Dispose(pulse.gameObject);
        }

        /// <summary>Partículas vivas ahora mismo (para pruebas).</summary>
        public static int LiveParticles => (sparks ? sparks.particleCount : 0) + (embers ? embers.particleCount : 0);
    }

    /// <summary>Anima un disco o anillo: crece, cambia de color y se destruye.</summary>
    public sealed class FxPulse : MonoBehaviour
    {
        float from, to, duration, age;
        Color fromColor, toColor;
        bool faceCamera;
        Renderer body;

        public void Setup(float fromRadius, float toRadius, Color startColor, Color endColor, float time, bool billboard)
        {
            from = fromRadius; to = toRadius; fromColor = startColor; toColor = endColor; duration = Mathf.Max(.01f, time); faceCamera = billboard;
            body = GetComponent<Renderer>();
            Apply(0);
        }

        void Update()
        {
            age += Time.deltaTime;
            float t = Mathf.Clamp01(age / duration);
            Apply(t);
            if (t >= 1) Destroy(gameObject);
        }

        void Apply(float t)
        {
            float eased = 1 - (1 - t) * (1 - t);
            float r = Mathf.Lerp(from, to, eased);
            transform.localScale = new Vector3(r, 1, r);
            if (faceCamera && Camera.main) transform.rotation = Quaternion.FromToRotation(Vector3.up, -Camera.main.transform.forward);
            Fx.SetColor(body, Color.Lerp(fromColor, toColor, t));
        }
    }
}
