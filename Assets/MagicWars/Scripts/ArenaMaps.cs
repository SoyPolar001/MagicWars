using System.Collections.Generic;
using UnityEngine;

namespace MagicWars
{
    /// <summary>Arenas disponibles. Las dos comparten el mismo contorno (23 × 19 m) para que cámara, alcances y límites no cambien.</summary>
    public enum ArenaMapId { Patio, Claustro }

    /// <summary>Alto: bloquea el paso y los disparos. Bajo: bloquea el paso, pero los disparos pasan por encima.</summary>
    public enum BlockKind { Tall, Low }

    /// <summary>Obstáculo del interior de la arena (sirve para construirla, dibujar la vista previa y saber dónde se puede colocar un hechizo).</summary>
    public struct MapBlock
    {
        public string Name;
        public Vector3 Center;
        /// <summary>Ancho (x) y fondo (z) en metros; en los redondos, el diámetro.</summary>
        public Vector2 Size;
        public bool Round;
        public BlockKind Kind;

        public bool Contains(Vector3 p, float margin = 0)
        {
            float dx = p.x - Center.x, dz = p.z - Center.z;
            if (Round) return dx * dx + dz * dz <= (Size.x * .5f + margin) * (Size.x * .5f + margin);
            return Mathf.Abs(dx) <= Size.x * .5f + margin && Mathf.Abs(dz) <= Size.y * .5f + margin;
        }
    }

    public sealed class ArenaMapDef
    {
        public ArenaMapId Id;
        public string Name, Short, Description;
        public readonly List<MapBlock> Blocks = new List<MapBlock>();
        /// <summary>Puntos de inicio: seis para el modo individual (en orden de reparto) y cinco por lado para los equipos.</summary>
        public Vector3[] Spawns;
        public Vector3[][] TeamSpawns;
        public Color Floor, FloorAlt, TallColor, LowColor;
    }

    /// <summary>
    /// Construcción de las arenas: <b>Patio de las Brasas</b> (la original) y <b>Claustro de las Fuentes</b>
    /// (fuente central baja, dos rutas laterales tras arcadas y coberturas separadas). La geometría de la arena actual cuelga de
    /// <see cref="Root"/> y se puede cambiar entre rondas de una copa sin tocar a los magos.
    /// </summary>
    public static class ArenaMaps
    {
        /// <summary>Cara interior de los muros que rodean la arena.</summary>
        public const float HalfX = 10.67f, HalfZ = 8.67f;
        public static ArenaMapId Current { get; private set; } = ArenaMapId.Patio;
        public static GameObject Root { get; private set; }
        public static readonly ArenaMapId[] All = { ArenaMapId.Patio, ArenaMapId.Claustro };
        static readonly ArenaMapDef patio = MakePatio(), claustro = MakeClaustro();
        static Material lightStone, paleTile, blueStone, blueCap, fountainWater, fountainRim;

        public static ArenaMapDef Get(ArenaMapId id) => id == ArenaMapId.Claustro ? claustro : patio;
        public static ArenaMapDef Def => Get(Current);
        public static string Name(ArenaMapId id) => Get(id).Name;
        public static ArenaMapId Next(ArenaMapId id) => id == ArenaMapId.Patio ? ArenaMapId.Claustro : ArenaMapId.Patio;

        public static void Reset() { Current = ArenaMapId.Patio; Root = null; }

        // ---------- Definiciones ----------

        static MapBlock Block(string name, float x, float z, float w, float d, BlockKind kind, bool round = false) =>
            new MapBlock { Name = name, Center = new Vector3(x, 0, z), Size = new Vector2(w, d), Kind = kind, Round = round };

        static ArenaMapDef MakePatio()
        {
            var m = new ArenaMapDef
            {
                Id = ArenaMapId.Patio,
                Name = "Patio de las Brasas",
                Short = "PATIO",
                Description = "Cuatro columnas en el centro y braseros en las esquinas",
                Floor = new Color(.27f, .32f, .40f), FloorAlt = new Color(.12f, .17f, .23f),
                TallColor = new Color(.62f, .66f, .72f), LowColor = new Color(.93f, .64f, .24f),
            };
            foreach (var p in new[] { new Vector2(-4, -1), new Vector2(4, -1), new Vector2(-4, 4), new Vector2(4, 4) })
            {
                m.Blocks.Add(Block("Base de columna", p.x, p.y, 1.8f, 1.8f, BlockKind.Low));
                m.Blocks.Add(Block("Columna", p.x, p.y, 1.3f, 1.3f, BlockKind.Tall, true));
            }
            foreach (var p in new[] { new Vector2(-9, -7), new Vector2(9, -7), new Vector2(-9, 7), new Vector2(9, 7) })
                m.Blocks.Add(Block("Brasero", p.x, p.y, .7f, .7f, BlockKind.Tall, true));
            m.Spawns = new[]
            {
                new Vector3(0, 0, -6.8f), new Vector3(0, 0, 7.1f), new Vector3(-8.2f, 0, -4.6f),
                new Vector3(8.2f, 0, 4.4f), new Vector3(8.2f, 0, -4.6f), new Vector3(-8.2f, 0, 4.4f),
            };
            m.TeamSpawns = new[]
            {
                new[] { new Vector3(0, 0, -6.8f), new Vector3(-8.2f, 0, -4.6f), new Vector3(8.2f, 0, -4.6f), new Vector3(-4.6f, 0, -7.4f), new Vector3(4.6f, 0, -7.4f) },
                new[] { new Vector3(0, 0, 7.1f), new Vector3(8.2f, 0, 4.4f), new Vector3(-8.2f, 0, 4.4f), new Vector3(4.6f, 0, 7.4f), new Vector3(-4.6f, 0, 7.4f) },
            };
            return m;
        }

        /// <summary>
        /// Claustro de las Fuentes. Medidas pensadas para las clases:
        /// · Hielo: los pasos entre la fuente y las arcadas miden 2,9 m y los accesos entre arcadas y pilares de puerta 3,2 m;
        ///   un muro (2,6 m) cierra uno, pero siempre queda otro camino (el otro lado de la fuente o la ruta lateral).
        /// · Agua: pilares aislados en las rutas laterales y delante de cada salida; desde un lado se puede empujar a quien se cubre.
        /// · Fuego: las rutas laterales y la fuente (baja) dejan líneas de tiro largas que se rompen moviéndose tras un pilar o una arcada.
        /// </summary>
        static ArenaMapDef MakeClaustro()
        {
            var m = new ArenaMapDef
            {
                Id = ArenaMapId.Claustro,
                Name = "Claustro de las Fuentes",
                Short = "CLAUSTRO",
                Description = "Fuente central baja, dos rutas laterales tras arcadas y pilares separados",
                Floor = new Color(.74f, .76f, .80f), FloorAlt = new Color(.56f, .65f, .80f),
                TallColor = new Color(.86f, .87f, .9f), LowColor = new Color(.3f, .48f, .76f),
            };
            m.Blocks.Add(Block("Fuente", 0, 0, 4.6f, 4.6f, BlockKind.Low, true));
            m.Blocks.Add(Block("Surtidor", 0, 0, .7f, .7f, BlockKind.Tall, true));
            foreach (float s in new[] { -1f, 1f })
            {
                m.Blocks.Add(Block("Arcada", 5.6f * s, 0, .8f, 4.8f, BlockKind.Tall));
                m.Blocks.Add(Block("Pilar de puerta", 5.6f * s, 6.1f, 1f, 1f, BlockKind.Tall));
                m.Blocks.Add(Block("Pilar de puerta", 5.6f * s, -6.1f, 1f, 1f, BlockKind.Tall));
                m.Blocks.Add(Block("Pilar de la ruta", 8.4f * s, 0, 1.1f, 1.1f, BlockKind.Tall));
                m.Blocks.Add(Block("Pilar central", 0, 5f * s, 1.1f, 1.1f, BlockKind.Tall, true));
                m.Blocks.Add(Block("Jardinera", 2.9f * s, 3.7f, 1.8f, .7f, BlockKind.Low));
                m.Blocks.Add(Block("Jardinera", 2.9f * s, -3.7f, 1.8f, .7f, BlockKind.Low));
            }
            m.Spawns = new[]
            {
                new Vector3(0, 0, -7.3f), new Vector3(0, 0, 7.3f), new Vector3(-8.4f, 0, -5.2f),
                new Vector3(8.4f, 0, 5.2f), new Vector3(8.4f, 0, -5.2f), new Vector3(-8.4f, 0, 5.2f),
            };
            m.TeamSpawns = new[]
            {
                new[] { new Vector3(0, 0, -7.3f), new Vector3(-8.4f, 0, -5.2f), new Vector3(8.4f, 0, -5.2f), new Vector3(-3.2f, 0, -7.4f), new Vector3(3.2f, 0, -7.4f) },
                new[] { new Vector3(0, 0, 7.3f), new Vector3(8.4f, 0, 5.2f), new Vector3(-8.4f, 0, 5.2f), new Vector3(3.2f, 0, 7.4f), new Vector3(-3.2f, 0, 7.4f) },
            };
            return m;
        }

        // ---------- Consultas ----------

        /// <summary>¿El punto cae fuera de la arena o sobre un obstáculo (bajo o alto)? Sirve para no colocar charcos en la fuente.</summary>
        public static bool GroundBlocked(Vector3 p, float margin = 0)
        {
            if (Mathf.Abs(p.x) > HalfX - margin || Mathf.Abs(p.z) > HalfZ - margin) return true;
            foreach (var b in Def.Blocks) if (b.Contains(p, margin)) return true;
            return false;
        }

        /// <summary>Nombre del obstáculo bajo un punto (o nulo).</summary>
        public static string BlockAt(Vector3 p)
        {
            foreach (var b in Def.Blocks) if (b.Contains(p)) return b.Name;
            return null;
        }

        // ---------- Construcción ----------

        /// <summary>
        /// Pone en juego la arena indicada. Por orden: la instancia guardada en la escena (editable sin Play; se reutiliza y nunca se
        /// destruye, solo se oculta si toca otra arena), el prefab de <c>Resources/Arenas</c> (se crea bajo <paramref name="parent"/> y se
        /// destruye con la partida) o, si no hubiera prefab, la construcción por código de siempre.
        /// </summary>
        public static GameObject Build(ArenaMapId id, Transform parent)
        {
            if (Root)
            {
                var old = Root.GetComponent<ArenaMapView>();
                Root.SetActive(false);
                if (!old || old.Spawned) ArenaWorld.Dispose(Root);
            }
            Current = id;
            ArenaMapView scene = null;
            foreach (var view in Object.FindObjectsByType<ArenaMapView>(FindObjectsInactive.Include))
            {
                if (!view || view.Spawned || !view.gameObject.scene.IsValid()) continue;
                if (view.Id == id && !scene) scene = view;
                else view.gameObject.SetActive(false);
            }
            if (scene)
            {
                scene.gameObject.SetActive(true);
                Root = scene.gameObject;
            }
            else
            {
                var prefab = Resources.Load<GameObject>("Arenas/" + ArenaMapView.PrefabName(id));
                if (prefab)
                {
                    Root = Object.Instantiate(prefab, parent, false);
                    Root.name = "Mapa · " + Get(id).Name;
                    var view = Root.GetComponent<ArenaMapView>();
                    if (!view) view = Root.AddComponent<ArenaMapView>();
                    view.Id = id;
                    view.Spawned = true;
                }
                else
                {
                    Root = new GameObject("Mapa · " + Get(id).Name);
                    Root.transform.SetParent(parent, false);
                    BuildGeometry(id, Root.transform);
                    var view = Root.AddComponent<ArenaMapView>();
                    view.Id = id;
                    view.Spawned = true;
                }
            }
            Physics.SyncTransforms();
            ArenaNav.Rebuild();
            return Root;
        }

        /// <summary>Geometría de una arena hecha por código (la usa el editor para crear los prefabs, y el juego si faltaran).</summary>
        public static void BuildGeometry(ArenaMapId id, Transform root)
        {
            if (id == ArenaMapId.Claustro) BuildClaustro(root); else BuildPatio(root);
        }

        static void BuildPatio(Transform root)
        {
            var S = (System.Func<string, PrimitiveType, Vector3, Vector3, Material, Transform, bool, GameObject>)ArenaWorld.Shape;
            S("Isla de piedra", PrimitiveType.Cube, new Vector3(0, -.48f, 0), new Vector3(23, .8f, 19), ArenaWorld.DarkStone, root, true);
            for (int x = -5; x <= 5; x++)
                for (int z = -4; z <= 4; z++)
                    S("Baldosa", PrimitiveType.Cube, new Vector3(x * 2, -.1f, z * 2), new Vector3(1.96f, .2f, 1.96f), ((x + z) & 1) == 0 ? ArenaWorld.Stone : ArenaWorld.DarkStone, root, true);
            OuterWalls(root, ArenaWorld.Stone, null);
            foreach (var p in new[] { new Vector3(-4, 0, -1), new Vector3(4, 0, -1), new Vector3(-4, 0, 4), new Vector3(4, 0, 4) })
            {
                S("Base de columna", PrimitiveType.Cube, p + Vector3.up * .17f, new Vector3(1.8f, .34f, 1.8f), ArenaWorld.Gold, root, true);
                S("Cobertura", PrimitiveType.Cylinder, p + Vector3.up * .85f, new Vector3(1.3f, .85f, 1.3f), ArenaWorld.Stone, root, true);
                S("Remate", PrimitiveType.Cube, p + Vector3.up * 1.7f, new Vector3(1.65f, .2f, 1.65f), ArenaWorld.Gold, root, true);
            }
            foreach (var p in new[] { new Vector3(-9, 0, -7), new Vector3(9, 0, -7), new Vector3(-9, 0, 7), new Vector3(9, 0, 7) })
            {
                S("Brasero", PrimitiveType.Cylinder, p + Vector3.up * .5f, new Vector3(.7f, .5f, .7f), ArenaWorld.Gold, root, true);
                var flame = S("Llama", PrimitiveType.Sphere, p + Vector3.up * 1.15f, new Vector3(.45f, .7f, .45f), ArenaWorld.Fire, root, false);
                flame.AddComponent<Flicker>();
            }
        }

        static void OuterWalls(Transform root, Material material, Material cap)
        {
            ArenaWorld.Shape("Muro norte", PrimitiveType.Cube, new Vector3(0, .45f, 9), new Vector3(23, .9f, .65f), material, root);
            ArenaWorld.Shape("Muro sur", PrimitiveType.Cube, new Vector3(0, .25f, -9), new Vector3(23, .5f, .65f), material, root);
            // El muro sur es más bajo solo para que la cámara deje ver la arena, pero es claro con remate azul como los otros tres:
            // bloquea los disparos igual que ellos. Una barrera invisible de su misma altura (0,9 m) frena y hace rebotar los proyectiles.
            var shotBarrier = ArenaWorld.Shape("Muro sur (barrera de disparos)", PrimitiveType.Cube, new Vector3(0, .45f, -9), new Vector3(23, .9f, .65f), material, root);
            shotBarrier.GetComponent<Renderer>().enabled = false;
            ArenaWorld.Shape("Muro oeste", PrimitiveType.Cube, new Vector3(-11, .45f, 0), new Vector3(.65f, .9f, 18), material, root);
            ArenaWorld.Shape("Muro este", PrimitiveType.Cube, new Vector3(11, .45f, 0), new Vector3(.65f, .9f, 18), material, root);
            if (!cap) return;
            ArenaWorld.Shape("Remate azul", PrimitiveType.Cube, new Vector3(0, .92f, 9), new Vector3(23, .06f, .7f), cap, root, false);
            ArenaWorld.Shape("Remate azul", PrimitiveType.Cube, new Vector3(-11, .92f, 0), new Vector3(.7f, .06f, 18), cap, root, false);
            ArenaWorld.Shape("Remate azul", PrimitiveType.Cube, new Vector3(11, .92f, 0), new Vector3(.7f, .06f, 18), cap, root, false);
            ArenaWorld.Shape("Remate azul", PrimitiveType.Cube, new Vector3(0, .52f, -9), new Vector3(23, .06f, .7f), cap, root, false);
        }

        static Material Tinted(ref Material cache, string name, Material source, Color color, bool glow)
        {
            if (cache) return cache;
            cache = new Material(source ? source : ArenaWorld.Stone) { name = name };
            cache.color = color;
            if (glow) cache.SetColor("_EmissionColor", color * 1.1f);
            return cache;
        }

        static void BuildClaustro(Transform root)
        {
            var light = Tinted(ref lightStone, "Piedra clara", ArenaWorld.Stone, new Color(.80f, .81f, .84f), false);
            var tile = Tinted(ref paleTile, "Losa azulada", ArenaWorld.Stone, new Color(.55f, .64f, .79f), false);
            var blue = Tinted(ref blueStone, "Piedra azul", ArenaWorld.Stone, new Color(.27f, .44f, .74f), false);
            var cap = Tinted(ref blueCap, "Remate azul", ArenaWorld.Fire, new Color(.25f, .45f, .9f), true);
            var water = Tinted(ref fountainWater, "Agua de la fuente", ArenaWorld.Fire, new Color(.06f, .38f, .42f), true);
            var rim = Tinted(ref fountainRim, "Borde de la fuente", ArenaWorld.Stone, new Color(.62f, .7f, .82f), false);
            ArenaWorld.Shape("Isla del claustro", PrimitiveType.Cube, new Vector3(0, -.48f, 0), new Vector3(23, .8f, 19), blue, root);
            for (int x = -5; x <= 5; x++)
                for (int z = -4; z <= 4; z++)
                    ArenaWorld.Shape("Losa", PrimitiveType.Cube, new Vector3(x * 2, -.1f, z * 2), new Vector3(1.96f, .2f, 1.96f), ((x + z) & 1) == 0 ? light : tile, root);
            OuterWalls(root, light, cap);
            foreach (var b in claustro.Blocks)
            {
                Vector3 p = b.Center;
                switch (b.Name)
                {
                    case "Fuente":
                        // Pila baja (no tapa los disparos) con agua oscura y quieta, distinta de los charcos jugables.
                        ArenaWorld.Shape("Pila de la fuente", PrimitiveType.Cylinder, p + Vector3.up * .25f, new Vector3(b.Size.x, .25f, b.Size.x), rim, root);
                        var surface = ArenaWorld.Shape("Agua de la fuente", PrimitiveType.Cylinder, p + Vector3.up * .47f, new Vector3(b.Size.x - .45f, .03f, b.Size.x - .45f), water, root, false);
                        surface.AddComponent<FountainWater>().Radius = (b.Size.x - .45f) * .5f;
                        break;
                    case "Surtidor":
                        ArenaWorld.Shape("Surtidor", PrimitiveType.Cylinder, p + Vector3.up * .75f, new Vector3(b.Size.x, .75f, b.Size.x), light, root);
                        ArenaWorld.Shape("Copa del surtidor", PrimitiveType.Cylinder, p + Vector3.up * 1.5f, new Vector3(1.1f, .06f, 1.1f), cap, root, false);
                        break;
                    case "Jardinera":
                        ArenaWorld.Shape("Jardinera", PrimitiveType.Cube, p + Vector3.up * .25f, new Vector3(b.Size.x, .5f, b.Size.y), blue, root);
                        ArenaWorld.Shape("Setos", PrimitiveType.Cube, p + Vector3.up * .53f, new Vector3(b.Size.x - .2f, .08f, b.Size.y - .2f), Tinted(ref hedge, "Setos", ArenaWorld.Stone, new Color(.3f, .55f, .45f), false), root, false);
                        break;
                    default:
                        // Coberturas altas: piedra clara con remate azul (bloquean paso y disparos).
                        var shape = b.Round ? PrimitiveType.Cylinder : PrimitiveType.Cube;
                        ArenaWorld.Shape(b.Name, shape, p + Vector3.up * .8f, b.Round ? new Vector3(b.Size.x, .8f, b.Size.x) : new Vector3(b.Size.x, 1.6f, b.Size.y), light, root);
                        ArenaWorld.Shape("Remate de " + b.Name.ToLowerInvariant(), shape, p + Vector3.up * 1.63f, b.Round ? new Vector3(b.Size.x + .1f, .04f, b.Size.x + .1f) : new Vector3(b.Size.x + .1f, .08f, b.Size.y + .1f), cap, root, false);
                        break;
                }
            }
        }
        static Material hedge;
    }

}
