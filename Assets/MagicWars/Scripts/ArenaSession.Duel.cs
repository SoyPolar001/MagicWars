using UnityEngine;
using UnityEngine.InputSystem;

namespace MagicWars
{
    /// <summary>
    /// Duelo de práctica personalizado: después de tu clase y tu trío, la pantalla del rival (clase, trío y arena; «Jugar ya» para el
    /// duelo clásico y «Rival al azar»), y en el resultado «Revancha», «Cambiar de lado» y «Editar duelo».
    /// </summary>
    public sealed partial class ArenaSession
    {
        /// <summary>Pantalla del rival del duelo de práctica.</summary>
        public bool RivalSelectOpen { get; private set; }

        /// <summary>¿Hay un duelo de práctica (contra la computadora) en pantalla?</summary>
        public bool IsPracticeDuel => Mode == ArenaMode.Duel;

        public void OpenRivalSelect()
        {
            SetPaused(false);
            MenuOpen = ClassSelectOpen = LobbyOpen = BattleLobbyOpen = SettingsOpen = GrimoireOpen = AcademyOpen = false;
            RivalSelectOpen = true;
            DuelSetup.Focus = DuelSetup.Classic ? (int)DuelSetup.Row.PlayNow : (int)DuelSetup.Row.Start;
            ApplyCombatState();
        }

        /// <summary>«Jugar ya»: el duelo clásico contra el mago de Fuego (su trío recomendado, en el Patio), en un paso.</summary>
        public void PlayNow()
        {
            DuelSetup.SetClassic();
            StartDuel();
        }

        /// <summary>Empieza el duelo con el rival que se ve en pantalla.</summary>
        public void StartDuel()
        {
            RivalSelectOpen = false;
            ChooseMode(ArenaMode.Duel);
        }

        public void BackToClassSelect() => OpenClassSelect(ArenaMode.Duel, LocalPlayers.SoloUsesPad ? LocalPlayers.SoloPad : null);

        public void FocusRivalRow(int row) => DuelSetup.Focus = Mathf.Clamp(row, 0, DuelSetup.RowCount - 1);

        public void RandomRival() { DuelSetup.Randomize(); DuelSetup.Focus = (int)DuelSetup.Row.Start; ArenaAudio.PlayUi(Sfx.Ready, .7f); }
        public void ClassicRival() { DuelSetup.SetClassic(); DuelSetup.Focus = (int)DuelSetup.Row.PlayNow; }

        /// <summary>Resultado: intercambia las clases y los tríos completos y empieza otra vez en la misma arena (el mando o el teclado sigue siendo tuyo).</summary>
        public bool SwapSides()
        {
            if (!IsPracticeDuel) return false;
            DuelSetup.SwapSides();
            ChooseMode(ArenaMode.Duel);
            return true;
        }

        /// <summary>Resultado: vuelve a la elección de clase con tus elecciones y las del rival cargadas.</summary>
        public bool EditDuel()
        {
            if (!IsPracticeDuel) return false;
            OpenClassSelect(ArenaMode.Duel, LocalPlayers.SoloUsesPad ? LocalPlayers.SoloPad : null);
            return true;
        }

        void ChangeRivalRow(int direction)
        {
            switch ((DuelSetup.Row)DuelSetup.Focus)
            {
                case DuelSetup.Row.RivalClass: DuelSetup.StepRivalElement(direction); break;
                case DuelSetup.Row.RivalTrio: DuelSetup.StepRivalSpell(direction); break;
                case DuelSetup.Row.Arena: DuelSetup.ToggleMap(); break;
                default: DuelSetup.Focus = direction > 0 ? (int)DuelSetup.Row.Start : (int)DuelSetup.Row.PlayNow; break;
            }
        }

        void ActivateRivalRow()
        {
            if (DuelSetup.Focus == (int)DuelSetup.Row.PlayNow) PlayNow();
            else StartDuel();
        }

        /// <summary>
        /// Pantalla del rival. Teclado: ↑ / ↓ (W / S) fila, ← / → (A / D) cambia la fila (clase, hechizo del botón editado o arena),
        /// 1 a 8 clase del rival, Tab su botón, Z / C su hechizo, M arena, R rival al azar, H rival clásico, Enter jugar, Esc volver.
        /// Mando: cruceta ▲ ▼ fila y ◄ ► cambia, LB / RB botón, stick derecho ◄ ► hechizo, X al azar, Y clásico, A jugar, B volver.
        /// </summary>
        void HandleRivalSelect(Keyboard keys)
        {
            if (keys != null)
            {
                if (keys.escapeKey.wasPressedThisFrame || keys.backspaceKey.wasPressedThisFrame) { BackToClassSelect(); return; }
                for (int d = 1; d <= Selectable.Length; d++)
                    if (Digit(keys, d)) { DuelSetup.SetRivalElement(Selectable[d - 1]); DuelSetup.Focus = (int)DuelSetup.Row.RivalClass; }
                if (keys.upArrowKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame) DuelSetup.Focus = Mathf.Max(0, DuelSetup.Focus - 1);
                if (keys.downArrowKey.wasPressedThisFrame || keys.sKey.wasPressedThisFrame) DuelSetup.Focus = Mathf.Min(DuelSetup.RowCount - 1, DuelSetup.Focus + 1);
                if (keys.leftArrowKey.wasPressedThisFrame || keys.aKey.wasPressedThisFrame) ChangeRivalRow(-1);
                if (keys.rightArrowKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame) ChangeRivalRow(1);
                if (keys.tabKey.wasPressedThisFrame) { DuelSetup.StepEditSlot(keys.shiftKey.isPressed ? -1 : 1); DuelSetup.Focus = (int)DuelSetup.Row.RivalTrio; }
                if (keys.zKey.wasPressedThisFrame) { DuelSetup.StepRivalSpell(-1); DuelSetup.Focus = (int)DuelSetup.Row.RivalTrio; }
                if (keys.cKey.wasPressedThisFrame) { DuelSetup.StepRivalSpell(1); DuelSetup.Focus = (int)DuelSetup.Row.RivalTrio; }
                if (keys.mKey.wasPressedThisFrame) { DuelSetup.ToggleMap(); DuelSetup.Focus = (int)DuelSetup.Row.Arena; }
                if (keys.rKey.wasPressedThisFrame) RandomRival();
                if (keys.hKey.wasPressedThisFrame) ClassicRival();
                if (Enter(keys)) { ActivateRivalRow(); return; }
            }
            var pad = LocalPlayers.SoloUsesPad ? LocalPlayers.SoloPad : null;
            if (!LocalPlayers.Connected(pad)) return;
            if (pad.buttonEast.wasPressedThisFrame) { BackToClassSelect(); return; }
            if (pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame) DuelSetup.Focus = Mathf.Max(0, DuelSetup.Focus - 1);
            if (pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame) DuelSetup.Focus = Mathf.Min(DuelSetup.RowCount - 1, DuelSetup.Focus + 1);
            if (pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame) ChangeRivalRow(-1);
            if (pad.dpad.right.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame) ChangeRivalRow(1);
            if (pad.leftShoulder.wasPressedThisFrame) { DuelSetup.StepEditSlot(-1); DuelSetup.Focus = (int)DuelSetup.Row.RivalTrio; }
            if (pad.rightShoulder.wasPressedThisFrame) { DuelSetup.StepEditSlot(1); DuelSetup.Focus = (int)DuelSetup.Row.RivalTrio; }
            if (pad.rightStick.left.wasPressedThisFrame) { DuelSetup.StepRivalSpell(-1); DuelSetup.Focus = (int)DuelSetup.Row.RivalTrio; }
            if (pad.rightStick.right.wasPressedThisFrame) { DuelSetup.StepRivalSpell(1); DuelSetup.Focus = (int)DuelSetup.Row.RivalTrio; }
            if (pad.buttonWest.wasPressedThisFrame) RandomRival();
            if (pad.buttonNorth.wasPressedThisFrame) ClassicRival();
            if (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame) ActivateRivalRow();
        }

        /// <summary>Teclado en el resultado del duelo de práctica: C cambia de lado y E edita el duelo (Enter / R sigue siendo la revancha).</summary>
        bool HandleDuelResultKeys(Keyboard keys)
        {
            if (!IsPracticeDuel || !Duel || !Duel.CanRematch || Paused) return false;
            if (keys.cKey.wasPressedThisFrame) return SwapSides();
            if (keys.eKey.wasPressedThisFrame) return EditDuel();
            return false;
        }

        /// <summary>Mando en el resultado: X cambia de lado e Y edita el duelo (A sigue siendo la revancha).</summary>
        bool HandleDuelResultPad()
        {
            if (!IsPracticeDuel || !Duel || !Duel.CanRematch || Paused) return false;
            var pad = LocalPlayers.SoloUsesPad ? LocalPlayers.SoloPad : null;
            if (!LocalPlayers.Connected(pad)) return false;
            if (pad.buttonWest.wasPressedThisFrame) return SwapSides();
            if (pad.buttonNorth.wasPressedThisFrame) return EditDuel();
            return false;
        }
    }
}
