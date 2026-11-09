using UnityEngine;
using UnityEngine.InputSystem;

namespace MagicWars
{
    /// <summary>Asignación explícita de dispositivos. Un mando nunca controla a dos jugadores.</summary>
    public static class LocalPlayers
    {
        public static bool TwoPads { get; private set; }
        public static Gamepad First { get; private set; }
        public static Gamepad Second { get; private set; }
        public static Gamepad SoloPad;
        /// <summary>Duelo local: botón que edita cada jugador (0, 1 o 2) y si ya ha confirmado su clase y sus hechizos.</summary>
        public static readonly int[] EditSlot = { 0, 0 };
        public static readonly bool[] Confirmed = { false, false };
        public static bool SoloUsesPad;
        public static bool Connected(Gamepad pad) => pad != null && pad.added && pad.enabled;
        public static bool Ready => (!TwoPads || Connected(First)) && Connected(Second);
        public static bool Missing => !Ready;
        public static Gamepad GetPad(int slot) => slot == 1 ? First : Second;
        public static bool UsesPad(int slot) => slot == 2 || TwoPads;
        public static string Label(int slot) => slot == 1 && !TwoPads ? "Teclado + ratón" :
            Connected(GetPad(slot)) ? GetPad(slot).displayName : "Pulsa A / Cruz en un mando";

        public static void Begin(bool twoPads = false)
        {
            TwoPads = twoPads;
            First = Second = null;
            EditSlot[0] = EditSlot[1] = 0;
            Confirmed[0] = Confirmed[1] = false;
        }
        public static void Reset()
        {
            Begin(); SoloPad = null; SoloUsesPad = false;
        }
        public static bool Join(Gamepad pad)
        {
            if (!Connected(pad) || pad == First || pad == Second) return false;
            if (TwoPads && !Connected(First)) { First = pad; return true; }
            if (!Connected(Second)) { Second = pad; return true; }
            return false;
        }
        public static void PollJoin()
        {
            foreach (var pad in Gamepad.all)
                if (pad.buttonSouth.wasPressedThisFrame) Join(pad);
        }
        public static bool StartPressed()
        {
            return Connected(First) && First.startButton.wasPressedThisFrame ||
                Connected(Second) && Second.startButton.wasPressedThisFrame;
        }
        public static bool RematchPressed()
        {
            return Connected(First) && First.buttonSouth.wasPressedThisFrame ||
                Connected(Second) && Second.buttonSouth.wasPressedThisFrame;
        }
    }
}
