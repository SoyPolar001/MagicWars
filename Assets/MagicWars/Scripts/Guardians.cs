using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Guardianes (dirección artística 04): animales humanizados con acabado 3D facetado y mate. Por ahora solo el de Fuego, el
    /// <b>Zorro ígneo</b>, como implementación representativa para revisar el estilo en la cámara real; las otras siete clases siguen con
    /// el mago anterior hasta que se apruebe. Solo cambia el aspecto: el cuerpo de colisión, la velocidad, la vida y los hechizos son los
    /// mismos para todos.
    /// </summary>
    public static class Guardians
    {
        /// <summary>¿Esta clase ya tiene su guardián?</summary>
        public static bool Has(Element e) => e == Element.Fire;

        public static string Name(Element e) =>
            e == Element.Fire ? "ZORRO ÍGNEO" : e == Element.Ice ? "OSO POLAR" : e == Element.Water ? "AJOLOTE" : e == Element.Wind ? "HALCÓN"
            : e == Element.Lightning ? "GUEPARDO" : e == Element.Earth ? "ARMADILLO" : e == Element.Nature ? "CIERVO" : "PANTERA";

        // Paleta del zorro: pocas masas de color, sin dorados.
        static readonly Color Fur = new Color(.86f, .42f, .16f), Cream = new Color(.96f, .88f, .72f), Paw = new Color(.24f, .19f, .17f),
            Jacket = new Color(.70f, .25f, .14f), JacketDark = new Color(.52f, .17f, .10f), Trousers = new Color(.27f, .23f, .24f),
            Wrap = new Color(.17f, .15f, .16f), Eye = new Color(.10f, .08f, .08f), Ochre = new Color(.93f, .74f, .45f);

        /// <summary>Construye el modelo del guardián de una clase dentro de <paramref name="body"/>. Devuelve falso si esa clase aún no lo tiene.</summary>
        public static bool Build(Element e, Transform body, Material band, Material ember)
        {
            if (e != Element.Fire) return false;
            BuildFox(body, band, ember);
            return true;
        }

        static void BuildFox(Transform b, Material band, Material ember)
        {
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
            // Pañuelo: el color del lugar en la batalla (J1…J6); si no hay, la chaqueta.
            var scarf = LowPoly.Limb("Banda del jugador", b, Jacket, new Vector3(0, 1.34f, 0), new Vector3(0, 1.4f, 0), .16f, .15f, 7);
            if (band) scarf.GetComponent<MeshRenderer>().sharedMaterial = band;
            // Brazo derecho suelto, con una sola muñequera oscura; el izquierdo, con la mano en la cadera.
            LowPoly.Limb("Manga derecha", b, Jacket, new Vector3(.24f, 1.32f, 0), new Vector3(.3f, 1.07f, .02f), .09f, .08f);
            LowPoly.Limb("Antebrazo derecho", b, Fur, new Vector3(.3f, 1.08f, .02f), new Vector3(.32f, .84f, .05f), .065f, .055f);
            LowPoly.Limb("Muñequera", b, Wrap, new Vector3(.31f, .98f, .03f), new Vector3(.32f, .86f, .05f), .07f, .065f);
            LowPoly.Blob("Mano derecha", b, Paw, new Vector3(.325f, .79f, .06f), new Vector3(.1f, .12f, .1f));
            LowPoly.Limb("Manga izquierda", b, Jacket, new Vector3(-.24f, 1.32f, 0), new Vector3(-.4f, 1.1f, -.02f), .09f, .08f);
            LowPoly.Limb("Antebrazo izquierdo", b, Fur, new Vector3(-.4f, 1.1f, -.02f), new Vector3(-.25f, .94f, .02f), .065f, .055f);
            LowPoly.Blob("Mano izquierda", b, Paw, new Vector3(-.23f, .93f, .03f), new Vector3(.1f, .1f, .1f));
            // La chispa que crece al avisar de un ataque (la anima Wizard): pequeña, en la mano derecha; en reposo apenas se ve.
            var hand = new GameObject("Mano que lanza").transform;
            hand.SetParent(b, false);
            hand.localPosition = new Vector3(.33f, .74f, .1f);
            hand.localScale = Vector3.one * .35f;
            var spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spark.name = "Ascua del bastón";
            ArenaWorld.Dispose(spark.GetComponent<Collider>());
            spark.transform.SetParent(hand, false);
            spark.transform.localScale = Vector3.one * .24f;
            spark.GetComponent<MeshRenderer>().sharedMaterial = ember;
            // Cabeza: angulosa, hocico crema largo, orejas grandes con inclinación distinta y puntas oscuras.
            var head = new GameObject("Cabeza").transform;
            head.SetParent(b, false);
            head.localPosition = new Vector3(0, 1.56f, .02f);
            head.localRotation = Quaternion.Euler(-4, 0, 3);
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
            // Cola grande con la punta crema en forma de llama, hecha de pelaje (no es fuego).
            // Cola al lado contrario de la mano en la cadera, como en la referencia (se ve junto al cuerpo, no detrás).
            LowPoly.Blob("Cola 1", b, Fur, new Vector3(.12f, .8f, -.24f), new Vector3(.22f, .22f, .3f), new Vector3(-30, 30, 0));
            LowPoly.Blob("Cola 2", b, Fur, new Vector3(.32f, .78f, -.38f), new Vector3(.38f, .36f, .42f), new Vector3(-10, 40, 0));
            LowPoly.Blob("Cola 3", b, Fur, new Vector3(.5f, .96f, -.44f), new Vector3(.42f, .44f, .38f), new Vector3(20, 30, -10));
            LowPoly.Blob("Punta de la cola", b, Cream, new Vector3(.58f, 1.18f, -.46f), new Vector3(.32f, .28f, .3f));
            LowPoly.Spike("Mechón de la cola", b, Cream, new Vector3(.58f, 1.24f, -.46f), new Vector3(.6f, 1.56f, -.48f), .11f, 4);
            LowPoly.Spike("Mechón lateral", b, Ochre, new Vector3(.5f, 1.24f, -.44f), new Vector3(.42f, 1.44f, -.46f), .07f, 4);
            LowPoly.Spike("Mechón lateral 2", b, Ochre, new Vector3(.68f, 1.2f, -.46f), new Vector3(.78f, 1.38f, -.46f), .06f, 4);
        }
    }
}
