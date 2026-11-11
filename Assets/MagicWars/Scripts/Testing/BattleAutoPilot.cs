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
    /// <summary>
    /// Prueba de la Batalla de magos con dispositivos virtuales (un teclado, un segundo teclado, un ratón y siete mandos),
    /// por la misma ruta que los controles reales. Se lanza con <c>-magicwars-battletest</c> o desde el menú del editor.
    /// </summary>
    public sealed partial class BattleAutoPilot : MonoBehaviour
    {
        public static Action<bool> Finished;
        public static string Output = "PrototypeChecks/batalla";
        const int PadCount = 7;
        readonly List<string> lines = new List<string>();
        Keyboard keyboard, keyboard2;
        Mouse mouse;
        readonly Gamepad[] pads = new Gamepad[PadCount];
        readonly GamepadState[] padStates = new GamepadState[PadCount];
        KeyboardState keyState, key2State;
        MouseState mouseState;
        bool oldMouse;
        InputSettings.BackgroundBehavior oldBackground;
        int errors, checks;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = Environment.GetCommandLineArgs();
            // -magicwars-battletest, -magicwars-cuptest, -magicwars-maptest o -magicwars-spelltest (con su -…-out <carpeta>).
            var suites = new[] { ("battle", TestSuite.Battle, "batalla"), ("cup", TestSuite.Cup, "copa"), ("map", TestSuite.Maps, "arenas"), ("spell", TestSuite.Spells, "hechizos"), ("catalog", TestSuite.Catalog, "catalogo"), ("drill", TestSuite.Drills, "grimorio"), ("attack", TestSuite.Attack, "ataque"), ("duel", TestSuite.Duel, "duelo"), ("play", TestSuite.Play, "rediseno") };
            foreach (var (key, suite, folder) in suites)
            {
                if (!args.Contains("-magicwars-" + key + "test")) continue;
                Suite = suite;
                Output = "PrototypeChecks/" + folder;
                int outputIndex = Array.IndexOf(args, "-magicwars-" + key + "-out");
                if (outputIndex >= 0 && outputIndex + 1 < args.Length) Output = args[outputIndex + 1];
                new GameObject("Prueba automática · " + folder).AddComponent<BattleAutoPilot>();
                return;
            }
        }

        // Las series antiguas usan el menú de ocho modos; la del rediseño (TestSuite.Play) usa el recorrido nuevo.
        void Awake() { DontDestroyOnLoad(gameObject); ArenaSession.Legacy = Suite != TestSuite.Play; }

        void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception) { errors++; lines.Add("ERROR: " + message); }
        }

        void Update()
        {
            if (keyboard != null && keyboard.added) InputSystem.QueueStateEvent(keyboard, keyState);
            if (keyboard2 != null && keyboard2.added) InputSystem.QueueStateEvent(keyboard2, key2State);
            if (mouse != null && mouse.added) InputSystem.QueueStateEvent(mouse, mouseState);
            for (int i = 0; i < PadCount; i++)
                if (pads[i] != null && pads[i].added) InputSystem.QueueStateEvent(pads[i], padStates[i]);
        }

        IEnumerator Start()
        {
            Application.logMessageReceived += OnLog;
            oldBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            oldMouse = ArenaHud.AcceptMouse;
            ArenaHud.AcceptMouse = false;
            // Mandos físicos conectados (no los toca la prueba; solo se anotan).
            var physical = Gamepad.all.Where(p => !string.IsNullOrEmpty(p.description.interfaceName)).Select(p => $"{p.displayName} [{p.description.interfaceName}]").ToList();
            lines.Add("Mandos físicos detectados al empezar: " + (physical.Count == 0 ? "ninguno" : string.Join(", ", physical)));
            keyboard = InputSystem.AddDevice<Keyboard>("Prueba batalla - teclado");
            keyboard2 = InputSystem.AddDevice<Keyboard>("Prueba batalla - segundo teclado");
            mouse = InputSystem.AddDevice<Mouse>("Prueba batalla - ratón");
            for (int i = 0; i < PadCount; i++) pads[i] = InputSystem.AddDevice<Gamepad>("Prueba batalla - mando " + (i + 1));
            PlayerWizardInput.ForcedKeyboard = keyboard;
            PlayerWizardInput.ForcedMouse = mouse;
            ArenaSession.TestKeyboards.Clear();
            ArenaSession.TestKeyboards.Add(keyboard2);
            Directory.CreateDirectory(Output);
            lines.Add($"Pantalla {Screen.width}x{Screen.height}");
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
            SpellBook.Legacy = false;
            lines.Add($"Comprobaciones superadas: {checks}");
            lines.Add(success ? "RESULT: PASS" : "RESULT: FAIL");
            File.WriteAllLines(Path.Combine(Output, "informe.txt"), lines);
            Debug.Log(success ? "MAGIC_WARS_BATTLE_PASSED" : "MAGIC_WARS_BATTLE_FAILED");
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

        // ---------- Utilidades ----------

        static ArenaSession Session => ArenaWorld.Session;
        static DuelMatch Match => ArenaWorld.Session ? ArenaWorld.Session.Duel : null;
        static Vector3 Ground(Vector3 v) => new Vector3(v.x, 0, v.z);
        static Wizard InSlot(int slot) => ArenaWorld.Wizards.FirstOrDefault(w => w && w.Slot == slot);

        void Check(bool ok, string message)
        {
            if (!ok) throw new Exception(message);
            checks++;
            lines.Add("PASS: " + message);
        }

        void Note(string message) => lines.Add("  " + message);

        void Screenshot(string name) { ScreenCapture.CaptureScreenshot(Path.Combine(Output, name + ".png")); }

        /// <summary>Captura y espera a que se escriba al final del fotograma (si no, saldría lo que pase justo después).</summary>
        IEnumerator Shot(string name)
        {
            Screenshot(name);
            // En el editor por lotes no se dibuja nada y el final de fotograma no llega nunca: allí basta con seguir.
            if (!Application.isBatchMode) yield return new WaitForEndOfFrame();
            yield return null;
        }

        IEnumerator Wait(float seconds) { yield return new WaitForSecondsRealtime(seconds); }

        IEnumerator KeyTap(Key key, bool second = false)
        {
            if (second) key2State = new KeyboardState(key); else keyState = new KeyboardState(key);
            yield return new WaitForSecondsRealtime(.1f);
            if (second) key2State = default; else keyState = default;
            yield return new WaitForSecondsRealtime(.1f);
        }

        IEnumerator PadTap(int pad, GamepadButton button)
        {
            padStates[pad] = new GamepadState().WithButton(button);
            yield return new WaitForSecondsRealtime(.1f);
            padStates[pad] = default;
            yield return new WaitForSecondsRealtime(.1f);
        }

        IEnumerator Until(Func<bool> condition, float timeout)
        {
            float end = Time.realtimeSinceStartup + timeout;
            while (!condition() && Time.realtimeSinceStartup < end) yield return null;
        }

        /// <summary>Deja a un mago sin vida (reintenta si está esquivando o protegido tras un golpe).</summary>
        IEnumerator Kill(Wizard wizard)
        {
            float end = Time.realtimeSinceStartup + 3;
            while (wizard && !wizard.IsDead && Time.realtimeSinceStartup < end)
            {
                wizard.TakeDamage(10000, Vector3.zero, Teams.Neutral);
                if (!wizard.IsDead) yield return null;
            }
        }

        void ClearStates()
        {
            for (int i = 0; i < PadCount; i++) padStates[i] = default;
            keyState = key2State = default;
            mouseState = default;
        }

        /// <summary>El editor en modo por lotes no dibuja la interfaz (OnGUI); allí se comprueba la geometría con la cámara.</summary>
        static bool HudDrawn => ArenaHud.LastDrawFrame > 0;

        /// <summary>
        /// Sin interfaz dibujada: la cabeza de cada mago vivo cae dentro de la franja de la arena (entre las barras de arriba y abajo)
        /// y las etiquetas (unos 120 x 30 px a 1280x720) no se tocan.
        /// </summary>
        bool HeadsInFrame(out string detail)
        {
            var cam = Camera.main;
            float scale = Mathf.Clamp(Mathf.Min(Screen.width / 1280f, Screen.height / 720f), .62f, 4f);
            var points = new List<Vector2>();
            detail = $"(sin interfaz en el editor por lotes: geometría a {Screen.width}x{Screen.height})";
            foreach (var wizard in ArenaWorld.Wizards)
            {
                if (!wizard || wizard.IsDead) continue;
                Vector3 s = cam.WorldToScreenPoint(wizard.transform.position + Vector3.up * 2.55f);
                var p = new Vector2(s.x, Screen.height - s.y - 22 * scale);
                detail += $" · {BattleRoster.Label(wizard.Slot)} ({p.x:0},{p.y:0})";
                if (p.x < 0 || p.x > Screen.width || p.y < Screen.height * .1f - 4 || p.y > Screen.height * .87f) { detail += " FUERA"; return false; }
                if (points.Any(o => Mathf.Abs(o.x - p.x) < 62 * scale && Mathf.Abs(o.y - p.y) < 30 * scale)) { detail += " SOLAPADO"; return false; }
                points.Add(p);
            }
            return points.Count > 0;
        }

        /// <summary>Los indicadores de los magos vivos quedan dentro de la pantalla, por debajo de los paneles y sin taparse entre sí.</summary>
        bool HeadsVisible(out string detail)
        {
            if (!HudDrawn) return HeadsInFrame(out detail);
            float panelBottom = 0;
            foreach (var pair in ArenaHud.ScreenRects) if (pair.Key.StartsWith("batalla.panel.")) panelBottom = Mathf.Max(panelBottom, pair.Value.yMax);
            var heads = new List<Rect>();
            detail = $"paneles hasta y={panelBottom:0}";
            foreach (var wizard in ArenaWorld.Wizards)
            {
                if (!wizard || wizard.IsDead) continue;
                if (!ArenaHud.ScreenRects.TryGetValue("batalla.cabeza." + wizard.Slot, out var r)) { detail += $" · falta {BattleRoster.Label(wizard.Slot)}"; return false; }
                detail += $" · {BattleRoster.Label(wizard.Slot)} ({r.x:0},{r.y:0})";
                if (r.xMin < 0 || r.xMax > Screen.width || r.yMin < panelBottom || r.yMax > Screen.height) { detail += " FUERA"; return false; }
                if (heads.Any(o => o.Overlaps(r))) { detail += " SOLAPADO"; return false; }
                heads.Add(r);
            }
            return heads.Count > 0;
        }

        IEnumerator OpenBattleLobbyWithKeyboard()
        {
            ClearStates();
            BattleRoster.Reset();
            Session.OpenMenu();
            yield return Wait(.15f);
            yield return KeyTap(Key.Digit4);
            Check(Session.BattleLobbyOpen && BattleRoster.Count == 0, "Tecla 4 en el menú: sala de la Batalla de magos vacía");
        }

        // ---------- Pruebas ----------

        IEnumerator Run()
        {
            yield return Wait(.5f);
            var steps = Suite == TestSuite.Cup ? new Func<IEnumerator>[] { FirstCup, CupWithPads, SixPadsTeams }
                : Suite == TestSuite.Maps ? MapSteps()
                : Suite == TestSuite.Spells ? SpellSteps()
                : Suite == TestSuite.Catalog ? CatalogSteps()
                : Suite == TestSuite.Drills ? DrillSteps()
                : Suite == TestSuite.Attack ? AttackSteps()
                : Suite == TestSuite.Duel ? DuelSteps()
                : Suite == TestSuite.Play ? PlaySteps()
                : new Func<IEnumerator>[] { FirstTest, TwoParticipants, KeyboardAndFivePads, SixPadsSameElement };
            foreach (var step in steps)
                for (var e = step(); e.MoveNext();) yield return e.Current;
            ClearStates();
            Session.OpenMenu();
            yield return Wait(.2f);
        }

        /// <summary>
        /// Tu primera prueba: teclado y ratón con agua + cinco bots. J1 cae primero; la pelea sigue hasta el último mago en pie;
        /// la revancha conserva participantes, elementos, dispositivos y marcador.
        /// </summary>
        IEnumerator FirstTest()
        {
            lines.Add("== 1. Teclado y ratón (agua) + cinco bots ==");
            yield return OpenBattleLobbyWithKeyboard();
            Check(!BattleRoster.CanStart, "Sin nadie no se puede empezar");
            yield return KeyTap(Key.Space);
            Check(BattleRoster.Slots[0].Kind == SlotKind.Keyboard && BattleRoster.Count == 1, "Espacio: el teclado y ratón ocupa J1");
            yield return KeyTap(Key.Enter);
            Check(Session.BattleLobbyOpen && BattleRoster.StartProblem.Contains("rival"), "Con una sola persona no empieza: falta un rival");
            yield return KeyTap(Key.D);
            yield return KeyTap(Key.D);
            Check(BattleRoster.Slots[0].Element == Element.Water, "D dos veces: J1 elige agua");
            int rejected = BattleRoster.Rejected;
            yield return KeyTap(Key.Space, true);
            yield return KeyTap(Key.Enter, true);
            Check(BattleRoster.Count == 1 && BattleRoster.KeyboardSlot == 0 && BattleRoster.Rejected > rejected, "Un segundo teclado no ocupa otro lugar (solo una persona con teclado y ratón)");
            for (int i = 0; i < 5; i++) yield return KeyTap(Key.B);
            Check(BattleRoster.Count == 6 && BattleRoster.Bots == 5 && BattleRoster.Humans == 1, "B cinco veces: cinco bots (6 de 6 lugares)");
            var botElements = string.Join(", ", Enumerable.Range(1, 5).Select(i => BattleRoster.Label(i) + " " + ElementSettings.Name(BattleRoster.Slots[i].Element)));
            Note("Bots: " + botElements);
            rejected = BattleRoster.Rejected;
            yield return KeyTap(Key.B);
            yield return PadTap(0, GamepadButton.South);
            Check(BattleRoster.Count == 6 && BattleRoster.SlotOf(pads[0]) < 0 && BattleRoster.Rejected >= rejected + 2, "Séptimo participante rechazado: ni un bot más ni una persona con mando");
            // Cambiar el elemento de un bot y volver a dejarlo.
            int cursor = BattleRoster.BotCursor;
            var before = BattleRoster.Slots[cursor].Element;
            yield return KeyTap(Key.E);
            Check(BattleRoster.Slots[cursor].Element != before && BattleRoster.Slots[0].Element == Element.Water, "E cambia el elemento del bot seleccionado (" + BattleRoster.Label(cursor) + ") sin tocar el tuyo");
            yield return KeyTap(Key.Q);
            Check(BattleRoster.Slots[cursor].Element == before, "Q lo devuelve a su elemento");
            // Quitar un bot y volver a ponerlo.
            yield return KeyTap(Key.Delete);
            Check(BattleRoster.Count == 5 && !BattleRoster.Slots[cursor].Taken, "Supr quita el bot seleccionado");
            BattleRoster.AddBotAt(cursor, before);
            Check(BattleRoster.Count == 6, "«+ Bot» en el lugar libre lo vuelve a ocupar");
            yield return Wait(.2f);
            yield return Shot("01-sala-teclado-agua-cinco-bots");
            yield return KeyTap(Key.Enter);
            yield return Wait(.3f);
            var match = Match;
            var wizards = ArenaWorld.Wizards.Where(w => w).ToList();
            var player = ArenaWorld.Player;
            Check(ArenaWorld.Mode == ArenaMode.Battle && wizards.Count == 6 && match && match.IsBattle, "Enter: empieza la batalla con seis magos");
            Check(player && player.Slot == 0 && player.Element == Element.Water && player.Brain is PlayerWizardInput input && !input.UsesGamepad, "J1 es tu mago de agua con teclado y ratón");
            Check(wizards.Count(w => w.Brain is DuelAI) == 5 && wizards.Select(w => w.Team).Distinct().Count() == 6, "Cinco bots y seis bandos distintos (todos contra todos)");
            Check(wizards.Select(w => w.Look.Marker).Distinct().Count() == 6 && wizards[0].Look.Marker == WizardLook.FirstMarker && InSlot(1).Look.Marker == WizardLook.SecondMarker,
                "Seis colores de jugador: J1 naranja, J2 violeta, J3 a J6 distintos");
            float minGap = float.MaxValue;
            for (int i = 0; i < wizards.Count; i++)
                for (int j = i + 1; j < wizards.Count; j++)
                    minGap = Mathf.Min(minGap, (Ground(wizards[i].transform.position) - Ground(wizards[j].transform.position)).magnitude);
            bool clear = wizards.All(w => !Physics.OverlapCapsule(w.transform.position + Vector3.up * .5f, w.transform.position + Vector3.up * 1.3f, Wizard.BodyRadius + .05f, ~0, QueryTriggerInteraction.Ignore)
                .Any(c => !c.GetComponentInParent<Wizard>()));
            Check(minGap > 6 && clear, $"Puntos de inicio separados ({minGap:0.0} m como mínimo) y sin columnas encima");
            ArenaHud.ScreenRects.Clear();
            yield return Wait(.3f);
            Check(HeadsVisible(out string heads), "Los seis indicadores se ven en pantalla, bajo los paneles y sin taparse: " + heads);
            Check(match.State == RoundState.Countdown && wizards.All(w => !w.CombatActive), "Cuenta atrás: nadie lucha todavía");
            yield return Shot("02-cuenta-atras-seis");
            yield return Until(() => match.State == RoundState.Fight, 4);
            Check(match.State == RoundState.Fight, "Tras la cuenta atrás empieza el combate");
            keyState = new KeyboardState(Key.W);
            var target = InSlot(1);
            mouseState = new MouseState { position = Camera.main.WorldToScreenPoint(target.transform.position + Vector3.up * ArenaWorld.ShotHeight) }.WithButton(MouseButton.Left);
            Vector3 start = player.transform.position;
            yield return Wait(.35f);
            keyState = default;
            mouseState = default;
            Check(player.IsDead || player.PrimaryCasts > 0 && (player.transform.position - start).magnitude > .3f, "Teclado y ratón mueven y hacen disparar a J1");
            yield return Wait(3.5f);
            yield return Shot("03-batalla-en-marcha");
            Note($"A los 4 s: vivos {match.AliveCount}, disparos de bots {wizards.Where(w => w.Brain is DuelAI).Sum(w => w.PrimaryCasts)}");
            // J1 cae primero (si los bots no lo han hecho ya).
            yield return Kill(player);
            yield return Wait(.3f);
            Check(player.IsDead && match.Eliminated.Contains(player) && (match.State == RoundState.Fight || match.AliveCount <= 1), $"J1 eliminado: la ronda sigue con {match.AliveCount} magos en pie");
            Check(!player.Motor.enabled, "El caído no estorba (sin colisión)");
            yield return Wait(.3f);
            yield return Shot("04-j1-eliminado-sigue-la-pelea");
            // Mirar cómo termina: tiempo acelerado x4 mientras pelean los bots.
            Time.timeScale = 4;
            float watchStart = Time.realtimeSinceStartup, gameStart = Time.time;
            int shot = 0;
            while (match.State == RoundState.Fight && Time.realtimeSinceStartup - watchStart < 110)
            {
                if (Time.realtimeSinceStartup - watchStart > 6 * (shot + 1) && shot < 2) { shot++; Screenshot("05-bots-entre-ellos-" + shot); }
                yield return null;
            }
            Time.timeScale = 1;
            Note($"La pelea entre bots duró {Time.time - gameStart:0} s de juego ({Time.realtimeSinceStartup - watchStart:0} s reales a x4)");
            Check(match.State == RoundState.Over, "La ronda termina cuando queda un mago en pie (o empate)");
            var bots = wizards.Where(w => w.Brain is DuelAI).ToList();
            var ais = bots.Select(w => (DuelAI)w.Brain).ToList();
            Note("Orden de caída: " + string.Join(" → ", match.Eliminated.Select(w => BattleRoster.Label(w.Slot))));
            Note("Disparos por bot: " + string.Join(", ", bots.Select(w => $"{BattleRoster.Label(w.Slot)} {ElementSettings.Name(w.Element)} {w.PrimaryCasts}+{w.SecondaryCasts} (cambió de objetivo {((DuelAI)w.Brain).TargetSwitches} veces)")));
            Check(ais.Any(a => a.EverTargetedBot) && match.Eliminated.Count(w => w.Brain is DuelAI) >= 4, "Los bots eligen entre los rivales vivos y se atacan entre ellos hasta que queda uno");
            Check(bots.All(w => w.PrimaryCasts > 0), "Los cinco bots atacan (fuego, hielo y agua)");
            var winner = match.Winner;
            Check(match.Draw || winner && winner.Brain is DuelAI && match.SlotWins[winner.Slot] == 1, match.Draw ? "Resultado: empate" : "Gana " + BattleRoster.Label(winner.Slot) + " (bot) y suma una victoria");
            Check(match.Place(player) == 6 - match.Eliminated.IndexOf(player), $"J1 queda {match.Place(player)}º (cayó el {match.Eliminated.IndexOf(player) + 1}º)");
            yield return Wait(1f);
            yield return Shot("06-resultado");
            // Revancha con Enter: mismos seis, mismos elementos y dispositivos, marcador conservado.
            var elements = wizards.Select(w => w.Element).ToList();
            var wins = (int[])match.SlotWins.Clone();
            yield return KeyTap(Key.Enter);
            Check(match.Round == 2 && match.State == RoundState.Countdown, "Enter: revancha (ronda 2)");
            var again = ArenaWorld.Wizards.Where(w => w).ToList();
            Check(again.SequenceEqual(wizards) && again.Select(w => w.Element).SequenceEqual(elements) && again.All(w => !w.IsDead && w.Health == Wizard.MaxHealth),
                "La revancha conserva los mismos seis magos con sus elementos y la vida completa");
            Check(ArenaWorld.Player == player && !((PlayerWizardInput)player.Brain).UsesGamepad && again.Count(w => w.Brain is DuelAI) == 5 && match.SlotWins.SequenceEqual(wins),
                "… también el teclado de J1, los cinco bots y el marcador");
            Check(again.All(w => (Ground(w.transform.position) - Ground(w.HomePosition)).magnitude < .05f) && WaterPuddle.Active.Count == 0 && IceWall.Active.Count == 0 && EmberSeal.Active.Count == 0 && MagicProjectile.Active.Count == 0,
                "Todos vuelven a su punto de inicio y la arena queda limpia");
            yield return Wait(.4f);
            yield return Shot("07-revancha");
        }

        /// <summary>Dos participantes: una persona con mando y un bot. Reglas para empezar, victoria y revancha con el mando.</summary>
        IEnumerator TwoParticipants()
        {
            lines.Add("== 2. Dos participantes: un mando + un bot ==");
            yield return OpenBattleLobbyWithKeyboard();
            yield return PadTap(0, GamepadButton.South);
            Check(BattleRoster.Slots[0].Kind == SlotKind.Pad && BattleRoster.Slots[0].Pad == pads[0], "A: el mando 1 ocupa J1");
            yield return PadTap(0, GamepadButton.Start);
            Check(Session.BattleLobbyOpen && !BattleRoster.CanStart, "Start no empieza sin rival");
            yield return PadTap(0, GamepadButton.West);
            Check(BattleRoster.Bots == 1 && BattleRoster.Slots[1].Kind == SlotKind.Bot, "X en el mando: añade un bot en J2");
            yield return PadTap(0, GamepadButton.East);
            Check(BattleRoster.Humans == 0 && BattleRoster.Count == 1 && BattleRoster.StartProblem.Contains("persona"), "B deja el lugar: con solo bots no se puede empezar");
            yield return PadTap(0, GamepadButton.South);
            Check(BattleRoster.Slots[0].Pad == pads[0] && BattleRoster.CanStart, "A vuelve a unirse: una persona y un rival, ya se puede empezar");
            yield return PadTap(0, GamepadButton.DpadRight);
            Check(BattleRoster.Slots[0].Element == Element.Ice, "Cruceta ►: J1 elige hielo");
            var botBefore = BattleRoster.Slots[1].Element;
            yield return PadTap(0, GamepadButton.RightShoulder);
            Check(BattleRoster.Slots[1].Element != botBefore, "RB cambia el elemento del bot");
            yield return PadTap(0, GamepadButton.Start);
            yield return Wait(.3f);
            var match = Match;
            var me = InSlot(0);
            var bot = InSlot(1);
            Check(ArenaWorld.Mode == ArenaMode.Battle && ArenaWorld.Wizards.Count == 2 && me && bot && bot.Brain is DuelAI, "Start: batalla de dos (persona con mando contra bot)");
            Check(ArenaWorld.Player == me && ((PlayerWizardInput)me.Brain).AssignedPad == pads[0] && ((PlayerWizardInput)me.Brain).UsesGamepad, "J1 juega con su mando");
            Check((Ground(me.transform.position) - BattleRoster.Spawns[0]).magnitude < .05f && (Ground(bot.transform.position) - BattleRoster.Spawns[1]).magnitude < .05f, "Con dos, empiezan enfrentados (sur y norte)");
            yield return Until(() => match.State == RoundState.Fight, 4);
            Vector3 start = me.transform.position;
            keyState = new KeyboardState(Key.D);
            yield return Wait(.25f);
            keyState = default;
            Check((me.transform.position - start).magnitude < .05f, "El teclado no mueve al mago del mando");
            padStates[0] = new GamepadState { leftStick = Vector2.right };
            yield return Wait(.3f);
            padStates[0] = default;
            Check(me.transform.position.x > start.x + .4f, "El stick del mando 1 mueve a J1");
            yield return Kill(bot);
            yield return Wait(DuelMatch.DrawWindow + .1f);
            Check(match.State == RoundState.Over && match.Winner == me && !match.Draw && match.SlotWins[0] == 1, "Cae el bot: gana J1 (último mago en pie)");
            yield return Wait(1f);
            yield return Shot("08-dos-gana-j1");
            yield return PadTap(0, GamepadButton.South);
            Check(match.Round == 2 && match.State == RoundState.Countdown && match.SlotWins[0] == 1 && ArenaWorld.Wizards.Count == 2, "A en el mando: revancha con el marcador conservado");
        }

        /// <summary>Teclado y ratón + cinco mandos: seis personas, cada dispositivo controla solo a su mago. Empate al caer a la vez.</summary>
        IEnumerator KeyboardAndFivePads()
        {
            lines.Add("== 3. Teclado y ratón + cinco mandos ==");
            yield return OpenBattleLobbyWithKeyboard();
            yield return KeyTap(Key.Space);
            int rejected = BattleRoster.Rejected;
            yield return KeyTap(Key.Space, true);
            Check(BattleRoster.Count == 1 && BattleRoster.Rejected == rejected + 1, "El segundo teclado vuelve a ser rechazado");
            for (int i = 0; i < 5; i++) yield return PadTap(i, GamepadButton.South);
            Check(BattleRoster.Humans == 6 && Enumerable.Range(0, 5).All(i => BattleRoster.SlotOf(pads[i]) == i + 1), "Cinco mandos ocupan J2 a J6, cada uno su lugar");
            // Elementos variados: cada mando elige el suyo.
            yield return PadTap(0, GamepadButton.DpadRight);
            yield return PadTap(1, GamepadButton.DpadRight);
            yield return PadTap(1, GamepadButton.DpadRight);
            yield return PadTap(3, GamepadButton.DpadRight);
            yield return KeyTap(Key.D);
            Check(BattleRoster.Slots[0].Element == Element.Ice && BattleRoster.Slots[1].Element == Element.Ice && BattleRoster.Slots[2].Element == Element.Water &&
                  BattleRoster.Slots[3].Element == Element.Fire && BattleRoster.Slots[4].Element == Element.Ice, "Cada dispositivo cambia solo su elemento");
            rejected = BattleRoster.Rejected;
            yield return PadTap(5, GamepadButton.South);
            yield return KeyTap(Key.B);
            Check(BattleRoster.Count == 6 && BattleRoster.SlotOf(pads[5]) < 0 && BattleRoster.Rejected == rejected + 2, "Con seis personas, un sexto mando y un bot más quedan fuera");
            yield return Wait(.2f);
            yield return Shot("09-sala-teclado-cinco-mandos");
            yield return KeyTap(Key.Enter);
            yield return Wait(.3f);
            var match = Match;
            var all = Enumerable.Range(0, 6).Select(InSlot).ToList();
            Check(all.All(w => w && w.Brain is PlayerWizardInput) && UnityEngine.Object.FindObjectsByType<DuelAI>().Length == 0, "Seis personas, ningún bot");
            yield return Until(() => match.State == RoundState.Fight, 4);
            // Todos a la vez, cada uno en su dirección.
            Vector2[] dirs = { Vector2.up, Vector2.left, Vector2.right, Vector2.down, Vector2.up, Vector2.down };
            var starts = all.Select(w => w.transform.position).ToList();
            keyState = new KeyboardState(Key.W);
            for (int i = 0; i < 5; i++) padStates[i] = new GamepadState { leftStick = dirs[i + 1] };
            yield return Wait(.3f);
            ClearStates();
            bool own = true;
            string moves = "";
            for (int s = 0; s < 6; s++)
            {
                Vector3 d = Ground(all[s].transform.position - starts[s]);
                Vector3 want = new Vector3(dirs[s].x, 0, dirs[s].y);
                moves += $" {BattleRoster.Label(s)} {Vector3.Dot(d, want):0.00} m;";
                own &= Vector3.Dot(d, want) > .4f && Vector3.Cross(d.normalized, want).magnitude < .35f;
            }
            Check(own, "Teclado y cinco mandos a la vez: cada uno mueve solo su mago en su dirección (" + moves.Trim() + ")");
            int[] casts = all.Select(w => w.PrimaryCasts).ToArray();
            padStates[2] = new GamepadState { rightStick = Vector2.down, rightTrigger = 1 };
            yield return Wait(.15f);
            ClearStates();
            Check(all[3].PrimaryCasts > casts[3] && Enumerable.Range(0, 6).Where(s => s != 3).All(s => all[s].PrimaryCasts == casts[s]), "El gatillo del mando 3 dispara solo con J4");
            yield return Shot("10-teclado-cinco-mandos-combate");
            // Los eliminados esperan; los dos últimos caen a la vez por la misma explosión: empate.
            for (int s = 1; s <= 4; s++)
            {
                yield return Kill(all[s]);
                Check(match.State == RoundState.Fight && all[s].IsDead, $"{BattleRoster.Label(s)} eliminado: los demás siguen peleando ({match.AliveCount} en pie)");
            }
            all[0].Teleport(new Vector3(-.8f, 0, 1.5f));
            all[5].Teleport(new Vector3(.8f, 0, 1.5f));
            all[0].TakeDamage(all[0].Health - 20, Vector3.zero, Teams.Neutral);
            all[5].TakeDamage(all[5].Health - 20, Vector3.zero, Teams.Neutral);
            yield return Wait(.7f);
            EmberSeal.Detonate(new Vector3(0, 0, 1.5f), Teams.Neutral);
            Check(all[0].IsDead && all[5].IsDead, "Una explosión alcanza a los dos últimos a la vez");
            yield return Wait(DuelMatch.DrawWindow + .1f);
            Check(match.State == RoundState.Over && match.Draw && match.Winner == null && match.Draws == 1 && match.SlotWins.All(v => v == 0) && match.Place(all[0]) == match.Place(all[5]),
                "Los últimos caen a la vez: empate, sin victoria para nadie y comparten puesto");
            yield return Wait(1f);
            yield return Shot("11-empate");
            yield return PadTap(4, GamepadButton.South);
            Check(match.Round == 2 && match.State == RoundState.Countdown && match.Draws == 1 && all.All(w => !w.IsDead), "Revancha con el mando 5: todos vuelven y el empate queda anotado");
        }

        /// <summary>
        /// Seis mandos con el mismo elemento (agua): identificación, interacciones entre bandos, y desconectar y reconectar
        /// un mando en plena ronda (vuelve a controlar al mismo mago).
        /// </summary>
        IEnumerator SixPadsSameElement()
        {
            lines.Add("== 4. Seis mandos, todos de agua ==");
            ClearStates();
            BattleRoster.Reset();
            Session.OpenMenu();
            yield return Wait(.15f);
            // El menú también se maneja con el mando: cruceta hasta «Batalla de magos» y A.
            int steps = (3 - Session.MenuSelection + ArenaSession.MenuCount) % ArenaSession.MenuCount;
            for (int i = 0; i < steps; i++) yield return PadTap(0, GamepadButton.DpadDown);
            yield return PadTap(0, GamepadButton.South);
            Check(Session.BattleLobbyOpen && BattleRoster.Count == 0, "Con el mando: cruceta hasta «Batalla de magos» y A abre la sala (sin ocupar lugar todavía)");
            for (int i = 0; i < 6; i++) yield return PadTap(i, GamepadButton.South);
            Check(BattleRoster.Humans == 6 && BattleRoster.KeyboardSlot < 0 && Enumerable.Range(0, 6).All(i => BattleRoster.SlotOf(pads[i]) == i), "Seis mandos ocupan J1 a J6 (solo mandos)");
            int rejected = BattleRoster.Rejected;
            yield return KeyTap(Key.Space);
            yield return PadTap(6, GamepadButton.South);
            Check(BattleRoster.KeyboardSlot < 0 && BattleRoster.SlotOf(pads[6]) < 0 && BattleRoster.Rejected == rejected + 2, "Séptimo participante (teclado o séptimo mando) rechazado");
            for (int i = 0; i < 6; i++) { padStates[i] = new GamepadState().WithButton(GamepadButton.DpadRight); }
            yield return Wait(.1f);
            ClearStates();
            yield return Wait(.1f);
            for (int i = 0; i < 6; i++) { padStates[i] = new GamepadState().WithButton(GamepadButton.DpadRight); }
            yield return Wait(.1f);
            ClearStates();
            yield return Wait(.1f);
            Check(BattleRoster.Slots.All(s => s.Element == Element.Water), "Los seis eligen agua");
            yield return Wait(.2f);
            yield return Shot("12-sala-seis-mandos-agua");
            yield return PadTap(2, GamepadButton.Start);
            yield return Wait(.3f);
            var match = Match;
            var all = Enumerable.Range(0, 6).Select(InSlot).ToList();
            Check(all.All(w => w && w.Element == Element.Water && w.Brain is PlayerWizardInput p && p.UsesGamepad), "Batalla de seis magos de agua, cada uno con su mando");
            Check(all.Select(w => w.Look.Marker).Distinct().Count() == 6 && all.Select(w => w.Look.BandMaterial).Distinct().Count() == 6 && all.All(w => w.Body.Find("Banda del jugador") != null),
                "Mismo elemento pero seis colores de jugador: marcador, cinturón y banda del sombrero");
            ArenaHud.ScreenRects.Clear();
            yield return Wait(.3f);
            Check(HeadsVisible(out string heads), "Seis etiquetas J1–J6 con su vida sobre cada mago, visibles: " + heads);
            if (HudDrawn) Check(Enumerable.Range(0, 6).All(s => ArenaHud.ScreenRects.ContainsKey("batalla.panel." + s)), "Seis paneles con la vida de J1 a J6");
            else Note("Paneles J1–J6: no se comprueban en el editor por lotes (no dibuja la interfaz); sí en el ejecutable");
            yield return Shot("13-seis-agua-identificar");
            yield return Until(() => match.State == RoundState.Fight, 4);

            // Interacciones entre bandos distintos (charco, hielo, fuego, sello, muro y empuje).
            var puddle = WaterPuddle.Cast(new Vector3(0, 0, 1.5f), all[2]);
            MagicProjectile.Launch(ProjectileKind.IceShard, new Vector3(-3, ArenaWorld.ShotHeight, 1.5f), Vector3.right, all[4].Team, null, 0, WizardLook.IceRival);
            yield return Until(() => puddle && puddle.Frozen, 1);
            Check(puddle && puddle.Frozen, "El charco de J3 se congela con una esquirla de otro bando (J5)");
            MagicProjectile.Launch(ProjectileKind.Fireball, new Vector3(-3, ArenaWorld.ShotHeight, 1.5f), Vector3.right, all[5].Team, null, 0, WizardLook.Player);
            yield return Until(() => puddle && !puddle.Frozen, 1);
            Check(puddle && !puddle.Frozen && puddle.Thaws == 1, "Una bola de fuego de J6 lo deshiela");
            var seal = EmberSeal.Cast(new Vector3(0, 0, -2.5f), all[1].Team, all[1].Look);
            yield return Wait(.1f);
            WaterPuddle.Cast(new Vector3(0, 0, -2.5f), all[3]);
            Check(seal.Extinguished && !seal.Exploded, "El charco de J4 apaga el sello de J2");
            var wall = IceWall.Cast(new Vector3(0, 0, 4.6f), Quaternion.LookRotation(Vector3.back), all[0]);
            yield return Until(() => wall && wall.State == IceWall.Phase.Standing, 2);
            int wallHealth = wall.Health;
            MagicProjectile.Launch(ProjectileKind.WaterPulse, new Vector3(0, ArenaWorld.ShotHeight, 2.4f), Vector3.forward, all[5].Team, null, 0, all[5].Look);
            yield return Wait(.4f);
            Check(wall && wall.Health < wallHealth && all[1].Health == Wizard.MaxHealth, "El muro de hielo frena el pulso de J6 antes de llegar a J2");
            int pushes = all[4].PushesReceived;
            MagicProjectile.Launch(ProjectileKind.WaterPulse, all[4].transform.position + Vector3.left * 3 + Vector3.up * ArenaWorld.ShotHeight, Vector3.right, all[1].Team, null, 0, all[1].Look);
            yield return Wait(.5f);
            Check(all[4].PushesReceived == pushes + 1, "El pulso de J2 empuja a J5 (cualquier bando)");

            // Desconectar el mando de J4 en plena ronda y reconectar el mismo mando.
            var j4 = all[3];
            InputSystem.RemoveDevice(pads[3]);
            yield return Wait(.2f);
            Check(Session.InputLost && Session.Paused && BattleRoster.MissingSlot == 3 && Time.timeScale == 0, "Mando de J4 desconectado en plena ronda: la ronda se detiene");
            yield return Shot("14-desconexion-j4");
            Vector3 frozen = j4.transform.position;
            yield return Wait(.2f);
            InputSystem.AddDevice(pads[3]);
            yield return Wait(.2f);
            Check(!Session.InputLost && Session.Paused && BattleRoster.Slots[3].Pad == pads[3] && BattleRoster.SlotOf(pads[3]) == 3, "Al reconectarlo, el mismo mando vuelve a J4 (la pausa espera a Start)");
            yield return PadTap(3, GamepadButton.Start);
            Check(!Session.Paused && Session.CombatLive, "Start reanuda la ronda");
            Vector3 before = j4.transform.position;
            var others = all.Where(w => w != j4).Select(w => w.transform.position).ToList();
            padStates[3] = new GamepadState { leftStick = Vector2.right };
            yield return Wait(.3f);
            padStates[3] = default;
            Check(j4.transform.position.x > before.x + .4f && all.Where(w => w != j4).Select(w => w.transform.position).Zip(others, (a, b) => (a - b).magnitude).All(d => d < .25f),
                "El mando reconectado vuelve a controlar a J4 (y solo a J4)");
            // Otra vez, pero ahora lo sustituye un mando sin lugar.
            InputSystem.RemoveDevice(pads[3]);
            yield return Wait(.2f);
            Check(Session.InputLost, "Segunda desconexión de J4");
            yield return PadTap(6, GamepadButton.South);
            Check(!Session.InputLost && BattleRoster.Slots[3].Pad == pads[6], "A en un mando sin lugar lo sustituye en J4");
            yield return PadTap(6, GamepadButton.Start);
            before = j4.transform.position;
            padStates[6] = new GamepadState { leftStick = Vector2.left };
            yield return Wait(.3f);
            padStates[6] = default;
            Check(!Session.Paused && j4.transform.position.x < before.x - .4f, "El mando sustituto controla a J4");
            InputSystem.AddDevice(pads[3]);
            yield return Wait(.15f);
            Check(BattleRoster.SlotOf(pads[3]) < 0 && !Session.InputLost, "El mando original, al volver, ya no quita el lugar al sustituto");

            // Fin de ronda y revancha con mandos.
            for (int s = 1; s < 6; s++) yield return Kill(all[s]);
            yield return Wait(DuelMatch.DrawWindow + .1f);
            Check(match.State == RoundState.Over && match.Winner == all[0] && match.SlotWins[0] == 1, "Gana J1");
            yield return Wait(1f);
            yield return Shot("15-seis-agua-resultado");
            yield return PadTap(5, GamepadButton.South);
            Check(match.Round == 2 && match.State == RoundState.Countdown && match.SlotWins[0] == 1 && ArenaWorld.Wizards.All(w => w.Element == Element.Water && !w.IsDead) &&
                  BattleRoster.Slots[3].Pad == pads[6], "Revancha: mismos seis magos de agua, mismos mandos (J4 con su sustituto) y marcador");
            // Volver al menú y a la sala conserva a los participantes.
            Session.OpenMenu();
            yield return Wait(.1f);
            Session.OpenBattleLobby();
            yield return Wait(.1f);
            Check(BattleRoster.Humans == 6 && Session.BattleLobbyOpen, "Al volver a la sala siguen los seis");
            yield return Shot("16-sala-conservada");
        }

        void Cleanup()
        {
            Application.logMessageReceived -= OnLog;
            Time.timeScale = 1;
            AudioListener.pause = false;
            PlayerWizardInput.ForcedKeyboard = null;
            PlayerWizardInput.ForcedMouse = null;
            ArenaSession.TestKeyboards.Clear();
            var devices = new List<InputDevice> { keyboard, keyboard2, mouse };
            devices.AddRange(pads);
            foreach (var device in devices) if (device != null && device.added) InputSystem.RemoveDevice(device);
            BattleRoster.Reset();
            LocalPlayers.Reset();
            ArenaHud.AcceptMouse = oldMouse;
            InputSystem.settings.backgroundBehavior = oldBackground;
        }
    }
}
