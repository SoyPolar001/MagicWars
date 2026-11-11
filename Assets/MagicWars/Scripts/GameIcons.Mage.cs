using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Retratos de los magos para la interfaz (menú, sala, elección y resultado): una silueta por clase dibujada en capas
    /// (túnica y sombrero, adornos, cara, bastón y brillo) que la interfaz tiñe con el color de la clase. Cada clase se reconoce
    /// por la forma: sombrero de llama (fuego), hombreras de cristal (hielo), bajo de ola (agua), ala muy ancha y bufanda (viento),
    /// sombrero en zigzag (rayo), sombrero bajo y hombreras de roca (tierra), corona de hojas (naturaleza) y capucha con capa (sombra).
    /// </summary>
    public static partial class GameIcons
    {
        public enum MagePart { Body, Trim, Face, Staff, Glow }
        const int MageRes = 160;

        public static Texture2D Mage(Element element, MagePart part) => Get("mago." + element + "." + part, p => DrawMage(p, element, part), MageRes);

        static void DrawMage(Painter p, Element e, MagePart part)
        {
            bool hood = e == Element.Shadow;
            switch (part)
            {
                case MagePart.Body:
                    // Túnica.
                    if (hood) p.Draw(Poly(.26f, .05f, .74f, .05f, .62f, .55f, .38f, .55f));
                    else p.Draw(Poly(.31f, .07f, .69f, .07f, .6f, .53f, .4f, .53f));
                    // Mangas.
                    p.Draw(Seg(.42f, .48f, .3f, .33f, .07f));
                    p.Draw(Seg(.58f, .48f, .71f, .36f, .07f));
                    // Sombrero (o capucha).
                    switch (e)
                    {
                        case Element.Shadow: p.Draw(Circle(.5f, .6f, .12f)); p.Draw(Poly(.4f, .66f, .6f, .66f, .5f, .8f)); break;
                        case Element.Earth: p.Draw(Box(.5f, .6f, .22f, .028f)); p.Draw(Poly(.37f, .6f, .63f, .6f, .57f, .73f, .43f, .73f)); break;
                        case Element.Wind: p.Draw(Box(.5f, .6f, .28f, .02f)); p.Draw(Poly(.38f, .6f, .62f, .6f, .53f, .9f)); break;
                        case Element.Lightning: p.Draw(Box(.5f, .6f, .19f, .025f)); p.Draw(Poly(.38f, .6f, .62f, .6f, .56f, .71f, .63f, .77f, .5f, .96f, .49f, .8f, .4f, .75f)); break;
                        default: p.Draw(Box(.5f, .6f, .2f, .026f)); p.Draw(Poly(.37f, .6f, .63f, .6f, .52f, .93f)); break;
                    }
                    if (e == Element.Earth) { p.Draw(Box(.33f, .5f, .07f, .045f)); p.Draw(Box(.67f, .5f, .07f, .045f)); }
                    // La cara se recorta del sombrero.
                    p.Erase(Circle(.5f, .55f, .07f));
                    break;
                case MagePart.Trim:
                    switch (e)
                    {
                        case Element.Fire: p.Draw(Poly(.52f, .93f, .47f, .99f, .5f, .9f, .44f, .93f, .5f, .84f, .58f, .9f)); p.Draw(Box(.5f, .1f, .18f, .02f)); break;
                        case Element.Ice: p.Draw(Poly(.33f, .5f, .4f, .5f, .35f, .63f)); p.Draw(Poly(.6f, .5f, .67f, .5f, .65f, .63f)); p.Draw(Poly(.28f, .48f, .34f, .48f, .29f, .58f)); break;
                        case Element.Water: p.Draw(Path(.025f, .32f, .12f, .38f, .16f, .44f, .12f, .5f, .16f, .56f, .12f, .62f, .16f, .68f, .12f)); p.Draw(Circle(.5f, .62f, .025f)); break;
                        case Element.Wind: p.Draw(Path(.035f, .43f, .5f, .33f, .45f, .23f, .5f, .15f, .44f)); p.Draw(Ring(.2f, .7f, .05f, .015f)); p.Draw(Ring(.82f, .62f, .04f, .015f)); break;
                        case Element.Lightning: p.Draw(Path(.03f, .53f, .45f, .46f, .33f, .54f, .27f, .47f, .14f)); break;
                        case Element.Earth: p.Draw(Circle(.35f, .615f, .022f)); p.Draw(Circle(.5f, .625f, .02f)); p.Draw(Circle(.65f, .615f, .022f)); p.Draw(Box(.5f, .1f, .19f, .025f)); break;
                        case Element.Nature:
                            for (int i = 0; i < 5; i++) { float x = .36f + i * .07f; p.Draw(Ellipse(x, .64f, .028f, .045f)); }
                            p.Draw(Path(.02f, .38f, .1f, .42f, .25f, .38f, .38f));
                            break;
                        case Element.Shadow:
                            p.Draw(RegularPoly(.25f, .72f, .035f, 4, 45)); p.Draw(RegularPoly(.78f, .86f, .03f, 4, 45)); p.Draw(RegularPoly(.2f, .5f, .025f, 4, 45));
                            p.Draw(Box(.5f, .07f, .23f, .02f));
                            break;
                    }
                    break;
                case MagePart.Face:
                    p.Draw(Circle(.5f, .55f, .062f));
                    break;
                case MagePart.Staff:
                    p.Draw(Seg(.76f, .07f, .79f, .72f, .024f));
                    if (e == Element.Earth) p.Draw(RegularPoly(.795f, .77f, .055f, 6, 0));
                    else if (e == Element.Nature) { p.Draw(Ellipse(.77f, .79f, .03f, .05f)); p.Draw(Ellipse(.82f, .79f, .03f, .05f)); }
                    else p.Draw(Ring(.795f, .77f, .05f, .018f));
                    break;
                case MagePart.Glow:
                    p.Draw(Circle(.795f, .77f, .045f));
                    break;
            }
        }
    }
}
