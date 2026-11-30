using System.Collections.Generic;
using UnityEngine;

namespace MagicWars
{
    public enum ProjectileKind { Fireball, SentinelShot, IceShard, WaterPulse, EmberShard, Spark, Pebble, Thorn, ShadowDart, ShadowMark }

    public sealed class MagicProjectile : MonoBehaviour
    {
        /// <summary>Disparos de cada tipo que han chocado con una cobertura o un muro de la arena (para observar partidas).</summary>
        public static readonly int[] CoverHits = new int[16];
        /// <summary>Brasas del abanico que atravesaron a un rival ya alcanzado por otra brasa del mismo lanzamiento.</summary>
        public static int GroupSkips;
        public const float HostileSpeed = 7, Lifetime = 2.2f, Radius = .18f;
        public const int HostileDamage = 25;
        /// <summary>Proyectiles en vuelo (la IA los mira para decidir si esquiva).</summary>
        public static readonly List<MagicProjectile> Active = new List<MagicProjectile>();

        public ProjectileKind Kind { get; private set; }
        public float CollisionRadius => Kind == ProjectileKind.Fireball ? .20f : Kind == ProjectileKind.WaterPulse ? .25f
            : Kind == ProjectileKind.IceShard ? .085f : Kind == ProjectileKind.Spark ? .065f
            : Kind == ProjectileKind.Thorn ? .06f : Kind == ProjectileKind.ShadowDart ? .085f
            : Kind == ProjectileKind.Pebble ? .135f : Kind == ProjectileKind.EmberShard ? .10f : .15f;
        public int Team { get; private set; }
        public bool Hostile => Kind == ProjectileKind.SentinelShot;
        public bool Spent => spent;
        public Vector3 Direction => direction;
        /// <summary>Velocidad, daño y efecto se fijan al lanzarlo (fuego y hielo salen de <see cref="ElementSettings"/>).</summary>
        public float Speed { get; private set; }
        public int Damage { get; private set; }
        public Element Element { get; private set; }
        public float SlowAmount { get; private set; }
        public float SlowDuration { get; private set; }
        /// <summary>Metros que empuja al mago alcanzado (pulso de agua).</summary>
        public float PushDistance { get; private set; }
        public WizardLook Look { get; private set; }
        /// <summary>Registro de impactos compartido por las brasas de un mismo abanico: cada objetivo, un impacto por lanzamiento.</summary>
        public HashSet<IDamageable> HitGroup;
        /// <summary>Remolinos que ya lo han desviado (cada uno, una vez).</summary>
        public readonly HashSet<Whirlwind> DeflectedBy = new HashSet<Whirlwind>();
        Vector3 direction, baseScale;
        Collider owner;
        /// <summary>Rebotes que le quedan contra coberturas (guijarro) y metros recorridos (dardo umbrío).</summary>
        int bounces;
        public float Traveled { get; private set; }
        public int Bounced { get; private set; }
        public static int PebbleBounces, Reflected;
        /// <summary>Quién lo lanzó (mago o centinela); no cambia aunque rebote o cambie de bando.</summary>
        public IDamageable Source { get; private set; }
        /// <summary>Lo ha devuelto un espejo de escarcha.</summary>
        public bool WasReflected { get; private set; }
        /// <summary>Lanzamiento del que salió (resultados del duelo).</summary>
        public CastRecord Record { get; private set; }
        float remaining = Lifetime;
        bool spent;

        /// <summary>Compatibilidad: bola de fuego del jugador o disparo de centinela.</summary>
        public static MagicProjectile Launch(Vector3 position, Vector3 direction, bool hostile, Collider owner = null, float muzzle = 0)
        {
            return hostile
                ? Launch(ProjectileKind.SentinelShot, position, direction, Teams.Practice, owner, muzzle, WizardLook.Sentinel)
                : Launch(ProjectileKind.Fireball, position, direction, Teams.Player, owner, muzzle, WizardLook.Player);
        }

        /// <summary>
        /// Lanza un proyectil. Si se indica <paramref name="owner"/>, el proyectil sale desde dentro de su
        /// cuerpo sin chocar con él y recorre <paramref name="muzzle"/> unidades al instante: así, si el
        /// lanzador está pegado a una columna, el disparo choca con ella en lugar de atravesarla.
        /// </summary>
        public static MagicProjectile Launch(ProjectileKind kind, Vector3 position, Vector3 direction, int team, Collider owner, float muzzle, WizardLook look)
        {
            look ??= kind == ProjectileKind.Fireball ? WizardLook.Player : kind == ProjectileKind.IceShard ? WizardLook.IcePlayer : kind == ProjectileKind.WaterPulse ? WizardLook.WaterPlayer : WizardLook.Sentinel;
            bool fireball = kind == ProjectileKind.Fireball, shard = kind == ProjectileKind.IceShard, pulse = kind == ProjectileKind.WaterPulse;
            bool ember = kind == ProjectileKind.EmberShard, spark = kind == ProjectileKind.Spark;
            bool pebble = kind == ProjectileKind.Pebble, thorn = kind == ProjectileKind.Thorn, dart = kind == ProjectileKind.ShadowDart, mark = kind == ProjectileKind.ShadowMark;
            var material = pebble ? SpellMats.Rock : thorn ? SpellMats.Vine : look.FlameMaterial ? look.FlameMaterial : (fireball || ember ? ArenaWorld.Fire : shard ? ArenaWorld.IceCrystal : pulse ? ArenaWorld.WaterOrb : ArenaWorld.Red);
            direction.y = 0;
            direction = direction.sqrMagnitude > 0 ? direction.normalized : Vector3.forward;
            // La esquirla es un cristal alargado que gira; el pulso de agua, una gota ancha y aplastada que ondula.
            // La brasa del abanico es pequeña; la chispa, una aguja fina y alargada.
            Vector3 scale = shard ? new Vector3(.17f, .17f, .55f) : pulse ? new Vector3(.5f, .26f, .36f) : ember ? Vector3.one * .2f : spark ? new Vector3(.09f, .09f, .62f)
                : pebble ? Vector3.one * .27f : thorn ? new Vector3(.08f, .08f, .5f) : dart ? new Vector3(.13f, .13f, .45f) : mark ? Vector3.one * .3f : Vector3.one * (fireball ? .4f : .3f);
            string label = fireball ? "Bola de fuego" : shard ? "Esquirla de hielo" : pulse ? "Pulso de agua" : ember ? "Brasa del abanico" : spark ? "Chispa"
                : pebble ? "Guijarro" : thorn ? "Espina" : dart ? "Dardo umbrío" : mark ? "Marca de penumbra" : "Pulso del centinela";
            bool needle = shard || spark || thorn || dart;
            var obj = ArenaWorld.Shape(label, needle ? PrimitiveType.Cube : PrimitiveType.Sphere, position, scale, material, ArenaWorld.Runtime, false);
            if (shard) obj.transform.rotation = Quaternion.LookRotation(direction) * Quaternion.Euler(0, 0, 45);
            if (spark || thorn || dart) obj.transform.rotation = Quaternion.LookRotation(direction);
            if (pulse) obj.transform.rotation = Quaternion.LookRotation(direction);
            obj.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var projectile = obj.AddComponent<MagicProjectile>();
            projectile.direction = direction;
            projectile.baseScale = scale;
            projectile.Kind = kind;
            switch (kind)
            {
                case ProjectileKind.Fireball:
                    var fire = ElementSettings.Fire;
                    projectile.Speed = fire.VelocidadBola; projectile.Damage = fire.DanoBola; projectile.Element = Element.Fire;
                    break;
                case ProjectileKind.IceShard:
                    var ice = ElementSettings.Ice;
                    projectile.Speed = ice.VelocidadEsquirla; projectile.Damage = ice.DanoEsquirla; projectile.Element = Element.Ice;
                    projectile.SlowAmount = ice.Ralentizacion; projectile.SlowDuration = ice.DuracionRalentizacion;
                    break;
                case ProjectileKind.WaterPulse:
                    var water = ElementSettings.Water;
                    projectile.Speed = water.VelocidadPulso; projectile.Damage = water.DanoPulso; projectile.Element = Element.Water;
                    projectile.PushDistance = water.Empuje;
                    projectile.remaining = water.AlcancePulso / Mathf.Max(.1f, water.VelocidadPulso);
                    break;
                case ProjectileKind.EmberShard:
                    var fan = ElementSettings.Fire;
                    projectile.Speed = fan.VelocidadAbanico; projectile.Damage = fan.DanoAbanico; projectile.Element = Element.Fire;
                    projectile.remaining = fan.AlcanceAbanico / Mathf.Max(.1f, fan.VelocidadAbanico);
                    break;
                case ProjectileKind.Spark:
                    var bolt = ElementSettings.Lightning;
                    projectile.Speed = bolt.VelocidadChispa; projectile.Damage = bolt.DanoChispa; projectile.Element = Element.Lightning;
                    projectile.remaining = bolt.AlcanceChispa / Mathf.Max(.1f, bolt.VelocidadChispa);
                    break;
                case ProjectileKind.Pebble:
                    var earth = ElementSettings.Earth;
                    projectile.Speed = earth.VelocidadGuijarro; projectile.Damage = earth.DanoGuijarro; projectile.Element = Element.Earth;
                    projectile.remaining = earth.AlcanceGuijarro / Mathf.Max(.1f, earth.VelocidadGuijarro);
                    projectile.bounces = 1;
                    break;
                case ProjectileKind.Thorn:
                    var nature = ElementSettings.Nature;
                    projectile.Speed = nature.VelocidadEspina; projectile.Damage = nature.DanoEspina; projectile.Element = Element.Nature;
                    projectile.remaining = nature.AlcanceEspina / Mathf.Max(.1f, nature.VelocidadEspina);
                    break;
                case ProjectileKind.ShadowDart:
                    var shadow = ElementSettings.Shadow;
                    projectile.Speed = shadow.VelocidadDardo; projectile.Damage = shadow.DanoDardoBase; projectile.Element = Element.Shadow;
                    projectile.remaining = shadow.AlcanceDardo / Mathf.Max(.1f, shadow.VelocidadDardo);
                    break;
                case ProjectileKind.ShadowMark:
                    var umbra = ElementSettings.Shadow;
                    projectile.Speed = umbra.VelocidadMarca; projectile.Damage = umbra.DanoMarca; projectile.Element = Element.Shadow;
                    projectile.remaining = umbra.AlcanceMarca / Mathf.Max(.1f, umbra.VelocidadMarca);
                    break;
                default:
                    projectile.Speed = HostileSpeed; projectile.Damage = HostileDamage; projectile.Element = Element.Neutral;
                    break;
            }
            projectile.Team = team;
            projectile.Look = look;
            projectile.owner = owner;
            projectile.Source = owner ? owner.GetComponentInParent<IDamageable>() : null;
            projectile.Record = CastLedger.Current;
            Active.Add(projectile);
            if (Application.isPlaying)
            {
                SpellPresentation.Flight(obj, projectile.Element, projectile.CollisionRadius);
            }
            if (muzzle > 0) projectile.Advance(muzzle);
            return projectile;
        }

        void OnDestroy() { Active.Remove(this); }

        /// <summary>Remolino: cambia la trayectoria (una vez por remolino) sin cambiar de bando.</summary>
        public void Deflect(Vector3 newDirection, Whirlwind by)
        {
            newDirection.y = 0;
            if (newDirection.sqrMagnitude < .001f) return;
            direction = newDirection.normalized;
            DeflectedBy.Add(by);
            Deflections++;
            owner = null; // ya puede alcanzar a quien lo lanzó
            if (Kind == ProjectileKind.IceShard || Kind == ProjectileKind.Spark || Kind == ProjectileKind.WaterPulse || Kind == ProjectileKind.Thorn || Kind == ProjectileKind.ShadowDart)
                transform.rotation = Quaternion.LookRotation(direction) * (Kind == ProjectileKind.IceShard ? Quaternion.Euler(0, 0, 45) : Quaternion.identity);
        }

        /// <summary>Veces que lo ha desviado un remolino.</summary>
        public int Deflections { get; private set; }

        void AddTrail()
        {
            var trail = gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = Fx.Soft;
            bool shard = Kind == ProjectileKind.IceShard, pulse = Kind == ProjectileKind.WaterPulse;
            trail.time = Hostile ? .22f : shard ? .2f : pulse ? .25f : .16f;
            trail.minVertexDistance = .05f;
            trail.widthMultiplier = Hostile ? .26f : shard ? .22f : pulse ? .45f : .38f;
            trail.widthCurve = AnimationCurve.Linear(0, 1, 1, 0);
            var color = Look.Trail;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.Lerp(color, Color.white, .4f), 0), new GradientColorKey(color, .4f), new GradientColorKey(color, 1) },
                new[] { new GradientAlphaKey(.95f, 0), new GradientAlphaKey(0, 1) });
            trail.colorGradient = gradient;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void Update()
        {
            using (CastLedger.As(Record)) Simulate(Time.deltaTime);
            if (!spent && Fx.Active)
            {
                float pulse = 1 + Mathf.Sin(Time.time * 40) * .08f;
                transform.localScale = baseScale * pulse;
                if (Kind == ProjectileKind.IceShard)
                {
                    transform.Rotate(0, 0, Time.deltaTime * 900, Space.Self);
                    if (Random.value < .3f) Fx.Sparks(transform.position, Look.Light, 1, .4f, .06f, .3f);
                }
                else if (Kind == ProjectileKind.WaterPulse)
                {
                    // Ondula (se ensancha y se estrecha) y deja caer gotas.
                    float wave = Mathf.Sin(Time.time * 22);
                    transform.localScale = new Vector3(baseScale.x * (1 + wave * .18f), baseScale.y * (1 - wave * .12f), baseScale.z);
                    if (Random.value < .4f) Fx.Sparks(transform.position, Look.Light, 1, .5f, .07f, .35f, Vector3.down);
                }
                else if (Kind == ProjectileKind.ShadowDart)
                {
                    // El dardo crece y se oscurece cuanto más lejos ha llegado (y más daño hará).
                    float grow = 1 + Mathf.Clamp01(Traveled / 10f) * .8f;
                    transform.localScale = new Vector3(baseScale.x * grow, baseScale.y * grow, baseScale.z);
                    if (Random.value < .4f) Fx.Embers(transform.position, new Color(.35f, .15f, .5f), 1, .05f, .14f, .35f);
                }
                else if (!Hostile && Random.value < .35f) Fx.Embers(transform.position, Look.Trail, 1, .05f, .14f, .35f);
            }
        }

        public void Simulate(float delta)
        {
            if (spent || delta <= 0) return;
            float stepTime = Mathf.Min(delta, Mathf.Max(0, remaining));
            Advance(Speed * stepTime);
            remaining -= stepTime;
            if (!spent && remaining <= 0)
            {
                spent = true;
                Drill.ShotEnded(this, null, false);
                Fx.Embers(transform.position, Look.Trail, 5, .15f, .18f, .4f);
                Remove();
            }
        }

        void Advance(float distance)
        {
            if (spent) return;
            Vector3 from = transform.position;
            var hits = Physics.SphereCastAll(transform.position, CollisionRadius, direction, distance, ~0, QueryTriggerInteraction.Ignore);
            int best = -1;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < hits.Length; i++)
            {
                var collider = hits[i].collider;
                if (owner && collider == owner) continue;
                var damageable = collider.GetComponentInParent<IDamageable>();
                if (damageable != null)
                {
                    if (!damageable.Alive) continue; // los caídos no bloquean
                    // La esquiva atraviesa cualquier proyectil: sigue de largo.
                    if (damageable is Wizard wizard && wizard.IsDodging) continue;
                    // Los magos del mismo bando (y lo que han plantado: flores, señuelos) no se estorban.
                    if (damageable.Team == Team && !(damageable is IceWall)) continue;
                    // Abanico: un objetivo ya alcanzado por otra brasa del mismo lanzamiento no recibe otro impacto (la brasa sigue).
                    if (HitGroup != null && damageable is Wizard && HitGroup.Contains(damageable)) { GroupSkips++; continue; }
                }
                if (hits[i].distance < bestDistance) { bestDistance = hits[i].distance; best = i; }
            }
            if (best < 0)
            {
                transform.position += direction * distance;
                Traveled += distance;
                // Al pasar por encima de un charco: el hielo lo congela y el fuego lo deshiela (y sigue de largo).
                WaterPuddle.ProjectileCrossed(from, transform.position, Element);
                return;
            }
            var hit = hits[best];
            // Un choque con distancia 0 significa que ya estaba dentro de ese collider.
            Vector3 point = hit.distance <= 0 && hit.point == Vector3.zero ? transform.position : hit.point;
            var struck = hit.collider.GetComponentInParent<IDamageable>();
            // Espejo de escarcha: rebota hacia atrás y pasa a ser del bando de quien lo levantó.
            if (struck is IceWall mirror && mirror.Reflects && mirror.TryReflect(this))
            {
                Bounce(hit, mirror.Caster ? mirror.Caster.Team : Team);
                WasReflected = true;
                Reflected++;
                return;
            }
            // Guijarro: rebota una vez contra una cobertura.
            if (struck == null && bounces > 0)
            {
                bounces--;
                Bounce(hit, Team);
                PebbleBounces++;
                Fx.Sparks(point, new Color(.6f, .5f, .4f), 6, 2.5f, .07f, .25f);
                ArenaAudio.Play(Sfx.Bump, point, .5f, .06f, 1.6f);
                return;
            }
            transform.position += direction * hit.distance;
            Traveled += hit.distance;
            if (Kind == ProjectileKind.ShadowDart)
            {
                var s = ElementSettings.Shadow;
                Damage = Mathf.Min(s.DanoDardoMax, Mathf.RoundToInt(s.DanoDardoBase + s.DanoDardoPorMetro * Traveled));
                LastDartDamage = Damage;
            }
            WaterPuddle.ProjectileCrossed(from, transform.position, Element);
            spent = true;
            bool damaged = false;
            var target = hit.collider.GetComponentInParent<IDamageable>();
            // Estadística para observar partidas: disparos que acaban en una cobertura (no en un personaje ni en un muro de hielo).
            if (target == null) CoverHits[(int)Kind]++;
            // Abanico: el muro de hielo también recibe un solo impacto por lanzamiento (las demás brasas se apagan contra él).
            bool repeated = HitGroup != null && target is IceWall && HitGroup.Contains(target);
            if (target != null && !repeated && (target is IceWall || target.Team != Team))
            {
                damaged = CombatRules.Hit(target, Damage, direction, Team, Element, SlowAmount, SlowDuration, PushDistance);
                HitGroup?.Add(target);
                if (damaged && target is Wizard victim)
                {
                    if (Kind == ProjectileKind.Thorn) { var n = ElementSettings.Nature; victim.AttachThorn(n.DanoEspinaRetardada, n.RetardoEspina, Team); }
                    if (Kind == ProjectileKind.ShadowMark) { var s = ElementSettings.Shadow; victim.ApplyMark(s.DuracionMarca, s.BonusMarca, Team); }
                }
            }
            // Los golpes a magos y muros ya suenan en su propio código.
            ImpactEffect(point, damaged, target is Wizard || target is IceWall);
            Drill.ShotEnded(this, target, damaged);
            Remove();
        }

        void ImpactEffect(Vector3 point, bool damaged, bool hitWizard)
        {
            if (!Fx.Active) return;
            SpellPresentation.Impact(point, Element, direction, false);
            var color = Look.Trail;
            if (Kind == ProjectileKind.WaterPulse)
            {
                // Salpicadura: gotas que caen y una onda en el suelo.
                Fx.Flash(point, new Color(.6f, .85f, 1, .8f), damaged ? 1 : .7f, .12f);
                Fx.Sparks(point, Look.Light, damaged ? 18 : 12, damaged ? 4.5f : 3.5f, .09f, .45f, Vector3.down * .3f - direction * .5f);
                Fx.Pulse(new Vector3(point.x, .05f, point.z), Fx.Ring, .2f, damaged ? 1.1f : .8f, new Color(.6f, .85f, 1, .8f), new Color(.3f, .6f, 1, 0), .3f);
                ArenaAudio.Play(Sfx.WaterHit, point, damaged ? .9f : .6f, .1f, Look.Pitch);
                if (damaged && !hitWizard) ArenaCamera.Shake(.08f);
                return;
            }
            if (Kind == ProjectileKind.IceShard)
            {
                Fx.Flash(point, Color.Lerp(Look.Light, Color.white, .5f), damaged ? .9f : .6f, .12f);
                Fx.Sparks(point, Look.Light, damaged ? 14 : 9, damaged ? 5 : 4, .08f, .35f, -direction);
                Fx.Sparks(point, Color.white, 4, 2.5f, .06f, .3f);
                if (!(damaged && hitWizard)) ArenaAudio.Play(Sfx.IceHit, point, damaged ? .9f : .6f, .1f, Look.Pitch);
                if (damaged && !hitWizard) ArenaCamera.Shake(.1f);
                return;
            }
            Fx.Flash(point, Color.Lerp(color, Color.white, .5f), damaged ? 1.1f : .75f, .14f);
            Fx.Sparks(point, color, damaged ? 16 : 9, damaged ? 6 : 4.5f, .15f, .4f, -direction);
            Vector3 ground = new Vector3(point.x, .04f, point.z);
            Fx.Pulse(ground, Fx.Ring, .15f, damaged ? 1f : .7f, new Color(color.r, color.g, color.b, .8f), new Color(color.r, color.g, color.b, 0), .25f);
            // Los golpes a magos ya suenan en Wizard.TakeDamage.
            if (!(damaged && hitWizard)) ArenaAudio.Play(damaged ? Sfx.HitTarget : Sfx.Impact, point, damaged ? 1 : .6f, .1f, Look.Pitch);
            if (damaged && !hitWizard) ArenaCamera.Shake(.12f);
        }

        public static int LastDartDamage;

        /// <summary>Rebote (guijarro o espejo): se queda justo delante del choque con la dirección reflejada.</summary>
        void Bounce(RaycastHit hit, int team)
        {
            Vector3 normal = hit.normal;
            normal.y = 0;
            if (hit.distance <= 0 || normal.sqrMagnitude < .01f) normal = -direction;
            transform.position += direction * Mathf.Max(0, hit.distance - .06f);
            Traveled += Mathf.Max(0, hit.distance - .06f);
            direction = Vector3.Reflect(direction, normal.normalized);
            direction.y = 0;
            direction = direction.sqrMagnitude > .001f ? direction.normalized : -direction;
            Bounced++;
            Team = team;
            owner = null;
            HitGroup = null;
            if (Kind != ProjectileKind.Fireball && Kind != ProjectileKind.Pebble && Kind != ProjectileKind.ShadowMark && Kind != ProjectileKind.EmberShard)
                transform.rotation = Quaternion.LookRotation(direction) * (Kind == ProjectileKind.IceShard ? Quaternion.Euler(0, 0, 45) : Quaternion.identity);
        }

        /// <summary>Apaga el proyectil sin daño (fin de ronda).</summary>
        public void Fizzle()
        {
            if (spent) return;
            spent = true;
            Fx.Embers(transform.position, Look.Trail, 4, .1f, .16f, .35f);
            Remove();
        }

        void Remove()
        {
            Active.Remove(this);
            ArenaWorld.Dispose(gameObject);
        }
    }

    /// <summary>
    /// Sello de brasas: marca el área en el suelo, se va llenando durante el aviso y luego explota.
    /// </summary>
    public sealed class EmberSeal : MonoBehaviour
    {
        public static float Radius => ElementSettings.Fire.RadioSello;
        public static float Warning => ElementSettings.Fire.AvisoSello;
        public static int Damage => ElementSettings.Fire.DanoSello;
        // Los objetivos cuentan como alcanzados si el borde de su cuerpo toca el círculo.
        public const float BodyAllowance = .35f;
        public static readonly List<EmberSeal> Active = new List<EmberSeal>();
        public int Team { get; private set; }
        public WizardLook Look { get; private set; }
        float timer;
        bool exploded;
        MeshRenderer outline, dashes, fill, core;

        /// <summary>Todavía avisando (no ha explotado ni se ha apagado).</summary>
        public bool IsWarning => !exploded;
        /// <summary>Fracción del aviso transcurrida (0..1).</summary>
        public float Progress => Mathf.Clamp01(timer / Warning);
        public bool Extinguished { get; private set; }
        public bool Exploded { get; private set; }

        public static EmberSeal Cast(Vector3 point) => Cast(point, Teams.Player, WizardLook.Player);

        public static EmberSeal Cast(Vector3 point, int team, WizardLook look)
        {
            look ??= WizardLook.Player;
            point.y = .035f;
            var obj = new GameObject("Sello de brasas");
            obj.transform.SetParent(ArenaWorld.Runtime, false);
            obj.transform.position = point;
            var seal = obj.AddComponent<EmberSeal>();
            seal.record = CastLedger.Current;
            seal.Team = team;
            seal.Look = look;
            seal.outline = Fx.Flat("Borde del sello", Fx.Ring, point, Radius, look.Hud, obj.transform);
            seal.dashes = Fx.Flat("Runas del sello", Fx.DashedRing, point + Vector3.up * .002f, Radius * .78f, look.Light, obj.transform);
            seal.fill = Fx.Flat("Carga del sello", Fx.Disc, point + Vector3.up * .004f, .01f, look.Flame, obj.transform);
            seal.core = Fx.Flat("Centro del sello", Fx.Disc, point + Vector3.up * .006f, .18f, look.Light, obj.transform);
            Active.Add(seal);
            ArenaAudio.Play(Sfx.SealCast, point, .7f, .02f, look.Pitch);
            Fx.Pulse(point, Fx.Ring, Radius * 1.3f, Radius, new Color(look.Light.r, look.Light.g, look.Light.b, 0), new Color(look.Light.r, look.Light.g, look.Light.b, .9f), .12f);
            return seal;
        }

        CastRecord record;

        void OnDestroy() { Active.Remove(this); }

        void Update()
        {
            using var scope = CastLedger.As(record);
            timer += Time.deltaTime;
            if (!exploded)
            {
                float progress = Mathf.Clamp01(timer / Warning);
                // El relleno crece desde el centro: cuando toca el borde, explota.
                fill.transform.localScale = new Vector3(Radius * progress, 1, Radius * progress);
                float blink = progress > .6f ? (Mathf.Sin(timer * 70) > 0 ? 1 : .45f) : 1;
                Color edge = Color.Lerp(Look.Light, Look.Hud, progress);
                Fx.SetColor(outline, new Color(edge.r, edge.g, edge.b, (.65f + .35f * progress) * blink));
                Fx.SetColor(fill, new Color(Look.Flame.r, Look.Flame.g, Look.Flame.b, Mathf.Lerp(.18f, .45f, progress)));
                Fx.SetColor(dashes, new Color(Look.Light.r, Look.Light.g, Look.Light.b, .8f * blink));
                dashes.transform.Rotate(0, Time.deltaTime * Mathf.Lerp(60, 400, progress), 0);
                if (Random.value < .5f) Fx.Embers(transform.position, Look.Trail, 1, Radius * .8f, .14f, .5f);
                if (timer < Warning) return;
                Explode();
            }
            else if (timer > Warning + .05f) Destroy(gameObject);
        }

        void Explode()
        {
            exploded = true;
            Exploded = true;
            int hits = Detonate(transform.position, Team);
            Drill.SealBlast(Team, hits);
            outline.enabled = dashes.enabled = fill.enabled = core.enabled = false;
            Vector3 p = transform.position;
            Color light = Look.Light, trail = Look.Trail;
            Fx.Pulse(p + Vector3.up * .01f, Fx.Disc, Radius * .9f, Radius * 1.05f, new Color(light.r, light.g, light.b, .95f), new Color(trail.r, trail.g, trail.b, 0), .32f);
            Fx.Pulse(p + Vector3.up * .02f, Fx.Ring, Radius, Radius * 1.45f, new Color(trail.r, trail.g, trail.b, 1), new Color(trail.r, trail.g, trail.b, 0), .35f);
            Fx.Pulse(p, Fx.Disc, Radius * .95f, Radius, new Color(.08f, .04f, .02f, .55f), new Color(.08f, .04f, .02f, 0), 1.6f);
            Fx.Flash(p + Vector3.up * .6f, new Color(light.r, light.g, light.b, .9f), Radius * 1.1f, .2f);
            Fx.Sparks(p + Vector3.up * .2f, trail, 38, 7.5f, .2f, .55f, Vector3.up);
            Fx.Embers(p, Look.Flame, 22, Radius * .8f, .3f, 1f);
            ArenaAudio.Play(Sfx.SealBoom, p, 1, .05f, Look.Pitch);
            ArenaCamera.Shake(hits > 0 ? .45f : .3f);
        }

        /// <summary>
        /// Un charco ha caído sobre su centro durante el aviso: se apaga sin explotar, con vapor y siseo.
        /// </summary>
        public void Extinguish()
        {
            if (exploded) return;
            exploded = true;
            Extinguished = true;
            timer = Warning; // se destruye en el siguiente fotograma
            if (outline) outline.enabled = dashes.enabled = fill.enabled = core.enabled = false;
            if (!Fx.Active) { ArenaWorld.Dispose(gameObject); return; }
            Vector3 p = transform.position;
            // Columna de vapor blanco: se distingue de la explosión naranja.
            Fx.Embers(p, new Color(.95f, .97f, 1, .9f), 40, Radius * .7f, .55f, 1.5f);
            Fx.Embers(p, new Color(.75f, .8f, .85f, .7f), 16, Radius * .4f, .7f, 2f);
            Fx.Pulse(p + Vector3.up * .02f, Fx.Ring, Radius, Radius * .2f, new Color(1, 1, 1, .9f), new Color(.6f, .85f, 1, 0), .4f);
            Fx.Text(p + Vector3.up * 1.8f, "¡SELLO APAGADO!", new Color(.7f, .9f, 1), 1.25f);
            ArenaAudio.Play(Sfx.Extinguish, p, 1, .03f);
        }

        /// <summary>Apaga el sello sin explotar (fin de ronda).</summary>
        public void Fizzle()
        {
            if (exploded) return;
            exploded = true;
            Fx.Embers(transform.position, Look.Trail, 8, Radius * .6f, .2f, .5f);
            ArenaWorld.Dispose(gameObject);
        }

        public static int Detonate(Vector3 center) => Detonate(center, Teams.Player);

        /// <summary>
        /// Aplica el daño del sello a todo lo que no sea del bando que lo lanzó.
        /// Solo las coberturas (columnas y muros de hielo, no otros personajes) bloquean la explosión.
        /// Los muros de hielo tocados por el círculo se derriten (daño de fuego).
        /// </summary>
        public static int Detonate(Vector3 center, int team)
        {
            int count = 0;
            // Primero los personajes (un muro intacto los protege) y después los muros, que se derriten.
            var walls = new List<IceWall>();
            foreach (var wall in IceWall.Active)
                if (wall && wall.Alive && wall.DistanceTo(center) <= Radius) walls.Add(wall);
            var victims = new List<IDamageable>();
            victims.AddRange(Object.FindObjectsByType<PracticeTarget>());
            victims.AddRange(Object.FindObjectsByType<Wizard>());
            foreach (var victim in victims)
            {
                if (victim.Team == team || !victim.Alive) continue;
                Vector3 offset = victim.transform.position - center;
                offset.y = 0;
                if (offset.magnitude > Radius + BodyAllowance) continue;
                if (Blocked(center + Vector3.up * .75f, victim.transform.position + Vector3.up * .75f)) continue;
                if (victim.TakeDamage(Damage, offset.sqrMagnitude > .01f ? offset.normalized : Vector3.forward, team)) count++;
            }
            foreach (var wall in walls)
            {
                Vector3 push = wall.transform.position - center;
                push.y = 0;
                CombatRules.Hit(wall, Damage, push.sqrMagnitude > .01f ? push.normalized : Vector3.forward, team, Element.Fire);
            }
            // El fuego del sello también deshiela los charcos congelados que toca.
            WaterPuddle.SealExploded(center, Radius);
            return count;
        }

        static bool Blocked(Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            float length = delta.magnitude;
            if (length < .01f) return false;
            foreach (var hit in Physics.RaycastAll(from, delta / length, length, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<IceWall>()) return true;
                if (hit.collider.GetComponentInParent<IDamageable>() != null) continue;
                return true;
            }
            return false;
        }
    }
}
