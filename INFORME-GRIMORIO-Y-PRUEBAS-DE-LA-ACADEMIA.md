# Grimorio y Pruebas de la Academia

## Empieza aquí (menos de tres minutos)

1. **Abre el juego**: `C:\Users\Manuel_Rosado\MagicWars\Builds\Windows\MagicWars.exe`.
2. **Refleja tu primer disparo con Hielo** (1 minuto):
   - En el menú pulsa **6** (Pruebas de la Academia) y después **2** (Hielo · «Espejo de vuelta»).
   - No te muevas. El centinela de enfrente dispara a los 2,4 s: antes se ilumina y aparece una **línea roja** hacia ti.
   - En cuanto la veas, pon el ratón en el suelo **dos o tres pasos delante de ti, sobre esa línea**, y pulsa **Q** (o clic derecho).
   - El espejo se levanta, el disparo rebota y vuelve al centinela: **«¡PRUEBA SUPERADA!»**. Si sale «NO ESTA VEZ», lee la pista y pulsa **R**.
3. **Prueba otra clase** (1 minuto):
   - Con el resultado en pantalla, **Enter** te lleva a la siguiente prueba (Agua: pon la Burbuja guardiana al aliado con **Q** apuntando a él cuando el centinela le apunte).
   - O pulsa **Retroceso** para volver a la lista y elige otra con **1 a 8**.
   - Para probar cualquier hechizo suelto: **Esc** → **M** (menú) → **5 · Grimorio** → **← / →** clase, **↑ / ↓** hechizo, **Enter** = Probar. En la arena, **R** repite y **Retroceso** vuelve a la misma ficha.

Con mando: cruceta hasta «Pruebas de la Academia» y **A**, cruceta hasta Hielo y **A**. El espejo va en **LT**: inclina el stick derecho a medias hacia el centinela para ponerlo cerca. **Y** reintenta, **B** vuelve a la lista.

## Qué he construido

### Grimorio (menú → 5)

- **Pantalla**:
  - Pestañas de las ocho clases, cada una con su icono y su nombre.
  - Los cinco hechizos de la clase, con su recarga y su situación.
  - La **ficha** del hechizo resaltado:
    - qué hace;
    - sus datos;
    - con qué botón se lanza en la prueba;
    - cómo puede responder un rival;
    - en qué situación se prueba.
- **Datos de la ficha**: daño, duración, alcance y recarga se leen de `ElementSettings` en el momento de dibujar. Si cambias el balance, la ficha cambia sola, igual que las frases de «cómo responder» que llevan números.
- **Probar**: entra en la arena de entrenamiento con el hechizo en el **botón 1** (clic izquierdo o RT). Los otros dos botones llevan hechizos del trío recomendado de su clase.
- **Situaciones**: cinco reutilizables, una para cada hechizo:

  | Situación | Qué hay |
  |---|---|
  | Ataque | Dos muñecos quietos a 3,3 m entre sí (la descarga puede saltar) y otro que camina al fondo |
  | Defensa | Un centinela que te dispara cada 2,6 s con su línea roja de aviso, y un muñeco |
  | Apoyo | Un aliado herido (90 de vida) y un centinela que le dispara a él |
  | Control del terreno | Dos muñecos que caminan hacia ti y otro que cruza por delante |
  | Duelo | Un mago de fuego de la computadora (para el Señuelo y el Velo de sombras) |

  Por ejemplo, el Espejo de escarcha se prueba en Defensa y la Flor vital en Apoyo.
- **En la arena**:
  - **R / Y** repite la situación desde cero.
  - **Retroceso / B** vuelve a **la misma ficha**, con el foco en el hechizo que probabas.
  - Así comparas los cinco de una clase sin pasar por el menú principal.
- **Equipo temporal**: el que usas en el Grimorio (y en la Academia) va aparte. No toca el trío del entrenamiento, del duelo, del duelo local ni de la sala de la batalla.

### Pruebas de la Academia (menú → 6)

Un desafío por clase. Puedes entrar en cualquiera desde el principio.

- **Objetivo**: cada uno lo dice en una frase, con tus botones reales (teclado o mando).
- **Trío**: te da uno adecuado. El hechizo clave va siempre en el **botón 2** (Q / LT).
- **Detección**: solo se gana con la acción real del combate:

| Clase | Desafío | Gana cuando… | Ejemplo de fallo y su pista |
|---|---|---|---|
| Fuego | Sello en la ruta | la explosión de **tu** sello alcanza al muñeco que camina (su ruta está pintada en el suelo) | sello que estalla sin alcanzarle: «El sello estalla 0.7 s después de ponerlo: colócalo por delante del muñeco…» |
| Hielo | Espejo de vuelta | un disparo del centinela rebota en tu espejo **y le alcanza a él** | te alcanza: «Levanta el Espejo… en cuanto veas la línea roja»; esquivar tampoco cuenta |
| Agua | Burbuja a tiempo | la burbuja **del aliado** para el disparo | «La burbuja fue para ti: apunta a menos de 2.5 m del aliado» o «dura 3 s: lánzala cuando el centinela apunte» |
| Viento | Remolino y contraataque | tu remolino desvía un disparo y, en los 3,5 s de **apertura** («¡ABIERTO!» sobre el centinela), tu Cuchilla le alcanza | «La apertura dura 3.5 s…»; recibir el disparo o esquivarlo también es fallo |
| Rayo | Dos de una descarga | **una sola** descarga alcanza a los dos muñecos (los anillos amarillos se tocan cuando están a distancia de salto) | «Solo alcanzaste a uno: espera a que los anillos amarillos se toquen (menos de 4.5 m…)» |
| Tierra | Pilar de cobertura | el siguiente disparo del tirador **choca con tu pilar** | esquivarlo: «Esquivar no cuenta: el objetivo es que el disparo choque con tu pilar» |
| Naturaleza | Flor que sostiene | el aliado herido (75 de vida) recibe **dos pulsos** de tu flor sin caer | aviso «La flor no llega al aliado…» y, si cae, «Planta la flor a menos de 2.6 m de él…» |
| Sombra | Marca y remate | tu Dardo umbrío golpea al muñeco **marcado** antes de que la marca se apague | «La marca se apagó sin activarse: tras marcar tienes 4 s…» |

- **Al fallar**: aspa, «NO ESTA VEZ», la pista concreta y **reintento inmediato** (R / Y o Enter / A).
- **Al ganar**: marca, «¡PRUEBA SUPERADA!», el recuento guardado y **Siguiente** (Enter / A), Repetir o Lista.
- **Objetivo en la arena**: arriba a la derecha, con la clase (icono + nombre), un icono de diana, el número de intento y el progreso cuando el desafío tiene dos pasos («Paso 2 de 2: ¡marcado!…»).
- **Progreso**:
  - Se guarda al superar cada prueba y sigue ahí al cerrar y volver a abrir el juego.
  - La lista marca cada una como **SUPERADA** (marca) o **PENDIENTE** (anillo vacío).
  - Va en tu perfil normal de PlayerPrefs. Las pruebas automáticas usan otro perfil (`PruebaAcademia` / `PruebaAcademiaExe`) y comprueban que el tuyo no cambia.

Para que se entendieran bien, cambié la colocación y el ritmo de tres ejercicios sin tocar ningún valor de los hechizos:

- **Viento**: el centinela está a 6,6 m, al alcance de la ida de la cuchilla (7 m), para aprovechar la apertura sin moverte.
- **Rayo**: los muñecos entran por los lados, a tiro pero separados, y se juntan delante de ti. Así existe el momento de «demasiado pronto».
- **Fuego**: la ruta del muñeco va pintada en el suelo.

Además, los centinelas de los ejercicios disparan a ritmo fijo aunque haya una cobertura en medio, para que el pilar o el espejo puedan recibir el disparo.

### Interfaz para el sofá

- **Mando y teclado**: todo se recorre con los dos. La tabla de controles está en la guía.
  - En el Grimorio: cruceta, LB / RB, A probar, B volver.
  - En la Academia: cruceta, A empezar, B volver.
  - En la arena: Y repetir, B volver, Start pausa, y A siguiente o reintentar con el resultado en pantalla.
- **Iconos propios** (`GameIcons.cs`): el juego dibuja en código los iconos de las **8 clases**, los **40 hechizos** y 4 avisos (superada, fallo, objetivo y pendiente). Ningún icono depende ya de los símbolos de las fuentes de Windows. Aparecen en el Grimorio, la Academia, la elección de clase (con el icono de la clase delante del nombre), las barras de hechizos, la pausa y la sala.
- **Avisos de clase, objetivo y resultado**: se distinguen por la forma y el texto, no solo por el color.
- **Menú de modos**: ahora tiene ocho opciones (5 Grimorio, 6 Academia, 7 Ajustes, 8 Salir). A 800×600 se dibuja a tamaño real; antes se reducía al 62 %.
- **Sala de la Batalla a 800×600**: nueva versión compacta a tamaño real.
  - Cada fila muestra solo lo importante: jugador (J1–J6 con su color), clase (icono y nombre, con ◄ ►), dispositivo, equipo (▲ TRIÁNGULO / ■ CUADRADO con forma y texto), su trío en iconos y **LISTO** (marca) o **ESPERA** (aspa) si su mando se desconectó.
  - Abajo, el **detalle del trío** con los nombres completos del participante elegido (↓ / ↑ o clic).
  - El panel de la arena conserva su vista previa.
  - Siguen el máximo de seis, un solo teclado, tres hechizos por mago y la esquiva aparte. A 1024×768 o más se ve la sala de siempre.

## Qué verifiqué en el ejecutable

El ejecutable final es el del commit `c347ffc`. Todas las pruebas de esta tabla se hicieron con **esa misma compilación**, y su `Assembly-CSharp.dll` es idéntico al compilado (hash SHA-256 `2DE7D3F5…AD214`).

| Batería del ejecutable | 1280×720 | 800×600 |
|---|---|---|
| **Grimorio y Academia** (nueva, `-magicwars-drilltest`) | PASA (295) | PASA (295) |
| **Volver a abrir el ejecutable**: progreso guardado de la sesión anterior (8 de 8) | PASA (5) | — |
| Hechizos (tríos, tercer botón, esquiva, pausa, copa con Viento y Rayo) | PASA (76) | PASA (76) |
| Catálogo de los 40 hechizos + fin de ronda + copa 3v3 de clases nuevas | PASA (356) | PASA (355)* |
| Arenas | PASA (44) | PASA (44) |
| Batalla de magos | PASA (86) | PASA (86) |
| Copa | PASA (73) | PASA (73) |
| Duelo local (incluye los duelos completos con teclado + mando y con dos mandos) | PASA (95) | PASA (95) |
| Prueba completa (`-magicwars-autotest`) | PASA (86) | — |
| Pruebas rápidas | PASA a 1600×900 y 1024×768 | PASA |
| **Ajustes guardados** (`Herramientas\probar-ajustes-exe.ps1`, tres arranques, sale por «8 · Salir») | PASA en las tres fases | — |

\* A 800×600 la copa de bots del catálogo duró tres rondas en lugar de cuatro, y cada ronda añade una comprobación de limpieza: no falta ninguna prueba. No había mandos físicos conectados: todo lo de mando se hizo con mandos virtuales. Después de todas las pruebas, el registro de Windows no tiene ninguna clave de progreso de la Academia: las de prueba se borraron y la tuya no se ha creado (todavía no has jugado ninguna).

En el **editor** (copia de pruebas `MWPruebas`) pasaron, con el código de `e23b309`:

- la validación;
- la batería del Grimorio y la Academia (268 comprobaciones, sin interfaz dibujada porque el editor por lotes no la dibuja);
- la prueba completa;
- el duelo local.

Los cambios posteriores solo tocan la colocación de textos en pantalla, y se comprobaron en el ejecutable.

**La batería nueva** (`-magicwars-drilltest`) hace lo siguiente:

- **Sala llena**: seis participantes (tú con teclado y cinco bots) con hechizos de nombre largo, por equipos. Comprueba que los seis lugares caben sin taparse y, a 800×600, que cada fila muestra clase, equipo y trío y que el detalle va abajo a todo lo ancho.
- **Los 40 hechizos desde el Grimorio**, con teclado y ratón. Para cada uno:
  - la ficha está en pantalla;
  - **Probar** carga ese hechizo en el botón 1 con su clase y la situación correcta (muñecos, centinela que te apunta a ti o al aliado, mago de la computadora);
  - el clic izquierdo lo lanza de verdad;
  - **Retroceso** vuelve a la ficha con **el mismo hechizo resaltado**;
  - en un hechizo por clase, **R** repite la situación desde cero.
- **Grimorio y Academia con mando virtual**: cruceta, LB / RB, A, Start (pausa), Y (repetir o reintentar) y B (volver con el foco donde estaba).
- **Las ocho pruebas**: en cada una, **un intento que debe fallar** (con su pista comprobada), **R** para el reintento inmediato y **una victoria**, que queda guardada; después **Enter** pasa a la siguiente.
  - **Tierra**: se esquiva el disparo de verdad (no te alcanza) y aun así es fallo: «Esquivar no cuenta».
  - **Hielo**: se pausa con Esc y se comprueba que el centinela no dispara y la prueba sigue abierta.
  - **Naturaleza**: se comprueba el aviso «La flor no llega al aliado» antes del fallo.
- **Progreso**: 8 de 8 releído de PlayerPrefs. Un **segundo arranque del ejecutable** (`-magicwars-drill-phase reabrir`) encuentra las 8 superadas, abre la lista y después borra el perfil de prueba. Tu progreso del perfil normal no cambia.
- **Equipo entre partidas**:
  1. Con tu clase y trío de entrenamiento (Tierra 4-2-0), los de J2 y la sala de seis ya elegidos, el Grimorio y las ocho pruebas no cambian nada.
  2. Una batalla, una visita al Grimorio (un hechizo de Sombra) y otra batalla: los seis magos llevan los mismos tríos.
  3. El entrenamiento normal vuelve con tu Tierra 4-2-0, sin el equipo temporal.
- **Iconos**: los 52 iconos propios tienen dibujo y son distintos entre sí.

## Capturas

Las del ejecutable final están en `C:\Users\Manuel_Rosado\MagicWars\PrototypeChecks\ejecutable\`.

**A 800×600**, en la carpeta `grimorio-800x600\`:

| Qué | Archivo |
|---|---|
| Grimorio | `10-grimorio-fuego.png`, `11-ficha-FrostMirror.png`, `11-ficha-LifeFlower.png`, `11-ficha-ChainLightning.png` |
| Un desafío en marcha | `25-viento-apertura.png` (apertura del Viento con «¡ABIERTO!»), `24-pausa-prueba.png` |
| Resultados | `26-fallo-Earth.png`, `21-fallo-Fire.png`, `32-superada-Ice.png`, `37-superada-Nature.png` |
| La sala llena | `01-sala-llena-6.png`, `02-sala-llena-detalle-bot.png` (detalle del trío de un bot) |
| Otras | `00-menu.png`, `20-academia-lista.png`, `40-academia-completa.png` y las arenas del Grimorio `12-arena-*.png` |

**A 1280×720**: las mismas capturas, en `grimorio-1280x720\`.

## Observaciones de balance para que las pruebes

No he cambiado ningún valor de los 40 hechizos. Esto es lo que vi al montar los ejercicios:

1. **Marca de penumbra y la protección tras un golpe**: después de recibir un golpe, un mago no recibe daño durante 0,5 s. Si rematas en ese medio segundo tras la marca, el remate no hace daño y **no activa la marca** (sigue puesta). La prueba automática espera 0,65 s antes del dardo. Prueba si a ti te pasa al rematar muy rápido; si confunde, se podría hacer que la marca se active aunque el golpe llegue en esa protección.
2. **Flor vital**: cura 8 por pulso, como mucho 40 por flor (5 pulsos). Un disparo de centinela quita 25. En la prueba basta con dos pulsos, pero en un combate real la flor rinde poco. Mira si en una batalla se nota.
3. **Burbuja guardiana**: dura 3 s y recarga 8 s, y hay que lanzarla mirando la línea roja del rival. Si en la prueba de Agua te cuesta acertar el momento, dime si prefieres más duración o un aviso distinto antes de tocar valores.

## Qué queda para probar con personas o con mandos físicos

- **Mandos físicos**: no había ninguno conectado; todo lo de mando se probó con mandos virtuales.
- **Ritmo de cada desafío con una persona**: la prueba automática apunta perfecto. Falta saber si las ocho se entienden a la primera, si las pistas ayudan y si alguna resulta frustrante (las candidatas son Rayo, por esperar el momento, y Sombra, por apuntar a un muñeco que camina).
- **Apuntar con stick los hechizos al suelo dentro de los desafíos**: el espejo, la burbuja, el pilar o la flor, con LT y el stick derecho a medias.
- **El ratón en las pantallas nuevas**: en las pruebas automáticas los clics reales en la interfaz están desactivados, así que las pestañas, tarjetas, «Probar», «Empezar», «Siguiente» y las filas de la sala compacta con el ratón están dibujadas y conectadas, pero sin verificar automáticamente.
- **Sonido**: no hay sonidos nuevos (el resultado usa los de «listo» y «denegado») y no los he escuchado.

## Commits y cómo retomar

| Commit | Qué |
|---|---|
| `cff2431` | Primera versión: Grimorio, Academia, iconos y sala compacta (compilaba) |
| `e23b309` | Batería automática; menú a tamaño real a 800×600 |
| `c347ffc` | Retoques de interfaz vistos en las capturas (**el del ejecutable final**) |
| (último) | Este informe; etiqueta `grimorio-academia` |

- **Último commit verificado**: `c347ffc`, el código del ejecutable probado.
- **Qué funciona en el ejecutable**: todo lo anterior más el Grimorio, las ocho pruebas con su progreso y la sala compacta, a 1280×720 y 800×600.
- **Siguiente paso exacto**:
  1. Juega las ocho pruebas tú mismo, con teclado y después con un mando físico.
  2. Anota cuáles cuestan o no se entienden y qué opinas de las tres observaciones de balance.
  3. Con eso, primero se ajusta la colocación, el aviso o el ritmo de cada ejercicio, en `BuildChallenge` de `Assets/MagicWars/Scripts/Drills.cs`. Los valores de los hechizos se tocan en `ElementSettings` solo si lo decides.

Un detalle: tienes el proyecto abierto en el editor de Unity desde el 7 de noviembre. Los scripts nuevos ya llevan sus `.meta`; al volver al editor los importará solo.
