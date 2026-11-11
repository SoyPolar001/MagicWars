using System;
using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Lo que quien controla al mago quiere hacer en este fotograma. Lo rellena una persona
    /// (<see cref="PlayerWizardInput"/>) o la computadora (<see cref="DuelAI"/>); el mago aplica sus reglas.
    /// </summary>
    public struct WizardCommand
    {
        /// <summary>Dirección de movimiento en el suelo (longitud 0..1).</summary>
        public Vector3 Move;
        /// <summary>Punto apuntado (a la altura del disparo).</summary>
        public Vector3 AimPoint;
        public bool HasAim;
        /// <summary>Punto del suelo para el hechizo secundario (el mago lo limita a su alcance).</summary>
        public Vector3 TargetPoint;
        public bool HasTargetPoint;
        /// <summary>Principal: bola de fuego o esquirla. Secundario: sello o muro.</summary>
        public bool PrimaryHeld, PrimaryPressed, SecondaryPressed, TertiaryPressed, DashPressed;
        /// <summary>0..1: aviso visible de que va a disparar (lo usa la IA para anunciar sus ataques).</summary>
        public float Telegraph;
    }

    /// <summary>Quien controla a un mago. Solo decide; nunca cambia vida, recargas ni posición directamente.</summary>
    public abstract class WizardBrain : MonoBehaviour
    {
        public abstract WizardCommand Think(Wizard self, float dt);
        public virtual void ResetBrain() { }
    }

    /// <summary>
    /// Reglas comunes de cualquier mago: movimiento, esquiva, vida, daño, bando, ralentización y recargas.
    /// Lo propio de cada elemento (qué hechizos lanza) está en su <see cref="SpellKit"/>
    /// (<see cref="FireSpells"/> o <see cref="IceSpells"/>); quién lo controla, en su <see cref="WizardBrain"/>.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed partial class Wizard : MonoBehaviour, IDamageable
    {
        public const int MaxHealth = 200;
        public const float DashCooldown = 1.25f;
        public const float MoveSpeed = 5.5f;
        public const float BodyRadius = .34f, MuzzleDistance = .75f;
        const float Acceleration = 65f, Deceleration = 85f;
        /// <summary>Frenado de los retrocesos (golpes y empujes), en m/s².</summary>
        public const float KnockbackDecay = 40f;
        const float DashSpeed = 19f, DashDuration = .16f, DashGrace = .06f;
        const float InputBuffer = .15f, HurtProtection = .5f;

        public Transform Body;
        public WizardBrain Brain;
        /// <summary>Habilidades del elemento (fuego o hielo).</summary>
        public SpellKit Kit;
        [System.NonSerialized] public WizardLook Look = WizardLook.Player; // se asigna al crear el mago
        [SerializeField] int team = Teams.Player;
        /// <summary>Un mago controlado por una persona: muestra guías de apuntado y la interfaz reacciona a su daño.</summary>
        public bool IsLocalPlayer;
        /// <summary>Falso durante la cuenta atrás, el menú o tras acabar la ronda: no lanza hechizos ni recibe daño.</summary>
        public bool CombatActive = true;
        /// <summary>Verdadero mientras el mago no debe desplazarse (cuenta atrás, fin de ronda).</summary>
        public bool MovementLocked;

        public int Team { get => team; set => team = value; }
        /// <summary>Lugar en la Batalla de magos (0 = J1 ... 5 = J6); -1 en los demás modos.</summary>
        public int Slot => Look != null ? Look.Slot : -1;
        /// <summary>Dónde y hacia dónde empieza cada ronda.</summary>
        [System.NonSerialized] public Vector3 HomePosition, HomeFacing = Vector3.forward;
        public Element Element => Kit ? Kit.Element : Element.Fire;
        public int Health { get; private set; } = MaxHealth;
        public float PrimaryWait { get; private set; }
        public float SecondaryWait { get; private set; }
        /// <summary>Recarga del tercer hechizo equipado (E en el teclado, RB en el mando).</summary>
        public float TertiaryWait { get; private set; }
        /// <summary>Recarga pendiente del botón 0 (principal), 1 (secundario) o 2 (tercero).</summary>
        public float SlotWait(int slot) => slot == 0 ? PrimaryWait : slot == 1 ? SecondaryWait : TertiaryWait;
        public float DashWait { get; private set; }
        public float PrimaryCooldown => Kit ? Kit.PrimaryCooldown : .38f;
        public float SecondaryCooldown => Kit ? Kit.SecondaryCooldown : 4;
        public float TertiaryCooldown => Kit ? Kit.TertiaryCooldown : 4;
        public float SecondaryRange => Kit ? Kit.SecondaryRange : 6;
        public Vector3 AimPoint { get; private set; }
        public Vector3 AimDirection { get; private set; } = Vector3.forward;
        /// <summary>Punto del suelo donde caería el hechizo secundario (ya limitado al alcance).</summary>
        public Vector3 TargetPoint { get; private set; }
        public bool TargetOutOfRange { get; private set; }
        public bool IsDead => Health <= 0;
        public bool Alive => Health > 0;
        public bool IsDashing => dashTime > 0;
        /// <summary>Invulnerable durante la esquiva y un instante después de terminarla.</summary>
        public bool IsDodging => dodgeTime > 0;
        public float HurtTimer => hurtWait;
        public float LastHurtTime { get; private set; } = -10;
        public float Telegraph => telegraph;
        public Vector3 Velocity => velocity;
        /// <summary>Disparos principales lanzados (para estadísticas y pruebas).</summary>
        public int PrimaryCasts { get; private set; }
        public int SecondaryCasts { get; private set; }
        public int TertiaryCasts { get; private set; }

        /// <summary>Fracción de velocidad perdida por el hielo (0 = normal). No se acumula: se queda la más fuerte.</summary>
        public float SlowAmount { get; private set; }
        public float SlowRemaining { get; private set; }
        public bool IsSlowed => SlowRemaining > 0 && SlowAmount > 0;
        /// <summary>Velocidad máxima ahora mismo (con ralentización). La esquiva no se ralentiza.</summary>
        public float CurrentMaxSpeed => MoveSpeed * (1 - (IsSlowed ? SlowAmount : 0)) * StatusSpeedFactor;
        public int TimesSlowed { get; private set; }

        /// <summary>Sobre un charco congelado: acelera, frena y gira con mucho menos agarre.</summary>
        public bool OnIce { get; private set; }
        /// <summary>Agarre actual (1 = normal). Lo usan la aceleración y el frenado.</summary>
        public float Grip => OnIce ? ElementSettings.Water.AgarreHielo : 1;
        /// <summary>Retroceso que le queda (golpes y empujes del agua).</summary>
        public Vector3 Knockback => knockback;
        public bool IsBeingPushed => pushing;
        public float LastPushTime { get; private set; } = -10;
        public float LastPushStopTime { get; private set; } = -10;
        public int PushesReceived { get; private set; }
        /// <summary>Empujes que terminaron contra una columna, un muro de hielo o el borde de la arena.</summary>
        public int PushesStopped { get; private set; }
        /// <summary>Arrastres recibidos por la corriente de retorno.</summary>
        public int PullsReceived { get; private set; }
        /// <summary>Último movimiento pedido (decide hacia qué lado sale el paso de vendaval).</summary>
        public Vector3 LastMoveInput { get; private set; }
        /// <summary>Pasos de vendaval dados (para las pruebas).</summary>
        public int GustSteps { get; private set; }

        /// <summary>Armadura de escarcha: segundos que le quedan y parte del siguiente golpe que absorbe.</summary>
        public float ArmorRemaining { get; private set; }
        public float ArmorAbsorb { get; private set; }
        public bool HasFrostArmor => ArmorRemaining > 0;
        /// <summary>Armaduras puestas, rotas por un golpe y caducadas sin usarse; daño que absorbió la última.</summary>
        public int ArmorsGranted { get; private set; }
        public int ArmorsBroken { get; private set; }
        public int ArmorsExpired { get; private set; }
        public int LastArmorAbsorbed { get; private set; }
        public event Action<Wizard> Died;

        CharacterController motor;
        Vector3 velocity, knockback, dashDirection;
        float dashTime, dodgeTime, hurtWait, flashTime, recoil, telegraph;
        float primaryPressed = -10, secondaryPressed = -10, tertiaryPressed = -10, dashPressed = -10, nextAfterimage, lastSecondaryWait;
        bool pushing;
        Renderer[] bodyRenderers;
        Transform staffEmber;
        LineRenderer aimLine;
        MeshRenderer rangeRing, footRing, frostRing, teamMark;
        Transform armorShell;
        TrailRenderer dashTrail;

        public CharacterController Motor => motor ? motor : motor = GetComponent<CharacterController>();

        void Awake() { motor = GetComponent<CharacterController>(); }

        void Start()
        {
            CacheRenderers();
            AimDirection = transform.forward;
            if (!Application.isPlaying) return;
            BuildIndicators();
            Fx.Pulse(transform.position + Vector3.up * .04f, Fx.Ring, 2.2f, .5f, WithAlpha(Look.Marker, 0), WithAlpha(Look.Marker, .9f), .35f);
            Fx.Embers(transform.position, Look.Trail, 18, .5f);
        }

        void CacheRenderers()
        {
            if (!Body) return;
            bodyRenderers = Body.GetComponentsInChildren<Renderer>(true);
            // Puede estar dentro de otra pieza (la mano del guardián), no solo directamente en el cuerpo.
            staffEmber = null;
            foreach (var t in Body.GetComponentsInChildren<Transform>(true)) if (t.name == "Ascua del bastón") { staffEmber = t; break; }
        }

        static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

        void BuildIndicators()
        {
            // Línea de apuntado (guía permanente para la persona; aviso de ataque para la IA).
            var line = new GameObject("Guía de disparo · " + name);
            line.transform.SetParent(ArenaWorld.Runtime, false);
            aimLine = line.AddComponent<LineRenderer>();
            aimLine.sharedMaterial = Fx.Solid;
            aimLine.positionCount = 2;
            aimLine.numCapVertices = 2;
            aimLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            aimLine.receiveShadows = false;
            aimLine.enabled = false;
            if (IsLocalPlayer)
            {
                rangeRing = Fx.Flat("Alcance del hechizo", Fx.DashedRing, transform.position, SecondaryRange, WithAlpha(Look.Light, .1f), line.transform);
                if (Kit) Kit.BuildIndicators(this, line.transform);
            }
            footRing = Fx.Flat("Marca del mago", Fx.Ring, transform.position + Vector3.up * .03f, .62f, WithAlpha(Look.Marker, .8f), transform);
            frostRing = Fx.Flat("Escarcha (ralentizado)", Fx.DashedRing, transform.position + Vector3.up * .035f, .78f, Color.clear, transform);
            frostRing.enabled = false;
            // Batalla por equipos: emblema en el suelo que se distingue por la forma (triángulo o cuadrado), no solo por el color.
            if (Look.TeamIndex >= 0)
            {
                bool triangle = Look.TeamIndex == 0;
                teamMark = Fx.Flat("Emblema de equipo " + BattleRoster.TeamTag(Look.TeamIndex), triangle ? Fx.TriangleRing : Fx.SquareRing,
                    transform.position + Vector3.up * .028f, triangle ? 1.3f : 1.05f, WithAlpha(BattleRoster.TeamColors[Look.TeamIndex], .85f), transform);
            }

            dashTrail = gameObject.AddComponent<TrailRenderer>();
            dashTrail.sharedMaterial = Fx.Soft;
            dashTrail.time = .22f;
            dashTrail.widthMultiplier = .9f;
            dashTrail.widthCurve = AnimationCurve.Linear(0, 1, 1, 0);
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Look.Light, 0), new GradientColorKey(Look.Trail, 1) },
                new[] { new GradientAlphaKey(.75f, 0), new GradientAlphaKey(0, 1) });
            dashTrail.colorGradient = gradient;
            dashTrail.emitting = false;
            dashTrail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // ---------- Bucle ----------

        void Update()
        {
            float dt = Time.deltaTime;
            PrimaryWait = Mathf.Max(0, PrimaryWait - dt);
            SecondaryWait = Mathf.Max(0, SecondaryWait - dt);
            TertiaryWait = Mathf.Max(0, TertiaryWait - dt);
            DashWait = Mathf.Max(0, DashWait - dt);
            hurtWait = Mathf.Max(0, hurtWait - dt);
            dodgeTime = Mathf.Max(0, dodgeTime - dt);
            AdvanceStatus(dt);
            if (IsLocalPlayer && lastSecondaryWait > 0 && SecondaryWait <= 0 && !IsDead && CombatActive)
            {
                ArenaAudio.Play(Sfx.Ready, .35f);
                Fx.Pulse(transform.position + Vector3.up * .05f, Fx.Ring, .4f, 1.1f, WithAlpha(Look.Light, .9f), WithAlpha(Look.Light, 0), .3f);
            }
            lastSecondaryWait = SecondaryWait;
            UpdateFeedback(dt);
            if (IsDead) { HideIndicators(); return; }
            if (Time.timeScale == 0) return;
            if (Kit) Kit.Ambient(this, dt);
            var command = Brain && Brain.isActiveAndEnabled ? Brain.Think(this, dt) : default;
            Apply(command, dt);
        }

        /// <summary>Hace avanzar los estados temporales (ralentización). Público para las pruebas.</summary>
        public void AdvanceStatus(float dt)
        {
            AdvanceNewStatus(dt);
            if (ArmorRemaining > 0)
            {
                ArmorRemaining = Mathf.Max(0, ArmorRemaining - dt);
                if (ArmorRemaining <= 0) EndArmor(false);
            }
            if (SlowRemaining <= 0) return;
            SlowRemaining = Mathf.Max(0, SlowRemaining - dt);
            if (SlowRemaining > 0) return;
            SlowAmount = 0;
            if (Application.isPlaying && !IsDead)
                Fx.Pulse(transform.position + Vector3.up * .05f, Fx.Ring, .5f, 1.2f, new Color(.8f, .95f, 1, .7f), new Color(.8f, .95f, 1, 0), .3f);
        }

        /// <summary>Aplica una orden siguiendo las reglas comunes (recargas, memoria de pulsación, bloqueos).</summary>
        public void Apply(WizardCommand command, float dt)
        {
            float now = Time.time;
            if (command.PrimaryPressed) primaryPressed = now;
            if (command.SecondaryPressed) secondaryPressed = now;
            if (command.TertiaryPressed) tertiaryPressed = now;
            if (command.DashPressed) dashPressed = now;
            if (!CombatActive) { primaryPressed = secondaryPressed = tertiaryPressed = dashPressed = -10; command.Telegraph = 0; }
            if (command.HasAim) Aim(command.AimPoint, command.HasTargetPoint ? command.TargetPoint : command.AimPoint);

            Vector3 move = MovementLocked ? Vector3.zero : Vector3.ClampMagnitude(new Vector3(command.Move.x, 0, command.Move.z), 1);
            LastMoveInput = move;
            if (now - dashPressed <= InputBuffer && TryDash(move.sqrMagnitude > .1f ? move : AimDirection)) dashPressed = -10;
            Move(move, dt);
            if ((command.PrimaryHeld || now - primaryPressed <= InputBuffer) && TryPrimary()) primaryPressed = -10;
            if (now - secondaryPressed <= InputBuffer && TrySecondary()) secondaryPressed = -10;
            if (now - tertiaryPressed <= InputBuffer && TryTertiary()) tertiaryPressed = -10;

            if (command.Telegraph > 0 && telegraph <= 0 && !Veiled) ArenaAudio.Play(Sfx.Windup, transform.position, .5f, 0, Look.Pitch);
            telegraph = command.Telegraph;
            UpdateIndicators();
        }

        void Aim(Vector3 aimPoint, Vector3 targetGround)
        {
            AimPoint = aimPoint;
            Vector3 aim = aimPoint - transform.position;
            aim.y = 0;
            // Con el punto casi encima del mago se conserva la dirección anterior para evitar giros bruscos.
            if (aim.sqrMagnitude > .3f * .3f) AimDirection = aim.normalized;
            transform.rotation = Quaternion.LookRotation(AimDirection);
            Vector3 toGround = targetGround - transform.position;
            toGround.y = 0;
            float range = SecondaryRange, min = Kit ? Kit.SecondaryMinRange : 0;
            TargetOutOfRange = toGround.magnitude > range;
            float distance = Mathf.Clamp(toGround.magnitude, min, range);
            Vector3 direction = toGround.sqrMagnitude > .0001f ? toGround.normalized : AimDirection;
            TargetPoint = new Vector3(transform.position.x, 0, transform.position.z) + direction * distance;
        }

        void Move(Vector3 input, float dt)
        {
            bool wasOnIce = OnIce;
            OnIce = WaterPuddle.FrozenAt(transform.position);
            if (OnIce != wasOnIce && Application.isPlaying && !IsDead)
                Fx.Pulse(transform.position + Vector3.up * .04f, Fx.Ring, .3f, .9f, new Color(.85f, .97f, 1, OnIce ? .9f : .5f), new Color(.85f, .97f, 1, 0), .25f);
            Vector3 desired = input * CurrentMaxSpeed;
            // Acelera rápido, frena aún más rápido; cambiar de sentido usa el frenado. Sobre hielo, con menos agarre.
            float rate = (input.sqrMagnitude < .01f || Vector3.Dot(desired, velocity) < 0 ? Deceleration : Acceleration) * Grip;
            velocity = Vector3.MoveTowards(velocity, desired, rate * dt);
            // Si la ralentización llega con el mago ya en marcha, la velocidad baja al nuevo tope enseguida.
            velocity = Vector3.ClampMagnitude(velocity, Mathf.Max(CurrentMaxSpeed, desired.magnitude));
            Vector3 step = velocity;
            if (IsDashing)
            {
                step = dashDirection * DashSpeed;
                dashTime -= dt;
                if (Time.time >= nextAfterimage)
                {
                    nextAfterimage = Time.time + .03f;
                    Fx.Pulse(transform.position + Vector3.up * .03f, Fx.Disc, .5f, .25f, WithAlpha(Look.Hud, .45f), WithAlpha(Look.Trail, 0), .3f);
                    Fx.Embers(transform.position + Vector3.up * .4f, Look.Trail, 2, .2f, .2f, .5f);
                }
                if (dashTime <= 0)
                {
                    // Conserva algo de impulso al terminar para que la esquiva enlace con el movimiento.
                    velocity = dashDirection * CurrentMaxSpeed;
                    if (dashTrail) dashTrail.emitting = false;
                }
            }
            Vector3 push = knockback;
            step += push;
            // Sobre hielo el retroceso frena menos: el empujado resbala más lejos.
            float decay = KnockbackDecay * (OnIce ? ElementSettings.Water.FrenadoEmpujeHielo : 1);
            knockback = Vector3.MoveTowards(knockback, Vector3.zero, decay * dt);
            Vector3 before = transform.position;
            if (Motor.enabled) Motor.Move((step + Vector3.down * 5) * dt);
            if (pushing) CheckPushBlocked(push, step, transform.position - before, dt);
            if (OnIce && Application.isPlaying && (velocity + knockback).sqrMagnitude > 4 && UnityEngine.Random.value < .5f)
                Fx.Sparks(transform.position + Vector3.up * .05f, new Color(.85f, .97f, 1), 1, 1.2f, .07f, .25f, -(velocity + knockback).normalized);
        }

        /// <summary>
        /// Un empuje se detiene en seco si el mago apenas avanza en esa dirección: chocó con una columna,
        /// un muro de hielo o el borde de la arena (también otro mago). No se desliza a lo largo del obstáculo.
        /// </summary>
        void CheckPushBlocked(Vector3 push, Vector3 step, Vector3 moved, float dt)
        {
            if (push.sqrMagnitude < .25f) { pushing = false; return; }
            Vector3 dir = push.normalized;
            // Se comparan velocidades (m/s) y no distancias por fotograma: así funciona igual a 60 que a 3000 fotogramas por segundo.
            float wanted = Vector3.Dot(step, dir), got = dt > 0 ? Vector3.Dot(new Vector3(moved.x, 0, moved.z), dir) / dt : wanted;
            if (wanted < 1f || got >= wanted * .35f) return;
            knockback = Vector3.zero;
            pushing = false;
            PushesStopped++;
            LastPushStopTime = Time.time;
            if (!Application.isPlaying) return;
            Vector3 face = transform.position + Vector3.up * .8f + dir * BodyRadius;
            Fx.Text(transform.position + Vector3.up * 2.2f, "¡CHOCA!", new Color(.75f, .9f, 1), .9f);
            Fx.Sparks(face, new Color(.75f, .9f, 1), 12, 3, .1f, .35f, -dir);
            Fx.Pulse(transform.position + Vector3.up * .05f, Fx.Ring, .3f, 1.1f, new Color(.6f, .85f, 1, .9f), new Color(.6f, .85f, 1, 0), .25f);
            ArenaAudio.Play(Sfx.Bump, transform.position, .8f, .06f);
            ArenaCamera.Shake(.18f);
        }

        /// <summary>
        /// Empuje del agua: el mago retrocede <paramref name="distance"/> metros en suelo normal (más sobre hielo)
        /// en esa dirección. No entra si esquiva, si está caído o fuera del combate.
        /// </summary>
        public bool Push(Vector3 direction, float distance)
        {
            direction.y = 0;
            if (IsDead || IsDodging || !CombatActive || distance <= 0 || direction.sqrMagnitude < .001f) return false;
            // Velocidad inicial que, frenando a KnockbackDecay, recorre justo 'distance' metros.
            knockback = direction.normalized * Mathf.Sqrt(2 * KnockbackDecay * distance);
            pushing = true;
            LastPushTime = Time.time;
            PushesReceived++;
            if (Application.isPlaying)
            {
                Fx.Pulse(transform.position + Vector3.up * .05f, Fx.Ring, .4f, 1.2f, new Color(.4f, .75f, 1, .8f), new Color(.4f, .75f, 1, 0), .3f);
                Fx.Text(transform.position + Vector3.up * 2.6f, "¡EMPUJÓN!", new Color(.5f, .8f, 1), .85f);
            }
            return true;
        }

        /// <summary>
        /// Corriente de retorno: arrastra al mago hacia <paramref name="point"/> hasta <paramref name="distance"/> metros.
        /// Usa el mismo retroceso que el empuje, así que una pared o cobertura lo detiene en seco.
        /// </summary>
        public bool Pull(Vector3 point, float distance)
        {
            Vector3 d = point - transform.position;
            d.y = 0;
            if (IsDead || IsDodging || !CombatActive || distance <= 0 || d.sqrMagnitude < .01f) return false;
            knockback = d.normalized * Mathf.Sqrt(2 * KnockbackDecay * Mathf.Min(distance, d.magnitude));
            pushing = true;
            LastPushTime = Time.time;
            PullsReceived++;
            if (Application.isPlaying)
            {
                Fx.Text(transform.position + Vector3.up * 2.6f, "¡CORRIENTE!", new Color(.5f, .8f, 1), .85f);
                Fx.Pulse(transform.position + Vector3.up * .05f, Fx.Ring, 1.1f, .3f, new Color(.4f, .75f, 1, 0), new Color(.4f, .75f, 1, .8f), .3f);
            }
            return true;
        }

        /// <summary>Paso de vendaval: desplazamiento lateral rápido que respeta los obstáculos (no vuelve intocable, a diferencia de la esquiva).</summary>
        public void Gust(Vector3 direction, float distance)
        {
            direction.y = 0;
            if (IsDead || !CombatActive || direction.sqrMagnitude < .001f) return;
            knockback = direction.normalized * Mathf.Sqrt(2 * KnockbackDecay * distance);
            pushing = false;
            GustSteps++;
            if (!Application.isPlaying) return;
            if (dashTrail) { dashTrail.Clear(); dashTrail.emitting = true; Invoke(nameof(StopTrail), .3f); }
            Fx.Sparks(transform.position + Vector3.up * .6f, Look.Light, 12, 4, .08f, .35f, -direction);
            Fx.Pulse(transform.position + Vector3.up * .04f, Fx.Ring, .3f, 1.2f, WithAlpha(Look.Light, .9f), WithAlpha(Look.Light, 0), .25f);
            ArenaAudio.Play(Sfx.Dash, transform.position, .8f, .06f, Look.Pitch * 1.3f);
        }

        void StopTrail() { if (dashTrail && !IsDashing) dashTrail.emitting = false; }

        /// <summary>Armadura de escarcha: durante unos instantes, el siguiente golpe solo hace parte del daño y la rompe.</summary>
        public void GrantFrostArmor(float duration, float absorb)
        {
            if (IsDead || duration <= 0) return;
            ArmorRemaining = duration;
            ArmorAbsorb = Mathf.Clamp01(absorb);
            ArmorsGranted++;
            if (!Application.isPlaying) return;
            if (!armorShell) BuildArmorShell();
            armorShell.gameObject.SetActive(true);
            Fx.Text(transform.position + Vector3.up * 2.5f, "¡ESCARCHA!", new Color(.75f, .95f, 1), .9f);
            Fx.Pulse(transform.position + Vector3.up * .8f, Fx.Ring, 1.4f, .7f, new Color(.8f, .97f, 1, 0), new Color(.8f, .97f, 1, .9f), .2f, true);
            ArenaAudio.Play(Sfx.Freeze, transform.position, .8f, .04f);
        }

        void BuildArmorShell()
        {
            armorShell = new GameObject("Armadura de escarcha").transform;
            armorShell.SetParent(transform, false);
            var material = ArenaWorld.IceCrystal ? ArenaWorld.IceCrystal : ArenaWorld.Teal;
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60 * Mathf.Deg2Rad;
                var shard = ArenaWorld.Shape("Placa de escarcha", PrimitiveType.Cube, new Vector3(Mathf.Cos(a) * .52f, .55f + (i % 2) * .55f, Mathf.Sin(a) * .52f), new Vector3(.12f, .42f, .26f), material, armorShell, false);
                shard.transform.localRotation = Quaternion.Euler(0, -i * 60, 12);
                shard.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            armorShell.gameObject.AddComponent<Spinner>().Speed = 90;
        }

        void EndArmor(bool broken)
        {
            ArmorRemaining = 0;
            if (armorShell) armorShell.gameObject.SetActive(false);
            if (broken) ArmorsBroken++; else ArmorsExpired++;
            if (!Application.isPlaying || IsDead) return;
            Vector3 p = transform.position + Vector3.up * 1f;
            if (broken)
            {
                Fx.Text(p + Vector3.up * 1.4f, "¡ESCARCHA ROTA!", new Color(.75f, .95f, 1), .9f);
                Fx.Sparks(p, new Color(.8f, .97f, 1), 16, 4.5f, .09f, .4f);
                ArenaAudio.Play(Sfx.WallShatter, transform.position, .7f, .05f, 1.3f);
            }
            else
            {
                Fx.Text(p + Vector3.up * 1.4f, "escarcha fundida", new Color(.65f, .8f, .9f), .7f);
                Fx.Sparks(p, new Color(.8f, .97f, 1), 6, 1.2f, .07f, .5f, Vector3.down);
                ArenaAudio.Play(Sfx.WallFade, transform.position, .5f, .05f, 1.4f);
            }
        }

        // ---------- Acciones (mismas reglas para cualquier controlador y elemento) ----------

        public bool TryDash(Vector3 direction)
        {
            if (!CombatActive || IsDead || DashWait > 0 || IsDashing || !StatusAllowsDash()) return false;
            BeginDash(direction);
            return true;
        }

        /// <summary>Inicia la esquiva sin comprobar la recarga (también lo usan las pruebas).</summary>
        public void BeginDash(Vector3 direction)
        {
            direction.y = 0;
            dashDirection = direction.sqrMagnitude > .001f ? direction.normalized : transform.forward;
            dashTime = DashDuration;
            dodgeTime = DashDuration + DashGrace;
            DashWait = DashCooldown;
            OnDodgeStatus();
            if (dashTrail) { dashTrail.Clear(); dashTrail.emitting = true; }
            Fx.Sparks(transform.position + Vector3.up * .3f, Look.Trail, 10, 3.5f, .16f, .35f, -dashDirection);
            Fx.Pulse(transform.position + Vector3.up * .04f, Fx.Ring, .3f, 1.1f, WithAlpha(Look.Light, .9f), WithAlpha(Look.Trail, 0), .25f);
            ArenaAudio.Play(Sfx.Dash, transform.position, .8f, .08f, Look.Pitch);
        }

        /// <summary>Disparo principal del elemento (bola de fuego o esquirla de hielo).</summary>
        public bool TryPrimary()
        {
            if (!CombatActive || IsDead || PrimaryWait > 0 || !Kit) return false;
            // Sale desde el centro del mago y avanza hasta la mano en el mismo fotograma.
            Vector3 origin = transform.position + Vector3.up * ArenaWorld.ShotHeight;
            if (!CastWithRecord(0, origin)) return false;
            PrimaryWait = PrimaryCooldown;
            PrimaryCasts++;
            OnCast(0);
            recoil = 1;
            return true;
        }

        /// <summary>Hechizo secundario del elemento (sello o muro) en <see cref="TargetPoint"/>.</summary>
        public bool TrySecondary()
        {
            if (!CombatActive || IsDead || SecondaryWait > 0 || !Kit) return false;
            if (!CastWithRecord(1, transform.position + Vector3.up * ArenaWorld.ShotHeight)) return false;
            SecondaryWait = SecondaryCooldown;
            SecondaryCasts++;
            OnCast(1);
            return true;
        }

        /// <summary>Tercer hechizo equipado (E en el teclado, RB en el mando).</summary>
        public bool TryTertiary()
        {
            if (!CombatActive || IsDead || TertiaryWait > 0 || !Kit) return false;
            if (!CastWithRecord(2, transform.position + Vector3.up * ArenaWorld.ShotHeight)) return false;
            TertiaryWait = TertiaryCooldown;
            TertiaryCasts++;
            OnCast(2);
            return true;
        }

        /// <summary>Lanza con su registro (resultados del duelo): todo lo que nazca del lanzamiento recordará de quién es.</summary>
        bool CastWithRecord(int slot, Vector3 origin)
        {
            var record = CastLedger.Begin(this, slot);
            bool ok;
            using (CastLedger.As(record)) ok = Kit.CastSlot(slot, this, origin, AimDirection, TargetPoint);
            if (!ok) CastLedger.Discard(record);
            return ok;
        }

        /// <summary>Lanza el hechizo de un botón (0, 1 o 2) con las reglas de siempre.</summary>
        public bool TrySlot(int slot) => slot == 0 ? TryPrimary() : slot == 1 ? TrySecondary() : TryTertiary();

        /// <summary>Reduce la recarga del botón donde va un hechizo (por ejemplo, si el muro no pudo alzarse).</summary>
        public void ShortenWait(SpellId id, float max)
        {
            int slot = Kit ? Kit.SlotOf(id) : -1;
            if (slot == 0) PrimaryWait = Mathf.Min(PrimaryWait, max);
            else if (slot == 1) SecondaryWait = Mathf.Min(SecondaryWait, max);
            else if (slot == 2) TertiaryWait = Mathf.Min(TertiaryWait, max);
        }

        /// <summary>Compatibilidad: reduce la recarga del muro de hielo (esté en el botón que esté).</summary>
        public void ShortenSecondaryWait(float max) => ShortenWait(SpellId.IceWall, max);

        /// <summary>Pone el punto del hechizo secundario a mano (pruebas).</summary>
        public void SetTarget(Vector3 groundPoint) => Aim(groundPoint + Vector3.up * ArenaWorld.ShotHeight, groundPoint);

        // ---------- Indicadores ----------

        void UpdateIndicators()
        {
            if (!aimLine) return;
            Vector3 start = transform.position + Vector3.up * ArenaWorld.ShotHeight + AimDirection * .45f;
            float length = IsLocalPlayer ? 9 : 12;
            if (Physics.SphereCast(start, MagicProjectile.Radius * .6f, AimDirection, out var hit, length, ~0, QueryTriggerInteraction.Ignore)
                && hit.collider.GetComponentInParent<Wizard>() != this)
                length = hit.distance;
            // Dentro de un velo de sombras de su bando, la preparación no se ve (la persona conserva una guía muy tenue).
            bool veiled = Veiled;
            bool show = IsLocalPlayer ? CombatActive : telegraph > 0 && !veiled;
            aimLine.enabled = show;
            if (show)
            {
                aimLine.SetPosition(0, start);
                aimLine.SetPosition(1, start + AimDirection * length);
                var gradient = new Gradient();
                if (IsLocalPlayer)
                {
                    float ready = (PrimaryWait <= 0 ? 1 : .45f) * (veiled ? .25f : 1);
                    aimLine.widthCurve = AnimationCurve.Linear(0, .16f, 1, .05f);
                    gradient.SetKeys(new[] { new GradientColorKey(Look.Light, 0), new GradientColorKey(Look.Trail, 1) },
                        new[] { new GradientAlphaKey(.75f * ready, 0), new GradientAlphaKey(.4f * ready, .6f), new GradientAlphaKey(0, 1) });
                }
                else
                {
                    // Aviso del rival: la línea se ensancha y parpadea justo antes de disparar.
                    float blink = telegraph > .65f ? (Mathf.Sin(Time.time * 60) > 0 ? 1 : .5f) : 1;
                    float width = Mathf.Lerp(.08f, .3f, telegraph);
                    aimLine.widthCurve = AnimationCurve.Linear(0, width, 1, width * .5f);
                    gradient.SetKeys(new[] { new GradientColorKey(Look.Light, 0), new GradientColorKey(Look.Hud, 1) },
                        new[] { new GradientAlphaKey(Mathf.Lerp(.35f, .95f, telegraph) * blink, 0), new GradientAlphaKey(.5f * blink, .7f), new GradientAlphaKey(0, 1) });
                }
                aimLine.colorGradient = gradient;
            }

            if (!rangeRing) return;
            bool guides = CombatActive;
            rangeRing.enabled = guides;
            if (Kit) Kit.UpdateIndicators(this, guides);
            if (Kit) Kit.UpdateGuides(this, guides);
            if (!guides) return;
            rangeRing.transform.position = transform.position + Vector3.up * .025f;
            rangeRing.transform.localScale = new Vector3(SecondaryRange, 1, SecondaryRange);
            rangeRing.transform.Rotate(0, Time.deltaTime * 12, 0);
            // El anillo de alcance solo se resalta si el hechizo está listo y el puntero queda fuera de alcance.
            Fx.SetColor(rangeRing, WithAlpha(Look.Light, TargetOutOfRange && SecondaryWait <= 0 ? .22f : .07f));
        }

        void HideIndicators()
        {
            if (aimLine) aimLine.enabled = false;
            if (rangeRing) rangeRing.enabled = false;
            if (Kit) Kit.HideIndicators();
            if (Kit) Kit.HideGuides();
            if (footRing) footRing.enabled = false;
            if (frostRing) frostRing.enabled = false;
            if (teamMark) teamMark.enabled = false;
        }

        void UpdateFeedback(float dt)
        {
            if (!Body || IsDead) return;
            flashTime = Mathf.Max(0, flashTime - dt);
            recoil = Mathf.Max(0, recoil - dt * 9);
            float bob = Mathf.Sin(Time.time * 14) * .03f * (velocity.magnitude / MoveSpeed);
            float stretch = IsDashing ? .12f : 0;
            Body.localScale = new Vector3(1 - stretch * .5f + recoil * .05f, 1 + bob - stretch * .3f - recoil * .06f, 1 + stretch);
            Body.localPosition = new Vector3(0, Mathf.Abs(bob) * .6f, -recoil * .08f);
            // Inclinación hacia donde se mueve para que el desplazamiento se note más.
            Vector3 local = transform.InverseTransformDirection(velocity / MoveSpeed);
            Body.localRotation = Quaternion.Euler(local.z * 8, 0, -local.x * 8);
            // Parpadeo durante la protección tras un golpe; destello rojo justo al recibirlo.
            bool visible = hurtWait <= 0 || flashTime > 0 || Mathf.Repeat(hurtWait, .1f) > .04f;
            if (bodyRenderers != null)
                foreach (var r in bodyRenderers) if (r) r.enabled = visible;
            Fx.Tint(bodyRenderers, flashTime > 0 ? new Color(1, .35f, .3f) : IsDodging ? Look.Light : (Color?)null);
            // El ascua del bastón crece mientras el mago avisa de un ataque.
            UpdateStatusVisuals(dt);
            if (staffEmber) staffEmber.localScale = Vector3.one * (.24f + (Veiled ? 0 : telegraph) * .22f) * (1 + (Mathf.PerlinNoise(Time.time * 6, Team) - .5f) * .2f);
            if (telegraph > 0 && !Veiled && UnityEngine.Random.value < .3f && staffEmber) Fx.Embers(staffEmber.position, Look.Trail, 1, .05f, .16f, .35f);
            if (footRing) Fx.SetColor(footRing, IsDodging ? WithAlpha(Look.Light, 1) : WithAlpha(Look.Marker, CombatActive ? .8f : .45f));
            // El emblema no gira con el mago: el triángulo apunta siempre hacia arriba en pantalla y el cuadrado queda recto.
            if (teamMark) teamMark.transform.rotation = Quaternion.Euler(0, Look.TeamIndex == 0 ? -90 : 45, 0);
            // Ralentizado: anillo de escarcha bajo los pies y copos que caen.
            if (frostRing)
            {
                frostRing.enabled = IsSlowed;
                if (IsSlowed)
                {
                    frostRing.transform.Rotate(0, -dt * 90, 0);
                    Fx.SetColor(frostRing, new Color(.7f, .92f, 1, .5f + .4f * Mathf.Clamp01(SlowRemaining * 2)));
                    if (UnityEngine.Random.value < .35f) Fx.Sparks(transform.position + Vector3.up * 1.2f, new Color(.8f, .95f, 1), 1, .6f, .08f, .5f, Vector3.down);
                }
            }
        }

        // ---------- Daño y estados ----------

        public bool TakeDamage(int damage) => TakeDamage(damage, Vector3.zero, Teams.Neutral);
        public bool TakeDamage(int damage, Vector3 direction) => TakeDamage(damage, direction, Teams.Neutral);

        public bool TakeDamage(int damage, Vector3 direction, int sourceTeam)
        {
            if (sourceTeam == Team) return false;
            if (IsDead || IsDodging || hurtWait > 0 || !CombatActive) return false;
            damage = StatusModifyDamage(damage, sourceTeam, out bool bubbled);
            if (bubbled) return false;
            if (ArmorRemaining > 0)
            {
                // La armadura de escarcha absorbe parte de este golpe y se rompe.
                int absorbed = Mathf.RoundToInt(damage * ArmorAbsorb);
                LastArmorAbsorbed = absorbed;
                damage -= absorbed;
                EndArmor(true);
            }
            int before = Health;
            Health = Mathf.Max(0, Health - damage);
            CastLedger.Damage(this, before - Health);
            hurtWait = HurtProtection;
            flashTime = .12f;
            LastHurtTime = Time.time;
            direction.y = 0;
            if (direction.sqrMagnitude > .001f) knockback = direction.normalized * 7;
            Vector3 chest = transform.position + Vector3.up;
            Fx.Text(chest + Vector3.up * .8f, "-" + damage, IsLocalPlayer ? new Color(1, .35f, .3f) : Color.Lerp(Look.Hud, Color.white, .3f), 1.15f);
            Fx.Sparks(chest, IsLocalPlayer ? Fx.Danger : Look.Trail, 14, 5, .16f, .4f, direction);
            Fx.Flash(chest, new Color(1, .3f, .3f, .8f), 1.1f, .15f);
            ArenaAudio.Play(IsLocalPlayer ? Sfx.Hurt : Sfx.HitTarget, transform.position, .9f, .05f, Look.Pitch);
            ArenaCamera.Shake(IsLocalPlayer ? .35f : .15f);
            if (IsDead) Die();
            return true;
        }

        /// <summary>
        /// Ralentiza al mago. Las ralentizaciones no se suman: se queda la más fuerte (con un tope) y la
        /// duración se renueva sin acumularse.
        /// </summary>
        public void ApplySlow(float amount, float duration)
        {
            if (IsDead || amount <= 0 || duration <= 0) return;
            float cap = ElementSettings.Ice.RalentizacionMaxima;
            bool fresh = !IsSlowed;
            SlowAmount = Mathf.Min(cap, Mathf.Max(IsSlowed ? SlowAmount : 0, amount));
            SlowRemaining = Mathf.Max(SlowRemaining, duration);
            TimesSlowed++;
            if (!fresh || !Application.isPlaying) return;
            Fx.Text(transform.position + Vector3.up * 2.4f, "¡LENTO!", new Color(.7f, .92f, 1), .95f);
            Fx.Pulse(transform.position + Vector3.up * .05f, Fx.Ring, 1.2f, .5f, new Color(.8f, .95f, 1, 0), new Color(.8f, .95f, 1, .9f), .2f);
            ArenaAudio.Play(Sfx.Slowed, transform.position, .6f, .04f);
        }

        void Die()
        {
            if (Body) Body.gameObject.SetActive(false);
            // El caído no estorba a los que siguen peleando (en la batalla la ronda continúa).
            Motor.enabled = false;
            velocity = knockback = Vector3.zero;
            pushing = OnIce = false;
            if (dashTrail) dashTrail.emitting = false;
            telegraph = 0;
            SlowAmount = SlowRemaining = 0;
            ArmorRemaining = 0;
            if (armorShell) armorShell.gameObject.SetActive(false);
            ClearNewStatus();
            HideIndicators();
            Vector3 p = transform.position;
            Fx.Sparks(p + Vector3.up * .8f, Look.Trail, 40, 7, .22f, .7f, Vector3.up);
            Fx.Embers(p, new Color(.35f, .3f, .3f), 25, .6f, .45f, 1.6f);
            Fx.Pulse(p + Vector3.up * .04f, Fx.Ring, .4f, 3, WithAlpha(Look.Hud, 1), WithAlpha(Look.Trail, 0), .5f);
            ArenaAudio.Play(Sfx.Death, p, 1, 0, Look.Pitch);
            ArenaCamera.Shake(.7f);
            Died?.Invoke(this);
        }

        // ---------- Rondas ----------

        public void Teleport(Vector3 position)
        {
            bool was = Motor.enabled;
            Motor.enabled = false;
            transform.position = position;
            Motor.enabled = was;
        }

        /// <summary>Deja al mago como al empezar una ronda: vida, recargas y estados a cero, en su posición inicial.</summary>
        public void ResetForRound(Vector3 position, Vector3 facing)
        {
            Health = MaxHealth;
            PrimaryWait = SecondaryWait = TertiaryWait = DashWait = 0;
            dashTime = dodgeTime = hurtWait = flashTime = recoil = telegraph = 0;
            SlowAmount = SlowRemaining = 0;
            velocity = knockback = Vector3.zero;
            pushing = OnIce = false;
            ArmorRemaining = 0;
            if (armorShell) armorShell.gameObject.SetActive(false);
            ClearNewStatus();
            LastMoveInput = Vector3.zero;
            LastPushTime = LastPushStopTime = -10;
            primaryPressed = secondaryPressed = tertiaryPressed = dashPressed = -10;
            lastSecondaryWait = 0;
            LastHurtTime = -10;
            Motor.enabled = true;
            Teleport(position);
            facing.y = 0;
            AimDirection = facing.sqrMagnitude > .001f ? facing.normalized : Vector3.forward;
            transform.rotation = Quaternion.LookRotation(AimDirection);
            AimPoint = position + AimDirection * 5 + Vector3.up * ArenaWorld.ShotHeight;
            TargetPoint = position + AimDirection * 3;
            if (Body)
            {
                Body.gameObject.SetActive(true);
                Body.localScale = Vector3.one;
                Body.localPosition = Vector3.zero;
                Body.localRotation = Quaternion.identity;
            }
            if (bodyRenderers == null) CacheRenderers();
            if (bodyRenderers != null) foreach (var r in bodyRenderers) if (r) r.enabled = true;
            Fx.Tint(bodyRenderers, null);
            if (dashTrail) { dashTrail.emitting = false; dashTrail.Clear(); }
            if (footRing) footRing.enabled = true;
            if (teamMark) teamMark.enabled = true;
            if (frostRing) frostRing.enabled = false;
            if (Brain) Brain.ResetBrain();
        }
    }
}
