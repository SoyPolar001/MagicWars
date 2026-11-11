using UnityEngine;
using UnityEngine.InputSystem;

namespace MagicWars
{
    /// <summary>
    /// Grimorio (probar cualquiera de los 40 hechizos) y Pruebas de la Academia (ocho desafíos): pantallas, controles y
    /// ejercicios en la arena de entrenamiento. Todo se puede recorrer con teclado, ratón o mando.
    /// </summary>
    public sealed partial class ArenaSession
    {
        /// <summary>Ficha del Grimorio abierta (clases, sus cinco hechizos y la ficha del resaltado).</summary>
        public bool GrimoireOpen { get; private set; }
        /// <summary>Lista de las Pruebas de la Academia abierta.</summary>
        public bool AcademyOpen { get; private set; }
        public const int GrimoireMenuIndex = 4, AcademyMenuIndex = 5;

        /// <summary>Durante un ejercicio, el resultado está en pantalla (el combate se detiene).</summary>
        static bool DrillResultShowing => Drill.Director && Drill.Director.Finished;

        public void OpenGrimoire()
        {
            SetPaused(false);
            MenuOpen = LobbyOpen = BattleLobbyOpen = ClassSelectOpen = SettingsOpen = AcademyOpen = false;
            InputLost = false;
            GrimoireOpen = true;
            ApplyCombatState();
        }

        public void OpenAcademy()
        {
            SetPaused(false);
            MenuOpen = LobbyOpen = BattleLobbyOpen = ClassSelectOpen = SettingsOpen = GrimoireOpen = false;
            InputLost = false;
            AcademyOpen = true;
            ApplyCombatState();
        }

        // ---------- Grimorio ----------

        public void SelectGrimoireClass(Element element)
        {
            if (System.Array.IndexOf(Selectable, element) < 0) return;
            if (Drill.GrimoireClass != element) Drill.GrimoireIndex = 0;
            Drill.GrimoireClass = element;
        }

        public void StepGrimoireClass(int direction)
        {
            int i = System.Array.IndexOf(Selectable, Drill.GrimoireClass);
            SelectGrimoireClass(Selectable[((i < 0 ? 0 : i) + direction % Selectable.Length + Selectable.Length) % Selectable.Length]);
        }

        public void SelectGrimoireSpell(int index) => Drill.GrimoireIndex = Mathf.Clamp(index, 0, SpellBook.Count(Drill.GrimoireClass) - 1);

        public void StepGrimoireSpell(int direction)
        {
            int n = SpellBook.Count(Drill.GrimoireClass);
            Drill.GrimoireIndex = ((Drill.GrimoireIndex + direction) % n + n) % n;
        }

        /// <summary>«Probar»: entra en la arena con el hechizo resaltado en el botón 1 y su situación preparada.</summary>
        public void TryGrimoireSpell(Gamepad pad = null)
        {
            LocalPlayers.SoloPad = pad;
            LocalPlayers.SoloUsesPad = pad != null;
            Drill.SetupGrimoire(Drill.GrimoireClass, Drill.GrimoireIndex);
            StartDrill();
        }

        // ---------- Academia ----------

        public void SelectChallenge(int index) => Drill.AcademyIndex = Mathf.Clamp(index, 0, Academy.Count - 1);
        public void StepChallenge(int direction) => Drill.AcademyIndex = ((Drill.AcademyIndex + direction) % Academy.Count + Academy.Count) % Academy.Count;

        public void StartChallenge(int index, Gamepad pad = null)
        {
            LocalPlayers.SoloPad = pad;
            LocalPlayers.SoloUsesPad = pad != null;
            Drill.SetupAcademy(index);
            StartDrill();
        }

        /// <summary>Reintento inmediato (misma situación desde el principio).</summary>
        public void RetryDrill()
        {
            if (!Drill.Active) return;
            if (Drill.Mode == DrillMode.Academy) Drill.Attempt++;
            StartDrill();
        }

        /// <summary>Tras superar un desafío: el siguiente de la lista.</summary>
        public void NextChallenge()
        {
            if (Drill.Mode != DrillMode.Academy) return;
            Drill.SetupAcademy(Drill.Challenge + 1);
            StartDrill();
        }

        /// <summary>Desde la arena: vuelve a la ficha del hechizo que se probaba (Grimorio) o a la lista de desafíos (Academia).</summary>
        public bool BackFromDrill()
        {
            if (Drill.Mode == DrillMode.Grimoire) { OpenGrimoire(); return true; }
            if (Drill.Mode == DrillMode.Academy) { Drill.AcademyIndex = Drill.Challenge; OpenAcademy(); return true; }
            return false;
        }

        void StartDrill()
        {
            SetPaused(false);
            GrimoireOpen = AcademyOpen = false;
            ArenaWorld.ShowMenuOnStart = false;
            ArenaWorld.Restart(ArenaMode.Training);
        }

        // ---------- Controles ----------

        static bool Digit(Keyboard keys, int n) =>
            n >= 1 && n <= 9 && (keys[Key.Digit1 + (n - 1)].wasPressedThisFrame || keys[Key.Numpad1 + (n - 1)].wasPressedThisFrame);

        static bool Enter(Keyboard keys) => keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame;

        /// <summary>
        /// Grimorio. Teclado: ← / → (o A / D) clase, ↑ / ↓ (o W / S) hechizo, 1 a 8 clase, Enter probar, Esc o Retroceso volver.
        /// Mando: cruceta o stick (◄ ► clase, ▲ ▼ hechizo), LB / RB clase, A probar, B volver.
        /// </summary>
        void HandleGrimoire(Keyboard keys)
        {
            if (keys != null)
            {
                if (keys.escapeKey.wasPressedThisFrame || keys.backspaceKey.wasPressedThisFrame) { OpenMenu(); return; }
                for (int d = 1; d <= Selectable.Length; d++) if (Digit(keys, d)) SelectGrimoireClass(Selectable[d - 1]);
                if (keys.leftArrowKey.wasPressedThisFrame || keys.aKey.wasPressedThisFrame) StepGrimoireClass(-1);
                if (keys.rightArrowKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame) StepGrimoireClass(1);
                if (keys.upArrowKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame) StepGrimoireSpell(-1);
                if (keys.downArrowKey.wasPressedThisFrame || keys.sKey.wasPressedThisFrame) StepGrimoireSpell(1);
                // «Probar» solo en el Grimorio antiguo (pruebas automáticas); en Magos y hechizos la ficha se consulta.
                if (Legacy && Enter(keys)) { TryGrimoireSpell(); return; }
            }
            foreach (var pad in MenuPads())
            {
                if (pad.buttonEast.wasPressedThisFrame) { OpenMenu(); return; }
                if (pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame || pad.leftShoulder.wasPressedThisFrame) StepGrimoireClass(-1);
                if (pad.dpad.right.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame) StepGrimoireClass(1);
                if (pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame) StepGrimoireSpell(-1);
                if (pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame) StepGrimoireSpell(1);
                if (Legacy && (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame)) { TryGrimoireSpell(pad); return; }
            }
        }

        /// <summary>
        /// Lista de la Academia. Teclado: ↑ / ↓ (o W / S) elige, 1 a 8 empieza ese desafío, Enter empieza, Esc o Retroceso vuelve.
        /// Mando: cruceta o stick ▲ ▼, A empieza, B vuelve.
        /// </summary>
        void HandleAcademy(Keyboard keys)
        {
            if (keys != null)
            {
                if (keys.escapeKey.wasPressedThisFrame || keys.backspaceKey.wasPressedThisFrame) { OpenMenu(); return; }
                for (int d = 1; d <= Academy.Count; d++) if (Digit(keys, d)) { StartChallenge(d - 1); return; }
                if (keys.upArrowKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame) StepChallenge(-1);
                if (keys.downArrowKey.wasPressedThisFrame || keys.sKey.wasPressedThisFrame) StepChallenge(1);
                if (Enter(keys)) { StartChallenge(Drill.AcademyIndex); return; }
            }
            foreach (var pad in MenuPads())
            {
                if (pad.buttonEast.wasPressedThisFrame) { OpenMenu(); return; }
                if (pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame) StepChallenge(-1);
                if (pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame) StepChallenge(1);
                if (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame) { StartChallenge(Drill.AcademyIndex, pad); return; }
            }
        }

        /// <summary>
        /// Teclado en la arena de un ejercicio: Retroceso vuelve a la ficha o a la lista; con el resultado en pantalla,
        /// Enter (o N) pasa al siguiente desafío si se superó y reintenta si se falló. R reintenta siempre (ver <see cref="RestartCurrent"/>).
        /// </summary>
        bool HandleDrillKeys(Keyboard keys)
        {
            if (keys.backspaceKey.wasPressedThisFrame) return BackFromDrill();
            if (!DrillResultShowing || Paused) return false;
            bool won = Drill.Director.State == DrillDirector.Outcome.Won;
            if (won && (Enter(keys) || keys.nKey.wasPressedThisFrame)) { NextChallenge(); return true; }
            if (!won && Enter(keys)) { RetryDrill(); return true; }
            return false;
        }

        /// <summary>
        /// Mando en la arena de un ejercicio: Y reintenta (repite la situación), B vuelve a la ficha o a la lista;
        /// con el resultado en pantalla, A pasa al siguiente desafío (si se superó) o reintenta.
        /// </summary>
        bool HandleDrillPad()
        {
            var pad = LocalPlayers.SoloUsesPad ? LocalPlayers.SoloPad : null;
            if (!LocalPlayers.Connected(pad)) return false;
            if (pad.buttonEast.wasPressedThisFrame) return BackFromDrill();
            if (Paused) return false;
            if (pad.buttonNorth.wasPressedThisFrame) { RetryDrill(); return true; }
            if (DrillResultShowing && pad.buttonSouth.wasPressedThisFrame)
            {
                if (Drill.Director.State == DrillDirector.Outcome.Won) NextChallenge(); else RetryDrill();
                return true;
            }
            return false;
        }
    }
}
