using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Iconos de hechizo del estilo 04: pocas formas grandes y de dos a cuatro colores, cada uno mostrando la acción del hechizo, sobre
    /// una teja azul pizarra de esquinas recortadas. De momento los cinco de Fuego (bola, sello, abanico, rastro y nova); los demás usan
    /// el icono anterior. El mismo dibujo sirve en la selección, la ficha y los hechizos del combate. Coordenadas con la Y hacia abajo.
    /// </summary>
    public static partial class GameIcons
    {
        public struct ArtLayer { public Texture2D Mask; public Color Color; }

        public static readonly Color Ivory = new Color(1f, .95f, .82f), Orange = new Color(.98f, .52f, .18f), Burnt = new Color(.74f, .28f, .11f),
            Ochre = new Color(1f, .76f, .42f), Ink = new Color(.08f, .1f, .17f), Slate = new Color(.13f, .17f, .27f);
        const int ArtRes = 96;

        static ArtLayer L(string key, System.Action<Painter> draw, Color c) => new ArtLayer { Mask = Get("arte." + key, draw, ArtRes), Color = c };

        /// <summary>Capas del icono 04 de un hechizo, o nulo si aún no lo tiene.</summary>
        public static ArtLayer[] SpellArt(SpellId id)
        {
            switch (id)
            {
                case SpellId.Fireball:
                    return new[]
                    {
                        L("bola.cola", p => { p.Draw(Poly(.44f, .4f, .9f, .12f, .64f, .5f)); p.Draw(Poly(.36f, .5f, .8f, .34f, .58f, .62f)); }, Burnt),
                        L("bola.fuego", p => p.Draw(Circle(.38f, .62f, .24f)), Orange),
                        L("bola.nucleo", p => p.Draw(Circle(.34f, .66f, .14f)), Ivory),
                    };
                case SpellId.EmberSeal:
                    return new[]
                    {
                        L("sello.anillo", p => { p.Draw(Ellipse(.5f, .72f, .4f, .15f)); p.Erase(Ellipse(.5f, .72f, .29f, .08f)); }, Orange),
                        L("sello.ascuas", p =>
                        {
                            foreach (var (x, y) in new[] { (.3f, .58f), (.5f, .48f), (.7f, .58f) }) p.Draw(Poly(x - .045f, y, x, y - .2f, x + .045f, y, x, y + .05f));
                        }, Ochre),
                    };
                case SpellId.EmberFan:
                    return new[]
                    {
                        L("abanico.ascuas", p =>
                        {
                            for (int i = 0; i < 5; i++)
                            {
                                float a = (-60 + i * 30) * Mathf.Deg2Rad, cx = .5f + Mathf.Sin(a) * .42f, cy = .86f - Mathf.Cos(a) * .42f;
                                p.Draw(Circle(cx, cy, .075f));
                                p.Draw(Seg(cx, cy, .5f + Mathf.Sin(a) * .22f, .86f - Mathf.Cos(a) * .22f, .05f));
                            }
                        }, Orange),
                        L("abanico.nucleos", p =>
                        {
                            for (int i = 0; i < 5; i++) { float a = (-60 + i * 30) * Mathf.Deg2Rad; p.Draw(Circle(.5f + Mathf.Sin(a) * .43f, .86f - Mathf.Cos(a) * .43f, .035f)); }
                        }, Ivory),
                    };
                case SpellId.EmberTrail:
                    return new[]
                    {
                        L("rastro.camino", p => p.Draw(Path(.06f, .1f, .84f, .3f, .74f, .5f, .66f, .7f, .5f, .9f, .28f)), Burnt),
                        L("rastro.ascuas", p =>
                        {
                            foreach (var (x, y, r) in new[] { (.27f, .68f, .085f), (.53f, .58f, .095f), (.8f, .36f, .1f) })
                            { p.Draw(Circle(x, y, r)); p.Draw(Poly(x - r * .7f, y - r * .4f, x + r * .3f, y - r * 2.2f, x + r * .8f, y - r * .3f)); }
                        }, Orange),
                        L("rastro.nucleos", p => { p.Draw(Circle(.27f, .7f, .035f)); p.Draw(Circle(.53f, .6f, .04f)); p.Draw(Circle(.8f, .38f, .045f)); }, Ivory),
                    };
                case SpellId.FlameNova:
                    return new[]
                    {
                        L("nova.anillo", p =>
                        {
                            p.Draw(Ring(.5f, .56f, .32f, .13f));
                            for (int i = 0; i < 8; i++) { float a = i * 45 * Mathf.Deg2Rad; p.Draw(Poly(.5f + Mathf.Cos(a - .14f) * .37f, .56f + Mathf.Sin(a - .14f) * .37f, .5f + Mathf.Cos(a) * .49f, .56f + Mathf.Sin(a) * .49f, .5f + Mathf.Cos(a + .14f) * .37f, .56f + Mathf.Sin(a + .14f) * .37f)); }
                        }, Orange),
                        L("nova.centro", p => p.Draw(Circle(.5f, .56f, .19f)), Ivory),
                        L("nova.silueta", p =>
                        {
                            p.Draw(Ellipse(.5f, .63f, .055f, .085f));
                            p.Draw(Circle(.5f, .5f, .05f));
                            p.Draw(Poly(.455f, .48f, .465f, .4f, .495f, .47f));
                            p.Draw(Poly(.505f, .47f, .535f, .4f, .545f, .48f));
                            p.Draw(Ellipse(.565f, .68f, .03f, .05f));
                        }, Ink),
                    };
                default: return null;
            }
        }

        /// <summary>Teja de esquinas recortadas (relleno) y su borde (para el foco).</summary>
        public static Texture2D Tile() => Get("arte.teja", p => p.Draw(Poly(.07f, 0, .93f, 0, 1, .07f, 1, .93f, .93f, 1, .07f, 1, 0, .93f, 0, .07f)), 128);
        public static Texture2D TileEdge() => Get("arte.teja.borde", p =>
        {
            p.Draw(Poly(.07f, 0, .93f, 0, 1, .07f, 1, .93f, .93f, 1, .07f, 1, 0, .93f, 0, .07f));
            p.Erase(Poly(.1f, .035f, .9f, .035f, .965f, .1f, .965f, .9f, .9f, .965f, .1f, .965f, .035f, .9f, .035f, .1f));
        }, 128);
        /// <summary>Marca de «equipado»: visto blanco sobre una esquina oscura.</summary>
        public static Texture2D Check() => Get("arte.visto", p => p.Draw(Path(.13f, .2f, .52f, .42f, .74f, .82f, .26f)), 64);
        /// <summary>Triángulo pequeño del foco.</summary>
        public static Texture2D Pointer() => Get("arte.triangulo", p => p.Draw(Poly(.15f, .2f, .85f, .2f, .5f, .8f)), 64);
    }
}
