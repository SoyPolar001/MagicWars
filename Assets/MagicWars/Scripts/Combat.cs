using UnityEngine;

namespace MagicWars
{
    /// <summary>Bandos. Nadie daña a su propio bando (tampoco a sí mismo).</summary>
    public static class Teams
    {
        public const int Player = 0;
        public const int Rival = 1;
        /// <summary>Muñecos y centinelas de la arena de entrenamiento.</summary>
        public const int Practice = 1;
        /// <summary>Daño sin bando (pruebas): afecta a cualquiera.</summary>
        public const int Neutral = -99;
        /// <summary>Estructuras como el muro de hielo: las daña cualquiera, también quien las creó.</summary>
        public const int Structure = -50;
    }

    /// <summary>Cualquier cosa que puede recibir daño de hechizos: magos, muñecos, centinelas y muros.</summary>
    public interface IDamageable
    {
        int Team { get; }
        bool Alive { get; }
        Transform transform { get; }
        bool TakeDamage(int damage, Vector3 direction, int sourceTeam);
    }

    /// <summary>Reglas de impacto compartidas por proyectiles y sellos.</summary>
    public static class CombatRules
    {
        /// <summary>
        /// Aplica un golpe: el muro de hielo recibe daño según el elemento (el fuego lo derrite más rápido);
        /// los magos pueden quedar ralentizados si el golpe entra. Devuelve si hubo daño.
        /// </summary>
        public static bool Hit(IDamageable target, int damage, Vector3 direction, int sourceTeam, Element element, float slow = 0, float slowTime = 0, float push = 0)
        {
            if (target == null || !target.Alive) return false;
            if (target is IceWall wall) return wall.TakeHit(damage, element, direction);
            if (target.Team == sourceTeam) return false;
            bool damaged = target.TakeDamage(damage, direction, sourceTeam);
            if (damaged) SpellPresentation.Impact(target.transform.position + Vector3.up * .75f, element, direction, true);
            if (damaged && slow > 0 && target is Wizard wizard) wizard.ApplySlow(slow, slowTime);
            // El empuje del agua entra aunque el golpe no haga daño por la protección tras otro golpe
            // (pero no si esquiva, ni fuera del combate).
            if (push > 0 && target is Wizard pushed && pushed.Push(direction, push)) damaged = true;
            return damaged;
        }
    }

    /// <summary>
    /// Colores y materiales de un lanzador. <see cref="Robe"/>, <see cref="Flame"/>, <see cref="Trail"/>,
    /// <see cref="Hud"/> y <see cref="Light"/> dependen del elemento; <see cref="Marker"/> identifica al jugador
    /// (naranja = tú o J1, violeta = rival o J2), aunque ambos usen el mismo elemento.
    /// </summary>
    public sealed class WizardLook
    {
        public string Name;
        public Element Element = Element.Fire;
        public Color Robe, Flame, Trail, Hud, Light, Marker;
        public float Pitch = 1;
        public Material RobeMaterial, FlameMaterial, BeltMaterial;
        /// <summary>Banda del sombrero con el color del jugador (solo en la Batalla de magos, de J1 a J6).</summary>
        public Material BandMaterial;
        /// <summary>Lugar de la batalla (0 = J1 ... 5 = J6); -1 fuera de la batalla.</summary>
        public int Slot = -1;
        /// <summary>Equipo en la batalla por equipos (0 = ▲ Triángulo, 1 = ■ Cuadrado); -1 si cada uno va por su cuenta.</summary>
        public int TeamIndex = -1;

        public static readonly Color FirstMarker = new Color(1, .45f, .18f);
        public static readonly Color SecondMarker = new Color(.74f, .45f, 1);

        public static readonly WizardLook Player = new WizardLook
        {
            Name = "TÚ",
            Robe = new Color(.65f, .13f, .12f),
            Flame = new Color(1, .32f, .055f),
            Trail = new Color(1, .55f, .12f),
            Hud = new Color(1, .45f, .18f),
            Light = new Color(1, .82f, .42f),
            Marker = FirstMarker,
            Pitch = 1,
        };

        public static readonly WizardLook Rival = new WizardLook
        {
            Name = "RIVAL",
            Robe = new Color(.34f, .15f, .6f),
            Flame = new Color(1, .22f, .5f),
            Trail = new Color(.78f, .38f, 1),
            Hud = new Color(.74f, .45f, 1),
            Light = new Color(.92f, .74f, 1),
            Marker = SecondMarker,
            Pitch = .86f,
        };

        /// <summary>Hielo para quien juega (o J1): azul claro con marcas naranjas.</summary>
        public static readonly WizardLook IcePlayer = new WizardLook
        {
            Name = "TÚ",
            Element = Element.Ice,
            Robe = new Color(.5f, .78f, .97f),
            Flame = new Color(.7f, .95f, 1),
            Trail = new Color(.5f, .86f, 1),
            Hud = new Color(.48f, .86f, 1),
            Light = new Color(.86f, .97f, 1),
            Marker = FirstMarker,
            Pitch = 1.12f,
        };

        /// <summary>Hielo para J2: azul lavanda claro con marcas violetas.</summary>
        public static readonly WizardLook IceRival = new WizardLook
        {
            Name = "J2",
            Element = Element.Ice,
            Robe = new Color(.62f, .7f, .98f),
            Flame = new Color(.8f, .86f, 1),
            Trail = new Color(.64f, .72f, 1),
            Hud = new Color(.66f, .74f, 1),
            Light = new Color(.9f, .92f, 1),
            Marker = SecondMarker,
            Pitch = .98f,
        };

        /// <summary>Agua para quien juega (o J1): azul marino profundo con marcas naranjas.</summary>
        public static readonly WizardLook WaterPlayer = new WizardLook
        {
            Name = "TÚ",
            Element = Element.Water,
            Robe = new Color(.1f, .36f, .72f),
            Flame = new Color(.25f, .68f, 1),
            Trail = new Color(.2f, .62f, 1),
            Hud = new Color(.25f, .6f, 1),
            Light = new Color(.6f, .86f, 1),
            Marker = FirstMarker,
            Pitch = .92f,
        };

        /// <summary>Agua para J2: azul índigo con marcas violetas.</summary>
        public static readonly WizardLook WaterRival = new WizardLook
        {
            Name = "J2",
            Element = Element.Water,
            Robe = new Color(.2f, .25f, .66f),
            Flame = new Color(.42f, .55f, 1),
            Trail = new Color(.4f, .5f, 1),
            Hud = new Color(.45f, .52f, 1),
            Light = new Color(.72f, .78f, 1),
            Marker = SecondMarker,
            Pitch = .84f,
        };

        /// <summary>Viento para quien juega (o J1): túnica verde menta muy clara y brillo menta.</summary>
        public static readonly WizardLook WindPlayer = new WizardLook
        {
            Name = "TÚ", Element = Element.Wind,
            Robe = new Color(.72f, .9f, .82f), Flame = new Color(.55f, 1, .8f), Trail = new Color(.7f, 1, .88f),
            Hud = new Color(.55f, 1, .78f), Light = new Color(.88f, 1, .95f), Marker = FirstMarker, Pitch = 1.18f,
        };

        /// <summary>Viento para J2: túnica gris celeste y brillo cian.</summary>
        public static readonly WizardLook WindRival = new WizardLook
        {
            Name = "J2", Element = Element.Wind,
            Robe = new Color(.62f, .8f, .9f), Flame = new Color(.6f, .95f, 1), Trail = new Color(.65f, .95f, 1),
            Hud = new Color(.6f, .9f, 1), Light = new Color(.88f, .98f, 1), Marker = SecondMarker, Pitch = 1.05f,
        };

        /// <summary>Rayo para quien juega (o J1): túnica azul noche y brillo amarillo eléctrico.</summary>
        public static readonly WizardLook LightningPlayer = new WizardLook
        {
            Name = "TÚ", Element = Element.Lightning,
            Robe = new Color(.16f, .17f, .36f), Flame = new Color(1, .86f, .25f), Trail = new Color(1, .9f, .35f),
            Hud = new Color(1, .86f, .3f), Light = new Color(1, .96f, .6f), Marker = FirstMarker, Pitch = 1.25f,
        };

        /// <summary>Rayo para J2: túnica violeta oscura y brillo ámbar.</summary>
        public static readonly WizardLook LightningRival = new WizardLook
        {
            Name = "J2", Element = Element.Lightning,
            Robe = new Color(.27f, .14f, .4f), Flame = new Color(1, .72f, .25f), Trail = new Color(1, .78f, .35f),
            Hud = new Color(1, .75f, .3f), Light = new Color(1, .9f, .6f), Marker = SecondMarker, Pitch = 1.1f,
        };

        public static readonly WizardLook Sentinel = new WizardLook
        {
            Name = "CENTINELA",
            Element = Element.Neutral,
            Robe = new Color(.65f, .13f, .12f),
            Flame = new Color(.95f, .16f, .24f),
            Trail = new Color(1, .2f, .26f),
            Hud = new Color(1, .2f, .26f),
            Light = new Color(1, .45f, .5f),
            Marker = new Color(1, .2f, .26f),
            Pitch = 1.1f,
        };

        /// <summary>
        /// Aspecto de un lugar de la Batalla de magos: el del elemento (alternando las dos túnicas) con el color del jugador
        /// en el marcador, el cinturón y una banda del sombrero. Así seis magos del mismo elemento se distinguen.
        /// </summary>
        /// <summary>Copia independiente (para cambiar el nombre o el color del marcador sin tocar el aspecto compartido).</summary>
        public WizardLook Copy() => (WizardLook)MemberwiseClone();

        public static WizardLook ForSlot(Element element, int slot, Material band)
        {
            var look = (WizardLook)For(element, slot % 2 == 1).MemberwiseClone();
            look.Name = BattleRoster.Label(slot);
            look.Marker = BattleRoster.ColorOf(slot);
            look.BandMaterial = band;
            look.BeltMaterial = band;
            look.Slot = slot;
            look.TeamIndex = BattleRoster.TeamMode ? BattleRoster.Slots[slot].Team : -1;
            return look;
        }

        /// <summary>Aspecto según el elemento y el puesto (primero = tú o J1; segundo = rival o J2).</summary>
        /// <summary>Tierra para quien juega (o J1): túnica ocre y brillo ámbar.</summary>
        public static readonly WizardLook EarthPlayer = new WizardLook
        {
            Name = "TÚ", Element = Element.Earth,
            Robe = new Color(.55f, .4f, .26f), Flame = new Color(1, .7f, .35f), Trail = new Color(.85f, .65f, .4f),
            Hud = new Color(.92f, .7f, .45f), Light = new Color(1, .85f, .6f), Marker = FirstMarker, Pitch = .8f,
        };

        /// <summary>Tierra para J2: túnica pizarra y brillo cobrizo.</summary>
        public static readonly WizardLook EarthRival = new WizardLook
        {
            Name = "J2", Element = Element.Earth,
            Robe = new Color(.4f, .38f, .36f), Flame = new Color(.95f, .55f, .3f), Trail = new Color(.8f, .55f, .4f),
            Hud = new Color(.9f, .6f, .4f), Light = new Color(1, .78f, .6f), Marker = SecondMarker, Pitch = .72f,
        };

        /// <summary>Naturaleza para quien juega (o J1): túnica verde musgo y brillo de brote.</summary>
        public static readonly WizardLook NaturePlayer = new WizardLook
        {
            Name = "TÚ", Element = Element.Nature,
            Robe = new Color(.24f, .45f, .2f), Flame = new Color(.6f, 1, .35f), Trail = new Color(.6f, .95f, .4f),
            Hud = new Color(.55f, .95f, .4f), Light = new Color(.85f, 1, .7f), Marker = FirstMarker, Pitch = 1.08f,
        };

        /// <summary>Naturaleza para J2: túnica verde oliva y brillo rosado de flor.</summary>
        public static readonly WizardLook NatureRival = new WizardLook
        {
            Name = "J2", Element = Element.Nature,
            Robe = new Color(.38f, .42f, .18f), Flame = new Color(1, .6f, .8f), Trail = new Color(.95f, .65f, .8f),
            Hud = new Color(.95f, .6f, .8f), Light = new Color(1, .85f, .92f), Marker = SecondMarker, Pitch = 1,
        };

        /// <summary>Sombra para quien juega (o J1): túnica casi negra y brillo violeta.</summary>
        public static readonly WizardLook ShadowPlayer = new WizardLook
        {
            Name = "TÚ", Element = Element.Shadow,
            Robe = new Color(.13f, .1f, .17f), Flame = new Color(.72f, .45f, 1), Trail = new Color(.6f, .35f, .9f),
            Hud = new Color(.75f, .5f, 1), Light = new Color(.88f, .75f, 1), Marker = FirstMarker, Pitch = .9f,
        };

        /// <summary>Sombra para J2: túnica gris humo y brillo magenta.</summary>
        public static readonly WizardLook ShadowRival = new WizardLook
        {
            Name = "J2", Element = Element.Shadow,
            Robe = new Color(.22f, .2f, .24f), Flame = new Color(1, .4f, .8f), Trail = new Color(.9f, .35f, .7f),
            Hud = new Color(1, .45f, .8f), Light = new Color(1, .75f, .92f), Marker = SecondMarker, Pitch = .82f,
        };

        public static WizardLook For(Element element, bool second)
        {
            if (element == Element.Earth) return second ? EarthRival : EarthPlayer;
            if (element == Element.Nature) return second ? NatureRival : NaturePlayer;
            if (element == Element.Shadow) return second ? ShadowRival : ShadowPlayer;
            if (element == Element.Ice) return second ? IceRival : IcePlayer;
            if (element == Element.Water) return second ? WaterRival : WaterPlayer;
            if (element == Element.Wind) return second ? WindRival : WindPlayer;
            if (element == Element.Lightning) return second ? LightningRival : LightningPlayer;
            return second ? Rival : Player;
        }
    }
}
