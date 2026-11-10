# Duelo personalizado

- **Ejecutable:** `C:\Users\Manuel_Rosado\MagicWars\Builds\Windows\MagicWars.exe`. Es la carpeta completa del juego: el `.exe` necesita a su lado `MagicWars_Data`, `MonoBleedingEdge`, `D3D12`, `UnityPlayer.dll` y las demás DLL.
- **Para compartir:** `C:\Users\Manuel_Rosado\MagicWars\Builds\MagicWars-Windows.zip`.
  - Pesa 48,5 MB y lleva 196 archivos.
  - Contiene la carpeta del juego sin `MagicWars_BackUpThisFolder_ButDontShipItWithYourGame`, que son símbolos de depuración que Unity indica no distribuir.
  - Se descomprime y se abre `MagicWars.exe`. Comprobé que, descomprimido en otra carpeta, arranca y pasa la prueba rápida.
- **Commit probado (actual):** `aa890f9`, de la revisión del 10-11-2026 (ver «Revisión: muro sur y zonas» al final).
  - Es la compilación del 10-11-2026, 10:43.
  - Hash SHA-256 de `Assembly-CSharp.dll`: `67D9C5F9…DC79375D`. Es igual en `MWPruebas`, en el proyecto principal y dentro del ZIP, regenerado a las 10:57.
  - La primera entrega fue `7ecf7da` (00:57, `4851250D…3D6D8C`).

![Resultado de Tierra contra Hielo a 1280×720](PrototypeChecks/ejecutable/duelo-1280x720/03-resultado-tierra-contra-hielo.png)

*Resultado de Tierra contra Hielo en el ejecutable a 1280×720:*
- arriba, Revancha, Cambiar de lado y Editar duelo;
- debajo, los tres ataques de cada mago con «acertó X de Y» y la vida que quitaron.

La misma pantalla a 800×600 está en `PrototypeChecks\ejecutable\duelo-800x600\03-resultado-tierra-contra-hielo.png`.

## Tierra contra Hielo y cambiar de lado (menos de dos minutos)

1. Abre el ejecutable y pulsa **2** (Duelo de práctica).
2. Elige **Tierra**: **→** hasta su tarjeta, o clic en ella. Tu trío recomendado es Guijarro (clic) · Falla sísmica (Q) · Martillo de cantera (E). Pulsa **Enter** («Siguiente: tu rival»).
3. En la pantalla del rival, pulsa **2**: el rival es de Hielo.
4. Su trío empieza en el recomendado (Esquirla · Cresta glacial · Disco de hielo). Para dejarlo en **Esquirla · Disco · Colmillos**:
   - **Tab, Tab, C**: el botón 3 pasa a Colmillos de hielo;
   - **Mayús+Tab, C, C**: el botón 2 pasa a Disco de hielo;
   - también vale hacer clic en el hueco y después en el hechizo.

   El resumen de arriba muestra lo que vas a jugar antes de confirmar.
5. **Enter** («Empezar contra hielo») y juega la ronda.
6. En el resultado, pulsa **C** (Cambiar de lado). Ahora llevas el Hielo con Esquirla · Disco · Colmillos en los mismos botones, y la computadora lleva tu Tierra, en la misma arena. Después:
   - **C** otra vez para volver;
   - **Enter** para la revancha;
   - **E** para editar el duelo (vuelve a la elección con todo cargado).

**Con mando:**
- Menú: cruceta hasta «Duelo de práctica» y **A**.
- Tu clase: cruceta ◄ ► y **A**.
- Pantalla del rival: cruceta ▲ ▼ elige la fila y ◄ ► cambia su valor; **LB / RB** el botón; stick derecho ◄ ► el hechizo; **X** rival al azar; **Y** rival clásico; **A** jugar.
- Resultado: **A** revancha, **X** cambiar de lado, **Y** editar.

**«Jugar ya»:** al entrar a la pantalla del rival sin haber cambiado nada, «Jugar ya» viene resaltado. **Enter** dos veces desde tu clase y empiezas contra el mago de Fuego de siempre, en el Patio.

## Qué verifiqué

No hay mandos físicos conectados: todas las pruebas con mando usan **mandos virtuales** del Input System.

### En el editor

Todas corrieron en la copia `MWPruebas`, con el código de `7856fb1`. Las cuatro primeras filas pasaron antes de perderse la licencia de Unity; la validación y las cinco últimas, al reactivarla (10-11-2026, entre las 00:29 y las 00:45).

| Prueba | Resultado |
|---|---|
| Validación | `MAGIC_WARS_VALIDATION_PASSED` |
| Duelo personalizado (nueva) | PASS, 68 comprobaciones |
| Play, local, batalla, copa | PASS |
| Arenas | `MAP_SMOKE_PASSED`, 42 |
| Hechizos | `SPELL_SMOKE_PASSED`, 73 |
| Catálogo | `CATALOG_SMOKE_PASSED`, 345 |
| Grimorio y Academia | `DRILL_SMOKE_PASSED`, 265 |
| 40 ataques | `ATTACK_SMOKE_PASSED`, 161 |

Los arreglos de dibujo posteriores (`7ecf7da`) solo tocan la interfaz, que el editor por lotes no dibuja; por eso se comprobaron en el ejecutable.

### En el ejecutable (`7ecf7da`)

| Prueba | 1280×720 | 800×600 |
|---|---|---|
| Duelo personalizado (`-magicwars-dueltest`) | PASS, 70 comprobaciones | PASS, 70 comprobaciones |
| Arranque y prueba rápida (`-magicwars-autotest -magicwars-quick`) | PASS, 0 errores en consola | PASS |
| Arranque desde el ZIP descomprimido | PASS | — |

Informes y capturas: `PrototypeChecks\ejecutable\duelo-1280x720\` y `duelo-800x600\`.

### Lo que comprueba la batería del duelo

- **«Jugar ya»** desde el menú normal:
  - tecla 2;
  - Enter abre la pantalla del rival con «Jugar ya» resaltado;
  - Enter otra vez da el duelo clásico: Fuego con su trío recomendado, en el Patio.
- **Tu ejemplo**, elegido con el teclado: tú Tierra; el rival Hielo con Esquirla (1) · Disco (2) · Colmillos (3).
  - La vida que te quitaron sus tres ataques es exactamente la que perdiste.
  - Hubo **dos cambios de lado seguidos**: el Hielo pasa a ti con el mismo orden de botones, el teclado sigue siendo tuyo y la arena es la misma.
  - Luego una revancha (los mismos tríos, ronda 2), **E** para editar con todo cargado y **Esc** para volver.
- **Con mando virtual**: cruceta y A, cambiar la clase del rival, **X** rival al azar (salió Sombra con Verdugo · Fisura · Dardo), A jugar con el mando, **X** cambiar de lado (el mando sigue siendo tuyo), **Y** editar, **B** volver.
- **Las ocho clases como rival**, desde el menú normal y con su trío recomendado: cada una usa sus tres botones y todas te quitan vida mientras alternas moverte y quedarte quieto.
- **Atribución de los resultados**:
  - un tornado con tres pulsos cuenta como 1 lanzamiento acertado, con 27 de vida (3 × 9);
  - una vaina que estalla al alcanzarla una Espina suma sus 35 a la vaina, y la Espina queda en 1 lanzamiento y −0;
  - los resultados vuelven a cero en cada ronda, en la revancha y al cambiar de lado.
- **La sala guardada de Batalla y Copa** queda igual después de editar el duelo, cambiar de lado y jugar todos los duelos. Era una copa por equipos con tres participantes, tríos propios, meta 3, en el Claustro.

## Cambios en la IA para que use cualquier trío

Mantiene las mismas recargas, alcances, obstáculos y esquiva que el jugador, y conserva su retraso de reacción y su error de puntería.

- **Martillo de cantera:** se acerca a la distancia de la cabeza y solo golpea si te ve ahí.
  - La batería encontró que seguía moviéndose de lado mientras preparaba el golpe, y el martillo, que acompaña al mago, caía desplazado: fallaba contra un blanco quieto.
  - Ahora **planta los pies** durante esos 0,3 s, igual que haría una persona. Las reglas del hechizo no cambian.
- **Tornado errante:** si cruzas de lado, lo apunta **hacia donde vas**, con un adelanto de hasta 4 m según lo que ve con retraso.
- **Disco de hielo:** sin línea directa, **anuncia un tiro de esquina**: la línea violeta apunta a la pared durante el aviso.
  - La batería encontró que calculaba el rebote en un borde imaginario a 8,05 m. El disco rebota de verdad hacia 8,5 m, en la cara interior del muro.
  - En la primera entrega no contaba con el **muro sur**. Ahora sí: ver la revisión del final.

## Jugadas observadas en el ejecutable (1280×720)

- **Martillo:** te quedas quieto a 6 m. El rival se acerca hasta unos 2,8 m y golpea con el extremo: 40 de daño en un golpe.
- **Tornado:** cruzas de lado a lado. El rival suelta el tornado adelantado 4,0 m hacia donde ibas.
- **Disco:** tres tiros de esquina anunciados y lanzados; uno te alcanza tras rebotar.
- **Tierra contra Hielo:** ganas tú en 21 s. El golpe que más quitó fue tu Estaca de basalto (34). La IA lanzó Esquirla ×12, Disco ×5 y Colmillos ×2.
- **Viento contra Naturaleza:** ganas tú en 17 s. La IA plantó la vaina 4 veces y una vez la detonó de un disparo.
- **Sombra contra Fuego:** ganas tú en 47 s. La IA lanzó Bola de fuego ×26, Sello ×2 y Abanico ×2.

## Ataques difíciles de acertar o de esquivar

Situaciones exactas para reproducirlas. Los valores de los 40 ataques no se han tocado.

1. **Tiro de esquina con el disco: acierta 1 de 3.**
   - Patio de las Brasas: tú quieto en (6.2, 4), detrás de la columna de (4, 4); el rival de Hielo quieto en (0, 4).
   - El rival apunta al muro norte. Con su error de puntería (el 60 % del normal), el disco vuelve ~1 m a un lado u otro.
   - Para probarlo: duelo contra Hielo (Esquirla · Disco · Colmillos), escóndete detrás de la columna de arriba a la derecha y no te muevas.
2. **Disco y Colmillos del rival de Hielo contra alguien que se mueve.**
   - En el duelo completo, el piloto de pruebas (cruza de lado cada 1,5 s y esquiva todo lo que llega de frente) no recibió ningún golpe en 21 s: 0 de 12 Esquirlas, 0 de 5 Discos y 0 de 2 Colmillos.
   - En la ronda de tu ejemplo, con el mismo piloto: Disco 2 de 4 y Colmillos 1 de 3.
3. **Bola de fuego contra quien esquiva al verla venir: 0 de 26** en Sombra contra Fuego.
   - Ojo: el piloto esquiva con un reflejo instantáneo que una persona no tiene, así que **no indica que sea difícil para ti**.
   - Con el jugador que solo se mueve y se para (prueba de las ocho clases), la Bola acertó 3 de 11.
4. **Tus ataques de zona contra la IA.**
   - Falla sísmica: 0 de 4 en Tierra contra Hielo.
   - Tornado errante: 0 de 3 en Viento contra Naturaleza.
   - Fisura umbría: 0 de 9 en Sombra contra Fuego.
   - Esto era en la primera entrega, cuando la IA veía las zonas al instante. Ver la revisión del final para las cifras con su tiempo de reacción.

## Otros arreglos de esta etapa

- **Pantalla de resultado a 1280×720:** el icono de victoria o derrota tapaba el «¡» del título. Ahora se coloca según el ancho real del texto.
- **Tarjetas de clase estrechas** (pantalla del rival a 1280×720): «NATURALEZA» se juntaba con su número. Ahora, si el nombre no cabe, la letra se reduce hasta que quepa. Afecta a todas las tarjetas de clase.

## Qué queda pendiente

- **Probarlo con personas y mandos físicos:** si 1 de 3 en el tiro de esquina y el adelanto del tornado se sienten justos, y si la pantalla del rival se maneja cómoda con un mando de verdad.
- **Muro sur:** resuelto en la revisión (comprobado en el juego y con prueba de regresión).
- **El piloto de pruebas siempre gana**, porque esquiva con un reflejo perfecto. Los duelos completos sirven para ver qué hace la IA, no para medir su dificultad.
- **Revisar la licencia de Unity:** durante esta etapa se perdió («No valid Unity Editor license found»). Volvió a funcionar con Unity Hub abierto. Si las pruebas por lotes fallan con el código 198, abre Hub.

## Commits

| Commit | Qué contiene |
|---|---|
| `c81ff86` | Duelo personalizado (pantalla del rival, resultados por ataque, IA) y la batería de pruebas, aún sin probar |
| `7856fb1` | La IA planta los pies con el martillo y calcula bien el rebote del disco; batería completa; guía |
| `7ecf7da` | Icono del resultado y nombres de clase largos (versión probada en el ejecutable) |
| `ac114ef` | Informe, guía y etiqueta `duelo-personalizado` (primera entrega) |
| `e0e40f8` | Revisión: barrera de disparos del muro sur, zonas con el tiempo de reacción de la IA, pruebas de regresión, guía de prueba personal |
| `0ae027c` | Martillo de la IA medido golpe a golpe; diagnóstico si un rival casi no ataca; revisión A/B con y sin barrera |
| `aa890f9` | Sin avisos nuevos en la compilación (versión probada en el ejecutable y en el ZIP) |
| (este informe) | Informe y guía de la revisión; etiqueta `duelo-revision` |

## Revisión: muro sur y zonas (10-11-2026)

### 1. El Disco de hielo y el muro sur

**Qué pasaba** (comprobado en el juego, editor, con el código de `ac114ef`). Desde el centro, en diagonal hacia cada muro:

| Lanzamiento | Muro norte (alto, 0,9 m) | Muro sur (bajo, 0,5 m) |
|---|---|---|
| Disco | Rebota en z 8,6 | **Pasaba por encima** y seguía fuera de la arena: llegaba 11 m más allá del muro |
| Esquirla | — | **Pasaba por encima**: llegaba 32 m más allá |

**Por qué es un fallo:** la guía dice que «lo claro con remate azul es alto y bloquea paso y disparos», y que el Disco «rebota en paredes y columnas». El muro sur es claro y con remate azul, igual que los otros tres; solo es más bajo para que la cámara deje ver la arena. Los disparos vuelan a 0,85 m y lo sobrevolaban.

**Corrección** (`ArenaMaps.cs`): una **barrera invisible** de la altura de los otros muros (0,9 m) sobre el muro sur, en las dos arenas.
- El aspecto no cambia y el paso ya estaba bloqueado.
- Ahora el Disco rebota en el muro sur y todos los proyectiles se detienen en él, como en los otros tres.
- La IA vuelve a contar con el muro sur para sus tiros de esquina.
- No cambia ningún valor de los 40 ataques.

**Ahora** (ejecutable `aa890f9`, a 1280×720 y 800×600):

| Lanzamiento | Muro norte | Muro sur |
|---|---|---|
| Disco | Rebota en z 8,5–8,6 | Rebota en z −8,5 |
| Esquirla | Se detiene en z 8,5 | Se detiene en z −8,5 |

- **Evidencia:** las capturas `PrototypeChecks\ejecutable\duelo-1280x720\11-disco-muro-sur.png` y `12-disco-muro-norte.png`, y las líneas «Disco hacia el sur…» del informe de la batería.
- **Regresión:** la batería del duelo comprueba que el Disco rebota en el sur igual que en el norte, y que la Esquirla se detiene en los dos.
- **Comprobación A/B en el editor:** con la barrera activada y desactivada, el rival de Fuego juega igual; en seis rondas quitó 88, 135, 88, 70, 148 y 200 de vida. La barrera no afecta a cómo juega.
- **Detalle visual sin cambiar:** la línea de apuntado del Disco atraviesa el muro y no dibuja el rebote. Ya era así en los cuatro muros y no contradice ninguna regla.

### 2. La IA ante la Falla sísmica, el Tornado errante y la Fisura umbría

**Qué observé antes de corregir** (`ac114ef`): seis lanzamientos de cada uno a unos 5 m, con la IA moviéndose libremente, en dificultad Normal.

| Ataque | Cuándo empezó a apartarse | Le alcanzó |
|---|---|---|
| Falla sísmica | **0,00 s** las 6 veces | 0 de 6 |
| Tornado errante | 0,14–0,43 s; 2 de 6 antes de su tiempo de reacción | 0 de 6 |
| Fisura umbría | **0,00 s** las 6 veces | 4 de 6 |

- Su tiempo de reacción en Normal es **0,25 s**. Con tu posición y con tus proyectiles lo respetaba («solo reacciona a proyectiles que ya ha visto venir durante TiempoDeReaccion»), pero las zonas las conocía **en el mismo fotograma en que aparecían**.
- El Tornado parecía más lento solo porque cuenta como peligroso cuando ya se le acerca.
- Esto contradice la regla de la IA: no ve el presente, lo ve con retraso.

**Corrección** (`DuelAI.cs`): una zona se trata como un proyectil. La IA anota cuándo empieza a amenazarla y no se aparta hasta que pasa su tiempo de reacción (0,25 s en Normal; Fácil y Difícil lo escalan como siempre). Afecta a todas las zonas de la lista general: falla, tornado, fisura, ascuas, raíces, derrumbe, arco… El sello de brasas y la baliza de tormenta tienen su propia regla, más antigua, y siguen como estaban.

**Ahora** (ejecutable `aa890f9`, seis lanzamientos de cada uno a ~5 m):

| Ataque | Cuándo empieza a apartarse | Le alcanza (1280×720 · 800×600 · editor) |
|---|---|---|
| Falla sísmica | 0,25 s (una vez 1,01 s) | 0 · 0 · 2 de 6 |
| Tornado errante | 0,40–0,69 s | 0 · 0 · 0 de 6 |
| Fisura umbría | 0,25 s | 4 · 1 · 1 de 6 |

**Lectura**, sin usar al piloto de esquiva instantánea como medida:
- **Falla a 5 m:** el tramo que llega a esa distancia sale hacia los 0,6 s, así que con 0,25 s de reacción la IA casi siempre sale a tiempo. Es lo que haría una persona atenta. Funciona mejor más cerca o cuando el rival no puede moverse de lado.
- **Tornado:** es lento (2,8 m/s) y se ve venir; la IA se aparta en cuanto le amenaza más su tiempo de reacción. Sirve para cerrar caminos más que para dañar directamente.
- **Fisura:** se abre en 0,35 s, así que depende de apuntar bien la rama. Varía mucho porque en la prueba la IA se mueve mientras apuntas.

**Regresión:** la batería del duelo comprueba en cada uno de los tres ataques que la IA **nunca** se aparta antes de su tiempo de reacción.

### 3. El martillo de la IA, medido golpe a golpe

Durante la revisión, la situación del martillo falló una vez en la batería: 2 golpes, ninguno acertado.

- **Causa:** la prueba te colocaba una vez y no te mantenía en tu sitio; los Guijarros y la Falla de la IA te desplazaban.
- **Con un blanco que se mantiene quieto:** 8 de 8 golpes con el extremo. Los lanza a 2,25–2,82 m, quedas a 0,13–0,28 m de la línea del golpe, y el ancho es de 0,77 m a cada lado.
- La batería ahora mide 4 golpes así; en el ejecutable acertó **4 de 4** a las dos resoluciones.
- **Otro fallo puntual:** en una ejecución, el rival de Fuego de la prueba de las ocho clases solo usó 1 botón. No se repitió ni en la batería siguiente ni en las seis rondas A/B. Queda un diagnóstico en el informe por si vuelve: estado de la ronda, pausa, estado de la IA y posiciones.

### 4. Pruebas de la revisión

| Dónde | Prueba | Resultado |
|---|---|---|
| Editor (`MWPruebas`) | Validación | PASS |
| Editor | Play, local, batalla, copa, arenas, hechizos, catálogo, grimorio y ataque | PASS, todas, con la barrera y las zonas con retraso |
| Editor | Duelo | PASS, 74 comprobaciones |
| Ejecutable `aa890f9` | Duelo personalizado a 1280×720 | PASS, 76 |
| Ejecutable `aa890f9` | Duelo personalizado a 800×600 | PASS, 76 |
| Ejecutable `aa890f9` | Arranque a las dos resoluciones | PASS |
| ZIP | 196 archivos iguales por hash; arranque desde el ZIP descomprimido | PASS, 0 errores |

`-magicwars-duel-review` hace solo la parte de revisión: prueba A/B del Fuego, martillo, muros y zonas.

### 5. Qué tienes que probar tú

La guía es `PRUEBA-PERSONAL-DUELO.md`: 10–15 minutos, con una plantilla para contarme los resultados.

- **Mando físico: pendiente.** No hay ninguno conectado, y todas mis pruebas con mando usan mandos virtuales.
