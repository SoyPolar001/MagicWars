using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MagicWars
{
    /// <summary>Quién ocupa un lugar de la batalla.</summary>
    public enum SlotKind { Empty, Keyboard, Pad, Bot }

    /// <summary>Un lugar de la Batalla de magos (J1 a J6).</summary>
    public sealed class BattleSlot
    {
        public SlotKind Kind;
        /// <summary>Mando asignado (solo personas con mando). Se conserva aunque se desconecte: al volver controla al mismo mago.</summary>
        public Gamepad Pad;
        public Element Element = Element.Fire;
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

        /// <summary>Puntos de inicio, en el orden en que se reparten: con dos participantes quedan enfrentados (sur y norte).</summary>
        public static readonly Vector3[] Spawns =
        {
            new Vector3(0, 0, -6.8f),
            new Vector3(0, 0, 7.1f),
            new Vector3(-8.2f, 0, -4.6f),
            new Vector3(8.2f, 0, 4.4f),
            new Vector3(8.2f, 0, -4.6f),
            new Vector3(-8.2f, 0, 4.4f),
        };

        /// <summary>Bot resaltado en la sala (para cambiar su elemento o quitarlo con teclado o mando); -1 si no hay.</summary>
        public static int BotCursor { get; private set; } = -1;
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
            foreach (var slot in Slots) { slot.Kind = SlotKind.Empty; slot.Pad = null; slot.Element = Element.Fire; }
            BotCursor = -1;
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
            Missing ? Label(MissingSlot) + " no tiene mando conectado" : "";
        public static bool CanStart => StartProblem.Length == 0;

        /// <summary>La persona de teclado y ratón ocupa el primer lugar libre. Solo puede haber una.</summary>
        public static int JoinKeyboard()
        {
            if (KeyboardSlot >= 0) { Say("Ya hay una persona con teclado y ratón (" + Label(KeyboardSlot) + "): las demás usan mando", true); return -1; }
            int slot = FirstFree();
            if (slot < 0) { Say("La batalla está completa: 6 de 6 lugares", true); return -1; }
            Slots[slot].Kind = SlotKind.Keyboard;
            Slots[slot].Pad = null;
            Say(Label(slot) + " se une con teclado y ratón");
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
            Slots[slot].Kind = SlotKind.Pad;
            Slots[slot].Pad = pad;
            Say(Label(slot) + " se une con " + pad.displayName);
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
            Slots[slot].Kind = SlotKind.Bot;
            Slots[slot].Pad = null;
            Slots[slot].Element = element ?? ArenaSession.Selectable[before % ArenaSession.Selectable.Length];
            BotCursor = slot;
            Say("Bot añadido en " + Label(slot));
            ArenaAudio.PlayUi(Sfx.Ready, .8f);
            return slot;
        }

        public static bool RemoveBot(int slot)
        {
            if (slot < 0 || slot >= Size || Slots[slot].Kind != SlotKind.Bot) return false;
            Slots[slot].Kind = SlotKind.Empty;
            Say("Bot de " + Label(slot) + " quitado");
            if (BotCursor == slot) MoveBotCursor(1);
            if (BotCursor == slot) BotCursor = -1;
            return true;
        }

        public static void SetElement(int slot, Element element)
        {
            if (slot < 0 || slot >= Size || !Slots[slot].Taken) return;
            Slots[slot].Element = element;
        }

        public static void StepElement(int slot, int direction)
        {
            if (slot < 0 || slot >= Size || !Slots[slot].Taken || direction == 0) return;
            Slots[slot].Element = ArenaSession.Step(Slots[slot].Element, direction);
        }

        /// <summary>Cambia de elemento dando la vuelta (para los bots).</summary>
        public static void CycleElement(int slot, int direction)
        {
            if (slot < 0 || slot >= Size || !Slots[slot].Taken || direction == 0) return;
            var list = ArenaSession.Selectable;
            int i = System.Array.IndexOf(list, Slots[slot].Element);
            Slots[slot].Element = list[((i < 0 ? 0 : i) + direction + list.Length) % list.Length];
        }

        /// <summary>Resalta el bot siguiente (+1) o anterior (-1).</summary>
        public static void MoveBotCursor(int direction)
        {
            var bots = new List<int>();
            for (int i = 0; i < Size; i++) if (Slots[i].Kind == SlotKind.Bot) bots.Add(i);
            if (bots.Count == 0) { BotCursor = -1; return; }
            int at = bots.IndexOf(BotCursor);
            BotCursor = at < 0 ? bots[direction < 0 ? bots.Count - 1 : 0] : bots[(at + (direction < 0 ? -1 : 1) + bots.Count) % bots.Count];
        }

        public static void SelectBot(int slot) { if (slot >= 0 && slot < Size && Slots[slot].Kind == SlotKind.Bot) BotCursor = slot; }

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
