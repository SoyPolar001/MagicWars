using System;
using UnityEngine;

namespace MagicWars
{
    /// <summary>Los quince hechizos: tres por clase.</summary>
    public enum SpellId
    {
        Fireball, EmberSeal, EmberFan,
        IceShard, IceWall, FrostArmor,
        WaterPulse, Puddle, Undertow,
        AirBlade, GaleStep, Whirlwind,
        Spark, ChainLightning, StormBeacon,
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
            new[] { SpellId.Fireball, SpellId.EmberSeal, SpellId.EmberFan },
            new[] { SpellId.IceShard, SpellId.IceWall, SpellId.FrostArmor },
            new[] { SpellId.Fireball, SpellId.EmberSeal, SpellId.EmberFan }, // Neutro (no se usa)
            new[] { SpellId.WaterPulse, SpellId.Puddle, SpellId.Undertow },
            new[] { SpellId.AirBlade, SpellId.GaleStep, SpellId.Whirlwind },
            new[] { SpellId.Spark, SpellId.ChainLightning, SpellId.StormBeacon },
        };

        /// <summary>Trío recomendado de cada clase (índices en el orden de los botones).</summary>
        static readonly int[][] recommended =
        {
            new[] { 0, 1, 2 }, new[] { 0, 1, 2 }, new[] { 0, 1, 2 }, new[] { 0, 1, 2 }, new[] { 0, 2, 1 }, new[] { 0, 1, 2 },
        };

        public static SpellId[] ForElement(Element element) => byElement[Mathf.Clamp((int)element, 0, byElement.Length - 1)];
        public static int Count(Element element) => ForElement(element).Length;

        /// <summary>Trío con el que empieza cada clase (para entrar rápido).</summary>
        public static int[] DefaultTrio(Element element) => (int[])recommended[Mathf.Clamp((int)element, 0, recommended.Length - 1)].Clone();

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
                S(SpellId.Undertow, Element.Water, "Corriente de retorno", "Corriente", SpellAim.Ground, () => $"Arrastra al rival más cercano (a {A().RadioCorriente:0.0} m) hasta {A().ArrastreCorriente:0.0} m hacia el punto · las paredes lo detienen", () => A().RecargaCorriente, () => A().AlcanceCorriente).With("↺", 3),
                S(SpellId.AirBlade, Element.Wind, "Cuchilla de aire", "Cuchilla", SpellAim.Direction, () => $"Búmeran: va {V().AlcanceCuchilla:0} m y vuelve · {V().DanoCuchilla} de daño, un impacto por rival a la ida y otro a la vuelta", () => V().RecargaCuchilla).With("✕", 2),
                S(SpellId.GaleStep, Element.Wind, "Paso de vendaval", "Paso", SpellAim.Self, () => $"Desplazamiento lateral de {V().DistanciaPaso:0.0} m (hacia donde te mueves) · respeta los obstáculos", () => V().RecargaPaso).With("»", 1),
                S(SpellId.Whirlwind, Element.Wind, "Remolino", "Remolino", SpellAim.Ground, () => $"Zona de {V().RadioRemolino:0.0} m durante {V().DuracionRemolino:0.0} s · desvía los proyectiles rivales que entran", () => V().RecargaRemolino, () => V().AlcanceRemolino).With("@", 3),
                S(SpellId.Spark, Element.Lightning, "Chispa", "Chispa", SpellAim.Direction, () => $"Disparo muy rápido ({V2(R().VelocidadChispa)} m/s) y preciso · {R().DanoChispa} de daño", () => R().RecargaChispa).With("•", 2),
                S(SpellId.ChainLightning, Element.Lightning, "Descarga en cadena", "Descarga", SpellAim.Direction, () => $"Rayo instantáneo de {R().AlcanceDescarga:0} m · {R().DanoDescarga} de daño y salta a otro rival a {R().DistanciaSalto:0.0} m ({R().DanoSalto}) si lo ve", () => R().RecargaDescarga).With("ϟ", 1),
                S(SpellId.StormBeacon, Element.Lightning, "Baliza de tormenta", "Baliza", SpellAim.Ground, () => $"Marca el suelo (radio {R().RadioBaliza:0.0} m) y descarga tras {R().AvisoBaliza:0.0} s de aviso · {R().DanoBaliza} de daño", () => R().RecargaBaliza, () => R().AlcanceBaliza).With("▲", 3),
            };
            return list;
        }

        static string V2(float v) => v.ToString("0");
    }
}
