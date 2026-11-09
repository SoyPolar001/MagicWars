using System;
using System.Collections.Generic;
using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Duelo de práctica personalizado: clase, trío y arena del rival de la computadora. Por defecto es el duelo clásico
    /// (mago de Fuego con su trío recomendado en el Patio de las Brasas). Se conserva en la revancha y al cambiar de lado.
    /// Tu clase y tu trío siguen en <see cref="ArenaWorld.ChosenElements"/>[0] y <see cref="ArenaWorld.ChosenTrios"/>[0].
    /// </summary>
    public static class DuelSetup
    {
        public static Element RivalElement = Element.Fire;
        /// <summary>Trío del rival (nulo = el recomendado de su clase).</summary>
        public static int[] RivalTrio;
        public static ArenaMapId Map = ArenaMapId.Patio;
        /// <summary>Botón del trío del rival que se está editando.</summary>
        public static int EditSlot;
        /// <summary>Fila resaltada en la pantalla del rival (ver <see cref="Row"/>).</summary>
        public static int Focus;
        /// <summary>Veces que se ha cambiado de lado (para el informe y las pruebas).</summary>
        public static int Swaps { get; private set; }

        public enum Row { PlayNow, RivalClass, RivalTrio, Arena, Start }
        public const int RowCount = 5;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { SetClassic(); Focus = 0; Swaps = 0; }

        /// <summary>¿Es el duelo de siempre (Fuego con su trío recomendado en el Patio)?</summary>
        public static bool Classic => RivalElement == Element.Fire && SpellBook.IsDefault(Element.Fire, RivalTrio) && Map == ArenaMapId.Patio;

        public static void SetClassic()
        {
            RivalElement = Element.Fire;
            RivalTrio = null;
            Map = ArenaMapId.Patio;
            EditSlot = 0;
        }

        public static void SetRivalElement(Element element)
        {
            if (element != RivalElement) { RivalTrio = null; EditSlot = 0; }
            RivalElement = element;
        }

        public static void StepRivalElement(int direction)
        {
            var list = ArenaSession.Selectable;
            int i = Array.IndexOf(list, RivalElement);
            SetRivalElement(list[((i < 0 ? 0 : i) + direction % list.Length + list.Length) % list.Length]);
        }

        public static void StepRivalSpell(int direction) => RivalTrio = SpellBook.StepSlot(RivalElement, RivalTrio, EditSlot, direction);
        public static void SetRivalSpell(int slot, int index) { RivalTrio = SpellBook.SetSlot(RivalElement, RivalTrio, slot, index); EditSlot = Mathf.Clamp(slot, 0, SpellBook.Slots - 1); }
        public static void StepEditSlot(int direction) => EditSlot = (EditSlot + direction % SpellBook.Slots + SpellBook.Slots) % SpellBook.Slots;
        public static void ToggleMap() => Map = ArenaMaps.Next(Map);

        /// <summary>Rival al azar: clase, tres ataques distintos en cualquier orden y arena.</summary>
        public static void Randomize(System.Random random = null)
        {
            random ??= new System.Random();
            var list = ArenaSession.Selectable;
            RivalElement = list[random.Next(list.Length)];
            int n = SpellBook.Count(RivalElement);
            var pool = new List<int>();
            for (int i = 0; i < n; i++) pool.Add(i);
            var trio = new int[SpellBook.Slots];
            for (int s = 0; s < trio.Length; s++) { int k = random.Next(pool.Count); trio[s] = pool[k]; pool.RemoveAt(k); }
            RivalTrio = trio;
            Map = ArenaMaps.All[random.Next(ArenaMaps.All.Length)];
            EditSlot = 0;
        }

        /// <summary>Cambiar de lado: intercambia las clases y los tríos completos (con el orden de los botones). La arena no cambia.</summary>
        public static void SwapSides()
        {
            var myElement = ArenaWorld.ChosenElements[0];
            var myTrio = ArenaWorld.ChosenTrios[0];
            ArenaWorld.ChosenElements[0] = RivalElement;
            ArenaWorld.ChosenTrios[0] = RivalTrio == null ? null : (int[])RivalTrio.Clone();
            RivalElement = myElement;
            RivalTrio = myTrio == null ? null : (int[])myTrio.Clone();
            EditSlot = 0;
            Swaps++;
        }

        public static string Describe(Element element, int[] trio) => ElementSettings.Name(element) + " · " + SpellBook.TrioName(element, trio);
    }

    /// <summary>Un lanzamiento: quién lo lanzó, qué hechizo y cuánta vida quitó a sus rivales (con todos sus golpes, aunque lleguen tarde).</summary>
    public sealed class CastRecord
    {
        public Wizard Caster;
        public SpellId Spell;
        public int Slot;
        public int Damage;
        public int Strikes;
        public bool Hit => Damage > 0;
    }

    /// <summary>
    /// Registro de daño por lanzamiento (resultados del duelo). Cada lanzamiento crea un <see cref="CastRecord"/>; todo lo que nace de él
    /// (proyectiles, zonas, ascuas, fragmentos, flores, vainas…) lo recuerda y lo declara como <see cref="Current"/> mientras hace daño.
    /// Así un tornado que golpea tres veces es un lanzamiento acertado con el daño de los tres pulsos, y una vaina que estalla después de
    /// otro hechizo suma su daño a la vaina (no al disparo que la hizo estallar). Se vacía al empezar cada ronda.
    /// </summary>
    public static class CastLedger
    {
        public static readonly List<CastRecord> Records = new List<CastRecord>();
        /// <summary>Lanzamiento al que se atribuye el daño que se haga ahora mismo (nulo si no viene de un lanzamiento).</summary>
        public static CastRecord Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset() { Records.Clear(); Current = null; }

        public static CastRecord Begin(Wizard caster, int slot)
        {
            var r = new CastRecord { Caster = caster, Slot = slot, Spell = caster && caster.Kit ? caster.Kit.SlotSpell(slot) : SpellId.Fireball };
            Records.Add(r);
            return r;
        }

        /// <summary>El lanzamiento no salió (sin recarga gastada): no cuenta.</summary>
        public static void Discard(CastRecord r) { if (r != null) Records.Remove(r); }

        public readonly struct Scope : IDisposable
        {
            readonly CastRecord previous;
            public Scope(CastRecord record) { previous = Current; Current = record; }
            public void Dispose() { Current = previous; }
        }

        /// <summary>Atribuye a <paramref name="record"/> el daño que se haga dentro del bloque <c>using</c>.</summary>
        public static Scope As(CastRecord record) => new Scope(record);

        /// <summary>Un mago perdió vida: se suma al lanzamiento en curso si es de un rival.</summary>
        public static void Damage(Wizard victim, int amount)
        {
            var r = Current;
            if (r == null || amount <= 0 || !r.Caster || r.Caster == victim || victim && r.Caster.Team == victim.Team) return;
            r.Damage += amount;
            r.Strikes++;
        }

        /// <summary>Lanzamientos, lanzamientos que acertaron y vida quitada de un hechizo de un mago en esta ronda.</summary>
        public static (int casts, int hits, int damage) Stats(Wizard caster, SpellId spell)
        {
            int casts = 0, hits = 0, damage = 0;
            foreach (var r in Records)
            {
                if (r.Caster != caster || r.Spell != spell) continue;
                casts++;
                if (r.Hit) hits++;
                damage += r.Damage;
            }
            return (casts, hits, damage);
        }
    }
}
