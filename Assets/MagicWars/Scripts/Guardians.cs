using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Guardianes (dirección artística 04): animales humanizados con acabado 3D facetado y mate, uno por clase. Cada uno tiene su
    /// silueta (zorro angular, oso ancho, ajolote redondo, halcón esbelto, guepardo atlético, armadillo compacto, ciervo ligero y
    /// pantera baja), su ropa y su expresión, y se reconoce sin efectos mágicos. Solo cambia el aspecto: el cuerpo de colisión, la
    /// velocidad, la vida y los hechizos son los mismos para todos.
    /// <para>Todos llevan las mismas piezas con nombre que usa el juego: «Banda del jugador» (el color del lugar en la batalla, hija
    /// directa del cuerpo), «Cabeza» y la «Mano que lanza» con la «Ascua del bastón», que solo crece al avisar de un ataque.</para>
    /// </summary>
    public static class Guardians
    {
        /// <summary>¿Esta clase tiene guardián? (Todas las elegibles; el elemento neutro de las pruebas antiguas sigue con el mago.)</summary>
        public static bool Has(Element e) => e != Element.Neutral;

        public static string Name(Element e) =>
            e == Element.Fire ? "ZORRO ÍGNEO" : e == Element.Ice ? "OSO POLAR" : e == Element.Water ? "AJOLOTE" : e == Element.Wind ? "HALCÓN"
            : e == Element.Lightning ? "GUEPARDO" : e == Element.Earth ? "ARMADILLO" : e == Element.Nature ? "CIERVO" : "PANTERA";

        /// <summary>Construye el modelo del guardián de una clase dentro de <paramref name="body"/>. Devuelve falso si esa clase no lo tiene.</summary>
        public static bool Build(Element e, Transform body, Material band, Material ember)
        {
            switch (e)
            {
                case Element.Fire: BuildFox(body, band, ember); break;
                case Element.Ice: BuildBear(body, band, ember); break;
                case Element.Water: BuildAxolotl(body, band, ember); break;
                case Element.Wind: BuildFalcon(body, band, ember); break;
                case Element.Lightning: BuildCheetah(body, band, ember); break;
                case Element.Earth: BuildArmadillo(body, band, ember); break;
                case Element.Nature: BuildDeer(body, band, ember); break;
                case Element.Shadow: BuildPanther(body, band, ember); break;
                default: return false;
            }
            GuardianFinish.Apply(body,e);
            body.gameObject.AddComponent<GuardianMotion>().Setup(e);
            return true;
        }

        // ---------- Piezas comunes ----------

        static readonly Color Dark = new Color(.10f, .08f, .08f);

        /// <summary>Pieza del color del jugador (J1…J6); si no hay color de jugador, el de la ropa.</summary>
        static GameObject Band(GameObject o, Material band)
        {
            o.name = "Banda del jugador";
            if (band) o.GetComponent<MeshRenderer>().sharedMaterial = band;
            return o;
        }

        /// <summary>La chispa que crece al avisar de un ataque (la anima Wizard): pequeña y en la mano; en reposo apenas se ve.</summary>
        static void CastHand(Transform b, Vector3 at, Material ember)
        {
            var hand = new GameObject("Mano que lanza").transform;
            hand.SetParent(b, false);
            hand.localPosition = at;
            hand.localScale = Vector3.one * .35f;
            var spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spark.name = "Ascua del bastón";
            ArenaWorld.Dispose(spark.GetComponent<Collider>());
            spark.transform.SetParent(hand, false);
            spark.transform.localScale = Vector3.one * .24f;
            spark.GetComponent<MeshRenderer>().sharedMaterial = ember;
        }

        static Transform Head(Transform b, Vector3 at, Vector3 euler = default)
        {
            var head = new GameObject("Cabeza").transform;
            head.SetParent(b, false);
            head.localPosition = at;
            head.localRotation = Quaternion.Euler(euler);
            return head;
        }

        /// <summary>Tronco o prenda: tramo facetado aplanado de delante a atrás.</summary>
        static GameObject Trunk(string name, Transform b, Color c, Vector3 from, Vector3 to, float r0, float r1, float depth, int sides = 6)
        {
            var o = LowPoly.Limb(name, b, c, from, to, r0, r1, sides);
            var s = o.transform.localScale;
            o.transform.localScale = new Vector3(s.x, s.y, s.x * depth);
            return o;
        }

        // ---------- Fuego · Zorro ígneo: angular, chaqueta corta, mano en la cadera y cola con punta de llama de pelaje ----------

        static void BuildFox(Transform b, Material band, Material ember)
        {
            Color Fur = new Color(.86f, .42f, .16f), Cream = new Color(.96f, .88f, .72f), Paw = new Color(.24f, .19f, .17f),
                Jacket = new Color(.70f, .25f, .14f), JacketDark = new Color(.52f, .17f, .10f), Trousers = new Color(.27f, .23f, .24f),
                Wrap = new Color(.17f, .15f, .16f), Eye = new Color(.10f, .08f, .08f), Ochre = new Color(.93f, .74f, .45f);
            // Patas: pies de pelaje oscuro, tobillos naranjas y pantalón oscuro algo holgado.
            foreach (float s in new[] { -1f, 1f })
            {
                LowPoly.Blob("Pie", b, Paw, new Vector3(.15f * s, .08f, .08f), new Vector3(.2f, .15f, .34f));
                LowPoly.Limb("Tobillo", b, Fur, new Vector3(.145f * s, .12f, 0), new Vector3(.14f * s, .26f, 0), .075f, .08f);
                LowPoly.Limb("Pantalón", b, Trousers, new Vector3(.14f * s, .22f, 0), new Vector3(.12f * s, .86f, 0), .13f, .15f);
                LowPoly.Limb("Bajo del pantalón", b, Wrap, new Vector3(.142f * s, .22f, 0), new Vector3(.142f * s, .27f, 0), .135f, .135f);
            }
            LowPoly.Blob("Cadera", b, Trousers, new Vector3(0, .88f, 0), new Vector3(.4f, .2f, .28f));
            LowPoly.Limb("Cinturón", b, Wrap, new Vector3(0, .87f, 0), new Vector3(0, .94f, 0), .2f, .2f, 7);
            // Torso: chaqueta corta con el pecho crema asomando y el cierre a un lado.
            LowPoly.Limb("Chaqueta", b, Jacket, new Vector3(0, .9f, 0), new Vector3(0, 1.36f, 0), .21f, .25f, 6).transform.localScale = new Vector3(.21f, .46f, .17f);
            LowPoly.Spike("Pecho", b, Cream, new Vector3(-.02f, 1.36f, .1f), new Vector3(-.02f, 1.12f, .14f), .09f, 3, .4f);
            LowPoly.Blob("Cierre 1", b, Wrap, new Vector3(.07f, 1.14f, .16f), new Vector3(.05f, .03f, .03f));
            LowPoly.Blob("Cierre 2", b, Wrap, new Vector3(.07f, 1.04f, .16f), new Vector3(.05f, .03f, .03f));
            LowPoly.Spike("Solapa", b, JacketDark, new Vector3(.1f, 1.37f, .08f), new Vector3(.03f, 1.18f, .15f), .06f, 3, .4f);
            // Pañuelo: el color del lugar en la batalla.
            Band(LowPoly.Limb("Pañuelo", b, Jacket, new Vector3(0, 1.34f, 0), new Vector3(0, 1.4f, 0), .16f, .15f, 7), band);
            // Brazo derecho suelto, con una sola muñequera oscura; el izquierdo, con la mano en la cadera.
            LowPoly.Limb("Manga derecha", b, Jacket, new Vector3(.24f, 1.32f, 0), new Vector3(.3f, 1.07f, .02f), .09f, .08f);
            LowPoly.Limb("Antebrazo derecho", b, Fur, new Vector3(.3f, 1.08f, .02f), new Vector3(.32f, .84f, .05f), .065f, .055f);
            LowPoly.Limb("Muñequera", b, Wrap, new Vector3(.31f, .98f, .03f), new Vector3(.32f, .86f, .05f), .07f, .065f);
            LowPoly.Blob("Mano derecha", b, Paw, new Vector3(.325f, .79f, .06f), new Vector3(.1f, .12f, .1f));
            LowPoly.Limb("Manga izquierda", b, Jacket, new Vector3(-.24f, 1.32f, 0), new Vector3(-.4f, 1.1f, -.02f), .09f, .08f);
            LowPoly.Limb("Antebrazo izquierdo", b, Fur, new Vector3(-.4f, 1.1f, -.02f), new Vector3(-.25f, .94f, .02f), .065f, .055f);
            LowPoly.Blob("Mano izquierda", b, Paw, new Vector3(-.23f, .93f, .03f), new Vector3(.1f, .1f, .1f));
            CastHand(b, new Vector3(.33f, .74f, .1f), ember);
            // Cabeza: angulosa, hocico crema largo, orejas grandes con inclinación distinta y puntas oscuras.
            var head = Head(b, new Vector3(0, 1.56f, .02f), new Vector3(-4, 0, 3));
            LowPoly.Blob("Cráneo", head, Fur, Vector3.zero, new Vector3(.34f, .3f, .32f), default, 6, 4);
            LowPoly.Blob("Mejillas", head, Cream, new Vector3(0, -.07f, .06f), new Vector3(.32f, .16f, .26f), default, 6, 4);
            LowPoly.Spike("Hocico", head, Cream, new Vector3(0, -.05f, .1f), new Vector3(0, -.06f, .34f), .085f, 4, .8f);
            LowPoly.Blob("Nariz", head, Eye, new Vector3(0, -.055f, .34f), new Vector3(.05f, .04f, .04f));
            LowPoly.Blob("Ojo derecho", head, Eye, new Vector3(.085f, .03f, .135f), new Vector3(.06f, .025f, .03f), new Vector3(0, 0, -12));
            LowPoly.Blob("Ojo izquierdo", head, Eye, new Vector3(-.085f, .03f, .135f), new Vector3(.06f, .025f, .03f), new Vector3(0, 0, 12));
            LowPoly.Spike("Oreja derecha", head, Fur, new Vector3(.1f, .1f, -.02f), new Vector3(.2f, .42f, -.05f), .1f, 3, .55f);
            LowPoly.Spike("Oreja izquierda", head, Fur, new Vector3(-.1f, .1f, -.02f), new Vector3(-.14f, .44f, -.02f), .1f, 3, .55f);
            LowPoly.Spike("Punta oreja derecha", head, Paw, new Vector3(.17f, .32f, -.04f), new Vector3(.2f, .42f, -.05f), .04f, 3, .55f);
            LowPoly.Spike("Punta oreja izquierda", head, Paw, new Vector3(-.13f, .34f, -.02f), new Vector3(-.14f, .44f, -.02f), .04f, 3, .55f);
            LowPoly.Spike("Interior oreja derecha", head, Cream, new Vector3(.1f, .12f, 0), new Vector3(.17f, .32f, -.02f), .05f, 3, .4f);
            LowPoly.Spike("Interior oreja izquierda", head, Cream, new Vector3(-.1f, .12f, 0), new Vector3(-.13f, .33f, 0), .05f, 3, .4f);
            // Cola grande con la punta crema en forma de llama, hecha de pelaje (no es fuego), al lado contrario de la mano en la cadera.
            LowPoly.Blob("Cola 1", b, Fur, new Vector3(.12f, .8f, -.24f), new Vector3(.22f, .22f, .3f), new Vector3(-30, 30, 0));
            LowPoly.Blob("Cola 2", b, Fur, new Vector3(.32f, .78f, -.38f), new Vector3(.38f, .36f, .42f), new Vector3(-10, 40, 0));
            LowPoly.Blob("Cola 3", b, Fur, new Vector3(.5f, .96f, -.44f), new Vector3(.42f, .44f, .38f), new Vector3(20, 30, -10));
            LowPoly.Blob("Punta de la cola", b, Cream, new Vector3(.58f, 1.18f, -.46f), new Vector3(.32f, .28f, .3f));
            LowPoly.Spike("Mechón de la cola", b, Cream, new Vector3(.58f, 1.24f, -.46f), new Vector3(.6f, 1.56f, -.48f), .11f, 4);
            LowPoly.Spike("Mechón lateral", b, Ochre, new Vector3(.5f, 1.24f, -.44f), new Vector3(.42f, 1.44f, -.46f), .07f, 4);
            LowPoly.Spike("Mechón lateral 2", b, Ochre, new Vector3(.68f, 1.2f, -.46f), new Vector3(.78f, 1.38f, -.46f), .06f, 4);
        }

        // ---------- Hielo · Oso polar: ancho y pesado, chaleco cruzado, fajín anudado y una hombrera de hielo ----------

        static void BuildBear(Transform b, Material band, Material ember)
        {
            Color Fur = new Color(.90f, .91f, .92f), Shade = new Color(.78f, .80f, .84f), Navy = new Color(.20f, .25f, .40f),
                NavyDark = new Color(.14f, .17f, .29f), Sash = new Color(.44f, .68f, .80f), Ice = new Color(.66f, .85f, .96f), IceDeep = new Color(.45f, .68f, .86f);
            foreach (float s in new[] { -1f, 1f })
            {
                LowPoly.Blob("Pie", b, Fur, new Vector3(.22f * s, .09f, .07f), new Vector3(.3f, .18f, .4f), default, 6, 4);
                LowPoly.Blob("Garras", b, Dark, new Vector3(.22f * s, .06f, .26f), new Vector3(.2f, .06f, .06f));
                LowPoly.Limb("Pierna", b, Fur, new Vector3(.22f * s, .14f, 0), new Vector3(.22f * s, .5f, 0), .14f, .15f);
                LowPoly.Limb("Pantalón corto", b, Navy, new Vector3(.21f * s, .42f, 0), new Vector3(.19f * s, .8f, 0), .2f, .21f);
            }
            LowPoly.Blob("Cadera", b, Navy, new Vector3(0, .8f, 0), new Vector3(.66f, .3f, .44f), default, 6, 4);
            // Tronco ancho de pelaje con el chaleco cruzado encima (el pelaje asoma en una V).
            LowPoly.Blob("Barriga", b, Fur, new Vector3(0, 1.12f, 0), new Vector3(.6f, .72f, .4f), default, 7, 4);
            Trunk("Chaleco", b, Navy, new Vector3(0, .8f, 0), new Vector3(0, 1.44f, 0), .37f, .42f, .74f, 6);
            LowPoly.Blob("Pecho", b, Fur, new Vector3(-.02f, 1.3f, .25f), new Vector3(.22f, .3f, .08f), default, 6, 3);
            LowPoly.Limb("Cruce del chaleco", b, NavyDark, new Vector3(.14f, 1.44f, .24f), new Vector3(-.06f, 1.08f, .29f), .035f, .035f, 4);
            // Fajín anudado: el color del jugador; el nudo y las puntas, azul claro siempre.
            Band(Trunk("Fajín", b, Sash, new Vector3(0, .88f, 0), new Vector3(0, 1f, 0), .41f, .41f, .76f, 7), band);
            LowPoly.Blob("Nudo del fajín", b, Sash, new Vector3(.1f, .93f, .3f), new Vector3(.15f, .13f, .1f), default, 5, 3);
            LowPoly.Spike("Punta del fajín", b, Sash, new Vector3(.1f, .9f, .31f), new Vector3(.16f, .66f, .3f), .06f, 3, .4f);
            LowPoly.Spike("Punta del fajín 2", b, Sash, new Vector3(.08f, .9f, .31f), new Vector3(.02f, .7f, .3f), .05f, 3, .4f);
            // Hombros y brazos gruesos colgando, con los puños cerrados.
            foreach (float s in new[] { -1f, 1f })
            {
                LowPoly.Blob("Hombro", b, Fur, new Vector3(.42f * s, 1.38f, 0), new Vector3(.34f, .3f, .32f), default, 6, 4);
                LowPoly.Limb("Brazo", b, Fur, new Vector3(.48f * s, 1.34f, 0), new Vector3(.54f * s, .94f, .02f), .14f, .13f);
                LowPoly.Limb("Antebrazo", b, Fur, new Vector3(.54f * s, .96f, .02f), new Vector3(.52f * s, .68f, .04f), .13f, .12f);
                LowPoly.Blob("Puño", b, Fur, new Vector3(.52f * s, .6f, .05f), new Vector3(.22f, .22f, .22f), default, 6, 4);
                LowPoly.Blob("Nudillos", b, Shade, new Vector3(.52f * s, .58f, .15f), new Vector3(.16f, .08f, .05f));
            }
            // Una sola hombrera de cristal de hielo, en el hombro derecho.
            LowPoly.Blob("Hombrera de hielo", b, Ice, new Vector3(.44f, 1.5f, 0), new Vector3(.38f, .2f, .38f), new Vector3(0, 20, -12), 5, 3);
            LowPoly.Spike("Cristal de la hombrera", b, IceDeep, new Vector3(.46f, 1.52f, .04f), new Vector3(.56f, 1.72f, .02f), .09f, 4);
            LowPoly.Spike("Cristal pequeño", b, Ice, new Vector3(.38f, 1.54f, -.06f), new Vector3(.4f, 1.68f, -.08f), .06f, 4);
            CastHand(b, new Vector3(.54f, .56f, .16f), ember);
            // Cabeza: redonda y pequeña para el cuerpo, hocico corto, orejas redondas y gesto serio.
            var head = Head(b, new Vector3(0, 1.68f, .06f), new Vector3(4, 0, 0));
            LowPoly.Blob("Cráneo", head, Fur, Vector3.zero, new Vector3(.42f, .38f, .4f), default, 6, 4);
            LowPoly.Blob("Hocico", head, Shade, new Vector3(0, -.07f, .16f), new Vector3(.22f, .16f, .24f), default, 6, 4);
            LowPoly.Blob("Nariz", head, Dark, new Vector3(0, -.03f, .28f), new Vector3(.1f, .06f, .06f));
            LowPoly.Blob("Ojo derecho", head, Dark, new Vector3(.1f, .06f, .17f), new Vector3(.055f, .03f, .03f), new Vector3(0, 0, 8));
            LowPoly.Blob("Ojo izquierdo", head, Dark, new Vector3(-.1f, .06f, .17f), new Vector3(.055f, .03f, .03f), new Vector3(0, 0, -8));
            LowPoly.Blob("Oreja derecha", head, Fur, new Vector3(.15f, .17f, -.03f), new Vector3(.12f, .11f, .07f));
            LowPoly.Blob("Oreja izquierda", head, Fur, new Vector3(-.15f, .17f, -.03f), new Vector3(.12f, .11f, .07f));
            LowPoly.Blob("Cola", b, Fur, new Vector3(0, .82f, -.3f), new Vector3(.13f, .13f, .1f));
        }

        // ---------- Agua · Ajolote: redondo y bajo, chaleco con bolsillos, branquias rosas y cola ancha ----------

        static void BuildAxolotl(Transform b, Material band, Material ember)
        {
            Color Skin = new Color(.38f, .76f, .73f), SkinLight = new Color(.52f, .84f, .86f), Gill = new Color(.94f, .45f, .45f),
                Vest = new Color(.18f, .24f, .38f), VestDark = new Color(.12f, .17f, .28f), Shirt = new Color(.93f, .88f, .74f), Pink = new Color(.95f, .55f, .6f);
            foreach (float s in new[] { -1f, 1f })
            {
                LowPoly.Blob("Pie", b, Skin, new Vector3(.15f * s, .07f, .07f), new Vector3(.22f, .12f, .28f), default, 6, 4);
                LowPoly.Limb("Pierna", b, Skin, new Vector3(.14f * s, .1f, 0), new Vector3(.14f * s, .3f, 0), .08f, .08f);
                LowPoly.Limb("Pantalón corto", b, Vest, new Vector3(.14f * s, .26f, 0), new Vector3(.13f * s, .5f, 0), .13f, .15f);
            }
            LowPoly.Blob("Cadera", b, Vest, new Vector3(0, .52f, 0), new Vector3(.44f, .22f, .34f), default, 6, 4);
            // Cuerpo redondo: camisa crema y chaleco abierto con dos bolsillos.
            LowPoly.Blob("Camisa", b, Shirt, new Vector3(0, .8f, 0), new Vector3(.44f, .56f, .34f), default, 7, 4);
            Trunk("Chaleco", b, Vest, new Vector3(0, .5f, 0), new Vector3(0, 1.02f, 0), .29f, .26f, .8f, 6);
            LowPoly.Blob("Abertura", b, Shirt, new Vector3(0, .84f, .21f), new Vector3(.15f, .34f, .07f), default, 6, 3);
            foreach (float s in new[] { -1f, 1f })
            {
                LowPoly.Blob("Bolsillo", b, VestDark, new Vector3(.14f * s, .64f, .22f), new Vector3(.13f, .1f, .04f), default, 4, 2);
                LowPoly.Blob("Tapa del bolsillo", b, VestDark, new Vector3(.14f * s, .7f, .23f), new Vector3(.14f, .03f, .04f));
            }
            Band(LowPoly.Limb("Cuello del chaleco", b, Vest, new Vector3(0, .98f, 0), new Vector3(0, 1.04f, 0), .25f, .22f, 7), band);
            // Brazos cortos con las palmas abiertas hacia arriba.
            foreach (float s in new[] { -1f, 1f })
            {
                LowPoly.Limb("Manga", b, Shirt, new Vector3(.25f * s, .94f, 0), new Vector3(.33f * s, .8f, .04f), .08f, .07f);
                LowPoly.Limb("Brazo", b, Skin, new Vector3(.33f * s, .8f, .04f), new Vector3(.4f * s, .76f, .1f), .06f, .055f);
                LowPoly.Blob("Palma", b, Skin, new Vector3(.43f * s, .76f, .13f), new Vector3(.14f, .06f, .13f), default, 6, 3);
            }
            CastHand(b, new Vector3(.43f, .84f, .14f), ember);
            // Cabeza grande y redonda: sonrisa abierta, un ojo guiñado y tres branquias rosas a cada lado.
            var head = Head(b, new Vector3(0, 1.24f, .03f), new Vector3(0, 0, -4));
            LowPoly.Blob("Cráneo", head, Skin, Vector3.zero, new Vector3(.62f, .46f, .5f), default, 8, 5);
            LowPoly.Blob("Ojo derecho", head, Dark, new Vector3(.13f, .05f, .21f), new Vector3(.07f, .08f, .04f));
            LowPoly.Blob("Ojo izquierdo guiñado", head, Dark, new Vector3(-.13f, .04f, .21f), new Vector3(.1f, .025f, .04f), new Vector3(0, 0, -8));
            LowPoly.Blob("Boca", head, Dark, new Vector3(0, -.08f, .22f), new Vector3(.18f, .07f, .05f));
            LowPoly.Blob("Lengua", head, Pink, new Vector3(0, -.1f, .235f), new Vector3(.09f, .035f, .035f));
            foreach (float s in new[] { -1f, 1f })
                for (int k = 0; k < 3; k++)
                {
                    var root = new Vector3(.25f * s, .08f + (k - 1) * .1f, -.04f);
                    var tip = new Vector3(.47f * s, .16f + (k - 1) * .2f, -.08f);
                    LowPoly.Spike("Branquia", head, Gill, root, tip, .06f, 4, .5f);
                    LowPoly.Spike("Fleco de la branquia", head, Gill, Vector3.Lerp(root, tip, .55f), Vector3.Lerp(root, tip, .55f) + new Vector3(.06f * s, .09f, 0), .035f, 3, .5f);
                }
            // Cola ancha que se curva hacia arriba al lado izquierdo, con la aleta más clara.
            LowPoly.Blob("Cola 1", b, Skin, new Vector3(-.16f, .42f, -.22f), new Vector3(.22f, .22f, .3f), new Vector3(0, -30, 0), 6, 4);
            LowPoly.Blob("Cola 2", b, Skin, new Vector3(-.38f, .42f, -.3f), new Vector3(.28f, .24f, .22f), new Vector3(0, -20, 10), 6, 4);
            LowPoly.Blob("Cola 3", b, Skin, new Vector3(-.56f, .56f, -.3f), new Vector3(.22f, .28f, .16f), new Vector3(0, 0, 30), 6, 4);
            LowPoly.Spike("Punta de la cola", b, Skin, new Vector3(-.6f, .66f, -.3f), new Vector3(-.58f, .9f, -.28f), .09f, 4, .5f);
            LowPoly.Spike("Aleta de la cola", b, SkinLight, new Vector3(-.4f, .52f, -.32f), new Vector3(-.66f, .84f, -.3f), .08f, 3, .3f);
        }

        // ---------- Viento · Halcón: esbelto y alto, poncho con franjas, brazos cruzados y patas de garra ----------

        static void BuildFalcon(Transform b, Material band, Material ember)
        {
            Color Feather = new Color(.92f, .9f, .84f), FeatherShade = new Color(.78f, .74f, .64f), Teal = new Color(.2f, .55f, .55f),
                Poncho = new Color(.86f, .8f, .64f), Khaki = new Color(.4f, .4f, .33f), Beak = new Color(.95f, .74f, .2f), Leg = new Color(.93f, .72f, .22f);
            foreach (float s in new[] { -1f, 1f })
            {
                for (int t = -1; t <= 1; t++)
                {
                    var from = new Vector3(.12f * s, .04f, .02f);
                    var to = new Vector3(.12f * s + t * .08f, .03f, .2f - Mathf.Abs(t) * .04f);
                    LowPoly.Spike("Dedo", b, Leg, from, to, .035f, 4);
                    LowPoly.Spike("Garra", b, Dark, to - (to - from).normalized * .03f, to + (to - from).normalized * .04f, .02f, 3);
                }
                LowPoly.Limb("Pata", b, Leg, new Vector3(.12f * s, .04f, 0), new Vector3(.12f * s, .3f, 0), .045f, .05f);
                LowPoly.Limb("Pantalón", b, Khaki, new Vector3(.13f * s, .26f, 0), new Vector3(.12f * s, .88f, 0), .11f, .13f);
                LowPoly.Blob("Rodilla holgada", b, Khaki, new Vector3(.135f * s, .42f, .01f), new Vector3(.24f, .24f, .24f), default, 6, 4);
            }
            LowPoly.Blob("Cadera", b, Khaki, new Vector3(0, .9f, 0), new Vector3(.34f, .2f, .26f), default, 6, 4);
            // Cuerpo esbelto bajo un poncho acampanado con franjas verde azulado.
            Trunk("Cuerpo", b, Feather, new Vector3(0, .86f, 0), new Vector3(0, 1.44f, 0), .17f, .16f, .85f);
            LowPoly.Limb("Poncho", b, Poncho, new Vector3(0, .74f, 0), new Vector3(0, 1.46f, 0), .42f, .16f, 8);
            LowPoly.Limb("Franja del poncho", b, Teal, new Vector3(0, .74f, 0), new Vector3(0, .82f, 0), .425f, .385f, 8);
            LowPoly.Limb("Franja alta", b, Teal, new Vector3(0, 1.16f, 0), new Vector3(0, 1.22f, 0), .28f, .25f, 8);
            Band(LowPoly.Limb("Cuello del poncho", b, Teal, new Vector3(0, 1.4f, 0), new Vector3(0, 1.48f, 0), .19f, .16f, 8), band);
            // Brazos de pluma cruzados sobre el pecho; las puntas de las alas asoman a los lados.
            LowPoly.Limb("Brazo cruzado derecho", b, Feather, new Vector3(-.22f, 1.12f, .24f), new Vector3(.24f, 1.17f, .3f), .07f, .065f);
            LowPoly.Limb("Brazo cruzado izquierdo", b, FeatherShade, new Vector3(.22f, 1.07f, .27f), new Vector3(-.24f, 1.12f, .33f), .07f, .065f);
            foreach (float s in new[] { -1f, 1f })
            {
                LowPoly.Spike("Ala", b, Feather, new Vector3(.36f * s, 1.12f, 0), new Vector3(.42f * s, .62f, -.06f), .11f, 4, .35f);
                LowPoly.Spike("Punta del ala", b, Teal, new Vector3(.4f * s, .82f, -.05f), new Vector3(.43f * s, .56f, -.07f), .06f, 4, .35f);
            }
            CastHand(b, new Vector3(.26f, 1.17f, .34f), ember);
            // Cabeza: pico amarillo con punta oscura, antifaz verde azulado y plumas de la nuca hacia atrás.
            var head = Head(b, new Vector3(0, 1.66f, .02f), new Vector3(0, 0, -3));
            LowPoly.Blob("Cráneo", head, Feather, Vector3.zero, new Vector3(.3f, .32f, .32f), default, 6, 4);
            LowPoly.Blob("Antifaz derecho", head, Teal, new Vector3(.11f, .03f, .07f), new Vector3(.1f, .05f, .16f), new Vector3(0, 0, -10));
            LowPoly.Blob("Antifaz izquierdo", head, Teal, new Vector3(-.11f, .03f, .07f), new Vector3(.1f, .05f, .16f), new Vector3(0, 0, 10));
            LowPoly.Blob("Ojo derecho", head, Dark, new Vector3(.12f, .04f, .12f), new Vector3(.045f, .04f, .03f));
            LowPoly.Blob("Ojo izquierdo", head, Dark, new Vector3(-.12f, .04f, .12f), new Vector3(.045f, .04f, .03f));
            LowPoly.Spike("Pico", head, Beak, new Vector3(0, -.02f, .12f), new Vector3(0, -.09f, .33f), .07f, 4, .8f);
            LowPoly.Spike("Punta del pico", head, Dark, new Vector3(0, -.075f, .28f), new Vector3(0, -.12f, .34f), .03f, 4, .8f);
            LowPoly.Spike("Plumas de la nuca", head, Feather, new Vector3(0, .08f, -.08f), new Vector3(0, .2f, -.3f), .08f, 3, .5f);
            LowPoly.Spike("Pluma de la nuca 2", head, FeatherShade, new Vector3(.05f, .03f, -.1f), new Vector3(.08f, .1f, -.3f), .06f, 3, .5f);
            LowPoly.Spike("Pluma de la nuca 3", head, FeatherShade, new Vector3(-.05f, .03f, -.1f), new Vector3(-.08f, .08f, -.28f), .06f, 3, .5f);
            LowPoly.Spike("Cola de plumas", b, Teal, new Vector3(0, .92f, -.16f), new Vector3(0, .46f, -.32f), .12f, 4, .3f);
        }

        // ---------- Rayo · Guepardo: atlético, camiseta sin mangas con un rayo, rodillera, cinta y cola con anillos ----------

        static void BuildCheetah(Transform b, Material band, Material ember)
        {
            Color Fur = new Color(.93f, .72f, .3f), Spot = new Color(.16f, .12f, .1f), Cream = new Color(.96f, .9f, .75f),
                Top = new Color(.22f, .22f, .26f), Bolt = new Color(.47f, .67f, .88f), Shorts = new Color(.8f, .6f, .2f), Wrap = new Color(.47f, .62f, .76f);
            foreach (float s in new[] { -1f, 1f })
            {
                LowPoly.Blob("Pie", b, Fur, new Vector3(.13f * s, .06f, .08f), new Vector3(.14f, .1f, .3f));
                LowPoly.Limb("Espinilla", b, Fur, new Vector3(.13f * s, .1f, 0), new Vector3(.13f * s, .5f, .01f), .06f, .07f);
                LowPoly.Limb("Muslo", b, Fur, new Vector3(.13f * s, .5f, .01f), new Vector3(.14f * s, .72f, 0), .075f, .095f);
                LowPoly.Limb("Pantalón corto", b, Shorts, new Vector3(.14f * s, .64f, 0), new Vector3(.14f * s, .92f, 0), .12f, .13f);
            }
            LowPoly.Limb("Rodillera", b, Wrap, new Vector3(-.13f, .44f, .01f), new Vector3(-.13f, .55f, .01f), .082f, .082f);
            LowPoly.Blob("Cadera", b, Shorts, new Vector3(0, .93f, 0), new Vector3(.36f, .18f, .26f), default, 6, 4);
            // Torso en V: camiseta oscura sin mangas con un rayo azul.
            Trunk("Camiseta", b, Top, new Vector3(0, .9f, 0), new Vector3(0, 1.38f, 0), .15f, .23f, .62f);
            LowPoly.Spike("Pecho", b, Cream, new Vector3(0, 1.4f, .08f), new Vector3(0, 1.26f, .12f), .07f, 3, .4f);
            var bolt = new[] { new Vector3(.07f, 1.3f, .14f), new Vector3(-.02f, 1.17f, .15f), new Vector3(.04f, 1.15f, .15f), new Vector3(-.05f, 1.0f, .14f) };
            for (int k = 0; k < bolt.Length - 1; k++) LowPoly.Limb("Rayo de la camiseta", b, Bolt, bolt[k], bolt[k + 1], .022f, .022f, 4);
            LowPoly.Limb("Cuello", b, Fur, new Vector3(0, 1.36f, .01f), new Vector3(0, 1.5f, .03f), .07f, .065f);
            // Brazo derecho suelto; el izquierdo, con la mano en la cadera. Muñequeras azules.
            foreach (float s in new[] { -1f, 1f }) LowPoly.Blob("Hombro", b, Fur, new Vector3(.22f * s, 1.33f, 0), new Vector3(.13f, .12f, .12f));
            LowPoly.Limb("Brazo derecho", b, Fur, new Vector3(.23f, 1.32f, 0), new Vector3(.29f, 1.05f, .01f), .06f, .055f);
            LowPoly.Limb("Antebrazo derecho", b, Fur, new Vector3(.29f, 1.05f, .01f), new Vector3(.31f, .8f, .04f), .05f, .045f);
            LowPoly.Limb("Muñequera derecha", b, Wrap, new Vector3(.305f, .88f, .03f), new Vector3(.31f, .8f, .04f), .055f, .05f);
            LowPoly.Blob("Mano derecha", b, Fur, new Vector3(.315f, .75f, .05f), new Vector3(.09f, .11f, .09f));
            LowPoly.Limb("Brazo izquierdo", b, Fur, new Vector3(-.23f, 1.32f, 0), new Vector3(-.36f, 1.09f, -.02f), .06f, .055f);
            LowPoly.Limb("Antebrazo izquierdo", b, Fur, new Vector3(-.36f, 1.09f, -.02f), new Vector3(-.21f, .96f, .02f), .05f, .045f);
            LowPoly.Limb("Muñequera izquierda", b, Wrap, new Vector3(-.3f, 1.04f, 0), new Vector3(-.23f, .97f, .02f), .055f, .05f);
            LowPoly.Blob("Mano izquierda", b, Fur, new Vector3(-.19f, .95f, .03f), new Vector3(.09f, .09f, .09f));
            CastHand(b, new Vector3(.32f, .7f, .1f), ember);
            // Manchas: pocas y grandes, para que se lean desde lejos.
            foreach (var p in new[] { new Vector3(.2f, .62f, .08f), new Vector3(-.08f, .66f, .09f), new Vector3(.18f, .3f, .06f), new Vector3(-.17f, .26f, .05f),
                         new Vector3(.3f, 1.2f, .05f), new Vector3(.3f, .98f, .05f), new Vector3(-.3f, 1.2f, .05f), new Vector3(.08f, .36f, .06f) })
                LowPoly.Blob("Mancha", b, Spot, p, new Vector3(.045f, .045f, .03f), default, 5, 3);
            // Cabeza pequeña y alta, con las marcas de lágrima, orejas redondas y una cinta del color del jugador.
            var head = Head(b, new Vector3(0, 1.62f, .04f), new Vector3(-3, 0, 0));
            LowPoly.Blob("Cráneo", head, Fur, Vector3.zero, new Vector3(.28f, .26f, .28f), default, 6, 4);
            LowPoly.Blob("Hocico", head, Cream, new Vector3(0, -.07f, .1f), new Vector3(.16f, .1f, .12f), default, 6, 3);
            LowPoly.Blob("Nariz", head, Spot, new Vector3(0, -.035f, .165f), new Vector3(.05f, .03f, .03f));
            LowPoly.Blob("Ojo derecho", head, Dark, new Vector3(.07f, .03f, .12f), new Vector3(.055f, .022f, .02f), new Vector3(0, 0, -12));
            LowPoly.Blob("Ojo izquierdo", head, Dark, new Vector3(-.07f, .03f, .12f), new Vector3(.055f, .022f, .02f), new Vector3(0, 0, 12));
            foreach (float s in new[] { -1f, 1f })
            {
                LowPoly.Limb("Lágrima", head, Spot, new Vector3(.065f * s, .01f, .13f), new Vector3(.05f * s, -.09f, .14f), .014f, .01f, 4);
                LowPoly.Blob("Oreja", head, Fur, new Vector3(.1f * s, .13f, -.02f), new Vector3(.08f, .08f, .04f));
                LowPoly.Blob("Dorso de la oreja", head, Spot, new Vector3(.1f * s, .14f, -.04f), new Vector3(.06f, .06f, .02f));
            }
            Band(LowPoly.Limb("Cinta", b, Wrap, new Vector3(0, 1.66f, .02f), new Vector3(0, 1.71f, .02f), .148f, .145f, 7), band);
            // Cola larga y fina que se curva, con anillos oscuros hacia la punta.
            var tail = new[] { new Vector3(0, .88f, -.14f), new Vector3(-.12f, .62f, -.4f), new Vector3(-.32f, .42f, -.54f), new Vector3(-.52f, .5f, -.6f), new Vector3(-.58f, .74f, -.56f) };
            for (int k = 0; k < tail.Length - 1; k++) LowPoly.Limb("Cola", b, k == tail.Length - 2 ? Spot : Fur, tail[k], tail[k + 1], .05f - k * .005f, .045f - k * .005f, 5);
            LowPoly.Limb("Anillo de la cola", b, Spot, Vector3.Lerp(tail[2], tail[3], .3f), Vector3.Lerp(tail[2], tail[3], .5f), .044f, .044f, 5);
            LowPoly.Limb("Anillo de la cola 2", b, Spot, Vector3.Lerp(tail[2], tail[3], .75f), Vector3.Lerp(tail[2], tail[3], .95f), .04f, .04f, 5);
        }

        // ---------- Tierra · Armadillo: compacto, caparazón de bandas, delantal de cuero y una piedra en la mano ----------

        static void BuildArmadillo(Transform b, Material band, Material ember)
        {
            Color Skin = new Color(.66f, .45f, .32f), Shell = new Color(.52f, .33f, .25f), ShellDark = new Color(.4f, .25f, .19f),
                Shirt = new Color(.88f, .82f, .67f), Leather = new Color(.48f, .3f, .18f), LeatherDark = new Color(.36f, .22f, .13f),
                Trousers = new Color(.3f, .27f, .26f), Stone = new Color(.5f, .48f, .47f), Scarf = new Color(.72f, .5f, .3f);
            foreach (float s in new[] { -1f, 1f })
            {
                LowPoly.Blob("Pie", b, Skin, new Vector3(.18f * s, .07f, .08f), new Vector3(.24f, .13f, .32f), default, 6, 4);
                LowPoly.Blob("Garras", b, Dark, new Vector3(.18f * s, .05f, .24f), new Vector3(.16f, .05f, .05f));
                LowPoly.Limb("Pantalón", b, Trousers, new Vector3(.18f * s, .12f, 0), new Vector3(.18f * s, .58f, 0), .13f, .15f);
            }
            LowPoly.Blob("Cadera", b, Trousers, new Vector3(0, .62f, 0), new Vector3(.54f, .28f, .4f), default, 6, 4);
            // Caparazón grande a la espalda, con bandas más oscuras.
            LowPoly.Blob("Caparazón", b, Shell, new Vector3(0, .98f, -.2f), new Vector3(.84f, .92f, .66f), default, 8, 5);
            for (int k = 0; k < 3; k++)
                LowPoly.Blob("Banda del caparazón", b, ShellDark, new Vector3(0, .78f + k * .2f, -.27f), new Vector3(.86f - Mathf.Abs(k - 1) * .1f, .06f, .56f), default, 8, 3);
            // Cuerpo: camisa crema con mangas remangadas y delantal de cuero con un bolsillo.
            LowPoly.Blob("Camisa", b, Shirt, new Vector3(0, .92f, .04f), new Vector3(.6f, .6f, .46f), default, 7, 4);
            Trunk("Delantal", b, Leather, new Vector3(0, .42f, .2f), new Vector3(0, 1.14f, .23f), .25f, .2f, .22f, 6);
            LowPoly.Blob("Bolsillo del delantal", b, LeatherDark, new Vector3(0, .74f, .27f), new Vector3(.2f, .12f, .03f), default, 4, 2);
            foreach (float s in new[] { -1f, 1f })
                LowPoly.Limb("Tirante", b, LeatherDark, new Vector3(.12f * s, 1.12f, .22f), new Vector3(.2f * s, 1.22f, 0), .025f, .025f, 4);
            Band(LowPoly.Limb("Pañuelo", b, Scarf, new Vector3(0, 1.18f, .02f), new Vector3(0, 1.26f, .03f), .2f, .17f, 7), band);
            // Brazo derecho alzado con una piedra; el izquierdo, colgando.
            foreach (float s in new[] { -1f, 1f }) LowPoly.Limb("Manga remangada", b, Shirt, new Vector3(.3f * s, 1.12f, 0), new Vector3(.38f * s, .92f, .02f), .1f, .095f);
            LowPoly.Limb("Antebrazo derecho", b, Skin, new Vector3(.38f, .92f, .02f), new Vector3(.37f, 1.06f, .24f), .08f, .07f);
            LowPoly.Blob("Mano derecha", b, Skin, new Vector3(.37f, 1.1f, .28f), new Vector3(.12f, .11f, .12f));
            LowPoly.Blob("Piedra", b, Stone, new Vector3(.37f, 1.19f, .3f), new Vector3(.13f, .11f, .12f), new Vector3(20, 30, 0), 5, 3);
            LowPoly.Limb("Antebrazo izquierdo", b, Skin, new Vector3(-.38f, .92f, .02f), new Vector3(-.42f, .72f, .05f), .08f, .07f);
            LowPoly.Blob("Mano izquierda", b, Skin, new Vector3(-.42f, .66f, .06f), new Vector3(.12f, .12f, .12f));
            CastHand(b, new Vector3(.37f, 1.3f, .31f), ember);
            // Cabeza: hocico largo y estrecho, orejas largas y placas en la coronilla.
            var head = Head(b, new Vector3(0, 1.38f, .1f), new Vector3(6, 0, 0));
            LowPoly.Blob("Cráneo", head, Skin, Vector3.zero, new Vector3(.28f, .26f, .3f), default, 6, 4);
            LowPoly.Blob("Placas de la cabeza", head, Shell, new Vector3(0, .08f, -.02f), new Vector3(.27f, .12f, .3f), default, 6, 3);
            LowPoly.Spike("Hocico", head, Skin, new Vector3(0, -.03f, .1f), new Vector3(0, -.09f, .42f), .075f, 5, .85f);
            LowPoly.Blob("Nariz", head, Dark, new Vector3(0, -.09f, .42f), new Vector3(.045f, .035f, .035f));
            LowPoly.Blob("Ojo derecho", head, Dark, new Vector3(.095f, .02f, .12f), new Vector3(.04f, .035f, .02f));
            LowPoly.Blob("Ojo izquierdo", head, Dark, new Vector3(-.095f, .02f, .12f), new Vector3(.04f, .035f, .02f));
            LowPoly.Spike("Oreja derecha", head, Skin, new Vector3(.08f, .1f, -.04f), new Vector3(.17f, .36f, -.1f), .06f, 4, .5f);
            LowPoly.Spike("Oreja izquierda", head, Skin, new Vector3(-.08f, .1f, -.04f), new Vector3(-.15f, .36f, -.12f), .06f, 4, .5f);
            // Cola en cono, también con bandas.
            LowPoly.Limb("Cola", b, Shell, new Vector3(0, .48f, -.42f), new Vector3(.06f, .08f, -.86f), .1f, .02f, 6);
            LowPoly.Limb("Banda de la cola", b, ShellDark, new Vector3(.02f, .34f, -.57f), new Vector3(.03f, .3f, -.61f), .075f, .07f, 6);
        }

        // ---------- Naturaleza · Ciervo: ligero, túnica verde, astas con hojas y pezuñas finas ----------

        static void BuildDeer(Transform b, Material band, Material ember)
        {
            Color Fur = new Color(.8f, .6f, .4f), Cream = new Color(.95f, .89f, .77f), Hoof = new Color(.2f, .15f, .12f), Tunic = new Color(.48f, .58f, .22f),
                TunicDark = new Color(.36f, .45f, .16f), Trousers = new Color(.42f, .3f, .21f), Antler = new Color(.47f, .34f, .23f), Leaf = new Color(.46f, .72f, .26f);
            foreach (float s in new[] { -1f, 1f })
            {
                LowPoly.Blob("Pezuña", b, Hoof, new Vector3(.12f * s, .05f, .05f), new Vector3(.11f, .1f, .15f), default, 5, 3);
                LowPoly.Limb("Espinilla", b, Fur, new Vector3(.12f * s, .08f, 0), new Vector3(.12f * s, .42f, 0), .045f, .055f);
                LowPoly.Limb("Pantalón", b, Trousers, new Vector3(.12f * s, .38f, 0), new Vector3(.12f * s, .86f, 0), .1f, .13f);
                LowPoly.Blob("Rodilla", b, Trousers, new Vector3(.12f * s, .5f, .01f), new Vector3(.2f, .18f, .2f), default, 6, 4);
            }
            LowPoly.Blob("Cadera", b, Trousers, new Vector3(0, .88f, 0), new Vector3(.34f, .2f, .26f), default, 6, 4);
            // Túnica verde de manga corta, acampanada abajo, con el cruce y dos cierres a un lado.
            Trunk("Túnica", b, Tunic, new Vector3(0, 1.38f, 0), new Vector3(0, .72f, 0), .18f, .25f, .82f);
            LowPoly.Spike("Cruce de la túnica", b, TunicDark, new Vector3(.1f, 1.37f, .11f), new Vector3(-.05f, 1.08f, .19f), .06f, 3, .4f);
            LowPoly.Blob("Cierre 1", b, Hoof, new Vector3(-.07f, 1.12f, .2f), new Vector3(.06f, .03f, .03f));
            LowPoly.Blob("Cierre 2", b, Hoof, new Vector3(-.07f, 1.0f, .21f), new Vector3(.06f, .03f, .03f));
            LowPoly.Limb("Cinturón", b, Trousers, new Vector3(0, .86f, 0), new Vector3(0, .92f, 0), .21f, .21f, 7);
            // Mano izquierda en la cadera; la derecha, suelta.
            foreach (float s in new[] { -1f, 1f }) LowPoly.Limb("Manga corta", b, Tunic, new Vector3(.21f * s, 1.32f, 0), new Vector3(.28f * s, 1.15f, 0), .08f, .085f);
            LowPoly.Limb("Antebrazo derecho", b, Fur, new Vector3(.28f, 1.16f, 0), new Vector3(.3f, .86f, .03f), .045f, .04f);
            LowPoly.Blob("Mano derecha", b, Fur, new Vector3(.305f, .81f, .04f), new Vector3(.08f, .1f, .08f));
            LowPoly.Limb("Antebrazo izquierdo", b, Fur, new Vector3(-.28f, 1.16f, 0), new Vector3(-.2f, .95f, .03f), .045f, .04f);
            LowPoly.Blob("Mano izquierda", b, Fur, new Vector3(-.18f, .93f, .04f), new Vector3(.08f, .08f, .08f));
            CastHand(b, new Vector3(.31f, .76f, .09f), ember);
            // Cuello largo con el pañuelo del color del jugador.
            LowPoly.Limb("Cuello", b, Fur, new Vector3(0, 1.34f, .01f), new Vector3(0, 1.54f, .05f), .065f, .06f);
            LowPoly.Spike("Garganta", b, Cream, new Vector3(0, 1.36f, .06f), new Vector3(0, 1.52f, .1f), .045f, 3, .5f);
            Band(LowPoly.Limb("Pañuelo", b, TunicDark, new Vector3(0, 1.36f, .01f), new Vector3(0, 1.42f, .02f), .12f, .1f, 7), band);
            // Cabeza: hocico fino, orejas abiertas hacia los lados y astas con hojas pequeñas.
            var head = Head(b, new Vector3(0, 1.62f, .06f), new Vector3(-2, 0, 4));
            LowPoly.Blob("Cráneo", head, Fur, Vector3.zero, new Vector3(.24f, .24f, .26f), default, 6, 4);
            LowPoly.Spike("Hocico", head, Fur, new Vector3(0, -.03f, .08f), new Vector3(0, -.08f, .28f), .07f, 5, .85f);
            LowPoly.Blob("Boca", head, Cream, new Vector3(0, -.09f, .16f), new Vector3(.1f, .06f, .12f));
            LowPoly.Blob("Nariz", head, Dark, new Vector3(0, -.075f, .27f), new Vector3(.045f, .035f, .03f));
            LowPoly.Blob("Ojo derecho", head, Dark, new Vector3(.08f, .03f, .1f), new Vector3(.045f, .035f, .02f));
            LowPoly.Blob("Ojo izquierdo", head, Dark, new Vector3(-.08f, .03f, .1f), new Vector3(.045f, .035f, .02f));
            foreach (float s in new[] { -1f, 1f })
            {
                LowPoly.Spike("Oreja", head, Fur, new Vector3(.1f * s, .06f, -.03f), new Vector3(.28f * s, .11f, -.06f), .06f, 4, .4f);
                LowPoly.Spike("Interior de la oreja", head, Cream, new Vector3(.11f * s, .065f, -.015f), new Vector3(.24f * s, .1f, -.04f), .035f, 3, .4f);
                LowPoly.Limb("Asta", head, Antler, new Vector3(.06f * s, .1f, -.02f), new Vector3(.14f * s, .38f, -.05f), .022f, .016f, 5);
                LowPoly.Limb("Rama del asta", head, Antler, new Vector3(.11f * s, .27f, -.04f), new Vector3(.24f * s, .38f, -.03f), .016f, .012f, 5);
                LowPoly.Limb("Punta del asta", head, Antler, new Vector3(.14f * s, .37f, -.05f), new Vector3(.12f * s, .48f, -.07f), .014f, .01f, 5);
            }
            LowPoly.Blob("Hoja", head, Leaf, new Vector3(.27f, .41f, -.03f), new Vector3(.09f, .03f, .05f), new Vector3(0, 0, 30), 5, 3);
            LowPoly.Blob("Hoja 2", head, Leaf, new Vector3(-.13f, .52f, -.07f), new Vector3(.08f, .03f, .05f), new Vector3(0, 0, -40), 5, 3);
            LowPoly.Blob("Cola", b, Cream, new Vector3(0, .92f, -.17f), new Vector3(.1f, .13f, .08f));
        }

        // ---------- Sombra · Pantera: baja y alerta, agachada, sudadera con capucha morada y cola larga ----------

        static void BuildPanther(Transform b, Material band, Material ember)
        {
            Color Fur = new Color(.29f, .28f, .33f), FurLight = new Color(.4f, .38f, .44f), Eye = new Color(.72f, .52f, 1f),
                Hood = new Color(.42f, .25f, .45f), HoodLight = new Color(.56f, .36f, .58f), Trousers = new Color(.25f, .23f, .27f), Stitch = new Color(.6f, .45f, .5f);
            // Piernas flexionadas: rodillas hacia delante y la cadera baja.
            foreach (float s in new[] { -1f, 1f })
            {
                LowPoly.Blob("Pie", b, Fur, new Vector3(.17f * s, .06f, .1f), new Vector3(.16f, .1f, .28f));
                LowPoly.Limb("Muslo", b, Trousers, new Vector3(.16f * s, .66f, -.06f), new Vector3(.18f * s, .4f, .14f), .14f, .12f);
                LowPoly.Limb("Pierna", b, Trousers, new Vector3(.18f * s, .4f, .14f), new Vector3(.17f * s, .1f, .06f), .11f, .09f);
                LowPoly.Blob("Rodilla", b, Trousers, new Vector3(.18f * s, .4f, .14f), new Vector3(.2f, .2f, .2f), default, 6, 4);
            }
            LowPoly.Limb("Remiendo", b, Stitch, new Vector3(-.24f, .36f, .25f), new Vector3(-.12f, .46f, .25f), .012f, .012f, 4);
            LowPoly.Limb("Remiendo 2", b, Stitch, new Vector3(-.24f, .46f, .25f), new Vector3(-.12f, .36f, .25f), .012f, .012f, 4);
            LowPoly.Blob("Cadera", b, Trousers, new Vector3(0, .68f, -.06f), new Vector3(.38f, .22f, .3f), default, 6, 4);
            // Torso inclinado hacia delante con la sudadera morada y un cuello de capucha amplio.
            Trunk("Sudadera", b, Hood, new Vector3(0, .64f, -.06f), new Vector3(0, 1.12f, .12f), .2f, .23f, .72f);
            LowPoly.Blob("Capucha", b, Hood, new Vector3(0, 1.15f, .04f), new Vector3(.5f, .24f, .42f), new Vector3(-15, 0, 0), 7, 4);
            Band(LowPoly.Blob("Borde de la capucha", b, HoodLight, new Vector3(0, 1.12f, .08f), new Vector3(.54f, .08f, .44f), new Vector3(-15, 0, 0), 7, 3), band);
            LowPoly.Limb("Costura", b, Stitch, new Vector3(.04f, .98f, .23f), new Vector3(.14f, .88f, .22f), .012f, .012f, 4);
            LowPoly.Limb("Costura 2", b, Stitch, new Vector3(.04f, .88f, .22f), new Vector3(.14f, .98f, .23f), .012f, .012f, 4);
            // Brazos hacia delante, con las garras listas.
            LowPoly.Limb("Manga derecha", b, Hood, new Vector3(.24f, 1.06f, .1f), new Vector3(.32f, .8f, .24f), .075f, .07f);
            LowPoly.Limb("Antebrazo derecho", b, Fur, new Vector3(.32f, .8f, .24f), new Vector3(.3f, .62f, .32f), .055f, .05f);
            LowPoly.Blob("Mano derecha", b, Fur, new Vector3(.3f, .58f, .34f), new Vector3(.11f, .1f, .11f));
            LowPoly.Limb("Manga izquierda", b, Hood, new Vector3(-.24f, 1.06f, .08f), new Vector3(-.34f, .82f, .12f), .075f, .07f);
            LowPoly.Limb("Antebrazo izquierdo", b, Fur, new Vector3(-.34f, .82f, .12f), new Vector3(-.32f, .64f, .2f), .055f, .05f);
            LowPoly.Blob("Mano izquierda", b, Fur, new Vector3(-.32f, .6f, .22f), new Vector3(.11f, .1f, .11f));
            CastHand(b, new Vector3(.3f, .53f, .4f), ember);
            // Cabeza baja y adelantada: ojos violetas entornados y orejas pequeñas.
            var head = Head(b, new Vector3(0, 1.3f, .2f), new Vector3(8, 0, 0));
            LowPoly.Blob("Cráneo", head, Fur, Vector3.zero, new Vector3(.3f, .26f, .3f), default, 6, 4);
            LowPoly.Blob("Hocico", head, FurLight, new Vector3(0, -.06f, .11f), new Vector3(.17f, .1f, .12f), default, 6, 3);
            LowPoly.Blob("Nariz", head, Dark, new Vector3(0, -.035f, .17f), new Vector3(.05f, .03f, .03f));
            LowPoly.Blob("Ojo derecho", head, Eye, new Vector3(.075f, .03f, .13f), new Vector3(.065f, .025f, .02f), new Vector3(0, 0, -16));
            LowPoly.Blob("Ojo izquierdo", head, Eye, new Vector3(-.075f, .03f, .13f), new Vector3(.065f, .025f, .02f), new Vector3(0, 0, 16));
            LowPoly.Blob("Oreja derecha", head, Fur, new Vector3(.11f, .12f, -.03f), new Vector3(.09f, .09f, .04f));
            LowPoly.Blob("Oreja izquierda", head, Fur, new Vector3(-.11f, .12f, -.03f), new Vector3(.09f, .09f, .04f));
            // Cola larga que sube en curva por detrás.
            var tail = new[] { new Vector3(0, .66f, -.2f), new Vector3(.2f, .5f, -.5f), new Vector3(.48f, .55f, -.6f), new Vector3(.6f, .85f, -.55f), new Vector3(.52f, 1.08f, -.5f) };
            for (int k = 0; k < tail.Length - 1; k++) LowPoly.Limb("Cola", b, Fur, tail[k], tail[k + 1], .06f - k * .006f, .055f - k * .006f, 5);
        }
    }
}
