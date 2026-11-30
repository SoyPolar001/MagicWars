using System.Collections.Generic;
using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Los catorce ataques que sustituyen a los hechizos de defensa, apoyo y terreno (etapa «40 hechizos de ataque»).
    /// Todos dañan con un solo lanzamiento a un rival que no se defiende, respetan a los aliados (bando), los detiene la
    /// esquiva y las coberturas cuando tiene sentido, y se borran al terminar la ronda (son <see cref="TimedEffect"/>).
    /// Los golpes repetidos sobre un mismo mago (tornado, flor) van separados más de 0,5 s, la protección tras un golpe.
    /// </summary>
    public static class AttackShapes
    {
        public static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);

        public static float DistanceToSegment(Vector3 q, Vector3 a, Vector3 b)
        {
            q = Flat(q); a = Flat(a); b = Flat(b);
            Vector3 ab = b - a;
            float t = ab.sqrMagnitude > .0001f ? Mathf.Clamp01(Vector3.Dot(q - a, ab) / ab.sqrMagnitude) : 0;
            return (a + ab * t - q).magnitude;
        }

        public static bool SegmentEntry(Vector3 center, Vector3 start, Vector3 end, float radius, out float distance)
        {
            Vector3 delta = Flat(end - start), offset = Flat(start - center);
            float length = delta.magnitude;
            distance = 0;
            if (offset.sqrMagnitude <= radius * radius) return true;
            if (length < .00001f) return false;
            Vector3 direction = delta / length;
            float projection = Vector3.Dot(offset, direction);
            float discriminant = projection * projection - (offset.sqrMagnitude - radius * radius);
            if (discriminant < 0) return false;
            distance = -projection - Mathf.Sqrt(discriminant);
            return distance >= 0 && distance <= length;
        }

        /// <summary>Cobertura (columna, muro, pared de la arena) entre dos puntos a la altura del disparo. Ignora personajes y objetos plantados.</summary>
        public static bool Cover(Vector3 from, Vector3 to, float radius, out RaycastHit cover)
        {
            cover = default;
            Vector3 a = new Vector3(from.x, ArenaWorld.ShotHeight, from.z), b = new Vector3(to.x, ArenaWorld.ShotHeight, to.z);
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < .0001f) return false;
            float best = float.MaxValue;
            bool found = false;
            foreach (var hit in Physics.SphereCastAll(a, radius, d / len, len, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<IDamageable>() != null && !hit.collider.GetComponentInParent<IceWall>()) continue;
                if (hit.distance < best) { best = hit.distance; cover = hit; found = true; }
            }
            return found;
        }

        /// <summary>Daña a un mago rival y anota quién fue (cada objetivo una sola vez por lanzamiento).</summary>
        public static bool Strike(Wizard w, int damage, Vector3 direction, int team, Element element, HashSet<object> already, float push = 0, float slow = 0, float slowTime = 0)
        {
            if (!TimedEffect.Hittable(w, team) || already != null && !already.Add(w)) return false;
            return CombatRules.Hit(w, damage, direction, team, element, slow, slowTime, push);
        }

        /// <summary>Los objetos de hechizo del otro bando (y las vainas de cualquiera) que toca un segmento.</summary>
        public static void StrikeTargets(Vector3 a, Vector3 b, float radius, int damage, Vector3 direction, int team, HashSet<object> already)
        {
            foreach (var t in SpellTarget.Live.ToArray())
            {
                if (!t || !t.Alive || t.Team == team && !(t is SeedPod)) continue;
                if (DistanceToSegment(t.Center, a, b) > radius + .3f) continue;
                if (already != null && !already.Add(t)) continue;
                t.TakeDamage(damage, direction, team);
            }
        }

        /// <summary>
        /// Muñecos y centinelas de la arena de entrenamiento: reciben los ataques de área y de línea igual que un rival (cada uno una vez por
        /// lanzamiento con <paramref name="already"/>, o cada <paramref name="interval"/> s con <paramref name="next"/>).
        /// </summary>
        public static int HitPractice(int team, System.Func<Vector3, bool> inside, int damage, Vector3 direction, HashSet<object> already = null, Dictionary<object, float> next = null, float interval = 0)
        {
            int n = 0;
            foreach (var t in PracticeTarget.All.ToArray())
            {
                if (!t || !t.Alive || t.Team == team) continue;
                if (already != null && already.Contains(t)) continue;
                if (next != null && next.TryGetValue(t, out float when) && Time.time < when) continue;
                if (!inside(Flat(t.transform.position))) continue;
                if (!t.TakeDamage(damage, direction, team)) continue;
                n++;
                already?.Add(t);
                if (next != null) next[t] = Time.time + interval;
            }
            return n;
        }

        /// <summary>Radio extra de un muñeco de práctica (su cuerpo es algo más ancho que un mago).</summary>
        public const float PracticeBody = .35f;

        /// <summary>Contorno rectangular en el suelo, alineado con <paramref name="forward"/> (ancho × largo en metros).</summary>
        public static MeshRenderer Rectangle(Transform parent, string name, Vector3 center, Vector3 forward, float width, float length, Color color)
        {
            var frame = new GameObject(name).transform;
            frame.SetParent(parent, false);
            frame.position = new Vector3(center.x, .04f, center.z);
            frame.rotation = Quaternion.LookRotation(forward.sqrMagnitude > .001f ? forward : Vector3.forward);
            frame.localScale = new Vector3(width, 1, length);
            var ring = Fx.Flat(name + " (borde)", Fx.SquareRing, frame.position, .7071f, color, frame);
            ring.transform.SetParent(frame, false);
            ring.transform.localPosition = Vector3.zero;
            ring.transform.localRotation = Quaternion.Euler(0, 45, 0);
            ring.transform.localScale = new Vector3(.7071f, 1, .7071f);
            return ring;
        }

        public static LineRenderer Line(Transform parent, string name, Color color, float width)
        {
            var o = new GameObject(name);
            o.transform.SetParent(parent, false);
            var l = o.AddComponent<LineRenderer>();
            l.sharedMaterial = Fx.Solid;
            l.positionCount = 2;
            l.widthMultiplier = width;
            l.useWorldSpace = true;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l.startColor = l.endColor = color;
            return l;
        }

        public static Color A(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }

    // ===================================================================== PROYECTIL GENÉRICO

    /// <summary>
    /// Proyectil de los ataques nuevos (cristal, fragmentos, disco y burbuja): avanza en línea, golpea a los rivales que toca
    /// (cada uno una vez), se detiene contra una cobertura o rebota en ella conservando el ángulo, y avisa al terminar.
    /// </summary>
    public sealed class SpellBolt : TimedEffect
    {
        public static readonly List<SpellBolt> Active = new List<SpellBolt>();
        public Vector3 Direction;
        public float Speed, Left, Radius = .3f, Push;
        public int Damage;
        public Element Element;
        /// <summary>Atraviesa a los magos (sigue de largo) en lugar de detenerse en el primero.</summary>
        public bool Pierce;
        /// <summary>Solo detecta el contacto (no daña al tocar): la burbuja estalla en ese punto.</summary>
        public bool ContactOnly;
        public int Bounces, Bounced, Hits;
        public readonly HashSet<object> Already = new HashSet<object>();
        public System.Action<SpellBolt, Vector3, bool> OnStop;
        public System.Action<SpellBolt, Wizard> OnHit;
        public Transform Visual;
        public float SpinSpeed;

        public static SpellBolt Launch(Wizard caster, SpellId spell, Vector3 from, Vector3 direction, float distance, float speed, string name)
        {
            direction.y = 0;
            direction = direction.sqrMagnitude > .001f ? direction.normalized : caster.AimDirection;
            var b = new GameObject(name).AddComponent<SpellBolt>();
            b.Setup(caster, spell, from, distance / Mathf.Max(.1f, speed) + 2);
            b.transform.position = new Vector3(from.x, ArenaWorld.ShotHeight, from.z);
            b.Direction = direction;
            b.Speed = speed;
            b.Left = distance;
            Active.Add(b);
            return b;
        }

        protected override void OnDestroy() { base.OnDestroy(); Active.Remove(this); }

        protected override void Tick(float dt)
        {
            if (!GetComponent<SpellFlight>()) SpellPresentation.Flight(gameObject, Element, Radius);
            if (Visual)
            {
                Visual.position = transform.position;
                if (SpinSpeed != 0) Visual.Rotate(0, SpinSpeed * dt, 0, Space.World);
                else Visual.rotation = Quaternion.LookRotation(Direction);
            }
            float step = Mathf.Min(Speed * dt, Left);
            Vector3 p = transform.position, q = p + Direction * step;
            if (AttackShapes.Cover(p, q, Radius, out var cover))
            {
                Vector3 at = Flat(p) + Direction * Mathf.Max(0, cover.distance - .05f);
                if (TouchWizards(Flat(p), at)) return;
                Left -= Mathf.Max(0, cover.distance - .05f);
                transform.position = new Vector3(at.x, ArenaWorld.ShotHeight, at.z);
                if (Bounces > 0)
                {
                    Vector3 normal = Flat(cover.normal);
                    if (normal.sqrMagnitude < .01f) normal = -Direction;
                    Direction = Flat(Vector3.Reflect(Direction, normal.normalized)).normalized;
                    Bounces--;
                    Bounced++;
                    Fx.Sparks(transform.position, Look.Light, 10, 3, .08f, .3f, normal);
                    ArenaAudio.Play(Sfx.IceHit, transform.position, .6f, .06f, 1.6f);
                    return;
                }
                Stop(at, false);
                return;
            }
            if (TouchWizards(Flat(p), Flat(q))) return;
            transform.position = q;
            Left -= step;
            if (Left <= .001f) Stop(Flat(q), true);
        }

        /// <summary>Golpea a los rivales y objetos de hechizo que toca el tramo. Devuelve verdadero si se ha detenido.</summary>
        struct Contact
        {
            public IDamageable Target;
            public float Distance;
        }
        readonly List<Contact> contacts = new List<Contact>(16);
        void AddContact(IDamageable target, Vector3 center, float body, Vector3 a, Vector3 b)
        {
            if (Already.Contains(target)) return;
            if (AttackShapes.SegmentEntry(center, a, b, Radius + body, out float distance))
                contacts.Add(new Contact { Target = target, Distance = distance });
        }

        bool TouchWizards(Vector3 a, Vector3 b)
        {
            contacts.Clear();
            foreach (var w in ArenaWorld.Wizards)
                if (Hittable(w, Team)) AddContact(w, w.transform.position, Wizard.BodyRadius, a, b);
            foreach (var t in PracticeTarget.All)
                if (t && t.Alive && t.Team != Team) AddContact(t, t.transform.position, AttackShapes.PracticeBody, a, b);
            foreach (var t in SpellTarget.Live)
                if (t && t.Alive && (t.Team != Team || t is SeedPod)) AddContact(t, t.Center, .3f, a, b);
            contacts.Sort((x, y) => x.Distance.CompareTo(y.Distance));
            foreach (var contact in contacts)
            {
                Vector3 at = a + Direction * contact.Distance;
                transform.position = new Vector3(at.x, ArenaWorld.ShotHeight, at.z);
                if (ContactOnly) { Stop(at, false); return true; }
                Already.Add(contact.Target);
                bool hit = contact.Target is Wizard w
                    ? CombatRules.Hit(w, Damage, Direction, Team, Element, 0, 0, Push)
                    : contact.Target.TakeDamage(Damage, Direction, Team);
                if (hit) { Hits++; if (contact.Target is Wizard wizard) OnHit?.Invoke(this, wizard); }
                if (!Pierce) { Stop(at, false); return true; }
            }
            return false;
        }

        void Stop(Vector3 at, bool reachedEnd)
        {
            if (Finished) return;
            SpellPresentation.Impact(new Vector3(at.x, ArenaWorld.ShotHeight, at.z), Element, Direction, false);
            OnStop?.Invoke(this, at, reachedEnd);
            Fx.Sparks(new Vector3(at.x, ArenaWorld.ShotHeight, at.z), Look.Light, 6, 2.5f, .07f, .25f);
            End();
        }

        public override bool Dangerous(Wizard w, out Vector3 away)
        {
            Vector3 d = Flat(w.transform.position) - Flat(transform.position);
            float along = Vector3.Dot(d, Direction);
            Vector3 lateral = d - Direction * along;
            away = lateral.sqrMagnitude > .01f ? lateral.normalized : new Vector3(Direction.z, 0, -Direction.x);
            return w.Team != Team && along > 0 && along < 4 && lateral.magnitude < 1;
        }
    }

    // ===================================================================== HIELO

    /// <summary>Cresta glacial: una hilera de picos sale del suelo, uno tras otro, desde el mago hacia delante (rápida y larga).</summary>
    public sealed class GlacialRidge : TimedEffect
    {
        public static int Casts, Hits;
        Vector3 direction, start;
        int risen;
        float next;
        readonly HashSet<object> hit = new HashSet<object>();
        readonly List<Transform> spikes = new List<Transform>();

        public static GlacialRidge Cast(Wizard caster, Vector3 direction)
        {
            var v = ElementSettings.Ice;
            direction.y = 0;
            direction = direction.sqrMagnitude > .001f ? direction.normalized : caster.AimDirection;
            var r = new GameObject("Cresta glacial").AddComponent<GlacialRidge>();
            r.Setup(caster, SpellId.GlacialRidge, caster.transform.position, v.PicosCresta * v.IntervaloPico + .7f);
            r.direction = direction;
            r.start = Flat(caster.transform.position) + direction * .6f;
            Casts++;
            ArenaAudio.Play(Sfx.IceCast, caster.transform.position, .8f, .04f, .8f);
            return r;
        }

        protected override void Tick(float dt)
        {
            var v = ElementSettings.Ice;
            foreach (var s in spikes) if (s) s.localScale = Vector3.Lerp(s.localScale, new Vector3(.32f, 1.25f, .32f), dt * 20);
            if (risen >= v.PicosCresta || Life < next) return;
            next = Life + v.IntervaloPico;
            Vector3 from = start + direction * (v.LargoPico * risen), to = from + direction * v.LargoPico;
            // Una cobertura alta corta la hilera.
            if (AreaHits.Blocked(from, to)) { risen = v.PicosCresta; Fx.Sparks(from + Vector3.up * .4f, new Color(.8f, .95f, 1), 10, 3, .08f, .3f); return; }
            risen++;
            Vector3 c = (from + to) * .5f;
            var spike = SpellEffects.Part("Pico de hielo", PrimitiveType.Cube, Vector3.zero, new Vector3(.3f, .05f, .3f), SpellMats.Crystal, transform).transform;
            spike.position = c + Vector3.up * .55f;
            spike.rotation = Quaternion.LookRotation(direction) * Quaternion.Euler(0, 45, Random.Range(-12, 12));
            spike.GetComponent<MeshFilter>().sharedMesh = LowPoly.Prism(5, .5f, 0);
            spikes.Add(spike);
            Fx.Sparks(c + Vector3.up * .2f, new Color(.8f, .95f, 1), 6, 4, .07f, .3f, Vector3.up);
            foreach (var w in ArenaWorld.Wizards)
            {
                if (!Hittable(w, Team) || hit.Contains(w)) continue;
                if (AttackShapes.DistanceToSegment(w.transform.position, from, to) > v.AnchoCresta + Wizard.BodyRadius * .5f) continue;
                // Golpe de abajo arriba: un pequeño empujón hacia delante.
                if (AttackShapes.Strike(w, v.DanoCresta, direction, Team, Element.Ice, hit, .5f)) Hits++;
            }
            AttackShapes.StrikeTargets(from, to, v.AnchoCresta, v.DanoCresta, direction, Team, hit);
            Hits += AttackShapes.HitPractice(Team, p => AttackShapes.DistanceToSegment(p, from, to) <= v.AnchoCresta + AttackShapes.PracticeBody, v.DanoCresta, direction, hit);
        }

        public override bool Dangerous(Wizard w, out Vector3 away)
        {
            var v = ElementSettings.Ice;
            Vector3 d = Flat(w.transform.position) - start;
            float along = Vector3.Dot(d, direction);
            Vector3 lateral = d - direction * along;
            away = lateral.sqrMagnitude > .01f ? lateral.normalized : new Vector3(direction.z, 0, -direction.x);
            return w.Team != Team && along > 0 && along < v.PicosCresta * v.LargoPico && lateral.magnitude < 1 && risen < v.PicosCresta;
        }
    }

    /// <summary>Fragmentación: un cristal grueso vuela hasta el punto apuntado y allí se abre en dos fragmentos en diagonal.</summary>
    public static class Fragmentation
    {
        public static int Casts, CrystalHits, ShardHits, Splits;

        public static void Cast(Wizard caster, Vector3 point)
        {
            var v = ElementSettings.Ice;
            Vector3 from = Flat(caster.transform.position);
            Vector3 to = Flat(point) - from;
            float distance = Mathf.Clamp(to.magnitude, v.MinimoFragmentacion, v.AlcanceFragmentacion);
            Vector3 dir = to.sqrMagnitude > .01f ? to.normalized : caster.AimDirection;
            var crystal = SpellBolt.Launch(caster, SpellId.Fragmentation, from + dir * .5f, dir, distance - .5f, v.VelocidadCristal, "Cristal de fragmentación");
            crystal.Damage = v.DanoCristal;
            crystal.Element = Element.Ice;
            crystal.Radius = .3f;
            crystal.Visual = SpellEffects.Part("Cristal", PrimitiveType.Cube, Vector3.zero, new Vector3(.32f, .32f, .6f), SpellMats.Crystal, crystal.transform).transform;
            crystal.OnHit = (b, w) => CrystalHits++;
            crystal.OnStop = (b, at, reached) =>
            {
                if (!reached) return;
                Splits++;
                Fx.Flash(new Vector3(at.x, ArenaWorld.ShotHeight, at.z), new Color(.85f, .97f, 1, .9f), .8f, .1f);
                ArenaAudio.Play(Sfx.IceHit, at, .8f, .05f, 1.2f);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 d = Quaternion.Euler(0, s * v.AnguloFragmentos, 0) * b.Direction;
                    var shard = SpellBolt.Launch(caster, SpellId.Fragmentation, at, d, v.LargoFragmentos, v.VelocidadCristal * 1.1f, "Fragmento de hielo");
                    shard.Damage = v.DanoFragmento;
                    shard.Element = Element.Ice;
                    shard.Radius = .22f;
                    shard.Visual = SpellEffects.Part("Fragmento", PrimitiveType.Cube, Vector3.zero, new Vector3(.16f, .16f, .45f), SpellMats.Crystal, shard.transform).transform;
                    shard.OnHit = (bb, w) => ShardHits++;
                }
            };
            Casts++;
            ArenaAudio.Play(Sfx.IceCast, from, .8f, .05f, .9f);
        }
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
    }

    /// <summary>Disco de hielo: corta en línea, atraviesa a los rivales y rebota en paredes y coberturas conservando el ángulo.</summary>
    public static class IceDisc
    {
        public static int Casts, Hits, BankHits;

        public static void Cast(Wizard caster, Vector3 direction)
        {
            var v = ElementSettings.Ice;
            Vector3 from = Flat(caster.transform.position) + Flat(direction).normalized * .5f;
            var disc = SpellBolt.Launch(caster, SpellId.IceDisc, from, direction, v.AlcanceDisco, v.VelocidadDisco, "Disco de hielo");
            disc.Damage = v.DanoDisco;
            disc.Element = Element.Ice;
            disc.Radius = .35f;
            disc.Pierce = true;
            disc.Bounces = v.RebotesDisco;
            disc.SpinSpeed = 900;
            disc.Visual = SpellEffects.Part("Disco", PrimitiveType.Cylinder, Vector3.zero, new Vector3(.75f, .04f, .75f), SpellMats.Crystal, disc.transform).transform;
            disc.OnHit = (b, w) => { Hits++; if (b.Bounced > 0) BankHits++; Drill.Report(SpellId.IceDisc, caster, 1, b.Bounced > 0); };
            disc.OnStop = (b, at, reached) => { if (b.Hits == 0) Drill.Report(SpellId.IceDisc, caster, 0, b.Bounced > 0); };
            Casts++;
            ArenaAudio.Play(Sfx.Dash, from, .8f, .05f, 1.5f);
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
    }

    /// <summary>Colmillos de hielo: franja anunciada; al acabar el aviso, dos hileras de dientes se cierran desde los lados.</summary>
    public sealed class IceFangs : TimedEffect
    {
        public static int Casts, Hits;
        Vector3 along, across;
        readonly List<Transform> left = new List<Transform>(), right = new List<Transform>();
        MeshRenderer outline;
        bool closed;

        public static IceFangs Cast(Wizard caster, Vector3 point)
        {
            var v = ElementSettings.Ice;
            var f = new GameObject("Colmillos de hielo").AddComponent<IceFangs>();
            f.Setup(caster, SpellId.IceFangs, WaterPuddle.ClampToArena(point), v.AvisoColmillos + .4f);
            Vector3 toward = Flat(point) - Flat(caster.transform.position);
            if (toward.sqrMagnitude < .01f) toward = caster.AimDirection;
            f.across = toward.normalized;                                        // los dientes se cierran en la dirección del lanzamiento
            f.along = new Vector3(f.across.z, 0, -f.across.x);                   // la franja queda atravesada delante del mago
            f.outline = AttackShapes.Rectangle(f.transform, "Franja de los colmillos", f.Center, f.along, v.AnchoColmillos, v.LargoColmillos, A(caster.Look.Light, .8f));
            int teeth = Mathf.Max(2, Mathf.RoundToInt(v.LargoColmillos / .55f));
            for (int i = 0; i < teeth; i++)
            {
                float t = (i + .5f) / teeth - .5f;
                for (int s = -1; s <= 1; s += 2)
                {
                    var tooth = SpellEffects.Part("Diente", PrimitiveType.Cube, Vector3.zero, new Vector3(.2f, .7f, .2f), SpellMats.Crystal, f.transform).transform;
                    tooth.position = f.Center + f.along * (t * v.LargoColmillos) + f.across * (s * v.AnchoColmillos * .5f) + Vector3.up * .1f;
                    tooth.rotation = Quaternion.LookRotation(f.across * -s) * Quaternion.Euler(-35, 0, 0);
                    (s < 0 ? f.left : f.right).Add(tooth);
                }
            }
            Casts++;
            ArenaAudio.Play(Sfx.IceCast, point, .7f, .05f, .7f);
            return f;
        }

        protected override void Tick(float dt)
        {
            var v = ElementSettings.Ice;
            float p = Mathf.Clamp01(Life / v.AvisoColmillos);
            if (outline) Fx.SetColor(outline, A(Look.Light, (.4f + .5f * p) * (p > .6f && Mathf.Sin(Life * 60) > 0 ? 1 : .7f)));
            // Los dientes asoman durante el aviso y se cierran de golpe al acabar.
            float close = closed ? Mathf.Clamp01((Life - v.AvisoColmillos) / .12f) : 0;
            for (int s = 0; s < 2; s++)
            {
                var list = s == 0 ? left : right;
                float side = s == 0 ? -1 : 1;
                foreach (var tooth in list)
                {
                    if (!tooth) continue;
                    Vector3 local = tooth.position - Center;
                    float a = Vector3.Dot(local, along);
                    float x = Mathf.Lerp(side * v.AnchoColmillos * .5f, side * .12f, close);
                    tooth.position = Center + along * a + across * x + Vector3.up * Mathf.Lerp(.05f, .35f, p);
                }
            }
            if (!closed && Life >= v.AvisoColmillos) Close();
        }

        void Close()
        {
            closed = true;
            var v = ElementSettings.Ice;
            int hits = 0;
            foreach (var w in ArenaWorld.Wizards)
            {
                if (!Hittable(w, Team) || !Inside(w.transform.position, Wizard.BodyRadius * .5f)) continue;
                if (CombatRules.Hit(w, v.DanoColmillos, Vector3.zero, Team, Element.Ice)) { Hits++; hits++; }
            }
            foreach (var t in SpellTarget.Live.ToArray())
                if (t && t.Alive && (t.Team != Team || t is SeedPod) && Inside(t.Center, .2f)) t.TakeDamage(v.DanoColmillos, Vector3.zero, Team);
            Hits += AttackShapes.HitPractice(Team, p => Inside(p, AttackShapes.PracticeBody), v.DanoColmillos, Vector3.zero);
            Fx.Sparks(Center + Vector3.up * .3f, new Color(.85f, .97f, 1), 24, 5, .1f, .35f, Vector3.up);
            ArenaAudio.Play(Sfx.IceHit, Center, 1, .04f, .8f);
            ArenaCamera.Shake(hits > 0 ? .2f : .1f);
        }

        bool Inside(Vector3 p, float margin)
        {
            var v = ElementSettings.Ice;
            Vector3 d = Flat(p) - Center;
            return Mathf.Abs(Vector3.Dot(d, along)) <= v.LargoColmillos * .5f + margin && Mathf.Abs(Vector3.Dot(d, across)) <= v.AnchoColmillos * .5f + margin;
        }

        public override bool Dangerous(Wizard w, out Vector3 away)
        {
            Vector3 d = Flat(w.transform.position) - Center;
            away = Vector3.Dot(d, across) >= 0 ? across : -across;
            return w.Team != Team && !closed && Inside(w.transform.position, .6f);
        }
    }

    // ===================================================================== AGUA

    /// <summary>Géiser: marca amplia en el suelo a distancia; tras un aviso breve, una columna de agua golpea y empuja hacia fuera.</summary>
    public sealed class Geyser : TimedEffect
    {
        public static int Casts, Hits;
        MeshRenderer ring, fill;
        Transform column;
        bool erupted;

        public static Geyser Cast(Wizard caster, Vector3 point)
        {
            var v = ElementSettings.Water;
            var g = new GameObject("Géiser").AddComponent<Geyser>();
            g.Setup(caster, SpellId.Geyser, WaterPuddle.ClampToArena(point), v.AvisoGeiser + .5f);
            g.ring = Fx.Flat("Borde del géiser", Fx.Ring, g.Center + Vector3.up * .05f, v.RadioGeiser, A(caster.Look.Light, .85f), g.transform);
            g.fill = Fx.Flat("Agua que sube", Fx.Disc, g.Center + Vector3.up * .045f, .01f, new Color(.4f, .7f, 1, .5f), g.transform);
            Casts++;
            ArenaAudio.Play(Sfx.PuddleSplash, point, .7f, .05f, .7f);
            return g;
        }

        protected override void Tick(float dt)
        {
            var v = ElementSettings.Water;
            float p = Mathf.Clamp01(Life / v.AvisoGeiser);
            if (fill) fill.transform.localScale = new Vector3(v.RadioGeiser * p, 1, v.RadioGeiser * p);
            if (!erupted && Random.value < dt * 25) Fx.Sparks(Center + Random.insideUnitSphere * v.RadioGeiser * .6f, new Color(.6f, .85f, 1), 1, 1.5f, .06f, .3f, Vector3.up);
            if (!erupted && Life >= v.AvisoGeiser) Erupt();
            if (column) column.localScale = new Vector3(v.RadioGeiser * 1.3f, Mathf.Lerp(column.localScale.y, 1.6f, dt * 12), v.RadioGeiser * 1.3f) * (1 - Mathf.Clamp01((Life - v.AvisoGeiser - .3f) / .2f) * .9f);
        }

        void Erupt()
        {
            erupted = true;
            var v = ElementSettings.Water;
            if (ring) ring.enabled = false;
            if (fill) fill.enabled = false;
            column = SpellEffects.Part("Columna de agua", PrimitiveType.Cylinder, Vector3.zero, new Vector3(v.RadioGeiser * 1.3f, .1f, v.RadioGeiser * 1.3f), ArenaWorld.WaterOrb ? ArenaWorld.WaterOrb : ArenaWorld.Teal, transform).transform;
            column.position = Center + Vector3.up * 1.2f;
            gameObject.AddComponent<SpellVortex>().Setup(v.RadioGeiser, 2.8f, Element.Water);
            SpellPresentation.Impact(Center + Vector3.up * .3f, Element.Water, Vector3.up, true);
            Hits += AreaHits.Strike(Center, v.RadioGeiser, v.DanoGeiser, Team, Element.Water, v.EmpujeGeiser, false);
            Fx.Sparks(Center + Vector3.up * .5f, new Color(.6f, .85f, 1), 34, 7, .12f, .5f, Vector3.up);
            ArenaAudio.Play(Sfx.WaterHit, Center, 1, .04f, .7f);
            ArenaCamera.Shake(.15f);
        }

        public override bool Dangerous(Wizard w, out Vector3 away) { away = Vector3.zero; return !erupted && AwayFrom(w, Center, ElementSettings.Water.RadioGeiser, out away); }
    }

    /// <summary>Burbuja de presión: esfera lenta que estalla al tocar a un rival o al llegar al punto apuntado.</summary>
    public static class PressureBubble
    {
        public static int Casts, Bursts, Hits;

        public static void Cast(Wizard caster, Vector3 point)
        {
            var v = ElementSettings.Water;
            Vector3 from = Flat(caster.transform.position);
            Vector3 to = Flat(point) - from;
            float distance = Mathf.Clamp(to.magnitude, 1.2f, v.AlcanceBurbujaPresion);
            Vector3 dir = to.sqrMagnitude > .01f ? to.normalized : caster.AimDirection;
            var b = SpellBolt.Launch(caster, SpellId.PressureBubble, from + dir * .5f, dir, distance - .5f, v.VelocidadBurbujaPresion, "Burbuja de presión");
            b.ContactOnly = true;
            b.Radius = .45f;
            b.SpinSpeed = 120;
            b.Visual = SpellEffects.Part("Esfera", PrimitiveType.Sphere, Vector3.zero, Vector3.one * .7f, ArenaWorld.WaterOrb ? ArenaWorld.WaterOrb : ArenaWorld.Teal, b.transform).transform;
            b.OnStop = (bolt, at, reached) =>
            {
                Bursts++;
                int hits = AreaHits.Strike(at, v.RadioBurbujaPresion, v.DanoBurbujaPresion, caster ? caster.Team : bolt.Team, Element.Water, v.EmpujeBurbujaPresion);
                Hits += hits;
                Fx.Pulse(at + Vector3.up * .1f, Fx.Ring, .3f, v.RadioBurbujaPresion, new Color(.6f, .85f, 1, .95f), new Color(.6f, .85f, 1, 0), .3f);
                Fx.Sparks(at + Vector3.up * .8f, new Color(.7f, .9f, 1), 26, 6, .1f, .4f);
                ArenaAudio.Play(Sfx.WaterHit, at, 1, .04f, 1.1f);
                Drill.Report(SpellId.PressureBubble, caster, hits, reached);
            };
            Casts++;
            ArenaAudio.Play(Sfx.PuddleSplash, from, .7f, .05f, 1.3f);
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
    }

    // ===================================================================== VIENTO

    /// <summary>Tajo de vendaval: corte en media luna que barre el espacio delante del mago (golpe cercano, alcanza a varios).</summary>
    public sealed class GaleSlash : TimedEffect
    {
        public static int Casts, Hits;
        Vector3 facing;
        Transform blade;
        bool struck;

        public static GaleSlash Cast(Wizard caster, Vector3 direction)
        {
            direction.y = 0;
            var g = new GameObject("Tajo de vendaval").AddComponent<GaleSlash>();
            g.Setup(caster, SpellId.GaleSlash, caster.transform.position, .35f);
            g.facing = direction.sqrMagnitude > .001f ? direction.normalized : caster.AimDirection;
            // The visible crescent is drawn across the actual sector in Strike().
            Casts++;
            ArenaAudio.Play(Sfx.Dash, caster.transform.position, .9f, .05f, 1.2f);
            g.Strike();
            return g;
        }

        protected override void Tick(float dt)
        {
            if (!blade || !Caster) return;
            var v = ElementSettings.Wind;
            float t = Mathf.Clamp01(Life / .2f);
            float angle = Mathf.Lerp(-v.AnguloVendaval * .5f, v.AnguloVendaval * .5f, t);
            Vector3 dir = Quaternion.Euler(0, angle, 0) * facing;
            blade.position = Caster.transform.position + dir * v.RadioVendaval * .55f + Vector3.up * ArenaWorld.ShotHeight;
            blade.rotation = Quaternion.LookRotation(new Vector3(dir.z, 0, -dir.x));
            if (Random.value < .8f) Fx.Sparks(Caster.transform.position + dir * v.RadioVendaval + Vector3.up * ArenaWorld.ShotHeight, Look.Light, 1, 2, .06f, .2f, dir);
        }

        void Strike()
        {
            if (struck) return;
            struck = true;
            var v = ElementSettings.Wind;
            Vector3 c = Flat(Caster.transform.position);
            SpellPresentation.Slash(c, facing, v.RadioVendaval, v.AnguloVendaval);
            int hits = 0;
            var already = new HashSet<object>();
            foreach (var w in ArenaWorld.Wizards)
            {
                if (!Hittable(w, Team)) continue;
                Vector3 d = Flat(w.transform.position) - c;
                if (d.magnitude > v.RadioVendaval + Wizard.BodyRadius * .5f) continue;
                if (d.sqrMagnitude > .01f && Vector3.Angle(facing, d) > v.AnguloVendaval * .5f) continue;
                if (AreaHits.Blocked(c, w.transform.position)) continue;
                if (AttackShapes.Strike(w, v.DanoVendaval, d.sqrMagnitude > .01f ? d.normalized : facing, Team, Element.Wind, already, v.EmpujeVendaval)) { Hits++; hits++; }
            }
            foreach (var t in SpellTarget.Live.ToArray())
            {
                if (!t || !t.Alive || t.Team == Team && !(t is SeedPod)) continue;
                Vector3 d = t.Center - c;
                if (d.magnitude > v.RadioVendaval + .3f || d.sqrMagnitude > .01f && Vector3.Angle(facing, d) > v.AnguloVendaval * .5f) continue;
                t.TakeDamage(v.DanoVendaval, d, Team);
            }
            int practice = AttackShapes.HitPractice(Team, p => (p - c).magnitude <= v.RadioVendaval + AttackShapes.PracticeBody && ((p - c).sqrMagnitude < .01f || Vector3.Angle(facing, p - c) <= v.AnguloVendaval * .5f) && !AreaHits.Blocked(c, p), v.DanoVendaval, facing);
            Hits += practice;
            Drill.Report(SpellId.GaleSlash, Caster, hits, false);
        }
    }

    /// <summary>Tornado errante: torbellino que avanza despacio en la dirección elegida y daña a los rivales que alcanza.</summary>
    public sealed class WanderingTornado : TimedEffect
    {
        public static int Casts, Hits;
        Vector3 direction;
        readonly Dictionary<Wizard, float> next = new Dictionary<Wizard, float>();
        readonly Dictionary<object, float> practiceNext = new Dictionary<object, float>();
        Transform funnel;

        public static WanderingTornado Cast(Wizard caster, Vector3 direction)
        {
            var v = ElementSettings.Wind;
            direction.y = 0;
            direction = direction.sqrMagnitude > .001f ? direction.normalized : caster.AimDirection;
            var t = new GameObject("Tornado errante").AddComponent<WanderingTornado>();
            t.Setup(caster, SpellId.WanderingTornado, Flat(caster.transform.position) + direction * 1.1f, v.DuracionTornado);
            t.direction = direction;
            t.funnel = new GameObject("Embudo").transform;
            t.funnel.SetParent(t.transform, false);
            t.funnel.gameObject.AddComponent<SpellVortex>().Setup(v.RadioTornado, 1.9f, Element.Wind);
            Fx.Flat("Huella de impacto del tornado", Fx.Ring, t.Center + Vector3.up * .045f,
                v.RadioTornado, new Color(.65f, 1, .83f, .65f), t.transform);
            Casts++;
            ArenaAudio.Play(Sfx.Dash, caster.transform.position, .9f, .05f, .5f);
            return t;
        }

        protected override void Tick(float dt)
        {
            var v = ElementSettings.Wind;
            Vector3 p = Flat(transform.position), q = p + direction * v.VelocidadTornado * dt;
            if (AreaHits.Blocked(p, q + direction * v.RadioTornado * .5f) || Mathf.Abs(q.x) > IceWall.ArenaHalfX || Mathf.Abs(q.z) > IceWall.ArenaHalfZ)
            {
                Fx.Sparks(transform.position + Vector3.up * .8f, new Color(.85f, 1, .95f), 14, 4, .07f, .3f);
                End();
                return;
            }
            transform.position = q;
            if (Random.value < dt * 30) Fx.Sparks(transform.position + Vector3.up * Random.Range(.1f, 1.6f), new Color(.85f, 1, .95f), 1, 2.5f, .06f, .3f, new Vector3(-direction.z, .2f, direction.x));
            foreach (var w in ArenaWorld.Wizards)
            {
                if (!Hittable(w, Team) || !InsideCircle(w, Center, v.RadioTornado)) continue;
                if (next.TryGetValue(w, out float t) && Time.time < t) continue;
                if (CombatRules.Hit(w, v.DanoTornado, direction, Team, Element.Wind, 0, 0, .4f)) { Hits++; next[w] = Time.time + v.IntervaloTornado; }
            }
            foreach (var target in SpellTarget.Live.ToArray())
                if (target && target.Alive && (target.Team != Team || target is SeedPod) && (target.Center - Center).magnitude < v.RadioTornado + .3f) target.TakeDamage(v.DanoTornado, direction, Team);
            Vector3 c = Center;
            Hits += AttackShapes.HitPractice(Team, p => (p - c).magnitude <= v.RadioTornado + AttackShapes.PracticeBody, v.DanoTornado, direction, null, practiceNext, v.IntervaloTornado);
        }

        public override bool Dangerous(Wizard w, out Vector3 away)
        {
            Vector3 d = Flat(w.transform.position) - Center;
            float along = Vector3.Dot(d, direction);
            Vector3 lateral = d - direction * along;
            away = lateral.sqrMagnitude > .01f ? lateral.normalized : new Vector3(direction.z, 0, -direction.x);
            return w.Team != Team && along > -1 && along < 3.5f && lateral.magnitude < ElementSettings.Wind.RadioTornado + .8f;
        }
    }

    // ===================================================================== TIERRA

    /// <summary>Estaca de basalto: una punta pequeña asoma en el punto (aviso corto) y golpea fuerte a quien siga encima.</summary>
    public sealed class BasaltStake : TimedEffect
    {
        public static int Casts, Hits;
        Transform tip;
        MeshRenderer mark;
        bool struck;

        public static BasaltStake Cast(Wizard caster, Vector3 point)
        {
            var v = ElementSettings.Earth;
            var s = new GameObject("Estaca de basalto").AddComponent<BasaltStake>();
            s.Setup(caster, SpellId.BasaltStake, WaterPuddle.ClampToArena(point), v.AvisoEstaca + .6f);
            s.mark = Fx.Flat("Punta de la estaca", Fx.Hexagon, s.Center + Vector3.up * .045f, v.RadioEstaca, new Color(.85f, .6f, .35f, .55f), s.transform);
            s.tip = SpellEffects.Part("Punta de basalto", PrimitiveType.Cube, Vector3.zero, new Vector3(.18f, .4f, .18f), ArenaWorld.DarkStone, s.transform).transform;
            s.tip.GetComponent<MeshFilter>().sharedMesh = LowPoly.Prism(5, .5f, .04f);
            s.tip.position = s.Center + Vector3.up * .05f;
            s.tip.rotation = Quaternion.Euler(0, 45, 0);
            Casts++;
            ArenaAudio.Play(Sfx.Bump, point, .7f, .05f, .7f);
            return s;
        }

        protected override void Tick(float dt)
        {
            var v = ElementSettings.Earth;
            float p = Mathf.Clamp01(Life / v.AvisoEstaca);
            if (!struck)
            {
                if (tip) tip.position = Center + Vector3.up * Mathf.Lerp(-.1f, .15f, p);
                if (mark) Fx.SetColor(mark, new Color(.85f, .6f, .35f, (.35f + .5f * p) * (Mathf.Sin(Life * 50) > 0 ? 1 : .6f)));
                if (Life >= v.AvisoEstaca) Strike();
            }
            else if (tip) tip.localScale = Vector3.Lerp(tip.localScale, new Vector3(.45f, 2.2f, .45f), dt * 25);
        }

        void Strike()
        {
            struck = true;
            var v = ElementSettings.Earth;
            if (mark) mark.enabled = false;
            if (tip) tip.position = Center + Vector3.up * .9f;
            Hits += AreaHits.Strike(Center, v.RadioEstaca, v.DanoEstaca, Team, Element.Earth, 0, false);
            Fx.Sparks(Center + Vector3.up * .4f, new Color(.6f, .5f, .4f), 18, 5, .1f, .35f, Vector3.up);
            ArenaAudio.Play(Sfx.WallRise, Center, .9f, .04f, .9f);
            ArenaCamera.Shake(.12f);
        }

        public override bool Dangerous(Wizard w, out Vector3 away) { away = Vector3.zero; return !struck && AwayFrom(w, Center, ElementSettings.Earth.RadioEstaca, out away); }
    }

    /// <summary>Martillo de cantera: golpe pesado delante del mago; el extremo (lo más lejano) hace el mayor daño.</summary>
    public sealed class QuarryHammer : TimedEffect
    {
        public static int Casts, TipHits, ShaftHits;
        Vector3 facing, origin;
        Transform head, shaft;
        MeshRenderer tipZone, shaftZone;
        bool struck;
        /// <summary>¿Ya cayó el golpe? (Mientras no, el golpe acompaña al mago.)</summary>
        public bool Struck => struck;
        /// <summary>Dirección del golpe y punto desde el que se mide (pruebas).</summary>
        public Vector3 Facing => facing;
        public Vector3 Origin => origin;

        public static QuarryHammer Cast(Wizard caster, Vector3 direction)
        {
            var v = ElementSettings.Earth;
            direction.y = 0;
            var h = new GameObject("Martillo de cantera").AddComponent<QuarryHammer>();
            h.Setup(caster, SpellId.QuarryHammer, caster.transform.position, v.PreparacionMartillo + .45f);
            h.facing = direction.sqrMagnitude > .001f ? direction.normalized : caster.AimDirection;
            h.origin = Flat(caster.transform.position);
            // Aviso en el suelo: el mango (claro) y el extremo (más intenso) se distinguen por la forma y el tono.
            float shaftLen = v.InicioPunta, tipLen = v.AlcanceMartillo - v.InicioPunta;
            h.shaftZone = AttackShapes.Rectangle(h.transform, "Zona del mango", h.origin + h.facing * (shaftLen * .5f + .2f), h.facing, v.AnchoMartillo, shaftLen - .4f, new Color(.85f, .7f, .5f, .55f));
            h.tipZone = Fx.Flat("Zona del extremo", Fx.Hexagon, h.origin + h.facing * (v.InicioPunta + tipLen * .5f) + Vector3.up * .045f, Mathf.Max(tipLen, v.AnchoMartillo) * .6f, new Color(1, .6f, .3f, .6f), h.transform);
            var material = ArenaWorld.DarkStone;
            h.shaft = SpellEffects.Part("Mango", PrimitiveType.Cube, Vector3.zero, new Vector3(.12f, .12f, v.AlcanceMartillo), SpellMats.Rock, h.transform).transform;
            h.head = SpellEffects.Part("Cabeza del martillo", PrimitiveType.Cube, Vector3.zero, new Vector3(.75f, .55f, .55f), material, h.transform).transform;
            SpellSculptures.Hammer(h.head);
            Casts++;
            ArenaAudio.Play(Sfx.WallRise, caster.transform.position, .6f, .04f, .7f);
            return h;
        }

        protected override void Tick(float dt)
        {
            var v = ElementSettings.Earth;
            // Mientras se prepara, el golpe (y su aviso en el suelo) acompaña al mago.
            if (Caster && !struck) { origin = Flat(Caster.transform.position); transform.position = origin; }
            // El martillo se alza durante la preparación y cae delante.
            float lift = struck ? 0 : Mathf.Sin(Mathf.Clamp01(Life / Mathf.Max(.01f, v.PreparacionMartillo)) * Mathf.PI * .5f);
            Vector3 tipPos = origin + facing * (v.AlcanceMartillo - .3f);
            float height = Mathf.Lerp(.3f, 2.4f, lift);
            if (head) head.position = tipPos + Vector3.up * height;
            if (shaft) { shaft.position = (origin + Vector3.up * 1.2f + head.position) * .5f; shaft.rotation = Quaternion.LookRotation(head.position - (origin + Vector3.up * 1.2f)); }
            if (!struck && Life >= v.PreparacionMartillo) Strike();
        }

        void Strike()
        {
            struck = true;
            var v = ElementSettings.Earth;
            if (shaftZone) shaftZone.enabled = false;
            if (tipZone) tipZone.enabled = false;
            int hits = 0;
            bool tip = false;
            foreach (var w in ArenaWorld.Wizards)
            {
                if (!Hittable(w, Team)) continue;
                Vector3 d = Flat(w.transform.position) - origin;
                float along = Vector3.Dot(d, facing), lateral = (d - facing * along).magnitude;
                if (along < .2f || along > v.AlcanceMartillo + Wizard.BodyRadius * .5f || lateral > v.AnchoMartillo * .5f + Wizard.BodyRadius * .5f) continue;
                bool atTip = along >= v.InicioPunta;
                if (CombatRules.Hit(w, atTip ? v.DanoMartilloPunta : v.DanoMartillo, facing, Team, Element.Earth, 0, 0, atTip ? v.EmpujeMartillo : 0))
                {
                    hits++;
                    if (atTip) { TipHits++; tip = true; Fx.Text(w.transform.position + Vector3.up * 2.6f, "¡EXTREMO!", new Color(1, .75f, .4f), 1); }
                    else ShaftHits++;
                }
            }
            foreach (var t in SpellTarget.Live.ToArray())
            {
                if (!t || !t.Alive || t.Team == Team && !(t is SeedPod)) continue;
                Vector3 d = t.Center - origin;
                float along = Vector3.Dot(d, facing);
                if (along < .2f || along > v.AlcanceMartillo + .3f || (d - facing * along).magnitude > v.AnchoMartillo * .5f + .3f) continue;
                t.TakeDamage(along >= v.InicioPunta ? v.DanoMartilloPunta : v.DanoMartillo, facing, Team);
            }
            foreach (var t in PracticeTarget.All.ToArray())
            {
                if (!t || !t.Alive || t.Team == Team) continue;
                Vector3 d = Flat(t.transform.position) - origin;
                float along = Vector3.Dot(d, facing);
                if (along < .2f || along > v.AlcanceMartillo + AttackShapes.PracticeBody || (d - facing * along).magnitude > v.AnchoMartillo * .5f + AttackShapes.PracticeBody) continue;
                bool atTip = along >= v.InicioPunta;
                if (t.TakeDamage(atTip ? v.DanoMartilloPunta : v.DanoMartillo, facing, Team)) { hits++; if (atTip) { TipHits++; tip = true; } else ShaftHits++; }
            }
            Vector3 impact = origin + facing * (v.AlcanceMartillo - .3f);
            Fx.Sparks(impact + Vector3.up * .3f, new Color(.6f, .5f, .4f), 22, 5, .12f, .4f, Vector3.up);
            Fx.Pulse(impact + Vector3.up * .05f, Fx.Ring, .3f, 1.2f, new Color(1, .7f, .4f, .9f), new Color(1, .7f, .4f, 0), .3f);
            ArenaAudio.Play(Sfx.SealBoom, impact, .8f, .04f, .6f);
            ArenaCamera.Shake(.25f);
            Drill.Report(SpellId.QuarryHammer, Caster, hits, tip);
        }
    }

    // ===================================================================== NATURALEZA

    /// <summary>Latigazo de zarza: una enredadera se extiende en línea; golpea a quien toca y, con la punta, lo sujeta un instante.</summary>
    public sealed class BriarLash : TimedEffect
    {
        public static int Casts, Hits, TipHolds;
        Vector3 direction, start;
        float reach, stoppedAt = -1;
        LineRenderer vine;
        readonly HashSet<object> hit = new HashSet<object>();

        public static BriarLash Cast(Wizard caster, Vector3 direction)
        {
            var v = ElementSettings.Nature;
            direction.y = 0;
            var b = new GameObject("Latigazo de zarza").AddComponent<BriarLash>();
            b.Setup(caster, SpellId.BriarLash, caster.transform.position, v.TiempoLatigo + .35f);
            b.direction = direction.sqrMagnitude > .001f ? direction.normalized : caster.AimDirection;
            b.start = Flat(caster.transform.position) + b.direction * .4f;
            b.vine = AttackShapes.Line(b.transform, "Enredadera", new Color(.35f, .7f, .25f, 1), .14f);
            Casts++;
            ArenaAudio.Play(Sfx.Dash, caster.transform.position, .7f, .05f, .8f);
            return b;
        }

        protected override void Tick(float dt)
        {
            var v = ElementSettings.Nature;
            float before = reach;
            if (stoppedAt < 0) reach = Mathf.Min(v.LargoLatigo, v.LargoLatigo * Life / Mathf.Max(.01f, v.TiempoLatigo));
            Vector3 a = start + direction * before, b = start + direction * reach;
            if (stoppedAt < 0 && reach > before && AreaHits.Blocked(a, b)) { stoppedAt = before; reach = before; b = a; Fx.Sparks(b + Vector3.up * .6f, new Color(.4f, .7f, .3f), 6, 2, .06f, .25f); }
            if (vine) { vine.SetPosition(0, start + Vector3.up * .7f); vine.SetPosition(1, start + direction * reach + Vector3.up * .7f); }
            if (reach <= before) return;
            foreach (var w in ArenaWorld.Wizards)
            {
                if (!Hittable(w, Team) || hit.Contains(w)) continue;
                if (AttackShapes.DistanceToSegment(w.transform.position, a, b) > .45f + Wizard.BodyRadius * .5f) continue;
                float along = Vector3.Dot(Flat(w.transform.position) - start, direction);
                bool tipHit = along >= v.LargoLatigo - 1.1f;
                if (!AttackShapes.Strike(w, v.DanoLatigo, direction, Team, Element.Nature, hit)) continue;
                Hits++;
                if (tipHit && w.Root(v.DuracionSujecion)) { TipHolds++; Fx.Text(w.transform.position + Vector3.up * 2.7f, "¡PUNTA!", new Color(.6f, 1, .45f), .95f); }
            }
            AttackShapes.StrikeTargets(a, b, .45f, v.DanoLatigo, direction, Team, hit);
            Hits += AttackShapes.HitPractice(Team, p => AttackShapes.DistanceToSegment(p, a, b) <= .45f + AttackShapes.PracticeBody, v.DanoLatigo, direction, hit);
        }

        public override bool Dangerous(Wizard w, out Vector3 away)
        {
            Vector3 d = Flat(w.transform.position) - start;
            float along = Vector3.Dot(d, direction);
            Vector3 lateral = d - direction * along;
            away = lateral.sqrMagnitude > .01f ? lateral.normalized : new Vector3(direction.z, 0, -direction.x);
            return w.Team != Team && along > 0 && along < ElementSettings.Nature.LargoLatigo && lateral.magnitude < .9f;
        }
    }

    /// <summary>Flor carnívora: se planta cerca de un enemigo; al abrirse muerde al rival más cercano a su alcance (cada mordisco, uno).</summary>
    public sealed class CarnivorousFlower : SpellTarget
    {
        public static int Planted, Bites;
        Transform jawTop, jawBottom;
        MeshRenderer reachRing;
        float nextBite = -1;

        public static CarnivorousFlower Plant(Wizard caster, Vector3 point)
        {
            var v = ElementSettings.Nature;
            var old = Find<CarnivorousFlower>(f => f.Caster == caster);
            if (old) old.End();
            var f = new GameObject("Flor carnívora").AddComponent<CarnivorousFlower>();
            f.Setup(caster, SpellId.CarnivorousFlower, point, v.DuracionCarnivora);
            f.MaxHealth = f.Health = v.VidaCarnivora;
            f.Body(.3f, 1.1f);
            SpellEffects.Part("Tallo", PrimitiveType.Cylinder, new Vector3(0, .35f, 0), new Vector3(.1f, .35f, .1f), SpellMats.Vine, f.transform);
            f.jawBottom = SpellEffects.Part("Mandíbula", PrimitiveType.Sphere, new Vector3(0, .8f, 0), new Vector3(.55f, .22f, .55f), SpellMats.Flower, f.transform).transform;
            f.jawTop = SpellEffects.Part("Mandíbula", PrimitiveType.Sphere, new Vector3(0, .95f, 0), new Vector3(.55f, .22f, .55f), SpellMats.Flower, f.transform).transform;
            SpellSculptures.Flower(f.jawBottom,f.jawTop,f.transform);
            f.reachRing = Fx.Flat("Alcance del mordisco", Fx.DashedRing, f.Center + Vector3.up * .04f, v.AlcanceMordisco, new Color(1, .5f, .6f, .35f), f.transform);
            Planted++;
            ArenaAudio.Play(Sfx.PuddleSplash, point, .6f, .05f, 1.1f);
            return f;
        }

        protected override void Tick(float dt)
        {
            var v = ElementSettings.Nature;
            bool open = Life >= v.AperturaCarnivora;
            float gape = open ? .35f + Mathf.Abs(Mathf.Sin(Life * 5)) * .1f : Mathf.Lerp(0, .3f, Life / v.AperturaCarnivora);
            if (jawTop) jawTop.localPosition = new Vector3(0, .85f + gape, 0);
            if (reachRing) { reachRing.transform.Rotate(0, dt * 40, 0); Fx.SetColor(reachRing, new Color(1, .5f, .6f, open ? .75f : .3f)); }
            if (!open) return;
            if (nextBite < 0) nextBite = Life;
            if (Life < nextBite) return;
            Wizard best = null;
            float bestDistance = v.AlcanceMordisco + Wizard.BodyRadius * .5f;
            foreach (var w in ArenaWorld.Wizards)
            {
                if (!Hittable(w, Team)) continue;
                float d = (Flat(w.transform.position) - Center).magnitude;
                if (d <= bestDistance && !AreaHits.Blocked(Center, w.transform.position)) { bestDistance = d; best = w; }
            }
            if (!best)
            {
                PracticeTarget dummy = null;
                float near = v.AlcanceMordisco + AttackShapes.PracticeBody;
                foreach (var t in PracticeTarget.All)
                    if (t && t.Alive && t.Team != Team && (Flat(t.transform.position) - Center).magnitude <= near) { near = (Flat(t.transform.position) - Center).magnitude; dummy = t; }
                if (dummy && dummy.TakeDamage(v.DanoMordisco, Flat(dummy.transform.position) - Center, Team)) { Bites++; nextBite = Life + v.IntervaloMordisco; }
                return;
            }
            Vector3 dir = (Flat(best.transform.position) - Center).normalized;
            if (CombatRules.Hit(best, v.DanoMordisco, dir, Team, Element.Nature))
            {
                Bites++;
                nextBite = Life + v.IntervaloMordisco;
                if (jawTop) jawTop.localPosition = new Vector3(0, .85f, 0);
                transform.rotation = Quaternion.LookRotation(dir);
                Fx.Text(best.transform.position + Vector3.up * 2.6f, "¡MORDISCO!", new Color(1, .55f, .7f), .95f);
                Fx.Sparks(best.transform.position + Vector3.up * .9f, new Color(1, .5f, .65f), 10, 3, .08f, .3f, -dir);
                ArenaAudio.Play(Sfx.HitTarget, best.transform.position, .7f, .05f, .8f);
            }
        }

        protected override void Broken()
        {
            Fx.Text(transform.position + Vector3.up * 1.8f, "¡FLOR ROTA!", new Color(1, .6f, .8f), .9f);
            End();
        }

        public override bool Dangerous(Wizard w, out Vector3 away) => AwayFrom(w, Center, ElementSettings.Nature.AlcanceMordisco, out away);
    }

    // ===================================================================== SOMBRA

    /// <summary>Verdugo espectral: una sombra aparece junto al punto, marca la línea de su corte y ataca una sola vez.</summary>
    public sealed class SpectralExecutioner : TimedEffect
    {
        public static int Casts, Hits;
        Vector3 from, to, cut;
        LineRenderer warning;
        Transform shade, blade;
        bool struck;

        public static SpectralExecutioner Cast(Wizard caster, Vector3 point)
        {
            var v = ElementSettings.Shadow;
            point = WaterPuddle.ClampToArena(point);
            var e = new GameObject("Verdugo espectral").AddComponent<SpectralExecutioner>();
            e.Setup(caster, SpellId.SpectralExecutioner, point, v.AvisoVerdugo + .45f);
            Vector3 toward = Flat(point) - Flat(caster.transform.position);
            if (toward.sqrMagnitude < .01f) toward = caster.AimDirection;
            // El corte cruza el punto de lado a lado (perpendicular a la línea del lanzador): la sombra aparece en un extremo.
            e.cut = new Vector3(toward.normalized.z, 0, -toward.normalized.x);
            e.from = Flat(point) - e.cut * v.LargoCorte * .5f;
            e.to = Flat(point) + e.cut * v.LargoCorte * .5f;
            e.warning = AttackShapes.Line(e.transform, "Línea del corte", new Color(.75f, .5f, 1, .8f), v.AnchoCorte);
            e.warning.SetPosition(0, e.from + Vector3.up * .05f);
            e.warning.SetPosition(1, e.to + Vector3.up * .05f);
            e.shade = new GameObject("Sombra del verdugo").transform;
            e.shade.SetParent(e.transform, false);
            e.shade.position = e.from - e.cut * .5f;
            SpellSculptures.Executioner(e.shade);
            e.blade = SpellEffects.Part("Hoja", PrimitiveType.Cube, new Vector3(.45f, 1, .3f), new Vector3(.06f, .06f, 1.1f), caster.Look.FlameMaterial ? caster.Look.FlameMaterial : SpellMats.Shadow, e.shade).transform;
            e.shade.rotation = Quaternion.LookRotation(e.cut);
            Casts++;
            ArenaAudio.Play(Sfx.WallFade, point, .8f, .05f, .7f);
            return e;
        }

        protected override void Tick(float dt)
        {
            var v = ElementSettings.Shadow;
            float p = Mathf.Clamp01(Life / v.AvisoVerdugo);
            if (warning)
            {
                float blink = p > .55f && Mathf.Sin(Life * 55) > 0 ? 1 : .55f;
                var c = new Color(.75f, .5f, 1, (.3f + .55f * p) * blink);
                warning.startColor = warning.endColor = c;
            }
            if (!struck)
            {
                if (blade) blade.localRotation = Quaternion.Euler(-60 * p, 0, 0);
                if (Life >= v.AvisoVerdugo) Strike();
            }
            else if (shade) shade.position = Vector3.Lerp(shade.position, to + cut * .5f, dt * 20);
        }

        void Strike()
        {
            struck = true;
            var v = ElementSettings.Shadow;
            if (warning) warning.enabled = false;
            int hits = 0;
            foreach (var w in ArenaWorld.Wizards)
            {
                if (!Hittable(w, Team)) continue;
                if (AttackShapes.DistanceToSegment(w.transform.position, from, to) > v.AnchoCorte * .5f + Wizard.BodyRadius * .5f) continue;
                if (CombatRules.Hit(w, v.DanoVerdugo, cut, Team, Element.Shadow)) { Hits++; hits++; }
            }
            AttackShapes.StrikeTargets(from, to, v.AnchoCorte * .5f, v.DanoVerdugo, cut, Team, null);
            Hits += AttackShapes.HitPractice(Team, p => AttackShapes.DistanceToSegment(p, from, to) <= v.AnchoCorte * .5f + AttackShapes.PracticeBody, v.DanoVerdugo, cut);
            LightningBolt.Show(from + Vector3.up, to + Vector3.up, new Color(.8f, .6f, 1), .1f, .2f);
            ArenaAudio.Play(Sfx.Dash, Center, .9f, .04f, .6f);
        }

        public override bool Dangerous(Wizard w, out Vector3 away)
        {
            Vector3 d = Flat(w.transform.position) - Center;
            Vector3 normal = new Vector3(-cut.z, 0, cut.x);
            away = Vector3.Dot(d, normal) >= 0 ? normal : -normal;
            return w.Team != Team && !struck && AttackShapes.DistanceToSegment(w.transform.position, from, to) < ElementSettings.Shadow.AnchoCorte * .5f + .7f;
        }
    }

    /// <summary>Fisura umbría: dos grietas oscuras se abren desde el mago en forma de V; cada rama alcanza a un enemigo distinto y el centro es seguro.</summary>
    public sealed class UmbralFissure : TimedEffect
    {
        public static int Casts, Hits;
        Vector3 start, left, right;
        float reach;
        LineRenderer lineLeft, lineRight;
        readonly HashSet<object> hit = new HashSet<object>();

        public static UmbralFissure Cast(Wizard caster, Vector3 direction)
        {
            var v = ElementSettings.Shadow;
            direction.y = 0;
            direction = direction.sqrMagnitude > .001f ? direction.normalized : caster.AimDirection;
            var f = new GameObject("Fisura umbría").AddComponent<UmbralFissure>();
            f.Setup(caster, SpellId.UmbralFissure, caster.transform.position, v.TiempoFisura + .6f);
            f.start = Flat(caster.transform.position) + direction * .4f;
            f.left = Quaternion.Euler(0, -v.AnguloFisura, 0) * direction;
            f.right = Quaternion.Euler(0, v.AnguloFisura, 0) * direction;
            f.lineLeft = AttackShapes.Line(f.transform, "Rama izquierda", new Color(.45f, .2f, .65f, .95f), v.AnchoFisura);
            f.lineRight = AttackShapes.Line(f.transform, "Rama derecha", new Color(.45f, .2f, .65f, .95f), v.AnchoFisura);
            Casts++;
            ArenaAudio.Play(Sfx.WallFade, caster.transform.position, .9f, .05f, .55f);
            return f;
        }

        protected override void Tick(float dt)
        {
            var v = ElementSettings.Shadow;
            float before = reach;
            reach = Mathf.Min(v.LargoFisura, v.LargoFisura * Life / Mathf.Max(.01f, v.TiempoFisura));
            Branch(lineLeft, left, before);
            Branch(lineRight, right, before);
            if (Life > v.TiempoFisura)
            {
                float fade = 1 - Mathf.Clamp01((Life - v.TiempoFisura) / .6f);
                lineLeft.startColor = lineLeft.endColor = lineRight.startColor = lineRight.endColor = new Color(.45f, .2f, .65f, .95f * fade);
            }
        }

        void Branch(LineRenderer line, Vector3 dir, float before)
        {
            var v = ElementSettings.Shadow;
            Vector3 a = start + dir * before, b = start + dir * reach;
            line.SetPosition(0, start + Vector3.up * .05f);
            line.SetPosition(1, b + Vector3.up * .05f);
            if (reach <= before) return;
            if (Random.value < .6f) Fx.Sparks(b + Vector3.up * .2f, new Color(.6f, .35f, .85f), 1, 1.5f, .06f, .3f, Vector3.up);
            foreach (var w in ArenaWorld.Wizards)
            {
                if (!Hittable(w, Team) || hit.Contains(w)) continue;
                if (AttackShapes.DistanceToSegment(w.transform.position, a, b) > v.AnchoFisura * .5f + Wizard.BodyRadius * .6f) continue;
                if (AttackShapes.Strike(w, v.DanoFisura, dir, Team, Element.Shadow, hit)) Hits++;
            }
            AttackShapes.StrikeTargets(a, b, v.AnchoFisura * .5f, v.DanoFisura, dir, Team, hit);
            Hits += AttackShapes.HitPractice(Team, p => AttackShapes.DistanceToSegment(p, a, b) <= v.AnchoFisura * .5f + AttackShapes.PracticeBody, v.DanoFisura, dir, hit);
        }

        public override bool Dangerous(Wizard w, out Vector3 away)
        {
            away = Vector3.zero;
            if (w.Team == Team || reach >= ElementSettings.Shadow.LargoFisura) return false;
            Vector3 p = w.transform.position;
            float dl = AttackShapes.DistanceToSegment(p, start, start + left * ElementSettings.Shadow.LargoFisura);
            float dr = AttackShapes.DistanceToSegment(p, start, start + right * ElementSettings.Shadow.LargoFisura);
            if (Mathf.Min(dl, dr) > .9f) return false;
            // Hacia el hueco central.
            Vector3 mid = (left + right).normalized;
            Vector3 d = Flat(p) - start;
            Vector3 onMid = start + mid * Mathf.Max(0, Vector3.Dot(d, mid));
            away = (onMid - Flat(p)).sqrMagnitude > .01f ? (onMid - Flat(p)).normalized : -mid;
            return true;
        }
    }
}
