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
    /// Etapa «40 hechizos de ataque» (<c>-magicwars-attacktest</c>): cada uno de los 40 hechizos, equipado y lanzado UNA vez con sus
    /// controles normales (clic izquierdo, Q o E y el ratón) contra un mago rival que no ataca, con un aliado al lado; se anota su vida
    /// antes y después. Además: la esquiva con los tres hechizos en recarga, la limpieza tras la ronda en cada clase, un duelo con el trío
    /// recomendado de Hielo y una copa 3 contra 3 con las clases rediseñadas.
    /// </summary>
    public sealed partial class BattleAutoPilot
    {
        Func<IEnumerator>[] AttackSteps() => new Func<IEnumerator>[]
        {
            () => AttackClass(Element.Fire), () => AttackClass(Element.Ice), () => AttackClass(Element.Water), () => AttackClass(Element.Wind),
            () => AttackClass(Element.Lightning), () => AttackClass(Element.Earth), () => AttackClass(Element.Nature), () => AttackClass(Element.Shadow),
            AttackSummary, TrainingDummies, IceDuel, AttackCup,
        };

        readonly List<(Element e, SpellId id, int slot, int before, int after, float distance)> attackRows = new List<(Element, SpellId, int, int, int, float)>();
        static readonly Vector3 AttackOrigin = new Vector3(0, 0, -4);

        /// <summary>Distancia al rival y punto al que se apunta para cada hechizo (una distancia válida para ese ataque).</summary>
        static (float distance, float angle, Func<Vector3, Vector3, Vector3> aim, float wait) AttackSetup(SpellId id)
        {
            Vector3 ChestOf(Vector3 me, Vector3 foe) => foe + Vector3.up * ArenaWorld.ShotHeight;
            Vector3 GroundAt(Vector3 me, Vector3 foe) => foe;
            Vector3 Beyond(Vector3 me, Vector3 foe) => foe + (foe - me).normalized * 1.2f;
            Vector3 Before(Vector3 me, Vector3 foe) => foe - (foe - me).normalized * 1.2f;
            Vector3 Straight(Vector3 me, Vector3 foe) => me + Vector3.forward * 5 + Vector3.up * ArenaWorld.ShotHeight;
            switch (id)
            {
                case SpellId.Fireball: return (6, 0, ChestOf, 2);
                case SpellId.EmberSeal: return (4, 0, GroundAt, 2);
                case SpellId.EmberFan: return (2.6f, 0, ChestOf, 2);
                case SpellId.EmberTrail: return (.72f, 0, ChestOf, 2);
                case SpellId.FlameNova: return (1.6f, 0, ChestOf, 2);
                case SpellId.IceShard: return (6, 0, ChestOf, 2);
                case SpellId.GlacialRidge: return (5, 0, ChestOf, 2);
                case SpellId.Fragmentation: return (4, 0, Beyond, 2);
                case SpellId.IceDisc: return (6, 0, ChestOf, 2);
                case SpellId.IceFangs: return (4, 0, GroundAt, 2.5f);
                case SpellId.WaterPulse: return (5, 0, ChestOf, 2);
                case SpellId.Geyser: return (6, 0, GroundAt, 2);
                case SpellId.Undertow: return (4, 0, (me, foe) => foe - (foe - me).normalized * 2, 2);
                case SpellId.PressureBubble: return (5, 0, Beyond, 3);
                case SpellId.BreakingWave: return (4, 0, ChestOf, 2);
                case SpellId.AirBlade: return (5, 0, ChestOf, 2);
                case SpellId.GaleSlash: return (1.7f, 0, ChestOf, 2);
                case SpellId.WanderingTornado: return (4, 0, ChestOf, 3);
                case SpellId.CrossCut: return (5, 0, GroundAt, 2.5f);
                case SpellId.HurricaneEye: return (2, 0, ChestOf, 2);
                case SpellId.Spark: return (6, 0, ChestOf, 2);
                case SpellId.ChainLightning: return (6, 0, ChestOf, 2);
                case SpellId.StormBeacon: return (5, 0, GroundAt, 2.5f);
                case SpellId.VoltLance: return (6, 0, ChestOf, 2.5f);
                case SpellId.ConductorArc: return (4, 0, Beyond, 2);
                case SpellId.Pebble: return (6, 0, ChestOf, 2);
                case SpellId.BasaltStake: return (4.5f, 0, GroundAt, 2);
                case SpellId.SeismicFault: return (5, 0, ChestOf, 2.5f);
                case SpellId.QuarryHammer: return ((ElementSettings.Earth.InicioPunta + ElementSettings.Earth.AlcanceMartillo) * .5f, 0, ChestOf, 2);
                case SpellId.Rockfall: return (5, 0, GroundAt, 2.5f);
                case SpellId.Thorn: return (6, 0, ChestOf, 2);
                case SpellId.BriarLash: return (ElementSettings.Nature.LargoLatigo - .5f, 0, ChestOf, 2);
                case SpellId.CarnivorousFlower: return (4, 0, Before, 2.5f);
                case SpellId.SeedPod: return (4, 0, Before, ElementSettings.Nature.MechaVaina + 1.5f);
                case SpellId.Bramble: return (4, 0, GroundAt, 2);
                case SpellId.ShadowDart: return (7, 0, ChestOf, 2);
                case SpellId.SpectralExecutioner: return (5, 0, GroundAt, 2);
                case SpellId.PenumbraMark: return (6, 0, ChestOf, 2);
                case SpellId.DarkEcho: return (4, 0, GroundAt, 2);
                case SpellId.UmbralFissure: return (4, ElementSettings.Shadow.AnguloFisura, Straight, 2);
                default: return (5, 0, ChestOf, 2);
            }
        }

        IEnumerator StartAttackBattle(Element e)
        {
            ClearStates();
            BattleRoster.Reset();
            Session.OpenMenu();
            yield return Wait(.1f);
            Session.OpenBattleLobby();
            BattleRoster.JoinKeyboard();
            BattleRoster.SetElement(0, e);
            BattleRoster.AddBot(Element.Fire);
            BattleRoster.AddBot(Element.Fire);
            BattleRoster.SetMap(ArenaMapId.Patio);
            BattleRoster.SetTeamMode(true);
            BattleRoster.Slots[0].Team = 0;
            BattleRoster.Slots[1].Team = 0;
            BattleRoster.Slots[2].Team = 1;
            Session.StartBattle();
            yield return Wait(.3f);
            var match = Match;
            yield return Until(() => match && match.State == RoundState.Fight, 6);
        }

        IEnumerator PressSlot(int slot)
        {
            if (slot == 0)
            {
                mouseState = mouseState.WithButton(MouseButton.Left);
                yield return Wait(.08f);
                mouseState = new MouseState { position = mouseState.position };
                yield return Wait(.05f);
            }
            else yield return KeyTap(slot == 1 ? Key.Q : Key.E);
        }

        /// <summary>Los cinco hechizos de una clase, uno a uno: equipar, colocar al rival, apuntar, lanzar con su tecla y anotar la vida.</summary>
        IEnumerator AttackClass(Element e)
        {
            lines.Add("== " + ElementSettings.Name(e) + ": cinco ataques contra un rival que no ataca ==");
            yield return StartAttackBattle(e);
            var me = InSlot(0);
            var ally = InSlot(1);
            var foe = InSlot(2);
            Lock(ally);
            Lock(foe);
            Check(me && ally && foe && me.Element == e && me.Brain is PlayerWizardInput && ally.Team == me.Team && foe.Team != me.Team,
                $"{ElementSettings.Name(e)}: tú con teclado y ratón, un aliado y un rival (bots quietos que no atacan)");
            var spells = SpellBook.ForElement(e);
            for (int i = 0; i < spells.Length; i++)
            {
                var id = spells[i];
                var info = SpellBook.Get(id);
                int slot = i % SpellBook.Slots;
                DuelMatch.ClearCombat(false);
                TimedEffect.ClearAll();
                yield return HealAll();
                DuelMatch.ClearCombat(false);
                me.Kit.Trio = SpellBook.SetSlot(e, null, slot, i);
                var (distance, angle, aim, wait) = AttackSetup(id);
                Vector3 toFoe = Quaternion.Euler(0, angle, 0) * Vector3.forward;
                Vector3 foePos = AttackOrigin + toFoe * distance;
                Vector3 side = new Vector3(toFoe.z, 0, -toFoe.x);
                Place(me, AttackOrigin, Vector3.forward);
                Place(foe, foePos, -toFoe);
                // El aliado, junto al rival (dentro de las áreas, en las líneas y al lado del objetivo): debe salir intacto.
                Vector3 allyPos = id == SpellId.UmbralFissure ? AttackOrigin + Quaternion.Euler(0, -angle, 0) * Vector3.forward * distance
                    : distance < 1.2f ? foePos + side * 1.3f : foePos + side * 1.05f;
                Place(ally, allyPos, -toFoe);
                Physics.SyncTransforms();
                AimAt(aim(Ground(AttackOrigin), Ground(foePos)));
                yield return null;
                yield return null;
                yield return null;
                int before = foe.Health, casts = me.TotalCasts;
                Check(before == Max && me.Kit.SlotSpell(slot) == id && me.SlotWait(slot) <= 0, $"{info.Name}: equipado en el botón {slot + 1} ({ArenaHud.KeyLabel(slot, false)}), rival a {distance:0.0} m con {before} de vida");
                yield return PressSlot(slot);
                Check(me.TotalCasts == casts + 1 && me.SlotWait(slot) > 0, $"  se lanza con {ArenaHud.KeyLabel(slot, false)} y empieza su recarga ({info.Cooldown():0.0#} s)");
                float end = Time.realtimeSinceStartup + wait;
                while (Time.realtimeSinceStartup < end && foe.Health == before) yield return null;
                yield return Wait(.35f);
                int after = foe.Health;
                attackRows.Add((e, id, slot, before, after, distance));
                Check(after < before && ally.Health == Max && me.Health == Max,
                    $"  {info.Name}: vida del rival {before} → {after} ({before - after} de daño); aliado {ally.Health}/{Max}; tú {me.Health}/{Max}");
            }
            // La esquiva sigue disponible con los tres hechizos en recarga.
            DuelMatch.ClearCombat(false);
            TimedEffect.ClearAll();
            yield return HealAll();
            me.Kit.Trio = null;
            Place(me, AttackOrigin, Vector3.forward);
            Place(foe, AttackOrigin + Vector3.forward * 5, Vector3.back);
            Place(ally, new Vector3(-6, 0, -4), Vector3.forward);
            AimAt(foe.transform.position + Vector3.up * ArenaWorld.ShotHeight);
            yield return null;
            // El botón 1 (el de recarga más corta) el último, para comprobar con los tres recargando a la vez.
            for (int s = SpellBook.Slots - 1; s >= 0; s--) { AimAt(me.Kit.SlotInfo(s).Aim == SpellAim.Ground ? foe.transform.position : foe.transform.position + Vector3.up * ArenaWorld.ShotHeight); yield return null; yield return PressSlot(s); }
            bool allWaiting = Enumerable.Range(0, 3).All(s => me.SlotWait(s) > 0);
            int dodges = 0;
            keyState = new KeyboardState(Key.Space, Key.A);
            for (int f = 0; f < 10 && !me.IsDodging; f++) yield return null;
            dodges = me.IsDodging ? 1 : 0;
            keyState = default;
            Check(allWaiting && dodges == 1 && me.DashWait > 0, $"{ElementSettings.Name(e)}: con los tres hechizos recargando ({SpellBook.TrioName(e, null)}), Espacio esquiva igual");
            // Limpieza al terminar la ronda: los cinco ataques en la arena y se fuerza el final.
            yield return Wait(.6f);
            DuelMatch.ClearCombat(false);
            yield return HealAll();
            Place(me, AttackOrigin, Vector3.forward);
            Place(foe, AttackOrigin + Vector3.forward * 4, Vector3.back);
            foreach (var id in spells) me.Kit.CastForTest(id, me, AttackOrigin + new Vector3(UnityEngine.Random.Range(-1.5f, 1.5f), 0, UnityEngine.Random.Range(2.5f, 4.5f)));
            yield return Wait(.15f);
            int live = TimedEffect.All.Count + MagicProjectile.Active.Count + AirBlade.Active.Count;
            var match = Match;
            yield return ForceTeamWin(me.Look.TeamIndex);
            yield return Until(() => match.CanRematch, 5);
            yield return KeyTap(Key.Enter);
            yield return Wait(.35f);
            bool clean = TimedEffect.All.Count == 0 && SpellBolt.Active.Count == 0 && SpellTarget.Live.Count == 0 && MagicProjectile.Active.Count == 0 && AirBlade.Active.Count == 0 &&
                         ArenaWorld.Wizards.All(w => !w || w.Health == Max && !w.IsRooted && !w.HasThorn && !w.IsMarked && !w.IsSlowed);
            Check(match.Round == 2 && clean, $"{ElementSettings.Name(e)}: había {live} efectos en la arena al terminar la ronda; la siguiente empieza limpia");
        }

        IEnumerator AttackSummary()
        {
            lines.Add("== Resumen: 40 de 40 ==");
            int ok = attackRows.Count(r => r.after < r.before);
            foreach (var r in attackRows)
                lines.Add($"  TABLA | {ElementSettings.Name(r.e)} | {SpellBook.Get(r.id).Name} | botón {r.slot + 1} ({ArenaHud.KeyLabel(r.slot, false)}) | {r.distance:0.0} m | {r.before} → {r.after} | {r.before - r.after}");
            Check(attackRows.Count == 40 && ok == 40, $"{ok} de {attackRows.Count} hechizos quitan vida con un solo lanzamiento a un rival que no ataca");
            yield break;
        }

        // ---------- Arena de entrenamiento: los 40 contra el muñeco de práctica ----------

        IEnumerator TrainingDummies()
        {
            lines.Add("== Arena de entrenamiento: los 40 ataques contra el muñeco central (objetivo de práctica) ==");
            int ok = 0;
            var misses = new List<string>();
            foreach (var e in ArenaSession.Selectable)
            {
                ClearStates();
                ArenaWorld.ChosenElements[0] = e;
                ArenaWorld.ChosenTrios[0] = null;
                Session.ChooseMode(ArenaMode.Training);
                yield return Wait(.4f);
                var me = ArenaWorld.Player;
                var dummy = PracticeTarget.All.FirstOrDefault(t => t && !t.Hostile && Mathf.Abs(t.transform.position.x) < .1f);
                Check(me && me.Element == e && dummy, $"Entrenamiento con {ElementSettings.Name(e)}: muñeco central en su sitio");
                var spells = SpellBook.ForElement(e);
                for (int i = 0; i < spells.Length; i++)
                {
                    var id = spells[i];
                    int slot = i % SpellBook.Slots;
                    DuelMatch.ClearCombat(false);
                    TimedEffect.ClearAll();
                    yield return Until(() => dummy.Alive, 4);
                    dummy.Restore();
                    me.Kit.Trio = SpellBook.SetSlot(e, null, slot, i);
                    var (distance, angle, aim, wait) = AttackSetup(id);
                    Vector3 toFoe = Quaternion.Euler(0, angle, 0) * Vector3.forward;
                    Vector3 foePos = Ground(dummy.transform.position);
                    // El cuerpo del muñeco es algo más ancho que el de un mago: los golpes cercanos van un poco más lejos.
                    float extra = distance < 2.2f ? .2f : 0;
                    Vector3 mePos = foePos - toFoe * (distance + extra);
                    me.ResetForRound(mePos, toFoe);
                    Physics.SyncTransforms();
                    AimAt(aim(mePos, foePos));
                    yield return null;
                    yield return null;
                    yield return null;
                    int before = dummy.Health;
                    yield return PressSlot(slot);
                    float end = Time.realtimeSinceStartup + wait;
                    while (Time.realtimeSinceStartup < end && dummy.Alive && dummy.Health == before) yield return null;
                    int after = dummy.Alive ? dummy.Health : 0;
                    if (after < before) ok++;
                    else misses.Add(SpellBook.Get(id).Name);
                    Note($"  {ElementSettings.Name(e)} · {SpellBook.Get(id).Name}: muñeco {before} → {after}");
                }
            }
            Check(ok == 40, $"En la arena de entrenamiento, {ok} de 40 ataques dañan al muñeco de práctica" + (misses.Count > 0 ? " (sin daño: " + string.Join(", ", misses) + ")" : ""));
        }

        // ---------- Duelo con el trío recomendado de Hielo ----------

        IEnumerator IceDuel()
        {
            lines.Add("== Duelo con el trío recomendado de Hielo (tú, con teclado y ratón) contra el mago de fuego de la computadora ==");
            ClearStates();
            ArenaWorld.ChosenElements[0] = Element.Ice;
            ArenaWorld.ChosenTrios[0] = null;
            Session.ChooseMode(ArenaMode.Duel);
            yield return Wait(.3f);
            var match = Match;
            yield return Until(() => match && match.State == RoundState.Fight, 6);
            var me = ArenaWorld.Player;
            var rival = ArenaWorld.Rival;
            Check(me.Element == Element.Ice && me.Kit.SlotSpell(0) == SpellId.IceShard && me.Kit.SlotSpell(1) == SpellId.GlacialRidge && me.Kit.SlotSpell(2) == SpellId.IceDisc,
                "Trío recomendado de Hielo: Esquirla de hielo (clic) · Cresta glacial (Q) · Disco de hielo (E)");
            int ridgeHits = GlacialRidge.Hits, discHits = IceDisc.Hits;
            var casts = new int[3];
            var dealt = new int[3];
            float start = Time.realtimeSinceStartup, nextCast = 0;
            int turn = 0;
            bool shot = false;
            while (match.State == RoundState.Fight && Time.realtimeSinceStartup - start < 90)
            {
                if (!me || me.IsDead || !rival || rival.IsDead) { yield return null; continue; }
                Vector3 to = Ground(rival.transform.position - me.transform.position);
                float d = to.magnitude;
                // Distancia de 4 a 7 m, moviéndose de lado; esquiva un proyectil que llega de frente.
                var held = new List<Key>();
                if (d > 7) held.Add(to.z > 0 ? Key.W : Key.S);
                else if (d < 4) held.Add(to.z > 0 ? Key.S : Key.W);
                held.Add((Time.realtimeSinceStartup - start) % 3 < 1.5f ? Key.A : Key.D);
                var threat = MagicProjectile.Active.FirstOrDefault(p => p && !p.Spent && p.Team != me.Team && Vector3.Dot(Ground(me.transform.position - p.transform.position), p.Direction) > 0 && (Ground(me.transform.position) - Ground(p.transform.position)).magnitude < 2.2f);
                if (threat && me.DashWait <= 0) held.Add(Key.Space);
                keyState = new KeyboardState(held.ToArray());
                AimAt(rival.transform.position + Vector3.up * ArenaWorld.ShotHeight);
                if (Time.realtimeSinceStartup >= nextCast)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        int s = (turn + k) % 3;
                        if (me.SlotWait(s) > 0) continue;
                        int hp = rival.Health;
                        int before = me.TotalCasts;
                        yield return PressSlot(s);
                        if (me.TotalCasts > before) { casts[s]++; turn = s + 1; }
                        yield return Wait(.45f);
                        if (rival) dealt[s] += Mathf.Max(0, hp - rival.Health);
                        break;
                    }
                    nextCast = Time.realtimeSinceStartup + .2f;
                }
                if (!shot && Time.realtimeSinceStartup - start > 6) { shot = true; yield return Shot("30-duelo-hielo"); }
                yield return null;
            }
            keyState = default;
            string result = match.State == RoundState.Over ? (rival.IsDead && !me.IsDead ? "ganas tú" : me.IsDead && !rival.IsDead ? "gana el rival" : "empate") : "sin terminar en 90 s";
            Note($"Resultado: {result} · tu vida {Mathf.Max(0, me.Health)} · vida del rival {Mathf.Max(0, rival.Health)} · {Time.realtimeSinceStartup - start:0} s");
            for (int s = 0; s < 3; s++) Note($"  {SpellBook.Get(me.Kit.SlotSpell(s)).Name}: {casts[s]} lanzamientos · {dealt[s]} de daño observado justo después");
            Note($"  Impactos registrados: Cresta glacial {GlacialRidge.Hits - ridgeHits} · Disco de hielo {IceDisc.Hits - discHits}");
            Check(casts.All(c => c >= 2) && dealt.Count(x => x > 0) >= 2 && Wizard.MaxHealth - Mathf.Max(0, rival.Health) > 0,
                "Duelo jugado con los tres hechizos de Hielo (cada uno al menos dos veces) y al menos dos de ellos quitan vida al rival");
            yield return Shot("31-duelo-hielo-final");
        }

        // ---------- Copa 3 contra 3 con las clases rediseñadas ----------

        IEnumerator AttackCup()
        {
            lines.Add("== Copa 3 contra 3 con las clases rediseñadas (Hielo, Agua, Viento, Tierra, Naturaleza y Sombra) ==");
            SpellStats.Reset();
            DuelAI.DecisionCounts.Clear();
            DuelAI.Log.Clear();
            ClearStates();
            BattleRoster.Reset();
            Session.OpenMenu();
            yield return Wait(.1f);
            Session.OpenBattleLobby();
            BattleRoster.JoinKeyboard();
            BattleRoster.SetElement(0, Element.Ice);
            foreach (var el in new[] { Element.Water, Element.Wind, Element.Earth, Element.Nature, Element.Shadow }) BattleRoster.AddBot(el);
            // Tríos con más ataques nuevos que los recomendados en tres bots.
            BattleRoster.Slots[1].Trio = new[] { 3, 1, 2 };  // Agua: burbuja de presión, géiser, corriente
            BattleRoster.Slots[3].Trio = new[] { 1, 3, 0 };  // Tierra: estaca, martillo, guijarro
            BattleRoster.Slots[4].Trio = new[] { 2, 1, 3 };  // Naturaleza: flor carnívora, latigazo, vaina
            BattleRoster.SetTeamMode(true);
            BattleRoster.ToggleFormat();
            while (BattleRoster.CupGoal != 2) BattleRoster.CycleGoal();
            BattleRoster.SetRotateMaps(true);
            Check(BattleRoster.Count == 6 && BattleRoster.Humans == 1 && BattleRoster.KeyboardSlot == 0 && BattleRoster.IsCup && BattleRoster.TeamMode && BattleRoster.TeamSize(0) == 3 && BattleRoster.TeamSize(1) == 3,
                "Copa por equipos 3 contra 3 (seis participantes, una sola persona con teclado), meta 2, arenas alternas");
            Session.StartBattle();
            yield return Wait(.3f);
            var me = ArenaWorld.Player;
            var maps = new List<ArenaMapId>();
            var equippedNew = ArenaWorld.Wizards.Where(w => w && w.Brain is DuelAI).SelectMany(w => Enumerable.Range(0, 3).Select(s => w.Kit.SlotSpell(s)))
                .Where(id => !new[] { Element.Fire, Element.Lightning }.Contains(SpellBook.Get(id).Element) && (id >= SpellId.GlacialRidge || id == SpellId.Undertow || id == SpellId.SeedPod)).Distinct().ToList();
            int rounds = 0;
            for (int round = 1; round <= 5; round++)
            {
                var match = Match;
                yield return Until(() => match.State == RoundState.Fight, 6);
                maps.Add(ArenaMaps.Current);
                rounds++;
                if (me && !me.IsDead) me.Teleport(new Vector3(-9.6f, 0, 7.6f));
                Time.timeScale = 4;
                float start = Time.realtimeSinceStartup, gameStart = Time.time;
                bool shot = false;
                while (match.State == RoundState.Fight && Time.realtimeSinceStartup - start < 45)
                {
                    if (!shot && round <= 2 && Time.time - gameStart > 7 && match.AliveCount >= 4)
                    {
                        shot = true;
                        Time.timeScale = 1;
                        yield return Wait(.15f);
                        yield return Shot("4" + round + "-copa-3v3-" + ArenaMaps.Def.Short.ToLowerInvariant());
                        Time.timeScale = 4;
                    }
                    yield return null;
                }
                Time.timeScale = 1;
                if (match.State == RoundState.Fight)
                {
                    int weaker = ArenaWorld.Wizards.Where(w => w && !w.IsDead && w.Look.TeamIndex == 0).Sum(w => w.Health) < ArenaWorld.Wizards.Where(w => w && !w.IsDead && w.Look.TeamIndex == 1).Sum(w => w.Health) ? 0 : 1;
                    Note($"Ronda {round}: sin ganador en 45 s reales (×4); se da por ganado al equipo con más vida");
                    yield return ForceTeamWin(1 - weaker);
                }
                yield return Wait(1f);
                Note($"Ronda {round} en {ArenaMaps.Name(maps.Last())}: {(match.Draw ? "empate" : "gana " + BattleRoster.TeamTag(match.WinnerTeam))} · marcador {match.TeamWins[0]}-{match.TeamWins[1]}");
                if (match.CupOver) break;
                yield return Until(() => match.CanRematch, 5);
                yield return KeyTap(Key.Enter);
                yield return Wait(.4f);
                Check(TimedEffect.All.Count == 0 && SpellBolt.Active.Count == 0 && SpellTarget.Live.Count == 0 && ArenaWorld.Wizards.All(w => !w || w.Health == Max && !w.IsRooted && !w.IsMarked && !w.HasThorn),
                    $"Ronda {round + 1}: empieza sin ataques de la anterior y con todos a plena vida");
            }
            Check(Match.CupOver && rounds >= 2 && maps.Distinct().Count() == 2, $"La copa termina con campeón tras {rounds} rondas, alternando las dos arenas");
            Note("Hechizos lanzados por los bots: " + string.Join(" · ", SpellStats.ByBots.OrderByDescending(p => p.Value).Select(p => SpellBook.Get(p.Key).Name + " ×" + p.Value)));
            Note("Decisiones observadas: " + string.Join(" · ", DuelAI.DecisionCounts.OrderByDescending(p => p.Value).Take(36).Select(p => p.Key + " ×" + p.Value)));
            foreach (var entry in DuelAI.Log.Take(20)) Note("    " + entry);
            int used = equippedNew.Count(id => SpellStats.Bots(id) > 0);
            Note("Ataques nuevos o cambiados que llevaban los bots: " + string.Join(", ", equippedNew.Select(id => SpellBook.Get(id).Name + (SpellStats.Bots(id) > 0 ? "" : " (sin usar)"))));
            Check(used >= equippedNew.Count - 2, $"Los bots usan {used} de los {equippedNew.Count} ataques nuevos o cambiados que llevan");
            Check(ArenaWorld.Wizards.Where(w => w && w.Brain is DuelAI).All(w => Enumerable.Range(0, 3).Count(k => SpellStats.Bots(w.Kit.SlotSpell(k)) > 0) >= 2), "Cada bot usa al menos dos de sus tres botones");
        }

    }
}
