using System.Collections.Generic;
using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Rival sencillo controlado por la computadora. Cada fotograma:
    /// 1) recuerda dónde VIO a su oponente hace <c>TiempoDeReaccion</c> segundos (no conoce el presente ni el futuro);
    /// 2) se acerca o se aleja para mantener su distancia preferida y se mueve de lado, cambiando de sentido a ratos;
    /// 3) si te ve y le toca atacar, fija una dirección con un error aleatorio, la anuncia con una línea violeta
    ///    durante <c>AvisoDeDisparo</c> segundos y dispara en esa dirección (aunque te hayas movido);
    /// 4) si ve venir una bola de fuego hacia él, a veces esquiva hacia un lado;
    /// 5) de vez en cuando lanza el sello donde te vio.
    /// En la Batalla de magos elige objetivo entre los rivales vivos (personas o bots): el más cercano que ve,
    /// con algo de preferencia por el actual; cambia cuando su objetivo cae y lo revisa cada pocos segundos.
    /// Usa exactamente las mismas acciones y recargas que el jugador, a través de <see cref="Wizard"/>.
    /// La dificultad (<see cref="GameSettings.Difficulty"/>) solo cambia estos valores de decisión.
    /// </summary>
    public sealed class DuelAI : WizardBrain
    {
        [Tooltip("Ajustes del rival (velocidad, frecuencia de ataque, precisión...). Si se deja vacío se carga Resources/DuelAISettings.")]
        public DuelAISettings Settings;
        [Tooltip("Mago al que ataca. Si se deja vacío, busca al mago del otro bando.")]
        public Wizard Opponent;

        /// <summary>Qué está haciendo (se muestra en el Inspector y ayuda a depurar).</summary>
        public string State { get; private set; } = "Esperando";
        public int AttacksStarted { get; private set; }
        public int DodgesTried { get; private set; }
        public int SealsCast { get; private set; }
        /// <summary>Veces que ha cambiado de objetivo y si alguna vez ha atacado a otro bot (para las pruebas).</summary>
        public int TargetSwitches { get; private set; }
        public bool EverTargetedBot { get; private set; }
        /// <summary>Prueba: si tiene valor, el bot solo camina hasta ese punto usando la navegación (sin atacar).</summary>
        public Vector3? GoTo;
        /// <summary>Prueba: el bot se queda quieto y no ataca (para situaciones preparadas).</summary>
        public bool Hold;
        /// <summary>Solo para pruebas: decide y ataca con normalidad, pero no se mueve de su sitio.</summary>
        public bool Anchor;
        /// <summary>Pruebas: la primera vez que se aparta de cada zona, de qué hechizo era y cuántos segundos llevaba en el suelo.</summary>
        public static readonly List<(SpellId spell, float age)> ZoneReactions = new List<(SpellId, float)>();
        /// <summary>Cuándo vio por primera vez cada zona peligrosa: como con los proyectiles, solo se aparta tras su tiempo de reacción.</summary>
        readonly Dictionary<TimedEffect, float> zonesSpotted = new Dictionary<TimedEffect, float>();
        readonly HashSet<TimedEffect> zonesSeen = new HashSet<TimedEffect>();
        /// <summary>Veces que ha seguido un camino de la rejilla porque el directo estaba bloqueado (para las pruebas).</summary>
        public int PathFollows { get; private set; }
        readonly List<Vector3> path = new List<Vector3>();
        float nextPath = -10;
        Vector3 pathGoal;
        /// <summary>Valores con los que está decidiendo ahora (según la dificultad elegida).</summary>
        public DuelAITuning Tuning { get; private set; }

        struct Sample { public float Time; public Vector3 Position; }
        readonly List<Sample> memory = new List<Sample>();
        readonly Dictionary<MagicProjectile, float> spotted = new Dictionary<MagicProjectile, float>();
        readonly HashSet<MagicProjectile> judged = new HashSet<MagicProjectile>();
        bool winding;
        float windup, nextAttack, nextSealTry, strafeSign = 1, nextStrafeFlip, stuck, nextRetarget;
        Vector3 lockedDirection;
        // A 2 m de los muros del mapa actual (8,6 × 6,6 m en el Patio y el Claustro).
        static float LimitX => ArenaMaps.HalfX - 2.07f;
        static float LimitZ => ArenaMaps.HalfZ - 2.07f;

        void Awake() { ResetBrain(); }

        public override void ResetBrain()
        {
            memory.Clear();
            spotted.Clear();
            judged.Clear();
            winding = false;
            windup = 0;
            stuck = 0;
            float now = Time.time;
            nextAttack = now + Random.Range(.5f, 1f);
            nextSealTry = now + 2;
            strafeSign = Random.value < .5f ? -1 : 1;
            nextStrafeFlip = now + Random.Range(1.2f, 2.5f);
            nextRetarget = 0;
            path.Clear();
            nextPath = -10;
            State = "Esperando";
        }

        public override WizardCommand Think(Wizard self, float dt)
        {
            if (!Settings) Settings = DuelAISettings.Load();
            // La dificultad se lee cada fotograma: cambiarla en la pausa afecta ya a la ronda en curso.
            var s = Settings.For(GameSettings.Difficulty);
            // Con el abanico de brasas como disparo, se acerca más (es de corto alcance).
            if (self.Kit && ShortRangeOnly(self.Kit))
                s.DistanciaPreferida = Mathf.Min(s.DistanciaPreferida, 3.2f);
            // Golpes cercanos listos (tajo de vendaval, martillo, latigazo): se acerca a su distancia buena.
            float reach = self.Kit ? PreferredReach(self) : 0;
            if (reach > 0) s.DistanciaPreferida = Mathf.Min(s.DistanciaPreferida, reach);
            Tuning = s;
            var command = new WizardCommand();
            float now = Time.time;
            if (Hold) { State = "Quieto (prueba)"; return new WizardCommand(); }
            if (GoTo.HasValue)
            {
                State = "Caminando (prueba)";
                Vector3 dir = PathDirection(self.transform.position, GoTo.Value, now, true);
                return new WizardCommand { Move = dir * s.Velocidad, HasAim = true, AimPoint = self.transform.position + (dir.sqrMagnitude > .01f ? dir : self.AimDirection) * 5 + Vector3.up * ArenaWorld.ShotHeight };
            }
            if (ArenaWorld.Mode == ArenaMode.Battle)
            {
                if (!Opponent || Opponent.IsDead || now >= nextRetarget) Retarget(self, now);
            }
            else if (!Opponent || Opponent == self) Opponent = FindOpponent(self);
            if (!Opponent || Opponent.IsDead || !self.CombatActive)
            {
                winding = false;
                State = !Opponent || Opponent.IsDead ? "Sin rival" : "Esperando la señal";
                if (Opponent)
                {
                    command.HasAim = true;
                    command.AimPoint = Opponent.transform.position + Vector3.up * ArenaWorld.ShotHeight;
                }
                return command;
            }

            // 1) Percepción con retraso: dónde estaba el oponente hace TiempoDeReaccion segundos.
            Remember(now, Opponent.transform.position);
            Vector3 seen = Perceived(now - s.TiempoDeReaccion);
            Vector3 me = self.transform.position;
            Vector3 to = seen - me;
            to.y = 0;
            float distance = to.magnitude;
            Vector3 toward = distance > .01f ? to / distance : self.AimDirection;
            bool sight = HasLineOfSight(self, me, seen);

            // 2) Movimiento: mantener distancia y moverse de lado.
            Vector3 move = Vector3.zero;
            // Si el camino recto hacia el rival está cortado (fuente, jardinera, muro de hielo...) o no lo ve, sigue la rejilla.
            Vector3 approach = toward;
            bool routed = false;
            if (!sight || ArenaNav.StraightBlocked(me, me + toward * Mathf.Min(distance, 2.2f)))
            {
                Vector3 viaPath = PathDirection(me, seen, now, false);
                if (viaPath.sqrMagnitude > .01f) { approach = viaPath; routed = true; }
            }
            // Con un golpe cercano listo (martillo, tajo, latigazo) mantiene una franja estrecha alrededor de su distancia buena.
            float slack = reach > 0 ? .35f : 1.2f;
            if (distance > s.DistanciaPreferida + slack || routed && !sight) move += approach;
            else if (distance < s.DistanciaPreferida - slack) move -= toward;
            if (now >= nextStrafeFlip) { strafeSign = -strafeSign; nextStrafeFlip = now + Random.Range(1.2f, 2.8f); }
            Vector3 side = new Vector3(-toward.z, 0, toward.x) * strafeSign;
            if (OutOfBounds(me + side * 1.5f)) { strafeSign = -strafeSign; side = -side; }
            move += side * (sight ? .7f : routed ? .25f : 1.1f);
            if (!sight && !routed) move += toward * .4f; // sin visión: rodea la cobertura acercándose un poco
            move += BoundsPush(me);
            // Sale de las zonas de aviso enemigas (sello de brasas y baliza de tormenta).
            foreach (var seal in EmberSeal.Active)
            {
                if (!seal || seal.Team == self.Team || !seal.IsWarning) continue;
                Vector3 off = me - seal.transform.position;
                off.y = 0;
                if (off.magnitude < EmberSeal.Radius + .6f) move += (off.sqrMagnitude > .01f ? off.normalized : -toward) * 1.8f;
            }
            foreach (var beacon in StormBeacon.Active)
            {
                if (!beacon || beacon.Team == self.Team || beacon.Struck) continue;
                Vector3 off = me - beacon.Center;
                off.y = 0;
                if (off.magnitude < beacon.Radius + .6f) { move += (off.sqrMagnitude > .01f ? off.normalized : -toward) * 1.8f; Decide(self, "sale de la zona de una baliza enemiga"); }
            }
            // Zonas, líneas y rejillas de los hechizos de la ampliación (ascuas, raíces, derrumbe, arco...).
            foreach (var effect in TimedEffect.All)
            {
                if (!effect || effect.Finished || effect.Team == self.Team) continue;
                if (!effect.Dangerous(self, out Vector3 away)) continue;
                // La ve con el mismo retraso que a ti y a tus proyectiles: hasta pasado su tiempo de reacción no se aparta.
                if (zonesSpotted.Count > 32)
                    { var stale = new List<TimedEffect>(); foreach (var z in zonesSpotted.Keys) if (!z || z.Finished) stale.Add(z); foreach (var z in stale) zonesSpotted.Remove(z); }
                if (!zonesSpotted.TryGetValue(effect, out float spottedAt)) { zonesSpotted[effect] = now; continue; }
                if (now - spottedAt < s.TiempoDeReaccion) continue;
                if (zonesSeen.Count > 32) zonesSeen.RemoveWhere(z => !z || z.Finished);
                if (zonesSeen.Add(effect)) ZoneReactions.Add((effect.Spell, effect.Life));
                move += away * 1.8f;
                Decide(self, "se aparta de " + Lower(SpellBook.Get(effect.Spell).Name));
            }
            // Si apenas avanza (atascado contra una columna), cambia de sentido.
            if (move.sqrMagnitude > .1f && self.Motor.velocity.magnitude < 1f) stuck += dt; else stuck = 0;
            if (stuck > .35f) { strafeSign = -strafeSign; stuck = 0; nextStrafeFlip = now + Random.Range(1f, 2f); }
            command.Move = move.sqrMagnitude > .001f ? move.normalized * s.Velocidad : Vector3.zero;
            if (winding) command.Move *= .35f; // se frena mientras apunta: otra pista de que va a disparar
            // Mientras prepara su martillo (el golpe le acompaña), planta los pies para que caiga donde apuntó.
            if (TimedEffect.Find<QuarryHammer>(h => h.Caster == self && !h.Struck)) command.Move = Vector3.zero;
            if (Anchor) command.Move = Vector3.zero;
            command.HasAim = true;
            command.AimPoint = seen + Vector3.up * ArenaWorld.ShotHeight;
            State = sight ? "Rodeando" : "Buscando ángulo";

            // Hechizos equipados: el de disparo (en línea) se usa con aviso; los demás, según la situación.
            var kit = self.Kit;
            var spells = new SpellId[SpellBook.Slots];
            for (int i = 0; i < spells.Length; i++) spells[i] = kit ? kit.SlotSpell(i) : (i == 0 ? SpellId.Fireball : SpellId.EmberSeal);
            // Disparo principal del bot: el primer hechizo en línea equipado (si hay varios, el de más alcance).
            int attackSlot = -1;
            for (int i = 0; i < spells.Length; i++)
                if (IsShot(spells[i]) && (attackSlot < 0 || AttackRange(spells[i]) > AttackRange(spells[attackSlot]))) attackSlot = i;
            SpellId attackSpell = attackSlot >= 0 ? spells[attackSlot] : spells[0];
            float attackWait = attackSlot >= 0 ? self.SlotWait(attackSlot) : 1;
            float attackRange = AttackRange(attackSpell);
            bool acted = false;

            // 4) Defensa: solo reacciona a proyectiles que ya ha visto venir durante TiempoDeReaccion.
            var threat = Threat(self, now, s.TiempoDeReaccion);
            if (threat && judged.Add(threat))
            {
                Vector3 across = new Vector3(-threat.Direction.z, 0, threat.Direction.x);
                Vector3 away = me - threat.transform.position;
                if (Vector3.Dot(away, across) < 0) across = -across;
                if (OutOfBounds(me + across * 3)) across = -across;
                int whirl = SlotWith(kit, SpellId.Whirlwind), armor = SlotWith(kit, SpellId.FrostArmor), gust = SlotWith(kit, SpellId.GaleStep);
                if (whirl >= 0 && SlotReady(self, whirl) && Random.value < .85f)
                {
                    // Remolino entre el mago y el disparo que llega.
                    Vector3 toShot = threat.transform.position - me;
                    toShot.y = 0;
                    Vector3 spot = me + toShot.normalized * Mathf.Clamp(toShot.magnitude * .55f, 1.2f, 2.2f);
                    Press(ref command, whirl, spot);
                    Decide(self, "interpone un remolino ante un disparo");
                    acted = true;
                }
                else if (armor >= 0 && SlotReady(self, armor) && Random.value < .8f)
                {
                    Press(ref command, armor, me);
                    Decide(self, "se protege con la armadura de escarcha ante un disparo");
                    acted = true;
                }
                else if (DefendAgainstShot(ref command, self, kit, threat, me, across))
                {
                    acted = true;
                }
                else if (self.DashWait <= 0 && Random.value < s.ProbabilidadDeEsquiva)
                {
                    command.DashPressed = true;
                    command.Move = across * s.Velocidad;
                    DodgesTried++;
                    State = "Esquivando";
                }
                else if (gust >= 0 && SlotReady(self, gust) && Random.value < s.ProbabilidadDeEsquiva)
                {
                    command.Move = across * s.Velocidad;
                    Press(ref command, gust, me);
                    Decide(self, "se aparta con el paso de vendaval");
                    acted = true;
                }
            }

            // 3) Ataque anunciado: fija la dirección con error y la mantiene durante el aviso.
            if (!acted && !winding && attackSlot >= 0 && now >= nextAttack && sight && distance < attackRange && attackWait <= 0)
            {
                winding = true;
                windup = 0;
                windSlot = attackSlot;
                // La chispa es precisa: la mitad de error.
                float error = attackSpell == SpellId.Spark ? s.ErrorDePunteria * .5f : s.ErrorDePunteria;
                lockedDirection = Quaternion.Euler(0, Random.Range(-error, error), 0) * toward;
                // Una vaina propia con un rival al lado: la detona de un disparo. Un señuelo rival cerca: a veces cae en el engaño.
                if (PodToDetonate(self, me, out Vector3 pod)) { lockedDirection = Flat(pod - me).normalized; Decide(self, "detona su vaina explosiva con un disparo"); }
                else if (DecoyToShoot(self, me, out Vector3 decoy)) { lockedDirection = Flat(decoy - me).normalized; Decide(self, "dispara a un señuelo (cae en el engaño)"); }
                AttacksStarted++;
            }
            if (winding)
            {
                windup += dt;
                command.AimPoint = me + lockedDirection * 10 + Vector3.up * ArenaWorld.ShotHeight;
                command.Telegraph = Mathf.Clamp01(windup / Mathf.Max(.05f, s.AvisoDeDisparo));
                State = "Apuntando";
                if (windup >= s.AvisoDeDisparo)
                {
                    SetPressed(ref command, windSlot);
                    winding = false;
                    nextAttack = now + s.IntervaloDeAtaque * Random.Range(.75f, 1.25f);
                }
            }
            else if (!acted && !sight && now >= nextSealTry && TryBankShot(ref command, self, kit, me, seen))
            {
                // 4 bis) Sin línea directa: tiro de esquina con el disco de hielo (rebota en una pared de la arena).
                nextSealTry = now + 1.2f;
            }
            else if (!acted)
            {
                // 5) Los demás hechizos equipados, cada uno con su decisión.
                // Empieza cada vez por un botón distinto: así usa sus tres hechizos y no solo el primero.
                utilityStart = (utilityStart + 1) % spells.Length;
                for (int k = 0; k < spells.Length && !acted; k++)
                {
                    int slot = (utilityStart + k) % spells.Length;
                    if (slot == attackSlot) continue;
                    var spell = spells[slot];
                    if (!SlotReady(self, slot)) continue;
                    acted = UseUtility(ref command, self, s, spell, slot, me, seen, toward, distance, sight, now);
                }
            }
            return command;
        }

        /// <summary>Disparos en línea (se lanzan con aviso, como la bola de fuego).</summary>
        /// <summary>¿El único disparo equipado es de corto alcance (abanico)? Entonces el bot se acerca más.</summary>
        static bool ShortRangeOnly(SpellKit kit)
        {
            bool shortShot = false, longShot = false;
            for (int i = 0; i < SpellBook.Slots; i++)
            {
                var id = kit.SlotSpell(i);
                if (!IsShot(id)) continue;
                if (AttackRange(id) < 6) shortShot = true; else longShot = true;
            }
            return shortShot && !longShot;
        }

        static bool IsShot(SpellId id) =>
            id == SpellId.Fireball || id == SpellId.IceShard || id == SpellId.WaterPulse || id == SpellId.EmberFan ||
            id == SpellId.AirBlade || id == SpellId.Spark || id == SpellId.ChainLightning ||
            id == SpellId.Pebble || id == SpellId.Thorn || id == SpellId.ShadowDart;

        int utilityStart;
        /// <summary>Tiros de esquina con el disco que ha anunciado (pruebas e informe).</summary>
        public int BankShots { get; private set; }
        /// <summary>Último tornado: cuánto se adelantó al movimiento del rival (metros).</summary>
        public float LastTornadoLead { get; private set; }

        /// <summary>Distancia a la que conviene estar para el golpe cercano que esté listo (0 si no hay ninguno).</summary>
        static float PreferredReach(Wizard self)
        {
            float best = 0;
            for (int i = 0; i < SpellBook.Slots; i++)
            {
                if (self.SlotWait(i) > 0) continue;
                var id = self.Kit.SlotSpell(i);
                float r = id == SpellId.GaleSlash ? ElementSettings.Wind.RadioVendaval * .75f
                    : id == SpellId.QuarryHammer ? (ElementSettings.Earth.InicioPunta + ElementSettings.Earth.AlcanceMartillo) * .5f
                    : id == SpellId.BriarLash ? ElementSettings.Nature.LargoLatigo - .6f : 0;
                if (r > 0 && (best == 0 || r < best)) best = r;
            }
            return best;
        }

        /// <summary>
        /// Tiro de esquina: refleja la posición del rival en cada pared de la arena y comprueba que el camino de ida (hasta la pared) y
        /// el de vuelta (hasta el rival) están libres y caben en el recorrido del disco. Apunta a la pared y lanza.
        /// </summary>
        bool TryBankShot(ref WizardCommand command, Wizard self, SpellKit kit, Vector3 me, Vector3 seen)
        {
            int slot = SlotWith(kit, SpellId.IceDisc);
            if (slot < 0 || !SlotReady(self, slot)) return false;
            // Donde rebota de verdad el centro del disco: la cara interior de los muros exteriores (centro a 11 y 9 m, grosor 0,65 m)
            // menos el radio con el que el disco toca la cobertura. El muro sur también cuenta: su barrera de disparos mide lo que los otros.
            const float wallX = 11 - .325f - .17f, wallZ = 9 - .325f - .17f;
            float hx = wallX, hz = wallZ, range = ElementSettings.Ice.AlcanceDisco;
            Vector3 a = Flat(me), b = Flat(seen);
            var mirrors = new[] { new Vector3(2 * hx - b.x, 0, b.z), new Vector3(-2 * hx - b.x, 0, b.z), new Vector3(b.x, 0, 2 * hz - b.z), new Vector3(b.x, 0, -2 * hz - b.z) };
            for (int k = 0; k < mirrors.Length; k++)
            {
                Vector3 m = mirrors[k], d = m - a;
                if (d.magnitude > range || d.sqrMagnitude < .01f) continue;
                float t = k < 2 ? ((k == 0 ? hx : -hx) - a.x) / d.x : ((k == 2 ? hz : -hz) - a.z) / d.z;
                if (t <= 0 || t >= 1 || float.IsNaN(t)) continue;
                Vector3 wall = a + d * t;
                if (!HasLineOfSight(self, a, wall) || !HasLineOfSight(self, wall, b)) continue;
                // Se anuncia como un disparo: la línea de aviso apunta a la pared durante el aviso y luego lanza (con su error de puntería).
                float error = Tuning.ErrorDePunteria * .6f;
                winding = true;
                windup = 0;
                windSlot = slot;
                lockedDirection = Quaternion.Euler(0, Random.Range(-error, error), 0) * d.normalized;
                AttacksStarted++;
                BankShots++;
                Decide(self, "anuncia un tiro de esquina con el disco de hielo (rebote en la pared)");
                return true;
            }
            return false;
        }

        static void AimAlong(ref WizardCommand command, Vector3 me, Vector3 direction, int slot)
        {
            command.HasAim = true;
            command.AimPoint = Flat(me) + direction.normalized * 6 + Vector3.up * ArenaWorld.ShotHeight;
            SetPressed(ref command, slot);
        }

        /// <summary>Otro rival vivo cerca del objetivo (para los ataques que alcanzan a varios).</summary>
        Wizard SecondNear(Wizard self, Vector3 around, float range)
        {
            foreach (var w in ArenaWorld.Wizards)
                if (w && w != Opponent && !w.IsDead && w.Team != self.Team && (Flat(w.transform.position) - Flat(around)).magnitude <= range) return w;
            return null;
        }

        static string Lower(string s) => s.ToLowerInvariant();
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);

        /// <summary>Defensas de la ampliación ante un disparo que llega: espejo, burbuja, coraza, ojo del huracán o señuelo.</summary>
        bool DefendAgainstShot(ref WizardCommand command, Wizard self, SpellKit kit, MagicProjectile threat, Vector3 me, Vector3 across)
        {
            int mirror = SlotWith(kit, SpellId.FrostMirror), bubble = SlotWith(kit, SpellId.GuardBubble), carapace = SlotWith(kit, SpellId.StoneCarapace);
            int eye = SlotWith(kit, SpellId.HurricaneEye), decoy = SlotWith(kit, SpellId.Decoy);
            Vector3 toShot = Flat(threat.transform.position - me);
            if (mirror >= 0 && SlotReady(self, mirror) && threat.Element != Element.Fire && toShot.magnitude > 2.2f && Random.value < .75f)
            {
                Press(ref command, mirror, me + toShot.normalized * 1.6f);
                Decide(self, "levanta un espejo de escarcha ante un disparo");
                return true;
            }
            if (bubble >= 0 && SlotReady(self, bubble) && Random.value < .75f)
            {
                Press(ref command, bubble, me);
                Decide(self, "se protege con la burbuja guardiana");
                return true;
            }
            if (carapace >= 0 && SlotReady(self, carapace) && Random.value < .55f)
            {
                Press(ref command, carapace, me);
                Decide(self, "se cubre con la coraza pétrea ante un disparo");
                return true;
            }
            if (decoy >= 0 && SlotReady(self, decoy) && Random.value < .5f)
            {
                Press(ref command, decoy, me + across * 1.5f);
                command.Move = -across * Tuning.Velocidad;
                Decide(self, "deja un señuelo y se aparta");
                return true;
            }
            if (eye >= 0 && SlotReady(self, eye) && Random.value < .35f)
            {
                Press(ref command, eye, me);
                Decide(self, "se envuelve en el ojo del huracán");
                return true;
            }
            return false;
        }

        /// <summary>¿Hay una vaina propia, a la vista y a tiro, con un rival junto a ella?</summary>
        bool PodToDetonate(Wizard self, Vector3 me, out Vector3 pod)
        {
            pod = Vector3.zero;
            float radius = ElementSettings.Nature.RadioVaina;
            foreach (var e in TimedEffect.All)
            {
                if (!(e is SeedPod p) || p.Finished || !p.Alive || p.Caster != self) continue;
                if ((p.Center - Flat(me)).magnitude > 10 || !HasLineOfSight(self, me, p.Center)) continue;
                foreach (var w in ArenaWorld.Wizards)
                    if (w && !w.IsDead && w.Team != self.Team && (Flat(w.transform.position) - p.Center).magnitude < radius) { pod = p.Center; return true; }
            }
            return false;
        }

        /// <summary>Un señuelo rival cerca de su objetivo: a veces lo toma por el mago de verdad.</summary>
        bool DecoyToShoot(Wizard self, Vector3 me, out Vector3 target)
        {
            target = Vector3.zero;
            foreach (var e in TimedEffect.All)
            {
                if (!(e is Decoy d) || d.Finished || d.Team == self.Team) continue;
                if ((d.Center - Flat(me)).magnitude > 11 || !HasLineOfSight(self, me, d.Center)) continue;
                if (Random.value > .5f) return false;
                target = d.Center;
                return true;
            }
            return false;
        }

        /// <summary>Hechizos de la ampliación que no son el disparo principal: cada uno con una decisión que tiene sentido para él.</summary>
        bool UseNewUtility(ref WizardCommand command, Wizard self, DuelAITuning s, SpellId spell, int slot, Vector3 me, Vector3 seen, Vector3 toward, float distance)
        {
            var info = SpellBook.Get(spell);
            float range = info.Range();
            Vector3 side = new Vector3(-toward.z, 0, toward.x) * strafeSign;
            bool opponentHeld = Opponent && (Opponent.IsRooted || Opponent.IsSlowed);
            switch (spell)
            {
                case SpellId.EmberTrail:
                    if (distance > 5) return false;
                    Press(ref command, slot, me);
                    Decide(self, "deja un rastro de ascuas con el rival cerca");
                    return true;
                case SpellId.FlameNova:
                    if (distance > ElementSettings.Fire.RadioNova + .4f) return false;
                    Press(ref command, slot, me);
                    Decide(self, "estalla la nova ígnea con un rival encima");
                    return true;
                case SpellId.FrostMirror:
                    if (distance > 9 || Random.value > .3f) return false;
                    Press(ref command, slot, me + toward * Mathf.Clamp(distance * .4f, info.MinRange(), range));
                    Decide(self, "levanta un espejo de escarcha hacia el rival");
                    return true;
                case SpellId.FrostPrison:
                    if (distance > range || !opponentHeld && Random.value > .4f) return false;
                    Press(ref command, slot, seen);
                    Decide(self, "encierra a un rival en la prisión de escarcha");
                    return true;
                case SpellId.GuardBubble:
                {
                    // Para un aliado herido; si no, para sí mismo cuando el rival está cerca.
                    foreach (var ally in ArenaWorld.Wizards)
                        if (ally && ally != self && !ally.IsDead && ally.Team == self.Team && ally.Health < Wizard.MaxHealth * .6f && (Flat(ally.transform.position) - Flat(me)).magnitude < range)
                        {
                            Press(ref command, slot, ally.transform.position);
                            Decide(self, "protege a un aliado herido con la burbuja");
                            return true;
                        }
                    if (distance > 5) return false;
                    Press(ref command, slot, me);
                    Decide(self, "se protege con la burbuja guardiana");
                    return true;
                }
                case SpellId.BreakingWave:
                    if (distance > ElementSettings.Water.AlcanceOla - .5f || Random.value > .6f) return false;
                    Aim(ref command, seen, slot);
                    Decide(self, "empuja con la ola rompiente");
                    return true;
                case SpellId.CrossCut:
                case SpellId.Rockfall:
                case SpellId.Roots:
                case SpellId.Bramble:
                case SpellId.DarkEcho:
                    if (distance > range + .5f || Random.value >= s.ProbabilidadDeSello + .2f) return false;
                    Press(ref command, slot, seen);
                    Decide(self, (spell == SpellId.CrossCut ? "lanza el tajo cruzado" : spell == SpellId.Rockfall ? "provoca un derrumbe" : spell == SpellId.Roots ? "intenta atrapar con raíces" :
                        spell == SpellId.Bramble ? "siembra un zarzal" : "lanza el eco oscuro") + " donde vio al rival");
                    return true;
                case SpellId.HurricaneEye:
                    if (distance > ElementSettings.Wind.RadioHuracan + 1.2f) return false;
                    Press(ref command, slot, me);
                    Decide(self, "se envuelve en el ojo del huracán");
                    return true;
                case SpellId.VoltLance:
                    if (distance > ElementSettings.Lightning.AlcanceLanza - .5f || !opponentHeld && Random.value > .5f) return false;
                    Aim(ref command, seen, slot);
                    Decide(self, opponentHeld ? "carga la lanza voltaica contra un rival frenado" : "carga la lanza voltaica");
                    return true;
                case SpellId.ConductorArc:
                    if (distance > range + 1) return false;
                    Press(ref command, slot, seen + side * .5f);
                    Decide(self, "tiende un arco conductor hacia el rival");
                    return true;
                case SpellId.RockPillar:
                    if (distance > range + .5f) return false;
                    if (Random.value < .5f) { Press(ref command, slot, seen); Decide(self, "levanta un pilar bajo el rival"); }
                    else { Press(ref command, slot, me + toward * Mathf.Clamp(distance * .5f, 1.4f, range)); Decide(self, "levanta un pilar como cobertura"); }
                    return true;
                case SpellId.SeismicFault:
                    if (distance > ElementSettings.Earth.Tramos * ElementSettings.Earth.LargoTramo + .3f) return false;
                    Aim(ref command, seen, slot);
                    Decide(self, "lanza la falla sísmica");
                    return true;
                case SpellId.StoneCarapace:
                    if (distance > 4.5f && self.Health > Wizard.MaxHealth * .5f) return false;
                    Press(ref command, slot, me);
                    Decide(self, "se cubre con la coraza pétrea");
                    return true;
                case SpellId.LifeFlower:
                {
                    bool hurt = self.Health < Wizard.MaxHealth * .75f;
                    foreach (var ally in ArenaWorld.Wizards)
                        if (ally && ally != self && !ally.IsDead && ally.Team == self.Team && ally.Health < Wizard.MaxHealth * .75f && (Flat(ally.transform.position) - Flat(me)).magnitude < 4) hurt = true;
                    if (!hurt || TimedEffect.Find<LifeFlower>(f => f.Caster == self)) return false;
                    Press(ref command, slot, me - toward * 1.2f);
                    Decide(self, "planta una flor vital junto a los heridos");
                    return true;
                }
                case SpellId.SeedPod:
                    if (distance > range + 1.5f) return false;
                    Press(ref command, slot, seen - toward * .9f + side * .4f);
                    Decide(self, "planta una vaina explosiva junto al rival");
                    return true;
                case SpellId.ShadowVeil:
                    if (distance > 9 || Random.value > .4f) return false;
                    Press(ref command, slot, me);
                    Decide(self, "se oculta bajo el velo de sombras");
                    return true;
                case SpellId.Decoy:
                    if (distance > 8 || Random.value > .35f) return false;
                    Press(ref command, slot, me + side * 2);
                    Decide(self, "deja un señuelo a su lado");
                    return true;
                case SpellId.PenumbraMark:
                    if (distance > ElementSettings.Shadow.AlcanceMarca - .5f || Opponent && Opponent.IsMarked) return false;
                    Aim(ref command, seen, slot);
                    Decide(self, "marca al rival con la penumbra");
                    return true;
                // ---------- Ataques de la etapa «40 hechizos de ataque» ----------
                case SpellId.GlacialRidge:
                    if (distance > ElementSettings.Ice.PicosCresta * ElementSettings.Ice.LargoPico + .2f) return false;
                    Aim(ref command, seen, slot);
                    Decide(self, "lanza la cresta glacial en línea");
                    return true;
                case SpellId.Fragmentation:
                {
                    var v = ElementSettings.Ice;
                    if (distance > v.AlcanceFragmentacion + 1 || distance < v.MinimoFragmentacion) return false;
                    var other = SecondNear(self, seen, 5);
                    if (other)
                    {
                        // Se abre antes de los dos: cada fragmento busca a uno.
                        Vector3 mid = (Flat(seen) + Flat(other.transform.position)) * .5f;
                        Press(ref command, slot, mid - (mid - Flat(me)).normalized * 2.2f);
                        Decide(self, "abre la fragmentación delante de dos rivales");
                    }
                    else { Press(ref command, slot, seen + toward * .6f); Decide(self, "lanza el cristal de fragmentación"); }
                    return true;
                }
                case SpellId.IceDisc:
                    if (distance > 12 || Random.value > .5f) return false;
                    Aim(ref command, seen, slot);
                    Decide(self, "lanza el disco de hielo en línea");
                    return true;
                case SpellId.IceFangs:
                case SpellId.Geyser:
                case SpellId.SpectralExecutioner:
                    if (distance > range + .3f || Random.value >= s.ProbabilidadDeSello + .25f) return false;
                    Press(ref command, slot, seen);
                    Decide(self, spell == SpellId.IceFangs ? "cierra los colmillos de hielo sobre el rival" : spell == SpellId.Geyser ? "levanta un géiser bajo el rival" : "invoca al verdugo junto al rival");
                    return true;
                case SpellId.PressureBubble:
                    if (distance > range + .5f) return false;
                    Press(ref command, slot, seen);
                    Decide(self, "lanza la burbuja de presión");
                    return true;
                case SpellId.GaleSlash:
                    if (distance > ElementSettings.Wind.RadioVendaval + .2f) return false;
                    Aim(ref command, seen, slot);
                    Decide(self, "barre con el tajo de vendaval de cerca");
                    return true;
                case SpellId.WanderingTornado:
                {
                    if (distance > 9 || Random.value > .6f) return false;
                    // Es lento: apunta hacia donde va el rival (lo que ve con su retraso de reacción), con algo de error.
                    var v = ElementSettings.Wind;
                    float now = Time.time, lag = s.TiempoDeReaccion;
                    Vector3 velocity = (Perceived(now - lag) - Perceived(now - lag - .3f)) / .3f;
                    velocity.y = 0;
                    float time = Mathf.Min(2.4f, distance / Mathf.Max(.5f, v.VelocidadTornado));
                    Vector3 lead = velocity * time * .8f;
                    if (lead.magnitude > 4) lead = lead.normalized * 4;
                    Vector3 target = seen + lead;
                    Vector3 dir = Quaternion.Euler(0, Random.Range(-s.ErrorDePunteria, s.ErrorDePunteria), 0) * Flat(target - me);
                    LastTornadoLead = lead.magnitude;
                    AimAlong(ref command, me, dir, slot);
                    Decide(self, velocity.magnitude > 1.2f ? "apunta el tornado hacia donde vas" : "suelta un tornado errante hacia el rival");
                    return true;
                }
                case SpellId.BasaltStake:
                    if (distance > range + .2f || !opponentHeld && Random.value > .45f) return false;
                    Press(ref command, slot, seen);
                    Decide(self, opponentHeld ? "clava la estaca a un rival frenado" : "clava una estaca de basalto");
                    return true;
                case SpellId.QuarryHammer:
                {
                    var v = ElementSettings.Earth;
                    // Solo si el rival (visto con retraso) está a la distancia de la cabeza del martillo.
                    if (distance < v.InicioPunta - .15f || distance > v.AlcanceMartillo + .1f) return false;
                    Aim(ref command, seen, slot);
                    Decide(self, "golpea con el extremo del martillo");
                    return true;
                }
                case SpellId.BriarLash:
                    if (distance > ElementSettings.Nature.LargoLatigo) return false;
                    Aim(ref command, seen, slot);
                    Decide(self, distance > ElementSettings.Nature.LargoLatigo - 1.2f ? "busca sujetar con la punta del latigazo" : "lanza el latigazo de zarza");
                    return true;
                case SpellId.CarnivorousFlower:
                {
                    var v = ElementSettings.Nature;
                    if (distance > v.AlcanceCarnivora + v.AlcanceMordisco * .6f || TimedEffect.Find<CarnivorousFlower>(f => f.Caster == self)) return false;
                    Press(ref command, slot, seen - toward * Mathf.Min(1.2f, distance * .5f));
                    Decide(self, "planta una flor carnívora junto al rival");
                    return true;
                }
                case SpellId.UmbralFissure:
                {
                    var v = ElementSettings.Shadow;
                    if (distance > v.LargoFisura) return false;
                    var other = SecondNear(self, seen, 5);
                    Vector3 dir;
                    if (other)
                    {
                        // Entre los dos: cada rama busca a uno.
                        Vector3 toOther = Flat(other.transform.position) - Flat(me);
                        dir = (toward + toOther.normalized).normalized;
                        Decide(self, "abre la fisura umbría entre dos rivales");
                    }
                    else
                    {
                        // Uno solo: gira la V para que una rama pase por encima.
                        dir = Quaternion.Euler(0, -v.AnguloFisura * strafeSign, 0) * toward;
                        Decide(self, "abre la fisura umbría con una rama sobre el rival");
                    }
                    AimAlong(ref command, me, dir, slot);
                    return true;
                }
            }
            return false;
        }

        static void Aim(ref WizardCommand command, Vector3 seen, int slot)
        {
            command.HasAim = true;
            command.AimPoint = seen + Vector3.up * ArenaWorld.ShotHeight;
            SetPressed(ref command, slot);
        }

        static int SlotWith(SpellKit kit, SpellId id) => kit ? kit.SlotOf(id) : -1;
        static bool SlotReady(Wizard self, int slot) => self.SlotWait(slot) <= 0;

        /// <summary>Distancia a la que el bot se atreve a usar un disparo (los de corto alcance obligan a acercarse).</summary>
        static float AttackRange(SpellId id) =>
            id == SpellId.EmberFan ? ElementSettings.Fire.AlcanceAbanico + .4f :
            id == SpellId.ChainLightning ? ElementSettings.Lightning.AlcanceDescarga :
            id == SpellId.Pebble ? ElementSettings.Earth.AlcanceGuijarro : id == SpellId.Thorn ? ElementSettings.Nature.AlcanceEspina :
            id == SpellId.ShadowDart ? ElementSettings.Shadow.AlcanceDardo : 15;

        static void SetPressed(ref WizardCommand command, int slot)
        {
            if (slot == 0) command.PrimaryPressed = true;
            else if (slot == 1) command.SecondaryPressed = true;
            else command.TertiaryPressed = true;
        }

        static void Press(ref WizardCommand command, int slot, Vector3 point)
        {
            SetPressed(ref command, slot);
            command.HasTargetPoint = true;
            command.TargetPoint = new Vector3(point.x, 0, point.z);
        }

        /// <summary>Decisiones reconocibles de los bots (las lee la prueba automática y el informe).</summary>
        public static readonly List<string> Log = new List<string>();
        public static readonly Dictionary<string, int> DecisionCounts = new Dictionary<string, int>();
        readonly Dictionary<string, float> lastDecision = new Dictionary<string, float>();
        int windSlot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ClearLog() { Log.Clear(); DecisionCounts.Clear(); }

        void Decide(Wizard self, string text)
        {
            DecisionCounts[text] = DecisionCounts.TryGetValue(text, out int n) ? n + 1 : 1;
            if (lastDecision.TryGetValue(text, out float t) && Time.time - t < 2) return;
            lastDecision[text] = Time.time;
            string who = self.Slot >= 0 ? BattleRoster.Label(self.Slot) + " (" + ElementSettings.Name(self.Element).ToLowerInvariant() + ")" : self.name;
            Log.Add($"{Time.time:0.0} s · {who} {text}");
            if (Log.Count > 200) Log.RemoveAt(0);
        }

        /// <summary>
        /// Usa un hechizo que no es de disparo: sello, charco o baliza donde vio al rival; muro de hielo a medio camino (cobertura);
        /// corriente hacia un charco o para sacarlo de su cobertura. La descarga en cadena también se usa aquí si hay dos rivales juntos.
        /// </summary>
        bool UseUtility(ref WizardCommand command, Wizard self, DuelAITuning s, SpellId spell, int slot, Vector3 me, Vector3 seen, Vector3 toward, float distance, bool sight, float now)
        {
            if (now < nextSealTry || !sight) return false;
            var info = SpellBook.Get(spell);
            switch (spell)
            {
                case SpellId.EmberSeal:
                case SpellId.Puddle:
                case SpellId.StormBeacon:
                    if (!s.UsarSello || distance > info.Range()) return false;
                    nextSealTry = now + 1.5f;
                    if (Random.value >= s.ProbabilidadDeSello) return false;
                    Vector2 jitter = Random.insideUnitCircle * .6f;
                    Press(ref command, slot, new Vector3(seen.x + jitter.x, 0, seen.z + jitter.y));
                    SealsCast++;
                    State = spell == SpellId.StormBeacon ? "Lanzando baliza" : "Lanzando sello";
                    if (spell == SpellId.StormBeacon && TwoClose(self, seen, ElementSettings.Lightning.RadioBaliza * 1.6f)) Decide(self, "lanza la baliza donde hay dos enemigos juntos");
                    return true;
                case SpellId.IceWall:
                    if (!s.UsarSello || distance > info.Range() + 3) return false;
                    nextSealTry = now + 1.5f;
                    if (Random.value >= s.ProbabilidadDeSello) return false;
                    Vector3 cover = me + toward * Mathf.Clamp(distance * .5f, info.MinRange(), info.Range());
                    Press(ref command, slot, cover);
                    SealsCast++;
                    State = "Levantando un muro";
                    return true;
                case SpellId.Undertow:
                {
                    var water = ElementSettings.Water;
                    if (distance > water.AlcanceCorriente + water.RadioCorriente - .5f) return false;
                    nextSealTry = now + 1.5f;
                    if (Random.value >= s.ProbabilidadDeSello) return false;
                    Vector3 point;
                    WaterPuddle near = null;
                    foreach (var puddle in WaterPuddle.Active)
                        if (puddle && (puddle.Center - new Vector3(seen.x, 0, seen.z)).magnitude < water.ArrastreCorriente && (puddle.Center - me).magnitude <= water.AlcanceCorriente) { near = puddle; break; }
                    if (near) { point = near.Center; Decide(self, "arrastra a un rival hacia un charco"); }
                    else if (NearCover(seen))
                    {
                        point = seen - toward * Mathf.Min(2.6f, distance * .5f);
                        Decide(self, "saca a un rival de su cobertura con la corriente");
                    }
                    else point = seen - toward * Mathf.Min(2.2f, distance * .5f);
                    Press(ref command, slot, point);
                    return true;
                }
                case SpellId.Pebble:
                case SpellId.Thorn:
                case SpellId.ShadowDart:
                case SpellId.ChainLightning:
                case SpellId.EmberFan:
                case SpellId.Spark:
                case SpellId.AirBlade:
                case SpellId.Fireball:
                case SpellId.IceShard:
                case SpellId.WaterPulse:
                    // Segundo disparo equipado: la descarga se guarda para cuando hay dos rivales juntos; el abanico, para la corta distancia.
                    if (spell == SpellId.ChainLightning)
                    {
                        if (distance > ElementSettings.Lightning.AlcanceDescarga) return false;
                        bool pair = TwoClose(self, seen, ElementSettings.Lightning.DistanciaSalto);
                        if (!pair && Random.value > .02f) return false;
                        if (pair) Decide(self, "aprovecha que dos enemigos están juntos para la descarga en cadena");
                    }
                    else if (spell == SpellId.EmberFan) { if (distance > ElementSettings.Fire.AlcanceAbanico) return false; }
                    else if (Random.value > .01f) return false;
                    command.HasAim = true;
                    command.AimPoint = seen + Vector3.up * ArenaWorld.ShotHeight;
                    SetPressed(ref command, slot);
                    return true;
                default:
                    if (!NewSpells.Handles(spell)) return false;
                    nextSealTry = now + 1.2f;
                    return UseNewUtility(ref command, self, s, spell, slot, me, seen, toward, distance);
            }
        }

        /// <summary>¿Hay otro enemigo a menos de <paramref name="range"/> m del rival al que mira?</summary>
        bool TwoClose(Wizard self, Vector3 around, float range)
        {
            foreach (var w in ArenaWorld.Wizards)
            {
                if (!w || w == Opponent || w.IsDead || w.Team == self.Team) continue;
                Vector3 d = w.transform.position - around;
                d.y = 0;
                if (d.magnitude <= range) return true;
            }
            return false;
        }

        /// <summary>¿El punto está pegado a una cobertura alta de la arena?</summary>
        static bool NearCover(Vector3 p)
        {
            foreach (var b in ArenaMaps.Def.Blocks)
                if (b.Kind == BlockKind.Tall && b.Contains(p, Wizard.BodyRadius + .8f)) return true;
            return false;
        }


        /// <summary>
        /// Batalla: elige entre los rivales vivos. Puntúa la distancia, si lo ve y una pequeña preferencia por el objetivo actual,
        /// para no cambiar a cada momento. Cualquiera puede ser elegido: personas y otros bots.
        /// </summary>
        void Retarget(Wizard self, float now)
        {
            nextRetarget = now + Random.Range(2.5f, 4f);
            Wizard best = null;
            float bestScore = float.MaxValue;
            Vector3 me = self.transform.position;
            foreach (var wizard in ArenaWorld.Wizards)
            {
                if (!wizard || wizard == self || wizard.IsDead || wizard.Team == self.Team) continue;
                Vector3 to = wizard.transform.position - me;
                to.y = 0;
                float score = to.magnitude;
                if (!HasLineOfSight(self, me, wizard.transform.position)) score += 4;
                if (wizard == Opponent && !Opponent.IsDead) score -= 2.5f;
                score += Random.Range(0, 1.5f);
                if (score < bestScore) { bestScore = score; best = wizard; }
            }
            if (best == Opponent) return;
            Opponent = best;
            memory.Clear();
            winding = false;
            if (!best) return;
            TargetSwitches++;
            if (!best.IsLocalPlayer) EverTargetedBot = true;
        }

        /// <summary>
        /// Dirección hacia el siguiente punto del camino de la rejilla (se recalcula cada medio segundo o si el destino se mueve).
        /// Mira el punto más lejano del camino al que se puede ir en línea recta, para no ir en zigzag.
        /// </summary>
        Vector3 PathDirection(Vector3 me, Vector3 goal, float now, bool exact)
        {
            if (now >= nextPath || (goal - pathGoal).sqrMagnitude > 2.25f || path.Count == 0)
            {
                nextPath = now + .5f;
                pathGoal = goal;
                path.Clear();
                path.AddRange(ArenaNav.FindPath(me, goal));
                if (path.Count > 0) PathFollows++;
            }
            while (path.Count > 0 && (new Vector3(path[0].x - me.x, 0, path[0].z - me.z)).sqrMagnitude < .35f * .35f) path.RemoveAt(0);
            if (path.Count == 0)
            {
                Vector3 d = goal - me;
                d.y = 0;
                return exact && d.magnitude > .2f ? d.normalized * Mathf.Clamp01(d.magnitude) : Vector3.zero;
            }
            int pick = 0;
            for (int i = Mathf.Min(path.Count - 1, 6); i > 0; i--)
                if (!ArenaNav.StraightBlocked(me, path[i])) { pick = i; break; }
            Vector3 to = path[pick] - me;
            to.y = 0;
            return to.sqrMagnitude > .0001f ? to.normalized : Vector3.zero;
        }

        static Wizard FindOpponent(Wizard self)
        {
            foreach (var wizard in ArenaWorld.Wizards)
                if (wizard && wizard != self && wizard.Team != self.Team) return wizard;
            return null;
        }

        void Remember(float now, Vector3 position)
        {
            memory.Add(new Sample { Time = now, Position = position });
            while (memory.Count > 2 && memory[1].Time < now - 1.5f) memory.RemoveAt(0);
        }

        Vector3 Perceived(float time)
        {
            if (memory.Count == 0) return Opponent.transform.position;
            if (time <= memory[0].Time) return memory[0].Position;
            for (int i = memory.Count - 1; i > 0; i--)
            {
                if (memory[i - 1].Time > time) continue;
                var a = memory[i - 1];
                var b = memory[i];
                float t = b.Time > a.Time ? Mathf.InverseLerp(a.Time, b.Time, time) : 1;
                return Vector3.Lerp(a.Position, b.Position, t);
            }
            return memory[memory.Count - 1].Position;
        }

        /// <summary>¿Hay una línea libre de coberturas entre el mago y el punto?</summary>
        public static bool HasLineOfSight(Wizard self, Vector3 from, Vector3 to)
        {
            Vector3 a = from + Vector3.up * ArenaWorld.ShotHeight, b = to + Vector3.up * ArenaWorld.ShotHeight;
            Vector3 delta = b - a;
            float length = delta.magnitude;
            if (length < .01f) return true;
            foreach (var hit in Physics.SphereCastAll(a, .15f, delta / length, length, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<IDamageable>() != null) continue;
                return false;
            }
            return true;
        }

        MagicProjectile Threat(Wizard self, float now, float reaction)
        {
            if (spotted.Count > 24)
            {
                var stale = new List<MagicProjectile>();
                foreach (var pair in spotted) if (!pair.Key) stale.Add(pair.Key);
                foreach (var key in stale) { spotted.Remove(key); judged.Remove(key); }
            }
            Vector3 me = self.transform.position;
            foreach (var shot in MagicProjectile.Active)
            {
                if (!shot || shot.Spent || shot.Team == self.Team) continue;
                Vector3 relative = me - shot.transform.position;
                relative.y = 0;
                float along = Vector3.Dot(relative, shot.Direction);
                if (along <= 0 || along > 6) continue;
                if ((relative - shot.Direction * along).magnitude > .9f) continue;
                if (!spotted.TryGetValue(shot, out float first)) { spotted[shot] = now; continue; }
                if (now - first >= reaction) return shot;
            }
            return null;
        }

        static bool OutOfBounds(Vector3 p) => Mathf.Abs(p.x) > LimitX || Mathf.Abs(p.z) > LimitZ;

        static Vector3 BoundsPush(Vector3 p)
        {
            Vector3 push = Vector3.zero;
            if (Mathf.Abs(p.x) > LimitX - 1) push.x = -Mathf.Sign(p.x) * (Mathf.Abs(p.x) - (LimitX - 1));
            if (Mathf.Abs(p.z) > LimitZ - 1) push.z = -Mathf.Sign(p.z) * (Mathf.Abs(p.z) - (LimitZ - 1));
            return push * 1.5f;
        }
    }
}
