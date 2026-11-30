using System.Collections.Generic;
using UnityEngine;

namespace MagicWars
{
    /// <summary>Shared elemental art. Decorative fragments have no collider and never deal damage.</summary>
    public static class SpellPresentation
    {
        static readonly Dictionary<Element, Material> materials = new Dictionary<Element, Material>();
        static readonly System.Random random = new System.Random(731);
        public static Color ColorOf(Element e)
        {
            switch (e)
            {
                case Element.Fire: return new Color(1, .32f, .065f);
                case Element.Ice: return new Color(.48f, .86f, 1);
                case Element.Water: return new Color(.12f, .59f, 1);
                case Element.Wind: return new Color(.65f, 1, .83f);
                case Element.Lightning: return new Color(1, .83f, .24f);
                case Element.Earth: return new Color(.71f, .48f, .29f);
                case Element.Nature: return new Color(.35f, .83f, .28f);
                case Element.Shadow: return new Color(.64f, .3f, .95f);
                default: return new Color(1, .36f, .4f);
            }
        }

        public static Material MaterialOf(Element e)
        {
            if (materials.TryGetValue(e, out var material) && material) return material;
            material = new Material(Fx.Solid) { name = "Hechizo " + e };
            material.color = ColorOf(e);
            return materials[e] = material;
        }

        public static Mesh MeshOf(Element e) => e == Element.Ice || e == Element.Lightning || e == Element.Shadow
            ? LowPoly.Prism(4, .5f, 0) : e == Element.Earth ? LowPoly.Ellipsoid(5, 3) : LowPoly.Ellipsoid(7, 4);

        public static Transform Piece(Transform parent, Element e, Vector3 position, Vector3 scale)
        {
            var obj = new GameObject("Fragmento " + e, typeof(MeshFilter), typeof(MeshRenderer));
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            obj.transform.localScale = scale;
            obj.GetComponent<MeshFilter>().sharedMesh = MeshOf(e);
            var renderer = obj.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = MaterialOf(e);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return obj.transform;
        }

        public static void Cast(Wizard wizard, SpellInfo info, Vector3 origin, Vector3 direction)
        {
            var motion=wizard.Body ? wizard.Body.GetComponent<GuardianMotion>() : null;
            if(motion)motion.Cast(info);
            if (!Fx.Active) return;
            Color c = ColorOf(info.Element);
            Vector3 hand = origin + direction.normalized * .55f;
            SpellSignature.Show(hand,info.Element,direction,false,1,(int)info.Id);
            Fx.Pulse(hand, Fx.HexRing, .1f, .35f, c, new Color(c.r, c.g, c.b, 0), .18f, true);
            Burst(hand, info.Element, direction, 4, .18f);
        }

        public static void Impact(Vector3 position, Element e, Vector3 direction, bool hit)
        {
            if (!Fx.Active) return;
            Color c = ColorOf(e);
            Vector3 ground = new Vector3(position.x, .055f, position.z);
            SpellSignature.Show(position,e,direction,true,hit?1:.65f);
            Fx.Pulse(ground, e == Element.Ice || e == Element.Earth ? Fx.HexRing : Fx.Ring,
                .08f, hit ? .52f : .32f, new Color(c.r, c.g, c.b, .8f), new Color(c.r, c.g, c.b, 0), .24f);
            Burst(position, e, -direction, hit ? 9 : 5, hit ? .32f : .23f);
        }

        static void Burst(Vector3 at, Element e, Vector3 bias, int count, float size)
        {
            for (int i = 0; i < count && SpellFragment.Live < 96; i++)
            {
                float angle = (float)random.NextDouble() * Mathf.PI * 2;
                float speed = 1.2f + (float)random.NextDouble() * 2.1f;
                Vector3 velocity = new Vector3(Mathf.Cos(angle), .4f + (float)random.NextDouble(), Mathf.Sin(angle)) * speed + bias * .8f;
                Vector3 scale = e == Element.Lightning ? new Vector3(.035f, size * 1.7f, .035f)
                    : e == Element.Ice ? new Vector3(size * .35f, size, size * .35f)
                    : e == Element.Nature ? new Vector3(size, .035f, size * .5f)
                    : e == Element.Wind ? new Vector3(size * 1.4f, .025f, .035f)
                    : e == Element.Water ? new Vector3(size * .4f, size * .65f, size * .4f)
                    : Vector3.one * size * .65f;
                var piece = Piece(ArenaWorld.Runtime, e, Vector3.zero, scale);
                piece.position = at;
                piece.rotation = Quaternion.Euler(i * 37, angle * Mathf.Rad2Deg, i * 61);
                piece.gameObject.AddComponent<SpellFragment>().Setup(velocity, scale, e);
            }
        }

        public static void Clear()
        {
            foreach (var f in Object.FindObjectsByType<SpellFragment>())
                if (f) { f.gameObject.SetActive(false); ArenaWorld.Dispose(f.gameObject); }
        }

        /// <summary>The luminous core matches the swept collision radius; thin trails are decoration.</summary>
        public static void Flight(GameObject obj, Element e, float radius)
        {
            if (!Fx.Active || obj.GetComponent<SpellFlight>()) return;
            obj.AddComponent<SpellFlight>().Setup(e, radius);
        }

        static readonly Dictionary<int, Mesh> arcs = new Dictionary<int, Mesh>();
        public static void Slash(Vector3 position, Vector3 direction, float radius, float angle)
        {
            if (!Fx.Active) return;
            int key = Mathf.RoundToInt(angle);
            if (!arcs.TryGetValue(key, out var mesh) || !mesh)
            {
                var vertices = new List<Vector3>();
                var triangles = new List<int>();
                const int segments = 28;
                for (int i = 0; i <= segments; i++)
                {
                    float a = Mathf.Lerp(-angle * .5f, angle * .5f, (float)i / segments) * Mathf.Deg2Rad;
                    Vector3 d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                    vertices.Add(d * .72f); vertices.Add(d);
                    if (i < segments)
                    {
                        int j = i * 2;
                        triangles.AddRange(new[] { j, j + 1, j + 3, j, j + 3, j + 2 });
                    }
                }
                mesh = new Mesh { name = "Media luna " + key };
                mesh.SetVertices(vertices); mesh.SetTriangles(triangles, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
                arcs[key] = mesh;
            }
            Color c = ColorOf(Element.Wind);
            var crescent = Fx.Flat("Corte de vendaval", mesh, position + Vector3.up * .12f, radius, c);
            crescent.transform.rotation = Quaternion.LookRotation(direction);
            crescent.gameObject.AddComponent<FxPulse>().Setup(radius * .75f, radius, c, new Color(c.r, c.g, c.b, 0), .24f, false);
        }
    }

    /// <summary>Three spiralling ribbons, inside the attack radius, rather than stacked flat rings.</summary>
    public sealed class SpellVortex : MonoBehaviour
    {
        readonly LineRenderer[] ribbons = new LineRenderer[3];
        float radius, height;
        public void Setup(float r, float h, Element element)
        {
            radius = r; height = h;
            for (int i = 0; i < ribbons.Length; i++)
            {
                var line = AttackShapes.Line(transform, "Espiral " + i, SpellPresentation.ColorOf(element), .095f);
                line.positionCount = 36;
                line.useWorldSpace = false;
                line.numCapVertices = 3;
                ribbons[i] = line;
            }
        }
        void LateUpdate()
        {
            for (int i = 0; i < ribbons.Length; i++)
                for (int j = 0; j < 36; j++)
                {
                    float p = j / 35f;
                    float angle = p * Mathf.PI * 4 - Time.time * 9 + i * Mathf.PI * 2 / 3;
                    float r = radius * (.32f + p * .55f);
                    ribbons[i].SetPosition(j, new Vector3(Mathf.Cos(angle) * r, p * height, Mathf.Sin(angle) * r));
                }
        }
    }

    public sealed class SpellFragment : MonoBehaviour
    {
        public static int Live { get; private set; }
        Vector3 velocity, scale;
        float age;
        Element element;
        void OnEnable() { Live++; }
        void OnDisable() { Live--; }
        public void Setup(Vector3 motion, Vector3 size, Element e) { velocity = motion; scale = size; element = e; }
        void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            if (age >= .42f) { gameObject.SetActive(false); Destroy(gameObject); return; }
            velocity += Vector3.down * (element == Element.Wind || element == Element.Shadow ? 0 : 7) * dt;
            transform.position += velocity * dt;
            transform.Rotate(130 * dt, 260 * dt, 90 * dt);
            transform.localScale = scale * (1 - age / .42f);
        }
    }

    public sealed class SpellFlight : MonoBehaviour
    {
        Element element;
        float radius;
        Transform art;
        Transform core;
        Transform[] satellites;
        bool hiddenOriginal;
        public void Setup(Element e, float r)
        {
            element = e; radius = r;
            art = new GameObject("Nucleo elemental (sin colision)").transform;
            art.SetParent(ArenaWorld.Runtime, false);
            satellites = new Transform[3];
            for (int i = 0; i < satellites.Length; i++)
                satellites[i] = SpellPresentation.Piece(art, e, Vector3.zero, Vector3.one * radius * .65f);
            core = SpellPresentation.Piece(art, e, Vector3.zero, Vector3.one * radius * 2);
            var heart=SpellPresentation.Piece(core,e,Vector3.zero,Vector3.one*.57f);
            heart.GetComponent<MeshRenderer>().sharedMaterial=LowPoly.Matte(Color.Lerp(SpellPresentation.ColorOf(e),Color.white,.72f));
            var bolt = GetComponent<SpellBolt>();
            if (bolt && bolt.Spell == SpellId.IceDisc)
            {
                core.GetComponent<MeshFilter>().sharedMesh = LowPoly.Prism(12, .5f, .5f);
                core.localPosition = Vector3.down * .05f;
                core.localScale = new Vector3(radius * 2, .1f, radius * 2);
            }
            else if (e == Element.Ice || e == Element.Lightning || e == Element.Shadow)
            {
                core.localScale = new Vector3(radius * 2, radius * 4, radius * 2);
                core.localPosition = Vector3.back * radius * 3;
                core.localRotation = Quaternion.Euler(90, 0, 0);
            }
            var trail = art.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = Fx.Soft;
            trail.time = e == Element.Shadow ? .25f : .14f;
            trail.minVertexDistance = .06f;
            trail.widthMultiplier = radius * 1.5f;
            trail.widthCurve = AnimationCurve.Linear(0, 1, 1, 0);
            Color c = SpellPresentation.ColorOf(e);
            trail.startColor = new Color(c.r, c.g, c.b, .75f);
            trail.endColor = new Color(c.r, c.g, c.b, 0);
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            art.position = transform.position;
        }
        void LateUpdate()
        {
            if (!art) return;
            // Existing spell art remains in edit mode; the runtime core uses the actual hit radius.
            if (!hiddenOriginal)
            {
                foreach (var r in GetComponentsInChildren<MeshRenderer>()) r.enabled = false;
                var oldTrail = GetComponent<TrailRenderer>();
                if (oldTrail) oldTrail.enabled = false;
                hiddenOriginal = true;
            }
            art.position = transform.position;
            var projectile = GetComponent<MagicProjectile>();
            var bolt = GetComponent<SpellBolt>();
            Vector3 direction = projectile ? projectile.Direction : bolt ? bolt.Direction : transform.forward;
            if (direction.sqrMagnitude > .001f) art.rotation = Quaternion.LookRotation(direction);
            if(bolt && bolt.Spell==SpellId.IceDisc)core.localRotation=Quaternion.Euler(0,Time.time*700,0);
            for (int i = 0; i < satellites.Length; i++)
            {
                float phase = Time.time * (element == Element.Water ? 9 : 17) + i * Mathf.PI * 2 / 3;
                float tail=1.2f+i*.8f;
                if(element==Element.Fire)
                {
                    satellites[i].GetComponent<MeshFilter>().sharedMesh=LowPoly.Prism(5,.5f,0);
                    satellites[i].localRotation=Quaternion.Euler(-90,0,phase*10);
                    satellites[i].localScale=new Vector3(radius*(.9f-i*.15f),radius*(2.2f-i*.3f),radius*(.9f-i*.15f));
                    satellites[i].localPosition=new Vector3(Mathf.Cos(phase)*.26f,Mathf.Sin(phase)*.26f,-tail)*radius;
                }
                else if(element==Element.Ice || element==Element.Lightning || element==Element.Shadow)
                {
                    satellites[i].localScale=new Vector3(radius*.35f,radius*(1.3f-i*.2f),radius*.35f);
                    satellites[i].localRotation=Quaternion.Euler(90,0,phase*8);
                    satellites[i].localPosition=new Vector3(Mathf.Cos(phase)*.6f,Mathf.Sin(phase)*.6f,-tail)*radius;
                }
                else
                {
                    satellites[i].localPosition=new Vector3(Mathf.Cos(phase)*.7f,Mathf.Sin(phase)*.7f,-tail)*radius;
                    satellites[i].localScale=Vector3.one*radius*(.8f-i*.13f);
                }
            }
        }
        void OnDestroy() { if (art) ArenaWorld.Dispose(art.gameObject); }
    }
}
