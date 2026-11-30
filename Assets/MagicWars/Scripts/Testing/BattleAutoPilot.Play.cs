using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace MagicWars.Testing
{
    /// <summary>
    /// Rediseño «Torneo de magos» (<c>-magicwars-playtest</c>): menú de cuatro opciones sin los modos retirados ni sus atajos,
    /// Jugar → sala (Batalla por defecto, una persona contra un bot) → Elige tu mago → combate → resultado y detalles, Copa por equipos,
    /// Magos y hechizos sin «Probar», Ajustes, y lo mismo con mandos virtuales (dos y tres personas). Con <c>-magicwars-mouse</c>
    /// (lo añade Herramientas\probar-rediseno-exe.ps1, que envía clics reales a la ventana) recorre también el ratón.
    /// </summary>
    public sealed partial class BattleAutoPilot
    {
        Func<IEnumerator>[] PlaySteps() => new Func<IEnumerator>[] { PlayMenu, PlayKeyboard, PlayCup, PlayCodex, PlayPads, PlayMouse, PlayGuardian, PlayBigMaps, PlayArt };

        /// <summary>Estilo 04: el Zorro ígneo en la selección, en el combate y de cerca con la cámara del juego; después, los otros siete.</summary>
        IEnumerator PlayGuardian()
        {
            lines.Add("== 7. Estilo 04: el Zorro ígneo (guardián de Fuego) ==");
            ClearStates();
            BattleRoster.Reset();
            Session.OpenMenu();
            yield return Wait(.2f);
            Session.SelectMenu(ArenaSession.PlayIndex);
            int me = BattleRoster.KeyboardSlot;
            BattleRoster.SetElement(me, Element.Fire);
            BattleRoster.RecommendTrio(me);
            Session.OpenMagePick();
            yield return Wait(.6f); // el estudio renderiza los retratos
            Check(Session.MagePickOpen && Guardians.Has(Element.Fire), "Elige tu guardián con Fuego");
            if (HudDrawn) Check(ArenaHud.ScreenRects.ContainsKey("elegir.hueco.2") && ArenaHud.ScreenRects.ContainsKey("elegir.opcion.4") && ArenaHud.ScreenRects.ContainsKey("elegir.listo") && ArenaHud.ScreenRects.ContainsKey("elegir.clase." + Element.Shadow),
                "Tu trío (3), los cinco hechizos, una ficha, los ocho retratos y LISTO");
            yield return Shot("15-elige-tu-guardian-zorro");
            yield return KeyTap(Key.Enter);
            yield return Wait(.3f);
            var fox = ArenaWorld.Player;
            Check(fox && fox.Element == Element.Fire && fox.Body.Find("Cabeza") && fox.Body.Find("Cola articulada/Cola 3") && fox.Body.GetComponent<GuardianMotion>() && !fox.Body.Find("Sombrero"), "En la arena, el Zorro ígneo tiene cabeza, cola articulada y rig de animación");
            var match = Match;
            yield return Until(() => match.State == RoundState.Fight, 6);
            yield return Wait(.8f);
            yield return Shot("16-combate-zorro");
            // De cerca: la misma cámara del juego, acercada un momento al zorro.
            var cam = Camera.main;
            float size = cam.orthographicSize;
            var pos = cam.transform.position;
            Lock(ArenaWorld.Wizards.First(w => w && w != fox && w.Slot >= 0));
            var framing = cam.GetComponent<ArenaCamera>();
            if (framing) framing.enabled = false;
            cam.orthographicSize = 2.2f;
            cam.transform.position = fox.transform.position + Vector3.up * 1f - cam.transform.forward * 30;
            yield return Wait(.2f);
            yield return Shot("17-zorro-de-cerca");
            cam.orthographicSize = size;
            cam.transform.position = pos;
            if (framing) framing.enabled = true;
            Session.OpenMenu();
            yield return Wait(.2f);

            // Los otros siete: su pantalla de selección (con sus cinco iconos) y, en dos combates de seis, cada uno de cerca.
            lines.Add("== 8. Estilo 04: los ocho guardianes ==");
            bool big = Screen.width >= 1000; // las capturas de cada animal, solo a la resolución grande
            var all = ArenaSession.Selectable;
            Check(all.All(Guardians.Has), "Las ocho clases tienen guardián");
            for (int k = 1; k < all.Length; k++)
            {
                Session.SelectMenu(ArenaSession.PlayIndex);
                me = BattleRoster.KeyboardSlot;
                BattleRoster.SetElement(me, all[k]);
                BattleRoster.RecommendTrio(me);
                Session.OpenMagePick();
                yield return Wait(.5f);
                Check(Session.MagePickOpen && BattleRoster.Slots[me].Element == all[k], "Elige tu guardián: " + Guardians.Name(all[k]));
                if (big) yield return Shot("18-elige-" + (k + 1) + "-" + Tag(all[k]));
                Session.OpenMenu();
                yield return Wait(.1f);
            }
            yield return Lineup("19-combate-guardianes-a", new[] { Element.Fire, Element.Ice, Element.Water, Element.Wind, Element.Lightning, Element.Earth }, big, null);
            yield return Lineup("19-combate-guardianes-b", new[] { Element.Nature, Element.Shadow, Element.Fire, Element.Ice, Element.Water, Element.Wind }, big, new[] { Element.Nature, Element.Shadow });
        }

        /// <summary>Mapas grandes: la Aldea y el Mercado en la sala, sus puntos de inicio y caminos, la cámara que sigue y los indicadores de borde.</summary>
        IEnumerator PlayBigMaps()
        {
            lines.Add("== 9. Mapas grandes: Aldea de la Encrucijada y Barrio del Mercado ==");
            Check(ArenaMaps.All.Length == 4 && ArenaMaps.Get(ArenaMapId.Aldea).Big && ArenaMaps.Get(ArenaMapId.Mercado).Big && !ArenaMaps.Get(ArenaMapId.Patio).Big,
                "Cuatro arenas para elegir: Patio y Claustro (pequeñas), Aldea y Mercado (grandes)");
            foreach (var id in new[] { ArenaMapId.Aldea, ArenaMapId.Mercado })
            {
                var def = ArenaMaps.Get(id);
                Check(def.HalfX * def.HalfZ > ArenaMaps.ClassicHalfX * ArenaMaps.ClassicHalfZ * 1.9f && def.Spawns.Length == 6 && def.TeamSpawns[0].Length == 5 && def.TeamSpawns[1].Length == 5,
                    def.Name + ": " + (def.HalfX * 2).ToString("0.#") + " × " + (def.HalfZ * 2).ToString("0.#") + " m jugables (casi el doble), seis puntos de inicio y cinco por equipo");
            }
            yield return BigMapBattle(ArenaMapId.Aldea, 2, "aldea", new Vector3(12.5f, 0, -2.5f));
            yield return BigMapBattle(ArenaMapId.Mercado, 3, "mercado", new Vector3(-12, 0, -5));
        }

        IEnumerator BigMapBattle(ArenaMapId id, int keyPresses, string tag, Vector3 jump)
        {
            ClearStates();
            BattleRoster.Reset();
            Session.OpenMenu();
            yield return Wait(.2f);
            Session.SelectMenu(ArenaSession.PlayIndex);
            for (int i = 0; i < keyPresses; i++) yield return KeyTap(Key.M);
            Check(Session.BattleLobbyOpen && BattleRoster.Map == id, "Sala, M ×" + keyPresses + ": " + ArenaMaps.Name(id));
            BattleRoster.AddBot(Element.Water);
            BattleRoster.AddBot(Element.Earth);
            yield return Wait(.15f);
            if (Screen.width >= 1000 || id == ArenaMapId.Aldea) yield return Shot("21-sala-" + tag);
            Session.OpenMagePick();
            yield return Wait(.3f);
            yield return KeyTap(Key.Enter);
            yield return Wait(.3f);
            var match = Match;
            yield return Until(() => match && match.State == RoundState.Fight, 6);
            var me = ArenaWorld.Player;
            var all = ArenaWorld.Wizards.Where(w => w && w.Slot >= 0).ToList();
            var def = ArenaMaps.Def;
            Check(ArenaMaps.Current == id && def.Big && ArenaNav.W == Mathf.FloorToInt(def.HalfX / ArenaNav.Cell) * 2 + 1 && ArenaNav.H == Mathf.FloorToInt(def.HalfZ / ArenaNav.Cell) * 2 + 1,
                "Combate en " + def.Name + "; la rejilla de los bots cubre el mapa (" + ArenaNav.W + " × " + ArenaNav.H + " casillas)");
            var points = def.Spawns.Concat(def.TeamSpawns[0]).Concat(def.TeamSpawns[1]).ToList();
            Check(points.All(q => ArenaNav.Walkable(q) && !ArenaMaps.GroundBlocked(q, Wizard.BodyRadius)), "Los " + points.Count + " puntos de inicio están libres");
            Check(points.All(q => ArenaNav.FindPath(points[0], q).Count > 0 || (q - points[0]).magnitude < .1f), "Hay camino entre todos los puntos de inicio (no hay zonas cerradas)");
            Check(all.Count == BattleRoster.Count && all.Count >= 3 && all.All(w => ArenaNav.Walkable(w.transform.position)), all.Count + " guardianes en puntos libres");
            var cam = Camera.main;
            yield return Wait(.5f);
            var vp = cam.WorldToViewportPoint(me.transform.position);
            float hx = def.HalfX, hz = def.HalfZ;
            bool cornersHidden = new[] { new Vector3(-hx, 0, -hz), new Vector3(hx, 0, -hz), new Vector3(-hx, 0, hz), new Vector3(hx, 0, hz) }.Count(c =>
            {
                var v = cam.WorldToViewportPoint(c);
                return v.x < 0 || v.x > 1 || v.y < 0 || v.y > 1;
            }) >= 2;
            Check(vp.x > .03f && vp.x < .97f && vp.y > .15f && vp.y < .88f && cornersHidden,
                $"La cámara sigue a tu guardián (en pantalla en {vp.x:0.00}, {vp.y:0.00}; junto a un muro se queda en el borde del mapa) y no muestra el mapa entero");
            var off = all.Where(w => w != me).Where(w => { var v = cam.WorldToViewportPoint(w.transform.position); return v.x < 0 || v.x > 1 || v.y < .13f || v.y > .9f; }).ToList();
            if (HudDrawn) Check(off.All(w => ArenaHud.ScreenRects.ContainsKey("combate.fuera." + w.Slot)) && !ArenaHud.ScreenRects.ContainsKey("combate.fuera." + me.Slot),
                off.Count + " rivales fuera de la vista con su indicador en el borde (tú no)");
            yield return Shot("22-combate-" + tag);
            // Los bots buscan pelea: se acercan aunque empiecen lejos y detrás de casas.
            float Spread() { float m = float.MaxValue; foreach (var a in all) foreach (var b in all) if (a != b && !a.IsDead && !b.IsDead) m = Mathf.Min(m, (a.transform.position - b.transform.position).magnitude); return m; }
            float before = Spread();
            foreach (var w in all.Where(w => w != me)) if (w.Brain is DuelAI ai) ai.GoTo = null;
            yield return Wait(5f);
            float after = Spread();
            Check(after < before - 1.5f, $"Los bots se acercan a pelear: distancia mínima {before:0.0} m → {after:0.0} m en 5 s");
            // La cámara sigue a tu guardián si cambia de sitio.
            me.Motor.enabled = false;
            me.transform.position = jump;
            me.Motor.enabled = true;
            yield return Wait(1.6f);
            vp = cam.WorldToViewportPoint(me.transform.position);
            Check(vp.x > .03f && vp.x < .97f && vp.y > .15f && vp.y < .88f, $"Tu guardián se va a otra zona y la cámara lo acompaña ({vp.x:0.00}, {vp.y:0.00})");
            yield return Shot("23-camara-sigue-" + tag);
            Session.OpenMenu();
            yield return Wait(.2f);
        }

        static string Tag(Element e) => Guardians.Name(e).ToLowerInvariant().Replace(' ', '-').Replace('í', 'i').Replace('ó', 'o');

        /// <summary>Combate de seis guardianes: comprueba sus piezas, captura el combate y a cada uno (o a los indicados) de cerca con la cámara del juego.</summary>
        IEnumerator Lineup(string shot, Element[] elements, bool closeUps, Element[] focus)
        {
            ClearStates();
            BattleRoster.Reset();
            Session.OpenMenu();
            yield return Wait(.2f);
            Session.SelectMenu(ArenaSession.PlayIndex);
            int me = BattleRoster.KeyboardSlot;
            BattleRoster.SetElement(me, elements[0]);
            int n = 1;
            for (int i = 0; i < BattleRoster.Size && n < elements.Length; i++) if (BattleRoster.Slots[i].Kind == SlotKind.Bot) BattleRoster.SetElement(i, elements[n++]);
            while (n < elements.Length && BattleRoster.AddBot(elements[n]) >= 0) n++;
            Session.OpenMagePick();
            yield return Wait(.3f);
            yield return KeyTap(Key.Enter);
            yield return Wait(.3f);
            var match = Match;
            yield return Until(() => match && match.State == RoundState.Fight, 6);
            var wizards = ArenaWorld.Wizards.Where(w => w && w.Slot >= 0).ToList();
            foreach (var w in wizards) Lock(w);
            Check(wizards.Count == elements.Length && wizards.All(w => w.Body.Find("Cabeza") && w.Body.Find("Banda del jugador") && !w.Body.Find("Sombrero")
                && w.Body.GetComponentsInChildren<Transform>(true).Any(t => t.name == "Ascua del bastón")),
                "Combate de " + wizards.Count + ": cada guardián tiene cabeza, banda del jugador y chispa en la mano (sin sombrero de mago)");
            yield return Wait(.6f);
            yield return Shot(shot);
            if (!closeUps) yield break;
            var cam = Camera.main;
            float size = cam.orthographicSize;
            var pos = cam.transform.position;
            var framing = cam.GetComponent<ArenaCamera>();
            if (framing) framing.enabled = false;
            cam.orthographicSize = 2.2f;
            foreach (var w in wizards.Where(w => focus == null || focus.Contains(w.Element)))
            {
                cam.transform.position = w.transform.position + Vector3.up * 1f - cam.transform.forward * 30;
                yield return Wait(.15f);
                yield return Shot("20-cerca-" + Tag(w.Element));
            }
            cam.orthographicSize = size;
            cam.transform.position = pos;
            if (framing) framing.enabled = true;
            Session.OpenMenu();
            yield return Wait(.2f);
        }

        static bool MouseRun => Environment.GetCommandLineArgs().Contains("-magicwars-mouse");

        IEnumerator PlayMenu()
        {
            lines.Add("== 1. Menú principal: Jugar, Magos y hechizos, Ajustes y Salir ==");
            ClearStates();
            BattleRoster.Reset();
            Session.OpenMenu();
            yield return Wait(.3f);
            Check(!ArenaSession.Legacy && ArenaSession.MenuCount == (Application.isEditor ? 3 : 4), "El menú tiene " + ArenaSession.MenuCount + " opciones" + (Application.isEditor ? " (Salir solo en el ejecutable)" : ""));
            if (HudDrawn) Check(ArenaHud.ScreenRects.ContainsKey("menu.jugar") && ArenaHud.ScreenRects.ContainsKey("menu.magos") && ArenaHud.ScreenRects.ContainsKey("menu.ajustes") && ArenaHud.ScreenRects.ContainsKey("menu.mago")
                && !ArenaHud.ScreenRects.ContainsKey("menu.entrenamiento") && !ArenaHud.ScreenRects.ContainsKey("menu.duelo") && !ArenaHud.ScreenRects.ContainsKey("menu.academia"),
                "Se ven Jugar, Magos y hechizos, Ajustes y el mago; no hay entrenamiento, duelos ni Academia");
            yield return Shot("01-menu");
            // Los atajos 1 a 8 del menú antiguo ya no hacen nada.
            foreach (var k in new[] { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit5, Key.Digit6 }) yield return KeyTap(k);
            Check(Session.MenuOpen && !Session.ClassSelectOpen && !Session.LobbyOpen && !Session.BattleLobbyOpen && !Session.GrimoireOpen && !Session.AcademyOpen,
                "Las teclas 1, 2, 3, 5 y 6 ya no abren entrenamiento, duelos, Grimorio ni Academia");
            yield return KeyTap(Key.DownArrow);
            Check(Session.MenuSelection == 1, "↓: Magos y hechizos");
            yield return KeyTap(Key.UpArrow);
            Check(Session.MenuSelection == 0, "↑: Jugar");
        }

        IEnumerator PlayKeyboard()
        {
            lines.Add("== 2. Con teclado: Jugar → sala → Elige tu mago → combate → resultado ==");
            yield return KeyTap(Key.Enter);
            Check(Session.BattleLobbyOpen && BattleRoster.Humans == 1 && BattleRoster.KeyboardSlot >= 0 && BattleRoster.Bots == 1 && !BattleRoster.IsCup,
                "Enter en Jugar: la sala con tu teclado y un bot, en Batalla");
            yield return Wait(.2f);
            if (HudDrawn) Check(ArenaHud.ScreenRects.ContainsKey("sala.formato.batalla") && ArenaHud.ScreenRects.ContainsKey("sala.empezar") && ArenaHud.ScreenRects.ContainsKey("sala.arena"), "La sala muestra el formato, las tarjetas, la arena y Empezar");
            yield return Shot("02-sala");
            yield return KeyTap(Key.Enter);
            int me = BattleRoster.KeyboardSlot;
            Check(Session.MagePickOpen && !Session.BattleLobbyOpen, "Enter: Elige tu mago");
            var before = BattleRoster.Slots[me].Element;
            yield return KeyTap(Key.D);
            var chosen = BattleRoster.Slots[me].Element;
            Check(chosen != before, "→ / D: cambia de clase (" + ElementSettings.Name(chosen) + ")");
            yield return KeyTap(Key.DownArrow);
            int[] load = BattleRoster.Slots[me].Loadout;
            yield return KeyTap(Key.C);
            Check(BattleRoster.Slots[me].EditSlot == 1 && !BattleRoster.Slots[me].Loadout.SequenceEqual(load), "↓ y C: cambia el hechizo del botón 2");
            yield return Wait(.15f);
            if (HudDrawn) Check(ArenaHud.ScreenRects.ContainsKey("elegir.mago") && ArenaHud.ScreenRects.ContainsKey("elegir.hueco.2") && ArenaHud.ScreenRects.ContainsKey("elegir.descripcion") && ArenaHud.ScreenRects.ContainsKey("elegir.clase." + Element.Shadow),
                "Se ven el mago, sus tres hechizos, la descripción del resaltado y las ocho clases");
            var botsBefore = BattleRoster.Slots.Where(x => x.Kind == SlotKind.Bot).Select(x => string.Join(",", x.Loadout)).ToArray();
            yield return KeyTap(Key.R);
            Check(Session.MagePickOpen && !Session.PickReady[me] && BattleRoster.Slots[me].Trio != null && BattleRoster.Slots[me].Loadout.Distinct().Count() == 3,
                "R sortea tres hechizos distintos y espera confirmacion en la seleccion");
            Check(BattleRoster.Slots.Where(x => x.Kind == SlotKind.Bot).Select(x => string.Join(",", x.Loadout)).SequenceEqual(botsBefore),
                "El sorteo individual no cambia los hechizos de los bots");
            if (HudDrawn) Check(ArenaHud.ScreenRects.ContainsKey("elegir.aleatorios"), "Boton Aleatorios visible antes del combate");
            yield return Shot("03-elige-tu-mago");
            var trio = BattleRoster.Slots[me].Loadout;
            yield return KeyTap(Key.Enter);
            yield return Wait(.3f);
            var player = ArenaWorld.Player;
            Check(Session.IsBattle && !Session.MagePickOpen && player && player.Element == chosen && player.Kit.Loadout.SequenceEqual(trio), "Enter: empieza la batalla con el mago y los hechizos elegidos");
            var match = Match;
            yield return Until(() => match && match.State == RoundState.Fight, 6);
            yield return Wait(1.2f);
            if (HudDrawn) Check(ArenaHud.ScreenRects.ContainsKey("combate.objetivo") && ArenaHud.ScreenRects.ContainsKey("combate.vida." + me) && ArenaHud.ScreenRects.ContainsKey("combate.hechizo." + me + ".3"),
                "Combate: objetivo arriba, tu vida y tus tres hechizos con la esquiva");
            yield return Shot("04-combate-una-persona");
            var bot = ArenaWorld.Wizards.First(w => w && w != player && w.Slot >= 0);
            yield return Kill(bot);
            yield return Until(() => match.CanRematch, 6);
            yield return Wait(.6f);
            Check(match.Winner == player, "Ganas la ronda");
            if (HudDrawn) Check(ArenaHud.ScreenRects.ContainsKey("resultado.titulo") && ArenaHud.ScreenRects.ContainsKey("batalla.revancha") && ArenaHud.ScreenRects.ContainsKey("resultado.detalles") && !ArenaHud.ScreenRects.ContainsKey("duelo.cambiar"),
                "Resultado: ganador, marcador, Revancha, Sala y Ver detalles (sin Cambiar de lado ni Editar duelo)");
            yield return Shot("05-resultado");
            yield return KeyTap(Key.D);
            Check(Session.ResultDetails, "D: detalles");
            yield return Wait(.15f);
            if (HudDrawn) Check(ArenaHud.ScreenRects.ContainsKey("resultado.fila." + me), "Detalles: una fila por mago con aciertos y vida quitada");
            yield return Shot("06-detalles");
            yield return KeyTap(Key.D);
            Check(!Session.ResultDetails, "D otra vez: vuelve al resultado");
            int round = match.Round;
            yield return KeyTap(Key.Enter);
            Check(match.Round == round + 1, "Enter: revancha (ronda " + match.Round + ")");
            yield return Until(() => match.State == RoundState.Fight, 6);
            yield return Kill(ArenaWorld.Wizards.First(w => w && w != ArenaWorld.Player && w.Slot >= 0));
            yield return Until(() => match.CanRematch, 6);
            yield return Wait(.3f);
            yield return KeyTap(Key.Backspace);
            Check(Session.BattleLobbyOpen && BattleRoster.Count == 2 && BattleRoster.Slots[me].Element == chosen, "Retroceso: vuelve a la sala con los mismos participantes y tu mago");
        }

        IEnumerator PlayCup()
        {
            lines.Add("== 3. Copa por equipos con bots ==");
            yield return KeyTap(Key.F);
            yield return KeyTap(Key.B);
            yield return KeyTap(Key.B);
            yield return KeyTap(Key.T);
            Check(BattleRoster.IsCup && BattleRoster.Count == 4 && BattleRoster.TeamMode, "F: Copa · B dos veces: dos bots más · T: equipos");
            yield return Wait(.2f);
            yield return Shot("07-sala-copa-equipos");
            yield return KeyTap(Key.Enter);
            yield return KeyTap(Key.Enter);
            yield return Wait(.3f);
            var match = Match;
            Check(Session.IsBattle && match.Cup && match.TeamMode, "Enter, Enter: empieza la copa por equipos");
            yield return Until(() => match.State == RoundState.Fight, 6);
            yield return Wait(1.5f);
            yield return Shot("08-combate-copa-equipos");
            int myTeam = ArenaWorld.Player.Look.TeamIndex;
            yield return ForceTeamWin(myTeam);
            yield return Until(() => match.CanRematch || match.CanStartNewCup, 6);
            yield return Wait(.6f);
            Check(match.State == RoundState.Over && match.TeamWins[myTeam] == 1, "Tu equipo gana la ronda y suma 1");
            yield return Shot("09-resultado-copa");
            yield return KeyTap(Key.Escape);
            yield return KeyTap(Key.M);
            Check(Session.MenuOpen, "Esc y M: menú principal");
        }

        IEnumerator PlayCodex()
        {
            lines.Add("== 4. Magos y hechizos (sin «Probar») y Ajustes ==");
            Session.OpenMenu();
            yield return Wait(.15f);
            yield return KeyTap(Key.DownArrow);
            yield return KeyTap(Key.Enter);
            Check(Session.GrimoireOpen, "↓ y Enter: Magos y hechizos");
            var cls = Drill.GrimoireClass;
            yield return KeyTap(Key.RightArrow);
            yield return KeyTap(Key.DownArrow);
            Check(Drill.GrimoireClass != cls && Drill.GrimoireIndex == 1, "→: otra clase · ↓: su segundo hechizo");
            var mode = Session.Mode;
            yield return KeyTap(Key.Enter);
            Check(Session.GrimoireOpen && Drill.Mode == DrillMode.None && Session.Mode == mode, "Enter no lleva a ninguna práctica: la ficha solo se consulta");
            yield return Wait(.15f);
            if (HudDrawn) Check(ArenaHud.ScreenRects.ContainsKey("magos.ficha") && ArenaHud.ScreenRects.ContainsKey("magos.hechizo.4") && !ArenaHud.ScreenRects.ContainsKey("grimorio.probar"), "Se ven el mago, sus cinco hechizos y la ficha; no hay botón Probar");
            yield return Shot("10-magos-y-hechizos");
            yield return KeyTap(Key.Escape);
            Check(Session.MenuOpen, "Esc: menú");
            yield return KeyTap(Key.DownArrow);
            yield return KeyTap(Key.Enter);
            Check(Session.SettingsOpen, "Ajustes desde el menú");
            yield return KeyTap(Key.Escape);
            Check(!Session.SettingsOpen && Session.MenuOpen, "Esc: vuelve al menú");
        }

        IEnumerator PlayPads()
        {
            lines.Add("== 5. Con mandos virtuales: una, dos y tres personas ==");
            ClearStates();
            BattleRoster.Reset();
            Session.OpenMenu();
            yield return Wait(.2f);
            yield return PadTap(0, GamepadButton.DpadDown);
            for (int k = 0; k < 4 && Session.MenuSelection != ArenaSession.PlayIndex; k++) yield return PadTap(0, GamepadButton.DpadUp);
            yield return PadTap(0, GamepadButton.South);
            int p0 = BattleRoster.SlotOf(pads[0]);
            Check(Session.BattleLobbyOpen && p0 >= 0 && BattleRoster.Humans == 1 && BattleRoster.Bots == 1, "Cruceta y A en Jugar: la sala con ese mando y un bot");
            yield return PadTap(1, GamepadButton.South);
            int p1 = BattleRoster.SlotOf(pads[1]);
            Check(p1 >= 0 && BattleRoster.Humans == 2, "A en otro mando: se une");
            yield return PadTap(0, GamepadButton.Start);
            Check(Session.MagePickOpen, "Start: Elige tu mago");
            var e0 = BattleRoster.Slots[p0].Element;
            yield return PadTap(0, GamepadButton.DpadRight);
            yield return PadTap(1, GamepadButton.RightShoulder);
            Check(BattleRoster.Slots[p0].Element != e0, "Cruceta ►: el mando 1 cambia de clase; RB: el mando 2 cambia un hechizo");
            yield return Wait(.15f);
            if (HudDrawn) Check(ArenaHud.ScreenRects.ContainsKey("elegir.columna." + p0) && ArenaHud.ScreenRects.ContainsKey("elegir.columna." + p1), "Una columna por persona");
            yield return Shot("11-elige-tu-mago-dos-mandos");
            yield return PadTap(1, GamepadButton.South);
            Check(Session.MagePickOpen && Session.PickReady[p1], "A del mando 2: listo (espera al otro)");
            int[] otherTrio = (int[])BattleRoster.Slots[p0].Loadout.Clone();
            yield return PadTap(1, GamepadButton.West);
            Check(Session.MagePickOpen && !Session.PickReady[p1] && BattleRoster.Slots[p1].Loadout.Distinct().Count() == 3 && BattleRoster.Slots[p0].Loadout.SequenceEqual(otherTrio),
                "X sortea solo los hechizos del mando 2 y cancela su listo");
            var randomized = (int[])BattleRoster.Slots[p1].Loadout.Clone();
            yield return PadTap(1, GamepadButton.South);
            yield return PadTap(0, GamepadButton.South);
            yield return Wait(.3f);
            Check(InSlot(p1).Kit.Loadout.SequenceEqual(randomized), "El combate conserva exactamente el trio aleatorio mostrado");
            Check(Session.IsBattle && !Session.MagePickOpen && ((PlayerWizardInput)InSlot(p0).Brain).AssignedPad == pads[0] && ((PlayerWizardInput)InSlot(p1).Brain).AssignedPad == pads[1], "A del mando 1: empieza, cada mando con su mago");
            var match = Match;
            yield return Until(() => match.State == RoundState.Fight, 6);
            yield return Wait(1);
            if (HudDrawn) Check(ArenaHud.ScreenRects.ContainsKey("combate.vida." + p0) && ArenaHud.ScreenRects.ContainsKey("combate.vida." + p1), "Dos personas: un panel abajo para cada una");
            yield return Shot("12-combate-dos-personas");
            yield return Kill(InSlot(p1));
            yield return Kill(ArenaWorld.Wizards.First(w => w && w.Slot >= 0 && !BattleRoster.Slots[w.Slot].Human));
            yield return Until(() => match.CanRematch, 6);
            yield return Wait(.4f);
            yield return PadTap(0, GamepadButton.North);
            Check(Session.ResultDetails, "Y en el resultado: detalles");
            yield return PadTap(0, GamepadButton.North);
            yield return PadTap(0, GamepadButton.East);
            Check(Session.BattleLobbyOpen, "B: vuelve a la sala");
            yield return PadTap(2, GamepadButton.South);
            Check(BattleRoster.Humans == 3, "Un tercer mando se une");
            yield return PadTap(0, GamepadButton.Start);
            for (int i = 0; i < 3; i++) yield return PadTap(i, GamepadButton.South);
            yield return Wait(.3f);
            match = Match;
            Check(Session.IsBattle && ArenaWorld.Wizards.Count(w => w && w.Slot >= 0) == 4, "Tres personas y un bot en la arena");
            yield return Until(() => match.State == RoundState.Fight, 6);
            yield return Wait(1);
            yield return Shot("13-combate-tres-personas");
            yield return PadTap(0, GamepadButton.Start);
            Check(Session.Paused, "Start: pausa");
            yield return Wait(.1f);
            yield return Shot("14-pausa");
            yield return PadTap(0, GamepadButton.Select);
            Check(Session.MenuOpen, "Select en pausa: menú principal");
        }

        /// <summary>Clic real en un botón de la interfaz: lo pide a Herramientas\probar-rediseno-exe.ps1, que lo envía a la ventana.</summary>
        IEnumerator RealClick(string button, Func<bool> done, string message)
        {
            yield return null;
            yield return null;
            if (!ArenaHud.ScreenRects.TryGetValue(button, out var rect)) { Check(false, message + " (no se encontró el botón " + button + ")"); yield break; }
            string request = Path.Combine(Output, "clic-pedido.txt");
            File.WriteAllText(request, $"{Mathf.RoundToInt(rect.center.x)} {Mathf.RoundToInt(rect.center.y)} {button}");
            float end = Time.realtimeSinceStartup + 15;
            while (!done() && Time.realtimeSinceStartup < end) yield return null;
            File.Delete(request);
            Check(done(), message + " (clic real en " + button + ")");
            yield return Wait(.2f);
        }

        IEnumerator PlayMouse()
        {
            lines.Add("== 6. Con el ratón (clics reales enviados a la ventana) ==");
            if (!MouseRun || Application.isEditor)
            {
                Note("Sin clics reales en esta ejecución: el ratón se prueba en el ejecutable con Herramientas\\probar-rediseno-exe.ps1.");
                yield break;
            }
            ClearStates();
            BattleRoster.Reset();
            Session.OpenMenu();
            ArenaHud.AcceptMouse = true;
            yield return Wait(.3f);
            yield return RealClick("menu.jugar", () => Session.BattleLobbyOpen, "Clic en Jugar: la sala");
            yield return RealClick("sala.formato.copa", () => BattleRoster.IsCup, "Clic en COPA");
            yield return RealClick("sala.formato.batalla", () => !BattleRoster.IsCup, "Clic en BATALLA");
            int bots = BattleRoster.Bots;
            yield return RealClick("sala.anadir", () => BattleRoster.Bots == bots + 1, "Clic en «Añadir bot»");
            yield return RealClick("sala.empezar", () => Session.MagePickOpen, "Clic en EMPEZAR: Elige tu mago");
            int me = BattleRoster.KeyboardSlot;
            yield return RealClick("elegir.clase." + Element.Nature, () => BattleRoster.Slots[me].Element == Element.Nature, "Clic en el medallón de Naturaleza");
            yield return RealClick("elegir.hueco.2", () => BattleRoster.Slots[me].EditSlot == 2, "Clic en el botón 3");
            yield return RealClick("elegir.opcion.4", () => BattleRoster.Slots[me].Loadout[2] == 4, "Clic en el quinto hechizo: va al botón 3");
            yield return RealClick("elegir.listo", () => Session.IsBattle && !Session.MagePickOpen, "Clic en LUCHAR: empieza");
            var match = Match;
            yield return Until(() => match.State == RoundState.Fight, 6);
            foreach (var wz in ArenaWorld.Wizards.Where(w => w && w.Slot >= 0 && w != ArenaWorld.Player).ToList()) yield return Kill(wz);
            yield return Until(() => match.CanRematch, 6);
            yield return Wait(.5f);
            yield return RealClick("resultado.detalles", () => Session.ResultDetails, "Clic en «Ver detalles»");
            yield return RealClick("resultado.volver", () => !Session.ResultDetails, "Clic en «Volver al resultado»");
            yield return RealClick("batalla.sala", () => Session.BattleLobbyOpen, "Clic en Sala");
            Session.OpenMenu();
            yield return Wait(.3f);
            yield return RealClick("menu.magos", () => Session.GrimoireOpen, "Clic en Magos y hechizos");
            yield return RealClick("magos.clase." + Element.Shadow, () => Drill.GrimoireClass == Element.Shadow, "Clic en el medallón de Sombra");
            yield return RealClick("magos.hechizo.3", () => Drill.GrimoireIndex == 3, "Clic en su cuarto hechizo");
            yield return RealClick("magos.volver", () => Session.MenuOpen, "Clic en «Menú»");
            yield return RealClick("menu.ajustes", () => Session.SettingsOpen, "Clic en Ajustes");
            Session.CloseSettings();
            ArenaHud.AcceptMouse = false;
        }
    }
}
