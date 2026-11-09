using System;
using UnityEngine;

namespace MagicWars
{
    /// <summary>Elemento de un mago o de un hechizo. <c>Neutral</c> se usa para los centinelas y las pruebas.</summary>
    public enum Element { Fire, Ice, Neutral, Water, Wind, Lightning }

    /// <summary>Muestra un campo en el Inspector con una etiqueta en español (y deslizador si se indica un rango).</summary>
    public sealed class EtiquetaAttribute : PropertyAttribute
    {
        public readonly string Text;
        public readonly float Min, Max;
        public readonly bool HasRange;
        public EtiquetaAttribute(string text) { Text = text; }
        public EtiquetaAttribute(string text, float min, float max) { Text = text; Min = min; Max = max; HasRange = true; }
    }

    /// <summary>Valores del mago de fuego. Por defecto son exactamente los de la etapa anterior.</summary>
    [Serializable]
    public sealed class FireValues
    {
        [Header("Bola de fuego")]
        [Etiqueta("Daño", 1, 120)] public int DanoBola = 35;
        [Etiqueta("Velocidad (m/s)", 4, 30)] public float VelocidadBola = 16;
        [Etiqueta("Recarga (s)", .1f, 2)] public float RecargaBola = .38f;

        [Header("Sello de brasas")]
        [Etiqueta("Daño", 1, 200)] public int DanoSello = 65;
        [Etiqueta("Radio (m)", .5f, 4)] public float RadioSello = 1.65f;
        [Etiqueta("Aviso antes de explotar (s)", .2f, 2)] public float AvisoSello = .7f;
        [Etiqueta("Recarga (s)", .5f, 15)] public float RecargaSello = 4;
        [Etiqueta("Alcance (m)", 2, 10)] public float AlcanceSello = 6;

        [Header("Abanico de brasas")]
        [Tooltip("Daño de cada brasa. Cada rival recibe como mucho un impacto por lanzamiento.")]
        [Etiqueta("Daño", 1, 120)] public int DanoAbanico = 18;
        [Etiqueta("Brasas", 2, 9)] public int BrasasAbanico = 5;
        [Etiqueta("Apertura del cono (°)", 10, 120)] public float AnguloAbanico = 60;
        [Etiqueta("Alcance (m)", 1, 8)] public float AlcanceAbanico = 4.5f;
        [Etiqueta("Velocidad (m/s)", 4, 40)] public float VelocidadAbanico = 18;
        [Etiqueta("Recarga (s)", .2f, 10)] public float RecargaAbanico = 2.5f;
    }

    /// <summary>Valores del mago de hielo.</summary>
    [Serializable]
    public sealed class IceValues
    {
        [Header("Esquirla de hielo")]
        [Etiqueta("Daño", 1, 120)] public int DanoEsquirla = 20;
        [Etiqueta("Velocidad (m/s)", 4, 30)] public float VelocidadEsquirla = 18;
        [Etiqueta("Recarga (s)", .1f, 2)] public float RecargaEsquirla = .45f;
        [Tooltip("Fracción de velocidad que quita cada esquirla (0,4 = 40 % más lento).")]
        [Etiqueta("Ralentización", 0, .9f)] public float Ralentizacion = .4f;
        [Etiqueta("Duración de la ralentización (s)", .1f, 5)] public float DuracionRalentizacion = 1.5f;
        [Tooltip("Tope de ralentización. Varias esquirlas no suman: se queda la más fuerte y se renueva la duración.")]
        [Etiqueta("Ralentización máxima", 0, .9f)] public float RalentizacionMaxima = .5f;

        [Header("Muro de hielo")]
        [Etiqueta("Vida", 10, 600)] public int VidaMuro = 160;
        [Etiqueta("Duración (s)", 1, 20)] public float DuracionMuro = 6;
        [Etiqueta("Recarga (s)", .5f, 20)] public float RecargaMuro = 7;
        [Etiqueta("Alcance máximo (m)", 2, 9)] public float AlcanceMuro = 5;
        [Etiqueta("Distancia mínima (m)", 1, 3)] public float DistanciaMinimaMuro = 1.6f;
        [Etiqueta("Aviso de colocación (s)", .05f, 1.5f)] public float AvisoMuro = .35f;
        [Etiqueta("Largo (m)", 1, 5)] public float LargoMuro = 2.6f;
        [Etiqueta("Alto (m)", 1.1f, 2.5f)] public float AltoMuro = 1.5f;
        [Etiqueta("Grosor (m)", .2f, 1)] public float GrosorMuro = .45f;

        [Header("Armadura de escarcha")]
        [Etiqueta("Duración (s)", .2f, 5)] public float DuracionArmadura = 1.5f;
        [Tooltip("Parte del siguiente golpe que absorbe (0,6 = recibe solo el 40 %). Después se rompe.")]
        [Etiqueta("Absorción", .1f, 1)] public float AbsorcionArmadura = .6f;
        [Etiqueta("Recarga (s)", .5f, 20)] public float RecargaArmadura = 6;

        [Header("Interacción elemental con el muro")]
        [Tooltip("El fuego derrite el muro: su daño contra el muro se multiplica por este valor.")]
        [Etiqueta("Multiplicador del fuego", .1f, 5)] public float MultiplicadorFuego = 2;
        [Tooltip("El hielo apenas lo daña: su daño contra el muro se multiplica por este valor.")]
        [Etiqueta("Multiplicador del hielo", 0, 2)] public float MultiplicadorHielo = .5f;
    }

    /// <summary>Valores del mago de agua.</summary>
    [Serializable]
    public sealed class WaterValues
    {
        [Header("Pulso de agua")]
        [Etiqueta("Daño", 0, 120)] public int DanoPulso = 12;
        [Etiqueta("Velocidad (m/s)", 4, 30)] public float VelocidadPulso = 15;
        [Etiqueta("Recarga (s)", .1f, 2)] public float RecargaPulso = .6f;
        [Etiqueta("Alcance (m)", 2, 20)] public float AlcancePulso = 9;
        [Tooltip("Metros que retrocede el mago alcanzado en suelo normal (se detiene antes si choca con algo).")]
        [Etiqueta("Empuje (m)", 0, 6)] public float Empuje = 2.4f;

        [Header("Charco")]
        [Etiqueta("Radio (m)", .5f, 3)] public float RadioCharco = 1.5f;
        [Tooltip("Vida total del charco desde que cae. Congelarlo o descongelarlo no la alarga.")]
        [Etiqueta("Duración máxima (s)", 1, 30)] public float DuracionCharco = 9;
        [Etiqueta("Recarga (s)", .5f, 20)] public float RecargaCharco = 6;
        [Etiqueta("Alcance (m)", 1, 10)] public float AlcanceCharco = 6;

        [Header("Corriente de retorno")]
        [Etiqueta("Alcance del punto (m)", 1, 12)] public float AlcanceCorriente = 7;
        [Tooltip("Arrastra al rival más cercano que esté a esta distancia del punto marcado.")]
        [Etiqueta("Radio de captura (m)", .5f, 8)] public float RadioCorriente = 3.5f;
        [Tooltip("Metros máximos de arrastre hacia el punto (las paredes y coberturas lo detienen antes).")]
        [Etiqueta("Arrastre máximo (m)", .5f, 8)] public float ArrastreCorriente = 4;
        [Etiqueta("Recarga (s)", .5f, 20)] public float RecargaCorriente = 7;

        [Header("Suelo congelado")]
        [Tooltip("Agarre sobre el charco congelado: 1 = normal, 0,15 = acelera, frena y gira con el 15 % de la fuerza.")]
        [Etiqueta("Agarre sobre el hielo", .02f, 1)] public float AgarreHielo = .15f;
        [Tooltip("Cuánto frena el empuje sobre el hielo: 1 = igual que en suelo normal, 0,4 = desliza más del doble.")]
        [Etiqueta("Frenado del empuje sobre el hielo", .1f, 1)] public float FrenadoEmpujeHielo = .4f;
    }

    /// <summary>Valores del mago de viento.</summary>
    [Serializable]
    public sealed class WindValues
    {
        [Header("Cuchilla de aire (búmeran)")]
        [Tooltip("Daño por impacto. Cada rival puede recibir un impacto a la ida y otro a la vuelta.")]
        [Etiqueta("Daño", 1, 120)] public int DanoCuchilla = 16;
        [Etiqueta("Velocidad (m/s)", 4, 30)] public float VelocidadCuchilla = 14;
        [Etiqueta("Alcance de la ida (m)", 2, 14)] public float AlcanceCuchilla = 7;
        [Etiqueta("Recarga (s)", .2f, 6)] public float RecargaCuchilla = 1.4f;

        [Header("Paso de vendaval")]
        [Etiqueta("Distancia (m)", .5f, 8)] public float DistanciaPaso = 3.2f;
        [Etiqueta("Recarga (s)", .3f, 10)] public float RecargaPaso = 2.5f;

        [Header("Remolino")]
        [Etiqueta("Radio (m)", .5f, 4)] public float RadioRemolino = 1.8f;
        [Etiqueta("Duración (s)", .2f, 6)] public float DuracionRemolino = 1.6f;
        [Etiqueta("Alcance (m)", 1, 10)] public float AlcanceRemolino = 6;
        [Tooltip("Cuánto gira la trayectoria de un proyectil rival al entrar en el remolino.")]
        [Etiqueta("Desvío (°)", 20, 180)] public float DesvioRemolino = 100;
        [Etiqueta("Recarga (s)", .5f, 20)] public float RecargaRemolino = 7;
    }

    /// <summary>Valores del mago de rayo.</summary>
    [Serializable]
    public sealed class LightningValues
    {
        [Header("Chispa")]
        [Etiqueta("Daño", 1, 120)] public int DanoChispa = 14;
        [Etiqueta("Velocidad (m/s)", 4, 60)] public float VelocidadChispa = 32;
        [Etiqueta("Alcance (m)", 2, 20)] public float AlcanceChispa = 13;
        [Etiqueta("Recarga (s)", .1f, 3)] public float RecargaChispa = .42f;

        [Header("Descarga en cadena")]
        [Etiqueta("Daño al primero", 1, 120)] public int DanoDescarga = 24;
        [Etiqueta("Daño del salto", 0, 120)] public int DanoSalto = 16;
        [Etiqueta("Alcance (m)", 2, 16)] public float AlcanceDescarga = 8;
        [Tooltip("Distancia máxima del salto al segundo rival (necesita línea de visión entre los dos).")]
        [Etiqueta("Distancia del salto (m)", .5f, 10)] public float DistanciaSalto = 4.5f;
        [Etiqueta("Recarga (s)", .3f, 15)] public float RecargaDescarga = 3.5f;

        [Header("Baliza de tormenta")]
        [Etiqueta("Daño", 1, 200)] public int DanoBaliza = 50;
        [Etiqueta("Radio (m)", .5f, 4)] public float RadioBaliza = 1.7f;
        [Etiqueta("Aviso antes de descargar (s)", .3f, 3)] public float AvisoBaliza = 1.1f;
        [Etiqueta("Alcance (m)", 1, 12)] public float AlcanceBaliza = 7;
        [Etiqueta("Recarga (s)", .5f, 20)] public float RecargaBaliza = 6;
    }

    /// <summary>
    /// Habilidades de cada elemento, ajustables en el Inspector (incluso durante el juego).
    /// Archivo: <c>Assets/MagicWars/Resources/ElementSettings.asset</c> · menú <b>Magic Wars → Ajustes de los elementos</b>.
    /// Las reglas comunes (vida, velocidad, esquiva) están en <see cref="Wizard"/> y son iguales para todos.
    /// </summary>
    [CreateAssetMenu(menuName = "Magic Wars/Ajustes de los elementos", fileName = "ElementSettings")]
    public sealed class ElementSettings : ScriptableObject
    {
        public FireValues Fuego = new FireValues();
        public IceValues Hielo = new IceValues();
        public WaterValues Agua = new WaterValues();
        public WindValues Viento = new WindValues();
        public LightningValues Rayo = new LightningValues();

        static ElementSettings cached;

        public static ElementSettings Current
        {
            get
            {
                if (cached) return cached;
                cached = Resources.Load<ElementSettings>("ElementSettings");
                if (!cached) { cached = CreateInstance<ElementSettings>(); cached.name = "Ajustes de los elementos (por defecto)"; }
                return cached;
            }
        }

        public static FireValues Fire => Current.Fuego;
        public static IceValues Ice => Current.Hielo;
        public static WaterValues Water => Current.Agua ??= new WaterValues();
        public static WindValues Wind => Current.Viento ??= new WindValues();
        public static LightningValues Lightning => Current.Rayo ??= new LightningValues();

        public static string Name(Element element) =>
            element == Element.Ice ? "Hielo" : element == Element.Fire ? "Fuego" : element == Element.Water ? "Agua" :
            element == Element.Wind ? "Viento" : element == Element.Lightning ? "Rayo" : "Neutro";
    }
}
