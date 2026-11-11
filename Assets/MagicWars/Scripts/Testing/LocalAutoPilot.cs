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
        // Las pruebas antiguas recorren el menú de ocho modos y las salas sin la pantalla «Elige tu mago».
        void Awake() { DontDestroyOnLoad(gameObject); ArenaSession.Legacy = true; }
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
            // Fuego contra hielo con muro y el combo de agua y hielo usan hechizos retirados en la etapa de ataque (muro y charco):
            // esa parte sigue comprobando sus sistemas con el equipo anterior. Los dos duelos completos del final usan los tríos actuales.
            SpellBook.Legacy = true;
            lines.Add("(Hasta el combo de agua y hielo, con el equipo anterior: muro de hielo y charco)");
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
            yield return PadTap(GamepadButton.South);
            Check(LocalPlayers.Confirmed[1] && !LocalPlayers.Confirmed[0] && ArenaWorld.Mode != ArenaMode.LocalDuel, "A en el mando de J2 confirma solo a J2; el duelo espera a J1");
            Screenshot("01-sala");
            yield return new WaitForSecondsRealtime(.12f);
            keyState = new KeyboardState(Key.Enter);
            yield return new WaitForSecondsRealtime(.12f);
            keyState = default;
            yield return new WaitForSecondsRealtime(.12f);
            var p1 = ArenaWorld.Player;
            var p2 = ArenaWorld.Rival;
            Check(ArenaWorld.Mode == ArenaMode.LocalDuel && p1 && p2, "Enter confirma a J1 y, con los dos confirmados, empieza el duelo local");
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
            yield return PadTap(GamepadButton.South);
            Check(LocalPlayers.Confirmed[0] && !LocalPlayers.Confirmed[1], "A en el mando de J1 confirma solo a J1");
            extraState = new GamepadState().WithButton(GamepadButton.South);
            yield return new WaitForSecondsRealtime(.12f);
            extraState = default;
            yield return new WaitForSecondsRealtime(.12f);
            Check(ArenaWorld.Mode == ArenaMode.LocalDuel, "A en el mando de J2: los dos confirmados, empieza el duelo con dos mandos");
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
            int steps = (ArenaSession.SettingsMenuIndex - session.MenuSelection + ArenaSession.MenuCount) % ArenaSession.MenuCount;
            for (int i = 0; i < steps; i++) yield return PadTap(GamepadButton.DpadDown);
            Check(session.MenuSelection == ArenaSession.SettingsMenuIndex, "La cruceta llega a «Ajustes» en el menú de modos");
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

            for (var step = WaterCombo(); step.MoveNext();) yield return step.Current;
            for (var step = WaterPadPreview(); step.MoveNext();) yield return step.Current;
            SpellBook.Legacy = false;
            for (var step = FullDuelKeyboardAndPad(); step.MoveNext();) yield return step.Current;
            for (var step = FullDuelTwoPads(); step.MoveNext();) yield return step.Current;
            ArenaWorld.Session.OpenMenu();
        }

        // ---------- Agua ----------

        static Vector3 Ground(Vector3 v) => new Vector3(v.x, 0, v.z);

        void PointMouse(Vector3 world, bool click)
        {
            var state = new MouseState { position = Camera.main.WorldToScreenPoint(world) };
            mouseState = click ? state.WithButton(MouseButton.Left) : state;
        }

        /// <summary>Lleva a un mago con el stick izquierdo de su mando hasta un punto (entrada real del mando virtual).</summary>
        IEnumerator DriveTo(Wizard wizard, Vector3 goal, float timeout)
        {
            float start = Time.realtimeSinceStartup, end = start + timeout;
            while (Time.realtimeSinceStartup < end)
            {
                Vector3 d = Ground(goal - wizard.transform.position);
                if (d.magnitude < .15f) break;
                padState = new GamepadState { leftStick = new Vector2(d.x, d.z).normalized * Mathf.Clamp01(d.magnitude * 1.5f + .25f) };
                yield return null;
            }
            padState = default;
            lines.Add($"  {wizard.name} llega a ({goal.x:0.0}, {goal.z:0.0}) en {Time.realtimeSinceStartup - start:0.00} s (queda a {(Ground(goal - wizard.transform.position)).magnitude:0.00} m)");
            yield return new WaitForSecondsRealtime(.2f);
        }

        /// <summary>
        /// Prueba principal del agua: ronda local agua (J1, teclado y ratón) contra hielo (J2, mando).
        /// 1) J1 pone un charco entre las dos columnas delanteras; 2) J2 lo congela con una esquirla;
        /// 3) J2 se acerca rodeándolo y J1 lo empuja hacia el hielo, donde resbala; al salir recupera el control.
        /// </summary>
        IEnumerator WaterCombo()
        {
            var session = ArenaWorld.Session;
            LocalPlayers.Reset();
            session.OpenLocalLobby();
            yield return PadTap(GamepadButton.South); // J2 se une con su mando
            ArenaWorld.ChosenElements[0] = ArenaWorld.ChosenElements[1] = Element.Fire;
            yield return KeyTap(Key.D);
            yield return KeyTap(Key.D);
            yield return PadTap(GamepadButton.DpadRight);
            Check(ArenaWorld.ChosenElements[0] == Element.Water && ArenaWorld.ChosenElements[1] == Element.Ice, "Sala local: J1 elige agua (D dos veces) y J2 hielo (cruceta)");
            Screenshot("09-sala-agua-hielo");
            yield return PadTap(GamepadButton.South);
            yield return KeyTap(Key.Enter);
            var p1 = ArenaWorld.Player;
            var p2 = ArenaWorld.Rival;
            Check(p1.Kit is WaterSpells && p2.Kit is IceSpells && p1.Look.Marker == WizardLook.FirstMarker && p2.Look.Marker == WizardLook.SecondMarker,
                "Agua contra hielo con marcadores naranja (J1) y violeta (J2)");
            yield return new WaitForSecondsRealtime(3.2f);
            session = ArenaWorld.Session;
            Check(session.Duel.State == RoundState.Fight, "La ronda de agua contra hielo empieza");

            // J2 se acerca a J1 por el centro.
            yield return DriveTo(p2, new Vector3(0, 0, -4.4f), 4);
            Check((Ground(p2.transform.position) - new Vector3(0, 0, -4.4f)).magnitude < .4f, "J2 se acerca a J1 con el stick izquierdo");

            // 1) J1 apunta al hueco entre las dos columnas delanteras (detrás de J2): ve dónde caerá y cuánto cubrirá; Q lo lanza.
            Vector3 gap = new Vector3(0, 0, -1);
            PointMouse(gap, false);
            yield return new WaitForSecondsRealtime(.25f);
            var kit = (WaterSpells)p1.Kit;
            Check(kit.PreviewVisible && (kit.PreviewCenter - gap).magnitude < .2f && Mathf.Abs(kit.PreviewRadius - ElementSettings.Water.RadioCharco) < .01f,
                "Ratón: la vista previa muestra dónde caerá el charco y su radio antes de lanzarlo");
            Screenshot("10-combo-1-vista-previa");
            yield return KeyTap(Key.Q);
            Check(WaterPuddle.Active.Count == 1 && (WaterPuddle.Active[0].Center - gap).magnitude < .2f && p1.SecondaryWait > 0, "Paso 1: J1 coloca el charco entre las dos columnas");
            var puddle = WaterPuddle.Active[0];
            yield return new WaitForSecondsRealtime(.3f);
            Screenshot("11-combo-1-charco");

            // 2) J2 dispara una esquirla hacia el charco que tiene detrás: se congela.
            padState = new GamepadState { rightStick = Vector2.up, rightTrigger = 1 };
            yield return new WaitForSecondsRealtime(.1f);
            padState = default;
            yield return new WaitForSecondsRealtime(.6f);
            Check(puddle.Frozen && puddle.Freezes == 1 && p2.PrimaryCasts > 0, "Paso 2: la esquirla de J2 congela el charco de J1");
            Screenshot("12-combo-2-congelado");

            padState = new GamepadState { rightStick = Vector2.down };
            yield return new WaitForSecondsRealtime(.1f);
            padState = default; // J2 vuelve a mirar a J1 y se queda quieto
            yield return new WaitForSecondsRealtime(.2f);
            Check(!p2.OnIce && (Ground(p2.transform.position) - new Vector3(0, 0, -4.4f)).magnitude < .5f, "J2 sigue delante de J1, fuera del hielo");

            // 3) J1 empuja a J2 hacia el hielo que acaba de crearse.
            Vector3 before = Ground(p2.transform.position);
            int pushes = p2.PushesReceived;
            bool reachedIce = false;
            PointMouse(p2.transform.position + Vector3.up * ArenaWorld.ShotHeight, true);
            yield return new WaitForSecondsRealtime(.06f);
            PointMouse(p2.transform.position + Vector3.up * ArenaWorld.ShotHeight, false);
            for (float end = Time.realtimeSinceStartup + 1.2f; Time.realtimeSinceStartup < end;)
            {
                reachedIce |= p2.OnIce;
                yield return null;
            }
            float slid = (Ground(p2.transform.position) - before).z;
            Check(p2.PushesReceived == pushes + 1 && reachedIce && p2.OnIce && slid > ElementSettings.Water.Empuje + .3f,
                $"Paso 3: el pulso de J1 empuja a J2 sobre el hielo y resbala más ({slid:0.00} m; en piedra serían {ElementSettings.Water.Empuje:0.0} m) " +
                $"[empujones +{p2.PushesReceived - pushes}, pisó hielo {reachedIce}, en hielo {p2.OnIce}, desde z {before.z:0.00} hasta {p2.transform.position.z:0.00}, charco {(puddle ? puddle.State.ToString() + " " + puddle.Remaining.ToString("0.0") + " s" : "ninguno")}, choques {p2.PushesStopped}]");
            Screenshot("13-combo-3-empujado-al-hielo");

            // Sobre el hielo J2 arranca muy despacio; al salir recupera el control habitual.
            Vector3 onIce = Ground(p2.transform.position);
            padState = new GamepadState { leftStick = Vector2.right };
            float simulated = 0;
            int frames = 0;
            for (float end = Time.realtimeSinceStartup + .3f; Time.realtimeSinceStartup < end;)
            {
                yield return null;
                simulated += Time.deltaTime;
                frames++;
            }
            float iceMove = (Ground(p2.transform.position) - onIce).magnitude;
            lines.Add($"  Sobre el hielo: {frames} fotogramas, {simulated:0.00} s de juego, velocidad {p2.Velocity.magnitude:0.00} m/s, agarre {p2.Grip:0.00}, retroceso {p2.Knockback.magnitude:0.00}, en hielo {p2.OnIce}");
            bool leftIce = false;
            for (float end = Time.realtimeSinceStartup + 2f; Time.realtimeSinceStartup < end && !leftIce;)
            {
                leftIce = !p2.OnIce;
                yield return null;
            }
            yield return new WaitForSecondsRealtime(.25f);
            float speedAfter = p2.Velocity.magnitude;
            padState = default;
            Check(iceMove < .9f && leftIce && !p2.OnIce && p2.Grip == 1 && speedAfter > Wizard.MoveSpeed * .95f,
                $"J2 arranca despacio sobre el hielo ({iceMove:0.00} m en 0,3 s) y al salir vuelve a su velocidad normal ({speedAfter:0.0} m/s)");

            // El terreno es de todos: J1 también resbala en su propio charco congelado.
            bool p1OnIce = false;
            keyState = new KeyboardState(Key.W);
            for (float end = Time.realtimeSinceStartup + 1.6f; Time.realtimeSinceStartup < end && !p1OnIce;)
            {
                p1OnIce = p1.OnIce;
                yield return null;
            }
            keyState = default;
            Check(p1OnIce, "J1 también resbala en el charco que creó (el terreno no tiene dueño)");
            yield return new WaitForSecondsRealtime(.3f);

            // Reinicio de ronda: no queda terreno ni nadie resbalando.
            session.RestartCurrent();
            yield return new WaitForSecondsRealtime(.2f);
            Check(WaterPuddle.Active.Count == 0 && UnityEngine.Object.FindObjectsByType<WaterPuddle>().Length == 0 && !p1.OnIce && !p2.OnIce && p1.Grip == 1 && p2.Grip == 1,
                "Reiniciar la ronda limpia el charco y el hielo");
            // Revancha tras una victoria: tampoco queda nada.
            yield return new WaitForSecondsRealtime(3.2f);
            p1.SetTarget(new Vector3(0, 0, -3));
            p1.TrySecondary();
            p2.TakeDamage(10000, Vector3.forward, Teams.Player);
            yield return new WaitForSecondsRealtime(1f);
            yield return PadTap(GamepadButton.South);
            Check(session.Duel.State == RoundState.Countdown && WaterPuddle.Active.Count == 0 && UnityEngine.Object.FindObjectsByType<WaterPuddle>().Length == 0,
                "La revancha empieza sin charcos");
        }

        /// <summary>Vista previa del charco con mando: el stick derecho a medias lo acerca; LT lo coloca donde se ve.</summary>
        IEnumerator WaterPadPreview()
        {
            LocalPlayers.Reset();
            LocalPlayers.SoloPad = pad;
            LocalPlayers.SoloUsesPad = true;
            ArenaWorld.ChosenElements[0] = Element.Water;
            ArenaWorld.Session.ChooseMode(ArenaMode.Training);
            yield return new WaitForSecondsRealtime(.4f);
            var wizard = ArenaWorld.Player;
            var kit = (WaterSpells)wizard.Kit;
            padState = new GamepadState { rightStick = new Vector2(0, 1) };
            yield return new WaitForSecondsRealtime(.15f);
            float far = (kit.PreviewCenter - Ground(wizard.transform.position)).magnitude;
            padState = new GamepadState { rightStick = new Vector2(0, .55f) };
            yield return new WaitForSecondsRealtime(.15f);
            float near = (kit.PreviewCenter - Ground(wizard.transform.position)).magnitude;
            Vector3 shown = kit.PreviewCenter;
            Screenshot("14-agua-vista-previa-mando");
            Check(kit.PreviewVisible && Mathf.Abs(far - ElementSettings.Water.AlcanceCharco) < .2f && near < far - 1.5f && Mathf.Abs(kit.PreviewRadius - ElementSettings.Water.RadioCharco) < .01f,
                $"Mando: la vista previa sigue al stick derecho (a fondo {far:0.0} m, a medias {near:0.0} m) con el radio del charco");
            padState = new GamepadState { rightStick = new Vector2(0, .55f), leftTrigger = 1 };
            yield return new WaitForSecondsRealtime(.1f);
            padState = default;
            yield return new WaitForSecondsRealtime(.1f);
            Check(WaterPuddle.Active.Count == 1 && (WaterPuddle.Active[0].Center - shown).magnitude < .3f, "LT coloca el charco justo donde mostraba la vista previa");
            LocalPlayers.SoloUsesPad = false;
            LocalPlayers.SoloPad = null;
            ArenaWorld.ChosenElements[0] = Element.Fire;
        }

        // ---------- Duelos completos con tres hechizos ----------

        IEnumerator ExtraTap(GamepadButton button)
        {
            extraState = new GamepadState().WithButton(button);
            yield return new WaitForSecondsRealtime(.12f);
            extraState = default;
            yield return new WaitForSecondsRealtime(.12f);
        }

        IEnumerator Stick(bool second, Vector2 right)
        {
            if (second) extraState = new GamepadState { rightStick = right }; else padState = new GamepadState { rightStick = right };
            yield return new WaitForSecondsRealtime(.12f);
            if (second) extraState = default; else padState = default;
            yield return new WaitForSecondsRealtime(.12f);
        }

        /// <summary>Un mando lanza un botón (RT, LT o RB) apuntando con el stick derecho hacia <paramref name="aim"/>.</summary>
        IEnumerator PadCast(bool second, int slot, Vector2 aim)
        {
            var s = new GamepadState { rightStick = aim };
            if (slot == 0) s.rightTrigger = 1;
            else if (slot == 1) s.leftTrigger = 1;
            else s = s.WithButton(GamepadButton.RightShoulder);
            if (second) extraState = s; else padState = s;
            yield return new WaitForSecondsRealtime(.12f);
            if (second) extraState = default; else padState = default;
            yield return new WaitForSecondsRealtime(.05f);
        }

        /// <summary>Deja a un mago sin vida (reintenta si está esquivando o protegido tras un golpe).</summary>
        IEnumerator KillWizard(Wizard w)
        {
            float end = Time.realtimeSinceStartup + 3;
            while (w && !w.IsDead && Time.realtimeSinceStartup < end)
            {
                w.TakeDamage(10000, Vector3.forward, Teams.Neutral);
                if (!w.IsDead) yield return null;
            }
            yield return new WaitForSecondsRealtime(.3f);
        }

        static bool AllCooling(Wizard w) => w.PrimaryWait > 0 && w.SecondaryWait > 0 && w.TertiaryWait > 0;
        static string Trio(Wizard w) => SpellBook.TrioName(w.Element, w.Kit.Loadout);

        /// <summary>
        /// Duelo local completo (teclado + mando): los dos de Tierra con tríos distintos elegidos y confirmados por separado;
        /// tres lanzamientos cada uno, esquiva con los tres hechizos recargando y revancha con los mismos tríos.
        /// </summary>
        IEnumerator FullDuelKeyboardAndPad()
        {
            lines.Add("== Duelo local completo: teclado + mando, los dos de Tierra con tríos distintos ==");
            LocalPlayers.Reset();
            ArenaWorld.Session.OpenLocalLobby();
            yield return PadTap(GamepadButton.South); // J2 se une
            ArenaWorld.ChosenElements[0] = ArenaWorld.ChosenElements[1] = Element.Earth;
            ArenaWorld.ChosenTrios[0] = ArenaWorld.ChosenTrios[1] = null;
            // J1 (teclado): Tab → botón 2; C → Martillo de cantera. J2 (mando): stick derecho ► en el botón 1 → Estaca de basalto.
            yield return KeyTap(Key.Tab);
            Check(LocalPlayers.EditSlot[0] == 1 && LocalPlayers.EditSlot[1] == 0, "Tab: J1 edita su botón 2; J2 sigue en el 1");
            yield return KeyTap(Key.C);
            yield return Stick(false, Vector2.right);
            var t1 = SpellBook.Normalize(Element.Earth, ArenaWorld.ChosenTrios[0]);
            var t2 = SpellBook.Normalize(Element.Earth, ArenaWorld.ChosenTrios[1]);
            Check(SpellBook.SlotSpell(Element.Earth, t1, 0) == SpellId.Pebble && SpellBook.SlotSpell(Element.Earth, t1, 1) == SpellId.QuarryHammer && SpellBook.SlotSpell(Element.Earth, t1, 2) == SpellId.SeismicFault
                  && SpellBook.SlotSpell(Element.Earth, t2, 0) == SpellId.BasaltStake && SpellBook.SlotSpell(Element.Earth, t2, 1) == SpellId.SeismicFault && SpellBook.SlotSpell(Element.Earth, t2, 2) == SpellId.QuarryHammer,
                "Misma clase, tríos distintos: J1 " + SpellBook.TrioName(Element.Earth, t1) + " · J2 " + SpellBook.TrioName(Element.Earth, t2) + " (cambiar el de J2 no toca el de J1)");
            Screenshot("10-sala-tierra-trios");
            yield return PadTap(GamepadButton.South);
            Check(LocalPlayers.Confirmed[1] && !LocalPlayers.Confirmed[0] && ArenaWorld.Mode != ArenaMode.LocalDuel, "J2 confirma con A; el duelo espera a J1");
            yield return KeyTap(Key.Enter);
            Check(ArenaWorld.Mode == ArenaMode.LocalDuel, "Enter confirma a J1 y empieza el duelo");
            var p1 = ArenaWorld.Player;
            var p2 = ArenaWorld.Rival;
            Check(p1.Kit is EarthSpells && p2.Kit is EarthSpells && Trio(p1) == SpellBook.TrioName(Element.Earth, t1) && Trio(p2) == SpellBook.TrioName(Element.Earth, t2), "Cada mago de Tierra lleva su trío");
            yield return new WaitForSecondsRealtime(3.3f);
            Check(ArenaWorld.Session.Duel.State == RoundState.Fight, "Empieza la ronda");
            // J1: E (falla hacia J2), Q (martillo) y clic (guijarro); luego Espacio con los tres recargando.
            PointMouse(Vector3.Lerp(p1.transform.position, p2.transform.position, .3f), false);
            yield return new WaitForSecondsRealtime(.1f);
            yield return KeyTap(Key.E);
            yield return KeyTap(Key.Q);
            PointMouse(p2.transform.position + Vector3.up * ArenaWorld.ShotHeight, true);
            yield return new WaitForSecondsRealtime(.08f);
            PointMouse(p2.transform.position + Vector3.up * ArenaWorld.ShotHeight, false);
            Check(p1.TertiaryCasts == 1 && p1.SecondaryCasts == 1 && p1.PrimaryCasts >= 1 && AllCooling(p1) && p1.DashWait == 0,
                "J1 lanza sus tres ataques (E falla, Q martillo, clic guijarro): los tres recargando y la esquiva lista");
            keyState = new KeyboardState(Key.Space, Key.D);
            yield return new WaitForSecondsRealtime(.1f);
            keyState = default;
            Check(p1.DashWait > 0, "Espacio: J1 esquiva aunque sus tres hechizos estén recargando");
            // J2: RT (estaca), LT (falla) y RB (martillo) apuntando con el stick derecho; luego A.
            yield return PadCast(false, 0, Vector2.down * .5f);
            yield return PadCast(false, 1, Vector2.down);
            yield return PadCast(false, 2, Vector2.down);
            Check(p2.PrimaryCasts == 1 && p2.SecondaryCasts == 1 && p2.TertiaryCasts == 1 && AllCooling(p2) && p2.DashWait == 0,
                "J2 lanza sus tres ataques (RT estaca, LT falla, RB martillo con el stick derecho): los tres recargando y la esquiva lista");
            padState = new GamepadState { leftStick = Vector2.right }.WithButton(GamepadButton.South);
            yield return new WaitForSecondsRealtime(.1f);
            padState = default;
            Check(p2.DashWait > 0, "A: J2 esquiva con los tres hechizos recargando");
            Screenshot("11-duelo-tierra-tres-hechizos");
            yield return KillWizard(p2);
            float end = Time.realtimeSinceStartup + 4;
            while (!ArenaWorld.Session.Duel.CanRematch && Time.realtimeSinceStartup < end) yield return null;
            yield return PadTap(GamepadButton.South);
            Check(ArenaWorld.Session.Duel.Round == 2 && Trio(p1) == SpellBook.TrioName(Element.Earth, t1) && Trio(p2) == SpellBook.TrioName(Element.Earth, t2) && p1.PrimaryWait == 0 && p2.TertiaryWait == 0,
                $"Revancha: cada uno conserva su trío y las recargas vuelven a cero (ronda {ArenaWorld.Session.Duel.Round}; J1 {Trio(p1)}; J2 {Trio(p2)})");
        }

        /// <summary>Duelo local con dos mandos: los dos de Sombra con tríos distintos; tres lanzamientos y esquiva; desconexión y reconexión de J2.</summary>
        IEnumerator FullDuelTwoPads()
        {
            lines.Add("== Duelo local completo: dos mandos, los dos de Sombra; desconexión y reconexión ==");
            LocalPlayers.Reset();
            ArenaWorld.Session.OpenLocalLobby();
            ArenaWorld.Session.ToggleLocalLayout();
            yield return PadTap(GamepadButton.South);
            yield return ExtraTap(GamepadButton.South);
            Check(LocalPlayers.TwoPads && LocalPlayers.First == pad && LocalPlayers.Second == extra, "Dos mandos: A en cada uno ocupa J1 y J2");
            ArenaWorld.ChosenElements[0] = ArenaWorld.ChosenElements[1] = Element.Shadow;
            ArenaWorld.ChosenTrios[0] = ArenaWorld.ChosenTrios[1] = null;
            // J1: cruceta ▼ (botón 2) y stick ◄ → Eco oscuro (antes de la Fisura umbría en la lista). J2: Y (recomendado).
            yield return PadTap(GamepadButton.DpadDown);
            yield return Stick(false, Vector2.left);
            yield return ExtraTap(GamepadButton.North);
            var t1 = SpellBook.Normalize(Element.Shadow, ArenaWorld.ChosenTrios[0]);
            var t2 = SpellBook.Normalize(Element.Shadow, ArenaWorld.ChosenTrios[1]);
            Check(SpellBook.SlotSpell(Element.Shadow, t1, 1) == SpellId.DarkEcho && SpellBook.IsDefault(Element.Shadow, t2) && SpellBook.TrioName(Element.Shadow, t1) != SpellBook.TrioName(Element.Shadow, t2),
                "J1 cambia su botón 2 a Eco oscuro; J2 se queda con el trío recomendado (" + SpellBook.TrioName(Element.Shadow, t2) + ")");
            Screenshot("12-sala-dos-mandos-sombra");
            yield return PadTap(GamepadButton.South);
            yield return ExtraTap(GamepadButton.South);
            Check(ArenaWorld.Mode == ArenaMode.LocalDuel, "A en los dos mandos: empieza el duelo");
            var p1 = ArenaWorld.Player;
            var p2 = ArenaWorld.Rival;
            yield return new WaitForSecondsRealtime(3.3f);
            Check(ArenaWorld.Session.Duel.State == RoundState.Fight && p1.Kit is ShadowSpells && p2.Kit is ShadowSpells, "Empieza la ronda de dos magos de Sombra");
            // J1: RB (verdugo), LT (eco), RT (dardo) y A. J2: RB (verdugo), LT (fisura), RT (dardo) y A.
            yield return PadCast(false, 2, Vector2.left * .4f);
            yield return PadCast(false, 1, Vector2.up);
            yield return PadCast(false, 0, Vector2.up);
            Check(p1.PrimaryCasts == 1 && p1.SecondaryCasts == 1 && p1.TertiaryCasts == 1 && AllCooling(p1) && p1.DashWait == 0, "J1 (mando): RB, LT y RT lanzan sus tres hechizos");
            padState = new GamepadState { leftStick = Vector2.right }.WithButton(GamepadButton.South);
            yield return new WaitForSecondsRealtime(.1f);
            padState = default;
            Check(p1.DashWait > 0, "J1 esquiva con los tres recargando");
            yield return PadCast(true, 2, Vector2.right * .4f);
            yield return PadCast(true, 1, Vector2.down * .6f);
            yield return PadCast(true, 0, Vector2.down);
            Check(p2.PrimaryCasts == 1 && p2.SecondaryCasts == 1 && p2.TertiaryCasts == 1 && AllCooling(p2) && p2.DashWait == 0, "J2 (mando): RB, LT y RT lanzan sus tres hechizos");
            extraState = new GamepadState { leftStick = Vector2.left }.WithButton(GamepadButton.South);
            yield return new WaitForSecondsRealtime(.1f);
            extraState = default;
            Check(p2.DashWait > 0, "J2 esquiva con los tres recargando");
            Screenshot("13-duelo-dos-mandos-sombra");
            // Desconexión y reconexión del mando de J2.
            InputSystem.RemoveDevice(extra);
            yield return new WaitForSecondsRealtime(.15f);
            Check(ArenaWorld.Session.InputLost && ArenaWorld.Session.Paused, "Se desconecta el mando de J2: pausa de reconexión");
            extra = InputSystem.AddDevice<Gamepad>("Prueba local - mando 2 (reconectado)");
            yield return ExtraTap(GamepadButton.South);
            Check(LocalPlayers.Second == extra && !ArenaWorld.Session.InputLost, "El mando vuelve y recupera a J2");
            yield return PadTap(GamepadButton.Start);
            yield return new WaitForSecondsRealtime(.5f);
            Check(!ArenaWorld.Session.Paused && Trio(p2) == SpellBook.TrioName(Element.Shadow, t2) && ((PlayerWizardInput)p2.Brain).AssignedPad == extra, "Se reanuda: J2 conserva su mago y su trío con el mando reconectado");
            yield return KillWizard(p1);
            float end = Time.realtimeSinceStartup + 4;
            while (!ArenaWorld.Session.Duel.CanRematch && Time.realtimeSinceStartup < end) yield return null;
            yield return ExtraTap(GamepadButton.South);
            Check(ArenaWorld.Session.Duel.Round == 2 && Trio(p1) == SpellBook.TrioName(Element.Shadow, t1) && Trio(p2) == SpellBook.TrioName(Element.Shadow, t2), "Revancha con dos mandos: tríos conservados");
            ArenaWorld.Session.OpenMenu();
            yield return new WaitForSecondsRealtime(.2f);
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
            SpellBook.Legacy = false;
            if (GameSettings.Profile.Contains("PruebaLocal")) { GameSettings.DeleteSaved(); GameSettings.UseProfile(null); }
            ArenaHud.AcceptMouse = oldMouse;
            InputSystem.settings.backgroundBehavior = oldBackground;
            Time.timeScale = 1; AudioListener.pause = false;
        }
    }
}
