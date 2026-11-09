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
    /// Pruebas de la etapa 8 (se lanzan con <c>-magicwars-spelltest</c> o desde el menú del editor): equipar hechizos con teclado y mando;
    /// dos personas de Viento con parejas distintas (ronda y revancha); situaciones preparadas de los quince hechizos; reglas de aliados;
    /// limpieza entre rondas; rondas reales observadas con todas las clases (decisiones de los bots y capturas de las dos arenas);
    /// y la copa con Viento y Rayo (búmeran, desvío, cadena cortada por una columna, empate, reconexión y limpieza).
    /// </summary>
    public sealed partial class BattleAutoPilot
    {
        /// <summary>
        /// Batería de la etapa 8 (tríos, tercer botón, remolino, paso, armadura, corriente…): se ejecuta con el equipo anterior
        /// (<see cref="SpellBook.Legacy"/>) porque varios de sus hechizos se retiraron en la etapa de ataque. Los ataques actuales los
        /// comprueban las baterías de ataque y del catálogo.
        /// </summary>
        Func<IEnumerator>[] SpellSteps() => new Func<IEnumerator>[] { LegacyOn, EquipInClassSelect, TwoWindPlayers, PreparedSpells, AllyRules, PreparedBotDecisions, ObservedSpellRounds, CupWindLightning, LegacyOff };

        IEnumerator LegacyOn() { SpellBook.Legacy = true; lines.Add("(Con el equipo anterior a la etapa de ataque: remolino, paso de vendaval, armadura, muro y charco)"); yield break; }
        IEnumerator LegacyOff() { SpellBook.Legacy = false; yield break; }

        /// <summary>Aparta a los magos que no participan en una situación preparada (lejos de la línea de tiro).</summary>
        void Park(IEnumerable<Wizard> keep)
        {
            var spots = new[] { new Vector3(-9.6f, 0, 4.6f), new Vector3(-6, 0, 7.9f), new Vector3(6, 0, 7.9f), new Vector3(9.6f, 0, 4.6f), new Vector3(0, 0, 8.1f) };
            int i = 0;
            foreach (var w in ArenaWorld.Wizards.Where(w => w && !keep.Contains(w))) Place(w, spots[i++ % spots.Length], Vector3.back);
        }

        static void Lock(Wizard w) { if (w && w.Brain is DuelAI ai) { ai.Hold = true; ai.GoTo = null; } }
        static void Release(Wizard w) { if (w && w.Brain is DuelAI ai) { ai.Hold = false; ai.GoTo = null; } }
        void Place(Wizard w, Vector3 p, Vector3 face)
        {
            w.Teleport(p);
            Lock(w);
            w.SetTarget(p + face * 3);
            // El mago de teclado apunta con el ratón: se coloca el ratón virtual en el punto al que debe mirar.
            if (w.Brain is PlayerWizardInput input && !input.UsesGamepad && Camera.main)
                mouseState = new MouseState { position = Camera.main.WorldToScreenPoint(p + face * 3 + Vector3.up * ArenaWorld.ShotHeight) };
        }

        IEnumerator HealAll()
        {
            yield return Wait(.6f); // protección tras un golpe
            foreach (var w in ArenaWorld.Wizards.Where(w => w && !w.IsDead)) w.ResetForRound(w.transform.position, w.AimDirection);
            foreach (var w in ArenaWorld.Wizards.Where(w => w)) Lock(w);
            yield return null;
        }

        IEnumerator EquipInClassSelect()
        {
            lines.Add("== 1. Elegir clase y equipar hechizos (teclado y mando) ==");
            ClearStates();
            Session.OpenMenu();
            yield return Wait(.15f);
            yield return KeyTap(Key.Digit1);
            Check(Session.ClassSelectOpen && ArenaSession.Selectable.Length == 8, "La elección de clase ofrece ocho clases");
            for (int i = 0; i < 3; i++) yield return KeyTap(Key.D);
            Check(Session.ClassSelection == Element.Wind && SpellBook.SlotSpell(Element.Wind, Session.ClassTrio, 0) == SpellId.AirBlade && SpellBook.SlotSpell(Element.Wind, Session.ClassTrio, 1) == SpellId.Whirlwind
                  && SpellBook.SlotSpell(Element.Wind, Session.ClassTrio, 2) == SpellId.GaleStep && Session.ClassEditSlot == 0,
                "Viento resaltado con su trío recomendado: Cuchilla de aire (1) + Remolino (2) + Paso de vendaval (3), editando el botón 1");
            if (HudDrawn) Check(ArenaHud.ScreenRects.ContainsKey("clase.hueco.2") && ArenaHud.ScreenRects.ContainsKey("clase.hechizo." + (SpellBook.Count(Element.Wind) - 1)) && ArenaHud.ScreenRects.ContainsKey("clase.recomendado"),
                "La pantalla muestra los tres huecos, todos los hechizos de la clase y el botón del trío recomendado");
            yield return Shot("01-elegir-viento");
            yield return KeyTap(Key.C);
            Check(SpellBook.SlotSpell(Element.Wind, Session.ClassTrio, 0) == SpellId.GaleStep && SpellBook.SlotSpell(Element.Wind, Session.ClassTrio, 2) == SpellId.AirBlade,
                "C: el botón 1 pasa a Paso de vendaval y la Cuchilla (que ya iba en el 3) se cambia de sitio");
            yield return KeyTap(Key.H);
            Check(SpellBook.IsDefault(Element.Wind, Session.ClassTrio), "H: vuelve al trío recomendado");
            yield return KeyTap(Key.C);
            yield return KeyTap(Key.Tab);
            Check(Session.ClassEditSlot == 1, "Tab: pasa a editar el botón 2");
            var chosen = (int[])SpellBook.Normalize(Element.Wind, Session.ClassTrio).Clone();
            yield return KeyTap(Key.Enter);
            yield return Wait(.3f);
            var me = ArenaWorld.Player;
            Check(ArenaWorld.Mode == ArenaMode.Training && me.Element == Element.Wind && me.Kit is WindSpells && me.Kit.SlotSpell(0) == SpellId.GaleStep && me.Kit.SlotSpell(1) == SpellId.Whirlwind && me.Kit.SlotSpell(2) == SpellId.AirBlade
                  && me.Kit.PrimaryName == "Paso de vendaval" && me.Kit.TertiaryName == "Cuchilla de aire" && System.Linq.Enumerable.SequenceEqual(me.Kit.Loadout, chosen),
                "Enter: entrenamiento de Viento con ese trío en sus botones (Paso · Remolino · Cuchilla)");
            int blades = AirBlade.Thrown;
            keyState = new KeyboardState(Key.E);
            yield return Wait(.12f);
            keyState = default;
            Check(AirBlade.Thrown == blades + 1 && me.TertiaryWait > 0 && me.PrimaryWait == 0 && me.SecondaryWait == 0, "E: lanza el tercer hechizo (Cuchilla); solo se recarga ese botón");
            Check(me.DashWait == 0, "La esquiva no depende de los hechizos: sigue lista");
            // Pausa: los tres hechizos con sus teclas y la esquiva aparte.
            yield return KeyTap(Key.Escape);
            Check(Session.Paused, "Esc: pausa");
            if (HudDrawn) { yield return Wait(.1f); Check(ArenaHud.ScreenRects.ContainsKey("pausa.trio.1"), "La pausa muestra los tres hechizos equipados con sus teclas y la esquiva aparte"); }
            yield return Shot("02a-pausa-tres-hechizos");
            yield return KeyTap(Key.Escape);
            Check(!Session.Paused, "Esc: sigue el entrenamiento");
            yield return Wait(.6f);
            // Con el mando: rayo y el stick derecho cambia el hechizo del botón que se edita.
            Session.OpenMenu();
            yield return Wait(.15f);
            yield return PadTap(0, GamepadButton.South);
            Check(Session.ClassSelectOpen && LocalPlayers.SoloPad == pads[0], "A en el menú abre la elección con el mando");
            for (int i = 0; i < 6 && Session.ClassSelection != Element.Lightning; i++) yield return PadTap(0, GamepadButton.DpadRight);
            padStates[0] = new GamepadState { rightStick = Vector2.right };
            yield return Wait(.1f);
            padStates[0] = default;
            yield return Wait(.1f);
            Check(Session.ClassSelection == Element.Lightning && SpellBook.SlotSpell(Element.Lightning, Session.ClassTrio, 0) == SpellId.ChainLightning && SpellBook.SlotSpell(Element.Lightning, Session.ClassTrio, 1) == SpellId.Spark,
                "Mando: Rayo y stick derecho ► pone la Descarga en el botón 1 (la Chispa pasa al 2)");
            yield return PadTap(0, GamepadButton.DpadDown);
            yield return PadTap(0, GamepadButton.DpadDown);
            Check(Session.ClassEditSlot == 2, "Cruceta ▼ dos veces: edita el botón 3 (RB)");
            yield return Shot("02-elegir-rayo-mando");
            yield return PadTap(0, GamepadButton.North);
            Check(SpellBook.IsDefault(Element.Lightning, Session.ClassTrio), "Y: vuelve al trío recomendado");
            padStates[0] = new GamepadState { rightStick = Vector2.left };
            yield return Wait(.1f);
            padStates[0] = default;
            yield return Wait(.1f);
            yield return PadTap(0, GamepadButton.South);
            yield return Wait(.3f);
            Check(ArenaWorld.Player.Element == Element.Lightning && ArenaWorld.Player.Kit.SlotSpell(0) == SpellId.Spark && ArenaWorld.Player.Kit.SlotSpell(1) == SpellId.StormBeacon && ArenaWorld.Player.Kit.SlotSpell(2) == SpellId.ChainLightning,
                "A: entrenamiento de Rayo con el trío elegido (stick ◄ en el botón 3: la Descarga pasa al 3 y la Baliza al 2)");
            LocalPlayers.SoloUsesPad = false;
            LocalPlayers.SoloPad = null;
            // Las clases originales empiezan con sus dos hechizos de siempre en los botones 1 y 2.
            foreach (var e in new[] { Element.Fire, Element.Ice, Element.Water })
                Check(SpellBook.SlotSpell(e, null, 0) == SpellBook.ForElement(e)[0] && SpellBook.SlotSpell(e, null, 1) == SpellBook.ForElement(e)[1] && SpellBook.SlotSpell(e, null, 2) == SpellBook.ForElement(e)[2],
                    ElementSettings.Name(e) + " empieza con sus dos hechizos originales y el tercero de la etapa anterior");
            // Una configuración antigua de dos hechizos conserva los dos en su orden y se completa con un tercero válido.
            var old = SpellBook.FromPair(Element.Ice, 3); // pareja antigua: Armadura (principal) + Esquirla (secundario)
            Check(old[0] == 2 && old[1] == 0 && old[2] == 1 && SpellBook.Normalize(Element.Ice, old) == old, "Pareja antigua Armadura + Esquirla: se conserva en ese orden y se añade el Muro de hielo");
        }

        /// <summary>Dos personas eligen Viento con parejas distintas, juegan una ronda y piden revancha; todo se conserva y es independiente.</summary>
        IEnumerator TwoWindPlayers()
        {
            lines.Add("== 2. Dos personas de Viento con parejas distintas (teclado + mando) ==");
            yield return OpenBattleLobbyWithKeyboard();
            yield return KeyTap(Key.Space);
            yield return PadTap(0, GamepadButton.South);
            for (int i = 0; i < 3; i++) yield return KeyTap(Key.D);
            for (int i = 0; i < 3; i++) yield return PadTap(0, GamepadButton.DpadRight);
            // J1 (teclado): Tab y Z en el botón 2 → Cuchilla · Paso · Remolino. J2 (mando): stick ► en el botón 1 → Paso · Remolino · Cuchilla.
            yield return KeyTap(Key.Tab);
            yield return KeyTap(Key.Z);
            padStates[0] = new GamepadState { rightStick = Vector2.right };
            yield return Wait(.1f);
            padStates[0] = default;
            yield return Wait(.1f);
            var j1 = BattleRoster.Slots[0];
            var j2 = BattleRoster.Slots[1];
            SpellId S1(int s) => SpellBook.SlotSpell(Element.Wind, j1.Trio, s);
            SpellId S2(int s) => SpellBook.SlotSpell(Element.Wind, j2.Trio, s);
            Check(j1.Element == Element.Wind && j2.Element == Element.Wind
                  && S1(0) == SpellId.AirBlade && S1(1) == SpellId.GaleStep && S1(2) == SpellId.Whirlwind
                  && S2(0) == SpellId.GaleStep && S2(1) == SpellId.Whirlwind && S2(2) == SpellId.AirBlade,
                "Misma clase, tríos distintos: J1 (teclado) Cuchilla · Paso · Remolino; J2 (mando) Paso · Remolino · Cuchilla");
            if (HudDrawn) Check(ArenaHud.ScreenRects.ContainsKey("batalla.hechizo.0.2") && ArenaHud.ScreenRects.ContainsKey("batalla.hechizo.1.2"), "Cada lugar muestra sus tres hechizos equipados en el orden de los botones");
            yield return Shot("03-sala-dos-viento");
            yield return KeyTap(Key.Enter);
            yield return Wait(.3f);
            var match = Match;
            var a = InSlot(0);
            var b = InSlot(1);
            Check(a.Kit is WindSpells && b.Kit is WindSpells && a.Kit.SlotSpell(0) == SpellId.AirBlade && b.Kit.SlotSpell(0) == SpellId.GaleStep && b.Kit.SlotSpell(2) == SpellId.AirBlade, "La batalla empieza con los tríos elegidos");
            yield return Until(() => match.State == RoundState.Fight, 4);
            int blades = AirBlade.Thrown, whirls = Whirlwind.Casts, gusts = a.GustSteps;
            mouseState = new MouseState { position = Camera.main.WorldToScreenPoint(b.transform.position + Vector3.up * ArenaWorld.ShotHeight) }.WithButton(MouseButton.Left);
            yield return Wait(.12f);
            mouseState = default;
            Check(AirBlade.Thrown == blades + 1 && Math.Abs(a.PrimaryWait - ElementSettings.Wind.RecargaCuchilla) < .2f && b.PrimaryWait == 0 && b.SecondaryWait == 0 && b.TertiaryWait == 0,
                "Clic de J1: lanza su cuchilla; la recarga es solo suya");
            Vector3 before = a.transform.position;
            keyState = new KeyboardState(Key.Q, Key.D);
            yield return Wait(.12f);
            keyState = default;
            yield return Wait(.35f);
            Check(a.GustSteps == gusts + 1 && a.SecondaryWait > 0 && (Ground(a.transform.position) - Ground(before)).magnitude > 1.5f, $"Q de J1: paso de vendaval ({(Ground(a.transform.position) - Ground(before)).magnitude:0.0} m)");
            padStates[0] = new GamepadState { rightStick = Vector2.down, leftTrigger = 1 };
            yield return Wait(.12f);
            padStates[0] = default;
            yield return Wait(.12f);
            Check(Whirlwind.Casts == whirls + 1 && Whirlwind.Active.Any(w => w.Caster == b) && b.SecondaryWait > 0 && b.PrimaryWait == 0 && b.TertiaryWait == 0, "LT de J2: su remolino; solo se recarga su botón 2");
            int bGusts = b.GustSteps;
            padStates[0] = new GamepadState { leftStick = Vector2.left, rightTrigger = 1 };
            yield return Wait(.12f);
            padStates[0] = default;
            yield return Wait(.4f);
            Check(b.GustSteps == bGusts + 1 && b.PrimaryWait > 0, "RT de J2: su paso de vendaval (botón 1)");
            blades = AirBlade.Thrown;
            padStates[0] = new GamepadState { rightStick = Vector2.down }.WithButton(GamepadButton.RightShoulder);
            yield return Wait(.12f);
            padStates[0] = default;
            Check(AirBlade.Thrown == blades + 1 && AirBlade.Active.Any(x => x.Caster == b) && b.TertiaryWait > 0, "RB de J2 mientras apunta con el stick derecho: su cuchilla (botón 3)");
            Check(b.PrimaryWait > 0 && b.SecondaryWait > 0 && b.TertiaryWait > 0 && b.DashWait == 0, "J2 tiene los tres hechizos recargando y la esquiva lista");
            Vector3 beforeDash = b.transform.position;
            padStates[0] = new GamepadState { leftStick = Vector2.right }.WithButton(GamepadButton.South);
            yield return Wait(.12f);
            padStates[0] = default;
            yield return Wait(.3f);
            Check(b.DashWait > 0 && (Ground(b.transform.position) - Ground(beforeDash)).magnitude > 1, $"A de J2: esquiva aunque los tres hechizos estén recargando ({(Ground(b.transform.position) - Ground(beforeDash)).magnitude:0.0} m)");
            whirls = Whirlwind.Casts;
            keyState = new KeyboardState(Key.E);
            yield return Wait(.12f);
            keyState = default;
            Check(Whirlwind.Casts == whirls + 1 && Whirlwind.Active.Any(w => w.Caster == a) && a.TertiaryWait > 0, "E de J1: su remolino (botón 3)");
            yield return Shot("04-dos-viento-combate");
            yield return Kill(b);
            yield return Wait(1f);
            Check(match.State == RoundState.Over && match.Winner == a, "Ronda para J1");
            yield return KeyTap(Key.Enter);
            Check(match.Round == 2 && a.Kit.SlotSpell(0) == SpellId.AirBlade && a.Kit.SlotSpell(1) == SpellId.GaleStep && a.Kit.SlotSpell(2) == SpellId.Whirlwind
                  && b.Kit.SlotSpell(0) == SpellId.GaleStep && b.Kit.SlotSpell(1) == SpellId.Whirlwind && b.Kit.SlotSpell(2) == SpellId.AirBlade
                  && !((PlayerWizardInput)a.Brain).UsesGamepad && ((PlayerWizardInput)b.Brain).AssignedPad == pads[0] && a.PrimaryWait == 0 && b.PrimaryWait == 0 && b.TertiaryWait == 0 && b.DashWait == 0 && SpellEffects.Count == 0,
                "Revancha: cada uno conserva su dispositivo, botones y tríos; recargas a cero y sin efectos de la ronda anterior");
        }

        /// <summary>Situaciones preparadas para los nueve hechizos nuevos (y su relación con los de siempre).</summary>
        IEnumerator PreparedSpells()
        {
            lines.Add("== 3. Situaciones preparadas de los hechizos nuevos (Patio) ==");
            yield return StartPreparedBattle(ArenaMapId.Patio, 4, false, new[] { Element.Wind, Element.Fire, Element.Ice, Element.Lightning, Element.Water });
            var match = Match;
            yield return Until(() => match.State == RoundState.Fight, 4);
            var wind = InSlot(0); var fire = InSlot(1); var ice = InSlot(2); var bolt = InSlot(3); var water = InSlot(4);
            foreach (var w in ArenaWorld.Wizards) Lock(w);
            SpellEffects.ResetStats();
            var F = ElementSettings.Fire; var I = ElementSettings.Ice; var A = ElementSettings.Water; var V = ElementSettings.Wind; var R = ElementSettings.Lightning;

            // Abanico de brasas: dos rivales en el cono, un impacto cada uno aunque les alcancen varias brasas.
            Park(new[] { fire, water, ice });
            Place(fire, new Vector3(0, 0, -6), Vector3.forward);
            Place(water, new Vector3(0, 0, -3.6f), Vector3.back);
            Place(ice, new Vector3(1f, 0, -3.7f), Vector3.back);
            yield return HealAll();
            int skips = MagicProjectile.GroupSkips;
            fire.Kit.CastForTest(SpellId.EmberFan, fire, Vector3.zero);
            yield return Wait(.5f);
            Check(water.Health == Wizard.MaxHealth - F.DanoAbanico && ice.Health == Wizard.MaxHealth - F.DanoAbanico && MagicProjectile.GroupSkips > skips,
                $"Abanico: dos rivales en el cono, {F.DanoAbanico} de daño cada uno (un solo impacto; las demás brasas que los tocaron los atravesaron sin dañar: {MagicProjectile.GroupSkips - skips} contactos repetidos)");
            yield return Shot("05-abanico");

            // Armadura de escarcha: absorbe parte del siguiente golpe y se rompe; si nadie la golpea, caduca.
            yield return HealAll();
            Park(new[] { ice });
            Place(ice, new Vector3(0, 0, -2.5f), Vector3.back);
            ice.Kit.CastForTest(SpellId.FrostArmor, ice, Vector3.zero);
            Check(ice.HasFrostArmor && ice.transform.Find("Armadura de escarcha") && ice.transform.Find("Armadura de escarcha").gameObject.activeSelf, "Armadura: aparece (placas de escarcha visibles alrededor del mago)");
            yield return Shot("06-armadura");
            MagicProjectile.Launch(ProjectileKind.Fireball, new Vector3(0, ArenaWorld.ShotHeight, -6), Vector3.forward, fire.Team, null, 0, fire.Look);
            yield return Wait(.5f);
            int expected = F.DanoBola - Mathf.RoundToInt(F.DanoBola * I.AbsorcionArmadura);
            Check(!ice.HasFrostArmor && ice.ArmorsBroken == 1 && ice.Health == Wizard.MaxHealth - expected, $"Armadura: la bola de fuego hace {expected} en lugar de {F.DanoBola} y la armadura se rompe");
            ice.Kit.CastForTest(SpellId.FrostArmor, ice, Vector3.zero);
            yield return Wait(I.DuracionArmadura + .2f);
            Check(!ice.HasFrostArmor && ice.ArmorsExpired == 1, "Armadura: si nadie golpea, caduca al cabo de " + I.DuracionArmadura + " s");

            // Corriente de retorno: arrastra al rival hacia el punto; hacia un charco; y una columna detiene el arrastre.
            yield return HealAll();
            Park(new[] { water, fire });
            Place(water, new Vector3(-1, 0, -6.5f), Vector3.forward);
            Place(fire, new Vector3(2.8f, 0, -4), Vector3.back);
            water.Kit.CastForTest(SpellId.Undertow, water, new Vector3(0, 0, -4));
            yield return Wait(.6f);
            Check(fire.PullsReceived == 1 && (Ground(fire.transform.position) - new Vector3(0, 0, -4)).magnitude < 1, $"Corriente: arrastra al rival al punto marcado (queda a {(Ground(fire.transform.position) - new Vector3(0, 0, -4)).magnitude:0.0} m)");
            yield return Shot("07-corriente");
            var puddle = WaterPuddle.Cast(new Vector3(2.5f, 0, -5.5f), water);
            Place(fire, new Vector3(-.5f, 0, -5.5f), Vector3.back);
            water.Kit.CastForTest(SpellId.Undertow, water, new Vector3(2.5f, 0, -5.5f));
            yield return Wait(.6f);
            Check(WaterPuddle.At(fire.transform.position) == puddle, "Corriente: atrae al rival hasta dentro de un charco");
            Place(fire, new Vector3(-5.7f, 0, -1), Vector3.forward);
            int stopped = fire.PushesStopped;
            water.Kit.CastForTest(SpellId.Undertow, water, new Vector3(-2.4f, 0, -1));
            yield return Wait(.6f);
            Check(fire.PushesStopped == stopped + 1 && fire.transform.position.x < -5.1f, $"Corriente: la base de la columna detiene el arrastre (se queda en x {fire.transform.position.x:0.0})");
            DuelMatch.ClearCombat(false);

            // Cuchilla de aire: ida y vuelta, un impacto en cada trayecto, y vuelve al lanzador.
            yield return HealAll();
            Park(new[] { wind, fire });
            Place(wind, new Vector3(0, 0, -6.5f), Vector3.forward);
            Place(fire, new Vector3(0, 0, -3.5f), Vector3.back);
            int returned = AirBlade.Returned;
            wind.Kit.CastForTest(SpellId.AirBlade, wind, Vector3.zero);
            var blade = AirBlade.Active.Last();
            bool sawReturn = false;
            for (float end = Time.realtimeSinceStartup + 2.5f; Time.realtimeSinceStartup < end && blade; ) { sawReturn |= blade.Returning; yield return null; }
            Check(sawReturn && AirBlade.Returned == returned + 1 && fire.Health == Wizard.MaxHealth - 2 * V.DanoCuchilla,
                $"Cuchilla: sale, vuelve al lanzador y golpea una vez a la ida y otra a la vuelta ({Wizard.MaxHealth - fire.Health} de daño)");
            yield return Shot("08-cuchilla");

            // Paso de vendaval: desplazamiento lateral; un obstáculo lo detiene.
            yield return HealAll();
            Place(wind, new Vector3(1, 0, -6), Vector3.forward);
            wind.Gust(Vector3.right, V.DistanciaPaso);
            yield return Wait(.5f);
            float moved = wind.transform.position.x - 1;
            Place(wind, new Vector3(-2.6f, 0, -1), Vector3.forward);
            wind.Gust(Vector3.left, V.DistanciaPaso);
            yield return Wait(.5f);
            Check(Mathf.Abs(moved - V.DistanciaPaso) < .4f && wind.transform.position.x > -3.0f, $"Paso de vendaval: {moved:0.0} m de lado en campo abierto; contra la base de una columna se detiene (x {wind.transform.position.x:0.0})");

            // Remolino: desvía un proyectil rival; deja pasar los del propio bando.
            yield return HealAll();
            Park(new[] { wind });
            Place(wind, new Vector3(0, 0, -3), Vector3.forward);
            wind.Kit.CastForTest(SpellId.Whirlwind, wind, new Vector3(0, 0, 0));
            var ball = MagicProjectile.Launch(ProjectileKind.Fireball, new Vector3(0, ArenaWorld.ShotHeight, 4), Vector3.back, fire.Team, null, 0, fire.Look);
            var own = MagicProjectile.Launch(ProjectileKind.IceShard, new Vector3(.6f, ArenaWorld.ShotHeight, -1.5f), Vector3.forward, wind.Team, null, 0, WizardLook.IcePlayer);
            yield return Wait(.6f);
            Check(ball.Deflections == 1 && own.Deflections == 0 && wind.Health == Wizard.MaxHealth, "Remolino: desvía la bola de fuego rival (no alcanza a quien está detrás) y deja pasar el disparo propio");
            yield return Shot("09-remolino");
            DuelMatch.ClearCombat(false);

            // Chispa: rápida y precisa.
            yield return HealAll();
            Park(new[] { bolt, fire });
            Place(bolt, new Vector3(0, 0, -6), Vector3.forward);
            Place(fire, new Vector3(0, 0, 5.5f), Vector3.back);
            float t0 = Time.time;
            bolt.Kit.CastForTest(SpellId.Spark, bolt, Vector3.zero);
            yield return Until(() => fire.Health < Wizard.MaxHealth, 1);
            Check(fire.Health == Wizard.MaxHealth - R.DanoChispa && Time.time - t0 < .5f, $"Chispa: alcanza a 11,5 m en {Time.time - t0:0.00} s");

            // Descarga en cadena: salta a un segundo rival cercano; una columna entre ellos corta el salto.
            yield return HealAll();
            Park(new[] { bolt, fire, water });
            Place(bolt, new Vector3(0, 0, -6), Vector3.forward);
            Place(fire, new Vector3(0, 0, -2.5f), Vector3.back);
            Place(water, new Vector3(2, 0, -1.8f), Vector3.back);
            yield return null;
            bolt.Kit.CastForTest(SpellId.ChainLightning, bolt, Vector3.zero);
            Check(fire.Health == Wizard.MaxHealth - R.DanoDescarga && water.Health == Wizard.MaxHealth - R.DanoSalto && ChainLightning.LastSecond == water, "Descarga: daña al primero y salta al segundo rival cercano");
            yield return Shot("10-descarga-salta");
            yield return HealAll();
            Park(new[] { bolt, fire, water });
            Place(bolt, new Vector3(-2.4f, 0, -5), Vector3.forward);
            Place(fire, new Vector3(-2.4f, 0, -1), Vector3.back);
            Place(water, new Vector3(-5.8f, 0, -1), Vector3.back);
            yield return null;
            int blocked = ChainLightning.JumpsBlocked;
            bolt.Kit.CastForTest(SpellId.ChainLightning, bolt, Vector3.zero);
            Check(fire.Health == Wizard.MaxHealth - R.DanoDescarga && water.Health == Wizard.MaxHealth && ChainLightning.JumpsBlocked == blocked + 1,
                "Descarga: una columna entre los dos rivales corta el salto (" + ChainLightning.LastResult + ")");
            yield return Shot("11-descarga-cortada");

            // Baliza de tormenta: aviso visible y audible; quien se queda recibe el daño; quien sale a tiempo, no.
            yield return HealAll();
            Park(new[] { bolt, fire, water });
            Place(bolt, new Vector3(0, 0, -7), Vector3.forward);
            Place(fire, new Vector3(-2, 0, -3), Vector3.back);
            Place(water, new Vector3(2, 0, -3), Vector3.back);
            int beeps = StormBeacon.Beeps;
            bolt.Kit.CastForTest(SpellId.StormBeacon, bolt, new Vector3(-2, 0, -3));
            bolt.Kit.CastForTest(SpellId.StormBeacon, bolt, new Vector3(2, 0, -3));
            yield return Wait(.45f);
            var beacons = StormBeacon.Active.ToList();
            Check(beacons.Count == 2 && beacons.All(x => !x.Struck && x.Progress > .2f) && StormBeacon.Beeps > beeps + 2, $"Baliza: aviso en marcha (anillo que se llena y {StormBeacon.Beeps - beeps} pitidos hasta ahora)");
            yield return Shot("12-baliza-aviso");
            Place(water, new Vector3(5, 0, -3), Vector3.back); // se aparta a tiempo
            yield return Wait(R.AvisoBaliza);
            Check(fire.Health == Wizard.MaxHealth - R.DanoBaliza && water.Health == Wizard.MaxHealth, $"Baliza: tras {R.AvisoBaliza:0.0} s descarga sobre quien se queda; quien sale a tiempo no recibe daño");

            // Interacciones de siempre con los hechizos nuevos: el abanico (fuego) derrite el muro y deshiela el charco.
            yield return HealAll();
            Park(new[] { fire, ice });
            Place(ice, new Vector3(6, 0, -6), Vector3.back);
            var wall = IceWall.Cast(new Vector3(0, 0, -3.5f), Quaternion.identity, ice);
            yield return Until(() => wall && wall.State == IceWall.Phase.Standing, 2);
            int wallHp = wall.Health;
            Place(fire, new Vector3(0, 0, -6), Vector3.forward);
            fire.Kit.CastForTest(SpellId.EmberFan, fire, Vector3.zero);
            yield return Wait(.4f);
            Check(wall && wall.Health == wallHp - Mathf.RoundToInt(F.DanoAbanico * I.MultiplicadorFuego), $"El abanico (fuego) derrite el muro con daño doble, un solo impacto por lanzamiento ({wallHp} → {(wall ? wall.Health : 0)})");
            DuelMatch.ClearCombat(false);

            // Limpieza: cuchillas, remolinos, corrientes y balizas desaparecen al reiniciar la ronda.
            wind.Kit.CastForTest(SpellId.AirBlade, wind, Vector3.zero);
            wind.Kit.CastForTest(SpellId.Whirlwind, wind, new Vector3(0, 0, -4));
            bolt.Kit.CastForTest(SpellId.StormBeacon, bolt, new Vector3(3, 0, -4));
            water.Kit.CastForTest(SpellId.Undertow, water, new Vector3(-3, 0, -4));
            ice.Kit.CastForTest(SpellId.FrostArmor, ice, Vector3.zero);
            Check(SpellEffects.Count >= 4 && ice.HasFrostArmor, "Hay cuchilla, remolino, baliza y corriente activos (y una armadura)");
            Session.RestartCurrent();
            yield return Wait(.15f);
            Check(SpellEffects.Count == 0 && !ice.HasFrostArmor && UnityEngine.Object.FindObjectsByType<StormBeacon>().Length == 0 && UnityEngine.Object.FindObjectsByType<Whirlwind>().Length == 0,
                "R: la ronda empieza sin balizas, remolinos, cuchillas, corrientes ni armaduras");
        }

        /// <summary>Por equipos, los hechizos nuevos respetan a los aliados.</summary>
        IEnumerator AllyRules()
        {
            lines.Add("== 4. Reglas de aliados con los hechizos nuevos ==");
            var elements = new[] { Element.Wind, Element.Fire, Element.Lightning, Element.Water, Element.Ice, Element.Fire };
            yield return StartPreparedBattle(ArenaMapId.Patio, 5, true, elements);
            var match = Match;
            yield return Until(() => match.State == RoundState.Fight, 4);
            var all = Enumerable.Range(0, 6).Select(InSlot).ToList();
            foreach (var w in all) Lock(w);
            var bolt = all.First(w => w.Element == Element.Lightning);
            var water = all.First(w => w.Element == Element.Water);
            var ally = all.First(w => w != bolt && w.Look.TeamIndex == bolt.Look.TeamIndex);
            var enemy = all.First(w => w.Look.TeamIndex != bolt.Look.TeamIndex);
            var enemy2 = all.Last(w => w.Look.TeamIndex != bolt.Look.TeamIndex && w != enemy);
            foreach (var w in all) Place(w, new Vector3(8.5f * (w.Slot % 2 == 0 ? -1 : 1), 0, -7 + w.Slot * 2.6f), Vector3.forward);
            yield return HealAll();
            // Descarga: el aliado delante no recibe daño (el rayo lo atraviesa) y alcanza al rival de detrás.
            Park(new[] { bolt, ally, enemy });
            Place(bolt, new Vector3(0, 0, -6), Vector3.forward);
            Place(ally, new Vector3(0, 0, -4), Vector3.back);
            Place(enemy, new Vector3(0, 0, -2), Vector3.back);
            yield return null;
            bolt.Kit.CastForTest(SpellId.ChainLightning, bolt, Vector3.zero);
            Check(ally.Health == Wizard.MaxHealth && enemy.Health < Wizard.MaxHealth, "Descarga: atraviesa al aliado y alcanza al rival");
            // Baliza: no daña a los aliados que están dentro.
            yield return HealAll();
            Park(new[] { bolt, ally, enemy2 });
            Place(ally, new Vector3(3, 0, -3), Vector3.back);
            Place(enemy2, new Vector3(3.6f, 0, -3), Vector3.back);
            bolt.Kit.CastForTest(SpellId.StormBeacon, bolt, new Vector3(3.3f, 0, -3));
            yield return Wait(ElementSettings.Lightning.AvisoBaliza + .2f);
            Check(ally.Health == Wizard.MaxHealth && enemy2.Health < Wizard.MaxHealth, "Baliza: daña al rival y no al aliado que está dentro");
            // Corriente: ignora al aliado más cercano y arrastra al rival.
            yield return HealAll();
            var waterAlly = all.FirstOrDefault(w => w != water && w.Look.TeamIndex == water.Look.TeamIndex);
            var waterEnemy = all.First(w => w.Look.TeamIndex != water.Look.TeamIndex);
            Park(new[] { water, waterAlly, waterEnemy });
            Place(water, new Vector3(-3, 0, -7), Vector3.forward);
            Place(waterAlly, new Vector3(-1, 0, -4), Vector3.back);
            Place(waterEnemy, new Vector3(2.6f, 0, -4), Vector3.back);
            water.Kit.CastForTest(SpellId.Undertow, water, new Vector3(0, 0, -4));
            yield return Wait(.5f);
            Check(waterAlly.PullsReceived == 0 && waterEnemy.PullsReceived == 1, "Corriente: no arrastra al aliado (más cercano) sino al rival");
            // Abanico y cuchilla: atraviesan a los aliados sin dañarlos.
            yield return HealAll();
            var fireMage = all.First(w => w.Element == Element.Fire);
            var fireAlly = all.First(w => w != fireMage && w.Look.TeamIndex == fireMage.Look.TeamIndex);
            Place(fireMage, new Vector3(0, 0, -6), Vector3.forward);
            Place(fireAlly, new Vector3(0, 0, -4), Vector3.back);
            fireMage.Kit.CastForTest(SpellId.EmberFan, fireMage, Vector3.zero);
            var windMage = all.First(w => w.Element == Element.Wind);
            var windAlly = all.First(w => w != windMage && w.Look.TeamIndex == windMage.Look.TeamIndex);
            Park(new[] { fireMage, fireAlly, windMage, windAlly });
            Place(windMage, new Vector3(5, 0, -6), Vector3.forward);
            Place(windAlly, new Vector3(5, 0, -3.5f), Vector3.back);
            windMage.Kit.CastForTest(SpellId.AirBlade, windMage, Vector3.zero);
            yield return Wait(1.5f);
            Check(fireAlly.Health == Wizard.MaxHealth && windAlly.Health == Wizard.MaxHealth, "Abanico y cuchilla atraviesan a los aliados sin dañarlos");
            // Remolino: no desvía los disparos de su propio equipo.
            windMage.Kit.CastForTest(SpellId.Whirlwind, windMage, new Vector3(5, 0, -1));
            var allyShot = MagicProjectile.Launch(ProjectileKind.Spark, new Vector3(5, ArenaWorld.ShotHeight, -3), Vector3.forward, windAlly.Team, null, 0, windAlly.Look);
            yield return Wait(.3f);
            Check(allyShot.Deflections == 0, "Remolino: deja pasar el disparo de un aliado");
            DuelMatch.ClearCombat(false);
        }

        /// <summary>
        /// Decisiones de los bots en situaciones preparadas: el de Viento interpone un remolino ante un disparo que le llega;
        /// el de Rayo aprovecha que dos enemigos están juntos para la descarga en cadena.
        /// </summary>
        IEnumerator PreparedBotDecisions()
        {
            lines.Add("== 4b. Decisiones de los bots (situaciones preparadas) ==");
            var elements = new[] { Element.Water, Element.Wind, Element.Fire, Element.Lightning };
            yield return StartPreparedBattle(ArenaMapId.Patio, 3, false, elements);
            var match = Match;
            yield return Until(() => match.State == RoundState.Fight, 4);
            var me = InSlot(0); var windBot = InSlot(1); var fireBot = InSlot(2); var boltBot = InSlot(3);
            foreach (var w in ArenaWorld.Wizards) Lock(w);
            DuelAI.DecisionCounts.Clear();
            // Viento: le llegan disparos; con el remolino listo, lo interpone.
            Park(new[] { windBot });
            Place(windBot, new Vector3(0, 0, -5), Vector3.forward);
            Release(windBot);
            int whirls = Whirlwind.Casts;
            for (int i = 0; i < 4 && Whirlwind.Casts == whirls; i++)
            {
                windBot.Teleport(new Vector3(0, 0, -5));
                MagicProjectile.Launch(ProjectileKind.Fireball, new Vector3(0, ArenaWorld.ShotHeight, 2.5f), Vector3.back, fireBot.Team, null, 0, fireBot.Look);
                yield return Wait(.7f);
            }
            Check(Whirlwind.Casts > whirls && DuelAI.DecisionCounts.ContainsKey("interpone un remolino ante un disparo"), "Bot de Viento: interpone un remolino ante un disparo que le llega");
            yield return Shot("12b-bot-viento-remolino");
            DuelMatch.ClearCombat(false);
            foreach (var w in ArenaWorld.Wizards) Lock(w);
            // Rayo: dos enemigos juntos delante; usa la descarga y salta del uno al otro.
            Park(new[] { boltBot, me, windBot });
            Place(boltBot, new Vector3(0, 0, -6), Vector3.forward);
            Place(me, new Vector3(-.5f, 0, -1.5f), Vector3.back);
            Place(windBot, new Vector3(1.3f, 0, -1), Vector3.back);
            Release(boltBot);
            int jumps = ChainLightning.Jumps;
            for (float end = Time.realtimeSinceStartup + 8; Time.realtimeSinceStartup < end && ChainLightning.Jumps == jumps; )
            {
                Place(me, new Vector3(-.5f, 0, -1.5f), Vector3.back);
                Place(windBot, new Vector3(1.3f, 0, -1), Vector3.back);
                yield return Wait(.3f);
            }
            Check(ChainLightning.Jumps > jumps && DuelAI.DecisionCounts.ContainsKey("aprovecha que dos enemigos están juntos para la descarga en cadena"), "Bot de Rayo: aprovecha que dos enemigos están juntos y la descarga salta del uno al otro");
            DuelMatch.ClearCombat(false);
        }

        /// <summary>
        /// Rondas reales (sin preparar): tú quieto con agua, y bots de las cinco clases repartidos en 3 contra 3, en las dos arenas.
        /// Se anotan las decisiones de los bots que aparecen jugando y se toman capturas de la pelea de seis.
        /// </summary>
        IEnumerator ObservedSpellRounds()
        {
            lines.Add("== 5. Rondas reales con las cinco clases (bots) ==");
            DuelAI.Log.Clear();
            DuelAI.DecisionCounts.Clear();
            SpellEffects.ResetStats();
            var elements = new[] { Element.Water, Element.Fire, Element.Wind, Element.Ice, Element.Lightning, Element.Water };
            int r = 0;
            foreach (var map in new[] { ArenaMapId.Claustro, ArenaMapId.Patio })
            {
                r++;
                yield return StartPreparedBattle(map, 5, true, elements);
                // Bot de Rayo y de Viento con sus parejas predeterminadas; bot de hielo con armadura; bot de agua con corriente; fuego con abanico.
                foreach (var w in ArenaWorld.Wizards.Where(w => w && w.Brain is DuelAI))
                {
                    if (w.Element == Element.Ice) w.Kit.Trio = new[] { 0, 2, 1 };
                    if (w.Element == Element.Water) w.Kit.Trio = new[] { 0, 2, 1 };
                    if (w.Element == Element.Fire) w.Kit.Trio = new[] { 0, 2, 1 };
                }
                var match = Match;
                Note($"Ronda {r} en {ArenaMaps.Name(map)}: " + string.Join(" · ", ArenaWorld.Wizards.Where(w => w).OrderBy(w => w.Slot).Select(w => BattleRoster.Label(w.Slot) + " " + BattleRoster.TeamEmblems[w.Look.TeamIndex] + " " + ElementSettings.Name(w.Element) + (w.Brain is DuelAI ? " (" + SpellBook.TrioName(w.Element, w.Kit.Trio) + ")" : " (tú, quieto)"))));
                yield return Until(() => match.State == RoundState.Fight, 4);
                Time.timeScale = 4;
                float start = Time.realtimeSinceStartup, gameStart = Time.time;
                bool shot = false;
                while (match.State == RoundState.Fight && Time.realtimeSinceStartup - start < 60)
                {
                    if (!shot && r <= 2 && Time.time - gameStart > 9 && match.AliveCount >= 5)
                    {
                        shot = true;
                        Time.timeScale = 1;
                        yield return Wait(.2f);
                        yield return Shot(r == 1 ? "13-claustro-seis-con-cinco-clases" : "14-patio-seis-con-cinco-clases");
                        Time.timeScale = 4;
                    }
                    yield return null;
                }
                Time.timeScale = 1;
                Note($"  {Time.time - gameStart:0} s de juego · {(match.State == RoundState.Over ? match.Draw ? "empate" : "gana " + BattleRoster.TeamTag(match.WinnerTeam) : "sin terminar (se cierra)")}");
                if (match.State == RoundState.Fight)
                {
                    int weaker = ArenaWorld.Wizards.Where(w => w && !w.IsDead && w.Look.TeamIndex == 0).Sum(w => w.Health) < ArenaWorld.Wizards.Where(w => w && !w.IsDead && w.Look.TeamIndex == 1).Sum(w => w.Health) ? 0 : 1;
                    yield return ForceTeamWin(1 - weaker);
                }
                yield return Wait(1f);
                if (r <= 2) yield return Shot(r == 1 ? "15-claustro-fin-de-ronda" : "16-patio-fin-de-ronda");
            }
            Note("Hechizos usados: cuchillas " + AirBlade.Thrown + " (volvieron " + AirBlade.Returned + ", impactos ida/vuelta " + AirBlade.OutHits + "/" + AirBlade.BackHits + "), remolinos " + Whirlwind.Casts + " (desvíos " + Whirlwind.Deflected + "), descargas " + ChainLightning.Casts + " (saltos " + ChainLightning.Jumps + ", cortados " + ChainLightning.JumpsBlocked + "), balizas " + StormBeacon.Casts + " (alcanzados " + StormBeacon.Victims + "), corrientes " + UndertowMark.Casts + " (arrastres " + UndertowMark.Pulls + "), abanicos " + FireSpells.FanCasts);
            Note("Decisiones de los bots observadas: " + (DuelAI.DecisionCounts.Count == 0 ? "ninguna" : string.Join(" · ", DuelAI.DecisionCounts.Select(kv => kv.Key + " ×" + kv.Value))));
            foreach (var entry in DuelAI.Log.Take(25)) Note("    " + entry);
            Check(AirBlade.Thrown > 0 && ChainLightning.Casts + StormBeacon.Casts > 0, "Los bots de Viento y Rayo usan sus hechizos equipados en rondas reales");
        }

        /// <summary>Copa con Viento (Cuchilla + Remolino) y un bot de Rayo en el equipo contrario, con un mando para la reconexión.</summary>
        IEnumerator CupWindLightning()
        {
            lines.Add("== 6. Copa con Viento y Rayo (teclado + mando + 4 bots, 3 contra 3, meta 2, arenas alternas) ==");
            yield return OpenBattleLobbyWithKeyboard();
            yield return KeyTap(Key.Space);
            for (int i = 0; i < 3; i++) yield return KeyTap(Key.D);
            Check(BattleRoster.Slots[0].Element == Element.Wind && SpellBook.SlotSpell(Element.Wind, BattleRoster.Slots[0].Trio, 0) == SpellId.AirBlade && SpellBook.SlotSpell(Element.Wind, BattleRoster.Slots[0].Trio, 1) == SpellId.Whirlwind,
                "Tú de Viento con Cuchilla de aire + Remolino en los botones 1 y 2 (trío recomendado)");
            yield return PadTap(0, GamepadButton.South);
            for (int i = 0; i < 4; i++) yield return KeyTap(Key.B);
            yield return KeyTap(Key.F);
            yield return KeyTap(Key.V);
            yield return KeyTap(Key.V);
            yield return KeyTap(Key.T);
            yield return KeyTap(Key.K);
            // Un bot de Rayo en el equipo contrario.
            int myTeam = BattleRoster.Slots[0].Team;
            int rival = Enumerable.Range(0, 6).First(i => BattleRoster.Slots[i].Kind == SlotKind.Bot && BattleRoster.Slots[i].Team != myTeam);
            BattleRoster.SelectBot(rival);
            for (int i = 0; i < 6 && BattleRoster.Slots[rival].Element != Element.Lightning; i++) yield return KeyTap(Key.E);
            Check(BattleRoster.Slots[rival].Element == Element.Lightning && BattleRoster.Slots[rival].Team != myTeam && BattleRoster.TeamSize(0) == 3 && BattleRoster.IsCup && BattleRoster.CupGoal == 2 && BattleRoster.RotateMaps,
                $"Bot de Rayo ({BattleRoster.Label(rival)}) en el equipo contrario; copa a 2 con arenas alternas, 3 contra 3");
            yield return Shot("17-sala-viento-rayo");
            yield return KeyTap(Key.Enter);
            yield return Wait(.3f);
            var match = Match;
            var me = ArenaWorld.Player;
            var boltBot = InSlot(rival);
            var ids = Identities();
            yield return Until(() => match.State == RoundState.Fight, 4);
            // Búmeran: ida y vuelta con tu clic.
            int returned = AirBlade.Returned;
            mouseState = new MouseState { position = Camera.main.WorldToScreenPoint(me.transform.position + Vector3.forward * 4 + Vector3.up * ArenaWorld.ShotHeight) }.WithButton(MouseButton.Left);
            yield return Wait(.1f);
            mouseState = default;
            var myBlade = AirBlade.Active.LastOrDefault(b => b.Caster == me);
            bool back = false;
            for (float end = Time.realtimeSinceStartup + 2.5f; Time.realtimeSinceStartup < end && myBlade; ) { back |= myBlade.Returning; yield return null; }
            Check(back && (AirBlade.Returned > returned || me.IsDead), "Tu cuchilla sale, se da la vuelta y regresa a ti");
            // Desvío: tu remolino (Q) entre ti y una bola de fuego rival.
            Vector3 front = me.transform.position + Vector3.forward * 2.5f;
            mouseState = new MouseState { position = Camera.main.WorldToScreenPoint(front) };
            yield return Wait(.1f);
            yield return KeyTap(Key.Q);
            var whirl = Whirlwind.Active.LastOrDefault(w => w.Caster == me);
            var enemyShot = MagicProjectile.Launch(ProjectileKind.Fireball, front + Vector3.forward * 4 + Vector3.up * ArenaWorld.ShotHeight, Vector3.back, boltBot.Team, null, 0, boltBot.Look);
            yield return Wait(.5f);
            Check(whirl && enemyShot.Deflections == 1, "Tu remolino desvía una bola de fuego rival");
            yield return Shot("18-copa-remolino-desvia");
            // Cadena cortada por una columna (Patio): el bot de Rayo dispara su descarga.
            var enemies = ArenaWorld.Wizards.Where(w => w && w.Look.TeamIndex == me.Look.TeamIndex && w != me && !w.IsDead).Take(2).ToList();
            if (ArenaMaps.Current == ArenaMapId.Patio && enemies.Count == 2)
            {
                Lock(boltBot); Lock(enemies[0]); Lock(enemies[1]);
                Place(boltBot, new Vector3(-2.4f, 0, 3.5f), Vector3.back);
                Place(enemies[0], new Vector3(-2.4f, 0, -.5f), Vector3.forward);
                Place(enemies[1], new Vector3(-5.8f, 0, -.8f), Vector3.forward);
                yield return Wait(.6f);
                int hp1 = enemies[1].Health, cut = ChainLightning.JumpsBlocked;
                boltBot.SetTarget(enemies[0].transform.position);
                boltBot.Kit.CastForTest(SpellId.ChainLightning, boltBot, Vector3.zero);
                Check(ChainLightning.JumpsBlocked == cut + 1 && enemies[1].Health == hp1, "La descarga del bot de Rayo alcanza al primero y la columna corta el salto al segundo (" + ChainLightning.LastResult + ")");
                yield return Shot("19-copa-cadena-cortada");
                foreach (var w in new[] { boltBot, enemies[0], enemies[1] }) Release(w);
            }
            // Efectos activos al terminar la ronda: baliza, remolino, cuchilla y corriente.
            boltBot.Kit.CastForTest(SpellId.StormBeacon, boltBot, new Vector3(0, 0, 0));
            me.Kit.CastForTest(SpellId.Whirlwind, me, new Vector3(2, 0, -2));
            me.Kit.CastForTest(SpellId.AirBlade, me, Vector3.zero);
            Check(SpellEffects.Count >= 3, "Al terminar la ronda hay baliza, remolino y cuchilla activos");
            yield return ForceTeamWin(me.Look.TeamIndex);
            yield return Wait(1f);
            var next = match.NextMap;
            yield return KeyTap(Key.Enter);
            yield return Wait(.15f);
            Check(ArenaMaps.Current == next && SpellEffects.Count == 0 && ArenaClean() && Identities().SequenceEqual(ids), "Ronda 2 en " + ArenaMaps.Name(next) + ": sin balizas, remolinos, cuchillas ni otros efectos; mismos magos, clases, hechizos y equipos");
            yield return Until(() => match.State == RoundState.Fight, 4);
            // Reconexión de mando en plena ronda.
            int padSlot = BattleRoster.SlotOf(pads[0]);
            InputSystem.RemoveDevice(pads[0]);
            yield return Wait(.2f);
            Check(Session.InputLost && Session.Paused, "El mando de " + BattleRoster.Label(padSlot) + " se desconecta: la ronda se detiene");
            InputSystem.AddDevice(pads[0]);
            yield return Wait(.2f);
            yield return PadTap(0, GamepadButton.Start);
            Check(!Session.Paused && BattleRoster.Slots[padSlot].Pad == pads[0] && ((PlayerWizardInput)InSlot(padSlot).Brain).AssignedPad == pads[0], "Al reconectarlo vuelve a su mago y la ronda sigue");
            // Empate: se repite la arena.
            yield return ForceDraw(match);
            Check(match.Draw, "Empate entre los dos últimos equipos");
            yield return Wait(1f);
            var drawMap = ArenaMaps.Current;
            yield return KeyTap(Key.Enter);
            Check(ArenaMaps.Current == drawMap && match.Replay && SpellEffects.Count == 0, "Tras el empate se repite la ronda en la misma arena, limpia");
            yield return Until(() => match.State == RoundState.Fight, 4);
            yield return ForceTeamWin(me.Look.TeamIndex);
            Check(match.CupOver && match.WinnerTeam == me.Look.TeamIndex, "Tu equipo es campeón (2 victorias)");
            yield return Wait(1.1f);
            yield return Shot("20-copa-viento-campeon");
            yield return KeyTap(Key.Enter);
            Check(match.CupNumber == 2 && match.TeamWins.All(v => v == 0) && Identities().SequenceEqual(ids), "Otra copa con el mismo grupo, marcador a cero");
        }
    }
}
