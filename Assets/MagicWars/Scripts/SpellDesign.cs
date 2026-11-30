namespace MagicWars
{
    /// <summary>Tactical descriptions. The attack data and timings remain in ElementSettings.</summary>
    public static class SpellDesign
    {
        public static string Tip(SpellId id)
        {
            switch(id)
            {
                case SpellId.Fireball:return "PRESIÓN · Disparo directo para castigar al rival mientras se acerca.";
                case SpellId.EmberSeal:return "TRAMPA · Marca su salida; el aviso le obliga a elegir otra ruta.";
                case SpellId.EmberFan:return "ABANICO · Cubre varios ángulos cuando el rival está cerca.";
                case SpellId.EmberTrail:return "RUTA DE FUEGO · Corta un paso con una cadena de explosiones.";
                case SpellId.FlameNova:return "CERCO · Explota a tu alrededor cuando intenten rodearte.";
                case SpellId.IceShard:return "PRECISIÓN · Un disparo fino para frenar el avance enemigo.";
                case SpellId.GlacialRidge:return "CRESTA · Anticipa su recorrido y levanta hielo en su camino.";
                case SpellId.Fragmentation:return "BIFURCACIÓN · El cristal se abre; aprovecha sus dos diagonales.";
                case SpellId.IceDisc:return "REBOTE · Busca un ángulo de pared para alcanzar una esquina.";
                case SpellId.IceFangs:return "PINZA · Encierra al rival entre dos filas de colmillos.";
                case SpellId.WaterPulse:return "EMPUJE · Abre espacio y saca al rival de su posición.";
                case SpellId.Geyser:return "ERUPCIÓN · Apunta por delante de quien viene corriendo.";
                case SpellId.Undertow:return "ARRASTRE · Atrae al rival más cercano hacia el punto que elijas.";
                case SpellId.PressureBubble:return "PRESIÓN ACUMULADA · Una burbuja que estalla al llegar al punto.";
                case SpellId.BreakingWave:return "OLEADA · Barre un frente ancho para romper la formación rival.";
                case SpellId.AirBlade:return "IDA Y VUELTA · Colócate para aprovechar también el regreso.";
                case SpellId.GaleSlash:return "CORTE CERCANO · Una media luna para castigar una aproximación.";
                case SpellId.WanderingTornado:return "PERSECUCIÓN · Desplaza el combate con un peligro que avanza.";
                case SpellId.CrossCut:return "CRUCE · Dos trayectorias; alinea su intersección con el rival.";
                case SpellId.HurricaneEye:return "VÓRTICE · El borde golpea; mantén al rival sobre el anillo.";
                case SpellId.Spark:return "PUNTERÍA · Chispa rápida y estrecha: apunta al movimiento rival.";
                case SpellId.ChainLightning:return "CADENA · Castiga a los enemigos que se mantienen juntos.";
                case SpellId.StormBeacon:return "BALIZA · Disputa una zona y obliga al rival a moverse.";
                case SpellId.VoltLance:return "LANZA · Busca una línea limpia antes de soltar la descarga.";
                case SpellId.ConductorArc:return "BARRERA · Traza una línea eléctrica que castigue al cruzarla.";
                case SpellId.Pebble:return "PROYECTIL · Mantén presión mientras preparas un golpe pesado.";
                case SpellId.BasaltStake:return "ESTACA · Anticipa la posición del rival y rompe el suelo.";
                case SpellId.SeismicFault:return "FALLA · Corta una ruta con una fractura que recorre el terreno.";
                case SpellId.QuarryHammer:return "EXTREMO · El golpe más fuerte está en la cabeza del martillo.";
                case SpellId.Rockfall:return "DERRUMBE · Castiga una zona con una lluvia de roca.";
                case SpellId.Thorn:return "ESPINA · Un tiro estrecho para abrir el intercambio.";
                case SpellId.BriarLash:return "LÁTIGO · Mantén al rival al alcance del extremo de la zarza.";
                case SpellId.CarnivorousFlower:return "EMBOSCADA · Planta una amenaza donde el rival quiera pasar.";
                case SpellId.SeedPod:return "VAINA · Prepara la explosión en el recorrido enemigo.";
                case SpellId.Bramble:return "ZARZAL · Reduce sus rutas de escape con espinas.";
                case SpellId.ShadowDart:return "DARDO · Presión rápida para preparar un ataque desde otro ángulo.";
                case SpellId.SpectralExecutioner:return "VERDUGO · Anticipa su posición y sorpréndelo con el corte.";
                case SpellId.PenumbraMark:return "COMBINACIÓN · Marca al rival y conecta otro golpe de tu equipo.";
                case SpellId.DarkEcho:return "ECO · Aprovecha la repetición del ataque para cubrir su salida.";
                case SpellId.UmbralFissure:return "FISURA · Una grieta oscura que divide el espacio de combate.";
                default:return SpellBook.Get(id).Info();
            }
        }
    }
}
