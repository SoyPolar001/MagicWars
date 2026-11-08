using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Mago de hielo: esquirla de hielo (principal: menos daño que la bola de fuego, pero ralentiza)
    /// y muro de hielo (secundario: cobertura temporal y destruible con aviso de colocación).
    /// </summary>
    public sealed class IceSpells : SpellKit
    {
        LineRenderer ghost;
        MeshRenderer ghostFill;
        float lastDenied = -10;

        IceValues V => Values.Hielo;
        public override Element Element => Element.Ice;
        public override string PrimaryName => "Esquirla de hielo";
        public override string SecondaryName => "Muro de hielo";
        public override string PrimaryInfo => $"{V.DanoEsquirla} de daño · ralentiza {V.Ralentizacion * 100:0} % durante {V.DuracionRalentizacion:0.0} s";
        public override string SecondaryInfo => $"Cobertura de {V.VidaMuro} de vida · dura {V.DuracionMuro:0} s · alcance {V.AlcanceMuro:0} m";
        public override float PrimaryCooldown => V.RecargaEsquirla;
        public override float SecondaryCooldown => V.RecargaMuro;
        public override float SecondaryRange => V.AlcanceMuro;
        public override float SecondaryMinRange => V.DistanciaMinimaMuro;
        public override Color Accent => new Color(.45f, .85f, 1);

        public override void CastPrimary(Wizard wizard, Vector3 origin, Vector3 direction)
        {
            var look = wizard.Look;
            MagicProjectile.Launch(ProjectileKind.IceShard, origin, direction, wizard.Team, wizard.Motor, Wizard.MuzzleDistance, look);
            Vector3 muzzle = origin + direction * Wizard.MuzzleDistance;
            Fx.Flash(muzzle, WithAlpha(look.Light, .85f), .45f, .09f);
            Fx.Sparks(muzzle, look.Light, 5, 2.2f, .08f, .22f, direction);
            ArenaAudio.Play(Sfx.IceCast, muzzle, .5f, .08f, look.Pitch);
        }

        /// <summary>Orientación del muro: de cara a quien lo lanza.</summary>
        public static Quaternion WallRotation(Wizard wizard, Vector3 point)
        {
            Vector3 facing = point - wizard.transform.position;
            facing.y = 0;
            if (facing.sqrMagnitude < .01f) facing = wizard.AimDirection;
            return Quaternion.LookRotation(facing.normalized);
        }

        public override bool CastSecondary(Wizard wizard, Vector3 point)
        {
            var rotation = WallRotation(wizard, point);
            if (!IceWall.CanPlace(point, rotation, out string reason))
            {
                // La pulsación se recuerda 0,15 s: el aviso se muestra una sola vez.
                if (Time.time - lastDenied > .5f)
                {
                    lastDenied = Time.time;
                    Fx.Text(point + Vector3.up * 1.2f, "No cabe: " + reason, new Color(1, .55f, .5f), .8f);
                    ArenaAudio.Play(Sfx.Denied, point, .6f, 0);
                }
                return false;
            }
            IceWall.Cast(point, rotation, wizard);
            Fx.Sparks(wizard.transform.position + Vector3.up * 1.4f, wizard.Look.Light, 6, 2, .1f, .3f, Vector3.up);
            return true;
        }

        public override void BuildIndicators(Wizard wizard, Transform parent)
        {
            var obj = new GameObject("Silueta del muro");
            obj.transform.SetParent(parent, false);
            ghost = obj.AddComponent<LineRenderer>();
            ghost.sharedMaterial = Fx.Solid;
            ghost.loop = true;
            ghost.positionCount = 4;
            ghost.widthMultiplier = .07f;
            ghost.useWorldSpace = true;
            ghost.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ghost.receiveShadows = false;
            ghost.enabled = false;
            ghostFill = Fx.Flat("Centro del puntero", Fx.Disc, wizard.transform.position, .14f, wizard.Look.Light, parent);
        }

        public override void UpdateIndicators(Wizard wizard, bool show)
        {
            if (!ghost) return;
            ghost.enabled = ghostFill.enabled = show;
            if (!show) return;
            Vector3 point = wizard.TargetPoint;
            var rotation = WallRotation(wizard, point);
            bool ready = wizard.SecondaryWait <= 0;
            bool fits = IceWall.CanPlace(point, rotation, out _);
            Vector3 half = new Vector3(V.LargoMuro * .5f, 0, V.GrosorMuro * .5f);
            for (int i = 0; i < 4; i++)
            {
                var corner = new Vector3(i == 0 || i == 3 ? -half.x : half.x, 0, i < 2 ? -half.z : half.z);
                ghost.SetPosition(i, point + rotation * corner + Vector3.up * .05f);
            }
            float pulse = .75f + Mathf.Sin(Time.time * 6) * .25f;
            Color color = !ready ? new Color(.7f, .72f, .78f, .35f) : fits ? WithAlpha(wizard.Look.Light, .85f * pulse) : new Color(1, .35f, .35f, .8f);
            ghost.startColor = ghost.endColor = color;
            ghostFill.transform.position = point + Vector3.up * .035f;
            Fx.SetColor(ghostFill, color);
        }

        public override void HideIndicators()
        {
            if (ghost) ghost.enabled = false;
            if (ghostFill) ghostFill.enabled = false;
        }

        public override void Ambient(Wizard wizard, float dt)
        {
            // Copos que caen alrededor del mago de hielo: se reconoce aunque esté quieto.
            if (Random.value < dt * 6)
                Fx.Sparks(wizard.transform.position + new Vector3(Random.Range(-.4f, .4f), 1.6f, Random.Range(-.4f, .4f)), wizard.Look.Light, 1, .3f, .07f, .7f, Vector3.down);
        }
    }
}
