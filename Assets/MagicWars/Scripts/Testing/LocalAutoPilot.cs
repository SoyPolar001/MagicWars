using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace MagicWars.Testing
{
    /// <summary>Prueba de integración con dispositivos virtuales, por la misma ruta que los controles reales.</summary>
    public sealed class LocalAutoPilot : MonoBehaviour
    {
        public static Action<bool> Finished;
        public static string Output = "PrototypeChecks/local";
        readonly List<string> lines = new List<string>();
        Keyboard keyboard;
        Mouse mouse;
        Gamepad pad, extra;
        GamepadState padState, extraState;
        KeyboardState keyState;
        MouseState mouseState;
        bool oldMouse;
        InputSettings.BackgroundBehavior oldBackground;
        int errors;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = Environment.GetCommandLineArgs();
            if (!args.Contains("-magicwars-localtest")) return;
            int outputIndex = Array.IndexOf(args, "-magicwars-local-out");
            if (outputIndex >= 0 && outputIndex + 1 < args.Length) Output = args[outputIndex + 1];
            new GameObject("Prueba de duelo local").AddComponent<LocalAutoPilot>();
        }
        void Awake() { DontDestroyOnLoad(gameObject); }
        void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception) { errors++; lines.Add("ERROR: " + message); }
        }
        void Update()
        {
            if (keyboard != null) InputSystem.QueueStateEvent(keyboard, keyState);
            if (mouse != null) InputSystem.QueueStateEvent(mouse, mouseState);
            if (LocalPlayers.Connected(pad)) InputSystem.QueueStateEvent(pad, padState);
            if (LocalPlayers.Connected(extra)) InputSystem.QueueStateEvent(extra, extraState);
        }
        IEnumerator Start()
        {
            Application.logMessageReceived += OnLog;
            oldBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            oldMouse = ArenaHud.AcceptMouse;
            ArenaHud.AcceptMouse = false;
            keyboard = InputSystem.AddDevice<Keyboard>("Prueba local - teclado");
            mouse = InputSystem.AddDevice<Mouse>("Prueba local - ratón");
            pad = InputSystem.AddDevice<Gamepad>("Prueba local - mando 1");
            extra = InputSystem.AddDevice<Gamepad>("Prueba local - mando 2");
            PlayerWizardInput.ForcedKeyboard = keyboard;
            PlayerWizardInput.ForcedMouse = mouse;
            Directory.CreateDirectory(Output);
            bool success = true;
            IEnumerator test = Run();
            while (true)
            {
                object next;
                try { if (!test.MoveNext()) break; next = test.Current; }
                catch (Exception e) { lines.Add("FAIL: " + e); success = false; break; }
                yield return next;
            }
            success &= errors == 0;
            lines.Add(success ? "RESULT: PASS" : "RESULT: FAIL");
            File.WriteAllLines(Path.Combine(Output, "informe.txt"), lines);
            Debug.Log(success ? "MAGIC_WARS_LOCAL_PASSED" : "MAGIC_WARS_LOCAL_FAILED");
            Cleanup();
            Finished?.Invoke(success);
            if (Application.isEditor) Destroy(gameObject);
            else StartCoroutine(QuitSoon(success));
        }
        IEnumerator QuitSoon(bool success)
        {
            yield return new WaitForSecondsRealtime(.4f);
            Application.Quit(success ? 0 : 1);
        }
        IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(.4f);
            LocalPlayers.Reset();
            ArenaWorld.Session.OpenLocalLobby();
            Check(!ArenaWorld.Session.StartLocal(), "No comienza sin mando de J2");
            padState = new GamepadState().WithButton(GamepadButton.South);
            yield return new WaitForSecondsRealtime(.12f);
            padState = default;
            yield return new WaitForSecondsRealtime(.12f);
            Check(LocalPlayers.Ready && LocalPlayers.Second == pad && LocalPlayers.First == null, "A une el mando a J2 y conserva teclado para J1");
            Check(!LocalPlayers.Join(extra), "Un tercer dispositivo no roba un puesto asignado");
            // Elección de elemento: cada uno con su dispositivo.
            ArenaWorld.ChosenElements[0] = ArenaWorld.ChosenElements[1] = Element.Fire;
            yield return PadTap(GamepadButton.DpadRight);
            Check(ArenaWorld.ChosenElements[1] == Element.Ice && ArenaWorld.ChosenElements[0] == Element.Fire, "La cruceta del mando de J2 elige hielo solo para J2");
            yield return KeyTap(Key.D);
            Check(ArenaWorld.ChosenElements[0] == Element.Ice && ArenaWorld.ChosenElements[1] == Element.Ice, "El teclado elige el elemento de J1 sin tocar el de J2 (ambos hielo)");
            yield return KeyTap(Key.A);
            Check(ArenaWorld.ChosenElements[0] == Element.Fire && ArenaWorld.ChosenElements[1] == Element.Ice, "J1 vuelve a fuego con A");
            var extraBefore = ArenaWorld.ChosenElements[1];
            extraState = new GamepadState().WithButton(GamepadButton.DpadLeft);
            yield return new WaitForSecondsRealtime(.12f);
            extraState = default;
            yield return new WaitForSecondsRealtime(.12f);
            Check(ArenaWorld.ChosenElements[1] == extraBefore && ArenaWorld.ChosenElements[0] == Element.Fire, "Un mando sin asignar no cambia ningún elemento");
            Screenshot("01-sala");
            yield return new WaitForSecondsRealtime(.12f);
            keyState = new KeyboardState(Key.Enter);
            yield return new WaitForSecondsRealtime(.12f);
            keyState = default;
            yield return new WaitForSecondsRealtime(.12f);
            var p1 = ArenaWorld.Player;
            var p2 = ArenaWorld.Rival;
            Check(ArenaWorld.Mode == ArenaMode.LocalDuel && p1 && p2, "Enter inicia duelo local");
            Check(p1.Element == Element.Fire && p2.Element == Element.Ice && p2.Kit is IceSpells && p1.Look.Marker != p2.Look.Marker, "J1 de fuego contra J2 de hielo, con marcadores distintos");
            Check(p1.Brain is PlayerWizardInput && p2.Brain is PlayerWizardInput && UnityEngine.Object.FindObjectsByType<DuelAI>().Length == 0, "Dos jugadores humanos y ninguna IA");
            padState = new GamepadState { rightTrigger = 1, leftStick = Vector2.right, rightStick = Vector2.left };
            yield return new WaitForSecondsRealtime(.2f);
            Vector3 countdownOffset = p2.transform.position - ArenaWorld.DuelRivalSpawn;
            countdownOffset.y = 0; // el controlador se asienta sobre el suelo por gravedad
            Check(p2.PrimaryCasts == 0 && countdownOffset.magnitude < .02f, "Cuenta atrás bloquea disparo y movimiento del mando");
            padState = default;
            yield return new WaitForSecondsRealtime(3.1f);
            Check(ArenaWorld.Session.Duel.State == RoundState.Fight, "La ronda inicia tras la cuenta atrás");
            Vector3 pos1 = p1.transform.position, pos2 = p2.transform.position;
            keyState = new KeyboardState(Key.W);
            padState = new GamepadState { leftStick = Vector2.right * .8f, rightStick = Vector2.left, rightTrigger = 1 };
            yield return new WaitForSecondsRealtime(.3f);
            keyState = default; padState = default;
            Check(p1.transform.position.z > pos1.z + .3f && p2.transform.position.x > pos2.x + .3f, "Teclado y mando mueven solo su mago al mismo tiempo");
            Check(p2.PrimaryCasts > 0 && p1.PrimaryCasts == 0, "Gatillo de J2 no dispara para J1");
            Check(Vector3.Dot(p2.AimDirection, Vector3.left) > .99f, "Stick derecho apunta de forma independiente al movimiento");
            yield return new WaitForSecondsRealtime(.15f);
            Check(Vector3.Dot(p2.AimDirection, Vector3.left) > .99f, "Soltar el stick conserva la dirección de apuntado");
            int shots2 = p2.PrimaryCasts;
            mouseState = new MouseState { position = Camera.main.WorldToScreenPoint(p2.transform.position + Vector3.up * ArenaWorld.ShotHeight) }.WithButton(MouseButton.Left);
            yield return new WaitForSecondsRealtime(.25f);
            mouseState = default;
            Check(p1.PrimaryCasts > 0 && p2.PrimaryCasts == shots2, "Ratón de J1 no dispara para J2");
            padState = new GamepadState { leftTrigger = 1, rightStick = Vector2.down * .6f };
            yield return new WaitForSecondsRealtime(.15f);
            padState = default;
            yield return new WaitForSecondsRealtime(.05f);
            Check(p2.SecondaryWait > 3 && p1.SecondaryWait == 0 && IceWall.Active.Count == 1 && IceWall.Active[0].Caster == p2, "LT levanta el muro de hielo solo para J2");
            int iceShards = p2.PrimaryCasts;
            padState = new GamepadState { rightTrigger = 1, rightStick = Vector2.down };
            yield return new WaitForSecondsRealtime(.3f);
            padState = default;
            Check(p2.PrimaryCasts > iceShards, "RT dispara esquirlas de hielo para J2");
            Screenshot("02b-muro");
            padState = new GamepadState { leftStick = Vector2.left }.WithButton(GamepadButton.South);
            yield return new WaitForSecondsRealtime(.1f);
            padState = default;
            Check(p2.DashWait > 0 && p1.DashWait == 0, "A esquiva solo para J2");
            Screenshot("02-combate");
            yield return new WaitForSecondsRealtime(.12f);
            padState = new GamepadState().WithButton(GamepadButton.Start);
            yield return new WaitForSecondsRealtime(.1f);
            padState = default;
            Check(ArenaWorld.Session.Paused && Time.timeScale == 0, "Start pausa a ambos jugadores");
            pos1 = p1.transform.position; pos2 = p2.transform.position;
            yield return new WaitForSecondsRealtime(.2f);
            Check(p1.transform.position == pos1 && p2.transform.position == pos2, "Nadie avanza durante la pausa");
            InputSystem.RemoveDevice(pad);
            yield return new WaitForSecondsRealtime(.15f);
            Check(ArenaWorld.Session.InputLost && ArenaWorld.Session.Paused, "Desconexión muestra pausa de reconexión");
            Screenshot("03-desconexion");
            yield return new WaitForSecondsRealtime(.12f);
            pad = InputSystem.AddDevice<Gamepad>("Mando de reemplazo");
            padState = new GamepadState().WithButton(GamepadButton.South);
            yield return new WaitForSecondsRealtime(.15f);
            padState = default;
            yield return new WaitForSecondsRealtime(.12f);
            Check(LocalPlayers.Second == pad && !ArenaWorld.Session.InputLost && ArenaWorld.Session.Paused, "Reemplazo recupera J2 y espera confirmación para continuar");
            padState = new GamepadState().WithButton(GamepadButton.Start);
            yield return new WaitForSecondsRealtime(.12f);
            padState = default;
            yield return new WaitForSecondsRealtime(.6f);
            Check(!ArenaWorld.Session.Paused && ArenaWorld.Session.CombatLive, "Start reanuda tras reconectar");
            p2.TakeDamage(10000, Vector3.forward, Teams.Player);
            yield return new WaitForSecondsRealtime(1f);
            Check(ArenaWorld.Session.Duel.PlayerWins == 1 && ArenaWorld.Session.Duel.State == RoundState.Over, "Victoria de J1 actualiza marcador y termina la ronda");
            Screenshot("04-resultado");
            yield return new WaitForSecondsRealtime(.12f);
            padState = new GamepadState().WithButton(GamepadButton.South);
            yield return new WaitForSecondsRealtime(.12f);
            padState = default;
            Check(ArenaWorld.Session.Duel.Round == 2 && ArenaWorld.Session.Duel.State == RoundState.Countdown, "A inicia revancha conservando marcador");
            for (int i = 0; i < 3; i++)
            {
                ArenaWorld.Session.RestartCurrent();
                yield return new WaitForSecondsRealtime(.1f);
                Check(UnityEngine.Object.FindObjectsByType<Wizard>().Length == 2 && MagicProjectile.Active.Count == 0 && EmberSeal.Active.Count == 0 &&
                      IceWall.Active.Count == 0 && UnityEngine.Object.FindObjectsByType<IceWall>().Length == 0 && !p1.IsSlowed && !p2.IsSlowed,
                      "Reinicio local " + (i + 1) + " sin duplicados, muros ni hechizos pendientes");
            }
            ArenaWorld.Session.OpenLocalLobby();
            ArenaWorld.Session.ToggleLocalLayout();
            Check(LocalPlayers.TwoPads && !LocalPlayers.Ready, "Dos mandos exige dos asignaciones nuevas");
            Check(LocalPlayers.Join(pad) && LocalPlayers.Join(extra) && !LocalPlayers.Join(pad), "Dos mandos distintos ocupan J1 y J2 sin duplicar dispositivo");
            ArenaWorld.ChosenElements[0] = ArenaWorld.ChosenElements[1] = Element.Fire;
            yield return PadTap(GamepadButton.DpadRight);
            Check(ArenaWorld.ChosenElements[0] == Element.Ice && ArenaWorld.ChosenElements[1] == Element.Fire, "Con dos mandos, el mando de J1 elige solo para J1");
            yield return KeyTap(Key.A);
            Check(ArenaWorld.ChosenElements[0] == Element.Ice, "Con dos mandos, el teclado no cambia el elemento de J1");
            extraState = new GamepadState().WithButton(GamepadButton.DpadRight);
            yield return new WaitForSecondsRealtime(.12f);
            extraState = default;
            yield return new WaitForSecondsRealtime(.12f);
            Check(ArenaWorld.ChosenElements[0] == Element.Ice && ArenaWorld.ChosenElements[1] == Element.Ice, "El mando de J2 elige hielo: ambos pueden ser del mismo elemento");
            Screenshot("05a-sala-dos-mandos");
            Check(ArenaWorld.Session.StartLocal(), "Duelo con dos mandos puede comenzar");
            yield return new WaitForSecondsRealtime(3.3f);
            p1 = ArenaWorld.Player; p2 = ArenaWorld.Rival;
            Check(p1.Element == Element.Ice && p2.Element == Element.Ice && p1.Look.Marker != p2.Look.Marker && p1.Look.RobeMaterial != p2.Look.RobeMaterial,
                "Dos magos de hielo se distinguen por marcador y túnica");
            pos1 = p1.transform.position; pos2 = p2.transform.position;
            padState = new GamepadState { leftStick = Vector2.right, rightStick = Vector2.up };
            extraState = new GamepadState { leftStick = Vector2.left, rightStick = Vector2.down, rightTrigger = 1 };
            keyState = new KeyboardState(Key.W);
            yield return new WaitForSecondsRealtime(.3f);
            padState = extraState = default; keyState = default;
            Check(p1.transform.position.x > pos1.x + .3f && p2.transform.position.x < pos2.x - .3f, "Cada mando controla un jugador distinto");
            Check(Mathf.Abs(p1.transform.position.z - pos1.z) < .1f && p1.PrimaryCasts == 0 && p2.PrimaryCasts > 0, "Teclado no mueve a J1 cuando está asignado al mando");
            Screenshot("05-dos-mandos");
            yield return new WaitForSecondsRealtime(.12f);
            // Una persona con mando: menú → elección de elemento con la cruceta → entrenamiento.
            ArenaWorld.Session.OpenMenu();
            ArenaWorld.ChosenElements[0] = Element.Fire;
            yield return new WaitForSecondsRealtime(.12f);
            yield return PadTap(GamepadButton.South);
            Check(ArenaWorld.Session.ClassSelectOpen && LocalPlayers.SoloUsesPad && LocalPlayers.SoloPad == pad && ArenaWorld.Session.PendingMode == ArenaMode.Training,
                "A en el menú abre la elección de elemento con ese mando");
            yield return PadTap(GamepadButton.DpadRight);
            Check(ArenaWorld.Session.ClassSelection == Element.Ice, "La cruceta resalta el hielo");
            Screenshot("06-elegir-elemento-mando");
            yield return PadTap(GamepadButton.South);
            yield return new WaitForSecondsRealtime(.2f);
            Check(ArenaWorld.Mode == ArenaMode.Training && ArenaWorld.Player.Element == Element.Ice && ((PlayerWizardInput)ArenaWorld.Player.Brain).AssignedPad == pad,
                "Entrenamiento de hielo con el mando que eligió");
            LocalPlayers.SoloUsesPad = false;
            ArenaWorld.Session.ChooseMode(ArenaMode.Duel);
            yield return new WaitForSecondsRealtime(.2f);
            Check(ArenaWorld.Rival.Brain is DuelAI && ArenaWorld.Rival.Element == Element.Fire && ArenaWorld.Player.Element == Element.Ice && !((PlayerWizardInput)ArenaWorld.Player.Brain).UsesGamepad,
                "Duelo contra IA: tú de hielo con teclado, rival de fuego original");

            // Ajustes solo con mando: menú → cruceta hasta «Ajustes» → A; la cruceta cambia valores; B vuelve.
            GameSettings.UseProfile("PruebaLocal");
            GameSettings.DeleteSaved();
            GameSettings.Load();
            var session = ArenaWorld.Session;
            session.OpenMenu();
            yield return new WaitForSecondsRealtime(.12f);
            int steps = (3 - session.MenuSelection + ArenaSession.MenuCount) % ArenaSession.MenuCount;
            for (int i = 0; i < steps; i++) yield return PadTap(GamepadButton.DpadDown);
            Check(session.MenuSelection == 3, "La cruceta llega a «Ajustes» en el menú de modos");
            yield return PadTap(GamepadButton.South);
            Check(session.SettingsOpen && session.MenuOpen && session.SettingsSelection == 0, "A abre los ajustes con el mando");
            yield return PadTap(GamepadButton.DpadLeft);
            yield return PadTap(GamepadButton.DpadLeft);
            Check(Mathf.Approximately(GameSettings.Volume, .8f) && Mathf.Approximately(AudioListener.volume, .8f), "Cruceta izquierda baja el volumen (80 %)");
            yield return PadTap(GamepadButton.DpadDown);
            yield return PadTap(GamepadButton.DpadLeft);
            Check(session.SettingsSelection == 1 && Mathf.Approximately(GameSettings.Shake, .9f), "Cruceta abajo y a la izquierda: temblor al 90 %");
            yield return PadTap(GamepadButton.DpadDown);
            yield return PadTap(GamepadButton.DpadRight);
            Check(session.SettingsSelection == 2 && GameSettings.Difficulty == AIDifficulty.Dificil, "Cruceta a la derecha: dificultad Difícil");
            Screenshot("07-ajustes-mando");
            yield return PadTap(GamepadButton.DpadDown);
            yield return PadTap(GamepadButton.South);
            Check(GameSettings.AreDefaults && session.SettingsOpen, "A sobre «Restaurar valores originales» los recupera");
            yield return PadTap(GamepadButton.East);
            Check(!session.SettingsOpen && session.MenuOpen, "B cierra los ajustes y vuelve al menú");

            // En la pausa, Y abre los ajustes; B vuelve a la pausa; Start reanuda.
            LocalPlayers.SoloPad = pad;
            LocalPlayers.SoloUsesPad = true;
            session.ChooseMode(ArenaMode.Training);
            yield return new WaitForSecondsRealtime(.3f);
            session = ArenaWorld.Session;
            yield return PadTap(GamepadButton.Start);
            Check(session.Paused, "Start pausa el entrenamiento con mando");
            yield return PadTap(GamepadButton.North);
            Check(session.SettingsOpen && session.Paused && Time.timeScale == 0, "Y en la pausa abre los ajustes");
            yield return PadTap(GamepadButton.DpadLeft);
            Check(Mathf.Approximately(GameSettings.Volume, .9f), "El volumen también se cambia desde la pausa");
            Screenshot("08-pausa-ajustes-mando");
            yield return PadTap(GamepadButton.East);
            Check(!session.SettingsOpen && session.Paused, "B vuelve a la pausa");
            yield return PadTap(GamepadButton.Start);
            Check(!session.Paused && session.CombatLive, "Start reanuda después de los ajustes");
            GameSettings.DeleteSaved();
            GameSettings.UseProfile(null);
            LocalPlayers.SoloUsesPad = false;
            LocalPlayers.SoloPad = null;
            ArenaWorld.Session.OpenMenu();
        }

        IEnumerator PadTap(GamepadButton button)
        {
            padState = new GamepadState().WithButton(button);
            yield return new WaitForSecondsRealtime(.12f);
            padState = default;
            yield return new WaitForSecondsRealtime(.12f);
        }

        IEnumerator KeyTap(Key key)
        {
            keyState = new KeyboardState(key);
            yield return new WaitForSecondsRealtime(.12f);
            keyState = default;
            yield return new WaitForSecondsRealtime(.12f);
        }
        void Check(bool ok, string message)
        {
            if (!ok) throw new Exception(message);
            lines.Add("PASS: " + message);
        }
        void Screenshot(string name) { ScreenCapture.CaptureScreenshot(Path.Combine(Output, name + ".png")); }
        void Cleanup()
        {
            Application.logMessageReceived -= OnLog;
            PlayerWizardInput.ForcedKeyboard = null; PlayerWizardInput.ForcedMouse = null;
            foreach (var device in new InputDevice[] { keyboard, mouse, pad, extra }) if (device != null && device.added) InputSystem.RemoveDevice(device);
            keyboard = null; mouse = null; pad = extra = null;
            LocalPlayers.Reset();
            if (GameSettings.Profile.Contains("PruebaLocal")) { GameSettings.DeleteSaved(); GameSettings.UseProfile(null); }
            ArenaHud.AcceptMouse = oldMouse;
            InputSystem.settings.backgroundBehavior = oldBackground;
            Time.timeScale = 1; AudioListener.pause = false;
        }
    }
}
