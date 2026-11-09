using System.Collections.Generic;
using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Mago de fuego: bola de fuego, sello de brasas (los dos de siempre, con los mismos valores) y abanico de brasas
    /// (cono corto de brasas; cada rival recibe como mucho un impacto por lanzamiento).
    /// </summary>
    public sealed class FireSpells : SpellKit
    {
        MeshRenderer sealRing, sealCenter, sealFill;
        LineRenderer fanEdge;

        FireValues V => Values.Fuego;
        public override Element Element => Element.Fire;
        public override Color Accent => new Color(.98f, .55f, .16f);

        protected override bool Cast(SpellId id, Wizard wizard, Vector3 origin, Vector3 direction, Vector3 point)
        {
            var look = wizard.Look;
            Vector3 muzzle = origin + direction * Wizard.MuzzleDistance;
            switch (id)
            {
                case SpellId.Fireball:
                    MagicProjectile.Launch(ProjectileKind.Fireball, origin, direction, wizard.Team, wizard.Motor, Wizard.MuzzleDistance, look);
                    Fx.Flash(muzzle, WithAlpha(look.Light, .9f), .55f, .1f);
                    Fx.Sparks(muzzle, look.Trail, 4, 2.5f, .12f, .25f, direction);
                    ArenaAudio.Play(Sfx.Fire, muzzle, .55f, .1f, look.Pitch);
                    return true;
                case SpellId.EmberSeal:
                    EmberSeal.Cast(point, wizard.Team, wizard.Look);
                    Fx.Sparks(wizard.transform.position + Vector3.up * 1.4f, wizard.Look.Light, 6, 2, .12f, .3f, Vector3.up);
                    return true;
                case SpellId.EmberFan:
                    // Varias brasas repartidas en un cono; comparten un registro de impactos: un rival, un impacto.
                    var group = new HashSet<IDamageable>();
                    int count = Mathf.Max(2, V.BrasasAbanico);
                    for (int i = 0; i < count; i++)
                    {
                        float angle = Mathf.Lerp(-V.AnguloAbanico * .5f, V.AnguloAbanico * .5f, i / (float)(count - 1));
                        var shot = MagicProjectile.Launch(ProjectileKind.EmberShard, origin, Quaternion.Euler(0, angle, 0) * direction, wizard.Team, wizard.Motor, Wizard.MuzzleDistance * .6f, look);
                        shot.HitGroup = group;
                    }
                    Fx.Flash(muzzle, WithAlpha(look.Light, .95f), .8f, .12f);
                    Fx.Sparks(muzzle, look.Trail, 10, 4f, .14f, .3f, direction);
                    ArenaAudio.Play(Sfx.Fire, muzzle, .7f, .05f, look.Pitch * .8f);
                    FanCasts++;
                    return true;
            }
            return false;
        }

        /// <summary>Lanzamientos del abanico (para las pruebas).</summary>
        public static int FanCasts;

        public override void BuildIndicators(Wizard wizard, Transform parent)
        {
            Vector3 p = wizard.transform.position;
            sealFill = Fx.Flat("Recarga del sello", Fx.Disc, p, .01f, new Color(1, .5f, .15f, .2f), parent);
            sealRing = Fx.Flat("Área del sello", Fx.Ring, p, EmberSeal.Radius, Fx.GoldLight, parent);
            sealCenter = Fx.Flat("Centro del puntero", Fx.Disc, p, .14f, Fx.GoldLight, parent);
            var obj = new GameObject("Cono del abanico");
            obj.transform.SetParent(parent, false);
            fanEdge = obj.AddComponent<LineRenderer>();
            fanEdge.sharedMaterial = Fx.Solid;
            fanEdge.positionCount = 12;
            fanEdge.widthMultiplier = .045f;
            fanEdge.useWorldSpace = true;
            fanEdge.loop = true;
            fanEdge.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            fanEdge.enabled = false;
        }

        public override void UpdateIndicators(Wizard wizard, bool show)
        {
            if (!sealRing) return;
            bool seal = show && Equipped(SpellId.EmberSeal), fan = show && Equipped(SpellId.EmberFan);
            sealRing.enabled = sealCenter.enabled = seal;
            fanEdge.enabled = fan;
            var look = wizard.Look;
            if (fan)
            {
                // Contorno del cono del abanico delante del mago (se ve gris mientras recarga).
                bool fanReady = WaitFor(wizard, SpellId.EmberFan) <= 0;
                Vector3 c = wizard.transform.position + Vector3.up * .06f;
                fanEdge.SetPosition(0, c);
                for (int i = 0; i < 11; i++)
                {
                    float a = Mathf.Lerp(-V.AnguloAbanico * .5f, V.AnguloAbanico * .5f, i / 10f);
                    fanEdge.SetPosition(i + 1, c + Quaternion.Euler(0, a, 0) * wizard.AimDirection * V.AlcanceAbanico);
                }
                fanEdge.startColor = fanEdge.endColor = fanReady ? WithAlpha(look.Light, .35f) : new Color(.7f, .72f, .78f, .15f);
            }
            if (!seal) { sealFill.enabled = false; return; }
            Vector3 point = ClampPoint(wizard, wizard.TargetPoint, SpellBook.Get(SpellId.EmberSeal)) + Vector3.up * .03f;
            float wait = WaitFor(wizard, SpellId.EmberSeal);
            bool ready = wait <= 0;
            float radius = EmberSeal.Radius;
            sealRing.transform.position = point;
            sealRing.transform.localScale = new Vector3(radius, 1, radius);
            sealCenter.transform.position = point + Vector3.up * .002f;
            sealFill.transform.position = point + Vector3.up * .001f;
            float pulse = .8f + Mathf.Sin(Time.time * 6) * .2f;
            Fx.SetColor(sealRing, ready ? WithAlpha(look.Light, .85f * pulse) : new Color(.7f, .72f, .78f, .35f));
            Fx.SetColor(sealCenter, ready ? WithAlpha(look.Light, .9f) : new Color(.7f, .72f, .78f, .4f));
            // Mientras recarga, el disco interior se llena mostrando cuánto falta.
            sealFill.enabled = !ready;
            float charge = 1 - wait / Mathf.Max(.01f, V.RecargaSello);
            sealFill.transform.localScale = new Vector3(radius * charge, 1, radius * charge);
        }

        public override void HideIndicators()
        {
            if (sealRing) sealRing.enabled = sealCenter.enabled = sealFill.enabled = false;
            if (fanEdge) fanEdge.enabled = false;
        }
    }
}
