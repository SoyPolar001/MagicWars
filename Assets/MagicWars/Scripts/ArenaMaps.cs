using System.Collections.Generic;
using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Arenas disponibles. El Patio y el Claustro miden 23 × 19 m y la cámara los ve enteros; la Aldea y el Mercado, unos 35 × 29 m
    /// (casi el doble de superficie), y la cámara sigue a las personas con el mismo encuadre que en una arena pequeña.
    /// </summary>
    public enum ArenaMapId { Patio, Claustro, Aldea, Mercado }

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
        /// <summary>Cara interior de los muros (mitad del ancho y del fondo jugables).</summary>
        public float HalfX = ArenaMaps.ClassicHalfX, HalfZ = ArenaMaps.ClassicHalfZ;
        /// <summary>Mapa grande: no cabe entero en pantalla y la cámara sigue a las personas.</summary>
        public bool Big => HalfX > 12;
    }

    /// <summary>
    /// Construcción de las arenas: <b>Patio de las Brasas</b> (la original) y <b>Claustro de las Fuentes</b>
    /// (fuente central baja, dos rutas laterales tras arcadas y coberturas separadas). La geometría de la arena actual cuelga de
    /// <see cref="Root"/> y se puede cambiar entre rondas de una copa sin tocar a los magos.
    /// </summary>
    public static class ArenaMaps
    {
        /// <summary>Cara interior de los muros del Patio y del Claustro.</summary>
        public const float ClassicHalfX = 10.67f, ClassicHalfZ = 8.67f;
        /// <summary>Cara interior de los muros de la arena actual.</summary>
        public static float HalfX => Def.HalfX;
        public static float HalfZ => Def.HalfZ;
        public static ArenaMapId Current { get; private set; } = ArenaMapId.Patio;
        public static GameObject Root { get; private set; }
        /// <summary>Las cuatro arenas, en el orden en que se eligen y se alternan.</summary>
        public static readonly ArenaMapId[] Every = { ArenaMapId.Patio, ArenaMapId.Claustro, ArenaMapId.Aldea, ArenaMapId.Mercado };
        static readonly ArenaMapId[] Classic = { ArenaMapId.Patio, ArenaMapId.Claustro };
        /// <summary>Arenas que se pueden elegir. Las pruebas de los modos antiguos (<see cref="ArenaSession.Legacy"/>) solo ven las dos originales.</summary>
        public static ArenaMapId[] All => ArenaSession.Legacy ? Classic : Every;
        static readonly ArenaMapDef patio = MakePatio(), claustro = MakeClaustro(), aldea = MakeAldea(), mercado = MakeMercado();
        static Material lightStone, paleTile, blueStone, blueCap, fountainWater, fountainRim;

        public static ArenaMapDef Get(ArenaMapId id) => id == ArenaMapId.Claustro ? claustro : id == ArenaMapId.Aldea ? aldea : id == ArenaMapId.Mercado ? mercado : patio;
        public static ArenaMapDef Def => Get(Current);
        public static string Name(ArenaMapId id) => Get(id).Name;
        public static ArenaMapId Next(ArenaMapId id) => Step(id, 1);
        public static ArenaMapId Previous(ArenaMapId id) => Step(id, -1);

        static ArenaMapId Step(ArenaMapId id, int direction)
        {
            var all = All;
            int i = System.Array.IndexOf(all, id);
            return i < 0 ? all[0] : all[(i + direction + all.Length) % all.Length];
        }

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

        // ---------- Mapas grandes (unos 34 × 28 m): la cámara sigue a las personas ----------

        const float TownHalfX = 16.67f, TownHalfZ = 13.67f;

        /// <summary>
        /// Aldea de la Encrucijada. Cuatro casas (y un granero) dejan una plaza con un pozo en el centro y cuatro calles; cajas,
        /// barriles, vallas y carros son coberturas bajas (paran el paso, no los disparos) y las farolas y los árboles, coberturas
        /// altas finas. Los equipos empiezan en el sur y en el norte.
        /// </summary>
        static ArenaMapDef MakeAldea()
        {
            var m = new ArenaMapDef
            {
                Id = ArenaMapId.Aldea,
                Name = "Aldea de la Encrucijada",
                Short = "ALDEA",
                Description = "Mapa grande: casas alrededor de una plaza con pozo, calles con cajas, barriles y vallas",
                HalfX = TownHalfX, HalfZ = TownHalfZ,
                Floor = new Color(.6f, .56f, .48f), FloorAlt = new Color(.5f, .47f, .41f),
                TallColor = new Color(.88f, .82f, .7f), LowColor = new Color(.7f, .5f, .3f),
            };
            m.Blocks.Add(Block("Casa del herrero", -10, 8, 6.5f, 4.5f, BlockKind.Tall));
            m.Blocks.Add(Block("Granero", 10, 8.5f, 7, 5, BlockKind.Tall));
            m.Blocks.Add(Block("Casa del panadero", -10.5f, -8, 6, 4.5f, BlockKind.Tall));
            m.Blocks.Add(Block("Casa del alfarero", 10, -8.5f, 6.5f, 4, BlockKind.Tall));
            m.Blocks.Add(Block("Cobertizo", -1.5f, 9.8f, 2.6f, 2, BlockKind.Tall));
            m.Blocks.Add(Block("Pozo", 0, 0, 2.2f, 2.2f, BlockKind.Low, true));
            foreach (var p in new[] { new Vector2(-3, -3), new Vector2(3, 3) }) m.Blocks.Add(Block("Farola", p.x, p.y, .35f, .35f, BlockKind.Tall, true));
            foreach (var p in new[] { new Vector2(-15, 12.2f), new Vector2(15, 12.2f), new Vector2(-15.2f, -12.2f), new Vector2(15.2f, -12.2f) })
                m.Blocks.Add(Block("Árbol", p.x, p.y, .7f, .7f, BlockKind.Tall, true));
            foreach (var p in new[] { new Vector2(-4.2f, 3), new Vector2(-3.3f, 3), new Vector2(4.4f, -3.2f), new Vector2(6.2f, 3.4f), new Vector2(-6.4f, -3.2f), new Vector2(13.6f, 1.6f), new Vector2(-13.6f, -1.8f) })
                m.Blocks.Add(Block("Caja", p.x, p.y, .9f, .9f, BlockKind.Low));
            foreach (var p in new[] { new Vector2(3.4f, 3.4f), new Vector2(4.2f, 3.9f), new Vector2(-3.6f, -3.7f), new Vector2(-11.8f, 1.8f), new Vector2(12, -1.8f), new Vector2(-.8f, -7.8f), new Vector2(1.2f, 7.4f) })
                m.Blocks.Add(Block("Barril", p.x, p.y, .8f, .8f, BlockKind.Low, true));
            m.Blocks.Add(Block("Valla", -10.5f, 3.6f, 5, .3f, BlockKind.Low));
            m.Blocks.Add(Block("Valla", 10.5f, -3.6f, 5, .3f, BlockKind.Low));
            m.Blocks.Add(Block("Valla", -5.2f, -8, .3f, 3.5f, BlockKind.Low));
            m.Blocks.Add(Block("Valla", 5.2f, 8.2f, .3f, 3.5f, BlockKind.Low));
            m.Blocks.Add(Block("Carro", 8.5f, 1, 2.2f, 1.2f, BlockKind.Low));
            m.Blocks.Add(Block("Carro", -8.5f, -1, 2.2f, 1.2f, BlockKind.Low));
            m.Spawns = new[]
            {
                new Vector3(0, 0, -12.2f), new Vector3(.8f, 0, 12.2f), new Vector3(-15, 0, -4.5f),
                new Vector3(15, 0, 4.5f), new Vector3(15, 0, -4.5f), new Vector3(-15, 0, 4.5f),
            };
            m.TeamSpawns = new[]
            {
                new[] { new Vector3(0, 0, -12.3f), new Vector3(-2.5f, 0, -12.3f), new Vector3(2.5f, 0, -12.3f), new Vector3(-5, 0, -12.3f), new Vector3(5, 0, -12.3f) },
                new[] { new Vector3(.8f, 0, 12.3f), new Vector3(3.3f, 0, 12.3f), new Vector3(-1.7f, 0, 12.4f), new Vector3(5.8f, 0, 12.3f), new Vector3(-4.6f, 0, 12.3f) },
            };
            return m;
        }

        /// <summary>
        /// Barrio del Mercado. Una calle ancha de este a oeste con puestos (bajos) y una torre del reloj, entre dos hileras de casas y
        /// talleres con callejones de 2,5 m que llevan a los pasillos junto a los muros del norte y del sur. Los equipos empiezan en el
        /// oeste y en el este.
        /// </summary>
        static ArenaMapDef MakeMercado()
        {
            var m = new ArenaMapDef
            {
                Id = ArenaMapId.Mercado,
                Name = "Barrio del Mercado",
                Short = "MERCADO",
                Description = "Mapa grande: calle de mercado con puestos y torre, casas a los lados y callejones",
                HalfX = TownHalfX, HalfZ = TownHalfZ,
                Floor = new Color(.68f, .68f, .7f), FloorAlt = new Color(.56f, .58f, .62f),
                TallColor = new Color(.8f, .82f, .86f), LowColor = new Color(.78f, .36f, .26f),
            };
            // Hilera norte (z de 6,5 a 11) y hilera sur (z de -11 a -6,5), con callejones de 2,5 m.
            foreach (var (x0, x1, name) in new[] { (-16.67f, -10.5f, "Casa"), (-8f, -1.5f, "Taller"), (1f, 7f, "Casa"), (9.5f, 16.67f, "Almacén") })
                m.Blocks.Add(Block(name, (x0 + x1) * .5f, 8.75f, x1 - x0, 4.5f, BlockKind.Tall));
            foreach (var (x0, x1, name) in new[] { (-16.67f, -12f, "Casa"), (-9.5f, -3.5f, "Casa"), (-1f, 5f, "Taller"), (7.5f, 12.5f, "Casa") })
                m.Blocks.Add(Block(name, (x0 + x1) * .5f, -8.75f, x1 - x0, 4.5f, BlockKind.Tall));
            m.Blocks.Add(Block("Torre del reloj", 3.5f, 0, 2, 2, BlockKind.Tall, true));
            foreach (var p in new[] { new Vector2(-12, 3.6f), new Vector2(-5, 3.6f), new Vector2(2, 3.6f), new Vector2(9, 3.6f), new Vector2(-8.5f, -3.6f), new Vector2(-1.5f, -3.6f), new Vector2(5.5f, -3.6f), new Vector2(12.5f, -3.6f) })
                m.Blocks.Add(Block("Puesto", p.x, p.y, 2.4f, 1.2f, BlockKind.Low));
            foreach (var p in new[] { new Vector2(-13.5f, -2), new Vector2(7, 1.6f), new Vector2(-6.8f, 1.5f), new Vector2(13.2f, 1.6f) })
                m.Blocks.Add(Block("Caja", p.x, p.y, .9f, .9f, BlockKind.Low));
            foreach (var p in new[] { new Vector2(-11.2f, -4.8f), new Vector2(10.6f, 4.9f), new Vector2(-2.8f, 5.3f), new Vector2(.4f, -5.3f), new Vector2(-3.6f, 0) })
                m.Blocks.Add(Block("Barril", p.x, p.y, .8f, .8f, BlockKind.Low, true));
            foreach (var p in new[] { new Vector2(-15.5f, 5.6f), new Vector2(15.5f, -5.6f) }) m.Blocks.Add(Block("Farola", p.x, p.y, .35f, .35f, BlockKind.Tall, true));
            m.Spawns = new[]
            {
                new Vector3(-15.3f, 0, 0), new Vector3(15.3f, 0, 0), new Vector3(-.25f, 0, 12.4f),
                new Vector3(-2.25f, 0, -12.4f), new Vector3(14.5f, 0, -9.5f), new Vector3(-15.2f, 0, 12.4f),
            };
            m.TeamSpawns = new[]
            {
                new[] { new Vector3(-15.3f, 0, 0), new Vector3(-15.3f, 0, 2.2f), new Vector3(-15.3f, 0, -2.2f), new Vector3(-13.8f, 0, 4.9f), new Vector3(-13.8f, 0, -4.9f) },
                new[] { new Vector3(15.3f, 0, 0), new Vector3(15.3f, 0, -2.2f), new Vector3(15.3f, 0, 2.2f), new Vector3(13.8f, 0, -4.9f), new Vector3(13.8f, 0, 4.9f) },
            };
            return m;
        }

        /// <summary>
        /// Un cilindro bajo con la colisión de su forma: la cápsula que trae Unity se volvería una esfera más alta que el barril o el pozo
        /// y pararía los disparos que deben pasar por encima.
        /// </summary>
        static void ExactCylinder(GameObject o)
        {
            var capsule = o.GetComponent<CapsuleCollider>();
            if (capsule) { capsule.enabled = false; ArenaWorld.Dispose(capsule); }
            var mesh = o.AddComponent<MeshCollider>();
            mesh.sharedMesh = o.GetComponent<MeshFilter>().sharedMesh;
            mesh.convex = true;
        }

        static readonly Dictionary<string, Material> paints = new Dictionary<string, Material>();

        /// <summary>Material mate de un color para los pueblos (se reutiliza; el editor lo copia a la carpeta de materiales de cada arena).</summary>
        static Material Paint(string name, Color color)
        {
            if (paints.TryGetValue(name, out var m) && m) return m;
            m = new Material(ArenaWorld.Stone) { name = name, color = color };
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", .05f);
            m.DisableKeyword("_EMISSION");
            return paints[name] = m;
        }

        /// <summary>Construye un pueblo a partir de sus bloques: cada nombre tiene su forma; las colisiones miden lo que dice el bloque.</summary>
        static void BuildTown(ArenaMapDef def, Transform root)
        {
            bool market = def.Id == ArenaMapId.Mercado;
            var S = (System.Func<string, PrimitiveType, Vector3, Vector3, Material, Transform, bool, GameObject>)ArenaWorld.Shape;
            Material floorA = Paint(market ? "Adoquín claro" : "Tierra clara", def.Floor), floorB = Paint(market ? "Adoquín oscuro" : "Tierra oscura", def.FloorAlt);
            Material wall = Paint("Muro del pueblo", new Color(.58f, .58f, .6f)), wallCap = Paint("Remate del muro", new Color(.42f, .43f, .47f));
            Material plaster = Paint(market ? "Revoque gris" : "Revoque crema", market ? new Color(.8f, .81f, .84f) : new Color(.88f, .82f, .7f));
            Material roof = Paint(market ? "Tejado de pizarra" : "Tejado de teja", market ? new Color(.3f, .4f, .6f) : new Color(.68f, .32f, .2f));
            Material wood = Paint("Madera", new Color(.52f, .35f, .22f)), woodDark = Paint("Madera oscura", new Color(.34f, .23f, .15f));
            Material dark = Paint("Hueco oscuro", new Color(.13f, .12f, .13f)), stone = Paint("Piedra del pozo", new Color(.62f, .62f, .64f));
            Material metal = Paint("Hierro", new Color(.28f, .28f, .3f)), water = Paint("Agua del pozo", new Color(.14f, .34f, .42f));
            Material leaves = Paint("Hojas", new Color(.33f, .55f, .3f)), lamp = Paint("Farol", new Color(.98f, .86f, .55f));
            Material awningA = Paint("Toldo rojo", new Color(.76f, .28f, .22f)), awningB = Paint("Toldo claro", new Color(.93f, .88f, .78f));
            float hx = def.HalfX, hz = def.HalfZ;
            S("Isla del pueblo", PrimitiveType.Cube, new Vector3(0, -.48f, 0), new Vector3(2 * (hx + .83f), .8f, 2 * (hz + .83f)), wall, root, true);
            int cx = Mathf.CeilToInt(hx), cz = Mathf.CeilToInt(hz);
            for (int i = 0; i < cx; i++)
                for (int j = 0; j < cz; j++)
                    S(market ? "Adoquín" : "Losa de tierra", PrimitiveType.Cube, new Vector3(-(cx - 1) + 2 * i, -.1f, -(cz - 1) + 2 * j), new Vector3(1.96f, .2f, 1.96f), ((i + j) & 1) == 0 ? floorA : floorB, root, true);
            OuterWalls(root, wall, wallCap, hx, hz);
            int stall = 0;
            foreach (var b in def.Blocks)
            {
                Vector3 p = b.Center;
                string kind = b.Name.StartsWith("Torre") ? "Torre" : b.Name.StartsWith("Casa") || b.Name == "Granero" || b.Name == "Taller" || b.Name == "Almacén" || b.Name == "Cobertizo" ? "Casa" : b.Name;
                switch (kind)
                {
                    case "Casa":
                    {
                        // Paredes (1,8 m, con colisión) y un tejado a dos aguas sin colisión, con el caballete a lo largo del lado mayor.
                        S(b.Name, PrimitiveType.Cube, p + Vector3.up * .9f, new Vector3(b.Size.x, 1.8f, b.Size.y), plaster, root, true);
                        bool alongX = b.Size.x >= b.Size.y;
                        float span = (alongX ? b.Size.y : b.Size.x) + .3f, length = (alongX ? b.Size.x : b.Size.y) + .3f;
                        var gable = new GameObject("Tejado de " + b.Name.ToLowerInvariant()).transform;
                        gable.SetParent(root, false);
                        gable.localPosition = p + Vector3.up * 1.8f;
                        gable.localScale = new Vector3(1, Mathf.Tan(24 * Mathf.Deg2Rad), 1);
                        var slab = S("Tejado", PrimitiveType.Cube, Vector3.zero, alongX ? new Vector3(length, span / Mathf.Sqrt(2), span / Mathf.Sqrt(2)) : new Vector3(span / Mathf.Sqrt(2), span / Mathf.Sqrt(2), length), roof, gable, false);
                        slab.transform.localPosition = Vector3.zero;
                        slab.transform.localRotation = alongX ? Quaternion.Euler(45, 0, 0) : Quaternion.Euler(0, 0, 45);
                        // Puerta y ventanas en la fachada sur (la que ve la cámara) y una chimenea.
                        float front = p.z - b.Size.y * .5f - .03f;
                        S("Puerta", PrimitiveType.Cube, new Vector3(p.x - b.Size.x * .18f, .65f, front), new Vector3(.8f, 1.3f, .06f), woodDark, root, false);
                        S("Ventana", PrimitiveType.Cube, new Vector3(p.x + b.Size.x * .22f, 1.1f, front), new Vector3(.7f, .55f, .06f), dark, root, false);
                        if (b.Size.x > 4) S("Ventana", PrimitiveType.Cube, new Vector3(p.x - b.Size.x * .4f + .4f, 1.1f, front), new Vector3(.55f, .5f, .06f), dark, root, false);
                        if (b.Size.x * b.Size.y > 10) S("Chimenea", PrimitiveType.Cube, new Vector3(p.x + b.Size.x * .3f, 2.55f, p.z + b.Size.y * .15f), new Vector3(.45f, .9f, .45f), wallCap, root, false);
                        break;
                    }
                    case "Torre":
                        S(b.Name, PrimitiveType.Cylinder, p + Vector3.up * 1.2f, new Vector3(b.Size.x, 1.2f, b.Size.x), plaster, root, true);
                        S("Alero de la torre", PrimitiveType.Cylinder, p + Vector3.up * 2.45f, new Vector3(b.Size.x + .35f, .06f, b.Size.x + .35f), roof, root, false);
                        S("Tejado de la torre", PrimitiveType.Cylinder, p + Vector3.up * 2.7f, new Vector3(b.Size.x * .72f, .2f, b.Size.x * .72f), roof, root, false);
                        S("Remate de la torre", PrimitiveType.Cylinder, p + Vector3.up * 3.05f, new Vector3(b.Size.x * .36f, .18f, b.Size.x * .36f), roof, root, false);
                        S("Reloj", PrimitiveType.Cylinder, new Vector3(p.x, 1.85f, p.z - b.Size.x * .5f), new Vector3(.7f, .02f, .7f), awningB, root, false).transform.localRotation = Quaternion.Euler(90, 0, 0);
                        break;
                    case "Pozo":
                        ExactCylinder(S("Pozo", PrimitiveType.Cylinder, p + Vector3.up * .25f, new Vector3(b.Size.x, .25f, b.Size.x), stone, root, true));
                        S("Agua del pozo", PrimitiveType.Cylinder, p + Vector3.up * .51f, new Vector3(b.Size.x - .5f, .01f, b.Size.x - .5f), water, root, false);
                        foreach (float s in new[] { -1f, 1f }) S("Poste del pozo", PrimitiveType.Cube, p + new Vector3(s * (b.Size.x * .5f - .12f), .8f, 0), new Vector3(.14f, .6f, .14f), wood, root, false);
                        S("Travesaño del pozo", PrimitiveType.Cube, p + Vector3.up * 1.12f, new Vector3(b.Size.x, .1f, .1f), wood, root, false);
                        break;
                    case "Caja":
                        S("Caja", PrimitiveType.Cube, p + Vector3.up * .275f, new Vector3(b.Size.x, .55f, b.Size.y), wood, root, true);
                        S("Tapa de la caja", PrimitiveType.Cube, p + Vector3.up * .56f, new Vector3(b.Size.x * .8f, .03f, b.Size.y * .8f), woodDark, root, false);
                        break;
                    case "Barril":
                        ExactCylinder(S("Barril", PrimitiveType.Cylinder, p + Vector3.up * .275f, new Vector3(b.Size.x, .275f, b.Size.x), wood, root, true));
                        S("Aro del barril", PrimitiveType.Cylinder, p + Vector3.up * .4f, new Vector3(b.Size.x + .03f, .03f, b.Size.x + .03f), metal, root, false);
                        S("Aro del barril", PrimitiveType.Cylinder, p + Vector3.up * .15f, new Vector3(b.Size.x + .03f, .03f, b.Size.x + .03f), metal, root, false);
                        break;
                    case "Valla":
                    {
                        // Colisión de 0,5 m (pasan los disparos) y, a la vista, postes y dos travesaños.
                        var block = S("Valla", PrimitiveType.Cube, p + Vector3.up * .25f, new Vector3(b.Size.x, .5f, b.Size.y), wood, root, true);
                        block.GetComponent<Renderer>().enabled = false;
                        bool alongX = b.Size.x >= b.Size.y;
                        float len = alongX ? b.Size.x : b.Size.y;
                        int posts = Mathf.Max(2, Mathf.RoundToInt(len / 1.2f) + 1);
                        for (int i = 0; i < posts; i++)
                        {
                            float t = -len * .5f + .06f + (len - .12f) * i / (posts - 1);
                            S("Poste de la valla", PrimitiveType.Cube, p + (alongX ? new Vector3(t, .32f, 0) : new Vector3(0, .32f, t)), new Vector3(.12f, .64f, .12f), woodDark, root, false);
                        }
                        foreach (float y in new[] { .22f, .48f })
                            S("Travesaño de la valla", PrimitiveType.Cube, p + Vector3.up * y, alongX ? new Vector3(len, .08f, .06f) : new Vector3(.06f, .08f, len), wood, root, false);
                        break;
                    }
                    case "Carro":
                        S("Carro", PrimitiveType.Cube, p + Vector3.up * .32f, new Vector3(b.Size.x, .36f, b.Size.y), wood, root, true);
                        foreach (float s in new[] { -1f, 1f })
                            S("Rueda", PrimitiveType.Cylinder, p + new Vector3(0, .3f, s * (b.Size.y * .5f + .04f)), new Vector3(.6f, .04f, .6f), woodDark, root, false).transform.localRotation = Quaternion.Euler(90, 0, 0);
                        S("Lanza del carro", PrimitiveType.Cube, p + new Vector3(b.Size.x * .5f + .5f, .3f, 0), new Vector3(1, .08f, .08f), woodDark, root, false);
                        break;
                    case "Puesto":
                    {
                        // Mostrador bajo (con colisión) y un toldo de rayas sobre cuatro postes, por encima de los disparos.
                        S("Puesto", PrimitiveType.Cube, p + Vector3.up * .26f, new Vector3(b.Size.x, .52f, b.Size.y), wood, root, true);
                        foreach (float sx in new[] { -1f, 1f })
                            foreach (float sz in new[] { -1f, 1f })
                                S("Poste del puesto", PrimitiveType.Cube, p + new Vector3(sx * (b.Size.x * .5f - .06f), 1.05f, sz * (b.Size.y * .5f - .06f)), new Vector3(.08f, 1.1f, .08f), woodDark, root, false);
                        var awning = stall++ % 2 == 0 ? awningA : awningB;
                        S("Toldo", PrimitiveType.Cube, p + Vector3.up * 1.65f, new Vector3(b.Size.x + .3f, .06f, b.Size.y + .4f), awning, root, false);
                        S("Franja del toldo", PrimitiveType.Cube, p + new Vector3(0, 1.66f, 0), new Vector3((b.Size.x + .3f) / 3, .07f, b.Size.y + .42f), awning == awningA ? awningB : awningA, root, false);
                        S("Género", PrimitiveType.Cube, p + Vector3.up * .58f, new Vector3(b.Size.x * .7f, .1f, b.Size.y * .5f), Paint("Género", new Color(.86f, .62f, .3f)), root, false);
                        break;
                    }
                    case "Farola":
                        S("Farola", PrimitiveType.Cylinder, p + Vector3.up * 1.1f, new Vector3(b.Size.x, 1.1f, b.Size.x), metal, root, true);
                        S("Farol", PrimitiveType.Cube, p + Vector3.up * 2.35f, new Vector3(.4f, .4f, .4f), lamp, root, false);
                        S("Tapa del farol", PrimitiveType.Cube, p + Vector3.up * 2.6f, new Vector3(.5f, .08f, .5f), metal, root, false);
                        break;
                    case "Árbol":
                        S("Tronco", PrimitiveType.Cylinder, p + Vector3.up * .7f, new Vector3(b.Size.x, .7f, b.Size.x), woodDark, root, true);
                        S("Copa del árbol", PrimitiveType.Sphere, p + Vector3.up * 2f, new Vector3(2.2f, 1.7f, 2.2f), leaves, root, false);
                        break;
                    default:
                        S(b.Name, b.Round ? PrimitiveType.Cylinder : PrimitiveType.Cube, p + Vector3.up * (b.Kind == BlockKind.Tall ? .9f : .25f),
                            b.Kind == BlockKind.Tall ? new Vector3(b.Size.x, b.Round ? .9f : 1.8f, b.Round ? b.Size.x : b.Size.y) : new Vector3(b.Size.x, b.Round ? .25f : .5f, b.Round ? b.Size.x : b.Size.y), plaster, root, true);
                        break;
                }
            }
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
            ArenaArt.Apply(Root.transform,id);
            if(Application.isPlaying && !Root.GetComponent<CoverVisibility>())Root.AddComponent<CoverVisibility>();
            Physics.SyncTransforms();
            ArenaNav.Rebuild();
            return Root;
        }

        /// <summary>Geometría de una arena hecha por código (la usa el editor para crear los prefabs, y el juego si faltaran).</summary>
        public static void BuildGeometry(ArenaMapId id, Transform root)
        {
            if (id == ArenaMapId.Claustro) BuildClaustro(root);
            else if (id == ArenaMapId.Aldea || id == ArenaMapId.Mercado) BuildTown(Get(id), root);
            else BuildPatio(root);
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

        static void OuterWalls(Transform root, Material material, Material cap, float hx = ClassicHalfX, float hz = ClassicHalfZ)
        {
            // En el Patio y el Claustro: muros a 11 y 9 m del centro, de 23 y 18 m de largo.
            float x = hx + .33f, z = hz + .33f, across = 2 * (hx + .83f), along = 2 * z;
            ArenaWorld.Shape("Muro norte", PrimitiveType.Cube, new Vector3(0, .45f, z), new Vector3(across, .9f, .65f), material, root);
            ArenaWorld.Shape("Muro sur", PrimitiveType.Cube, new Vector3(0, .25f, -z), new Vector3(across, .5f, .65f), material, root);
            // El muro sur es más bajo solo para que la cámara deje ver la arena, pero es claro con remate azul como los otros tres:
            // bloquea los disparos igual que ellos. Una barrera invisible de su misma altura (0,9 m) frena y hace rebotar los proyectiles.
            var shotBarrier = ArenaWorld.Shape("Muro sur (barrera de disparos)", PrimitiveType.Cube, new Vector3(0, .45f, -z), new Vector3(across, .9f, .65f), material, root);
            shotBarrier.GetComponent<Renderer>().enabled = false;
            ArenaWorld.Shape("Muro oeste", PrimitiveType.Cube, new Vector3(-x, .45f, 0), new Vector3(.65f, .9f, along), material, root);
            ArenaWorld.Shape("Muro este", PrimitiveType.Cube, new Vector3(x, .45f, 0), new Vector3(.65f, .9f, along), material, root);
            if (!cap) return;
            ArenaWorld.Shape("Remate azul", PrimitiveType.Cube, new Vector3(0, .92f, z), new Vector3(across, .06f, .7f), cap, root, false);
            ArenaWorld.Shape("Remate azul", PrimitiveType.Cube, new Vector3(-x, .92f, 0), new Vector3(.7f, .06f, along), cap, root, false);
            ArenaWorld.Shape("Remate azul", PrimitiveType.Cube, new Vector3(x, .92f, 0), new Vector3(.7f, .06f, along), cap, root, false);
            ArenaWorld.Shape("Remate azul", PrimitiveType.Cube, new Vector3(0, .52f, -z), new Vector3(across, .06f, .7f), cap, root, false);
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
