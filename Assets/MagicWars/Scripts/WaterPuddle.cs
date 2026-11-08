using System.Collections.Generic;
using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Charco del mago de agua: terreno temporal que afecta a todos por igual, sin importar quién lo creó.
    /// <list type="bullet">
    /// <item>Agua líquida (redonda, con ondas en movimiento): no cambia el movimiento.</item>
    /// <item>Una esquirla de hielo que pasa por encima lo <b>congela</b> (hexágono quieto, blanco y agrietado):
    ///   quien lo pisa acelera, frena y gira con mucho menos agarre, y los empujes lo hacen resbalar más lejos.</item>
    /// <item>Una bola de fuego que pasa por encima del hielo (o un sello que explota encima) lo vuelve <b>agua</b>.</item>
    /// <item>Al caer sobre el centro de un sello de brasas que aún avisa, lo <b>apaga</b> sin explosión.</item>
    /// </list>
    /// Su duración total se fija al caer: congelarlo o descongelarlo no la alarga.
    /// </summary>
    public sealed class WaterPuddle : MonoBehaviour
    {
        public enum Phase { Liquid, Frozen, Gone }

        public static readonly List<WaterPuddle> Active = new List<WaterPuddle>();
        /// <summary>Sellos apagados por charcos (estadística para las pruebas).</summary>
        public static int SealsExtinguished;

        public Phase State { get; private set; } = Phase.Liquid;
        public bool Frozen => State == Phase.Frozen;
        public float Radius { get; private set; }
        public float Duration { get; private set; }
        public float Age { get; private set; }
        public float Remaining => Mathf.Max(0, Duration - Age);
        public Wizard Caster { get; private set; }
        public WizardLook Look { get; private set; }
        public int Freezes { get; private set; }
        public int Thaws { get; private set; }
        public float LastChangeTime { get; private set; } = -10;
        /// <summary>Por qué desapareció: "evaporado", "fundido" o "apagado".</summary>
        public string EndReason { get; private set; }
        public Vector3 Center => new Vector3(transform.position.x, 0, transform.position.z);

        MeshRenderer water, rim, iceFace, iceRim;
        readonly MeshRenderer[] ripples = new MeshRenderer[2];
        LineRenderer[] cracks;
        float changeFlash, seed;

        static WaterValues V => ElementSettings.Water;

        // ---------- Consultas ----------

        public bool Contains(Vector3 point, float margin = 0)
        {
            Vector3 d = point - Center;
            d.y = 0;
            return d.magnitude <= Radius + margin;
        }

        /// <summary>¿Hay un charco congelado bajo este punto?</summary>
        public static bool FrozenAt(Vector3 point)
        {
            foreach (var puddle in Active)
                if (puddle && puddle.Frozen && puddle.Contains(point)) return true;
            return false;
        }

        public static WaterPuddle At(Vector3 point)
        {
            foreach (var puddle in Active)
                if (puddle && puddle.State != Phase.Gone && puddle.Contains(point)) return puddle;
            return null;
        }

        /// <summary>Sello en aviso cuyo centro quedaría dentro de un charco en <paramref name="center"/>.</summary>
        public static EmberSeal SealUnder(Vector3 center, float radius)
        {
            foreach (var seal in EmberSeal.Active)
            {
                if (!seal || !seal.IsWarning) continue;
                Vector3 d = seal.transform.position - center;
                d.y = 0;
                if (d.magnitude <= radius) return seal;
            }
            return null;
        }

        /// <summary>Centro del charco dentro de la arena (su borde puede quedar bajo los muros perimetrales).</summary>
        public static Vector3 ClampToArena(Vector3 point) =>
            new Vector3(Mathf.Clamp(point.x, -IceWall.ArenaHalfX, IceWall.ArenaHalfX), 0, Mathf.Clamp(point.z, -IceWall.ArenaHalfZ, IceWall.ArenaHalfZ));

        // ---------- Creación ----------

        public static WaterPuddle Cast(Vector3 center, Wizard caster)
        {
            var v = V;
            center = ClampToArena(center);
            var look = caster ? caster.Look : WizardLook.WaterPlayer;
            var obj = new GameObject("Charco de agua");
            obj.transform.SetParent(ArenaWorld.Runtime, false);
            obj.transform.position = center;
            var puddle = obj.AddComponent<WaterPuddle>();
            puddle.Caster = caster;
            puddle.Look = look;
            puddle.Radius = v.RadioCharco;
            puddle.Duration = v.DuracionCharco;
            puddle.seed = Random.value * 10;
            puddle.Build();
            Active.Add(puddle);
            if (Fx.Active)
            {
                Fx.Pulse(center + Vector3.up * .05f, Fx.Ring, puddle.Radius * .3f, puddle.Radius * 1.15f, new Color(.6f, .85f, 1, .9f), new Color(.3f, .6f, 1, 0), .35f);
                Fx.Sparks(center + Vector3.up * .15f, look.Light, 18, 3.5f, .1f, .45f, Vector3.up);
                ArenaAudio.Play(Sfx.PuddleSplash, center, .7f, .05f, look.Pitch);
            }
            puddle.ExtinguishSeals();
            return puddle;
        }

        /// <summary>El agua que cae sobre el centro de un sello en aviso lo apaga. Si solo toca el borde, lo avisa.</summary>
        void ExtinguishSeals()
        {
            foreach (var seal in EmberSeal.Active.ToArray())
            {
                if (!seal || !seal.IsWarning) continue;
                Vector3 d = seal.transform.position - Center;
                d.y = 0;
                if (d.magnitude <= Radius)
                {
                    seal.Extinguish();
                    SealsExtinguished++;
                }
                else if (d.magnitude <= Radius + EmberSeal.Radius && Fx.Active)
                    Fx.Text(seal.transform.position + Vector3.up * 1.6f, "¡No cubre el centro!", new Color(1, .7f, .5f), .8f);
            }
        }

        void Build()
        {
            Vector3 p = transform.position;
            float r = Radius;
            // Agua: disco redondo, borde que ondula y anillos que se expanden.
            water = Fx.Flat("Agua", Fx.Disc, p + Vector3.up * .02f, r, new Color(.18f, .5f, .95f, .55f), transform);
            rim = Fx.Flat("Orilla", Fx.Ring, p + Vector3.up * .022f, r, new Color(.6f, .85f, 1, .8f), transform);
            for (int i = 0; i < ripples.Length; i++)
                ripples[i] = Fx.Flat("Onda", Fx.Ring, p + Vector3.up * .024f, r * .5f, new Color(.75f, .9f, 1, .5f), transform);
            // Hielo: hexágono quieto, borde blanco y grietas.
            iceFace = Fx.Flat("Hielo del charco", Fx.Hexagon, p + Vector3.up * .023f, r * 1.04f, new Color(.82f, .94f, 1, .82f), transform);
            iceRim = Fx.Flat("Borde helado", Fx.HexRing, p + Vector3.up * .026f, r * 1.04f, new Color(1, 1, 1, .95f), transform);
            cracks = new LineRenderer[4];
            for (int i = 0; i < cracks.Length; i++)
            {
                var o = new GameObject("Grieta del hielo");
                o.transform.SetParent(transform, false);
                var line = o.AddComponent<LineRenderer>();
                line.sharedMaterial = Fx.Solid;
                line.useWorldSpace = true;
                line.positionCount = 3;
                line.widthMultiplier = .045f;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
                float a = (i * 90 + 25 + Random.Range(-15, 15)) * Mathf.Deg2Rad, kink = a + Random.Range(-.5f, .5f);
                line.SetPosition(0, p + Vector3.up * .03f);
                line.SetPosition(1, p + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r * .45f + Vector3.up * .03f);
                line.SetPosition(2, p + new Vector3(Mathf.Cos(kink), 0, Mathf.Sin(kink)) * r * .9f + Vector3.up * .03f);
                line.startColor = line.endColor = new Color(.35f, .55f, .75f, .9f);
                cracks[i] = line;
            }
            ShowState();
        }

        void ShowState()
        {
            bool frozen = Frozen;
            water.enabled = rim.enabled = !frozen;
            foreach (var ripple in ripples) ripple.enabled = !frozen;
            iceFace.enabled = iceRim.enabled = frozen;
            foreach (var crack in cracks) crack.enabled = frozen;
        }

        // ---------- Transformaciones ----------

        /// <summary>Congela el charco (esquirla de hielo). No cambia su duración total.</summary>
        public bool Freeze(Vector3 from)
        {
            if (State != Phase.Liquid) return false;
            State = Phase.Frozen;
            Freezes++;
            LastChangeTime = Time.time;
            changeFlash = 1;
            ShowState();
            if (Fx.Active)
            {
                Vector3 c = Center;
                Fx.Pulse(new Vector3(from.x, .06f, from.z), Fx.Hexagon, .2f, Radius * 1.6f, new Color(1, 1, 1, .9f), new Color(.8f, .95f, 1, 0), .35f);
                Fx.Sparks(c + Vector3.up * .2f, Color.white, 16, 2.5f, .08f, .45f, Vector3.up);
                Fx.Text(c + Vector3.up * 1.4f, "¡CONGELADO!", new Color(.82f, .96f, 1), 1);
                ArenaAudio.Play(Sfx.Freeze, c, .8f, .04f);
            }
            return true;
        }

        /// <summary>Vuelve a ser agua (fuego). No cambia su duración total.</summary>
        public bool Thaw(Vector3 from)
        {
            if (State != Phase.Frozen) return false;
            State = Phase.Liquid;
            Thaws++;
            LastChangeTime = Time.time;
            changeFlash = 1;
            ShowState();
            if (Fx.Active)
            {
                Vector3 c = Center;
                Fx.Embers(c, new Color(.95f, .96f, 1, .85f), 22, Radius * .7f, .45f, 1.1f);
                Fx.Pulse(new Vector3(from.x, .06f, from.z), Fx.Ring, .2f, Radius * 1.3f, new Color(1, .7f, .4f, .8f), new Color(.6f, .85f, 1, 0), .35f);
                Fx.Text(c + Vector3.up * 1.4f, "¡SE DESHIELA!", new Color(1, .75f, .45f), 1);
                ArenaAudio.Play(Sfx.Thaw, c, .8f, .04f);
            }
            return true;
        }

        /// <summary>
        /// Un proyectil ha recorrido el tramo <paramref name="a"/>→<paramref name="b"/>: si pasa por encima de un charco,
        /// el hielo lo congela y el fuego lo deshiela. El proyectil sigue su camino.
        /// </summary>
        public static void ProjectileCrossed(Vector3 a, Vector3 b, Element element)
        {
            if (element != Element.Ice && element != Element.Fire) return;
            foreach (var puddle in Active.ToArray())
            {
                if (!puddle || puddle.State == Phase.Gone) continue;
                if (!SegmentTouches(a, b, puddle.Center, puddle.Radius, out Vector3 point)) continue;
                if (element == Element.Ice) puddle.Freeze(point);
                else puddle.Thaw(point);
            }
        }

        /// <summary>La explosión de un sello de brasas deshiela los charcos congelados que toca.</summary>
        public static void SealExploded(Vector3 center, float radius)
        {
            foreach (var puddle in Active.ToArray())
            {
                if (!puddle || !puddle.Frozen) continue;
                Vector3 d = puddle.Center - center;
                d.y = 0;
                if (d.magnitude <= radius + puddle.Radius) puddle.Thaw(center);
            }
        }

        static bool SegmentTouches(Vector3 a, Vector3 b, Vector3 center, float radius, out Vector3 point)
        {
            Vector2 p = new Vector2(a.x, a.z), q = new Vector2(b.x, b.z), c = new Vector2(center.x, center.z);
            Vector2 d = q - p;
            float t = d.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector2.Dot(c - p, d) / d.sqrMagnitude) : 0;
            Vector2 closest = p + d * t;
            point = new Vector3(closest.x, 0, closest.y);
            return (closest - c).magnitude <= radius;
        }

        // ---------- Bucle ----------

        void OnDestroy() { Active.Remove(this); }

        void Update() => Tick(Time.deltaTime);

        /// <summary>Avanza el charco (Update y pruebas del editor).</summary>
        public void Tick(float dt)
        {
            if (dt <= 0 || State == Phase.Gone) return;
            Age += dt;
            changeFlash = Mathf.Max(0, changeFlash - dt * 3);
            if (Age >= Duration) { End(Frozen ? "fundido" : "evaporado"); return; }
            Animate();
        }

        void Animate()
        {
            if (!water) return;
            // En el último segundo se encoge y se apaga: se ve que está a punto de desaparecer.
            float life = Mathf.Clamp01(Remaining / 1f);
            float r = Radius * Mathf.Lerp(.55f, 1, life);
            Vector3 p = transform.position;
            if (!Frozen)
            {
                float t = Time.time + seed;
                float wobble = 1 + Mathf.Sin(t * 5) * .035f + Mathf.Sin(t * 8.3f) * .02f;
                water.transform.localScale = new Vector3(r * wobble, 1, r * (2 - wobble));
                rim.transform.localScale = new Vector3(r * wobble, 1, r * (2 - wobble));
                Fx.SetColor(water, new Color(.18f, .5f, .95f, (.45f + .1f * Mathf.Sin(t * 3)) * Mathf.Lerp(.4f, 1, life)));
                Fx.SetColor(rim, Color.Lerp(new Color(.6f, .85f, 1, .8f * life), Color.white, changeFlash));
                for (int i = 0; i < ripples.Length; i++)
                {
                    float k = Mathf.Repeat(t * .7f + i * .5f, 1);
                    ripples[i].transform.localScale = new Vector3(r * k, 1, r * k);
                    Fx.SetColor(ripples[i], new Color(.75f, .9f, 1, .55f * (1 - k) * life));
                }
                if (Random.value < .04f) Fx.Sparks(p + new Vector3(Random.Range(-r, r) * .6f, .1f, Random.Range(-r, r) * .6f), Look.Light, 1, .8f, .06f, .3f, Vector3.up);
            }
            else
            {
                iceFace.transform.localScale = new Vector3(r * 1.04f, 1, r * 1.04f);
                iceRim.transform.localScale = new Vector3(r * 1.04f, 1, r * 1.04f);
                Fx.SetColor(iceFace, Color.Lerp(new Color(.82f, .94f, 1, .82f * Mathf.Lerp(.5f, 1, life)), Color.white, changeFlash));
                Fx.SetColor(iceRim, new Color(1, 1, 1, .95f * life));
                // Destellos quietos: el hielo no se mueve, solo brilla.
                if (Random.value < .06f) Fx.Sparks(p + new Vector3(Random.Range(-r, r) * .6f, .05f, Random.Range(-r, r) * .6f), Color.white, 1, .15f, .1f, .25f, Vector3.up);
            }
        }

        /// <summary>Lo quita sin efecto de juego (fin de ronda o reinicio).</summary>
        public void Fizzle() => End("apagado");

        void End(string reason)
        {
            if (State == Phase.Gone) return;
            EndReason = reason;
            bool wasFrozen = Frozen;
            State = Phase.Gone;
            Active.Remove(this);
            if (Fx.Active)
            {
                Fx.Embers(Center, wasFrozen ? new Color(.9f, .97f, 1, .7f) : new Color(.7f, .85f, 1, .6f), 10, Radius * .6f, .3f, .7f);
                Fx.Pulse(Center + Vector3.up * .03f, wasFrozen ? Fx.Hexagon : Fx.Disc, Radius * .5f, Radius * .2f,
                    wasFrozen ? new Color(.85f, .95f, 1, .5f) : new Color(.2f, .5f, .95f, .4f), new Color(.2f, .5f, .95f, 0), .4f);
            }
            ArenaWorld.Dispose(gameObject);
        }
    }
}
