using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Lanzamiento de los 25 hechizos de la ampliación (dos más por clase original y las clases de tierra, naturaleza y sombra).
    /// Los kits de cada clase delegan aquí; las recargas y las reglas comunes las sigue aplicando <see cref="Wizard"/>.
    /// </summary>
    public static class NewSpells
    {
        public static bool Handles(SpellId id) => id >= SpellId.EmberTrail;
        static float lastDenied = -10;

        public static bool Cast(SpellId id, Wizard wizard, Vector3 origin, Vector3 direction, Vector3 point)
        {
            var look = wizard.Look;
            Vector3 muzzle = origin + direction * Wizard.MuzzleDistance;
            switch (id)
            {
                // ---------- Fuego ----------
                case SpellId.EmberTrail: EmberTrail.Cast(wizard); return true;
                case SpellId.FlameNova: FlameNova.Cast(wizard); return true;
                // ---------- Hielo ----------
                case SpellId.FrostMirror:
                {
                    var rotation = IceSpells.WallRotation(wizard, point);
                    if (!IceWall.CanPlaceVariant(point, rotation, IceWall.Variant.Mirror, out string reason)) return Denied(point, reason);
                    IceWall.CastVariant(point, rotation, wizard, IceWall.Variant.Mirror);
                    return true;
                }
                case SpellId.FrostPrison: FrostPrison.Cast(wizard, point); return true;
                // ---------- Agua ----------
                case SpellId.GuardBubble:
                {
                    // Al aliado más cercano al punto (a 2,5 m como mucho); si no hay ninguno, a quien la lanza.
                    Wizard target = wizard;
                    float best = 2.5f;
                    foreach (var w in ArenaWorld.Wizards)
                    {
                        if (!w || w.IsDead || w.Team != wizard.Team) continue;
                        float d = (Flat(w.transform.position) - Flat(point)).magnitude;
                        if (d < best) { best = d; target = w; }
                    }
                    target.GrantBubble(ElementSettings.Water.DuracionBurbuja, wizard);
                    BubbleCasts++;
                    if (target != wizard) BubblesOnAllies++;
                    return true;
                }
                case SpellId.BreakingWave: BreakingWave.Cast(wizard, origin, direction); return true;
                // ---------- Viento ----------
                case SpellId.CrossCut: CrossCut.Cast(wizard, point); return true;
                case SpellId.HurricaneEye: HurricaneEye.Cast(wizard); return true;
                // ---------- Rayo ----------
                case SpellId.VoltLance: VoltLance.Cast(wizard, direction); return true;
                case SpellId.ConductorArc: ConductorArc.Cast(wizard, point); return true;
                // ---------- Tierra ----------
                case SpellId.Pebble: return Shot(ProjectileKind.Pebble, wizard, origin, direction, Sfx.Impact, .7f);
                case SpellId.RockPillar:
                {
                    var rotation = IceSpells.WallRotation(wizard, point);
                    if (!IceWall.CanPlaceVariant(point, rotation, IceWall.Variant.Pillar, out string reason)) return Denied(point, reason);
                    IceWall.CastVariant(point, rotation, wizard, IceWall.Variant.Pillar);
                    return true;
                }
                case SpellId.SeismicFault: SeismicFault.Cast(wizard, direction); return true;
                case SpellId.StoneCarapace: wizard.GrantCarapace(ElementSettings.Earth.DuracionCoraza); CarapaceCasts++; return true;
                case SpellId.Rockfall: Rockfall.Cast(wizard, point); return true;
                // ---------- Naturaleza ----------
                case SpellId.Thorn: return Shot(ProjectileKind.Thorn, wizard, origin, direction, Sfx.IceCast, 1.3f);
                case SpellId.Roots: RootSnare.Cast(wizard, point); return true;
                case SpellId.LifeFlower:
                    if (!AreaHits.FreeSpot(point, .4f, out string flowerReason)) return Denied(point, flowerReason);
                    LifeFlower.Plant(wizard, point);
                    return true;
                case SpellId.SeedPod:
                    if (!AreaHits.FreeSpot(point, .35f, out string podReason)) return Denied(point, podReason);
                    SeedPod.Plant(wizard, point);
                    return true;
                case SpellId.Bramble: Bramble.Cast(wizard, point); return true;
                // ---------- Sombra ----------
                case SpellId.ShadowDart: return Shot(ProjectileKind.ShadowDart, wizard, origin, direction, Sfx.Dash, 1.5f);
                case SpellId.Decoy:
                    if (!AreaHits.FreeSpot(point, .45f, out string decoyReason)) return Denied(point, decoyReason);
                    Decoy.Create(wizard, point);
                    return true;
                case SpellId.PenumbraMark: return Shot(ProjectileKind.ShadowMark, wizard, origin, direction, Sfx.WallFade, 1.7f);
                case SpellId.DarkEcho: DarkEcho.Cast(wizard, point); return true;
                case SpellId.ShadowVeil: ShadowVeil.Cast(wizard, point); return true;
                // ---------- Ataques de la etapa «40 hechizos de ataque» ----------
                case SpellId.GlacialRidge: GlacialRidge.Cast(wizard, direction); return true;
                case SpellId.Fragmentation: Fragmentation.Cast(wizard, point); return true;
                case SpellId.IceDisc: IceDisc.Cast(wizard, direction); return true;
                case SpellId.IceFangs: IceFangs.Cast(wizard, point); return true;
                case SpellId.Geyser: Geyser.Cast(wizard, point); return true;
                case SpellId.PressureBubble: PressureBubble.Cast(wizard, point); return true;
                case SpellId.GaleSlash: GaleSlash.Cast(wizard, direction); return true;
                case SpellId.WanderingTornado: WanderingTornado.Cast(wizard, direction); return true;
                case SpellId.BasaltStake: BasaltStake.Cast(wizard, point); return true;
                case SpellId.QuarryHammer: QuarryHammer.Cast(wizard, direction); return true;
                case SpellId.BriarLash: BriarLash.Cast(wizard, direction); return true;
                case SpellId.CarnivorousFlower:
                    if (!AreaHits.FreeSpot(point, .4f, out string carnivoreReason)) return Denied(point, carnivoreReason);
                    CarnivorousFlower.Plant(wizard, point);
                    return true;
                case SpellId.SpectralExecutioner: SpectralExecutioner.Cast(wizard, point); return true;
                case SpellId.UmbralFissure: UmbralFissure.Cast(wizard, direction); return true;
            }
            return false;
        }

        public static int BubbleCasts, BubblesOnAllies, CarapaceCasts;

        static bool Shot(ProjectileKind kind, Wizard wizard, Vector3 origin, Vector3 direction, Sfx sound, float pitch)
        {
            var look = wizard.Look;
            MagicProjectile.Launch(kind, origin, direction, wizard.Team, wizard.Motor, Wizard.MuzzleDistance, look);
            Vector3 muzzle = origin + direction * Wizard.MuzzleDistance;
            Fx.Flash(muzzle, new Color(look.Light.r, look.Light.g, look.Light.b, .85f), .45f, .08f);
            Fx.Sparks(muzzle, look.Trail, 4, 2.5f, .08f, .22f, direction);
            ArenaAudio.Play(sound, muzzle, .55f, .08f, look.Pitch * pitch);
            return true;
        }

        static bool Denied(Vector3 point, string reason)
        {
            if (Time.time - lastDenied > .5f)
            {
                lastDenied = Time.time;
                Fx.Text(point + Vector3.up * 1.2f, "No cabe: " + reason, new Color(1, .55f, .5f), .8f);
                ArenaAudio.Play(Sfx.Denied, point, .6f, 0);
            }
            return false;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
    }

    /// <summary>Mago de tierra: guijarro, pilar de roca, falla sísmica, coraza pétrea y derrumbe.</summary>
    public sealed class EarthSpells : SpellKit
    {
        public override Element Element => Element.Earth;
        public override Color Accent => new Color(.86f, .66f, .42f);
        protected override bool Cast(SpellId id, Wizard wizard, Vector3 origin, Vector3 direction, Vector3 point) => NewSpells.Cast(id, wizard, origin, direction, point);

        public override void Ambient(Wizard wizard, float dt)
        {
            // Polvo y piedrecillas a los pies.
            if (Random.value < dt * 4) Fx.Sparks(wizard.transform.position + new Vector3(Random.Range(-.4f, .4f), .1f, Random.Range(-.4f, .4f)), new Color(.6f, .5f, .4f), 1, .8f, .07f, .4f, Vector3.up);
        }
    }

    /// <summary>Mago de naturaleza: espina, raíces, flor vital, vaina explosiva y zarzal.</summary>
    public sealed class NatureSpells : SpellKit
    {
        public override Element Element => Element.Nature;
        public override Color Accent => new Color(.5f, .92f, .4f);
        protected override bool Cast(SpellId id, Wizard wizard, Vector3 origin, Vector3 direction, Vector3 point) => NewSpells.Cast(id, wizard, origin, direction, point);

        public override void Ambient(Wizard wizard, float dt)
        {
            // Hojas que caen alrededor del sombrero.
            if (Random.value < dt * 3) Fx.Sparks(wizard.transform.position + new Vector3(Random.Range(-.5f, .5f), 1.9f, Random.Range(-.5f, .5f)), new Color(.5f, .85f, .35f), 1, .4f, .09f, .9f, Vector3.down);
        }
    }

    /// <summary>Mago de sombra: dardo umbrío, señuelo, marca de penumbra, eco oscuro y velo de sombras.</summary>
    public sealed class ShadowSpells : SpellKit
    {
        public override Element Element => Element.Shadow;
        public override Color Accent => new Color(.75f, .5f, 1);
        protected override bool Cast(SpellId id, Wizard wizard, Vector3 origin, Vector3 direction, Vector3 point) => NewSpells.Cast(id, wizard, origin, direction, point);

        public override void Ambient(Wizard wizard, float dt)
        {
            // Jirones oscuros que suben de la capa.
            if (Random.value < dt * 5) Fx.Embers(wizard.transform.position + Vector3.up * .3f, new Color(.25f, .12f, .35f), 1, .3f, .2f, .7f);
        }
    }
}
