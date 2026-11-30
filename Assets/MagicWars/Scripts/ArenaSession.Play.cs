using UnityEngine;
using UnityEngine.InputSystem;

namespace MagicWars
{
    /// <summary>
    /// Recorrido del rediseño: menú de cuatro opciones (Jugar, Magos y hechizos, Ajustes, Salir), una sola sala de partida con
    /// Batalla y Copa como formatos, la pantalla «Elige tu mago» (cada persona con su teclado o mando) y el resultado con los
    /// detalles aparte. El entrenamiento, los duelos y las Pruebas de la Academia ya no aparecen en la navegación; siguen dentro
    /// del juego solo para las pruebas automáticas, que activan <see cref="Legacy"/>.
    /// </summary>
    public sealed partial class ArenaSession
    {
        /// <summary>Solo pruebas automáticas antiguas: menú de ocho modos, atajos 1 a 8 y la sala que empieza sin elegir mago.</summary>
        public static bool Legacy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetLegacy() => Legacy = false;

        /// <summary>Opciones del menú: Jugar, Magos y hechizos, Ajustes y (en el ejecutable) Salir.</summary>
        public const int PlayIndex = 0, CodexIndex = 1, PlaySettingsIndex = 2, QuitIndex = 3;

        /// <summary>Pantalla «Elige tu mago» (entre la sala y el combate).</summary>
        public bool MagePickOpen { get; private set; }
        /// <summary>Quién ha confirmado su mago (por lugar de la sala).</summary>
        public readonly bool[] PickReady = new bool[6];
        /// <summary>Resultado: la vista secundaria con las cifras de cada mago.</summary>
        public bool ResultDetails { get; private set; }

        public void ToggleResultDetails() { ResultDetails = !ResultDetails; ArenaAudio.PlayUi(Sfx.Ready, .6f); }

        /// <summary>«Jugar»: la sala con quien la abrió ya dentro y, si está solo, un bot de otra clase. Formato inicial: Batalla.</summary>
        public void OpenPlay(Gamepad pad = null)
        {
            if (BattleRoster.Humans == 0)
            {
                if (pad != null) BattleRoster.JoinPad(pad); else BattleRoster.JoinKeyboard();
            }
            if (BattleRoster.Count < 2)
            {
                int me = pad != null ? BattleRoster.SlotOf(pad) : BattleRoster.KeyboardSlot;
                var mine = me >= 0 ? BattleRoster.Slots[me].Element : Element.Fire;
                BattleRoster.AddBot(mine == Element.Ice ? Element.Fire : Element.Ice);
            }
            BattleRoster.Select(-1);
            OpenBattleLobby();
        }

        /// <summary>Magos y hechizos: las ocho clases y la ficha de cada hechizo (el Grimorio, sin «Probar»).</summary>
        public void OpenCodex() { MenuSelection = CodexIndex; OpenGrimoire(); }

        /// <summary>De la sala a «Elige tu mago» (si la sala puede empezar).</summary>
        public bool OpenMagePick()
        {
            if (!BattleRoster.CanStart) { ArenaAudio.PlayUi(Sfx.Denied, .7f); return false; }
            for (int i = 0; i < PickReady.Length; i++) PickReady[i] = false;
            BattleLobbyOpen = false;
            MagePickOpen = true;
            ApplyCombatState();
            return true;
        }

        public void BackToLobbyFromPick()
        {
            MagePickOpen = false;
            OpenBattleLobby();
        }

        /// <summary>Confirma (o deshace) el mago de un lugar. Con todas las personas listas, empieza la partida.</summary>
        public void TogglePickReady(int slot)
        {
            if (!MagePickOpen || slot < 0 || slot >= PickReady.Length || !BattleRoster.Slots[slot].Human) return;
            PickReady[slot] = !PickReady[slot];
            ArenaAudio.PlayUi(PickReady[slot] ? Sfx.Ready : Sfx.Denied, .8f);
            if (AllPicked) { MagePickOpen = false; StartBattle(); }
        }

        public bool AllPicked
        {
            get
            {
                int humans = 0;
                for (int i = 0; i < BattleRoster.Slots.Length; i++)
                {
                    if (!BattleRoster.Slots[i].Human) continue;
                    humans++;
                    if (!PickReady[i]) return false;
                }
                return humans > 0;
            }
        }

        public void RandomizePickSpells(int slot)
        {
            if (!MagePickOpen || slot < 0 || slot >= BattleRoster.Size || !BattleRoster.Slots[slot].Taken) return;
            BattleRoster.RandomizeTrio(slot);
            Unready(slot);
        }

        void Unready(int slot) { if (slot >= 0 && slot < PickReady.Length) PickReady[slot] = false; }

        /// <summary>
        /// Elige tu mago. Teclado: ← / → (A / D) clase, ↑ / ↓ (W / S) o Tab el botón, Z / C su hechizo, H trío recomendado, Enter listo,
        /// Esc vuelve a la sala. Mando: cruceta ◄ ► clase, ▲ ▼ botón, stick derecho ◄ ► o LB / RB hechizo, Y recomendado, A listo,
        /// B deshace o vuelve a la sala.
        /// </summary>
        void HandleMagePick(Keyboard keys)
        {
            int own = BattleRoster.KeyboardSlot;
            foreach (var k in LobbyKeyboards())
            {
                if (k.escapeKey.wasPressedThisFrame) { if (own >= 0 && PickReady[own]) Unready(own); else { BackToLobbyFromPick(); return; } }
                if (own < 0) continue;
                bool changed = false;
                if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) { BattleRoster.StepElement(own, -1); changed = true; }
                if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) { BattleRoster.StepElement(own, 1); changed = true; }
                if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) BattleRoster.StepEditSlot(own, -1);
                if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame || k.tabKey.wasPressedThisFrame) BattleRoster.StepEditSlot(own, k.shiftKey.isPressed ? -1 : 1);
                if (k.zKey.wasPressedThisFrame || k.qKey.wasPressedThisFrame) { BattleRoster.StepSpell(own, -1); changed = true; }
                if (k.cKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame) { BattleRoster.StepSpell(own, 1); changed = true; }
                if (k.rKey.wasPressedThisFrame) { RandomizePickSpells(own); changed = true; }
                if (k.hKey.wasPressedThisFrame) { BattleRoster.RecommendTrio(own); changed = true; }
                if (changed) Unready(own);
                if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) { TogglePickReady(own); if (!MagePickOpen) return; }
            }
            if (!PadsInMenu && MenuPadOnly == null) return;
            foreach (var pad in Gamepad.all)
            {
                if (MenuPadOnly != null && pad != MenuPadOnly && BattleRoster.SlotOf(pad) < 0) continue;
                int slot = BattleRoster.SlotOf(pad);
                if (slot < 0) continue;
                bool changed = false;
                if (pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame) { BattleRoster.StepElement(slot, -1); changed = true; }
                if (pad.dpad.right.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame) { BattleRoster.StepElement(slot, 1); changed = true; }
                if (pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame) BattleRoster.StepEditSlot(slot, -1);
                if (pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame) BattleRoster.StepEditSlot(slot, 1);
                if (pad.rightStick.left.wasPressedThisFrame || pad.leftShoulder.wasPressedThisFrame) { BattleRoster.StepSpell(slot, -1); changed = true; }
                if (pad.rightStick.right.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame) { BattleRoster.StepSpell(slot, 1); changed = true; }
                if (pad.buttonWest.wasPressedThisFrame) { RandomizePickSpells(slot); changed = true; }
                if (pad.buttonNorth.wasPressedThisFrame) { BattleRoster.RecommendTrio(slot); changed = true; }
                if (changed) Unready(slot);
                if (pad.buttonEast.wasPressedThisFrame) { if (PickReady[slot]) Unready(slot); else { BackToLobbyFromPick(); return; } }
                if (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame) { TogglePickReady(slot); if (!MagePickOpen) return; }
            }
        }

        /// <summary>Menú del rediseño con el teclado: ↑ / ↓ (W / S) elige, Enter o Espacio entra. Sin atajos numéricos.</summary>
        void HandlePlayMenuKeys(Keyboard keys)
        {
            if (keys.upArrowKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame) MenuSelection = (MenuSelection + MenuCount - 1) % MenuCount;
            if (keys.downArrowKey.wasPressedThisFrame || keys.sKey.wasPressedThisFrame) MenuSelection = (MenuSelection + 1) % MenuCount;
            if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame) SelectMenu(MenuSelection);
        }
    }
}
