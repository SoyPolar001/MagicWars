using UnityEngine;
using UnityEngine.InputSystem;

namespace MagicWars
{
    /// <summary>
    /// Estado general de la partida: menú de modos, pausa, reinicio, marcador de entrenamiento
    /// y si el combate está activo. La interfaz se dibuja en <see cref="ArenaHud"/>.
    /// </summary>
    public sealed class ArenaSession : MonoBehaviour
    {
        public Wizard Player;
        public ArenaMode Mode;
        public int Defeated { get; private set; }
        public bool Paused { get; private set; }
        public bool MenuOpen { get; private set; }
        public bool LobbyOpen { get; private set; }
        public bool InputLost { get; private set; }
        public int MenuSelection { get; private set; }
        /// <summary>Pantalla de selección de elemento (antes del entrenamiento o del duelo contra la IA).</summary>
        public bool ClassSelectOpen { get; private set; }
        /// <summary>Modo que empezará al confirmar el elemento.</summary>
        public ArenaMode PendingMode { get; private set; }
        /// <summary>Elemento resaltado en la selección (0 = fuego, 1 = hielo).</summary>
        public Element ClassSelection { get; private set; }
        public bool IsDuel => Mode != ArenaMode.Training;
        public bool IsLocal => Mode == ArenaMode.LocalDuel;
        /// <summary>Falso durante la prueba automática con teclado: los mandos reales no tocan el menú.</summary>
        public static bool PadsInMenu = true;

        public static readonly Element[] Selectable = { Element.Fire, Element.Ice };

        /// <summary>Abre la selección de elemento para un modo de una persona, con el dispositivo que eligió el modo.</summary>
        public void OpenClassSelect(ArenaMode mode, Gamepad pad = null)
        {
            SetPaused(false);
            LocalPlayers.SoloPad = pad;
            LocalPlayers.SoloUsesPad = pad != null;
            PendingMode = mode;
            ClassSelection = ArenaWorld.ChosenElements[0];
            MenuOpen = false;
            LobbyOpen = false;
            ClassSelectOpen = true;
            ApplyCombatState();
        }

        /// <summary>Confirma el elemento y empieza el modo pendiente.</summary>
        public void ConfirmClass(Element element)
        {
            if (!ClassSelectOpen) return;
            ArenaWorld.ChosenElements[0] = element;
            ClassSelectOpen = false;
            ChooseMode(PendingMode);
        }

        /// <summary>Cambia el elemento de un jugador del duelo local (1 o 2).</summary>
        public void SetLocalElement(int slot, Element element)
        {
            if (slot < 1 || slot > 2) return;
            ArenaWorld.ChosenElements[slot - 1] = element;
        }

        static Element Other(Element element) => element == Element.Ice ? Element.Fire : Element.Ice;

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
            if (index == 0) OpenClassSelect(ArenaMode.Training, pad);
            else if (index == 1) OpenClassSelect(ArenaMode.Duel, pad);
            else if (index == 2) OpenLocalLobby();
            else if (!Application.isEditor) Quit();
        }
        public float CounterPop { get; private set; }
        DuelMatch duel;

        public DuelMatch Duel => duel ? duel : duel = GetComponent<DuelMatch>();

        /// <summary>Falso en el menú, durante la cuenta atrás y tras acabar una ronda del duelo.</summary>
        public bool CombatLive => !MenuOpen && !LobbyOpen && !ClassSelectOpen && !Paused && !InputLost && (!IsDuel || !Duel || Duel.State == RoundState.Fight);

        public void RegisterHit(PracticeTarget target) { Defeated++; CounterPop = 1; }
        public void RegisterHit() => RegisterHit(null);

        public void OpenMenu()
        {
            InputLost = false;
            SetPaused(false);
            MenuOpen = true;
            LobbyOpen = false;
            ClassSelectOpen = false;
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
        public bool RequestRematch() => IsDuel && Duel && Duel.Rematch();

        public void RestartCurrent()
        {
            SetPaused(false);
            if (IsDuel && Duel)
            {
                if (Duel.State == RoundState.Over) Duel.Rematch();
                else Duel.RestartRound();
            }
            else ArenaWorld.Restart(ArenaMode.Training);
        }

        void Update()
        {
            CounterPop = Mathf.Max(0, CounterPop - Time.unscaledDeltaTime * 3);
            var keys = PlayerWizardInput.ForcedKeyboard ?? Keyboard.current;
            if (ClassSelectOpen) HandleClassSelect(keys);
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
                LocalPlayers.PollJoin();
                HandleLobbyElements(keys);
                if (back || keys != null && keys.escapeKey.wasPressedThisFrame) OpenMenu();
                else if (LocalPlayers.Ready && ((keys != null && keys.enterKey.wasPressedThisFrame) || LocalPlayers.StartPressed())) StartLocal();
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
        /// Selección de elemento de una persona: teclado (←/→ o A/D, Enter; 1 = fuego, 2 = hielo; Esc vuelve)
        /// y, si el modo se eligió con un mando, ese mando (cruceta o stick, A confirma, B vuelve).
        /// </summary>
        void HandleClassSelect(Keyboard keys)
        {
            bool left = false, right = false, confirm = false, back = false;
            if (keys != null)
            {
                if (keys.digit1Key.wasPressedThisFrame || keys.numpad1Key.wasPressedThisFrame) { ConfirmClass(Element.Fire); return; }
                if (keys.digit2Key.wasPressedThisFrame || keys.numpad2Key.wasPressedThisFrame) { ConfirmClass(Element.Ice); return; }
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
            }
            if (back) { OpenMenu(); return; }
            if (left) ClassSelection = Element.Fire;
            if (right) ClassSelection = Element.Ice;
            if (confirm) ConfirmClass(ClassSelection);
        }

        /// <summary>
        /// Cada jugador del duelo local cambia su elemento solo con su dispositivo asignado:
        /// J1 con teclado (A/D o flechas) si juega con teclado y ratón, o con la cruceta de su mando;
        /// J2 con la cruceta (o el stick izquierdo) de su mando.
        /// </summary>
        void HandleLobbyElements(Keyboard keys)
        {
            if (!LocalPlayers.TwoPads && keys != null &&
                (keys.aKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame))
            {
                bool left = keys.aKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame;
                SetLocalElement(1, left ? Element.Fire : Element.Ice);
            }
            for (int slot = 1; slot <= 2; slot++)
            {
                if (slot == 1 && !LocalPlayers.TwoPads) continue;
                var pad = LocalPlayers.GetPad(slot);
                if (!LocalPlayers.Connected(pad)) continue;
                if (pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame) SetLocalElement(slot, Element.Fire);
                if (pad.dpad.right.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame) SetLocalElement(slot, Element.Ice);
                if (pad.dpad.up.wasPressedThisFrame || pad.dpad.down.wasPressedThisFrame) SetLocalElement(slot, Other(ArenaWorld.ChosenElements[slot - 1]));
            }
        }

        void HandleKeys(Keyboard keys)
        {
            if (MenuOpen)
            {
                if (keys.digit1Key.wasPressedThisFrame || keys.numpad1Key.wasPressedThisFrame) SelectMenu(0);
                else if (keys.digit2Key.wasPressedThisFrame || keys.numpad2Key.wasPressedThisFrame) SelectMenu(1);
                else if (keys.digit3Key.wasPressedThisFrame || keys.numpad3Key.wasPressedThisFrame) SelectMenu(2);
                else if (!Application.isEditor && (keys.digit4Key.wasPressedThisFrame || keys.numpad4Key.wasPressedThisFrame)) Quit();
                return;
            }
            bool over = IsDuel && Duel && Duel.State == RoundState.Over;
            if (keys.escapeKey.wasPressedThisFrame && Player && (IsDuel || !Player.IsDead)) SetPaused(!Paused);
            if ((Paused || over || (Player && Player.IsDead)) && keys.mKey.wasPressedThisFrame) { OpenMenu(); return; }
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
                if (!PadsInMenu) return;
                foreach (var pad in Gamepad.all)
                {
                    if (pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame) MenuSelection = (MenuSelection + 1) % (Application.isEditor ? 3 : 4);
                    if (pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame) MenuSelection = (MenuSelection + (Application.isEditor ? 2 : 3)) % (Application.isEditor ? 3 : 4);
                    if (pad.buttonSouth.wasPressedThisFrame) { SelectMenu(MenuSelection, pad); return; }
                }
                return;
            }
            bool missing = IsLocal ? LocalPlayers.Missing : LocalPlayers.SoloUsesPad && !LocalPlayers.Connected(LocalPlayers.SoloPad);
            if (missing)
            {
                InputLost = true;
                SetPaused(true);
                if (IsLocal) LocalPlayers.PollJoin();
                else foreach (var pad in Gamepad.all)
                    if (pad.buttonSouth.wasPressedThisFrame) { LocalPlayers.SoloPad = pad; break; }
            }
            else InputLost = false;
            if (InputLost) return;
            bool start = IsLocal ? LocalPlayers.StartPressed() : LocalPlayers.Connected(LocalPlayers.SoloPad) && LocalPlayers.SoloPad.startButton.wasPressedThisFrame;
            bool confirm = IsLocal ? LocalPlayers.RematchPressed() : LocalPlayers.Connected(LocalPlayers.SoloPad) && LocalPlayers.SoloPad.buttonSouth.wasPressedThisFrame;
            if (start) SetPaused(!Paused);
            if (!Paused && IsDuel && Duel && Duel.CanRematch && confirm) RequestRematch();
            if (Paused)
            {
                bool back = IsLocal ? LocalPlayers.Connected(LocalPlayers.First) && LocalPlayers.First.selectButton.wasPressedThisFrame || LocalPlayers.Connected(LocalPlayers.Second) && LocalPlayers.Second.selectButton.wasPressedThisFrame : LocalPlayers.Connected(LocalPlayers.SoloPad) && LocalPlayers.SoloPad.selectButton.wasPressedThisFrame;
                if (back) OpenMenu();
            }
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
