# Magic Wars — Patio de las brasas

**Jugar sin Unity:** abre `Builds\Windows\MagicWars.exe` (ruta completa: `C:\Users\Manuel_Rosado\MagicWars\Builds\Windows\MagicWars.exe`). Se abre en una ventana de 1280×720 que puedes cambiar de tamaño.

**En Unity:** abre el proyecto y pulsa **Play** en `MagicArena` (o en `SampleScene`). La arena se construye al iniciar y aparece el **menú de modos**:

- **1 · Arena de entrenamiento**: muñecos y centinelas para practicar.
- **2 · Duelo de práctica**: uno contra uno ante un mago de fuego controlado por la computadora.
- **3 · Duelo local**: dos personas, teclado y ratón contra un mando o dos mandos.
- **4 · Batalla de magos**: de 2 a 6 participantes en la misma pantalla, personas y bots; partida rápida o **Copa de la Academia**, individual o por equipos, en el **Patio de las Brasas** o el **Claustro de las Fuentes** (en la copa, también alternándolas).
- **5 · Grimorio**: elige cualquiera de los 40 hechizos, lee su ficha y pruébalo en una situación preparada.
- **6 · Pruebas de la Academia**: ocho desafíos breves, uno por clase; el progreso se guarda.
- **7 · Ajustes**: volumen general, temblor de cámara y dificultad del rival y de los bots.
- **8 · Salir** (solo en el ejecutable).

Puedes elegir con el ratón, con las teclas 1 a 8 o con la cruceta y **A / Cruz** de un mando. Para volver al menú: **Esc** (pausa) y luego **M**. Si necesitas recrear la escena, usa **Magic Wars → Crear escena de práctica**.

## Elegir clase y hechizos

Hay **ocho clases**: Fuego, Hielo, Agua, Viento, Rayo, **Tierra**, **Naturaleza** y **Sombra**. Todas comparten vida (200), velocidad, esquiva y reglas; cada una tiene **cinco hechizos propios** y cada jugador **equipa tres distintos** y decide en qué botón va cada uno: **principal** (clic izquierdo · RT), **secundario** (Q o clic derecho · LT) y **tercero** (**E** · **RB**). La **esquiva** no ocupa ningún hueco: es común a todas las clases, tiene su propio botón (Espacio · A) y su propia recarga, y se puede usar aunque los tres hechizos estén recargando.

Después de elegir **entrenamiento** o **duelo de práctica** aparece **«Elige tu clase y tres hechizos»**: ocho tarjetas de clase (con los iconos de sus hechizos), los **tres huecos** en el orden de sus botones (el que editas va recuadrado y marcado «◄ EDITANDO»), los **cinco hechizos** de la clase con icono, nombre, recarga y una frase, y abajo el **detalle del hechizo del hueco que editas**.

| Teclado y ratón | Mando (el que eligió el modo) |
|---|---|
| ← / → o clic: clase | Cruceta ◄ ►: clase |
| **Tab** / Mayús + Tab o clic en un hueco: botón que editas | Cruceta ▲ ▼: botón que editas |
| **Z / C** o clic en un hechizo: hechizo anterior / siguiente en ese botón (si ya iba en otro botón, se intercambian) | Stick derecho ◄ ►: hechizo |
| **H** o el botón «Trío recomendado»: volver al trío recomendado | **Y / Triángulo**: trío recomendado |
| **Enter** (o «Entrar con…»): empezar con lo que se ve | **A / Cruz**: empezar |
| **1 a 8**: entrar directamente con esa clase y su **trío recomendado** | **B / Círculo**: volver |

Tríos recomendados: Fuego **Bola · Sello · Abanico**, Hielo **Esquirla · Muro · Armadura**, Agua **Pulso · Charco · Corriente**, Viento **Cuchilla · Remolino · Paso**, Rayo **Chispa · Descarga · Baliza** (los botones 1 y 2 son los de la etapa anterior), Tierra **Guijarro · Falla sísmica · Pilar de roca**, Naturaleza **Espina · Raíces · Flor vital**, Sombra **Dardo umbrío · Eco oscuro · Señuelo**. Al cambiar de clase vuelve el recomendado de la nueva clase. Una configuración antigua de dos hechizos conserva los dos en su orden y se completa con el primer hechizo libre de la clase. El **rival de la computadora del duelo de práctica es siempre un mago de fuego** con su trío recomendado.

En el **duelo local** cada jugador elige clase y trío **con su propio dispositivo** y **confirma por separado** (Enter en el teclado, A / Start en el mando); el duelo empieza cuando los dos han confirmado. Cada panel muestra qué botón está editando ese jugador y si ya confirmó. Dos jugadores de la misma clase pueden llevar tríos distintos. En la **Batalla de magos** y la **Copa** cada lugar muestra sus tres hechizos y se cambian igual (ver más abajo).

## Grimorio

**5 · Grimorio** muestra las ocho clases (pestañas con su icono y su nombre), los cinco hechizos de la clase elegida y la **ficha** del hechizo resaltado: qué hace, sus datos (recarga, alcance y los números de la frase, leídos de los ajustes reales del juego), con qué botón se lanza en la prueba, cómo puede responder un rival y en qué situación se prueba. **Probar** te lleva a la arena de entrenamiento con ese hechizo en el **botón 1** (clic izquierdo o RT) y los otros dos del trío recomendado de su clase. Ese equipo es **temporal**: no cambia el trío que elegiste para el entrenamiento, los duelos ni la batalla.

| Situación | Qué hay en la arena | Hechizos |
|---|---|---|
| Ataque | Dos muñecos quietos y juntos (la descarga salta entre ellos) y otro que camina al fondo | Disparos, abanico, tajo, lanza, espina, dardo, marca… |
| Defensa | Un centinela que te dispara cada 2,6 s con su línea roja de aviso | Muro, espejo, armadura, paso, remolino, pilar, coraza |
| Apoyo | Un aliado herido y un centinela que le dispara | Burbuja guardiana, Flor vital |
| Control del terreno | Dos muñecos que caminan hacia ti y otro que cruza | Sello, charco, raíces, zarzal, baliza, arco, derrumbe… |
| Duelo | Un mago de fuego de la computadora | Señuelo, Velo de sombras |

| En el Grimorio | Teclado y ratón | Mando |
|---|---|---|
| Clase | ← / → o 1 a 8 o clic en la pestaña | Cruceta ◄ ► o LB / RB |
| Hechizo | ↑ / ↓ o clic | Cruceta ▲ ▼ |
| Probar | Enter o «Probar» | A / Cruz |
| Volver al menú | Esc o Retroceso | B / Círculo |
| **En la arena:** repetir la situación | R | Y / Triángulo |
| **En la arena:** volver a la ficha (con el mismo hechizo resaltado) | Retroceso | B / Círculo |

## Pruebas de la Academia

**6 · Pruebas de la Academia**: un desafío por clase. Puedes empezar por cualquiera. Cada uno dice en una frase qué conseguir, te da un trío adecuado (el hechizo clave va siempre en el **botón 2**: Q o LT) y gana solo con la acción real del combate:

| Clase | Desafío | Cuándo se supera |
|---|---|---|
| Fuego | Sello en la ruta | La explosión de tu sello alcanza al muñeco que camina |
| Hielo | Espejo de vuelta | Un disparo del centinela rebota en tu espejo y le alcanza a él |
| Agua | Burbuja a tiempo | Tu burbuja, puesta en el aliado, para el disparo del centinela |
| Viento | Remolino y contraataque | Tu remolino desvía un disparo y, en los 3,5 s de apertura, tu cuchilla alcanza al centinela |
| Rayo | Dos de una descarga | Una sola descarga alcanza a los dos muñecos (los anillos amarillos muestran cuándo pueden saltar) |
| Tierra | Pilar de cobertura | El siguiente disparo del tirador choca con tu pilar (esquivarlo no cuenta) |
| Naturaleza | Flor que sostiene | El aliado herido recibe dos pulsos de tu flor sin caer |
| Sombra | Marca y remate | Tu Dardo umbrío golpea al muñeco marcado antes de que la marca se apague |

Al fallar aparece un aspa, «NO ESTA VEZ» y una **pista concreta** (por ejemplo, «Esquivar no cuenta…» o «El sello estalla 0,7 s después de ponerlo…»). **R / Y** (o Enter / A con el resultado en pantalla) reintenta al momento; **Retroceso / B** vuelve a la lista. Al ganar aparece una marca, «¡PRUEBA SUPERADA!» y **Siguiente** (Enter / A). La lista marca cada prueba como **SUPERADA** (con una marca) o **PENDIENTE** (con un anillo vacío); el progreso se guarda en cuanto superas una y sigue ahí al cerrar y volver a abrir el juego. Las pruebas automáticas usan su propio perfil y no tocan tu progreso.

Todos los iconos (clases, hechizos, resultado y objetivo) los dibuja el propio juego: no dependen de los símbolos de las fuentes de Windows.

### Los cuarenta hechizos (valores iniciales, ajustables)

Los quince anteriores no cambian (ver la tabla de la etapa 8 en `INFORME-ETAPAS7-8-ARENAS-Y-HECHIZOS.md`). Los veinticinco nuevos:

| Clase | Hechizo | Se lanza | Qué hace | Cómo se responde | Valores |
|---|---|---|---|---|---|
| Fuego | **Rastro de ascuas** ∴ | sobre ti | Durante unos segundos dejas ascuas en el suelo al caminar; queman a los rivales que las pisan | No perseguir al mago de fuego por su estela; rodear las ascuas | 3 s · 8 de daño por contacto (cada 0,6 s) · ascuas de 0,6 m que duran 2,5 s · recarga 7 s |
| Fuego | **Nova ígnea** ✺ | sobre ti | Anillo de aviso alrededor del mago y estallido que daña y empuja | Alejarse o esquivar durante el aviso | 30 de daño · radio 2,4 m · aviso 0,45 s · empuje 1,6 m · recarga 8 s |
| Hielo | **Espejo de escarcha** ◧ | al suelo | Lámina fina de hielo que **devuelve** los proyectiles rivales (cambian de bando); el fuego no se refleja: la derrite | Disparar fuego, rodearla o usar hechizos de área | 1,8 × 1,5 m · 90 de vida (30 por reflejo) · 4,5 s · alcance 1,4–5 m · recarga 8 s |
| Hielo | **Prisión de escarcha** ◌ | al suelo | Aviso en el suelo y anillo de 6 bloques de hielo con **una salida hacia el lanzador** | Salir del aviso, esquivar, romper un bloque o salir por el hueco | radio 1,9 m · aviso 0,6 s · bloques de 45 de vida durante 3 s · alcance 7 m · recarga 10 s |
| Agua | **Burbuja guardiana** ◍ | al suelo (aliado) | Burbuja para el aliado junto al punto (o para ti): **bloquea por completo** el siguiente golpe y estalla empujando a los rivales cercanos | Gastarla con un disparo débil antes del fuerte; apartarse del estallido | 3 s · estallido de 1,8 m que empuja 1,6 m · alcance 7 m · recarga 8 s |
| Agua | **Ola rompiente** ≋ | en línea | Frente ancho que avanza: poco daño y **empuja a cada rival** que alcanza (una vez); las coberturas la cortan | Esquivar a través de ella o ponerse tras una cobertura | 10 de daño · empuje 2,6 m · 3 m de ancho · 7 m · 9 m/s · recarga 6 s |
| Viento | **Tajo cruzado** ╳ | al suelo | Dos ráfagas salen de los lados del punto (con su trayecto marcado) y **se cruzan** en él | Moverse hacia delante o atrás, no de lado; esquivar | 16 de daño por ráfaga · 2,6 m a cada lado · aviso 0,3 s · alcance 7 m · recarga 5 s |
| Viento | **Ojo del huracán** ⊙ | sobre ti | Anillo de viento que **acompaña al mago**: el borde daña y empuja hacia fuera; **el centro es seguro** | Mantenerse lejos o entrar al ojo con la esquiva | 3 s · ojo de 1,4 m · borde hasta 2,4 m · 6 de daño cada 0,5 s · empuje 1,2 m · recarga 9 s |
| Rayo | **Lanza voltaica** ↟ | en línea | **Carga visible** (la línea se ensancha y parpadea; la dirección queda fijada) y rayo que **atraviesa a los magos** hasta una cobertura | Salir de la línea durante la carga; cubrirse | 28 de daño · carga 0,55 s · 12 m · recarga 5 s |
| Rayo | **Arco conductor** ↔ | al suelo | Línea eléctrica entre dos postes (donde estaba el mago y el punto); daña a quien la cruza o la pisa | Rodear los postes, esperar o cruzarla esquivando | 12 de daño (máx. uno cada 0,7 s por rival) · hasta 7 m · 4 s · recarga 8 s |
| Tierra | **Guijarro** ◘ | en línea | Piedra que **rebota una vez** en una cobertura y sigue | Cuidado con las esquinas: también llega de rebote | 20 de daño · 17 m/s · 12 m en total · recarga 0,55 s |
| Tierra | **Pilar de roca** ▮ | al suelo | Tras un aviso sale un pilar que **aparta a quien esté encima** y queda como cobertura breve | Salir del aviso; rodearlo o romperlo | 120 de vida · 5 s · aviso 0,5 s · alcance 6 m · recarga 7 s |
| Tierra | **Falla sísmica** ⚋ | en línea | Grieta de 5 tramos que avanza desde el mago (el trazado se ve antes); cada tramo golpea y ralentiza; la cobertura la detiene | Salir de la línea a un lado; esquivar | 22 de daño · ralentiza 30 % 1 s · 5 tramos de 1,4 m (uno cada 0,2 s) · recarga 5 s |
| Tierra | **Coraza pétrea** ■ | sobre ti | Placas de roca: **recibes la mitad del daño**, pero vas un 40 % más lento; **esquivar la rompe** | Zonas y empujes en lugar de daño directo; esperar a que caduque | 4 s · reduce el 50 % · recarga 9 s |
| Tierra | **Derrumbe** ▦ | al suelo | Rejilla de 3 × 3: tras el aviso caen rocas en seis casillas; **tres huecos seguros** quedan marcados en verde | Meterse en un hueco seguro o salir de la rejilla | 30 de daño · casillas de 1,15 m · aviso 0,9 s · alcance 7 m · recarga 8 s |
| Naturaleza | **Espina** † | en línea | Disparo con espina clavada: **segundo daño leve** al cabo de un rato | **Esquivar antes** del segundo daño arranca la espina | 16 + 9 a los 1,3 s · 19 m/s · 12 m · recarga 0,5 s |
| Naturaleza | **Raíces** ψ | al suelo | Círculo que crece durante el aviso; al cerrarse **sujeta** a los rivales que siguen dentro (no pueden moverse ni esquivar, sí lanzar) | Salir del círculo durante el aviso | radio 1,4 m · aviso 0,75 s · sujeta 1 s · luego 2 s inmune · alcance 7 m · recarga 8 s |
| Naturaleza | **Flor vital** ✿ | al suelo | Flor destructible que **cura por pulsos** a los aliados cercanos, sin pasar de la vida máxima | Romperla (45 de vida) o sacar a los rivales de su radio | 8 de vida por pulso · 5 pulsos (1 s) · radio 2,6 m · una por mago · alcance 5 m · recarga 11 s |
| Naturaleza | **Vaina explosiva** ❦ | al suelo | Vaina que **estalla cuando la alcanza un golpe** de cualquiera y daña a los rivales de quien la plantó | Alejarse de ella o hacerla estallar cuando no haya nadie de tu equipo cerca | 35 de daño · radio 1,8 m · empuje 1,2 m · dura 8 s · 2 por mago · alcance 6 m · recarga 4 s |
| Naturaleza | **Zarzal** ♣ | al suelo | Zona de espinos que **ralentiza** y daña poco a poco a quien la cruza | Rodearla | radio 1,6 m · 5 s · 5 de daño cada 0,6 s · ralentiza 45 % · alcance 7 m · recarga 8 s |
| Sombra | **Dardo umbrío** ➶ | en línea | **Gana fuerza con la distancia** (se ve crecer en vuelo) | Acercarse al mago de sombra | de 10 a quemarropa a 34 de lejos (+2,5 por metro) · 15 m/s · 13 m · recarga 0,6 s |
| Sombra | **Señuelo** ☻ | al suelo | Copia quieta del mago que **imita su gesto** al lanzar (destello y línea de aviso falsa); un golpe la deshace | Fijarse en de dónde salen los proyectiles de verdad | 4 s · alcance 5 m · uno por mago · recarga 8 s |
| Sombra | **Marca de penumbra** ◈ | en línea | Disparo débil que **marca**: el siguiente acierto del bando del lanzador hace daño extra | Evitar el siguiente golpe (esquivar, cubrirse) mientras dure | 6 de daño · +20 al siguiente acierto · 4 s · 20 m/s · 11 m · recarga 5 s |
| Sombra | **Eco oscuro** ◉ | al suelo | Golpe inmediato en el punto que **se repite** tras el aviso de un anillo que se cierra | Salir del círculo después del primer golpe | 20 + 20 a los 1,2 s · radio 1,5 m · alcance 7 m · recarga 6 s |
| Sombra | **Velo de sombras** ◐ | al suelo | Cúpula fija: los de su bando dentro **no muestran su preparación** (línea de aviso, brillo del bastón); los proyectiles sí se ven | Vigilar los proyectiles, no la línea; entrar o usar áreas | radio 2,2 m · 5 s · alcance 6 m · recarga 10 s |

**Propuestas sustituidas por duplicar mecánicas** (detalles en el informe): *Pilar de llama* (era un sello de brasas con otro nombre) → **Nova ígnea**; *Suelo helado* (era el charco congelado) → **Espejo de escarcha**; *Marea de retorno* (era la corriente de retorno) → **Ola rompiente**.

Todos se ajustan en **Magic Wars → Ajustes de los elementos** (secciones Fuego, Hielo, Agua, Viento, Rayo, Tierra, Naturaleza y Sombra). Los quince hechizos anteriores conservan exactamente sus valores.

**Cómo se reconoce cada clase desde la cámara**: Viento, sombrero de **ala muy ancha**, bufanda y aspas que giran. Rayo, **puntas en zigzag** y pararrayos con anillo. **Tierra**: túnica ocre, sombrero **bajo y ancho con piedras en el ala**, **hombreras de roca cuadradas** y un canto rodado sobre el bastón. **Naturaleza**: túnica verde musgo, **corona de hojas** alrededor del ala, enredadera en el bastón con **una flor** encima y hojas que caen. **Sombra**: túnica casi negra, **capucha redonda (sin sombrero puntiagudo)**, **capa larga** hacia atrás y un anillo de fragmentos que gira sobre el bastón. Con el puntero se ven las guías del hechizo: área en el punto (hechizos al suelo), alrededor del mago (nova, huracán) o línea con el alcance (ola, lanza, falla); en gris mientras recarga.

## Controles

| Acción | Teclado y ratón | Mando |
|---|---|---|
| Moverse | WASD o flechas | Stick izquierdo |
| Apuntar | Ratón | Stick derecho (al soltar conserva la dirección) |
| Hechizo del botón 1 (principal) | Clic izquierdo (mantener para repetir) | RT / R2 |
| Hechizo del botón 2 (secundario) | Clic derecho o Q | LT / L2 |
| Hechizo del botón 3 (tercero) | **E** | **RB / R1** (se puede pulsar mientras se apunta con el stick derecho) |
| Hechizos al suelo | El puntero marca el punto | La inclinación del stick derecho marca la distancia |
| Esquivar (común a todas las clases, con su propia recarga) | Espacio + dirección; sin dirección avanza hacia el apuntado | A / Cruz |
| Pausar | Esc (muestra los controles) | Start / Options |
| Ajustes (en pausa) | O o el botón «Ajustes» | Y / Triángulo |
| Reiniciar | R (en el duelo: repetir la ronda; al terminar: revancha) | — |
| Revancha | Enter, R o el botón «Revancha» | A / Cruz |
| Cambiar de modo | M (en pausa, al terminar una ronda o tras caer) | Select / View / Share en pausa |
| Grimorio y Academia: repetir / volver a la ficha o a la lista | R / Retroceso | Y / B |

Las pulsaciones de esquiva, disparo y hechizo se recuerdan 0,15 s: si pulsas un poco antes de que termine la recarga, la acción sale igual.

## Ajustes

Se abren desde el **menú de modos** (**5 · Ajustes**) o desde la **pausa** (**O**, el botón «Ajustes» o **Y / Triángulo** en el mando). Abrirlos durante una partida no quita la pausa; al cerrarlos vuelves a la pausa.

| Ajuste | Valores | Original |
|---|---|---|
| **Volumen general** | 0 % (silencio) a 100 %, en pasos del 10 %. Baja toda la mezcla a la vez. | 100 % |
| **Temblor de cámara** | 0 % (la cámara no se mueve nunca) a 100 %, en pasos del 10 % | 100 % |
| **Dificultad del rival** | Fácil · Normal · Difícil (duelo de práctica y bots de la batalla) | Normal |

| Teclado | Mando | Ratón |
|---|---|---|
| ↑ / ↓ (o W / S): elegir fila | Cruceta o stick ▲ ▼ | Clic en la fila |
| ← / → (o A / D): cambiar | Cruceta o stick ◄ ► | Clic en ◄ ►, en la barra o en la dificultad |
| Enter: restaurar / volver | A / Cruz | Clic en el botón |
| Esc o Retroceso: volver | B / Círculo o Start | «Volver» |

- Al cambiar el volumen suena un aviso corto (también en pausa) para oír el nivel elegido; al cambiar el temblor la cámara da una sacudida de muestra.
- **Restaurar valores originales** vuelve a 100 %, 100 % y Normal.
- **Se guardan al momento** y se conservan al cerrar y volver a abrir el juego. En Windows se guardan en el registro de tu usuario (`HKEY_CURRENT_USER\Software\DefaultCompany\Magic Wars`, claves `MagicWars.Volumen`, `MagicWars.TemblorCamara` y `MagicWars.DificultadRival`). El editor de Unity guarda los suyos aparte. Las pruebas automáticas usan claves propias y no tocan las tuyas.

**Dificultad del rival.** Solo cambia **cómo decide** la IA. Vida, daño, recargas, esquiva y velocidad máxima son las mismas reglas para los dos magos en cualquier dificultad. Normal usa los valores de **Ajustes del rival** sin cambios; Fácil y Difícil los multiplican:

| Valor | Fácil | Normal | Difícil |
|---|---|---|---|
| Ataca cada (media) | 1,92 s | 1,2 s | 0,84 s |
| Aviso antes de disparar | 0,6 s | 0,4 s | 0,3 s |
| Error de puntería | 16° | 8° | 4° |
| Tiempo de reacción | 0,4 s | 0,25 s | 0,15 s |
| Probabilidad de esquivar | 0,14 | 0,35 | 0,63 |
| Probabilidad de sello | 0,18 | 0,35 | 0,53 |
| Velocidad (fracción de la tuya) | 0,72 | 0,85 | 0,95 |

Los multiplicadores se editan en **Magic Wars → Ajustes del rival** (apartados *Facil* y *Dificil*). Cambiar la dificultad en la pausa afecta ya a la ronda en curso.

## Reglas comunes de los magos

Las reglas son **las mismas para todos los magos, sean de fuego, hielo o agua y los controle quien los controle** (están en `Wizard.cs`):

- **Vida**: 200. Tras un golpe, 0,5 s de protección (parpadeo).
- **Esquiva**: 0,16 s de recorrido más 0,06 s de protección; los proyectiles te atraviesan. Recarga 1,25 s. **La ralentización no afecta a la esquiva.**
- **Velocidad**: 5,5 m/s como máximo (menos si estás ralentizado).
- **Bandos**: nadie daña a su propio bando ni a sí mismo. Las columnas bloquean los proyectiles de todos.
- **Empuje y hielo**: cualquier mago puede ser empujado por un pulso de agua y resbala sobre cualquier charco congelado, sea de quien sea (ver «Mago de agua»).

## Mago de fuego (igual que antes)

| Habilidad | Valores |
|---|---|
| **Bola de fuego** (principal) | 35 de daño · 16 m/s · recarga 0,38 s |
| **Sello de brasas** (secundario) | Alcance 6 m · radio 1,65 m · aviso de 0,7 s (el círculo se llena) · 65 de daño · recarga 4 s. Lo bloquean columnas y muros de hielo, no los personajes. Nunca daña a quien lo lanza. |

Aspecto: túnica roja, llama naranja (tú o J1) o túnica y llama violetas (rival o J2).

## Mago de hielo

Aspecto: **túnica azul clara**, cristal en el bastón, cuello de escarcha, cristales en el sombrero y copos que caen a su alrededor. Sus esquirlas son cristales que giran y dejan una estela azul.

| Habilidad | Valores |
|---|---|
| **Esquirla de hielo** (principal) | **20 de daño** (menos que los 35 de la bola de fuego) · 18 m/s · recarga 0,45 s · **ralentiza un 40 % durante 1,5 s** |
| **Muro de hielo** (secundario) | Alcance de 1,6 a 5 m · aviso de colocación de 0,35 s · **160 de vida** · dura **6 s** · recarga **7 s** · 2,6 m de largo, 1,5 m de alto y 0,45 m de grosor |

**Ralentización:** un golpe de esquirla te deja al 60 % de velocidad durante 1,5 s (anillo de escarcha a tus pies, copos, «LENTO» sobre tu cabeza y en tu panel). **No se acumula**: varias esquirlas no suman lentitud ni alargan el tiempo más allá de 1,5 s; solo lo renuevan. Hay un tope del 50 %. Al terminar recuperas la velocidad completa. Si la esquirla te alcanza durante la protección tras un golpe o mientras esquivas, no ralentiza.

**Muro de hielo:**

1. **Silueta**: mientras lo tienes listo ves un rectángulo en el suelo donde aparecería. Azul = cabe; **rojo = no cabe**.
2. **Aviso**: al lanzarlo, la escarcha se extiende por la silueta durante 0,35 s (y suena un crujido). Aún no bloquea.
3. **Se alza**: bloquea **movimiento y proyectiles de todos** (también los tuyos) y protege del sello de brasas.
4. **Se desgasta**: cada golpe le quita vida (barra sobre el muro); se agrieta, se encoge y se oscurece. En su último segundo parpadea.
5. **Desaparece** al quedarse sin vida («¡MURO ROTO!» o «¡MURO DERRETIDO!») o al acabar su duración (se hunde en el suelo).

**Dónde no se puede colocar** (aparece «No cabe: …» y no se gasta la recarga): fuera de la arena, sobre columnas, braseros u otros muros, ni a menos de 0,25 m del cuerpo de cualquier personaje o muñeco. Si alguien entra en la silueta durante el aviso, el muro **no se alza** («¡Muro bloqueado!») y su recarga se queda en 1 s. Así nunca empuja a nadie dentro de un obstáculo ni lo deja atrapado.

## Interacción elemental: el fuego derrite el hielo

| Contra el muro de hielo | Multiplicador | Daño por golpe | Golpes para romper un muro entero |
|---|---|---|---|
| Bola de fuego | ×2 | 70 | 3 |
| Sello de brasas | ×2 | 130 | 2 (o sello + 1 bola) |
| Esquirla de hielo | ×0,5 | 10 | 16 |
| Disparo de centinela | ×1 | 25 | 7 |

Cuando el fuego lo alcanza, el muro suelta **vapor y gotas**, muestra «-70 ¡SE DERRITE!», aparece «¡SE DERRITE!» sobre su barra y suena un siseo. Si lo destruye el fuego se ve «¡MURO DERRETIDO!» con una nube de vapor y una mancha de agua que se desvanece (solo visual: no es un charco del mago de agua). El pulso de agua le hace su daño normal (×1).

## Mago de agua

Aspecto: **túnica azul marino** (J1) o **índigo** (J2), orbe de agua sobre el bastón, cuello de agua y gotas en el sombrero; caen gotas del orbe aunque esté quieto. Las marcas de jugador no cambian: **naranja para ti o J1 y violeta para J2**.

| Habilidad | Valores |
|---|---|
| **Pulso de agua** (principal) | **12 de daño** (menos que la esquirla y la bola de fuego) · 15 m/s · alcance 9 m · recarga 0,6 s · **empuja 2,4 m** en la dirección del disparo |
| **Charco** (secundario) | Alcance 6 m · **radio 1,5 m** · **dura 9 s** como máximo · recarga 6 s |

**Empuje:** el mago alcanzado retrocede 2,4 m en suelo normal («¡EMPUJÓN!»). Si choca con una columna, un muro de hielo o el borde de la arena, **se detiene en seco** («¡CHOCA!» y un golpe sordo): no atraviesa ni se desliza a lo largo del obstáculo. No empuja si esquiva ni fuera del combate. Empuja aunque el golpe no haga daño por la protección de medio segundo tras otro golpe.

**Antes de lanzar el charco** ves dónde caerá y cuánto suelo cubrirá: un **arco** desde el bastón, el **círculo discontinuo** del borde, el **área** sombreada y el **centro**. Con ratón sigue al puntero; con mando, la inclinación del stick derecho (a fondo = 6 m, a medias = más cerca). Gris = en recarga. Si el centro de un sello de brasas queda dentro, el borde se pone **blanco** y aparece «¡APAGA EL SELLO!».

**Agua, suelo congelado y muro de hielo se distinguen por su forma y su movimiento:**

| | Forma | Movimiento | Color |
|---|---|---|---|
| Agua (charco) | Redonda, plana | El borde ondula y salen ondas del centro | Azul intenso, translúcido |
| Suelo congelado | **Hexágono** plano con grietas | Quieto; solo destellos | Blanco azulado, borde blanco |
| Muro de hielo | Bloque alto con picos | Se alza, se agrieta y se encoge | Azul claro sólido |

**Interacciones** (el terreno es de todos: afecta igual a quien lo creó y al rival):

| Qué pasa | Resultado |
|---|---|
| Una **esquirla de hielo** pasa por encima de un charco | Se **congela** («¡CONGELADO!», crujido). La esquirla sigue su camino. |
| Un mago pisa el **suelo congelado** | Acelera, frena y gira con el **15 % del agarre** («RESBALA» sobre su cabeza y en su panel). Un empuje sobre el hielo frena menos y lo lleva más lejos. Al salir del hexágono recupera **al instante** su control normal. |
| Una **bola de fuego** pasa por encima del suelo congelado (o explota encima un sello) | Vuelve a ser **agua** («¡SE DESHIELA!», vapor y goteo). Sobre agua, el fuego no hace nada. |
| Un charco cae sobre el **centro** de un sello de brasas que aún avisa | El sello **se apaga sin explotar**: columna de **vapor blanco** (no la explosión naranja), «¡SELLO APAGADO!» y siseo. Si el charco solo toca el borde: «¡No cubre el centro!» y el sello explota. Si llega cuando ya explotó, no pasa nada. |
| Se acaba la duración del charco | Desaparece a los 9 s desde que cayó: **congelarlo o deshelarlo no la alarga**. En su último segundo se encoge. |
| Termina, se repite o se revancha la ronda, o cambias de modo | Todos los charcos (líquidos o congelados) desaparecen. |

## Combo agua + hielo en menos de dos minutos

1. Abre `MagicWars.exe` → **3 · Duelo local**. Conecta un mando y pulsa **A** en él (J2). J1 pulsa **D dos veces** (AGUA); J2, la **cruceta ► una vez** (HIELO). **Enter**.
2. Tras la cuenta atrás, J1 (WASD) rodea a J2 por un lado y se coloca **detrás** de él, entre J2 y el muro del fondo. J2 no se mueve (si juegas solo, deja el mando en la mesa: J2 apunta hacia el centro de la arena).
3. **Paso 1 · charco:** J1 apunta con el ratón unos 2,5 m **delante de J2**, en el hueco entre las dos columnas de arriba. Mira la vista previa azul y pulsa **Q**: el agua redonda ondula.
4. **Paso 2 · hielo:** pulsa **RT** en el mando de J2. La esquirla cruza el charco: «¡CONGELADO!», se vuelve un hexágono blanco y quieto.
5. **Paso 3 · empujón:** J1 hace **clic izquierdo sobre J2**. «¡EMPUJÓN!»: J2 resbala sobre el hielo más de lo normal y aparece «RESBALA». Mueve el stick izquierdo de J2: arranca y frena despacio; al salir del hexágono vuelve a responder como siempre.
6. Pulsa **R**: la ronda se repite sin charcos.

Para ver el **sello apagado**: **2 · Duelo de práctica** → **3** (agua). Cuando el rival lance su sello (círculo naranja que se llena), apunta a su centro (el borde de tu vista previa se pone blanco: «¡APAGA EL SELLO!») y pulsa **Q** antes de que se llene.

## Duelo de práctica

1. **Cuenta atrás** (3 s): nadie puede moverse ni lanzar hechizos.
2. **¡A luchar!**: gana quien deja al otro sin vida.
3. **Victoria o derrota**: los hechizos en vuelo se apagan, los muros se hunden y el combate se detiene. Pulsa **Enter** o **R** (o el botón) para la **revancha**. El marcador de rondas se conserva.

**El rival** tiene túnica, llama, estela y barra de vida **violetas** y la etiqueta «RIVAL». Tú llevas la etiqueta «TÚ», anillo y barra **naranjas** (también si eres de hielo).

**Cómo piensa el rival (IA sencilla, `DuelAI.cs`):**

- Te percibe con un pequeño retraso (*tiempo de reacción*): no ve el presente ni adivina tus movimientos futuros.
- Intenta mantenerse a su *distancia preferida* y se mueve de lado, cambiando de sentido de vez en cuando. Si una columna le tapa, la rodea.
- Antes de cada bola de fuego **avisa**: se frena, el ascua de su bastón crece, suena una carga, aparece «¡APUNTANDO!» y una **línea violeta** marca la dirección. Esa dirección queda fija (con un error aleatorio) y dispara aunque te muevas: apártate o esquiva.
- A veces esquiva los proyectiles que ve venir (bolas de fuego o esquirlas) y, de vez en cuando, lanza el sello donde te vio.
- El muro de hielo no le impide verte: si te escondes detrás, dispara contra el muro y lo derrite.

**Ajustar al rival:** **Magic Wars → Ajustes del rival** (`Assets/MagicWars/Resources/DuelAISettings.asset`), o selecciona «Rival de fuego (IA)» durante el juego (componente *Duel AI*, que también muestra la dificultad elegida y los valores con los que decide). Los cambios se aplican al momento y se guardan. La tabla es el nivel **Normal**; Fácil y Difícil se calculan a partir de ella (ver «Ajustes»).

| Ajuste | Qué hace | Por defecto (Normal) |
|---|---|---|
| Velocidad | Fracción de la velocidad máxima común (nunca la supera) | 0,85 |
| Distancia preferida | Metros a los que intenta mantenerse | 6 |
| Intervalo de ataque | Segundos medios entre ataques | 1,2 |
| Aviso de disparo | Duración del aviso antes de disparar | 0,4 s |
| Error de puntería | Error máximo en grados (precisión) | 8° |
| Tiempo de reacción | Retraso con el que te percibe | 0,25 s |
| Probabilidad de esquiva | Al ver venir un proyectil | 0,35 |
| Usar sello / Probabilidad de sello | Si usa el sello y con qué frecuencia | sí / 0,35 |

## Ajustar fuego, hielo y agua

(Viento, Rayo, Tierra, Naturaleza, Sombra y los hechizos nuevos de cada clase: ver la tabla de «Los cuarenta hechizos».) **Magic Wars → Ajustes de los elementos** abre `Assets/MagicWars/Resources/ElementSettings.asset`. También aparecen dentro del componente *Fire Spells*, *Ice Spells* o *Water Spells* de cada mago durante el juego. Del **agua** puedes cambiar daño, velocidad, recarga, alcance y **empuje** del pulso; **radio, duración máxima, recarga y alcance** del charco; el **agarre sobre el hielo** y cuánto frena un empuje sobre el hielo. Puedes cambiar daño, velocidad y recarga de cada disparo; daño, radio, aviso, recarga y alcance del sello; ralentización (fuerza, duración y tope); vida, duración, recarga, alcance, aviso y medidas del muro; y los multiplicadores del fuego y del hielo contra el muro. Los valores de las tablas de arriba son los iniciales.

## Duelo local y mandos

En el menú elige **3 · Duelo local**. La sala empieza con **J1 en teclado y ratón**. J2 pulsa **A / Cruz** en su mando para unirse. Cada jugador elige su clase y su trío de hechizos con su dispositivo y **confirma por separado**: J1 con teclado usa **A / D** (clase), **Tab** (botón), **Z / C** (hechizo), **H** (recomendado) y **Enter** (confirmar); con mando, **cruceta ◄ ►** (clase), **cruceta ▲ ▼** (botón), **stick derecho ◄ ►** (hechizo), **Y** (recomendado) y **A / Start** (confirmar; otra vez para cancelar). El duelo empieza cuando los dos han confirmado; cambiar algo después quita la confirmación de ese jugador.

Para usar **dos mandos**, cambia la combinación con **X en el teclado**, **X / Cuadrado en un mando**, o el botón de la sala. Cada persona pulsa **A / Cruz** en su propio mando: el primero es J1, el segundo J2. Un tercer mando no controla a nadie. La combinación se cambia antes de iniciar la partida.

Los mandos también funcionan en entrenamiento y contra la IA: usa la cruceta para elegir el modo y **A / Cruz** para confirmarlo; ese mismo mando elige el elemento y queda asignado al mago. Elegir con teclado o ratón mantiene los controles de teclado y ratón.

En el duelo local **J1 es naranja y J2 violeta** (anillo a los pies, etiqueta «JUGADOR 1/2», barra y panel), aunque los dos elijan el mismo elemento. Con dos magos de hielo, además, J1 tiene túnica azul clara y cinturón dorado, y J2 túnica azul lavanda y cinturón violeta. Cada uno tiene vida y recargas propias, las mismas reglas de combate y un marcador de rondas. No hay IA ni conexión por internet en este modo.

Si se desconecta un mando asignado, el juego se pausa. Reconecta el mismo o pulsa **A / Cruz** en otro mando para sustituirlo. Luego pulsa **Start / Options** o **Esc** para continuar. Volver al menú permite cambiar la combinación de controles.

## Batalla de magos (2 a 6)

**Cómo iniciar una batalla de seis:** en el menú pulsa **4** (o cruceta hasta «4 · Batalla de magos» y **A**). En la sala, quien juegue con teclado y ratón pulsa **Espacio**; cada persona con mando pulsa **A / Cruz** en el suyo. Completa hasta seis lugares con bots (**B** en el teclado, **X** en un mando o «+ Bot» en un lugar libre). Cada persona elige su elemento con su dispositivo y cualquiera puede cambiar el de los bots. Pulsa **Enter** o **Start**.

Por ejemplo, tú solo contra cinco bots, con agua: **4**, **Espacio**, **D D** (agua), **B B B B B**, **Enter**.

| En la sala | Teclado y ratón | Mando |
|---|---|---|
| Unirse | Espacio (o el botón «Unirse con teclado») | A / Cruz |
| Tu clase | A / D o ← / → (o clic en ◄ CLASE ► de tu lugar) | Cruceta ◄ ► |
| Tus tres hechizos | **Tab** (botón que editas) y **Z / C** (su hechizo); **H** vuelve al trío recomendado; o clic izquierdo / derecho en un hueco de tu lugar (hechizo siguiente / anterior) | Stick derecho ▲ ▼ (botón) y ◄ ► (hechizo) si no hay un bot elegido; **Y** trío recomendado |
| Hechizos del bot elegido | **J** (botón) y **N** (hechizo), o clic en sus huecos | Stick derecho ▲ ▼ / ◄ ► con el bot elegido |
| Añadir bot | B (o «+ Bot» en un lugar libre, o «Añadir bot») | X / Cuadrado |
| Elegir un participante (persona o bot) | ↑ / ↓ (o clic en su lugar) | Cruceta ▲ ▼ |
| Clase del bot elegido | Q / E (o clic en sus clases) | LB / RB |
| Quitar el bot elegido | Supr o X (o «✕ Quitar») | Y / Triángulo (con un bot elegido) |
| Dejar tu lugar | Retroceso (o «✕ Salir») | B / Círculo |
| Partida rápida o Copa | F (o los botones de arriba) | Select / View |
| Meta de la copa (2, 3 o 5) | V (o los botones 2 · 3 · 5) | L3 (pulsar el stick izquierdo) |
| Individual o por equipos | T (o INDIVIDUAL · EQUIPOS) | RT |
| Repartir equilibrado | R (o «REPARTIR EQUILIBRADO») | R3 (pulsar el stick derecho) |
| Cambiar de equipo al elegido (o a ti si no hay nadie elegido) | G (o clic en su emblema ▲ / ■) | LT |
| Comenzar | Enter (o «Comenzar» / «Empezar la copa») | Start / Options |
| Volver al menú | Esc | B en un mando sin lugar, si no hay nadie unido |

- **Lugares**: seis, contando personas y bots juntos. Solo una persona puede usar teclado y ratón; cada una de las demás, su propio mando (un mando nunca ocupa dos lugares). Se puede jugar solo con mandos: seis mandos, o teclado y ratón más cinco mandos. Un séptimo participante, un bot más o un segundo teclado no entran: la sala lo avisa.
- **Para empezar** hace falta al menos una persona y un rival (otra persona o un bot). La sala dice qué falta.
- **Combate**: todos contra todos, cada mago en su propio bando. Charcos, muros, sellos y disparos funcionan igual entre cualquier combinación de elementos y jugadores (el charco de J3 lo puede congelar J5 y aprovecharlo cualquiera). Los seis puntos de inicio están repartidos por la arena; con dos participantes empiezan enfrentados (sur y norte).
- **Bots**: usan la misma IA del duelo, con la dificultad de **Ajustes**. Cada uno elige objetivo entre los rivales vivos (el que tiene más cerca y a la vista, con algo de preferencia por el que ya ataca), cambia cuando ese cae y lo revisa cada pocos segundos; también se atacan entre ellos. El de hielo pone el muro a medio camino, como cobertura. Mismas recargas, vida y daño que las personas.
- **Identificar tu mago**: J1 **naranja**, J2 **violeta**, J3 **verde**, J4 **amarillo**, J5 **cian** y J6 **rosa**. El color está en el anillo a los pies, el cinturón, una **banda en el sombrero**, la etiqueta «▼ J3» (los bots, «▼ J3 · BOT») y la barra de vida sobre la cabeza; arriba de la pantalla hay un panel por participante con su vida en número, elemento, victorias y estado. Así se distinguen aunque los seis elijan el mismo elemento. La cámara muestra la arena entera.
- **Rondas**: tras la cuenta atrás empieza el combate. Quien cae queda eliminado y espera; los demás siguen. Si caes con teclado y ratón, un aviso arriba te dice tu puesto y cuántos quedan, sin tapar la pelea. Gana el último mago en pie. Si los últimos caen a la vez (con menos de 0,15 s de diferencia, por ejemplo por la misma explosión), es **empate** y nadie suma victoria.
- **Revancha** (Enter, R, A en un mando o el botón): mismos jugadores, bots, elementos, mandos y marcador. **R** durante el combate repite la ronda. **M** (o Select en pausa) vuelve al menú; al volver a la sala, siguen todos.
- **Al terminar una ronda**: «Revancha» o «Siguiente ronda» (Enter, R o A) y **«Volver a la sala»** (Retroceso o B en un mando), que conserva participantes, equipos y formato.
- **Mando desconectado en plena ronda**: el juego se detiene y dice de quién es. Al reconectar el mismo mando, vuelve a controlar al mismo mago; también puedes pulsar **A** en un mando sin lugar para sustituirlo. Luego **Start** o **Esc** para continuar. En la sala, un mando desconectado deja su lugar libre.

## Copa de la Academia y equipos

**Tu primera copa 3 contra 3 (tú con agua y dos bots contra tres bots, a dos victorias):** **4**, **Espacio**, **D D**, **B B B B B**, **F** (copa), **V** (meta 5) y **V** otra vez (meta 2), **T** (equipos: el reparto equilibrado te deja con dos bots contra tres), **Enter**.

- **Formato**: en la sala, **partida rápida** (rondas sueltas con revancha) o **Copa de la Academia**. La meta de la copa es 2, 3 o 5 victorias; empieza en 3.
- **Copa**: cada ronda ganada suma un punto al mago (individual) o a su equipo. Al terminar cada ronda se ve quién ganó, el marcador y cuántas victorias le faltan a cada uno. Un **empate repite la ronda** (mismo número, «repetición») sin dar puntos. Quien llega a la meta es **campeón**: entonces puedes elegir **«Otra copa»** con el mismo grupo (marcador a cero, ronda 1) o **«Volver a la sala»**. Durante la ronda, un marcador pequeño de la copa queda al lado de la arena (o en la franja de abajo si la ventana es más estrecha), sin tapar la zona de juego.
- **Equipos**: dos equipos, **▲ TRIÁNGULO** (empieza al sur) y **■ CUADRADO** (al norte), con 2 a 6 participantes, personas y bots en cualquier combinación (al menos una persona, y nadie en un equipo vacío). Al activar los equipos se reparte de forma equilibrada: las personas se alternan entre equipos y los bots completan el más pequeño; con seis queda un 3 contra 3. Después puedes cambiar a cualquiera de equipo. La sala muestra el emblema de cada lugar y, debajo, la lista de aliados de cada equipo.
- **Combate por equipos**: los hechizos directos no afectan a los aliados (bola de fuego, esquirla, pulso de agua con su empuje y sello: los disparos atraviesan a los aliados y el sello no los daña). El terreno es de todos: cualquiera resbala en el hielo, se cubre tras un muro (que frena los disparos de todos, también los de su equipo) o aprovecha un charco. Los bots solo eligen enemigos vivos. Si caes, la ronda sigue mientras tu equipo tenga alguien en pie; el aviso te dice cuántos aliados quedan. Si los dos últimos equipos caen con menos de 0,15 s de diferencia, es empate.
- **Reconocer a cada uno**: se conservan J1–J6 y sus colores. Además cada mago tiene bajo los pies el **emblema de su equipo con forma** (contorno de triángulo o de cuadrado, que no depende del color), «▲ J3» o «■ J3» en la etiqueta sobre la cabeza y en su panel; los paneles de arriba se agrupan por equipos (▲ a la izquierda, ■ a la derecha) y tu panel dice «TÚ».

## Arenas: Patio de las Brasas y Claustro de las Fuentes

Las dos arenas miden lo mismo (23 × 19 m) y se ven enteras con la misma cámara. En los modos de una persona y en el duelo local se juega en el Patio; en la Batalla de magos se elige en la sala.

- **Patio de las Brasas** (la de siempre): cuatro columnas con base dorada en el centro y braseros en las esquinas.
- **Claustro de las Fuentes**: piedra clara y azul.
  - **Fuente central baja**: no se puede cruzar, pero los disparos pasan por encima; solo el **surtidor** del centro los frena. Su agua es oscura, verdosa y con ondas lentas y un chorro, distinta del charco jugable (azul vivo, a ras de suelo).
  - **Dos arcadas** (paredes altas) separan el centro de **dos rutas laterales**. A cada lado hay un **pilar** en mitad de la ruta, **pilares de puerta** en los accesos y, delante de cada salida, un **pilar central**.
  - **Jardineras bajas** (azules con seto): bloquean el paso, no los disparos.
  - **Qué es cada cosa**: lo claro con remate azul es alto y bloquea paso y disparos; lo azul es bajo y solo bloquea el paso. El charco no se puede colocar sobre la fuente ni sobre un obstáculo (la vista previa se pone roja); el muro de hielo tampoco (silueta roja, «No cabe»).
  - **Para cada clase**:
    - **Hielo**: los pasos entre la fuente y las arcadas (2,9 m) y los accesos a las rutas se pueden cerrar con un muro, pero siempre queda otro camino.
    - **Agua**: los pilares aislados dejan ángulos para sacar a alguien de su cobertura con un empujón.
    - **Fuego**: las rutas laterales y la fuente dejan líneas de tiro largas que el rival rompe moviéndose tras un pilar o una arcada.
- **En la sala**: panel **ARENA** a la derecha, con los dos mapas (clic, **M** o **LB** en un mando sin un bot elegido), su **vista previa** desde arriba (obstáculos altos, bajos y puntos de inicio) y, en la copa, **ALTERNAR ARENAS** (clic, **K** o **RB** sin un bot elegido).
- **Copa con arenas alternas**: empieza en la arena elegida. Cada ronda decidida pasa a la otra y un empate repite la misma. La arena se anuncia en la cuenta atrás y en el resultado («Siguiente arena: …» o «Se repite en …»). Marcador, equipos, clases, hechizos y dispositivos se conservan; al cambiar de mapa no queda nada de la ronda anterior (muros, charcos, sellos ni proyectiles). «Otra copa» vuelve a la arena elegida.
- **Bots**: cuando el camino recto está cortado (la fuente, una jardinera, un muro de hielo) o no ven al rival, siguen una ruta calculada sobre una rejilla de 0,5 m. Si un muro de hielo cierra un paso, buscan otro.

## Código

En `Assets/MagicWars/Scripts`:

- `Wizard.cs`: **reglas comunes** del mago (movimiento, esquiva, vida, daño, bandos, ralentización, recargas). No sabe quién lo controla ni qué elemento es.
- `SpellBook.cs`: los quince hechizos (nombre, forma de apuntar, descripción, recarga, alcance) y las parejas equipables. `SpellKit.cs`: base de las habilidades de una clase (pareja equipada, botones, alcance del puntero). `FireSpells.cs` (bola, sello, abanico), `IceSpells.cs` (esquirla, muro, armadura), `WaterSpells.cs` (pulso, charco, corriente) y `WindSpells.cs` (Viento: cuchilla, paso, remolino; y Rayo: chispa, descarga, baliza).
- `SpellEffects.cs`: cuchilla de aire, remolino, corriente de retorno, baliza de tormenta, descarga en cadena y su rayo visible, y la limpieza común entre rondas.
- `WaterPuddle.cs`: el charco (agua, hielo, deshielo, duración máxima, sellos apagados). El empuje y el agarre sobre el hielo están en `Wizard.cs`.
- `ElementSettings.cs`: valores de fuego y hielo editables en el Inspector.
- `IceWall.cs`: el muro de hielo (colocación, aviso, vida, duración, derretido).
- `MagicProjectile.cs`: bola de fuego, esquirla, pulso de agua, disparo de centinela y sello de brasas (que el agua puede apagar). `Combat.cs`: bandos, aspecto de cada mago y regla de impacto (el fuego multiplica su daño contra el muro).
- `PlayerWizardInput.cs` y `LocalPlayers.cs`: control humano (teclado, ratón y mandos asignados).
- `ArenaMaps.cs`: las dos arenas (obstáculos altos y bajos, puntos de inicio, construcción, agua de la fuente); `ArenaNav.cs`: rejilla de navegación y caminos de los bots.
- `BattleRoster.cs`: sala de la Batalla de magos (seis lugares, teclado único, mandos, bots, colores J1–J6, puntos de inicio, formato y meta de la copa, equipos y reparto equilibrado).
- `DuelAI.cs` y `DuelAISettings.cs`: control de la computadora y sus ajustes. Los bots usan los dos hechizos que llevan equipados: el de disparo con aviso y el otro según la situación (sello, charco o baliza donde vio al rival; muro a medio camino; corriente hacia un charco o para sacar de una cobertura; remolino o armadura ante un disparo; paso de vendaval para apartarse; descarga cuando hay dos enemigos juntos) y salen de las zonas de aviso enemigas.
- `DuelMatch.cs`: rondas del duelo y de la batalla (cuenta atrás, combate, eliminados, último en pie o último equipo, empate, marcador, copa con meta, repetición tras empate, campeón y otra copa; limpia proyectiles, sellos, muros y charcos).
- `ArenaWorld.cs`: construcción de la arena y de cada mago según su elemento. `ArenaSession.cs`: menú, elección de elemento, sala local, ajustes, pausa y reinicio. `ArenaHud.cs`: interfaz.
- `Drills.cs`: Grimorio y Pruebas de la Academia (fichas de cada hechizo y cómo responderle, situaciones reutilizables, los ocho desafíos, su detección de victoria y fallo con pistas y el progreso guardado). `ArenaSession.Drills.cs` y `ArenaHud.Drills.cs`: sus pantallas y controles. `GameIcons.cs`: iconos propios de clases, hechizos y avisos. `ArenaHud.Lobby.cs`: sala de la batalla compacta para ventanas pequeñas.
- `GameSettings.cs`: ajustes del jugador (volumen, temblor, dificultad), su guardado y «Restaurar».
- `PracticeTarget.cs`, `ArenaCamera.cs`, `Fx.cs`, `ArenaAudio.cs`, `ArenaAssets.cs`: muñecos, cámara, efectos, sonidos provisionales y materiales guardados.
- `Testing/AutoPilot.cs`, `Testing/LocalAutoPilot.cs`, `Testing/BattleAutoPilot.cs` y `Testing/SettingsAutoPilot.cs`: pruebas automáticas que juegan solas (solo se activan al pedirlas).
- `Herramientas/probar-ajustes-exe.ps1` (fuera de `Assets`): prueba de guardado de los ajustes en el ejecutable.

## Exportar el juego

**Magic Wars → Exportar ejecutable de Windows** genera `Builds/Windows/MagicWars.exe` (necesita la carpeta `MagicWars_Data` y los demás archivos que la acompañan: copia la carpeta `Builds/Windows` entera si lo mueves). Antes guarda los materiales como archivos (**Magic Wars → Generar recursos del prototipo**), porque sin ellos el ejecutable podría quedarse sin shaders. La exportación configura una ventana redimensionable de 1280×720 en *Player Settings*.

## Comprobaciones automáticas

- **Magic Wars → Validar y preparar prototipo**: genera los recursos, recrea la escena y comprueba 143 reglas: daño, coberturas, esquiva y sellos de ambos bandos, recargas iguales, combate desactivado, reinicios sin duplicados y, del hielo, daño y ralentización (sin acumularse y con recuperación), colocación del muro (columnas, braseros, muñecos, personajes, fuera de la arena, otros muros), bloqueo de movimiento, proyectiles y sello, derretido por fuego frente a hielo, duración, muro bloqueado si alguien entra en el aviso, combinaciones de elementos en el duelo local y, de los ajustes, límites, guardado, «Restaurar», valores de cada dificultad y mismo daño y recargas para los dos magos en Fácil y Difícil; y, del agua, daño y empuje del pulso (en campo abierto y detenido por columna, muro de hielo y borde de la arena), charco donde se apunta, congelado por esquirla, peor arranque, frenado y giro sobre el hielo y recuperación al salir, empuje más largo sobre hielo, deshielo por fuego y por sello, duración máxima, sello apagado (y no si solo toca el borde), limpieza al terminar o reiniciar la ronda y combinaciones con agua en el duelo local. Guarda capturas del encuadre en `PrototypeChecks` (también `arena-agua-terreno-1280x720.png`: agua, hielo y muro uno al lado del otro).
- **Magic Wars → Prueba automática en Play**: juega sola en el editor con teclado y ratón simulados (entrenamiento y duelo con fuego, duelo y entrenamiento con hielo, pausa, menú, victoria, derrota, revanchas; ajustes desde el menú y la pausa, temblor al 0 % y al 50 %, cómo juega el rival en Fácil y en Difícil; y el agua: entrenamiento, vista previa con ratón, congelar, resbalar, deshielar, duración máxima, sello apagado a tiempo y tarde, duelo contra la IA con empujones, pausa y R sin charcos). Informe en `PrototypeChecks/editor/informe.txt`.
- **Magic Wars → Prueba de duelo local en Play**: mandos virtuales; elección de elemento con cada dispositivo, combate fuego contra hielo, muro con LT, pausas, desconexión, reconexión, revancha, dos mandos con el mismo elemento, elección con mando en el modo de una persona, ajustes solo con mando (menú y pausa) y **la ronda de agua contra hielo**: J1 pone el charco entre dos columnas, J2 lo congela con RT, J1 empuja a J2 al hielo, J2 arranca despacio y recupera el control al salir, J1 también resbala en su propio charco, y reinicio y revancha sin charcos; además, la vista previa del charco con el stick derecho y LT. Informe en `PrototypeChecks/local/informe.txt`.
- **Magic Wars → Prueba de la batalla de magos en Play**: un teclado, un segundo teclado, un ratón y siete mandos virtuales. (1) Teclado y ratón con agua + cinco bots: unirse, elegir agua, segundo teclado rechazado, séptimo participante rechazado, cambiar y quitar bots, puntos de inicio separados, indicadores en pantalla, J1 cae primero, la pelea entre bots sigue hasta el último en pie, y revancha con los mismos seis y el marcador. (2) Dos participantes (mando + bot): reglas para empezar, victoria y revancha con el mando. (3) Teclado y ratón + cinco mandos: cada dispositivo elige su elemento y mueve y dispara solo con su mago; eliminados que esperan y empate cuando los dos últimos caen por la misma explosión. (4) Seis mandos, todos de agua: se distinguen los seis, interacciones entre bandos (congelar, deshielar, apagar un sello, muro, empujón), desconectar y reconectar el mando de J4 en plena ronda (vuelve al mismo mago), sustituirlo con otro mando, y revancha. Informe en `PrototypeChecks/batalla/informe.txt`.
- **Magic Wars → Prueba de la Copa de la Academia en Play**: (1) tu primera copa (teclado y ratón con agua, dos bots aliados contra tres, meta 2) desde el menú hasta el campeón, con una ronda en la que caes primero y tus aliados siguen, un empate que repite la ronda sin puntos, limpieza de la arena entre rondas, otra copa con el marcador a cero y vuelta a la sala; (2) copa con teclado, dos mandos y tres bots: formato, meta, equipos, cambios de equipo y reparto con el mando, desconexión y reconexión durante la copa, y copa individual hasta el campeón; (3) seis mandos de agua en 3 contra 3: emblemas, hechizos que respetan a los aliados (daño, ralentización, empuje y sello), terreno compartido, muro que cubre a todos y empate. Informe en `PrototypeChecks/copa/informe.txt`.
- **Magic Wars → Prueba de las arenas en Play**: elegir arena y alternarlas (teclado y mando); puntos de inicio con 2 y 6 participantes (individual y equipos) en las dos arenas: separados, en suelo libre y con camino a todos; un bot que rodea la fuente por el oeste y por el este, y que con un muro de hielo cerrando el paso oeste llega por el otro lado; ángulos del Claustro (línea de fuego que corta un pilar, empujón que saca de la cobertura); copa con arenas alternas (Patio → Claustro → Claustro tras empate → Patio, cada mapa limpio y los mismos magos); y una ronda observada en el Claustro con estadísticas de fuego, hielo, agua y navegación. Informe en `PrototypeChecks/arenas/informe.txt` (`-magicwars-maptest` en el ejecutable).
- **Magic Wars → Prueba de los hechizos en Play**: equipar con teclado y con mando; dos personas de Viento con parejas distintas (ronda y revancha, botones y recargas independientes); situaciones preparadas de los nueve hechizos nuevos (abanico con un impacto por rival, armadura que absorbe y se rompe o caduca, corriente hacia un punto, hacia un charco y detenida por una columna, cuchilla de ida y vuelta, paso lateral detenido por un obstáculo, remolino que desvía un disparo rival y no uno propio, chispa, descarga que salta o que corta una columna, baliza con aviso, el abanico derritiendo un muro) y limpieza al reiniciar; reglas de aliados; decisiones de los bots en situaciones preparadas (remolino ante un disparo, descarga con dos enemigos juntos); dos rondas reales con las cinco clases (decisiones observadas y capturas de las dos arenas); y la copa con Viento y Rayo (búmeran, desvío, cadena cortada por una columna, limpieza entre arenas, reconexión de mando, empate, campeón y otra copa). Con los tríos: el tercer botón (E y RB), la esquiva con los tres hechizos recargando, la pausa con los tres hechizos y la revancha que conserva los tríos. Informe en `PrototypeChecks/hechizos/informe.txt` (`-magicwars-spelltest`). En el editor por lotes la interfaz no se dibuja: allí la visibilidad se comprueba con la cámara y los paneles solo en el ejecutable.
- **Magic Wars → Prueba del catálogo de 40 hechizos en Play**: para cada clase y cada uno de sus cinco hechizos: equiparlo en uno de los tres botones, lanzarlo, comprobar su efecto característico (con aliados que no reciben daño, columnas que cortan la falla o devuelven el guijarro, el límite de la arena y la cobertura del pilar), comprobar que no se puede repetir mientras recarga y volver a lanzarlo tras la recarga con el mismo efecto; después, el fin de ronda sin zonas, flores, vainas, señuelos, muros ni estados; y una copa 3 contra 3 con Tierra, Naturaleza y Sombra en arenas alternas, anotando qué hechizos usan los bots. Informe en `PrototypeChecks/catalogo/informe.txt` (`-magicwars-catalogtest -magicwars-catalog-out <carpeta>` en el ejecutable).
- **Magic Wars → Prueba del Grimorio y la Academia en Play**: la sala de la batalla llena (seis participantes, hechizos de nombre largo); los 40 hechizos desde el Grimorio (Probar carga el hechizo correcto en su situación, se lanza con clic, R repite y Retroceso vuelve con la misma selección); el Grimorio y la Academia con mando (cruceta, LB / RB, A, Y, B, Start); las ocho pruebas con un fallo y su pista, reintento, pausa, victoria y paso a la siguiente; el progreso guardado; y que el equipo de los jugadores se conserva entre dos partidas con una visita al Grimorio. Informe en `PrototypeChecks/grimorio/informe.txt` (`-magicwars-drilltest -magicwars-drill-out <carpeta>`; con `-magicwars-drill-keep` conserva el progreso y con `-magicwars-drill-phase reabrir` comprueba al volver a abrir el ejecutable que sigue guardado y lo borra).
- **Prueba de duelo local** (ampliada): además, dos duelos completos con tríos: teclado + mando (los dos de Tierra, tríos distintos elegidos y confirmados por separado, tres lanzamientos cada uno, esquiva con los tres recargando y revancha con los mismos tríos) y dos mandos (los dos de Sombra, igual, con desconexión y reconexión del mando de J2).
- **Ejecutable**: `MagicWars.exe -magicwars-autotest -magicwars-out <carpeta>` juega solo, guarda capturas con la interfaz, mide la salida de audio y escribe `build-…-informe.txt`. Añade `-magicwars-quick` para una prueba corta. `MagicWars.exe -magicwars-localtest -magicwars-local-out <carpeta>` hace la prueba local y `MagicWars.exe -magicwars-battletest -magicwars-battle-out <carpeta>` la de la batalla y `MagicWars.exe -magicwars-cuptest -magicwars-cup-out <carpeta>` la de la copa. No toques el ratón ni el teclado mientras se ejecuta.
- **Ajustes guardados en el ejecutable**: en PowerShell, desde la carpeta del proyecto, `.\Herramientas\probar-ajustes-exe.ps1`. Abre el juego tres veces: cambia los ajustes (teclado, mando virtual y un clic de ratón real enviado a la ventana) y sale por el menú; al reabrir comprueba que siguen igual y que se aplican (volumen, rival en Difícil, cámara quieta) y restaura con un clic; al abrir por tercera vez comprueba los originales y borra su perfil de prueba. Informes y capturas en `PrototypeChecks/ejecutable/ajustes/`; `registro.txt` muestra lo que quedó en el registro de Windows tras cada arranque.

Desde la línea de comandos (con el proyecto cerrado en el editor):

```
Unity.exe -batchmode -projectPath <ruta> -executeMethod MagicWars.Editor.PrototypeSetup.ValidateAndPrepare
Unity.exe -batchmode -projectPath <ruta> -executeMethod MagicWars.Editor.PlayModeSmokeTest.Run
Unity.exe -batchmode -projectPath <ruta> -executeMethod MagicWars.Editor.LocalPlaySmokeTest.Run
Unity.exe -batchmode -projectPath <ruta> -executeMethod MagicWars.Editor.BattlePlaySmokeTest.Run
Unity.exe -batchmode -projectPath <ruta> -executeMethod MagicWars.Editor.CupPlaySmokeTest.Run
Unity.exe -batchmode -projectPath <ruta> -executeMethod MagicWars.Editor.MapPlaySmokeTest.Run
Unity.exe -batchmode -projectPath <ruta> -executeMethod MagicWars.Editor.SpellPlaySmokeTest.Run
Unity.exe -batchmode -projectPath <ruta> -executeMethod MagicWars.Editor.CatalogPlaySmokeTest.Run
Unity.exe -batchmode -projectPath <ruta> -executeMethod MagicWars.Editor.DrillPlaySmokeTest.Run
Unity.exe -batchmode -projectPath <ruta> -executeMethod MagicWars.Editor.BuildTools.BuildWindows
```

**Ruta del proyecto corta.** Si la carpeta del proyecto tiene una ruta muy larga, Unity no puede importar un archivo de su paquete de gráficos y escribe: «Host type is not matching any asset type at Path Packages/com.unity.render-pipelines.core/Editor/Lighting/ProbeVolume/RenderingLayerMask/TraceRenderingLayerMask.urtshader.». La causa es el límite de 260 caracteres de Windows: la ruta completa de ese archivo dentro de `Library\PackageCache` mide unos 147 caracteres más la ruta del proyecto. En `C:\Users\Manuel_Rosado\MagicWars` mide unos 180 y no pasa nada. Ese archivo solo sirve para calcular iluminación en el editor (sondas de luz) y no entra en el ejecutable: no cambia la imagen del juego. Si alguna vez aparece, mueve el proyecto a una carpeta más corta. La prueba en Play lo cuenta como error y añade esta pista.

## Recuperar una versión (Git)

El proyecto es un repositorio Git local (rama `main`). Guarda `Assets` con sus `.meta`, `Packages`, `ProjectSettings`, esta guía y `Herramientas`. No guarda lo que Unity o las pruebas regeneran: `Library`, `Temp`, `Logs`, `UserSettings`, `Builds`, `PrototypeChecks` ni `Copias de seguridad`.

| Etiqueta | Qué contiene |
|---|---|
| `etapa3-fuego-hielo` | Fuego y hielo listos, antes de los ajustes |
| `etapa3b-ajustes` | Fuego, hielo y ajustes |
| `etapa4-agua` | Fuego, hielo, agua y ajustes |
| `etapa5-batalla` | Batalla de magos de 2 a 6 con personas y bots |
| `antes-etapa6-copa` | Punto de recuperación justo antes de la copa (igual que `etapa5-batalla`) |
| `etapa6-copa` | Copa de la Academia y equipos |
| `antes-etapa7` | Punto de recuperación antes de las arenas (igual que `etapa6-copa`) |
| `etapa7-arenas` | Claustro de las Fuentes y copas con arenas alternas |
| `etapa8-hechizos` | Cinco clases (Viento y Rayo nuevas) y quince hechizos equipables |
| `antes-40-hechizos` | Punto de recuperación antes de los tríos (igual que el último commit de la etapa 8) |
| `40-hechizos` | Ocho clases, cuarenta hechizos, tres hechizos equipados y esquiva independiente |
| `grimorio-academia` | Esta versión: Grimorio, Pruebas de la Academia, iconos propios y sala de la batalla compacta |

Con Unity cerrado, para ver el historial: `git log --oneline --decorate`. Para recuperar una versión en otra carpeta sin tocar la actual: `git clone --branch etapa3-fuego-hielo C:\Users\Manuel_Rosado\MagicWars C:\Users\Manuel_Rosado\MagicWars-etapa3` y ábrela con Unity Hub (la primera vez tarda unos minutos en importar).

## Prueba personal de cinco minutos

Abre `MagicWars.exe`. En **7 · Ajustes** deja el volumen al 100 % y la dificultad en Normal (el temblor, como prefieras). Usa auriculares o altavoces a un volumen cómodo.

1. **¿Oyes a tiempo el aviso de un ataque? (2 min)** **2 · Duelo de práctica**, elige fuego. Durante un minuto **mira solo a tu mago, no al rival**, y esquiva (Espacio o A) en cuanto oigas la carga. Cuenta las bolas que te alcanzan. Luego **Esc → O → Dificultad: Difícil** (el aviso baja de 0,4 a 0,3 s), vuelve y repite otro minuto. Anota si la carga se distingue entre los demás sonidos y si te da tiempo a esquivar al oírla en cada dificultad.
2. **¿Apuntas el muro cómodamente con mando? (1,5 min)** Con el mando: cruceta hasta **1 · Arena de entrenamiento**, **A**, cruceta ► (hielo), **A**. Coloca seis muros con **LT**: dos lejos (stick derecho a fondo), dos cerca (stick derecho a medias) y dos pegados a una columna (la silueta debe ponerse roja: «No cabe»). La recarga es de 7 s. Anota si el muro sale donde querías a la primera, si la silueta azul o roja se lee bien y si la distancia con el stick a medias es cómoda.
3. **¿La ralentización te deja margen para responder? (1,5 min)** **3 · Duelo local**: tú J1 con teclado y ratón y fuego; otra persona J2 con mando y hielo, disparando esquirlas con **RT**. Si estás solo, deja el mando de J2 en la mesa: al empezar la ronda apunta hacia ti; pulsa **RT** con una mano y reacciona con el teclado sin moverte antes. Cuando veas «LENTO», intenta salir de la línea de tiro, esquivar (la esquiva no se frena) o devolver el golpe. Anota si te da tiempo a reaccionar, si 1,5 s se hace largo o corto y si el 40 % se nota demasiado o poco.

Los valores de los hechizos no cambian hasta tener estas impresiones.

La sensación de los sticks, la compatibilidad de mandos físicos y el sonido necesitan una prueba personal (ver arriba). Esta versión incluye entrenamiento, duelo contra la computadora con tres dificultades, duelo local y Batalla de magos de 2 a 6 (personas y bots; partida rápida o Copa de la Academia; individual o por equipos) con magos de fuego, hielo y agua, y ajustes guardados, con formas, materiales y sonidos provisionales. El rival del duelo de práctica solo juega con fuego; los bots de la batalla usan el elemento que les elijas. Ninguno aprovecha el terreno a propósito. Nuevos mapas y la conexión por internet quedan para etapas siguientes.
