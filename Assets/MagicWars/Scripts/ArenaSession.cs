using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MagicWars
{
    /// <summary>
    /// Estado general de la partida: menú de modos, pausa, reinicio, marcador de entrenamiento
    /// y si el combate está activo. La interfaz se dibuja en <see cref="ArenaHud"/>.
    /// </summary>
    public sealed partial class ArenaSession : MonoBehaviour
    {
        public Wizard Player;
        public ArenaMode Mode;
        public int Defeated { get; private set; }
        public bool Paused { get; private set; }
        public bool MenuOpen { get; private set; }
        public bool LobbyOpen { get; private set; }
        /// <summary>Sala de la Batalla de magos (seis lugares para personas y bots).</summary>
        public bool BattleLobbyOpen { get; private set; }
        public bool InputLost { get; private set; }
        public int MenuSelection { get; private set; }
        /// <summary>Pantalla de selección de elemento (antes del entrenamiento o del duelo contra la IA).</summary>
        public bool ClassSelectOpen { get; private set; }
        /// <summary>Modo que empezará al confirmar el elemento.</summary>
        public ArenaMode PendingMode { get; private set; }
        /// <summary>Elemento resaltado en la selección (fuego, hielo, agua, viento o rayo).</summary>
        public Element ClassSelection { get; private set; }
        /// <summary>Trío de hechizos elegido en la selección para la clase resaltada (nulo = el recomendado).</summary>
        public int[] ClassTrio { get; private set; }
        /// <summary>Botón que se está editando en la selección (0 principal, 1 secundario, 2 tercero).</summary>
        public int ClassEditSlot { get; private set; }

        /// <summary>Selección de clase: cambia la clase resaltada (el trío vuelve al recomendado si cambia de clase).</summary>
        public void HighlightClass(Element element)
        {
            if (element != ClassSelection) { ClassTrio = null; ClassEditSlot = 0; }
            ClassSelection = element;
        }

        public void StepClassSpell(int direction) => ClassTrio = SpellBook.StepSlot(ClassSelection, ClassTrio, ClassEditSlot, direction);
        public void StepClassEditSlot(int direction) => ClassEditSlot = (ClassEditSlot + direction % SpellBook.Slots + SpellBook.Slots) % SpellBook.Slots;
        public void SetClassSpell(int button, int index) { ClassTrio = SpellBook.SetSlot(ClassSelection, ClassTrio, button, index); ClassEditSlot = button; }
        public void SelectClassEditSlot(int button) => ClassEditSlot = Mathf.Clamp(button, 0, SpellBook.Slots - 1);
        public void RecommendClassTrio() => ClassTrio = null;
        /// <summary>Panel de ajustes (volumen, temblor de cámara, dificultad), abierto desde el menú o la pausa.</summary>
        public bool SettingsOpen { get; private set; }
        /// <summary>Fila resaltada del panel de ajustes (ver <see cref="SettingsRow"/>).</summary>
        public int SettingsSelection { get; private set; }
        public bool IsDuel => Mode != ArenaMode.Training;
        public bool IsLocal => Mode == ArenaMode.LocalDuel;
        public bool IsBattle => Mode == ArenaMode.Battle;
        /// <summary>Falso durante la prueba automática con teclado: los mandos reales no tocan el menú.</summary>
        public static bool PadsInMenu = true;

        public static readonly Element[] Selectable = { Element.Fire, Element.Ice, Element.Water, Element.Wind, Element.Lightning, Element.Earth, Element.Nature, Element.Shadow };

        /// <summary>Elemento anterior (-1) o siguiente (+1) de la lista, sin dar la vuelta.</summary>
        public static Element Step(Element element, int direction)
        {
            int i = System.Array.IndexOf(Selectable, element);
            return Selectable[Mathf.Clamp((i < 0 ? 0 : i) + direction, 0, Selectable.Length - 1)];
        }

        /// <summary>Siguiente elemento dando la vuelta (cruceta arriba / abajo en la sala local).</summary>
        static Element Cycle(Element element)
        {
            int i = System.Array.IndexOf(Selectable, element);
            return Selectable[(i + 1) % Selectable.Length];
        }

        /// <summary>Filas del panel de ajustes, en orden.</summary>
        public enum SettingsRow { Volume, Shake, Difficulty, Restore, Back }
        public const int SettingsRowCount = 5;
        /// <summary>Opciones del menú de modos (la última, Salir, solo en el ejecutable).</summary>
        public static int MenuCount => Legacy ? (Application.isEditor ? 7 : 8) : (Application.isEditor ? 3 : 4);
        /// <summary>Posición de «Ajustes» en el menú (en el antiguo, después del Grimorio y las Pruebas de la Academia).</summary>
        public static int SettingsMenuIndex => Legacy ? 6 : PlaySettingsIndex;
        /// <summary>
        /// Teclados de prueba además de <see cref="PlayerWizardInput.ForcedKeyboard"/> (la prueba automática comprueba que
        /// un segundo teclado no ocupa otro lugar). Sin teclado forzado se leen todos los teclados conectados.
        /// </summary>
        public static readonly List<Keyboard> TestKeyboards = new List<Keyboard>();
        /// <summary>Si no es nulo, solo este mando maneja los menús (pruebas con mandos virtuales).</summary>
        public static Gamepad MenuPadOnly;

        public void OpenSettings()
        {
            if (InputLost) return;
            SettingsOpen = true;
            SettingsSelection = 0;
            ApplyCombatState();
        }

        public void CloseSettings()
        {
            SettingsOpen = false;
            ApplyCombatState();
        }

        public void SelectSettingsRow(int row) => SettingsSelection = Mathf.Clamp(row, 0, SettingsRowCount - 1);

        /// <summary>Cambia el valor de una fila: -1 a la izquierda, +1 a la derecha.</summary>
        public void ChangeSetting(int row, int delta)
        {
            if (delta == 0) return;
            switch ((SettingsRow)row)
            {
                case SettingsRow.Volume: GameSettings.SetVolume(GameSettings.Volume + delta * GameSettings.Step); break;
                case SettingsRow.Shake: GameSettings.SetShake(GameSettings.Shake + delta * GameSettings.Step); ArenaCamera.Shake(.35f); break;
                case SettingsRow.Difficulty: GameSettings.SetDifficulty((AIDifficulty)Mathf.Clamp((int)GameSettings.Difficulty + delta, 0, 2)); break;
                default: return;
            }
            ArenaAudio.PlayUi(Sfx.Ready, .8f);
        }

        /// <summary>Fija un valor directamente (clic en la barra o en una dificultad).</summary>
        public void SetSetting(int row, float value)
        {
            switch ((SettingsRow)row)
            {
                case SettingsRow.Volume: GameSettings.SetVolume(value); break;
                case SettingsRow.Shake: GameSettings.SetShake(value); ArenaCamera.Shake(.35f); break;
                case SettingsRow.Difficulty: GameSettings.SetDifficulty((AIDifficulty)Mathf.Clamp(Mathf.RoundToInt(value), 0, 2)); break;
                default: return;
            }
            SettingsSelection = row;
            ArenaAudio.PlayUi(Sfx.Ready, .8f);
        }

        /// <summary>Enter / A sobre una fila: restaurar los valores originales o volver.</summary>
        public void ActivateSetting(int row)
        {
            SettingsSelection = row;
            if (row == (int)SettingsRow.Restore) { GameSettings.RestoreDefaults(); ArenaAudio.PlayUi(Sfx.Respawn, .8f); }
            else if (row == (int)SettingsRow.Back) CloseSettings();
            else SettingsSelection = Mathf.Min(row + 1, SettingsRowCount - 1);
        }

        IEnumerable<Gamepad> MenuPads()
        {
            if (MenuPadOnly != null) { if (LocalPlayers.Connected(MenuPadOnly)) yield return MenuPadOnly; yield break; }
            if (!PadsInMenu) yield break;
            foreach (var pad in Gamepad.all) yield return pad;
        }

        /// <summary>
        /// Panel de ajustes. Teclado: arriba/abajo (o W/S) elige, izquierda/derecha (o A/D) cambia, Enter acepta, Esc vuelve.
        /// Mando: cruceta o stick izquierdo, A / Cruz acepta, B / Círculo o Start vuelve.
        /// </summary>
        void HandleSettings(Keyboard keys)
        {
            int move = 0, change = 0;
            bool accept = false, back = false;
            if (keys != null)
            {
                if (keys.upArrowKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame) move--;
                if (keys.downArrowKey.wasPressedThisFrame || keys.sKey.wasPressedThisFrame) move++;
                if (keys.leftArrowKey.wasPressedThisFrame || keys.aKey.wasPressedThisFrame) change--;
                if (keys.rightArrowKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame) change++;
                accept |= keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame;
                back |= keys.escapeKey.wasPressedThisFrame || keys.backspaceKey.wasPressedThisFrame;
            }
            foreach (var pad in MenuPads())
            {
                if (pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame) move--;
                if (pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame) move++;
                if (pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame) change--;
                if (pad.dpad.right.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame) change++;
                accept |= pad.buttonSouth.wasPressedThisFrame;
                back |= pad.buttonEast.wasPressedThisFrame || pad.startButton.wasPressedThisFrame;
            }
            if (back) { CloseSettings(); return; }
            if (move != 0) SettingsSelection = (SettingsSelection + move + SettingsRowCount) % SettingsRowCount;
            if (change != 0) ChangeSetting(SettingsSelection, change);
            if (accept) ActivateSetting(SettingsSelection);
        }

        /// <summary>Abre la selección de elemento para un modo de una persona, con el dispositivo que eligió el modo.</summary>
        public void OpenClassSelect(ArenaMode mode, Gamepad pad = null)
        {
            SetPaused(false);
            LocalPlayers.SoloPad = pad;
            LocalPlayers.SoloUsesPad = pad != null;
            PendingMode = mode;
            RivalSelectOpen = false;
            ClassSelection = ArenaWorld.ChosenElements[0];
            ClassTrio = ArenaWorld.ChosenTrios[0];
            ClassEditSlot = 0;
            MenuOpen = false;
            LobbyOpen = false;
            ClassSelectOpen = true;
            ApplyCombatState();
        }

        /// <summary>
        /// Confirma el elemento. Entrenamiento: empieza. Duelo de práctica: pasa a la pantalla del rival; con <paramref name="direct"/>
        /// (teclas 1 a 8) entra en un paso contra el rival que esté elegido (el clásico si no se ha cambiado).
        /// </summary>
        public void ConfirmClass(Element element, bool direct = false)
        {
            if (!ClassSelectOpen) return;
            // Con las teclas 1 a 8 (otra clase) se entra con el trío recomendado; con Enter, con el que se ve.
            ArenaWorld.ChosenTrios[0] = element == ClassSelection ? ClassTrio : null;
            ArenaWorld.ChosenElements[0] = element;
            ClassSelectOpen = false;
            if (PendingMode == ArenaMode.Duel && !direct) { OpenRivalSelect(); return; }
            ChooseMode(PendingMode);
        }

        /// <summary>Cambia el elemento de un jugador del duelo local (1 o 2).</summary>
        public void SetLocalElement(int slot, Element element)
        {
            if (slot < 1 || slot > 2) return;
            if (ArenaWorld.ChosenElements[slot - 1] != element) { ArenaWorld.ChosenTrios[slot - 1] = null; LocalPlayers.EditSlot[slot - 1] = 0; }
            ArenaWorld.ChosenElements[slot - 1] = element;
            Unconfirm(slot);
        }


        public void OpenLocalLobby()
        {
            SetPaused(false);
            LocalPlayers.Begin();
            MenuOpen = false;
            LobbyOpen = true;
            ApplyCombatState();
        }
        public void ToggleLocalLayout() { LocalPlayers.Begin(!LocalPlayers.TwoPads); }
        public bool StartLocal()
        {
            if (!LocalPlayers.Ready) return false;
            ChooseMode(ArenaMode.LocalDuel);
            return true;
        }
        public void SelectMenu(int index, Gamepad pad = null)
        {
            LocalPlayers.SoloPad = pad;
            LocalPlayers.SoloUsesPad = pad != null;
            if (!Legacy)
            {
                MenuSelection = Mathf.Clamp(index, 0, MenuCount - 1);
                if (index == PlayIndex) OpenPlay(pad);
                else if (index == CodexIndex) OpenCodex();
                else if (index == PlaySettingsIndex) OpenSettings();
                else if (!Application.isEditor) Quit();
                return;
            }
            if (index == 0) OpenClassSelect(ArenaMode.Training, pad);
            else if (index == 1) OpenClassSelect(ArenaMode.Duel, pad);
            else if (index == 2) OpenLocalLobby();
            else if (index == 3) OpenBattleLobby();
            else if (index == GrimoireMenuIndex) { MenuSelection = GrimoireMenuIndex; OpenGrimoire(); }
            else if (index == AcademyMenuIndex) { MenuSelection = AcademyMenuIndex; OpenAcademy(); }
            else if (index == SettingsMenuIndex) { MenuSelection = SettingsMenuIndex; OpenSettings(); }
            else if (!Application.isEditor) Quit();
        }
        public float CounterPop { get; private set; }
        DuelMatch duel;

        public DuelMatch Duel => duel ? duel : duel = GetComponent<DuelMatch>();

        /// <summary>Falso en el menú, durante la cuenta atrás y tras acabar una ronda del duelo.</summary>
        public bool CombatLive => !MenuOpen && !LobbyOpen && !BattleLobbyOpen && !MagePickOpen && !ClassSelectOpen && !RivalSelectOpen && !SettingsOpen && !GrimoireOpen && !AcademyOpen && !Paused && !InputLost
            && (!IsDuel || !Duel || Duel.State == RoundState.Fight) && !(Mode == ArenaMode.Training && DrillResultShowing);

        public void RegisterHit(PracticeTarget target) { Defeated++; CounterPop = 1; }
        public void RegisterHit() => RegisterHit(null);

        public void OpenMenu()
        {
            InputLost = false;
            SetPaused(false);
            MenuOpen = true;
            LobbyOpen = false;
            BattleLobbyOpen = false;
            ClassSelectOpen = false;
            SettingsOpen = false;
            GrimoireOpen = AcademyOpen = false;
            RivalSelectOpen = false;
            MagePickOpen = false;
            ResultDetails = false;
            InputLost = false;
            ApplyCombatState();
        }

        public void CloseMenu()
        {
            MenuOpen = false;
            ApplyCombatState();
        }

        /// <summary>Empieza el modo elegido con una arena nueva.</summary>
        public void ChooseMode(ArenaMode mode)
        {
            Drill.Mode = DrillMode.None; // los modos normales nunca heredan el equipo temporal del Grimorio o la Academia
            ArenaWorld.ShowMenuOnStart = false;
            ArenaWorld.Restart(mode);
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.ExitPlaymode();
#else
            Application.Quit();
#endif
        }

        /// <summary>Revancha si la ronda terminó (Enter, R o el botón).</summary>
        public bool RequestRematch()
        {
            bool ok = IsDuel && Duel && (Duel.CupOver ? Duel.NewCup() : Duel.Rematch());
            if (ok) ResultDetails = false;
            return ok;
        }

        /// <summary>Copa terminada: otra copa con el mismo grupo (marcador a cero).</summary>
        public bool RequestNewCup() => IsBattle && Duel && Duel.NewCup();

        /// <summary>Al terminar una ronda de la batalla: volver a la sala con los mismos participantes y opciones.</summary>
        public bool ReturnToBattleLobby()
        {
            if (!IsBattle || !Duel || Duel.State != RoundState.Over) return false;
            OpenBattleLobby();
            return true;
        }

        public void RestartCurrent()
        {
            SetPaused(false);
            if (IsDuel && Duel)
            {
                if (Duel.State == RoundState.Over) Duel.Rematch();
                else Duel.RestartRound();
            }
            else
            {
                if (Drill.Mode == DrillMode.Academy) Drill.Attempt++;
                ArenaWorld.Restart(ArenaMode.Training);
            }
        }

        void Update()
        {
            CounterPop = Mathf.Max(0, CounterPop - Time.unscaledDeltaTime * 3);
            var keys = PlayerWizardInput.ForcedKeyboard ?? Keyboard.current;
            if (SettingsOpen) HandleSettings(keys);
            else if (ClassSelectOpen) HandleClassSelect(keys);
            else if (RivalSelectOpen) HandleRivalSelect(keys);
            else if (GrimoireOpen) HandleGrimoire(keys);
            else if (AcademyOpen) HandleAcademy(keys);
            else if (MagePickOpen) HandleMagePick(keys);
            else if (BattleLobbyOpen) HandleBattleLobby();
            else if (LobbyOpen)
            {
                bool changeLayout = keys != null && keys.xKey.wasPressedThisFrame;
                bool back = false;
                foreach (var pad in Gamepad.all)
                {
                    changeLayout |= pad.buttonWest.wasPressedThisFrame;
                    back |= pad.buttonEast.wasPressedThisFrame;
                }
                if (changeLayout) ToggleLocalLayout();
                // Primero los jugadores ya unidos (su A confirma); después las uniones nuevas (esa A solo une).
                HandleLobbyElements(keys);
                LocalPlayers.PollJoin();
                if (back || keys != null && keys.escapeKey.wasPressedThisFrame) OpenMenu();
                else if (LocalPlayers.Ready && LocalPlayers.Confirmed[0] && LocalPlayers.Confirmed[1]) StartLocal();
            }
            else
            {
                HandlePads();
                if (keys != null) HandleKeys(keys);
            }
            if (ArenaWorld.Session != this) return; // se acaba de crear una arena nueva
            if (!Paused) Fx.UpdateTexts(Time.deltaTime);
            ApplyCombatState();
        }

        /// <summary>
        /// Selección de elemento de una persona: teclado (←/→ o A/D, Enter; 1 = fuego, 2 = hielo, 3 = agua; Esc vuelve)
        /// y, si el modo se eligió con un mando, ese mando (cruceta o stick, A confirma, B vuelve).
        /// </summary>
        void HandleClassSelect(Keyboard keys)
        {
            bool left = false, right = false, confirm = false, back = false;
            if (keys != null)
            {
                if (keys.digit1Key.wasPressedThisFrame || keys.numpad1Key.wasPressedThisFrame) { ConfirmClass(Element.Fire, true); return; }
                if (keys.digit2Key.wasPressedThisFrame || keys.numpad2Key.wasPressedThisFrame) { ConfirmClass(Element.Ice, true); return; }
                if (keys.digit3Key.wasPressedThisFrame || keys.numpad3Key.wasPressedThisFrame) { ConfirmClass(Element.Water, true); return; }
                if (keys.digit4Key.wasPressedThisFrame || keys.numpad4Key.wasPressedThisFrame) { ConfirmClass(Element.Wind, true); return; }
                if (keys.digit5Key.wasPressedThisFrame || keys.numpad5Key.wasPressedThisFrame) { ConfirmClass(Element.Lightning, true); return; }
                for (int d = 5; d < Selectable.Length; d++)
                    if (DigitPressed(keys, d + 1)) { ConfirmClass(Selectable[d], true); return; }
                // Hechizos: Tab cambia el botón que se edita, Z / C el hechizo de ese botón, H vuelve al trío recomendado.
                if (keys.tabKey.wasPressedThisFrame) StepClassEditSlot(keys.shiftKey.isPressed ? -1 : 1);
                if (keys.zKey.wasPressedThisFrame) StepClassSpell(-1);
                if (keys.cKey.wasPressedThisFrame) StepClassSpell(1);
                if (keys.hKey.wasPressedThisFrame) RecommendClassTrio();
                left = keys.leftArrowKey.wasPressedThisFrame || keys.aKey.wasPressedThisFrame;
                right = keys.rightArrowKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame;
                confirm = keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame;
                back = keys.escapeKey.wasPressedThisFrame;
            }
            var pad = LocalPlayers.SoloUsesPad ? LocalPlayers.SoloPad : null;
            if (LocalPlayers.Connected(pad))
            {
                left |= pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame;
                right |= pad.dpad.right.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame;
                confirm |= pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame;
                back |= pad.buttonEast.wasPressedThisFrame;
                // Cruceta ▲ ▼: botón que se edita; stick derecho ◄ ►: hechizo de ese botón; Y: trío recomendado.
                if (pad.dpad.up.wasPressedThisFrame) StepClassEditSlot(-1);
                if (pad.dpad.down.wasPressedThisFrame) StepClassEditSlot(1);
                if (pad.rightStick.left.wasPressedThisFrame) StepClassSpell(-1);
                if (pad.rightStick.right.wasPressedThisFrame) StepClassSpell(1);
                if (pad.buttonNorth.wasPressedThisFrame) RecommendClassTrio();
            }
            if (back) { OpenMenu(); return; }
            if (left) HighlightClass(Step(ClassSelection, -1));
            if (right) HighlightClass(Step(ClassSelection, 1));
            if (confirm) ConfirmClass(ClassSelection);
        }

        /// <summary>
        /// Cada jugador del duelo local cambia su elemento solo con su dispositivo asignado:
        /// J1 con teclado (A/D o flechas) si juega con teclado y ratón, o con la cruceta de su mando;
        /// J2 con la cruceta (o el stick izquierdo) de su mando.
        /// </summary>
        void HandleLobbyElements(Keyboard keys)
        {
            if (!LocalPlayers.TwoPads && keys != null)
            {
                if (keys.aKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame) SetLocalElement(1, Step(ArenaWorld.ChosenElements[0], -1));
                if (keys.dKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame) SetLocalElement(1, Step(ArenaWorld.ChosenElements[0], 1));
                if (keys.tabKey.wasPressedThisFrame) StepLocalEditSlot(1, keys.shiftKey.isPressed ? -1 : 1);
                if (keys.zKey.wasPressedThisFrame) StepLocalSpell(1, -1);
                if (keys.cKey.wasPressedThisFrame) StepLocalSpell(1, 1);
                if (keys.hKey.wasPressedThisFrame) RecommendLocalTrio(1);
                if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame) ConfirmLocal(1);
            }
            for (int slot = 1; slot <= 2; slot++)
            {
                if (slot == 1 && !LocalPlayers.TwoPads) continue;
                var pad = LocalPlayers.GetPad(slot);
                if (!LocalPlayers.Connected(pad)) continue;
                if (pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame) SetLocalElement(slot, Step(ArenaWorld.ChosenElements[slot - 1], -1));
                if (pad.dpad.right.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame) SetLocalElement(slot, Step(ArenaWorld.ChosenElements[slot - 1], 1));
                if (pad.dpad.up.wasPressedThisFrame) StepLocalEditSlot(slot, -1);
                if (pad.dpad.down.wasPressedThisFrame) StepLocalEditSlot(slot, 1);
                if (pad.rightStick.left.wasPressedThisFrame) StepLocalSpell(slot, -1);
                if (pad.rightStick.right.wasPressedThisFrame) StepLocalSpell(slot, 1);
                if (pad.buttonNorth.wasPressedThisFrame) RecommendLocalTrio(slot);
                if (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame) ConfirmLocal(slot);
            }
        }

        /// <summary>Duelo local: el jugador (1 o 2) confirma su clase y sus hechizos (o lo deshace si ya había confirmado).</summary>
        public void ConfirmLocal(int slot)
        {
            if (slot < 1 || slot > 2) return;
            LocalPlayers.Confirmed[slot - 1] = !LocalPlayers.Confirmed[slot - 1];
            ArenaAudio.PlayUi(LocalPlayers.Confirmed[slot - 1] ? Sfx.Ready : Sfx.Denied, .8f);
        }

        void Unconfirm(int slot) { if (slot >= 1 && slot <= 2) LocalPlayers.Confirmed[slot - 1] = false; }

        public void StepLocalEditSlot(int slot, int direction)
        {
            if (slot < 1 || slot > 2) return;
            LocalPlayers.EditSlot[slot - 1] = (LocalPlayers.EditSlot[slot - 1] + direction % SpellBook.Slots + SpellBook.Slots) % SpellBook.Slots;
        }

        public void StepLocalSpell(int slot, int direction)
        {
            if (slot < 1 || slot > 2) return;
            ArenaWorld.ChosenTrios[slot - 1] = SpellBook.StepSlot(ArenaWorld.ChosenElements[slot - 1], ArenaWorld.ChosenTrios[slot - 1], LocalPlayers.EditSlot[slot - 1], direction);
            Unconfirm(slot);
        }

        public void SetLocalSpell(int slot, int button, int index)
        {
            if (slot < 1 || slot > 2) return;
            ArenaWorld.ChosenTrios[slot - 1] = SpellBook.SetSlot(ArenaWorld.ChosenElements[slot - 1], ArenaWorld.ChosenTrios[slot - 1], button, index);
            LocalPlayers.EditSlot[slot - 1] = Mathf.Clamp(button, 0, SpellBook.Slots - 1);
            Unconfirm(slot);
        }

        public void RecommendLocalTrio(int slot)
        {
            if (slot < 1 || slot > 2) return;
            ArenaWorld.ChosenTrios[slot - 1] = null;
            Unconfirm(slot);
        }

        static bool DigitPressed(Keyboard keys, int digit)
        {
            switch (digit)
            {
                case 6: return keys.digit6Key.wasPressedThisFrame || keys.numpad6Key.wasPressedThisFrame;
                case 7: return keys.digit7Key.wasPressedThisFrame || keys.numpad7Key.wasPressedThisFrame;
                case 8: return keys.digit8Key.wasPressedThisFrame || keys.numpad8Key.wasPressedThisFrame;
                default: return false;
            }
        }

        void HandleKeys(Keyboard keys)
        {
            if (MenuOpen && !Legacy) { HandlePlayMenuKeys(keys); return; }
            if (MenuOpen)
            {
                if (keys.digit1Key.wasPressedThisFrame || keys.numpad1Key.wasPressedThisFrame) SelectMenu(0);
                else if (keys.digit2Key.wasPressedThisFrame || keys.numpad2Key.wasPressedThisFrame) SelectMenu(1);
                else if (keys.digit3Key.wasPressedThisFrame || keys.numpad3Key.wasPressedThisFrame) SelectMenu(2);
                else if (keys.digit4Key.wasPressedThisFrame || keys.numpad4Key.wasPressedThisFrame) SelectMenu(3);
                else if (keys.digit5Key.wasPressedThisFrame || keys.numpad5Key.wasPressedThisFrame) SelectMenu(GrimoireMenuIndex);
                else if (keys.digit6Key.wasPressedThisFrame || keys.numpad6Key.wasPressedThisFrame) SelectMenu(AcademyMenuIndex);
                else if (keys.digit7Key.wasPressedThisFrame || keys.numpad7Key.wasPressedThisFrame) SelectMenu(SettingsMenuIndex);
                else if (!Application.isEditor && (keys.digit8Key.wasPressedThisFrame || keys.numpad8Key.wasPressedThisFrame)) Quit();
                return;
            }
            if (Drill.Active && Mode == ArenaMode.Training && HandleDrillKeys(keys)) return;
            bool over = IsDuel && Duel && Duel.State == RoundState.Over;
            if (keys.escapeKey.wasPressedThisFrame && Player && (IsDuel || !Player.IsDead)) SetPaused(!Paused);
            if ((Paused || over || (Player && Player.IsDead)) && keys.mKey.wasPressedThisFrame) { OpenMenu(); return; }
            if (Paused && !InputLost && keys.oKey.wasPressedThisFrame) { OpenSettings(); return; }
            if (over && IsBattle && !Paused && keys.backspaceKey.wasPressedThisFrame) { ReturnToBattleLobby(); return; }
            if (over && Legacy && HandleDuelResultKeys(keys)) return;
            if (over && IsBattle && !Legacy && !Paused && keys.dKey.wasPressedThisFrame) { ToggleResultDetails(); return; }
            if (over && (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame || keys.rKey.wasPressedThisFrame))
            {
                RequestRematch();
                return;
            }
            if (keys.rKey.wasPressedThisFrame) RestartCurrent();
        }

        void HandlePads()
        {
            if (MenuOpen)
            {
                foreach (var pad in MenuPads())
                {
                    if (pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame) MenuSelection = (MenuSelection + 1) % MenuCount;
                    if (pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame) MenuSelection = (MenuSelection + MenuCount - 1) % MenuCount;
                    if (pad.buttonSouth.wasPressedThisFrame) { SelectMenu(MenuSelection, pad); return; }
                }
                return;
            }
            bool missing = IsBattle ? BattleRoster.Missing : IsLocal ? LocalPlayers.Missing : LocalPlayers.SoloUsesPad && !LocalPlayers.Connected(LocalPlayers.SoloPad);
            if (missing)
            {
                InputLost = true;
                SetPaused(true);
                // Batalla: el mismo mando al reconectarse vuelve solo a su lugar; un mando sin lugar puede sustituirlo con A.
                if (IsBattle) { foreach (var pad in Gamepad.all) if (pad.buttonSouth.wasPressedThisFrame && BattleRoster.Reclaim(pad) >= 0) break; }
                else if (IsLocal) LocalPlayers.PollJoin();
                else foreach (var pad in Gamepad.all)
                    if (pad.buttonSouth.wasPressedThisFrame) { LocalPlayers.SoloPad = pad; break; }
            }
            else InputLost = false;
            if (InputLost) return;
            if (IsBattle) { HandleBattlePads(); return; }
            if (Drill.Active && Mode == ArenaMode.Training && HandleDrillPad()) return;
            bool start = IsLocal ? LocalPlayers.StartPressed() : LocalPlayers.Connected(LocalPlayers.SoloPad) && LocalPlayers.SoloPad.startButton.wasPressedThisFrame;
            bool confirm = IsLocal ? LocalPlayers.RematchPressed() : LocalPlayers.Connected(LocalPlayers.SoloPad) && LocalPlayers.SoloPad.buttonSouth.wasPressedThisFrame;
            if (start) SetPaused(!Paused);
            if (HandleDuelResultPad()) return;
            if (!Paused && IsDuel && Duel && Duel.CanRematch && confirm) RequestRematch();
            if (Paused)
            {
                bool back = IsLocal ? LocalPlayers.Connected(LocalPlayers.First) && LocalPlayers.First.selectButton.wasPressedThisFrame || LocalPlayers.Connected(LocalPlayers.Second) && LocalPlayers.Second.selectButton.wasPressedThisFrame : LocalPlayers.Connected(LocalPlayers.SoloPad) && LocalPlayers.SoloPad.selectButton.wasPressedThisFrame;
                if (back) { OpenMenu(); return; }
                // Y / Triángulo en pausa: ajustes.
                bool settings = IsLocal
                    ? LocalPlayers.Connected(LocalPlayers.First) && LocalPlayers.First.buttonNorth.wasPressedThisFrame || LocalPlayers.Connected(LocalPlayers.Second) && LocalPlayers.Second.buttonNorth.wasPressedThisFrame
                    : LocalPlayers.Connected(LocalPlayers.SoloPad) && LocalPlayers.SoloPad.buttonNorth.wasPressedThisFrame;
                if (settings) OpenSettings();
            }
        }

        // ---------- Batalla de magos ----------

        /// <summary>Abre la sala de la batalla. Conserva a quienes ya estaban (y los bots) de la partida anterior.</summary>
        public void OpenBattleLobby()
        {
            SetPaused(false);
            MenuOpen = false;
            LobbyOpen = false;
            ClassSelectOpen = false;
            MagePickOpen = false;
            ResultDetails = false;
            BattleLobbyOpen = true;
            BattleRoster.DropDisconnected();
            ApplyCombatState();
        }

        /// <summary>Empieza la batalla con la sala actual (al menos una persona y un rival).</summary>
        public bool StartBattle()
        {
            if (!BattleRoster.CanStart) { ArenaAudio.PlayUi(Sfx.Denied, .7f); return false; }
            ChooseMode(ArenaMode.Battle);
            return true;
        }

        IEnumerable<Keyboard> LobbyKeyboards()
        {
            if (PlayerWizardInput.ForcedKeyboard != null)
            {
                yield return PlayerWizardInput.ForcedKeyboard;
                foreach (var extra in TestKeyboards) if (extra != null && extra.added) yield return extra;
                yield break;
            }
            foreach (var device in InputSystem.devices) if (device is Keyboard keyboard) yield return keyboard;
        }

        /// <summary>Mandos de las personas que juegan la batalla (conectados).</summary>
        public static IEnumerable<Gamepad> BattlePads()
        {
            foreach (var slot in BattleRoster.Slots)
                if (slot.Kind == SlotKind.Pad && LocalPlayers.Connected(slot.Pad)) yield return slot.Pad;
        }

        /// <summary>
        /// Sala de la batalla. Teclado: Espacio se une (solo un lugar de teclado y ratón), A / D o ← / → cambia tu elemento,
        /// B añade un bot, ↑ / ↓ elige participante, Q / E cambia el elemento del bot elegido, Supr lo quita, Retroceso te quita,
        /// F partida rápida o copa, V meta de la copa (2, 3 o 5), T individual o equipos, R reparto equilibrado, G cambia de equipo, Enter empieza, Esc vuelve.
        /// Mando: A se une, cruceta ◄ ► elemento, X añade bot, ▲ ▼ elige participante, LB / RB elemento del bot, Y lo quita, B te quita,
        /// Select rápida o copa, L3 meta, RT individual o equipos, R3 reparto, LT cambia de equipo, Start empieza.
        /// </summary>
        void HandleBattleLobby()
        {
            BattleRoster.DropDisconnected();
            foreach (var k in LobbyKeyboards())
            {
                if (k.escapeKey.wasPressedThisFrame) { OpenMenu(); return; }
                bool enter = k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame;
                int own = BattleRoster.KeyboardSlot;
                if (k.spaceKey.wasPressedThisFrame || enter && own < 0) { BattleRoster.JoinKeyboard(); continue; }
                if (enter) { if (Legacy ? StartBattle() : OpenMagePick()) return; continue; }
                if (own >= 0)
                {
                    if (k.zKey.wasPressedThisFrame) BattleRoster.StepSpell(own, -1);
                    if (k.cKey.wasPressedThisFrame) BattleRoster.StepSpell(own, 1);
                    if (k.tabKey.wasPressedThisFrame) BattleRoster.StepEditSlot(own, k.shiftKey.isPressed ? -1 : 1);
                    if (k.hKey.wasPressedThisFrame) BattleRoster.RecommendTrio(own);
                    if (k.aKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame) BattleRoster.StepElement(own, -1);
                    if (k.dKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame) BattleRoster.StepElement(own, 1);
                    if (k.backspaceKey.wasPressedThisFrame) BattleRoster.Leave(own);
                }
                if (k.bKey.wasPressedThisFrame) BattleRoster.AddBot();
                // Bot elegido: N cambia el hechizo de su botón editado y J pasa a su botón siguiente.
                if (k.nKey.wasPressedThisFrame) BattleRoster.StepSpell(BattleRoster.BotCursor, 1);
                if (k.jKey.wasPressedThisFrame) BattleRoster.StepEditSlot(BattleRoster.BotCursor, 1);
                if (k.fKey.wasPressedThisFrame) BattleRoster.ToggleFormat();
                if (k.vKey.wasPressedThisFrame) BattleRoster.CycleGoal();
                if (k.tKey.wasPressedThisFrame) BattleRoster.SetTeamMode(!BattleRoster.TeamMode);
                if (k.rKey.wasPressedThisFrame && BattleRoster.TeamMode) BattleRoster.Balance();
                if (k.mKey.wasPressedThisFrame) BattleRoster.ToggleMap();
                if (k.kKey.wasPressedThisFrame) BattleRoster.SetRotateMaps(!BattleRoster.RotateMaps);
                if (k.gKey.wasPressedThisFrame && BattleRoster.TeamMode) BattleRoster.ToggleTeam(BattleRoster.Cursor >= 0 ? BattleRoster.Cursor : own);
                if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) BattleRoster.MoveBotCursor(-1);
                if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) BattleRoster.MoveBotCursor(1);
                if (k.qKey.wasPressedThisFrame) BattleRoster.CycleElement(BattleRoster.BotCursor, -1);
                if (k.eKey.wasPressedThisFrame) BattleRoster.CycleElement(BattleRoster.BotCursor, 1);
                if (k.deleteKey.wasPressedThisFrame || k.xKey.wasPressedThisFrame) BattleRoster.RemoveBot(BattleRoster.BotCursor);
            }
            if (!PadsInMenu) return;
            foreach (var pad in Gamepad.all)
            {
                int slot = BattleRoster.SlotOf(pad);
                if (slot < 0)
                {
                    if (pad.buttonSouth.wasPressedThisFrame) BattleRoster.JoinPad(pad);
                    else if (pad.buttonEast.wasPressedThisFrame && BattleRoster.Humans == 0) { OpenMenu(); return; }
                    continue;
                }
                if (pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame) BattleRoster.StepElement(slot, -1);
                if (pad.dpad.right.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame) BattleRoster.StepElement(slot, 1);
                if (pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame) BattleRoster.MoveBotCursor(-1);
                if (pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame) BattleRoster.MoveBotCursor(1);
                if (pad.buttonWest.wasPressedThisFrame) BattleRoster.AddBot();
                if (pad.buttonNorth.wasPressedThisFrame) BattleRoster.RemoveBot(BattleRoster.BotCursor);
                if (pad.leftShoulder.wasPressedThisFrame) BattleRoster.CycleElement(BattleRoster.BotCursor, -1);
                if (pad.rightShoulder.wasPressedThisFrame) BattleRoster.CycleElement(BattleRoster.BotCursor, 1);
                if (pad.buttonEast.wasPressedThisFrame) BattleRoster.Leave(slot);
                if (pad.selectButton.wasPressedThisFrame) BattleRoster.ToggleFormat();
                if (pad.leftStickButton.wasPressedThisFrame) BattleRoster.CycleGoal();
                if (pad.rightTrigger.wasPressedThisFrame) BattleRoster.SetTeamMode(!BattleRoster.TeamMode);
                if (pad.rightStickButton.wasPressedThisFrame && BattleRoster.TeamMode) BattleRoster.Balance();
                // Stick derecho: ▲ ▼ botón que se edita y ◄ ► su hechizo (del bot elegido o, si no hay un bot elegido, los propios).
                int spellTarget = BattleRoster.BotCursor >= 0 ? BattleRoster.BotCursor : slot;
                if (pad.rightStick.left.wasPressedThisFrame) BattleRoster.StepSpell(spellTarget, -1);
                if (pad.rightStick.right.wasPressedThisFrame) BattleRoster.StepSpell(spellTarget, 1);
                if (pad.rightStick.up.wasPressedThisFrame) BattleRoster.StepEditSlot(spellTarget, -1);
                if (pad.rightStick.down.wasPressedThisFrame) BattleRoster.StepEditSlot(spellTarget, 1);
                // Sin un bot elegido: LB cambia de arena, RB alterna arenas e Y vuelve a tu trío recomendado.
                if (BattleRoster.BotCursor < 0)
                {
                    if (pad.leftShoulder.wasPressedThisFrame) BattleRoster.ToggleMap();
                    if (pad.rightShoulder.wasPressedThisFrame) BattleRoster.SetRotateMaps(!BattleRoster.RotateMaps);
                    if (pad.buttonNorth.wasPressedThisFrame) BattleRoster.RecommendTrio(slot);
                }
                if (pad.leftTrigger.wasPressedThisFrame && BattleRoster.TeamMode) BattleRoster.ToggleTeam(BattleRoster.Cursor >= 0 ? BattleRoster.Cursor : slot);
                if (pad.startButton.wasPressedThisFrame && (Legacy ? StartBattle() : OpenMagePick())) return;
            }
        }

        /// <summary>Mandos durante la batalla: Start pausa, A pide la revancha, Select en pausa vuelve al menú, Y abre ajustes.</summary>
        void HandleBattlePads()
        {
            bool start = false, confirm = false, back = false, settings = false, lobby = false;
            foreach (var pad in BattlePads())
            {
                start |= pad.startButton.wasPressedThisFrame;
                confirm |= pad.buttonSouth.wasPressedThisFrame;
                lobby |= pad.buttonEast.wasPressedThisFrame;
                back |= pad.selectButton.wasPressedThisFrame;
                settings |= pad.buttonNorth.wasPressedThisFrame;
            }
            if (start) SetPaused(!Paused);
            if (!Paused && Duel && (Duel.CanRematch || Duel.CanStartNewCup) && confirm) RequestRematch();
            if (!Paused && lobby && ReturnToBattleLobby()) return;
            if (!Paused && !Legacy && settings && Duel && Duel.State == RoundState.Over) { ToggleResultDetails(); return; }
            if (!Paused) return;
            if (back) { OpenMenu(); return; }
            if (settings) OpenSettings();
        }

        void ApplyCombatState()
        {
            bool live = CombatLive;
            foreach (var wizard in ArenaWorld.Wizards)
            {
                if (!wizard) continue;
                wizard.CombatActive = live;
                wizard.MovementLocked = !live;
            }
        }

        void SetPaused(bool value)
        {
            if (!value && InputLost) return;
            Paused = value;
            Time.timeScale = Paused ? 0 : 1;
            AudioListener.pause = Paused;
        }

        void OnDestroy()
        {
            if (Paused) { Time.timeScale = 1; AudioListener.pause = false; }
        }
    }
}
