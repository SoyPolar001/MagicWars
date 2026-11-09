# Informe de las etapas 7 y 8 · Arenas y hechizos

## Resultado

**Las dos etapas están terminadas y guardadas en Git:**

| Etapa | Etiqueta | Contenido |
|---|---|---|
| 7 | `etapa7-arenas` | Claustro de las Fuentes y copas que alternan arenas |
| 8 | `etapa8-hechizos` | Cinco clases (Viento y Rayo son nuevas), quince hechizos y elegir dos para jugar |

- El punto de recuperación previo es `antes-etapa7`.
- Todo pasa las pruebas automáticas en el editor y en el **ejecutable final de Windows**, a 1280×720 y a 800×600.
- Todas las pruebas se hicieron con **dispositivos virtuales**: mandos físicos, sonido y sensaciones quedan para que los pruebes tú.

Juego: `C:\Users\Manuel_Rosado\MagicWars\Builds\Windows\MagicWars.exe`

### Tu primera copa con Viento o Rayo en menos de dos minutos

Tú con Viento (Cuchilla de aire + Remolino) y dos bots, contra tres bots, uno de ellos de Rayo. A dos victorias, alternando arenas:

1. Abre `MagicWars.exe` y pulsa **4** (Batalla de magos).
2. **Espacio**: entras como **J1** con teclado y ratón.
3. **D D D**: Viento. Ya lleva equipadas la **Cuchilla de aire** (clic izquierdo) y el **Remolino** (Q o clic derecho).
   - Para jugar con **Rayo**, pulsa **D** cuatro veces: Chispa + Descarga en cadena.
4. **B B B B B**: cinco bots.
5. **F** (copa), **V V** (meta 2), **T** (equipos 3 contra 3, repartidos de forma equilibrada) y **K** (alternar arenas).
6. Bot de Rayo en el equipo contrario:
   - Con **↑ / ↓**, elige un bot del equipo **■ CUADRADO**: la lista de aliados de debajo de los lugares te dice cuáles son.
   - Pulsa **E** hasta que su clase sea **RAYO**, o haz clic en «RAYO» en su tarjeta. Llevará Chispa + Descarga en cadena.
7. **Enter**: empieza en el Patio de las Brasas.
   - Al acabar cada ronda, **Enter**: la siguiente se juega en la otra arena; tras un empate se repite la misma.
   - Con el campeón, **Enter** empieza otra copa y **Retroceso** vuelve a la sala.

**Controles en combate:**
- Mover: WASD.
- Apuntar: ratón.
- Hechizo principal: clic izquierdo.
- Hechizo secundario: Q o clic derecho.
- Esquiva: Espacio.

Para cambiar tus hechizos en la sala, **Z / C** pasan por las seis parejas de tu clase y **Tab** intercambia los botones. También puedes hacer clic izquierdo (principal) o derecho (secundario) en un hechizo de tu tarjeta.

## Qué implementé

### Etapa 7 · Claustro de las Fuentes y copas con arenas alternas

- **Arena nueva**: patio de piedra clara y azul, del mismo tamaño que el Patio (misma cámara y mismos alcances).
  - **Fuente central baja**: no se puede cruzar, pero los disparos pasan por encima; solo el surtidor del centro los frena. El agua es oscura y verdosa, con ondas lentas y un chorro, distinta del charco jugable (azul vivo y a ras de suelo).
  - **Dos arcadas** (paredes altas) separan el centro de **dos rutas laterales**.
  - **Pilares separados**: uno en cada ruta, dos de puerta por lado y uno central delante de cada salida.
  - **Jardineras bajas** con seto: bloquean el paso, no los disparos.
- **Cómo se distingue cada cosa desde la cámara**:
  - lo claro con remate azul es alto (bloquea paso y disparos);
  - lo azul es bajo (solo bloquea el paso);
  - el charco no se puede colocar sobre la fuente ni sobre un obstáculo (la vista previa se pone roja), igual que el muro de hielo («No cabe»).
- **Pensado para cada clase**:
  - Hielo: los pasos entre la fuente y las arcadas miden 2,9 m y un muro de 2,6 m los cierra; siempre queda otro camino.
  - Agua: los pilares aislados dejan ángulos de empuje.
  - Fuego: las rutas laterales dan líneas de tiro largas que se cortan tras un pilar.
- **Sala**: panel **ARENA** con los dos mapas, una **vista previa** desde arriba (obstáculos altos, bajos y puntos de inicio) y **ALTERNAR ARENAS** en la copa.
  - Controles: clic, **M** y **K**, o stick derecho ▲ ▼ en el mando.
- **Copa**: la arena se anuncia en la cuenta atrás y en el resultado («Siguiente arena: …» o «Se repite en …»).
  - Una ronda decidida pasa a la otra arena y un empate repite la actual.
  - Marcador, equipos, clases, hechizos y dispositivos se conservan; al cambiar de mapa no queda nada de la ronda anterior.
  - «Otra copa» vuelve a la arena elegida.
- **Navegación de los bots**: rejilla de 0,5 m con búsqueda de caminos (A*). Cuando el camino recto está cortado o no ven al rival, siguen la ruta, y un muro de hielo alzado cuenta como obstáculo.

### Etapa 8 · Cinco clases, quince hechizos y equipamiento

- **Viento y Rayo**, con silueta propia:
  - Viento: túnica menta clara, ala de sombrero muy ancha, bufanda, aspas que giran en el bastón y ráfagas alrededor.
  - Rayo: túnica azul noche, puntas en zigzag en el sombrero, hombreras, pararrayos con anillo y chispazos.
  - Vida, movimiento y esquiva comunes, como el resto de clases.
- **Tres hechizos por clase**. Cada jugador equipa **dos distintos** y decide cuál va en el botón principal y cuál en el secundario:
  - En la elección de clase (entrenamiento y duelo): tarjetas con la descripción de cada hechizo y en qué botón va. Se usa con teclado, ratón y mando.
  - En la sala de la batalla y la copa: cada lugar muestra sus tres hechizos y la pareja equipada; puedes cambiar la tuya y la de los bots.
  - **Parejas predeterminadas**: Fuego, Hielo y Agua, las dos originales; Viento, Cuchilla + Remolino; Rayo, Chispa + Descarga.
- **Bots**: usan sus dos hechizos equipados.
  - El de disparo lo lanzan con aviso, como siempre.
  - El otro, según la situación: remolino o armadura ante un disparo que les llega, descarga cuando dos enemigos están juntos, corriente hacia un charco o para sacar a alguien de su cobertura, paso de vendaval para apartarse, y sello, charco o baliza donde vieron al rival.
  - Además salen de las zonas de aviso enemigas (sello y baliza).
- **Integración**: entrenamiento, duelo contra la computadora (el rival sigue siendo de fuego), batalla y copa. En el duelo local se elige la clase y se juega con la pareja predeterminada.

### Los 15 hechizos (valores iniciales, ajustables en *Magic Wars → Ajustes de los elementos*)

| Clase | Hechizo | Se lanza | Comportamiento | Valores |
|---|---|---|---|---|
| Fuego | Bola de fuego | en línea | Proyectil; derrite el muro (daño ×2) | 35 de daño · 16 m/s · recarga 0,38 s |
| Fuego | Sello de brasas | al suelo | Explota tras un aviso | 65 de daño · radio 1,65 m · aviso 0,7 s · alcance 6 m · recarga 4 s |
| Fuego | **Abanico de brasas** | en línea | 5 brasas en un cono corto; **un impacto por rival** por lanzamiento (también contra el muro de hielo) | 18 de daño · 60° · 4,5 m · 18 m/s · recarga 2,5 s |
| Hielo | Esquirla de hielo | en línea | Ralentiza | 20 de daño · 18 m/s · 40 % durante 1,5 s (tope 50 %) · recarga 0,45 s |
| Hielo | Muro de hielo | al suelo | Cobertura destruible | 160 de vida · 6 s · 2,6 × 1,5 × 0,45 m · alcance 1,6–5 m · recarga 7 s |
| Hielo | **Armadura de escarcha** | sobre ti | Placas de escarcha visibles. Avisos: «¡ESCARCHA!» al aparecer, «¡ESCARCHA ROTA!» al absorber, «escarcha fundida» al caducar | 1,5 s · absorbe el 60 % del siguiente golpe · recarga 6 s |
| Agua | Pulso de agua | en línea | Empuja | 12 de daño · empuje 2,4 m · 9 m · recarga 0,6 s |
| Agua | Charco | al suelo | Se congela, se deshiela, apaga sellos | radio 1,5 m · 9 s · alcance 6 m · recarga 6 s |
| Agua | **Corriente de retorno** | al suelo | Marca un punto y **arrastra hacia él al rival más cercano** (nunca a un aliado); las paredes detienen el arrastre | captura a 3,5 m · arrastre máx. 4 m · alcance 7 m · recarga 7 s |
| Viento | **Cuchilla de aire** | en línea | Búmeran: sale y **vuelve**; como mucho **un impacto por rival a la ida y otro a la vuelta** | 16 de daño · 14 m/s · ida de 7 m · recarga 1,4 s |
| Viento | **Paso de vendaval** | sobre ti | **Desplazamiento lateral** hacia donde te mueves; los obstáculos lo detienen | 3,2 m · recarga 2,5 s |
| Viento | **Remolino** | al suelo | **Desvía los proyectiles rivales** que entran, una vez cada uno | radio 1,8 m · 1,6 s · desvío 100° · alcance 6 m · recarga 7 s |
| Rayo | **Chispa** | en línea | Disparo muy rápido y preciso (los bots fallan la mitad) | 14 de daño · 32 m/s · 13 m · recarga 0,42 s |
| Rayo | **Descarga en cadena** | en línea | Rayo instantáneo; **salta a un segundo rival cercano si se ven**; una columna o un muro entre ellos corta el salto | 24 de daño (salto 16) · 8 m · salto hasta 4,5 m · recarga 3,5 s |
| Rayo | **Baliza de tormenta** | al suelo | Pararrayos con anillo que se llena y **pitidos cada vez más rápidos**; después cae un rayo | 50 de daño · radio 1,7 m · aviso 1,1 s · alcance 7 m · recarga 6 s |

Los seis hechizos originales conservan exactamente sus valores; la validación lo comprueba.

## Capturas de las dos arenas (ejecutable)

Todas están en `PrototypeChecks\ejecutable\`.

**Pelea de seis con las cinco clases.** Las revisé a las dos resoluciones: se localiza a tu mago («▲ J1» y el panel «TECLADO · TÚ»), se reconocen los equipos por los triángulos y cuadrados bajo los pies y por los paneles agrupados, y la barra de abajo muestra tus dos hechizos.

| Arena | 1280×720 | 800×600 |
|---|---|---|
| Claustro de las Fuentes | `hechizos-1280x720\13-claustro-seis-con-cinco-clases.png` | `hechizos-800x600\13-claustro-seis-con-cinco-clases.png` |
| Patio de las Brasas | `hechizos-1280x720\14-patio-seis-con-cinco-clases.png` | `hechizos-800x600\14-patio-seis-con-cinco-clases.png` |

**Fin de ronda:**
- `hechizos-…\15-claustro-fin-de-ronda.png`
- `hechizos-…\16-patio-fin-de-ronda.png`

**Etapa 7:**
- sala con el panel de arena: `arenas-1280x720\01-sala-claustro.png`;
- ronda en el Claustro: `arenas-…\07-claustro-pelea-de-seis.png`;
- muro de hielo cerrando un paso: `arenas-…\04-claustro-muro-cierra-paso.png`;
- anuncio de la arena: `arenas-…\06-anuncio-claustro.png`.

**Hechizos:**
- elegir clase y equipar: `hechizos-1280x720\01-elegir-viento.png`;
- sala con las parejas: `…\17-sala-viento-rayo.png`;
- remolino que desvía en la copa: `…\18-copa-remolino-desvia.png`;
- cadena cortada: `…\19-copa-cadena-cortada.png`;
- un ejemplo de cada hechizo, del 05 al 12.

## Una jugada observada

Ronda real en el **Claustro** del ejecutable a 1280×720, sin preparar nada. Por un lado, ▲ con tu mago de Agua (quieto), un bot de **Viento** (J3) y uno de **Rayo** (J5); por el otro, ■ con bots de Fuego, Hielo y Agua.

1. A los 48,8 s el bot de Fuego lanza una bola a J3. **J3 interpone un remolino** entre él y la bola, y la bola sale desviada.
2. Medio segundo después, J5 ve a dos enemigos a menos de 4,5 m uno del otro y **suelta la descarga en cadena**: salta del primero al segundo.
3. A los 52 s, el bot de Agua rival (J6) **saca a un rival de detrás de un pilar** con la corriente de retorno.

En las dos rondas reales de cada resolución del ejecutable se registraron, además:

| Resolución | Remolinos ante un disparo | Descargas con dos enemigos juntos | Corrientes para sacar de cobertura | Cuchillas (volvieron) | Proyectiles desviados |
|---|---|---|---|---|---|
| 1280×720 | 7 | 8 | 5 | 56 (35) | 14 |
| 800×600 | 9 | 8 | 6 | 68 (39) | 27 |

En el resto de cuchillas, el lanzador cayó antes de que volvieran o se deshicieron contra una cobertura.

**En las rondas reales del Claustro (etapa 7)**:
- Hielo cerró un paso o acceso con un muro: 1 de 1 muros en una prueba y 2 de 4 en otra.
- Fuego: entre el 55 % y el 64 % de las bolas acabaron contra una cobertura o un muro (líneas de tiro rotas al moverse).
- Agua: el empujón sacó a alguien de su cobertura 1 vez en una ronda y 0 en otra.

## Observado jugando o verificado en una situación preparada

**Observado en rondas reales (sin preparar):**
- remolino ante un disparo;
- descarga con dos enemigos juntos;
- corriente para sacar de cobertura;
- cuchillas que vuelven;
- remolinos que desvían;
- muros de hielo en los pasos del Claustro;
- líneas de fuego cortadas por coberturas;
- un empujón que saca de cobertura;
- bots que rodean la fuente siguiendo caminos (cientos por ronda).

**Verificado solo en situaciones preparadas:**
- **Abanico**: dos rivales en el cono reciben 18 cada uno, aunque otras brasas los toquen (14 a 17 contactos repetidos sin daño). Contra el muro, un solo impacto (160 → 124).
- **Armadura**: aparece; una bola de fuego de 35 hace 14 y la rompe; si nadie golpea, caduca a los 1,5 s.
- **Corriente**: lleva al rival al punto (queda a 0,2 m), lo mete en un charco, y la base de una columna detiene el arrastre.
- **Cuchilla**: ida y vuelta con 16 + 16 de daño a un rival y regreso al lanzador.
- **Paso de vendaval**: 3,2 m en campo abierto; se detiene contra la base de una columna.
- **Remolino**: desvía una bola rival y deja pasar un disparo propio.
- **Chispa**: 11,5 m en 0,32 s.
- **Descarga**: salta al segundo rival y una columna corta el salto.
- **Baliza**: anillo y pitidos durante el aviso; daña a quien se queda y no a quien sale a tiempo.
- **Reglas de aliados**: descarga, baliza, corriente, abanico, cuchilla y remolino respetan a los aliados.
- **Decisiones de los bots**: remolino ante un disparo y descarga con dos juntos (también salieron jugando).
- **Claustro**: rodear la fuente por los dos lados y buscar otro camino con un muro; línea de fuego cortada por un pilar; empujón desde un ángulo.
- **Armadura de los bots de Hielo**: no la vi aparecer en rondas reales, solo en la preparada.
- **Baliza de los bots**: el bot de Rayo de las rondas observadas llevaba Chispa + Descarga, así que la baliza solo se probó preparada.

## Decisiones que tomé (reversibles)

| Decisión | Motivo |
|---|---|
| Las dos arenas tienen el mismo contorno | Cámara, alcances, límites y vista previa iguales; solo cambia el interior |
| Entrenamiento, duelo contra la computadora y duelo local se juegan en el Patio | La arena se elige en la Batalla de magos y la copa |
| Teclas de arena: **M** (cambiar) y **K** (alternar); en el mando, stick derecho ▲ ▼ | No chocan con los controles existentes |
| Hechizos: **Z / C** (pareja), **Tab** (intercambiar botones), **N** (pareja del bot elegido) y clic izquierdo o derecho | Las seis parejas ordenadas cubren todas las combinaciones |
| En el mando, stick derecho ◄ ►: afecta al bot elegido si hay uno; si no, a ti | No quedaban botones libres en la sala |
| Al cambiar de clase, la pareja vuelve a la predeterminada | Las parejas son propias de cada clase |
| Teclas **1 a 5** en la elección de clase: entran directamente con la pareja predeterminada | Entrada rápida, igual que antes con 1 a 3 |
| El rival de la computadora del duelo sigue siendo de fuego con su pareja de siempre | Lo pediste en etapas anteriores |
| Duelo local con parejas predeterminadas | Las parejas se eligen en la batalla. Pendiente si quieres elegirlas también ahí |
| El abanico da un solo impacto por lanzamiento también al muro de hielo | Con 5 brasas × 18 × 2 (fuego) destruía un muro entero de un golpe |
| La corriente no exige línea de visión | El arrastre es físico: las paredes lo detienen («si el recorrido está libre») |
| El remolino solo desvía proyectiles (bolas, esquirlas, pulsos, brasas, chispas) | Ni la cuchilla ni la descarga (instantánea) ni la baliza (cae del cielo) |
| La baliza usa el pitido de la cuenta atrás con tono creciente y el estallido del sello | No añadí archivos de sonido nuevos |
| Materiales de Viento y Rayo creados como copias de los existentes | Así no hacen falta recursos nuevos y el ejecutable conserva los shaders |

## Fallos que descubrí y corregí

1. **«¡CHOCA!» dependía de los fotogramas por segundo.**
   - Fallo: la detección de un empujón o arrastre detenido por un obstáculo exigía 2 cm de movimiento por fotograma. Con muchos fotogramas por segundo no se activaba nunca: el mago se paraba, pero sin aviso ni recuento.
   - Arreglo: ahora compara velocidades.
2. **Las brasas del abanico atravesaban el muro de hielo** después de que la primera lo dañara.
   - Arreglo: ahora se detienen contra él.
3. **El abanico destruía un muro entero de un golpe**: hacía 180 de daño contra 160 de vida.
   - Arreglo: un impacto por lanzamiento también contra el muro.
4. **La prueba del temblor de cámara al 50 % era frágil.** Existía desde la etapa 3b y falló dos veces en esta sesión.
   - Fallo: comparaba el máximo de un ruido aleatorio entre dos ventanas de tiempo.
   - Arreglo: ahora compara la amplitud que aplica la cámara (0,5 exacto). No era un fallo del juego.
5. **Ayuda incompleta en pantalla.** La sala no mencionaba las teclas de hechizos y arenas, y la etiqueta «SECUNDARIO · Q / CLIC DER.» se cortaba en la elección de clase. Lo vi en las capturas del ejecutable.
   - Arreglo: lo corregí, reexporté y repetí las pruebas.
6. **Pruebas que no medían bien** (fallos de las pruebas, no del juego), corregidos uno a uno:
   - un bot «quieto» volvía caminando a su sitio y anulaba el arrastre: ahora hay un modo de prueba sin movimiento;
   - el mago de teclado apuntaba adonde estaba el ratón virtual;
   - otros magos quedaban en la línea de tiro;
   - una comprobación antigua exigía exactamente tres clases.

## Resultados de las pruebas

### Editor (copia de ruta corta)

| Prueba | Resultado |
|---|---|
| Validación del prototipo, con reglas nuevas: 15 hechizos con nombre, descripción y recarga, parejas predeterminadas, los seis originales sin cambios | PASA |
| Prueba en Play | PASA, 83 |
| Duelo local | PASA, 70 |
| Batalla | PASA, 85 |
| Copa, con arenas alternas en tu primera copa | PASA, 70 |
| **Arenas** | **PASA, 41** |
| **Hechizos** | **PASA, 61** |

### Ejecutable final

| Prueba | 1280×720 | 800×600 |
|---|---|---|
| **Hechizos** (cupo de Viento y Rayo incluido) | **PASA, 62** | **PASA, 62** |
| **Arenas** | **PASA, 43** | **PASA, 43** |
| **Copa** (la copa con Agua) | **PASA, 73** | **PASA, 73** |
| Batalla | PASA | PASA |

- **Prueba completa**: PASA a 1280×720 (85).
- **Pruebas rápidas** a 1600×900, 1024×768 y 800×600: PASAN.
- **Duelo local**: PASA.
- **Ajustes guardados** (tres arranques): PASA, sin claves de prueba en el registro.
- **Exportación**: correcta, 0 errores.
- La etapa 7 también pasó todas las pruebas de su propio ejecutable antes de etiquetarla. Ese ejecutable está en `Copias de seguridad\etapa7-arenas-ejecutable` y sus informes en `PrototypeChecks\ejecutable-etapa7`.

### Los dos recorridos que pediste, en el ejecutable

1. **Copa con Agua.** Teclado y ratón como mago de Agua, cinco bots, 3 contra 3, meta 2 con arenas alternas.
   - Caes primero en la ronda 1 y tus dos aliados siguen.
   - Resultado correcto anunciado y empate que repite la arena.
   - Arenas de esta copa: Patio → Claustro → Claustro.
   - Campeón, otra copa con el marcador a cero y vuelta a la sala con el mismo grupo.
2. **Copa con Viento y Rayo.** Tú de Viento (Cuchilla + Remolino), un bot de Rayo en el equipo contrario y un mando para la reconexión.
   - Tu cuchilla sale y regresa.
   - Tu remolino desvía una bola de fuego rival.
   - La descarga del bot de Rayo alcanza al primero y **una columna corta el salto al segundo**.
   - Con baliza, remolino y cuchilla activos al acabar la ronda, la siguiente arena empieza limpia.
   - El mando se desconecta en plena ronda y, al reconectarlo, vuelve a su mago.
   - Empate que repite la arena, campeón y otra copa.
3. **Dos personas de Viento** (teclado + mando) con parejas distintas: cada una lanza solo sus hechizos, con recargas independientes. En la revancha conservan dispositivo, botones y hechizos.

## Pendiente de probar con personas

- **Mandos físicos**: Unity no detectó ninguno en este equipo (todo se probó con mandos virtuales). Hay que probar:
  - el stick derecho para elegir pareja y arena en la sala;
  - Y para intercambiar botones en la elección de clase;
  - apuntar la baliza, la corriente y el remolino con el stick;
  - el paso de vendaval con el mando.
- **Sonido**: no lo escuché. Sobre todo, si los pitidos de la baliza se oyen entre el resto de la pelea y si dan tiempo a apartarse; y si la armadura se oye al aparecer y romperse.
- **Lectura en una pantalla real**:
  - si la bufanda y las aspas del Viento y las puntas del Rayo se reconocen a distancia;
  - si se entiende el desvío del remolino;
  - el texto de la sala a 800×600 se ve pequeño.
- **Equilibrio y sensaciones**:
  - si el abanico (18), la armadura (60 % durante 1,5 s), la cadena (24 + 16) y el remolino (1,6 s) son justos;
  - si 1,1 s de aviso de la baliza basta.
  - En las pruebas, tu equipo solía perder porque tu mago estaba quieto.
- **IA**:
  - no coordina tácticas de equipo;
  - el bot de Hielo con armadura apenas la usó jugando;
  - el empujón del agua contra coberturas apareció poco en rondas reales.
- **Duelo local**: aún no permite elegir pareja de hechizos (usa la predeterminada).
- **Tu Unity abierto**: importará los cambios al ponerlo delante. Todo se compiló y probó en la copia `C:\Users\Manuel_Rosado\MWPruebas`, que ya borré.
- **Valores de Fuego, Hielo y Agua**: no cambiaron, a la espera de tus impresiones.

No quedó ninguna parte incompleta: las dos etapas son jugables y están etiquetadas.

## Rutas

| Qué | Dónde |
|---|---|
| Juego | `C:\Users\Manuel_Rosado\MagicWars\Builds\Windows\MagicWars.exe` |
| Este informe | `C:\Users\Manuel_Rosado\MagicWars\INFORME-ETAPAS7-8-ARENAS-Y-HECHIZOS.md` |
| Guía | `C:\Users\Manuel_Rosado\MagicWars\LEEME-PROTOTIPO.md`, secciones «Elegir clase y hechizos», «Los quince hechizos» y «Arenas» |
| Capturas e informes del ejecutable final | `PrototypeChecks\ejecutable\` (`hechizos-…`, `arenas-…`, `copa-…`, `batalla-…`, `build-…-informe.txt`, `local\`) |
| Ejecutable e informes de la etapa 7 | `Copias de seguridad\etapa7-arenas-ejecutable\` y `PrototypeChecks\ejecutable-etapa7\` |
| Informes del editor | `PrototypeChecks\hechizos\`, `arenas\`, `copa\`, `batalla\`, `editor\` y `local\` |
| Ejecutable anterior a estas etapas | `Copias de seguridad\antes-etapa7-20261109-ejecutable\` |
| Git | `antes-etapa7` (recuperación), `etapa7-arenas` (commit `225e443`) y `etapa8-hechizos` (código en `66620fd`, informe en el commit siguiente) |
