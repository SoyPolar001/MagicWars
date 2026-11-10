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
        Func<IEnumerator>[] DuelSteps() => Environment.GetCommandLineArgs().Contains("-magicwars-duel-review")
            ? new Func<IEnumerator>[] { DuelFireAB, DuelHammerReview, DuelDiscWalls, DuelZoneReactions } // solo la revisión (más rápido)
            : new Func<IEnumerator>[]
        {
            DuelPrepareRoster, DuelPlayNow, DuelEarthVsIce, DuelPadFlow, DuelEightRivals, DuelAttribution, DuelAiPlays,
            DuelDiscWalls, DuelZoneReactions,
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
                if (used < 2) Note($"  (diagnóstico) ronda {Match.State}, pausa {Session.Paused}, menú {Session.MenuOpen}, IA «{((DuelAI)rival.Brain).State}» quieta {((DuelAI)rival.Brain).Hold}, tú en ({me.transform.position.x:0.0}, {me.transform.position.z:0.0}) vida {me.Health}, rival en ({rival.transform.position.x:0.0}, {rival.transform.position.z:0.0}), lanzamientos {rival.PrimaryCasts}/{rival.SecondaryCasts}/{rival.TertiaryCasts}");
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
            // Martillo: tú quieto (la prueba te mantiene en tu sitio aunque te empujen sus guijarros); el rival se acerca a la distancia de
            // la cabeza y golpea con el extremo. Cuatro golpes, con la geometría de cada uno.
            yield return HammerSwings(4);
            Check(hammerTips >= 3, $"El rival de Tierra busca la distancia de la cabeza del martillo y golpea con el extremo ({hammerTips} de {hammerSwings}, {ElementSettings.Earth.DanoMartilloPunta} cada uno)");
            plays.Add($"Martillo (IA): te quedas quieto; el rival se acerca hasta unos {hammerCastDistance:0.0} m, se planta y golpea con el extremo ({hammerTips} de {hammerSwings} golpes).");
            DuelAI ai;
            Wizard me, rival;
            // Tornado: tú cruzas de lado; el rival apunta hacia donde vas.
            yield return StartPreparedDuel(Element.Fire, null, Element.Wind, new[] { 2, 0, 1 }, ArenaMapId.Patio);
            me = ArenaWorld.Player;
            rival = ArenaWorld.Rival;
            Place(me, new Vector3(-3, 0, -3), Vector3.forward);
            Place(rival, new Vector3(0, 0, 3.5f), Vector3.back);
            Release(rival);
            ai = (DuelAI)rival.Brain;
            float maxLead = 0;
            int tornados = WanderingTornado.Casts;
            float end = Time.realtimeSinceStartup + 14;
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

        /// <summary>Revisión: el rival de Fuego contra quien se mueve y se para, con la barrera del muro sur activada y desactivada.</summary>
        IEnumerator DuelFireAB()
        {
            lines.Add("== Revisión: rival de Fuego, barrera del muro sur sí / no (3 rondas de 18 s de juego cada una) ==");
            foreach (bool barrier in new[] { true, false, true, false, true, false })
            {
                DuelAI.Log.Clear();
                DuelAI.DecisionCounts.Clear();
                yield return StartPreparedDuel(Element.Water, null, Element.Fire, null, ArenaMapId.Patio);
                foreach (var c in UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
                    if (c.name == "Muro sur (barrera de disparos)") c.enabled = barrier;
                var me = ArenaWorld.Player;
                var rival = ArenaWorld.Rival;
                var states = new Dictionary<string, int>();
                Time.timeScale = 3;
                float end = Time.realtimeSinceStartup + 6, t0 = Time.time;
                while (Time.realtimeSinceStartup < end && !me.IsDead && Match.State == RoundState.Fight)
                {
                    float phase = (Time.time - t0) % 4.8f;
                    keyState = phase < 1.2f ? new KeyboardState(Key.A) : phase >= 2.4f && phase < 3.6f ? new KeyboardState(Key.D) : default;
                    string st = ((DuelAI)rival.Brain).State ?? "";
                    states[st] = states.TryGetValue(st, out int n) ? n + 1 : 1;
                    yield return null;
                }
                keyState = default;
                Time.timeScale = 1;
                var rs = Enumerable.Range(0, 3).Select(i => SpellBook.Get(rival.Kit.SlotSpell(i)).Name + " " + CastLedger.Stats(rival, rival.Kit.SlotSpell(i)).casts).ToList();
                Note($"  barrera {(barrier ? "SÍ" : "NO")}: tú en ({me.transform.position.x:0.0}, {me.transform.position.z:0.0}), rival en ({rival.transform.position.x:0.0}, {rival.transform.position.z:0.0}); lanzó {string.Join(", ", rs)}; te quitó {Wizard.MaxHealth - Mathf.Max(0, me.Health)}; estados {string.Join(", ", states.OrderByDescending(p => p.Value).Take(4).Select(p => p.Key + " ×" + p.Value))}; decide {string.Join(", ", DuelAI.DecisionCounts.OrderByDescending(p => p.Value).Take(4).Select(p => p.Key + " ×" + p.Value))}");
            }
        }

        /// <summary>Revisión: ocho golpes del martillo de la IA contra un blanco quieto, con la geometría de cada uno.</summary>
        IEnumerator DuelHammerReview()
        {
            lines.Add("== Revisión: el martillo de la IA contra un blanco quieto (8 golpes) ==");
            yield return HammerSwings(8);
        }

        int hammerTips, hammerSwings;
        float hammerCastDistance;

        IEnumerator HammerSwings(int count)
        {
            yield return StartPreparedDuel(Element.Fire, null, Element.Earth, new[] { 3, 0, 2 }, ArenaMapId.Patio);
            var me = ArenaWorld.Player;
            var rival = ArenaWorld.Rival;
            var v = ElementSettings.Earth;
            int tipHits = 0, swings = 0;
            float end = Time.realtimeSinceStartup + 15 * count;
            while (swings < count && Time.realtimeSinceStartup < end)
            {
                if (me.Health < 120) { yield return HealAll(); Release(rival); }
                me.Teleport(new Vector3(0, 0, -2));
                var h = TimedEffect.Find<QuarryHammer>(x => x.Caster == rival && !x.Struck);
                if (!h) { yield return null; continue; }
                swings++;
                Vector3 castPos = Ground(rival.transform.position);
                float castDist = Ground(me.transform.position - castPos).magnitude;
                float castSpeed = rival.Motor.velocity.magnitude;
                int tipsBefore = QuarryHammer.TipHits;
                Vector3 facing = h.Facing;
                float angle = Vector3.Angle(facing, Ground(me.transform.position - castPos));
                while (h && !h.Struck) { me.Teleport(new Vector3(0, 0, -2)); yield return null; }
                Vector3 strikePos = Ground(rival.transform.position);
                Vector3 d = Ground(me.transform.position) - strikePos;
                float along = Vector3.Dot(d, facing), lateral = (d - facing * along).magnitude;
                bool tip = QuarryHammer.TipHits > tipsBefore;
                if (tip) tipHits++;
                hammerCastDistance = castDist;
                Note($"  Golpe {swings}: lanzado a {castDist:0.00} m (velocidad {castSpeed:0.0} m/s, desviado {angle:0} grados); al caer: delante {along:0.00} m, de lado {lateral:0.00} m, se movió {(strikePos - castPos).magnitude:0.00} m · {(tip ? "EXTREMO" : "falla")} (extremo de {v.InicioPunta:0.0} a {v.AlcanceMartillo:0.0} m, ancho {v.AnchoMartillo * .5f + Wizard.BodyRadius * .5f:0.00} m a cada lado)");
                yield return Wait(.3f);
            }
            Note($"  Martillo de la IA contra un blanco quieto: {tipHits} de {swings} con el extremo");
            hammerTips = tipHits;
            hammerSwings = swings;
        }

        // ===================================================================== Revisión: muro sur bajo y zonas

        /// <summary>Lo que hizo un proyectil al llegar a un muro exterior.</summary>
        sealed class WallShot { public bool Bounced, Ended, Found; public Vector3 BouncePoint, Last; public float Farthest = -99; }

        /// <summary>Lanza desde <paramref name="from"/> hacia <paramref name="toward"/> con el botón indicado y sigue al disco (o a la esquirla) hasta que termina.</summary>
        IEnumerator ShootAtWall(Wizard me, Vector3 from, Vector3 toward, int slot, bool disc, Func<Vector3, float> beyond, string shot, WallShot result)
        {
            yield return HealAll();
            Place(me, from, (toward - from).normalized);
            AimAt(toward + Vector3.up * ArenaWorld.ShotHeight);
            yield return null; yield return null;
            var bolts = new HashSet<SpellBolt>(SpellBolt.Active);
            var shards = new HashSet<MagicProjectile>(MagicProjectile.Active);
            yield return PressSlot(slot);
            SpellBolt bolt = null;
            MagicProjectile shard = null;
            float end = Time.realtimeSinceStartup + 4;
            bool shotTaken = shot == null;
            while (Time.realtimeSinceStartup < end)
            {
                if (disc && !result.Found) { bolt = SpellBolt.Active.FirstOrDefault(b => b && !bolts.Contains(b) && b.Spell == SpellId.IceDisc && b.Caster == me); result.Found = bolt; }
                if (!disc && !result.Found) { shard = MagicProjectile.Active.FirstOrDefault(q => q && !shards.Contains(q) && q.Team == me.Team); result.Found = shard; }
                if (result.Found)
                {
                    bool alive = disc ? bolt && !bolt.Finished : shard && !shard.Spent;
                    if (!alive) { result.Ended = true; break; }
                    Vector3 p = disc ? bolt.transform.position : shard.transform.position;
                    result.Last = p;
                    result.Farthest = Mathf.Max(result.Farthest, beyond(p));
                    if (disc && bolt.Bounced > 0 && !result.Bounced) { result.Bounced = true; result.BouncePoint = p; }
                    if (!shotTaken && beyond(p) > -.6f) { shotTaken = true; yield return Shot(shot); continue; }
                }
                yield return null;
            }
        }

        static string WallText(WallShot r, string wall) =>
            !r.Found ? "no se encontró el proyectil"
            : r.Bounced ? $"rebota en el muro {wall} (en x {r.BouncePoint.x:0.0}, z {r.BouncePoint.z:0.0})"
            : r.Farthest > .3f ? $"pasa por encima del muro {wall} y sigue fuera de la arena (llega {r.Farthest:0.0} m más allá de su cara interior; último punto x {r.Last.x:0.0}, z {r.Last.z:0.0})"
            : $"se detiene al llegar al muro {wall} (último punto x {r.Last.x:0.0}, z {r.Last.z:0.0})";

        WallShot discSouth, discNorth, shardSouth, shardNorth;

        IEnumerator DuelDiscWalls()
        {
            lines.Add("== 7. Disco de hielo contra el muro sur (bajo, 0,5 m) y el muro norte (alto, 0,9 m); la Esquirla para comparar ==");
            yield return StartPreparedDuel(Element.Ice, new[] { 3, 0, 1 }, Element.Fire, null, ArenaMapId.Patio);
            var me = ArenaWorld.Player;
            var rival = ArenaWorld.Rival;
            Lock(rival);
            Place(rival, new Vector3(-9, 0, 1), Vector3.right);
            // Cara interior: muro norte en z = 9 − 0,325; muro sur en z = −9 + 0,325. «beyond» mide cuánto ha pasado de esa cara.
            Func<Vector3, float> pastSouth = p => -8.675f - p.z, pastNorth = p => p.z - 8.675f;
            discSouth = new WallShot(); discNorth = new WallShot(); shardSouth = new WallShot(); shardNorth = new WallShot();
            // Desde el centro, en diagonal hacia cada muro (unos 7 m de recorrido): se ve llegar el proyectil antes del choque.
            yield return ShootAtWall(me, new Vector3(0, 0, -2), new Vector3(1.2f, 0, -8), 0, true, pastSouth, "11-disco-muro-sur", discSouth);
            yield return ShootAtWall(me, new Vector3(0, 0, 1), new Vector3(1.2f, 0, 8), 0, true, pastNorth, "12-disco-muro-norte", discNorth);
            yield return ShootAtWall(me, new Vector3(0, 0, -2), new Vector3(1.2f, 0, -8), 1, false, pastSouth, null, shardSouth);
            yield return ShootAtWall(me, new Vector3(0, 0, 1), new Vector3(1.2f, 0, 8), 1, false, pastNorth, null, shardNorth);
            Note("  Disco hacia el sur (desde (0, −2) en diagonal): " + WallText(discSouth, "sur"));
            Note("  Disco hacia el norte (desde (0, 1) en diagonal): " + WallText(discNorth, "norte"));
            Note("  Esquirla hacia el sur: " + WallText(shardSouth, "sur"));
            Note("  Esquirla hacia el norte: " + WallText(shardNorth, "norte"));
            Check(discNorth.Bounced, "Disco contra el muro norte (alto): rebota");
            Check(discSouth.Bounced && discSouth.Farthest < .3f, "Disco contra el muro sur (bajo, con barrera de disparos): rebota igual que en el norte y no sale de la arena");
            Check(shardSouth.Found && shardNorth.Found && shardSouth.Farthest < .3f && shardNorth.Farthest < .3f, "La Esquirla se detiene en el muro sur igual que en el norte (no vuela fuera de la arena)");
        }

        readonly List<(string name, int seen, int early, int hits, int trials, float reaction)> zoneSummary = new List<(string, int, int, int, int, float)>();

        IEnumerator DuelZoneReactions()
        {
            lines.Add("== 8. La IA ante la Falla sísmica, el Tornado errante y la Fisura umbría (seis lanzamientos de cada uno a unos 5 m) ==");
            var cases = new (Element cls, int[] trio, SpellId id)[]
            {
                (Element.Earth, new[] { 0, 2, 3 }, SpellId.SeismicFault),
                (Element.Wind, new[] { 0, 2, 1 }, SpellId.WanderingTornado),
                (Element.Shadow, new[] { 0, 4, 1 }, SpellId.UmbralFissure),
            };
            var rng = new System.Random(7);
            zoneSummary.Clear();
            foreach (var c in cases)
            {
                yield return StartPreparedDuel(c.cls, c.trio, Element.Fire, null, ArenaMapId.Patio);
                var me = ArenaWorld.Player;
                var rival = ArenaWorld.Rival;
                var ai = (DuelAI)rival.Brain;
                float reaction = ai.Tuning.TiempoDeReaccion;
                var ages = new List<string>();
                int hits = 0, early = 0, seen = 0, trials = 6;
                for (int i = 0; i < trials; i++)
                {
                    yield return HealAll();
                    Place(me, new Vector3(0, 0, -4), Vector3.forward);
                    Place(rival, new Vector3((float)(rng.NextDouble() * 2 - 1), 0, 1), Vector3.back);
                    Release(rival);
                    yield return Wait(.6f);
                    Vector3 dir = Ground(rival.transform.position - me.transform.position).normalized;
                    // La Fisura deja un hueco seguro en el centro: se apunta para que su rama izquierda pase por el rival.
                    if (c.id == SpellId.UmbralFissure) dir = Quaternion.Euler(0, ElementSettings.Shadow.AnguloFisura, 0) * dir;
                    AimAt(me.transform.position + dir * 5 + Vector3.up * ArenaWorld.ShotHeight);
                    yield return null; yield return null;
                    int before = DuelAI.ZoneReactions.Count, hitsBefore = CastLedger.Stats(me, c.id).hits;
                    yield return PressSlot(1);
                    yield return Wait(c.id == SpellId.WanderingTornado ? 2.6f : 1.4f);
                    bool hit = CastLedger.Stats(me, c.id).hits > hitsBefore;
                    if (hit) hits++;
                    float r = DuelAI.ZoneReactions.Skip(before).Where(z => z.spell == c.id).Select(z => z.age).DefaultIfEmpty(-1).First();
                    if (r >= 0) { seen++; if (r < reaction - .03f) early++; }
                    ages.Add(r < 0 ? "no se apartó" + (hit ? " (le alcanzó)" : "") : $"{r:0.00} s" + (hit ? " (le alcanzó)" : ""));
                    Lock(rival);
                }
                string name = SpellBook.Get(c.id).Name;
                Note($"  {name}: se apartó en {seen} de {trials}; empezó a apartarse a los {string.Join(" · ", ages)} de aparecer la zona; su tiempo de reacción (Normal) es {reaction:0.00} s; antes de ese tiempo: {early} de {seen}; le alcanzó {hits} de {trials}");
                zoneSummary.Add((name, seen, early, hits, trials, reaction));
                Check(early == 0, $"{name}: la IA no se aparta antes de su tiempo de reacción ({reaction:0.00} s)");
            }
        }
    }
}
