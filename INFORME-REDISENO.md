# Rediseño «Torneo de magos»

- **Ejecutable:** `C:\Users\Manuel_Rosado\MagicWars\Builds\Windows\MagicWars.exe` (carpeta completa del juego).
- **Para compartir:** `C:\Users\Manuel_Rosado\MagicWars\Builds\MagicWars-Windows.zip`.
  - 48,5 MB y 196 archivos, todos iguales por hash a los de la carpeta probada.
  - No incluye `MagicWars_BackUpThisFolder_ButDontShipItWithYourGame`, que son símbolos de depuración que Unity indica no distribuir.
- **Commit de la compilación probada:** `db27a43`. Hash de `Assembly-CSharp.dll`: `4C69CB4E…307E2808`.
- **Versión anterior recuperable:**
  - la etiqueta Git `antes-rediseno` (commit `bffd0ff`, el duelo personalizado revisado);
  - con Unity cerrado: `git clone --branch antes-rediseno C:\Users\Manuel_Rosado\MagicWars C:\Users\Manuel_Rosado\MagicWars-antes`.
- Las reglas y los valores de los 40 ataques no han cambiado.

## Cómo se empieza una partida

1. **Jugar.** Abre la sala con tu mago y un bot, en formato **Batalla** y en el Patio.
2. **Empezar** (Enter). Abre **Elige tu mago**:
   - ← → cambia la clase;
   - ↑ ↓ elige el botón y Z / C su hechizo; también puedes hacer clic en los medallones y en los hechizos.
3. **Luchar** (Enter). Empieza la ronda.

Para una persona son tres pulsaciones: **Enter, Enter, Enter**.

**En la sala:**
- **F** cambia a **Copa** (con meta 2, 3 o 5) y **T** activa los **equipos**.
- **B** añade bots; **↑ ↓** elige uno, **Q / E** cambia su clase y **Supr** lo quita.
- **M** cambia la arena.
- Otra persona se une pulsando **A** en su mando.

**Con mando:**
- Cruceta y **A** en Jugar.
- **Start** en la sala.
- En Elige tu mago: cruceta ◄ ► para la clase, ▲ ▼ para el botón y stick derecho o LB / RB para el hechizo; **A** para estar listo.

Cuando hay varias personas, cada una elige en su columna y la ronda empieza cuando todas están listas.

## Modos retirados de la navegación

| Antes | Ahora |
|---|---|
| Arena de entrenamiento | Fuera del menú. |
| Duelo de práctica y duelo personalizado contra la IA (pantalla del rival, Cambiar de lado, Editar duelo) | Fuera del menú. Una persona contra bots se juega en Jugar → Batalla, con la misma IA. |
| Duelo local | Fuera del menú. Dos personas juegan en Jugar → Batalla. |
| Batalla de magos y Copa de la Academia | Son «Jugar», con Batalla y Copa como formatos de una sola sala. |
| Grimorio | Su ficha (qué hace, datos y cómo responder) está en **Magos y hechizos**, sin «Probar». |
| Pruebas de la Academia | Fuera del menú. |
| Teclas 1 a 8 del menú | Retiradas. |

El código de esos modos sigue dentro del juego. Solo lo usan las pruebas automáticas, que lo activan con `ArenaSession.Legacy`. No hay ningún botón, tecla ni mensaje que lleve a ellos.

## Qué cambió en pantalla

- **Menú:**
  - «MAGIC WARS · Torneo de magos» y cuatro botones grandes; Jugar va resaltado en dorado y el botón elegido crece en 0,18 s.
  - Un mago en primer plano cambia de clase cada 3 s; los símbolos de las ocho clases giran a su alrededor.
- **Retratos de mago** dibujados por el juego. Cada clase se reconoce por su silueta, su símbolo y su color:
  - Fuego, sombrero con llama;
  - Hielo, hombreras de cristal;
  - Agua, bajo de ola;
  - Viento, ala ancha y bufanda;
  - Rayo, sombrero en zigzag;
  - Tierra, sombrero bajo y hombreras de roca;
  - Naturaleza, corona de hojas;
  - Sombra, capucha y capa.
- **Sala:**
  - una pestaña Batalla / Copa y la meta solo en Copa;
  - una tarjeta por participante, con retrato, clase y tres iconos;
  - «+ Añadir bot», la arena con su vista previa y EMPEZAR;
  - los atajos, en una sola línea abajo.
- **Elige tu mago:**
  - una persona: el mago a media pantalla, sus tres hechizos con su botón y los cinco de la clase para el botón que editas; la frase completa solo del hechizo resaltado y los ocho medallones de clase;
  - dos o más personas: una columna cada una.
- **Combate:**
  - la arena casi a pantalla completa; arriba el objetivo («BATALLA · quedan 3», «COPA · ▲ 0 – 0 ■ · a 3»);
  - una persona: abajo a la izquierda la vida, la clase y el estado (LENTO, RESBALA); abajo a la derecha los tres hechizos en círculos, que se rellenan al recargar y muestran los segundos, y la esquiva;
  - varias personas: un panel compacto por persona;
  - con equipos, o con una sola persona, los aliados se ven en verde y los rivales en rojo.
- **Resultado:**
  - ganador (su mago o el emblema del equipo), marcador, REVANCHA o SIGUIENTE y Sala;
  - **Ver detalles** (D · Y) muestra puesto, victorias, aciertos y vida quitada de cada mago.
- **Magos y hechizos:** los ocho medallones, el retrato de la clase, sus cinco hechizos y la ficha del elegido.

## Capturas reales del ejecutable final

En `PrototypeChecks\ejecutable\rediseno-1280x720\` y `rediseno-800x600\`:
- `01-menu.png`
- `02-sala.png`
- `03-elige-tu-mago.png`
- `04-combate-una-persona.png`
- `05-resultado.png`
- `06-detalles.png`
- `07-sala-copa-equipos.png`
- `08-combate-copa-equipos.png`
- `09-resultado-copa.png`
- `10-magos-y-hechizos.png`
- `11-elige-tu-mago-dos-mandos.png`
- `12-combate-dos-personas.png`
- `13-combate-tres-personas.png`
- `14-pausa.png`

![Menú a 1280×720](PrototypeChecks/ejecutable/rediseno-1280x720/01-menu.png)
![Elige tu mago a 800×600](PrototypeChecks/ejecutable/rediseno-800x600/03-elige-tu-mago.png)
![Combate con una persona a 1280×720](PrototypeChecks/ejecutable/rediseno-1280x720/04-combate-una-persona.png)

## Pruebas

| Dónde | Prueba | Resultado |
|---|---|---|
| Editor (`MWPruebas`) | Validación | PASS |
| Editor | Rediseño (`RedesignPlaySmokeTest`) | PASS, 36 comprobaciones; sin capturas, porque el editor por lotes no dibuja la interfaz |
| Editor | Series antiguas: play, local, batalla, copa, arenas, hechizos, catálogo, grimorio, ataque y duelo | PASS, todas (con `Legacy`) |
| Ejecutable `db27a43`, 1280×720 | Rediseño con teclado, mandos virtuales y **clics reales de ratón** (`Herramientas\probar-rediseno-exe.ps1`) | PASS, 62 |
| Ejecutable `db27a43`, 800×600 | Lo mismo | PASS, 62 |
| Ejecutable | Arranque a 1280×720 y 800×600 | PASS |
| Ejecutable | Ajustes guardados (`Herramientas\probar-ajustes-exe.ps1`, tres arranques) | PASS |

**Recorridos probados:**
- **Teclado:**
  - menú (↑ ↓, Enter; las teclas 1 a 6 ya no hacen nada) → sala → Elige tu mago (clase y hechizo cambiados) → combate → resultado;
  - detalles, revancha y vuelta a la sala;
  - Copa por equipos con dos bots más;
  - Magos y hechizos (Enter no lleva a ninguna práctica) y Ajustes.
- **Mando virtual:**
  - Jugar con cruceta y A, y un segundo mando que se une;
  - Elige tu mago en dos columnas, cada mando con su mago;
  - detalles (Y), sala (B) y un tercer mando;
  - pausa (Start) y menú (Select).
- **Ratón (clics reales enviados a la ventana):**
  - en el menú, Jugar;
  - en la sala, COPA, BATALLA, Añadir bot y EMPEZAR;
  - en Elige tu mago, el medallón de Naturaleza, el botón 3, el quinto hechizo y LUCHAR;
  - en el resultado, Ver detalles, Volver al resultado y Sala;
  - en Magos y hechizos, Sombra, su cuarto hechizo y Menú;
  - Ajustes.

## Pendiente

- **Mando físico:** no hay ninguno conectado. Todas las pruebas con mando usan mandos virtuales. Queda por comprobar a mano la cruceta, los gatillos y el stick derecho en Elige tu mago, y los paneles de dos y tres personas con mandos reales.
- **ZIP descomprimido:**
  - Hoy, en este equipo, la directiva de control de aplicaciones de Windows bloquea arrancar `MagicWars.exe` desde una copia descomprimida (tanto en la carpeta temporal como dentro de `Builds`), y también desde `MWPruebas`. Desde `Builds\Windows` arranca y pasa las pruebas.
  - El contenido del ZIP es idéntico byte a byte a esa carpeta. Ayer el mismo arranque desde el ZIP descomprimido funcionó.
  - Si al compartirlo Windows lo bloquea en otro equipo, es la protección de Windows con ejecutables sin firmar, no un fallo del juego.
- **Arte:** resuelto después con la dirección artística 04 (sección siguiente). La arena del combate sigue siendo la de antes.
- **Plugin oficial de Unity:** no estaba activo en la sesión, así que no usé su skill `ui-imgui`. La interfaz sigue en IMGUI, como el resto del juego.

## Dirección artística 04: los ocho guardianes

Referencias: `propuesta-guardianes-04-estilo-juego` (fuera del repositorio). Primero se hizo el punto de revisión (el Zorro ígneo, sus cinco iconos y Elige tu guardián, commit `0f6a9f5`). El 11 de noviembre de 2026 se aprobó, y después:

- **Siete guardianes más**, modelados en 3D facetado y mate con piezas de código (`Scripts/Guardians.cs`): oso polar, ajolote, halcón, guepardo, armadillo, ciervo y pantera. Cada uno tiene su silueta, su ropa, su expresión y su prenda del color del jugador. La tabla está en `LEEME-PROTOTIPO.md`, «Guardianes».
- **Los 35 iconos que faltaban** (`Scripts/GameIcons.Art.cs`), según la tabla de motivos de la guía: 2–4 colores, pocas formas grandes y la acción del hechizo.
- **La interfaz del rediseño en estilo 04:**
  - retratos de los guardianes (del mismo modelo 3D) en el menú, la sala, Elige tu guardián, Guardianes y hechizos y el resultado;
  - tejas azul pizarra de esquinas recortadas, dibujadas en nueve partes para que no se deformen;
  - foco terracota y botón principal en terracota; títulos en blanco roto.
- **Arreglo:** la chispa que avisa de un ataque no crecía en el zorro, porque el juego solo la buscaba entre las piezas directas del cuerpo. Ahora la encuentra dentro de la mano.
- **Sin cambios de juego:** la colisión, la vida, la velocidad, la esquiva, los 40 hechizos y sus valores siguen igual.

Capturas en `PrototypeChecks/ejecutable/rediseno-1280x720`:
- `18-elige-2…8-*`: selección de cada guardián con sus cinco iconos;
- `19-combate-guardianes-a/b`: dos combates de seis;
- `20-cerca-*`: los ocho de cerca con la cámara del juego.

La prueba del rediseño comprueba además que las ocho clases tienen guardián y que cada uno lleva cabeza, banda del jugador y chispa, sin sombrero de mago.

**Pendiente del estilo 04:**
- el fondo de la arena (el patio de piedra azul de la referencia);
- el HUD del combate, que conserva sus orbes;
- el crema del zorro, que en la selección sale algo grisáceo;
- animaciones: brazos y piernas no se mueven. El cuerpo entero rebota, se inclina y retrocede al lanzar, como hacían los magos.
