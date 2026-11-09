using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Mago de agua: pulso de agua (principal: poco daño, empuja al alcanzado en la dirección del impacto)
    /// y charco (secundario: terreno temporal que se congela con hielo, se deshiela con fuego y apaga sellos).
    /// Antes de lanzar el charco se ve dónde caerá y cuánto suelo cubrirá (arco, área y centro).
    /// </summary>
    public sealed class WaterSpells : SpellKit
    {
        LineRenderer arc;
        float lastDenied = -10;
        MeshRenderer area, edge, center;

        WaterValues V => Values.Agua ??= new WaterValues();
        public override Element Element => Element.Water;
        public override string PrimaryName => "Pulso de agua";
        public override string SecondaryName => "Charco";
        public override string PrimaryInfo => $"{V.DanoPulso} de daño · empuja {V.Empuje:0.0} m · alcance {V.AlcancePulso:0} m";
        public override string SecondaryInfo => $"Radio {V.RadioCharco:0.0} m · dura {V.DuracionCharco:0} s · alcance {V.AlcanceCharco:0} m";
        public override float PrimaryCooldown => V.RecargaPulso;
        public override float SecondaryCooldown => V.RecargaCharco;
        public override float SecondaryRange => V.AlcanceCharco;
        public override Color Accent => new Color(.3f, .62f, 1);

        /// <summary>La vista previa del charco cubre el centro de un sello en aviso (lo apagaría).</summary>
        public bool PreviewCoversSeal { get; private set; }
        /// <summary>La vista previa cae sobre la fuente u otro obstáculo: el charco no se puede colocar ahí (se ve en rojo).</summary>
        public bool PreviewBlocked { get; private set; }
        /// <summary>Vista previa visible ahora, su centro y su radio (para las pruebas).</summary>
        public bool PreviewVisible => area && area.enabled;
        public Vector3 PreviewCenter => area ? new Vector3(area.transform.position.x, 0, area.transform.position.z) : Vector3.zero;
        public float PreviewRadius => area ? area.transform.localScale.x : 0;

        public override void CastPrimary(Wizard wizard, Vector3 origin, Vector3 direction)
        {
            var look = wizard.Look;
            MagicProjectile.Launch(ProjectileKind.WaterPulse, origin, direction, wizard.Team, wizard.Motor, Wizard.MuzzleDistance, look);
            Vector3 muzzle = origin + direction * Wizard.MuzzleDistance;
            Fx.Flash(muzzle, WithAlpha(look.Light, .8f), .5f, .1f);
            Fx.Sparks(muzzle, look.Light, 6, 2.5f, .08f, .3f, direction);
            ArenaAudio.Play(Sfx.WaterCast, muzzle, .6f, .08f, look.Pitch);
        }

        /// <summary>¿El centro del charco caería sobre la fuente u otro obstáculo? Ahí no se puede colocar.</summary>
        public static bool Blocked(Vector3 point) => ArenaMaps.BlockAt(WaterPuddle.ClampToArena(point)) != null;

        public override bool CastSecondary(Wizard wizard, Vector3 point)
        {
            if (Blocked(point))
            {
                if (Time.time - lastDenied > .5f)
                {
                    lastDenied = Time.time;
                    Fx.Text(WaterPuddle.ClampToArena(point) + Vector3.up * 1.2f, "No cabe: " + ArenaMaps.BlockAt(WaterPuddle.ClampToArena(point)).ToLowerInvariant(), new Color(1, .55f, .5f), .8f);
                    ArenaAudio.Play(Sfx.Denied, point, .6f, 0);
                }
                return false;
            }
            WaterPuddle.Cast(point, wizard);
            Fx.Sparks(wizard.transform.position + Vector3.up * 1.4f, wizard.Look.Light, 6, 2, .1f, .3f, Vector3.up);
            return true;
        }

        public override void BuildIndicators(Wizard wizard, Transform parent)
        {
            Vector3 p = wizard.transform.position;
            area = Fx.Flat("Suelo que cubrirá el charco", Fx.Disc, p, V.RadioCharco, WithAlpha(wizard.Look.Light, .15f), parent);
            edge = Fx.Flat("Borde del charco", Fx.DashedRing, p, V.RadioCharco, wizard.Look.Light, parent);
            center = Fx.Flat("Centro del puntero", Fx.Disc, p, .14f, wizard.Look.Light, parent);
            var obj = new GameObject("Trayectoria del charco");
            obj.transform.SetParent(parent, false);
            arc = obj.AddComponent<LineRenderer>();
            arc.sharedMaterial = Fx.Solid;
            arc.positionCount = 16;
            arc.useWorldSpace = true;
            arc.widthMultiplier = .05f;
            arc.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            arc.receiveShadows = false;
        }

        public override void UpdateIndicators(Wizard wizard, bool show)
        {
            if (!area) return;
            area.enabled = edge.enabled = center.enabled = arc.enabled = show;
            PreviewCoversSeal = false;
            if (!show) return;
            var look = wizard.Look;
            Vector3 point = WaterPuddle.ClampToArena(wizard.TargetPoint);
            float radius = V.RadioCharco;
            bool ready = wizard.SecondaryWait <= 0;
            PreviewBlocked = Blocked(point);
            PreviewCoversSeal = !PreviewBlocked && WaterPuddle.SealUnder(point, radius) != null;
            float pulse = .75f + Mathf.Sin(Time.time * (PreviewCoversSeal ? 14 : 6)) * .25f;
            Color color = !ready ? new Color(.7f, .72f, .78f, .35f) : PreviewBlocked ? new Color(1, .35f, .3f, .9f) : PreviewCoversSeal ? new Color(1, 1, 1, .95f * pulse) : WithAlpha(look.Light, .85f * pulse);
            area.transform.position = point + Vector3.up * .028f;
            area.transform.localScale = new Vector3(radius, 1, radius);
            edge.transform.position = point + Vector3.up * .03f;
            edge.transform.localScale = new Vector3(radius, 1, radius);
            edge.transform.Rotate(0, Time.deltaTime * 25, 0);
            center.transform.position = point + Vector3.up * .032f;
            Fx.SetColor(area, ready ? WithAlpha(PreviewBlocked ? new Color(1, .35f, .3f) : PreviewCoversSeal ? Color.white : look.Light, .16f) : new Color(.7f, .72f, .78f, .08f));
            Fx.SetColor(edge, color);
            Fx.SetColor(center, color);
            // Arco desde el bastón hasta el centro: dónde caerá.
            Vector3 from = wizard.transform.position + Vector3.up * 1.45f;
            float height = 1.2f + (point - from).magnitude * .12f;
            for (int i = 0; i < arc.positionCount; i++)
            {
                float t = i / (float)(arc.positionCount - 1);
                Vector3 p = Vector3.Lerp(from, point + Vector3.up * .05f, t) + Vector3.up * (4 * height * t * (1 - t));
                arc.SetPosition(i, p);
            }
            arc.startColor = WithAlpha(color, color.a * .3f);
            arc.endColor = color;
        }

        public override void HideIndicators()
        {
            if (area) area.enabled = edge.enabled = center.enabled = arc.enabled = false;
            PreviewCoversSeal = false;
        }

        public override void Ambient(Wizard wizard, float dt)
        {
            // Gotas que caen del orbe del bastón: se reconoce el agua aunque esté quieto.
            if (Random.value < dt * 5)
            {
                Vector3 staff = wizard.transform.position + wizard.transform.rotation * new Vector3(.48f, 1.4f, .3f);
                Fx.Sparks(staff, wizard.Look.Light, 1, .3f, .07f, .5f, Vector3.down);
            }
        }
    }
}
