using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace MagicWars.Testing
{
    /// <summary>
    /// Grimorio y Pruebas de la Academia con dispositivos virtuales: los 40 hechizos desde el Grimorio (Probar carga el correcto
    /// y volver mantiene la selección), el equipo de los jugadores intacto, una victoria y un fallo de cada desafío (con
    /// reintento, pausa y progreso guardado) y la sala de la batalla llena. Se lanza con <c>-magicwars-drilltest</c>.
    /// Con <c>-magicwars-drill-phase reabrir</c> solo comprueba que el progreso guardado sigue ahí al volver a abrir el juego.
    /// </summary>
    public sealed partial class BattleAutoPilot
    {
        static string DrillPhase => ArgValue("-magicwars-drill-phase") ?? "completa";
        static bool KeepProgress => Environment.GetCommandLineArgs().Contains("-magicwars-drill-keep");
        const string UserProgressKey = "MagicWars.AcademiaSuperadas";
        int userProgressBefore;
        string equipment;

        static string ArgValue(string name)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        Func<IEnumerator>[] DrillSteps() => DrillPhase == "reabrir"
            ? new Func<IEnumerator>[] { DrillProfile, AcademyReopened }
            : new Func<IEnumerator>[] { DrillProfile, DrillIcons, FullLobby, GrimoireAll, GrimoirePad, AcademyPad, AcademyRuns, AcademyComplete, EquipmentKept, DrillCleanup };

        static DrillDirector D => Drill.Director;

        IEnumerator NewDirector(DrillDirector old)
        {
            yield return Until(() => Drill.Director && Drill.Director != old && ArenaWorld.Player && Session && !Session.GrimoireOpen && !Session.AcademyOpen, 3);
            yield return Wait(.15f);
        }

        void AimAt(Vector3 world)
        {
            var cam = Camera.main;
            if (cam) mouseState = new MouseState { position = (Vector2)cam.WorldToScreenPoint(world) };
        }

        IEnumerator CastQ(Vector3 ground)
        {
            AimAt(ground);
            yield return null;
            yield return null;
            yield return KeyTap(Key.Q);
        }

        IEnumerator LeftClick(Vector3 world)
        {
            AimAt(world);
            yield return null;
            yield return null;
            mouseState = mouseState.WithButton(MouseButton.Left);
            yield return Wait(.1f);
            mouseState = new MouseState { position = mouseState.position };
            yield return Wait(.1f);
        }

        static Vector3 Chest(Component c) => c.transform.position + Vector3.up * ArenaWorld.ShotHeight;
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);

        static string TrioText(int[] t) => t == null ? "recomendado" : string.Join(",", t);

        static string EquipmentSnapshot() =>
            ArenaWorld.ChosenElements[0] + ":" + TrioText(ArenaWorld.ChosenTrios[0]) + " | " + ArenaWorld.ChosenElements[1] + ":" + TrioText(ArenaWorld.ChosenTrios[1]) + " | "
            + string.Join(" ; ", BattleRoster.Slots.Select((s, i) => BattleRoster.Label(i) + " " + s.Kind + " " + s.Element + " " + TrioText(s.Trio) + " eq" + s.Team))
            + " | equipos " + BattleRoster.TeamMode;

        // ---------- Preparación ----------

        IEnumerator DrillProfile()
        {
            lines.Add("== 0. Perfil de prueba (no toca tu progreso) ==");
            userProgressBefore = PlayerPrefs.GetInt(UserProgressKey, -1);
            if (ArgValue("-magicwars-prefs") == null) GameSettings.UseProfile("PruebaAcademia");
            Academy.Reload();
            Note("Perfil: " + GameSettings.Profile + " · progreso tuyo antes de la prueba: " + (userProgressBefore < 0 ? "sin guardar" : userProgressBefore.ToString()));
            Check(GameSettings.Profile != "MagicWars.", "Las pruebas guardan el progreso de la Academia en un perfil aparte (" + GameSettings.Profile + "AcademiaSuperadas)");
            if (DrillPhase != "reabrir")
            {
                Academy.DeleteSaved();
                Check(Academy.DoneCount == 0, "Perfil de prueba vacío: ninguna prueba superada");
            }
            yield break;
        }

        IEnumerator DrillIcons()
        {
            lines.Add("== 1. Menú e iconos propios ==");
            ClearStates();
            Session.OpenMenu();
            yield return Wait(.2f);
            Check(ArenaSession.MenuCount == (Application.isEditor ? 7 : 8), "El menú tiene Grimorio (5) y Pruebas de la Academia (6) antes de Ajustes (7)" + (Application.isEditor ? "" : " y Salir (8)"));
            if (HudDrawn) Check(ArenaHud.ScreenRects.ContainsKey("menu.grimorio") && ArenaHud.ScreenRects.ContainsKey("menu.academia"), "El menú dibuja las dos opciones nuevas");
            yield return Shot("00-menu");
            var textures = new List<Texture2D>();
            foreach (var e in ArenaSession.Selectable) textures.Add(GameIcons.Class(e));
            foreach (SpellId id in Enum.GetValues(typeof(SpellId))) textures.Add(GameIcons.Spell(id));
            foreach (GameIcons.Mark m in Enum.GetValues(typeof(GameIcons.Mark))) textures.Add(GameIcons.Result(m));
            var coverage = textures.Select(GameIcons.Coverage).ToList();
            Check(coverage.All(c => c > .04f && c < .75f), $"Los {textures.Count} iconos propios (8 clases, 40 hechizos, 4 avisos) tienen dibujo: cobertura entre {coverage.Min():0.00} y {coverage.Max():0.00}");
            var hashes = textures.Select(t => string.Join("", t.GetPixels32().Where((p, k) => k % 7 == 0).Select(p => p.a > 127 ? '1' : '0'))).ToList();
            Check(hashes.Distinct().Count() == hashes.Count, "Los " + textures.Count + " iconos son distintos entre sí");
        }

        /// <summary>Sala de la batalla llena: seis participantes con nombres de hechizos largos (y queda como equipo que hay que conservar).</summary>
        IEnumerator FullLobby()
        {
            lines.Add("== 2. Sala de la batalla llena (6 participantes, hechizos de nombre largo) ==");
            yield return OpenBattleLobbyWithKeyboard();
            yield return KeyTap(Key.Space);
            for (int i = 0; i < 5; i++) yield return KeyTap(Key.B);
            Check(BattleRoster.Count == 6 && BattleRoster.Humans == 1 && BattleRoster.Bots == 5, "Seis participantes: tú con teclado y cinco bots");
            var setup = new (Element e, int[] trio)[]
            {
                (Element.Ice, new[] { 3, 4, 2 }), (Element.Water, new[] { 3, 2, 1 }), (Element.Lightning, new[] { 1, 4, 2 }),
                (Element.Shadow, new[] { 2, 4, 1 }), (Element.Earth, new[] { 3, 1, 4 }), (Element.Nature, new[] { 2, 4, 3 }),
            };
            for (int i = 0; i < 6; i++) { BattleRoster.Slots[i].Element = setup[i].e; BattleRoster.Slots[i].Trio = setup[i].trio; }
            yield return KeyTap(Key.T);
            Check(BattleRoster.TeamMode, "T: por equipos");
            ArenaWorld.ChosenElements[0] = Element.Earth; ArenaWorld.ChosenTrios[0] = new[] { 4, 2, 0 };
            ArenaWorld.ChosenElements[1] = Element.Shadow; ArenaWorld.ChosenTrios[1] = new[] { 3, 1, 4 };
            equipment = EquipmentSnapshot();
            Note("Equipo guardado para comparar: " + equipment);
            yield return Wait(.2f);
            ArenaHud.ScreenRects.Clear();
            yield return Wait(.15f);
            if (HudDrawn)
            {
                var cards = Enumerable.Range(0, 6).Select(i => ArenaHud.ScreenRects.TryGetValue("batalla.lugar." + i, out var r) ? r : Rect.zero).ToList();
                bool inside = cards.All(r => r.width > 0 && r.xMin >= 0 && r.yMin >= 0 && r.xMax <= Screen.width + 1 && r.yMax <= Screen.height + 1);
                bool apart = cards.Select((r, i) => cards.Where((o, j) => j != i).All(o => !o.Overlaps(r))).All(x => x);
                Check(inside && apart, $"Los seis lugares caben en {Screen.width}x{Screen.height} sin taparse");
                if (Screen.width < 1000)
                    Check(ArenaHud.ScreenRects.ContainsKey("batalla.detalle.2") && ArenaHud.ScreenRects.ContainsKey("batalla.equipo.5") && ArenaHud.ScreenRects.ContainsKey("batalla.hechizo.5.2"),
                        "Sala compacta: cada fila muestra clase, equipo y trío en iconos; el trío con nombres completos va en el detalle");
                var detail = ArenaHud.ScreenRects.TryGetValue("batalla.detalle", out var d) ? d : Rect.zero;
                Check(Screen.width >= 1000 || detail.yMax <= Screen.height && detail.width > Screen.width * .9f, "El detalle del trío ocupa todo el ancho y cabe en la pantalla");
            }
            yield return Shot("01-sala-llena-6");
            yield return KeyTap(Key.DownArrow);
            yield return KeyTap(Key.DownArrow);
            Check(BattleRoster.Cursor >= 1 && BattleRoster.Slots[BattleRoster.Cursor].Kind == SlotKind.Bot, "↓: se elige un bot (su trío pasa al detalle)");
            yield return Shot("02-sala-llena-detalle-bot");
            Session.OpenMenu();
            yield return Wait(.2f);
            Check(EquipmentSnapshot() == equipment, "Salir de la sala no cambia nada");
        }

        // ---------- Grimorio ----------

        Vector3 GrimoireAim(SpellInfo info, DrillSituation situation)
        {
            var me = ArenaWorld.Player;
            Vector3 p = Flat(me.transform.position);
            var d = D;
            Vector3 rival = d.Rivals.Count > 0 && d.Rivals[0] ? Flat(d.Rivals[0].transform.position) : p + Vector3.forward * 5;
            Vector3 shooter = d.Shooter ? Flat(d.Shooter.transform.position) : rival;
            switch (situation)
            {
                case DrillSituation.Defense:
                    return info.Aim == SpellAim.Ground ? p + (shooter - p).normalized * 2.6f : shooter + Vector3.up * ArenaWorld.ShotHeight;
                case DrillSituation.Support:
                    var ally = Flat(d.Ally.transform.position);
                    return info.Id == SpellId.LifeFlower ? ally + new Vector3(.9f, 0, -.7f) : ally;
                case DrillSituation.Ground:
                    return info.Aim == SpellAim.Ground ? new Vector3(0, 0, -.5f) : p + Vector3.forward * 5 + Vector3.up * ArenaWorld.ShotHeight;
                case DrillSituation.Duel:
                    return p + new Vector3(1.8f, 0, 1.2f);
                default:
                    return info.Aim == SpellAim.Ground ? rival : rival + Vector3.up * ArenaWorld.ShotHeight;
            }
        }

        bool SituationReady(DrillSituation s, out string detail)
        {
            var d = D;
            detail = $"rivales {d.Rivals.Count}, centinela {(d.Shooter ? (d.Shooter.AimAt ? "→ aliado" : "→ tú") : "no")}, aliado {(d.Ally ? d.Ally.Health.ToString() : "no")}";
            switch (s)
            {
                case DrillSituation.Attack: return d.Rivals.Count == 3 && !d.Shooter && (d.Rivals[0].transform.position - d.Rivals[1].transform.position).magnitude < ElementSettings.Lightning.DistanciaSalto;
                case DrillSituation.Defense: return d.Shooter && !d.Shooter.AimAt && d.Shooter.Drill;
                case DrillSituation.Support: return d.Ally && d.Ally.Health < Wizard.MaxHealth && d.Shooter && d.Shooter.AimAt == d.Ally && d.Ally.Team == ArenaWorld.Player.Team;
                case DrillSituation.Ground: return d.Rivals.Count == 3 && d.Rivals.All(r => r.Brain is DrillBrain b && b.Patrols);
                case DrillSituation.Duel: return d.Rivals.Count == 1 && d.Rivals[0].Brain is DuelAI;
            }
            return false;
        }

        IEnumerator GrimoireAll()
        {
            lines.Add("== 3. Grimorio: los 40 hechizos con teclado y ratón ==");
            ClearStates();
            Session.OpenMenu();
            yield return Wait(.15f);
            yield return KeyTap(Key.Digit5);
            Check(Session.GrimoireOpen && Drill.GrimoireClass == Element.Fire && Drill.GrimoireIndex == 0, "Tecla 5: Grimorio abierto en Fuego, primer hechizo");
            yield return Shot("10-grimorio-fuego");
            int tried = 0;
            var situationsSeen = new HashSet<DrillSituation>();
            for (int ci = 0; ci < ArenaSession.Selectable.Length; ci++)
            {
                var e = ArenaSession.Selectable[ci];
                var five = SpellBook.ForElement(e);
                if (Drill.GrimoireClass != e)
                {
                    yield return KeyTap(Key.Digit1 + ci);
                    Check(Drill.GrimoireClass == e && Drill.GrimoireIndex == 0, "Tecla " + (ci + 1) + ": " + ElementSettings.Name(e) + " (primer hechizo resaltado)");
                }
                for (int j = 0; j < five.Length; j++)
                {
                    var id = five[j];
                    var info = SpellBook.Get(id);
                    if (Drill.GrimoireIndex != j) yield return KeyTap(Key.DownArrow);
                    if (Drill.GrimoireIndex != j) { Check(false, "↓ resalta " + info.Name); }
                    if (HudDrawn && j == 0) Check(ArenaHud.ScreenRects.ContainsKey("grimorio.ficha") && ArenaHud.ScreenRects.ContainsKey("grimorio.probar") && ArenaHud.ScreenRects.ContainsKey("grimorio.hechizo.4"), ElementSettings.Name(e) + ": ficha, cinco hechizos y «Probar» en pantalla");
                    if (id == SpellId.IceDisc || id == SpellId.CarnivorousFlower || id == SpellId.QuarryHammer) yield return Shot("11-ficha-" + id);
                    var old = D;
                    yield return KeyTap(Key.Enter);
                    yield return NewDirector(old);
                    var me = ArenaWorld.Player;
                    var situation = SpellGuide.Situation(id);
                    situationsSeen.Add(situation);
                    Check(D && D.Mode == DrillMode.Grimoire && me && me.Element == e && me.Kit.SlotSpell(0) == id && D.Situation == situation,
                        $"Probar {info.Name}: arena con el hechizo en el botón 1 · situación «{SpellGuide.SituationName(situation)}»");
                    Check(SituationReady(situation, out string sd), "  situación preparada: " + sd);
                    int casts = me.PrimaryCasts;
                    var aim = GrimoireAim(info, situation);
                    yield return LeftClick(aim);
                    yield return Until(() => me.PrimaryCasts > casts, 1.2f);
                    if (me.PrimaryCasts <= casts) { yield return Wait(.3f); yield return LeftClick(aim); yield return Until(() => me.PrimaryCasts > casts, 1.2f); }
                    Check(me.PrimaryCasts > casts, "  clic izquierdo lo lanza de verdad (" + info.AimLabel + ")");
                    if (id == SpellId.GlacialRidge || id == SpellId.IceFangs || id == SpellId.UmbralFissure || id == SpellId.SpectralExecutioner) { yield return Wait(.35f); yield return Shot("12-arena-" + id); }
                    if (j == 2)
                    {
                        old = D;
                        yield return KeyTap(Key.R);
                        yield return NewDirector(old);
                        Check(D != old && ArenaWorld.Player.Kit.SlotSpell(0) == id && ArenaWorld.Player.PrimaryCasts == 0, "  R: repite la situación desde el principio con el mismo hechizo");
                    }
                    yield return KeyTap(Key.Backspace);
                    Check(Session.GrimoireOpen && Drill.GrimoireClass == e && Drill.GrimoireIndex == j, "  Retroceso: vuelve a la ficha con " + info.Name + " resaltado");
                    tried++;
                }
            }
            Check(tried == 40 && situationsSeen.Count >= 3, "Los 40 hechizos se han probado desde el Grimorio (situaciones: " + string.Join(", ", situationsSeen.Select(SpellGuide.SituationName)) + ")");
            Check(ArenaWorld.ChosenElements[0] == Element.Earth && EquipmentSnapshot() == equipment, "El Grimorio no ha tocado el equipo elegido para el entrenamiento, los duelos y la batalla");
            yield return KeyTap(Key.Escape);
            Check(Session.MenuOpen, "Esc en el Grimorio: vuelve al menú");
        }

        IEnumerator GrimoirePad()
        {
            lines.Add("== 4. Grimorio con mando (cruceta, LB / RB, A, Y, B, Start) ==");
            ClearStates();
            Session.OpenMenu();
            yield return Wait(.15f);
            int steps = (ArenaSession.GrimoireMenuIndex - Session.MenuSelection + ArenaSession.MenuCount) % ArenaSession.MenuCount;
            for (int i = 0; i < steps; i++) yield return PadTap(0, GamepadButton.DpadDown);
            yield return PadTap(0, GamepadButton.South);
            Check(Session.GrimoireOpen, "Mando: cruceta hasta «Grimorio» y A");
            var start = Drill.GrimoireClass;
            yield return PadTap(0, GamepadButton.RightShoulder);
            yield return PadTap(0, GamepadButton.DpadRight);
            yield return PadTap(0, GamepadButton.LeftShoulder);
            Check(Drill.GrimoireClass != start, "RB, cruceta ► y LB cambian de clase (" + ElementSettings.Name(start) + " → " + ElementSettings.Name(Drill.GrimoireClass) + ")");
            yield return PadTap(0, GamepadButton.DpadDown);
            yield return PadTap(0, GamepadButton.DpadDown);
            var e = Drill.GrimoireClass;
            int index = Drill.GrimoireIndex;
            var id = SpellBook.ForElement(e)[index];
            var old = D;
            yield return PadTap(0, GamepadButton.South);
            yield return NewDirector(old);
            var me = ArenaWorld.Player;
            Check(me.Kit.SlotSpell(0) == id && me.Brain is PlayerWizardInput input && input.UsesGamepad, $"A: prueba {SpellBook.Get(id).Name} con el mando (botón 1 = RT)");
            yield return PadTap(0, GamepadButton.Start);
            Check(Session.Paused, "Start: pausa");
            yield return Shot("13-grimorio-pausa-mando");
            yield return PadTap(0, GamepadButton.Start);
            Check(!Session.Paused, "Start: sigue");
            old = D;
            yield return PadTap(0, GamepadButton.North);
            yield return NewDirector(old);
            Check(D != old && ArenaWorld.Player.Kit.SlotSpell(0) == id, "Y: repite la situación");
            yield return PadTap(0, GamepadButton.East);
            Check(Session.GrimoireOpen && Drill.GrimoireClass == e && Drill.GrimoireIndex == index, "B: vuelve a la ficha con el mismo hechizo resaltado");
            yield return PadTap(0, GamepadButton.East);
            Check(Session.MenuOpen, "B en el Grimorio: menú");
        }

        // ---------- Academia ----------

        IEnumerator AcademyPad()
        {
            lines.Add("== 5. Pruebas de la Academia con mando ==");
            ClearStates();
            Session.OpenMenu();
            yield return Wait(.15f);
            int steps = (ArenaSession.AcademyMenuIndex - Session.MenuSelection + ArenaSession.MenuCount) % ArenaSession.MenuCount;
            for (int i = 0; i < steps; i++) yield return PadTap(0, GamepadButton.DpadDown);
            yield return PadTap(0, GamepadButton.South);
            Check(Session.AcademyOpen && Academy.DoneCount == 0, "Mando: cruceta hasta «Pruebas de la Academia» y A · ninguna superada todavía");
            yield return Shot("20-academia-lista");
            for (int k = 0; k < Academy.Count && Drill.AcademyIndex != 2; k++) yield return PadTap(0, GamepadButton.DpadDown);
            var old = D;
            yield return PadTap(0, GamepadButton.South);
            yield return NewDirector(old);
            Check(D.Mode == DrillMode.Academy && D.Challenge == 2 && ArenaWorld.Player.Element == Element.Water && UsesPadNow(), "A: empieza la prueba de Agua con el mando");
            Check(ArenaWorld.Player.Kit.SlotSpell(1) == SpellId.PressureBubble, "Trío de la prueba: Burbuja de presión en el botón 2 (LT)");
            int attempt = Drill.Attempt;
            old = D;
            yield return PadTap(0, GamepadButton.North);
            yield return NewDirector(old);
            Check(Drill.Attempt == attempt + 1 && D.State == DrillDirector.Outcome.Running, "Y: reintento inmediato (intento " + Drill.Attempt + ")");
            yield return PadTap(0, GamepadButton.East);
            Check(Session.AcademyOpen && Drill.AcademyIndex == 2, "B: vuelve a la lista con la prueba de Agua resaltada");
            yield return PadTap(0, GamepadButton.East);
            Check(Session.MenuOpen, "B en la lista: menú");
        }

        static bool UsesPadNow() => ArenaWorld.Player && ArenaWorld.Player.Brain is PlayerWizardInput input && input.UsesGamepad;

        IEnumerator Outcome(float timeout) { yield return Until(() => D && D.Finished, timeout); }

        bool Failed(string keyword) => D && D.State == DrillDirector.Outcome.Failed && D.Message.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0;
        bool Won => D && D.State == DrillDirector.Outcome.Won;

        IEnumerator Retry()
        {
            int attempt = Drill.Attempt;
            var old = D;
            yield return KeyTap(Key.R);
            yield return NewDirector(old);
            Check(Drill.Attempt == attempt + 1 && D.State == DrillDirector.Outcome.Running && D.Challenge == old.Challenge, "  R: reintento inmediato (intento " + Drill.Attempt + ")");
        }

        IEnumerator AcademyRuns()
        {
            lines.Add("== 6. Las ocho pruebas: un fallo con su pista y una victoria ==");
            ClearStates();
            Session.OpenMenu();
            yield return Wait(.15f);
            yield return KeyTap(Key.Digit6);
            Check(Session.AcademyOpen, "Tecla 6: lista de pruebas");
            var old = D;
            yield return KeyTap(Key.Digit1);
            yield return NewDirector(old);
            for (int i = 0; i < Academy.Count; i++)
            {
                var c = Academy.All[i];
                lines.Add("-- " + (i + 1) + ". " + ElementSettings.Name(c.Element) + ": " + c.Title + " --");
                Check(D.Challenge == i && ArenaWorld.Player.Element == c.Element && ArenaWorld.Player.Kit.SlotSpell(1) == c.Key && Drill.Attempt == 1,
                    $"Prueba de {ElementSettings.Name(c.Element)}: trío con {SpellBook.Get(c.Key).Name} en el botón 2 · intento 1");
                if (HudDrawn) { yield return Wait(.1f); Check(ArenaHud.ScreenRects.ContainsKey("arena.prueba"), "  el objetivo está en pantalla"); }
                for (var s = AcademyFail(i); s.MoveNext();) yield return s.Current;
                if (HudDrawn) { yield return Wait(.1f); Check(ArenaHud.ScreenRects.ContainsKey("arena.resultado"), "  el resultado (aspa + «NO ESTA VEZ» + pista) está en pantalla"); }
                if (i == 5 || i == 0) yield return Shot("2" + (i + 1) + "-fallo-" + c.Element);
                Note("Pista: " + D.Message);
                yield return Retry();
                for (var s = AcademyWin(i); s.MoveNext();) yield return s.Current;
                Check(Won && Academy.Done(i), "  victoria detectada y guardada: «" + D.Message + "»");
                if (i == 1 || i == 6) yield return Shot("3" + (i + 1) + "-superada-" + c.Element);
                if (i < Academy.Count - 1)
                {
                    old = D;
                    yield return KeyTap(Key.Enter);
                    yield return NewDirector(old);
                    Check(D.Challenge == i + 1, "  Enter tras ganar: siguiente prueba");
                }
            }
            yield return KeyTap(Key.Backspace);
            Check(Session.AcademyOpen && Drill.AcademyIndex == Academy.Count - 1, "Retroceso: lista de pruebas con la última resaltada");
        }

        IEnumerator AcademyFail(int i)
        {
            var me = ArenaWorld.Player;
            var d = D;
            switch (Academy.All[i].Element)
            {
                case Element.Fire:
                    yield return Wait(.4f);
                    yield return CastQ(new Vector3(0, 0, -1.2f));
                    yield return Outcome(2.5f);
                    Check(Failed("sello estalla"), "  fallo: sello lejos de la ruta → pista sobre el aviso del sello");
                    break;
                case Element.Ice:
                    yield return KeyTap(Key.Escape);
                    Check(Session.Paused, "  Esc: pausa");
                    yield return Wait(1.2f);
                    Check(Time.timeScale == 0 && d.State == DrillDirector.Outcome.Running, "  en pausa el tiempo se detiene y la prueba sigue abierta");
                    yield return Shot("24-pausa-prueba");
                    yield return KeyTap(Key.Escape);
                    Check(!Session.Paused, "  Esc: sigue");
                    // Tiro directo: el disco choca con la caja y rebota lejos del muñeco.
                    Check(d.Crate, "  hay una caja que tapa el tiro directo");
                    AimAt(Chest(d.Rivals[0]));
                    yield return null;
                    yield return KeyTap(Key.Q);
                    yield return Outcome(3);
                    Check(Failed("no alcanzó al muñeco"), "  fallo: el disco directo no le alcanza (choca con la caja) → pista para apuntar a la pared");
                    break;
                case Element.Water:
                    // Al muñeco de la izquierda: estalla al tocarlo y el otro queda fuera.
                    AimAt(Flat(d.Rivals[0].transform.position));
                    yield return null;
                    yield return KeyTap(Key.Q);
                    yield return Outcome(3);
                    Check(Failed("solo alcanzó a uno"), "  fallo: la burbuja estalla en un muñeco y el otro queda fuera → pista para apuntar al punto medio");
                    break;
                case Element.Wind:
                    // Desde la posición de salida, demasiado lejos.
                    AimAt(Chest(d.Rivals[0]));
                    yield return null;
                    yield return KeyTap(Key.Q);
                    yield return Outcome(2);
                    Check(Failed("demasiado lejos"), "  fallo: el tajo desde lejos no alcanza → pista con su alcance");
                    yield return Shot("25-viento-demasiado-lejos");
                    break;
                case Element.Lightning:
                    Wizard a = d.Rivals[0], b = d.Rivals[1];
                    float Sep() => (Flat(a.transform.position) - Flat(b.transform.position)).magnitude;
                    yield return Until(() => Sep() > 6 && (Flat(a.transform.position) - Flat(me.transform.position)).magnitude < 7.2f, 8);
                    AimAt(Chest(a));
                    yield return null;
                    yield return KeyTap(Key.Q);
                    yield return Outcome(2);
                    Check(Failed("solo alcanzaste a uno"), $"  fallo: descarga con los muñecos a {Sep():0.0} m → pista: espera a que los anillos se toquen");
                    break;
                case Element.Earth:
                {
                    // Sin acercarse: el martillo no llega a la ruta.
                    var walker = d.Rivals[0];
                    yield return Until(() => Mathf.Abs(walker.transform.position.x) < .4f, 8);
                    AimAt(new Vector3(0, ArenaWorld.ShotHeight, DrillDirector.EarthRoute));
                    yield return null;
                    yield return KeyTap(Key.Q);
                    yield return Outcome(2);
                    Check(Failed("no llegó"), "  fallo: desde lejos el martillo no llega → pista para ponerse en el anillo");
                    break;
                }
                case Element.Nature:
                {
                    // La vaina en la ruta, sin dispararle: estalla sola al acabar la mecha.
                    yield return Wait(.4f);
                    yield return CastQ(new Vector3(0, 0, 1.5f));
                    Check(TimedEffect.Find<SeedPod>(), "  la vaina queda plantada en la ruta con su mecha");
                    yield return Outcome(ElementSettings.Nature.MechaVaina + 1.5f);
                    Check(Failed("estalló sola"), "  fallo: la mecha se acaba y la vaina estalla sola → pista para adelantarla con la Espina");
                    break;
                }
                case Element.Shadow:
                    for (var s = Mark(d, me); s.MoveNext();) yield return s.Current;
                    Check(d.Rivals[0].IsMarked, "  la marca alcanza al muñeco");
                    yield return Outcome(ElementSettings.Shadow.DuracionMarca + 1.5f);
                    Check(Failed("se apagó"), "  fallo: la marca expira sin el segundo golpe → pista con su duración");
                    break;
            }
        }

        IEnumerator Mark(DrillDirector d, Wizard me)
        {
            var target = d.Rivals[0];
            for (int t = 0; t < 3 && !target.IsMarked; t++)
            {
                yield return Until(() => me.SecondaryWait <= 0, 6);
                AimAt(Lead(me, target, ElementSettings.Shadow.VelocidadMarca));
                yield return null;
                yield return KeyTap(Key.Q);
                yield return Until(() => target.IsMarked, 1.2f);
            }
        }

        static Vector3 Lead(Wizard me, Wizard target, float speed)
        {
            float time = (Flat(target.transform.position) - Flat(me.transform.position)).magnitude / speed;
            return Chest(target) + Flat(target.Velocity) * time;
        }

        IEnumerator AcademyWin(int i)
        {
            var me = ArenaWorld.Player;
            var d = D;
            switch (Academy.All[i].Element)
            {
                case Element.Fire:
                    var walker = d.Rivals[0];
                    yield return Until(() => walker.Velocity.x > 1.5f && walker.transform.position.x > -3 && walker.transform.position.x < -.8f, 12);
                    float lead = walker.Velocity.x * (ElementSettings.Fire.AvisoSello + .05f);
                    yield return CastQ(new Vector3(walker.transform.position.x + lead, 0, 1.5f));
                    yield return Outcome(3);
                    break;
                case Element.Ice:
                {
                    // A la pared derecha, a medio camino: rebota con el mismo ángulo y alcanza al muñeco escondido.
                    int bank = IceDisc.BankHits;
                    AimAt(new Vector3(IceWall.ArenaHalfX, ArenaWorld.ShotHeight, (DrillDirector.IcePlayer.z + DrillDirector.IceTarget.z) * .5f));
                    yield return null;
                    yield return Until(() => me.SecondaryWait <= 0, 5);
                    yield return KeyTap(Key.Q);
                    yield return Outcome(3);
                    Check(IceDisc.BankHits > bank, "  el disco rebotó en la pared antes de alcanzarle");
                    break;
                }
                case Element.Water:
                    // Al punto medio entre los dos.
                    AimAt(new Vector3(0, 0, 3));
                    yield return null;
                    yield return KeyTap(Key.Q);
                    yield return Outcome(3);
                    break;
                case Element.Wind:
                    // Se acerca andando y lanza el tajo de frente.
                    keyState = new KeyboardState(Key.W);
                    yield return Until(() => me.transform.position.z > 1.7f, 3);
                    keyState = default;
                    yield return Wait(.2f);
                    AimAt(new Vector3(0, ArenaWorld.ShotHeight, 3.5f));
                    yield return null;
                    yield return KeyTap(Key.Q);
                    yield return Outcome(2);
                    break;
                case Element.Lightning:
                    Wizard a = d.Rivals[0], b = d.Rivals[1];
                    yield return Until(() => (Flat(a.transform.position) - Flat(b.transform.position)).magnitude < 3.6f, 12);
                    AimAt(Chest(a));
                    yield return null;
                    yield return Until(() => me.SecondaryWait <= 0, 4);
                    yield return KeyTap(Key.Q);
                    yield return Outcome(2);
                    break;
                case Element.Earth:
                {
                    // Al anillo marcado y, cuando el muñeco va a pasar por delante, el martillo.
                    float spot = DrillDirector.EarthRoute - (ElementSettings.Earth.InicioPunta + ElementSettings.Earth.AlcanceMartillo) * .5f;
                    keyState = new KeyboardState(Key.W);
                    yield return Until(() => me.transform.position.z > spot - .05f, 3);
                    keyState = default;
                    yield return Wait(.2f);
                    var pasante = d.Rivals[0];
                    float prep = ElementSettings.Earth.PreparacionMartillo;
                    yield return Until(() => Mathf.Abs(pasante.transform.position.x + pasante.Velocity.x * prep - me.transform.position.x) < .35f && Mathf.Abs(pasante.Velocity.x) > .5f, 10);
                    AimAt(new Vector3(me.transform.position.x, ArenaWorld.ShotHeight, DrillDirector.EarthRoute));
                    yield return null;
                    yield return KeyTap(Key.Q);
                    yield return Outcome(2);
                    break;
                }
                case Element.Nature:
                {
                    // Vaina en la ruta justo antes de que llegue el muñeco; la Espina cuando pasa al lado (sin taparla).
                    var pasante = d.Rivals[0];
                    yield return Until(() => pasante.Velocity.x > 1 && pasante.transform.position.x < -3.2f && pasante.transform.position.x > -4.2f, 14);
                    yield return CastQ(new Vector3(0, 0, 1.5f));
                    var pod = TimedEffect.Find<SeedPod>();
                    yield return Until(() => pasante.transform.position.x > -1.9f, 4);
                    if (pod) { yield return LeftClick(pod.transform.position + Vector3.up * .6f); }
                    yield return Outcome(3);
                    break;
                }
                case Element.Shadow:
                    for (var s = Mark(d, me); s.MoveNext();) yield return s.Current;
                    yield return Wait(.65f); // protección tras el golpe de la marca
                    for (int t = 0; t < 5 && !d.Finished; t++)
                    {
                        yield return LeftClick(Lead(me, d.Rivals[0], ElementSettings.Shadow.VelocidadDardo));
                        yield return Until(() => d.Finished, .7f);
                    }
                    break;
            }
        }

        IEnumerator AcademyComplete()
        {
            lines.Add("== 7. Progreso guardado ==");
            Check(Academy.DoneCount == Academy.Count, "Las ocho pruebas aparecen como superadas");
            Academy.Reload();
            Check(Academy.DoneCount == Academy.Count && PlayerPrefs.GetInt(GameSettings.Profile + "AcademiaSuperadas", 0) == 255, "Releído de PlayerPrefs (como al abrir el juego otro día): 8 de 8");
            yield return Wait(.2f);
            yield return Shot("40-academia-completa");
            yield return KeyTap(Key.Escape);
            Check(Session.MenuOpen, "Esc: menú");
            Check(PlayerPrefs.GetInt(UserProgressKey, -1) == userProgressBefore, "Tu progreso (perfil normal) no ha cambiado");
        }

        IEnumerator AcademyReopened()
        {
            lines.Add("== Al volver a abrir el ejecutable ==");
            Check(Academy.DoneCount == Academy.Count, "El progreso de la sesión anterior sigue guardado: " + Academy.DoneCount + " de " + Academy.Count);
            ClearStates();
            Session.OpenMenu();
            yield return Wait(.2f);
            yield return KeyTap(Key.Digit6);
            yield return Wait(.2f);
            Check(Session.AcademyOpen, "Tecla 6: lista de pruebas");
            yield return Shot("50-academia-al-reabrir");
            Academy.DeleteSaved();
            Check(!PlayerPrefs.HasKey(GameSettings.Profile + "AcademiaSuperadas"), "Se borra el progreso del perfil de prueba");
            Check(PlayerPrefs.GetInt(UserProgressKey, -1) == userProgressBefore, "Tu progreso (perfil normal) no ha cambiado");
            yield return KeyTap(Key.Escape);
        }

        // ---------- Equipo entre partidas ----------

        IEnumerator EquipmentKept()
        {
            lines.Add("== 8. El equipo de los jugadores se conserva entre partidas ==");
            Check(EquipmentSnapshot() == equipment, "Tras el Grimorio y las ocho pruebas, el equipo sigue igual");
            yield return OpenLobbyKeepingRoster();
            yield return KeyTap(Key.Enter);
            yield return Until(() => Session.IsBattle && ArenaWorld.Wizards.Count == 6, 3);
            Check(Session.IsBattle && ArenaWorld.Wizards.All(w => BattleRoster.Slots[w.Slot].Element == w.Element && w.Kit.Loadout.SequenceEqual(BattleRoster.Slots[w.Slot].Loadout)), "Primera partida: cada mago con su clase y su trío de la sala");
            Session.OpenMenu();
            yield return Wait(.15f);
            // Visita al Grimorio entre las dos partidas.
            yield return KeyTap(Key.Digit5);
            yield return KeyTap(Key.Digit8);
            yield return KeyTap(Key.DownArrow);
            var old = D;
            yield return KeyTap(Key.Enter);
            yield return NewDirector(old);
            Check(ArenaWorld.Player.Element == Element.Shadow, "Entre partidas: prueba un hechizo de Sombra en el Grimorio");
            yield return KeyTap(Key.Backspace);
            yield return KeyTap(Key.Escape);
            yield return OpenLobbyKeepingRoster();
            Check(EquipmentSnapshot() == equipment, "Al volver a la sala, todo sigue igual (lugares, clases, tríos y equipos)");
            yield return KeyTap(Key.Enter);
            yield return Until(() => Session.IsBattle && ArenaWorld.Wizards.Count == 6, 3);
            Check(!Drill.Active && ArenaWorld.Wizards.All(w => w.Kit.Loadout.SequenceEqual(BattleRoster.Slots[w.Slot].Loadout)), "Segunda partida: los mismos tríos; nada del Grimorio se cuela");
            Session.OpenMenu();
            yield return Wait(.15f);
            yield return KeyTap(Key.Digit1);
            Check(Session.ClassSelectOpen && Session.ClassSelection == Element.Earth && SpellBook.Normalize(Element.Earth, Session.ClassTrio).SequenceEqual(new[] { 4, 2, 0 }), "Entrenamiento: tu clase (Tierra) y tu trío elegido siguen ahí");
            yield return KeyTap(Key.Enter);
            yield return Wait(.3f);
            Check(!Drill.Active && ArenaWorld.Player.Element == Element.Earth && ArenaWorld.Player.Kit.Loadout.SequenceEqual(new[] { 4, 2, 0 }), "Entrenamiento normal con tu trío (sin el equipo temporal del Grimorio)");
        }

        IEnumerator OpenLobbyKeepingRoster()
        {
            ClearStates();
            Session.OpenMenu();
            yield return Wait(.15f);
            yield return KeyTap(Key.Digit4);
            Check(Session.BattleLobbyOpen && BattleRoster.Count == 6, "Tecla 4: la sala conserva a los seis participantes");
        }

        IEnumerator DrillCleanup()
        {
            ClearStates();
            Session.OpenMenu();
            yield return Wait(.2f);
            if (!KeepProgress)
            {
                Academy.DeleteSaved();
                Check(!PlayerPrefs.HasKey(GameSettings.Profile + "AcademiaSuperadas"), "Se borra el progreso del perfil de prueba");
            }
            else Note("Se conserva el progreso del perfil " + GameSettings.Profile + " para comprobarlo al volver a abrir el ejecutable");
            BattleRoster.Reset();
            ArenaWorld.ChosenElements[0] = ArenaWorld.ChosenElements[1] = Element.Fire;
            ArenaWorld.ChosenTrios[0] = ArenaWorld.ChosenTrios[1] = null;
        }
    }
}
