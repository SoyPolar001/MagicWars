using System.Collections.Generic;
using UnityEngine;

namespace MagicWars
{
    /// <summary>Materiales de los efectos nuevos (se crean una vez a partir de los de la arena).</summary>
    public static class SpellMats
    {
        static Material vine, rock, shadow, ember, crystal, flower;
        public static Material Vine => vine ? vine : vine = Make("Enredadera", ArenaWorld.Stone, new Color(.3f, .62f, .22f), false);
        public static Material Rock => rock ? rock : rock = Make("Roca", ArenaWorld.Stone, new Color(.52f, .43f, .34f), false);
        public static Material Shadow => shadow ? shadow : shadow = Make("Sombra", ArenaWorld.Stone, new Color(.16f, .1f, .24f), false);
        public static Material Ember => ember ? ember : ember = Make("Ascua", ArenaWorld.Fire, new Color(1, .45f, .1f), true);
        public static Material Crystal => crystal ? crystal : crystal = Make("Cristal", ArenaWorld.Fire, new Color(.8f, .95f, 1), true);
        public static Material Flower => flower ? flower : flower = Make("Flor", ArenaWorld.Fire, new Color(1, .55f, .8f), true);

        static Material Make(string name, Material source, Color color, bool glow)
        {
            var m = source ? new Material(source) : ArenaWorld.Mat(color, glow);
            m.name = name;
            m.color = color;
            if (glow) m.SetColor("_EmissionColor", color * 1.3f);
            return m;
        }
    }

    /// <summary>
    /// Base de los efectos temporales de los hechizos nuevos: zonas, rastros, construcciones vivas y señuelos.
    /// Todos se registran en <see cref="All"/> para limpiarlos al terminar la ronda y para que los bots los esquiven.
    /// </summary>
    public abstract class TimedEffect : MonoBehaviour
    {
        public static readonly List<TimedEffect> All = new List<TimedEffect>();
        public Wizard Caster { get; protected set; }
        public int Team { get; protected set; }
        public WizardLook Look { get; protected set; }
        public SpellId Spell { get; protected set; }
        public float Life { get; private set; }
        public float Duration { get; protected set; } = 1;
        public bool Finished { get; private set; }
        public Vector3 Center => new Vector3(transform.position.x, 0, transform.position.z);

        /// <summary>Lanzamiento del que nace (resultados del duelo): su daño se suma a ese lanzamiento.</summary>
        public CastRecord Record { get; private set; }

        protected virtual void Awake() { All.Add(this); Record = CastLedger.Current; }
        protected virtual void OnDestroy() { All.Remove(this); }

        protected void Setup(Wizard caster, SpellId spell, Vector3 position, float duration)
        {
            Caster = caster;
            Team = caster ? caster.Team : Teams.Neutral;
            Look = caster ? caster.Look : WizardLook.Player;
            Spell = spell;
            Duration = duration;
            position.y = 0;
            transform.SetParent(ArenaWorld.Runtime, false);
            transform.position = position;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0 || Finished) return;
            Life += dt;
            using (CastLedger.As(Record))
            {
                Tick(dt);
                if (!Finished && Life >= Duration) End();
            }
        }

        protected abstract void Tick(float dt);

        /// <summary>Termina el efecto (se borra enseguida).</summary>
        public void End()
        {
            if (Finished) return;
            Finished = true;
            OnEnd();
            All.Remove(this);
            ArenaWorld.Dispose(gameObject);
        }

        protected virtual void OnEnd() { }

        /// <summary>Los bots se apartan de las zonas peligrosas de sus rivales (dirección para salir).</summary>
        public virtual bool Dangerous(Wizard w, out Vector3 away) { away = Vector3.zero; return false; }

        public static void ClearAll()
        {
            foreach (var e in All.ToArray()) if (e) { e.Finished = true; ArenaWorld.Dispose(e.gameObject); }
            All.Clear();
        }

        public static int Count(SpellId id)
        {
            int n = 0;
            foreach (var e in All) if (e && !e.Finished && e.Spell == id) n++;
            return n;
        }

        public static T Find<T>(System.Func<T, bool> match = null) where T : TimedEffect
        {
            foreach (var e in All) if (e is T t && !e.Finished && (match == null || match(t))) return t;
            return null;
        }

        protected static Color A(Color c, float a) => new Color(c.r, c.g, c.b, a);
        protected static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);

        /// <summary>¿Puede este hechizo dañar a ese mago ahora? (vivo, de otro bando, sin esquivar y en combate).</summary>
        public static bool Hittable(Wizard w, int team) => w && !w.IsDead && w.Team != team && !w.IsDodging && w.CombatActive;

        protected bool InsideCircle(Wizard w, Vector3 c, float r) => (Flat(w.transform.position) - Flat(c)).magnitude <= r + Wizard.BodyRadius * .5f;

        protected bool AwayFrom(Wizard w, Vector3 c, float r, out Vector3 away)
        {
            Vector3 d = Flat(w.transform.position) - Flat(c);
            away = d.sqrMagnitude > .01f ? d.normalized : Vector3.forward;
            return w.Team != Team && d.magnitude < r + .7f;
        }
    }

    /// <summary>
    /// Golpes de área de los hechizos nuevos: magos y objetivos de hechizo (flores, vainas y señuelos) del otro bando;
    /// una cobertura entre el centro y el objetivo lo protege. Las vainas reaccionan a cualquier golpe de área.
    /// </summary>
    public static class AreaHits
    {
        public static int Strike(Vector3 center, float radius, int damage, int team, Element element, float push = 0, bool coverBlocks = true, HashSet<object> already = null)
        {
            int hits = 0;
            Vector3 c = new Vector3(center.x, 0, center.z);
            foreach (var w in ArenaWorld.Wizards)
            {
                if (!TimedEffect.Hittable(w, team)) continue;
                Vector3 d = w.transform.position - c;
                d.y = 0;
                if (d.magnitude > radius + Wizard.BodyRadius * .5f) continue;
                if (coverBlocks && Blocked(c, w.transform.position)) continue;
                if (already != null && !already.Add(w)) continue;
                if (CombatRules.Hit(w, damage, d.sqrMagnitude > .01f ? d.normalized : Vector3.forward, team, element, 0, 0, push)) hits++;
            }
            hits += AttackShapes.HitPractice(team, p => (p - c).magnitude <= radius + AttackShapes.PracticeBody && (!coverBlocks || !Blocked(c, p)), damage, Vector3.zero, already);
            foreach (var t in SpellTarget.Live.ToArray())
            {
                if (!t || !t.Alive || t.Team == team && !(t is SeedPod)) continue;
                if ((t.Center - c).magnitude > radius + .3f) continue;
                if (coverBlocks && Blocked(c, t.transform.position)) continue;
                if (already != null && !already.Add(t)) continue;
                t.TakeDamage(damage, t.Center - c, team);
            }
            return hits;
        }

        public static bool Blocked(Vector3 from, Vector3 to)
        {
            Vector3 a = new Vector3(from.x, .75f, from.z), b = new Vector3(to.x, .75f, to.z);
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < .05f) return false;
            foreach (var hit in Physics.RaycastAll(a, d / len, len, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<IceWall>()) return true;
                if (hit.collider.GetComponentInParent<IDamageable>() != null) continue;
                return true;
            }
            return false;
        }

        /// <summary>¿El punto está libre de coberturas, muros y otras construcciones (para plantar o colocar algo pequeño)?</summary>
        public static bool FreeSpot(Vector3 p, float radius, out string reason)
        {
            p.y = 0;
            if (Mathf.Abs(p.x) > IceWall.ArenaHalfX - radius || Mathf.Abs(p.z) > IceWall.ArenaHalfZ - radius) { reason = "fuera de la arena"; return false; }
            foreach (var col in Physics.OverlapSphere(p + Vector3.up * .6f, radius, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!col || !col.enabled) continue;
                if (col.GetComponentInParent<Wizard>() || col.GetComponentInParent<PracticeTarget>()) continue;
                reason = col.GetComponentInParent<IceWall>() ? "ya hay un muro" : col.GetComponentInParent<SpellTarget>() ? "ya hay algo plantado" : "hay un obstáculo";
                return false;
            }
            reason = null;
            return true;
        }
    }

    /// <summary>Objetivos de hechizo con vida propia: flor vital, vaina explosiva y señuelo.</summary>
    public abstract class SpellTarget : TimedEffect, IDamageable
    {
        public static readonly List<SpellTarget> Live = new List<SpellTarget>();
        public int Health { get; protected set; }
        public int MaxHealth { get; protected set; }
        public virtual bool Alive => !Finished && Health > 0;
        int IDamageable.Team => TargetTeam;
        protected virtual int TargetTeam => Team;

        protected override void Awake() { base.Awake(); Live.Add(this); }
        protected override void OnDestroy() { base.OnDestroy(); Live.Remove(this); }
        protected override void OnEnd() { Live.Remove(this); }

        public virtual bool TakeDamage(int damage, Vector3 direction, int sourceTeam)
        {
            if (!Alive || sourceTeam == TargetTeam && TargetTeam != Teams.Structure) return false;
            Health = Mathf.Max(0, Health - damage);
            Fx.Text(transform.position + Vector3.up * 1.6f, "-" + damage, Color.Lerp(Look.Light, Color.white, .3f), .8f);
            Fx.Sparks(transform.position + Vector3.up * .7f, Look.Light, 8, 3, .08f, .3f, -direction);
            if (Health <= 0) Broken();
            return true;
        }

        protected virtual void Broken() => End();

        protected CapsuleCollider Body(float radius, float height)
        {
            var c = gameObject.AddComponent<CapsuleCollider>();
            c.radius = radius;
            c.height = height;
            c.center = Vector3.up * height * .5f;
            Physics.SyncTransforms();
            return c;
        }
    }

    // ===================================================================== FUEGO

    /// <summary>Rastro de ascuas: mientras dura, el mago deja ascuas en el suelo por donde camina; queman a los rivales que las pisan.</summary>
    public sealed class EmberTrail : TimedEffect
    {
        public static int Casts, Patches;
        Vector3 last;

        public static EmberTrail Cast(Wizard caster)
        {
            var v = ElementSettings.Fire;
            var t = new GameObject("Rastro de ascuas").AddComponent<EmberTrail>();
            t.Setup(caster, SpellId.EmberTrail, caster.transform.position, v.DuracionRastro);
            t.last = caster.transform.position;
            Casts++;
            t.Drop();
            Fx.Text(caster.transform.position + Vector3.up * 2.4f, "¡RASTRO DE ASCUAS!", caster.Look.Light, .85f);
            ArenaAudio.Play(Sfx.Fire, caster.transform.position, .7f, .05f, .7f);
            return t;
        }

        protected override void Tick(float dt)
        {
            if (!Caster || Caster.IsDead) { End(); return; }
            transform.position = Flat(Caster.transform.position);
            if (Random.value < dt * 20) Fx.Embers(Caster.transform.position, Look.Trail, 1, .3f, .14f, .4f);
            if ((Flat(Caster.transform.position) - Flat(last)).magnitude >= ElementSettings.Fire.SeparacionAscuas) Drop();
        }

        void Drop()
        {
            last = Caster.transform.position;
            EmberPatch.Cast(Caster, last);
            Patches++;
        }
    }

    /// <summary>Ascua en el suelo: daña cada poco a los rivales que la pisan; se ve como un disco naranja que se apaga.</summary>
    public sealed class EmberPatch : TimedEffect
    {
        public static int Burns;
        readonly Dictionary<Wizard, float> next = new Dictionary<Wizard, float>();
        readonly Dictionary<object, float> practiceNext = new Dictionary<object, float>();
        MeshRenderer disc;
        float radius;

        public static EmberPatch Cast(Wizard caster, Vector3 p)
        {
            var v = ElementSettings.Fire;
            var e = new GameObject("Ascua").AddComponent<EmberPatch>();
            e.Setup(caster, SpellId.EmberTrail, p, v.VidaAscua);
            e.radius = v.RadioAscua;
            e.disc = Fx.Flat("Brasa", Fx.Disc, Flat(p) + Vector3.up * .04f, e.radius, A(caster.Look.Flame, .65f), e.transform);
            Fx.Flat("Borde", Fx.Ring, Flat(p) + Vector3.up * .045f, e.radius, A(caster.Look.Light, .8f), e.transform);
            return e;
        }

        protected override void Tick(float dt)
        {
            float f = 1 - Life / Duration;
            Fx.SetColor(disc, A(Look.Flame, .2f + .45f * f * (.8f + Mathf.Sin(Life * 14) * .2f)));
            if (Random.value < dt * 6) Fx.Embers(transform.position, Look.Trail, 1, radius * .6f, .12f, .4f);
            var v = ElementSettings.Fire;
            foreach (var w in ArenaWorld.Wizards)
            {
                if (!Hittable(w, Team) || !InsideCircle(w, Center, radius)) continue;
                if (next.TryGetValue(w, out float t) && Time.time < t) continue;
                next[w] = Time.time + .6f;
                if (w.TakeDamage(v.DanoAscua, Vector3.zero, Team)) Burns++;
            }
            Vector3 c = Center;
            Burns += AttackShapes.HitPractice(Team, p => (p - c).magnitude <= radius + AttackShapes.PracticeBody, v.DanoAscua, Vector3.zero, null, practiceNext, .6f);
        }

        public override bool Dangerous(Wizard w, out Vector3 away) => AwayFrom(w, Center, radius, out away);
    }

    /// <summary>Nova ígnea: anillo de aviso alrededor del mago y, al llenarse, un estallido que daña y empuja hacia fuera.</summary>
    public sealed class FlameNova : TimedEffect
    {
        public static int Casts, Hits;
        MeshRenderer ring, fill;

        public static FlameNova Cast(Wizard caster)
        {
            var v = ElementSettings.Fire;
            var n = new GameObject("Nova ígnea").AddComponent<FlameNova>();
            n.Setup(caster, SpellId.FlameNova, caster.transform.position, v.AvisoNova);
            n.ring = Fx.Flat("Borde de la nova", Fx.Ring, n.transform.position + Vector3.up * .05f, v.RadioNova, A(caster.Look.Light, .9f), n.transform);
            n.fill = Fx.Flat("Carga de la nova", Fx.Disc, n.transform.position + Vector3.up * .045f, .01f, A(caster.Look.Flame, .35f), n.transform);
            Casts++;
            ArenaAudio.Play(Sfx.SealCast, caster.transform.position, .8f, .03f, .8f);
            return n;
        }

        protected override void Tick(float dt)
        {
            if (!Caster || Caster.IsDead) { End(); return; }
            transform.position = Flat(Caster.transform.position);
            float p = Mathf.Clamp01(Life / Duration), r = ElementSettings.Fire.RadioNova;
            fill.transform.localScale = new Vector3(r * p, 1, r * p);
            Fx.SetColor(ring, A(Look.Light, Mathf.Sin(Life * 50) > 0 ? 1 : .55f));
        }

        protected override void OnEnd()
        {
            if (!Caster || Caster.IsDead) return;
            var v = ElementSettings.Fire;
            Vector3 c = Flat(Caster.transform.position);
            Hits += AreaHits.Strike(c, v.RadioNova, v.DanoNova, Team, Element.Fire, v.EmpujeNova);
            Fx.Pulse(c + Vector3.up * .05f, Fx.Ring, .4f, v.RadioNova * 1.15f, A(Look.Light, 1), A(Look.Trail, 0), .3f);
            Fx.Flash(c + Vector3.up * .7f, A(Look.Light, .9f), v.RadioNova, .18f);
            Fx.Sparks(c + Vector3.up * .5f, Look.Trail, 30, 8, .16f, .45f);
            ArenaAudio.Play(Sfx.SealBoom, c, .9f, .04f, 1.15f);
            ArenaCamera.Shake(.3f);
        }

        public override bool Dangerous(Wizard w, out Vector3 away) => AwayFrom(w, Center, ElementSettings.Fire.RadioNova, out away);
    }

    // ===================================================================== HIELO

    /// <summary>Prisión de escarcha: aviso en el suelo y después un anillo de bloques de hielo con un hueco hacia el lanzador.</summary>
    public sealed class FrostPrison : TimedEffect
    {
        public static int Casts, Raised, Skipped;
        MeshRenderer ring, gap;
        Vector3 opening;

        public static FrostPrison Cast(Wizard caster, Vector3 point)
        {
            var v = ElementSettings.Ice;
            var p = new GameObject("Prisión de escarcha").AddComponent<FrostPrison>();
            p.Setup(caster, SpellId.FrostPrison, WaterPuddle.ClampToArena(point), v.AvisoPrision);
            Vector3 toCaster = Flat(caster.transform.position) - p.Center;
            p.opening = toCaster.sqrMagnitude > .01f ? toCaster.normalized : -caster.AimDirection;
            p.ring = Fx.Flat("Aviso de la prisión", Fx.DashedRing, p.Center + Vector3.up * .05f, v.RadioPrision, A(caster.Look.Light, .9f), p.transform);
            p.gap = Fx.Flat("Salida", Fx.Disc, p.Center + p.opening * v.RadioPrision + Vector3.up * .06f, .32f, new Color(.4f, 1, .55f, .85f), p.transform);
            Casts++;
            ArenaAudio.Play(Sfx.IceCast, p.Center, .7f, .04f, .7f);
            return p;
        }

        protected override void Tick(float dt)
        {
            ring.transform.Rotate(0, dt * 160, 0);
            Fx.SetColor(ring, A(Look.Light, Life / Duration > .6f && Mathf.Sin(Life * 60) > 0 ? 1 : .7f));
        }

        protected override void OnEnd()
        {
            var v = ElementSettings.Ice;
            const int count = 7;
            float baseAngle = Mathf.Atan2(opening.z, opening.x);
            for (int i = 1; i < count; i++) // el bloque 0 es la salida (hacia el lanzador)
            {
                float a = baseAngle + i * Mathf.PI * 2 / count;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Vector3 c = Center + dir * v.RadioPrision;
                var rot = Quaternion.LookRotation(dir);
                if (IceWall.CanPlaceVariant(c, rot, IceWall.Variant.Segment, out _)) { IceWall.CastVariant(c, rot, Caster, IceWall.Variant.Segment); Raised++; }
                else Skipped++;
            }
            ArenaAudio.Play(Sfx.WallRise, Center, .8f, .03f, 1.1f);
        }
    }

    // ===================================================================== AGUA

    /// <summary>Ola rompiente: un frente ancho que avanza, daña poco y empuja a cada rival que alcanza (una vez); las coberturas la cortan.</summary>
    public sealed class BreakingWave : TimedEffect
    {
        readonly HashSet<object> practiceHit = new HashSet<object>();
        public static int Casts, Pushes;
        readonly HashSet<Wizard> hit = new HashSet<Wizard>();
        Vector3 direction, origin;
        Transform body;

        public static BreakingWave Cast(Wizard caster, Vector3 origin, Vector3 direction)
        {
            var v = ElementSettings.Water;
            direction.y = 0;
            direction = direction.sqrMagnitude > .001f ? direction.normalized : caster.AimDirection;
            var w = new GameObject("Ola rompiente").AddComponent<BreakingWave>();
            w.Setup(caster, SpellId.BreakingWave, origin + direction * .6f, v.AlcanceOla / Mathf.Max(.1f, v.VelocidadOla));
            w.direction = direction;
            w.origin = Flat(origin);
            w.transform.rotation = Quaternion.LookRotation(direction);
            w.body = SpellEffects.Part("Cresta", PrimitiveType.Cube, new Vector3(0, .35f, 0), new Vector3(v.AnchoOla, .7f, .35f), caster.Look.FlameMaterial ? caster.Look.FlameMaterial : ArenaWorld.WaterOrb, w.transform).transform;
            Casts++;
            ArenaAudio.Play(Sfx.WaterCast, origin, .9f, .04f, .7f);
            return w;
        }

        protected override void Tick(float dt)
        {
            var v = ElementSettings.Water;
            transform.position += direction * v.VelocidadOla * dt;
            body.localScale = new Vector3(v.AnchoOla, .7f * (1 - .4f * Life / Duration), .35f);
            if (Random.value < .7f) Fx.Sparks(transform.position + transform.right * Random.Range(-v.AnchoOla, v.AnchoOla) * .5f + Vector3.up * .6f, Look.Light, 1, 1.5f, .08f, .35f, Vector3.up + direction);
            Vector3 right = new Vector3(direction.z, 0, -direction.x);
            foreach (var w in ArenaWorld.Wizards)
            {
                if (!Hittable(w, Team) || hit.Contains(w)) continue;
                Vector3 d = Flat(w.transform.position) - Center;
                if (Mathf.Abs(Vector3.Dot(d, direction)) > .45f || Mathf.Abs(Vector3.Dot(d, right)) > v.AnchoOla * .5f + Wizard.BodyRadius) continue;
                // La cobertura entre el punto de salida (a la altura del objetivo) y el objetivo lo protege.
                Vector3 from = origin + right * Vector3.Dot(d, right);
                if (AreaHits.Blocked(from, w.transform.position)) continue;
                hit.Add(w);
                if (CombatRules.Hit(w, v.DanoOla, direction, Team, Element.Water, 0, 0, v.EmpujeOla)) Pushes++;
            }
            Vector3 front = Center;
            AttackShapes.HitPractice(Team, p => Mathf.Abs(Vector3.Dot(p - front, direction)) <= .45f && Mathf.Abs(Vector3.Dot(p - front, right)) <= v.AnchoOla * .5f + AttackShapes.PracticeBody, v.DanoOla, direction, practiceHit);
            // Contra una cobertura en el centro del frente, se rompe.
            if (Physics.Raycast(transform.position + Vector3.up * .5f, direction, .3f, ~0, QueryTriggerInteraction.Ignore) && Life > .1f)
            {
                var col = Physics.RaycastAll(transform.position + Vector3.up * .5f, direction, .3f, ~0, QueryTriggerInteraction.Ignore);
                foreach (var c in col)
                    if (c.collider.GetComponentInParent<IDamageable>() == null || c.collider.GetComponentInParent<IceWall>())
                    {
                        Fx.Sparks(transform.position + Vector3.up * .5f, Look.Light, 14, 4, .1f, .4f, -direction);
                        End();
                        return;
                    }
            }
        }

        public override bool Dangerous(Wizard w, out Vector3 away)
        {
            away = new Vector3(direction.z, 0, -direction.x);
            Vector3 d = Flat(w.transform.position) - Center;
            if (Vector3.Dot(d, away) < 0) away = -away;
            return w.Team != Team && Vector3.Dot(d, direction) > 0 && Vector3.Dot(d, direction) < 3 && Mathf.Abs(Vector3.Dot(d, away)) < ElementSettings.Water.AnchoOla * .5f + .6f;
        }
    }

    // ===================================================================== VIENTO

    /// <summary>Tajo cruzado: dos ráfagas salen de los lados del punto y se cruzan en él; cada una golpea una vez a cada rival que atraviesa.</summary>
    public sealed class CrossCut : TimedEffect
    {
        public static int Casts, Hits;
        Vector3 a, b, point;
        /// <summary>Retraso de la segunda ráfaga: más que la protección tras un golpe (0,5 s), para que las dos cuenten.</summary>
        public const float SecondDelay = .6f;
        readonly HashSet<Wizard> hitA = new HashSet<Wizard>(), hitB = new HashSet<Wizard>();
        readonly HashSet<object> practiceA = new HashSet<object>(), practiceB = new HashSet<object>();
        Transform bladeA, bladeB;
        LineRenderer lineA, lineB;
        float warning;

        public static CrossCut Cast(Wizard caster, Vector3 point)
        {
            var v = ElementSettings.Wind;
            point = WaterPuddle.ClampToArena(point);
            var c = new GameObject("Tajo cruzado").AddComponent<CrossCut>();
            c.warning = v.AvisoTajo;
            c.Setup(caster, SpellId.CrossCut, point, v.AvisoTajo + .45f + SecondDelay);
            Vector3 toward = Flat(point) - Flat(caster.transform.position);
            if (toward.sqrMagnitude < .01f) toward = caster.AimDirection;
            Vector3 side = new Vector3(toward.normalized.z, 0, -toward.normalized.x);
            c.point = Flat(point);
            c.a = c.point + side * v.DistanciaTajo;
            c.b = c.point - side * v.DistanciaTajo;
            c.lineA = Line(c.transform, c.a, c.point, caster.Look.Light);
            c.lineB = Line(c.transform, c.b, c.point, caster.Look.Light);
            var material = caster.Look.FlameMaterial ? caster.Look.FlameMaterial : ArenaWorld.Teal;
            c.bladeA = SpellEffects.Part("Ráfaga", PrimitiveType.Cube, c.a + Vector3.up * ArenaWorld.ShotHeight, new Vector3(.7f, .05f, .16f), material, c.transform).transform;
            c.bladeB = SpellEffects.Part("Ráfaga", PrimitiveType.Cube, c.b + Vector3.up * ArenaWorld.ShotHeight, new Vector3(.7f, .05f, .16f), material, c.transform).transform;
            c.bladeA.position = c.a + Vector3.up * ArenaWorld.ShotHeight;
            c.bladeB.position = c.b + Vector3.up * ArenaWorld.ShotHeight;
            Casts++;
            ArenaAudio.Play(Sfx.Dash, point, .8f, .05f, 1.4f);
            return c;
        }

        static LineRenderer Line(Transform parent, Vector3 from, Vector3 to, Color color)
        {
            var o = new GameObject("Trayecto");
            o.transform.SetParent(parent, false);
            var l = o.AddComponent<LineRenderer>();
            l.sharedMaterial = Fx.Solid;
            l.positionCount = 2;
            l.widthMultiplier = .1f;
            l.useWorldSpace = true;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l.SetPosition(0, from + Vector3.up * .06f);
            l.SetPosition(1, to + Vector3.up * .06f);
            l.startColor = A(color, .9f);
            l.endColor = A(color, .3f);
            return l;
        }

        protected override void Tick(float dt)
        {
            float blink = Mathf.Sin(Life * 50) > 0 ? 1 : .5f;
            lineA.startColor = lineB.startColor = A(Look.Light, .9f * blink);
            if (Life < warning) return;
            float t = Mathf.Clamp01((Life - warning) / .45f);
            Move(bladeA, a, t, hitA);
            if (Life >= warning + SecondDelay) Move(bladeB, b, Mathf.Clamp01((Life - warning - SecondDelay) / .45f), hitB);
        }

        void Move(Transform blade, Vector3 from, float t, HashSet<Wizard> hit)
        {
            if (!blade) return;
            Vector3 p = Vector3.Lerp(from, point, t);
            Vector3 prev = Flat(blade.position);
            // Se deshace contra una cobertura.
            if (AreaHits.Blocked(prev, p) && (p - prev).sqrMagnitude > .0001f)
            {
                Fx.Sparks(blade.position, Look.Light, 8, 2.5f, .07f, .3f);
                Destroy(blade.gameObject);
                return;
            }
            blade.position = p + Vector3.up * ArenaWorld.ShotHeight;
            blade.Rotate(0, Time.deltaTime * 1100, 0, Space.World);
            foreach (var w in ArenaWorld.Wizards)
            {
                if (!Hittable(w, Team) || hit.Contains(w)) continue;
                if (DistanceToSegment(Flat(w.transform.position), prev, p) > .5f) continue;
                hit.Add(w);
                if (CombatRules.Hit(w, ElementSettings.Wind.DanoTajo, (point - from).normalized, Team, Element.Wind)) Hits++;
            }
            Hits += AttackShapes.HitPractice(Team, q => DistanceToSegment(q, prev, p) <= .5f + AttackShapes.PracticeBody, ElementSettings.Wind.DanoTajo, (point - from).normalized, from == a ? practiceA : practiceB);
        }

        static float DistanceToSegment(Vector3 q, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float t = ab.sqrMagnitude > .0001f ? Mathf.Clamp01(Vector3.Dot(q - a, ab) / ab.sqrMagnitude) : 0;
            return (a + ab * t - q).magnitude;
        }

        public override bool Dangerous(Wizard w, out Vector3 away)
        {
            Vector3 axis = (a - b).normalized;
            Vector3 d = Flat(w.transform.position) - point;
            away = Vector3.Cross(axis, Vector3.up);
            if (Vector3.Dot(d, away) < 0) away = -away;
            return w.Team != Team && Mathf.Abs(Vector3.Dot(d, away)) < .9f && Mathf.Abs(Vector3.Dot(d, axis)) < ElementSettings.Wind.DistanciaTajo + .5f;
        }
    }

    /// <summary>Ojo del huracán: anillo de viento que acompaña al mago; el borde daña y empuja hacia fuera; el centro es seguro.</summary>
    public sealed class HurricaneEye : TimedEffect
    {
        readonly Dictionary<object, float> practiceNext = new Dictionary<object, float>();
        public static int Casts, Hits;
        readonly Dictionary<Wizard, float> next = new Dictionary<Wizard, float>();
        MeshRenderer outer, inner;

        public static HurricaneEye Cast(Wizard caster)
        {
            var v = ElementSettings.Wind;
            var h = new GameObject("Ojo del huracán").AddComponent<HurricaneEye>();
            h.Setup(caster, SpellId.HurricaneEye, caster.transform.position, v.DuracionHuracan);
            h.outer = Fx.Flat("Borde del huracán", Fx.DashedRing, h.Center + Vector3.up * .05f, v.RadioHuracan, new Color(.85f, 1, .95f, .9f), h.transform);
            h.inner = Fx.Flat("Ojo (seguro)", Fx.Ring, h.Center + Vector3.up * .055f, v.RadioOjo, A(caster.Look.Light, .55f), h.transform);
            Casts++;
            ArenaAudio.Play(Sfx.Dash, caster.transform.position, .9f, .05f, .5f);
            return h;
        }

        protected override void Tick(float dt)
        {
            if (!Caster || Caster.IsDead) { End(); return; }
            var v = ElementSettings.Wind;
            transform.position = Flat(Caster.transform.position);
            outer.transform.Rotate(0, dt * 300, 0);
            if (Random.value < dt * 40)
            {
                float a = Random.value * Mathf.PI * 2, r = Random.Range(v.RadioOjo, v.RadioHuracan);
                Fx.Sparks(transform.position + new Vector3(Mathf.Cos(a) * r, Random.Range(.2f, 1.6f), Mathf.Sin(a) * r), new Color(.85f, 1, .95f), 1, 3, .06f, .3f, new Vector3(-Mathf.Sin(a), .2f, Mathf.Cos(a)));
            }
            foreach (var w in ArenaWorld.Wizards)
            {
                if (!Hittable(w, Team)) continue;
                Vector3 d = Flat(w.transform.position) - Center;
                float dist = d.magnitude;
                if (dist < v.RadioOjo || dist > v.RadioHuracan + Wizard.BodyRadius) continue;
                if (next.TryGetValue(w, out float t) && Time.time < t) continue;
                next[w] = Time.time + .6f;
                if (CombatRules.Hit(w, v.DanoHuracan, d.normalized, Team, Element.Wind)) Hits++;
                w.Push(dist > .01f ? d / dist : Vector3.forward, v.EmpujeHuracan);
            }
            Vector3 eye = Center;
            Hits += AttackShapes.HitPractice(Team, p => (p - eye).magnitude >= v.RadioOjo && (p - eye).magnitude <= v.RadioHuracan + AttackShapes.PracticeBody, v.DanoHuracan, Vector3.zero, null, practiceNext, .6f);
        }

        public override bool Dangerous(Wizard w, out Vector3 away)
        {
            var v = ElementSettings.Wind;
            Vector3 d = Flat(w.transform.position) - Center;
            away = d.sqrMagnitude > .01f ? d.normalized : Vector3.forward;
            return w.Team != Team && d.magnitude > v.RadioOjo - .2f && d.magnitude < v.RadioHuracan + .8f;
        }
    }

    // ===================================================================== RAYO

    /// <summary>Lanza voltaica: una carga visible en línea (la dirección queda fijada) y después un rayo que atraviesa a los magos hasta una cobertura.</summary>
    public sealed class VoltLance : TimedEffect
    {
        public static int Casts, Fired, Hits;
        Vector3 direction;
        LineRenderer line;

        public static VoltLance Cast(Wizard caster, Vector3 direction)
        {
            var v = ElementSettings.Lightning;
            direction.y = 0;
            direction = direction.sqrMagnitude > .001f ? direction.normalized : caster.AimDirection;
            var l = new GameObject("Lanza voltaica").AddComponent<VoltLance>();
            l.Setup(caster, SpellId.VoltLance, caster.transform.position, v.CargaLanza);
            l.direction = direction;
            var o = new GameObject("Carga");
            o.transform.SetParent(l.transform, false);
            l.line = o.AddComponent<LineRenderer>();
            l.line.sharedMaterial = Fx.Solid;
            l.line.positionCount = 2;
            l.line.useWorldSpace = true;
            l.line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Casts++;
            ArenaAudio.Play(Sfx.Windup, caster.transform.position, .8f, 0, 1.6f);
            return l;
        }

        protected override void Tick(float dt)
        {
            if (!Caster || Caster.IsDead) { End(); return; }
            float p = Mathf.Clamp01(Life / Duration);
            Vector3 start = Caster.transform.position + Vector3.up * ArenaWorld.ShotHeight;
            Vector3 end = start + direction * Reach(start);
            line.SetPosition(0, start);
            line.SetPosition(1, end);
            line.widthMultiplier = Mathf.Lerp(.05f, .2f, p);
            float blink = p > .6f && Mathf.Sin(Life * 70) > 0 ? 1 : .55f;
            line.startColor = line.endColor = A(Look.Light, (.3f + .6f * p) * blink);
            if (Random.value < .6f) Fx.Sparks(start + direction * .6f, Look.Light, 1, 2, .05f, .15f);
        }

        float Reach(Vector3 start)
        {
            float best = ElementSettings.Lightning.AlcanceLanza;
            foreach (var hit in Physics.SphereCastAll(start, .2f, direction, best, ~0, QueryTriggerInteraction.Ignore))
            {
                if (Caster && hit.collider == Caster.Motor) continue;
                var d = hit.collider.GetComponentInParent<IDamageable>();
                if (d != null && !(d is IceWall)) continue; // atraviesa a magos y objetivos
                if (hit.distance < best) best = hit.distance;
            }
            return best;
        }

        protected override void OnEnd()
        {
            if (!Caster || Caster.IsDead || !Caster.CombatActive) return;
            var v = ElementSettings.Lightning;
            Vector3 start = Caster.transform.position + Vector3.up * ArenaWorld.ShotHeight;
            float reach = Reach(start);
            Vector3 end = start + direction * reach;
            Fired++;
            foreach (var hit in Physics.SphereCastAll(start, .4f, direction, reach + .2f, ~0, QueryTriggerInteraction.Ignore))
            {
                var d = hit.collider.GetComponentInParent<IDamageable>();
                if (d == null || d == (IDamageable)Caster) continue;
                if (d is Wizard w && !Hittable(w, Team)) continue;
                if (d is IceWall && hit.distance > reach + .1f) continue;
                if (CombatRules.Hit(d, v.DanoLanza, direction, Team, Element.Lightning) && d is Wizard) Hits++;
            }
            LightningBolt.Show(start, end, Look.Light, .3f, .25f);
            Fx.Flash(start + direction * .6f, A(Look.Light, .9f), .8f, .1f);
            ArenaAudio.Play(Sfx.Impact, start, 1, .04f, 1.9f);
            ArenaCamera.Shake(.15f);
        }

        public override bool Dangerous(Wizard w, out Vector3 away)
        {
            away = Vector3.zero;
            if (!Caster || w.Team == Team) return false;
            Vector3 d = Flat(w.transform.position) - Flat(Caster.transform.position);
            float along = Vector3.Dot(d, direction);
            Vector3 lateral = d - direction * along;
            away = lateral.sqrMagnitude > .01f ? lateral.normalized : new Vector3(direction.z, 0, -direction.x);
            return along > 0 && along < ElementSettings.Lightning.AlcanceLanza && lateral.magnitude < 1;
        }
    }

    /// <summary>Arco conductor: una línea eléctrica entre dos postes (donde estaba el mago y el punto); daña a quien la cruza o la pisa.</summary>
    public sealed class ConductorArc : TimedEffect
    {
        readonly Dictionary<object, float> practiceNext = new Dictionary<object, float>();
        public static int Casts, Hits;
        Vector3 a, b;
        LineRenderer line;
        readonly Dictionary<Wizard, float> next = new Dictionary<Wizard, float>();

        public static ConductorArc Cast(Wizard caster, Vector3 point)
        {
            var v = ElementSettings.Lightning;
            var arc = new GameObject("Arco conductor").AddComponent<ConductorArc>();
            Vector3 start = Flat(caster.transform.position);
            point = WaterPuddle.ClampToArena(point);
            arc.Setup(caster, SpellId.ConductorArc, start, v.DuracionArco);
            // Una cobertura corta la línea.
            Vector3 d = Flat(point) - start;
            if (d.sqrMagnitude > .01f)
                foreach (var hit in Physics.RaycastAll(start + Vector3.up * .5f, d.normalized, d.magnitude, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider.GetComponentInParent<Wizard>() || hit.collider.GetComponentInParent<SpellTarget>() || hit.collider.GetComponentInParent<PracticeTarget>()) continue;
                    if ((Flat(hit.point) - start).magnitude < (Flat(point) - start).magnitude) point = Flat(hit.point) - d.normalized * .1f;
                }
            arc.a = start;
            arc.b = Flat(point);
            var material = caster.Look.FlameMaterial ? caster.Look.FlameMaterial : ArenaWorld.Gold;
            foreach (var p in new[] { arc.a, arc.b })
            {
                var pole = SpellEffects.Part("Poste", PrimitiveType.Cylinder, Vector3.zero, new Vector3(.12f, .35f, .12f), ArenaWorld.Stone, arc.transform);
                pole.transform.position = p + Vector3.up * .35f;
                var tip = SpellEffects.Part("Punta", PrimitiveType.Sphere, Vector3.zero, Vector3.one * .18f, material, arc.transform);
                tip.transform.position = p + Vector3.up * .75f;
            }
            var o = new GameObject("Arco");
            o.transform.SetParent(arc.transform, false);
            arc.line = o.AddComponent<LineRenderer>();
            arc.line.sharedMaterial = Fx.Solid;
            arc.line.positionCount = 10;
            arc.line.widthMultiplier = .1f;
            arc.line.useWorldSpace = true;
            arc.line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Casts++;
            ArenaAudio.Play(Sfx.Impact, point, .7f, .05f, 1.6f);
            return arc;
        }

        protected override void Tick(float dt)
        {
            var v = ElementSettings.Lightning;
            float fade = Mathf.Clamp01((Duration - Life) / .4f);
            for (int i = 0; i < line.positionCount; i++)
            {
                float t = i / (float)(line.positionCount - 1);
                float jitter = i == 0 || i == line.positionCount - 1 ? 0 : Random.Range(-.12f, .12f);
                line.SetPosition(i, Vector3.Lerp(a, b, t) + Vector3.up * (.6f + jitter) + new Vector3(jitter, 0, -jitter));
            }
            line.startColor = line.endColor = A(Look.Light, .9f * fade);
            foreach (var w in ArenaWorld.Wizards)
            {
                if (!Hittable(w, Team)) continue;
                if (Distance(Flat(w.transform.position)) > Wizard.BodyRadius + .15f) continue;
                if (next.TryGetValue(w, out float t) && Time.time < t) continue;
                next[w] = Time.time + v.IntervaloArco;
                if (CombatRules.Hit(w, v.DanoArco, Vector3.zero, Team, Element.Lightning)) { Hits++; LightningBolt.Show(w.transform.position + Vector3.up, Vector3.Lerp(a, b, .5f) + Vector3.up * .6f, Look.Light, .08f, .12f); }
            }
            Hits += AttackShapes.HitPractice(Team, p => Distance(p) <= AttackShapes.PracticeBody + .15f, v.DanoArco, Vector3.zero, null, practiceNext, v.IntervaloArco);
        }

        float Distance(Vector3 q)
        {
            Vector3 ab = b - a;
            float t = ab.sqrMagnitude > .0001f ? Mathf.Clamp01(Vector3.Dot(q - a, ab) / ab.sqrMagnitude) : 0;
            return (a + ab * t - q).magnitude;
        }

        public override bool Dangerous(Wizard w, out Vector3 away)
        {
            Vector3 ab = (b - a).sqrMagnitude > .01f ? (b - a).normalized : Vector3.forward;
            away = Vector3.Cross(ab, Vector3.up);
            Vector3 q = Flat(w.transform.position);
            if (Vector3.Dot(q - a, away) < 0) away = -away;
            return w.Team != Team && Distance(q) < .9f;
        }
    }

    // ===================================================================== TIERRA

    /// <summary>Falla sísmica: una grieta que avanza por tramos desde el mago; cada tramo golpea y ralentiza a quien lo pisa (una vez por lanzamiento).</summary>
    public sealed class SeismicFault : TimedEffect
    {
        readonly HashSet<object> practiceHit = new HashSet<object>();
        public static int Casts, Hits;
        Vector3 direction, start;
        int erupted;
        readonly HashSet<Wizard> hit = new HashSet<Wizard>();
        float nextSegment;

        public static SeismicFault Cast(Wizard caster, Vector3 direction)
        {
            var v = ElementSettings.Earth;
            direction.y = 0;
            direction = direction.sqrMagnitude > .001f ? direction.normalized : caster.AimDirection;
            var f = new GameObject("Falla sísmica").AddComponent<SeismicFault>();
            f.Setup(caster, SpellId.SeismicFault, caster.transform.position, v.Tramos * v.IntervaloTramo + .4f);
            f.direction = direction;
            f.start = Flat(caster.transform.position) + direction * .5f;
            f.transform.rotation = Quaternion.LookRotation(direction);
            // Aviso: el trazado completo de la grieta se ve en el suelo desde el principio.
            for (int i = 0; i < v.Tramos; i++)
            {
                Vector3 c = f.start + direction * (v.LargoTramo * (i + .5f));
                var mark = Fx.Flat("Aviso del tramo", Fx.SquareRing, c + Vector3.up * .04f, .55f, A(caster.Look.Light, .55f), f.transform);
                mark.transform.rotation = Quaternion.LookRotation(direction) * Quaternion.Euler(0, 45, 0);
            }
            Casts++;
            ArenaAudio.Play(Sfx.WallRise, caster.transform.position, .8f, .04f, .6f);
            return f;
        }

        protected override void Tick(float dt)
        {
            var v = ElementSettings.Earth;
            if (erupted >= v.Tramos || Life < nextSegment) return;
            nextSegment = Life + v.IntervaloTramo;
            Vector3 from = start + direction * (v.LargoTramo * erupted);
            Vector3 to = from + direction * v.LargoTramo;
            // Una cobertura detiene la grieta.
            if (AreaHits.Blocked(from, to)) { erupted = v.Tramos; Fx.Sparks(from + Vector3.up * .3f, new Color(.6f, .5f, .4f), 10, 3, .1f, .3f); return; }
            erupted++;
            Vector3 c = (from + to) * .5f;
            var rock = SpellEffects.Part("Roca de la falla", PrimitiveType.Cube, Vector3.zero, new Vector3(.9f, .5f, v.LargoTramo * .9f), SpellMats.Rock, transform);
            rock.transform.position = c + Vector3.up * .2f;
            rock.transform.rotation = Quaternion.LookRotation(direction) * Quaternion.Euler(Random.Range(-8, 8), 0, Random.Range(-10, 10));
            Fx.Sparks(c + Vector3.up * .3f, new Color(.6f, .5f, .4f), 10, 4, .12f, .4f, Vector3.up);
            ArenaAudio.Play(Sfx.Bump, c, .8f, .05f, .6f);
            ArenaCamera.Shake(.08f);
            foreach (var w in ArenaWorld.Wizards)
            {
                if (!Hittable(w, Team) || hit.Contains(w)) continue;
                Vector3 d = Flat(w.transform.position) - from;
                float along = Vector3.Dot(d, direction);
                if (along < -.2f || along > v.LargoTramo + .2f || (d - direction * along).magnitude > .6f + Wizard.BodyRadius * .5f) continue;
                hit.Add(w);
                if (CombatRules.Hit(w, v.DanoFalla, direction, Team, Element.Earth, v.RalentizacionFalla, 1)) Hits++;
            }
            Hits += AttackShapes.HitPractice(Team, p => AttackShapes.DistanceToSegment(p, from, to) <= .6f + AttackShapes.PracticeBody, v.DanoFalla, direction, practiceHit);
        }

        public override bool Dangerous(Wizard w, out Vector3 away)
        {
            Vector3 d = Flat(w.transform.position) - start;
            float along = Vector3.Dot(d, direction);
            Vector3 lateral = d - direction * along;
            away = lateral.sqrMagnitude > .01f ? lateral.normalized : new Vector3(direction.z, 0, -direction.x);
            return w.Team != Team && along > 0 && along < ElementSettings.Earth.Tramos * ElementSettings.Earth.LargoTramo && lateral.magnitude < 1.1f;
        }
    }

    /// <summary>Derrumbe: rejilla de 3 × 3 casillas; tras el aviso caen rocas en seis y quedan tres huecos seguros bien visibles.</summary>
    public sealed class Rockfall : TimedEffect
    {
        public static int Casts, Hits;
        /// <summary>
        /// Huecos seguros posibles (tres casillas). Ninguno incluye la del centro (4): la casilla apuntada siempre cae, así un lanzamiento
        /// bien apuntado alcanza a un rival que no se mueve; quien se mueve a tiempo encuentra un hueco.
        /// </summary>
        static readonly int[][] patterns =
        {
            new[] { 0, 2, 7 }, new[] { 1, 6, 8 }, new[] { 0, 5, 7 }, new[] { 2, 3, 7 }, new[] { 1, 3, 8 }, new[] { 1, 5, 6 },
        };
        public int[] Safe { get; private set; }
        Quaternion rotation;
        readonly List<MeshRenderer> markList = new List<MeshRenderer>();
        readonly List<Transform> rocks = new List<Transform>();

        public static Rockfall Cast(Wizard caster, Vector3 point)
        {
            var v = ElementSettings.Earth;
            var r = new GameObject("Derrumbe").AddComponent<Rockfall>();
            r.Setup(caster, SpellId.Rockfall, WaterPuddle.ClampToArena(point), v.AvisoDerrumbe + .35f);
            Vector3 facing = Flat(point) - Flat(caster.transform.position);
            r.rotation = Quaternion.LookRotation(facing.sqrMagnitude > .01f ? facing.normalized : caster.AimDirection);
            r.Safe = patterns[Random.Range(0, patterns.Length)];
            for (int i = 0; i < 9; i++)
            {
                bool safe = System.Array.IndexOf(r.Safe, i) >= 0;
                Vector3 c = r.Cell(i);
                var m = Fx.Flat(safe ? "Hueco seguro" : "Casilla de caída", safe ? Fx.SquareRing : Fx.Hexagon, c + Vector3.up * .04f, v.LadoDerrumbe * (safe ? .62f : .55f),
                    safe ? new Color(.45f, 1, .6f, .9f) : new Color(.95f, .55f, .3f, .55f), r.transform);
                m.transform.rotation = r.rotation * Quaternion.Euler(0, 45, 0);
                if (!safe)
                {
                    r.markList.Add(m);
                    var rock = SpellEffects.Part("Roca", PrimitiveType.Cube, Vector3.zero, Vector3.one * v.LadoDerrumbe * .6f, SpellMats.Rock, r.transform).transform;
                    rock.position = c + Vector3.up * 7;
                    rock.rotation = Random.rotation;
                    r.rocks.Add(rock);
                }
            }
            Casts++;
            ArenaAudio.Play(Sfx.WallRise, point, .7f, .04f, .5f);
            return r;
        }

        Vector3 Cell(int i)
        {
            float s = ElementSettings.Earth.LadoDerrumbe;
            return Center + rotation * new Vector3((i % 3 - 1) * s, 0, (i / 3 - 1) * s);
        }

        /// <summary>Centro de la casilla <paramref name="i"/> (0..8, por filas desde el lado del lanzador).</summary>
        public Vector3 CellCenter(int i) => Cell(i);

        public bool IsSafeCell(Vector3 p)
        {
            int cell = CellOf(p);
            return cell < 0 || System.Array.IndexOf(Safe, cell) >= 0;
        }

        int CellOf(Vector3 p)
        {
            float s = ElementSettings.Earth.LadoDerrumbe;
            Vector3 local = Quaternion.Inverse(rotation) * (Flat(p) - Center);
            int x = Mathf.RoundToInt(local.x / s), z = Mathf.RoundToInt(local.z / s);
            if (Mathf.Abs(x) > 1 || Mathf.Abs(z) > 1) return Mathf.Abs(local.x) <= s * 1.5f + .15f && Mathf.Abs(local.z) <= s * 1.5f + .15f ? (Mathf.Clamp(z, -1, 1) + 1) * 3 + Mathf.Clamp(x, -1, 1) + 1 : -1;
            return (z + 1) * 3 + x + 1;
        }

        protected override void Tick(float dt)
        {
            var v = ElementSettings.Earth;
            float p = Mathf.Clamp01(Life / v.AvisoDerrumbe);
            foreach (var m in markList) if (m) Fx.SetColor(m, new Color(.95f, .55f, .3f, Mathf.Lerp(.3f, .8f, p) * (p > .6f && Mathf.Sin(Life * 60) > 0 ? 1 : .7f)));
            int k = 0;
            for (int i = 0; i < 9; i++)
            {
                if (System.Array.IndexOf(Safe, i) >= 0) continue;
                var rock = rocks[k++];
                if (rock) rock.position = Cell(i) + Vector3.up * Mathf.Lerp(7, .35f, p * p);
            }
            if (Life >= v.AvisoDerrumbe && !struck) Strike();
        }

        bool struck;

        void Strike()
        {
            struck = true;
            var v = ElementSettings.Earth;
            foreach (var w in ArenaWorld.Wizards)
            {
                if (!Hittable(w, Team)) continue;
                int cell = CellOf(w.transform.position);
                if (cell < 0 || System.Array.IndexOf(Safe, cell) >= 0) continue;
                if (CombatRules.Hit(w, v.DanoDerrumbe, Vector3.down, Team, Element.Earth)) Hits++;
            }
            for (int i = 0; i < 9; i++)
                if (System.Array.IndexOf(Safe, i) < 0) foreach (var t in SpellTarget.Live.ToArray())
                    if (t && t.Alive && (t.Team != Team || t is SeedPod) && CellOf(t.transform.position) == i) t.TakeDamage(v.DanoDerrumbe, Vector3.down, Team);
            Hits += AttackShapes.HitPractice(Team, p => { int cell = CellOf(p); return cell >= 0 && System.Array.IndexOf(Safe, cell) < 0; }, v.DanoDerrumbe, Vector3.down);
            foreach (var m in markList) if (m) m.enabled = false;
            Fx.Sparks(Center + Vector3.up * .3f, new Color(.6f, .5f, .4f), 30, 6, .15f, .5f, Vector3.up);
            ArenaAudio.Play(Sfx.SealBoom, Center, .9f, .04f, .55f);
            ArenaCamera.Shake(.3f);
        }

        public override bool Dangerous(Wizard w, out Vector3 away)
        {
            away = Vector3.zero;
            if (w.Team == Team || struck) return false;
            int cell = CellOf(w.transform.position);
            if (cell < 0 || System.Array.IndexOf(Safe, cell) >= 0) return false;
            // Hacia el hueco seguro más cercano.
            Vector3 best = Vector3.zero;
            float d = float.MaxValue;
            foreach (int s in Safe)
            {
                Vector3 c = Cell(s) - Flat(w.transform.position);
                if (c.magnitude < d) { d = c.magnitude; best = c; }
            }
            away = best.sqrMagnitude > .01f ? best.normalized : Vector3.forward;
            return true;
        }
    }

    // ===================================================================== NATURALEZA

    /// <summary>Raíces: un círculo que crece durante el aviso; al cerrarse, sujeta a los rivales que siguen dentro.</summary>
    public sealed class RootSnare : TimedEffect
    {
        public static int Casts, Rooted;
        MeshRenderer ring, fill;

        public static RootSnare Cast(Wizard caster, Vector3 point)
        {
            var v = ElementSettings.Nature;
            var r = new GameObject("Raíces").AddComponent<RootSnare>();
            r.Setup(caster, SpellId.Roots, WaterPuddle.ClampToArena(point), v.AvisoRaices);
            r.ring = Fx.Flat("Borde de las raíces", Fx.DashedRing, r.Center + Vector3.up * .05f, v.RadioRaices, new Color(.55f, .9f, .4f, .9f), r.transform);
            r.fill = Fx.Flat("Raíces creciendo", Fx.Disc, r.Center + Vector3.up * .045f, .01f, new Color(.35f, .6f, .25f, .45f), r.transform);
            Casts++;
            ArenaAudio.Play(Sfx.PuddleSplash, point, .5f, .05f, .5f);
            return r;
        }

        protected override void Tick(float dt)
        {
            float p = Mathf.Clamp01(Life / Duration), r = ElementSettings.Nature.RadioRaices;
            fill.transform.localScale = new Vector3(r * p, 1, r * p);
            ring.transform.Rotate(0, -dt * 90, 0);
            if (Random.value < dt * 20) Fx.Sparks(Center + Random.insideUnitSphere * r * .8f, new Color(.45f, .8f, .3f), 1, 1, .06f, .3f, Vector3.up);
        }

        protected override void OnEnd()
        {
            var v = ElementSettings.Nature;
            foreach (var w in ArenaWorld.Wizards)
                if (Hittable(w, Team) && InsideCircle(w, Center, v.RadioRaices) && w.Root(v.DuracionRaices)) Rooted++;
            Fx.Pulse(Center + Vector3.up * .05f, Fx.Ring, v.RadioRaices, v.RadioRaices * .3f, new Color(.55f, .9f, .4f, .9f), new Color(.55f, .9f, .4f, 0), .3f);
        }

        public override bool Dangerous(Wizard w, out Vector3 away) => AwayFrom(w, Center, ElementSettings.Nature.RadioRaices, out away);
    }

    /// <summary>Zarzal: zona de espinas que ralentiza y daña poco a poco a los rivales que la cruzan.</summary>
    public sealed class Bramble : TimedEffect
    {
        readonly Dictionary<object, float> practiceNext = new Dictionary<object, float>();
        public static int Casts, Hits;
        readonly Dictionary<Wizard, float> next = new Dictionary<Wizard, float>();

        public static Bramble Cast(Wizard caster, Vector3 point)
        {
            var v = ElementSettings.Nature;
            var b = new GameObject("Zarzal").AddComponent<Bramble>();
            b.Setup(caster, SpellId.Bramble, WaterPuddle.ClampToArena(point), v.DuracionZarzal);
            Fx.Flat("Suelo del zarzal", Fx.Disc, b.Center + Vector3.up * .035f, v.RadioZarzal, new Color(.25f, .4f, .15f, .55f), b.transform);
            Fx.Flat("Borde del zarzal", Fx.DashedRing, b.Center + Vector3.up * .04f, v.RadioZarzal, new Color(.55f, .85f, .35f, .85f), b.transform);
            for (int i = 0; i < 9; i++)
            {
                Vector2 o = Random.insideUnitCircle * v.RadioZarzal * .85f;
                var spike = SpellEffects.Part("Espino", PrimitiveType.Cube, Vector3.zero, new Vector3(.07f, .35f, .07f), SpellMats.Vine, b.transform);
                spike.transform.position = b.Center + new Vector3(o.x, .15f, o.y);
                spike.transform.rotation = Quaternion.Euler(Random.Range(-30, 30), Random.Range(0, 360), Random.Range(-30, 30));
            }
            Casts++;
            return b;
        }

        protected override void Tick(float dt)
        {
            var v = ElementSettings.Nature;
            foreach (var w in ArenaWorld.Wizards)
            {
                if (!Hittable(w, Team) || !InsideCircle(w, Center, v.RadioZarzal)) continue;
                w.ApplySlow(v.RalentizacionZarzal, .35f);
                if (next.TryGetValue(w, out float t) && Time.time < t) continue;
                next[w] = Time.time + .6f;
                if (w.TakeDamage(v.DanoZarzal, Vector3.zero, Team)) Hits++;
            }
            Vector3 c = Center;
            Hits += AttackShapes.HitPractice(Team, p => (p - c).magnitude <= v.RadioZarzal + AttackShapes.PracticeBody, v.DanoZarzal, Vector3.zero, null, practiceNext, .6f);
        }

        public override bool Dangerous(Wizard w, out Vector3 away) => AwayFrom(w, Center, ElementSettings.Nature.RadioZarzal, out away);
    }

    /// <summary>Flor vital: se puede destruir; cada pulso cura a los aliados cercanos (sin pasar de la vida máxima).</summary>
    public sealed class LifeFlower : SpellTarget
    {
        public static int Planted, Pulses, Healed, Destroyed;
        float nextPulse;
        int pulses;
        Transform bloom;
        MeshRenderer area;

        public static LifeFlower Plant(Wizard caster, Vector3 point)
        {
            var v = ElementSettings.Nature;
            // Una sola flor por mago: la anterior se marchita.
            var old = Find<LifeFlower>(f => f.Caster == caster);
            if (old) old.End();
            var f = new GameObject("Flor vital").AddComponent<LifeFlower>();
            f.Setup(caster, SpellId.LifeFlower, point, v.PulsosFlor * v.IntervaloFlor + .3f);
            f.MaxHealth = f.Health = v.VidaFlor;
            f.Body(.32f, 1.15f);
            SpellEffects.Part("Tallo", PrimitiveType.Cylinder, new Vector3(0, .4f, 0), new Vector3(.08f, .4f, .08f), SpellMats.Vine, f.transform);
            f.bloom = SpellEffects.Part("Flor", PrimitiveType.Sphere, new Vector3(0, .95f, 0), new Vector3(.45f, .3f, .45f), SpellMats.Flower, f.transform).transform;
            for (int i = 0; i < 2; i++)
            {
                var leaf = SpellEffects.Part("Hoja", PrimitiveType.Cube, new Vector3(i == 0 ? -.16f : .16f, .35f, 0), new Vector3(.25f, .04f, .12f), SpellMats.Vine, f.transform);
                leaf.transform.localRotation = Quaternion.Euler(0, 0, i == 0 ? 25 : -25);
            }
            f.area = Fx.Flat("Alcance de la flor", Fx.DashedRing, f.Center + Vector3.up * .04f, v.RadioFlor, new Color(.45f, 1, .5f, .5f), f.transform);
            f.nextPulse = .3f;
            Planted++;
            ArenaAudio.Play(Sfx.Ready, point, .6f, .03f, 1.2f);
            return f;
        }

        protected override void Tick(float dt)
        {
            var v = ElementSettings.Nature;
            area.transform.Rotate(0, dt * 30, 0);
            if (bloom) bloom.localScale = new Vector3(.45f, .3f, .45f) * (1 + Mathf.Sin(Life * 4) * .06f);
            if (Life < nextPulse || pulses >= v.PulsosFlor) return;
            nextPulse = Life + v.IntervaloFlor;
            pulses++;
            Pulses++;
            Fx.Pulse(Center + Vector3.up * .06f, Fx.Ring, .3f, v.RadioFlor, new Color(.45f, 1, .5f, .9f), new Color(.45f, 1, .5f, 0), .4f);
            foreach (var w in ArenaWorld.Wizards)
                if (w && !w.IsDead && w.Team == Team && InsideCircle(w, Center, v.RadioFlor)) Healed += w.Heal(v.CuraFlor);
        }

        protected override void Broken()
        {
            Destroyed++;
            Fx.Text(transform.position + Vector3.up * 1.8f, "¡FLOR ROTA!", new Color(1, .6f, .8f), .9f);
            Fx.Sparks(transform.position + Vector3.up * .8f, new Color(1, .6f, .8f), 16, 3, .1f, .4f);
            End();
        }
    }

    /// <summary>Vaina explosiva: estalla cuando la alcanza un golpe (de cualquiera) y daña a los rivales de quien la plantó.</summary>
    public sealed class SeedPod : SpellTarget
    {
        public static int Planted, Exploded, Hits;
        Transform pod;
        protected override int TargetTeam => Teams.Structure;
        public override bool Alive => !Finished && Life > .35f;

        public static SeedPod Plant(Wizard caster, Vector3 point)
        {
            var v = ElementSettings.Nature;
            // Como mucho N vainas por mago: la más antigua se seca.
            int mine = 0;
            SeedPod oldest = null;
            foreach (var e in All)
                if (e is SeedPod p && !p.Finished && p.Caster == caster) { mine++; if (!oldest || p.Life > oldest.Life) oldest = p; }
            if (mine >= v.MaxVainas && oldest) oldest.End();
            var s = new GameObject("Vaina explosiva").AddComponent<SeedPod>();
            s.Setup(caster, SpellId.SeedPod, point, v.MechaVaina + 1);
            s.MaxHealth = s.Health = 1;
            s.Body(.3f, 1.05f);
            s.pod = SpellEffects.Part("Vaina", PrimitiveType.Sphere, new Vector3(0, .45f, 0), new Vector3(.5f, .7f, .5f), SpellMats.Vine, s.transform).transform;
            SpellEffects.Part("Punta", PrimitiveType.Sphere, new Vector3(0, .85f, 0), Vector3.one * .18f, caster.Look.FlameMaterial ? caster.Look.FlameMaterial : SpellMats.Flower, s.transform);
            Fx.Flat("Alcance de la vaina", Fx.DashedRing, s.Center + Vector3.up * .04f, v.RadioVaina, A(caster.Look.Light, .45f), s.transform);
            // Mecha: un anillo que se cierra y una chispa que baja por el tallo hasta la vaina.
            s.fuseRing = Fx.Flat("Mecha de la vaina", Fx.Ring, s.Center + Vector3.up * .05f, .55f, new Color(1, .75f, .3f, .9f), s.transform);
            s.spark = SpellEffects.Part("Chispa de la mecha", PrimitiveType.Sphere, new Vector3(0, 1.25f, 0), Vector3.one * .14f, SpellMats.Ember, s.transform).transform;
            Planted++;
            ArenaAudio.Play(Sfx.PuddleSplash, point, .5f, .05f, 1.4f);
            return s;
        }

        Transform spark;
        MeshRenderer fuseRing;
        /// <summary>Estalló por un golpe (no por acabarse la mecha).</summary>
        public bool Triggered { get; private set; }
        public static int FuseBursts, HitBursts;
        public float FuseLeft => Mathf.Max(0, ElementSettings.Nature.MechaVaina - Life);

        protected override void Tick(float dt)
        {
            var v = ElementSettings.Nature;
            float p = Mathf.Clamp01(Life / v.MechaVaina);
            if (pod) pod.localScale = new Vector3(.5f, .7f, .5f) * (1 + Mathf.Sin(Life * (6 + p * 30)) * (.05f + p * .08f));
            if (spark) { spark.localPosition = new Vector3(0, Mathf.Lerp(1.25f, .7f, p), 0); if (Random.value < .5f) Fx.Sparks(spark.position, new Color(1, .7f, .3f), 1, 1.2f, .05f, .2f, Vector3.up); }
            if (fuseRing) { fuseRing.transform.localScale = Vector3.one * Mathf.Lerp(1, .15f, p); Fx.SetColor(fuseRing, new Color(1, .75f, .3f, p > .7f && Mathf.Sin(Life * 40) > 0 ? 1 : .7f)); }
            if (Life >= v.MechaVaina) Explode(false);
        }

        public override bool TakeDamage(int damage, Vector3 direction, int sourceTeam)
        {
            if (!Alive) return false;
            Explode(true);
            return true;
        }

        void Explode(bool byHit)
        {
            if (Finished) return;
            var v = ElementSettings.Nature;
            Exploded++;
            Triggered = byHit;
            if (byHit) HitBursts++; else FuseBursts++;
            Vector3 c = Center;
            Health = 0;
            End();
            // El daño es de la vaina aunque la haga estallar otro hechizo.
            int hits;
            using (CastLedger.As(Record)) hits = AreaHits.Strike(c, v.RadioVaina, v.DanoVaina, Team, Element.Nature, v.EmpujeVaina);
            Hits += hits;
            Drill.Report(SpellId.SeedPod, Caster, hits, byHit);
            Fx.Pulse(c + Vector3.up * .05f, Fx.Ring, .3f, v.RadioVaina * 1.1f, new Color(.7f, 1, .4f, 1), new Color(.7f, 1, .4f, 0), .3f);
            Fx.Sparks(c + Vector3.up * .5f, new Color(.6f, .9f, .3f), 26, 6, .14f, .45f);
            ArenaAudio.Play(Sfx.SealBoom, c, .8f, .05f, 1.3f);
            ArenaCamera.Shake(.2f);
        }

        public override bool Dangerous(Wizard w, out Vector3 away) => AwayFrom(w, Center, ElementSettings.Nature.RadioVaina, out away);
    }

    // ===================================================================== SOMBRA

    /// <summary>Señuelo: copia quieta del mago que imita su gesto al lanzar; se deshace con cualquier golpe.</summary>
    public sealed class Decoy : SpellTarget
    {
        public static int Created, Fooled, Gestures;
        Transform body;
        float lastCast;
        LineRenderer fakeAim;
        float fakeAimTime;

        public static Decoy Create(Wizard caster, Vector3 point)
        {
            var v = ElementSettings.Shadow;
            var old = Find<Decoy>(d => d.Caster == caster);
            if (old) old.End();
            var d = new GameObject("Señuelo").AddComponent<Decoy>();
            d.Setup(caster, SpellId.Decoy, point, v.DuracionSenuelo);
            d.MaxHealth = d.Health = 1;
            d.Body(Wizard.BodyRadius + .05f, 1.7f);
            if (caster.Body)
            {
                d.body = Instantiate(caster.Body.gameObject, d.transform).transform;
                d.body.localPosition = Vector3.zero;
                d.body.localRotation = Quaternion.identity;
                d.body.localScale = Vector3.one;
                foreach (var c in d.body.GetComponentsInChildren<Collider>()) Destroy(c);
                foreach (var r in d.body.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
            }
            d.transform.rotation = caster.transform.rotation;
            Fx.Flat("Marca", Fx.Ring, d.Center + Vector3.up * .03f, .62f, A(caster.Look.Marker, .8f), d.transform);
            var o = new GameObject("Aviso falso");
            o.transform.SetParent(d.transform, false);
            d.fakeAim = o.AddComponent<LineRenderer>();
            d.fakeAim.sharedMaterial = Fx.Solid;
            d.fakeAim.positionCount = 2;
            d.fakeAim.useWorldSpace = true;
            d.fakeAim.widthMultiplier = .12f;
            d.fakeAim.enabled = false;
            d.lastCast = caster.LastCastTime;
            Created++;
            Fx.Embers(point, new Color(.3f, .15f, .4f), 14, .5f, .3f, .7f);
            ArenaAudio.Play(Sfx.Dash, point, .6f, .05f, .7f);
            return d;
        }

        protected override void Tick(float dt)
        {
            if (!Caster || Caster.IsDead) { End(); return; }
            // Mira hacia donde apunta el mago y repite su gesto cuando lanza.
            Vector3 aim = Caster.AimPoint - transform.position;
            aim.y = 0;
            if (aim.sqrMagnitude > .1f) transform.rotation = Quaternion.LookRotation(Caster.AimDirection);
            if (Caster.LastCastTime > lastCast)
            {
                lastCast = Caster.LastCastTime;
                Gestures++;
                fakeAimTime = .18f;
                Fx.Flash(transform.position + Vector3.up * 1.5f + transform.forward * .5f, A(Look.Light, .9f), .5f, .1f);
                Fx.Sparks(transform.position + Vector3.up * ArenaWorld.ShotHeight + transform.forward * .7f, Look.Trail, 5, 2.5f, .1f, .25f, transform.forward);
            }
            if (body)
            {
                float recoil = Mathf.Clamp01(fakeAimTime / .18f);
                body.localPosition = new Vector3(0, Mathf.Sin(Life * 3) * .02f, -recoil * .08f);
            }
            fakeAimTime = Mathf.Max(0, fakeAimTime - dt);
            fakeAim.enabled = fakeAimTime > 0;
            if (fakeAim.enabled)
            {
                Vector3 s = transform.position + Vector3.up * ArenaWorld.ShotHeight + transform.forward * .45f;
                fakeAim.SetPosition(0, s);
                fakeAim.SetPosition(1, s + transform.forward * 4);
                fakeAim.startColor = A(Look.Light, .7f);
                fakeAim.endColor = A(Look.Light, 0);
            }
        }

        public override bool TakeDamage(int damage, Vector3 direction, int sourceTeam)
        {
            if (!Alive || sourceTeam == Team) return false;
            Fooled++;
            Fx.Text(transform.position + Vector3.up * 2.2f, "¡ERA UN SEÑUELO!", new Color(.78f, .55f, 1), 1);
            Fx.Embers(transform.position, new Color(.3f, .15f, .4f), 24, .5f, .35f, .8f);
            ArenaAudio.Play(Sfx.WallFade, transform.position, .7f, .04f, 1.5f);
            Health = 0;
            End();
            return true;
        }
    }

    /// <summary>Eco oscuro: un estallido en el punto y, tras el aviso del anillo que se cierra, el mismo estallido otra vez.</summary>
    public sealed class DarkEcho : TimedEffect
    {
        public static int Casts, Hits, EchoHits;
        MeshRenderer ring;

        public static DarkEcho Cast(Wizard caster, Vector3 point)
        {
            var v = ElementSettings.Shadow;
            var e = new GameObject("Eco oscuro").AddComponent<DarkEcho>();
            e.Setup(caster, SpellId.DarkEcho, WaterPuddle.ClampToArena(point), v.RetardoEco);
            Hits += e.Burst();
            e.ring = Fx.Flat("Eco que vuelve", Fx.Ring, e.Center + Vector3.up * .05f, v.RadioEco * 1.6f, A(caster.Look.Light, .9f), e.transform);
            Fx.Flat("Zona del eco", Fx.DashedRing, e.Center + Vector3.up * .045f, v.RadioEco, A(caster.Look.Light, .6f), e.transform);
            Casts++;
            return e;
        }

        int Burst()
        {
            var v = ElementSettings.Shadow;
            int n = AreaHits.Strike(Center, v.RadioEco, v.DanoEco, Team, Element.Shadow);
            Fx.Pulse(Center + Vector3.up * .05f, Fx.Disc, .3f, v.RadioEco, A(Look.Light, .6f), A(new Color(.2f, .1f, .3f), 0), .3f);
            Fx.Embers(Center, new Color(.35f, .15f, .5f), 18, v.RadioEco * .8f, .3f, .6f);
            ArenaAudio.Play(Sfx.SealBoom, Center, .7f, .04f, 1.6f);
            return n;
        }

        protected override void Tick(float dt)
        {
            var v = ElementSettings.Shadow;
            float p = Mathf.Clamp01(Life / Duration);
            float r = Mathf.Lerp(v.RadioEco * 1.6f, v.RadioEco, p);
            ring.transform.localScale = new Vector3(r, 1, r);
            Fx.SetColor(ring, A(Look.Light, p > .6f && Mathf.Sin(Life * 60) > 0 ? 1 : .6f));
        }

        protected override void OnEnd() { EchoHits += Burst(); }

        public override bool Dangerous(Wizard w, out Vector3 away) => AwayFrom(w, Center, ElementSettings.Shadow.RadioEco, out away);
    }

    /// <summary>Velo de sombras: cúpula fija; quien está dentro y es de su bando no muestra su preparación (los proyectiles sí se ven).</summary>
    public sealed class ShadowVeil : TimedEffect
    {
        public static int Casts;

        public static ShadowVeil Cast(Wizard caster, Vector3 point)
        {
            var v = ElementSettings.Shadow;
            var s = new GameObject("Velo de sombras").AddComponent<ShadowVeil>();
            s.Setup(caster, SpellId.ShadowVeil, WaterPuddle.ClampToArena(point), v.DuracionVelo);
            var dome = SpellEffects.Part("Cúpula", PrimitiveType.Sphere, new Vector3(0, .3f, 0), new Vector3(v.RadioVelo * 2, 2.2f, v.RadioVelo * 2), SpellMats.Shadow, s.transform);
            var m = new Material(Fx.Soft) { name = "Velo", color = new Color(.12f, .06f, .2f, .55f) };
            dome.GetComponent<Renderer>().sharedMaterial = m;
            Fx.Flat("Borde del velo", Fx.Ring, s.Center + Vector3.up * .05f, v.RadioVelo, A(caster.Look.Light, .7f), s.transform);
            Casts++;
            ArenaAudio.Play(Sfx.WallFade, point, .8f, .04f, .6f);
            return s;
        }

        protected override void Tick(float dt)
        {
            if (Random.value < dt * 10) Fx.Embers(Center + Random.insideUnitSphere * ElementSettings.Shadow.RadioVelo * .7f, new Color(.25f, .1f, .35f), 1, .2f, .3f, .8f);
        }

        public static bool Covers(Wizard w)
        {
            if (!w) return false;
            foreach (var e in All)
                if (e is ShadowVeil s && !s.Finished && s.Team == w.Team && (Flat(w.transform.position) - s.Center).magnitude <= ElementSettings.Shadow.RadioVelo) return true;
            return false;
        }
    }
}
