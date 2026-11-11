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
    /// Prueba de los ajustes en el ejecutable, en tres arranques seguidos del juego:
    /// <list type="number">
    /// <item><c>cambiar</c>: cambia volumen, temblor y dificultad con teclado, mando y ratón, y sale por el menú.</item>
    /// <item><c>comprobar</c>: al volver a abrir, los valores siguen ahí y se aplican; restaura los originales con un clic.</item>
    /// <item><c>restaurado</c>: al abrir de nuevo están los originales; borra el perfil de prueba.</item>
    /// </list>
    /// Se activa con <c>-magicwars-settingstest fase -magicwars-prefs perfil -magicwars-out carpeta</c>.
    /// Los clics de ratón los envía un script externo a la ventana (ver la guía): el juego escribe
    /// <c>clic-pedido.txt</c> con la posición del botón y espera a que el valor cambie.
    /// </summary>
    public sealed class SettingsAutoPilot : MonoBehaviour
    {
        string output, phase;
        readonly StringBuilder report = new StringBuilder();
        readonly HashSet<Key> held = new HashSet<Key>();
        GamepadState padState;
        Keyboard keyboard;
        Gamepad pad;
        int failures, errors;

        ArenaSession Session => ArenaWorld.Session;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-magicwars-settingstest");
            if (i < 0 || i + 1 >= args.Length) return;
            var pilot = new GameObject("Prueba de ajustes").AddComponent<SettingsAutoPilot>();
            pilot.phase = args[i + 1];
            int o = Array.IndexOf(args, "-magicwars-out");
            pilot.output = o >= 0 && o + 1 < args.Length ? args[o + 1] : Path.Combine(Application.dataPath, "..", "PruebaAjustes");
            DontDestroyOnLoad(pilot.gameObject);
        }

        void Update()
        {
            if (keyboard != null) InputSystem.QueueStateEvent(keyboard, new KeyboardState(held.ToArray()));
            if (pad != null && pad.added) InputSystem.QueueStateEvent(pad, padState);
        }

        IEnumerator Start()
        {
            ArenaSession.Legacy = true; // recorre el menú antiguo, como siempre
            Application.runInBackground = true;
            Application.logMessageReceived += OnLog;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard = InputSystem.AddDevice<Keyboard>("Teclado de la prueba de ajustes");
            pad = InputSystem.AddDevice<Gamepad>("Mando de la prueba de ajustes");
            PlayerWizardInput.ForcedKeyboard = keyboard;
            ArenaSession.MenuPadOnly = pad; // un mando real conectado no interfiere
            Directory.CreateDirectory(output);
            File.Delete(Path.Combine(output, "clic-pedido.txt"));
            GameSettings.EnsureLoaded();
            Info($"Fase «{phase}» · perfil {GameSettings.Profile} · pantalla {Screen.width}x{Screen.height}");
            Info($"Al abrir: guardado en disco={GameSettings.LoadedFromDisk}, volumen {GameSettings.Percent(GameSettings.Volume)}, temblor {GameSettings.Percent(GameSettings.Shake)}, dificultad {GameSettings.Name(GameSettings.Difficulty)}, AudioListener.volume {AudioListener.volume:0.00}");
            yield return Wait(1.2f);
            IEnumerator body = phase == "cambiar" ? Change() : phase == "comprobar" ? Verify() : Restored();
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
            Check("Sin errores en la consola", errors == 0, errors + " errores");
            report.AppendLine(failures == 0 ? "RESULT: PASS" : $"RESULT: FAIL ({failures})");
            File.WriteAllText(Path.Combine(output, "ajustes-" + phase + ".txt"), report.ToString());
            Debug.Log(failures == 0 ? "MAGIC_WARS_SETTINGS_PASSED" : "MAGIC_WARS_SETTINGS_FAILED");
            // Se sale como lo haría una persona: Esc hasta el menú y «8 · Salir».
            yield return QuitThroughMenu();
            yield return Wait(3);
            Application.Quit(2); // si el menú no cerró el juego
        }

        // ---------- Fases ----------

        IEnumerator Change()
        {
            GameSettings.DeleteSaved();
            GameSettings.Load();
            Check("Perfil de prueba vacío: valores originales", GameSettings.AreDefaults && !GameSettings.LoadedFromDisk);
            Check("Al iniciar se muestra el menú de modos", Session && Session.MenuOpen);
            yield return Tap(Key.Digit7);
            Check("Tecla 7: ajustes abiertos", Session.SettingsOpen);
            Shot("s1-ajustes-originales");
            for (int i = 0; i < 7; i++) yield return Tap(Key.LeftArrow);
            yield return Tap(Key.DownArrow);
            for (int i = 0; i < 10; i++) yield return Tap(Key.LeftArrow);
            yield return Tap(Key.DownArrow);
            yield return Tap(Key.RightArrow);
            yield return Tap(Key.RightArrow);
            Check("Teclado: volumen 30 %, temblor 0 %, Difícil", Near(GameSettings.Volume, .3f) && GameSettings.Shake == 0 && GameSettings.Difficulty == AIDifficulty.Dificil);
            yield return PadTap(GamepadButton.DpadUp);
            yield return PadTap(GamepadButton.DpadUp);
            yield return PadTap(GamepadButton.DpadLeft);
            Check("Mando: cruceta arriba dos veces y a la izquierda baja el volumen al 20 %", Session.SettingsSelection == 0 && Near(GameSettings.Volume, .2f) && Near(AudioListener.volume, .2f));
            yield return Wait(.3f);
            yield return MouseClick("volumen.mas", () => Near(GameSettings.Volume, .3f), "Ratón: clic en ► del volumen lo sube al 30 %");
            Shot("s2-ajustes-cambiados");
            Check("Valores aplicados antes de cerrar: volumen 30 %, temblor 0 %, Difícil",
                Near(GameSettings.Volume, .3f) && Near(AudioListener.volume, .3f) && GameSettings.Shake == 0 && GameSettings.Difficulty == AIDifficulty.Dificil);
            Info($"Escrituras en disco durante la fase: {GameSettings.Saves}");
        }

        IEnumerator Verify()
        {
            Check("Al reabrir: los ajustes vienen del disco", GameSettings.LoadedFromDisk);
            Check("Al reabrir: volumen 30 %, temblor 0 %, Difícil", Near(GameSettings.Volume, .3f) && GameSettings.Shake == 0 && GameSettings.Difficulty == AIDifficulty.Dificil,
                $"{GameSettings.Percent(GameSettings.Volume)}, {GameSettings.Percent(GameSettings.Shake)}, {GameSettings.Name(GameSettings.Difficulty)}");
            Check("Al reabrir: el volumen guardado se aplica al sonido", Near(AudioListener.volume, .3f), $"AudioListener.volume {AudioListener.volume:0.00}");
            yield return Tap(Key.Digit7);
            yield return Wait(.2f);
            Shot("s3-ajustes-al-reabrir");
            yield return Tap(Key.Escape);
            // Duelo contra la IA: juega en Difícil y la cámara no tiembla.
            yield return Tap(Key.Digit2);
            yield return Tap(Key.Digit1);
            yield return Wait(.5f);
            var rival = ArenaWorld.Rival;
            Check("El rival del duelo usa la dificultad guardada (Difícil)", rival && rival.Brain is DuelAI ai && ai.Tuning.Difficulty == AIDifficulty.Dificil);
            float moved = 0;
            ArenaCamera.Shake(1);
            for (float end = Time.realtimeSinceStartup + .4f; Time.realtimeSinceStartup < end;) { moved = Mathf.Max(moved, ArenaCamera.Instance.LastShakeOffset); yield return null; }
            Check("Con el temblor guardado a 0 % la cámara no se mueve", moved == 0, $"{moved:0.000} m");
            yield return Tap(Key.Escape);
            yield return Tap(Key.O);
            Check("Pausa → O: ajustes", Session.Paused && Session.SettingsOpen);
            yield return Wait(.3f);
            yield return MouseClick("ajustes.restaurar", () => GameSettings.AreDefaults, "Ratón: clic en «Restaurar valores originales»");
            Shot("s4-restaurado-en-pausa");
            Check("Restaurado: volumen 100 %, temblor 100 %, Normal, y se aplica", GameSettings.AreDefaults && Near(AudioListener.volume, 1));
        }

        IEnumerator Restored()
        {
            Check("Al reabrir otra vez: valores originales guardados en disco", GameSettings.LoadedFromDisk && GameSettings.AreDefaults);
            yield return Tap(Key.Digit7);
            yield return Wait(.2f);
            Shot("s5-ajustes-tercer-arranque");
            yield return Tap(Key.Escape);
            GameSettings.DeleteSaved();
            Check("El perfil de prueba se borra al terminar", !PlayerPrefs.HasKey(GameSettings.Profile + "Volumen"));
        }

        // ---------- Ayudas ----------

        IEnumerator QuitThroughMenu()
        {
            for (int i = 0; i < 4 && !Session.MenuOpen; i++)
            {
                if (Session.SettingsOpen) yield return Tap(Key.Escape);
                else if (Session.Paused) yield return Tap(Key.M);
                else yield return Tap(Key.Escape);
            }
            if (Session.SettingsOpen) yield return Tap(Key.Escape);
            yield return Tap(Key.Digit8);
        }

        /// <summary>Pide un clic real en un botón (lo envía un script externo a la ventana) y espera su efecto.</summary>
        IEnumerator MouseClick(string button, Func<bool> done, string name)
        {
            yield return null; // que la interfaz se dibuje y registre la posición del botón
            if (!ArenaHud.ScreenRects.TryGetValue(button, out var rect)) { Check(name, false, "botón no encontrado: " + button); yield break; }
            string request = Path.Combine(output, "clic-pedido.txt");
            File.WriteAllText(request, $"{Mathf.RoundToInt(rect.center.x)} {Mathf.RoundToInt(rect.center.y)} {button}");
            Info($"Clic pedido en «{button}» en ({rect.center.x:0}, {rect.center.y:0}) de la ventana");
            float end = Time.realtimeSinceStartup + 20;
            while (!SafeCheck(done) && Time.realtimeSinceStartup < end) yield return null;
            File.Delete(request);
            Check(name, SafeCheck(done), "clic enviado como mensaje de Windows a la ventana del juego");
        }

        static bool SafeCheck(Func<bool> condition) { try { return condition(); } catch { return false; } }
        static bool Near(float a, float b) => Mathf.Abs(a - b) < .001f;
        static object Wait(float seconds) => new WaitForSecondsRealtime(seconds);

        IEnumerator Tap(Key key)
        {
            held.Add(key);
            yield return Wait(.12f);
            held.Remove(key);
            yield return Wait(.15f);
        }

        IEnumerator PadTap(GamepadButton button)
        {
            padState = new GamepadState().WithButton(button);
            yield return Wait(.12f);
            padState = default;
            yield return Wait(.15f);
        }

        void Shot(string name) => ScreenCapture.CaptureScreenshot(Path.Combine(output, name + ".png"));

        void Check(string name, bool ok, string detail = null)
        {
            if (!ok) failures++;
            report.AppendLine((ok ? "PASS: " : "FAIL: ") + name + (string.IsNullOrEmpty(detail) ? "" : "  (" + detail + ")"));
        }

        void Info(string text) => report.AppendLine("  " + text);

        void OnLog(string message, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            errors++;
            report.AppendLine("  CONSOLA " + type + ": " + message);
        }

        void OnDestroy()
        {
            Application.logMessageReceived -= OnLog;
            PlayerWizardInput.ForcedKeyboard = null;
            ArenaSession.MenuPadOnly = null;
        }
    }
}
