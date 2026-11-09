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
    /// Pruebas de la etapa 7 (se lanzan con <c>-magicwars-maptest</c> o desde el menú del editor):
    /// elección de arena y vista previa en la sala; puntos de inicio con 2 y 6 participantes en las dos arenas;
    /// bots que rodean la fuente por los dos lados y buscan otro camino si un muro de hielo cierra uno;
    /// copa con arenas alternas (empate que repite la arena, limpieza al cambiar de mapa) y una ronda observada en el Claustro.
    /// </summary>
    public sealed partial class BattleAutoPilot
    {
        Func<IEnumerator>[] MapSteps() => new Func<IEnumerator>[] { MapLobby, SpawnsAndExits, BotsAroundFountain, ClassAngles, RotatingCup, ObservedClaustroRound };

        /// <summary>
        /// Situaciones preparadas en el Claustro: una línea de fuego que el rival rompe moviéndose tras el pilar de la ruta,
        /// y un empujón de agua desde un ángulo que saca a un rival de su cobertura.
        /// </summary>
        IEnumerator ClassAngles()
        {
            lines.Add("== 3b. Ángulos del Claustro (situaciones preparadas) ==");
            yield return StartPreparedBattle(ArenaMapId.Claustro, 1, false);
            var match = Match;
            yield return Until(() => match.State == RoundState.Fight, 4);
            var shooter = InSlot(0);
            var target = InSlot(1);
            ((DuelAI)target.Brain).GoTo = target.transform.position;
            // Fuego: en la ruta lateral este, el pilar corta la línea de tiro si el rival se coloca detrás.
            shooter.Teleport(new Vector3(9.5f, 0, -4.5f));
            target.Teleport(new Vector3(9.5f, 0, 4.5f));
            ((DuelAI)target.Brain).GoTo = target.transform.position;
            yield return Wait(.2f);
            bool open = DuelAI.HasLineOfSight(shooter, shooter.transform.position, target.transform.position);
            target.Teleport(new Vector3(8.4f, 0, 4.5f));
            ((DuelAI)target.Brain).GoTo = target.transform.position;
            shooter.Teleport(new Vector3(8.4f, 0, -4.5f));
            yield return Wait(.2f);
            bool cut = !DuelAI.HasLineOfSight(shooter, shooter.transform.position, target.transform.position);
            Check(open && cut, "Fuego: línea de tiro abierta a lo largo de la ruta lateral; el pilar la corta si el rival se pone detrás");
            // Agua: el rival se cubre al este del pilar de la ruta (lo protege de quien está al oeste); un pulso desde el sur lo saca.
            var hidden = new Vector3(9.5f, 0, 0);
            target.Teleport(hidden);
            ((DuelAI)target.Brain).GoTo = hidden;
            yield return Wait(.2f);
            Vector3 watcher = new Vector3(6.6f, 0, 0);
            bool covered = !DuelAI.HasLineOfSight(shooter, watcher, target.transform.position);
            ((DuelAI)target.Brain).GoTo = null;
            target.MovementLocked = true;
            int pushes = target.PushesReceived;
            MagicProjectile.Launch(ProjectileKind.WaterPulse, new Vector3(9.5f, ArenaWorld.ShotHeight, -3.5f), Vector3.forward, shooter.Team, null, 0, WizardLook.WaterPlayer);
            yield return Wait(.8f);
            bool exposed = DuelAI.HasLineOfSight(shooter, watcher, target.transform.position);
            Check(covered && target.PushesReceived == pushes + 1 && exposed,
                $"Agua: un pulso desde un ángulo saca de la cobertura al rival escondido tras el pilar (pasa a z {target.transform.position.z:0.0} y queda a la vista)");
            yield return Shot("04b-claustro-empujon-desde-angulo");
        }

        /// <summary>Prepara una sala sin pasar por las teclas (para las comprobaciones de geometría).</summary>
        IEnumerator StartPreparedBattle(ArenaMapId map, int bots, bool teams, Element[] elements = null)
        {
            ClearStates();
            BattleRoster.Reset();
            Session.OpenMenu();
            yield return Wait(.1f);
            Session.OpenBattleLobby();
            BattleRoster.JoinKeyboard();
            for (int i = 0; i < bots; i++) BattleRoster.AddBot(elements != null && i + 1 < elements.Length ? elements[i + 1] : (Element?)null);
            if (elements != null) BattleRoster.SetElement(0, elements[0]);
            BattleRoster.SetMap(map);
            if (teams) BattleRoster.SetTeamMode(true);
            Session.StartBattle();
            yield return Wait(.3f);
        }

        IEnumerator MapLobby()
        {
            lines.Add("== 1. Sala: elegir arena, vista previa y arenas alternas ==");
            yield return OpenBattleLobbyWithKeyboard();
            Check(BattleRoster.Map == ArenaMapId.Patio && !BattleRoster.RotateMaps, "La sala empieza en el Patio de las Brasas, sin alternar arenas");
            yield return KeyTap(Key.Space);
            yield return KeyTap(Key.M);
            Check(BattleRoster.Map == ArenaMapId.Claustro, "M: Claustro de las Fuentes");
            if (HudDrawn)
            {
                yield return Wait(.1f);
                Check(ArenaHud.ScreenRects.ContainsKey("batalla.vista.Claustro") && ArenaHud.ScreenRects.ContainsKey("batalla.mapa.Patio"), "La sala muestra los dos mapas y la vista previa del elegido");
            }
            yield return Shot("01-sala-claustro");
            yield return KeyTap(Key.F);
            yield return KeyTap(Key.K);
            Check(BattleRoster.IsCup && BattleRoster.RotateMaps, "F y K: copa con arenas alternas");
            yield return PadTap(0, GamepadButton.South);
            padStates[0] = new GamepadState { rightStick = Vector2.up };
            yield return Wait(.1f);
            padStates[0] = default;
            yield return Wait(.1f);
            Check(BattleRoster.Map == ArenaMapId.Patio, "Con el mando: stick derecho ▲ cambia de arena (vuelve al Patio)");
            padStates[0] = new GamepadState { rightStick = Vector2.down };
            yield return Wait(.1f);
            padStates[0] = default;
            yield return Wait(.1f);
            Check(!BattleRoster.RotateMaps, "Stick derecho ▼: quita «Alternar arenas»");
            yield return Shot("02-sala-patio-copa");
        }

        /// <summary>Todos empiezan separados, en suelo válido y con salida, con 2 y con 6 participantes, en las dos arenas.</summary>
        IEnumerator SpawnsAndExits()
        {
            lines.Add("== 2. Puntos de inicio (2 y 6 participantes) ==");
            foreach (var map in ArenaMaps.All)
                foreach (var (bots, teams) in new[] { (1, false), (5, false), (5, true) })
                {
                    yield return StartPreparedBattle(map, bots, teams);
                    var all = ArenaWorld.Wizards.Where(w => w).ToList();
                    string label = $"{ArenaMaps.Name(map)} · {all.Count} participantes{(teams ? " por equipos" : "")}";
                    Check(ArenaMaps.Current == map && all.Count == bots + 1, label + ": arena construida");
                    float minGap = float.MaxValue;
                    for (int i = 0; i < all.Count; i++)
                        for (int j = i + 1; j < all.Count; j++)
                            minGap = Mathf.Min(minGap, (Ground(all[i].transform.position) - Ground(all[j].transform.position)).magnitude);
                    bool ground = all.All(w => ArenaNav.Walkable(w.transform.position) && !ArenaMaps.GroundBlocked(w.transform.position, Wizard.BodyRadius)
                        && !Physics.OverlapCapsule(w.transform.position + Vector3.up * .5f, w.transform.position + Vector3.up * 1.3f, Wizard.BodyRadius + .05f, ~0, QueryTriggerInteraction.Ignore).Any(c => !c.GetComponentInParent<Wizard>()));
                    // Salida: desde cada inicio hay camino hasta todos los demás y al menos 5 de las 8 casillas vecinas están libres.
                    bool exits = all.All(a => all.Where(b => b != a).All(b => ArenaNav.FindPath(a.transform.position, b.transform.position).Count > 0));
                    int minFree = all.Min(w => Enumerable.Range(0, 9).Where(k => k != 4).Count(k => ArenaNav.Walkable(w.transform.position + new Vector3((k % 3 - 1) * ArenaNav.Cell * 2, 0, (k / 3 - 1) * ArenaNav.Cell * 2))));
                    Check(minGap > (all.Count == 2 ? 10 : 5) && ground && exits && minFree >= 5,
                        $"{label}: separados ({minGap:0.0} m como mínimo), en suelo libre y con salida (camino a todos; {minFree} de 8 alrededores libres como mínimo)");
                    if (all.Count == 6 && map == ArenaMapId.Claustro && teams)
                    {
                        ArenaHud.ScreenRects.Clear();
                        yield return Wait(.3f);
                        Check(HeadsVisible(out string heads), "Claustro, seis magos: indicadores visibles " + heads);
                        yield return Shot("03-claustro-inicio-3c3");
                    }
                }
        }

        IEnumerator BotsAroundFountain()
        {
            lines.Add("== 3. Bots que rodean la fuente y buscan otro camino ==");
            yield return StartPreparedBattle(ArenaMapId.Claustro, 1, false);
            var match = Match;
            yield return Until(() => match.State == RoundState.Fight, 4);
            var player = InSlot(0);
            var bot = InSlot(1);
            var ai = (DuelAI)bot.Brain;
            player.Teleport(new Vector3(10, 0, -8));
            float minX = 0, maxX = 0;
            IEnumerator Walk(Vector3 from, Vector3 to, float timeout)
            {
                bot.Teleport(from);
                ai.GoTo = to;
                minX = maxX = from.x;
                float end = Time.realtimeSinceStartup + timeout;
                while (Time.realtimeSinceStartup < end && (Ground(bot.transform.position) - Ground(to)).magnitude > .5f)
                {
                    minX = Mathf.Min(minX, bot.transform.position.x);
                    maxX = Mathf.Max(maxX, bot.transform.position.x);
                    yield return null;
                }
                ai.GoTo = null;
            }
            Vector3 northL = new Vector3(-.9f, 0, 3.2f), southL = new Vector3(-.9f, 0, -3.2f), northR = new Vector3(.9f, 0, 3.2f), southR = new Vector3(.9f, 0, -3.2f);
            yield return Walk(northL, southL, 8);
            bool reached = (Ground(bot.transform.position) - southL).magnitude < .6f;
            Check(reached && minX < -2.3f, $"El bot rodea la fuente por el oeste (x mínima {minX:0.0}) y llega al otro lado");
            yield return Walk(northR, southR, 8);
            reached = (Ground(bot.transform.position) - southR).magnitude < .6f;
            Check(reached && maxX > 2.3f, $"El bot rodea la fuente por el este (x máxima {maxX:0.0}) y llega al otro lado");
            // Un muro de hielo cierra el paso del oeste: el camino corto ya no sirve.
            var wall = IceWall.Cast(new Vector3(-3.75f, 0, 0), Quaternion.LookRotation(Vector3.forward), player);
            yield return Until(() => wall && wall.State == IceWall.Phase.Standing, 3);
            Check(wall && wall.State == IceWall.Phase.Standing, "Un muro de hielo cierra el paso entre la fuente y la arcada oeste");
            var route = ArenaNav.FindPath(northL, southL);
            Check(route.Count > 0 && route.All(p => wall.DistanceTo(p) > .3f), $"La navegación encuentra otro camino ({route.Count} casillas) sin atravesar el muro");
            int follows = ai.PathFollows;
            float closest = float.MaxValue;
            bot.Teleport(northL);
            ai.GoTo = southL;
            minX = maxX = northL.x;
            float stop = Time.realtimeSinceStartup + 14;
            while (Time.realtimeSinceStartup < stop && (Ground(bot.transform.position) - southL).magnitude > .5f)
            {
                minX = Mathf.Min(minX, bot.transform.position.x);
                maxX = Mathf.Max(maxX, bot.transform.position.x);
                closest = Mathf.Min(closest, wall.DistanceTo(bot.transform.position));
                yield return null;
            }
            ai.GoTo = null;
            reached = (Ground(bot.transform.position) - southL).magnitude < .6f;
            string way = maxX > 2.3f ? "por el este de la fuente" : minX < -5.2f ? "por la ruta lateral oeste" : "por otro lado";
            Check(reached && closest > .1f && ai.PathFollows > follows, $"Con el muro, el bot llega igualmente {way} (sin atravesar el muro: {closest:0.00} m como mínimo)");
            yield return Shot("04-claustro-muro-cierra-paso");
            ArenaWorld.Dispose(wall.gameObject);
            IceWall.Active.Remove(wall);
        }

        /// <summary>Copa con arenas alternas: cambia tras una ronda decidida, repite tras un empate, y cada mapa empieza limpio.</summary>
        IEnumerator RotatingCup()
        {
            lines.Add("== 4. Copa con arenas alternas (teclado + 5 bots, 3 contra 3, meta 2) ==");
            yield return OpenBattleLobbyWithKeyboard();
            yield return KeyTap(Key.Space);
            for (int i = 0; i < 5; i++) yield return KeyTap(Key.B);
            yield return KeyTap(Key.F);
            yield return KeyTap(Key.V);
            yield return KeyTap(Key.V);
            yield return KeyTap(Key.T);
            yield return KeyTap(Key.K);
            Check(BattleRoster.IsCup && BattleRoster.CupGoal == 2 && BattleRoster.TeamMode && BattleRoster.RotateMaps && BattleRoster.Map == ArenaMapId.Patio, "Copa a 2, equipos y arenas alternas empezando en el Patio");
            yield return KeyTap(Key.Enter);
            yield return Wait(.3f);
            var match = Match;
            var ids = Identities();
            var wizards = ArenaWorld.Wizards.Where(w => w).ToList();
            Check(match.RotateMaps && ArenaMaps.Current == ArenaMapId.Patio && match.MapHistory.SequenceEqual(new[] { ArenaMapId.Patio }), "Ronda 1 en el Patio");
            yield return Until(() => match.State == RoundState.Fight, 4);
            // Se termina la ronda con un muro y un charco activos.
            var wall = IceWall.Cast(new Vector3(0, 0, 1.5f), Quaternion.identity, wizards[1]);
            WaterPuddle.Cast(new Vector3(0, 0, -2.5f), wizards[0]);
            EmberSeal.Cast(new Vector3(2, 0, -2.5f), wizards[2].Team, wizards[2].Look);
            yield return Wait(.2f);
            Check(IceWall.Active.Count > 0 && WaterPuddle.Active.Count > 0 && EmberSeal.Active.Count > 0, "Al acabar la ronda hay un muro, un charco y un sello activos");
            yield return ForceTeamWin(0);
            yield return Wait(1f);
            if (HudDrawn) Check(ArenaHud.ScreenRects.ContainsKey("copa.siguiente-arena"), "El resultado anuncia la arena siguiente");
            yield return Shot("05-fin-ronda-siguiente-arena");
            yield return KeyTap(Key.Enter);
            yield return Wait(.15f);
            var homes = ArenaWorld.BattleHomes();
            Check(ArenaMaps.Current == ArenaMapId.Claustro && ArenaClean() && GameObject.Find("Cobertura") == null && GameObject.Find("Pila de la fuente") != null,
                "Ronda decidida: la ronda 2 es en el Claustro, sin muros, charcos ni sellos de la anterior y sin restos del Patio");
            Check(Identities().SequenceEqual(ids) && wizards.All(w => (Ground(w.transform.position) - Ground(homes[w.Slot].position)).magnitude < .05f && ArenaNav.Walkable(w.transform.position)),
                "Mismos magos (dispositivo, elemento y equipo) en los puntos de inicio del Claustro");
            yield return Wait(.4f);
            yield return Shot("06-anuncio-claustro");
            yield return Until(() => match.State == RoundState.Fight, 4);
            yield return ForceDraw(match);
            Check(match.Draw, "Ronda 2 en empate");
            yield return Wait(1f);
            yield return KeyTap(Key.Enter);
            Check(ArenaMaps.Current == ArenaMapId.Claustro && match.Replay, "Empate: se repite la ronda en el mismo Claustro");
            yield return Until(() => match.State == RoundState.Fight, 4);
            yield return ForceTeamWin(1);
            yield return Wait(1f);
            yield return KeyTap(Key.Enter);
            Check(ArenaMaps.Current == ArenaMapId.Patio && ArenaClean(), "La siguiente ronda decidida vuelve al Patio");
            yield return Until(() => match.State == RoundState.Fight, 4);
            yield return ForceTeamWin(0);
            Check(match.CupOver && match.TeamWins[0] == 2 && match.TeamWins[1] == 1, "Campeón tras 2 victorias (marcador 2 a 1)");
            Note("Arenas de la copa: " + string.Join(" → ", match.MapHistory.Select(m => ArenaMaps.Get(m).Short)));
            Check(match.MapHistory.SequenceEqual(new[] { ArenaMapId.Patio, ArenaMapId.Claustro, ArenaMapId.Claustro, ArenaMapId.Patio }), "Orden de arenas: Patio → Claustro → Claustro (empate) → Patio");
            Check(Identities().SequenceEqual(ids), "Durante toda la serie se conservan equipos, clases y dispositivos");
            yield return Wait(1f);
            yield return KeyTap(Key.Enter);
            Check(match.CupNumber == 2 && ArenaMaps.Current == BattleRoster.Map && match.MapHistory.Count == 1, "Otra copa: vuelve a empezar en la arena elegida");
        }

        /// <summary>Una ronda completa en el Claustro solo con bots (tú quieto): se anotan las decisiones que aparecen jugando.</summary>
        IEnumerator ObservedClaustroRound()
        {
            lines.Add("== 5. Ronda observada en el Claustro (3 contra 3: tú quieto + 5 bots) ==");
            var elements = new[] { Element.Water, Element.Fire, Element.Ice, Element.Water, Element.Fire, Element.Ice };
            yield return StartPreparedBattle(ArenaMapId.Claustro, 5, true, elements);
            var match = Match;
            var wizards = ArenaWorld.Wizards.Where(w => w).ToList();
            Note("Equipos: " + string.Join(" · ", wizards.Select(w => BattleRoster.Label(w.Slot) + " " + ElementSettings.Name(w.Element) + " " + BattleRoster.TeamEmblems[w.Look.TeamIndex])));
            yield return Until(() => match.State == RoundState.Fight, 4);
            int fireCover = MagicProjectile.CoverHits[(int)ProjectileKind.Fireball];
            int fireCasts = wizards.Where(w => w.Element == Element.Fire).Sum(w => w.PrimaryCasts);
            var pushes = wizards.ToDictionary(w => w, w => w.PushesReceived);
            var lastPos = wizards.ToDictionary(w => w, w => w.transform.position);
            var pendingCover = new List<(Wizard w, Vector3 from, float until)>();
            int fromCover = 0, totalPushes = 0;
            var wallsSeen = new HashSet<IceWall>();
            var wallSpots = new List<string>();
            int wallsInPassage = 0;
            bool IsPassage(Vector3 p) => (Mathf.Abs(p.x) > 2.3f && Mathf.Abs(p.x) < 5.2f && Mathf.Abs(p.z) < 2.6f) || (Mathf.Abs(p.x) > 4.6f && Mathf.Abs(p.x) < 6.6f && Mathf.Abs(p.z) > 2.4f && Mathf.Abs(p.z) < 5.6f);
            bool NearTall(Vector3 p) => ArenaMaps.Def.Blocks.Any(b => b.Kind == BlockKind.Tall && b.Name != "Surtidor" && b.Contains(p, Wizard.BodyRadius + .7f));
            Time.timeScale = 4;
            float start = Time.realtimeSinceStartup, gameStart = Time.time;
            bool shot = false;
            while (match.State == RoundState.Fight && Time.realtimeSinceStartup - start < 110)
            {
                foreach (var w in wizards)
                {
                    if (w.PushesReceived > pushes[w])
                    {
                        totalPushes += w.PushesReceived - pushes[w];
                        pushes[w] = w.PushesReceived;
                        if (NearTall(lastPos[w])) pendingCover.Add((w, lastPos[w], Time.time + .6f));
                    }
                    lastPos[w] = w.transform.position;
                }
                for (int i = pendingCover.Count - 1; i >= 0; i--)
                    if (Time.time >= pendingCover[i].until)
                    {
                        if (!NearTall(pendingCover[i].w.transform.position) && (Ground(pendingCover[i].w.transform.position) - Ground(pendingCover[i].from)).magnitude > .9f) fromCover++;
                        pendingCover.RemoveAt(i);
                    }
                foreach (var wall in IceWall.Active)
                    if (wall && wallsSeen.Add(wall))
                    {
                        bool passage = IsPassage(wall.transform.position);
                        if (passage) wallsInPassage++;
                        wallSpots.Add($"({wall.transform.position.x:0.0}, {wall.transform.position.z:0.0}){(passage ? " en un paso" : "")}");
                    }
                if (!shot && Time.realtimeSinceStartup - start > 5) { shot = true; Time.timeScale = 1; yield return Wait(.2f); yield return Shot("07-claustro-pelea-de-seis"); Time.timeScale = 4; }
                yield return null;
            }
            Time.timeScale = 1;
            Note($"Duración: {Time.time - gameStart:0} s de juego; {(match.State == RoundState.Over ? match.Draw ? "empate" : "gana " + BattleRoster.TeamTag(match.WinnerTeam) : "sin terminar")}");
            int fireNow = wizards.Where(w => w.Element == Element.Fire).Sum(w => w.PrimaryCasts) - fireCasts;
            Note($"Fuego: {fireNow} bolas lanzadas, {MagicProjectile.CoverHits[(int)ProjectileKind.Fireball] - fireCover} acabaron en una cobertura o muro (líneas de tiro cortadas al moverse)");
            Note($"Hielo: {wallsSeen.Count} muros ({wallsInPassage} en un paso o acceso): {string.Join(", ", wallSpots)}");
            Note($"Agua: {totalPushes} empujones; {fromCover} sacaron a alguien de junto a una cobertura alta");
            Note($"Navegación: {wizards.Where(w => w.Brain is DuelAI).Sum(w => ((DuelAI)w.Brain).PathFollows)} caminos de la rejilla seguidos por los bots");
            if (match.State == RoundState.Fight)
            {
                Note("La ronda no terminó sola en 110 s reales: se cierra eliminando al equipo con menos vida");
                int weaker = wizards.Where(w => !w.IsDead && w.Look.TeamIndex == 0).Sum(w => w.Health) < wizards.Where(w => !w.IsDead && w.Look.TeamIndex == 1).Sum(w => w.Health) ? 0 : 1;
                yield return ForceTeamWin(1 - weaker);
            }
            Check(match.State == RoundState.Over, "La ronda observada en el Claustro termina");
            yield return Wait(1f);
            yield return Shot("08-claustro-fin-de-ronda");
        }
    }
}
