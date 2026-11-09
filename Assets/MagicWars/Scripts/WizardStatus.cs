using System.Collections.Generic;
using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Estados temporales de los hechizos de la ampliación a 40 (burbuja, coraza, raíces, espina, marca, curación).
    /// Todos tienen una duración limitada y se borran al caer o al empezar otra ronda.
    /// </summary>
    public sealed partial class Wizard
    {
        // ---------- Burbuja guardiana ----------
        /// <summary>Burbuja: bloquea por completo el siguiente golpe y estalla empujando a los rivales cercanos.</summary>
        public float BubbleRemaining { get; private set; }
        public bool HasBubble => BubbleRemaining > 0;
        public int BubblesPopped { get; private set; }
        int bubbleTeam;
        WizardLook bubbleLook;

        // ---------- Coraza pétrea ----------
        /// <summary>Coraza: reduce todo el daño, pero ralentiza; esquivar la rompe.</summary>
        public float CarapaceRemaining { get; private set; }
        public bool HasCarapace => CarapaceRemaining > 0;
        public int CarapacesBroken { get; private set; }
        public int LastCarapaceBlocked { get; private set; }

        // ---------- Raíces ----------
        /// <summary>Raíces: no puede moverse ni esquivar (puede lanzar). Después queda un rato inmune a nuevas raíces.</summary>
        public float RootRemaining { get; private set; }
        public bool IsRooted => RootRemaining > 0;
        public float RootImmunity { get; private set; }
        public int TimesRooted { get; private set; }

        // ---------- Espina ----------
        /// <summary>Espina clavada: hace un segundo daño leve al acabar la cuenta, salvo que el mago esquive antes.</summary>
        public float ThornRemaining { get; private set; }
        public bool HasThorn => ThornRemaining > 0;
        public int ThornsBurst { get; private set; }
        public int ThornsShed { get; private set; }
        int thornDamage, thornTeam;
        CastRecord thornRecord;

        // ---------- Marca de penumbra ----------
        /// <summary>Marca: el siguiente golpe de su bando contra este mago hace daño extra y la consume.</summary>
        public float MarkRemaining { get; private set; }
        public bool IsMarked => MarkRemaining > 0;
        public int MarksConsumed { get; private set; }
        public int MarkTeam { get; private set; } = Teams.Neutral;
        int markBonus;

        /// <summary>Vida curada en total (flor vital); la curación nunca supera la vida máxima.</summary>
        public int HealedTotal { get; private set; }

        /// <summary>Dentro de un velo de sombras de su bando: su preparación (línea de aviso, brillo del bastón) no se ve.</summary>
        public bool Veiled => ShadowVeil.Covers(this);

        /// <summary>Momento del último lanzamiento (el señuelo imita el gesto).</summary>
        public float LastCastTime { get; private set; } = -10;
        public int TotalCasts => PrimaryCasts + SecondaryCasts + TertiaryCasts;

        Transform bubbleShell, carapaceShell, rootShell, thornMark, markSigil;

        /// <summary>Velocidad: la coraza ralentiza y las raíces sujetan.</summary>
        float StatusSpeedFactor => IsRooted ? 0 : HasCarapace ? 1 - ElementSettings.Earth.RalentizacionCoraza : 1;

        bool StatusAllowsDash() => !IsRooted;

        public void GrantBubble(float duration, Wizard caster)
        {
            if (IsDead || duration <= 0) return;
            BubbleRemaining = duration;
            bubbleTeam = caster ? caster.Team : Team;
            bubbleLook = caster ? caster.Look : Look;
            if (!Application.isPlaying) return;
            if (!bubbleShell) bubbleShell = Shell("Burbuja guardiana", t =>
            {
                var s = ArenaWorld.Shape("Burbuja", PrimitiveType.Sphere, new Vector3(0, .9f, 0), new Vector3(1.35f, 1.75f, 1.35f), ArenaWorld.WaterOrb ? ArenaWorld.WaterOrb : ArenaWorld.Teal, t, false);
                SetAlpha(s, .28f);
            });
            bubbleShell.gameObject.SetActive(true);
            Fx.Text(transform.position + Vector3.up * 2.5f, "¡BURBUJA!", new Color(.6f, .88f, 1), .9f);
            Fx.Pulse(transform.position + Vector3.up * .9f, Fx.Ring, 1.4f, .8f, new Color(.6f, .88f, 1, 0), new Color(.6f, .88f, 1, .9f), .2f, true);
            ArenaAudio.Play(Sfx.PuddleSplash, transform.position, .7f, .04f, 1.3f);
        }

        /// <summary>La burbuja bloquea un golpe y estalla: empuja a los rivales del lanzador que estén cerca.</summary>
        void PopBubble()
        {
            BubbleRemaining = 0;
            BubblesPopped++;
            if (bubbleShell) bubbleShell.gameObject.SetActive(false);
            var v = ElementSettings.Water;
            foreach (var w in ArenaWorld.Wizards)
            {
                if (!w || w == this || w.IsDead || w.Team == bubbleTeam) continue;
                Vector3 d = w.transform.position - transform.position;
                d.y = 0;
                if (d.magnitude > v.RadioEstallidoBurbuja) continue;
                w.Push(d.sqrMagnitude > .01f ? d.normalized : transform.forward, v.EmpujeBurbuja);
            }
            if (!Application.isPlaying) return;
            Fx.Text(transform.position + Vector3.up * 2.6f, "¡BLOQUEADO!", new Color(.6f, .88f, 1), 1);
            Fx.Pulse(transform.position + Vector3.up * .1f, Fx.Ring, .5f, v.RadioEstallidoBurbuja, new Color(.6f, .88f, 1, .95f), new Color(.6f, .88f, 1, 0), .35f);
            Fx.Sparks(transform.position + Vector3.up * .9f, new Color(.7f, .92f, 1), 22, 5, .1f, .4f);
            ArenaAudio.Play(Sfx.WaterHit, transform.position, 1, .03f, 1.2f);
        }

        public void GrantCarapace(float duration)
        {
            if (IsDead || duration <= 0) return;
            CarapaceRemaining = duration;
            if (!Application.isPlaying) return;
            if (!carapaceShell) carapaceShell = Shell("Coraza pétrea", t =>
            {
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 72 * Mathf.Deg2Rad;
                    var plate = ArenaWorld.Shape("Placa de roca", PrimitiveType.Cube, new Vector3(Mathf.Cos(a) * .44f, .75f + (i % 2) * .3f, Mathf.Sin(a) * .44f), new Vector3(.3f, .55f, .14f), ArenaWorld.DarkStone, t, false);
                    plate.transform.localRotation = Quaternion.Euler(0, 90 - i * 72, 0);
                }
            });
            carapaceShell.gameObject.SetActive(true);
            Fx.Text(transform.position + Vector3.up * 2.5f, "¡CORAZA!", new Color(.85f, .72f, .5f), .9f);
            Fx.Sparks(transform.position + Vector3.up * .5f, new Color(.6f, .5f, .4f), 14, 3, .12f, .4f, Vector3.up);
            ArenaAudio.Play(Sfx.WallRise, transform.position, .7f, .04f, .8f);
        }

        void EndCarapace(bool broken)
        {
            CarapaceRemaining = 0;
            if (carapaceShell) carapaceShell.gameObject.SetActive(false);
            if (!broken || !Application.isPlaying || IsDead) return;
            CarapacesBroken++;
            Fx.Text(transform.position + Vector3.up * 2.4f, "coraza rota", new Color(.85f, .72f, .5f), .75f);
            Fx.Sparks(transform.position + Vector3.up * .8f, new Color(.6f, .5f, .4f), 12, 3.5f, .12f, .4f);
        }

        /// <summary>Raíces: sujetan durante <paramref name="duration"/> s si no está esquivando ni recién liberado.</summary>
        public bool Root(float duration)
        {
            if (IsDead || IsDodging || !CombatActive || duration <= 0 || RootImmunity > 0 || IsRooted) return false;
            RootRemaining = duration;
            TimesRooted++;
            velocity = Vector3.zero;
            if (!Application.isPlaying) return true;
            if (!rootShell) rootShell = Shell("Raíces", t =>
            {
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 60 * Mathf.Deg2Rad;
                    var vine = ArenaWorld.Shape("Raíz", PrimitiveType.Cube, new Vector3(Mathf.Cos(a) * .36f, .3f, Mathf.Sin(a) * .36f), new Vector3(.09f, .62f, .09f), SpellMats.Vine, t, false);
                    vine.transform.localRotation = Quaternion.Euler(Mathf.Sin(a) * 25, 0, -Mathf.Cos(a) * 25);
                }
            });
            rootShell.gameObject.SetActive(true);
            Fx.Text(transform.position + Vector3.up * 2.4f, "¡ATRAPADO!", new Color(.55f, .9f, .4f), .95f);
            ArenaAudio.Play(Sfx.Slowed, transform.position, .7f, .04f, .7f);
            return true;
        }

        public void AttachThorn(int damage, float delay, int team)
        {
            if (IsDead || damage <= 0) return;
            ThornRemaining = delay;
            thornDamage = damage;
            thornTeam = team;
            thornRecord = CastLedger.Current;
            if (!Application.isPlaying) return;
            if (!thornMark) thornMark = Shell("Espina clavada", t =>
            {
                var s = ArenaWorld.Shape("Espina", PrimitiveType.Cube, new Vector3(0, 2.05f, 0), new Vector3(.08f, .32f, .08f), SpellMats.Vine, t, false);
                s.transform.localRotation = Quaternion.Euler(0, 0, 25);
            });
            thornMark.gameObject.SetActive(true);
        }

        public void ApplyMark(float duration, int bonus, int team)
        {
            if (IsDead || duration <= 0) return;
            MarkRemaining = duration;
            markBonus = bonus;
            MarkTeam = team;
            if (!Application.isPlaying) return;
            if (!markSigil)
            {
                markSigil = new GameObject("Marca de penumbra").transform;
                markSigil.SetParent(transform, false);
                Fx.Flat("Sello de la marca", Fx.HexRing, transform.position + Vector3.up * 2.25f, .42f, new Color(.75f, .45f, 1, .95f), markSigil);
                markSigil.gameObject.AddComponent<Spinner>().Speed = 120;
            }
            markSigil.gameObject.SetActive(true);
            Fx.Text(transform.position + Vector3.up * 2.7f, "¡MARCADO!", new Color(.78f, .55f, 1), .9f);
        }

        /// <summary>Fija la vida (ejercicios con un aliado herido). No cuenta como daño ni como curación.</summary>
        public void SetHealth(int value)
        {
            if (IsDead) return;
            Health = Mathf.Clamp(value, 1, MaxHealth);
        }

        /// <summary>Cura sin pasar de la vida máxima. Devuelve lo curado.</summary>
        public int Heal(int amount)
        {
            if (IsDead || amount <= 0 || !CombatActive) return 0;
            int healed = Mathf.Min(amount, MaxHealth - Health);
            if (healed <= 0) return 0;
            Health += healed;
            HealedTotal += healed;
            if (Application.isPlaying)
            {
                Fx.Text(transform.position + Vector3.up * 2.3f, "+" + healed, new Color(.45f, 1, .5f), .95f);
                Fx.Sparks(transform.position + Vector3.up * .9f, new Color(.5f, 1, .55f), 6, 1.5f, .08f, .5f, Vector3.up);
            }
            return healed;
        }

        /// <summary>Daño de estados (espina): no depende de la protección tras un golpe, pero sí de seguir en combate.</summary>
        void StatusDamage(int damage, string label)
        {
            if (IsDead || !CombatActive || damage <= 0) return;
            int before = Health;
            Health = Mathf.Max(0, Health - damage);
            CastLedger.Damage(this, before - Health);
            LastHurtTime = Time.time;
            flashTime = .1f;
            if (Application.isPlaying)
            {
                Fx.Text(transform.position + Vector3.up * 2.1f, "-" + damage + " " + label, new Color(.6f, 1, .45f), .9f);
                Fx.Sparks(transform.position + Vector3.up * 1.1f, new Color(.5f, .85f, .35f), 8, 2.5f, .08f, .3f);
                ArenaAudio.Play(Sfx.HitTarget, transform.position, .5f, .05f, 1.4f);
            }
            if (IsDead) Die();
        }

        /// <summary>Burbuja, marca y coraza ajustan el golpe. <paramref name="blocked"/> = la burbuja lo paró del todo.</summary>
        int StatusModifyDamage(int damage, int sourceTeam, out bool blocked)
        {
            blocked = false;
            if (HasBubble) { blocked = true; PopBubble(); hurtWait = .25f; return 0; }
            if (IsMarked && sourceTeam == MarkTeam)
            {
                damage += markBonus;
                MarksConsumed++;
                MarkRemaining = 0;
                if (markSigil) markSigil.gameObject.SetActive(false);
                if (Application.isPlaying) Fx.Text(transform.position + Vector3.up * 2.9f, "¡PENUMBRA +" + markBonus + "!", new Color(.78f, .55f, 1), 1.05f);
            }
            if (HasCarapace)
            {
                int reduced = Mathf.RoundToInt(damage * (1 - ElementSettings.Earth.ReduccionCoraza));
                LastCarapaceBlocked = damage - reduced;
                damage = Mathf.Max(1, reduced);
            }
            return damage;
        }

        void OnDodgeStatus()
        {
            if (HasThorn)
            {
                ThornRemaining = 0;
                ThornsShed++;
                if (thornMark) thornMark.gameObject.SetActive(false);
                if (Application.isPlaying) Fx.Text(transform.position + Vector3.up * 2.2f, "espina fuera", new Color(.6f, 1, .45f), .7f);
            }
            if (HasCarapace) EndCarapace(true);
        }

        void AdvanceNewStatus(float dt)
        {
            if (BubbleRemaining > 0)
            {
                BubbleRemaining = Mathf.Max(0, BubbleRemaining - dt);
                if (BubbleRemaining <= 0 && bubbleShell)
                {
                    bubbleShell.gameObject.SetActive(false);
                    if (Application.isPlaying && !IsDead) Fx.Sparks(transform.position + Vector3.up * .9f, new Color(.7f, .92f, 1), 6, 1.2f, .08f, .3f);
                }
            }
            if (CarapaceRemaining > 0)
            {
                CarapaceRemaining = Mathf.Max(0, CarapaceRemaining - dt);
                if (CarapaceRemaining <= 0) EndCarapace(false);
            }
            if (RootRemaining > 0)
            {
                RootRemaining = Mathf.Max(0, RootRemaining - dt);
                if (RootRemaining <= 0)
                {
                    RootImmunity = ElementSettings.Nature.InmunidadRaices;
                    if (rootShell) rootShell.gameObject.SetActive(false);
                }
            }
            else RootImmunity = Mathf.Max(0, RootImmunity - dt);
            if (MarkRemaining > 0)
            {
                MarkRemaining = Mathf.Max(0, MarkRemaining - dt);
                if (MarkRemaining <= 0 && markSigil) markSigil.gameObject.SetActive(false);
            }
            if (ThornRemaining > 0)
            {
                ThornRemaining = Mathf.Max(0, ThornRemaining - dt);
                if (ThornRemaining <= 0)
                {
                    if (thornMark) thornMark.gameObject.SetActive(false);
                    if (thornTeam != Team) { ThornsBurst++; using (CastLedger.As(thornRecord)) StatusDamage(thornDamage, "espina"); }
                }
            }
        }

        void ClearNewStatus()
        {
            BubbleRemaining = CarapaceRemaining = RootRemaining = RootImmunity = ThornRemaining = MarkRemaining = 0;
            MarkTeam = Teams.Neutral;
            LastCastTime = -10;
            foreach (var t in new[] { bubbleShell, carapaceShell, rootShell, thornMark, markSigil })
                if (t) t.gameObject.SetActive(false);
        }

        void UpdateStatusVisuals(float dt)
        {
            if (bubbleShell && bubbleShell.gameObject.activeSelf)
            {
                float s = 1 + Mathf.Sin(Time.time * 5) * .04f;
                bubbleShell.localScale = Vector3.one * s;
                // Parpadea en el último medio segundo.
                bubbleShell.gameObject.GetComponentInChildren<Renderer>().enabled = BubbleRemaining > .5f || Mathf.Repeat(Time.time, .16f) > .06f;
            }
            if (thornMark && thornMark.gameObject.activeSelf) thornMark.localScale = Vector3.one * (1 + (1 - Mathf.Clamp01(ThornRemaining)) * .5f);
            if (rootShell && rootShell.gameObject.activeSelf && Random.value < .2f) Fx.Sparks(transform.position + Vector3.up * .2f, new Color(.45f, .8f, .3f), 1, .6f, .06f, .3f, Vector3.up);
        }

        /// <summary>Cuenta un lanzamiento (estadística por hechizo para el informe y gesto que imita el señuelo).</summary>
        void OnCast(int slot)
        {
            LastCastTime = Time.time;
            if (!Kit) return;
            var id = Kit.SlotSpell(slot);
            SpellStats.Count(id, Brain is DuelAI);
        }

        Transform Shell(string name, System.Action<Transform> build)
        {
            var t = new GameObject(name).transform;
            t.SetParent(transform, false);
            build(t);
            foreach (var r in t.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return t;
        }

        static void SetAlpha(GameObject obj, float alpha)
        {
            var r = obj.GetComponent<Renderer>();
            if (!r) return;
            var m = new Material(Fx.Soft ? Fx.Soft : r.sharedMaterial) { name = "Burbuja" };
            m.color = new Color(.6f, .88f, 1, alpha);
            r.sharedMaterial = m;
        }
    }

    /// <summary>Lanzamientos por hechizo (personas y bots por separado) para observar partidas y escribir el informe.</summary>
    public static class SpellStats
    {
        public static readonly Dictionary<SpellId, int> ByBots = new Dictionary<SpellId, int>();
        public static readonly Dictionary<SpellId, int> ByPeople = new Dictionary<SpellId, int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset() { ByBots.Clear(); ByPeople.Clear(); }

        public static void Count(SpellId id, bool bot)
        {
            var d = bot ? ByBots : ByPeople;
            d[id] = d.TryGetValue(id, out int n) ? n + 1 : 1;
        }

        public static int Bots(SpellId id) => ByBots.TryGetValue(id, out int n) ? n : 0;
    }
}
