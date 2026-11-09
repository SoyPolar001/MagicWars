using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Mago de viento: cuchilla de aire (búmeran que va y vuelve; un impacto por rival en cada trayecto), paso de vendaval
    /// (desplazamiento lateral que respeta los obstáculos) y remolino (zona breve que desvía los proyectiles rivales).
    /// </summary>
    public sealed class WindSpells : SpellKit
    {
        MeshRenderer whirlRing, whirlCenter;
        LineRenderer reach;

        WindValues V => Values.Viento ??= new WindValues();
        public override Element Element => Element.Wind;
        public override Color Accent => new Color(.55f, 1, .8f);

        protected override bool Cast(SpellId id, Wizard wizard, Vector3 origin, Vector3 direction, Vector3 point)
        {
            var look = wizard.Look;
            switch (id)
            {
                case SpellId.AirBlade:
                    AirBlade.Throw(wizard, origin + direction * Wizard.MuzzleDistance, direction);
                    Fx.Sparks(origin + direction * Wizard.MuzzleDistance, look.Light, 6, 3, .08f, .25f, direction);
                    ArenaAudio.Play(Sfx.Dash, origin, .6f, .06f, look.Pitch * 1.25f);
                    return true;
                case SpellId.GaleStep:
                    // Hacia el lado al que se mueve (respecto a donde apunta); si está quieto, a su derecha.
                    Vector3 right = new Vector3(wizard.AimDirection.z, 0, -wizard.AimDirection.x);
                    float side = Vector3.Dot(wizard.LastMoveInput, right);
                    Vector3 dir = Mathf.Abs(side) > .15f ? right * Mathf.Sign(side) : right;
                    wizard.Gust(dir, V.DistanciaPaso);
                    return true;
                case SpellId.Whirlwind:
                    Whirlwind.Cast(WaterPuddle.ClampToArena(point), wizard);
                    return true;
            }
            return false;
        }

        public override void BuildIndicators(Wizard wizard, Transform parent)
        {
            Vector3 p = wizard.transform.position;
            whirlRing = Fx.Flat("Zona del remolino", Fx.DashedRing, p, V.RadioRemolino, wizard.Look.Light, parent);
            whirlCenter = Fx.Flat("Centro del puntero", Fx.Disc, p, .14f, wizard.Look.Light, parent);
            var obj = new GameObject("Alcance de la cuchilla");
            obj.transform.SetParent(parent, false);
            reach = obj.AddComponent<LineRenderer>();
            reach.sharedMaterial = Fx.Solid;
            reach.positionCount = 2;
            reach.widthMultiplier = .06f;
            reach.useWorldSpace = true;
            reach.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            reach.enabled = false;
        }

        public override void UpdateIndicators(Wizard wizard, bool show)
        {
            if (!whirlRing) return;
            bool whirl = show && Equipped(SpellId.Whirlwind), blade = show && Equipped(SpellId.AirBlade);
            whirlRing.enabled = whirlCenter.enabled = whirl;
            reach.enabled = blade;
            var look = wizard.Look;
            if (blade)
            {
                // Marca hasta dónde llega la cuchilla antes de volver.
                Vector3 a = wizard.transform.position + Vector3.up * .06f + wizard.AimDirection * (V.AlcanceCuchilla - .35f);
                reach.SetPosition(0, a - new Vector3(wizard.AimDirection.z, 0, -wizard.AimDirection.x) * .45f);
                reach.SetPosition(1, a + new Vector3(wizard.AimDirection.z, 0, -wizard.AimDirection.x) * .45f);
                bool bladeReady = WaitFor(wizard, SpellId.AirBlade) <= 0;
                reach.startColor = reach.endColor = bladeReady ? WithAlpha(look.Light, .6f) : new Color(.7f, .72f, .78f, .25f);
            }
            if (!whirl) return;
            Vector3 point = WaterPuddle.ClampToArena(ClampPoint(wizard, wizard.TargetPoint, SpellBook.Get(SpellId.Whirlwind)));
            bool ready = WaitFor(wizard, SpellId.Whirlwind) <= 0;
            whirlRing.transform.position = point + Vector3.up * .03f;
            whirlRing.transform.localScale = new Vector3(V.RadioRemolino, 1, V.RadioRemolino);
            whirlRing.transform.Rotate(0, Time.deltaTime * 140, 0);
            whirlCenter.transform.position = point + Vector3.up * .032f;
            float pulse = .75f + Mathf.Sin(Time.time * 6) * .25f;
            Color color = ready ? WithAlpha(look.Light, .8f * pulse) : new Color(.7f, .72f, .78f, .3f);
            Fx.SetColor(whirlRing, color);
            Fx.SetColor(whirlCenter, color);
        }

        public override void HideIndicators()
        {
            if (whirlRing) whirlRing.enabled = whirlCenter.enabled = false;
            if (reach) reach.enabled = false;
        }

        public override void Ambient(Wizard wizard, float dt)
        {
            // Ráfagas que giran alrededor del mago de viento.
            if (Random.value < dt * 6)
            {
                float a = Random.value * Mathf.PI * 2;
                Vector3 p = wizard.transform.position + new Vector3(Mathf.Cos(a) * .55f, Random.Range(.3f, 1.5f), Mathf.Sin(a) * .55f);
                Fx.Sparks(p, wizard.Look.Light, 1, .9f, .06f, .4f, new Vector3(-Mathf.Sin(a), .2f, Mathf.Cos(a)));
            }
        }
    }

    /// <summary>
    /// Mago de rayo: chispa (disparo muy rápido y preciso), descarga en cadena (rayo instantáneo que salta a un segundo rival
    /// cercano si hay línea de visión) y baliza de tormenta (marca el suelo y descarga tras un aviso visible y audible).
    /// </summary>
    public sealed class LightningSpells : SpellKit
    {
        MeshRenderer beaconRing, beaconCenter;
        LineRenderer chainReach;

        LightningValues V => Values.Rayo ??= new LightningValues();
        public override Element Element => Element.Lightning;
        public override Color Accent => new Color(1, .88f, .3f);

        protected override bool Cast(SpellId id, Wizard wizard, Vector3 origin, Vector3 direction, Vector3 point)
        {
            var look = wizard.Look;
            Vector3 muzzle = origin + direction * Wizard.MuzzleDistance;
            switch (id)
            {
                case SpellId.Spark:
                    MagicProjectile.Launch(ProjectileKind.Spark, origin, direction, wizard.Team, wizard.Motor, Wizard.MuzzleDistance, look);
                    Fx.Flash(muzzle, WithAlpha(look.Light, .9f), .4f, .06f);
                    Fx.Sparks(muzzle, look.Light, 5, 4f, .06f, .18f, direction);
                    ArenaAudio.Play(Sfx.IceCast, muzzle, .5f, .1f, look.Pitch * 1.6f);
                    return true;
                case SpellId.ChainLightning:
                    ChainLightning.Fire(wizard, origin, direction);
                    return true;
                case SpellId.StormBeacon:
                    StormBeacon.Cast(WaterPuddle.ClampToArena(point), wizard);
                    return true;
            }
            return false;
        }

        public override void BuildIndicators(Wizard wizard, Transform parent)
        {
            Vector3 p = wizard.transform.position;
            beaconRing = Fx.Flat("Zona de la baliza", Fx.Ring, p, V.RadioBaliza, wizard.Look.Light, parent);
            beaconCenter = Fx.Flat("Centro del puntero", Fx.Disc, p, .14f, wizard.Look.Light, parent);
            var obj = new GameObject("Alcance de la descarga");
            obj.transform.SetParent(parent, false);
            chainReach = obj.AddComponent<LineRenderer>();
            chainReach.sharedMaterial = Fx.Solid;
            chainReach.positionCount = 2;
            chainReach.widthMultiplier = .06f;
            chainReach.useWorldSpace = true;
            chainReach.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            chainReach.enabled = false;
        }

        public override void UpdateIndicators(Wizard wizard, bool show)
        {
            if (!beaconRing) return;
            bool beacon = show && Equipped(SpellId.StormBeacon), chain = show && Equipped(SpellId.ChainLightning);
            beaconRing.enabled = beaconCenter.enabled = beacon;
            chainReach.enabled = chain;
            var look = wizard.Look;
            if (chain)
            {
                Vector3 a = wizard.transform.position + Vector3.up * .06f + wizard.AimDirection * V.AlcanceDescarga;
                Vector3 side = new Vector3(wizard.AimDirection.z, 0, -wizard.AimDirection.x) * .35f;
                chainReach.SetPosition(0, a - side);
                chainReach.SetPosition(1, a + side);
                bool ready = WaitFor(wizard, SpellId.ChainLightning) <= 0;
                chainReach.startColor = chainReach.endColor = ready ? WithAlpha(look.Light, .65f) : new Color(.7f, .72f, .78f, .25f);
            }
            if (!beacon) return;
            Vector3 point = WaterPuddle.ClampToArena(ClampPoint(wizard, wizard.TargetPoint, SpellBook.Get(SpellId.StormBeacon)));
            bool beaconReady = WaitFor(wizard, SpellId.StormBeacon) <= 0;
            beaconRing.transform.position = point + Vector3.up * .03f;
            beaconRing.transform.localScale = new Vector3(V.RadioBaliza, 1, V.RadioBaliza);
            beaconCenter.transform.position = point + Vector3.up * .032f;
            float pulse = .75f + Mathf.Sin(Time.time * 8) * .25f;
            Color color = beaconReady ? WithAlpha(look.Light, .85f * pulse) : new Color(.7f, .72f, .78f, .3f);
            Fx.SetColor(beaconRing, color);
            Fx.SetColor(beaconCenter, color);
        }

        public override void HideIndicators()
        {
            if (beaconRing) beaconRing.enabled = beaconCenter.enabled = false;
            if (chainReach) chainReach.enabled = false;
        }

        public override void Ambient(Wizard wizard, float dt)
        {
            // Chispazos breves alrededor del sombrero y del bastón.
            if (Random.value < dt * 5)
            {
                Vector3 p = wizard.transform.position + new Vector3(Random.Range(-.45f, .45f), Random.Range(1.2f, 1.9f), Random.Range(-.45f, .45f));
                Fx.Sparks(p, wizard.Look.Light, 2, 2.2f, .05f, .15f);
            }
        }
    }
}
