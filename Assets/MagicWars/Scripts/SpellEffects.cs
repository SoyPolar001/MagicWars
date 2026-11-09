using System.Collections.Generic;
using UnityEngine;

namespace MagicWars
{
    /// <summary>Limpieza común de los efectos de los hechizos nuevos al terminar o reiniciar una ronda (y al cambiar de arena).</summary>
    public static class SpellEffects
    {
        public static void ClearAll()
        {
            foreach (var b in AirBlade.Active.ToArray()) if (b) ArenaWorld.Dispose(b.gameObject);
            AirBlade.Active.Clear();
            foreach (var w in Whirlwind.Active.ToArray()) if (w) ArenaWorld.Dispose(w.gameObject);
            Whirlwind.Active.Clear();
            foreach (var u in UndertowMark.Active.ToArray()) if (u) ArenaWorld.Dispose(u.gameObject);
            UndertowMark.Active.Clear();
            foreach (var s in StormBeacon.Active.ToArray()) if (s) ArenaWorld.Dispose(s.gameObject);
            StormBeacon.Active.Clear();
            foreach (var l in LightningBolt.Active.ToArray()) if (l) ArenaWorld.Dispose(l.gameObject);
            LightningBolt.Active.Clear();
            // Ampliación: zonas, rastros, flores, vainas, señuelos, ecos y velos.
            TimedEffect.ClearAll();
        }

        /// <summary>¿Queda algún efecto de los hechizos nuevos en la arena?</summary>
        public static int Count => AirBlade.Active.Count + Whirlwind.Active.Count + UndertowMark.Active.Count + StormBeacon.Active.Count + TimedEffect.All.Count;

        public static void ResetStats()
        {
            AirBlade.Thrown = AirBlade.Returned = AirBlade.OutHits = AirBlade.BackHits = 0;
            Whirlwind.Casts = Whirlwind.Deflected = 0;
            UndertowMark.Casts = UndertowMark.Pulls = 0;
            StormBeacon.Casts = StormBeacon.Strikes = StormBeacon.Beeps = StormBeacon.Victims = 0;
            ChainLightning.Casts = ChainLightning.FirstHits = ChainLightning.Jumps = ChainLightning.JumpsBlocked = 0;
            FireSpells.FanCasts = 0;
        }

        /// <summary>Cuerpo visible de un efecto: una primitiva sin colisión.</summary>
        public static GameObject Part(string name, PrimitiveType type, Vector3 local, Vector3 scale, Material material, Transform parent)
        {
            var obj = ArenaWorld.Shape(name, type, local, scale, material, parent, false);
            obj.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return obj;
        }

        /// <summary>¿Hay una cobertura (o muro de hielo) entre dos puntos? Los personajes no cuentan.</summary>
        public static bool Blocked(Vector3 a, Vector3 b, out Collider blocker)
        {
            blocker = null;
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < .01f) return false;
            float best = float.MaxValue;
            foreach (var hit in Physics.RaycastAll(a, d / len, len, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<Wizard>() || hit.collider.GetComponentInParent<PracticeTarget>()) continue;
                if (hit.distance < best) { best = hit.distance; blocker = hit.collider; }
            }
            return blocker;
        }
    }

    /// <summary>Cuchilla de aire: búmeran que sale, vuelve al lanzador y golpea como mucho una vez a cada rival en cada trayecto.</summary>
    public sealed class AirBlade : MonoBehaviour
    {
        public static readonly List<AirBlade> Active = new List<AirBlade>();
        public static int Thrown, Returned, OutHits, BackHits;
        public Wizard Caster { get; private set; }
        public int Team { get; private set; }
        public bool Returning { get; private set; }
        public readonly HashSet<IDamageable> HitOut = new HashSet<IDamageable>(), HitBack = new HashSet<IDamageable>();
        Vector3 direction;
        float traveled, life, speed, range, hover;
        /// <summary>Pausa al final de la ida: separa los dos golpes más de 0,5 s (si no, la protección tras un golpe anularía la vuelta).</summary>
        public const float Hover = .55f;
        int damage;
        Transform spinner;

        public static AirBlade Throw(Wizard caster, Vector3 position, Vector3 direction)
        {
            var v = ElementSettings.Wind;
            direction.y = 0;
            var obj = new GameObject("Cuchilla de aire");
            obj.transform.SetParent(ArenaWorld.Runtime, false);
            obj.transform.position = position;
            var blade = obj.AddComponent<AirBlade>();
            blade.record = CastLedger.Current;
            blade.Caster = caster;
            blade.Team = caster.Team;
            blade.direction = direction.sqrMagnitude > .001f ? direction.normalized : caster.AimDirection;
            blade.speed = v.VelocidadCuchilla;
            blade.range = v.AlcanceCuchilla;
            blade.damage = v.DanoCuchilla;
            // Media luna que gira: dos láminas cruzadas y una estela.
            blade.spinner = new GameObject("Hojas").transform;
            blade.spinner.SetParent(obj.transform, false);
            var material = caster.Look.FlameMaterial ? caster.Look.FlameMaterial : ArenaWorld.Teal;
            SpellEffects.Part("Hoja", PrimitiveType.Cube, Vector3.zero, new Vector3(.78f, .05f, .16f), material, blade.spinner);
            SpellEffects.Part("Hoja", PrimitiveType.Cube, Vector3.zero, new Vector3(.16f, .05f, .78f), material, blade.spinner);
            var trail = obj.AddComponent<TrailRenderer>();
            trail.sharedMaterial = Fx.Soft;
            trail.time = .25f;
            trail.widthMultiplier = .55f;
            trail.widthCurve = AnimationCurve.Linear(0, 1, 1, 0);
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(caster.Look.Light, 1) }, new[] { new GradientAlphaKey(.7f, 0), new GradientAlphaKey(0, 1) });
            trail.colorGradient = g;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Active.Add(blade);
            Thrown++;
            return blade;
        }

        CastRecord record;

        void OnDestroy() { Active.Remove(this); }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            using var scope = CastLedger.As(record);
            life += dt;
            if (spinner) spinner.Rotate(0, dt * 1100, 0);
            if (!Caster || Caster.IsDead || life > 8) { Vanish(); return; }
            Vector3 home = Caster.transform.position + Vector3.up * ArenaWorld.ShotHeight;
            Vector3 dir = Returning ? home - transform.position : direction;
            dir.y = 0;
            float distHome = dir.magnitude;
            if (Returning && distHome < .55f) { Returned++; Fx.Sparks(transform.position, Caster.Look.Light, 6, 2, .07f, .25f); ArenaWorld.Dispose(gameObject); return; }
            dir = dir.sqrMagnitude > .0001f ? dir.normalized : direction;
            if (Returning && hover > 0) { hover -= dt; return; }
            float step = Mathf.Min(speed * dt, Returning ? distHome : float.MaxValue);
            var hits = Physics.SphereCastAll(transform.position, .32f, dir, step, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                var damageable = hit.collider.GetComponentInParent<IDamageable>();
                if (damageable != null)
                {
                    if (!damageable.Alive) continue;
                    if (damageable is Wizard w && (w.Team == Team || w.IsDodging)) continue;
                    var set = Returning ? HitBack : HitOut;
                    if (!set.Add(damageable)) continue; // un impacto por objetivo en cada trayecto
                    CombatRules.Hit(damageable, damage, dir, Team, Element.Wind);
                    Drill.BladeHit(Caster, damageable);
                    if (Returning) BackHits++; else OutHits++;
                    Fx.Sparks(hit.point == Vector3.zero ? transform.position : hit.point, Caster.Look.Light, 10, 4, .08f, .3f, dir);
                    if (damageable is IceWall) { if (Returning) { Vanish(); return; } StartReturn(); break; }
                    continue;
                }
                // Cobertura: a la ida, rebota y vuelve; a la vuelta, se deshace contra ella.
                if (Returning) { Vanish(); return; }
                transform.position += dir * Mathf.Max(0, hit.distance - .05f);
                StartReturn();
                return;
            }
            transform.position += dir * step;
            if (!Returning)
            {
                traveled += step;
                if (traveled >= range) StartReturn();
            }
        }

        void StartReturn()
        {
            if (Returning) return;
            Returning = true;
            hover = Hover;
            Fx.Pulse(transform.position, Fx.Ring, .2f, .7f, WithAlpha(Caster.Look.Light, .8f), WithAlpha(Caster.Look.Light, 0), .25f, true);
        }

        void Vanish()
        {
            Fx.Sparks(transform.position, Caster ? Caster.Look.Light : Color.white, 8, 2.5f, .07f, .3f);
            ArenaWorld.Dispose(gameObject);
        }

        static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }

    /// <summary>Remolino: zona breve que desvía los proyectiles rivales que entran (una vez cada uno).</summary>
    public sealed class Whirlwind : MonoBehaviour
    {
        public static readonly List<Whirlwind> Active = new List<Whirlwind>();
        public static int Casts, Deflected;
        public Wizard Caster { get; private set; }
        public int Team { get; private set; }
        public int Deflections { get; private set; }
        public float Radius { get; private set; }
        public float Remaining { get; private set; }
        public Vector3 Center => new Vector3(transform.position.x, 0, transform.position.z);
        MeshRenderer outer, inner;
        float duration;

        public static Whirlwind Cast(Vector3 point, Wizard caster)
        {
            var v = ElementSettings.Wind;
            point.y = 0;
            var obj = new GameObject("Remolino");
            obj.transform.SetParent(ArenaWorld.Runtime, false);
            obj.transform.position = point;
            var w = obj.AddComponent<Whirlwind>();
            w.Caster = caster;
            w.Team = caster.Team;
            w.Radius = v.RadioRemolino;
            w.Remaining = w.duration = v.DuracionRemolino;
            w.outer = Fx.Flat("Borde del remolino", Fx.DashedRing, point + Vector3.up * .05f, w.Radius, new Color(.85f, 1, .95f, .9f), obj.transform);
            w.inner = Fx.Flat("Ojo del remolino", Fx.DashedRing, point + Vector3.up * .06f, w.Radius * .55f, WithAlpha(caster.Look.Light, .8f), obj.transform);
            Fx.Pulse(point + Vector3.up * .05f, Fx.Ring, .3f, w.Radius, new Color(.85f, 1, .95f, .9f), new Color(.85f, 1, .95f, 0), .3f);
            ArenaAudio.Play(Sfx.Dash, point, .9f, .05f, .55f);
            Active.Add(w);
            Casts++;
            return w;
        }

        void OnDestroy() { Active.Remove(this); }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            Remaining -= dt;
            if (outer) outer.transform.Rotate(0, dt * 260, 0);
            if (inner) inner.transform.Rotate(0, -dt * 420, 0);
            float fade = Mathf.Clamp01(Remaining / .3f);
            if (outer) Fx.SetColor(outer, new Color(.85f, 1, .95f, .9f * fade));
            if (inner && Caster) Fx.SetColor(inner, WithAlpha(Caster.Look.Light, .8f * fade));
            if (Random.value < dt * 30)
            {
                float a = Random.value * Mathf.PI * 2, r = Random.Range(.3f, Radius);
                Vector3 p = transform.position + new Vector3(Mathf.Cos(a) * r, Random.Range(.1f, 1.4f), Mathf.Sin(a) * r);
                Fx.Sparks(p, new Color(.85f, 1, .95f), 1, 2.5f, .06f, .3f, new Vector3(-Mathf.Sin(a), .3f, Mathf.Cos(a)));
            }
            if (Remaining <= 0) { ArenaWorld.Dispose(gameObject); return; }
            float angle = ElementSettings.Wind.DesvioRemolino;
            foreach (var shot in MagicProjectile.Active)
            {
                if (!shot || shot.Spent || shot.Team == Team || shot.DeflectedBy.Contains(this)) continue;
                Vector3 off = shot.transform.position - transform.position;
                off.y = 0;
                if (off.magnitude > Radius) continue;
                // Gira la trayectoria hacia fuera del remolino.
                float sign = Vector3.SignedAngle(shot.Direction, off.sqrMagnitude > .01f ? off : Vector3.Cross(Vector3.up, shot.Direction), Vector3.up) >= 0 ? 1 : -1;
                shot.Deflect(Quaternion.Euler(0, sign * angle, 0) * shot.Direction, this);
                Drill.Deflected(shot, this);
                Deflections++;
                Deflected++;
                Fx.Text(shot.transform.position + Vector3.up * .8f, "¡DESVIADO!", new Color(.85f, 1, .95f), .8f);
                Fx.Sparks(shot.transform.position, new Color(.85f, 1, .95f), 8, 3, .07f, .3f);
                ArenaAudio.Play(Sfx.Dash, shot.transform.position, .7f, .05f, 1.4f);
            }
        }

        static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }

    /// <summary>Corriente de retorno: marca un punto y arrastra hacia él al rival más cercano (las paredes detienen el arrastre).</summary>
    public sealed class UndertowMark : MonoBehaviour
    {
        public static readonly List<UndertowMark> Active = new List<UndertowMark>();
        public static int Casts, Pulls, Damaged;
        public Wizard Victim { get; private set; }
        public Vector3 Point { get; private set; }
        float life;
        MeshRenderer ring;
        LineRenderer line;

        public static UndertowMark Cast(Vector3 point, Wizard caster)
        {
            var v = ElementSettings.Water;
            point.y = 0;
            var obj = new GameObject("Corriente de retorno");
            obj.transform.SetParent(ArenaWorld.Runtime, false);
            obj.transform.position = point;
            var mark = obj.AddComponent<UndertowMark>();
            mark.Point = point;
            mark.ring = Fx.Flat("Punto de retorno", Fx.DashedRing, point + Vector3.up * .05f, v.RadioCorriente, WithAlpha(caster.Look.Light, .9f), obj.transform);
            Fx.Flat("Centro del retorno", Fx.Disc, point + Vector3.up * .055f, .35f, WithAlpha(caster.Look.Light, .8f), obj.transform);
            // El rival más cercano dentro del radio de captura (no aliados, ni quien esquiva).
            Wizard best = null;
            float bestDistance = v.RadioCorriente;
            foreach (var w in ArenaWorld.Wizards)
            {
                if (!w || w.IsDead || w.Team == caster.Team || w.IsDodging) continue;
                Vector3 d = w.transform.position - point;
                d.y = 0;
                if (d.magnitude <= bestDistance) { bestDistance = d.magnitude; best = w; }
            }
            Casts++;
            ArenaAudio.Play(Sfx.PuddleSplash, point, .8f, .05f, .8f);
            // El tirón inicial daña al atrapado, aunque esté en terreno abierto o ya encima del punto.
            if (best && CombatRules.Hit(best, v.DanoCorriente, Vector3.zero, caster.Team, Element.Water)) { Damaged++; mark.Victim = best; }
            // Arena de entrenamiento: sin magos rivales a mano, el tirón golpea al muñeco o centinela más cercano (no se mueven).
            if (!best)
            {
                PracticeTarget dummy = null;
                float near = v.RadioCorriente + AttackShapes.PracticeBody;
                foreach (var t in PracticeTarget.All)
                {
                    if (!t || !t.Alive || t.Team == caster.Team) continue;
                    float d = (new Vector3(t.transform.position.x, 0, t.transform.position.z) - point).magnitude;
                    if (d <= near) { near = d; dummy = t; }
                }
                if (dummy && dummy.TakeDamage(v.DanoCorriente, Vector3.zero, caster.Team)) { Damaged++; best = null; Fx.Text(dummy.transform.position + Vector3.up * 2, "¡TIRÓN!", new Color(.7f, .85f, 1), .8f); }
            }
            if (best && bestDistance > .3f && best.Pull(point, Mathf.Min(v.ArrastreCorriente, bestDistance - .2f)))
            {
                mark.Victim = best;
                Pulls++;
                var lineObj = new GameObject("Arrastre");
                lineObj.transform.SetParent(obj.transform, false);
                mark.line = lineObj.AddComponent<LineRenderer>();
                mark.line.sharedMaterial = Fx.Solid;
                mark.line.positionCount = 2;
                mark.line.widthMultiplier = .12f;
                mark.line.useWorldSpace = true;
                mark.line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mark.line.startColor = WithAlpha(caster.Look.Light, .9f);
                mark.line.endColor = WithAlpha(caster.Look.Light, .2f);
            }
            else if (!best) Fx.Text(point + Vector3.up * 1.1f, "Nadie en la corriente", new Color(.7f, .85f, 1), .75f);
            Active.Add(mark);
            return mark;
        }

        void OnDestroy() { Active.Remove(this); }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            life += dt;
            if (ring)
            {
                ring.transform.Rotate(0, -dt * 220, 0);
                float s = Mathf.Lerp(ElementSettings.Water.RadioCorriente, .4f, Mathf.Clamp01(life / .8f));
                ring.transform.localScale = new Vector3(s, 1, s);
            }
            if (line && Victim) { line.SetPosition(0, Victim.transform.position + Vector3.up * .3f); line.SetPosition(1, Point + Vector3.up * .1f); }
            if (life > .9f) ArenaWorld.Dispose(gameObject);
        }

        static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }

    /// <summary>Baliza de tormenta: marca el suelo, avisa con un anillo que se llena y pitidos cada vez más rápidos, y descarga.</summary>
    public sealed class StormBeacon : MonoBehaviour
    {
        public static readonly List<StormBeacon> Active = new List<StormBeacon>();
        public static int Casts, Strikes, Beeps, Victims;
        public int Team { get; private set; }
        public bool Struck { get; private set; }
        public float Progress => Mathf.Clamp01(timer / warning);
        public float Radius { get; private set; }
        public Vector3 Center => new Vector3(transform.position.x, 0, transform.position.z);
        Wizard caster;
        float timer, warning, nextBeep;
        MeshRenderer ring, fill;
        Transform pole;

        public static StormBeacon Cast(Vector3 point, Wizard caster)
        {
            var v = ElementSettings.Lightning;
            point.y = 0;
            var obj = new GameObject("Baliza de tormenta");
            obj.transform.SetParent(ArenaWorld.Runtime, false);
            obj.transform.position = point;
            var b = obj.AddComponent<StormBeacon>();
            b.record = CastLedger.Current;
            b.caster = caster;
            b.Team = caster.Team;
            b.Radius = v.RadioBaliza;
            b.warning = v.AvisoBaliza;
            b.ring = Fx.Flat("Zona de la baliza", Fx.Ring, point + Vector3.up * .05f, b.Radius, WithAlpha(caster.Look.Light, .95f), obj.transform);
            b.fill = Fx.Flat("Carga de la baliza", Fx.Disc, point + Vector3.up * .045f, .01f, WithAlpha(caster.Look.Light, .35f), obj.transform);
            var material = caster.Look.FlameMaterial ? caster.Look.FlameMaterial : ArenaWorld.Gold;
            b.pole = SpellEffects.Part("Pararrayos", PrimitiveType.Cylinder, new Vector3(0, .45f, 0), new Vector3(.08f, .45f, .08f), ArenaWorld.Stone, obj.transform).transform;
            SpellEffects.Part("Punta", PrimitiveType.Sphere, new Vector3(0, .95f, 0), Vector3.one * .2f, material, obj.transform);
            Active.Add(b);
            Casts++;
            return b;
        }

        void OnDestroy() { Active.Remove(this); }

        CastRecord record;

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0 || Struck) return;
            using var scope = CastLedger.As(record);
            timer += dt;
            float p = Progress;
            if (fill) fill.transform.localScale = new Vector3(Radius * p, 1, Radius * p);
            bool blink = Mathf.Sin(Time.time * Mathf.Lerp(10, 40, p)) > 0;
            if (ring && caster) Fx.SetColor(ring, blink ? WithAlpha(caster.Look.Light, 1) : new Color(1, 1, 1, .7f));
            // Aviso audible: pitidos cada vez más seguidos.
            if (timer >= nextBeep)
            {
                nextBeep = timer + Mathf.Lerp(.32f, .1f, p);
                Beeps++;
                ArenaAudio.Play(Sfx.Countdown, transform.position, .55f, 0, 1.5f + p * .6f);
                if (caster) Fx.Sparks(transform.position + Vector3.up * .95f, caster.Look.Light, 2, 1.5f, .05f, .2f);
            }
            if (timer >= warning) Strike();
        }

        void Strike()
        {
            Struck = true;
            Strikes++;
            var v = ElementSettings.Lightning;
            Vector3 c = transform.position;
            foreach (var w in ArenaWorld.Wizards)
            {
                if (!w || w.IsDead || w.Team == Team) continue;
                Vector3 d = w.transform.position - c;
                d.y = 0;
                if (d.magnitude > Radius + Wizard.BodyRadius * .5f) continue;
                if (CombatRules.Hit(w, v.DanoBaliza, d.sqrMagnitude > .01f ? d.normalized : Vector3.forward, Team, Element.Lightning)) Victims++;
            }
            Vector3 flat = new Vector3(c.x, 0, c.z);
            Victims += AttackShapes.HitPractice(Team, p => (p - flat).magnitude <= Radius + AttackShapes.PracticeBody, v.DanoBaliza, Vector3.down);
            Color light = caster ? caster.Look.Light : new Color(1, .9f, .4f);
            LightningBolt.Show(c + Vector3.up * 8, c + Vector3.up * .1f, light, .3f, .22f);
            Fx.Flash(c + Vector3.up * .5f, WithAlpha(light, .95f), Radius * 1.4f, .2f);
            Fx.Pulse(c + Vector3.up * .05f, Fx.Ring, .3f, Radius * 1.2f, WithAlpha(light, 1), WithAlpha(light, 0), .35f);
            ArenaAudio.Play(Sfx.SealBoom, c, 1, .04f, 1.35f);
            ArenaCamera.Shake(.3f);
            Destroy(gameObject, .15f);
        }

        static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }

    /// <summary>Descarga en cadena: rayo instantáneo; salta del primer rival a un segundo cercano si hay línea de visión entre ellos.</summary>
    public static class ChainLightning
    {
        public static int Casts, FirstHits, Jumps, JumpsBlocked;
        /// <summary>Qué pasó con la última descarga (para la interfaz de pruebas y el informe).</summary>
        public static string LastResult = "";
        public static Wizard LastFirst, LastSecond;

        public static void Fire(Wizard caster, Vector3 origin, Vector3 direction)
        {
            var v = ElementSettings.Lightning;
            Casts++;
            LastFirst = LastSecond = null;
            direction.y = 0;
            direction = direction.sqrMagnitude > .001f ? direction.normalized : caster.AimDirection;
            Vector3 start = origin + direction * .45f;
            Vector3 end = start + direction * v.AlcanceDescarga;
            IDamageable first = null;
            var hits = Physics.SphereCastAll(start, .3f, direction, v.AlcanceDescarga, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                if (caster.Motor && hit.collider == caster.Motor) continue;
                var d = hit.collider.GetComponentInParent<IDamageable>();
                if (d != null)
                {
                    if (!d.Alive) continue;
                    if (d is Wizard w && (w.Team == caster.Team || w.IsDodging)) continue;
                    if (!(d is IceWall) && d.Team == caster.Team) continue; // flores y señuelos propios
                    first = d;
                    end = hit.point == Vector3.zero ? d.transform.position + Vector3.up * ArenaWorld.ShotHeight : hit.point;
                    break;
                }
                end = hit.point == Vector3.zero ? start : hit.point; // cobertura: el rayo se corta
                break;
            }
            Color light = caster.Look.Light;
            LightningBolt.Show(start, end, light, .16f, .2f);
            ArenaAudio.Play(Sfx.Impact, start, .8f, .05f, 1.7f);
            if (first == null) { LastResult = "sin objetivo"; return; }
            CombatRules.Hit(first, v.DanoDescarga, direction, caster.Team, Element.Lightning);
            FirstHits++;
            if (!(first is Wizard firstWizard)) { LastResult = "contra un muro"; return; }
            LastFirst = firstWizard;
            // Salto: el rival más cercano al primero (no el primero, ni aliados del lanzador).
            Wizard second = null;
            float best = v.DistanciaSalto;
            foreach (var w in ArenaWorld.Wizards)
            {
                if (!w || w == firstWizard || w.IsDead || w.Team == caster.Team) continue;
                float dist = (Ground(w.transform.position) - Ground(firstWizard.transform.position)).magnitude;
                if (dist <= best) { best = dist; second = w; }
            }
            if (!second) { LastResult = "sin segundo rival cerca"; return; }
            Vector3 a = firstWizard.transform.position + Vector3.up * ArenaWorld.ShotHeight, b = second.transform.position + Vector3.up * ArenaWorld.ShotHeight;
            if (SpellEffects.Blocked(a, b, out var blocker))
            {
                JumpsBlocked++;
                Vector3 stop = blocker.ClosestPoint(a);
                LightningBolt.Show(a, Vector3.Lerp(a, stop, .9f), light, .08f, .16f);
                Fx.Sparks(stop, light, 8, 3, .06f, .25f);
                LastResult = "salto cortado por " + blocker.name.ToLowerInvariant();
                return;
            }
            if (second.IsDodging) { LastResult = "el segundo esquivó"; return; }
            CombatRules.Hit(second, v.DanoSalto, (b - a).normalized, caster.Team, Element.Lightning);
            LastSecond = second;
            Jumps++;
            LightningBolt.Show(a, b, light, .12f, .22f);
            LastResult = "saltó al segundo rival";
        }

        static Vector3 Ground(Vector3 v) => new Vector3(v.x, 0, v.z);
    }

    /// <summary>Rayo visible (línea quebrada) que se desvanece enseguida.</summary>
    public sealed class LightningBolt : MonoBehaviour
    {
        public static readonly List<LightningBolt> Active = new List<LightningBolt>();
        LineRenderer line;
        float life, duration;
        Vector3 from, to;

        public static void Show(Vector3 from, Vector3 to, Color color, float width, float duration)
        {
            if (!Application.isPlaying) return;
            var obj = new GameObject("Rayo");
            obj.transform.SetParent(ArenaWorld.Runtime, false);
            var bolt = obj.AddComponent<LightningBolt>();
            bolt.from = from;
            bolt.to = to;
            bolt.duration = duration;
            bolt.line = obj.AddComponent<LineRenderer>();
            bolt.line.sharedMaterial = Fx.Solid;
            bolt.line.positionCount = 9;
            bolt.line.widthMultiplier = width;
            bolt.line.useWorldSpace = true;
            bolt.line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            bolt.line.startColor = Color.white;
            bolt.line.endColor = color;
            bolt.Zigzag();
            Active.Add(bolt);
        }

        void Zigzag()
        {
            Vector3 d = to - from;
            Vector3 side = Vector3.Cross(d.normalized, Vector3.up);
            if (side.sqrMagnitude < .01f) side = Vector3.right;
            for (int i = 0; i < line.positionCount; i++)
            {
                float t = i / (float)(line.positionCount - 1);
                float jitter = i == 0 || i == line.positionCount - 1 ? 0 : Random.Range(-.25f, .25f) * Mathf.Min(1, d.magnitude * .2f);
                line.SetPosition(i, from + d * t + side * jitter + Vector3.up * jitter * .5f);
            }
        }

        void OnDestroy() { Active.Remove(this); }

        void Update()
        {
            life += Time.unscaledDeltaTime;
            if (Random.value < .5f) Zigzag();
            float a = 1 - life / duration;
            var c0 = line.startColor; c0.a = a; line.startColor = c0;
            var c1 = line.endColor; c1.a = a; line.endColor = c1;
            if (life >= duration) Destroy(gameObject);
        }
    }

    /// <summary>Hace girar una pieza decorativa (aspas del bastón del mago de viento).</summary>
    public sealed class Spinner : MonoBehaviour
    {
        public float Speed = 360;
        void Update() { transform.Rotate(0, Speed * Time.deltaTime, 0, Space.Self); }
    }
}
