using System;
using UnityEngine;

namespace MagicWars
{
    /// <summary>Elemento de un mago o de un hechizo. <c>Neutral</c> se usa para los centinelas y las pruebas.</summary>
    public enum Element { Fire, Ice, Neutral, Water, Wind, Lightning, Earth, Nature, Shadow }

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

        [Header("Rastro de ascuas")]
        [Etiqueta("Duración del rastro (s)", .5f, 8)] public float DuracionRastro = 3;
        [Etiqueta("Daño por contacto", 1, 60)] public int DanoAscua = 8;
        [Etiqueta("Radio de cada ascua (m)", .2f, 2)] public float RadioAscua = .6f;
        [Etiqueta("Vida de cada ascua (s)", .5f, 8)] public float VidaAscua = 2.5f;
        [Etiqueta("Separación entre ascuas (m)", .2f, 2)] public float SeparacionAscuas = .7f;
        [Etiqueta("Recarga (s)", .5f, 20)] public float RecargaRastro = 7;

        [Header("Nova ígnea")]
        [Etiqueta("Daño", 1, 120)] public int DanoNova = 30;
        [Etiqueta("Radio (m)", .5f, 5)] public float RadioNova = 2.4f;
        [Etiqueta("Aviso (s)", .1f, 2)] public float AvisoNova = .45f;
        [Etiqueta("Empuje (m)", 0, 5)] public float EmpujeNova = 1.6f;
        [Etiqueta("Recarga (s)", .5f, 20)] public float RecargaNova = 8;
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

        [Header("Espejo de escarcha")]
        [Etiqueta("Largo (m)", .6f, 4)] public float LargoEspejo = 1.8f;
        [Etiqueta("Alto (m)", 1.1f, 2.5f)] public float AltoEspejo = 1.5f;
        [Etiqueta("Vida", 10, 400)] public int VidaEspejo = 90;
        [Tooltip("Vida que pierde cada vez que devuelve un proyectil. El fuego no se refleja: lo derrite.")]
        [Etiqueta("Coste de cada reflejo", 1, 200)] public int CosteReflejo = 30;
        [Etiqueta("Duración (s)", .5f, 15)] public float DuracionEspejo = 4.5f;
        [Etiqueta("Alcance (m)", 2, 9)] public float AlcanceEspejo = 5;
        [Etiqueta("Distancia mínima (m)", .5f, 3)] public float DistanciaMinimaEspejo = 1.4f;
        [Etiqueta("Recarga (s)", .5f, 20)] public float RecargaEspejo = 8;

        [Header("Prisión de escarcha")]
        [Etiqueta("Radio del anillo (m)", 1, 3.5f)] public float RadioPrision = 1.9f;
        [Etiqueta("Aviso (s)", .1f, 2)] public float AvisoPrision = .6f;
        [Etiqueta("Duración de los bloques (s)", .5f, 8)] public float DuracionPrision = 3;
        [Etiqueta("Vida de cada bloque", 5, 200)] public int VidaSegmento = 45;
        [Etiqueta("Alcance (m)", 2, 10)] public float AlcancePrision = 7;
        [Etiqueta("Recarga (s)", .5f, 25)] public float RecargaPrision = 10;

        [Header("Interacción elemental con el muro")]
        [Tooltip("El fuego derrite el muro: su daño contra el muro se multiplica por este valor.")]
        [Etiqueta("Multiplicador del fuego", .1f, 5)] public float MultiplicadorFuego = 2;
        [Tooltip("El hielo apenas lo daña: su daño contra el muro se multiplica por este valor.")]
        [Etiqueta("Multiplicador del hielo", 0, 2)] public float MultiplicadorHielo = .5f;

        [Header("Cresta glacial (sustituye al muro de hielo)")]
        [Etiqueta("Daño", 1, 120)] public int DanoCresta = 26;
        [Etiqueta("Picos", 2, 14)] public int PicosCresta = 8;
        [Etiqueta("Separación entre picos (m)", .4f, 2)] public float LargoPico = 1;
        [Etiqueta("Tiempo entre picos (s)", .01f, .3f)] public float IntervaloPico = .045f;
        [Etiqueta("Ancho de la hilera (m)", .2f, 1.5f)] public float AnchoCresta = .55f;
        [Etiqueta("Recarga (s)", .5f, 20)] public float RecargaCresta = 4;

        [Header("Fragmentación (sustituye a la armadura)")]
        [Etiqueta("Daño del cristal", 1, 120)] public int DanoCristal = 22;
        [Etiqueta("Daño de cada fragmento", 1, 120)] public int DanoFragmento = 18;
        [Etiqueta("Velocidad (m/s)", 4, 30)] public float VelocidadCristal = 15;
        [Etiqueta("Alcance hasta el punto (m)", 2, 14)] public float AlcanceFragmentacion = 8;
        [Etiqueta("Distancia mínima (m)", .5f, 6)] public float MinimoFragmentacion = 2;
        [Etiqueta("Ángulo de cada fragmento (°)", 5, 80)] public float AnguloFragmentos = 38;
        [Etiqueta("Recorrido de los fragmentos (m)", 1, 10)] public float LargoFragmentos = 4.5f;
        [Etiqueta("Recarga (s)", .3f, 15)] public float RecargaFragmentacion = 3;

        [Header("Disco de hielo (sustituye al espejo)")]
        [Etiqueta("Daño", 1, 120)] public int DanoDisco = 20;
        [Etiqueta("Velocidad (m/s)", 4, 30)] public float VelocidadDisco = 11;
        [Etiqueta("Recorrido total (m)", 4, 30)] public float AlcanceDisco = 16;
        [Etiqueta("Rebotes", 0, 4)] public int RebotesDisco = 2;
        [Etiqueta("Recarga (s)", .3f, 15)] public float RecargaDisco = 3.5f;

        [Header("Colmillos de hielo (sustituye a la prisión)")]
        [Etiqueta("Daño", 1, 150)] public int DanoColmillos = 32;
        [Etiqueta("Largo de la franja (m)", 1, 8)] public float LargoColmillos = 4;
        [Etiqueta("Ancho de la franja (m)", .6f, 4)] public float AnchoColmillos = 1.6f;
        [Etiqueta("Aviso (s)", .2f, 2)] public float AvisoColmillos = .7f;
        [Etiqueta("Alcance (m)", 1, 12)] public float AlcanceColmillos = 7;
        [Etiqueta("Recarga (s)", .5f, 20)] public float RecargaColmillos = 6;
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

        [Header("Burbuja guardiana")]
        [Etiqueta("Duración (s)", .5f, 8)] public float DuracionBurbuja = 3;
        [Etiqueta("Radio del estallido (m)", .5f, 4)] public float RadioEstallidoBurbuja = 1.8f;
        [Etiqueta("Empuje del estallido (m)", 0, 5)] public float EmpujeBurbuja = 1.6f;
        [Tooltip("La burbuja va al aliado más cercano al punto (a 2,5 m como mucho); si no hay ninguno, a quien la lanza.")]
        [Etiqueta("Alcance para un aliado (m)", 1, 10)] public float AlcanceBurbuja = 7;
        [Etiqueta("Recarga (s)", .5f, 20)] public float RecargaBurbuja = 8;

        [Header("Ola rompiente")]
        [Etiqueta("Daño", 0, 80)] public int DanoOla = 10;
        [Etiqueta("Empuje (m)", 0, 6)] public float EmpujeOla = 2.6f;
        [Etiqueta("Ancho del frente (m)", 1, 6)] public float AnchoOla = 3;
        [Etiqueta("Alcance (m)", 2, 14)] public float AlcanceOla = 7;
        [Etiqueta("Velocidad (m/s)", 2, 20)] public float VelocidadOla = 9;
        [Etiqueta("Recarga (s)", .5f, 20)] public float RecargaOla = 6;

        [Header("Géiser (sustituye al charco)")]
        [Etiqueta("Daño", 1, 120)] public int DanoGeiser = 24;
        [Etiqueta("Radio (m)", .5f, 3)] public float RadioGeiser = 1.5f;
        [Etiqueta("Aviso (s)", .2f, 2)] public float AvisoGeiser = .6f;
        [Etiqueta("Empuje (m)", 0, 5)] public float EmpujeGeiser = 1.6f;
        [Etiqueta("Alcance (m)", 1, 14)] public float AlcanceGeiser = 8;
        [Etiqueta("Recarga (s)", .5f, 20)] public float RecargaGeiser = 5;

        [Header("Corriente de retorno: daño del tirón")]
        [Etiqueta("Daño al atrapar", 0, 80)] public int DanoCorriente = 12;

        [Header("Burbuja de presión (sustituye a la burbuja guardiana)")]
        [Etiqueta("Daño", 1, 120)] public int DanoBurbujaPresion = 28;
        [Etiqueta("Radio del estallido (m)", .5f, 4)] public float RadioBurbujaPresion = 1.7f;
        [Etiqueta("Velocidad (m/s)", 1, 15)] public float VelocidadBurbujaPresion = 5.5f;
        [Etiqueta("Alcance (m)", 2, 14)] public float AlcanceBurbujaPresion = 8;
        [Etiqueta("Empuje (m)", 0, 5)] public float EmpujeBurbujaPresion = 1.4f;
        [Etiqueta("Recarga (s)", .5f, 20)] public float RecargaBurbujaPresion = 5;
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

        [Header("Tajo cruzado")]
        [Etiqueta("Daño de cada ráfaga", 1, 80)] public int DanoTajo = 16;
        [Etiqueta("Distancia de salida a cada lado (m)", .5f, 5)] public float DistanciaTajo = 2.6f;
        [Etiqueta("Aviso (s)", .05f, 1.5f)] public float AvisoTajo = .3f;
        [Etiqueta("Alcance (m)", 2, 12)] public float AlcanceTajo = 7;
        [Etiqueta("Recarga (s)", .5f, 20)] public float RecargaTajo = 5;

        [Header("Ojo del huracán")]
        [Etiqueta("Duración (s)", .5f, 8)] public float DuracionHuracan = 3;
        [Etiqueta("Radio del ojo seguro (m)", .3f, 3)] public float RadioOjo = 1.4f;
        [Etiqueta("Radio exterior (m)", 1, 5)] public float RadioHuracan = 2.4f;
        [Etiqueta("Daño por roce", 0, 40)] public int DanoHuracan = 6;
        [Etiqueta("Empuje hacia fuera (m)", 0, 4)] public float EmpujeHuracan = 1.2f;
        [Etiqueta("Recarga (s)", .5f, 25)] public float RecargaHuracan = 9;

        [Header("Tajo de vendaval (sustituye al paso)")]
        [Etiqueta("Daño", 1, 120)] public int DanoVendaval = 26;
        [Etiqueta("Radio (m)", 1, 5)] public float RadioVendaval = 2.4f;
        [Etiqueta("Abertura (°)", 30, 360)] public float AnguloVendaval = 180;
        [Etiqueta("Empuje (m)", 0, 5)] public float EmpujeVendaval = 1.2f;
        [Etiqueta("Recarga (s)", .3f, 15)] public float RecargaVendaval = 2.5f;

        [Header("Tornado errante (sustituye al remolino)")]
        [Etiqueta("Daño por roce", 1, 60)] public int DanoTornado = 9;
        [Tooltip("Mínimo 0,55 s: un mago no recibe daño durante 0,5 s después de un golpe.")]
        [Etiqueta("Intervalo por rival (s)", .55f, 3)] public float IntervaloTornado = .6f;
        [Etiqueta("Radio (m)", .4f, 3)] public float RadioTornado = 1;
        [Etiqueta("Velocidad (m/s)", .5f, 8)] public float VelocidadTornado = 2.8f;
        [Etiqueta("Duración (s)", .5f, 8)] public float DuracionTornado = 3.6f;
        [Etiqueta("Recarga (s)", .5f, 20)] public float RecargaTornado = 7;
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

        [Header("Lanza voltaica")]
        [Etiqueta("Daño", 1, 120)] public int DanoLanza = 28;
        [Etiqueta("Carga antes del disparo (s)", .1f, 2)] public float CargaLanza = .55f;
        [Etiqueta("Alcance (m)", 2, 20)] public float AlcanceLanza = 12;
        [Etiqueta("Recarga (s)", .5f, 20)] public float RecargaLanza = 5;

        [Header("Arco conductor")]
        [Etiqueta("Daño por cruce", 1, 60)] public int DanoArco = 12;
        [Etiqueta("Largo máximo (m)", 1, 12)] public float AlcanceArco = 7;
        [Etiqueta("Duración (s)", .5f, 10)] public float DuracionArco = 4;
        [Tooltip("Tiempo mínimo entre dos daños del arco al mismo rival.")]
        [Etiqueta("Intervalo por rival (s)", .1f, 3)] public float IntervaloArco = .7f;
        [Etiqueta("Recarga (s)", .5f, 20)] public float RecargaArco = 8;
    }

    /// <summary>Valores del mago de tierra.</summary>
    [Serializable]
    public sealed class EarthValues
    {
        [Header("Guijarro")]
        [Etiqueta("Daño", 1, 120)] public int DanoGuijarro = 20;
        [Etiqueta("Velocidad (m/s)", 4, 30)] public float VelocidadGuijarro = 17;
        [Etiqueta("Alcance total (m)", 2, 20)] public float AlcanceGuijarro = 12;
        [Etiqueta("Recarga (s)", .1f, 3)] public float RecargaGuijarro = .55f;

        [Header("Pilar de roca")]
        [Etiqueta("Lado (m)", .5f, 2)] public float LadoPilar = .95f;
        [Etiqueta("Vida", 10, 400)] public int VidaPilar = 120;
        [Etiqueta("Duración (s)", 1, 15)] public float DuracionPilar = 5;
        [Etiqueta("Aviso (s)", .1f, 2)] public float AvisoPilar = .5f;
        [Etiqueta("Alcance (m)", 1, 10)] public float AlcancePilar = 6;
        [Etiqueta("Recarga (s)", .5f, 20)] public float RecargaPilar = 7;

        [Header("Falla sísmica")]
        [Etiqueta("Daño", 1, 120)] public int DanoFalla = 22;
        [Etiqueta("Tramos", 1, 10)] public int Tramos = 5;
        [Etiqueta("Largo de cada tramo (m)", .5f, 3)] public float LargoTramo = 1.4f;
        [Etiqueta("Tiempo entre tramos (s)", .05f, 1)] public float IntervaloTramo = .2f;
        [Etiqueta("Ralentización", 0, .9f)] public float RalentizacionFalla = .3f;
        [Etiqueta("Recarga (s)", .5f, 20)] public float RecargaFalla = 5;

        [Header("Coraza pétrea")]
        [Etiqueta("Duración (s)", .5f, 10)] public float DuracionCoraza = 4;
        [Tooltip("Parte de cada golpe que no se recibe mientras dura (0,5 = la mitad).")]
        [Etiqueta("Reducción del daño", 0, .9f)] public float ReduccionCoraza = .5f;
        [Etiqueta("Ralentización propia", 0, .9f)] public float RalentizacionCoraza = .4f;
        [Etiqueta("Recarga (s)", .5f, 25)] public float RecargaCoraza = 9;

        [Header("Derrumbe")]
        [Etiqueta("Daño", 1, 120)] public int DanoDerrumbe = 30;
        [Etiqueta("Lado de cada casilla (m)", .5f, 2)] public float LadoDerrumbe = 1.15f;
        [Etiqueta("Aviso (s)", .2f, 3)] public float AvisoDerrumbe = .9f;
        [Etiqueta("Alcance (m)", 1, 12)] public float AlcanceDerrumbe = 7;
        [Etiqueta("Recarga (s)", .5f, 20)] public float RecargaDerrumbe = 8;

        [Header("Estaca de basalto (sustituye al pilar)")]
        [Etiqueta("Daño", 1, 150)] public int DanoEstaca = 34;
        [Etiqueta("Radio de la punta (m)", .3f, 2)] public float RadioEstaca = .75f;
        [Etiqueta("Aviso (s)", .1f, 2)] public float AvisoEstaca = .45f;
        [Etiqueta("Alcance (m)", 1, 10)] public float AlcanceEstaca = 6;
        [Etiqueta("Recarga (s)", .5f, 20)] public float RecargaEstaca = 3.5f;

        [Header("Martillo de cantera (sustituye a la coraza)")]
        [Etiqueta("Daño del mango", 1, 120)] public int DanoMartillo = 20;
        [Etiqueta("Daño del extremo", 1, 150)] public int DanoMartilloPunta = 40;
        [Etiqueta("Alcance (m)", 1, 6)] public float AlcanceMartillo = 3;
        [Tooltip("Desde esta distancia hasta el alcance, el golpe es del extremo (el más fuerte).")]
        [Etiqueta("Inicio del extremo (m)", .5f, 5)] public float InicioPunta = 2.1f;
        [Etiqueta("Ancho (m)", .4f, 3)] public float AnchoMartillo = 1.2f;
        [Etiqueta("Preparación (s)", 0, 1)] public float PreparacionMartillo = .3f;
        [Etiqueta("Empuje del extremo (m)", 0, 4)] public float EmpujeMartillo = 1;
        [Etiqueta("Recarga (s)", .3f, 15)] public float RecargaMartillo = 4;
    }

    /// <summary>Valores del mago de naturaleza.</summary>
    [Serializable]
    public sealed class NatureValues
    {
        [Header("Espina")]
        [Etiqueta("Daño", 1, 120)] public int DanoEspina = 16;
        [Etiqueta("Segundo daño (leve)", 0, 60)] public int DanoEspinaRetardada = 9;
        [Tooltip("Segundos hasta el segundo daño. Esquivar antes arranca la espina.")]
        [Etiqueta("Retardo del segundo daño (s)", .3f, 4)] public float RetardoEspina = 1.3f;
        [Etiqueta("Velocidad (m/s)", 4, 30)] public float VelocidadEspina = 19;
        [Etiqueta("Alcance (m)", 2, 20)] public float AlcanceEspina = 12;
        [Etiqueta("Recarga (s)", .1f, 3)] public float RecargaEspina = .5f;

        [Header("Raíces")]
        [Etiqueta("Radio (m)", .5f, 3)] public float RadioRaices = 1.4f;
        [Etiqueta("Aviso (s)", .2f, 2)] public float AvisoRaices = .75f;
        [Etiqueta("Duración del agarre (s)", .2f, 3)] public float DuracionRaices = 1;
        [Tooltip("Tras soltarse, el mago no puede volver a quedar atrapado durante este tiempo (evita cadenas con seis jugadores).")]
        [Etiqueta("Inmunidad después (s)", 0, 6)] public float InmunidadRaices = 2;
        [Etiqueta("Alcance (m)", 1, 12)] public float AlcanceRaices = 7;
        [Etiqueta("Recarga (s)", .5f, 20)] public float RecargaRaices = 8;

        [Header("Flor vital")]
        [Etiqueta("Vida de la flor", 1, 300)] public int VidaFlor = 45;
        [Etiqueta("Curación por pulso", 1, 60)] public int CuraFlor = 8;
        [Etiqueta("Pulsos", 1, 12)] public int PulsosFlor = 5;
        [Etiqueta("Tiempo entre pulsos (s)", .2f, 3)] public float IntervaloFlor = 1;
        [Etiqueta("Radio de curación (m)", .5f, 5)] public float RadioFlor = 2.6f;
        [Etiqueta("Alcance (m)", 1, 10)] public float AlcanceFlor = 5;
        [Etiqueta("Recarga (s)", .5f, 25)] public float RecargaFlor = 11;

        [Header("Vaina explosiva")]
        [Etiqueta("Daño", 1, 150)] public int DanoVaina = 35;
        [Etiqueta("Radio (m)", .5f, 4)] public float RadioVaina = 1.8f;
        [Etiqueta("Empuje (m)", 0, 4)] public float EmpujeVaina = 1.2f;
        [Etiqueta("Vida (s)", 1, 20)] public float VidaVaina = 8;
        [Etiqueta("Vainas a la vez por mago", 1, 4)] public int MaxVainas = 2;
        [Etiqueta("Alcance (m)", 1, 10)] public float AlcanceVaina = 6;
        [Etiqueta("Recarga (s)", .3f, 15)] public float RecargaVaina = 4;

        [Header("Zarzal")]
        [Etiqueta("Radio (m)", .5f, 3)] public float RadioZarzal = 1.6f;
        [Etiqueta("Duración (s)", .5f, 12)] public float DuracionZarzal = 5;
        [Etiqueta("Daño cada 0,6 s", 0, 30)] public int DanoZarzal = 5;
        [Etiqueta("Ralentización", 0, .9f)] public float RalentizacionZarzal = .45f;
        [Etiqueta("Alcance (m)", 1, 12)] public float AlcanceZarzal = 7;
        [Etiqueta("Recarga (s)", .5f, 20)] public float RecargaZarzal = 8;

        [Header("Latigazo de zarza (sustituye a las raíces)")]
        [Etiqueta("Daño", 1, 120)] public int DanoLatigo = 18;
        [Etiqueta("Largo (m)", 1, 12)] public float LargoLatigo = 6;
        [Etiqueta("Tiempo en extenderse (s)", .05f, 1)] public float TiempoLatigo = .25f;
        [Tooltip("Si la punta (el último metro) alcanza al rival, lo sujeta este tiempo (con la misma inmunidad que las raíces).")]
        [Etiqueta("Sujeción con la punta (s)", 0, 2)] public float DuracionSujecion = .6f;
        [Etiqueta("Recarga (s)", .3f, 15)] public float RecargaLatigo = 3.5f;

        [Header("Flor carnívora (sustituye a la flor vital)")]
        [Etiqueta("Daño del mordisco", 1, 120)] public int DanoMordisco = 30;
        [Etiqueta("Vida de la flor", 1, 300)] public int VidaCarnivora = 40;
        [Etiqueta("Tiempo en abrirse (s)", .1f, 3)] public float AperturaCarnivora = .8f;
        [Etiqueta("Alcance del mordisco (m)", .5f, 5)] public float AlcanceMordisco = 2.2f;
        [Etiqueta("Tiempo entre mordiscos (s)", .55f, 5)] public float IntervaloMordisco = 1.4f;
        [Etiqueta("Duración (s)", 1, 15)] public float DuracionCarnivora = 5;
        [Etiqueta("Alcance (m)", 1, 10)] public float AlcanceCarnivora = 6;
        [Etiqueta("Recarga (s)", .5f, 25)] public float RecargaCarnivora = 8;

        [Header("Vaina explosiva: mecha")]
        [Tooltip("Estalla sola al acabar la mecha; un golpe la adelanta.")]
        [Etiqueta("Mecha (s)", .3f, 8)] public float MechaVaina = 2.4f;
    }

    /// <summary>Valores del mago de sombra.</summary>
    [Serializable]
    public sealed class ShadowValues
    {
        [Header("Dardo umbrío")]
        [Etiqueta("Daño a quemarropa", 1, 120)] public int DanoDardoBase = 10;
        [Etiqueta("Daño extra por metro recorrido", 0, 10)] public float DanoDardoPorMetro = 2.5f;
        [Etiqueta("Daño máximo", 1, 150)] public int DanoDardoMax = 34;
        [Etiqueta("Velocidad (m/s)", 4, 30)] public float VelocidadDardo = 15;
        [Etiqueta("Alcance (m)", 2, 20)] public float AlcanceDardo = 13;
        [Etiqueta("Recarga (s)", .1f, 3)] public float RecargaDardo = .6f;

        [Header("Señuelo")]
        [Etiqueta("Duración (s)", .5f, 10)] public float DuracionSenuelo = 4;
        [Etiqueta("Alcance (m)", 1, 10)] public float AlcanceSenuelo = 5;
        [Etiqueta("Recarga (s)", .5f, 20)] public float RecargaSenuelo = 8;

        [Header("Marca de penumbra")]
        [Etiqueta("Daño de la marca", 0, 60)] public int DanoMarca = 6;
        [Etiqueta("Daño extra del siguiente acierto", 1, 80)] public int BonusMarca = 20;
        [Etiqueta("Duración de la marca (s)", .5f, 10)] public float DuracionMarca = 4;
        [Etiqueta("Velocidad (m/s)", 4, 30)] public float VelocidadMarca = 20;
        [Etiqueta("Alcance (m)", 2, 20)] public float AlcanceMarca = 11;
        [Etiqueta("Recarga (s)", .3f, 15)] public float RecargaMarca = 5;

        [Header("Eco oscuro")]
        [Etiqueta("Daño de cada golpe", 1, 100)] public int DanoEco = 20;
        [Etiqueta("Radio (m)", .5f, 3)] public float RadioEco = 1.5f;
        [Etiqueta("Tiempo hasta el eco (s)", .3f, 3)] public float RetardoEco = 1.2f;
        [Etiqueta("Alcance (m)", 1, 12)] public float AlcanceEco = 7;
        [Etiqueta("Recarga (s)", .5f, 20)] public float RecargaEco = 6;

        [Header("Velo de sombras")]
        [Etiqueta("Radio (m)", .5f, 4)] public float RadioVelo = 2.2f;
        [Etiqueta("Duración (s)", .5f, 12)] public float DuracionVelo = 5;
        [Etiqueta("Alcance (m)", 1, 10)] public float AlcanceVelo = 6;
        [Etiqueta("Recarga (s)", .5f, 25)] public float RecargaVelo = 10;

        [Header("Verdugo espectral (sustituye al señuelo)")]
        [Etiqueta("Daño", 1, 150)] public int DanoVerdugo = 34;
        [Etiqueta("Aviso del corte (s)", .1f, 2)] public float AvisoVerdugo = .55f;
        [Etiqueta("Largo del corte (m)", 1, 6)] public float LargoCorte = 3;
        [Etiqueta("Ancho del corte (m)", .3f, 2)] public float AnchoCorte = .9f;
        [Etiqueta("Alcance (m)", 1, 12)] public float AlcanceVerdugo = 7;
        [Etiqueta("Recarga (s)", .5f, 20)] public float RecargaVerdugo = 6;

        [Header("Fisura umbría (sustituye al velo)")]
        [Etiqueta("Daño de cada rama", 1, 120)] public int DanoFisura = 24;
        [Etiqueta("Largo de cada rama (m)", 1, 12)] public float LargoFisura = 6.5f;
        [Etiqueta("Abertura de cada rama (°)", 5, 60)] public float AnguloFisura = 22;
        [Etiqueta("Ancho de cada rama (m)", .2f, 1.5f)] public float AnchoFisura = .5f;
        [Etiqueta("Tiempo en abrirse (s)", .05f, 1.5f)] public float TiempoFisura = .35f;
        [Etiqueta("Recarga (s)", .5f, 20)] public float RecargaFisura = 5;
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
        public EarthValues Tierra = new EarthValues();
        public NatureValues Naturaleza = new NatureValues();
        public ShadowValues Sombra = new ShadowValues();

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
        public static EarthValues Earth => Current.Tierra ??= new EarthValues();
        public static NatureValues Nature => Current.Naturaleza ??= new NatureValues();
        public static ShadowValues Shadow => Current.Sombra ??= new ShadowValues();

        public static string Name(Element element) =>
            element == Element.Ice ? "Hielo" : element == Element.Fire ? "Fuego" : element == Element.Water ? "Agua" :
            element == Element.Wind ? "Viento" : element == Element.Lightning ? "Rayo" : element == Element.Earth ? "Tierra" :
            element == Element.Nature ? "Naturaleza" : element == Element.Shadow ? "Sombra" : "Neutro";
    }
}
