using System;
using UnityEngine;

namespace MagicWars
{
    /// <summary>Elemento de un mago o de un hechizo. <c>Neutral</c> se usa para los centinelas y las pruebas.</summary>
    public enum Element { Fire, Ice, Neutral, Water }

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

        [Header("Suelo congelado")]
        [Tooltip("Agarre sobre el charco congelado: 1 = normal, 0,15 = acelera, frena y gira con el 15 % de la fuerza.")]
        [Etiqueta("Agarre sobre el hielo", .02f, 1)] public float AgarreHielo = .15f;
        [Tooltip("Cuánto frena el empuje sobre el hielo: 1 = igual que en suelo normal, 0,4 = desliza más del doble.")]
        [Etiqueta("Frenado del empuje sobre el hielo", .1f, 1)] public float FrenadoEmpujeHielo = .4f;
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

        public static string Name(Element element) =>
            element == Element.Ice ? "Hielo" : element == Element.Fire ? "Fuego" : element == Element.Water ? "Agua" : "Neutro";
    }
}
