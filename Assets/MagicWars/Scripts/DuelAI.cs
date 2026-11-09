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
        const float LimitX = 8.6f, LimitZ = 6.6f;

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
            Tuning = s;
            var command = new WizardCommand();
            float now = Time.time;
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
            if (distance > s.DistanciaPreferida + 1.2f || routed && !sight) move += approach;
            else if (distance < s.DistanciaPreferida - 1.2f) move -= toward;
            if (now >= nextStrafeFlip) { strafeSign = -strafeSign; nextStrafeFlip = now + Random.Range(1.2f, 2.8f); }
            Vector3 side = new Vector3(-toward.z, 0, toward.x) * strafeSign;
            if (OutOfBounds(me + side * 1.5f)) { strafeSign = -strafeSign; side = -side; }
            move += side * (sight ? .7f : routed ? .25f : 1.1f);
            if (!sight && !routed) move += toward * .4f; // sin visión: rodea la cobertura acercándose un poco
            move += BoundsPush(me);
            // Si apenas avanza (atascado contra una columna), cambia de sentido.
            if (move.sqrMagnitude > .1f && self.Motor.velocity.magnitude < 1f) stuck += dt; else stuck = 0;
            if (stuck > .35f) { strafeSign = -strafeSign; stuck = 0; nextStrafeFlip = now + Random.Range(1f, 2f); }
            command.Move = move.sqrMagnitude > .001f ? move.normalized * s.Velocidad : Vector3.zero;
            if (winding) command.Move *= .35f; // se frena mientras apunta: otra pista de que va a disparar
            command.HasAim = true;
            command.AimPoint = seen + Vector3.up * ArenaWorld.ShotHeight;
            State = sight ? "Rodeando" : "Buscando ángulo";

            // 4) Esquiva: solo reacciona a bolas de fuego que ya ha visto venir durante TiempoDeReaccion.
            var threat = Threat(self, now, s.TiempoDeReaccion);
            if (threat && judged.Add(threat) && self.DashWait <= 0 && Random.value < s.ProbabilidadDeEsquiva)
            {
                Vector3 across = new Vector3(-threat.Direction.z, 0, threat.Direction.x);
                Vector3 away = me - threat.transform.position;
                if (Vector3.Dot(away, across) < 0) across = -across;
                if (OutOfBounds(me + across * 3)) across = -across;
                command.DashPressed = true;
                command.Move = across * s.Velocidad;
                DodgesTried++;
                State = "Esquivando";
            }

            // 3) Ataque anunciado: fija la dirección con error y la mantiene durante el aviso.
            if (!winding && now >= nextAttack && sight && distance < 15 && self.PrimaryWait <= 0)
            {
                winding = true;
                windup = 0;
                lockedDirection = Quaternion.Euler(0, Random.Range(-s.ErrorDePunteria, s.ErrorDePunteria), 0) * toward;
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
                    command.PrimaryPressed = true;
                    winding = false;
                    nextAttack = now + s.IntervaloDeAtaque * Random.Range(.75f, 1.25f);
                }
            }
            // 5) Secundario: sello o charco donde te vio, con algo de imprecisión; el muro de hielo, a medio camino (cobertura).
            else if (s.UsarSello && self.SecondaryWait <= 0 && now >= nextSealTry && sight && distance <= self.SecondaryRange)
            {
                nextSealTry = now + 1.5f;
                if (Random.value < s.ProbabilidadDeSello)
                {
                    Vector2 jitter = Random.insideUnitCircle * .6f;
                    command.SecondaryPressed = true;
                    command.HasTargetPoint = true;
                    command.TargetPoint = new Vector3(seen.x + jitter.x, 0, seen.z + jitter.y);
                    if (self.Element == Element.Ice)
                    {
                        Vector3 cover = me + toward * Mathf.Clamp(distance * .5f, self.Kit ? self.Kit.SecondaryMinRange : 1, self.SecondaryRange);
                        command.TargetPoint = new Vector3(cover.x, 0, cover.z);
                    }
                    SealsCast++;
                    State = "Lanzando sello";
                }
            }
            return command;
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
