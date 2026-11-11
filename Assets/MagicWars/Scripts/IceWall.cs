using System.Collections.Generic;
using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Muro de hielo: aviso de colocación → se alza y bloquea movimiento y proyectiles → se derrite
    /// (el fuego lo daña el doble; el hielo, la mitad) o se agota su duración.
    /// Nunca aparece encima de personajes, columnas u otros muros, ni fuera de la arena: si alguien se mete
    /// en la silueta durante el aviso, el muro no se alza (así nunca empuja ni atrapa a nadie).
    /// </summary>
    public sealed class IceWall : MonoBehaviour, IDamageable
    {
        public enum Phase { Warning, Standing, Gone }
        /// <summary>Construcciones que comparten las reglas del muro: muro de hielo, espejo de escarcha, bloque de la prisión y pilar de roca.</summary>
        public enum Variant { Wall, Mirror, Segment, Pillar }
        public Variant Kind { get; private set; } = Variant.Wall;
        /// <summary>El espejo de escarcha devuelve los proyectiles que no son de fuego.</summary>
        public bool Reflects => Kind == Variant.Mirror;
        public int Reflections { get; private set; }
        public static int PillarPushes;

        /// <summary>Límite interior de la arena (los muros perimetrales están en x = ±11 y z = ±9).</summary>
        // Límite para colocar hechizos en el suelo: 0,32 m dentro de los muros del mapa actual (10,35 × 8,35 m en las arenas pequeñas).
        public static float ArenaHalfX => ArenaMaps.HalfX - .32f;
        public static float ArenaHalfZ => ArenaMaps.HalfZ - .32f;
        /// <summary>Distancia mínima entre el muro y el borde de cualquier mago.</summary>
        public const float CharacterClearance = .25f;
        public static readonly List<IceWall> Active = new List<IceWall>();

        public Phase State { get; private set; } = Phase.Warning;
        public int Health { get; private set; }
        public int MaxHealth { get; private set; }
        public float Remaining => State == Phase.Standing ? Mathf.Max(0, duration - timer) : State == Phase.Warning ? duration : 0;
        public float Duration => duration;
        public float WarningProgress => State == Phase.Warning ? Mathf.Clamp01(timer / Mathf.Max(.01f, warning)) : 1;
        public float LastFireHit { get; private set; } = -10;
        public float LastHitTime { get; private set; } = -10;
        /// <summary>Por qué desapareció: "derretido", "roto", "agotado", "bloqueado" o "apagado".</summary>
        public string EndReason { get; private set; }
        public Wizard Caster { get; private set; }
        public WizardLook Look { get; private set; }
        public Vector3 Size { get; private set; }
        public int Team => Teams.Structure;
        public bool Alive => State == Phase.Standing && Health > 0;
        public Vector3 Top => transform.position + Vector3.up * Size.y * HeightFactor;

        float timer, warning, duration, fade, hitPunch, sinkHeight;
        BoxCollider box;
        Transform block;
        Renderer[] renderers;
        GameObject[] cracks;
        LineRenderer outline;
        MeshRenderer fill;
        IceValues values;

        float HeightFactor => Mathf.Lerp(.65f, 1, MaxHealth > 0 ? Health / (float)MaxHealth : 1);

        // ---------- Colocación ----------

        static IceValues V => ElementSettings.Ice;

        /// <summary>
        /// ¿Cabe un muro centrado en <paramref name="center"/> (en el suelo) con esa orientación?
        /// No se permite fuera de la arena, sobre columnas, braseros u otros muros, ni a menos de
        /// <see cref="CharacterClearance"/> de un personaje.
        /// </summary>
        public static bool CanPlace(Vector3 center, Quaternion rotation, out string reason) => CanPlace(center, rotation, out reason, null);

        public static bool CanPlace(Vector3 center, Quaternion rotation, out string reason, IceWall ignore) =>
            CanPlaceSized(center, rotation, SizeOf(Variant.Wall), false, out reason, ignore);

        /// <summary>Tamaño (largo, alto, grosor) de cada construcción.</summary>
        public static Vector3 SizeOf(Variant kind)
        {
            var v = V;
            var e = ElementSettings.Earth;
            switch (kind)
            {
                case Variant.Mirror: return new Vector3(v.LargoEspejo, v.AltoEspejo, .24f);
                case Variant.Segment: return new Vector3(1.05f, 1.3f, .38f);
                case Variant.Pillar: return new Vector3(e.LadoPilar, 1.9f, e.LadoPilar);
                default: return new Vector3(v.LargoMuro, v.AltoMuro, v.GrosorMuro);
            }
        }

        /// <summary>Las mismas comprobaciones de espacio que el muro, con el tamaño de cada construcción. El pilar aparta a quien esté encima.</summary>
        public static bool CanPlaceVariant(Vector3 center, Quaternion rotation, Variant kind, out string reason) =>
            CanPlaceSized(center, rotation, SizeOf(kind), kind == Variant.Pillar, out reason, null);

        static bool CanPlaceSized(Vector3 center, Quaternion rotation, Vector3 size, bool ignoreCharacters, out string reason, IceWall ignore)
        {
            var v = V;
            center.y = 0;
            Vector3 half = new Vector3(size.x * .5f, 0, size.z * .5f);
            for (int i = 0; i < 4; i++)
            {
                Vector3 corner = center + rotation * new Vector3(i % 2 == 0 ? -half.x : half.x, 0, i < 2 ? -half.z : half.z);
                if (Mathf.Abs(corner.x) > ArenaHalfX || Mathf.Abs(corner.z) > ArenaHalfZ) { reason = "fuera de la arena"; return false; }
            }
            foreach (var wizard in ArenaWorld.Wizards)
            {
                if (ignoreCharacters || !wizard || !wizard.Alive) continue;
                if (DistanceToFootprint(center, rotation, half, wizard.transform.position) < Wizard.BodyRadius + CharacterClearance) { reason = "hay alguien en medio"; return false; }
            }
            // Muros que todavía están en aviso (aún sin colisión).
            foreach (var other in Active)
            {
                if (!other || other == ignore || other.State == Phase.Gone) continue;
                if (Overlaps(other, center, rotation, half)) { reason = "ya hay un muro"; return false; }
            }
            // Caja desde 0,1 m de altura: no toca las baldosas del suelo.
            float height = size.y;
            var boxCenter = center + Vector3.up * (.1f + (height - .1f) * .5f);
            var extents = new Vector3(half.x + .04f, (height - .1f) * .5f, half.z + .04f);
            foreach (var collider in Physics.OverlapBox(boxCenter, extents, rotation, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!collider || !collider.enabled) continue;
                if (collider.GetComponentInParent<Wizard>() || collider.GetComponentInParent<PracticeTarget>()) { if (ignoreCharacters) continue; reason = "hay alguien en medio"; return false; }
                if (collider.GetComponentInParent<IceWall>()) { reason = "ya hay un muro"; return false; }
                if (collider.GetComponentInParent<SpellTarget>()) { reason = "hay algo plantado"; return false; }
                reason = "hay un obstáculo";
                return false;
            }
            reason = null;
            return true;
        }

        static bool Overlaps(IceWall other, Vector3 center, Quaternion rotation, Vector3 half)
        {
            Vector3 otherHalf = new Vector3(other.Size.x * .5f, 0, other.Size.z * .5f);
            for (int i = 0; i < 9; i++)
            {
                // Esquinas, puntos medios y centro de cada silueta dentro de la otra.
                var local = new Vector3((i % 3 - 1), 0, (i / 3 - 1));
                if (DistanceToFootprint(other.transform.position, other.transform.rotation, otherHalf, center + rotation * Vector3.Scale(local, half)) < .05f) return true;
                if (DistanceToFootprint(center, rotation, half, other.transform.position + other.transform.rotation * Vector3.Scale(local, otherHalf)) < .05f) return true;
            }
            return false;
        }

        static float DistanceToFootprint(Vector3 center, Quaternion rotation, Vector3 half, Vector3 point)
        {
            Vector3 local = Quaternion.Inverse(rotation) * (point - center);
            float dx = Mathf.Max(0, Mathf.Abs(local.x) - half.x), dz = Mathf.Max(0, Mathf.Abs(local.z) - half.z);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>Distancia en el suelo desde el contorno del muro hasta un punto (0 si está dentro).</summary>
        public float DistanceTo(Vector3 point) => DistanceToFootprint(transform.position, transform.rotation, new Vector3(Size.x * .5f, 0, Size.z * .5f), point);

        // ---------- Creación ----------

        public static IceWall Cast(Vector3 center, Quaternion rotation, Wizard caster)
        {
            var v = V;
            center.y = 0;
            var look = caster ? caster.Look : WizardLook.IcePlayer;
            var obj = new GameObject("Muro de hielo");
            obj.transform.SetParent(ArenaWorld.Runtime, false);
            obj.transform.SetPositionAndRotation(center, rotation);
            var wall = obj.AddComponent<IceWall>();
            wall.Caster = caster;
            wall.Look = look;
            wall.values = v;
            wall.Size = new Vector3(v.LargoMuro, v.AltoMuro, v.GrosorMuro);
            wall.MaxHealth = wall.Health = v.VidaMuro;
            wall.warning = v.AvisoMuro;
            wall.duration = v.DuracionMuro;
            wall.BuildWarning();
            Active.Add(wall);
            ArenaAudio.Play(Sfx.WallRise, center, .55f, .03f, look.Pitch);
            return wall;
        }

        /// <summary>Crea un espejo, un bloque de prisión o un pilar con las reglas del muro (aviso, vida, duración, limpieza).</summary>
        public static IceWall CastVariant(Vector3 center, Quaternion rotation, Wizard caster, Variant kind)
        {
            if (kind == Variant.Wall) return Cast(center, rotation, caster);
            var v = V;
            var e = ElementSettings.Earth;
            center.y = 0;
            var look = caster ? caster.Look : WizardLook.IcePlayer;
            var obj = new GameObject(kind == Variant.Mirror ? "Espejo de escarcha" : kind == Variant.Segment ? "Bloque de la prisión" : "Pilar de roca");
            obj.transform.SetParent(ArenaWorld.Runtime, false);
            obj.transform.SetPositionAndRotation(center, rotation);
            var wall = obj.AddComponent<IceWall>();
            wall.Kind = kind;
            wall.Caster = caster;
            wall.Look = look;
            wall.values = v;
            wall.Size = SizeOf(kind);
            wall.MaxHealth = wall.Health = kind == Variant.Mirror ? v.VidaEspejo : kind == Variant.Segment ? v.VidaSegmento : e.VidaPilar;
            wall.warning = kind == Variant.Mirror ? .25f : kind == Variant.Segment ? .05f : e.AvisoPilar;
            wall.duration = kind == Variant.Mirror ? v.DuracionEspejo : kind == Variant.Segment ? v.DuracionPrision : e.DuracionPilar;
            wall.BuildWarning();
            Active.Add(wall);
            if (kind != Variant.Segment) ArenaAudio.Play(Sfx.WallRise, center, .55f, .03f, kind == Variant.Pillar ? .6f : look.Pitch * 1.2f);
            return wall;
        }

        /// <summary>Espejo de escarcha: devuelve un proyectil que no sea de fuego (cada reflejo le cuesta vida). Devuelve si lo reflejó.</summary>
        public bool TryReflect(MagicProjectile shot)
        {
            if (!Reflects || !Alive || shot.Element == Element.Fire) return false;
            Reflections++;
            TotalReflections++;
            Health = Mathf.Max(0, Health - V.CosteReflejo);
            LastHitTime = Time.time;
            hitPunch = 1;
            Fx.Text(Top + Vector3.up * .5f, "¡REFLEJADO!", new Color(.8f, .95f, 1), .9f);
            Fx.Sparks(shot.transform.position, new Color(.85f, .97f, 1), 12, 3.5f, .08f, .3f);
            ArenaAudio.Play(Sfx.IceHit, transform.position, .8f, .05f, 1.5f);
            if (Health <= 0) Shatter(Element.Neutral); else ApplyShape();
            return true;
        }

        public static int TotalReflections;

        /// <summary>Pilar: quien esté donde sale la roca es apartado al borde más cercano (o se queda si no cabe).</summary>
        void PushOutCharacters()
        {
            Vector3 half = new Vector3(Size.x * .5f, 0, Size.z * .5f);
            foreach (var w in ArenaWorld.Wizards)
            {
                if (!w || w.IsDead) continue;
                if (DistanceToFootprint(transform.position, transform.rotation, half, w.transform.position) > Wizard.BodyRadius + .05f) continue;
                Vector3 d = w.transform.position - transform.position;
                d.y = 0;
                if (d.sqrMagnitude < .01f) d = w.transform.forward;
                Vector3 target = transform.position + d.normalized * (Size.x * .75f + Wizard.BodyRadius + .15f);
                target.y = w.transform.position.y;
                w.Teleport(target);
                w.Push(d, .6f);
                PillarPushes++;
                Fx.Text(w.transform.position + Vector3.up * 2.4f, "¡APARTADO!", new Color(.85f, .72f, .5f), .85f);
            }
        }

        void BuildWarning()
        {
            var o = new GameObject("Aviso del muro");
            o.transform.SetParent(transform, false);
            outline = o.AddComponent<LineRenderer>();
            outline.sharedMaterial = Fx.Solid;
            outline.loop = true;
            outline.useWorldSpace = false;
            outline.positionCount = 4;
            outline.widthMultiplier = .09f;
            outline.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            outline.receiveShadows = false;
            Vector3 half = new Vector3(Size.x * .5f, .05f, Size.z * .5f);
            outline.SetPosition(0, new Vector3(-half.x, half.y, -half.z));
            outline.SetPosition(1, new Vector3(half.x, half.y, -half.z));
            outline.SetPosition(2, new Vector3(half.x, half.y, half.z));
            outline.SetPosition(3, new Vector3(-half.x, half.y, half.z));
            fill = Fx.Flat("Escarcha del aviso", Fx.Disc, transform.position + Vector3.up * .04f, .01f, WithAlpha(Look.Hud, .35f), transform);
            UpdateWarning();
        }

        void Rise()
        {
            // Comprobación final: si alguien entró en la silueta durante el aviso, el muro no se alza.
            if (Kind == Variant.Pillar) PushOutCharacters();
            if (!CanPlaceSized(transform.position, transform.rotation, Size, Kind == Variant.Pillar, out string reason, this))
            {
                Fx.Text(transform.position + Vector3.up * 1.2f, "¡Muro bloqueado!", new Color(1, .6f, .55f), .85f);
                Fx.Sparks(transform.position + Vector3.up * .3f, Look.Light, 12, 2.5f, .1f, .35f, Vector3.up);
                ArenaAudio.Play(Sfx.Denied, transform.position, .6f, 0);
                // No castiga del todo: la recarga se queda en un segundo como mucho.
                if (Caster) Caster.ShortenWait(Kind == Variant.Mirror ? SpellId.FrostMirror : Kind == Variant.Pillar ? SpellId.RockPillar : SpellId.IceWall, 1);
                End("bloqueado", false);
                return;
            }
            State = Phase.Standing;
            timer = 0;
            if (outline) outline.enabled = false;
            if (fill) fill.enabled = false;
            box = gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0, Size.y * .5f, 0);
            box.size = Size;
            BuildBlock();
            Physics.SyncTransforms();
            Fx.Pulse(transform.position + Vector3.up * .05f, Fx.Ring, .4f, Size.x * .8f, WithAlpha(Look.Light, .95f), WithAlpha(Look.Trail, 0), .35f);
            Fx.Sparks(transform.position + Vector3.up * .4f, Look.Light, 18, 4, .12f, .45f, Vector3.up);
            ArenaCamera.Shake(.12f);
        }

        void BuildBlock()
        {
            block = new GameObject("Bloque de hielo").transform;
            block.SetParent(transform, false);
            var material = Kind == Variant.Pillar ? SpellMats.Rock : Kind == Variant.Mirror ? SpellMats.Crystal : ArenaWorld.WallIce ? ArenaWorld.WallIce : ArenaWorld.Teal;
            var crystal = Kind == Variant.Pillar ? ArenaWorld.DarkStone : Look.FlameMaterial ? Look.FlameMaterial : material;
            ArenaWorld.Shape("Hielo", PrimitiveType.Cube, new Vector3(0, .5f, 0), new Vector3(Size.x, 1, Size.z), material, block, false);
            if (Kind == Variant.Mirror)
            {
                // Marco del espejo: se distingue del muro por su borde brillante y su poco grosor.
                ArenaWorld.Shape("Marco", PrimitiveType.Cube, new Vector3(0, 1.02f, 0), new Vector3(Size.x + .1f, .06f, Size.z + .06f), crystal, block, false);
                ArenaWorld.Shape("Marco", PrimitiveType.Cube, new Vector3(-Size.x * .5f, .5f, 0), new Vector3(.08f, 1, Size.z + .06f), crystal, block, false);
                ArenaWorld.Shape("Marco", PrimitiveType.Cube, new Vector3(Size.x * .5f, .5f, 0), new Vector3(.08f, 1, Size.z + .06f), crystal, block, false);
            }
            // Picos irregulares en la parte de arriba para que se lea como hielo.
            float[] xs = Kind == Variant.Mirror ? new float[0] : Kind == Variant.Pillar ? new[] { -.2f, .25f } : new[] { -.4f, -.12f, .18f, .38f };
            for (int i = 0; i < xs.Length; i++)
            {
                var spike = ArenaWorld.Shape("Pico", PrimitiveType.Cube, new Vector3(xs[i] * Size.x, 1.02f + (i % 2) * .06f, 0), new Vector3(Size.z * .7f, .22f + (i % 2) * .1f, Size.z * .7f), crystal, block, false);
                spike.transform.localRotation = Quaternion.Euler(0, 0, 45 + i * 9);
            }
            renderers = block.GetComponentsInChildren<Renderer>(true);
            // Grietas: aparecen a medida que pierde vida (no se tiñen con el resto).
            cracks = new GameObject[3];
            for (int i = 0; i < 3; i++)
            {
                var crack = ArenaWorld.Shape("Grieta", PrimitiveType.Cube, new Vector3((i - 1) * Size.x * .3f, .5f + (i - 1) * .12f, 0), new Vector3(.05f, .62f, Size.z + .02f), ArenaWorld.DarkStone, block, false);
                crack.transform.localRotation = Quaternion.Euler(0, 0, (i - 1) * 25 + 10);
                crack.SetActive(false);
                cracks[i] = crack;
            }
            foreach (var r in block.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ApplyShape();
        }

        // ---------- Bucle ----------

        void OnDestroy() { Active.Remove(this); }

        void Update() => Tick(Time.deltaTime);

        /// <summary>Avanza el muro (lo usa Update y también las pruebas en el editor).</summary>
        public void Tick(float dt)
        {
            if (dt <= 0) return;
            timer += dt;
            hitPunch = Mathf.Max(0, hitPunch - dt * 6);
            switch (State)
            {
                case Phase.Warning:
                    UpdateWarning();
                    if (Random.value < .5f) Fx.Sparks(transform.position + transform.rotation * new Vector3(Random.Range(-Size.x, Size.x) * .5f, .1f, 0), Look.Light, 1, 1.2f, .08f, .3f, Vector3.up);
                    if (timer >= warning) Rise();
                    break;
                case Phase.Standing:
                    if (timer >= duration) { Expire(); break; }
                    ApplyShape();
                    // Si el fuego lo alcanzó hace poco, gotea y suelta vapor.
                    if (Time.time - LastFireHit < .8f && Random.value < .6f)
                    {
                        Vector3 p = transform.position + transform.rotation * new Vector3(Random.Range(-.5f, .5f) * Size.x, Size.y * HeightFactor * Random.Range(.3f, .9f), 0);
                        Fx.Embers(p, new Color(.92f, .95f, 1, .8f), 1, .1f, .35f, .7f);
                        Fx.Sparks(p, new Color(.5f, .75f, 1), 1, .4f, .07f, .5f, Vector3.down);
                    }
                    break;
                case Phase.Gone:
                    fade += dt / .35f;
                    if (block) block.localScale = new Vector3(1, Mathf.Max(.02f, sinkHeight * (1 - fade)), 1);
                    if (fade >= 1) ArenaWorld.Dispose(gameObject);
                    break;
            }
        }

        void UpdateWarning()
        {
            float p = WarningProgress;
            if (outline)
            {
                float blink = p > .6f ? (Mathf.Sin(timer * 60) > 0 ? 1 : .5f) : 1;
                outline.startColor = outline.endColor = WithAlpha(Color.Lerp(Look.Light, Look.Hud, p), (.6f + .4f * p) * blink);
            }
            if (fill)
            {
                // La escarcha se extiende hasta cubrir la silueta: cuando llega al borde, el muro se alza.
                fill.transform.localScale = new Vector3(Size.x * .5f * p, 1, Size.z * .5f * p + .02f);
                Fx.SetColor(fill, WithAlpha(Look.Hud, Mathf.Lerp(.2f, .5f, p)));
            }
        }

        void ApplyShape()
        {
            if (!block) return;
            float health = MaxHealth > 0 ? Health / (float)MaxHealth : 1;
            float height = Size.y * HeightFactor;
            float squash = Mathf.Sin(hitPunch * Mathf.PI) * .05f;
            block.localScale = new Vector3(1 + squash, height, 1 + squash);
            if (box) { box.center = new Vector3(0, height * .5f, 0); box.size = new Vector3(Size.x, height, Size.z); }
            for (int i = 0; i < cracks.Length; i++) cracks[i].SetActive(health < .75f - i * .25f);
            // Al derretirse se oscurece (hielo mojado); en el último segundo parpadea antes de desaparecer.
            bool ending = duration - timer < 1 && Mathf.Repeat(timer, .2f) < .07f;
            Color tint = Kind == Variant.Pillar ? Color.Lerp(new Color(.45f, .38f, .32f), Color.white, health) : Color.Lerp(new Color(.2f, .38f, .7f), new Color(.52f, .8f, 1), health);
            if (Time.time - LastHitTime < .08f) tint = Time.time - LastFireHit < .08f ? new Color(1, .65f, .4f) : Color.white;
            if (ending) tint = Color.Lerp(tint, Color.white, .6f);
            Fx.Tint(renderers, tint);
        }

        // ---------- Daño ----------

        public bool TakeDamage(int damage, Vector3 direction, int sourceTeam) => TakeHit(damage, Element.Neutral, direction);

        /// <summary>Daño de un hechizo. El fuego multiplica su daño (lo derrite); el hielo lo reduce.</summary>
        public bool TakeHit(int damage, Element element, Vector3 direction)
        {
            if (!Alive) return false;
            var v = values ?? V;
            float scale = Kind == Variant.Pillar ? 1 : element == Element.Fire ? v.MultiplicadorFuego : element == Element.Ice ? v.MultiplicadorHielo : 1;
            int dealt = Mathf.Max(element == Element.Ice && scale <= 0 ? 0 : 1, Mathf.RoundToInt(damage * scale));
            Health = Mathf.Max(0, Health - dealt);
            LastHitTime = Time.time;
            hitPunch = 1;
            Vector3 face = Top - Vector3.up * .3f;
            if (element == Element.Fire)
            {
                LastFireHit = Time.time;
                Fx.Text(face + Vector3.up * .6f, "-" + dealt + " ¡SE DERRITE!", new Color(1, .62f, .3f), 1.05f);
                Fx.Embers(face, new Color(.95f, .96f, 1, .9f), 10, Size.x * .3f, .45f, .9f);
                Fx.Sparks(face, new Color(.55f, .8f, 1), 8, 2, .09f, .5f, Vector3.down);
                ArenaAudio.Play(Sfx.WallMelt, transform.position, .7f, .05f);
            }
            else
            {
                Fx.Text(face + Vector3.up * .6f, "-" + dealt, Color.Lerp(Look.Light, Color.white, .3f), .85f);
                Fx.Sparks(face, Look.Light, 7, 3, .08f, .3f, -direction);
                ArenaAudio.Play(Sfx.WallHit, transform.position, .6f, .08f);
            }
            if (Health <= 0) Shatter(element);
            else ApplyShape();
            return true;
        }

        void Shatter(Element element)
        {
            bool melted = element == Element.Fire && Kind != Variant.Pillar;
            Vector3 p = transform.position + Vector3.up * .6f;
            Fx.Sparks(p, Look.Light, 34, 6, .14f, .6f, Vector3.up);
            Fx.Sparks(p, Color.white, 14, 4, .1f, .4f);
            if (melted) Fx.Embers(transform.position, new Color(.92f, .95f, 1, .85f), 26, Size.x * .45f, .55f, 1.3f);
            Fx.Pulse(transform.position + Vector3.up * .04f, Fx.Disc, .5f, Size.x * .7f, WithAlpha(melted ? new Color(.35f, .55f, .85f) : Look.Light, .6f), WithAlpha(Look.Trail, 0), melted ? 1.4f : .45f);
            string what = Kind == Variant.Mirror ? "ESPEJO" : Kind == Variant.Pillar ? "PILAR" : Kind == Variant.Segment ? "BLOQUE" : "MURO";
            Fx.Text(p + Vector3.up * 2.4f, melted ? "¡" + what + (Kind == Variant.Mirror ? " DERRETIDO!" : " DERRETIDO!") : "¡" + what + " ROTO!", melted ? new Color(1, .7f, .4f) : Look.Light, 1.2f);
            ArenaAudio.Play(Sfx.WallShatter, transform.position, .9f, .04f);
            ArenaCamera.Shake(.25f);
            End(melted ? "derretido" : "roto", false);
        }

        void Expire()
        {
            Fx.Sparks(transform.position + Vector3.up * .5f, Look.Light, 12, 2, .1f, .5f);
            Fx.Embers(transform.position, new Color(.9f, .95f, 1, .7f), 10, Size.x * .4f, .4f, .9f);
            ArenaAudio.Play(Sfx.WallFade, transform.position, .55f, .03f);
            End("agotado", true);
        }

        /// <summary>Apaga el muro sin efecto de daño (fin de ronda o reinicio).</summary>
        public void Fizzle()
        {
            if (State == Phase.Gone) return;
            Fx.Embers(transform.position, new Color(.9f, .95f, 1, .7f), 8, Size.x * .4f, .3f, .6f);
            End("apagado", true);
        }

        /// <summary>Deja de bloquear al instante; con <paramref name="sink"/>, el bloque se hunde antes de desaparecer.</summary>
        void End(string reason, bool sink)
        {
            if (State == Phase.Gone) return;
            EndReason = reason;
            sinkHeight = block ? block.localScale.y : 0;
            State = Phase.Gone;
            Health = 0;
            fade = sink && block ? 0 : 1;
            if (box) { box.enabled = false; Physics.SyncTransforms(); }
            if (outline) outline.enabled = false;
            if (fill) fill.enabled = false;
            if (block && !sink) block.gameObject.SetActive(false);
            Active.Remove(this);
            if (fade >= 1) ArenaWorld.Dispose(gameObject);
        }

        static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }
}
