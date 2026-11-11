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

        // Las pruebas antiguas recorren el menú de ocho modos y las salas sin la pantalla «Elige tu mago».
        void Awake() { DontDestroyOnLoad(gameObject); ArenaSession.Legacy = true; }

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
            // Perfil de ajustes propio: la prueba empieza con los valores originales y no toca los tuyos.
            GameSettings.UseProfile("Prueba");
            GameSettings.DeleteSaved();
            GameSettings.Load();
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
            for (var step = MenuSettings(); step.MoveNext();) yield return step.Current;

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
            Tap(Key.O);
            yield return Wait(.3f);
            Check("O en la pausa abre los ajustes sin quitar la pausa", Session.SettingsOpen && Session.Paused && Time.timeScale == 0 && !Session.CombatLive);
            Shot("05b-pausa-ajustes");
            Tap(Key.Escape);
            yield return Wait(.3f);
            Check("Esc en los ajustes vuelve a la pausa (no la quita)", !Session.SettingsOpen && Session.Paused && Time.timeScale == 0);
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
            // Duelo de práctica: Enter lleva a la pantalla del rival; «Jugar ya» (resaltado) es el duelo clásico contra el Fuego.
            yield return Until(() => Session.RivalSelectOpen, 2);
            Check("Enter en la elección de clase del duelo: pantalla del rival con «Jugar ya» resaltado", Session.RivalSelectOpen && DuelSetup.Focus == 0 && DuelSetup.Classic);
            yield return Wait(.2f);
            Shot("11b-elegir-rival");
            Tap(Key.Enter);
            yield return Until(() => !Session.ClassSelectOpen && !Session.RivalSelectOpen && Session.Mode == ArenaMode.Duel, 2);
            yield return Wait(.5f);
            Check("Elegir el duelo de nuevo deja una sola arena",
                FindObjectsByType<Wizard>().Length == 2 && FindObjectsByType<ArenaSession>().Length == 1 && FindObjectsByType<DuelMatch>().Length == 1 &&
                FindObjectsByType<Camera>().Length == 1 && FindObjectsByType<AudioListener>().Length == 1 && FindObjectsByType<AudioSource>().Length <= 14, Census());
            // Se recorren aquí (no como corrutinas anidadas) para que un fallo quede en el informe.
            // El muro de hielo y el charco se retiraron en la etapa «40 hechizos de ataque»: estas secciones siguen comprobando sus sistemas
            // con el equipo anterior (SpellBook.Legacy). Los 40 ataques actuales los comprueban las baterías de ataque y del catálogo.
            SpellBook.Legacy = true;
            Info("Hielo y agua con el equipo anterior (muro de hielo y charco, retirados en la etapa de ataque)");
            for (var step = IceDuel(); step.MoveNext();) yield return step.Current;
            for (var step = IceTraining(); step.MoveNext();) yield return step.Current;
            SpellBook.Legacy = false;
            for (var step = ShakeAndDifficulty(); step.MoveNext();) yield return step.Current;
            SpellBook.Legacy = true;
            for (var step = WaterSolo(); step.MoveNext();) yield return step.Current;
            SpellBook.Legacy = false;

            CheckAudio();
            Check("Sin errores en la consola", errors == 0, errors + " errores");
        }

        // ---------- Ajustes ----------

        IEnumerator TapWait(Key key, int times = 1)
        {
            for (int i = 0; i < times; i++)
            {
                Tap(key);
                yield return Wait(.2f);
            }
        }

        /// <summary>Ajustes desde el menú de modos, solo con teclado: cambiar, comprobar, restaurar y volver.</summary>
        IEnumerator MenuSettings()
        {
            Tap(Key.Digit7);
            yield return Until(() => Session.SettingsOpen, 2);
            Check("Tecla 7 en el menú: se abren los ajustes", Session.SettingsOpen && Session.MenuOpen && Session.SettingsSelection == 0);
            Check("Los ajustes empiezan en los valores originales", GameSettings.AreDefaults && Mathf.Approximately(AudioListener.volume, 1));
            yield return Wait(.2f);
            Shot("01c-ajustes");
            for (var s = TapWait(Key.LeftArrow, 3); s.MoveNext();) yield return s.Current;
            Check("Flecha izquierda baja el volumen al 70 % y se aplica al sonido", Mathf.Approximately(GameSettings.Volume, .7f) && Mathf.Approximately(AudioListener.volume, .7f), $"volumen {GameSettings.Volume:0.00}, AudioListener {AudioListener.volume:0.00}");
            for (var s = TapWait(Key.DownArrow); s.MoveNext();) yield return s.Current;
            for (var s = TapWait(Key.LeftArrow, 11); s.MoveNext();) yield return s.Current;
            Check("El temblor de cámara baja hasta 0 % y no pasa de ahí", Session.SettingsSelection == 1 && GameSettings.Shake == 0);
            for (var s = TapWait(Key.DownArrow); s.MoveNext();) yield return s.Current;
            for (var s = TapWait(Key.RightArrow, 2); s.MoveNext();) yield return s.Current;
            Check("Flecha derecha sube la dificultad hasta Difícil", Session.SettingsSelection == 2 && GameSettings.Difficulty == AIDifficulty.Dificil);
            Shot("01d-ajustes-cambiados");
            for (var s = TapWait(Key.DownArrow); s.MoveNext();) yield return s.Current;
            for (var s = TapWait(Key.Enter); s.MoveNext();) yield return s.Current;
            Check("Enter en «Restaurar valores originales» los recupera", GameSettings.AreDefaults && Mathf.Approximately(AudioListener.volume, 1) && Session.SettingsOpen);
            for (var s = TapWait(Key.Escape); s.MoveNext();) yield return s.Current;
            Check("Esc cierra los ajustes y vuelve al menú", !Session.SettingsOpen && Session.MenuOpen);
        }

        /// <summary>Temblor de cámara a 0 % y dificultad del rival (también cambiada desde la pausa del duelo).</summary>
        IEnumerator ShakeAndDifficulty()
        {
            var cam = ArenaCamera.Instance;
            float on = 0, off = 0;
            GameSettings.SetShake(1);
            yield return Wait(.8f);
            ArenaCamera.Shake(1);
            for (float end = Time.realtimeSinceStartup + .4f; Time.realtimeSinceStartup < end;) { on = Mathf.Max(on, cam.LastShakeOffset); yield return null; }
            yield return Wait(.8f);
            GameSettings.SetShake(0);
            ArenaCamera.Shake(1);
            for (float end = Time.realtimeSinceStartup + .4f; Time.realtimeSinceStartup < end;) { off = Mathf.Max(off, cam.LastShakeOffset); yield return null; }
            Check("Temblor al 100 %: la cámara tiembla en un golpe fuerte", on > .05f, $"desplazamiento máximo {on:0.000} m");
            Check("Temblor al 0 %: la cámara no se mueve nada", off == 0, $"desplazamiento máximo {off:0.000} m");
            // Al 50 %: se compara la amplitud que aplica la cámara (sin el ruido aleatorio, que hacía variar la medida entre pruebas).
            yield return Wait(.8f);
            GameSettings.SetShake(1);
            ArenaCamera.Shake(1);
            yield return null;
            float full = cam.LastShakeAmplitude;
            yield return Wait(.8f);
            GameSettings.SetShake(.5f);
            ArenaCamera.Shake(1);
            yield return null;
            float half = cam.LastShakeAmplitude;
            Check("Temblor al 50 %: la mitad de amplitud", full > 0 && Mathf.Abs(half / full - .5f) < .08f, $"{half:0.000} m frente a {full:0.000} m");
            GameSettings.SetShake(1);

            // Dificultad: el jugador (fuego) se queda quieto; se mide cómo juega el rival.
            var results = new Dictionary<AIDifficulty, (float warning, float rate, int attacks, int fired)>();
            foreach (var difficulty in new[] { AIDifficulty.Facil, AIDifficulty.Dificil })
            {
                GameSettings.SetDifficulty(difficulty);
                ArenaWorld.ChosenElements[0] = Element.Fire;
                Session.ChooseMode(ArenaMode.Duel);
                yield return Wait(.2f);
                yield return Until(() => Duel && Duel.State == RoundState.Fight, 5);
                var ai = (DuelAI)Rival.Brain;
                int attacks0 = ai.AttacksStarted, casts = Rival.PrimaryCasts;
                float start = Time.time, windupStart = -1, total = 0;
                int measured = 0;
                while (Duel.State == RoundState.Fight && Time.time - start < 7)
                {
                    if (Rival.Telegraph > 0 && windupStart < 0) windupStart = Time.time;
                    if (Rival.PrimaryCasts > casts)
                    {
                        if (windupStart >= 0) { total += Time.time - windupStart; measured++; }
                        casts = Rival.PrimaryCasts;
                        windupStart = -1;
                    }
                    if (Rival.Telegraph <= 0 && Rival.PrimaryCasts == casts && windupStart >= 0 && Time.time - windupStart > 1.5f) windupStart = -1;
                    yield return null;
                }
                float seconds = Mathf.Max(.1f, Time.time - start);
                int attacks = ai.AttacksStarted - attacks0;
                results[difficulty] = (measured > 0 ? total / measured : -1, attacks / seconds, attacks, measured);
                Info($"Dificultad {GameSettings.Name(difficulty)}: {seconds:0.0} s de combate, {attacks} ataques ({attacks / seconds:0.00}/s), aviso medio {(measured > 0 ? total / measured : -1):0.00} s en {measured} disparos (esperado {ai.Tuning.AvisoDeDisparo:0.00} s), vida del jugador {Player.Health}");
                Check($"{GameSettings.Name(difficulty)}: el rival usa los valores de esa dificultad", ai.Tuning.Difficulty == difficulty);
                Check($"{GameSettings.Name(difficulty)}: el aviso antes de disparar dura lo previsto",
                    measured > 0 && Mathf.Abs(total / measured - ai.Tuning.AvisoDeDisparo) < .07f, $"{total / Mathf.Max(1, measured):0.00} s frente a {ai.Tuning.AvisoDeDisparo:0.00} s");
                Check($"{GameSettings.Name(difficulty)}: mismas recargas para los dos magos", Player.PrimaryCooldown == Rival.PrimaryCooldown && Player.SecondaryCooldown == Rival.SecondaryCooldown);
            }
            var easy = results[AIDifficulty.Facil];
            var hard = results[AIDifficulty.Dificil];
            Check("Difícil ataca más a menudo que Fácil", hard.rate > easy.rate, $"{hard.rate:0.00}/s frente a {easy.rate:0.00}/s");
            Check("Difícil avisa durante menos tiempo que Fácil", hard.warning > 0 && easy.warning > hard.warning + .15f, $"{hard.warning:0.00} s frente a {easy.warning:0.00} s");

            // Cambiar la dificultad desde la pausa del duelo afecta a la ronda en curso.
            if (Duel.State != RoundState.Fight) { Tap(Key.R); yield return Until(() => Duel.State == RoundState.Fight, 5); }
            Tap(Key.Escape);
            yield return Wait(.3f);
            Tap(Key.O);
            yield return Wait(.3f);
            Check("En la pausa del duelo, O abre los ajustes", Session.Paused && Session.SettingsOpen);
            for (var s = TapWait(Key.DownArrow, 2); s.MoveNext();) yield return s.Current;
            for (var s = TapWait(Key.LeftArrow); s.MoveNext();) yield return s.Current;
            Shot("12-pausa-duelo-ajustes");
            for (var s = TapWait(Key.Escape); s.MoveNext();) yield return s.Current;
            for (var s = TapWait(Key.Escape); s.MoveNext();) yield return s.Current;
            yield return Wait(.3f);
            Check("La dificultad cambiada en la pausa se aplica al reanudar", !Session.Paused && GameSettings.Difficulty == AIDifficulty.Normal && ((DuelAI)Rival.Brain).Tuning.Difficulty == AIDifficulty.Normal);
            GameSettings.RestoreDefaults();
        }

        // ---------- Agua ----------

        static Vector3 Ground(Vector3 v) => new Vector3(v.x, 0, v.z);

        /// <summary>Agua con teclado y ratón: entrenamiento, vista previa, hielo, deshielo, duración, sellos, duelo y pausa.</summary>
        IEnumerator WaterSolo()
        {
            var water = ElementSettings.Water;
            Session.OpenMenu();
            yield return Wait(.3f);
            Tap(Key.Digit1);
            yield return Until(() => Session.ClassSelectOpen, 2);
            yield return Wait(.2f);
            Shot("17-elegir-agua");
            Tap(Key.Digit3);
            yield return Until(() => !Session.ClassSelectOpen && Session.Mode == ArenaMode.Training, 2);
            yield return Wait(.5f);
            Check("Tecla 3: entrenamiento con el mago de agua", Player.Element == Element.Water && Player.Kit is WaterSpells && Targets().Length == 5);

            Aim(Center().transform.position + Vector3.up * ArenaWorld.ShotHeight);
            yield return Wait(.15f);
            leftButton = true;
            yield return Wait(.1f);
            leftButton = false;
            yield return Wait(.6f);
            Check("El pulso de agua hace poco daño al muñeco", Center().Health == PracticeTarget.MaxHealth - water.DanoPulso, "vida " + Center().Health);

            // Vista previa con ratón y charco.
            Vector3 spot = new Vector3(0, 0, -1);
            Aim(spot);
            yield return Wait(.2f);
            var kit = (WaterSpells)Player.Kit;
            Check("Ratón: la vista previa marca dónde caerá el charco y cuánto cubre", kit.PreviewVisible && (kit.PreviewCenter - spot).magnitude < .2f && Mathf.Abs(kit.PreviewRadius - water.RadioCharco) < .01f,
                $"centro {kit.PreviewCenter}, radio {kit.PreviewRadius:0.00}");
            Shot("18-agua-vista-previa");
            Tap(Key.Q);
            yield return Wait(.3f);
            Check("Q coloca el charco donde se veía", WaterPuddle.Active.Count == 1 && (WaterPuddle.Active[0].Center - spot).magnitude < .2f);
            var puddle = WaterPuddle.Active[0];
            float created = Time.time;
            Shot("19-agua-charco");

            // Una esquirla que pasa por encima lo congela; el mago resbala al pisarlo.
            MagicProjectile.Launch(ProjectileKind.IceShard, new Vector3(-2.6f, ArenaWorld.ShotHeight, -1), Vector3.right, Teams.Practice, null, 0, WizardLook.IceRival);
            yield return Wait(.4f);
            Check("Una esquirla congela el charco (en juego)", puddle && puddle.Frozen);
            Shot("20-agua-congelado");
            bool slipped = false;
            Press(Key.W);
            for (float end = Time.realtimeSinceStartup + 1.2f; Time.realtimeSinceStartup < end && !slipped;) { slipped = Player.OnIce; yield return null; }
            yield return Wait(.15f);
            Shot("21-agua-resbala");
            Release(Key.W);
            yield return Wait(1f);
            Check("El mago resbala sobre el charco congelado", slipped);

            // Una bola de fuego lo vuelve agua.
            MagicProjectile.Launch(ProjectileKind.Fireball, new Vector3(-2.6f, ArenaWorld.ShotHeight, -1), Vector3.right, Teams.Practice, null, 0, WizardLook.Sentinel);
            yield return Wait(.35f);
            Check("Una bola de fuego deshiela el charco (en juego)", puddle && !puddle.Frozen && puddle.Thaws == 1);
            Shot("22-agua-deshielo");
            yield return Until(() => !Player.OnIce, 2);
            Check("Sin hielo, el mago recupera el control", !Player.OnIce && Player.Grip == 1);
            Player.Teleport(ArenaWorld.Spawn);

            // Duración máxima: congelarlo y descongelarlo no la alarga.
            yield return Until(() => !puddle, water.DuracionCharco + 2);
            float lived = Time.time - created;
            Check("El charco desaparece a su duración máxima pese a congelarse y deshelarse", !puddle && Mathf.Abs(lived - water.DuracionCharco) < .35f, $"{lived:0.00} s de {water.DuracionCharco} s");

            // Sello de brasas apagado a tiempo (el centro queda dentro de la vista previa).
            Vector3 sealPoint = new Vector3(2.6f, 0, -2.5f);
            int extinguished = WaterPuddle.SealsExtinguished;
            var seal = EmberSeal.Cast(sealPoint, Teams.Practice, WizardLook.Sentinel);
            Aim(sealPoint);
            yield return Wait(.15f);
            Check("La vista previa avisa de que el charco apagará el sello", kit.PreviewCoversSeal);
            Shot("23-agua-apuntando-al-sello");
            Tap(Key.Q);
            yield return Wait(.12f);
            Check("A tiempo: el charco sobre el centro apaga el sello sin explosión", seal.Extinguished && !seal.Exploded && WaterPuddle.SealsExtinguished == extinguished + 1);
            Shot("24-agua-sello-apagado");
            yield return Wait(1f);
            Check("El sello apagado no hace daño", Player.Health == Wizard.MaxHealth);
            // Demasiado tarde: el sello ya explotó; el charco no cambia nada.
            var late = EmberSeal.Cast(new Vector3(-2.6f, 0, -2.5f), Teams.Practice, WizardLook.Sentinel);
            yield return Wait(EmberSeal.Warning + .05f);
            WaterPuddle.Cast(new Vector3(-2.6f, 0, -2.5f), Player);
            Check("Tarde: un sello que ya explotó no se «apaga»", late.Exploded && !late.Extinguished && WaterPuddle.SealsExtinguished == extinguished + 1);

            // Duelo contra la IA (sigue siendo de fuego): el pulso la empuja.
            Tap(Key.Escape);
            yield return Wait(.3f);
            Tap(Key.M);
            yield return Wait(.3f);
            Tap(Key.Digit2);
            yield return Until(() => Session.ClassSelectOpen, 2);
            yield return Wait(.2f);
            Tap(Key.Digit3);
            yield return Until(() => !Session.ClassSelectOpen && Session.Mode == ArenaMode.Duel, 2);
            Check("Duelo: tú de agua contra el rival de fuego de la computadora", Player.Element == Element.Water && Rival.Element == Element.Fire && Rival.Brain is DuelAI);
            yield return Until(() => Duel.State == RoundState.Fight, 5);
            track = () => Rival ? Rival.transform.position + Vector3.up * ArenaWorld.ShotHeight : Vector3.zero;
            leftButton = true;
            Press(Key.W); // se acerca para no fallar tanto contra un rival que se mueve de lado
            yield return Wait(1.2f);
            Release(Key.W);
            yield return Until(() => Rival.PushesReceived > 0, 15);
            yield return Wait(.2f);
            Shot("25-agua-duelo-empujon");
            leftButton = false;
            track = null;
            Check("El pulso empuja al rival de la computadora", Rival.PushesReceived > 0, $"{Rival.PushesReceived} empujones");
            Tap(Key.Q);
            yield return Wait(.2f);
            Tap(Key.Escape);
            yield return Wait(.3f);
            Shot("26-agua-pausa");
            Tap(Key.Escape);
            yield return Wait(.2f);
            Tap(Key.R);
            yield return Wait(.3f);
            Check("R reinicia la ronda sin charcos", Duel.State == RoundState.Countdown && WaterPuddle.Active.Count == 0 && FindObjectsByType<WaterPuddle>().Length == 0);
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
                   $"muros {IceWall.Active.Count + FindObjectsByType<IceWall>().Length}, charcos {WaterPuddle.Active.Count + FindObjectsByType<WaterPuddle>().Length}, " +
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
            errors++;
            report.AppendLine("  CONSOLA " + type + ": " + message);
            // Este error de Unity aparece cuando la ruta del proyecto es tan larga que algún archivo de los paquetes
            // supera los 260 caracteres de Windows y no se puede importar (ver LEEME-PROTOTIPO.md).
            if (message.StartsWith("Host type is not matching any asset type at Path Packages/"))
                report.AppendLine("  PISTA: la ruta del proyecto es demasiado larga; muévelo a una carpeta más corta (por ejemplo, directamente en tu carpeta de usuario).");
        }

        void Finish()
        {
            SpellBook.Legacy = false;
            Application.logMessageReceived -= OnLog;
            PlayerWizardInput.ForcedKeyboard = null;
            PlayerWizardInput.ForcedMouse = null;
            ArenaHud.AcceptMouse = true;
            ArenaSession.PadsInMenu = true;
            GameSettings.DeleteSaved();
            GameSettings.UseProfile(null);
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
