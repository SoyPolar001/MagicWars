using System.Collections.Generic;
using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Mallas facetadas para los guardianes (dirección artística 04): elipsoides, prismas y pirámides con pocos lados y sombreado plano
    /// (cada cara con su propia normal), y materiales mates de un solo color. Pocas formas grandes que se leen desde la cámara del juego.
    /// </summary>
    public static class LowPoly
    {
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static readonly Dictionary<Color, Material> mats = new Dictionary<Color, Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { meshes.Clear(); mats.Clear(); }

        /// <summary>Material mate (sin brillo ni emisión) de un color.</summary>
        public static Material Matte(Color c)
        {
            if (mats.TryGetValue(c, out var m) && m) return m;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            m = new Material(shader) { name = "Mate " + ColorUtility.ToHtmlStringRGB(c), color = c };
            m.SetFloat("_Smoothness", 0);
            m.SetFloat("_Metallic", 0);
            m.SetFloat("_SpecularHighlights", 0);
            m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            m.DisableKeyword("_EMISSION");
            mats[c] = m;
            return m;
        }

        static Mesh Flat(string name, List<Vector3> tris)
        {
            var verts = tris.ToArray();
            var idx = new int[verts.Length];
            for (int i = 0; i < idx.Length; i++) idx[i] = i;
            var mesh = new Mesh { name = name, vertices = verts, triangles = idx };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Elipsoide facetado de radio 0,5 (como la esfera de Unity) con <paramref name="lon"/> lados y <paramref name="lat"/> franjas.</summary>
        public static Mesh Ellipsoid(int lon = 7, int lat = 5)
        {
            string key = "elipsoide." + lon + "." + lat;
            if (meshes.TryGetValue(key, out var cached) && cached) return cached;
            var t = new List<Vector3>();
            Vector3 P(int i, int j)
            {
                float th = Mathf.PI * j / lat, ph = Mathf.PI * 2 * i / lon;
                return new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph)) * .5f;
            }
            for (int j = 0; j < lat; j++)
                for (int i = 0; i < lon; i++)
                {
                    Vector3 a = P(i, j), b = P(i + 1, j), c = P(i, j + 1), d = P(i + 1, j + 1);
                    if (j > 0) { t.Add(a); t.Add(b); t.Add(c); }
                    if (j < lat - 1) { t.Add(b); t.Add(d); t.Add(c); }
                }
            return meshes[key] = Flat(key, t);
        }

        /// <summary>Prisma facetado entre y = 0 y y = 1: radio <paramref name="bottom"/> abajo y <paramref name="top"/> arriba (0 = pirámide).</summary>
        public static Mesh Prism(int sides, float bottom, float top)
        {
            string key = "prisma." + sides + "." + bottom + "." + top;
            if (meshes.TryGetValue(key, out var cached) && cached) return cached;
            var t = new List<Vector3>();
            Vector3 B(int i) { float a = Mathf.PI * 2 * i / sides; return new Vector3(Mathf.Cos(a) * bottom, 0, Mathf.Sin(a) * bottom); }
            Vector3 T(int i) { float a = Mathf.PI * 2 * i / sides; return new Vector3(Mathf.Cos(a) * top, 1, Mathf.Sin(a) * top); }
            for (int i = 0; i < sides; i++)
            {
                t.Add(B(i)); t.Add(T(i)); t.Add(B(i + 1));
                if (top > 0) { t.Add(B(i + 1)); t.Add(T(i)); t.Add(T(i + 1)); t.Add(Vector3.up); t.Add(T(i + 1)); t.Add(T(i)); }
                t.Add(Vector3.zero); t.Add(B(i)); t.Add(B(i + 1));
            }
            return meshes[key] = Flat(key, t);
        }

        static GameObject Part(string name, Mesh mesh, Color color, Transform parent)
        {
            var obj = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            obj.transform.SetParent(parent, false);
            obj.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = obj.GetComponent<MeshRenderer>();
            r.sharedMaterial = Matte(color);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return obj;
        }

        /// <summary>Elipsoide colocado: centro, tamaño (diámetros) y giro en grados.</summary>
        public static GameObject Blob(string name, Transform parent, Color color, Vector3 center, Vector3 size, Vector3 euler = default, int lon = 7, int lat = 5)
        {
            var o = Part(name, Ellipsoid(lon, lat), color, parent);
            o.transform.localPosition = center;
            o.transform.localScale = size;
            o.transform.localRotation = Quaternion.Euler(euler);
            return o;
        }

        /// <summary>Tramo facetado de <paramref name="from"/> a <paramref name="to"/> (miembros, cola, orejas): radio inicial y final.</summary>
        public static GameObject Limb(string name, Transform parent, Color color, Vector3 from, Vector3 to, float r0, float r1, int sides = 6)
        {
            float len = Vector3.Distance(from, to);
            var o = Part(name, Prism(sides, 1, Mathf.Approximately(r0, 0) ? 0 : r1 / r0), color, parent);
            o.transform.localPosition = from;
            o.transform.localRotation = Quaternion.FromToRotation(Vector3.up, (to - from).normalized);
            o.transform.localScale = new Vector3(r0, len, r0);
            return o;
        }

        /// <summary>Pirámide facetada (orejas, mechones de la cola): base en <paramref name="from"/>, punta en <paramref name="to"/>.</summary>
        public static GameObject Spike(string name, Transform parent, Color color, Vector3 from, Vector3 to, float baseRadius, int sides = 4, float squash = 1)
        {
            float len = Vector3.Distance(from, to);
            var o = Part(name, Prism(sides, 1, 0), color, parent);
            o.transform.localPosition = from;
            o.transform.localRotation = Quaternion.FromToRotation(Vector3.up, (to - from).normalized);
            o.transform.localScale = new Vector3(baseRadius, len, baseRadius * squash);
            return o;
        }
    }
}
