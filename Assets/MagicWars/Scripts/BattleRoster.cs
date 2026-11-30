using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MagicWars
{
    /// <summary>Quién ocupa un lugar de la batalla.</summary>
    public enum SlotKind { Empty, Keyboard, Pad, Bot }

    /// <summary>Partida rápida (rondas sueltas con revancha) o Copa de la Academia (gana quien llega antes a la meta de victorias).</summary>
    public enum BattleFormat { Quick, Cup }

    /// <summary>Un lugar de la Batalla de magos (J1 a J6).</summary>
    public sealed class BattleSlot
    {
        public SlotKind Kind;
        /// <summary>Mando asignado (solo personas con mando). Se conserva aunque se desconecte: al volver controla al mismo mago.</summary>
        public Gamepad Pad;
        public Element Element = Element.Fire;
        /// <summary>Equipo en el modo por equipos: 0 = ▲ Triángulo, 1 = ■ Cuadrado.</summary>
        public int Team;
        /// <summary>Trío de hechizos equipado (índices de la clase en el orden de los botones); nulo = el recomendado.</summary>
        public int[] Trio;
        /// <summary>Botón que está editando (0 principal, 1 secundario, 2 tercero).</summary>
        public int EditSlot;
        public int[] Loadout => SpellBook.Normalize(Element, Trio);
        /// <summary>Compatibilidad con la versión de dos hechizos: una pareja antigua se convierte en trío.</summary>
        public int Pair { set => Trio = value < 0 ? null : SpellBook.FromPair(Element, value); }
        public bool Human => Kind == SlotKind.Keyboard || Kind == SlotKind.Pad;
        public bool Taken => Kind != SlotKind.Empty;
    }

    /// <summary>
    /// Sala de la Batalla de magos: seis lugares que ocupan personas (como mucho una con teclado y ratón;
    /// cada una de las demás con su propio mando) o bots. El límite de seis cuenta a personas y bots juntos.
    /// Para empezar hace falta al menos una persona y un rival. La sala se conserva entre rondas y revanchas.
    /// </summary>
    public static class BattleRoster
    {
        public const int Size = 6;
        public static readonly BattleSlot[] Slots = NewSlots();

        /// <summary>Colores de J1 a J6: naranja y violeta como en el duelo; verde, amarillo, cian y rosa para J3 a J6.</summary>
        public static readonly Color[] Colors =
        {
            WizardLook.FirstMarker,
            WizardLook.SecondMarker,
            new Color(.36f, .95f, .42f),
            new Color(1, .9f, .22f),
            new Color(.22f, .9f, 1),
            new Color(1, .42f, .7f),
        };

        /// <summary>Puntos de inicio del mapa actual, en el orden en que se reparten (con dos participantes quedan enfrentados).</summary>
        public static Vector3[] Spawns => ArenaMaps.Def.Spawns;
        /// <summary>Puntos de inicio por equipo en el mapa actual: el ▲ Triángulo empieza al sur y el ■ Cuadrado al norte.</summary>
        public static Vector3[][] TeamSpawns => ArenaMaps.Def.TeamSpawns;

        /// <summary>Arena elegida en la sala (en la copa con arenas alternas, la de la primera ronda).</summary>
        public static ArenaMapId Map { get; private set; } = ArenaMapId.Patio;
        /// <summary>Copa: alternar arenas tras cada ronda decidida (un empate repite la arena).</summary>
        public static bool RotateMaps { get; private set; }

        public static void SetMap(ArenaMapId map)
        {
            Map = map;
            Say("Arena: " + ArenaMaps.Name(map));
        }

        public static void ToggleMap() => SetMap(ArenaMaps.Next(Map));
        public static void PreviousMap() => SetMap(ArenaMaps.Previous(Map));

        public static void SetRotateMaps(bool on)
        {
            RotateMaps = on;
            Say(on ? "Copa con arenas alternas: empieza en " + ArenaMaps.Name(Map) : "Toda la copa en " + ArenaMaps.Name(Map));
        }

        /// <summary>Equipos: nombre y emblema distintos por forma (no solo por color).</summary>
        public static readonly string[] TeamNames = { "TRIÁNGULO", "CUADRADO" };
        public static readonly string[] TeamEmblems = { "▲", "■" };
        public static readonly Color[] TeamColors = { new Color(1, .78f, .3f), new Color(.62f, .8f, 1) };
        public static string TeamTag(int team) => TeamEmblems[Mathf.Clamp(team, 0, 1)] + " " + TeamNames[Mathf.Clamp(team, 0, 1)];

        /// <summary>Formato elegido en la sala y meta de la copa (2, 3 o 5 victorias; 3 al empezar).</summary>
        public static BattleFormat Format { get; private set; } = BattleFormat.Quick;
        public static readonly int[] Goals = { 2, 3, 5 };
        public const int DefaultGoal = 3;
        public static int CupGoal { get; private set; } = DefaultGoal;
        public static bool IsCup => Format == BattleFormat.Cup;
        /// <summary>Individual (cada mago por su cuenta) o por equipos (dos equipos).</summary>
        public static bool TeamMode { get; private set; }

        /// <summary>Participante resaltado en la sala (para cambiarlo de equipo; si es un bot, también su elemento o quitarlo); -1 si no hay.</summary>
        public static int Cursor { get; private set; } = -1;
        /// <summary>El resaltado, solo si es un bot.</summary>
        public static int BotCursor => Cursor >= 0 && Slots[Cursor].Kind == SlotKind.Bot ? Cursor : -1;
        /// <summary>Último aviso de la sala (lugar ocupado, sala completa...) y cuándo se dio.</summary>
        public static string Notice { get; private set; } = "";
        public static float NoticeTime { get; private set; } = -10;
        /// <summary>Intentos rechazados (séptimo participante, segundo teclado...), para las pruebas.</summary>
        public static int Rejected { get; private set; }

        static BattleSlot[] NewSlots()
        {
            var slots = new BattleSlot[Size];
            for (int i = 0; i < Size; i++) slots[i] = new BattleSlot();
            return slots;
        }

        public static void Reset()
        {
            foreach (var slot in Slots) { slot.Kind = SlotKind.Empty; slot.Pad = null; slot.Element = Element.Fire; slot.Team = 0; slot.Trio = null; slot.EditSlot = 0; }
            Cursor = -1;
            Format = BattleFormat.Quick;
            CupGoal = DefaultGoal;
            TeamMode = false;
            Map = ArenaMapId.Patio;
            RotateMaps = false;
            Notice = "";
            NoticeTime = -10;
            Rejected = 0;
        }

        public static string Label(int slot) => "J" + (slot + 1);
        public static Color ColorOf(int slot) => Colors[Mathf.Clamp(slot, 0, Size - 1)];

        public static int Count { get { int n = 0; foreach (var s in Slots) if (s.Taken) n++; return n; } }
        public static int Humans { get { int n = 0; foreach (var s in Slots) if (s.Human) n++; return n; } }
        public static int Bots { get { int n = 0; foreach (var s in Slots) if (s.Kind == SlotKind.Bot) n++; return n; } }
        public static int KeyboardSlot { get { for (int i = 0; i < Size; i++) if (Slots[i].Kind == SlotKind.Keyboard) return i; return -1; } }
        public static bool Full => Count >= Size;

        public static int SlotOf(Gamepad pad)
        {
            if (pad == null) return -1;
            for (int i = 0; i < Size; i++) if (Slots[i].Kind == SlotKind.Pad && Slots[i].Pad == pad) return i;
            return -1;
        }

        static int FirstFree() { for (int i = 0; i < Size; i++) if (!Slots[i].Taken) return i; return -1; }

        static void Say(string text, bool rejected = false)
        {
            Notice = text;
            NoticeTime = Time.unscaledTime;
            if (rejected) Rejected++;
        }

        /// <summary>Lugar de una persona con mando cuyo mando está desconectado (-1 si no hay ninguno).</summary>
        public static int MissingSlot
        {
            get
            {
                for (int i = 0; i < Size; i++)
                    if (Slots[i].Kind == SlotKind.Pad && !LocalPlayers.Connected(Slots[i].Pad)) return i;
                return -1;
            }
        }
        public static bool Missing => MissingSlot >= 0;

        /// <summary>Por qué no se puede empezar todavía (vacío si se puede).</summary>
        public static string StartProblem =>
            Humans == 0 ? "Falta al menos una persona (teclado o mando)" :
            Count < 2 ? "Falta un rival: añade un bot o que se una otra persona" :
            TeamMode && (TeamSize(0) == 0 || TeamSize(1) == 0) ? "Cada equipo necesita al menos un participante" :
            Missing ? Label(MissingSlot) + " no tiene mando conectado" : "";

        // ---------- Formato y equipos ----------

        public static int TeamSize(int team) { int n = 0; foreach (var s in Slots) if (s.Taken && s.Team == team) n++; return n; }
        static int TeamHumans(int team) { int n = 0; foreach (var s in Slots) if (s.Human && s.Team == team) n++; return n; }
        /// <summary>Equipo con menos participantes (en empate, el ▲ Triángulo).</summary>
        static int SmallerTeam() => TeamSize(1) < TeamSize(0) ? 1 : 0;

        public static void SetFormat(BattleFormat format, int goal = 0)
        {
            Format = format;
            if (goal > 0) CupGoal = Mathf.Clamp(goal, 1, 9);
            Say(IsCup ? "Copa de la Academia a " + CupGoal + " victorias" : "Partida rápida");
        }

        /// <summary>Partida rápida ↔ Copa (F en el teclado, Select en el mando). La copa conserva la meta elegida (3 al principio).</summary>
        public static void ToggleFormat() => SetFormat(IsCup ? BattleFormat.Quick : BattleFormat.Cup);

        /// <summary>Meta de la copa: 2 → 3 → 5 → 2 (V en el teclado, L3 en el mando). Elegir meta activa la copa.</summary>
        public static void CycleGoal()
        {
            int i = System.Array.IndexOf(Goals, CupGoal);
            SetFormat(BattleFormat.Cup, Goals[(i + 1 + Goals.Length) % Goals.Length]);
        }

        /// <summary>Activa o quita los equipos. Al activarlos se reparte de forma equilibrada.</summary>
        public static void SetTeamMode(bool on)
        {
            TeamMode = on;
            if (on) Balance();
            else Say("Modo individual: cada mago por su cuenta");
        }

        /// <summary>
        /// Reparto equilibrado: las personas se alternan entre los dos equipos y los bots completan el más pequeño.
        /// Con seis participantes queda un 3 contra 3; tú y dos bots contra tres bots, por ejemplo.
        /// </summary>
        public static void Balance()
        {
            foreach (var s in Slots) s.Team = -1;
            int next = 0;
            foreach (var s in Slots) if (s.Human) { s.Team = next; next = 1 - next; }
            foreach (var s in Slots)
                if (s.Kind == SlotKind.Bot)
                {
                    int a = 0, b = 0;
                    foreach (var o in Slots) if (o.Taken && o.Team == 0) a++; else if (o.Taken && o.Team == 1) b++;
                    s.Team = b < a ? 1 : 0;
                }
            foreach (var s in Slots) if (s.Team < 0) s.Team = 0;
            Say($"Equipos repartidos: {TeamTag(0)} {TeamSize(0)} contra {TeamTag(1)} {TeamSize(1)}");
        }

        public static void SetTeam(int slot, int team)
        {
            if (slot < 0 || slot >= Size || !Slots[slot].Taken) return;
            Slots[slot].Team = Mathf.Clamp(team, 0, 1);
            Say(Label(slot) + " pasa al equipo " + TeamTag(Slots[slot].Team));
        }

        public static void ToggleTeam(int slot)
        {
            if (slot < 0 || slot >= Size || !Slots[slot].Taken) return;
            SetTeam(slot, 1 - Slots[slot].Team);
        }

        /// <summary>Bando de combate de un lugar: su equipo en el modo por equipos o uno propio en el individual.</summary>
        public static int CombatTeam(int slot) => TeamMode ? 100 + Slots[slot].Team : Team(slot);

        /// <summary>¿Son aliados (mismo equipo en el modo por equipos)?</summary>
        public static bool Allies(int a, int b) => TeamMode && a >= 0 && b >= 0 && a != b && Slots[a].Team == Slots[b].Team;
        public static bool CanStart => StartProblem.Length == 0;

        /// <summary>La persona de teclado y ratón ocupa el primer lugar libre. Solo puede haber una.</summary>
        public static int JoinKeyboard()
        {
            if (KeyboardSlot >= 0) { Say("Ya hay una persona con teclado y ratón (" + Label(KeyboardSlot) + "): las demás usan mando", true); return -1; }
            int slot = FirstFree();
            if (slot < 0) { Say("La batalla está completa: 6 de 6 lugares", true); return -1; }
            Slots[slot].Team = SmallerTeam();
            Slots[slot].Trio = null;
            Slots[slot].EditSlot = 0;
            Slots[slot].Kind = SlotKind.Keyboard;
            Slots[slot].Pad = null;
            Say(Label(slot) + " se une con teclado y ratón" + (TeamMode ? " · equipo " + TeamTag(Slots[slot].Team) : ""));
            ArenaAudio.PlayUi(Sfx.Ready, .8f);
            return slot;
        }

        /// <summary>Una persona se une con su mando. Un mando nunca ocupa dos lugares.</summary>
        public static int JoinPad(Gamepad pad)
        {
            if (!LocalPlayers.Connected(pad)) return -1;
            int own = SlotOf(pad);
            if (own >= 0) return own;
            int slot = FirstFree();
            if (slot < 0) { Say("La batalla está completa: 6 de 6 lugares", true); return -1; }
            Slots[slot].Team = SmallerTeam();
            Slots[slot].Trio = null;
            Slots[slot].EditSlot = 0;
            Slots[slot].Kind = SlotKind.Pad;
            Slots[slot].Pad = pad;
            Say(Label(slot) + " se une con " + pad.displayName + (TeamMode ? " · equipo " + TeamTag(Slots[slot].Team) : ""));
            ArenaAudio.PlayUi(Sfx.Ready, .8f);
            return slot;
        }

        /// <summary>Un mando sin lugar sustituye al mando desconectado de una persona (conserva su mago).</summary>
        public static int Reclaim(Gamepad pad)
        {
            if (!LocalPlayers.Connected(pad) || SlotOf(pad) >= 0) return -1;
            int slot = MissingSlot;
            if (slot < 0) return -1;
            Slots[slot].Pad = pad;
            Say(Label(slot) + " sigue con " + pad.displayName);
            return slot;
        }

        public static bool Leave(int slot)
        {
            if (slot < 0 || slot >= Size || !Slots[slot].Human) return false;
            Say(Label(slot) + " deja su lugar");
            Slots[slot].Kind = SlotKind.Empty;
            Slots[slot].Pad = null;
            if (Cursor == slot) Cursor = -1;
            return true;
        }

        /// <summary>Añade un bot en el primer lugar libre. Por defecto alterna fuego, hielo y agua.</summary>
        public static int AddBot(Element? element = null) => AddBotAt(FirstFree(), element);

        /// <summary>Añade un bot en un lugar concreto (clic en «+ Bot» de un lugar libre).</summary>
        public static int AddBotAt(int slot, Element? element = null)
        {
            if (slot < 0 || slot >= Size || Slots[slot].Taken)
            {
                if (Full) Say("La batalla está completa: 6 de 6 lugares", true);
                return -1;
            }
            int before = Bots;
            Slots[slot].Team = SmallerTeam();
            Slots[slot].Trio = null;
            Slots[slot].EditSlot = 0;
            Slots[slot].Kind = SlotKind.Bot;
            Slots[slot].Pad = null;
            Slots[slot].Element = element ?? ArenaSession.Selectable[before % ArenaSession.Selectable.Length];
            Cursor = slot;
            Say("Bot añadido en " + Label(slot) + (TeamMode ? " · equipo " + TeamTag(Slots[slot].Team) : ""));
            ArenaAudio.PlayUi(Sfx.Ready, .8f);
            return slot;
        }

        public static bool RemoveBot(int slot)
        {
            if (slot < 0 || slot >= Size || Slots[slot].Kind != SlotKind.Bot) return false;
            Slots[slot].Kind = SlotKind.Empty;
            Say("Bot de " + Label(slot) + " quitado");
            if (Cursor == slot) MoveCursor(1);
            if (Cursor == slot) Cursor = -1;
            return true;
        }

        /// <summary>Cambia la clase; la pareja de hechizos vuelve a la predeterminada de la nueva clase.</summary>
        public static void SetElement(int slot, Element element)
        {
            if (slot < 0 || slot >= Size || !Slots[slot].Taken) return;
            if (Slots[slot].Element != element) { Slots[slot].Trio = null; Slots[slot].EditSlot = 0; }
            Slots[slot].Element = element;
        }

        static bool Valid(int slot) => slot >= 0 && slot < Size && Slots[slot].Taken;

        /// <summary>Hechizo siguiente (+1) o anterior (-1) de la clase en el botón que se está editando (si ya iba en otro botón, se intercambian).</summary>
        public static void StepSpell(int slot, int direction)
        {
            if (!Valid(slot)) return;
            var s = Slots[slot];
            s.Trio = SpellBook.StepSlot(s.Element, s.Trio, s.EditSlot, direction);
            Say(Label(slot) + " · botón " + (s.EditSlot + 1) + ": " + SpellBook.Get(SpellBook.SlotSpell(s.Element, s.Trio, s.EditSlot)).Name);
        }

        /// <summary>Pasa a editar el botón siguiente (+1) o anterior (-1).</summary>
        public static void StepEditSlot(int slot, int direction)
        {
            if (!Valid(slot)) return;
            var s = Slots[slot];
            s.EditSlot = (s.EditSlot + direction % SpellBook.Slots + SpellBook.Slots) % SpellBook.Slots;
        }

        /// <summary>Pone el hechizo <paramref name="index"/> de su clase en el botón <paramref name="button"/> (0, 1 o 2).</summary>
        public static void SetSpell(int slot, int button, int index)
        {
            if (!Valid(slot)) return;
            var s = Slots[slot];
            s.Trio = SpellBook.SetSlot(s.Element, s.Trio, button, index);
            s.EditSlot = Mathf.Clamp(button, 0, SpellBook.Slots - 1);
            Say(Label(slot) + ": " + SpellBook.TrioName(s.Element, s.Trio));
        }

        /// <summary>Vuelve al trío recomendado de su clase.</summary>
        public static void RecommendTrio(int slot)
        {
            if (!Valid(slot)) return;
            Slots[slot].Trio = null;
            Say(Label(slot) + ": trío recomendado (" + SpellBook.TrioName(Slots[slot].Element, null) + ")");
        }

        public static void RandomizeTrio(int slot)
        {
            if (!Valid(slot)) return;
            var s = Slots[slot];
            s.Trio = SpellBook.RandomTrio(s.Element);
            Say(Label(slot) + ": hechizos aleatorios - " + SpellBook.TrioName(s.Element, s.Trio));
            ArenaAudio.PlayUi(Sfx.Ready, .6f);
        }

        public static void StepElement(int slot, int direction)
        {
            if (slot < 0 || slot >= Size || !Slots[slot].Taken || direction == 0) return;
            SetElement(slot, ArenaSession.Step(Slots[slot].Element, direction));
        }

        /// <summary>Cambia de elemento dando la vuelta (para los bots).</summary>
        public static void CycleElement(int slot, int direction)
        {
            if (slot < 0 || slot >= Size || !Slots[slot].Taken || direction == 0) return;
            var list = ArenaSession.Selectable;
            int i = System.Array.IndexOf(list, Slots[slot].Element);
            SetElement(slot, list[((i < 0 ? 0 : i) + direction + list.Length) % list.Length]);
        }

        /// <summary>Resalta el participante siguiente (+1) o anterior (-1): personas y bots.</summary>
        public static void MoveCursor(int direction)
        {
            var taken = new List<int>();
            for (int i = 0; i < Size; i++) if (Slots[i].Taken) taken.Add(i);
            if (taken.Count == 0) { Cursor = -1; return; }
            int at = taken.IndexOf(Cursor);
            Cursor = at < 0 ? taken[direction < 0 ? taken.Count - 1 : 0] : taken[(at + (direction < 0 ? -1 : 1) + taken.Count) % taken.Count];
        }

        public static void MoveBotCursor(int direction) => MoveCursor(direction);

        public static void Select(int slot) { if (slot < 0) Cursor = -1; else if (slot < Size && Slots[slot].Taken) Cursor = slot; }
        public static void SelectBot(int slot) => Select(slot);

        /// <summary>En la sala, un lugar cuyo mando se desconecta queda libre (en combate se conserva y la ronda se detiene).</summary>
        public static void DropDisconnected()
        {
            for (int i = 0; i < Size; i++)
                if (Slots[i].Kind == SlotKind.Pad && !LocalPlayers.Connected(Slots[i].Pad))
                {
                    Say(Label(i) + ": mando desconectado, el lugar queda libre");
                    Slots[i].Kind = SlotKind.Empty;
                    Slots[i].Pad = null;
                }
        }

        public static string DeviceLabel(int slot)
        {
            var s = Slots[slot];
            switch (s.Kind)
            {
                case SlotKind.Keyboard: return "Teclado y ratón";
                case SlotKind.Pad: return LocalPlayers.Connected(s.Pad) ? "Mando · " + s.Pad.displayName : "MANDO DESCONECTADO";
                case SlotKind.Bot: return "Bot (computadora)";
                default: return "Libre";
            }
        }

        public static string KindTag(int slot)
        {
            switch (Slots[slot].Kind)
            {
                case SlotKind.Keyboard: return "TECLADO";
                case SlotKind.Pad: return "MANDO";
                case SlotKind.Bot: return "BOT";
                default: return "LIBRE";
            }
        }

        /// <summary>Equipo propio de cada lugar: todos contra todos.</summary>
        public static int Team(int slot) => 10 + slot;
    }
}
