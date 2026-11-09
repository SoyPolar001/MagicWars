# Informe de la etapa 6 · Copa de la Academia

## Resultado

**La Copa de la Academia está terminada y se puede jugar de principio a fin**, en individual o por equipos, con personas y bots en cualquier combinación. Pasan todas las pruebas automáticas en el editor y en el ejecutable final de Windows, a 1280×720 y a 800×600. Todas se hicieron con dispositivos virtuales; lo que necesita tus manos y tus oídos sigue pendiente (ver más abajo).

- Juego: `C:\Users\Manuel_Rosado\MagicWars\Builds\Windows\MagicWars.exe`
- Revisión en Git: etiqueta **`etapa6-copa`**. El código está en el commit `122bc19` y este informe en el commit siguiente. El punto de recuperación anterior es **`antes-etapa6-copa`**.

### Tu primera copa 3 contra 3 en menos de dos minutos

Tú con teclado y ratón, como mago de agua, con dos bots aliados contra tres bots, a dos victorias:

1. Abre `C:\Users\Manuel_Rosado\MagicWars\Builds\Windows\MagicWars.exe`.
2. Pulsa **4** (Batalla de magos).
3. Pulsa **Espacio**: entras como **J1** con teclado y ratón.
4. Pulsa **D D**: tu elemento pasa a **agua**.
5. Pulsa **B** cinco veces: entran cinco bots (J2 fuego, J3 hielo, J4 agua, J5 fuego y J6 hielo).
6. Pulsa **F**: **Copa de la Academia**, con meta 3. Después pulsa **V V** (meta 5 y luego meta 2), o haz clic en el botón **2**.
7. Pulsa **T**: **equipos**. El reparto equilibrado te pone en **▲ TRIÁNGULO** con J3 y J5 (bots) contra **■ CUADRADO** (J2, J4 y J6, bots). Debajo de los lugares aparece la línea de aliados de cada equipo.
8. Pulsa **Enter**. Juega: WASD para moverte, ratón para apuntar, clic izquierdo para el pulso, Q o clic derecho para el charco y Espacio para esquivar.
9. Al acabar cada ronda, **Enter** pasa a la siguiente. Cuando un equipo llega a 2 victorias aparece el campeón: **Enter** juega **otra copa** con el mismo grupo y **Retroceso** vuelve a la sala.

Para cambiar a alguien de equipo, elígelo con **↑ / ↓** (o con un clic en su lugar) y pulsa **G**, o haz clic en su emblema ▲ / ■. **R** vuelve a repartir de forma equilibrada.

## Qué implementé

### 1. Copa completa

- **Formato en la sala**: «PARTIDA RÁPIDA» o «COPA». Se cambia con F, con los botones o con Select en un mando.
- **Meta de victorias**: 2, 3 o 5, con **3 como valor inicial**. Se cambia con V, con los botones o con L3 (pulsar el stick izquierdo).
- **Cada ronda ganada** suma un punto: al mago en individual o a su equipo.
- **Al terminar cada ronda** se muestra quién ganó, el marcador y cuántas victorias le faltan a cada uno («1 / 3 · faltan 2»).
- **Empate**: la ronda se repite con el mismo número, marcada «(REPETICIÓN)», y nadie suma punto.
- **Campeón**: «¡CAMPEÓN: …!» con el marcador final y dos opciones:
  - **Otra copa** (Enter o A): mismo grupo, marcador a cero, ronda 1.
  - **Volver a la sala** (Retroceso o B en un mando).
- **Partida rápida**: funciona como en la etapa 5. Además, al terminar una ronda también se puede volver a la sala.

### 2. Individual o por equipos

- **Equipos**: **▲ TRIÁNGULO** y **■ CUADRADO**, de 2 a 6 participantes, personas y bots en cualquier combinación.
- **Para empezar**: al menos una persona, y ningún equipo puede quedar vacío; la sala dice qué falta.
- **Dispositivos**: se mantiene el límite de una persona con teclado y ratón y un mando distinto por cada persona más.
- **Reparto equilibrado** (al activar los equipos, con R o con R3): las personas se alternan entre los dos equipos y los bots completan el más pequeño. Con seis participantes queda un 3 contra 3; tú con dos bots contra tres bots, como en tu primera copa.
- **Cambiar de equipo**: con G o LT al participante elegido (o a ti mismo si no hay nadie elegido), o con un clic en su emblema.
- **Antes de empezar**: cada lugar muestra su emblema de equipo, y debajo aparece la lista de aliados de cada equipo.
- **Combate**: los aliados comparten bando, así que los hechizos directos los respetan.
  - Los disparos de bola de fuego, esquirla y pulso de agua atraviesan a los aliados: no dañan, no ralentizan y **no empujan**.
  - El sello no daña a los aliados.
- **Terreno compartido**:
  - Cualquiera resbala en el hielo.
  - El muro frena los disparos de todos, también los de su equipo.
  - El charco lo aprovecha cualquiera.
- **Bots**: solo eligen enemigos vivos.
- **Si caes**, la ronda sigue mientras tu equipo tenga a alguien en pie, y un aviso te dice cuántos aliados quedan. Si los dos últimos equipos caen con menos de 0,15 s de diferencia, es empate; es la misma regla de la etapa 5.
- **Puntos de inicio**: ▲ al sur y ■ al norte, con sitio para hasta cinco por lado.

### 3. Leer una pelea de seis de un vistazo

- Se conservan las etiquetas J1–J6 y los colores personales.
- **Emblema de equipo que no depende del color**:
  - bajo los pies de cada mago, un **contorno de triángulo o de cuadrado** fijo, que no gira con el mago;
  - «▲ J3» o «■ J3» en la etiqueta sobre la cabeza y en su panel.
- **Paneles agrupados por equipo** (▲ a la izquierda, ■ a la derecha) y tu panel dice «TÚ».
- **Marcador de la copa durante la ronda** (meta, ronda y puntos):
  - en pantallas anchas, al lado de la arena;
  - en pantallas más cuadradas, como 800×600, en la franja de abajo.

  En ningún caso tapa la zona de juego ni las guías de los hechizos.

## Decisiones que tomé (todas reversibles)

| Decisión | Motivo |
|---|---|
| Nombres y emblemas **▲ TRIÁNGULO** y **■ CUADRADO**, con colores dorado y azul plata | El nombre describe la forma, y la forma se distingue sin color |
| Teclas de la sala: **F** copa, **V** meta, **T** equipos, **R** repartir, **G** cambiar de equipo. Mando: **Select**, **L3**, **RT**, **R3**, **LT** | No chocan con los controles que ya existían en la sala |
| Al activar los equipos se reparte de forma equilibrada | Así el 3 contra 3 queda en una sola pulsación |
| El cursor de la sala (↑ / ↓) recorre ahora personas y bots; Q / E y Supr solo actúan sobre bots | Para poder cambiar de equipo a cualquiera |
| El empate en la copa conserva el número de ronda y la marca «(REPETICIÓN)» | Es lo que pediste: «repite la ronda» |
| **R** durante una ronda de copa la reinicia sin dar puntos, igual que antes | Coherente con el resto de modos. Podría usarse para «salvar» una ronda; si te molesta, se puede desactivar en la copa |
| Empezar una copa desde la sala siempre empieza con el marcador a cero; «Otra copa» también | Una copa nueva no hereda puntos |
| Los bots usan la dificultad de Ajustes y la misma IA de la etapa 5, que ya excluía a su propio bando | No hacía falta otra IA para los equipos |
| El muro de hielo frena también los disparos del equipo de quien lo levanta | Es terreno compartido, y así ya funcionaba |

**No había mejoras posteriores que conservar.** La revisión más reciente era exactamente `etapa5-batalla`: el árbol estaba limpio y no había otras ramas, cambios guardados aparte (stash) ni commits nuevos. Partí de ahí.

## Fallos que descubrí y cómo los corregí

1. **En los paneles, el nombre del equipo se montaba sobre el estado** («ELIMINADO», «LENTO · RESBALA»). Lo vi en una captura del ejecutable a 1280×720. Cuando hay estado, el equipo se abrevia a su emblema.
2. **El menú seguía describiendo la batalla como «todos contra todos»**. Ahora menciona la copa y los equipos.
3. **Las capturas de las pruebas salían un fotograma tarde**. Mostraban lo que ocurría justo después; por ejemplo, el menú en lugar del fin de ronda, o un mago eliminado por la propia prueba. Ahora cada captura espera al final del fotograma. Esto también afectaba a algunas capturas de la etapa 5.
4. **Esa espera colgaba el editor en modo por lotes**, porque allí nunca llega el final del fotograma. El límite de 10 minutos mataba Unity, y en el registro parecía un cierre inesperado mezclado con avisos de licencia. Ahora solo se espera fuera del modo por lotes.
5. **En la prueba, los gatillos del mando virtual no se pulsaban**, porque son ejes y no botones. Lo corregí con una pulsación propia de gatillo.
6. **La comprobación de «los aliados no se dañan» no probaba nada al principio**: los disparos nacían dentro del muro oeste. Ahora salen desde dentro de la arena hacia el mago. También comprueba que el rival sí daña, empuja y ralentiza.
7. **El muro de prueba se montaba sobre la base de una columna** y el juego lo rechazaba, que es lo correcto. Lo moví a un sitio libre.
8. **La prueba completa del ejecutable falló una vez**, en la medición del temblor de cámara al 50 % (0,179 m frente a 0,234 m). Ocurrió mientras el editor trabajaba a la vez y cargaba la CPU, y esa medición es aleatoria. Repetida sin otra carga, pasa. No cambia nada del código, pero es una medición sensible a la carga.
9. **Error mío de procedimiento**: lancé las pruebas del ejecutable antes de que terminara de copiarse. Las repetí en orden; todos los resultados de abajo son de la última vuelta.

## Resultados de las pruebas (última vuelta)

Todas con dispositivos virtuales. **Unity no detectó ningún mando físico** (en los informes: «Mandos físicos detectados al empezar: ninguno»).

| Prueba | Dónde | Resultado |
|---|---|---|
| Validación del prototipo | Editor (copia en ruta corta) | PASA |
| Prueba en Play (entrenamiento, duelo, hielo, agua, ajustes) | Editor | PASA, 83 comprobaciones |
| Duelo local con mandos virtuales | Editor | PASA, 70 |
| Batalla de magos (etapa 5) | Editor | PASA, 85 |
| **Copa de la Academia** (nueva) | Editor | **PASA, 67** |
| **Copa de la Academia** | **Ejecutable 1280×720** | **PASA, 70** |
| **Copa de la Academia** | **Ejecutable 800×600** | **PASA, 70** |
| Batalla de magos | Ejecutable 1280×720 y 800×600 | PASA, 86 en cada una |
| Prueba completa | Ejecutable 1280×720 | PASA, 85 |
| Pruebas rápidas | Ejecutable 1600×900, 1024×768 y 800×600 | PASAN |
| Duelo local | Ejecutable | PASA, 70 |
| Ajustes guardados (tres arranques) | Ejecutable | PASA; no quedan claves de prueba en el registro |
| Exportación | Unity 6000.6.8f1 | Correcta, 0 errores (los avisos son de shaders del paquete de inferencia, como siempre) |

### Qué cubre la prueba de la copa

**1. Tu primera copa** (teclado y ratón con agua, dos bots aliados contra tres bots, meta 2):
- Recorrido desde el menú hasta el campeón.
- **Caes primero** y la ronda sigue con tus 2 aliados en pie.
- Los bots terminan la ronda solos y ningún bot apunta a un aliado.
- **Empate** de los dos últimos equipos: nadie suma y la ronda se repite con el mismo número.
- Entre rondas, la arena queda **limpia** (sin proyectiles, sellos, muros ni charcos), todos vuelven a su sitio y cada uno conserva **dispositivo, elemento y equipo**.
- **Campeón** al llegar a 2.
- **Otra copa** con el marcador a cero.
- **Vuelta a la sala** con el mismo grupo.
- En el ejecutable, las rondas que se jugaron solas duraron entre 37 y 115 s de juego.

**2. Copa con mandos** (teclado, dos mandos y tres bots):
- Formato, meta, equipos, reparto y cambio de equipo **con el mando**.
- **Desconexión y reconexión** del mando 1 en plena ronda: la ronda se detiene; al volver, el mando sigue con su mismo mago, también en la ronda siguiente.
- B vuelve a la sala.
- Copa individual a 2 hasta el campeón, y otra copa.

**3. Seis mandos de agua en 3 contra 3**:
- Seis colores personales y un emblema con forma bajo cada mago.
- Bola de fuego, esquirla, pulso y sello de aliados no dañan, no ralentizan ni empujan; los del rival sí.
- El charco de un aliado, congelado por un rival, hace resbalar a magos de los dos equipos.
- El muro frena los disparos de su propio equipo.
- Empate y repetición.
- Con un equipo vacío no se puede empezar.

### Qué verifiqué mirando el ejecutable

Revisé estas capturas:
- `copa-1280x720/14-seis-agua-3c3-combate.png` y `copa-800x600/14-…`: seis magos de agua en 3 contra 3 durante el combate.
  - Se ven los triángulos y cuadrados bajo los pies, las etiquetas «▲ J1» y «■ J2» y los paneles agrupados.
  - El marcador de la copa está al lado de la arena a 1280×720 y abajo a 800×600.
  - Las guías de los hechizos siguen visibles.
- `…/16-seis-agua-fin-de-ronda.png` en las dos resoluciones: «¡GANA EL EQUIPO ■ CUADRADO!», marcador con «faltan N», «(REPETICIÓN)», «Siguiente ronda» y «Volver a la sala».
- `copa-1280x720/03-caes-primero-aliados-siguen.png`: «J1 ELIMINADO · Tu equipo ▲ TRIÁNGULO sigue luchando: 2 aliados en pie».
- `copa-1280x720/07-campeon.png`: «¡CAMPEÓN: EL EQUIPO ■ CUADRADO!» con «Otra copa» y «Volver a la sala».
- `copa-800x600/01-sala-copa-3c3.png`: sala con COPA, meta 2, EQUIPOS y la línea de aliados de cada equipo.

## Qué queda pendiente (depende de ti)

- **Mandos físicos**: Windows muestra dispositivos de juego, pero Unity no detectó ninguno como mando. Todo lo de mandos se probó con mandos virtuales. Prueba con los tuyos:
  - unirse con A;
  - Select (copa), L3 (meta), RT (equipos), R3 (repartir) y LT (cambiar de equipo);
  - desconectar y reconectar en plena ronda.
- **Sonido**: no lo escuché. La copa no añade sonidos nuevos; usa los de victoria y derrota.
- **Sensación y lectura en tu pantalla**:
  - si el triángulo y el cuadrado se distinguen bien a distancia;
  - si el marcador lateral molesta;
  - si 0,15 s de margen para el empate te parece justo.
- **Equilibrio**: en las pruebas, tu equipo solía perder porque tu mago se quedaba quieto o caía el primero a propósito. Con tus manos será otra cosa. Las rondas solo entre bots duraron entre 37 y 115 s de juego.
- **IA**: los bots no coordinan tácticas de equipo ni aprovechan el terreno a propósito; eligen al enemigo vivo más cercano y visible.
- **Tu Unity abierto**: importará los cambios al ponerlo delante. Todo se compiló y probó en la copia de ruta corta `C:\Users\Manuel_Rosado\MWPruebas`, que ya borré.
- **Valores de fuego, hielo y agua**: no cambian hasta que me des tus impresiones.

## Rutas

| Qué | Dónde |
|---|---|
| Juego | `C:\Users\Manuel_Rosado\MagicWars\Builds\Windows\MagicWars.exe` |
| Este informe | `C:\Users\Manuel_Rosado\MagicWars\INFORME-ETAPA6-COPA.md` |
| Guía (sección «Copa de la Academia y equipos») | `C:\Users\Manuel_Rosado\MagicWars\LEEME-PROTOTIPO.md` |
| Capturas e informe de la copa en el ejecutable | `PrototypeChecks\ejecutable\copa-1280x720\` y `PrototypeChecks\ejecutable\copa-800x600\` |
| Batalla, prueba completa, local y ajustes en el ejecutable | `PrototypeChecks\ejecutable\` (`batalla-…`, `build-…-informe.txt`, `local\`, `ajustes\`) |
| Informes del editor | `PrototypeChecks\copa\`, `PrototypeChecks\batalla\`, `PrototypeChecks\editor\` y `PrototypeChecks\local\` |
| Copia del juego y de los informes anteriores | `Copias de seguridad\antes-copa-20261109-ejecutable\` y `…-PrototypeChecks\` |
| Git | Etiquetas `antes-etapa6-copa` (recuperación) y `etapa6-copa` (esta entrega). Código en el commit `122bc19` |

Para lanzar las pruebas de la copa tú mismo:
- en Unity: **Magic Wars → Prueba de la Copa de la Academia en Play**;
- en el ejecutable: `MagicWars.exe -magicwars-cuptest -magicwars-cup-out <carpeta>`.
