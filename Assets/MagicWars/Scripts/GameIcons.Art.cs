using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Iconos de hechizo del estilo 04: pocas formas grandes y de dos a cuatro colores, cada uno mostrando la acción del hechizo, sobre
    /// una teja azul pizarra de esquinas recortadas. Los cuarenta siguen la tabla de motivos de la guía (bola, anillo, abanico, rastro y
    /// expansión en Fuego; esquirla, cresta, fragmentos, disco y colmillos en Hielo...). El mismo dibujo sirve en la selección, la ficha
    /// y los hechizos del combate; teclas, nombres y recargas los dibuja la interfaz aparte. Coordenadas con la Y hacia abajo.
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
                // ---------- Hielo ----------
                case SpellId.IceShard:
                    return new[]
                    {
                        L("esquirla.estela", p => { p.Draw(Seg(.38f, .62f, .14f, .86f, .05f)); p.Draw(Seg(.46f, .72f, .3f, .88f, .035f)); p.Draw(Seg(.28f, .54f, .12f, .7f, .035f)); }, IceDeep),
                        L("esquirla.cristal", p => p.Draw(Shard(.6f, .4f, -45, .36f, .26f, .12f)), IceBlue),
                        L("esquirla.cara", p => p.Draw(ShardFacet(.6f, .4f, -45, .36f, .26f, .12f)), IceWhite),
                    };
                case SpellId.GlacialRidge:
                    return new[]
                    {
                        L("cresta.suelo", p => p.Draw(Ellipse(.5f, .85f, .45f, .07f)), IceDeep),
                        L("cresta.picos", p => { for (int i = 0; i < 4; i++) { float x = .18f + .21f * i, h = .22f + .12f * i, w = .1f + .015f * i; p.Draw(Poly(x - w, .85f, x, .85f - h, x + w, .85f)); } }, IceBlue),
                        L("cresta.caras", p => { for (int i = 0; i < 4; i++) { float x = .18f + .21f * i, h = .22f + .12f * i, w = .1f + .015f * i; p.Draw(Poly(x - w, .85f, x, .85f - h, x, .85f)); } }, IceWhite),
                    };
                case SpellId.Fragmentation:
                    return new[]
                    {
                        L("fragmentos.grietas", p => { p.Draw(Seg(.42f, .38f, .32f, .32f, .035f)); p.Draw(Seg(.58f, .38f, .68f, .32f, .035f)); }, IceDeep),
                        L("fragmentos.centro", p => { p.Draw(Shard(.5f, .64f, -90, .26f, .22f, .12f)); p.Erase(Poly(.44f, .34f, .5f, .5f, .56f, .34f)); }, IceBlue),
                        L("fragmentos.trozos", p => { p.Draw(Shard(.24f, .28f, -130, .14f, .1f, .07f)); p.Draw(Shard(.76f, .28f, -50, .14f, .1f, .07f)); p.Draw(ShardFacet(.5f, .64f, -90, .26f, .22f, .12f)); p.Erase(Poly(.44f, .34f, .5f, .5f, .56f, .34f)); }, IceWhite),
                    };
                case SpellId.IceDisc:
                    return new[]
                    {
                        L("disco.rebote", p => { p.Draw(Path(.045f, .08f, .5f, .28f, .84f, .46f, .6f)); p.Draw(Seg(.16f, .92f, .4f, .92f, .04f)); }, IceDeep),
                        L("disco.dientes", p => { p.Draw(Star(.64f, .36f, .27f, .19f, 8, 0)); p.Erase(Circle(.64f, .36f, .07f)); }, IceWhite),
                        L("disco.anillo", p => p.Draw(Ring(.64f, .36f, .13f, .05f)), IceBlue),
                    };
                case SpellId.IceFangs:
                    return new[]
                    {
                        L("colmillos.arriba", p => { p.Draw(Box(.5f, .19f, .4f, .05f)); for (int i = 0; i < 4; i++) { float x = .2f + .2f * i; p.Draw(Poly(x - .08f, .23f, x, .5f, x + .08f, .23f)); } }, IceWhite),
                        L("colmillos.abajo", p => { p.Draw(Box(.5f, .83f, .4f, .05f)); for (int i = 0; i < 3; i++) { float x = .3f + .2f * i; p.Draw(Poly(x - .08f, .79f, x, .53f, x + .08f, .79f)); } }, IceBlue),
                    };
                // ---------- Agua ----------
                case SpellId.WaterPulse:
                    return new[]
                    {
                        L("pulso.ondas", p => { p.Draw(Arc(.14f, .5f, .22f, 320, 400, .06f)); p.Draw(Arc(.02f, .5f, .22f, 320, 400, .05f)); }, Sea),
                        L("pulso.gota", p => { p.Draw(Circle(.64f, .5f, .18f)); p.Draw(Poly(.52f, .38f, .3f, .5f, .52f, .62f)); }, Aqua),
                        L("pulso.brillo", p => p.Draw(Circle(.7f, .44f, .055f)), Foam),
                    };
                case SpellId.Geyser:
                    return new[]
                    {
                        L("geiser.suelo", p => p.Draw(Ellipse(.5f, .85f, .36f, .08f)), Sea),
                        L("geiser.columna", p => p.Draw(Poly(.39f, .86f, .42f, .3f, .58f, .3f, .61f, .86f)), Aqua),
                        L("geiser.espuma", p =>
                        {
                            p.Draw(Circle(.5f, .24f, .14f)); p.Draw(Circle(.34f, .32f, .09f)); p.Draw(Circle(.66f, .32f, .09f));
                            p.Draw(Circle(.2f, .5f, .04f)); p.Draw(Circle(.8f, .48f, .04f)); p.Draw(Circle(.28f, .12f, .035f)); p.Draw(Circle(.74f, .1f, .035f));
                        }, Foam),
                    };
                case SpellId.Undertow:
                    return new[]
                    {
                        L("corriente.espirales", p =>
                        {
                            for (int k = 0; k < 3; k++)
                            {
                                var pts = new float[22];
                                for (int i = 0; i <= 10; i++)
                                {
                                    float t = i / 10f, r = .42f - .3f * t, a = (k * 120 + 140 * t) * Mathf.Deg2Rad;
                                    pts[i * 2] = .5f + Mathf.Cos(a) * r; pts[i * 2 + 1] = .5f + Mathf.Sin(a) * r;
                                }
                                p.Draw(Path(.075f, pts));
                            }
                        }, Aqua),
                        L("corriente.centro", p => p.Draw(Circle(.5f, .5f, .085f)), Foam),
                    };
                case SpellId.PressureBubble:
                    return new[]
                    {
                        L("burbuja.agua", p => p.Draw(Circle(.5f, .55f, .3f)), Aqua),
                        L("burbuja.grieta", p => p.Draw(Path(.04f, .6f, .25f, .52f, .4f, .6f, .5f, .5f, .66f)), Ink),
                        L("burbuja.brillo", p =>
                        {
                            p.Draw(Arc(.5f, .55f, .22f, 160, 230, .05f)); p.Draw(Circle(.34f, .66f, .035f));
                            p.Draw(Seg(.62f, .18f, .68f, .08f, .04f)); p.Draw(Seg(.7f, .23f, .8f, .17f, .04f)); p.Draw(Seg(.53f, .17f, .51f, .07f, .04f));
                        }, Foam),
                    };
                case SpellId.BreakingWave:
                    return new[]
                    {
                        L("ola.cuerpo", p => p.Draw(Poly(.06f, .88f, .06f, .62f, .2f, .44f, .4f, .3f, .6f, .24f, .78f, .28f, .9f, .4f, .92f, .54f, .82f, .48f, .7f, .48f, .62f, .58f, .66f, .72f, .78f, .8f, .94f, .88f)), Aqua),
                        L("ola.fondo", p => p.Draw(Poly(.06f, .88f, .06f, .76f, .3f, .64f, .5f, .62f, .6f, .7f, .74f, .82f, .94f, .88f)), Sea),
                        L("ola.espuma", p =>
                        {
                            p.Draw(Circle(.3f, .4f, .05f)); p.Draw(Circle(.43f, .31f, .06f)); p.Draw(Circle(.57f, .25f, .07f));
                            p.Draw(Circle(.71f, .24f, .07f)); p.Draw(Circle(.84f, .31f, .065f)); p.Draw(Circle(.91f, .45f, .055f));
                        }, Foam),
                    };
                // ---------- Viento ----------
                case SpellId.AirBlade:
                    return new[]
                    {
                        L("cuchilla.vuelta", p =>
                        {
                            for (int k = 0; k < 4; k++) p.Draw(Arc(.5f, .5f, .38f, 100 + k * 42, 128 + k * 42, .045f));
                            p.Draw(Poly(.5f, .04f, .62f, .12f, .5f, .2f));
                        }, WindTeal),
                        L("cuchilla.hoja", p => { p.Draw(Circle(.6f, .52f, .26f)); p.Erase(Circle(.7f, .44f, .22f)); }, WindPale),
                    };
                case SpellId.GaleSlash:
                    return new[]
                    {
                        L("vendaval.estelas", p => { p.Draw(Seg(.06f, .3f, .3f, .3f, .04f)); p.Draw(Seg(.04f, .46f, .22f, .46f, .04f)); p.Draw(Seg(.1f, .16f, .26f, .16f, .035f)); }, WindTeal),
                        L("vendaval.corte", p => { p.Draw(Circle(.44f, .56f, .4f)); p.Erase(Circle(.3f, .62f, .38f)); }, Mint),
                        L("vendaval.filo", p => { p.Draw(Arc(.44f, .56f, .37f, 280, 400, .035f)); }, WindPale),
                    };
                case SpellId.WanderingTornado:
                    return new[]
                    {
                        L("tornado.suelo", p => p.Draw(Ellipse(.42f, .87f, .2f, .05f)), WindTeal),
                        L("tornado.embudo", p => p.Draw(Poly(.18f, .14f, .86f, .18f, .58f, .56f, .45f, .82f, .38f, .8f, .36f, .52f)), Mint),
                        L("tornado.vueltas", p => { p.Draw(Seg(.28f, .3f, .74f, .32f, .045f)); p.Draw(Seg(.38f, .46f, .62f, .47f, .04f)); p.Draw(Seg(.41f, .62f, .52f, .63f, .035f)); }, WindTeal),
                        L("tornado.avance", p => { p.Draw(Path(.04f, .68f, .78f, .74f, .84f, .68f, .9f)); p.Draw(Path(.04f, .78f, .78f, .84f, .84f, .78f, .9f)); }, WindPale),
                    };
                case SpellId.CrossCut:
                    return new[]
                    {
                        L("cruzado.uno", p => p.Draw(Poly(.12f, .16f, .55f, .47f, .9f, .86f, .47f, .55f)), Mint),
                        L("cruzado.dos", p => p.Draw(Poly(.88f, .16f, .45f, .47f, .1f, .86f, .53f, .55f)), WindPale),
                    };
                case SpellId.HurricaneEye:
                    return new[]
                    {
                        L("ojo.colas", p => { for (int k = 0; k < 4; k++) p.Draw(Arc(.5f, .5f, .4f, k * 90, k * 90 + 50, .05f)); }, WindTeal),
                        L("ojo.anillo", p => p.Draw(Ring(.5f, .5f, .28f, .14f)), Mint),
                        L("ojo.brillos", p => { for (int k = 0; k < 4; k++) p.Draw(Arc(.5f, .5f, .28f, k * 90 + 20, k * 90 + 60, .04f)); }, WindPale),
                    };
                // ---------- Rayo ----------
                case SpellId.Spark:
                    return new[]
                    {
                        L("chispa.estela", p => p.Draw(Poly(.1f, .92f, .52f, .44f, .6f, .52f)), Amber),
                        L("chispa.estrella", p => p.Draw(Star(.64f, .36f, .26f, .08f, 4, -90)), BoltYellow),
                        L("chispa.nucleo", p => p.Draw(Circle(.64f, .36f, .06f)), BoltPale),
                    };
                case SpellId.ChainLightning:
                    return new[]
                    {
                        L("cadena.rayos", p => { p.Draw(Path(.05f, .18f, .7f, .3f, .5f, .26f, .46f, .5f, .3f)); p.Draw(Path(.05f, .5f, .3f, .6f, .5f, .66f, .44f, .82f, .66f)); }, BoltYellow),
                        L("cadena.nodos", p => { p.Draw(Circle(.18f, .7f, .1f)); p.Draw(Circle(.5f, .3f, .1f)); p.Draw(Circle(.82f, .66f, .1f)); }, Amber),
                        L("cadena.nucleos", p => { p.Draw(Circle(.18f, .7f, .05f)); p.Draw(Circle(.5f, .3f, .05f)); p.Draw(Circle(.82f, .66f, .05f)); }, BoltPale),
                    };
                case SpellId.StormBeacon:
                    return new[]
                    {
                        L("baliza.marca", p => { p.Draw(Ellipse(.5f, .8f, .36f, .11f)); p.Erase(Ellipse(.5f, .8f, .24f, .06f)); }, Amber),
                        L("baliza.rayo", p => p.Draw(Poly(.56f, .06f, .38f, .46f, .5f, .46f, .42f, .8f, .66f, .36f, .53f, .36f, .66f, .06f)), BoltYellow),
                        L("baliza.impacto", p => p.Draw(Ellipse(.43f, .8f, .1f, .04f)), BoltPale),
                    };
                case SpellId.VoltLance:
                    return new[]
                    {
                        L("lanza.borde", p => p.Draw(Poly(.58f, .23f, .95f, .05f, .77f, .42f)), Amber),
                        L("lanza.asta", p => p.Draw(Path(.07f, .12f, .88f, .3f, .66f, .26f, .62f, .5f, .42f, .46f, .38f, .66f, .34f)), BoltYellow),
                        L("lanza.punta", p => p.Draw(Poly(.616f, .256f, .92f, .08f, .744f, .384f)), BoltPale),
                    };
                case SpellId.ConductorArc:
                    return new[]
                    {
                        L("arco.postes", p => { p.Draw(Box(.16f, .62f, .05f, .24f)); p.Draw(Box(.84f, .62f, .05f, .24f)); p.Draw(Box(.16f, .87f, .1f, .03f)); p.Draw(Box(.84f, .87f, .1f, .03f)); }, Amber),
                        L("arco.descarga", p => p.Draw(Path(.055f, .2f, .42f, .32f, .54f, .42f, .38f, .54f, .56f, .66f, .4f, .8f, .48f)), BoltYellow),
                        L("arco.remates", p => { p.Draw(Circle(.16f, .36f, .07f)); p.Draw(Circle(.84f, .36f, .07f)); }, BoltPale),
                    };
                // ---------- Tierra ----------
                case SpellId.Pebble:
                    return new[]
                    {
                        L("guijarro.botes", p => { p.Draw(Arc(.24f, .76f, .16f, 180, 360, .045f)); p.Draw(Arc(.52f, .76f, .12f, 180, 360, .045f)); p.Draw(Ellipse(.76f, .84f, .14f, .035f)); }, Clay),
                        L("guijarro.piedra", p => p.Draw(RegularPoly(.76f, .64f, .14f, 6, 15)), Rock),
                        L("guijarro.cara", p => p.Draw(Poly(.64f, .6f, .7f, .51f, .82f, .52f, .86f, .6f)), Sand),
                    };
                case SpellId.BasaltStake:
                    return new[]
                    {
                        L("estaca.suelo", p => { p.Draw(Ellipse(.5f, .85f, .4f, .08f)); p.Draw(RegularPoly(.18f, .74f, .05f, 5, 0)); p.Draw(RegularPoly(.82f, .72f, .05f, 5, 20)); }, Sand),
                        L("estaca.roca", p => p.Draw(Poly(.32f, .85f, .46f, .3f, .52f, .08f, .6f, .32f, .7f, .85f)), StoneDark),
                        L("estaca.cara", p => p.Draw(Poly(.32f, .85f, .46f, .3f, .52f, .08f, .52f, .85f)), Stone),
                    };
                case SpellId.SeismicFault:
                    return new[]
                    {
                        L("falla.suelo", p => { p.Draw(Poly(.04f, .52f, .96f, .46f, .96f, .9f, .04f, .9f)); p.Erase(Path(.06f, .04f, .72f, .26f, .64f, .4f, .74f, .58f, .62f, .74f, .7f, .96f, .6f)); }, Clay),
                        L("falla.bloques", p => { p.Draw(Poly(.14f, .66f, .18f, .44f, .36f, .4f, .38f, .62f)); p.Draw(Poly(.6f, .62f, .62f, .38f, .82f, .34f, .8f, .6f)); }, Rock),
                        L("falla.caras", p => { p.Draw(Poly(.18f, .44f, .36f, .4f, .4f, .32f, .22f, .36f)); p.Draw(Poly(.62f, .38f, .82f, .34f, .86f, .26f, .66f, .3f)); }, Sand),
                    };
                case SpellId.QuarryHammer:
                    return new[]
                    {
                        L("martillo.mango", p => { p.Draw(Seg(.58f, .48f, .24f, .9f, .08f)); p.Draw(Seg(.2f, .2f, .32f, .13f, .04f)); p.Draw(Seg(.13f, .33f, .27f, .28f, .04f)); p.Draw(Seg(.11f, .47f, .23f, .45f, .035f)); }, Clay),
                        L("martillo.cabeza", p => p.Draw(Poly(.36f, .3f, .74f, .12f, .9f, .42f, .52f, .6f)), Rock),
                        L("martillo.cara", p => p.Draw(Poly(.36f, .3f, .74f, .12f, .8f, .24f, .42f, .42f)), Sand),
                    };
                case SpellId.Rockfall:
                    return new[]
                    {
                        L("derrumbe.suelo", p => { p.Draw(Ellipse(.22f, .87f, .13f, .035f)); p.Draw(Ellipse(.74f, .87f, .13f, .035f)); }, Clay),
                        L("derrumbe.caida", p => { p.Draw(Seg(.18f, .16f, .18f, .36f, .03f)); p.Draw(Seg(.26f, .22f, .26f, .36f, .03f)); p.Draw(Seg(.7f, .03f, .7f, .16f, .03f)); p.Draw(Seg(.78f, .05f, .78f, .16f, .03f)); }, Sand),
                        L("derrumbe.rocas", p => { p.Draw(RegularPoly(.22f, .56f, .13f, 6, 10)); p.Draw(RegularPoly(.74f, .36f, .15f, 6, 0)); p.Draw(RegularPoly(.48f, .2f, .08f, 5, 0)); }, Rock),
                    };
                // ---------- Naturaleza ----------
                case SpellId.Thorn:
                    return new[]
                    {
                        L("espina.tallo", p => p.Draw(Seg(.06f, .94f, .22f, .8f, .08f)), Bark),
                        L("espina.punta", p => p.Draw(Poly(.16f, .74f, .88f, .12f, .28f, .86f)), ThornLight),
                        L("espina.cara", p => p.Draw(Poly(.16f, .74f, .88f, .12f, .22f, .8f)), ThornShade),
                        L("espina.hoja", p => p.Draw(LeafShape(.4f, .84f, 20, .13f, .05f)), LeafGreen),
                    };
                case SpellId.BriarLash:
                    return new[]
                    {
                        L("zarza.rama", p => p.Draw(Arc(.14f, .24f, .6f, 0, 90, .08f)), LeafGreen),
                        L("zarza.pinchos", p =>
                        {
                            foreach (float deg in new[] { 18f, 38f, 58f, 78f })
                            {
                                float a = deg * Mathf.Deg2Rad, nx = Mathf.Cos(a), ny = Mathf.Sin(a), x = .14f + nx * .6f, y = .24f + ny * .6f;
                                p.Draw(Poly(x - ny * .04f, y + nx * .04f, x + nx * .11f, y + ny * .11f, x + ny * .04f, y - nx * .04f));
                            }
                        }, ThornLight),
                        L("zarza.cabeza", p => p.Draw(Star(.74f, .22f, .13f, .055f, 5, -90)), LeafLight),
                    };
                case SpellId.CarnivorousFlower:
                    return new[]
                    {
                        L("flor.boca", p => p.Draw(Ellipse(.5f, .45f, .27f, .08f)), Petal),
                        L("flor.arriba", p => { p.Draw(Ellipse(.5f, .34f, .34f, .2f)); p.Erase(Box(.5f, .6f, .5f, .22f)); }, LeafGreen),
                        L("flor.abajo", p => { p.Draw(Ellipse(.5f, .56f, .3f, .15f)); p.Erase(Box(.5f, .3f, .5f, .22f)); p.Draw(Seg(.5f, .64f, .42f, .94f, .06f)); }, LeafGreen),
                        L("flor.dientes", p =>
                        {
                            foreach (float x in new[] { .32f, .44f, .56f, .68f }) p.Draw(Poly(x - .04f, .37f, x, .47f, x + .04f, .37f));
                            foreach (float x in new[] { .38f, .5f, .62f }) p.Draw(Poly(x - .04f, .53f, x, .44f, x + .04f, .53f));
                        }, ThornLight),
                        L("flor.hoja", p => p.Draw(LeafShape(.3f, .84f, -20, .11f, .045f)), LeafLight),
                    };
                case SpellId.SeedPod:
                    return new[]
                    {
                        L("vaina.cuerpo", p => { p.Draw(Ellipse(.4f, .6f, .2f, .28f)); p.Erase(Poly(.33f, .3f, .4f, .44f, .47f, .3f)); }, LeafGreen),
                        L("vaina.vena", p => p.Draw(Seg(.4f, .5f, .4f, .82f, .04f)), LeafLight),
                        L("vaina.semillas", p =>
                        {
                            p.Draw(Circle(.62f, .26f, .055f)); p.Draw(Circle(.78f, .36f, .05f)); p.Draw(Circle(.74f, .12f, .045f)); p.Draw(Circle(.5f, .14f, .045f));
                            p.Draw(Seg(.46f, .3f, .52f, .24f, .03f)); p.Draw(Seg(.52f, .36f, .6f, .36f, .03f));
                        }, ThornLight),
                    };
                case SpellId.Bramble:
                    return new[]
                    {
                        L("zarzal.zona", p => { p.Draw(Ellipse(.5f, .66f, .44f, .23f)); p.Erase(Ellipse(.5f, .66f, .38f, .18f)); }, LeafGreen),
                        L("zarzal.ramas", p =>
                        {
                            p.Draw(Path(.045f, .22f, .72f, .34f, .52f, .5f, .58f));
                            p.Draw(Path(.045f, .42f, .78f, .56f, .5f, .72f, .46f));
                            p.Draw(Path(.045f, .6f, .78f, .76f, .62f, .84f, .52f));
                        }, Bark),
                        L("zarzal.pinchos", p => { foreach (var (x, y) in new[] { (.3f, .6f), (.44f, .55f), (.52f, .62f), (.66f, .47f), (.74f, .63f), (.82f, .55f) }) p.Draw(Poly(x - .03f, y, x, y - .08f, x + .03f, y)); }, ThornLight),
                    };
                // ---------- Sombra ----------
                case SpellId.ShadowDart:
                    return new[]
                    {
                        L("dardo.estela", p => { p.Draw(Poly(.08f, .92f, .5f, .46f, .56f, .52f)); p.Draw(Seg(.2f, .66f, .36f, .5f, .03f)); p.Draw(Seg(.4f, .82f, .54f, .66f, .03f)); }, Violet),
                        L("dardo.punta", p => p.Draw(Shard(.66f, .34f, -45, .3f, .14f, .09f)), Plum),
                        L("dardo.filo", p => p.Draw(ShardFacet(.66f, .34f, -45, .3f, .14f, .09f)), Lilac),
                    };
                case SpellId.SpectralExecutioner:
                    return new[]
                    {
                        L("verdugo.estela", p => p.Draw(Poly(.2f, .44f, .4f, .44f, .34f, .66f, .26f, .64f)), Plum),
                        L("verdugo.cabeza", p => { p.Draw(Circle(.3f, .36f, .14f)); p.Draw(Poly(.17f, .3f, .19f, .14f, .28f, .24f)); p.Draw(Poly(.32f, .24f, .41f, .14f, .43f, .3f)); }, Violet),
                        L("verdugo.corte", p =>
                        {
                            p.Draw(Circle(.56f, .56f, .36f)); p.Erase(Circle(.44f, .66f, .34f));
                            p.Draw(Ellipse(.25f, .36f, .035f, .016f)); p.Draw(Ellipse(.35f, .36f, .035f, .016f));
                        }, Lilac),
                    };
                case SpellId.PenumbraMark:
                    return new[]
                    {
                        L("penumbra.suelo", p => { p.Draw(Ellipse(.5f, .83f, .38f, .1f)); p.Erase(Ellipse(.5f, .83f, .27f, .055f)); }, Plum),
                        L("penumbra.silueta", p => { p.Draw(Circle(.5f, .25f, .1f)); p.Draw(Poly(.34f, .82f, .38f, .42f, .5f, .36f, .62f, .42f, .66f, .82f)); }, Violet),
                        L("penumbra.sello", p =>
                        {
                            p.Draw(Ring(.5f, .58f, .13f, .045f)); p.Draw(Circle(.5f, .58f, .035f));
                            p.Draw(Seg(.5f, .38f, .5f, .44f, .035f)); p.Draw(Seg(.5f, .72f, .5f, .78f, .035f)); p.Draw(Seg(.3f, .58f, .36f, .58f, .035f)); p.Draw(Seg(.64f, .58f, .7f, .58f, .035f));
                        }, Lilac),
                    };
                case SpellId.DarkEcho:
                    return new[]
                    {
                        L("eco.detras", p => p.Draw(Ring(.62f, .42f, .25f, .08f)), Violet),
                        L("eco.delante", p => p.Draw(Ring(.4f, .58f, .27f, .1f)), Lilac),
                        L("eco.centro", p => p.Draw(Circle(.4f, .58f, .06f)), Plum),
                    };
                case SpellId.UmbralFissure:
                    return new[]
                    {
                        L("fisura.suelo", p => p.Draw(Ellipse(.5f, .88f, .3f, .06f)), Plum),
                        L("fisura.bordes", p => { p.Draw(Path(.1f, .44f, .86f, .36f, .66f, .4f, .58f, .28f, .4f, .3f, .32f, .2f, .14f)); p.Draw(Path(.1f, .56f, .86f, .64f, .66f, .6f, .58f, .72f, .4f, .7f, .32f, .8f, .14f)); }, Violet),
                        L("fisura.grietas", p => { p.Draw(Path(.04f, .44f, .86f, .36f, .66f, .4f, .58f, .28f, .4f, .3f, .32f, .2f, .14f)); p.Draw(Path(.04f, .56f, .86f, .64f, .66f, .6f, .58f, .72f, .4f, .7f, .32f, .8f, .14f)); }, Ink),
                    };
                default: return null;
            }
        }

        // Paletas por elemento: claro, medio y oscuro, siempre legibles sobre la teja azul pizarra.
        static readonly Color IceWhite = new Color(.9f, .97f, 1f), IceBlue = new Color(.55f, .8f, .96f), IceDeep = new Color(.32f, .52f, .8f),
            Foam = new Color(.88f, .96f, 1f), Aqua = new Color(.38f, .72f, .96f), Sea = new Color(.22f, .46f, .84f),
            WindPale = new Color(.9f, 1f, .94f), Mint = new Color(.55f, .92f, .76f), WindTeal = new Color(.26f, .68f, .62f),
            BoltPale = new Color(1f, .97f, .8f), BoltYellow = new Color(1f, .84f, .28f), Amber = new Color(.92f, .56f, .14f),
            Sand = new Color(.92f, .76f, .54f), Rock = new Color(.68f, .53f, .4f), Clay = new Color(.5f, .37f, .29f), Stone = new Color(.64f, .62f, .64f), StoneDark = new Color(.4f, .38f, .43f),
            LeafLight = new Color(.7f, .9f, .42f), LeafGreen = new Color(.4f, .72f, .3f), Bark = new Color(.62f, .48f, .32f), ThornLight = new Color(.95f, .88f, .62f), ThornShade = new Color(.8f, .7f, .46f), Petal = new Color(.95f, .5f, .58f),
            Lilac = new Color(.9f, .82f, 1f), Violet = new Color(.68f, .48f, .98f), Plum = new Color(.45f, .28f, .66f);

        /// <summary>Puntos locales (x, y) girados <paramref name="deg"/> grados (0 = derecha, -90 = arriba) y llevados a (cx, cy).</summary>
        static float[] Pts(float cx, float cy, float deg, params float[] local)
        {
            float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            var o = new float[local.Length];
            for (int i = 0; i + 1 < local.Length; i += 2) { o[i] = cx + local[i] * c - local[i + 1] * s; o[i + 1] = cy + local[i] * s + local[i + 1] * c; }
            return o;
        }

        /// <summary>Cristal o punta alargada (seis lados) y su cara iluminada (la mitad superior).</summary>
        static Sdf Shard(float cx, float cy, float deg, float front, float back, float half) =>
            Poly(Pts(cx, cy, deg, front, 0, front * .2f, -half, -back * .5f, -half * .85f, -back, 0, -back * .5f, half * .85f, front * .2f, half));
        static Sdf ShardFacet(float cx, float cy, float deg, float front, float back, float half) =>
            Poly(Pts(cx, cy, deg, front, 0, front * .2f, -half, -back * .5f, -half * .85f, -back, 0));

        static Sdf Star(float cx, float cy, float rOut, float rIn, int points, float startDeg)
        {
            var p = new float[points * 4];
            for (int i = 0; i < points * 2; i++)
            {
                float a = (startDeg + i * 180f / points) * Mathf.Deg2Rad, r = i % 2 == 0 ? rOut : rIn;
                p[i * 2] = cx + Mathf.Cos(a) * r; p[i * 2 + 1] = cy + Mathf.Sin(a) * r;
            }
            return Poly(p);
        }

        static Sdf LeafShape(float cx, float cy, float deg, float len, float w) =>
            Poly(Pts(cx, cy, deg, -len, 0, -len * .4f, -w, len * .3f, -w * .8f, len, 0, len * .3f, w * .8f, -len * .4f, w));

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
