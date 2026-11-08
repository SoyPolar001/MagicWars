using UnityEngine;

namespace MagicWars
{
    /// <summary>Mago de fuego: bola de fuego (principal) y sello de brasas (secundario). Mismo comportamiento que antes.</summary>
    public sealed class FireSpells : SpellKit
    {
        MeshRenderer sealRing, sealCenter, sealFill;

        FireValues V => Values.Fuego;
        public override Element Element => Element.Fire;
        public override string PrimaryName => "Bola de fuego";
        public override string SecondaryName => "Sello de brasas";
        public override string PrimaryInfo => $"{V.DanoBola} de daño · recarga {V.RecargaBola:0.00} s · derrite el muro de hielo";
        public override string SecondaryInfo => $"{V.DanoSello} de daño en área · aviso {V.AvisoSello:0.0} s · alcance {V.AlcanceSello:0} m";
        public override float PrimaryCooldown => V.RecargaBola;
        public override float SecondaryCooldown => V.RecargaSello;
        public override float SecondaryRange => V.AlcanceSello;
        public override Color Accent => new Color(.98f, .55f, .16f);

        public override void CastPrimary(Wizard wizard, Vector3 origin, Vector3 direction)
        {
            var look = wizard.Look;
            MagicProjectile.Launch(ProjectileKind.Fireball, origin, direction, wizard.Team, wizard.Motor, Wizard.MuzzleDistance, look);
            Vector3 muzzle = origin + direction * Wizard.MuzzleDistance;
            Fx.Flash(muzzle, WithAlpha(look.Light, .9f), .55f, .1f);
            Fx.Sparks(muzzle, look.Trail, 4, 2.5f, .12f, .25f, direction);
            ArenaAudio.Play(Sfx.Fire, muzzle, .55f, .1f, look.Pitch);
        }

        public override bool CastSecondary(Wizard wizard, Vector3 point)
        {
            EmberSeal.Cast(point, wizard.Team, wizard.Look);
            Fx.Sparks(wizard.transform.position + Vector3.up * 1.4f, wizard.Look.Light, 6, 2, .12f, .3f, Vector3.up);
            return true;
        }

        public override void BuildIndicators(Wizard wizard, Transform parent)
        {
            Vector3 p = wizard.transform.position;
            sealFill = Fx.Flat("Recarga del sello", Fx.Disc, p, .01f, new Color(1, .5f, .15f, .2f), parent);
            sealRing = Fx.Flat("Área del sello", Fx.Ring, p, EmberSeal.Radius, Fx.GoldLight, parent);
            sealCenter = Fx.Flat("Centro del puntero", Fx.Disc, p, .14f, Fx.GoldLight, parent);
        }

        public override void UpdateIndicators(Wizard wizard, bool show)
        {
            if (!sealRing) return;
            sealRing.enabled = sealCenter.enabled = show;
            if (!show) { sealFill.enabled = false; return; }
            var look = wizard.Look;
            Vector3 seal = wizard.TargetPoint + Vector3.up * .03f;
            bool ready = wizard.SecondaryWait <= 0;
            float radius = EmberSeal.Radius;
            sealRing.transform.position = seal;
            sealRing.transform.localScale = new Vector3(radius, 1, radius);
            sealCenter.transform.position = seal + Vector3.up * .002f;
            sealFill.transform.position = seal + Vector3.up * .001f;
            float pulse = .8f + Mathf.Sin(Time.time * 6) * .2f;
            Fx.SetColor(sealRing, ready ? WithAlpha(look.Light, .85f * pulse) : new Color(.7f, .72f, .78f, .35f));
            Fx.SetColor(sealCenter, ready ? WithAlpha(look.Light, .9f) : new Color(.7f, .72f, .78f, .4f));
            // Mientras recarga, el disco interior se llena mostrando cuánto falta.
            sealFill.enabled = !ready;
            float charge = 1 - wizard.SecondaryWait / Mathf.Max(.01f, SecondaryCooldown);
            sealFill.transform.localScale = new Vector3(radius * charge, 1, radius * charge);
        }

        public override void HideIndicators()
        {
            if (sealRing) sealRing.enabled = sealCenter.enabled = sealFill.enabled = false;
        }
    }
}
