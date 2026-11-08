# Magic Wars — Patio de las brasas

Abre el proyecto en Unity y pulsa **Play** en `MagicArena` (o en `SampleScene`). La arena se construye al iniciar y aparece el **menú de modos**:

- **1 · Arena de entrenamiento**: muñecos y centinelas para practicar.
- **2 · Duelo de práctica**: uno contra uno ante un mago de fuego controlado por la computadora.
- **3 · Duelo local**: dos personas, teclado y ratón contra un mando o dos mandos.
- **4 · Salir** (solo en el ejecutable).

Puedes elegir con el ratón o con las teclas 1, 2, 3 y 4. Para volver al menú: **Esc** (pausa) y luego **M**. Si necesitas recrear la escena, usa **Magic Wars → Crear escena de práctica**.

## Elegir elemento: fuego o hielo

Después de elegir **entrenamiento** o **duelo de práctica** aparece **«Elige tu elemento»**:

| Teclado y ratón | Mando (el que eligió el modo) |
|---|---|
| **1** = fuego · **2** = hielo (directo) | Cruceta o stick ◄ ► para elegir |
| ← / → (o A / D) y **Enter** | **A / Cruz** para confirmar |
| Clic en una tarjeta | **B / Círculo** para volver |
| **Esc** para volver al menú | |

Cada tarjeta muestra las dos habilidades del elemento y sus valores. El **rival de la computadora es siempre un mago de fuego**: puedes enfrentarlo con cualquiera de los dos elementos.

En el **duelo local** cada jugador elige en la sala **con su propio dispositivo**: J1 con **A / D** o **← / →** (o clic) si juega con teclado y ratón; con mando, cada uno con la **cruceta ◄ ►** de su mando. Ambos pueden elegir el mismo elemento. Un mando sin asignar no cambia nada. La elección se recuerda para la siguiente partida.

## Controles

| Acción | Teclado y ratón | Mando |
|---|---|---|
| Moverse | WASD o flechas | Stick izquierdo |
| Apuntar | Ratón | Stick derecho (al soltar conserva la dirección) |
| Disparo principal (bola de fuego o esquirla) | Clic izquierdo (mantener para repetir) | RT / R2 |
| Hechizo secundario (sello o muro) | Clic derecho o Q | LT / L2 (la inclinación del stick derecho marca la distancia) |
| Esquivar | Espacio + dirección; sin dirección avanza hacia el apuntado | A / Cruz |
| Pausar | Esc (muestra los controles) | Start / Options |
| Reiniciar | R (en el duelo: repetir la ronda; al terminar: revancha) | — |
| Revancha | Enter, R o el botón «Revancha» | A / Cruz |
| Cambiar de modo | M (en pausa, al terminar una ronda o tras caer) | Select / View / Share en pausa |

Las pulsaciones de esquiva, disparo y hechizo se recuerdan 0,15 s: si pulsas un poco antes de que termine la recarga, la acción sale igual.

## Reglas comunes de los magos

Las reglas son **las mismas para todos los magos, sean de fuego o de hielo y los controle quien los controle** (están en `Wizard.cs`):

- **Vida**: 200. Tras un golpe, 0,5 s de protección (parpadeo).
- **Esquiva**: 0,16 s de recorrido más 0,06 s de protección; los proyectiles te atraviesan. Recarga 1,25 s. **La ralentización no afecta a la esquiva.**
- **Velocidad**: 5,5 m/s como máximo (menos si estás ralentizado).
- **Bandos**: nadie daña a su propio bando ni a sí mismo. Las columnas bloquean los proyectiles de todos.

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

Cuando el fuego lo alcanza, el muro suelta **vapor y gotas**, muestra «-70 ¡SE DERRITE!», aparece «¡SE DERRITE!» sobre su barra y suena un siseo. Si lo destruye el fuego se ve «¡MURO DERRETIDO!» con una nube de vapor y un charco que se desvanece (solo visual: aún no hay charcos con efecto).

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

**Ajustar al rival:** **Magic Wars → Ajustes del rival** (`Assets/MagicWars/Resources/DuelAISettings.asset`), o selecciona «Rival de fuego (IA)» durante el juego (componente *Duel AI*). Los cambios se aplican al momento y se guardan.

| Ajuste | Qué hace | Por defecto |
|---|---|---|
| Velocidad | Fracción de la velocidad máxima común (nunca la supera) | 0,85 |
| Distancia preferida | Metros a los que intenta mantenerse | 6 |
| Intervalo de ataque | Segundos medios entre ataques | 1,2 |
| Aviso de disparo | Duración del aviso antes de disparar | 0,4 s |
| Error de puntería | Error máximo en grados (precisión) | 8° |
| Tiempo de reacción | Retraso con el que te percibe | 0,25 s |
| Probabilidad de esquiva | Al ver venir un proyectil | 0,35 |
| Usar sello / Probabilidad de sello | Si usa el sello y con qué frecuencia | sí / 0,35 |

## Ajustar fuego y hielo

**Magic Wars → Ajustes de los elementos** abre `Assets/MagicWars/Resources/ElementSettings.asset`. También aparecen dentro del componente *Fire Spells* o *Ice Spells* de cada mago durante el juego. Puedes cambiar daño, velocidad y recarga de cada disparo; daño, radio, aviso, recarga y alcance del sello; ralentización (fuerza, duración y tope); vida, duración, recarga, alcance, aviso y medidas del muro; y los multiplicadores del fuego y del hielo contra el muro. Los valores de las tablas de arriba son los iniciales.

## Duelo local y mandos

En el menú elige **3 · Duelo local**. La sala empieza con **J1 en teclado y ratón**. J2 pulsa **A / Cruz** en su mando para unirse. Cada jugador elige su elemento con su dispositivo (ver arriba). Pulsa **Enter** o **Start / Options** para comenzar cuando ambos estén listos.

Para usar **dos mandos**, cambia la combinación con **X en el teclado**, **X / Cuadrado en un mando**, o el botón de la sala. Cada persona pulsa **A / Cruz** en su propio mando: el primero es J1, el segundo J2. Un tercer mando no controla a nadie. La combinación se cambia antes de iniciar la partida.

Los mandos también funcionan en entrenamiento y contra la IA: usa la cruceta para elegir el modo y **A / Cruz** para confirmarlo; ese mismo mando elige el elemento y queda asignado al mago. Elegir con teclado o ratón mantiene los controles de teclado y ratón.

En el duelo local **J1 es naranja y J2 violeta** (anillo a los pies, etiqueta «JUGADOR 1/2», barra y panel), aunque los dos elijan el mismo elemento. Con dos magos de hielo, además, J1 tiene túnica azul clara y cinturón dorado, y J2 túnica azul lavanda y cinturón violeta. Cada uno tiene vida y recargas propias, las mismas reglas de combate y un marcador de rondas. No hay IA ni conexión por internet en este modo.

Si se desconecta un mando asignado, el juego se pausa. Reconecta el mismo o pulsa **A / Cruz** en otro mando para sustituirlo. Luego pulsa **Start / Options** o **Esc** para continuar. Volver al menú permite cambiar la combinación de controles.

## Código

En `Assets/MagicWars/Scripts`:

- `Wizard.cs`: **reglas comunes** del mago (movimiento, esquiva, vida, daño, bandos, ralentización, recargas). No sabe quién lo controla ni qué elemento es.
- `SpellKit.cs`: base de las habilidades de un elemento. `FireSpells.cs` (bola de fuego y sello) e `IceSpells.cs` (esquirla y muro).
- `ElementSettings.cs`: valores de fuego y hielo editables en el Inspector.
- `IceWall.cs`: el muro de hielo (colocación, aviso, vida, duración, derretido).
- `MagicProjectile.cs`: bola de fuego, esquirla, disparo de centinela y sello de brasas. `Combat.cs`: bandos, aspecto de cada mago y regla de impacto (el fuego multiplica su daño contra el muro).
- `PlayerWizardInput.cs` y `LocalPlayers.cs`: control humano (teclado, ratón y mandos asignados).
- `DuelAI.cs` y `DuelAISettings.cs`: control de la computadora y sus ajustes.
- `DuelMatch.cs`: rondas (cuenta atrás, combate, resultado, revancha; limpia proyectiles, sellos y muros).
- `ArenaWorld.cs`: construcción de la arena y de cada mago según su elemento. `ArenaSession.cs`: menú, elección de elemento, sala local, pausa y reinicio. `ArenaHud.cs`: interfaz.
- `PracticeTarget.cs`, `ArenaCamera.cs`, `Fx.cs`, `ArenaAudio.cs`, `ArenaAssets.cs`: muñecos, cámara, efectos, sonidos provisionales y materiales guardados.
- `Testing/AutoPilot.cs` y `Testing/LocalAutoPilot.cs`: pruebas automáticas que juegan solas (solo se activan al pedirlas).

## Exportar el juego

**Magic Wars → Exportar ejecutable de Windows** genera `Builds/Windows/MagicWars.exe`. Antes guarda los materiales como archivos (**Magic Wars → Generar recursos del prototipo**), porque sin ellos el ejecutable podría quedarse sin shaders. La exportación configura una ventana redimensionable de 1280×720 en *Player Settings*.

## Comprobaciones automáticas

- **Magic Wars → Validar y preparar prototipo**: genera los recursos, recrea la escena y comprueba casi 100 reglas: daño, coberturas, esquiva y sellos de ambos bandos, recargas iguales, combate desactivado, reinicios sin duplicados y, del hielo, daño y ralentización (sin acumularse y con recuperación), colocación del muro (columnas, braseros, muñecos, personajes, fuera de la arena, otros muros), bloqueo de movimiento, proyectiles y sello, derretido por fuego frente a hielo, duración, muro bloqueado si alguien entra en el aviso y combinaciones de elementos en el duelo local. Guarda capturas del encuadre en `PrototypeChecks`.
- **Magic Wars → Prueba automática en Play**: juega sola en el editor con teclado y ratón simulados (entrenamiento y duelo con fuego, duelo y entrenamiento con hielo, pausa, menú, victoria, derrota, revanchas). Informe en `PrototypeChecks/editor/informe.txt`.
- **Magic Wars → Prueba de duelo local en Play**: mandos virtuales; elección de elemento con cada dispositivo, combate fuego contra hielo, muro con LT, pausas, desconexión, reconexión, revancha, dos mandos con el mismo elemento y elección con mando en el modo de una persona. Informe en `PrototypeChecks/local/informe.txt`.
- **Ejecutable**: `MagicWars.exe -magicwars-autotest -magicwars-out <carpeta>` juega solo, guarda capturas con la interfaz, mide la salida de audio y escribe `build-…-informe.txt`. Añade `-magicwars-quick` para una prueba corta. `MagicWars.exe -magicwars-localtest -magicwars-local-out <carpeta>` hace la prueba local. No toques el ratón ni el teclado mientras se ejecuta.

Desde la línea de comandos (con el proyecto cerrado en el editor):

```
Unity.exe -batchmode -projectPath <ruta> -executeMethod MagicWars.Editor.PrototypeSetup.ValidateAndPrepare
Unity.exe -batchmode -projectPath <ruta> -executeMethod MagicWars.Editor.PlayModeSmokeTest.Run
Unity.exe -batchmode -projectPath <ruta> -executeMethod MagicWars.Editor.LocalPlaySmokeTest.Run
Unity.exe -batchmode -projectPath <ruta> -executeMethod MagicWars.Editor.BuildTools.BuildWindows
```

En el editor en modo batch, el paquete URP de Unity escribe a veces «Host type is not matching any asset type … TraceRenderingLayerMask.urtshader». No viene del juego (ya ocurría antes de esta etapa); la prueba en Play lo anota como aviso del editor y no lo cuenta como fallo.

La sensación de los sticks, la compatibilidad de mandos físicos y el sonido necesitan una prueba personal. Esta versión incluye entrenamiento, duelo contra la computadora y duelo local con magos de fuego y de hielo, con formas, materiales y sonidos provisionales. La clase de agua, los charcos con efecto, nuevos mapas y la conexión por internet quedan para etapas siguientes.
