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
    /// Prueba de la Copa de la Academia y del modo por equipos (se lanza con <c>-magicwars-cuptest</c> o desde el menú del editor).
    /// 1) Tu primera copa: teclado y ratón con agua + dos bots aliados contra tres bots, meta 2, desde el menú hasta el campeón;
    ///    una ronda en la que caes primero, un empate que repite la ronda, una segunda copa y vuelta a la sala.
    /// 2) Copa con mandos: equipos mixtos, cambio manual de equipo, desconexión y reconexión durante la copa, copa individual.
    /// 3) Seis mandos del mismo elemento en 3 contra 3: lectura, hechizos que respetan a los aliados y terreno compartido.
    /// </summary>
    public sealed partial class BattleAutoPilot
    {
        /// <summary>Serie de pruebas que se ejecuta: batalla (etapa 5), copa (6), arenas (7) o hechizos (8).</summary>
        public enum TestSuite { Battle, Cup, Maps, Spells, Catalog, Drills, Attack, Duel, Play }
        public static TestSuite Suite = TestSuite.Battle;
        /// <summary>Serie de la copa en lugar de la de la batalla.</summary>
        public static bool CupSuite { get => Suite == TestSuite.Cup; set => Suite = value ? TestSuite.Cup : TestSuite.Battle; }
        List<ArenaMapId> firstCupMaps = new List<ArenaMapId>();

        /// <summary>Los gatillos del mando virtual son ejes: se pulsan a fondo y se sueltan.</summary>
        IEnumerator PadTrigger(int pad, bool right)
        {
            padStates[pad] = right ? new GamepadState { rightTrigger = 1 } : new GamepadState { leftTrigger = 1 };
            yield return new WaitForSecondsRealtime(.1f);
            padStates[pad] = default;
            yield return new WaitForSecondsRealtime(.1f);
        }

        /// <summary>Pasa a la ronda siguiente con Enter y, en la copa con arenas alternas, comprueba la arena: la otra tras una ronda decidida, la misma tras un empate.</summary>
        IEnumerator NextRoundChecked(DuelMatch match)
        {
            var before = ArenaMaps.Current;
            bool draw = match.Draw;
            var expected = match.NextMap;
            yield return KeyTap(Key.Enter);
            if (match.RotateMaps)
                Check(ArenaMaps.Current == expected && (draw ? expected == before : expected != before),
                    (draw ? "Tras el empate se repite la arena: " : "Ronda decidida: la siguiente es en ") + ArenaMaps.Name(expected));
        }

        /// <summary>Quién es cada mago (dispositivo, elemento y equipo) para comprobar que no cambia entre rondas.</summary>
        static string Identity(Wizard w)
        {
            var slot = BattleRoster.Slots[w.Slot];
            string device = slot.Kind == SlotKind.Pad ? "mando:" + (slot.Pad != null ? slot.Pad.deviceId.ToString() : "-") : slot.Kind.ToString();
            return $"{BattleRoster.Label(w.Slot)}|{device}|{w.Element}|equipo {w.Look.TeamIndex}|bando {w.Team}|{(w.Brain is DuelAI ? "bot" : "persona")}";
        }

        static List<string> Identities() => ArenaWorld.Wizards.Where(w => w).OrderBy(w => w.Slot).Select(Identity).ToList();

        static bool ArenaClean() =>
            MagicProjectile.Active.Count == 0 && EmberSeal.Active.Count == 0 && IceWall.Active.Count == 0 && WaterPuddle.Active.Count == 0 &&
            UnityEngine.Object.FindObjectsByType<IceWall>().Length == 0 && UnityEngine.Object.FindObjectsByType<WaterPuddle>().Length == 0 &&
            UnityEngine.Object.FindObjectsByType<EmberSeal>().Length == 0;

        /// <summary>Tras pasar a la ronda siguiente: arena limpia, todos vivos en su punto de inicio y con la misma identidad.</summary>
        void CheckNewRound(DuelMatch match, List<string> identities, string label)
        {
            var wizards = ArenaWorld.Wizards.Where(w => w).ToList();
            Check(match.State == RoundState.Countdown && ArenaClean() && wizards.All(w => !w.IsDead && w.Health == Wizard.MaxHealth && (Ground(w.transform.position) - Ground(w.HomePosition)).magnitude < .05f)
                  && Identities().SequenceEqual(identities),
                label + ": arena limpia (sin proyectiles, sellos, muros ni charcos), todos en su sitio y con el mismo dispositivo, elemento y equipo");
        }

        /// <summary>Deja ganar a un equipo eliminando a todos los demás (para no depender de lo que tarden los bots).</summary>
        IEnumerator ForceTeamWin(int team)
        {
            foreach (var w in ArenaWorld.Wizards.Where(w => w && w.Look.TeamIndex != team).ToList()) yield return Kill(w);
            yield return Wait(DuelMatch.DrawWindow + .1f);
        }

        /// <summary>Los dos últimos equipos caen a la vez: se deja uno por equipo y una explosión los alcanza a los dos.</summary>
        IEnumerator ForceDraw(DuelMatch match)
        {
            var a = ArenaWorld.Wizards.Where(w => w && !w.IsDead && w.Look.TeamIndex == 0).ToList();
            var b = ArenaWorld.Wizards.Where(w => w && !w.IsDead && w.Look.TeamIndex == 1).ToList();
            foreach (var w in a.Skip(1).Concat(b.Skip(1))) yield return Kill(w);
            Check(match.State == RoundState.Fight, "Queda un mago de cada equipo y la ronda sigue");
            var lastA = a[0];
            var lastB = b[0];
            // En el mismo fotograma (cuando ninguno esquiva ni está protegido tras un golpe), los dos últimos caen.
            for (int tries = 0; tries < 300 && !(lastA.IsDead && lastB.IsDead); tries++)
            {
                if (!lastA.IsDodging && !lastB.IsDodging && lastA.HurtTimer <= 0 && lastB.HurtTimer <= 0)
                {
                    lastA.TakeDamage(10000, Vector3.zero, Teams.Neutral);
                    lastB.TakeDamage(10000, Vector3.zero, Teams.Neutral);
                }
                if (!(lastA.IsDead && lastB.IsDead)) yield return null;
            }
            yield return Wait(DuelMatch.DrawWindow + .1f);
        }

        /// <summary>Espera el final de la ronda con el tiempo acelerado (x4) mientras luchan los bots.</summary>
        IEnumerator WatchRound(DuelMatch match, float realSeconds, string screenshot = null)
        {
            Time.timeScale = 4;
            float start = Time.realtimeSinceStartup, gameStart = Time.time;
            bool shot = false;
            while (match.State == RoundState.Fight && Time.realtimeSinceStartup - start < realSeconds)
            {
                if (!shot && screenshot != null && Time.realtimeSinceStartup - start > 4) { shot = true; Time.timeScale = 1; yield return Wait(.15f); Screenshot(screenshot); yield return Wait(.15f); Time.timeScale = 4; }
                yield return null;
            }
            Time.timeScale = 1;
            Note($"Ronda {match.Round}: {Time.time - gameStart:0} s de juego ({Time.realtimeSinceStartup - start:0} s reales a x4); {(match.State == RoundState.Over ? match.Draw ? "empate" : "gana " + (match.TeamMode ? BattleRoster.TeamTag(match.WinnerTeam) : BattleRoster.Label(match.Winner.Slot)) : "sin terminar")}");
        }

        void NoteScore(DuelMatch match) =>
            Note($"Marcador: {BattleRoster.TeamTag(0)} {match.TeamWins[0]} · {BattleRoster.TeamTag(1)} {match.TeamWins[1]} · empates {match.Draws} · ronda {match.Round}{(match.Replay ? " (repite)" : "")}");

        /// <summary>
        /// La copa que jugarás mañana: teclado y ratón con agua, dos bots aliados contra tres bots, meta 2.
        /// Del menú al campeón, con una ronda en la que caes primero, un empate, otra copa con el mismo grupo y vuelta a la sala.
        /// </summary>
        IEnumerator FirstCup()
        {
            lines.Add("== 1. Tu primera copa: teclado y ratón (agua) + 2 bots contra 3 bots, meta 2 ==");
            yield return OpenBattleLobbyWithKeyboard();
            Check(!BattleRoster.IsCup && !BattleRoster.TeamMode && BattleRoster.CupGoal == 3, "La sala empieza en partida rápida e individual; la meta de la copa vale 3 al principio");
            yield return KeyTap(Key.Space);
            yield return KeyTap(Key.D);
            yield return KeyTap(Key.D);
            for (int i = 0; i < 5; i++) yield return KeyTap(Key.B);
            Check(BattleRoster.Slots[0].Kind == SlotKind.Keyboard && BattleRoster.Slots[0].Element == Element.Water && BattleRoster.Bots == 5, "Espacio, D D y B ×5: J1 con agua y cinco bots");
            yield return KeyTap(Key.F);
            Check(BattleRoster.IsCup && BattleRoster.CupGoal == 3, "F: Copa de la Academia, meta inicial 3");
            yield return KeyTap(Key.V);
            Check(BattleRoster.CupGoal == 5, "V: meta 5");
            yield return KeyTap(Key.V);
            Check(BattleRoster.CupGoal == 2, "V otra vez: meta 2");
            yield return KeyTap(Key.T);
            yield return KeyTap(Key.K);
            Check(BattleRoster.RotateMaps, "K: arenas alternas");
            var teamA = Enumerable.Range(0, 6).Where(i => BattleRoster.Slots[i].Team == 0).ToList();
            Check(BattleRoster.TeamMode && BattleRoster.TeamSize(0) == 3 && BattleRoster.TeamSize(1) == 3 && BattleRoster.Slots[0].Team == 0 && teamA.Count(i => BattleRoster.Slots[i].Kind == SlotKind.Bot) == 2,
                "T: equipos repartidos de forma equilibrada: tú y dos bots (" + string.Join(", ", teamA.Select(BattleRoster.Label)) + ") contra tres bots");
            // Cambiar a un participante de equipo y volver a repartir.
            BattleRoster.Select(1);
            int before = BattleRoster.Slots[1].Team;
            yield return KeyTap(Key.G);
            Check(BattleRoster.Slots[1].Team != before && BattleRoster.TeamSize(before) == 2, "G cambia de equipo al participante elegido (J2): queda un 4 contra 2");
            yield return KeyTap(Key.R);
            Check(BattleRoster.TeamSize(0) == 3 && BattleRoster.TeamSize(1) == 3 && Enumerable.Range(0, 6).Where(i => BattleRoster.Slots[i].Team == 0).SequenceEqual(teamA), "R reparte de nuevo: vuelve el 3 contra 3");
            if (HudDrawn)
                Check(ArenaHud.ScreenRects.ContainsKey("batalla.aliados.0") && ArenaHud.ScreenRects.ContainsKey("batalla.equipo.0"), "La sala muestra el equipo de cada lugar y la lista de aliados de cada equipo");
            yield return Wait(.2f);
            yield return Shot("01-sala-copa-3c3");
            yield return KeyTap(Key.Enter);
            yield return Wait(.3f);
            var match = Match;
            var player = ArenaWorld.Player;
            var wizards = ArenaWorld.Wizards.Where(w => w).ToList();
            Check(match && match.Cup && match.Goal == 2 && match.TeamMode && wizards.Count == 6 && match.Round == 1, "Enter: empieza la copa (meta 2, por equipos, ronda 1)");
            Check(player.Slot == 0 && player.Element == Element.Water && !((PlayerWizardInput)player.Brain).UsesGamepad && player.Look.TeamIndex == 0, "J1 es tu mago de agua con teclado y ratón, en el equipo " + BattleRoster.TeamTag(0));
            var allies = wizards.Where(w => w.Look.TeamIndex == player.Look.TeamIndex).ToList();
            Check(allies.Count == 3 && allies.Select(w => w.Team).Distinct().Count() == 1 && wizards.Select(w => w.Team).Distinct().Count() == 2 && allies.Count(w => w.Brain is DuelAI) == 2,
                "Tú y dos bots compartís bando; los otros tres bots forman el otro");
            Check(wizards.All(w => (w.Look.TeamIndex == 0) == (w.transform.position.z < 0)), "Cada equipo empieza en su lado de la arena (▲ al sur, ■ al norte)");
            var ids = Identities();
            Note("Participantes: " + string.Join(" · ", ids));
            ArenaHud.ScreenRects.Clear();
            yield return Wait(.3f);
            Check(HeadsVisible(out string heads), "Seis indicadores visibles con su emblema de equipo: " + heads);
            if (HudDrawn) Check(ArenaHud.ScreenRects.ContainsKey("copa.marcador"), "El marcador de la copa está en pantalla durante la ronda");
            yield return Shot("02-cuenta-atras-copa");
            yield return Until(() => match.State == RoundState.Fight, 4);

            // Ronda 1: caes primero y tus compañeros siguen peleando.
            yield return Wait(1.5f);
            yield return Kill(player);
            yield return Wait(.3f);
            var aliveAllies = allies.Where(w => w != player && !w.IsDead).ToList();
            Check(player.IsDead && match.State == RoundState.Fight && aliveAllies.Count > 0, $"Ronda 1: caes primero y la ronda sigue con {aliveAllies.Count} aliados en pie");
            yield return Wait(.2f);
            yield return Shot("03-caes-primero-aliados-siguen");
            yield return WatchRound(match, 90, "04-aliados-siguen-luchando");
            if (match.State == RoundState.Fight)
            {
                Note("La ronda 1 no terminó sola en 90 s reales: se cierra eliminando al equipo con menos vida");
                int weaker = wizards.Where(w => !w.IsDead && w.Look.TeamIndex == 0).Sum(w => w.Health) < wizards.Where(w => !w.IsDead && w.Look.TeamIndex == 1).Sum(w => w.Health) ? 0 : 1;
                yield return ForceTeamWin(1 - weaker);
            }
            Check(match.State == RoundState.Over, "La ronda 1 termina cuando un equipo se queda sin magos en pie");
            var ais = wizards.Where(w => w.Brain is DuelAI).Select(w => (DuelAI)w.Brain).ToList();
            Check(ais.All(ai => !ai.Opponent || ai.Opponent.Team != ((Component)ai).GetComponent<Wizard>().Team), "Ningún bot apunta a un aliado");
            NoteScore(match);
            int r1Team = match.WinnerTeam;
            Check(match.Draw ? match.TeamWins.Sum() == 0 : match.TeamWins[r1Team] == 1 && match.TeamWins[1 - r1Team] == 0 && !match.CupOver,
                match.Draw ? "Ronda 1 en empate: nadie suma" : "Ronda 1: el equipo " + BattleRoster.TeamTag(r1Team) + " suma 1 (le falta 1 para la copa)");
            yield return Wait(1f);
            yield return Shot("05-fin-ronda-1");
            int round = match.Round;
            yield return NextRoundChecked(match);
            Check(match.Round == (match.Replay ? round : round + 1), "Enter: siguiente ronda");
            CheckNewRound(match, ids, "Ronda " + match.Round);
            yield return Until(() => match.State == RoundState.Fight, 4);

            // Empate: los dos últimos equipos caen a la vez; la ronda se repite sin puntos.
            int[] scoreBefore = (int[])match.TeamWins.Clone();
            int drawRound = match.Round;
            yield return ForceDraw(match);
            Check(match.State == RoundState.Over && match.Draw && match.TeamWins.SequenceEqual(scoreBefore) && !match.CupOver, "Los dos últimos equipos caen a la vez: empate y nadie suma puntos");
            yield return Wait(1f);
            yield return Shot("06-empate-se-repite");
            yield return NextRoundChecked(match);
            Check(match.Round == drawRound && match.Replay, "Tras el empate se repite la ronda " + drawRound + " (mismo número, marcada como repetición)");
            CheckNewRound(match, ids, "Repetición");
            NoteScore(match);
            yield return Until(() => match.State == RoundState.Fight, 4);

            // Rondas hasta el campeón (dejando luchar a los bots; tú también juegas desde tu punto de inicio).
            int guard = 0;
            while (!match.CupOver && guard++ < 6)
            {
                yield return WatchRound(match, 70);
                if (match.State == RoundState.Fight)
                {
                    Note("La ronda no terminó sola en 70 s reales: se cierra eliminando al equipo con menos vida");
                    int weaker = wizards.Where(w => !w.IsDead && w.Look.TeamIndex == 0).Sum(w => w.Health) < wizards.Where(w => !w.IsDead && w.Look.TeamIndex == 1).Sum(w => w.Health) ? 0 : 1;
                    yield return ForceTeamWin(1 - weaker);
                }
                NoteScore(match);
                if (match.CupOver) break;
                yield return Wait(1f);
                yield return NextRoundChecked(match);
                CheckNewRound(match, ids, "Ronda " + match.Round + (match.Replay ? " (repite)" : ""));
                yield return Until(() => match.State == RoundState.Fight, 4);
            }
            firstCupMaps = match.MapHistory.ToList();
            Check(match.CupOver && match.WinnerTeam >= 0 && match.TeamWins[match.WinnerTeam] == 2 && match.TeamWins[1 - match.WinnerTeam] < 2 && !match.CanRematch,
                "Un equipo llega a 2 victorias: campeón de la copa (" + BattleRoster.TeamTag(match.WinnerTeam) + ")");
            yield return Wait(1.1f);
            if (HudDrawn) Check(ArenaHud.ScreenRects.ContainsKey("copa.campeon"), "Aparece la pantalla del campeón");
            yield return Shot("07-campeon");
            Check(match.CanStartNewCup, "Se puede elegir otra copa o volver a la sala");

            // Otra copa con el mismo grupo: marcador a cero.
            yield return KeyTap(Key.Enter);
            Check(match.CupNumber == 2 && match.Round == 1 && match.TeamWins.All(v => v == 0) && match.Draws == 0 && !match.CupOver, "Enter: otra copa con el mismo grupo, marcador a cero y ronda 1");
            CheckNewRound(match, ids, "Segunda copa");
            yield return Until(() => match.State == RoundState.Fight, 4);
            yield return ForceTeamWin(0);
            Check(match.TeamWins[0] == 1 && match.TeamWins[1] == 0 && !match.CupOver, "Segunda copa, ronda 1: tu equipo suma 1");
            yield return Wait(1f);
            yield return Shot("08-segunda-copa-ronda-1");
            yield return KeyTap(Key.Backspace);
            Check(Session.BattleLobbyOpen && BattleRoster.IsCup && BattleRoster.CupGoal == 2 && BattleRoster.TeamMode && BattleRoster.Count == 6 && BattleRoster.Slots[0].Element == Element.Water,
                "Retroceso: vuelta a la sala con el mismo grupo, equipos y copa a 2");
            Note("Arenas de la primera copa: " + string.Join(" → ", firstCupMaps.Select(m => ArenaMaps.Get(m).Short)));
        }

        /// <summary>
        /// Copa por equipos con personas de mando y bots mezclados; cambio manual de equipo; desconexión y reconexión en plena ronda;
        /// y copa individual hasta el campeón con «Otra copa».
        /// </summary>
        IEnumerator CupWithPads()
        {
            lines.Add("== 2. Copa con mandos: teclado + 2 mandos + 3 bots ==");
            yield return OpenBattleLobbyWithKeyboard();
            yield return KeyTap(Key.Space);
            yield return PadTap(0, GamepadButton.South);
            yield return PadTap(1, GamepadButton.South);
            yield return PadTap(0, GamepadButton.West);
            yield return PadTap(0, GamepadButton.West);
            yield return PadTap(1, GamepadButton.West);
            Check(BattleRoster.Humans == 3 && BattleRoster.Bots == 3, "Teclado, dos mandos y tres bots (X en el mando)");
            yield return PadTap(1, GamepadButton.Select);
            Check(BattleRoster.IsCup && BattleRoster.CupGoal == 3, "Select en el mando: copa (meta 3)");
            yield return PadTrigger(1, true);
            Check(BattleRoster.TeamMode && BattleRoster.TeamSize(0) == 3 && BattleRoster.TeamSize(1) == 3, "RT en el mando: equipos, 3 contra 3");
            var humansPerTeam = new[] { 0, 1 }.Select(t => Enumerable.Range(0, 6).Count(i => BattleRoster.Slots[i].Human && BattleRoster.Slots[i].Team == t)).ToArray();
            Check(humansPerTeam[0] >= 1 && humansPerTeam[1] >= 1, $"El reparto equilibrado reparte también a las personas ({humansPerTeam[0]} y {humansPerTeam[1]})");
            // Todas las personas al mismo equipo con LT (cada uno se cambia a sí mismo) y bots al otro.
            // Sin participante elegido, LT cambia de equipo a quien lo pulsa.
            for (int i = 0; i < BattleRoster.Size; i++)
                if (BattleRoster.Slots[i].Human && BattleRoster.Slots[i].Team != BattleRoster.Slots[0].Team)
                {
                    int p = BattleRoster.Slots[i].Pad == pads[0] ? 0 : 1;
                    BattleRoster.Select(-1);
                    yield return PadTrigger(p, false);
                }
            Check(Enumerable.Range(0, 6).Where(i => BattleRoster.Slots[i].Human).All(i => BattleRoster.Slots[i].Team == BattleRoster.Slots[0].Team), "LT: cada persona se pasa a sí misma al equipo de J1 (personas juntas)");
            yield return PadTap(0, GamepadButton.RightStick);
            Check(BattleRoster.TeamSize(0) == 3 && BattleRoster.TeamSize(1) == 3, "R3 en el mando: vuelve a repartir equilibrado");
            yield return PadTap(1, GamepadButton.LeftStick);
            Check(BattleRoster.CupGoal == 5, "L3 en el mando: meta 5");
            yield return PadTap(1, GamepadButton.LeftStick);
            yield return PadTap(1, GamepadButton.LeftStick);
            Check(BattleRoster.CupGoal == 3, "L3 dos veces más: meta 3");
            yield return Shot("09-sala-copa-mandos");
            yield return PadTap(0, GamepadButton.Start);
            yield return Wait(.3f);
            var match = Match;
            Check(match && match.Cup && match.TeamMode && match.Goal == 3, "Start: copa por equipos a 3");
            var ids = Identities();
            Note("Participantes: " + string.Join(" · ", ids));
            yield return Until(() => match.State == RoundState.Fight, 4);

            // Desconexión y reconexión del mando 1 en plena ronda de la copa.
            int lostSlot = BattleRoster.SlotOf(pads[0]);
            var lostWizard = InSlot(lostSlot);
            InputSystem.RemoveDevice(pads[0]);
            yield return Wait(.2f);
            Check(Session.InputLost && Session.Paused && BattleRoster.MissingSlot == lostSlot, "Copa: el mando de " + BattleRoster.Label(lostSlot) + " se desconecta y la ronda se detiene");
            yield return Shot("10-copa-desconexion");
            InputSystem.AddDevice(pads[0]);
            yield return Wait(.2f);
            yield return PadTap(0, GamepadButton.Start);
            Check(!Session.Paused && BattleRoster.Slots[lostSlot].Pad == pads[0], "Al reconectarlo vuelve a su lugar y Start reanuda");
            Vector3 before = lostWizard.transform.position;
            padStates[0] = new GamepadState { leftStick = lostWizard.transform.position.x > 0 ? Vector2.left : Vector2.right };
            yield return Wait(.3f);
            padStates[0] = default;
            Check(lostWizard.IsDead || (lostWizard.transform.position - before).magnitude > .4f, "El mando reconectado vuelve a mover al mismo mago");
            yield return ForceTeamWin(BattleRoster.Slots[0].Team);
            Check(match.State == RoundState.Over && match.WinnerTeam == BattleRoster.Slots[0].Team, "Ronda 1 para el equipo de J1");
            yield return Wait(1f);
            yield return PadTap(1, GamepadButton.South);
            CheckNewRound(match, ids, "Ronda 2 tras la desconexión");
            Check(BattleRoster.Slots[lostSlot].Pad == pads[0] && ((PlayerWizardInput)lostWizard.Brain).AssignedPad == pads[0], "El mando reconectado sigue asignado al mismo mago en la ronda siguiente");

            // Copa individual con los mismos participantes hasta el campeón y otra copa.
            yield return Until(() => match.State == RoundState.Fight, 4);
            yield return ForceTeamWin(BattleRoster.Slots[0].Team);
            yield return Wait(1f);
            yield return PadTap(1, GamepadButton.East);
            Check(Session.BattleLobbyOpen, "B en un mando: vuelve a la sala al terminar la ronda");
            yield return KeyTap(Key.T);
            yield return KeyTap(Key.V);
            yield return KeyTap(Key.V);
            Check(!BattleRoster.TeamMode && BattleRoster.IsCup && BattleRoster.CupGoal == 2, "T: individual; V V: meta 2");
            yield return KeyTap(Key.Enter);
            yield return Wait(.3f);
            match = Match;
            Check(match.Cup && !match.TeamMode && ArenaWorld.Wizards.Select(w => w.Team).Distinct().Count() == 6, "Copa individual: seis bandos");
            ids = Identities();
            for (int r = 0; r < 2; r++)
            {
                yield return Until(() => match.State == RoundState.Fight, 4);
                var keep = InSlot(0);
                foreach (var w in ArenaWorld.Wizards.Where(w => w && w != keep).ToList()) yield return Kill(w);
                yield return Wait(DuelMatch.DrawWindow + .1f);
                Check(match.SlotWins[0] == r + 1, $"Ronda {r + 1}: gana J1 ({r + 1} de 2)");
                yield return Wait(1f);
                if (r == 0) { yield return Shot("11-copa-individual-ronda"); yield return KeyTap(Key.Enter); CheckNewRound(match, ids, "Copa individual, ronda 2"); }
            }
            Check(match.CupOver && match.Winner == InSlot(0), "J1 campeón de la copa individual");
            yield return Shot("12-campeon-individual");
            yield return PadTap(1, GamepadButton.South);
            Check(match.CupNumber == 2 && match.SlotWins.All(v => v == 0), "A en un mando: otra copa con el marcador a cero");
        }

        /// <summary>
        /// Seis mandos, todos del mismo elemento, en dos equipos de tres: lectura en pantalla, hechizos que respetan a los aliados
        /// (también el empuje), terreno compartido y un empate.
        /// </summary>
        IEnumerator SixPadsTeams()
        {
            lines.Add("== 3. Seis mandos de agua, 3 contra 3 ==");
            yield return OpenBattleLobbyWithKeyboard();
            for (int i = 0; i < 6; i++) yield return PadTap(i, GamepadButton.South);
            for (int k = 0; k < 2; k++)
            {
                for (int i = 0; i < 6; i++) padStates[i] = new GamepadState().WithButton(GamepadButton.DpadRight);
                yield return Wait(.1f);
                ClearStates();
                yield return Wait(.1f);
            }
            yield return PadTap(3, GamepadButton.Select);
            yield return PadTrigger(3, true);
            Check(BattleRoster.Slots.All(s => s.Kind == SlotKind.Pad && s.Element == Element.Water) && BattleRoster.TeamSize(0) == 3 && BattleRoster.TeamSize(1) == 3 && BattleRoster.IsCup,
                "Seis mandos de agua, copa por equipos 3 contra 3");
            // Ningún equipo vacío: no se puede empezar.
            int moved = 0;
            for (int i = 0; i < 6; i++) if (BattleRoster.Slots[i].Team == 1) { BattleRoster.SetTeam(i, 0); moved++; }
            Check(!BattleRoster.CanStart && BattleRoster.StartProblem.Contains("equipo"), "Con un equipo vacío no se puede empezar");
            BattleRoster.Balance();
            yield return Shot("13-sala-seis-agua-equipos");
            yield return PadTap(0, GamepadButton.Start);
            yield return Wait(.3f);
            var match = Match;
            var all = Enumerable.Range(0, 6).Select(InSlot).ToList();
            var teamOf = all.ToDictionary(w => w, w => w.Look.TeamIndex);
            Check(all.All(w => w.Element == Element.Water) && all.Select(w => w.Look.Marker).Distinct().Count() == 6 && all.All(w => w.transform.Find("Emblema de equipo " + BattleRoster.TeamTag(w.Look.TeamIndex)) != null),
                "Mismo elemento: seis colores personales y un emblema de equipo con forma (triángulo o cuadrado) bajo cada mago");
            ArenaHud.ScreenRects.Clear();
            yield return Wait(.3f);
            Check(HeadsVisible(out string heads), "Indicadores visibles: " + heads);
            yield return Until(() => match.State == RoundState.Fight, 4);
            var a = all.Where(w => teamOf[w] == 0).ToList();
            var b = all.Where(w => teamOf[w] == 1).ToList();

            // Hechizos directos: no afectan a los aliados (daño, ralentización, empuje, sello); sí a los rivales.
            var target = a[1];
            int hp = target.Health, pushes = target.PushesReceived;
            Vector3 at = target.transform.position;
            // Los disparos salen desde dentro de la arena (hacia el centro del mago) para que lleguen de verdad hasta él.
            Vector3 inward = Ground(-at).normalized;
            Vector3 from = at + inward * 2.5f + Vector3.up * ArenaWorld.ShotHeight;
            Vector3 side = new Vector3(-inward.z, 0, inward.x);
            MagicProjectile.Launch(ProjectileKind.Fireball, from, -inward, a[0].Team, null, 0, a[0].Look);
            yield return Wait(.4f);
            MagicProjectile.Launch(ProjectileKind.IceShard, at + side * 2.5f + Vector3.up * ArenaWorld.ShotHeight, -side, a[2].Team, null, 0, WizardLook.IcePlayer);
            yield return Wait(.4f);
            MagicProjectile.Launch(ProjectileKind.WaterPulse, from, -inward, a[0].Team, null, 0, a[0].Look);
            yield return Wait(.5f);
            EmberSeal.Detonate(target.transform.position, a[2].Team);
            yield return Wait(.2f);
            Check(target.Health == hp && target.PushesReceived == pushes && !target.IsSlowed && (Ground(target.transform.position) - Ground(at)).magnitude < .05f,
                "Bola de fuego, esquirla, pulso de agua y sello de aliados lo atraviesan o lo rodean sin dañar, ralentizar ni empujar");
            MagicProjectile.Launch(ProjectileKind.WaterPulse, from, -inward, b[0].Team, null, 0, b[0].Look);
            yield return Wait(.5f);
            Check(target.PushesReceived == pushes + 1 && target.Health < hp, $"El pulso de un rival sí daña y empuja ({hp - target.Health} de daño)");
            hp = target.Health;
            yield return Wait(.6f);
            MagicProjectile.Launch(ProjectileKind.IceShard, target.transform.position + inward * 2.5f + Vector3.up * ArenaWorld.ShotHeight, -inward, b[1].Team, null, 0, WizardLook.IceRival);
            yield return Wait(.4f);
            Check(target.IsSlowed && target.Health < hp, "La esquirla de un rival sí ralentiza");
            // Terreno compartido: el charco de un aliado, congelado por un rival, hace resbalar a cualquiera.
            var puddle = WaterPuddle.Cast(new Vector3(0, 0, 1.5f), a[0]);
            MagicProjectile.Launch(ProjectileKind.IceShard, new Vector3(-3, ArenaWorld.ShotHeight, 1.5f), Vector3.right, b[1].Team, null, 0, WizardLook.IceRival);
            yield return Until(() => puddle && puddle.Frozen, 1);
            a[2].Teleport(new Vector3(-.3f, 0, 1.5f));
            b[2].Teleport(new Vector3(.3f, 0, 1.2f));
            yield return Wait(.2f);
            Check(puddle.Frozen && a[2].OnIce && b[2].OnIce, "Terreno compartido: el charco de un aliado, congelado por un rival, hace resbalar a magos de los dos equipos");
            var wall = IceWall.Cast(new Vector3(2, 0, -3), Quaternion.LookRotation(Vector3.right), a[0]);
            yield return Until(() => wall && wall.State == IceWall.Phase.Standing, 2);
            int wallHp = wall.Health;
            MagicProjectile.Launch(ProjectileKind.Fireball, new Vector3(-1, ArenaWorld.ShotHeight, -3), Vector3.right, a[1].Team, null, 0, a[1].Look);
            yield return Wait(.4f);
            Check(wall && wall.State == IceWall.Phase.Standing && wall.Health < wallHp, "El muro de hielo frena también los disparos del equipo de quien lo levantó (cobertura para todos)");
            yield return Wait(.3f);
            yield return Shot("14-seis-agua-3c3-combate");
            // Fin de ronda por empate (los dos últimos equipos a la vez) y captura del resultado.
            yield return ForceDraw(match);
            Check(match.Draw && match.TeamWins.All(v => v == 0), "Empate entre los dos equipos: la ronda se repite sin puntos");
            yield return Wait(1f);
            yield return Shot("15-seis-agua-empate");
            yield return PadTap(2, GamepadButton.South);
            yield return Until(() => match.State == RoundState.Fight, 4);
            yield return ForceTeamWin(1);
            yield return Wait(1f);
            Check(match.TeamWins[1] == 1, "El equipo " + BattleRoster.TeamTag(1) + " gana la repetición");
            yield return Shot("16-seis-agua-fin-de-ronda");
        }
    }
}
