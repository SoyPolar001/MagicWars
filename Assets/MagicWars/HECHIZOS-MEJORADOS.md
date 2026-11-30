# Hechizos: efectos, impactos y selección previa

Preparado sobre `bed5997` (`estilo-04`), el 11 de noviembre de 2026.

## Antes del combate

En «Elige tu guardián», selecciona uno de los tres huecos y después uno de los cinco hechizos de su clase. Esto funciona también en las columnas de varias personas, con el ratón o con el dispositivo de cada jugador.

- **Aleatorios:** botón, **R** en teclado o **X** en mando. Sortea tres hechizos distintos de la clase elegida. Puedes revisar el resultado y editarlo antes de confirmar.
- **Recomendados:** botón en la selección individual, **H** en teclado o **Y** en mando.
- **Listo:** botón, **Enter** o **A**. La partida espera a todas las personas. Cambiar hechizos o volver a sortear cancela la confirmación de ese jugador.
- El sorteo es individual: no cambia el guardián, los bots ni los hechizos de otro jugador. El trío mostrado se lleva al combate y se conserva en las revanchas y rondas de copa.

## Impactos

- Los proyectiles comunes tienen radio propio: fuego 0,20 m, agua 0,25 m, hielo 0,085 m, chispa 0,065 m, espina 0,06 m, dardo 0,085 m, guijarro 0,135 m y brasa 0,10 m. El radio se usa tanto para las paredes como para los personajes; el núcleo del efecto refleja esa anchura.
- Cristales, fragmentos, discos y burbujas comprueban las coberturas con su radio completo.
- Se calcula la primera entrada en cada cuerpo y se ordenan los contactos por distancia. Un proyectil que se detiene alcanza primero al rival más cercano, aunque aparezca después en la lista de personajes.
- Un disparo que empieza solapado con una cobertura se detiene. Los proyectiles comunes limitan su recorrido al tiempo de vida restante, incluso en un fotograma muy largo.
- Aliados, esquiva y protección tras un golpe siguen usando las reglas del juego. No se han ajustado daño ni recargas.

## Efectos

Lanzamientos e impactos tienen fragmentos facetados por elemento, con materiales compartidos y un máximo de 96 fragmentos decorativos simultáneos. No tienen colisión ni causan daño. Hay núcleos y estelas elementales para los proyectiles, conservando la forma del disco de hielo. El vendaval dibuja una media luna en su sector real; el tornado y el géiser tienen espirales volumétricas; los picos de hielo y basalto terminan en punta.

## Validación realizada

- Compilación C# contra las referencias instaladas de Unity 6000.6.8f1: juego en editor, código de editor y código de jugador, sin errores ni avisos.
- Prueba ejecutada fuera del editor con las funciones reales compiladas: 80 000 sorteos válidos (los 60 tríos ordenados por clase aparecen) y 20 000 casos de barrido comparados con una fórmula independiente. Resultado: PASS, 101 830 aserciones.
- El paquete conserva los GUID de todos los archivos existentes e incorpora GUID nuevos para los archivos añadidos.

## Pendiente de ejecutar dentro de Unity

Esta sesión no pudo iniciar el editor por un fallo de inicialización de licencia (acceso denegado a información del sistema). No se han verificado visualmente los efectos ni ejecutado las pruebas de física o de navegación dentro de Unity. No se ha generado un ejecutable actualizado.

Después de importar:

1. **Magic Wars → Validar impactos y hechizos aleatorios**: incluye proximidad de dos rivales, borde de una cobertura, origen dentro de una pared y roce de una chispa.
2. **Magic Wars → Prueba del rediseño (Torneo de magos) en Play**: ampliada para R, X, cancelación de «Listo», independencia entre jugadores y conservación del trío mostrado.
3. Probar el catálogo de ataques y revisar combate con seis participantes a 1280×720 y 800×600.
4. Exportar el ejecutable desde Unity una vez revisado.

## Instalación

Importa `MagicWars-Hechizos-Mejorados.unitypackage` en el proyecto `C:\Users\Manuel_Rosado\MagicWars` mediante **Assets → Import Package → Custom Package**. El paquete contiene solo el código modificado, sus archivos `.meta` y esta nota. No contiene escenas ni cambios de guardianes, `_Recovery`, `Builds` o ajustes del proyecto. El código de la copia de trabajo todavía no se ha aplicado a la carpeta original.
