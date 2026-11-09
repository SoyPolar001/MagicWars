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
    /// Pruebas del catálogo de 40 hechizos (se lanzan con <c>-magicwars-catalogtest</c> o desde el menú del editor).
    /// Para cada clase y cada uno de sus cinco hechizos: equiparlo en un botón (rotando entre los tres), lanzarlo, comprobar su efecto
    /// característico (con aliados que no reciben daño, coberturas y límites de la arena donde importa), esperar la recarga y volver a
    /// lanzarlo con el mismo efecto. Después, la limpieza al terminar la ronda y una copa 3 contra 3 con las clases nuevas y arenas alternas,
    /// anotando qué hechizos usan los bots.
    /// </summary>
    public sealed partial class BattleAutoPilot
    {
        Func<IEnumerator>[] CatalogSteps() => new Func<IEnumerator>[]
        {
            CatalogTable,
            () => CatalogClass(Element.Fire), () => CatalogClass(Element.Ice), () => CatalogClass(Element.Water), () => CatalogClass(Element.Wind),
            () => CatalogClass(Element.Lightning), () => CatalogClass(Element.Earth), () => CatalogClass(Element.Nature), () => CatalogClass(Element.Shadow),
            CatalogCup,
        };

        const int Max = Wizard.MaxHealth;
        Wizard cc, ca, cf, cg; // lanzador, aliado y dos rivales de la situación preparada

        IEnumerator CatalogTable()
        {
            lines.Add("== 0. Catálogo: 8 clases × 5 hechizos ==");
            var all = new HashSet<SpellId>();
            foreach (var e in ArenaSession.Selectable)
            {
                var five = SpellBook.ForElement(e);
                Check(five.Length == 5 && five.Distinct().Count() == 5 && five.All(id => SpellBook.Get(id).Element == e), ElementSettings.Name(e) + ": cinco hechizos distintos de su clase");
                Note(ElementSettings.Name(e) + ": " + string.Join(" · ", five.Select(id => SpellBook.Get(id).Glyph + " " + SpellBook.Get(id).Name + " (" + SpellBook.Get(id).Cooldown().ToString("0.0#") + " s)")) +
                     " · recomendado: " + SpellBook.TrioName(e, null));
                foreach (var id in five) all.Add(id);
            }
            Check(ArenaSession.Selectable.Length == 8 && all.Count == 40, "Ocho clases y cuarenta hechizos distintos");
            yield break;
        }

        /// <summary>Los cinco hechizos de una clase: equipar, lanzar, efecto, recarga y volver a lanzar.</summary>
        IEnumerator CatalogClass(Element e)
        {
            lines.Add("== " + ElementSettings.Name(e) + ": los cinco hechizos ==");
            yield return StartPreparedBattle(ArenaMapId.Patio, 4, true, new[] { Element.Fire, e, Element.Fire, Element.Water, Element.Ice });
            var match = Match;
            yield return Until(() => match.State == RoundState.Fight, 4);
            cc = InSlot(1);
            foreach (var w in ArenaWorld.Wizards) Lock(w);
            ca = ArenaWorld.Wizards.FirstOrDefault(w => w && w != cc && w.Team == cc.Team && w.Brain is DuelAI);
            var foes = ArenaWorld.Wizards.Where(w => w && w.Team != cc.Team).OrderBy(w => w.Brain is DuelAI ? 0 : 1).ToList();
            cf = foes.Count > 0 ? foes[0] : null;
            cg = foes.Count > 1 ? foes[1] : null;
            Check(cc.Element == e && cc.Kit && cc.Kit.Element == e && ca && cf && cg, $"Batalla preparada: {ElementSettings.Name(e)} (lanzador), un aliado y dos rivales");
            var spells = SpellBook.ForElement(e);
            for (int i = 0; i < spells.Length; i++)
            {
                int slot = i % SpellBook.Slots;
                var id = spells[i];
                var info = SpellBook.Get(id);
                cc.Kit.Trio = SpellBook.SetSlot(e, null, slot, i);
                Check(cc.Kit.SlotSpell(slot) == id && cc.Kit.Loadout.Distinct().Count() == 3, $"{info.Name}: equipado en el botón {slot + 1} ({ArenaHud.KeyLabel(slot, false)} / {ArenaHud.KeyLabel(slot, true)}) junto a otros dos hechizos");
                for (int round = 0; round < 2; round++)
                {
                    DuelMatch.ClearCombat(false);
                    yield return HealAll();
                    Park(new[] { cc, ca, cf, cg });
                    Home();
                    for (var it = Exercise(id, slot, round == 1); it.MoveNext();) yield return it.Current;
                    if (round == 1) break;
                    // Recarga: no se puede repetir enseguida; pasado su tiempo, sí.
                    if (info.Cooldown() > .7f) Check(cc.SlotWait(slot) > 0 && !cc.TrySlot(slot), $"{info.Name}: mientras recarga no se puede volver a lanzar");
                    Time.timeScale = 8;
                    yield return Until(() => cc.SlotWait(slot) <= 0, info.Cooldown() / 8 + 2);
                    Time.timeScale = 1;
                    Check(cc.SlotWait(slot) <= 0, $"{info.Name}: recarga completa ({info.Cooldown():0.0#} s)");
                }
            }
            yield return CatalogRoundEnd(e);
        }

        /// <summary>Lanzador en (0, 0, -5) mirando hacia +z; aliado y rivales apartados hasta que cada situación los coloca.</summary>
        void Home()
        {
            Place(cc, new Vector3(0, 0, -5), Vector3.forward);
            Place(ca, new Vector3(-9.6f, 0, 1.5f), Vector3.right);
            Place(cf, new Vector3(9.6f, 0, 1.5f), Vector3.left);
            Place(cg, new Vector3(9.6f, 0, -2.5f), Vector3.left);
        }

        bool CastSlot(int slot, Vector3 point, string what)
        {
            cc.SetTarget(point);
            float cd = cc.Kit.SlotCooldown(slot);
            bool ok = cc.TrySlot(slot);
            Check(ok && Mathf.Abs(cc.SlotWait(slot) - cd) < .06f, $"{what}: se lanza (botón {slot + 1}) y empieza su recarga de {cd:0.0#} s");
            return ok;
        }

        void Shoot(Wizard from, Vector3 to, ProjectileKind kind)
        {
            Vector3 origin = from.transform.position + Vector3.up * ArenaWorld.ShotHeight;
            Vector3 d = Ground(to - from.transform.position);
            MagicProjectile.Launch(kind, origin, d.normalized, from.Team, from.Motor, Wizard.MuzzleDistance, from.Look);
        }

        static float Dist(Wizard w, Vector3 p) => (Ground(w.transform.position) - Ground(p)).magnitude;

        /// <summary>Una situación preparada por hechizo. <paramref name="again"/> = segundo lanzamiento (tras la recarga).</summary>
        IEnumerator Exercise(SpellId id, int slot, bool again)
        {
            var info = SpellBook.Get(id);
            string n = info.Name + (again ? " (otra vez)" : "");
            var F = ElementSettings.Fire; var I = ElementSettings.Ice; var A = ElementSettings.Water; var V = ElementSettings.Wind; var R = ElementSettings.Lightning;
            var T = ElementSettings.Earth; var N = ElementSettings.Nature; var O = ElementSettings.Shadow;
            Vector3 c = new Vector3(0, 0, -5);
            switch (id)
            {
                // ===== Los quince anteriores: lanzamiento y efecto visible (sus detalles los cubre la prueba de la etapa 8).
                case SpellId.Fireball: case SpellId.IceShard: case SpellId.WaterPulse: case SpellId.Spark:
                {
                    Place(cf, new Vector3(0, 0, 0), Vector3.back);
                    int before = cf.Health;
                    CastSlot(slot, cf.transform.position, n);
                    yield return Wait(.8f);
                    Check(cf.Health < before, $"{n}: el disparo alcanza al rival ({before - cf.Health} de daño)");
                    break;
                }
                case SpellId.EmberFan:
                {
                    Place(cf, new Vector3(.3f, 0, -2.2f), Vector3.back);
                    Place(ca, new Vector3(-.4f, 0, -2.4f), Vector3.back);
                    CastSlot(slot, cf.transform.position, n);
                    yield return Wait(.5f);
                    Check(cf.Health == Max - F.DanoAbanico && ca.Health == Max, $"{n}: un impacto al rival del cono; el aliado no recibe daño");
                    break;
                }
                case SpellId.EmberSeal: case SpellId.StormBeacon:
                {
                    Place(cf, new Vector3(0, 0, 0), Vector3.back);
                    CastSlot(slot, cf.transform.position, n);
                    yield return Wait((id == SpellId.EmberSeal ? F.AvisoSello : R.AvisoBaliza) + .4f);
                    Check(cf.Health < Max, $"{n}: el área alcanza al rival tras su aviso");
                    break;
                }
                case SpellId.IceWall:
                    CastSlot(slot, new Vector3(0, 0, -2), n);
                    yield return Wait(I.AvisoMuro + .2f);
                    Check(IceWall.Active.Any(w => w && w.Kind == IceWall.Variant.Wall && w.Alive), $"{n}: el muro se alza");
                    break;
                case SpellId.FrostArmor:
                    CastSlot(slot, c, n);
                    Check(cc.HasFrostArmor, $"{n}: armadura puesta");
                    break;
                case SpellId.Puddle:
                    CastSlot(slot, new Vector3(0, 0, -1), n);
                    Check(WaterPuddle.Active.Count == 1, $"{n}: charco en el suelo");
                    break;
                case SpellId.Undertow:
                {
                    Place(cf, new Vector3(2.5f, 0, -1), Vector3.back);
                    CastSlot(slot, new Vector3(0, 0, -1), n);
                    yield return Wait(.6f);
                    Check(cf.PullsReceived > 0 && Dist(cf, new Vector3(0, 0, -1)) < 1.2f && cf.Health == Max - A.DanoCorriente, $"{n}: el tirón hace {A.DanoCorriente} de daño y arrastra al rival al punto (en terreno abierto)");
                    break;
                }
                case SpellId.AirBlade:
                {
                    int thrown = AirBlade.Thrown;
                    Place(cf, new Vector3(0, 0, 0), Vector3.back);
                    CastSlot(slot, cf.transform.position, n);
                    yield return Wait(.8f);
                    Check(AirBlade.Thrown == thrown + 1 && cf.Health < Max, $"{n}: el búmeran alcanza al rival");
                    break;
                }
                case SpellId.GaleStep:
                {
                    Vector3 before = cc.transform.position;
                    CastSlot(slot, new Vector3(0, 0, 0), n);
                    yield return Wait(.4f);
                    Check(Dist(cc, before) > 1.5f, $"{n}: desplazamiento lateral ({Dist(cc, before):0.0} m)");
                    break;
                }
                case SpellId.Whirlwind:
                {
                    int casts = Whirlwind.Casts;
                    CastSlot(slot, new Vector3(0, 0, -2), n);
                    Check(Whirlwind.Casts == casts + 1 && Whirlwind.Active.Count == 1, $"{n}: zona de desvío en el punto");
                    break;
                }
                case SpellId.ChainLightning:
                {
                    Place(cf, new Vector3(0, 0, -1), Vector3.back);
                    Place(cg, new Vector3(1.6f, 0, 0), Vector3.back);
                    CastSlot(slot, cf.transform.position, n);
                    yield return Wait(.3f);
                    Check(cf.Health == Max - R.DanoDescarga && cg.Health == Max - R.DanoSalto, $"{n}: alcanza al primero y salta al segundo");
                    break;
                }

                // ===== Fuego
                case SpellId.EmberTrail:
                {
                    int patches = EmberTrail.Patches;
                    Place(cc, new Vector3(0, 0, -6), Vector3.forward);
                    CastSlot(slot, new Vector3(0, 0, -2), n);
                    var ai = (DuelAI)cc.Brain;
                    ai.Hold = false;
                    ai.GoTo = new Vector3(0, 0, -2.5f);
                    yield return Wait(1f);
                    Lock(cc);
                    Check(EmberTrail.Patches - patches >= 3, $"{n}: deja ascuas por donde camina ({EmberTrail.Patches - patches})");
                    Place(cf, new Vector3(0, 0, -5.4f), Vector3.back);
                    Place(ca, new Vector3(0, 0, -4.6f), Vector3.back);
                    yield return Wait(.4f);
                    Check(cf.Health == Max - F.DanoAscua && ca.Health == Max, $"{n}: el rival que pisa una ascua recibe {F.DanoAscua}; el aliado no");
                    break;
                }
                case SpellId.FlameNova:
                {
                    Place(cf, new Vector3(1.5f, 0, -5), Vector3.left);
                    Place(cg, new Vector3(0, 0, -1), Vector3.back);
                    Place(ca, new Vector3(-1.4f, 0, -5), Vector3.right);
                    CastSlot(slot, c, n);
                    Check(TimedEffect.Count(SpellId.FlameNova) == 1 && cf.Health == Max, $"{n}: primero el anillo de aviso (sin daño todavía)");
                    yield return Wait(F.AvisoNova + .35f);
                    Check(cf.Health == Max - F.DanoNova && Dist(cf, c) > 2f && cg.Health == Max && ca.Health == Max,
                        $"{n}: el rival dentro recibe {F.DanoNova} y sale empujado ({Dist(cf, c):0.0} m); el de fuera y el aliado, nada");
                    break;
                }

                // ===== Hielo
                case SpellId.FrostMirror:
                {
                    int reflected = MagicProjectile.Reflected;
                    Place(cf, new Vector3(0, 0, 3), Vector3.back);
                    CastSlot(slot, new Vector3(0, 0, -3), n);
                    yield return Wait(.45f);
                    var mirror = IceWall.Active.FirstOrDefault(w => w && w.Kind == IceWall.Variant.Mirror);
                    Check(mirror && mirror.Alive, $"{n}: la lámina se alza");
                    Shoot(cf, c, ProjectileKind.IceShard);
                    yield return Wait(.9f);
                    Check(MagicProjectile.Reflected == reflected + 1 && mirror.Reflections == 1 && cf.Health < Max && cc.Health == Max,
                        $"{n}: devuelve la esquirla al rival que la lanzó ({Max - cf.Health} de daño) y el lanzador no recibe nada");
                    if (!again)
                    {
                        int hp = mirror.Health;
                        Shoot(cf, c, ProjectileKind.Fireball);
                        yield return Wait(.7f);
                        Check(mirror.Reflections == 1 && (!mirror.Alive || mirror.Health < hp), $"{n}: el fuego no se refleja, lo derrite");
                    }
                    break;
                }
                case SpellId.FrostPrison:
                {
                    Place(cc, new Vector3(0, 0, -6), Vector3.forward);
                    Place(cf, new Vector3(0, 0, -1), Vector3.back);
                    CastSlot(slot, cf.transform.position, n);
                    Check(TimedEffect.Count(SpellId.FrostPrison) == 1 && !IceWall.Active.Any(w => w && w.Kind == IceWall.Variant.Segment), $"{n}: primero el aviso en el suelo con la salida marcada");
                    yield return Wait(I.AvisoPrision + .3f);
                    var blocks = IceWall.Active.Where(w => w && w.Kind == IceWall.Variant.Segment && w.Alive).ToList();
                    Vector3 toCaster = (Ground(cc.transform.position) - new Vector3(0, 0, -1)).normalized;
                    bool open = blocks.All(b => Vector3.Angle(Ground(b.transform.position) - new Vector3(0, 0, -1), toCaster) > 30);
                    Check(blocks.Count >= 5 && blocks.All(b => b.DistanceTo(cf.transform.position) > Wizard.BodyRadius) && open,
                        $"{n}: {blocks.Count} bloques alrededor del rival, ninguno encima de él y la salida hacia el lanzador libre");
                    Time.timeScale = 4;
                    yield return Until(() => !IceWall.Active.Any(w => w && w.Kind == IceWall.Variant.Segment), I.DuracionPrision / 4 + 1);
                    Time.timeScale = 1;
                    Check(!IceWall.Active.Any(w => w && w.Kind == IceWall.Variant.Segment), $"{n}: los bloques desaparecen a los {I.DuracionPrision:0} s");
                    break;
                }

                // ===== Agua
                case SpellId.GuardBubble:
                {
                    if (again)
                    {
                        CastSlot(slot, new Vector3(0, 0, -1), n);
                        Check(cc.HasBubble, $"{n}: sin aliados junto al punto, la burbuja es para quien la lanza");
                        break;
                    }
                    Place(ca, new Vector3(2, 0, -5), Vector3.forward);
                    Place(cg, new Vector3(3.1f, 0, -5), Vector3.left);
                    Place(cf, new Vector3(2, 0, 3), Vector3.back);
                    int pushes = cg.PushesReceived;
                    CastSlot(slot, ca.transform.position, n);
                    Check(ca.HasBubble && !cc.HasBubble, $"{n}: va al aliado junto al punto");
                    Shoot(cf, ca.transform.position, ProjectileKind.Fireball);
                    yield return Wait(.9f);
                    Check(ca.Health == Max && ca.BubblesPopped == 1 && !ca.HasBubble && cg.PushesReceived > pushes, $"{n}: bloquea la bola de fuego entera y estalla empujando al rival cercano");
                    break;
                }
                case SpellId.BreakingWave:
                {
                    Place(cc, new Vector3(0, 0, -6), Vector3.forward);
                    Place(cf, new Vector3(0, 0, -2.5f), Vector3.back);
                    Place(cg, new Vector3(1.1f, 0, -2.8f), Vector3.back);
                    Place(ca, new Vector3(-1f, 0, -3.2f), Vector3.back);
                    float zf = cf.transform.position.z, zg = cg.transform.position.z;
                    CastSlot(slot, new Vector3(0, 0, 0), n);
                    yield return Wait(1.1f);
                    Check(cf.Health == Max - A.DanoOla && cg.Health == Max - A.DanoOla && cf.transform.position.z > zf + 1 && cg.transform.position.z > zg + 1 && ca.Health == Max,
                        $"{n}: los dos rivales del frente reciben {A.DanoOla} y retroceden ({cf.transform.position.z - zf:0.0} y {cg.transform.position.z - zg:0.0} m); el aliado, nada");
                    break;
                }

                // ===== Viento
                case SpellId.CrossCut:
                {
                    Place(cc, new Vector3(0, 0, -6), Vector3.forward);
                    Place(cf, new Vector3(1.2f, 0, -1), Vector3.back);
                    Place(ca, new Vector3(-1.2f, 0, -1), Vector3.back);
                    Place(cg, new Vector3(0, 0, 2.5f), Vector3.back);
                    CastSlot(slot, new Vector3(0, 0, -1), n);
                    yield return Wait(V.AvisoTajo + .8f);
                    Check(cf.Health == Max - V.DanoTajo && ca.Health == Max && cg.Health == Max, $"{n}: la ráfaga que cruza al rival le hace {V.DanoTajo}; el aliado y el rival lejano, nada");
                    break;
                }
                case SpellId.HurricaneEye:
                {
                    Place(cf, new Vector3(2.0f, 0, -5), Vector3.left);
                    Place(cg, new Vector3(0, 0, -4.1f), Vector3.back);
                    Place(ca, new Vector3(-2.0f, 0, -5), Vector3.right);
                    CastSlot(slot, c, n);
                    yield return Wait(.8f);
                    Check(cf.Health < Max && Dist(cf, c) > 2.2f && cg.Health == Max && ca.Health == Max,
                        $"{n}: el borde daña y empuja al rival ({Dist(cf, c):0.0} m); el rival dentro del ojo y el aliado, nada");
                    break;
                }

                // ===== Rayo
                case SpellId.VoltLance:
                {
                    Place(cc, new Vector3(0, 0, -6), Vector3.forward);
                    Place(cf, new Vector3(0, 0, -3), Vector3.back);
                    Place(cg, new Vector3(.2f, 0, 0), Vector3.back);
                    Place(ca, new Vector3(-.1f, 0, -1.5f), Vector3.back);
                    CastSlot(slot, new Vector3(0, 0, 2), n);
                    Check(TimedEffect.Count(SpellId.VoltLance) == 1 && cf.Health == Max, $"{n}: primero la carga visible, sin daño");
                    yield return Wait(R.CargaLanza + .3f);
                    Check(cf.Health == Max - R.DanoLanza && cg.Health == Max - R.DanoLanza && ca.Health == Max, $"{n}: el rayo atraviesa a los dos rivales en línea ({R.DanoLanza} cada uno) y no daña al aliado");
                    break;
                }
                case SpellId.ConductorArc:
                {
                    Place(cc, new Vector3(0, 0, -6), Vector3.forward);
                    CastSlot(slot, new Vector3(0, 0, 0), n);
                    Check(TimedEffect.Count(SpellId.ConductorArc) == 1, $"{n}: línea entre los dos postes");
                    Place(cf, new Vector3(0, 0, -3), Vector3.back);
                    Place(ca, new Vector3(0, 0, -1.5f), Vector3.back);
                    yield return Wait(.4f);
                    Check(cf.Health == Max - R.DanoArco && ca.Health == Max, $"{n}: el rival que la pisa recibe {R.DanoArco}; el aliado, nada");
                    break;
                }

                // ===== Tierra
                case SpellId.Pebble:
                {
                    // Rebota en la columna de (4, -1) y vuelve hacia el rival que está detrás del lanzador.
                    int bounces = MagicProjectile.PebbleBounces;
                    Place(cc, new Vector3(1.2f, 0, -1), Vector3.right);
                    Place(cf, new Vector3(-1.8f, 0, -1), Vector3.right);
                    CastSlot(slot, new Vector3(3, 0, -1), n);
                    yield return Wait(.9f);
                    Check(MagicProjectile.PebbleBounces == bounces + 1 && cf.Health == Max - T.DanoGuijarro, $"{n}: rebota en la columna y alcanza al rival de detrás ({T.DanoGuijarro})");
                    break;
                }
                case SpellId.RockPillar:
                {
                    int pushes = IceWall.PillarPushes;
                    Place(cf, new Vector3(0, 0, -2), Vector3.back);
                    CastSlot(slot, cf.transform.position, n);
                    yield return Wait(T.AvisoPilar + .3f);
                    var pillar = IceWall.Active.FirstOrDefault(w => w && w.Kind == IceWall.Variant.Pillar && w.Alive);
                    Check(pillar && IceWall.PillarPushes > pushes && Dist(cf, new Vector3(0, 0, -2)) > T.LadoPilar * .5f + Wizard.BodyRadius,
                        $"{n}: el pilar sale y aparta al rival que estaba encima ({Dist(cf, new Vector3(0, 0, -2)):0.0} m del centro)");
                    Place(cg, new Vector3(0, 0, 2), Vector3.back);
                    int hp = pillar ? pillar.Health : 0;
                    Shoot(cg, c, ProjectileKind.Fireball);
                    yield return Wait(.6f);
                    Check(cc.Health == Max && pillar && pillar.Health < hp, $"{n}: sirve de cobertura (la bola de fuego da en el pilar)");
                    break;
                }
                case SpellId.SeismicFault:
                {
                    if (again)
                    {
                        // Una columna detiene la grieta: el rival de detrás no recibe nada.
                        Place(cc, new Vector3(1.0f, 0, -1), Vector3.right);
                        Place(cf, new Vector3(5.6f, 0, -1), Vector3.left);
                        CastSlot(slot, new Vector3(6, 0, -1), n);
                        yield return Wait(T.Tramos * T.IntervaloTramo + .4f);
                        Check(cf.Health == Max, $"{n}: la columna detiene la grieta y el rival de detrás no recibe daño");
                        break;
                    }
                    Place(cf, new Vector3(0, 0, -2.5f), Vector3.back);
                    Place(cg, new Vector3(1.6f, 0, -2.5f), Vector3.back);
                    CastSlot(slot, new Vector3(0, 0, 1), n);
                    Check(TimedEffect.Count(SpellId.SeismicFault) == 1 && cf.Health == Max, $"{n}: el trazado de la grieta se ve antes de que llegue");
                    yield return Wait(.6f);
                    Check(cf.Health == Max - T.DanoFalla && cf.IsSlowed && cg.Health == Max, $"{n}: el tramo que pisa el rival le hace {T.DanoFalla} y lo ralentiza; el de al lado, nada");
                    yield return Wait(T.Tramos * T.IntervaloTramo);
                    break;
                }
                case SpellId.StoneCarapace:
                {
                    CastSlot(slot, c, n);
                    Check(cc.HasCarapace && cc.CurrentMaxSpeed < Wizard.MoveSpeed * .7f, $"{n}: coraza puesta y el mago va más lento ({cc.CurrentMaxSpeed:0.0} m/s)");
                    Place(cf, new Vector3(0, 0, 0), Vector3.back);
                    Shoot(cf, c, ProjectileKind.Fireball);
                    yield return Wait(.6f);
                    int expected = Mathf.RoundToInt(F.DanoBola * (1 - T.ReduccionCoraza));
                    Check(cc.Health == Max - expected, $"{n}: la bola de fuego hace {expected} en lugar de {F.DanoBola}");
                    if (!again)
                    {
                        cc.BeginDash(Vector3.right);
                        Check(!cc.HasCarapace && cc.CarapacesBroken > 0, $"{n}: esquivar rompe la coraza (la esquiva sigue disponible)");
                    }
                    break;
                }
                case SpellId.Rockfall:
                {
                    if (again)
                    {
                        // Límite de la arena: el punto lejano queda dentro.
                        Place(cc, new Vector3(0, 0, 5), Vector3.forward);
                        CastSlot(slot, new Vector3(0, 0, 14), n);
                        var far = TimedEffect.Find<Rockfall>();
                        Check(far && Mathf.Abs(far.Center.z) <= IceWall.ArenaHalfZ + .01f, $"{n}: un punto fuera de la arena se queda dentro del borde (z = {(far ? far.Center.z : 0):0.0})");
                        break;
                    }
                    Place(cc, new Vector3(0, 0, -6), Vector3.forward);
                    CastSlot(slot, new Vector3(0, 0, -1.5f), n);
                    var rf = TimedEffect.Find<Rockfall>();
                    Check(!rf.Safe.Contains(4), $"{n}: la casilla apuntada (el centro) siempre cae; los huecos seguros son otros tres");
                    int hit = 4;
                    int hit2 = Enumerable.Range(0, 9).Last(i => !rf.Safe.Contains(i));
                    int safe = rf.Safe[0];
                    Place(cf, rf.CellCenter(hit), Vector3.back);
                    Place(cg, rf.CellCenter(safe), Vector3.back);
                    Place(ca, rf.CellCenter(hit2), Vector3.back);
                    yield return Wait(T.AvisoDerrumbe + .3f);
                    Check(cf.Health == Max - T.DanoDerrumbe && cg.Health == Max && ca.Health == Max, $"{n}: cae la roca sobre el rival ({T.DanoDerrumbe}); el del hueco seguro y el aliado, nada (huecos {string.Join(",", rf.Safe)})");
                    break;
                }

                // ===== Naturaleza
                case SpellId.Thorn:
                {
                    Place(cf, new Vector3(0, 0, -1), Vector3.back);
                    CastSlot(slot, cf.transform.position, n);
                    yield return Wait(.5f);
                    Check(cf.Health == Max - N.DanoEspina && cf.HasThorn, $"{n}: {N.DanoEspina} de daño y la espina queda clavada");
                    if (again)
                    {
                        int shed = cf.ThornsShed;
                        cf.BeginDash(Vector3.right);
                        yield return Wait(N.RetardoEspina + .2f);
                        Check(cf.ThornsShed == shed + 1 && cf.Health == Max - N.DanoEspina, $"{n}: si el rival esquiva antes, la espina sale sin segundo daño");
                        break;
                    }
                    yield return Wait(N.RetardoEspina);
                    Check(cf.Health == Max - N.DanoEspina - N.DanoEspinaRetardada && !cf.HasThorn, $"{n}: a los {N.RetardoEspina:0.0} s, {N.DanoEspinaRetardada} más");
                    break;
                }
                case SpellId.Roots:
                {
                    Place(cf, new Vector3(0, 0, -1), Vector3.back);
                    Place(cg, new Vector3(2.5f, 0, -1), Vector3.back);
                    Place(ca, new Vector3(-.6f, 0, -1), Vector3.back);
                    CastSlot(slot, cf.transform.position, n);
                    Check(!cf.IsRooted && TimedEffect.Count(SpellId.Roots) == 1, $"{n}: primero el aviso");
                    yield return Wait(N.AvisoRaices + .1f);
                    Check(cf.IsRooted && !cg.IsRooted && !ca.IsRooted && !cf.TryDash(Vector3.right), $"{n}: sujeta al rival que seguía dentro (no puede ni esquivar); el de fuera y el aliado, libres");
                    yield return Wait(N.DuracionRaices + .1f);
                    Check(!cf.IsRooted && cf.RootImmunity > 0, $"{n}: se suelta a los {N.DuracionRaices:0.0} s y queda un rato inmune");
                    break;
                }
                case SpellId.LifeFlower:
                {
                    cc.TakeDamage(60, Vector3.zero, Teams.Neutral);
                    Place(ca, new Vector3(1.4f, 0, -5), Vector3.left);
                    yield return Wait(.6f);
                    ca.TakeDamage(5, Vector3.zero, Teams.Neutral);
                    int before = cc.Health;
                    CastSlot(slot, new Vector3(.7f, 0, -3.6f), n);
                    var flower = TimedEffect.Find<LifeFlower>();
                    yield return Wait(N.IntervaloFlor * 2 + .2f);
                    Check(flower && cc.Health > before && ca.Health == Max, $"{n}: cura a los aliados cercanos ({before} → {cc.Health}) sin pasar de la vida máxima ({ca.Health}/{Max})");
                    if (!again && flower)
                    {
                        flower.TakeDamage(N.VidaFlor, Vector3.forward, cf.Team);
                        Check(!flower || flower.Finished, $"{n}: los rivales pueden destruirla");
                    }
                    break;
                }
                case SpellId.SeedPod:
                {
                    Place(cf, new Vector3(0, 0, -1.2f), Vector3.back);
                    Place(ca, new Vector3(-.9f, 0, -2), Vector3.back);
                    CastSlot(slot, new Vector3(.6f, 0, -2.2f), n);
                    var pod = TimedEffect.Find<SeedPod>();
                    Check(pod, $"{n}: la vaina queda plantada con su mecha");
                    yield return Wait(.6f);
                    Check(cf.Health == Max && pod && !pod.Finished, $"{n}: la mecha todavía arde ({N.MechaVaina:0.0} s)");
                    if (again)
                    {
                        // Sin tocarla estalla sola al acabar la mecha.
                        int fuse = SeedPod.FuseBursts;
                        yield return Wait(N.MechaVaina);
                        Check(SeedPod.FuseBursts == fuse + 1 && cf.Health == Max - N.DanoVaina && ca.Health == Max, $"{n}: al acabar la mecha estalla sola ({N.DanoVaina}); al aliado, nada");
                        break;
                    }
                    int byHit = SeedPod.HitBursts;
                    Shoot(cc, pod.transform.position, ProjectileKind.Fireball);
                    yield return Wait(.5f);
                    Check(SeedPod.HitBursts == byHit + 1 && cf.Health == Max - N.DanoVaina && ca.Health == Max, $"{n}: un disparo adelanta la explosión: daña al rival cercano ({N.DanoVaina}) y no al aliado");
                    break;
                }
                case SpellId.Bramble:
                {
                    Place(cf, new Vector3(0, 0, -1), Vector3.back);
                    Place(ca, new Vector3(.6f, 0, -1), Vector3.back);
                    CastSlot(slot, new Vector3(0, 0, -1), n);
                    yield return Wait(.8f);
                    Check(cf.IsSlowed && cf.Health < Max && !ca.IsSlowed && ca.Health == Max, $"{n}: ralentiza y daña poco a poco al rival dentro ({Max - cf.Health}); al aliado, nada");
                    break;
                }

                // ===== Sombra
                case SpellId.ShadowDart:
                {
                    Place(cf, again ? new Vector3(0, 0, 5) : new Vector3(0, 0, -2.6f), Vector3.back);
                    CastSlot(slot, cf.transform.position, n);
                    yield return Wait(1.2f);
                    int dealt = Max - cf.Health;
                    if (!again) { nearDart = dealt; Check(dealt > 0, $"{n}: de cerca hace {dealt}"); }
                    else Check(dealt > nearDart, $"{n}: de lejos hace más ({dealt} frente a {nearDart})");
                    break;
                }
                case SpellId.Decoy:
                {
                    CastSlot(slot, new Vector3(2.2f, 0, -5), n);
                    var decoy = TimedEffect.Find<Decoy>();
                    Check(decoy && decoy.Alive, $"{n}: aparece la copia");
                    int gestures = Decoy.Gestures;
                    int other = (slot + 1) % 3;
                    if (cc.Kit.SlotInfo(other).Aim == SpellAim.Ground && cc.Kit.SlotSpell(other) != SpellId.Decoy) cc.SetTarget(new Vector3(-2, 0, -2));
                    cc.TrySlot(other);
                    yield return Wait(.1f);
                    Check(Decoy.Gestures > gestures, $"{n}: imita el gesto cuando el mago lanza");
                    Place(cf, new Vector3(2.2f, 0, 1), Vector3.back);
                    int fooled = Decoy.Fooled;
                    Shoot(cf, new Vector3(2.2f, 0, -5), ProjectileKind.Spark);
                    yield return Wait(.6f);
                    Check(Decoy.Fooled == fooled + 1 && (!decoy || decoy.Finished), $"{n}: un golpe la deshace");
                    break;
                }
                case SpellId.PenumbraMark:
                {
                    Place(cf, new Vector3(0, 0, -1), Vector3.back);
                    CastSlot(slot, cf.transform.position, n);
                    yield return Wait(.6f);
                    Check(cf.IsMarked && cf.Health == Max - O.DanoMarca, $"{n}: {O.DanoMarca} de daño y el rival queda marcado");
                    Shoot(cc, cf.transform.position, ProjectileKind.Fireball);
                    yield return Wait(.6f);
                    Check(!cf.IsMarked && cf.Health == Max - O.DanoMarca - F.DanoBola - O.BonusMarca, $"{n}: el siguiente acierto de su bando hace {O.BonusMarca} más y consume la marca");
                    break;
                }
                case SpellId.DarkEcho:
                {
                    Place(cf, new Vector3(0, 0, -1), Vector3.back);
                    Place(cg, new Vector3(.6f, 0, -1), Vector3.back);
                    Place(ca, new Vector3(-.6f, 0, -1), Vector3.back);
                    CastSlot(slot, new Vector3(0, 0, -1), n);
                    yield return Wait(.15f);
                    Check(cf.Health == Max - O.DanoEco && cg.Health == Max - O.DanoEco && ca.Health == Max, $"{n}: primer golpe ({O.DanoEco}) a los rivales; al aliado, nada");
                    Place(cg, new Vector3(4.5f, 0, 1.5f), Vector3.back);
                    yield return Wait(O.RetardoEco + .2f);
                    Check(cf.Health == Max - 2 * O.DanoEco && cg.Health == Max - O.DanoEco, $"{n}: el eco repite el golpe al que se quedó; el que salió del anillo se libra");
                    break;
                }
                case SpellId.ShadowVeil:
                {
                    Place(ca, new Vector3(1, 0, -5), Vector3.forward);
                    Place(cf, new Vector3(-1, 0, -5), Vector3.forward);
                    CastSlot(slot, c, n);
                    Check(cc.Veiled && ca.Veiled && !cf.Veiled, $"{n}: el lanzador y su aliado quedan ocultos dentro; el rival dentro, no");
                    Place(cg, new Vector3(0, 0, 3), Vector3.back);
                    int shots = MagicProjectile.Active.Count;
                    Shoot(cc, cg.transform.position, ProjectileKind.Fireball);
                    Check(MagicProjectile.Active.Count == shots + 1 && MagicProjectile.Active.Last().GetComponent<Renderer>().enabled, $"{n}: los proyectiles que salen del velo se siguen viendo");
                    yield return Wait(.6f);
                    break;
                }
                // ===== Ataques de la etapa «40 hechizos de ataque»
                case SpellId.GlacialRidge:
                {
                    Place(cf, new Vector3(0, 0, -1), Vector3.back);
                    Place(cg, new Vector3(2.5f, 0, -1), Vector3.back);
                    Place(ca, new Vector3(0, 0, -2.6f), Vector3.back);
                    CastSlot(slot, cf.transform.position, n);
                    yield return Wait(I.PicosCresta * I.IntervaloPico + .3f);
                    Check(cf.Health == Max - I.DanoCresta && cg.Health == Max && ca.Health == Max, $"{n}: la hilera de picos alcanza al rival en su línea ({I.DanoCresta}); el de fuera y el aliado (también en la línea), nada");
                    break;
                }
                case SpellId.Fragmentation:
                {
                    if (again)
                    {
                        // El cristal alcanza de lleno a un rival que está antes del punto.
                        Place(cf, new Vector3(0, 0, -2.6f), Vector3.back);
                        CastSlot(slot, new Vector3(0, 0, -.5f), n);
                        yield return Wait(.6f);
                        Check(cf.Health == Max - I.DanoCristal, $"{n}: el cristal golpea de lleno ({I.DanoCristal}) si encuentra a un rival antes del punto");
                        break;
                    }
                    // Al llegar al punto se abre en diagonal: un fragmento para cada rival; el aliado del hueco central, nada.
                    float a = I.AnguloFragmentos * Mathf.Deg2Rad;
                    Vector3 split = new Vector3(0, 0, -2);
                    Place(cf, split + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 2.6f, Vector3.back);
                    Place(cg, split + new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)) * 2.6f, Vector3.back);
                    Place(ca, split + new Vector3(0, 0, 2.4f), Vector3.back);
                    int splits = Fragmentation.Splits;
                    CastSlot(slot, split, n);
                    yield return Wait(.9f);
                    Check(Fragmentation.Splits == splits + 1 && cf.Health == Max - I.DanoFragmento && cg.Health == Max - I.DanoFragmento && ca.Health == Max,
                        $"{n}: se abre en el punto y cada fragmento alcanza a un rival separado ({I.DanoFragmento} cada uno); el aliado del centro, nada");
                    break;
                }
                case SpellId.IceDisc:
                {
                    if (again)
                    {
                        // Atraviesa: dos rivales en fila reciben el corte.
                        Place(cf, new Vector3(0, 0, -2.5f), Vector3.back);
                        Place(cg, new Vector3(0, 0, .5f), Vector3.back);
                        Place(ca, new Vector3(0, 0, -1), Vector3.back);
                        CastSlot(slot, cf.transform.position, n);
                        yield return Wait(1.1f);
                        Check(cf.Health == Max - I.DanoDisco && cg.Health == Max - I.DanoDisco && ca.Health == Max, $"{n}: atraviesa y corta a los dos rivales en fila; el aliado en medio, nada");
                        break;
                    }
                    // Tiro de esquina: rebota en la pared derecha y alcanza al rival al que no se veía de frente.
                    Place(cc, new Vector3(7, 0, -3.5f), Vector3.forward);
                    Place(cf, new Vector3(7, 0, 3.5f), Vector3.back);
                    int bank = IceDisc.BankHits;
                    CastSlot(slot, new Vector3(IceWall.ArenaHalfX, 0, 0), n);
                    yield return Wait(1.6f);
                    Check(IceDisc.BankHits == bank + 1 && cf.Health == Max - I.DanoDisco, $"{n}: rebota en la pared con el mismo ángulo y alcanza al rival ({I.DanoDisco})");
                    Place(cc, new Vector3(0, 0, -5), Vector3.forward);
                    break;
                }
                case SpellId.IceFangs:
                {
                    Place(cf, new Vector3(0, 0, -1), Vector3.back);
                    Place(cg, new Vector3(0, 0, 1.3f), Vector3.back);
                    Place(ca, new Vector3(1.3f, 0, -1), Vector3.back);
                    CastSlot(slot, cf.transform.position, n);
                    Check(cf.Health == Max && TimedEffect.Count(SpellId.IceFangs) == 1, $"{n}: primero la franja de aviso");
                    yield return Wait(I.AvisoColmillos + .3f);
                    Check(cf.Health == Max - I.DanoColmillos && cg.Health == Max && ca.Health == Max, $"{n}: los dientes se cierran sobre el rival de la franja ({I.DanoColmillos}); el de fuera y el aliado, nada");
                    break;
                }
                case SpellId.Geyser:
                {
                    Place(cf, new Vector3(0, 0, 0), Vector3.back);
                    Place(cg, new Vector3(2.8f, 0, 0), Vector3.back);
                    Place(ca, new Vector3(-.8f, 0, 0), Vector3.back);
                    CastSlot(slot, cf.transform.position, n);
                    Check(cf.Health == Max, $"{n}: primero el círculo de aviso");
                    yield return Wait(A.AvisoGeiser + .35f);
                    Check(cf.Health == Max - A.DanoGeiser && cg.Health == Max && ca.Health == Max, $"{n}: la columna golpea al rival dentro ({A.DanoGeiser}) y lo empuja; el de fuera y el aliado, nada");
                    break;
                }
                case SpellId.PressureBubble:
                {
                    if (again)
                    {
                        // Sin nadie en su camino estalla al llegar al punto y alcanza a quien esté cerca.
                        Place(cf, new Vector3(1.2f, 0, -1), Vector3.back);
                        CastSlot(slot, new Vector3(0, 0, -1), n);
                        yield return Wait(4 / A.VelocidadBurbujaPresion + .4f);
                        Check(cf.Health == Max - A.DanoBurbujaPresion, $"{n}: estalla al llegar al punto y alcanza al rival de al lado ({A.DanoBurbujaPresion})");
                        break;
                    }
                    Place(cf, new Vector3(0, 0, -1.5f), Vector3.back);
                    Place(ca, new Vector3(1, 0, -1.5f), Vector3.back);
                    int bursts = PressureBubble.Bursts;
                    CastSlot(slot, new Vector3(0, 0, 2.5f), n);
                    yield return Wait(4 / A.VelocidadBurbujaPresion + .3f);
                    Check(PressureBubble.Bursts == bursts + 1 && cf.Health == Max - A.DanoBurbujaPresion && ca.Health == Max, $"{n}: estalla al tocar al rival que encuentra antes del punto; el aliado de al lado, nada");
                    break;
                }
                case SpellId.GaleSlash:
                {
                    Place(cf, new Vector3(1.2f, 0, -3.5f), Vector3.back);
                    Place(cg, new Vector3(-1.1f, 0, -3.6f), Vector3.back);
                    Place(ca, new Vector3(0, 0, -3.3f), Vector3.back);
                    CastSlot(slot, new Vector3(0, 0, -2), n);
                    yield return Wait(.3f);
                    Check(cf.Health == Max - V.DanoVendaval && cg.Health == Max - V.DanoVendaval && ca.Health == Max, $"{n}: la media luna barre a los dos rivales de delante ({V.DanoVendaval}); al aliado, nada");
                    if (!again)
                    {
                        Place(cf, new Vector3(0, 0, -.5f), Vector3.back);
                        int before = cf.Health;
                        Time.timeScale = 8;
                        yield return Until(() => cc.SlotWait(slot) <= 0, V.RecargaVendaval / 8 + 1);
                        Time.timeScale = 1;
                        cc.TrySlot(slot);
                        yield return Wait(.3f);
                        Check(cf.Health == before, $"{n}: a 4,5 m no alcanza (golpe cercano)");
                    }
                    break;
                }
                case SpellId.WanderingTornado:
                {
                    Place(cf, new Vector3(0, 0, -1), Vector3.back);
                    Place(ca, new Vector3(.4f, 0, -2.4f), Vector3.back);
                    CastSlot(slot, cf.transform.position, n);
                    yield return Wait(2f);
                    Check(cf.Health <= Max - V.DanoTornado && ca.Health == Max, $"{n}: avanza despacio y alcanza al rival ({Max - cf.Health} en total); al aliado de su camino, nada");
                    break;
                }
                case SpellId.BasaltStake:
                {
                    Place(cf, new Vector3(0, 0, -1), Vector3.back);
                    Place(cg, new Vector3(1.4f, 0, -1), Vector3.back);
                    Place(ca, new Vector3(-.75f, 0, -1), Vector3.back);
                    CastSlot(slot, cf.transform.position, n);
                    Check(cf.Health == Max, $"{n}: primero asoma la punta");
                    yield return Wait(T.AvisoEstaca + .25f);
                    Check(cf.Health == Max - T.DanoEstaca && cg.Health == Max && ca.Health == Max, $"{n}: la estaca golpea al rival que seguía encima ({T.DanoEstaca}); a 1,4 m ya no alcanza; al aliado, nada");
                    break;
                }
                case SpellId.QuarryHammer:
                {
                    // Primera vez con el extremo; la segunda, demasiado cerca: el mango hace menos.
                    float d = again ? 1.2f : (T.InicioPunta + T.AlcanceMartillo) * .5f;
                    Place(cf, new Vector3(0, 0, -5 + d), Vector3.back);
                    Place(ca, new Vector3(.4f, 0, -5 + d - .7f), Vector3.back);
                    CastSlot(slot, new Vector3(0, 0, 0), n);
                    yield return Wait(T.PreparacionMartillo + .25f);
                    int expected = again ? T.DanoMartillo : T.DanoMartilloPunta;
                    Check(cf.Health == Max - expected && ca.Health == Max, again ? $"{n}: de cerca golpea el mango ({T.DanoMartillo})" : $"{n}: a {d:0.0} m golpea el extremo ({T.DanoMartilloPunta}); al aliado, nada");
                    break;
                }
                case SpellId.BriarLash:
                {
                    float d = again ? 2.5f : N.LargoLatigo - .5f;
                    Place(cf, new Vector3(0, 0, -5 + d), Vector3.back);
                    Place(ca, new Vector3(0, 0, -3.8f), Vector3.back);
                    CastSlot(slot, cf.transform.position, n);
                    yield return Wait(N.TiempoLatigo + .15f);
                    Check(cf.Health == Max - N.DanoLatigo && ca.Health == Max && cf.IsRooted == !again,
                        again ? $"{n}: de cerca golpea ({N.DanoLatigo}) sin sujetar" : $"{n}: con la punta golpea ({N.DanoLatigo}) y sujeta {N.DuracionSujecion:0.0} s; al aliado de su camino, nada");
                    break;
                }
                case SpellId.CarnivorousFlower:
                {
                    Place(cf, new Vector3(1.6f, 0, -2), Vector3.back);
                    Place(ca, new Vector3(-1, 0, -2), Vector3.back);
                    CastSlot(slot, new Vector3(0, 0, -2), n);
                    var flower = TimedEffect.Find<CarnivorousFlower>();
                    Check(flower && cf.Health == Max, $"{n}: la flor queda plantada, todavía cerrada");
                    yield return Wait(N.AperturaCarnivora + .3f);
                    Check(cf.Health == Max - N.DanoMordisco && ca.Health == Max, $"{n}: al abrirse muerde al rival a su alcance ({N.DanoMordisco}); al aliado, nada");
                    if (!again && flower)
                    {
                        flower.TakeDamage(N.VidaCarnivora, Vector3.forward, cf.Team);
                        Check(!flower || flower.Finished, $"{n}: los rivales pueden romperla ({N.VidaCarnivora} de vida)");
                    }
                    break;
                }
                case SpellId.SpectralExecutioner:
                {
                    Place(cf, new Vector3(0, 0, -1), Vector3.back);
                    Place(cg, new Vector3(1.1f, 0, -1), Vector3.back);
                    Place(ca, new Vector3(-1.1f, 0, -1), Vector3.back);
                    CastSlot(slot, cf.transform.position, n);
                    Check(cf.Health == Max, $"{n}: la sombra aparece y marca su corte");
                    yield return Wait(O.AvisoVerdugo + .25f);
                    Check(cf.Health == Max - O.DanoVerdugo && cg.Health == Max - O.DanoVerdugo && ca.Health == Max, $"{n}: un solo corte a lo largo de la línea marcada alcanza a los dos rivales ({O.DanoVerdugo}); al aliado, nada");
                    break;
                }
                case SpellId.UmbralFissure:
                {
                    float a = O.AnguloFisura * Mathf.Deg2Rad;
                    Vector3 origin = new Vector3(0, 0, -4.6f);
                    if (again)
                    {
                        // El hueco central es seguro.
                        Place(cf, origin + Vector3.forward * 3.5f, Vector3.back);
                        CastSlot(slot, new Vector3(0, 0, 2), n);
                        yield return Wait(O.TiempoFisura + .3f);
                        Check(cf.Health == Max, $"{n}: el rival en el hueco central de la V se libra");
                        break;
                    }
                    Place(cf, origin + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 4.2f, Vector3.back);
                    Place(cg, origin + new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)) * 4.2f, Vector3.back);
                    CastSlot(slot, new Vector3(0, 0, 2), n);
                    yield return Wait(O.TiempoFisura + .3f);
                    Check(cf.Health == Max - O.DanoFisura && cg.Health == Max - O.DanoFisura, $"{n}: cada rama alcanza a un rival distinto ({O.DanoFisura})");
                    break;
                }
                default:
                    Check(false, "Hechizo sin situación preparada: " + info.Name);
                    break;
            }
        }

        int nearDart;

        /// <summary>Fin de ronda: zonas, flores, vainas, señuelos, muros y estados no pasan a la ronda siguiente.</summary>
        IEnumerator CatalogRoundEnd(Element e)
        {
            DuelMatch.ClearCombat(false);
            yield return HealAll();
            Home();
            foreach (var id in SpellBook.ForElement(e)) cc.Kit.CastForTest(id, cc, new Vector3(UnityEngine.Random.Range(-2f, 2f), 0, UnityEngine.Random.Range(-3f, -1f)));
            foreach (var w in new[] { cf, cg }) { w.ApplyMark(5, 10, cc.Team); w.AttachThorn(5, 3, cc.Team); }
            yield return Wait(.2f);
            int before = TimedEffect.All.Count + IceWall.Active.Count;
            var match = Match;
            yield return ForceTeamWin(cc.Look.TeamIndex);
            Check(match.State == RoundState.Over, $"{ElementSettings.Name(e)}: fin de ronda con {before} efectos de hechizo en la arena");
            yield return Until(() => match.CanRematch, 5);
            yield return KeyTap(Key.Enter);
            yield return Wait(.3f);
            bool clean = TimedEffect.All.Count == 0 && SpellTarget.Live.Count == 0 && IceWall.Active.Count == 0 && MagicProjectile.Active.Count == 0 &&
                         ArenaWorld.Wizards.All(w => !w || !w.HasBubble && !w.IsRooted && !w.HasThorn && !w.IsMarked && !w.HasCarapace && !w.HasFrostArmor);
            Check(match.Round == 2 && clean, $"{ElementSettings.Name(e)}: la revancha empieza limpia (sin zonas, flores, vainas, señuelos, muros ni estados)");
        }

        /// <summary>Copa 3 contra 3 con las clases nuevas y arenas alternas: rondas reales, qué hechizos usan los bots y limpieza entre rondas.</summary>
        IEnumerator CatalogCup()
        {
            lines.Add("== 9. Copa 3 contra 3 con Tierra, Naturaleza y Sombra (bots, arenas alternas, meta 3) ==");
            SpellStats.Reset();
            DuelAI.DecisionCounts.Clear();
            DuelAI.Log.Clear();
            ClearStates();
            BattleRoster.Reset();
            Session.OpenMenu();
            yield return Wait(.1f);
            Session.OpenBattleLobby();
            BattleRoster.JoinKeyboard();
            BattleRoster.SetElement(0, Element.Shadow);
            var botElements = new[] { Element.Earth, Element.Nature, Element.Shadow, Element.Earth, Element.Nature };
            foreach (var el in botElements) BattleRoster.AddBot(el);
            // Tríos distintos del recomendado en dos bots: así se observan los cinco hechizos de cada clase nueva.
            BattleRoster.Slots[4].Trio = new[] { 3, 4, 1 };
            BattleRoster.Slots[5].Trio = new[] { 3, 4, 0 };
            BattleRoster.SetTeamMode(true);
            BattleRoster.ToggleFormat();
            while (BattleRoster.CupGoal != 3) BattleRoster.CycleGoal();
            BattleRoster.SetRotateMaps(true);
            Check(BattleRoster.IsCup && BattleRoster.TeamMode && BattleRoster.RotateMaps && BattleRoster.TeamSize(0) == 3 && BattleRoster.TeamSize(1) == 3,
                "Copa por equipos 3 contra 3, meta 3, arenas alternas");
            Session.StartBattle();
            yield return Wait(.3f);
            var me = ArenaWorld.Player;
            var maps = new List<ArenaMapId>();
            for (int round = 1; round <= 5; round++)
            {
                var match = Match;
                yield return Until(() => match.State == RoundState.Fight, 5);
                maps.Add(ArenaMaps.Current);
                // Desde la tercera ronda el bot de sombra lleva Marca de penumbra + Velo de sombras + Dardo (los dos que no lleva el trío recomendado).
                if (round == 3)
                {
                    var shadowBot = ArenaWorld.Wizards.FirstOrDefault(w => w && w.Brain is DuelAI && w.Element == Element.Shadow);
                    if (shadowBot) { shadowBot.Kit.Trio = new[] { 2, 4, 0 }; Note("Ronda 3: el bot de sombra cambia a " + SpellBook.TrioName(Element.Shadow, shadowBot.Kit.Trio)); }
                }
                // La persona (sombra) se queda en un rincón: la ronda la juegan los bots.
                if (me && !me.IsDead) me.Teleport(new Vector3(-9.6f, 0, 7.6f));
                Time.timeScale = 4;
                float start = Time.realtimeSinceStartup, gameStart = Time.time;
                bool shot = false;
                while (match.State == RoundState.Fight && Time.realtimeSinceStartup - start < 45)
                {
                    if (!shot && round <= 2 && Time.time - gameStart > 8 && match.AliveCount >= 5)
                    {
                        shot = true;
                        Time.timeScale = 1;
                        yield return Wait(.15f);
                        yield return Shot(round == 1 ? "20-copa-3v3-clases-nuevas-" + ArenaMaps.Def.Short.ToLowerInvariant() : "21-copa-3v3-clases-nuevas-" + ArenaMaps.Def.Short.ToLowerInvariant());
                        Time.timeScale = 4;
                    }
                    yield return null;
                }
                Time.timeScale = 1;
                int effects = TimedEffect.All.Count + IceWall.Active.Count;
                if (match.State == RoundState.Fight)
                {
                    int weaker = ArenaWorld.Wizards.Where(w => w && !w.IsDead && w.Look.TeamIndex == 0).Sum(w => w.Health) < ArenaWorld.Wizards.Where(w => w && !w.IsDead && w.Look.TeamIndex == 1).Sum(w => w.Health) ? 0 : 1;
                    yield return ForceTeamWin(1 - weaker);
                }
                yield return Wait(1f);
                Note($"Ronda {round} en {ArenaMaps.Name(maps.Last())}: {(match.Draw ? "empate" : "gana " + BattleRoster.TeamTag(match.WinnerTeam))} · {effects} efectos activos al terminar · marcador {match.TeamWins[0]}-{match.TeamWins[1]}");
                if (match.CupOver) break;
                yield return Until(() => match.CanRematch, 5);
                yield return KeyTap(Key.Enter);
                yield return Wait(.4f);
                Check(TimedEffect.All.Count == 0 && SpellTarget.Live.Count == 0 && IceWall.Active.Count == 0 && ArenaWorld.Wizards.All(w => !w || w.Health == Max && !w.IsRooted && !w.IsMarked && !w.HasThorn),
                    $"Ronda {round + 1}: empieza sin zonas, flores, vainas, señuelos ni muros de la anterior y con todos a plena vida");
            }
            Check(maps.Count >= 2 && maps.Distinct().Count() == 2, "La copa alterna las dos arenas (" + string.Join(", ", maps.Select(m => ArenaMaps.Name(m))) + ")");
            var newClassSpells = new[] { Element.Earth, Element.Nature, Element.Shadow }.SelectMany(SpellBook.ForElement).ToList();
            Note("Hechizos lanzados por los bots: " + string.Join(" · ", SpellStats.ByBots.OrderByDescending(p => p.Value).Select(p => SpellBook.Get(p.Key).Name + " ×" + p.Value)));
            Note("Decisiones observadas: " + string.Join(" · ", DuelAI.DecisionCounts.OrderByDescending(p => p.Value).Take(30).Select(p => p.Key + " ×" + p.Value)));
            foreach (var entry in DuelAI.Log.Take(20)) Note("    " + entry);
            int used = newClassSpells.Count(id => SpellStats.Bots(id) > 0);
            Check(used >= 13, $"Los bots usan {used} de los 15 hechizos de las clases nuevas en rondas normales");
            Check(new[] { Element.Earth, Element.Nature, Element.Shadow }.All(el => ArenaWorld.Wizards.Where(w => w && w.Brain is DuelAI && w.Element == el)
                    .All(w => Enumerable.Range(0, 3).Count(k => SpellStats.Bots(w.Kit.SlotSpell(k)) > 0) >= 2)),
                "Cada bot usa al menos dos de sus tres botones");
        }
    }
}
