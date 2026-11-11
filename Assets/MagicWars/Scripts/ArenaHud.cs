using System.Collections.Generic;
using UnityEngine;

namespace MagicWars
{
    /// <summary>Interfaz en pantalla (IMGUI): menú de modos, vida, recargas, marcadores, avisos y resultados.</summary>
    public sealed partial class ArenaHud : MonoBehaviour
    {
        ArenaSession session;
        float shownHealth = Wizard.MaxHealth, shownRival = Wizard.MaxHealth, deathTimer, lastHurtSeen = -10, hurtFlash;
        readonly float[] readyFlash = new float[4];
        readonly float[] previousWait = new float[4];
        PracticeTarget[] targets;
        GUIStyle label, shadow;
        Texture2D pixel, vignette, disc;
        float scale, w, h;

        /// <summary>Último fotograma en que se dibujó la interfaz (lo comprueba la prueba automática).</summary>
        public static int LastDrawFrame { get; private set; } = -1;
        /// <summary>Falso durante la prueba automática: los botones no reaccionan al ratón real.</summary>
        public static bool AcceptMouse = true;
        /// <summary>Posición en pantalla (píxeles, origen arriba a la izquierda) de los botones de ajustes, para las pruebas.</summary>
        public static readonly Dictionary<string, Rect> ScreenRects = new Dictionary<string, Rect>();

        void Mark(string key, Rect rect) => ScreenRects[key] = new Rect(rect.x * scale, rect.y * scale, rect.width * scale, rect.height * scale);

        void Awake() { session = GetComponent<ArenaSession>(); }

        void Update()
        {
            var player = session ? session.Player : null;
            float dt = Time.unscaledDeltaTime;
            hurtFlash = Mathf.Max(0, hurtFlash - dt * 2.5f);
            if (!player) return;
            if (player.LastHurtTime > lastHurtSeen) { lastHurtSeen = player.LastHurtTime; hurtFlash = 1; }
            if (player.LastHurtTime < 0) lastHurtSeen = -10; // nueva ronda
            // La barra "fantasma" baja con retraso para que se lea cuánto daño entró.
            shownHealth = Mathf.MoveTowards(shownHealth, player.Health, dt * (shownHealth - player.Health > 0 ? 60 : 400));
            var rival = ArenaWorld.Rival;
            if (rival) shownRival = Mathf.MoveTowards(shownRival, rival.Health, dt * (shownRival - rival.Health > 0 ? 60 : 400));
            deathTimer = player.IsDead ? deathTimer + dt : 0;
            float[] waits = { player.PrimaryWait, player.SecondaryWait, player.TertiaryWait, player.DashWait };
            for (int i = 0; i < 4; i++)
            {
                if (previousWait[i] > 0 && waits[i] <= 0) readyFlash[i] = 1;
                previousWait[i] = waits[i];
                readyFlash[i] = Mathf.Max(0, readyFlash[i] - dt * 3);
            }
        }

        // ---------- Utilidades de dibujo ----------

        void Styles()
        {
            if (pixel) return;
            pixel = Texture2D.whiteTexture;
            label = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = false, clipping = TextClipping.Overflow, richText = false };
            label.normal.textColor = Color.white;
            shadow = new GUIStyle(label);
            const int size = 64;
            vignette = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Viñeta" };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + .5f) / size * 2 - 1, dy = (y + .5f) / size * 2 - 1;
                    float r = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) * .6f + Mathf.Sqrt(dx * dx + dy * dy) * .4f;
                    vignette.SetPixel(x, y, new Color(1, 1, 1, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.55f, 1.05f, r))));
                }
            vignette.Apply();
            // Círculo suave para dibujar obstáculos redondos y puntos en la vista previa de las arenas.
            disc = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Círculo" };
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float d = new Vector2(x + .5f - 32, y + .5f - 32).magnitude;
                    disc.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(32 - d)));
                }
            disc.Apply();
        }

        void OnDestroy() { if (vignette) Destroy(vignette); if (disc) Destroy(disc); }

        void Box(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, pixel);
            GUI.color = Color.white;
        }

        void Text(Rect rect, string text, int size, Color color, TextAnchor anchor = TextAnchor.UpperLeft, bool bold = false)
        {
            label.fontSize = size;
            label.alignment = anchor;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            shadow.fontSize = size;
            shadow.alignment = anchor;
            shadow.fontStyle = label.fontStyle;
            shadow.normal.textColor = new Color(0, 0, 0, .75f * color.a);
            GUI.Label(new Rect(rect.x + 1.5f, rect.y + 1.5f, rect.width, rect.height), text, shadow);
            label.normal.textColor = color;
            GUI.Label(rect, text, label);
        }

        /// <summary>Botón con aspecto propio. Devuelve verdadero al pulsarlo.</summary>
        bool Button(Rect rect, string title, string detail, Color accent, bool enabled = true)
        {
            bool hover = enabled && rect.Contains(Event.current.mousePosition);
            Box(rect, hover ? new Color(.09f, .12f, .17f, .97f) : new Color(.05f, .07f, .1f, .95f));
            Box(new Rect(rect.x, rect.y, 5, rect.height), enabled ? accent : new Color(.3f, .32f, .36f));
            Text(new Rect(rect.x + 22, rect.y + 12, rect.width - 30, 30), title, 22, enabled ? Color.white : new Color(.6f, .62f, .66f), TextAnchor.UpperLeft, true);
            if (!string.IsNullOrEmpty(detail))
                Text(new Rect(rect.x + 22, rect.y + 44, rect.width - 30, 22), detail, 14, new Color(.72f, .78f, .84f, enabled ? 1 : .6f));
            return enabled && GUI.Button(rect, GUIContent.none, GUIStyle.none) && AcceptMouse;
        }

        static Color A(Color c, float a) => new Color(c.r, c.g, c.b, a);

        /// <summary>Convierte un punto del mundo a coordenadas de la interfaz escalada.</summary>
        bool ToGui(Vector3 world, out Vector2 point)
        {
            point = default;
            var cam = Camera.main;
            if (!cam) return false;
            var screen = cam.WorldToScreenPoint(world);
            if (screen.z <= 0) return false;
            point = new Vector2(screen.x / scale, (Screen.height - screen.y) / scale);
            return true;
        }

        // ---------- Dibujo ----------

        void OnGUI()
        {
            if (!session || !session.Player) return;
            Styles();
            LastDrawFrame = Time.frameCount;
            // Escala respecto a 1280x720, con un mínimo para que el texto siga legible en ventanas pequeñas.
            scale = Mathf.Clamp(Mathf.Min(Screen.width / 1280f, Screen.height / 720f), .62f, 4f);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one * scale);
            w = Screen.width / scale;
            h = Screen.height / scale;

            // Ventanas pequeñas (por ejemplo 800×600): la elección de clase, la sala local y la pausa se dibujan a tamaño real (texto más grande,
            // menos detalle en cada tarjeta y la descripción completa solo del hechizo que se edita); la sala de la batalla, algo más grande.
            if (scale < .8f && (session.ClassSelectOpen || session.RivalSelectOpen || session.LobbyOpen || session.GrimoireOpen || session.AcademyOpen || session.MagePickOpen || session.MenuOpen && !session.SettingsOpen)) Rescale(Mathf.Min(Screen.width / 800f, Screen.height / 600f));
            // Sala de la batalla en ventanas pequeñas: a tamaño real con su versión compacta (quién, clase, equipo y si está listo).
            else if (scale < .8f && session.BattleLobbyOpen) Rescale(Mathf.Min(Screen.width / 800f, Screen.height / 600f));
            if (session.SettingsOpen) { DrawSettings(); return; }
            bool redesign = !ArenaSession.Legacy;
            if (session.MenuOpen) { if (redesign) DrawPlayMenu(); else DrawMenu(); return; }
            if (session.MagePickOpen) { DrawMagePick(); return; }
            if (session.ClassSelectOpen) { DrawClassSelect(); return; }
            if (session.RivalSelectOpen) { DrawRivalSelect(); return; }
            if (session.GrimoireOpen) { if (redesign) DrawCodex(); else DrawGrimoire(); return; }
            if (session.AcademyOpen) { DrawAcademy(); return; }
            if (session.LobbyOpen) { DrawLocalLobby(); return; }
            if (session.BattleLobbyOpen) { if (redesign) DrawPlayLobby(); else DrawBattleLobby(); return; }
            var player = session.Player;
            if (!session.IsLocal && !session.IsBattle) DrawVignette(player);
            DrawWorldMarkers();
            DrawFloatingTexts();
            if (session.IsBattle && redesign)
            {
                // Combate del rediseño: la arena despejada; abajo tu vida y tus hechizos, arriba el objetivo.
                float keepScale = scale;
                if (scale < .8f) Rescale(Mathf.Min(Screen.width / 1000f, Screen.height / 750f));
                if (session.Duel && session.Duel.State != RoundState.Over) DrawPlayCombat(player);
                if (session.Duel) DrawPlayRound(session.Duel);
                if (scale != keepScale) Rescale(keepScale);
                if (session.Paused) DrawPause();
                return;
            }
            if (session.IsBattle)
            {
                DrawBattlePanels();
                DrawBattleBottom(player);
                if (session.Duel) DrawBattleRound(session.Duel);
                if (session.Paused) DrawPause();
                return;
            }
            DrawPlayerPanel(player);
            bool drill = Drill.Active && session.Mode == ArenaMode.Training;
            if (session.IsDuel) DrawDuelTop();
            else if (drill) DrawDrillPanel(player);
            else DrawTrainingCounter();
            // En ventanas pequeñas, las barras de hechizos se dibujan algo más grandes para que se lean.
            float keep = scale;
            if (scale < .8f) Rescale(Mathf.Min(Screen.width / 1000f, Screen.height / 750f));
            if (session.IsLocal) DrawLocalSkills(); else DrawSkills(player);
            if (scale != keep) Rescale(keep);
            if (session.IsDuel && session.Duel) DrawRound(session.Duel);
            if (session.Paused) DrawPause();
            else if (drill && Drill.Director && Drill.Director.Finished) DrawDrillResult(player);
            else if (session.Mode == ArenaMode.Training && player.IsDead) DrawTrainingDeath();
        }

        void DrawMenu()
        {
            Box(new Rect(0, 0, w, h), new Color(.02f, .03f, .055f, .86f));
            float cardW = Mathf.Min(640, w - 40);
            int count = ArenaSession.MenuCount;
            float cardH = h < 700 ? 50 : 54, step = h < 700 ? 55 : 61;
            float x = (w - cardW) / 2, y = Mathf.Max(10, (h - (92 + step * count + 30)) / 2);
            Text(new Rect(0, y, w, 52), "MAGIC WARS", 44, new Color(1, .79f, .43f), TextAnchor.MiddleCenter, true);
            Text(new Rect(0, y + 52, w, 24), "Elige un modo; después elegirás tu clase (ocho) y tus tres hechizos", 16, new Color(.75f, .8f, .86f), TextAnchor.MiddleCenter);
            float top = y + 90;
            var entries = new (string key, string title, string detail, Color accent)[]
            {
                ("entrenamiento", "1 · Arena de entrenamiento", "Muñecos y centinelas para practicar los hechizos", new Color(.98f, .55f, .16f)),
                ("duelo", "2 · Duelo de práctica", "Uno contra uno ante un mago de fuego controlado por la computadora", WizardLook.Rival.Hud),
                ("local", "3 · Duelo local", "Dos personas · teclado + mando o dos mandos", new Color(.35f, .85f, 1)),
                ("batalla", "4 · Batalla de magos", "De 2 a 6 · personas y bots · partida rápida o Copa de la Academia · equipos", BattleRoster.Colors[2]),
                ("grimorio", "5 · Grimorio", "Prueba cualquiera de los 40 hechizos en una situación preparada", new Color(.55f, 1, .78f)),
                ("academia", "6 · Pruebas de la Academia", "Ocho desafíos, uno por clase · " + Academy.DoneCount + " de " + Academy.Count + " superados", new Color(1, .82f, .4f)),
                ("ajustes", "7 · Ajustes", "Volumen, temblor de cámara y dificultad de los bots", new Color(.75f, .8f, .9f)),
                ("salir", "8 · Salir", null, new Color(.5f, .55f, .6f)),
            };
            for (int i = 0; i < count; i++)
            {
                var (key, title, detail, accent) = entries[i];
                var rect = new Rect(x, top + i * step, cardW, cardH);
                Mark("menu." + key, rect);
                if (Card(rect, title, detail, accent, i == session.MenuSelection, 20))
                {
                    if (i == 2) session.OpenLocalLobby();
                    else session.SelectMenu(i);
                }
            }
            int sel = Mathf.Clamp(session.MenuSelection, 0, count - 1);
            Text(new Rect(x - 25, top + sel * step + cardH / 2 - 14, 22, 28), "›", 24, Color.white, TextAnchor.MiddleCenter, true);
            Text(new Rect(0, top + count * step + 4, w, 22), "Mando: cruceta para elegir · A / Cruz para confirmar · O usa las teclas 1 a " + count, 13, new Color(.68f, .75f, .81f), TextAnchor.MiddleCenter);
        }

        // ---------- Elementos ----------

        static Color ElementColor(Element element) =>
            element == Element.Ice ? new Color(.55f, .9f, 1) : element == Element.Water ? new Color(.3f, .55f, 1) :
            element == Element.Wind ? new Color(.55f, 1, .78f) : element == Element.Lightning ? new Color(1, .86f, .3f) :
            element == Element.Earth ? new Color(.88f, .68f, .45f) : element == Element.Nature ? new Color(.5f, .92f, .4f) :
            element == Element.Shadow ? new Color(.78f, .55f, 1) : new Color(.98f, .55f, .16f);

        static string ElementTitle(Element element) =>
            element == Element.Ice ? "HIELO" : element == Element.Water ? "AGUA" : element == Element.Wind ? "VIENTO" : element == Element.Lightning ? "RAYO" :
            element == Element.Earth ? "TIERRA" : element == Element.Nature ? "NATURALEZA" : element == Element.Shadow ? "SOMBRA" : "FUEGO";

        /// <summary>Hechizos del trío (en el orden de los botones) con su descripción breve.</summary>
        static (string name, string info)[] ElementSkills(Element element, int[] trio = null)
        {
            var list = new (string, string)[SpellBook.Slots];
            for (int s = 0; s < SpellBook.Slots; s++) { var info = SpellBook.Get(SpellBook.SlotSpell(element, trio, s)); list[s] = (info.Name, info.Info()); }
            return list;
        }

        /// <summary>Etiqueta del botón de cada hueco (0, 1, 2) y de la esquiva (3) para teclado y ratón o para mando.</summary>
        public static string KeyLabel(int slot, bool pad) =>
            pad ? (slot == 0 ? "RT" : slot == 1 ? "LT" : slot == 2 ? "RB" : "A")
                : (slot == 0 ? "CLIC IZQ." : slot == 1 ? "Q / CLIC DER." : slot == 2 ? "E" : "ESPACIO");

        /// <summary>Botón del ratón con el que se ha pulsado un rectángulo: 0 izquierdo, 1 derecho, -1 ninguno.</summary>
        int ClickIn(Rect rect)
        {
            var e = Event.current;
            if (!AcceptMouse || e.type != EventType.MouseDown || !rect.Contains(e.mousePosition) || e.button > 1) return -1;
            e.Use();
            return e.button;
        }

        /// <summary>
        /// Icono de un hechizo: forma de fondo propia (círculo, cuadrado, rombo o hexágono) con el color de la clase y su símbolo.
        /// <paramref name="cooldown"/> (0..1) oscurece de abajo arriba la parte que falta de recarga.
        /// </summary>
        void SpellIcon(Rect r, SpellInfo info, Color accent, float cooldown = 0, bool dim = false)
        {
            // Estilo 04: si el hechizo ya tiene su dibujo de pocas formas, va en una teja azul pizarra.
            if (GameIcons.SpellArt(info.Id) != null)
            {
                Tile04(r, dim ? new Color(.1f, .12f, .19f, .85f) : SlateTile);
                float pad = r.width * .1f;
                SpellArt(new Rect(r.x + pad, r.y + pad, r.width - pad * 2, r.height - pad * 2), info.Id, dim ? .5f : 1);
                if (cooldown > 0) Box(new Rect(r.x, r.y, r.width, r.height * Mathf.Clamp01(cooldown)), new Color(0, 0, 0, .55f));
                return;
            }
            Color fill = dim ? new Color(.16f, .18f, .22f) : A(accent, .9f);
            switch (info.Shape)
            {
                case 0: GUI.color = new Color(0, 0, 0, .6f); GUI.DrawTexture(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), disc); GUI.color = fill; GUI.DrawTexture(r, disc); GUI.color = Color.white; break;
                case 2:
                    var m = GUI.matrix;
                    GUIUtility.RotateAroundPivot(45, r.center);
                    var inner = new Rect(r.center.x - r.width * .36f, r.center.y - r.height * .36f, r.width * .72f, r.height * .72f);
                    Box(new Rect(inner.x - 1, inner.y - 1, inner.width + 2, inner.height + 2), new Color(0, 0, 0, .6f));
                    Box(inner, fill);
                    GUI.matrix = m;
                    break;
                case 3:
                    Box(new Rect(r.x + r.width * .15f, r.y, r.width * .7f, r.height), fill);
                    Box(new Rect(r.x, r.y + r.height * .2f, r.width, r.height * .6f), fill);
                    break;
                default: Box(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), new Color(0, 0, 0, .6f)); Box(r, fill); break;
            }
            // Icono propio del hechizo (dibujado por el juego, sin depender de los símbolos de las fuentes de Windows).
            GUI.color = dim ? A(accent, .75f) : new Color(.05f, .06f, .09f);
            float inset = info.Shape == 2 ? .2f : .13f;
            GUI.DrawTexture(new Rect(r.x + r.width * inset, r.y + r.height * inset, r.width * (1 - inset * 2), r.height * (1 - inset * 2)), GameIcons.Spell(info.Id), ScaleMode.ScaleToFit);
            GUI.color = Color.white;
            if (cooldown > 0) Box(new Rect(r.x, r.y, r.width, r.height * Mathf.Clamp01(cooldown)), new Color(0, 0, 0, .55f));
        }

        /// <summary>Tarjeta pequeña de una clase (selección): nombre y sus hechizos. Devuelve verdadero si se pulsa.</summary>
        bool ClassCard(Rect rect, Element element, bool selected, string caption)
        {
            Color color = ElementColor(element);
            bool low = rect.height < 60;
            bool hover = AcceptMouse && rect.Contains(Event.current.mousePosition);
            Box(rect, selected ? new Color(.1f, .14f, .2f, .98f) : hover ? new Color(.08f, .1f, .15f, .97f) : new Color(.05f, .07f, .1f, .95f));
            Box(new Rect(rect.x, rect.y, rect.width, 4), selected ? color : A(color, .35f));
            if (selected)
            {
                Box(new Rect(rect.x, rect.y, 3, rect.height), color);
                Box(new Rect(rect.xMax - 3, rect.y, 3, rect.height), color);
                Box(new Rect(rect.x, rect.yMax - 3, rect.width, 3), color);
            }
            string title = ElementTitle(element);
            int titleSize = low ? 15 : rect.width < 150 ? (title.Length > 7 ? 14 : 17) : 21;
            // Icono propio de la clase delante del nombre: se reconoce por la forma, no solo por el color.
            float iconSize = low ? 18 : 22;
            // Si el nombre no cabe antes del número (NATURALEZA en tarjetas estrechas), se reduce la letra hasta que quepa.
            float titleRoom = rect.width - iconSize - 36;
            label.fontStyle = FontStyle.Bold;
            for (label.fontSize = titleSize; titleSize > 10 && label.CalcSize(new GUIContent(title)).x > titleRoom; label.fontSize = --titleSize) { }
            ClassIcon(new Rect(rect.x + 7, rect.y + (low ? 5 : 8), iconSize, iconSize), element, selected ? color : A(color, .8f));
            Text(new Rect(rect.x + iconSize + 11, rect.y + (low ? 5 : 8), titleRoom, 24), title, titleSize, selected ? color : Color.Lerp(color, Color.white, .3f), TextAnchor.UpperLeft, true);
            Text(new Rect(rect.x + 8, rect.y + 6, rect.width - 14, 20), caption, 12, Muted, TextAnchor.UpperRight, true);
            // Los iconos de sus hechizos en fila: se reconoce la clase sin leer.
            var spells = SpellBook.ForElement(element);
            float size = Mathf.Min(low ? 16 : 22, (rect.width - 16) / spells.Length - 3);
            for (int i = 0; i < spells.Length; i++)
                SpellIcon(new Rect(rect.x + 8 + i * (size + 3), rect.y + (low ? 26 : 40), size, size), SpellBook.Get(spells[i]), color, 0, !selected);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none) && AcceptMouse;
        }

        /// <summary>Tecla corta (huecos estrechos en ventanas pequeñas).</summary>
        static string KeyShort(int slot, bool pad) => pad ? (slot == 0 ? "RT" : slot == 1 ? "LT" : slot == 2 ? "RB" : "A") : (slot == 0 ? "CLIC" : slot == 1 ? "Q" : slot == 2 ? "E" : "ESP.");

        /// <summary>
        /// Editor del trío de hechizos (selección de clase y duelo local): tres huecos en el orden de sus botones y, debajo,
        /// los hechizos de la clase. Clic en un hueco: editarlo. Clic en un hechizo: ponerlo en el hueco editado.
        /// Abajo, el detalle completo del hechizo del hueco editado (en lugar de encoger el texto de todas las tarjetas).
        /// Con <paramref name="compact"/> las tarjetas no llevan la frase (solo icono, nombre y recarga). Devuelve el alto usado.
        /// </summary>
        float TrioEditor(Rect area, Element element, int[] trio, int editing, bool pad, string keyPrefix,
            System.Action<int> selectSlot, System.Action<int, int> setSpell, bool compact)
        {
            Color accent = ElementColor(element);
            var spells = SpellBook.ForElement(element);
            var loadout = SpellBook.Normalize(element, trio);
            float gap = 8, slotW = (area.width - gap * 2) / 3, slotH = compact ? 52 : 58;
            bool narrowSlots = slotW < 170;
            for (int s = 0; s < SpellBook.Slots; s++)
            {
                var r = new Rect(area.x + s * (slotW + gap), area.y, slotW, slotH);
                Mark(keyPrefix + ".hueco." + s, r);
                bool edit = s == editing;
                var info = SpellBook.Get(spells[loadout[s]]);
                Box(r, edit ? new Color(.12f, .16f, .23f, .98f) : new Color(.06f, .08f, .12f, .95f));
                if (edit) { Box(new Rect(r.x, r.y, r.width, 3), accent); Box(new Rect(r.x, r.yMax - 3, r.width, 3), accent); }
                float icon = slotH - 18;
                SpellIcon(new Rect(r.x + 7, r.y + 9, icon, icon), info, accent);
                float tx = r.x + icon + 14;
                string slotLabel = narrowSlots ? (s + 1) + " · " + KeyShort(s, pad) : (s + 1) + " · " + KeyLabel(s, pad) + (edit ? "   ◄ EDITANDO" : "");
                Text(new Rect(tx, r.y + 5, r.xMax - tx - 4, 18), slotLabel, narrowSlots ? 12 : 11, edit ? accent : Muted, TextAnchor.UpperLeft, true);
                Text(new Rect(tx, r.y + 22, r.xMax - tx - 4, 22), narrowSlots ? info.Short : info.Name, compact ? 15 : 16, Color.white, TextAnchor.UpperLeft, true);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none) && AcceptMouse) selectSlot(s);
            }
            // Los hechizos de la clase: icono, nombre y recarga (y la frase de su efecto si cabe).
            float top = area.y + slotH + 10;
            int n = spells.Length;
            float cw = (area.width - gap * (n - 1)) / n, ch = compact ? 64 : 104;
            bool tiny = cw < 160;
            for (int i = 0; i < n; i++)
            {
                var info = SpellBook.Get(spells[i]);
                int inSlot = System.Array.IndexOf(loadout, i);
                var r = new Rect(area.x + i * (cw + gap), top, cw, ch);
                Mark(keyPrefix + ".hechizo." + i, r);
                bool hover = AcceptMouse && r.Contains(Event.current.mousePosition);
                Box(r, inSlot >= 0 ? new Color(.1f, .14f, .2f, .97f) : hover ? new Color(.09f, .11f, .16f, .95f) : new Color(.05f, .07f, .1f, .92f));
                Box(new Rect(r.x, r.y, 3, r.height), inSlot >= 0 ? accent : A(accent, .25f));
                if (tiny)
                {
                    // Tarjeta estrecha: icono arriba, nombre corto y botón (o recarga) debajo, todo centrado.
                    SpellIcon(new Rect(r.center.x - 13, r.y + 5, 26, 26), info, accent, 0, inSlot < 0);
                    Text(new Rect(r.x + 2, r.y + 32, r.width - 4, 16), info.Short, 13, Color.white, TextAnchor.UpperCenter, true);
                    Text(new Rect(r.x + 2, r.y + 47, r.width - 4, 15), inSlot >= 0 ? "botón " + (inSlot + 1) : info.Cooldown().ToString("0.0#") + " s", 11, inSlot >= 0 ? accent : Muted, TextAnchor.UpperCenter, inSlot >= 0);
                }
                else
                {
                    SpellIcon(new Rect(r.x + 8, r.y + 8, 28, 28), info, accent, 0, inSlot < 0);
                    Text(new Rect(r.x + 42, r.y + 6, r.width - 46, 18), info.Name, 14, Color.white, TextAnchor.UpperLeft, true);
                    Text(new Rect(r.x + 42, r.y + 24, r.width - 46, 16), (inSlot >= 0 ? "en el botón " + (inSlot + 1) + " · " : "") + info.Cooldown().ToString("0.0#") + " s", 12, inSlot >= 0 ? accent : Muted, TextAnchor.UpperLeft, inSlot >= 0);
                    if (!compact)
                    {
                        var style = new GUIStyle(label) { wordWrap = true, fontSize = 12, alignment = TextAnchor.UpperLeft, fontStyle = FontStyle.Normal };
                        style.normal.textColor = new Color(.8f, .84f, .9f);
                        GUI.Label(new Rect(r.x + 8, r.y + 42, r.width - 12, r.height - 44), info.Info(), style);
                    }
                }
                int click = ClickIn(r);
                if (click >= 0) setSpell(editing, i);
            }
            // Detalle del hechizo del hueco editado: frase completa, cómo se lanza y su recarga.
            var edited = SpellBook.Get(spells[loadout[Mathf.Clamp(editing, 0, 2)]]);
            float dy = top + ch + 8, dh = compact ? 64 : 50;
            Box(new Rect(area.x, dy, area.width, dh), new Color(.05f, .07f, .1f, .92f));
            Box(new Rect(area.x, dy, 3, dh), accent);
            SpellIcon(new Rect(area.x + 10, dy + 9, 30, 30), edited, accent);
            string head = area.width < 500 ? "Botón " + (editing + 1) + " (" + KeyShort(editing, pad) + "): " + edited.Name + " · " + edited.Cooldown().ToString("0.0#") + " s"
                : "Botón " + (editing + 1) + " (" + KeyLabel(editing, pad) + "): " + edited.Name + " · " + edited.AimLabel + " · recarga " + edited.Cooldown().ToString("0.0#") + " s";
            Text(new Rect(area.x + 48, dy + 4, area.width - 56, 18), head, 14, accent, TextAnchor.UpperLeft, true);
            var detail = new GUIStyle(label) { wordWrap = true, fontSize = 14, alignment = TextAnchor.UpperLeft, fontStyle = FontStyle.Normal };
            detail.normal.textColor = Color.white;
            GUI.Label(new Rect(area.x + 48, dy + 23, area.width - 56, dh - 24), edited.Info(), detail);
            return dy + dh - area.y;
        }

        void DrawClassSelect()
        {
            Box(new Rect(0, 0, w, h), new Color(.02f, .03f, .055f, .93f));
            bool duel = session.PendingMode == ArenaMode.Duel;
            bool small = w < 1000;
            int count = ArenaSession.Selectable.Length, cols = small ? 4 : count;
            float gap = small ? 8 : 10, margin = small ? 12 : 24, cardW = (w - margin * 2 - gap * (cols - 1)) / cols, cardH = small ? 48 : 72;
            float y = small ? 4 : Mathf.Max(8, h / 2 - 330);
            Text(new Rect(0, y, w, 36), "ELIGE TU CLASE Y TRES HECHIZOS", small ? 24 : 30, new Color(1, .79f, .43f), TextAnchor.MiddleCenter, true);
            Text(new Rect(0, y + (small ? 30 : 38), w, 20), duel ? "Duelo de práctica · después eliges a tu rival (o «Jugar ya» contra el mago de Fuego)" : "Arena de entrenamiento", 14, Muted, TextAnchor.MiddleCenter);
            float cy = y + (small ? 54 : 64);
            for (int i = 0; i < count; i++)
            {
                var element = ArenaSession.Selectable[i];
                var rect = new Rect(margin + (i % cols) * (cardW + gap), cy + (i / cols) * (cardH + 6), cardW, cardH);
                Mark("clase." + element, rect);
                if (ClassCard(rect, element, session.ClassSelection == element, (i + 1).ToString())) session.HighlightClass(element);
            }
            var chosen = session.ClassSelection;
            bool pad = LocalPlayers.SoloUsesPad;
            float sy = cy + Mathf.CeilToInt(count / (float)cols) * (cardH + 6) + 6;
            Text(new Rect(margin, sy, w - margin * 2, 22), ElementTitle(chosen) + " · " + SpellBook.TrioName(chosen, session.ClassTrio) + (SpellBook.IsDefault(chosen, session.ClassTrio) ? "   (trío recomendado)" : ""), 15, ElementColor(chosen), TextAnchor.UpperLeft, true);
            var editor = new Rect(margin, sy + 24, w - margin * 2, 300);
            float used = TrioEditor(editor, chosen, session.ClassTrio, session.ClassEditSlot, pad, "clase", session.SelectClassEditSlot, session.SetClassSpell, small);
            float fy = editor.y + used + 10;
            float bw = Mathf.Min(300, (w - margin * 2 - gap) / 2), bh = small ? 48 : 56;
            var start = new Rect(w / 2 - bw - gap / 2, fy, bw, bh);
            var recommend = new Rect(w / 2 + gap / 2, fy, bw, bh);
            Mark("clase.confirmar", start);
            Mark("clase.recomendado", recommend);
            if (Button(start, duel ? "Siguiente: tu rival" : "Entrar con " + ElementTitle(chosen).ToLowerInvariant(), pad ? "A / Cruz" : "Enter", ElementColor(chosen))) session.ConfirmClass(chosen);
            if (Button(recommend, "Trío recomendado", pad ? "Y / Triángulo" : "H", new Color(.75f, .8f, .9f))) session.RecommendClassTrio();
            fy += bh + 8;
            if (small)
            {
                Text(new Rect(0, fy, w, 18), pad ? "Cruceta ◄ ►: clase · Cruceta ▲ ▼: botón que editas · Stick derecho ◄ ►: su hechizo" : "← / →: clase · Tab: botón que editas · Z / C: su hechizo · clic en un hueco o en un hechizo", 13, Color.white, TextAnchor.MiddleCenter, true);
                Text(new Rect(0, fy + 19, w, 18), pad ? "Y: recomendado · A: entrar · B: volver" : "H: recomendado · Enter: entrar · Esc: volver · 1 a " + count + ": entrar con el trío recomendado", 13, Color.white, TextAnchor.MiddleCenter, true);
                Text(new Rect(0, fy + 38, w, 18), "La esquiva (" + KeyLabel(3, pad) + ") es común a todas las clases y tiene su propia recarga", 12, Muted, TextAnchor.MiddleCenter);
                return;
            }
            Text(new Rect(0, fy, w, 20), pad ? "Cruceta ◄ ►: clase · Cruceta ▲ ▼: botón que editas · Stick derecho ◄ ►: su hechizo · Y: recomendado · A: entrar · B: volver"
                : "← / →: clase · Tab: botón que editas · Z / C: su hechizo · clic en un hueco o en un hechizo · H: recomendado · Enter: entrar · Esc: volver", 13, Color.white, TextAnchor.MiddleCenter, true);
            Text(new Rect(0, fy + 21, w, 20), "1 a " + count + ": entrar directamente con el trío recomendado · la esquiva (" + KeyLabel(3, pad) + ") es común a todas las clases y tiene su propia recarga", 12, Muted, TextAnchor.MiddleCenter);
        }

        void DrawLocalLobby()
        {
            Box(new Rect(0, 0, w, h), new Color(.02f, .03f, .055f, .94f));
            bool small = w < 1000;
            float margin = small ? 10 : 20, gap = small ? 10 : 16, cw = (w - margin * 2 - gap) / 2;
            float panelH = 404;
            float y = Mathf.Max(4, (h - (112 + panelH + 50)) / 2);
            Text(new Rect(0, y, w, 40), "DUELO LOCAL", small ? 26 : 32, Color.white, TextAnchor.MiddleCenter, true);
            float lw = Mathf.Min(520, w - 40);
            var layout = new Rect((w - lw) / 2, y + 42, lw, 44);
            if (Button(layout, LocalPlayers.TwoPads ? "Dos mandos" : "Teclado y ratón + un mando", "X o clic aquí para cambiar la combinación", new Color(.35f, .85f, 1)))
                session.ToggleLocalLayout();
            for (int i = 1; i <= 2; i++)
            {
                float x = margin + (i - 1) * (cw + gap), sy = y + 112;
                var panel = new Rect(x, sy, cw, panelH);
                bool keyboardPlayer = i == 1 && !LocalPlayers.TwoPads;
                bool connected = keyboardPlayer || LocalPlayers.Connected(LocalPlayers.GetPad(i));
                bool ready = LocalPlayers.Confirmed[i - 1];
                Color color = i == 1 ? WizardLook.FirstMarker : WizardLook.SecondMarker;
                var element = ArenaWorld.ChosenElements[i - 1];
                Mark("local.j" + i, panel);
                Box(panel, new Color(.05f, .07f, .11f, .96f));
                Box(new Rect(x, sy, 5, panel.height), color);
                Text(new Rect(x + 14, sy + 8, cw - 28, 26), "JUGADOR " + i, small ? 18 : 20, color, TextAnchor.UpperLeft, true);
                Text(new Rect(x + 14, sy + 34, cw - 28, 18), LocalPlayers.Label(i), 13, Color.white);
                // Estado: sin mando · editando el botón N · confirmado.
                int editSlot = LocalPlayers.EditSlot[i - 1];
                string state = !connected ? "SIN MANDO · pulsa A para unirte" : ready ? "✓ CONFIRMADO" : small ? "EDITA EL BOTÓN " + (editSlot + 1) + " (" + KeyShort(editSlot, !keyboardPlayer) + ")"
                    : "EDITANDO EL BOTÓN " + (editSlot + 1) + " (" + KeyLabel(editSlot, !keyboardPlayer) + ")";
                float stw = Mathf.Min(316, cw - 150);
                var stateRect = new Rect(x + cw - stw - 12, sy + 10, stw, 26);
                Mark("local.estado." + i, stateRect);
                Box(stateRect, ready ? new Color(.25f, .75f, .4f, .95f) : connected ? new Color(.14f, .17f, .23f) : new Color(.35f, .15f, .15f));
                Text(stateRect, state, small ? 12 : 13, ready ? new Color(.03f, .08f, .04f) : Color.white, TextAnchor.MiddleCenter, true);
                // Clase: ◄ NOMBRE ►
                var classRect = new Rect(x + 14, sy + 58, cw - 28, 32);
                Box(classRect, new Color(.09f, .11f, .16f));
                Text(classRect, "◄   " + ElementTitle(element) + "   ►", 18, ElementColor(element), TextAnchor.MiddleCenter, true);
                if (keyboardPlayer)
                {
                    var leftHalf = new Rect(classRect.x, classRect.y, classRect.width / 2, classRect.height);
                    var rightHalf = new Rect(classRect.center.x, classRect.y, classRect.width / 2, classRect.height);
                    if (GUI.Button(leftHalf, GUIContent.none, GUIStyle.none) && AcceptMouse) session.SetLocalElement(1, ArenaSession.Step(element, -1));
                    if (GUI.Button(rightHalf, GUIContent.none, GUIStyle.none) && AcceptMouse) session.SetLocalElement(1, ArenaSession.Step(element, 1));
                }
                int player = i;
                float used = TrioEditor(new Rect(x + 14, sy + 98, cw - 28, 300), element, ArenaWorld.ChosenTrios[i - 1], editSlot, !keyboardPlayer, "local" + i,
                    s => { if (keyboardPlayer) LocalPlayers.EditSlot[player - 1] = s; }, (s, idx) => { if (keyboardPlayer) session.SetLocalSpell(player, s, idx); }, true);
                float hy = sy + 98 + used + 8;
                if (keyboardPlayer)
                {
                    Text(new Rect(x + 14, hy, cw - 28, 18), "A / D: clase · Tab: botón · Z / C: hechizo", 13, Muted, TextAnchor.UpperLeft);
                    Text(new Rect(x + 14, hy + 19, cw - 28, 18), "H: recomendado · Enter: confirmar", 13, Muted, TextAnchor.UpperLeft);
                }
                else
                {
                    Text(new Rect(x + 14, hy, cw - 28, 18), "Cruceta ◄ ►: clase · ▲ ▼: botón · stick der. ◄ ►: hechizo", 13, Muted, TextAnchor.UpperLeft);
                    Text(new Rect(x + 14, hy + 19, cw - 28, 18), "Y: recomendado · A / Start: confirmar", 13, Muted, TextAnchor.UpperLeft);
                }
                Text(new Rect(x + 14, hy + 38, cw - 28, 18), "Esquiva: " + KeyLabel(3, !keyboardPlayer) + " (común, con su propia recarga)", 12, Muted, TextAnchor.UpperLeft);
            }
            float by = y + 112 + panelH + 8;
            bool both = LocalPlayers.Confirmed[0] && LocalPlayers.Confirmed[1];
            Text(new Rect(0, by, w, 22), both ? "¡Los dos han confirmado! Empieza el duelo" : small ? "El duelo empieza cuando los dos confirman · Esc / B: volver" : "El duelo empieza cuando los dos jugadores confirman · Esc / B: volver · podéis llevar la misma clase con tríos distintos", 14, both ? new Color(.5f, 1, .6f) : Color.white, TextAnchor.MiddleCenter, true);
            Text(new Rect(0, by + 22, w, 20), small ? "A / Cruz en cada mando para unirte · X: cambiar la combinación" : "Pulsa A / Cruz en cada mando para unirte · con dos mandos: X / Cuadrado cambia la combinación", 12, Muted, TextAnchor.MiddleCenter);
        }

        void DrawLocalSkills()
        {
            float cw = Mathf.Min(470, (w - 45) / 2);
            for (int i = 0; i < 2; i++)
            {
                var wizard = i == 0 ? session.Player : ArenaWorld.Rival;
                if (!wizard) continue;
                float x = i == 0 ? 15 : w - cw - 15;
                bool pad = LocalPlayers.UsesPad(i + 1);
                Box(new Rect(x, h - 74, cw, 58), new Color(.025f, .04f, .065f, .95f));
                Box(new Rect(x, h - 74, 4, 58), wizard.Look.Marker);
                Text(new Rect(x + 10, h - 72, 80, 20), "J" + (i + 1), 15, wizard.Look.Marker, TextAnchor.UpperLeft, true);
                CompactSkills(new Rect(x + 40, h - 70, cw - 48, 50), wizard, pad);
            }
        }

        /// <summary>Tres hechizos en el orden de sus botones y la esquiva aparte, en pequeño (duelo local y batalla con mando).</summary>
        void CompactSkills(Rect r, Wizard wizard, bool pad)
        {
            if (!wizard.Kit) return;
            float slot = (r.width - 12) / 4;
            for (int s = 0; s < 4; s++)
            {
                bool dodge = s == 3;
                float wait = dodge ? wizard.DashWait : wizard.SlotWait(s);
                float dur = dodge ? Wizard.DashCooldown : Mathf.Max(.01f, wizard.Kit.SlotCooldown(s));
                var cell = new Rect(r.x + s * slot + (dodge ? 12 : 0), r.y, slot - 4, r.height);
                Box(cell, dodge ? new Color(.1f, .1f, .14f) : new Color(.06f, .08f, .12f));
                if (dodge) Box(new Rect(cell.x - 7, cell.y + 6, 2, cell.height - 12), new Color(.4f, .45f, .55f));
                var info = dodge ? null : wizard.Kit.SlotInfo(s);
                Color accent = dodge ? new Color(.9f, .92f, 1) : wizard.Kit.Accent;
                if (!dodge) SpellIcon(new Rect(cell.x + 4, cell.y + 4, 22, 22), info, accent, wait / dur);
                else Text(new Rect(cell.x + 4, cell.y + 3, 22, 22), "»", 20, accent, TextAnchor.MiddleCenter, true);
                Text(new Rect(cell.x + 30, cell.y + 3, cell.width - 32, 16), KeyLabel(s, pad), 10, Muted, TextAnchor.UpperLeft, true);
                Text(new Rect(cell.x + 30, cell.y + 15, cell.width - 32, 16), dodge ? "Esquiva" : info.Short, 12, Color.white, TextAnchor.UpperLeft, true);
                Text(new Rect(cell.x + 4, cell.y + 30, cell.width - 8, 16), wait <= 0 ? "LISTO" : wait.ToString("0.0") + " s", 12, wait <= 0 ? new Color(.55f, 1, .6f) : new Color(.85f, .88f, .92f), TextAnchor.UpperLeft, true);
                Box(new Rect(cell.x, cell.yMax - 3, cell.width * Mathf.Clamp01(1 - wait / dur), 3), wait <= 0 ? new Color(.55f, 1, .6f) : accent);
            }
        }

        void DrawVignette(Wizard player)
        {
            float low = player.Health > 0 && player.Health <= Wizard.MaxHealth * .3f ? .25f + Mathf.Sin(Time.unscaledTime * 5) * .12f : 0;
            float alpha = Mathf.Max(hurtFlash * .75f, low);
            if (alpha <= 0.01f) return;
            GUI.color = new Color(.85f, .05f, .05f, alpha);
            GUI.DrawTexture(new Rect(0, 0, w, h), vignette, ScaleMode.StretchToFill);
            GUI.color = Color.white;
        }

        void HealthPanel(Rect panel, string title, Wizard wizard, float ghost, bool alignRight)
        {
            var look = wizard.Look;
            Box(panel, new Color(.035f, .055f, .08f, .9f));
            Box(new Rect(alignRight ? panel.xMax - 4 : panel.x, panel.y, 4, panel.height), look.Marker);
            Text(new Rect(panel.x + 14, panel.y + 3, panel.width - 28, 22), title, 13, Color.Lerp(look.Marker, Color.white, .35f), alignRight ? TextAnchor.UpperRight : TextAnchor.UpperLeft, true);
            string status = (wizard.IsSlowed ? "LENTO " + wizard.SlowRemaining.ToString("0.0") + " s" : "") + (wizard.OnIce ? (wizard.IsSlowed ? " · " : "") + "RESBALA" : "");
            if (status.Length > 0)
                Text(new Rect(panel.x + 14, panel.y + 3, panel.width - 28, 22), status, 12, new Color(.7f, .92f, 1), alignRight ? TextAnchor.UpperLeft : TextAnchor.UpperRight, true);
            float barW = panel.width - 120;
            var bar = new Rect(alignRight ? panel.xMax - 14 - barW : panel.x + 14, panel.y + 30, barW, 16);
            float health = wizard.Health / (float)Wizard.MaxHealth;
            bool low = health <= .3f && health > 0;
            Box(bar, new Color(.16f, .19f, .23f));
            Box(new Rect(bar.x, bar.y, bar.width * ghost / Wizard.MaxHealth, bar.height), new Color(1, .93f, .8f, .85f));
            Color fill = low ? Color.Lerp(look.Marker, Color.white, Mathf.PingPong(Time.unscaledTime * 3, 1) * .5f) : look.Marker;
            Box(new Rect(bar.x, bar.y, bar.width * health, bar.height), fill);
            for (int i = 1; i < 4; i++) Box(new Rect(bar.x + bar.width * i / 4f, bar.y, 1, bar.height), new Color(0, 0, 0, .35f));
            var numbers = alignRight ? new Rect(panel.x + 10, panel.y + 27, 96, 22) : new Rect(bar.xMax + 10, panel.y + 27, 100, 22);
            Text(numbers, wizard.Health + " / " + Wizard.MaxHealth, 16, low ? new Color(1, .55f, .45f) : Color.white, alignRight ? TextAnchor.UpperLeft : TextAnchor.UpperLeft, true);
        }

        void DrawPlayerPanel(Wizard player)
        {
            float panelW = Mathf.Min(360, w * .4f);
            string element = ElementTitle(player.Element);
            string title = session.IsDuel ? (session.IsLocal ? "JUGADOR 1 · " + element : "TÚ · APRENDIZ DE " + element) : "MAGIC WARS  ·  APRENDIZ DE " + element;
            HealthPanel(new Rect(14, 10, panelW, 58), title, player, shownHealth, false);
        }

        void DrawDuelTop()
        {
            var rival = ArenaWorld.Rival;
            float panelW = Mathf.Min(360, w * .4f);
            if (rival) HealthPanel(new Rect(w - panelW - 14, 10, panelW, 58), (session.IsLocal ? "JUGADOR 2 · " + ElementTitle(rival.Element) : "RIVAL · " + ElementTitle(rival.Element) + " (IA)"), rival, shownRival, true);
            var duel = session.Duel;
            if (!duel) return;
            float cw = 210;
            float y = w - panelW * 2 - 28 > cw + 20 ? 10 : 76;
            var center = new Rect((w - cw) / 2, y, cw, 48);
            Box(center, new Color(.035f, .055f, .08f, .9f));
            Text(new Rect(center.x, y + 3, cw, 18), "RONDA " + duel.Round, 12, new Color(.68f, .75f, .81f), TextAnchor.UpperCenter, true);
            Text(new Rect(center.x, y + 20, cw / 2 - 14, 26), (session.IsLocal ? "J1 " : "Tú ") + duel.PlayerWins, 18, WizardLook.Player.Hud, TextAnchor.UpperRight, true);
            Text(new Rect(center.x + cw / 2 - 14, y + 20, 28, 26), "–", 18, Color.white, TextAnchor.UpperCenter, true);
            Text(new Rect(center.x + cw / 2 + 14, y + 20, cw / 2 - 14, 26), duel.RivalWins + (session.IsLocal ? " J2" : " Rival"), 18, WizardLook.Rival.Hud, TextAnchor.UpperLeft, true);
        }

        void DrawTrainingCounter()
        {
            float boxW = Mathf.Min(230, w * .3f);
            var counter = new Rect(w - boxW - 14, 10, boxW, 58);
            Box(counter, new Color(.035f, .055f, .08f, .9f));
            Text(new Rect(counter.x + 12, 13, boxW - 20, 20), "OBJETIVOS ABATIDOS", 12, new Color(.68f, .75f, .81f), TextAnchor.UpperLeft, true);
            float pop = session.CounterPop;
            Text(new Rect(counter.x + 12, 28, boxW - 24, 40), session.Defeated.ToString(), Mathf.RoundToInt(28 + pop * 12), Color.Lerp(Color.white, new Color(1, .8f, .35f), pop), TextAnchor.MiddleLeft, true);
            Text(new Rect(counter.x, 42, boxW - 12, 20), "reaparecen en " + PracticeTarget.RespawnTime.ToString("0") + " s", 12, new Color(.68f, .75f, .81f), TextAnchor.UpperRight);
        }

        void DrawSkills(Wizard player)
        {
            // Tres hechizos en el orden de sus botones y, separada, la esquiva (común a todas las clases, con su propia recarga).
            float gap = 10, dodgeGap = 26;
            float cardW = Mathf.Min(205, (w - 40 - gap * 2 - dodgeGap) / 4);
            float total = cardW * 4 + gap * 2 + dodgeGap;
            float x = (w - total) / 2, y = h - 86;
            bool pad = (player.Brain as PlayerWizardInput)?.UsesGamepad == true;
            var kit = player.Kit;
            accent = kit ? kit.Accent : new Color(.98f, .55f, .16f);
            for (int s = 0; s < SpellBook.Slots; s++)
                Skill(new Rect(x + s * (cardW + gap), y, cardW, 58), s, KeyLabel(s, pad), kit ? kit.SlotInfo(s) : null, player.SlotWait(s), kit ? kit.SlotCooldown(s) : 1);
            var dodge = new Rect(x + 3 * (cardW + gap) - gap + dodgeGap, y, cardW, 58);
            Box(new Rect(dodge.x - dodgeGap / 2 - 1, y + 8, 2, 42), new Color(.45f, .5f, .6f));
            Skill(dodge, 3, KeyLabel(3, pad), null, player.DashWait, Wizard.DashCooldown);
            Mark("hud.esquiva", dodge);
            string hint = pad ? "Stick izq.: mover · Stick der.: apuntar · Start / Options: pausa" : w > 820 ? "WASD / flechas: mover    Ratón: apuntar    Esc: pausa    R: reiniciar" : "Esc: pausa · R: reiniciar";
            bool drillHint = Drill.Active && session.Mode == ArenaMode.Training;
            if (drillHint) hint = DrillHint(pad);
            Text(new Rect(0, h - 25, w, 20), hint, drillHint && w <= 1000 ? 14 : 12, new Color(.68f, .75f, .81f, .9f), TextAnchor.UpperCenter);
        }

        Color accent = new Color(.98f, .55f, .16f);

        void Skill(Rect rect, int index, string key, SpellInfo info, float wait, float duration)
        {
            bool ready = wait <= 0;
            bool dodge = info == null;
            Color tint = dodge ? new Color(.9f, .92f, 1) : accent;
            duration = Mathf.Max(.01f, duration);
            Mark("hud.hueco." + index, rect);
            Box(rect, dodge ? new Color(.07f, .07f, .1f, .95f) : new Color(.035f, .055f, .08f, .94f));
            if (readyFlash[index] > 0) Box(rect, A(Color.Lerp(tint, Color.white, .3f), readyFlash[index] * .45f));
            if (!ready) Box(new Rect(rect.x, rect.y, rect.width, rect.height * Mathf.Clamp01(wait / duration)), new Color(0, 0, 0, .35f));
            Box(new Rect(rect.x, rect.y, 3, rect.height), ready ? tint : new Color(.35f, .38f, .43f));
            if (!dodge) SpellIcon(new Rect(rect.x + 8, rect.y + 12, 32, 32), info, tint, wait / duration);
            else Text(new Rect(rect.x + 8, rect.y + 12, 32, 32), "»", 28, tint, TextAnchor.MiddleCenter, true);
            Text(new Rect(rect.x + 46, rect.y + 6, rect.width - 52, 18), key, 11, A(Color.Lerp(tint, Color.white, .35f), ready ? 1 : .6f), TextAnchor.UpperLeft, true);
            Text(new Rect(rect.x + 46, rect.y + 24, rect.width - 52, 24), dodge ? "Esquiva" : info.Name, rect.width < 170 ? 13 : 15, ready ? Color.white : new Color(.7f, .73f, .78f), TextAnchor.UpperLeft, true);
            Text(new Rect(rect.x + 8, rect.y + 6, rect.width - 14, 18), ready ? "LISTO" : wait.ToString("0.0") + " s", 12, ready ? new Color(.55f, 1, .6f) : new Color(.85f, .88f, .92f), TextAnchor.UpperRight, true);
            Box(new Rect(rect.x, rect.yMax - 4, rect.width, 4), new Color(.12f, .14f, .17f));
            Box(new Rect(rect.x, rect.yMax - 4, rect.width * Mathf.Clamp01(1 - wait / duration), 4), ready ? new Color(.55f, 1, .6f) : tint);
        }

        void DrawWorldMarkers()
        {
            if (session.Mode == ArenaMode.Training)
            {
                if (targets == null || targets.Length == 0 || !targets[0]) targets = FindObjectsByType<PracticeTarget>();
                foreach (var target in targets)
                {
                    if (!target) continue;
                    if (!ToGui(target.transform.position + Vector3.up * 2.15f, out var p)) continue;
                    if (!target.Alive)
                    {
                        if (target.RespawnRemaining > 0 && target.RespawnRemaining < PracticeTarget.RespawnTime - .4f && ToGui(target.transform.position, out var ground))
                            Text(new Rect(ground.x - 30, ground.y - 34, 60, 30), Mathf.CeilToInt(target.RespawnRemaining).ToString(), 20, target.Hostile ? new Color(1, .5f, .55f) : new Color(.5f, 1, .95f), TextAnchor.MiddleCenter, true);
                        continue;
                    }
                    float barW = 64;
                    Box(new Rect(p.x - barW / 2 - 1, p.y - 1, barW + 2, 8), new Color(.02f, .03f, .05f, .9f));
                    bool recent = Time.time - target.LastHitTime < .15f;
                    Color fill = recent ? Color.white : target.Hostile ? new Color(.94f, .26f, .28f) : new Color(.2f, .85f, .8f);
                    Box(new Rect(p.x - barW / 2, p.y, barW * target.Health / PracticeTarget.MaxHealth, 6), fill);
                    if (target.ShotCharge > 0)
                    {
                        float blink = Mathf.Sin(Time.time * 30) > 0 ? 1 : .55f;
                        Text(new Rect(p.x - 80, p.y - 26, 160, 22), "¡VA A DISPARAR!", 14, new Color(1, .45f, .45f, blink), TextAnchor.MiddleCenter, true);
                    }
                    var director = Drill.Director;
                    if (director && director.Shooter == target && director.WindowLeft > 0)
                        Text(new Rect(p.x - 90, p.y - 28, 180, 24), "¡ABIERTO! " + director.WindowLeft.ToString("0.0") + " s", 16, new Color(.85f, 1, .95f), TextAnchor.MiddleCenter, true);
                }
            }
            // Muros de hielo: vida, tiempo restante y aviso de que se derriten.
            foreach (var wall in IceWall.Active)
            {
                if (!wall || wall.State == IceWall.Phase.Gone) continue;
                if (!ToGui(wall.Top + Vector3.up * .45f, out var top)) continue;
                float bw = 58;
                if (wall.State == IceWall.Phase.Warning)
                {
                    Text(new Rect(top.x - 70, top.y - 14, 140, 20), "MURO DE HIELO…", 12, A(wall.Look.Light, .85f), TextAnchor.MiddleCenter, true);
                    continue;
                }
                Box(new Rect(top.x - bw / 2 - 1, top.y - 1, bw + 2, 8), new Color(.02f, .03f, .05f, .9f));
                bool hit = Time.time - wall.LastHitTime < .12f;
                Box(new Rect(top.x - bw / 2, top.y, bw * wall.Health / Mathf.Max(1, wall.MaxHealth), 6), hit ? Color.white : new Color(.55f, .88f, 1));
                Box(new Rect(top.x - bw / 2, top.y + 8, bw * wall.Remaining / Mathf.Max(.01f, wall.Duration), 2), new Color(.85f, .92f, 1, .7f));
                if (Time.time - wall.LastFireHit < .9f)
                {
                    float blink = Mathf.Sin(Time.time * 30) > 0 ? 1 : .55f;
                    Text(new Rect(top.x - 80, top.y - 22, 160, 20), "¡SE DERRITE!", 13, new Color(1, .62f, .3f, blink), TextAnchor.MiddleCenter, true);
                }
            }
            // Marcador de cada mago: siempre visible, aunque quede tapado por una columna.
            foreach (var wizard in ArenaWorld.Wizards)
            {
                if (!wizard || wizard.IsDead || !ToGui(wizard.transform.position + Vector3.up * 2.55f, out var head)) continue;
                var look = wizard.Look;
                bool battle = session.IsBattle && wizard.Slot >= 0;
                // En el resultado de la batalla, la clasificación ocupa el centro: sin etiquetas encima.
                if (battle && session.Duel && session.Duel.State == RoundState.Over) continue;
                float barW = battle ? 62 : wizard.IsLocalPlayer ? 54 : 64, barH = battle ? 6 : 5;
                Box(new Rect(head.x - barW / 2 - 1, head.y - 1, barW + 2, barH + 2), new Color(.02f, .03f, .05f, .9f));
                // Rediseño: aliados en verde y rivales en rojo (con equipos, o con una sola persona); tú con tu color.
                Color headColor = look.Marker;
                var me = session.Player;
                if (battle && !ArenaSession.Legacy && wizard != me && me && (BattleRoster.TeamMode || BattleRoster.Humans == 1))
                    headColor = BattleRoster.TeamMode && wizard.Look.TeamIndex == me.Look.TeamIndex ? Ally : Foe;
                Box(new Rect(head.x - barW / 2, head.y, barW * wizard.Health / Wizard.MaxHealth, barH), headColor);
                float dash = 1 - wizard.DashWait / Wizard.DashCooldown;
                Box(new Rect(head.x - barW / 2, head.y + barH + 2, barW * dash, 2), wizard.DashWait <= 0 ? look.Light : new Color(.6f, .6f, .65f));
                string tag = battle ? (wizard.Look.TeamIndex >= 0 ? BattleRoster.TeamEmblems[wizard.Look.TeamIndex] : "▼") + " " + BattleRoster.Label(wizard.Slot) + (wizard.IsLocalPlayer ? "" : " · BOT")
                    : session.IsLocal ? (wizard == session.Player ? "▼ JUGADOR 1" : "▼ JUGADOR 2") : wizard.IsLocalPlayer ? "▼ TÚ"
                    : Drill.Active && session.Mode == ArenaMode.Training ? "▼ " + look.Name : "▼ RIVAL";
                if (battle && !ArenaSession.Legacy && wizard == me && BattleRoster.Humans == 1) tag = "▼ TÚ";
                Text(new Rect(head.x - 60, head.y - 22, 120, 20), tag, battle && wizard.IsLocalPlayer ? 15 : 13, headColor, TextAnchor.MiddleCenter, true);
                if (battle) Mark("batalla.cabeza." + wizard.Slot, new Rect(head.x - barW / 2, head.y - 22, barW, 30));
                if (wizard.IsSlowed || wizard.OnIce)
                    Text(new Rect(head.x - 70, head.y + 10, 140, 18), wizard.IsSlowed && wizard.OnIce ? "LENTO · RESBALA" : wizard.OnIce ? "RESBALA" : "LENTO", 12, new Color(.7f, .92f, 1), TextAnchor.MiddleCenter, true);
                // La vista previa del charco cubre el centro de un sello: lo apagaría.
                if (wizard.IsLocalPlayer && wizard.Kit is WaterSpells water && water.PreviewCoversSeal && ToGui(wizard.TargetPoint + Vector3.up * .8f, out var target))
                {
                    float blink = Mathf.Sin(Time.time * 20) > 0 ? 1 : .6f;
                    Text(new Rect(target.x - 90, target.y - 12, 180, 22), "¡APAGA EL SELLO!", 14, new Color(.85f, .95f, 1, blink), TextAnchor.MiddleCenter, true);
                }
                if (!wizard.IsLocalPlayer && wizard.Telegraph > 0)
                {
                    float blink = wizard.Telegraph > .65f && Mathf.Sin(Time.time * 40) < 0 ? .5f : 1;
                    Text(new Rect(head.x - 80, head.y - 42, 160, 20), "¡APUNTANDO!", 14, A(look.Light, blink), TextAnchor.MiddleCenter, true);
                }
            }
        }

        void DrawFloatingTexts()
        {
            foreach (var t in Fx.Texts)
            {
                if (!ToGui(t.Position, out var p)) continue;
                float alpha = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.5f, .9f, t.Age));
                float pop = t.Age < .12f ? 1 + (1 - t.Age / .12f) * .5f : 1;
                int size = Mathf.RoundToInt(20 * t.Size * pop);
                Text(new Rect(p.x - 100, p.y - 20, 200, 40), t.Text, size, new Color(t.Color.r, t.Color.g, t.Color.b, alpha), TextAnchor.MiddleCenter, true);
            }
        }

        void DrawRound(DuelMatch duel)
        {
            if (duel.State == RoundState.Countdown)
            {
                float remaining = DuelMatch.CountdownTime - duel.Timer;
                int number = Mathf.Max(1, Mathf.CeilToInt(remaining));
                float frac = remaining - Mathf.Floor(remaining);
                float pop = 1 + Mathf.Clamp01(frac - .7f) * 1.2f;
                Box(new Rect(0, h / 2 - 90, w, 150), new Color(.02f, .03f, .055f, .45f));
                if (session.IsBattle) Text(new Rect(0, h / 2 - 124, w, 30), "ARENA · " + ArenaMaps.Name(ArenaMaps.Current).ToUpperInvariant(), 20, new Color(.6f, .82f, 1), TextAnchor.MiddleCenter, true);
                Text(new Rect(0, h / 2 - 92, w, 30), duel.Cup ? $"COPA · RONDA {duel.Round}{(duel.Replay ? " (REPETICIÓN)" : "")} · A {duel.Goal} VICTORIAS" : "RONDA " + duel.Round, 18, new Color(.8f, .84f, .9f), TextAnchor.MiddleCenter, true);
                Text(new Rect(0, h / 2 - 66, w, 100), number.ToString(), Mathf.RoundToInt(72 * pop), new Color(1, .79f, .43f), TextAnchor.MiddleCenter, true);
                Text(new Rect(0, h / 2 + 30, w, 24), "Prepárate: el combate empieza al terminar la cuenta", 14, new Color(.75f, .8f, .86f), TextAnchor.MiddleCenter);
            }
            else if (duel.State == RoundState.Fight && duel.Timer < DuelMatch.FightBannerTime)
            {
                float a = 1 - Mathf.Clamp01((duel.Timer - .5f) / .4f);
                Text(new Rect(0, h / 2 - 60, w, 90), "¡A LUCHAR!", Mathf.RoundToInt(60 + duel.Timer * 20), new Color(1, .8f, .4f, a), TextAnchor.MiddleCenter, true);
            }
            else if (duel.State == RoundState.Over && session.IsPracticeDuel) DrawDuelResult(duel);
            else if (duel.State == RoundState.Over)
            {
                float fade = Mathf.Clamp01(duel.Timer / .5f);
                Box(new Rect(0, 0, w, h), new Color(.02f, .03f, .055f, .6f * fade));
                bool won = duel.PlayerWon;
                Color color = won ? new Color(1, .8f, .35f) : new Color(1, .38f, .38f);
                Text(new Rect(0, h / 2 - 120, w, 70), session.IsLocal ? (won ? "¡GANA JUGADOR 1!" : "¡GANA JUGADOR 2!") : won ? "¡VICTORIA!" : "DERROTA", 54, A(color, fade), TextAnchor.MiddleCenter, true);
                Text(new Rect(0, h / 2 - 50, w, 26), session.IsLocal ? "Una ronda más para el mago vencedor" : won ? "Has dejado sin magia al rival" : "El rival te ha dejado sin magia", 17, A(Color.white, fade), TextAnchor.MiddleCenter);
                Text(new Rect(0, h / 2 - 20, w, 26), (session.IsLocal ? "J1 " : "Tú ") + duel.PlayerWins + "  –  " + duel.RivalWins + (session.IsLocal ? " J2" : " Rival"), 20, A(Color.white, fade), TextAnchor.MiddleCenter, true);
                float bw = Mathf.Min(360, w - 40);
                if (Button(new Rect((w - bw) / 2, h / 2 + 20, bw, 70), "Revancha", "Enter / R o A / Cruz en un mando", won ? new Color(1, .8f, .35f) : WizardLook.Rival.Hud, duel.CanRematch))
                    session.RequestRematch();
                Text(new Rect(0, h / 2 + 100, w, 22), "M: cambiar de modo · Esc: pausa", 13, A(new Color(.75f, .8f, .86f), fade), TextAnchor.MiddleCenter);
            }
        }

        /// <summary>Tira de la pausa: los tres hechizos en el orden de sus botones (icono, tecla, nombre y recarga) y la esquiva aparte.</summary>
        void TrioStrip(Rect r, Wizard wizard, bool pad, string who)
        {
            if (!wizard || !wizard.Kit) return;
            Box(r, new Color(.04f, .06f, .09f, .95f));
            Box(new Rect(r.x, r.y, 4, r.height), wizard.Look.Marker);
            float label = who.Length > 0 ? 44 : 6;
            if (who.Length > 0) Text(new Rect(r.x + 10, r.y, 40, r.height), who, 15, wizard.Look.Marker, TextAnchor.MiddleLeft, true);
            float cw = (r.width - label - 18) / 4;
            for (int s = 0; s < 4; s++)
            {
                bool dodge = s == 3;
                var cell = new Rect(r.x + label + s * cw + (dodge ? 12 : 0), r.y + 4, cw - 6, r.height - 8);
                if (dodge) Box(new Rect(cell.x - 8, cell.y + 4, 2, cell.height - 8), new Color(.45f, .5f, .6f));
                var info = dodge ? null : wizard.Kit.SlotInfo(s);
                if (!dodge) SpellIcon(new Rect(cell.x, cell.y + 2, cell.height - 4, cell.height - 4), info, wizard.Kit.Accent);
                else Text(new Rect(cell.x, cell.y, cell.height, cell.height), "»", 22, Color.white, TextAnchor.MiddleCenter, true);
                float tx = cell.x + cell.height + 2;
                Text(new Rect(tx, cell.y, cell.xMax - tx, 16), KeyLabel(s, pad), 11, Muted, TextAnchor.UpperLeft, true);
                Text(new Rect(tx, cell.y + 15, cell.xMax - tx, 20), dodge ? "Esquiva" : info.Name, 13, Color.white, TextAnchor.UpperLeft, true);
            }
        }

        void Rescale(float s)
        {
            scale = s;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one * scale);
            w = Screen.width / scale;
            h = Screen.height / scale;
        }

        void DrawPause()
        {
            if (scale < .8f) Rescale(Mathf.Min(Screen.width / 800f, Screen.height / 600f));
            bool smallPause = w < 1000;
            Box(new Rect(0, 0, w, h), new Color(.02f, .03f, .055f, .82f));
            float y = h / 2 - 220, top = y;
            // Hechizos equipados de quien juega (los dos jugadores en el duelo local), con sus botones reales.
            float sw = Mathf.Min(760, w - 40), sh = 46;
            if (!session.InputLost)
            {
                if (session.IsLocal)
                {
                    for (int i = 0; i < 2; i++)
                    {
                        var wiz = i == 0 ? session.Player : ArenaWorld.Rival;
                        var strip = new Rect((w - sw) / 2, y + 52 + i * (sh + 4), sw, sh);
                        Mark("pausa.trio." + (i + 1), strip);
                        TrioStrip(strip, wiz, LocalPlayers.UsesPad(i + 1), "J" + (i + 1));
                    }
                    y += sh + 4;
                }
                else
                {
                    var me = session.Player;
                    bool pad = me && me.Brain is PlayerWizardInput input && input.UsesGamepad;
                    var strip = new Rect((w - sw) / 2, y + 52, sw, sh);
                    Mark("pausa.trio.1", strip);
                    TrioStrip(strip, me, pad, "");
                }
                y += sh + 8;
            }
            int lostSlot = session.IsBattle ? BattleRoster.MissingSlot : -1;
            Text(new Rect(0, top, w, 50), session.InputLost ? "MANDO DESCONECTADO" + (lostSlot >= 0 ? " · " + BattleRoster.Label(lostSlot) : "") : "PAUSA", 34, new Color(1, .79f, .43f), TextAnchor.MiddleCenter, true);
            var player = session.Player;
            var kit = player ? player.Kit : null;
            string primary = kit ? kit.PrimaryName : "Disparo", secondary = kit ? kit.SecondaryName : "Hechizo";
            string[] lines =
            {
                "Mover: WASD o flechas",
                "Apuntar: ratón (la línea muestra la trayectoria)",
                primary + ": clic izquierdo (mantener para repetir)" + (kit && !smallPause ? " · " + kit.PrimaryInfo : ""),
                secondary + ": clic derecho o Q" + (kit && !smallPause ? " · " + kit.SecondaryInfo : ""),
                (kit ? kit.TertiaryName : "Tercer hechizo") + ": E" + (kit && !smallPause ? " · " + kit.TertiaryInfo : ""),
                "Esquiva: Espacio (común a todas las clases, con su propia recarga; eres intocable durante el recorrido)",
            };
            if (session.IsLocal || LocalPlayers.SoloUsesPad)
                lines = new[] { "Stick izquierdo: mover · Stick derecho: apuntar", "RT / R2: " + primary + " · LT / L2: " + secondary + " · RB / R1: " + (kit ? kit.TertiaryName : "tercer hechizo"), "A / Cruz: esquiva (común, con su propia recarga) · Start / Options: pausa", "Inclina el stick derecho a medias para acercar los hechizos que van al suelo", "Teclado: WASD + ratón · clic izq.: principal · Q: secundario · E: tercero · Espacio: esquiva" };
            if (session.IsBattle)
                lines = new[]
                {
                    "Teclado y ratón: WASD mover · ratón apuntar · clic izq. principal · Q / clic der. secundario · E tercero · Espacio esquiva",
                    "Mandos: stick izq. mover · stick der. apuntar · RT principal · LT secundario · RB tercero · A esquiva",
                    "Todos contra todos: gana el último mago en pie",
                    "Los eliminados esperan a la ronda siguiente; la sala y el marcador se conservan",
                };
            if (session.InputLost)
                lines = session.IsBattle && lostSlot >= 0
                    ? new[] { "La ronda está detenida y nadie recibe daño.", "Reconecta el mando de " + BattleRoster.Label(lostSlot) + ": volverá a controlar al mismo mago.", "O pulsa A / Cruz en un mando sin lugar para sustituirlo.", "Después pulsa Start / Options o Esc para continuar.", "M: volver al menú de modos" }
                    : new[] { "La ronda está detenida y nadie recibe daño.", "Reconecta el mando o pulsa A / Cruz en uno de reemplazo.", "Cada mando conserva su jugador asignado.", "Después pulsa Start / Options o Esc para continuar.", "M: volver al menú de modos" };
            for (int i = 0; i < lines.Length; i++)
                Text(new Rect(0, y + 64 + i * 26, w, 24), lines[i], smallPause ? 14 : 16, Color.white, TextAnchor.MiddleCenter);
            string actions = session.IsDuel ? "Esc / Start: continuar · R: repetir · M / Select en pausa: menú" : "Esc: continuar  ·  R: reiniciar  ·  M: cambiar de modo";
            if (!ArenaSession.Legacy) actions = "Esc / Start: continuar  ·  R: repetir la ronda  ·  M / Select: menú principal";
            if (Drill.Active && session.Mode == ArenaMode.Training)
                actions = Drill.Mode == DrillMode.Academy ? "Esc / Start: continuar · R / Y: reintentar · Retroceso / B: lista de pruebas · M / Select: menú"
                    : "Esc / Start: continuar · R / Y: repetir · Retroceso / B: volver a la ficha · M / Select: menú";
            Text(new Rect(0, y + 64 + lines.Length * 26 + 20, w, 24), actions, 15, new Color(1, .79f, .43f), TextAnchor.MiddleCenter, true);
            if (session.InputLost) return;
            float bw = Mathf.Min(380, w - 40);
            var settingsButton = new Rect((w - bw) / 2, y + 64 + lines.Length * 26 + 58, bw, 66);
            Mark("pausa.ajustes", settingsButton);
            if (Button(settingsButton, "Ajustes", "O en el teclado · Y / Triángulo en el mando", new Color(.75f, .8f, .9f))) session.OpenSettings();
        }

        // ---------- Batalla de magos ----------

        static readonly Color Muted = new Color(.72f, .78f, .84f);
        static readonly Color Gold = new Color(1, .82f, .4f);

        /// <summary>Etiqueta de equipo de un mago: "▲" o "■" (vacía si no hay equipos).</summary>
        static string Emblem(Wizard wizard) => wizard && wizard.Look.TeamIndex >= 0 ? BattleRoster.TeamEmblems[wizard.Look.TeamIndex] : "";

        /// <summary>Chip de opción de la sala. Devuelve verdadero al pulsarlo.</summary>
        bool Chip(Rect rect, string text, bool on, Color accent, string key, bool enabled = true)
        {
            Mark(key, rect);
            bool hover = enabled && AcceptMouse && rect.Contains(Event.current.mousePosition);
            Box(rect, on ? A(accent, .92f) : hover ? new Color(.18f, .22f, .29f) : new Color(.1f, .12f, .16f));
            Text(rect, text, 14, on ? new Color(.05f, .06f, .09f) : enabled ? Color.white : new Color(.45f, .48f, .52f), TextAnchor.MiddleCenter, true);
            return enabled && GUI.Button(rect, GUIContent.none, GUIStyle.none) && AcceptMouse;
        }

        void DrawBattleLobby()
        {
            if (w < 1000) { DrawBattleLobbyCompact(); return; }
            Box(new Rect(0, 0, w, h), new Color(.02f, .03f, .055f, .94f));
            // A la derecha, el panel de la arena (elección, vista previa y arenas alternas) si cabe.
            float panelW = w >= 1080 ? 250 : 0, side = panelW > 0 ? panelW + 16 : 0;
            float gap = 12, cardW = Mathf.Min(560, (w - 40 - gap - side) / 2), cardH = 100;
            bool oneColumn = cardW < 380;
            if (oneColumn) { cardW = Mathf.Min(560, w - 30); cardH = 80; side = panelW = 0; }
            int rows = oneColumn ? BattleRoster.Size : 3;
            float gridW = oneColumn ? cardW : cardW * 2 + gap, gridH = rows * cardH + (rows - 1) * (oneColumn ? 6 : gap);
            float y = Mathf.Max(6, (h - (gridH + 336)) / 2), x0 = (w - gridW - side) / 2;
            bool cup = BattleRoster.IsCup, teams = BattleRoster.TeamMode;
            Text(new Rect(0, y, w, 40), cup ? "COPA DE LA ACADEMIA" : "BATALLA DE MAGOS", 32, cup ? Gold : Color.white, TextAnchor.MiddleCenter, true);
            Text(new Rect(0, y + 38, w, 22), (cup ? $"Gana la copa quien llegue antes a {BattleRoster.CupGoal} victorias · un empate repite la ronda" : "Partida rápida · de 2 a 6 participantes")
                + (teams ? " · dos equipos" : " · todos contra todos") + " · " + (cup && BattleRoster.RotateMaps ? "arenas alternas" : ArenaMaps.Name(BattleRoster.Map)), 15, Muted, TextAnchor.MiddleCenter);
            // Opciones: formato, meta, individual o equipos, reparto.
            float oy = y + 66, ox = x0;
            if (Chip(new Rect(ox, oy, 150, 34), "PARTIDA RÁPIDA", !cup, Muted, "batalla.formato.rapida")) BattleRoster.SetFormat(BattleFormat.Quick);
            ox += 156;
            if (Chip(new Rect(ox, oy, 110, 34), "COPA", cup, Gold, "batalla.formato.copa")) BattleRoster.SetFormat(BattleFormat.Cup);
            ox += 124;
            Text(new Rect(ox, oy, 50, 34), "Meta", 13, cup ? Color.white : Muted, TextAnchor.MiddleLeft, true);
            ox += 42;
            foreach (int goal in BattleRoster.Goals)
            {
                if (Chip(new Rect(ox, oy, 40, 34), goal.ToString(), cup && BattleRoster.CupGoal == goal, Gold, "batalla.meta." + goal, cup)) BattleRoster.SetFormat(BattleFormat.Cup, goal);
                ox += 44;
            }
            ox += 14;
            if (Chip(new Rect(ox, oy, 120, 34), "INDIVIDUAL", !teams, Muted, "batalla.individual")) BattleRoster.SetTeamMode(false);
            ox += 126;
            if (Chip(new Rect(ox, oy, 120, 34), "EQUIPOS", teams, BattleRoster.TeamColors[0], "batalla.equipos")) { if (!teams) BattleRoster.SetTeamMode(true); }
            ox += 134;
            float balanceW = Mathf.Max(120, x0 + gridW - ox);
            if (Chip(new Rect(ox, oy, balanceW, 34), "REPARTIR EQUILIBRADO", false, Muted, "batalla.repartir", teams)) BattleRoster.Balance();
            float gy = oy + 46;
            for (int i = 0; i < BattleRoster.Size; i++)
            {
                int col = oneColumn ? 0 : i % 2, row = oneColumn ? i : i / 2;
                SlotCard(i, new Rect(x0 + col * (cardW + gap), gy + row * (cardH + (oneColumn ? 6 : gap)), cardW, cardH), oneColumn);
            }
            if (panelW > 0) DrawMapPanel(new Rect(x0 + gridW + 16, oy, panelW, gy - oy + gridH), cup, teams);
            float by = gy + gridH + 10;
            int humans = BattleRoster.Humans, bots = BattleRoster.Bots;
            string problem = BattleRoster.StartProblem;
            Text(new Rect(x0, by, gridW, 22), $"{BattleRoster.Count} / {BattleRoster.Size} · {humans} {(humans == 1 ? "persona" : "personas")} · {bots} {(bots == 1 ? "bot" : "bots")}", 16, Color.white, TextAnchor.UpperLeft, true);
            Text(new Rect(x0, by, gridW, 22), problem.Length > 0 ? problem : "Listo para empezar", 15, problem.Length > 0 ? new Color(1, .62f, .5f) : new Color(.5f, 1, .6f), TextAnchor.UpperRight, true);
            by += 24;
            if (teams)
            {
                // Quién es aliado de quién, antes de empezar.
                for (int t = 0; t < 2; t++)
                {
                    var members = new List<string>();
                    for (int i = 0; i < BattleRoster.Size; i++)
                        if (BattleRoster.Slots[i].Taken && BattleRoster.Slots[i].Team == t)
                            members.Add(BattleRoster.Label(i) + (BattleRoster.Slots[i].Kind == SlotKind.Bot ? " bot" : BattleRoster.Slots[i].Kind == SlotKind.Keyboard ? " (teclado)" : " (mando)"));
                    var line = new Rect(x0 + t * (gridW / 2), by, gridW / 2, 22);
                    Mark("batalla.aliados." + t, line);
                    Text(line, BattleRoster.TeamTag(t) + ": " + (members.Count == 0 ? "nadie" : string.Join(" · ", members)), 14, BattleRoster.TeamColors[t], t == 0 ? TextAnchor.UpperLeft : TextAnchor.UpperRight, true);
                }
                by += 24;
            }
            float bw = (gridW - gap * 2) / 3;
            var join = new Rect(x0, by, bw, 56);
            Mark("batalla.teclado", join);
            bool keyboardFree = BattleRoster.KeyboardSlot < 0;
            if (Button(join, keyboardFree ? "Unirse con teclado" : "Teclado: " + BattleRoster.Label(BattleRoster.KeyboardSlot), keyboardFree ? "Espacio · teclado y ratón" : "Solo una persona con teclado", BattleRoster.Colors[0], keyboardFree && !BattleRoster.Full))
                BattleRoster.JoinKeyboard();
            var add = new Rect(x0 + bw + gap, by, bw, 56);
            Mark("batalla.anadir", add);
            if (Button(add, "Añadir bot", "B en el teclado · X en un mando", new Color(.75f, .8f, .9f), !BattleRoster.Full)) BattleRoster.AddBot();
            var start = new Rect(x0 + (bw + gap) * 2, by, bw, 56);
            Mark("batalla.comenzar", start);
            if (Button(start, cup ? "Empezar la copa" : "Comenzar", "Enter · Start en un mando", new Color(.4f, 1, .6f), BattleRoster.CanStart)) session.StartBattle();
            by += 62;
            float age = Time.unscaledTime - BattleRoster.NoticeTime;
            if (age < 4 && BattleRoster.Notice.Length > 0)
                Text(new Rect(0, by, w, 22), BattleRoster.Notice, 15, new Color(1, .85f, .5f, Mathf.Clamp01(4 - age)), TextAnchor.MiddleCenter, true);
            by += 24;
            Text(new Rect(0, by, w, 19), "Teclado: Espacio unirse · A / D tu clase · Tab tu botón · Z / C su hechizo · H tu trío recomendado · clic en un hueco: hechizo siguiente / anterior · Enter empezar · Esc volver", 12, Color.white, TextAnchor.MiddleCenter);
            Text(new Rect(0, by + 19, w, 19), "Bots y sala: B añadir · ↑ / ↓ elegir · Q / E su clase · J / N su botón y su hechizo · Supr quitar · F rápida / copa · V meta · T equipos · R repartir · G cambiar de equipo · M arena · K alternar", 12, Color.white, TextAnchor.MiddleCenter);
            Text(new Rect(0, by + 38, w, 19), "Mando: A unirse · cruceta ◄ ► clase · stick der. ▲ ▼ botón y ◄ ► hechizo · Y trío recomendado · X bot · cruceta ▲ ▼ elegir · B salir · Start empezar", 11, Muted, TextAnchor.MiddleCenter);
            Text(new Rect(0, by + 56, w, 19), "Con un bot elegido: LB / RB su clase · stick der. su botón y hechizo · Y quitarlo · sin bot elegido: LB arena · RB alternar · Select copa · L3 meta · RT equipos · R3 repartir · LT equipo", 11, Muted, TextAnchor.MiddleCenter);
        }

        /// <summary>Panel de la arena en la sala: elegir mapa, vista previa de su distribución y «Alternar arenas» (copa).</summary>
        void DrawMapPanel(Rect r, bool cup, bool teams)
        {
            Box(r, new Color(.05f, .07f, .1f, .95f));
            Mark("batalla.arena", r);
            Text(new Rect(r.x + 10, r.y + 6, r.width - 20, 18), "ARENA", 13, Gold, TextAnchor.UpperLeft, true);
            Text(new Rect(r.x + 10, r.y + 6, r.width - 20, 18), "M · LB en el mando", 11, Muted, TextAnchor.UpperRight);
            float cw = (r.width - 26) / 2;
            for (int i = 0; i < ArenaMaps.All.Length; i++)
            {
                var id = ArenaMaps.All[i];
                if (Chip(new Rect(r.x + 10 + i * (cw + 6), r.y + 28, cw, 30), ArenaMaps.Get(id).Short, BattleRoster.Map == id, new Color(.55f, .75f, 1), "batalla.mapa." + id))
                    BattleRoster.SetMap(id);
            }
            var map = ArenaMaps.Get(BattleRoster.Map);
            Text(new Rect(r.x + 10, r.y + 64, r.width - 20, 18), map.Name, 14, Color.white, TextAnchor.UpperLeft, true);
            float pw = r.width - 20, ph = pw * 19f / 23f;
            var preview = new Rect(r.x + 10, r.y + 86, pw, ph);
            Mark("batalla.vista." + map.Id, preview);
            DrawMapPreview(preview, map, teams);
            float ly = preview.yMax + 6;
            Box(new Rect(r.x + 10, ly + 4, 10, 10), map.TallColor);
            Text(new Rect(r.x + 24, ly, r.width - 30, 16), "bloquea el paso y los disparos", 11, Muted);
            Box(new Rect(r.x + 10, ly + 20, 10, 10), map.LowColor);
            Text(new Rect(r.x + 24, ly + 16, r.width - 30, 16), "bajo: bloquea el paso, no los disparos", 11, Muted);
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(r.x + 11, ly + 37, 8, 8), disc);
            Text(new Rect(r.x + 24, ly + 32, r.width - 30, 16), teams ? "inicio (▲ sur · ■ norte)" : "puntos de inicio", 11, Muted);
            var rotate = new Rect(r.x + 10, Mathf.Min(r.yMax - 36, ly + 54), r.width - 20, 28);
            if (Chip(rotate, cup ? (BattleRoster.RotateMaps ? "ALTERNAR ARENAS: SÍ" : "ALTERNAR ARENAS: NO") : "ALTERNAR (SOLO EN COPA)", cup && BattleRoster.RotateMaps, Gold, "batalla.alternar", cup))
                BattleRoster.SetRotateMaps(!BattleRoster.RotateMaps);
        }

        /// <summary>Vista desde arriba de una arena (norte arriba): suelo, muros, obstáculos altos y bajos, y puntos de inicio.</summary>
        void DrawMapPreview(Rect r, ArenaMapDef map, bool teams)
        {
            // Escala según el mapa (23 × 19 m con los muros en las arenas pequeñas); norte arriba.
            float ex = map.HalfX + .83f, ez = map.HalfZ + .83f;
            float s = Mathf.Min(r.width / (2 * ex), r.height / (2 * ez));
            Vector2 P(float x, float z) => new Vector2(r.x + (x + ex) * s, r.y + (ez - z) * s);
            Box(new Rect(r.x, r.y, 2 * ex * s, 2 * ez * s), A(map.TallColor, .55f));
            var floorMin = P(-map.HalfX, map.HalfZ);
            Box(new Rect(floorMin.x, floorMin.y, map.HalfX * 2 * s, map.HalfZ * 2 * s), A(map.Floor, .9f));
            foreach (var b in map.Blocks)
            {
                Color c = b.Kind == BlockKind.Tall ? map.TallColor : map.LowColor;
                var tl = P(b.Center.x - b.Size.x * .5f, b.Center.z + b.Size.y * .5f);
                var rect = new Rect(tl.x, tl.y, b.Size.x * s, b.Size.y * s);
                if (b.Round) { GUI.color = new Color(0, 0, 0, .55f); GUI.DrawTexture(new Rect(rect.x - 1, rect.y - 1, rect.width + 2, rect.height + 2), disc); GUI.color = c; GUI.DrawTexture(rect, disc); GUI.color = Color.white; }
                else { Box(new Rect(rect.x - 1, rect.y - 1, rect.width + 2, rect.height + 2), new Color(0, 0, 0, .55f)); Box(rect, c); }
            }
            float d = Mathf.Max(5, s * .7f);
            if (teams)
                for (int t = 0; t < 2; t++)
                    foreach (var p in map.TeamSpawns[t]) { var q = P(p.x, p.z); GUI.color = BattleRoster.TeamColors[t]; GUI.DrawTexture(new Rect(q.x - d / 2, q.y - d / 2, d, d), disc); }
            else
                foreach (var p in map.Spawns) { var q = P(p.x, p.z); GUI.color = Color.white; GUI.DrawTexture(new Rect(q.x - d / 2, q.y - d / 2, d, d), disc); }
            GUI.color = Color.white;
        }

        void SlotCard(int i, Rect r, bool compact)
        {
            var slot = BattleRoster.Slots[i];
            Color color = BattleRoster.ColorOf(i);
            bool cursor = slot.Taken && BattleRoster.Cursor == i;
            bool teams = BattleRoster.TeamMode;
            Mark("batalla.lugar." + i, r);
            Box(r, slot.Taken ? new Color(.06f, .08f, .12f, .97f) : new Color(.04f, .05f, .08f, .9f));
            Box(new Rect(r.x, r.y, 6, r.height), slot.Taken ? color : A(color, .3f));
            if (cursor)
            {
                Box(new Rect(r.x, r.y, r.width, 2), color);
                Box(new Rect(r.x, r.yMax - 2, r.width, 2), color);
                Box(new Rect(r.xMax - 2, r.y, 2, r.height), color);
            }
            Text(new Rect(r.x + 16, r.y + 6, 60, 32), BattleRoster.Label(i), 26, slot.Taken ? color : A(color, .45f), TextAnchor.UpperLeft, true);
            bool lost = slot.Kind == SlotKind.Pad && !LocalPlayers.Connected(slot.Pad);
            if (!slot.Taken)
            {
                Text(new Rect(r.x + 70, r.y + 12, r.width * .45f, 22), BattleRoster.DeviceLabel(i), 14, Muted, TextAnchor.UpperLeft);
                Text(new Rect(r.x + 16, r.y + (compact ? 40 : 44), r.width - 180, 20), "A en un mando o Espacio para unirse", 13, Muted);
                var addHere = new Rect(r.xMax - 150, r.y + r.height - 44, 136, 34);
                if (SmallButton(addHere, "+ Bot", "batalla.bot." + i)) BattleRoster.AddBotAt(i);
                return;
            }
            // Clase: ◄ NOMBRE ► (clic en las flechas para quien juega con teclado y ratón y para los bots).
            bool clickable = slot.Kind == SlotKind.Bot || slot.Kind == SlotKind.Keyboard;
            var classRect = new Rect(r.xMax - 12 - 200, r.y + 8, 200, 26);
            Mark("batalla.clase." + i, classRect);
            Box(classRect, new Color(.1f, .12f, .16f));
            Text(classRect, "◄  " + ElementTitle(slot.Element) + "  ►", 14, ElementColor(slot.Element), TextAnchor.MiddleCenter, true);
            if (clickable)
            {
                if (GUI.Button(new Rect(classRect.x, classRect.y, 100, 26), GUIContent.none, GUIStyle.none) && AcceptMouse) { BattleRoster.StepElement(i, -1); BattleRoster.Select(i); }
                if (GUI.Button(new Rect(classRect.x + 100, classRect.y, 100, 26), GUIContent.none, GUIStyle.none) && AcceptMouse) { BattleRoster.StepElement(i, 1); BattleRoster.Select(i); }
            }
            Text(new Rect(r.x + 70, r.y + 12, classRect.x - r.x - 76, 20), BattleRoster.DeviceLabel(i), 12, lost ? new Color(1, .5f, .45f) : Color.white, TextAnchor.UpperLeft, true);
            // Segunda fila: los tres hechizos en el orden de sus botones; el que se edita va recuadrado.
            // Clic izquierdo en un hueco: hechizo siguiente; clic derecho: anterior (y pasa a editarse ese hueco).
            float rowY = r.y + (compact ? 36 : 40);
            var classSpells = SpellBook.ForElement(slot.Element);
            var loadout = slot.Loadout;
            float sw = (r.width - 28 - 8 - (slot.Kind == SlotKind.Pad ? 0 : 128)) / 3;
            Color ec = ElementColor(slot.Element);
            for (int s = 0; s < SpellBook.Slots; s++)
            {
                var spellChip = new Rect(r.x + 16 + s * (sw + 4), rowY, sw, 26);
                Mark("batalla.hechizo." + i + "." + s, spellChip);
                bool edit = slot.EditSlot == s && slot.Kind != SlotKind.Bot || slot.Kind == SlotKind.Bot && BattleRoster.BotCursor == i && slot.EditSlot == s;
                var info = SpellBook.Get(classSpells[loadout[s]]);
                Box(spellChip, edit ? new Color(.14f, .18f, .26f) : new Color(.08f, .1f, .14f));
                if (edit) { Box(new Rect(spellChip.x, spellChip.y, spellChip.width, 2), ec); Box(new Rect(spellChip.x, spellChip.yMax - 2, spellChip.width, 2), ec); }
                SpellIcon(new Rect(spellChip.x + 3, spellChip.y + 3, 20, 20), info, ec);
                Text(new Rect(spellChip.x + 27, spellChip.y + 4, spellChip.width - 30, 18), (s + 1) + " · " + info.Short, 12, Color.white, TextAnchor.UpperLeft, true);
                int click = clickable ? ClickIn(spellChip) : -1;
                if (click >= 0)
                {
                    slot.EditSlot = s;
                    BattleRoster.StepSpell(i, click == 0 ? 1 : -1);
                    BattleRoster.Select(i);
                }
            }
            float bottom = r.yMax - 40;
            float hx = r.x + 16;
            if (teams)
            {
                // Equipo: emblema con forma y nombre; un clic lo cambia de equipo.
                int team = slot.Team;
                var badge = new Rect(hx, bottom, 150, 30);
                Mark("batalla.equipo." + i, badge);
                bool hover = AcceptMouse && badge.Contains(Event.current.mousePosition);
                Box(badge, A(BattleRoster.TeamColors[team], hover ? 1 : .88f));
                Text(badge, BattleRoster.TeamTag(team), 15, new Color(.05f, .06f, .09f), TextAnchor.MiddleCenter, true);
                if (GUI.Button(badge, GUIContent.none, GUIStyle.none) && AcceptMouse) { BattleRoster.ToggleTeam(i); BattleRoster.Select(i); }
                hx += 160;
            }
            string how = slot.Kind == SlotKind.Keyboard ? "A / D: elemento · Retroceso: dejar el lugar"
                : slot.Kind == SlotKind.Pad ? (lost ? "Reconecta el mando o el lugar quedará libre" : "Cruceta ◄ ►: elemento · B: dejar el lugar")
                : cursor ? "Elegido · Q / E: elemento · Supr: quitar" : "Clic o ▲ ▼ para elegirlo";
            if (teams) how = cursor ? "Elegido · G / LT: cambiar de equipo" : slot.Kind == SlotKind.Bot ? "Clic o ▲ ▼ para elegirlo" : how.Split('·')[0].Trim();
            if (!compact) Text(new Rect(hx, bottom + 6, r.xMax - 140 - hx, 20), how, 12, Muted);
            if (slot.Kind == SlotKind.Bot)
            {
                var remove = new Rect(r.xMax - 124, r.yMax - 42, 110, 34);
                if (SmallButton(remove, "✕ Quitar", "batalla.quitar." + i)) BattleRoster.RemoveBot(i);
                else if (GUI.Button(new Rect(r.x, r.y, r.width - 140, r.height), GUIContent.none, GUIStyle.none) && AcceptMouse) BattleRoster.Select(i);
            }
            else if (slot.Kind == SlotKind.Keyboard)
            {
                var leave = new Rect(r.xMax - 124, r.yMax - 42, 110, 34);
                if (SmallButton(leave, "✕ Salir", "batalla.salir." + i)) BattleRoster.Leave(i);
                else if (GUI.Button(new Rect(r.x, r.y, r.width - 140, r.height), GUIContent.none, GUIStyle.none) && AcceptMouse) BattleRoster.Select(i);
            }
        }

        /// <summary>
        /// Paneles de los participantes (arriba): color y etiqueta del jugador, emblema de equipo, elemento, vida y estado.
        /// Por equipos se agrupan: ▲ a la izquierda y ■ a la derecha.
        /// </summary>
        void DrawBattlePanels()
        {
            var duel = session.Duel;
            var fighters = new List<Wizard>();
            foreach (var wizard in ArenaWorld.Wizards) if (wizard && wizard.Slot >= 0) fighters.Add(wizard);
            bool teams = duel && duel.TeamMode;
            if (teams) fighters.Sort((a, b) => a.Look.TeamIndex != b.Look.TeamIndex ? a.Look.TeamIndex.CompareTo(b.Look.TeamIndex) : a.Slot.CompareTo(b.Slot));
            int n = fighters.Count;
            if (n == 0) return;
            float gap = 8, split = teams ? 18 : 0;
            int cols = w >= n * 176 + 20 + split ? n : Mathf.CeilToInt(n / 2f);
            float pw = Mathf.Min(230, (w - 20 - split - (cols - 1) * gap) / cols), ph = 54;
            float x0 = (w - (cols * pw + (cols - 1) * gap + split)) / 2;
            for (int i = 0; i < n; i++)
            {
                var wizard = fighters[i];
                float extra = teams && cols == n && wizard.Look.TeamIndex == 1 ? split : 0;
                var r = new Rect(x0 + (i % cols) * (pw + gap) + extra, 6 + (i / cols) * (ph + 4), pw, ph);
                Mark("batalla.panel." + wizard.Slot, r);
                BattlePanel(r, wizard, duel);
            }
        }

        void BattlePanel(Rect r, Wizard wizard, DuelMatch duel)
        {
            int slot = wizard.Slot;
            Color marker = wizard.Look.Marker;
            bool dead = wizard.IsDead;
            int team = wizard.Look.TeamIndex;
            bool winner = duel && duel.State == RoundState.Over && (team >= 0 ? duel.WinnerTeam == team : duel.Winner == wizard);
            Box(r, dead ? new Color(.03f, .035f, .05f, .8f) : new Color(.035f, .055f, .08f, .93f));
            Box(new Rect(r.x, r.y, 5, r.height), dead ? A(marker, .4f) : marker);
            if (winner)
            {
                Box(new Rect(r.x, r.y, r.width, 2), Gold);
                Box(new Rect(r.x, r.yMax - 2, r.width, 2), Gold);
            }
            var place = BattleRoster.Slots[slot];
            string emblem = Emblem(wizard);
            Text(new Rect(r.x + 10, r.y + 3, 60, 20), (emblem.Length > 0 ? emblem + " " : "") + BattleRoster.Label(slot), 15, dead ? A(marker, .55f) : marker, TextAnchor.UpperLeft, true);
            Text(new Rect(r.x + (emblem.Length > 0 ? 58 : 42), r.y + 5, r.width - 140, 18), wizard == ArenaWorld.Player && place.Kind == SlotKind.Keyboard ? "TÚ" : BattleRoster.KindTag(slot), 11, Muted, TextAnchor.UpperLeft, true);
            Text(new Rect(r.x, r.y + 5, r.width - 8, 18), ElementTitle(wizard.Element), 11, ElementColor(wizard.Element), TextAnchor.UpperRight, true);
            var bar = new Rect(r.x + 12, r.y + 24, r.width - 62, 11);
            Box(bar, new Color(.16f, .19f, .23f));
            float health = wizard.Health / (float)Wizard.MaxHealth;
            Box(new Rect(bar.x, bar.y, bar.width * health, bar.height), health <= .3f && !dead ? Color.Lerp(marker, Color.white, Mathf.PingPong(Time.unscaledTime * 3, 1) * .5f) : marker);
            Text(new Rect(bar.xMax + 4, r.y + 19, r.xMax - bar.xMax - 10, 20), wizard.Health.ToString(), 15, dead ? Muted : Color.white, TextAnchor.UpperRight, true);
            string status = place.Kind == SlotKind.Pad && !LocalPlayers.Connected(place.Pad) ? "SIN MANDO"
                : dead ? (duel && duel.Draw && duel.Place(wizard) == 1 ? "EMPATE" : "ELIMINADO" + (duel && team < 0 ? " · " + duel.Place(wizard) + "º" : ""))
                : winner ? "¡GANA!" : (wizard.IsSlowed ? "LENTO" : "") + (wizard.OnIce ? (wizard.IsSlowed ? " · " : "") + "RESBALA" : "");
            Color statusColor = status == "SIN MANDO" ? new Color(1, .5f, .45f, Mathf.Sin(Time.unscaledTime * 8) > 0 ? 1 : .5f) : dead ? new Color(1, .55f, .5f) : winner ? Gold : new Color(.7f, .92f, 1);
            if (status.Length > 0) Text(new Rect(r.x, r.y + 37, r.width - 8, 16), status, 11, statusColor, TextAnchor.UpperRight, true);
            // Línea de abajo, a la izquierda: equipo (o victorias en individual). Si hay estado a la derecha, el equipo se abrevia al emblema.
            if (team >= 0) Text(new Rect(r.x + 12, r.y + 37, r.width - 20, 16), status.Length > 0 ? BattleRoster.TeamEmblems[team] : BattleRoster.TeamEmblems[team] + " EQ.", 11, BattleRoster.TeamColors[team], TextAnchor.UpperLeft, true);
            else Text(new Rect(r.x + 12, r.y + 37, r.width - 20, 16), "V " + (duel ? duel.SlotWins[slot] : 0), 11, new Color(1, .85f, .5f), TextAnchor.UpperLeft, true);
            if (!dead && wizard.Kit) Pips(new Rect(r.x + 50, r.y + 38, 74, 12), wizard);
        }

        /// <summary>
        /// Indicadores compactos de la batalla: un cuadrado por botón (lleno con el color de la clase si está listo; gris con lo que falta
        /// si recarga; borde con la forma de su icono) y la esquiva aparte (rombo blanco).
        /// </summary>
        void Pips(Rect r, Wizard wizard)
        {
            Mark("batalla.indicadores." + wizard.Slot, r);
            float size = r.height, gap = 4;
            for (int s = 0; s < 4; s++)
            {
                bool dodge = s == 3;
                float wait = dodge ? wizard.DashWait : wizard.SlotWait(s);
                float dur = dodge ? Wizard.DashCooldown : Mathf.Max(.01f, wizard.Kit.SlotCooldown(s));
                var cell = new Rect(r.x + s * (size + gap) + (dodge ? 6 : 0), r.y, size, size);
                Color on = dodge ? Color.white : wizard.Kit.Accent;
                if (dodge)
                {
                    var m = GUI.matrix;
                    GUIUtility.RotateAroundPivot(45, cell.center);
                    var inner = new Rect(cell.center.x - size * .35f, cell.center.y - size * .35f, size * .7f, size * .7f);
                    Box(inner, wait <= 0 ? on : new Color(.3f, .32f, .36f));
                    GUI.matrix = m;
                    continue;
                }
                Box(cell, new Color(.2f, .22f, .26f));
                float f = Mathf.Clamp01(1 - wait / dur);
                Box(new Rect(cell.x, cell.yMax - cell.height * f, cell.width, cell.height * f), wait <= 0 ? on : A(on, .45f));
            }
        }

        /// <summary>Rectángulo de la arena en la interfaz (para colocar el marcador de la copa sin tapar la zona de juego).</summary>
        Rect ArenaGuiRect()
        {
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < 8; i++)
            {
                float ex = ArenaMaps.HalfX + .73f, ez = ArenaMaps.HalfZ + .73f;
                var corner = new Vector3((i & 1) == 0 ? -ex : ex, (i & 2) == 0 ? 0 : 1.9f, (i & 4) == 0 ? -ez : ez);
                if (!ToGui(corner, out var p)) continue;
                minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x); minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y);
            }
            return minX > maxX ? new Rect(0, 0, w, h) : Rect.MinMaxRect(Mathf.Max(0, minX), Mathf.Max(0, minY), Mathf.Min(w, maxX), Mathf.Min(h, maxY));
        }

        /// <summary>
        /// Marcador de la copa durante la ronda: meta, ronda y puntos (con las victorias que faltan).
        /// Se coloca al lado de la arena si cabe; si no, en la franja libre de abajo, para no tapar las zonas de hechizos.
        /// </summary>
        void DrawCupBoard(DuelMatch duel)
        {
            if (!duel.Cup) return;
            var arena = ArenaGuiRect();
            bool teams = duel.TeamMode;
            var fighters = new List<Wizard>();
            foreach (var f in duel.Fighters) if (f) fighters.Add(f);
            int rows = teams ? 2 : fighters.Count;
            float side = arena.xMin - 12;
            bool beside = side >= 118;
            float bw = beside ? Mathf.Min(220, side) : Mathf.Min(560, w - 40);
            bool narrow = bw < 170;
            float rowH = 19, bh = beside ? 44 + rows * rowH : 46;
            var box = beside ? new Rect(8, Mathf.Max(arena.yMin, 70), bw, bh) : new Rect((w - bw) / 2, h - (session.Player && !session.Player.IsDead && BattleRoster.KeyboardSlot >= 0 ? (scale < .8f ? 176 : 136) : 74), bw, bh);
            Mark("copa.marcador", box);
            Box(box, new Color(.025f, .04f, .065f, .9f));
            Box(new Rect(box.x, box.y, box.width, 3), Gold);
            string round = "Ronda " + duel.Round + (duel.Replay ? " (repite)" : "") + " · " + ArenaMaps.Def.Short.ToLowerInvariant();
            if (beside)
            {
                Text(new Rect(box.x + 8, box.y + 5, bw - 12, 18), narrow ? "COPA a " + duel.Goal : "COPA · a " + duel.Goal + " victorias", 13, Gold, TextAnchor.UpperLeft, true);
                Text(new Rect(box.x + 8, box.y + 22, bw - 12, 18), round, 12, Muted, TextAnchor.UpperLeft);
                float ry = box.y + 42;
                if (teams)
                    for (int t = 0; t < 2; t++) { CupRow(new Rect(box.x + 8, ry, bw - 14, rowH), narrow ? BattleRoster.TeamEmblems[t] : BattleRoster.TeamTag(t), duel.TeamWins[t], duel.Goal, BattleRoster.TeamColors[t], narrow); ry += rowH; }
                else
                    foreach (var f in fighters) { CupRow(new Rect(box.x + 8, ry, bw - 14, rowH), BattleRoster.Label(f.Slot), duel.SlotWins[f.Slot], duel.Goal, f.Look.Marker, narrow); ry += rowH; }
                return;
            }
            // Franja inferior: una sola línea con todos los marcadores.
            Text(new Rect(box.x + 10, box.y + 4, bw - 20, 18), "COPA · a " + duel.Goal + " victorias · " + round, 13, Gold, TextAnchor.UpperLeft, true);
            var parts = new List<string>();
            if (teams) for (int t = 0; t < 2; t++) parts.Add(BattleRoster.TeamTag(t) + " " + duel.TeamWins[t]);
            else foreach (var f in fighters) parts.Add(BattleRoster.Label(f.Slot) + " " + duel.SlotWins[f.Slot]);
            Text(new Rect(box.x + 10, box.y + 23, bw - 20, 20), string.Join("   ", parts), 15, Color.white, TextAnchor.UpperLeft, true);
        }

        void CupRow(Rect r, string label, int score, int goal, Color color, bool narrow)
        {
            Text(new Rect(r.x, r.y, narrow ? 34 : 120, r.height), label, 13, color, TextAnchor.UpperLeft, true);
            float px = r.xMax - goal * 11 - 18;
            for (int i = 0; i < goal; i++) Box(new Rect(px + i * 11, r.y + 5, 8, 8), i < score ? Gold : new Color(.25f, .28f, .33f));
            Text(new Rect(r.x, r.y, r.width, r.height), score.ToString(), 13, Color.white, TextAnchor.UpperRight, true);
        }

        void DrawBattleBottom(Wizard player)
        {
            bool keyboard = player && player.Slot >= 0 && BattleRoster.Slots[player.Slot].Kind == SlotKind.Keyboard;
            if (keyboard && !player.IsDead)
            {
                float keep = scale;
                if (scale < .8f) Rescale(Mathf.Min(Screen.width / 1000f, Screen.height / 750f));
                DrawSkills(player);
                if (scale != keep) Rescale(keep);
                return;
            }
            bool pads = false;
            foreach (var slot in BattleRoster.Slots) pads |= slot.Kind == SlotKind.Pad;
            string hint = pads ? "Mandos: stick izq. mover · stick der. apuntar · RT principal · LT secundario · RB tercero · A esquiva · Start pausa"
                : "Esc: pausa · R: repetir la ronda · M en pausa: menú";
            Text(new Rect(0, h - 26, w, 20), hint, 12, new Color(.68f, .75f, .81f, .9f), TextAnchor.UpperCenter);
        }

        void DrawBattleRound(DuelMatch duel)
        {
            var player = session.Player;
            if (duel.State != RoundState.Over) DrawCupBoard(duel);
            // Eliminado con la ronda en marcha: aviso que no tapa la arena para seguir mirando la pelea.
            if (duel.State == RoundState.Fight && player && player.IsDead && !session.Paused)
            {
                float bw = Mathf.Min(600, w - 30);
                var banner = new Rect((w - bw) / 2, 70, bw, 52);
                Mark("batalla.eliminado", banner);
                Box(banner, new Color(.02f, .03f, .055f, .78f));
                Box(new Rect(banner.x, banner.y, 4, banner.height), player.Look.Marker);
                int allies = 0;
                if (duel.TeamMode) foreach (var f in duel.Fighters) if (f && f != player && !f.IsDead && f.Look.TeamIndex == player.Look.TeamIndex) allies++;
                string head = BattleRoster.Label(player.Slot) + " ELIMINADO" + (duel.TeamMode ? "" : " · " + duel.Place(player) + "º PUESTO");
                string tail = duel.TeamMode
                    ? (allies > 0 ? $"Tu equipo {BattleRoster.TeamTag(player.Look.TeamIndex)} sigue luchando: {allies} {(allies == 1 ? "aliado" : "aliados")} en pie" : "Tu equipo ya no tiene magos en pie")
                    : "La pelea sigue: quedan " + duel.AliveCount + " magos en pie · espera a la siguiente ronda";
                Text(new Rect(banner.x, banner.y + 4, bw, 24), head, 18, player.Look.Marker, TextAnchor.UpperCenter, true);
                Text(new Rect(banner.x, banner.y + 28, bw, 20), tail, 14, Color.white, TextAnchor.UpperCenter);
            }
            if (duel.State != RoundState.Over) { DrawRound(duel); return; }
            DrawBattleResult(duel);
        }

        /// <summary>Fin de ronda de la batalla: quién ganó, marcador (y victorias que faltan en la copa), campeón y opciones.</summary>
        void DrawBattleResult(DuelMatch duel)
        {
            float fade = Mathf.Clamp01(duel.Timer / .5f);
            Box(new Rect(0, 62, w, h - 62), new Color(.02f, .03f, .055f, (duel.CupOver ? .8f : .64f) * fade));
            bool teams = duel.TeamMode;
            var winner = duel.Winner;
            int wt = duel.WinnerTeam;
            Color color = duel.Draw ? new Color(.9f, .92f, 1) : teams && wt >= 0 ? BattleRoster.TeamColors[wt] : winner.Look.Marker;
            string who = duel.Draw ? "" : teams && wt >= 0 ? "EL EQUIPO " + BattleRoster.TeamTag(wt) : BattleRoster.Label(winner.Slot);
            float y = Mathf.Max(72, h / 2 - 250);
            if (duel.CupOver)
            {
                Text(new Rect(0, y, w, 34), "COPA DE LA ACADEMIA · " + duel.Goal + " VICTORIAS", 20, A(Gold, fade), TextAnchor.MiddleCenter, true);
                Text(new Rect(0, y + 34, w, 60), "¡CAMPEÓN: " + who + "!", 46, A(color, fade), TextAnchor.MiddleCenter, true);
                Mark("copa.campeon", new Rect(0, y, w, 94));
            }
            else
            {
                Text(new Rect(0, y, w, 30), duel.Cup ? "COPA · RONDA " + duel.Round + (duel.Replay ? " (REPETICIÓN)" : "") : "RONDA " + duel.Round, 18, A(Muted, fade), TextAnchor.MiddleCenter, true);
                Text(new Rect(0, y + 30, w, 60), duel.Draw ? "¡EMPATE!" : "¡GANA " + who + "!", 48, A(color, fade), TextAnchor.MiddleCenter, true);
            }
            string detail = duel.Draw
                ? (duel.Cup ? "Los últimos cayeron a la vez: la ronda se repite y nadie suma punto" : "Los últimos cayeron a la vez")
                : teams ? "Último equipo con magos en pie · " + string.Join(" · ", TeamMembers(duel, wt))
                : (winner.IsLocalPlayer ? "Persona con " + (BattleRoster.Slots[winner.Slot].Kind == SlotKind.Keyboard ? "teclado y ratón" : "mando") : "Bot") + " · mago de " + ElementSettings.Name(winner.Element).ToLowerInvariant() + " · último mago en pie";
            Text(new Rect(0, y + 92, w, 24), detail, 16, A(Color.white, fade), TextAnchor.MiddleCenter);
            if (duel.Cup && !duel.CupOver)
            {
                string arena = duel.RotateMaps ? (duel.Draw ? "Se repite en " : "Siguiente arena: ") + ArenaMaps.Name(duel.NextMap) : "Arena: " + ArenaMaps.Name(ArenaMaps.Current);
                var arenaRect = new Rect(0, y + 112, w, 20);
                Mark("copa.siguiente-arena", arenaRect);
                Text(arenaRect, arena, 15, A(new Color(.6f, .82f, 1), fade), TextAnchor.MiddleCenter, true);
            }
            float ly = y + 136, lw = Mathf.Min(520, w - 40), lx = (w - lw) / 2;
            Mark("batalla.marcador", new Rect(lx, ly, lw, 10));
            if (teams)
            {
                for (int t = 0; t < 2; t++)
                {
                    Box(new Rect(lx, ly + 2, lw, 30), new Color(.06f, .08f, .12f, .9f * fade));
                    Box(new Rect(lx, ly + 2, 5, 30), BattleRoster.TeamColors[t]);
                    Text(new Rect(lx + 14, ly + 6, 200, 24), BattleRoster.TeamTag(t), 18, A(BattleRoster.TeamColors[t], fade), TextAnchor.UpperLeft, true);
                    Text(new Rect(lx + 180, ly + 9, lw - 380, 22), string.Join(" · ", TeamMembers(duel, t)), 13, A(Muted, fade), TextAnchor.UpperLeft);
                    Text(new Rect(lx, ly + 6, lw - 12, 24), ScoreText(duel, duel.TeamWins[t]), 16, A(Color.white, fade), TextAnchor.UpperRight, true);
                    ly += 34;
                }
            }
            else
            {
                var order = new List<Wizard>(duel.Fighters);
                order.RemoveAll(f => !f);
                if (duel.Cup) order.Sort((a, b) => duel.SlotWins[b.Slot] != duel.SlotWins[a.Slot] ? duel.SlotWins[b.Slot].CompareTo(duel.SlotWins[a.Slot]) : a.Slot.CompareTo(b.Slot));
                else order.Sort((a, b) => duel.Place(a) != duel.Place(b) ? duel.Place(a).CompareTo(duel.Place(b)) : a.Slot.CompareTo(b.Slot));
                foreach (var f in order)
                {
                    Box(new Rect(lx, ly + 3, 4, 16), f.Look.Marker);
                    Text(new Rect(lx + 12, ly, 44, 22), duel.Place(f) + "º", 15, A(Color.white, fade), TextAnchor.UpperLeft, true);
                    Text(new Rect(lx + 52, ly, 260, 22), BattleRoster.Label(f.Slot) + " · " + BattleRoster.KindTag(f.Slot) + " · " + ElementTitle(f.Element), 15, A(f.Look.Marker, fade), TextAnchor.UpperLeft, true);
                    Text(new Rect(lx, ly, lw, 22), duel.Cup ? ScoreText(duel, duel.SlotWins[f.Slot]) : "victorias " + duel.SlotWins[f.Slot], 14, A(new Color(1, .85f, .5f), fade), TextAnchor.UpperRight, true);
                    ly += 23;
                }
            }
            if (duel.Draws > 0) { Text(new Rect(lx, ly, lw, 20), "Empates: " + duel.Draws, 13, A(Muted, fade), TextAnchor.UpperRight); ly += 20; }
            float gap = 12, bw = Mathf.Min(300, (w - 40 - gap) / 2);
            var next = new Rect(w / 2 - bw - gap / 2, ly + 12, bw, 66);
            var lobby = new Rect(w / 2 + gap / 2, ly + 12, bw, 66);
            Mark("batalla.revancha", next);
            Mark("batalla.sala", lobby);
            string nextTitle = duel.CupOver ? "Otra copa" : duel.Cup ? (duel.Draw ? "Repetir la ronda" : "Siguiente ronda") : "Revancha";
            string nextInfo = duel.CupOver ? "Mismo grupo, marcador a cero · Enter / A" : "Mismos participantes · Enter / R o A";
            if (Button(next, nextTitle, nextInfo, duel.CupOver ? Gold : color, duel.CanRematch || duel.CanStartNewCup)) session.RequestRematch();
            if (Button(lobby, "Volver a la sala", "Retroceso · B en un mando", new Color(.75f, .8f, .9f), duel.Timer >= DuelMatch.RematchDelay)) session.ReturnToBattleLobby();
            Text(new Rect(0, ly + 86, w, 22), "M: menú de modos · Esc: pausa", 13, A(new Color(.75f, .8f, .86f), fade), TextAnchor.MiddleCenter);
        }

        static string ScoreText(DuelMatch duel, int score)
        {
            if (!duel.Cup) return score + (score == 1 ? " victoria" : " victorias");
            int left = Mathf.Max(0, duel.Goal - score);
            return score + " / " + duel.Goal + (left == 0 ? " · ¡CAMPEÓN!" : " · faltan " + left);
        }

        static List<string> TeamMembers(DuelMatch duel, int team)
        {
            var names = new List<string>();
            foreach (var f in duel.Fighters)
                if (f && f.Look.TeamIndex == team) names.Add(BattleRoster.Label(f.Slot) + (f.IsLocalPlayer ? "" : " bot"));
            return names;
        }

        // ---------- Ajustes ----------

        static readonly Color SettingsAccent = new Color(1, .79f, .43f);

        void DrawSettings()
        {
            Box(new Rect(0, 0, w, h), new Color(.02f, .03f, .055f, session.MenuOpen ? .9f : .86f));
            float pw = Mathf.Min(680, w - 32), x = (w - pw) / 2;
            float rowH = 76, diffH = 96, gap = 12;
            float total = 84 + rowH * 2 + diffH + gap * 3 + 62 + 70;
            float y = Mathf.Max(14, (h - total) / 2);
            Text(new Rect(0, y, w, 46), "AJUSTES", 36, SettingsAccent, TextAnchor.MiddleCenter, true);
            Text(new Rect(0, y + 46, w, 24), "Se guardan al momento y se conservan al cerrar el juego", 15, new Color(.75f, .8f, .86f), TextAnchor.MiddleCenter);
            y += 84;
            SliderRow(0, new Rect(x, y, pw, rowH), "Volumen general", GameSettings.Volume == 0 ? "Silencio" : "Toda la mezcla de sonidos", GameSettings.Volume, "volumen");
            y += rowH + gap;
            SliderRow(1, new Rect(x, y, pw, rowH), "Temblor de cámara", GameSettings.Shake == 0 ? "Sin temblor: la cámara no se mueve" : "Sacudida en golpes, sellos y muros", GameSettings.Shake, "temblor");
            y += rowH + gap;
            DifficultyRow(2, new Rect(x, y, pw, diffH));
            y += diffH + gap;
            float bw = (pw - gap) / 2;
            ActionButton(3, new Rect(x, y, bw, 62), "Restaurar valores originales", GameSettings.AreDefaults ? "Ya están los originales" : "Volumen 100 % · temblor 100 % · Normal", "ajustes.restaurar");
            ActionButton(4, new Rect(x + bw + gap, y, bw, 62), "Volver", session.MenuOpen ? "Al menú de modos" : "A la pausa", "ajustes.volver");
            y += 62 + 14;
            Text(new Rect(0, y, w, 22), "Teclado: ↑ / ↓ elegir · ← / → cambiar · Enter aceptar · Esc volver", 14, Color.white, TextAnchor.MiddleCenter, true);
            Text(new Rect(0, y + 24, w, 22), "Mando: cruceta o stick para elegir y cambiar · A / Cruz aceptar · B / Círculo volver · Ratón: clic", 14, new Color(.75f, .8f, .86f), TextAnchor.MiddleCenter);
        }

        void RowFrame(int row, Rect rect)
        {
            bool selected = session.SettingsSelection == row;
            Box(rect, selected ? new Color(.1f, .14f, .2f, .98f) : new Color(.05f, .07f, .1f, .95f));
            Box(new Rect(rect.x, rect.y, 5, rect.height), selected ? SettingsAccent : new Color(.3f, .32f, .36f));
            if (selected) Text(new Rect(rect.x - 24, rect.y + rect.height / 2 - 14, 20, 28), "›", 24, Color.white, TextAnchor.MiddleCenter, true);
        }

        /// <summary>Botón pequeño (flechas). Devuelve verdadero al pulsarlo.</summary>
        bool SmallButton(Rect rect, string text, string key)
        {
            Mark(key, rect);
            bool hover = AcceptMouse && rect.Contains(Event.current.mousePosition);
            Box(rect, hover ? new Color(.22f, .27f, .35f) : new Color(.14f, .17f, .23f));
            Text(rect, text, 18, Color.white, TextAnchor.MiddleCenter, true);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none) && AcceptMouse;
        }

        void SliderRow(int row, Rect rect, string title, string detail, float value, string key)
        {
            RowFrame(row, rect);
            Text(new Rect(rect.x + 20, rect.y + 12, 300, 28), title, 21, Color.white, TextAnchor.UpperLeft, true);
            Text(new Rect(rect.x + 20, rect.y + 42, 300, 22), detail, 13, new Color(.72f, .78f, .84f));
            float ax = rect.xMax - 382, cy = rect.y + rect.height / 2;
            if (SmallButton(new Rect(ax, cy - 18, 38, 36), "◄", key + ".menos")) session.ChangeSetting(row, -1);
            int filled = Mathf.RoundToInt(value * 10);
            for (int i = 0; i < 10; i++)
            {
                var seg = new Rect(ax + 46 + i * 22, cy - 13, 19, 26);
                Box(seg, i < filled ? SettingsAccent : new Color(.2f, .23f, .29f));
                if (GUI.Button(seg, GUIContent.none, GUIStyle.none) && AcceptMouse) session.SetSetting(row, (i + 1) / 10f);
            }
            if (SmallButton(new Rect(ax + 270, cy - 18, 38, 36), "►", key + ".mas")) session.ChangeSetting(row, 1);
            Text(new Rect(ax + 312, cy - 14, 66, 28), GameSettings.Percent(value), 20, value == 0 ? new Color(1, .6f, .5f) : Color.white, TextAnchor.MiddleRight, true);
            if (GUI.Button(rect, GUIContent.none, GUIStyle.none) && AcceptMouse) session.SelectSettingsRow(row);
        }

        void DifficultyRow(int row, Rect rect)
        {
            RowFrame(row, rect);
            var current = GameSettings.Difficulty;
            Text(new Rect(rect.x + 20, rect.y + 12, 300, 28), "Dificultad del rival", 21, Color.white, TextAnchor.UpperLeft, true);
            Text(new Rect(rect.x + 20, rect.y + 40, 300, 22), "Duelo de práctica y bots de la batalla", 13, new Color(.72f, .78f, .84f));
            float ax = rect.xMax - 382, cw = (378 - 16) / 3f;
            for (int i = 0; i < 3; i++)
            {
                var d = (AIDifficulty)i;
                var chip = new Rect(ax + i * (cw + 8), rect.y + 12, cw, 36);
                Mark("dificultad." + i, chip);
                bool on = d == current;
                bool hover = AcceptMouse && chip.Contains(Event.current.mousePosition);
                Box(chip, on ? SettingsAccent : hover ? new Color(.22f, .27f, .35f) : new Color(.14f, .17f, .23f));
                Text(chip, GameSettings.Name(d), 17, on ? new Color(.08f, .06f, .03f) : Color.white, TextAnchor.MiddleCenter, true);
                if (GUI.Button(chip, GUIContent.none, GUIStyle.none) && AcceptMouse) session.SetSetting(row, i);
            }
            Text(new Rect(rect.x + 20, rect.y + 66, rect.width - 40, 22), GameSettings.Describe(current) + " · mismo daño, vida y recargas que tú", 14, new Color(.85f, .88f, .92f));
            if (GUI.Button(rect, GUIContent.none, GUIStyle.none) && AcceptMouse) session.SelectSettingsRow(row);
        }

        void ActionButton(int row, Rect rect, string title, string detail, string key)
        {
            Mark(key, rect);
            bool selected = session.SettingsSelection == row;
            bool hover = AcceptMouse && rect.Contains(Event.current.mousePosition);
            Box(rect, selected ? new Color(.1f, .14f, .2f, .98f) : hover ? new Color(.08f, .1f, .15f, .97f) : new Color(.05f, .07f, .1f, .95f));
            Box(new Rect(rect.x, rect.y, 5, rect.height), selected ? SettingsAccent : new Color(.3f, .32f, .36f));
            if (selected)
            {
                Box(new Rect(rect.x, rect.y, rect.width, 2), SettingsAccent);
                Box(new Rect(rect.x, rect.yMax - 2, rect.width, 2), SettingsAccent);
            }
            Text(new Rect(rect.x + 18, rect.y + 9, rect.width - 24, 26), title, 18, Color.white, TextAnchor.UpperLeft, true);
            Text(new Rect(rect.x + 18, rect.y + 36, rect.width - 24, 20), detail, 13, new Color(.72f, .78f, .84f));
            if (GUI.Button(rect, GUIContent.none, GUIStyle.none) && AcceptMouse) session.ActivateSetting(row);
        }

        void DrawTrainingDeath()
        {
            float fade = Mathf.Clamp01(deathTimer / .6f);
            Box(new Rect(0, 0, w, h), new Color(.02f, .03f, .055f, .8f * fade));
            Text(new Rect(0, h / 2 - 70, w, 55), "TE QUEDASTE SIN MAGIA", 32, new Color(1, .79f, .43f, fade), TextAnchor.MiddleCenter, true);
            Text(new Rect(0, h / 2 - 10, w, 28), "Objetivos abatidos: " + session.Defeated, 18, new Color(1, 1, 1, fade), TextAnchor.MiddleCenter);
            Text(new Rect(0, h / 2 + 24, w, 28), Drill.Active ? "R: repetir la situación · Retroceso: volver a la ficha · M: menú" : "Pulsa R para volver a la arena · M: cambiar de modo", 18, new Color(1, 1, 1, fade * (.7f + Mathf.Sin(Time.unscaledTime * 4) * .3f)), TextAnchor.MiddleCenter, true);
        }
    }
}
