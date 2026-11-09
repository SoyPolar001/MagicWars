using UnityEngine;

namespace MagicWars
{
    public sealed class PracticeTarget : MonoBehaviour, IDamageable
    {
        /// <summary>Muñecos y centinelas presentes (los ataques de área y de línea los alcanzan como a un rival).</summary>
        public static readonly System.Collections.Generic.List<PracticeTarget> All = new System.Collections.Generic.List<PracticeTarget>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); }
        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }
        /// <summary>Pruebas: vuelve a la vida completa (si está vivo).</summary>
        public void Restore() { if (Alive) Health = MaxHealth; }
        public const int MaxHealth = 100;
        public const float RespawnTime = 3f, ChargeTime = .7f, SightRange = 10f;
        public bool Hostile;
        /// <summary>Ejercicios (Grimorio y Academia): dispara a <see cref="AimAt"/> (o a quien juega) a ritmo fijo, aunque no lo vea.</summary>
        public bool Drill;
        public Wizard AimAt;
        public float Interval = 2.5f, FirstDelay = 2;
        /// <summary>Deja de disparar (desafío resuelto o apertura tras un desvío).</summary>
        public bool Hold;
        public int ShotsFired { get; private set; }
        public Transform Visual;
        public Transform Core;
        public int Health { get; private set; } = MaxHealth;
        public bool Alive => Health > 0;
        public int Team => Teams.Practice;
        public float ShotCharge => charge;
        public float RespawnRemaining => Alive ? 0 : respawn;
        public float LastHitTime { get; private set; } = -10;
        float respawn, charge, shotDelay = 2, flash, punch, popIn = 1, popOut;
        Vector3 shotDirection, punchDirection;
        Renderer[] renderers;
        LineRenderer warning;
        MeshRenderer respawnRing, respawnFill;
        bool dying;

        void Start()
        {
            if (Visual) renderers = Visual.GetComponentsInChildren<Renderer>(true);
            if (!Application.isPlaying) return;
            if (Drill) shotDelay = FirstDelay;
            if (Hostile)
            {
                var obj = new GameObject("Aviso de disparo");
                obj.transform.SetParent(transform, false);
                warning = obj.AddComponent<LineRenderer>();
                warning.sharedMaterial = Fx.Solid;
                warning.positionCount = 2;
                warning.numCapVertices = 2;
                warning.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                warning.enabled = false;
            }
        }

        public bool TakeDamage(int damage) => TakeDamage(damage, Vector3.zero, Teams.Neutral);
        public bool TakeDamage(int damage, Vector3 direction) => TakeDamage(damage, direction, Teams.Neutral);

        public bool TakeDamage(int damage, Vector3 direction, int sourceTeam)
        {
            if (!Alive || sourceTeam == Team) return false;
            Health = Mathf.Max(0, Health - damage);
            LastHitTime = Time.time;
            flash = .1f;
            punch = 1;
            direction.y = 0;
            punchDirection = direction.sqrMagnitude > .001f ? direction.normalized : Vector3.zero;
            Fx.Text(transform.position + Vector3.up * 2.4f, damage.ToString(), damage >= 50 ? new Color(1, .6f, .15f) : new Color(1, .9f, .6f), damage >= 50 ? 1.35f : 1);
            if (!Alive)
            {
                respawn = RespawnTime;
                charge = 0;
                GetComponent<Collider>().enabled = false;
                if (warning) warning.enabled = false;
                if (Application.isPlaying)
                {
                    dying = true;
                    popOut = 0;
                    if (ArenaWorld.Session) ArenaWorld.Session.RegisterHit(this);
                    Defeated();
                }
                else if (Visual) Visual.gameObject.SetActive(false);
            }
            return true;
        }

        void Defeated()
        {
            Vector3 p = transform.position;
            Color color = Hostile ? Fx.Danger : Fx.Spirit;
            Fx.Sparks(p + Vector3.up * 1.1f, color, 26, 6.5f, .2f, .6f, Vector3.up);
            Fx.Sparks(p + Vector3.up * .9f, Fx.Ember, 14, 4.5f, .16f, .5f);
            Fx.Embers(p, new Color(.4f, .38f, .38f), 12, .5f, .4f, 1.2f);
            Fx.Pulse(p + Vector3.up * .05f, Fx.Ring, .3f, 2.4f, new Color(color.r, color.g, color.b, 1), new Color(color.r, color.g, color.b, 0), .45f);
            Fx.Flash(p + Vector3.up * 1, new Color(1, 1, 1, .9f), 1.5f, .15f);
            Fx.Text(p + Vector3.up * 3, "¡ABATIDO! +1", new Color(1, .82f, .4f), 1.25f);
            ArenaAudio.Play(Sfx.Defeat, p, .9f, .05f);
            ArenaCamera.Shake(.25f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (!Alive)
            {
                UpdateDeath(dt);
                return;
            }
            UpdateFeedback(dt);
            if (!Hostile) return;
            var player = AimAt ? AimAt : ArenaWorld.Player;
            bool live = !ArenaWorld.Session || ArenaWorld.Session.CombatLive;
            if (!player || player.IsDead || !live || Hold) { CancelCharge(); return; }
            Vector3 offset = player.transform.position - transform.position;
            offset.y = 0;
            if (charge > 0)
            {
                charge -= dt;
                Face(shotDirection, dt * 20);
                ShowWarning();
                if (charge <= 0)
                {
                    if (warning) warning.enabled = false;
                    Vector3 origin = transform.position + Vector3.up * ArenaWorld.ShotHeight;
                    MagicProjectile.Launch(ProjectileKind.SentinelShot, origin, shotDirection, Team, GetComponent<Collider>(), .8f, WizardLook.Sentinel);
                    Fx.Flash(origin + shotDirection * .8f, new Color(1, .4f, .45f, .9f), .7f, .12f);
                    ArenaAudio.Play(Sfx.SentinelShot, transform.position, .6f, .05f);
                    shotDelay = Drill ? Interval : 2.5f;
                    ShotsFired++;
                }
                return;
            }
            if (offset.sqrMagnitude > .01f) Face(offset.normalized, dt * 4);
            shotDelay -= dt;
            if (Drill)
            {
                // Ejercicio: dispara con su aviso a ritmo fijo, aunque haya una cobertura en medio (el pilar o el espejo deben recibirlo).
                if (shotDelay > 0) return;
                shotDirection = offset.sqrMagnitude > .01f ? offset.normalized : Vector3.back;
                charge = ChargeTime;
                ArenaAudio.Play(Sfx.SentinelCharge, transform.position, .55f, 0);
                return;
            }
            if (shotDelay > 0 || offset.magnitude > SightRange) return;
            Vector3 eye = transform.position + Vector3.up * ArenaWorld.ShotHeight;
            if (Physics.Raycast(eye, offset.normalized, out var hit, SightRange, ~0, QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<Wizard>())
            {
                shotDirection = offset.normalized;
                charge = ChargeTime;
                ArenaAudio.Play(Sfx.SentinelCharge, transform.position, .55f, 0);
            }
        }

        void CancelCharge()
        {
            charge = 0;
            if (warning) warning.enabled = false;
        }

        /// <summary>El ojo rojo del centinela (que está en -Z) mira hacia el jugador.</summary>
        void Face(Vector3 direction, float speed)
        {
            if (!Visual || direction.sqrMagnitude < .001f) return;
            Visual.rotation = Quaternion.Slerp(Visual.rotation, Quaternion.LookRotation(-direction), Mathf.Clamp01(speed));
        }

        void ShowWarning()
        {
            if (!warning) return;
            float progress = 1 - charge / ChargeTime;
            Vector3 start = transform.position + Vector3.up * .06f + shotDirection * .6f;
            float length = SightRange;
            if (Physics.Raycast(transform.position + Vector3.up * ArenaWorld.ShotHeight + shotDirection * .6f, shotDirection, out var hit, SightRange, ~0, QueryTriggerInteraction.Ignore)
                && !hit.collider.GetComponentInParent<Wizard>())
                length = hit.distance;
            warning.enabled = true;
            warning.SetPosition(0, start);
            warning.SetPosition(1, start + shotDirection * length);
            float blink = progress > .55f ? (Mathf.Sin(Time.time * 60) > 0 ? 1 : .4f) : 1;
            warning.widthMultiplier = Mathf.Lerp(.08f, .32f, progress);
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(new Color(1, .3f, .35f), 0), new GradientColorKey(Fx.Danger, 1) },
                new[] { new GradientAlphaKey(Mathf.Lerp(.35f, .85f, progress) * blink, 0), new GradientAlphaKey(0, 1) });
            warning.colorGradient = gradient;
            if (Core) Core.localScale = Vector3.one * (.3f + progress * .14f * blink);
        }

        void UpdateFeedback(float dt)
        {
            flash = Mathf.Max(0, flash - dt);
            punch = Mathf.Max(0, punch - dt * 6);
            popIn = Mathf.Min(1, popIn + dt * 4);
            if (!Visual) return;
            // Aparece con un pequeño rebote; al recibir golpes se aplasta y se inclina.
            float appear = popIn < 1 ? Mathf.Sin(popIn * Mathf.PI * .75f) / Mathf.Sin(Mathf.PI * .75f) : 1;
            float squash = Mathf.Sin(punch * Mathf.PI) * .18f;
            Visual.localScale = new Vector3((1 + squash) * appear, (1 - squash) * appear, (1 + squash) * appear);
            Visual.localPosition = punchDirection * punch * .12f;
            if (Core && charge <= 0) Core.localScale = Vector3.one * .3f;
            Fx.Tint(renderers, flash > 0 ? Color.white : (Color?)null);
        }

        void UpdateDeath(float dt)
        {
            respawn -= dt;
            if (dying && Visual)
            {
                // Se infla un instante y desaparece.
                popOut += dt / .16f;
                float scale = popOut < .35f ? 1 + popOut * .5f : Mathf.Lerp(1.17f, 0, (popOut - .35f) / .65f);
                Visual.localScale = Vector3.one * Mathf.Max(0, scale);
                Fx.Tint(renderers, Color.white);
                if (popOut >= 1) { dying = false; Visual.gameObject.SetActive(false); Fx.Tint(renderers, null); }
            }
            if (Application.isPlaying) RespawnMarker();
            if (respawn > 0) return;
            Health = MaxHealth;
            shotDelay = Drill ? Interval : 2;
            popIn = 0;
            dying = false;
            GetComponent<Collider>().enabled = true;
            if (Visual) { Visual.gameObject.SetActive(true); Visual.localScale = Vector3.zero; }
            Fx.Tint(renderers, null);
            if (respawnRing) respawnRing.enabled = respawnFill.enabled = false;
            Color color = Hostile ? Fx.Danger : Fx.Spirit;
            Fx.Pulse(transform.position + Vector3.up * .05f, Fx.Ring, .4f, 1.6f, new Color(color.r, color.g, color.b, 1), new Color(color.r, color.g, color.b, 0), .4f);
            Fx.Sparks(transform.position + Vector3.up * .3f, color, 14, 3, .14f, .5f, Vector3.up);
            ArenaAudio.Play(Sfx.Respawn, transform.position, .45f, .02f);
        }

        /// <summary>Marca en el suelo dónde y cuándo volverá a aparecer el objetivo.</summary>
        void RespawnMarker()
        {
            if (!respawnRing)
            {
                Vector3 p = transform.position + Vector3.up * .04f;
                respawnRing = Fx.Flat("Reaparición", Fx.DashedRing, p, .75f, Color.clear, transform);
                respawnFill = Fx.Flat("Reaparición (carga)", Fx.Disc, p + Vector3.up * .002f, .01f, Color.clear, transform);
            }
            Color color = Hostile ? Fx.Danger : Fx.Spirit;
            float progress = 1 - Mathf.Clamp01(respawn / RespawnTime);
            bool show = progress > .15f;
            respawnRing.enabled = respawnFill.enabled = show;
            respawnRing.transform.Rotate(0, Time.deltaTime * 90, 0);
            respawnFill.transform.localScale = new Vector3(.75f * progress, 1, .75f * progress);
            Fx.SetColor(respawnRing, new Color(color.r, color.g, color.b, .7f));
            Fx.SetColor(respawnFill, new Color(color.r, color.g, color.b, .3f));
        }
    }
}
