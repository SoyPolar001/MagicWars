using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace MagicWars.Testing
{
    /// <summary>
    /// Prueba automática del juego real: pulsa teclas y mueve el ratón con dispositivos virtuales,
    /// comprueba el resultado, guarda capturas de pantalla (con la interfaz) y escribe un informe.
    /// Solo se activa con el argumento <c>-magicwars-autotest</c> (ejecutable) o desde
    /// <b>Magic Wars → Prueba automática en Play</b> (editor). En una partida normal no hace nada.
    /// </summary>
    public sealed class AutoPilot : MonoBehaviour
    {
        public static Action<bool> Finished;
        public string OutputDir;
        public string Prefix = "";
        public bool Quick, InEditor;

        readonly StringBuilder report = new StringBuilder();
        readonly HashSet<Key> held = new HashSet<Key>();
        int failures, errors;
        Keyboard keyboard;
        Mouse mouse;
        Vector2 pointer;
        bool leftButton;
        Func<Vector3> track;
        readonly float[] audioBuffer = new float[1024];
        float audioPeak;
        int audioFrames;

        ArenaSession Session => ArenaWorld.Session;
        Wizard Player => ArenaWorld.Player;
        Wizard Rival => ArenaWorld.Rival;
        DuelMatch Duel => Session ? Session.Duel : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = Environment.GetCommandLineArgs();
            if (!args.Contains("-magicwars-autotest")) return;
            string output = Arg(args, "-magicwars-out") ?? Path.Combine(Application.dataPath, "..", "PrototypeChecks");
            Launch(output, args.Contains("-magicwars-quick"), false, $"build-{Screen.width}x{Screen.height}-");
        }

        public static AutoPilot Launch(string outputDir, bool quick, bool inEditor, string prefix)
        {
            var pilot = new GameObject("Piloto automático").AddComponent<AutoPilot>();
            pilot.OutputDir = outputDir;
            pilot.Quick = quick;
            pilot.InEditor = inEditor;
            pilot.Prefix = prefix;
            return pilot;
        }

        static string Arg(string[] args, string name)
        {
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        void Awake() { DontDestroyOnLoad(gameObject); }

        IEnumerator Start()
        {
            Application.runInBackground = true;
            Application.logMessageReceived += OnLog;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard = InputSystem.AddDevice<Keyboard>("Teclado del piloto");
            mouse = InputSystem.AddDevice<Mouse>("Ratón del piloto");
            PlayerWizardInput.ForcedKeyboard = keyboard;
            PlayerWizardInput.ForcedMouse = mouse;
            ArenaHud.AcceptMouse = false; // un clic real en la ventana no debe interferir con la prueba
            ArenaSession.PadsInMenu = false; // ni un mando real conectado
            Directory.CreateDirectory(OutputDir);
            Info($"Pantalla {Screen.width}x{Screen.height} · editor={InEditor} · {(Quick ? "prueba rápida" : "prueba completa")}");
            var body = Quick ? QuickRun() : FullRun();
            while (true)
            {
                object current;
                try
                {
                    if (!body.MoveNext()) break;
                    current = body.Current;
                }
                catch (Exception e)
                {
                    Check("La prueba termina sin excepciones", false, e.ToString());
                    break;
                }
                yield return current;
            }
            Finish();
        }

        void Update()
        {
            if (track != null && Camera.main) pointer = Camera.main.WorldToScreenPoint(track());
            // Se reenvía el estado cada fotograma: así no importa si un evento suelto se pierde.
            if (keyboard != null) InputSystem.QueueStateEvent(keyboard, new KeyboardState(held.ToArray()));
            if (mouse != null) InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer }.WithButton(MouseButton.Left, leftButton));
            SampleAudio();
        }

        void SampleAudio()
        {
            AudioListener.GetOutputData(audioBuffer, 0);
            float peak = 0;
            foreach (float v in audioBuffer) peak = Mathf.Max(peak, Mathf.Abs(v));
            audioPeak = Mathf.Max(audioPeak, peak);
            if (peak > .01f) audioFrames++;
        }

        // ---------- Guion completo ----------

        IEnumerator FullRun()
        {
            yield return Wait(1.2f);
            Check("Al iniciar se muestra el menú de modos", Session && Session.MenuOpen);
            if (!InEditor) Check("La interfaz se dibuja en pantalla", ArenaHud.LastDrawFrame > 0);
            Shot("01-menu");

            Tap(Key.Digit1);
            yield return Until(() => Session && Session.ClassSelectOpen, 2);
            Check("Tecla 1: se abre la elección de elemento para el entrenamiento", Session.ClassSelectOpen && Session.PendingMode == ArenaMode.Training && !Session.CombatLive);
            yield return Wait(.25f);
            Shot("01b-elegir-elemento");
            Tap(Key.Digit1);
            yield return Until(() => Session && Session.Mode == ArenaMode.Training && !Session.MenuOpen && !Session.ClassSelectOpen, 2);
            yield return Wait(.4f);
            Check("Tecla 1 (fuego): arena de entrenamiento con el mago de fuego",
                Session.Mode == ArenaMode.Training && !Session.MenuOpen && ArenaWorld.Wizards.Count == 1 && Targets().Length == 5 && Player.Element == Element.Fire && Player.Kit is FireSpells);

            Aim(Center().transform.position + Vector3.up * ArenaWorld.ShotHeight);
            yield return Wait(.2f);
            leftButton = true;
            yield return Wait(.6f);
            Info($"Estado: menú={Session.MenuOpen} combate={Session.CombatLive} activo={Player.CombatActive} bloqueado={Player.MovementLocked} escala={Time.timeScale} sesiones={FindObjectsByType<ArenaSession>().Length} clic={mouse.leftButton.isPressed} bolas={Player.PrimaryCasts} cerebro={Player.Brain} habilitado={(Player.Brain ? Player.Brain.isActiveAndEnabled : false)}");
            Shot("02-entrenamiento-disparo");
            yield return Wait(.5f);
            leftButton = false;
            yield return Until(() => !Center().Alive, 2);
            Check("Las bolas de fuego derriban al muñeco central", !Center().Alive && Session.Defeated >= 1);
            yield return Until(() => Center().Alive, 4.5f);
            Check("El muñeco reaparece con la vida completa", Center().Alive && Center().Health == PracticeTarget.MaxHealth);

            Press(Key.W);
            yield return Wait(.4f);
            Release(Key.W);
            Aim(new Vector3(0, 0, 3.2f));
            yield return Wait(.15f);
            Tap(Key.Q);
            yield return Wait(.4f);
            Shot("03-entrenamiento-sello");
            yield return Wait(.8f);
            Check("El sello quita 65 de vida al muñeco", Center().Health == PracticeTarget.MaxHealth - EmberSeal.Damage, "vida " + Center().Health);

            float x0 = Player.transform.position.x;
            Press(Key.D); Press(Key.Space);
            yield return Wait(.12f);
            Release(Key.Space); Release(Key.D);
            yield return Wait(.25f);
            Check("Espacio + D esquiva hacia la derecha", Player.transform.position.x - x0 > 2.5f, $"avance {Player.transform.position.x - x0:0.00}");

            Player.Teleport(new Vector3(9, 0, 2));
            yield return Until(() => Player.Health < Wizard.MaxHealth, 7);
            Check("El centinela avisa, dispara y hiere al mago", Player.Health < Wizard.MaxHealth);
            yield return Wait(.1f);
            Shot("04-entrenamiento-dano");
            Player.Teleport(ArenaWorld.Spawn);

            Check("Antes de pausar, el menú está cerrado", !Session.MenuOpen);
            Tap(Key.Escape);
            yield return Wait(.3f);
            Check("Esc pausa el juego", Session.Paused && Time.timeScale == 0);
            Shot("05-pausa");
            Tap(Key.M);
            yield return Wait(.3f);
            Check("M abre el menú de modos (desde la pausa)", Session.MenuOpen && !Session.Paused && Time.timeScale == 1);

            // ---------- Duelo ----------
            Tap(Key.Digit2);
            yield return Until(() => Session && Session.ClassSelectOpen, 2);
            yield return Wait(.25f);
            Tap(Key.Digit1);
            yield return Until(() => Session && Session.Mode == ArenaMode.Duel, 2);
            yield return Wait(.3f);
            Check("Tecla 2: duelo con dos magos de bandos distintos",
                Session.Mode == ArenaMode.Duel && ArenaWorld.Wizards.Count == 2 && Rival && Rival.Team != Player.Team && Targets().Length == 0);
            Check("El rival lo controla la computadora y el jugador el teclado",
                Rival.Brain is DuelAI && Player.Brain is PlayerWizardInput && !Rival.IsLocalPlayer);
            Check("La ronda empieza con cuenta atrás", Duel && Duel.State == RoundState.Countdown);
            Shot("06-duelo-cuenta-atras");

            Vector3 start = Player.transform.position;
            int shots = Player.PrimaryCasts;
            Aim(Rival.transform.position + Vector3.up);
            leftButton = true; Press(Key.W);
            yield return Wait(.8f);
            leftButton = false; Release(Key.W);
            Check("Durante la cuenta atrás no hay combate ni movimiento",
                Player.PrimaryCasts == shots && Rival.PrimaryCasts == 0 && (Player.transform.position - start).magnitude < .05f && MagicProjectile.Active.Count == 0);
            yield return Until(() => Duel.State == RoundState.Fight, 4);
            Check("Tras la cuenta atrás empieza el combate", Duel.State == RoundState.Fight);

            bool warningShot = false, fightShot = false;
            float fightStart = Time.realtimeSinceStartup;
            track = () => Rival ? Rival.transform.position + Vector3.up * ArenaWorld.ShotHeight : Vector3.zero;
            while (Duel.State == RoundState.Fight && Time.realtimeSinceStartup - fightStart < 30)
            {
                float t = Time.realtimeSinceStartup - fightStart;
                leftButton = true;
                bool left = ((int)(t / .9f) % 2) == 0;
                if (left) { held.Add(Key.A); held.Remove(Key.D); } else { held.Add(Key.D); held.Remove(Key.A); }
                if (!warningShot && Rival.Telegraph > .5f) { warningShot = true; Shot("07-duelo-aviso-rival"); }
                if (!fightShot && t > 2.5f) { fightShot = true; Shot("08-duelo-combate"); }
                yield return null;
            }
            leftButton = false; held.Remove(Key.A); held.Remove(Key.D); track = null;
            Info($"Ronda 1 tras {Time.realtimeSinceStartup - fightStart:0.0} s: vida jugador {Player.Health}, rival {Rival.Health}; bolas jugador {Player.PrimaryCasts}, rival {Rival.PrimaryCasts}; esquivas IA {((DuelAI)Rival.Brain).DodgesTried}, sellos IA {((DuelAI)Rival.Brain).SealsCast}");
            Check("El rival anuncia sus disparos y dispara", warningShot && Rival.PrimaryCasts > 0);
            if (Duel.State == RoundState.Fight)
            {
                Info("La ronda 1 no terminó en 30 s; se termina dañando al rival directamente.");
                while (Rival.Alive && Duel.State == RoundState.Fight) { Rival.TakeDamage(999, Vector3.forward, Teams.Player); yield return Wait(.55f); }
            }
            yield return Wait(.2f);
            Check("La ronda termina con un resultado", Duel.State == RoundState.Over, Duel.PlayerWon ? "victoria" : "derrota");
            Check("Al terminar se apagan los hechizos en vuelo", MagicProjectile.Active.Count == 0 && EmberSeal.Active.Count == 0);
            Shot("09-duelo-resultado-1");
            int playerShots = Player.PrimaryCasts, rivalShots = Rival.PrimaryCasts;
            Aim(Rival.transform.position + Vector3.up);
            leftButton = true;
            yield return Wait(1f);
            leftButton = false;
            Check("Tras terminar la ronda no hay combate", Player.PrimaryCasts == playerShots && Rival.PrimaryCasts == rivalShots);

            var baseline = Census();
            Info("Objetos al terminar la ronda 1: " + baseline);
            yield return Until(() => Duel.CanRematch, 2);
            Tap(Key.Enter);
            yield return Wait(.3f);
            Check("Enter: revancha (ronda 2, vida completa, cuenta atrás)",
                Duel.Round == 2 && Duel.State == RoundState.Countdown && Player.Health == Wizard.MaxHealth && Rival.Health == Wizard.MaxHealth);
            Check("La revancha no duplica magos, efectos ni sonidos", Census() == baseline, Census());

            // Ronda 2: el jugador se queda quieto; la IA debe ganar sin puntería perfecta.
            yield return Until(() => Duel.State == RoundState.Fight, 4);
            int rivalBefore = Rival.PrimaryCasts, sealsBefore = ((DuelAI)Rival.Brain).SealsCast, hits = 0, lastHealth = Player.Health;
            float roundStart = Time.realtimeSinceStartup;
            while (Duel.State == RoundState.Fight && Time.realtimeSinceStartup - roundStart < 45)
            {
                if (Player.Health < lastHealth) hits++;
                lastHealth = Player.Health;
                yield return null;
            }
            if (Player.Health < lastHealth) hits++;
            int fired = Rival.PrimaryCasts - rivalBefore, seals = ((DuelAI)Rival.Brain).SealsCast - sealsBefore;
            Info($"Ronda 2 (jugador quieto): {Time.realtimeSinceStartup - roundStart:0.0} s, {fired} bolas del rival, {hits} golpes recibidos (incluye sellos), sellos IA {seals}");
            Check("La IA derrota a un mago quieto", Duel.State == RoundState.Over && !Duel.PlayerWon);
            Check("La IA falla algunos ataques (no apunta perfectamente)", fired > 0 && hits < fired + seals, $"{hits} golpes de {fired} bolas y {seals} sellos");
            yield return Wait(.6f);
            Shot("10-duelo-derrota");

            // Varias revanchas y reinicios de ronda seguidos.
            for (int i = 0; i < 3; i++)
            {
                yield return Until(() => Duel.CanRematch || Duel.State != RoundState.Over, 2);
                if (Duel.State == RoundState.Over) Tap(Key.R); // R también vale como revancha
                yield return Until(() => Duel.State == RoundState.Fight, 4.5f);
                track = () => Rival ? Rival.transform.position + Vector3.up * ArenaWorld.ShotHeight : Vector3.zero;
                leftButton = true;
                yield return Wait(1.5f);
                leftButton = false;
                track = null;
                Tap(Key.R); // repetir la ronda en pleno combate
                yield return Wait(.3f);
                bool ok = Duel.State == RoundState.Countdown && Player.Health == Wizard.MaxHealth && Rival.Health == Wizard.MaxHealth
                    && MagicProjectile.Active.Count == 0 && EmberSeal.Active.Count == 0;
                Check($"Reinicio de ronda {i + 1}: todo vuelve al inicio", ok);
                Check($"Reinicio de ronda {i + 1}: sin duplicados", Census() == baseline, Census());
                while (Rival.Alive) { yield return Until(() => Duel.State == RoundState.Fight, 4.5f); Rival.TakeDamage(999, Vector3.forward, Teams.Player); yield return Wait(.55f); }
            }

            // Volver a elegir el duelo desde el menú reconstruye la arena sin dejar restos (ahora con hielo).
            Tap(Key.M);
            yield return Wait(.3f);
            Tap(Key.Digit2);
            yield return Until(() => Session.ClassSelectOpen, 2);
            yield return Wait(.2f);
            Tap(Key.RightArrow);
            yield return Wait(.25f);
            Check("Flecha derecha resalta el hielo", Session.ClassSelectOpen && Session.ClassSelection == Element.Ice);
            Shot("11-elegir-hielo");
            Tap(Key.Enter);
            yield return Until(() => !Session.ClassSelectOpen && Session.Mode == ArenaMode.Duel, 2);
            yield return Wait(.5f);
            Check("Elegir el duelo de nuevo deja una sola arena",
                FindObjectsByType<Wizard>().Length == 2 && FindObjectsByType<ArenaSession>().Length == 1 && FindObjectsByType<DuelMatch>().Length == 1 &&
                FindObjectsByType<Camera>().Length == 1 && FindObjectsByType<AudioListener>().Length == 1 && FindObjectsByType<AudioSource>().Length <= 14, Census());
            // Se recorren aquí (no como corrutinas anidadas) para que un fallo quede en el informe.
            for (var step = IceDuel(); step.MoveNext();) yield return step.Current;
            for (var step = IceTraining(); step.MoveNext();) yield return step.Current;

            CheckAudio();
            Check("Sin errores en la consola", errors == 0, errors + " errores");
        }

        // ---------- Hielo ----------

        /// <summary>Duelo con el mago de hielo contra el rival de fuego: esquirlas, muro, ralentización y revancha.</summary>
        IEnumerator IceDuel()
        {
            Check("Hielo: el jugador es de hielo y el rival de la computadora sigue siendo de fuego",
                Player.Element == Element.Ice && Player.Kit is IceSpells && Rival.Element == Element.Fire && Rival.Brain is DuelAI && Rival.Look == WizardLook.Rival);
            yield return Until(() => Duel.State == RoundState.Fight, 4);
            float start = Time.realtimeSinceStartup, nextWallTry = 1f;
            bool wallShot = false, fightShot = false, wallSeen = false, rivalFireOnWall = false;
            int rivalHealth = Rival.Health;
            track = () => Rival ? Rival.transform.position + Vector3.up * ArenaWorld.ShotHeight : Vector3.zero;
            while (Duel.State == RoundState.Fight && Time.realtimeSinceStartup - start < 14)
            {
                float t = Time.realtimeSinceStartup - start;
                leftButton = true;
                bool left = ((int)(t / 1.1f) % 2) == 0;
                if (left) { held.Add(Key.A); held.Remove(Key.D); } else { held.Add(Key.D); held.Remove(Key.A); }
                // Cada poco intenta levantar un muro a 3 m, entre el jugador y el rival.
                if (t > nextWallTry && Player.SecondaryWait <= 0)
                {
                    nextWallTry = t + .6f;
                    Vector3 toward = Rival.transform.position - Player.transform.position;
                    toward.y = 0;
                    Vector3 spot = Player.transform.position + toward.normalized * 3;
                    track = () => spot;
                    yield return Wait(.05f);
                    Tap(Key.Q);
                    yield return Wait(.2f);
                    track = () => Rival ? Rival.transform.position + Vector3.up * ArenaWorld.ShotHeight : Vector3.zero;
                }
                foreach (var wall in IceWall.Active)
                {
                    if (!wall) continue;
                    wallSeen = true;
                    if (wall.LastFireHit > 0) rivalFireOnWall = true;
                    if (!wallShot && wall.State == IceWall.Phase.Standing) { wallShot = true; Shot("12-hielo-muro"); }
                }
                if (!fightShot && t > 4) { fightShot = true; Shot("13-hielo-combate"); }
                yield return null;
            }
            leftButton = false; held.Remove(Key.A); held.Remove(Key.D); track = null;
            Info($"Duelo de hielo tras {Time.realtimeSinceStartup - start:0.0} s: vida jugador {Player.Health}, rival {Rival.Health}; esquirlas {Player.PrimaryCasts}, muros {Player.SecondaryCasts}, " +
                 $"rival ralentizado {Rival.TimesSlowed} veces; bolas del rival {Rival.PrimaryCasts}; fuego del rival sobre un muro: {(rivalFireOnWall ? "sí" : "no")}");
            Check("Q levanta un muro de hielo en combate real", wallSeen && Player.SecondaryCasts > 0);
            Check("Las esquirlas dañan y ralentizan al rival en combate real", Rival.TimesSlowed > 0 && (Rival.Health < rivalHealth || Duel.State == RoundState.Over));
            if (Duel.State == RoundState.Fight)
                while (Rival.Alive && Duel.State == RoundState.Fight) { Rival.TakeDamage(999, Vector3.forward, Teams.Player); yield return Wait(.55f); }
            yield return Wait(.8f);
            Check("Al terminar la ronda no queda ningún muro de hielo", IceWall.Active.Count == 0 && FindObjectsByType<IceWall>().Length == 0, Census());
            Shot("14-hielo-resultado");
            var baseline = Census();
            yield return Until(() => Duel.CanRematch, 2);
            Tap(Key.Enter);
            yield return Wait(.4f);
            Check("Revancha con hielo: vida completa, sin ralentización ni muros", Duel.State == RoundState.Countdown && Player.Health == Wizard.MaxHealth &&
                !Player.IsSlowed && !Rival.IsSlowed && IceWall.Active.Count == 0 && Player.Element == Element.Ice);
            Check("Revancha con hielo: sin duplicados", Census() == baseline, Census());
        }

        /// <summary>Entrenamiento con el mago de hielo: esquirlas contra el muñeco, muro y pausa.</summary>
        IEnumerator IceTraining()
        {
            Tap(Key.Escape);
            yield return Wait(.3f);
            Tap(Key.M);
            yield return Wait(.3f);
            Tap(Key.Digit1);
            yield return Until(() => Session.ClassSelectOpen, 2);
            yield return Wait(.2f);
            Tap(Key.Digit2);
            yield return Until(() => !Session.ClassSelectOpen && Session.Mode == ArenaMode.Training, 2);
            yield return Wait(.4f);
            Check("Tecla 2 (hielo): entrenamiento con el mago de hielo", Player.Element == Element.Ice && Targets().Length == 5 && IceWall.Active.Count == 0);
            Aim(Center().transform.position + Vector3.up * ArenaWorld.ShotHeight);
            yield return Wait(.2f);
            leftButton = true;
            yield return Until(() => !Center().Alive, 4);
            leftButton = false;
            Check("Las esquirlas derriban al muñeco central", !Center().Alive, "esquirlas " + Player.PrimaryCasts);
            Aim(new Vector3(0, 0, -1.5f));
            yield return Wait(.15f);
            Tap(Key.Q);
            yield return Wait(.6f);
            var wall = IceWall.Active.Count > 0 ? IceWall.Active[0] : null;
            Check("Q levanta el muro de hielo en el entrenamiento", wall && wall.State == IceWall.Phase.Standing);
            Shot("15-hielo-entrenamiento-muro");
            Tap(Key.Escape);
            yield return Wait(.3f);
            float remaining = wall ? wall.Remaining : 0;
            yield return Wait(.5f);
            Check("En pausa el muro no se consume", wall && Mathf.Abs(wall.Remaining - remaining) < .01f && Session.Paused);
            Shot("16-hielo-pausa");
            Tap(Key.Escape);
            yield return Wait(.3f);
            Tap(Key.R);
            yield return Wait(.5f);
            Check("R reinicia el entrenamiento sin muros", IceWall.Active.Count == 0 && FindObjectsByType<IceWall>().Length == 0 && Player.Element == Element.Ice && FindObjectsByType<Wizard>().Length == 1);
        }

        // ---------- Guion corto (otras resoluciones) ----------

        IEnumerator QuickRun()
        {
            yield return Wait(1.2f);
            if (!InEditor) Check("La interfaz se dibuja en pantalla", ArenaHud.LastDrawFrame > 0);
            Shot("01-menu");
            Tap(Key.Digit1);
            yield return Wait(.4f);
            Shot("01b-elegir-elemento");
            Tap(Key.Digit1);
            yield return Wait(.6f);
            Aim(Center().transform.position + Vector3.up * ArenaWorld.ShotHeight);
            leftButton = true;
            yield return Wait(.5f);
            Shot("02-entrenamiento");
            leftButton = false;
            Tap(Key.Escape);
            yield return Wait(.3f);
            Shot("05-pausa");
            Tap(Key.M);
            yield return Wait(.3f);
            Tap(Key.Digit2);
            yield return Wait(.4f);
            Tap(Key.Digit2); // hielo contra el rival de fuego
            yield return Wait(.6f);
            Shot("06-duelo-cuenta-atras");
            yield return Until(() => Duel && Duel.State == RoundState.Fight, 4);
            track = () => Rival ? Rival.transform.position + Vector3.up * ArenaWorld.ShotHeight : Vector3.zero;
            leftButton = true;
            yield return Wait(1.2f);
            Vector3 toward = Rival.transform.position - Player.transform.position;
            toward.y = 0;
            Vector3 spot = Player.transform.position + toward.normalized * 3;
            track = () => spot;
            yield return Wait(.05f);
            Tap(Key.Q);
            yield return Wait(.2f);
            track = () => Rival ? Rival.transform.position + Vector3.up * ArenaWorld.ShotHeight : Vector3.zero;
            yield return Wait(1.1f);
            Shot("08-duelo-combate");
            leftButton = false;
            track = null;
            Check("Duelo de hielo contra el rival de fuego", Player.Element == Element.Ice && Rival.Element == Element.Fire);
            while (Rival && Rival.Alive) { Rival.TakeDamage(999, Vector3.forward, Teams.Player); yield return Wait(.55f); }
            yield return Wait(.8f);
            Shot("09-duelo-resultado");
            Check("Sin errores en la consola", errors == 0, errors + " errores");
        }

        // ---------- Ayudas ----------

        void CheckAudio()
        {
            string folder = Path.Combine(OutputDir, "audio");
            ArenaAudio.ExportWavs(folder);
            bool allOk = true;
            foreach (Sfx sound in Enum.GetValues(typeof(Sfx)))
            {
                var (peak, rms, seconds) = ArenaAudio.Analyze(sound);
                bool ok = peak > .05f && peak <= .901f && seconds > .05f;
                allOk &= ok;
                Info($"  sonido {sound}: {seconds:0.00} s, pico {peak:0.00}, eficaz {rms:0.000}, reproducido {ArenaAudio.PlayCounts[(int)sound]} veces");
            }
            Check("Los sonidos generados no están en silencio ni saturan", allOk);
            Info($"Salida de audio: frecuencia {AudioSettings.outputSampleRate} Hz, altavoces {AudioSettings.driverCapabilities}, pico medido {audioPeak:0.000}, fotogramas con señal {audioFrames}");
            if (InEditor) Info("En el editor sin ventana no se mide la salida real de audio.");
            else Check("La salida de audio del juego tiene señal (medida, no escuchada)", audioPeak > .01f && audioFrames > 10);
        }

        static PracticeTarget[] Targets() => FindObjectsByType<PracticeTarget>();
        static PracticeTarget Center() => Targets().First(t => !t.Hostile && Mathf.Abs(t.transform.position.x) < .1f);

        static string Census()
        {
            return $"magos {FindObjectsByType<Wizard>().Length}, sesiones {FindObjectsByType<ArenaSession>().Length}, duelos {FindObjectsByType<DuelMatch>().Length}, " +
                   $"fuentes de sonido {FindObjectsByType<AudioSource>().Length}, sistemas de partículas {FindObjectsByType<ParticleSystem>().Length}, " +
                   $"líneas {FindObjectsByType<LineRenderer>().Length}, estelas {FindObjectsByType<TrailRenderer>().Length}, " +
                   $"proyectiles {MagicProjectile.Active.Count + FindObjectsByType<MagicProjectile>().Length}, sellos {FindObjectsByType<EmberSeal>().Length}, " +
                   $"muros {IceWall.Active.Count + FindObjectsByType<IceWall>().Length}, " +
                   $"luces {FindObjectsByType<Light>().Length}, cámaras {FindObjectsByType<Camera>().Length}";
        }

        void Aim(Vector3 world)
        {
            track = null;
            if (Camera.main) pointer = Camera.main.WorldToScreenPoint(world);
        }

        void Press(Key key) => held.Add(key);
        void Release(Key key) => held.Remove(key);
        void Tap(Key key) { held.Add(key); StartCoroutine(ReleaseLater(key)); }

        IEnumerator ReleaseLater(Key key)
        {
            yield return new WaitForSecondsRealtime(.1f);
            held.Remove(key);
        }

        static object Wait(float seconds) => new WaitForSecondsRealtime(seconds);

        static object Until(Func<bool> condition, float timeout)
        {
            float end = Time.realtimeSinceStartup + timeout;
            return new WaitUntil(() => SafeCheck(condition) || Time.realtimeSinceStartup >= end);
        }

        static bool SafeCheck(Func<bool> condition)
        {
            try { return condition(); } catch { return false; }
        }

        void Shot(string name)
        {
            string path = Path.Combine(OutputDir, Prefix + name + ".png");
            if (!InEditor) { ScreenCapture.CaptureScreenshot(path); return; }
            // En el editor sin ventana no hay pantalla que capturar: se renderiza la cámara (sin interfaz).
            var camera = Camera.main;
            if (!camera) return;
            const int width = 1280, height = 720;
            var texture = new RenderTexture(width, height, 24);
            camera.targetTexture = texture;
            camera.aspect = width / (float)height;
            camera.GetComponent<ArenaCamera>().Frame(true);
            camera.Render();
            RenderTexture.active = texture;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            File.WriteAllBytes(path, image.EncodeToPNG());
            camera.targetTexture = null;
            camera.ResetAspect();
            RenderTexture.active = null;
            Destroy(texture);
            Destroy(image);
        }

        void Check(string name, bool ok, string detail = null)
        {
            if (!ok) failures++;
            string line = (ok ? "PASS: " : "FAIL: ") + name + (string.IsNullOrEmpty(detail) ? "" : "  (" + detail + ")");
            report.AppendLine(line);
            Debug.Log("AUTOPILOT " + line);
        }

        void Info(string text)
        {
            report.AppendLine("  " + text);
            Debug.Log("AUTOPILOT " + text);
        }

        void OnLog(string message, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            // Error conocido del editor al importar un shader del paquete URP en modo batch (ya ocurría antes
            // de esta etapa y no viene del juego). Se anota aparte; cualquier otro error sí cuenta.
            if (message.StartsWith("Host type is not matching any asset type at Path Packages/com.unity."))
            {
                report.AppendLine("  AVISO DEL EDITOR (paquete de Unity, no del juego): " + message);
                return;
            }
            errors++;
            report.AppendLine("  CONSOLA " + type + ": " + message);
        }

        void Finish()
        {
            Application.logMessageReceived -= OnLog;
            PlayerWizardInput.ForcedKeyboard = null;
            PlayerWizardInput.ForcedMouse = null;
            ArenaHud.AcceptMouse = true;
            ArenaSession.PadsInMenu = true;
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            if (mouse != null) InputSystem.RemoveDevice(mouse);
            keyboard = null;
            mouse = null;
            bool passed = failures == 0;
            report.AppendLine(passed ? "RESULT: PASS" : $"RESULT: FAIL ({failures})");
            File.WriteAllText(Path.Combine(OutputDir, Prefix + "informe.txt"), report.ToString());
            Debug.Log(passed ? "MAGIC_WARS_AUTOPILOT_PASSED" : "MAGIC_WARS_AUTOPILOT_FAILED");
            Finished?.Invoke(passed);
            if (!InEditor) StartCoroutine(QuitSoon(passed));
        }

        IEnumerator QuitSoon(bool passed)
        {
            yield return new WaitForSecondsRealtime(.5f); // deja terminar la última captura
            Application.Quit(passed ? 0 : 1);
        }
    }
}
