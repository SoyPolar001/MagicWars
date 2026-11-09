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
    /// Duelo de práctica personalizado (<c>-magicwars-dueltest</c>): elegir rival (clase, trío y arena) desde el menú normal, «Jugar ya»,
    /// las ocho clases como rival, revancha, dos cambios de lado seguidos, editar el duelo con teclado y con mando virtual, resultados por
    /// ataque (en cero en cada ronda; tornado y vaina bien atribuidos), las jugadas de la IA con martillo, tornado y disco, el equipo de la
    /// batalla intacto y tres duelos completos (Tierra–Hielo, Viento–Naturaleza y Sombra–Fuego).
    /// </summary>
    public sealed partial class BattleAutoPilot
    {
        Func<IEnumerator>[] DuelSteps() => new Func<IEnumerator>[]
        {
            DuelPrepareRoster, DuelPlayNow, DuelEarthVsIce, DuelPadFlow, DuelEightRivals, DuelAttribution, DuelAiPlays,
            () => FullDuel(Element.Earth, new[] { 0, 1, 3 }, Element.Ice, new[] { 0, 3, 4 }, ArenaMapId.Patio, "tierra-hielo", "alcance y rebotes"),
            () => FullDuel(Element.Wind, new[] { 0, 2, 1 }, Element.Nature, new[] { 0, 3, 1 }, ArenaMapId.Claustro, "viento-naturaleza", "tornado y vaina"),
            () => FullDuel(Element.Shadow, null, Element.Fire, null, ArenaMapId.Patio, "sombra-fuego", "ataques anunciados y disparos rápidos"),
            DuelRosterKept,
        };

        string duelRoster;
        readonly List<string> plays = new List<string>();

        static string RosterSnapshot() =>
            string.Join(" ; ", BattleRoster.Slots.Select((s, i) => BattleRoster.Label(i) + " " + s.Kind + " " + s.Element + " " + TrioText(s.Trio) + " eq" + s.Team))
            + " | " + BattleRoster.TeamMode + " " + BattleRoster.IsCup + " meta " + BattleRoster.CupGoal + " " + BattleRoster.Map + " alternar " + BattleRoster.RotateMaps;

        IEnumerator DuelPrepareRoster()
        {
            lines.Add("== 0. Equipo guardado de Batalla y Copa (no debe cambiar) ==");
            ClearStates();
            BattleRoster.Reset();
            Session.OpenMenu();
            yield return Wait(.1f);
            Session.OpenBattleLobby();
            BattleRoster.JoinKeyboard();
            BattleRoster.AddBot(Element.Water);
            BattleRoster.AddBot(Element.Shadow);
            BattleRoster.Slots[0].Element = Element.Nature; BattleRoster.Slots[0].Trio = new[] { 3, 1, 4 };
            BattleRoster.Slots[2].Trio = new[] { 4, 2, 0 };
            BattleRoster.SetTeamMode(true);
            BattleRoster.ToggleFormat();
            BattleRoster.SetMap(ArenaMapId.Claustro);
            duelRoster = RosterSnapshot();
            Note("Sala guardada: " + duelRoster);
            Session.OpenMenu();
            yield return Wait(.15f);
            Check(BattleRoster.IsCup && BattleRoster.Count == 3, "Sala de copa con tres participantes y tríos propios");
        }

        IEnumerator OpenDuelClassSelect()
        {
            ClearStates();
            Session.OpenMenu();
            yield return Wait(.15f);
            yield return KeyTap(Key.Digit2);
            Check(Session.ClassSelectOpen && Session.PendingMode == ArenaMode.Duel, "Tecla 2: elección de clase del duelo de práctica");
        }

        IEnumerator WaitFight()
        {
            var match = Match;
            yield return Until(() => match && match.State == RoundState.Fight, 6);
            yield return Wait(.1f);
        }

        IEnumerator DuelPlayNow()
        {
            lines.Add("== 1. «Jugar ya»: el duelo clásico en un paso ==");
            DuelSetup.SetClassic();
            yield return OpenDuelClassSelect();
            yield return KeyTap(Key.Enter);
            Check(Session.RivalSelectOpen && DuelSetup.Focus == (int)DuelSetup.Row.PlayNow && DuelSetup.Classic, "Enter: pantalla del rival con «Jugar ya» resaltado (mago de Fuego, Patio)");
            if (HudDrawn) { yield return Wait(.1f); Check(ArenaHud.ScreenRects.ContainsKey("duelo.jugarya") && ArenaHud.ScreenRects.ContainsKey("duelo.resumen") && ArenaHud.ScreenRects.ContainsKey("duelo.empezar"), "Se ven «Jugar ya», el resumen de la elección y «Empezar»"); }
            yield return Shot("01-rival-jugar-ya");
            yield return KeyTap(Key.Enter);
            yield return Wait(.3f);
            Check(Session.Mode == ArenaMode.Duel && ArenaWorld.Rival.Element == Element.Fire && SpellBook.IsDefault(Element.Fire, ArenaWorld.Rival.Kit.Trio) && ArenaMaps.Current == ArenaMapId.Patio && ArenaWorld.Rival.Brain is DuelAI,
                "Enter otra vez («Jugar ya»): duelo contra el mago de Fuego de siempre, en el Patio");
        }

        /// <summary>Pone el trío del rival en la pantalla del rival con el teclado (Tab y C), botón a botón.</summary>
        IEnumerator SetRivalTrioWithKeys(int[] target)
        {
            for (int pass = 0; pass < 2; pass++)
                for (int s = 0; s < SpellBook.Slots; s++)
                {
                    for (int k = 0; k < 3 && DuelSetup.EditSlot != s; k++) yield return KeyTap(Key.Tab);
                    for (int k = 0; k < 5 && SpellBook.Normalize(DuelSetup.RivalElement, DuelSetup.RivalTrio)[s] != target[s]; k++) yield return KeyTap(Key.C);
                }
        }

        IEnumerator DuelEarthVsIce()
        {
            lines.Add("== 2. Tu ejemplo: Tierra para ti, Hielo con Esquirla, Disco y Colmillos para la computadora ==");
            yield return OpenDuelClassSelect();
            for (int k = 0; k < 8 && Session.ClassSelection != Element.Earth; k++) yield return KeyTap(Key.D);
            yield return KeyTap(Key.H);
            Check(Session.ClassSelection == Element.Earth && SpellBook.IsDefault(Element.Earth, Session.ClassTrio), "Tierra con su trío recomendado (" + SpellBook.TrioName(Element.Earth, null) + ")");
            yield return KeyTap(Key.Enter);
            Check(Session.RivalSelectOpen, "Enter: pantalla del rival");
            yield return KeyTap(Key.Digit2);
            Check(DuelSetup.RivalElement == Element.Ice && DuelSetup.Focus == (int)DuelSetup.Row.RivalClass, "Tecla 2: el rival es de Hielo");
            yield return SetRivalTrioWithKeys(new[] { 0, 3, 4 });
            var trio = SpellBook.Normalize(Element.Ice, DuelSetup.RivalTrio);
            Check(trio.SequenceEqual(new[] { 0, 3, 4 }), "Tab y C: el rival lleva Esquirla (1) + Disco de hielo (2) + Colmillos de hielo (3)");
            Check(DuelSetup.Map == ArenaMapId.Patio, "Arena: Patio de las Brasas");
            yield return Wait(.1f);
            yield return Shot("02-rival-hielo-elegido");
            yield return KeyTap(Key.Enter);
            yield return Wait(.3f);
            var me = ArenaWorld.Player;
            var rival = ArenaWorld.Rival;
            Check(Session.Mode == ArenaMode.Duel && me.Element == Element.Earth && rival.Element == Element.Ice && rival.Kit.Loadout.SequenceEqual(new[] { 0, 3, 4 }) && !((PlayerWizardInput)me.Brain).UsesGamepad,
                "Empieza el duelo: tú Tierra (teclado y ratón) contra Hielo (IA) con su trío elegido");
            yield return WaitFight();
            Check(CastLedger.Records.Count == 0, "Los resultados por ataque empiezan en cero");
            // Una ronda jugada (piloto automático con tu trío).
            yield return PilotRound(me, rival, 45, null);
            var match = Match;
            yield return Until(() => match.CanRematch, 6);
            yield return Wait(.6f);
            int hp = Mathf.Max(0, me.Health);
            var rs = Enumerable.Range(0, 3).Select(s => CastLedger.Stats(rival, rival.Kit.SlotSpell(s))).ToList();
            int rivalDamage = rs.Sum(x => x.damage);
            Note($"Ronda 1: {(match.PlayerWon ? "ganas tú" : "gana el rival")} · tú {hp}/200 · rival {Mathf.Max(0, rival.Health)}/200");
            for (int s = 0; s < 3; s++) Note($"  Rival · {SpellBook.Get(rival.Kit.SlotSpell(s)).Name}: acertó {rs[s].hits} de {rs[s].casts} · −{rs[s].damage}");
            for (int s = 0; s < 3; s++) { var st = CastLedger.Stats(me, me.Kit.SlotSpell(s)); Note($"  Tú · {SpellBook.Get(me.Kit.SlotSpell(s)).Name}: acertó {st.hits} de {st.casts} · −{st.damage}"); }
            Check(rivalDamage == Wizard.MaxHealth - hp || rivalDamage == Wizard.MaxHealth - me.Health, $"La vida que te quitaron sus tres ataques ({rivalDamage}) es exactamente la que perdiste ({Wizard.MaxHealth - hp})");
            if (HudDrawn) Check(ArenaHud.ScreenRects.ContainsKey("duelo.revancha") && ArenaHud.ScreenRects.ContainsKey("duelo.cambiar") && ArenaHud.ScreenRects.ContainsKey("duelo.editar") && ArenaHud.ScreenRects.ContainsKey("duelo.dato.rival.2") && ArenaHud.ScreenRects.ContainsKey("duelo.dato.tu.2"),
                "El resultado muestra Revancha, Cambiar de lado, Editar duelo y los tres ataques de cada mago");
            yield return Shot("03-resultado-tierra-contra-hielo");
            // Cambiar de lado (dos veces seguidas).
            yield return KeyTap(Key.C);
            yield return Wait(.3f);
            me = ArenaWorld.Player;
            rival = ArenaWorld.Rival;
            Check(me.Element == Element.Ice && me.Kit.Loadout.SequenceEqual(new[] { 0, 3, 4 }) && rival.Element == Element.Earth && SpellBook.IsDefault(Element.Earth, rival.Kit.Trio) && ArenaMaps.Current == ArenaMapId.Patio
                  && me.Brain is PlayerWizardInput input && !input.UsesGamepad && rival.Brain is DuelAI && Match.PlayerWins == 0 && Match.RivalWins == 0,
                "C (cambiar de lado): ahora manejas el Hielo (mismo orden de botones) contra tu Tierra, en la misma arena, con tu teclado");
            yield return WaitFight();
            Check(CastLedger.Records.Count == 0, "Tras cambiar de lado, los resultados empiezan en cero");
            yield return Kill(rival);
            yield return Until(() => Match.CanRematch, 6);
            yield return KeyTap(Key.C);
            yield return Wait(.3f);
            Check(ArenaWorld.Player.Element == Element.Earth && ArenaWorld.Rival.Element == Element.Ice && ArenaWorld.Rival.Kit.Loadout.SequenceEqual(new[] { 0, 3, 4 }) && DuelSetup.Swaps >= 2,
                "Segundo cambio de lado seguido: vuelves a Tierra contra el Hielo elegido");
            // Revancha: mismos tríos y arena, resultados a cero.
            yield return WaitFight();
            yield return Kill(ArenaWorld.Rival);
            yield return Until(() => Match.CanRematch, 6);
            int round = Match.Round;
            yield return KeyTap(Key.Enter);
            yield return Wait(.2f);
            Check(Match.Round == round + 1 && ArenaWorld.Rival.Element == Element.Ice && ArenaWorld.Rival.Kit.Loadout.SequenceEqual(new[] { 0, 3, 4 }) && CastLedger.Records.Count == 0,
                "Enter (revancha): ronda " + Match.Round + " con los mismos tríos y la misma arena; resultados a cero");
            yield return WaitFight();
            yield return Kill(ArenaWorld.Rival);
            yield return Until(() => Match.CanRematch, 6);
            // Editar el duelo: vuelve a la elección con todo cargado.
            yield return KeyTap(Key.E);
            Check(Session.ClassSelectOpen && Session.ClassSelection == Element.Earth && Session.PendingMode == ArenaMode.Duel, "E (editar duelo): elección de clase con tu Tierra");
            yield return KeyTap(Key.Enter);
            Check(Session.RivalSelectOpen && DuelSetup.RivalElement == Element.Ice && SpellBook.Normalize(Element.Ice, DuelSetup.RivalTrio).SequenceEqual(new[] { 0, 3, 4 }) && DuelSetup.Focus == (int)DuelSetup.Row.Start,
                "Enter: el rival elegido sigue cargado y «Empezar» resaltado");
            yield return KeyTap(Key.Escape);
            Check(Session.ClassSelectOpen, "Esc en la pantalla del rival: vuelve a tu clase");
            Session.OpenMenu();
            yield return Wait(.15f);
        }

        IEnumerator DuelPadFlow()
        {
            lines.Add("== 3. Con mando virtual: elegir rival, cambiar de lado y editar ==");
            ClearStates();
            Session.OpenMenu();
            yield return Wait(.15f);
            int steps = (1 - Session.MenuSelection + ArenaSession.MenuCount) % ArenaSession.MenuCount;
            for (int i = 0; i < steps; i++) yield return PadTap(0, GamepadButton.DpadDown);
            yield return PadTap(0, GamepadButton.South);
            Check(Session.ClassSelectOpen && Session.PendingMode == ArenaMode.Duel && LocalPlayers.SoloUsesPad && LocalPlayers.SoloPad == pads[0], "Mando: cruceta hasta «Duelo de práctica» y A");
            yield return PadTap(0, GamepadButton.South);
            Check(Session.RivalSelectOpen, "A: pantalla del rival");
            // El foco empieza en «Jugar ya» (rival clásico) o en «Empezar» (rival cambiado): sube o baja hasta la clase del rival.
            for (int k = 0; k < 5 && DuelSetup.Focus != (int)DuelSetup.Row.RivalClass; k++)
                yield return PadTap(0, DuelSetup.Focus > (int)DuelSetup.Row.RivalClass ? GamepadButton.DpadUp : GamepadButton.DpadDown);
            var before = DuelSetup.RivalElement;
            yield return PadTap(0, GamepadButton.DpadRight);
            Check(DuelSetup.Focus == (int)DuelSetup.Row.RivalClass && DuelSetup.RivalElement != before, "Cruceta ▲ ▼ hasta la clase y ►: cambia la clase del rival (" + ElementSettings.Name(DuelSetup.RivalElement) + ")");
            yield return PadTap(0, GamepadButton.West);
            Check(DuelSetup.Focus == (int)DuelSetup.Row.Start, "X: rival al azar (" + DuelSetup.Describe(DuelSetup.RivalElement, DuelSetup.RivalTrio) + " · " + ArenaMaps.Name(DuelSetup.Map) + ")");
            var randomElement = DuelSetup.RivalElement;
            var randomTrio = SpellBook.Normalize(randomElement, DuelSetup.RivalTrio);
            var randomMap = DuelSetup.Map;
            yield return PadTap(0, GamepadButton.South);
            yield return Wait(.3f);
            Check(Session.Mode == ArenaMode.Duel && ArenaWorld.Rival.Element == randomElement && ArenaWorld.Rival.Kit.Loadout.SequenceEqual(randomTrio) && ArenaMaps.Current == randomMap && ((PlayerWizardInput)ArenaWorld.Player.Brain).UsesGamepad,
                "A: duelo contra el rival al azar, jugado con el mando");
            var mine = ArenaWorld.Player.Element;
            yield return WaitFight();
            yield return Kill(ArenaWorld.Rival);
            yield return Until(() => Match.CanRematch, 6);
            yield return PadTap(0, GamepadButton.West);
            yield return Wait(.3f);
            Check(ArenaWorld.Player.Element == randomElement && ArenaWorld.Rival.Element == mine && ((PlayerWizardInput)ArenaWorld.Player.Brain).UsesGamepad && ArenaMaps.Current == randomMap,
                "X en el resultado: cambias de lado y sigues con el mando");
            yield return WaitFight();
            yield return Kill(ArenaWorld.Rival);
            yield return Until(() => Match.CanRematch, 6);
            yield return PadTap(0, GamepadButton.North);
            Check(Session.ClassSelectOpen && LocalPlayers.SoloUsesPad && Session.ClassSelection == randomElement, "Y en el resultado: editar duelo con el mando (tu clase cargada)");
            yield return PadTap(0, GamepadButton.South);
            Check(Session.RivalSelectOpen && DuelSetup.RivalElement == mine, "A: el rival elegido sigue cargado");
            yield return PadTap(0, GamepadButton.East);
            Check(Session.ClassSelectOpen, "B: vuelve a la elección de clase");
            yield return PadTap(0, GamepadButton.East);
            Session.OpenMenu();
            yield return Wait(.15f);
            LocalPlayers.SoloUsesPad = false;
            LocalPlayers.SoloPad = null;
        }

        IEnumerator DuelEightRivals()
        {
            lines.Add("== 4. Las ocho clases como rival, desde el menú normal ==");
            var summary = new List<string>();
            int hurt = 0;
            for (int i = 0; i < ArenaSession.Selectable.Length; i++)
            {
                var e = ArenaSession.Selectable[i];
                yield return OpenDuelClassSelect();
                yield return KeyTap(Key.Enter);
                yield return KeyTap(Key.Digit1 + i);
                yield return KeyTap(Key.H);
                yield return KeyTap(Key.Digit1 + i);
                yield return KeyTap(Key.Enter);
                yield return Wait(.3f);
                var rival = ArenaWorld.Rival;
                var me = ArenaWorld.Player;
                Check(Session.Mode == ArenaMode.Duel && rival.Element == e && SpellBook.IsDefault(e, rival.Kit.Trio) && rival.Brain is DuelAI, $"Rival de {ElementSettings.Name(e)} con su trío recomendado ({SpellBook.TrioName(e, null)})");
                yield return WaitFight();
                // Tú no atacas: un tramo a la izquierda, una pausa, un tramo a la derecha, otra pausa (en tiempo de juego).
                // El rival debe atacar con sus botones, con sus recargas.
                Time.timeScale = 3;
                float end = Time.realtimeSinceStartup + 6, t0 = Time.time;
                while (Time.realtimeSinceStartup < end && !me.IsDead && Match.State == RoundState.Fight)
                {
                    float phase = (Time.time - t0) % 4.8f;
                    keyState = phase < 1.2f ? new KeyboardState(Key.A) : phase >= 2.4f && phase < 3.6f ? new KeyboardState(Key.D) : default;
                    yield return null;
                }
                keyState = default;
                Time.timeScale = 1;
                int used = new[] { rival.PrimaryCasts, rival.SecondaryCasts, rival.TertiaryCasts }.Count(c => c > 0);
                var rs = Enumerable.Range(0, 3).Select(s => (name: SpellBook.Get(rival.Kit.SlotSpell(s)).Name, st: CastLedger.Stats(rival, rival.Kit.SlotSpell(s)))).ToList();
                summary.Add($"{ElementSettings.Name(e)}: " + string.Join(" · ", rs.Select(r => $"{r.name} {r.st.hits}/{r.st.casts} (−{r.st.damage})")));
                if (me.Health < Wizard.MaxHealth) hurt++;
                Check(used >= 2, $"  el rival de {ElementSettings.Name(e)} usa {used} de sus 3 botones en 18 s de juego y te quita {Wizard.MaxHealth - Mathf.Max(0, me.Health)} de vida");
            }
            foreach (var s in summary) Note("  " + s);
            Check(hurt >= 6, $"{hurt} de los 8 rivales te quitan vida mientras alternas moverte y quedarte quieto");
            Session.OpenMenu();
            yield return Wait(.15f);
        }

        /// <summary>Duelo preparado sin pasar por las pantallas (situaciones de las pruebas).</summary>
        IEnumerator StartPreparedDuel(Element me, int[] myTrio, Element rival, int[] rivalTrio, ArenaMapId map)
        {
            ClearStates();
            ArenaWorld.ChosenElements[0] = me;
            ArenaWorld.ChosenTrios[0] = myTrio;
            DuelSetup.RivalElement = rival;
            DuelSetup.RivalTrio = rivalTrio;
            DuelSetup.Map = map;
            Session.ChooseMode(ArenaMode.Duel);
            yield return Wait(.3f);
            yield return WaitFight();
        }

        IEnumerator DuelAttribution()
        {
            lines.Add("== 5. Resultados por ataque: tornado de tres pulsos y vaina que estalla después de otro hechizo ==");
            // Tornado: el rival se queda dentro del torbellino (la prueba lo lleva con él) y recibe tres pulsos.
            yield return StartPreparedDuel(Element.Wind, new[] { 2, 0, 1 }, Element.Fire, null, ArenaMapId.Patio);
            var me = ArenaWorld.Player;
            var rival = ArenaWorld.Rival;
            Lock(rival);
            Place(me, new Vector3(0, 0, -5), Vector3.forward);
            Place(rival, new Vector3(0, 0, -2), Vector3.back);
            AimAt(rival.transform.position + Vector3.up * ArenaWorld.ShotHeight);
            yield return null; yield return null;
            yield return PressSlot(0);
            var tornado = TimedEffect.Find<WanderingTornado>();
            float end = Time.realtimeSinceStartup + 1.5f;
            while (tornado && !tornado.Finished && Time.realtimeSinceStartup < end) { rival.Teleport(tornado.Center + new Vector3(.2f, 0, 0)); yield return null; }
            yield return Wait(.2f);
            var t = CastLedger.Stats(me, SpellId.WanderingTornado);
            var v = ElementSettings.Wind;
            Check(t.casts == 1 && t.hits == 1 && t.damage == v.DanoTornado * 3 && Max - rival.Health == t.damage,
                $"Tornado con tres pulsos: 1 lanzamiento acertado y {t.damage} de vida (3 × {v.DanoTornado})");
            // Vaina: se planta junto al rival y estalla cuando otro hechizo (una Espina) la alcanza: el daño es de la vaina.
            yield return StartPreparedDuel(Element.Nature, new[] { 3, 0, 1 }, Element.Fire, null, ArenaMapId.Patio);
            me = ArenaWorld.Player;
            rival = ArenaWorld.Rival;
            Lock(rival);
            Place(me, new Vector3(0, 0, -5), Vector3.forward);
            Place(rival, new Vector3(1.2f, 0, -1), Vector3.back);
            AimAt(new Vector3(0, 0, -1.4f));
            yield return null; yield return null;
            yield return PressSlot(0);
            var pod = TimedEffect.Find<SeedPod>();
            Check(pod, "La vaina queda plantada junto al rival");
            yield return Wait(.5f);
            AimAt(pod.transform.position + Vector3.up * ArenaWorld.ShotHeight);
            yield return null; yield return null;
            yield return KeyTap(Key.Q);
            yield return Wait(.6f);
            var podStats = CastLedger.Stats(me, SpellId.SeedPod);
            var thornStats = CastLedger.Stats(me, SpellId.Thorn);
            var n = ElementSettings.Nature;
            Check(SeedPod.HitBursts > 0 && podStats.casts == 1 && podStats.hits == 1 && podStats.damage == n.DanoVaina && thornStats.casts == 1 && thornStats.damage == 0,
                $"La Espina hace estallar la vaina: los {podStats.damage} de daño son de la vaina (Espina: {thornStats.casts} lanzamiento, −{thornStats.damage})");
            yield return Kill(rival);
            yield return Until(() => Match.CanRematch, 6);
            yield return KeyTap(Key.Enter);
            yield return Wait(.2f);
            Check(CastLedger.Records.Count == 0 && CastLedger.Stats(me, SpellId.SeedPod).casts == 0, "Revancha: los resultados por ataque vuelven a cero");
        }

        IEnumerator DuelAiPlays()
        {
            lines.Add("== 6. La IA con martillo, tornado y disco (con su retraso de reacción y su error) ==");
            DuelAI.Log.Clear();
            DuelAI.DecisionCounts.Clear();
            // Martillo: tú quieto a 6 m; el rival se acerca a la distancia de la cabeza y golpea con el extremo.
            yield return StartPreparedDuel(Element.Fire, null, Element.Earth, new[] { 3, 0, 2 }, ArenaMapId.Patio);
            var me = ArenaWorld.Player;
            var rival = ArenaWorld.Rival;
            Place(me, new Vector3(0, 0, -2), Vector3.forward);
            Release(rival);
            int tips = QuarryHammer.TipHits, shafts = QuarryHammer.ShaftHits;
            var distances = new List<float>();
            float end = Time.realtimeSinceStartup + 12;
            while (Time.realtimeSinceStartup < end && QuarryHammer.TipHits == tips && !me.IsDead)
            {
                if (rival.SlotWait(0) <= 0) distances.Add(Ground(rival.transform.position - me.transform.position).magnitude);
                yield return null;
            }
            var hammer = CastLedger.Stats(rival, SpellId.QuarryHammer);
            Note($"  Martillo: {hammer.casts} golpes, {hammer.hits} acertados, −{hammer.damage}; extremo {QuarryHammer.TipHits - tips}, mango {QuarryHammer.ShaftHits - shafts}");
            Check(QuarryHammer.TipHits > tips, "El rival de Tierra busca la distancia de la cabeza del martillo y golpea con el extremo (" + ElementSettings.Earth.DanoMartilloPunta + ")");
            plays.Add($"Martillo (IA): te quedas quieto a 6 m; el rival se acerca hasta unos {(distances.Count > 0 ? distances.Last() : 0):0.0} m y golpea con el extremo ({hammer.damage} de daño en {hammer.casts} golpes).");
            // Tornado: tú cruzas de lado; el rival apunta hacia donde vas.
            yield return StartPreparedDuel(Element.Fire, null, Element.Wind, new[] { 2, 0, 1 }, ArenaMapId.Patio);
            me = ArenaWorld.Player;
            rival = ArenaWorld.Rival;
            Place(me, new Vector3(-3, 0, -3), Vector3.forward);
            Place(rival, new Vector3(0, 0, 3.5f), Vector3.back);
            Release(rival);
            var ai = (DuelAI)rival.Brain;
            float maxLead = 0;
            int tornados = WanderingTornado.Casts;
            end = Time.realtimeSinceStartup + 14;
            bool goingLeft = false;
            while (Time.realtimeSinceStartup < end && !me.IsDead && maxLead < .8f)
            {
                float x = me.transform.position.x;
                if (x < -4.5f) goingLeft = false; else if (x > 4.5f) goingLeft = true;
                keyState = new KeyboardState(goingLeft ? Key.A : Key.D);
                maxLead = Mathf.Max(maxLead, WanderingTornado.Casts > tornados ? ai.LastTornadoLead : 0);
                yield return null;
            }
            keyState = default;
            Note($"  Tornado: {WanderingTornado.Casts - tornados} lanzados; mayor adelanto hacia donde ibas: {maxLead:0.0} m");
            Check(WanderingTornado.Casts > tornados && maxLead > .5f, $"El rival de Viento apunta el tornado hacia donde vas cuando cruzas de lado (adelanto de {maxLead:0.0} m)");
            plays.Add($"Tornado (IA): cruzas de lado a lado; el rival suelta el tornado adelantado {maxLead:0.0} m hacia donde ibas (lo ve con su retraso de reacción, así que un cambio de sentido lo esquiva).");
            // Disco: tú escondido tras una columna, cerca de la pared: el rival anuncia un tiro de esquina.
            yield return StartPreparedDuel(Element.Fire, null, Element.Ice, new[] { 3, 4, 1 }, ArenaMapId.Patio);
            me = ArenaWorld.Player;
            rival = ArenaWorld.Rival;
            Place(me, new Vector3(6.2f, 0, 4), Vector3.left);
            Place(rival, new Vector3(0, 0, 4), Vector3.right);
            ai = (DuelAI)rival.Brain;
            Release(rival);
            ai.Anchor = true; // la situación exacta: el rival se queda en (0, 4) y tú tras la columna de (4, 4)
            int banks = ai.BankShots, bankHits = IceDisc.BankHits;
            bool telegraphed = false;
            end = Time.realtimeSinceStartup + 14;
            while (Time.realtimeSinceStartup < end && ai.BankShots == banks)
            {
                me.Teleport(new Vector3(6.2f, 0, 4));
                yield return null;
            }
            telegraphed = rival.Telegraph > 0;
            yield return Shot("10-disco-tiro-de-esquina");
            // Tres tiros de esquina seguidos para medir cuántos aciertan (tú no te mueves; te curas entre uno y otro).
            float watch = Time.realtimeSinceStartup + 30;
            while (Time.realtimeSinceStartup < watch && ai.BankShots - banks < 3)
            {
                telegraphed |= rival.Telegraph > 0;
                me.Teleport(new Vector3(6.2f, 0, 4));
                if (me.Health < 120) yield return HealAll();
                yield return null;
            }
            watch = Time.realtimeSinceStartup + 1.5f;
            while (Time.realtimeSinceStartup < watch) { me.Teleport(new Vector3(6.2f, 0, 4)); yield return null; }
            ai.Anchor = false;
            var disc = CastLedger.Stats(rival, SpellId.IceDisc);
            Note($"  Disco: {ai.BankShots - banks} tiros de esquina anunciados; discos lanzados {disc.casts}; impactos tras rebote {IceDisc.BankHits - bankHits}");
            Check(ai.BankShots > banks && telegraphed && disc.casts > 0, "Sin línea directa (tras una columna), el rival de Hielo anuncia el tiro de esquina con su línea hacia la pared y lanza el disco");
            plays.Add($"Disco (IA): te escondes tras la columna de (4, 4) en (6.2, 4) sin moverte; el rival, quieto en (0, 4), anuncia con su línea un rebote en el muro norte y lanza: {IceDisc.BankHits - bankHits} de {ai.BankShots - banks} discos te alcanzan tras rebotar.");
            foreach (var entry in DuelAI.Log.Where(l => l.Contains("esquina") || l.Contains("tornado") || l.Contains("martillo")).Take(8)) Note("    " + entry);
        }

        /// <summary>Piloto automático de quien juega: usa sus tres botones, mantiene la distancia (se acerca para el martillo y el tajo) y esquiva lo que llega de frente.</summary>
        IEnumerator PilotRound(Wizard me, Wizard rival, float seconds, string shot)
        {
            float start = Time.realtimeSinceStartup, nextCast = 0;
            int turn = 0;
            bool shotTaken = shot == null;
            var match = Match;
            while (match.State == RoundState.Fight && Time.realtimeSinceStartup - start < seconds)
            {
                if (!me || me.IsDead || !rival || rival.IsDead) { yield return null; continue; }
                Vector3 to = Ground(rival.transform.position - me.transform.position);
                float d = to.magnitude;
                float near = 4, far = 7;
                for (int s = 0; s < 3; s++)
                {
                    var id = me.Kit.SlotSpell(s);
                    if (me.SlotWait(s) > 0) continue;
                    if (id == SpellId.QuarryHammer) { near = 2.2f; far = 2.9f; }
                    else if (id == SpellId.GaleSlash || id == SpellId.FlameNova) { near = 1.2f; far = 2f; }
                }
                var held = new List<Key>();
                if (d > far) held.Add(to.z > 0 ? Key.W : Key.S);
                else if (d < near) held.Add(to.z > 0 ? Key.S : Key.W);
                held.Add((Time.realtimeSinceStartup - start) % 3 < 1.5f ? Key.A : Key.D);
                var threat = MagicProjectile.Active.FirstOrDefault(p => p && !p.Spent && p.Team != me.Team && Vector3.Dot(Ground(me.transform.position - p.transform.position), p.Direction) > 0 && (Ground(me.transform.position) - Ground(p.transform.position)).magnitude < 2.2f);
                if (threat && me.DashWait <= 0) held.Add(Key.Space);
                keyState = new KeyboardState(held.ToArray());
                if (Time.realtimeSinceStartup >= nextCast)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        int s = (turn + k) % 3;
                        if (me.SlotWait(s) > 0) continue;
                        var info = me.Kit.SlotInfo(s);
                        if (info.Id == SpellId.QuarryHammer && (d < 2 || d > 3.1f)) continue;
                        if ((info.Id == SpellId.GaleSlash || info.Id == SpellId.FlameNova) && d > 2.3f) continue;
                        AimAt(info.Aim == SpellAim.Ground ? Ground(rival.transform.position) : rival.transform.position + Vector3.up * ArenaWorld.ShotHeight);
                        yield return null;
                        yield return PressSlot(s);
                        turn = s + 1;
                        break;
                    }
                    nextCast = Time.realtimeSinceStartup + .3f;
                }
                if (!shotTaken && Time.realtimeSinceStartup - start > 5) { shotTaken = true; yield return Shot(shot); }
                yield return null;
            }
            keyState = default;
            if (match.State == RoundState.Fight)
            {
                Note($"  Sin ganador en {seconds:0} s: se decide por la vida");
                if (me.Health >= rival.Health) yield return Kill(rival); else yield return Kill(me);
            }
        }

        IEnumerator FullDuel(Element mine, int[] myTrio, Element rivalElement, int[] rivalTrio, ArenaMapId map, string tag, string focus)
        {
            lines.Add($"== Duelo completo: {ElementSettings.Name(mine)} contra {ElementSettings.Name(rivalElement)} ({focus}) ==");
            DuelAI.Log.Clear();
            DuelAI.DecisionCounts.Clear();
            yield return StartPreparedDuel(mine, myTrio, rivalElement, rivalTrio, map);
            var me = ArenaWorld.Player;
            var rival = ArenaWorld.Rival;
            Check(me.Element == mine && rival.Element == rivalElement && ArenaMaps.Current == map, $"{DuelSetup.Describe(mine, myTrio)} contra {DuelSetup.Describe(rivalElement, rivalTrio)} en {ArenaMaps.Name(map)}");
            float start = Time.realtimeSinceStartup;
            yield return PilotRound(me, rival, 60, "2" + tag.Length % 10 + "-duelo-" + tag);
            var match = Match;
            yield return Until(() => match.CanRematch, 6);
            yield return Wait(.6f);
            string result = match.PlayerWon ? "ganas tú" : "gana el rival";
            Note($"Resultado: {result} en {Time.realtimeSinceStartup - start:0} s · tú {Mathf.Max(0, me.Health)}/200 · rival {Mathf.Max(0, rival.Health)}/200");
            foreach (var (who, w) in new[] { ("Tú", me), ("Rival", rival) })
                for (int s = 0; s < 3; s++)
                {
                    var st = CastLedger.Stats(w, w.Kit.SlotSpell(s));
                    Note($"  {who} · {SpellBook.Get(w.Kit.SlotSpell(s)).Name}: acertó {st.hits} de {st.casts} · −{st.damage}");
                }
            var best = CastLedger.Records.Where(r => r.Damage > 0).OrderByDescending(r => r.Damage).FirstOrDefault();
            var decisions = DuelAI.DecisionCounts.Where(p => !p.Key.StartsWith("se aparta")).OrderByDescending(p => p.Value).Take(4).Select(p => p.Key + " ×" + p.Value);
            string play = best != null ? $"el golpe que más quitó fue {(best.Caster == me ? "tu" : "su")} {SpellBook.Get(best.Spell).Name} ({best.Damage}{(best.Strikes > 1 ? " en " + best.Strikes + " golpes" : "")})" : "nadie acertó";
            string casts = string.Join(", ", Enumerable.Range(0, 3).Select(s => SpellBook.Get(rival.Kit.SlotSpell(s)).Name + " ×" + CastLedger.Stats(rival, rival.Kit.SlotSpell(s)).casts));
            plays.Add($"{ElementSettings.Name(mine)} contra {ElementSettings.Name(rivalElement)}: {result}; {play}; la IA lanzó {casts}" + (decisions.Any() ? $" y decidió: {string.Join(", ", decisions)}." : "."));
            Note("  Jugada: " + plays.Last());
            int lost = Wizard.MaxHealth - Mathf.Max(0, me.Health), dealt = Wizard.MaxHealth - Mathf.Max(0, rival.Health);
            int rivalSum = Enumerable.Range(0, 3).Sum(s => CastLedger.Stats(rival, rival.Kit.SlotSpell(s)).damage);
            int mySum = Enumerable.Range(0, 3).Sum(s => CastLedger.Stats(me, me.Kit.SlotSpell(s)).damage);
            Note($"  Suma de los resultados: tus ataques −{mySum} (el rival perdió {dealt}) · sus ataques −{rivalSum} (perdiste {lost})");
            Check(match.State == RoundState.Over && rivalSum <= lost && mySum <= dealt && Enumerable.Range(0, 3).Count(s => CastLedger.Stats(rival, rival.Kit.SlotSpell(s)).casts > 0) >= 2,
                "Duelo terminado; el rival usó al menos dos de sus botones y los resultados no cuentan más vida de la que se perdió");
            yield return Shot("2" + (tag.Length % 10) + "-resultado-" + tag);
        }

        IEnumerator DuelRosterKept()
        {
            lines.Add("== Equipo de Batalla y Copa tras los duelos ==");
            Session.OpenMenu();
            yield return Wait(.1f);
            Check(RosterSnapshot() == duelRoster, "Editar, cambiar de lado y jugar duelos no cambia la sala guardada de Batalla y Copa");
            lines.Add("== Jugadas observadas ==");
            foreach (var p in plays) Note("JUGADA | " + p);
            DuelSetup.SetClassic();
        }
    }
}
