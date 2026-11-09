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
        public string AimLabel => Aim == SpellAim.Ground ? "al suelo" : Aim == SpellAim.Self ? "sobre ti" : "en línea";
    }

    /// <summary>
    /// Catálogo de hechizos y parejas equipables. Cada clase tiene tres hechizos; cada jugador equipa dos distintos y decide cuál va
    /// al botón principal y cuál al secundario: hay seis parejas ordenadas. La pareja predeterminada de Fuego, Hielo y Agua es la
    /// original (sus dos primeros hechizos); la de Viento, Cuchilla de aire + Remolino; la de Rayo, Chispa + Descarga en cadena.
    /// </summary>
    public static class SpellBook
    {
        /// <summary>Parejas ordenadas (principal, secundario) sobre los tres hechizos de la clase.</summary>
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

        public static SpellId[] ForElement(Element element) => byElement[Mathf.Clamp((int)element, 0, byElement.Length - 1)];

        /// <summary>Pareja con la que empieza cada clase.</summary>
        public static int DefaultPair(Element element) => element == Element.Wind ? 2 : 0;

        public static int PairOf(int primary, int secondary)
        {
            for (int i = 0; i < Pairs.Length; i++) if (Pairs[i][0] == primary && Pairs[i][1] == secondary) return i;
            return 0;
        }

        /// <summary>Hechizo que lleva el botón <paramref name="slot"/> (0 principal, 1 secundario) con la pareja <paramref name="pair"/>.</summary>
        public static SpellId SlotSpell(Element element, int pair, int slot)
        {
            if (pair < 0 || pair >= Pairs.Length) pair = DefaultPair(element);
            return ForElement(element)[Pairs[pair][Mathf.Clamp(slot, 0, 1)]];
        }

        /// <summary>Pareja siguiente (+1) o anterior (-1).</summary>
        public static int Cycle(Element element, int pair, int direction)
        {
            if (pair < 0) pair = DefaultPair(element);
            return (pair + direction % Pairs.Length + Pairs.Length) % Pairs.Length;
        }

        /// <summary>Intercambia principal y secundario.</summary>
        public static int Swap(int pair) { var p = Pairs[Mathf.Clamp(pair, 0, Pairs.Length - 1)]; return PairOf(p[1], p[0]); }

        /// <summary>Pone el hechizo <paramref name="index"/> (0..2) en el botón <paramref name="slot"/>; si ya estaba en el otro, se intercambian.</summary>
        public static int Assign(Element element, int pair, int index, int slot)
        {
            if (pair < 0) pair = DefaultPair(element);
            int a = Pairs[pair][0], b = Pairs[pair][1];
            if (slot == 0) { if (b == index) b = a; a = index; }
            else { if (a == index) a = b; b = index; }
            return PairOf(a, b);
        }

        public static string PairName(Element element, int pair) => Get(SlotSpell(element, pair, 0)).Name + " + " + Get(SlotSpell(element, pair, 1)).Name;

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
                S(SpellId.Fireball, Element.Fire, "Bola de fuego", "Bola", SpellAim.Direction, () => $"{F().DanoBola} de daño · recarga {F().RecargaBola:0.00} s · derrite el muro de hielo", () => F().RecargaBola),
                S(SpellId.EmberSeal, Element.Fire, "Sello de brasas", "Sello", SpellAim.Ground, () => $"{F().DanoSello} de daño en área · aviso {F().AvisoSello:0.0} s · alcance {F().AlcanceSello:0} m", () => F().RecargaSello, () => F().AlcanceSello),
                S(SpellId.EmberFan, Element.Fire, "Abanico de brasas", "Abanico", SpellAim.Direction, () => $"{F().BrasasAbanico} brasas en un cono de {F().AnguloAbanico:0}° y {F().AlcanceAbanico:0.0} m · {F().DanoAbanico} de daño, un impacto por rival", () => F().RecargaAbanico),
                S(SpellId.IceShard, Element.Ice, "Esquirla de hielo", "Esquirla", SpellAim.Direction, () => $"{I().DanoEsquirla} de daño · ralentiza {I().Ralentizacion * 100:0} % durante {I().DuracionRalentizacion:0.0} s", () => I().RecargaEsquirla),
                S(SpellId.IceWall, Element.Ice, "Muro de hielo", "Muro", SpellAim.Ground, () => $"{I().VidaMuro} de vida · {I().DuracionMuro:0} s · alcance {I().AlcanceMuro:0} m · el fuego lo derrite", () => I().RecargaMuro, () => I().AlcanceMuro, () => I().DistanciaMinimaMuro),
                S(SpellId.FrostArmor, Element.Ice, "Armadura de escarcha", "Armadura", SpellAim.Self, () => $"{I().DuracionArmadura:0.0} s · absorbe el {I().AbsorcionArmadura * 100:0} % del siguiente golpe y se rompe", () => I().RecargaArmadura),
                S(SpellId.WaterPulse, Element.Water, "Pulso de agua", "Pulso", SpellAim.Direction, () => $"{A().DanoPulso} de daño · empuja {A().Empuje:0.0} m · alcance {A().AlcancePulso:0} m", () => A().RecargaPulso),
                S(SpellId.Puddle, Element.Water, "Charco", "Charco", SpellAim.Ground, () => $"Radio {A().RadioCharco:0.0} m · {A().DuracionCharco:0} s · se congela · apaga sellos", () => A().RecargaCharco, () => A().AlcanceCharco),
                S(SpellId.Undertow, Element.Water, "Corriente de retorno", "Corriente", SpellAim.Ground, () => $"Arrastra al rival más cercano (a {A().RadioCorriente:0.0} m) hasta {A().ArrastreCorriente:0.0} m hacia el punto · las paredes lo detienen", () => A().RecargaCorriente, () => A().AlcanceCorriente),
                S(SpellId.AirBlade, Element.Wind, "Cuchilla de aire", "Cuchilla", SpellAim.Direction, () => $"Búmeran: va {V().AlcanceCuchilla:0} m y vuelve · {V().DanoCuchilla} de daño, un impacto por rival a la ida y otro a la vuelta", () => V().RecargaCuchilla),
                S(SpellId.GaleStep, Element.Wind, "Paso de vendaval", "Paso", SpellAim.Self, () => $"Desplazamiento lateral de {V().DistanciaPaso:0.0} m (hacia donde te mueves) · respeta los obstáculos", () => V().RecargaPaso),
                S(SpellId.Whirlwind, Element.Wind, "Remolino", "Remolino", SpellAim.Ground, () => $"Zona de {V().RadioRemolino:0.0} m durante {V().DuracionRemolino:0.0} s · desvía los proyectiles rivales que entran", () => V().RecargaRemolino, () => V().AlcanceRemolino),
                S(SpellId.Spark, Element.Lightning, "Chispa", "Chispa", SpellAim.Direction, () => $"Disparo muy rápido ({V2(R().VelocidadChispa)} m/s) y preciso · {R().DanoChispa} de daño", () => R().RecargaChispa),
                S(SpellId.ChainLightning, Element.Lightning, "Descarga en cadena", "Descarga", SpellAim.Direction, () => $"Rayo instantáneo de {R().AlcanceDescarga:0} m · {R().DanoDescarga} de daño y salta a otro rival a {R().DistanciaSalto:0.0} m ({R().DanoSalto}) si lo ve", () => R().RecargaDescarga),
                S(SpellId.StormBeacon, Element.Lightning, "Baliza de tormenta", "Baliza", SpellAim.Ground, () => $"Marca el suelo (radio {R().RadioBaliza:0.0} m) y descarga tras {R().AvisoBaliza:0.0} s de aviso · {R().DanoBaliza} de daño", () => R().RecargaBaliza, () => R().AlcanceBaliza),
            };
            return list;
        }

        static string V2(float v) => v.ToString("0");
    }
}
