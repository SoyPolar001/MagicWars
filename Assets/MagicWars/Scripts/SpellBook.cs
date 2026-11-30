using System;
using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Hechizos: cinco por clase. Los dieciséis sustituidos en la etapa de ataque siguen en la lista (por compatibilidad con el código y
    /// las pruebas antiguas), pero ya no forman parte de ninguna clase: su sucesor ocupa su hueco.
    /// </summary>
    public enum SpellId
    {
        Fireball, EmberSeal, EmberFan,
        IceShard, IceWall, FrostArmor,
        WaterPulse, Puddle, Undertow,
        AirBlade, GaleStep, Whirlwind,
        Spark, ChainLightning, StormBeacon,
        EmberTrail, FlameNova,
        FrostMirror, FrostPrison,
        GuardBubble, BreakingWave,
        CrossCut, HurricaneEye,
        VoltLance, ConductorArc,
        Pebble, RockPillar, SeismicFault, StoneCarapace, Rockfall,
        Thorn, Roots, LifeFlower, SeedPod, Bramble,
        ShadowDart, Decoy, PenumbraMark, DarkEcho, ShadowVeil,
        // Etapa «40 hechizos de ataque»: sustitutos de los hechizos de defensa, apoyo y terreno (cada uno ocupa el hueco del que sustituye).
        GlacialRidge, Fragmentation, IceDisc, IceFangs,
        Geyser, PressureBubble,
        GaleSlash, WanderingTornado,
        BasaltStake, QuarryHammer,
        BriarLash, CarnivorousFlower,
        SpectralExecutioner, UmbralFissure,
    }

    /// <summary>Cómo se apunta un hechizo: en una dirección, a un punto del suelo o sobre uno mismo.</summary>
    public enum SpellAim { Direction, Ground, Self }

    /// <summary>Ficha de un hechizo: nombre, forma de apuntar, descripción breve y valores (leídos de <see cref="ElementSettings"/>).</summary>
    public sealed class SpellInfo
    {
        public SpellId Id;
        public Element Element;
        public string Name, Short;
        public SpellAim Aim;
        public Func<string> Info;
        public Func<float> Cooldown, Range, MinRange;
        /// <summary>Icono: símbolo y forma del fondo (0 círculo, 1 cuadrado, 2 rombo, 3 hexágono) para reconocerlo de un vistazo.</summary>
        public string Glyph = "●";
        public int Shape;
        public SpellInfo With(string glyph, int shape) { Glyph = glyph; Shape = shape; return this; }
        /// <summary>Guía genérica en el suelo para quien juega: radio del área (al suelo) o largo de la línea (en línea). 0 = sin guía genérica.</summary>
        public Func<float> Area = () => 0;
        public Func<float> Line = () => 0;
        public SpellInfo Guide(Func<float> area, Func<float> line = null) { Area = area ?? (() => 0); Line = line ?? (() => 0); return this; }
        public string AimLabel => Aim == SpellAim.Ground ? "al suelo" : Aim == SpellAim.Self ? "sobre ti" : "en línea";
    }

    /// <summary>
    /// Catálogo de hechizos y tríos equipables. Cada clase tiene varios hechizos (cinco en el juego completo); cada jugador equipa
    /// tres distintos y decide en qué botón va cada uno (principal, secundario y tercero). Un trío es la lista de índices de los
    /// hechizos de la clase en el orden de los botones. Las configuraciones antiguas de dos hechizos («parejas») conservan sus dos
    /// hechizos en su orden y se completan con el primer hechizo de la clase que no estaba equipado.
    /// </summary>
    public static class SpellBook
    {
        public const int Slots = 3;

        /// <summary>Parejas ordenadas de la versión anterior (solo para convertir configuraciones antiguas).</summary>
        public static readonly int[][] Pairs = { new[] { 0, 1 }, new[] { 1, 0 }, new[] { 0, 2 }, new[] { 2, 0 }, new[] { 1, 2 }, new[] { 2, 1 } };

        static readonly SpellId[][] byElement =
        {
            new[] { SpellId.Fireball, SpellId.EmberSeal, SpellId.EmberFan, SpellId.EmberTrail, SpellId.FlameNova },
            new[] { SpellId.IceShard, SpellId.GlacialRidge, SpellId.Fragmentation, SpellId.IceDisc, SpellId.IceFangs },
            new[] { SpellId.Fireball, SpellId.EmberSeal, SpellId.EmberFan, SpellId.EmberTrail, SpellId.FlameNova }, // Neutro (no se usa)
            new[] { SpellId.WaterPulse, SpellId.Geyser, SpellId.Undertow, SpellId.PressureBubble, SpellId.BreakingWave },
            new[] { SpellId.AirBlade, SpellId.GaleSlash, SpellId.WanderingTornado, SpellId.CrossCut, SpellId.HurricaneEye },
            new[] { SpellId.Spark, SpellId.ChainLightning, SpellId.StormBeacon, SpellId.VoltLance, SpellId.ConductorArc },
            new[] { SpellId.Pebble, SpellId.BasaltStake, SpellId.SeismicFault, SpellId.QuarryHammer, SpellId.Rockfall },
            new[] { SpellId.Thorn, SpellId.BriarLash, SpellId.CarnivorousFlower, SpellId.SeedPod, SpellId.Bramble },
            new[] { SpellId.ShadowDart, SpellId.SpectralExecutioner, SpellId.PenumbraMark, SpellId.DarkEcho, SpellId.UmbralFissure },
        };

        /// <summary>
        /// Trío recomendado de cada clase (índices en el orden de los botones): un ataque rápido en el botón 1 y dos alternativas para
        /// otras distancias o para varios rivales. Fuego: bola, sello, abanico · Hielo: esquirla, cresta, disco · Agua: pulso, géiser, ola ·
        /// Viento: cuchilla, tajo de vendaval, tornado · Rayo: chispa, descarga, baliza · Tierra: guijarro, falla, martillo ·
        /// Naturaleza: espina, latigazo, vaina · Sombra: dardo, fisura, verdugo.
        /// </summary>
        static readonly int[][] recommended =
        {
            new[] { 0, 1, 2 }, new[] { 0, 1, 3 }, new[] { 0, 1, 2 }, new[] { 0, 1, 4 }, new[] { 0, 1, 2 }, new[] { 0, 1, 2 },
            new[] { 0, 2, 3 }, new[] { 0, 1, 3 }, new[] { 0, 4, 1 },
        };

        /// <summary>Listas de antes de la etapa de ataque (con muro, charco, burbuja guardiana, pilar, flor vital, señuelo…).</summary>
        static readonly SpellId[][] legacyByElement =
        {
            new[] { SpellId.Fireball, SpellId.EmberSeal, SpellId.EmberFan, SpellId.EmberTrail, SpellId.FlameNova },
            new[] { SpellId.IceShard, SpellId.IceWall, SpellId.FrostArmor, SpellId.FrostMirror, SpellId.FrostPrison },
            new[] { SpellId.Fireball, SpellId.EmberSeal, SpellId.EmberFan, SpellId.EmberTrail, SpellId.FlameNova },
            new[] { SpellId.WaterPulse, SpellId.Puddle, SpellId.Undertow, SpellId.GuardBubble, SpellId.BreakingWave },
            new[] { SpellId.AirBlade, SpellId.GaleStep, SpellId.Whirlwind, SpellId.CrossCut, SpellId.HurricaneEye },
            new[] { SpellId.Spark, SpellId.ChainLightning, SpellId.StormBeacon, SpellId.VoltLance, SpellId.ConductorArc },
            new[] { SpellId.Pebble, SpellId.RockPillar, SpellId.SeismicFault, SpellId.StoneCarapace, SpellId.Rockfall },
            new[] { SpellId.Thorn, SpellId.Roots, SpellId.LifeFlower, SpellId.SeedPod, SpellId.Bramble },
            new[] { SpellId.ShadowDart, SpellId.Decoy, SpellId.PenumbraMark, SpellId.DarkEcho, SpellId.ShadowVeil },
        };
        static readonly int[][] legacyRecommended =
        {
            new[] { 0, 1, 2 }, new[] { 0, 1, 2 }, new[] { 0, 1, 2 }, new[] { 0, 1, 2 }, new[] { 0, 2, 1 }, new[] { 0, 1, 2 },
            new[] { 0, 2, 1 }, new[] { 0, 1, 2 }, new[] { 0, 3, 1 },
        };

        /// <summary>
        /// Solo pruebas: equipa las listas retiradas para seguir validando los sistemas que siguen en el código (muro de hielo, charco y hielo,
        /// burbuja, pilar…), aunque ya ninguna clase los lleve. El juego nunca lo activa.
        /// </summary>
        public static bool Legacy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetLegacy() { Legacy = false; }

        /// <summary>Hechizo retirado en la etapa de ataque (ya no lo lleva ninguna clase).</summary>
        public static bool Retired(SpellId id) =>
            id == SpellId.IceWall || id == SpellId.FrostArmor || id == SpellId.FrostMirror || id == SpellId.FrostPrison || id == SpellId.Puddle || id == SpellId.GuardBubble ||
            id == SpellId.GaleStep || id == SpellId.Whirlwind || id == SpellId.RockPillar || id == SpellId.StoneCarapace || id == SpellId.Roots || id == SpellId.LifeFlower ||
            id == SpellId.Decoy || id == SpellId.ShadowVeil;

        /// <summary>El hechizo que ocupa el hueco de uno retirado (el mismo índice en su clase).</summary>
        public static SpellId Successor(SpellId id)
        {
            for (int e = 0; e < legacyByElement.Length; e++)
            {
                int i = System.Array.IndexOf(legacyByElement[e], id);
                if (i >= 0) return byElement[e][i];
            }
            return id;
        }

        public static SpellId[] ForElement(Element element) => (Legacy ? legacyByElement : byElement)[Mathf.Clamp((int)element, 0, byElement.Length - 1)];
        public static int Count(Element element) => ForElement(element).Length;

        /// <summary>Trío con el que empieza cada clase (para entrar rápido).</summary>
        public static int[] DefaultTrio(Element element) => (int[])(Legacy ? legacyRecommended : recommended)[Mathf.Clamp((int)element, 0, recommended.Length - 1)].Clone();

        /// <summary>Un trío válido: tres hechizos distintos de la clase; si falta o no vale, el recomendado.</summary>
        public static int[] Normalize(Element element, int[] trio)
        {
            int n = Count(element);
            if (trio == null || trio.Length != Slots) return DefaultTrio(element);
            for (int i = 0; i < Slots; i++)
            {
                if (trio[i] < 0 || trio[i] >= n) return DefaultTrio(element);
                for (int j = 0; j < i; j++) if (trio[j] == trio[i]) return DefaultTrio(element);
            }
            return trio;
        }

        /// <summary>Convierte una pareja antigua (dos hechizos) en un trío: conserva los dos en su orden y añade el primer hechizo libre.</summary>
        public static int[] FromPair(Element element, int pair)
        {
            if (pair < 0 || pair >= Pairs.Length) return DefaultTrio(element);
            int a = Pairs[pair][0], b = Pairs[pair][1], c = 0;
            while (c == a || c == b) c++;
            return new[] { a, b, c };
        }

        /// <summary>Uniform draw without replacement; previewed before the player confirms.</summary>
        public static int[] RandomTrio(Element element, System.Random random = null)
        {
            int count = Count(element);
            var pool = new int[count];
            for (int i = 0; i < count; i++) pool[i] = i;
            for (int i = 0; i < Slots; i++)
            {
                int j = random != null ? random.Next(i, count) : UnityEngine.Random.Range(i, count);
                int previous = pool[i]; pool[i] = pool[j]; pool[j] = previous;
            }
            return new[] { pool[0], pool[1], pool[2] };
        }

        public static bool IsDefault(Element element, int[] trio)
        {
            var t = Normalize(element, trio);
            var d = DefaultTrio(element);
            return t[0] == d[0] && t[1] == d[1] && t[2] == d[2];
        }

        /// <summary>Hechizo del botón <paramref name="slot"/> (0 principal, 1 secundario, 2 tercero).</summary>
        public static SpellId SlotSpell(Element element, int[] trio, int slot) => ForElement(element)[Normalize(element, trio)[Mathf.Clamp(slot, 0, Slots - 1)]];

        /// <summary>Pone el hechizo <paramref name="index"/> de la clase en el botón <paramref name="slot"/>; si ya estaba en otro botón, se intercambian.</summary>
        public static int[] SetSlot(Element element, int[] trio, int slot, int index)
        {
            var t = (int[])Normalize(element, trio).Clone();
            if (index < 0 || index >= Count(element)) return t;
            slot = Mathf.Clamp(slot, 0, Slots - 1);
            int other = System.Array.IndexOf(t, index);
            if (other >= 0) t[other] = t[slot];
            t[slot] = index;
            return t;
        }

        /// <summary>Siguiente (+1) o anterior (-1) hechizo de la clase en un botón (si estaba en otro botón, se intercambian).</summary>
        public static int[] StepSlot(Element element, int[] trio, int slot, int direction)
        {
            var t = Normalize(element, trio);
            int n = Count(element);
            int next = ((t[Mathf.Clamp(slot, 0, Slots - 1)] + direction) % n + n) % n;
            return SetSlot(element, t, slot, next);
        }

        public static string TrioName(Element element, int[] trio) =>
            Get(SlotSpell(element, trio, 0)).Name + " + " + Get(SlotSpell(element, trio, 1)).Name + " + " + Get(SlotSpell(element, trio, 2)).Name;

        static SpellInfo[] all;

        public static SpellInfo Get(SpellId id)
        {
            all ??= Build();
            return all[(int)id];
        }

        static SpellInfo S(SpellId id, Element element, string name, string shortName, SpellAim aim, Func<string> info, Func<float> cooldown, Func<float> range = null, Func<float> min = null) =>
            new SpellInfo { Id = id, Element = element, Name = name, Short = shortName, Aim = aim, Info = info, Cooldown = cooldown, Range = range ?? (() => 0), MinRange = min ?? (() => 0) };

        static SpellInfo[] Build()
        {
            FireValues F() => ElementSettings.Fire;
            IceValues I() => ElementSettings.Ice;
            WaterValues A() => ElementSettings.Water;
            WindValues V() => ElementSettings.Wind;
            LightningValues R() => ElementSettings.Lightning;
            EarthValues T() => ElementSettings.Earth;
            NatureValues N() => ElementSettings.Nature;
            ShadowValues O() => ElementSettings.Shadow;
            var list = new[]
            {
                S(SpellId.Fireball, Element.Fire, "Bola de fuego", "Bola", SpellAim.Direction, () => $"{F().DanoBola} de daño · recarga {F().RecargaBola:0.00} s · derrite el muro de hielo", () => F().RecargaBola).With("●", 0),
                S(SpellId.EmberSeal, Element.Fire, "Sello de brasas", "Sello", SpellAim.Ground, () => $"{F().DanoSello} de daño en área · aviso {F().AvisoSello:0.0} s · alcance {F().AlcanceSello:0} m", () => F().RecargaSello, () => F().AlcanceSello).With("◎", 0),
                S(SpellId.EmberFan, Element.Fire, "Abanico de brasas", "Abanico", SpellAim.Direction, () => $"{F().BrasasAbanico} brasas en un cono de {F().AnguloAbanico:0}° y {F().AlcanceAbanico:0.0} m · {F().DanoAbanico} de daño, un impacto por rival", () => F().RecargaAbanico).With("≫", 2),
                S(SpellId.IceShard, Element.Ice, "Esquirla de hielo", "Esquirla", SpellAim.Direction, () => $"{I().DanoEsquirla} de daño · ralentiza {I().Ralentizacion * 100:0} % durante {I().DuracionRalentizacion:0.0} s", () => I().RecargaEsquirla).With("◆", 2),
                S(SpellId.IceWall, Element.Ice, "Muro de hielo", "Muro", SpellAim.Ground, () => $"{I().VidaMuro} de vida · {I().DuracionMuro:0} s · alcance {I().AlcanceMuro:0} m · el fuego lo derrite", () => I().RecargaMuro, () => I().AlcanceMuro, () => I().DistanciaMinimaMuro).With("▬", 1),
                S(SpellId.FrostArmor, Element.Ice, "Armadura de escarcha", "Armadura", SpellAim.Self, () => $"{I().DuracionArmadura:0.0} s · absorbe el {I().AbsorcionArmadura * 100:0} % del siguiente golpe y se rompe", () => I().RecargaArmadura).With("❖", 3),
                S(SpellId.WaterPulse, Element.Water, "Pulso de agua", "Pulso", SpellAim.Direction, () => $"{A().DanoPulso} de daño · empuja {A().Empuje:0.0} m · alcance {A().AlcancePulso:0} m", () => A().RecargaPulso).With("≈", 0),
                S(SpellId.Puddle, Element.Water, "Charco", "Charco", SpellAim.Ground, () => $"Radio {A().RadioCharco:0.0} m · {A().DuracionCharco:0} s · se congela · apaga sellos", () => A().RecargaCharco, () => A().AlcanceCharco).With("○", 0),
                S(SpellId.Undertow, Element.Water, "Corriente de retorno", "Corriente", SpellAim.Ground, () => $"El tirón hace {A().DanoCorriente} de daño al rival más cercano (a {A().RadioCorriente:0.0} m) y lo arrastra hasta {A().ArrastreCorriente:0.0} m hacia el punto", () => A().RecargaCorriente, () => A().AlcanceCorriente).With("↺", 3).Guide(() => A().RadioCorriente),
                S(SpellId.AirBlade, Element.Wind, "Cuchilla de aire", "Cuchilla", SpellAim.Direction, () => $"Búmeran: va {V().AlcanceCuchilla:0} m y vuelve · {V().DanoCuchilla} de daño, un impacto por rival a la ida y otro a la vuelta", () => V().RecargaCuchilla).With("✕", 2),
                S(SpellId.GaleStep, Element.Wind, "Paso de vendaval", "Paso", SpellAim.Self, () => $"Desplazamiento lateral de {V().DistanciaPaso:0.0} m (hacia donde te mueves) · respeta los obstáculos", () => V().RecargaPaso).With("»", 1),
                S(SpellId.Whirlwind, Element.Wind, "Remolino", "Remolino", SpellAim.Ground, () => $"Zona de {V().RadioRemolino:0.0} m durante {V().DuracionRemolino:0.0} s · desvía los proyectiles rivales que entran", () => V().RecargaRemolino, () => V().AlcanceRemolino).With("@", 3),
                S(SpellId.Spark, Element.Lightning, "Chispa", "Chispa", SpellAim.Direction, () => $"Disparo muy rápido ({V2(R().VelocidadChispa)} m/s) y preciso · {R().DanoChispa} de daño", () => R().RecargaChispa).With("•", 2),
                S(SpellId.ChainLightning, Element.Lightning, "Descarga en cadena", "Descarga", SpellAim.Direction, () => $"Rayo instantáneo de {R().AlcanceDescarga:0} m · {R().DanoDescarga} de daño y salta a otro rival a {R().DistanciaSalto:0.0} m ({R().DanoSalto}) si lo ve", () => R().RecargaDescarga).With("ϟ", 1),
                S(SpellId.StormBeacon, Element.Lightning, "Baliza de tormenta", "Baliza", SpellAim.Ground, () => $"Marca el suelo (radio {R().RadioBaliza:0.0} m) y descarga tras {R().AvisoBaliza:0.0} s de aviso · {R().DanoBaliza} de daño", () => R().RecargaBaliza, () => R().AlcanceBaliza).With("▲", 3),
                // Fuego
                S(SpellId.EmberTrail, Element.Fire, "Rastro de ascuas", "Rastro", SpellAim.Self, () => $"Durante {F().DuracionRastro:0} s dejas ascuas al caminar · {F().DanoAscua} de daño a quien las pisa", () => F().RecargaRastro).With("∴", 1),
                S(SpellId.FlameNova, Element.Fire, "Nova ígnea", "Nova", SpellAim.Self, () => $"Tras {F().AvisoNova:0.00} s de aviso estalla a tu alrededor ({F().RadioNova:0.0} m): {F().DanoNova} de daño y empuja", () => F().RecargaNova).With("✺", 3).Guide(() => F().RadioNova),
                // Hielo
                S(SpellId.FrostMirror, Element.Ice, "Espejo de escarcha", "Espejo", SpellAim.Ground, () => $"Lámina de hielo ({I().DuracionEspejo:0.0} s) que devuelve los proyectiles rivales; el fuego la derrite", () => I().RecargaEspejo, () => I().AlcanceEspejo, () => I().DistanciaMinimaEspejo).With("◧", 1).Guide(() => .9f),
                S(SpellId.FrostPrison, Element.Ice, "Prisión de escarcha", "Prisión", SpellAim.Ground, () => $"Tras {I().AvisoPrision:0.0} s, un anillo de bloques ({I().DuracionPrision:0} s) con una salida hacia ti", () => I().RecargaPrision, () => I().AlcancePrision).With("◌", 3).Guide(() => I().RadioPrision),
                // Agua
                S(SpellId.GuardBubble, Element.Water, "Burbuja guardiana", "Burbuja", SpellAim.Ground, () => $"Al aliado junto al punto (o a ti): bloquea el siguiente golpe y estalla empujando · {A().DuracionBurbuja:0} s", () => A().RecargaBurbuja, () => A().AlcanceBurbuja).With("◍", 0).Guide(() => 1.2f),
                S(SpellId.BreakingWave, Element.Water, "Ola rompiente", "Ola", SpellAim.Direction, () => $"Frente de {A().AnchoOla:0} m que avanza {A().AlcanceOla:0} m: {A().DanoOla} de daño y empuja {A().EmpujeOla:0.0} m a cada rival", () => A().RecargaOla).With("≋", 2).Guide(null, () => A().AlcanceOla),
                // Viento
                S(SpellId.CrossCut, Element.Wind, "Tajo cruzado", "Tajo", SpellAim.Ground, () => $"Dos ráfagas salen de los lados del punto y se cruzan en él · {V().DanoTajo} de daño cada una", () => V().RecargaTajo, () => V().AlcanceTajo).With("╳", 2).Guide(() => V().DistanciaTajo),
                S(SpellId.HurricaneEye, Element.Wind, "Ojo del huracán", "Huracán", SpellAim.Self, () => $"Anillo de viento que te sigue {V().DuracionHuracan:0} s: el borde daña y empuja; dentro se está a salvo", () => V().RecargaHuracan).With("⊙", 3).Guide(() => V().RadioHuracan),
                // Rayo
                S(SpellId.VoltLance, Element.Lightning, "Lanza voltaica", "Lanza", SpellAim.Direction, () => $"Carga visible de {R().CargaLanza:0.00} s y rayo de {R().AlcanceLanza:0} m que atraviesa magos · {R().DanoLanza} de daño", () => R().RecargaLanza).With("↟", 1).Guide(null, () => R().AlcanceLanza),
                S(SpellId.ConductorArc, Element.Lightning, "Arco conductor", "Arco", SpellAim.Ground, () => $"Línea eléctrica entre tu posición y el punto ({R().DuracionArco:0} s) · {R().DanoArco} de daño a quien la cruce", () => R().RecargaArco, () => R().AlcanceArco).With("↔", 3).Guide(() => .5f),
                // Tierra
                S(SpellId.Pebble, Element.Earth, "Guijarro", "Guijarro", SpellAim.Direction, () => $"Piedra que rebota una vez en una cobertura · {T().DanoGuijarro} de daño", () => T().RecargaGuijarro).With("◘", 0),
                S(SpellId.RockPillar, Element.Earth, "Pilar de roca", "Pilar", SpellAim.Ground, () => $"Tras {T().AvisoPilar:0.0} s sale un pilar ({T().DuracionPilar:0} s) que aparta a quien esté encima y sirve de cobertura", () => T().RecargaPilar, () => T().AlcancePilar).With("▮", 1).Guide(() => T().LadoPilar * .7f),
                S(SpellId.SeismicFault, Element.Earth, "Falla sísmica", "Falla", SpellAim.Direction, () => $"Grieta de {T().Tramos} tramos que avanza desde ti · {T().DanoFalla} de daño y ralentiza; la cobertura la detiene", () => T().RecargaFalla).With("⚋", 2).Guide(null, () => T().Tramos * T().LargoTramo + .5f),
                S(SpellId.StoneCarapace, Element.Earth, "Coraza pétrea", "Coraza", SpellAim.Self, () => $"{T().DuracionCoraza:0} s: recibes el {(1 - T().ReduccionCoraza) * 100:0} % del daño pero vas más lento; esquivar la rompe", () => T().RecargaCoraza).With("■", 3),
                S(SpellId.Rockfall, Element.Earth, "Derrumbe", "Derrumbe", SpellAim.Ground, () => $"Rejilla de 3 × 3: tras {T().AvisoDerrumbe:0.0} s caen rocas ({T().DanoDerrumbe}) salvo en tres huecos seguros marcados", () => T().RecargaDerrumbe, () => T().AlcanceDerrumbe).With("▦", 1).Guide(() => T().LadoDerrumbe * 1.5f),
                // Naturaleza
                S(SpellId.Thorn, Element.Nature, "Espina", "Espina", SpellAim.Direction, () => $"{N().DanoEspina} de daño y la espina hace {N().DanoEspinaRetardada} más a los {N().RetardoEspina:0.0} s (esquivar la arranca)", () => N().RecargaEspina).With("†", 2),
                S(SpellId.Roots, Element.Nature, "Raíces", "Raíces", SpellAim.Ground, () => $"Aviso de {N().AvisoRaices:0.00} s y sujetan {N().DuracionRaices:0.0} s a los rivales que sigan dentro", () => N().RecargaRaices, () => N().AlcanceRaices).With("ψ", 3).Guide(() => N().RadioRaices),
                S(SpellId.LifeFlower, Element.Nature, "Flor vital", "Flor", SpellAim.Ground, () => $"Flor de {N().VidaFlor} de vida que cura {N().CuraFlor} cada {N().IntervaloFlor:0} s a los aliados cercanos ({N().PulsosFlor} pulsos)", () => N().RecargaFlor, () => N().AlcanceFlor).With("✿", 0).Guide(() => N().RadioFlor),
                S(SpellId.SeedPod, Element.Nature, "Vaina explosiva", "Vaina", SpellAim.Ground, () => $"Mecha de {N().MechaVaina:0.0} s y estalla sola: {N().DanoVaina} de daño a tus rivales a {N().RadioVaina:0.0} m; un golpe la adelanta", () => N().RecargaVaina, () => N().AlcanceVaina).With("❦", 0).Guide(() => N().RadioVaina),
                S(SpellId.Bramble, Element.Nature, "Zarzal", "Zarzal", SpellAim.Ground, () => $"Zona de espinos ({N().DuracionZarzal:0} s) que ralentiza y daña {N().DanoZarzal} cada 0,6 s a quien la cruce", () => N().RecargaZarzal, () => N().AlcanceZarzal).With("♣", 3).Guide(() => N().RadioZarzal),
                // Sombra
                S(SpellId.ShadowDart, Element.Shadow, "Dardo umbrío", "Dardo", SpellAim.Direction, () => $"Gana fuerza con la distancia: de {O().DanoDardoBase} a quemarropa hasta {O().DanoDardoMax} de lejos", () => O().RecargaDardo).With("➶", 2),
                S(SpellId.Decoy, Element.Shadow, "Señuelo", "Señuelo", SpellAim.Ground, () => $"Copia quieta ({O().DuracionSenuelo:0} s) que imita tu gesto al lanzar; un golpe la deshace", () => O().RecargaSenuelo, () => O().AlcanceSenuelo).With("☻", 3).Guide(() => .6f),
                S(SpellId.PenumbraMark, Element.Shadow, "Marca de penumbra", "Marca", SpellAim.Direction, () => $"{O().DanoMarca} de daño y marca {O().DuracionMarca:0} s: el siguiente acierto de tu bando hace {O().BonusMarca} más", () => O().RecargaMarca).With("◈", 2),
                S(SpellId.DarkEcho, Element.Shadow, "Eco oscuro", "Eco", SpellAim.Ground, () => $"Golpe de {O().DanoEco} en el punto que se repite a los {O().RetardoEco:0.0} s (el anillo avisa)", () => O().RecargaEco, () => O().AlcanceEco).With("◉", 0).Guide(() => O().RadioEco),
                S(SpellId.ShadowVeil, Element.Shadow, "Velo de sombras", "Velo", SpellAim.Ground, () => $"Cúpula fija ({O().DuracionVelo:0} s): los tuyos dentro no muestran su preparación; los proyectiles sí se ven", () => O().RecargaVelo, () => O().AlcanceVelo).With("◐", 3).Guide(() => O().RadioVelo),
                // ---------- Ataques que sustituyen a los hechizos de defensa, apoyo y terreno ----------
                S(SpellId.GlacialRidge, Element.Ice, "Cresta glacial", "Cresta", SpellAim.Direction, () => $"Hilera de {I().PicosCresta} picos que avanza {I().PicosCresta * I().LargoPico:0} m desde ti en {I().PicosCresta * I().IntervaloPico:0.0} s y golpea de abajo arriba · {I().DanoCresta} de daño", () => I().RecargaCresta).With("▲", 1).Guide(null, () => I().PicosCresta * I().LargoPico + .6f),
                S(SpellId.Fragmentation, Element.Ice, "Fragmentación", "Fragmentos", SpellAim.Ground, () => $"Cristal de {I().DanoCristal} que al llegar al punto se abre en dos fragmentos en diagonal ({I().DanoFragmento} cada uno)", () => I().RecargaFragmentacion, () => I().AlcanceFragmentacion, () => I().MinimoFragmentacion).With("◇", 2).Guide(() => .5f),
                S(SpellId.IceDisc, Element.Ice, "Disco de hielo", "Disco", SpellAim.Direction, () => $"Disco lento que corta en línea {I().AlcanceDisco:0} m, atraviesa a los rivales ({I().DanoDisco}) y rebota {I().RebotesDisco} veces conservando el ángulo", () => I().RecargaDisco).With("◎", 0).Guide(null, () => 6),
                S(SpellId.IceFangs, Element.Ice, "Colmillos de hielo", "Colmillos", SpellAim.Ground, () => $"Franja de {I().LargoColmillos:0} × {I().AnchoColmillos:0.0} m: tras {I().AvisoColmillos:0.0} s dos hileras de dientes se cierran desde los lados · {I().DanoColmillos} de daño", () => I().RecargaColmillos, () => I().AlcanceColmillos).With("⋀", 1).Guide(() => I().LargoColmillos * .5f),
                S(SpellId.Geyser, Element.Water, "Géiser", "Géiser", SpellAim.Ground, () => $"Marca amplia (radio {A().RadioGeiser:0.0} m) a distancia: tras {A().AvisoGeiser:0.0} s una columna de agua hace {A().DanoGeiser} y empuja {A().EmpujeGeiser:0.0} m", () => A().RecargaGeiser, () => A().AlcanceGeiser).With("↑", 0).Guide(() => A().RadioGeiser),
                S(SpellId.PressureBubble, Element.Water, "Burbuja de presión", "Presión", SpellAim.Ground, () => $"Esfera lenta que estalla al tocar a un rival o al llegar al punto: {A().DanoBurbujaPresion} en {A().RadioBurbujaPresion:0.0} m y empuja", () => A().RecargaBurbujaPresion, () => A().AlcanceBurbujaPresion).With("◍", 0).Guide(() => A().RadioBurbujaPresion),
                S(SpellId.GaleSlash, Element.Wind, "Tajo de vendaval", "Vendaval", SpellAim.Direction, () => $"Corte en media luna delante de ti (radio {V().RadioVendaval:0.0} m): {V().DanoVendaval} de daño y empuja a todos los que barre", () => V().RecargaVendaval).With("◠", 3).Guide(() => V().RadioVendaval),
                S(SpellId.WanderingTornado, Element.Wind, "Tornado errante", "Tornado", SpellAim.Direction, () => $"Torbellino que avanza despacio {V().VelocidadTornado * V().DuracionTornado:0} m: {V().DanoTornado} cada {V().IntervaloTornado:0.0} s a quien alcanza", () => V().RecargaTornado).With("@", 3).Guide(null, () => V().VelocidadTornado * V().DuracionTornado),
                S(SpellId.BasaltStake, Element.Earth, "Estaca de basalto", "Estaca", SpellAim.Ground, () => $"Punta pequeña y cercana (radio {T().RadioEstaca:0.0} m): asoma {T().AvisoEstaca:0.0} s y golpea {T().DanoEstaca} a quien siga encima", () => T().RecargaEstaca, () => T().AlcanceEstaca).With("▮", 1).Guide(() => T().RadioEstaca),
                S(SpellId.QuarryHammer, Element.Earth, "Martillo de cantera", "Martillo", SpellAim.Direction, () => $"Golpe delante de ti tras {T().PreparacionMartillo:0.0} s: {T().DanoMartilloPunta} con el extremo (a {T().InicioPunta:0.0}–{T().AlcanceMartillo:0.0} m), {T().DanoMartillo} con el mango", () => T().RecargaMartillo).With("■", 3).Guide(null, () => T().AlcanceMartillo),
                S(SpellId.BriarLash, Element.Nature, "Latigazo de zarza", "Latigazo", SpellAim.Direction, () => $"Enredadera de {N().LargoLatigo:0} m: {N().DanoLatigo} a quien toque; con la punta lo sujeta {N().DuracionSujecion:0.0} s", () => N().RecargaLatigo).With("ψ", 2).Guide(null, () => N().LargoLatigo),
                S(SpellId.CarnivorousFlower, Element.Nature, "Flor carnívora", "Carnívora", SpellAim.Ground, () => $"Plántala cerca de un enemigo: tras {N().AperturaCarnivora:0.0} s muerde al más cercano a {N().AlcanceMordisco:0.0} m ({N().DanoMordisco}, cada {N().IntervaloMordisco:0.0} s)", () => N().RecargaCarnivora, () => N().AlcanceCarnivora).With("✿", 0).Guide(() => N().AlcanceMordisco),
                S(SpellId.SpectralExecutioner, Element.Shadow, "Verdugo espectral", "Verdugo", SpellAim.Ground, () => $"Una sombra aparece junto al punto, marca su corte ({O().AvisoVerdugo:0.00} s) y golpea una vez: {O().DanoVerdugo} de daño", () => O().RecargaVerdugo, () => O().AlcanceVerdugo).With("☻", 3).Guide(() => O().LargoCorte * .5f),
                S(SpellId.UmbralFissure, Element.Shadow, "Fisura umbría", "Fisura", SpellAim.Direction, () => $"Grieta en V de {O().LargoFisura:0.0} m: cada rama hace {O().DanoFisura} a un rival; el hueco central es seguro", () => O().RecargaFisura).With("⋁", 2).Guide(null, () => O().LargoFisura),
            };
            return list;
        }

        static string V2(float v) => v.ToString("0");
    }
}
