using System.Collections.Generic;
using UnityEngine;

namespace MagicWars
{
    /// <summary>Interfaz en pantalla (IMGUI): menú de modos, vida, recargas, marcadores, avisos y resultados.</summary>
    public sealed class ArenaHud : MonoBehaviour
    {
        ArenaSession session;
        float shownHealth = Wizard.MaxHealth, shownRival = Wizard.MaxHealth, deathTimer, lastHurtSeen = -10, hurtFlash;
        readonly float[] readyFlash = new float[3];
        readonly float[] previousWait = new float[3];
        PracticeTarget[] targets;
        GUIStyle label, shadow;
        Texture2D pixel, vignette;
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
            float[] waits = { player.PrimaryWait, player.SecondaryWait, player.DashWait };
            for (int i = 0; i < 3; i++)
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
        }

        void OnDestroy() { if (vignette) Destroy(vignette); }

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

            if (session.SettingsOpen) { DrawSettings(); return; }
            if (session.MenuOpen) { DrawMenu(); return; }
            if (session.ClassSelectOpen) { DrawClassSelect(); return; }
            if (session.LobbyOpen) { DrawLocalLobby(); return; }
            var player = session.Player;
            if (!session.IsLocal) DrawVignette(player);
            DrawWorldMarkers();
            DrawFloatingTexts();
            DrawPlayerPanel(player);
            if (session.IsDuel) DrawDuelTop();
            else DrawTrainingCounter();
            if (session.IsLocal) DrawLocalSkills(); else DrawSkills(player);
            if (session.IsDuel && session.Duel) DrawRound(session.Duel);
            if (session.Paused) DrawPause();
            else if (session.Mode == ArenaMode.Training && player.IsDead) DrawTrainingDeath();
        }

        void DrawMenu()
        {
            Box(new Rect(0, 0, w, h), new Color(.02f, .03f, .055f, .86f));
            float cardW = Mathf.Min(600, w - 40);
            float x = (w - cardW) / 2, y = Mathf.Max(30, h / 2 - 245);
            Text(new Rect(0, y, w, 56), "MAGIC WARS", 46, new Color(1, .79f, .43f), TextAnchor.MiddleCenter, true);
            Text(new Rect(0, y + 56, w, 26), "Elige un modo; después elegirás tu elemento: fuego, hielo o agua", 16, new Color(.75f, .8f, .86f), TextAnchor.MiddleCenter);
            if (Button(new Rect(x, y + 100, cardW, 78), "1 · Arena de entrenamiento", "Muñecos y centinelas para practicar los hechizos", new Color(.98f, .55f, .16f)))
                session.SelectMenu(0);
            if (Button(new Rect(x, y + 192, cardW, 78), "2 · Duelo de práctica", "Uno contra uno ante un mago de fuego controlado por la computadora", WizardLook.Rival.Hud))
                session.SelectMenu(1);
            if (Button(new Rect(x, y + 284, cardW, 78), "3 · Duelo local", "Dos personas · teclado + mando o dos mandos", new Color(.35f, .85f, 1)))
                session.OpenLocalLobby();
            var settingsCard = new Rect(x, y + 376, cardW, 70);
            Mark("menu.ajustes", settingsCard);
            if (Button(settingsCard, "4 · Ajustes", "Volumen, temblor de cámara y dificultad del rival", new Color(.75f, .8f, .9f)))
                session.SelectMenu(3);
            float next = y + 458;
            if (!Application.isEditor)
            {
                if (Button(new Rect(x, next, cardW, 52), "5 · Salir", null, new Color(.5f, .55f, .6f))) session.Quit();
                next += 64;
            }
            int sel = session.MenuSelection;
            float arrow = sel < 3 ? y + 100 + sel * 92 + 39 : sel == 3 ? y + 376 + 35 : y + 458 + 26;
            Text(new Rect(x - 25, arrow - 14, 22, 28), "›", 24, Color.white, TextAnchor.MiddleCenter, true);
            Text(new Rect(0, next + 6, w, 22), "Mando: cruceta para elegir · A / Cruz para confirmar · O usa las teclas 1 a " + ArenaSession.MenuCount, 13, new Color(.68f, .75f, .81f), TextAnchor.MiddleCenter);
        }

        // ---------- Elementos ----------

        static Color ElementColor(Element element) =>
            element == Element.Ice ? new Color(.55f, .9f, 1) : element == Element.Water ? new Color(.3f, .55f, 1) : new Color(.98f, .55f, .16f);

        static string ElementTitle(Element element) => element == Element.Ice ? "HIELO" : element == Element.Water ? "AGUA" : "FUEGO";

        static (string name, string info)[] ElementSkills(Element element)
        {
            if (element == Element.Ice)
            {
                var v = ElementSettings.Ice;
                return new[]
                {
                    ("Esquirla de hielo", $"{v.DanoEsquirla} de daño · ralentiza {v.Ralentizacion * 100:0} % durante {v.DuracionRalentizacion:0.0} s"),
                    ("Muro de hielo", $"{v.VidaMuro} de vida · {v.DuracionMuro:0} s · alcance {v.AlcanceMuro:0} m · el fuego lo derrite"),
                };
            }
            if (element == Element.Water)
            {
                var a = ElementSettings.Water;
                return new[]
                {
                    ("Pulso de agua", $"{a.DanoPulso} de daño · empuja {a.Empuje:0.0} m · alcance {a.AlcancePulso:0} m"),
                    ("Charco", $"Radio {a.RadioCharco:0.0} m · {a.DuracionCharco:0} s · se congela · apaga sellos"),
                };
            }
            var f = ElementSettings.Fire;
            return new[]
            {
                ("Bola de fuego", $"{f.DanoBola} de daño · recarga {f.RecargaBola:0.00} s · derrite el hielo"),
                ("Sello de brasas", $"{f.DanoSello} de daño en área · aviso {f.AvisoSello:0.0} s · alcance {f.AlcanceSello:0} m"),
            };
        }

        /// <summary>Tarjeta de un elemento con sus dos habilidades. Devuelve verdadero si se pulsa.</summary>
        bool ElementCard(Rect rect, Element element, bool selected, string caption, bool clickable)
        {
            Color color = ElementColor(element);
            bool hover = clickable && AcceptMouse && rect.Contains(Event.current.mousePosition);
            Box(rect, selected ? new Color(.1f, .14f, .2f, .98f) : hover ? new Color(.08f, .1f, .15f, .97f) : new Color(.05f, .07f, .1f, .95f));
            Box(new Rect(rect.x, rect.y, rect.width, 4), selected ? color : A(color, .35f));
            if (selected)
            {
                Box(new Rect(rect.x, rect.y, 3, rect.height), color);
                Box(new Rect(rect.xMax - 3, rect.y, 3, rect.height), color);
                Box(new Rect(rect.x, rect.yMax - 3, rect.width, 3), color);
            }
            Text(new Rect(rect.x + 16, rect.y + 12, rect.width - 32, 34), ElementTitle(element), 26, selected ? color : Color.Lerp(color, Color.white, .3f), TextAnchor.UpperLeft, true);
            if (!string.IsNullOrEmpty(caption)) Text(new Rect(rect.x + 16, rect.y + 18, rect.width - 32, 22), caption, 13, new Color(.75f, .8f, .86f), TextAnchor.UpperRight, true);
            var skills = ElementSkills(element);
            for (int i = 0; i < skills.Length; i++)
            {
                float sy = rect.y + 54 + i * 50;
                Text(new Rect(rect.x + 16, sy, rect.width - 32, 22), (i == 0 ? "Principal · " : "Secundario · ") + skills[i].name, 16, Color.white, TextAnchor.UpperLeft, true);
                Text(new Rect(rect.x + 16, sy + 22, rect.width - 32, 20), skills[i].info, 13, new Color(.76f, .82f, .88f));
            }
            return clickable && GUI.Button(rect, GUIContent.none, GUIStyle.none) && AcceptMouse;
        }

        void DrawClassSelect()
        {
            Box(new Rect(0, 0, w, h), new Color(.02f, .03f, .055f, .9f));
            bool duel = session.PendingMode == ArenaMode.Duel;
            int count = ArenaSession.Selectable.Length;
            float gap = 16, cardW = Mathf.Min(370, (w - 40 - gap * (count - 1)) / count), cardH = 160;
            bool stacked = cardW < 300;
            if (stacked) cardW = Mathf.Min(460, w - 40);
            float total = stacked ? cardH * count + gap * (count - 1) : cardH;
            float y = Mathf.Max(20, h / 2 - (total + 150) / 2);
            Text(new Rect(0, y, w, 46), "ELIGE TU ELEMENTO", 36, new Color(1, .79f, .43f), TextAnchor.MiddleCenter, true);
            Text(new Rect(0, y + 46, w, 24), duel ? "Duelo de práctica · el rival de la computadora es siempre un mago de fuego" : "Arena de entrenamiento", 15, new Color(.75f, .8f, .86f), TextAnchor.MiddleCenter);
            for (int i = 0; i < count; i++)
            {
                var element = ArenaSession.Selectable[i];
                var rect = stacked
                    ? new Rect((w - cardW) / 2, y + 86 + i * (cardH + gap), cardW, cardH)
                    : new Rect((w - cardW * count - gap * (count - 1)) / 2 + i * (cardW + gap), y + 86, cardW, cardH);
                if (ElementCard(rect, element, session.ClassSelection == element, (i + 1).ToString(), true)) session.ConfirmClass(element);
            }
            float fy = y + 86 + total + 16;
            bool pad = LocalPlayers.SoloUsesPad;
            Text(new Rect(0, fy, w, 22), pad ? "Cruceta ◄ ►: elegir · A / Cruz: confirmar · B / Círculo: volver" : "1: Fuego · 2: Hielo · 3: Agua · ← / → y Enter · clic en una tarjeta · Esc: volver", 15, Color.white, TextAnchor.MiddleCenter, true);
            Text(new Rect(0, fy + 26, w, 20), "Los tres elementos comparten vida, velocidad y esquiva; cambian sus hechizos.", 13, new Color(.68f, .75f, .81f), TextAnchor.MiddleCenter);
        }

        void DrawLocalLobby()
        {
            Box(new Rect(0, 0, w, h), new Color(.02f, .03f, .055f, .94f));
            float cw = Mathf.Min(640, w - 40), x = (w - cw) / 2, y = Mathf.Max(16, h / 2 - 260);
            Text(new Rect(0, y, w, 44), "DUELO LOCAL", 34, Color.white, TextAnchor.MiddleCenter, true);
            if (Button(new Rect(x, y + 52, cw, 70), LocalPlayers.TwoPads ? "Dos mandos" : "Teclado y ratón + un mando", "X o clic aquí para cambiar la combinación", new Color(.35f, .85f, 1)))
                session.ToggleLocalLayout();
            for (int i = 1; i <= 2; i++)
            {
                bool connected = i == 1 && !LocalPlayers.TwoPads || LocalPlayers.Connected(LocalPlayers.GetPad(i));
                Color color = i == 1 ? WizardLook.FirstMarker : WizardLook.SecondMarker;
                var element = ArenaWorld.ChosenElements[i - 1];
                float sy = y + 136 + (i - 1) * 108;
                var row = new Rect(x, sy, cw, 98);
                Box(row, new Color(.06f, .08f, .12f));
                Box(new Rect(x, sy, 4, row.height), color);
                Text(new Rect(x + 15, sy + 6, cw * .45f, 23), "JUGADOR " + i + (connected ? " · LISTO" : " · SIN MANDO"), 17, color, TextAnchor.UpperLeft, true);
                Text(new Rect(x + 15, sy + 30, cw * .45f, 22), LocalPlayers.Label(i), 14, Color.white);
                bool keyboardPlayer = i == 1 && !LocalPlayers.TwoPads;
                string how = keyboardPlayer ? "A / D o ← / → (o clic)" : connected ? "Cruceta ◄ ► de su mando" : "Únete para elegir";
                Text(new Rect(x + 15, sy + 54, cw * .45f, 20), "Elemento: " + how, 12, new Color(.7f, .78f, .86f));
                var skills = ElementSkills(element);
                Text(new Rect(x + 15, sy + 74, cw - 30, 20), skills[0].name + " · " + skills[1].name, 12, ElementColor(element));
                // Selector de elemento: el ratón solo vale para J1 cuando juega con teclado y ratón.
                int options = ArenaSession.Selectable.Length;
                float bw = Mathf.Min(100, cw * .16f);
                for (int e = 0; e < options; e++)
                {
                    var option = ArenaSession.Selectable[e];
                    var r = new Rect(x + cw - 15 - (options - e) * (bw + 8) + 8, sy + 10, bw, 40);
                    bool on = element == option;
                    Color c = ElementColor(option);
                    Box(r, on ? A(c, .9f) : new Color(.1f, .12f, .16f));
                    Text(r, ElementTitle(option), 16, on ? new Color(.05f, .06f, .09f) : A(c, .8f), TextAnchor.MiddleCenter, true);
                    if (keyboardPlayer && GUI.Button(r, GUIContent.none, GUIStyle.none) && AcceptMouse) session.SetLocalElement(1, option);
                }
            }
            float by = y + 136 + 2 * 108 + 6;
            if (Button(new Rect(x, by, cw, 62), "Comenzar", "Enter o botón Start / Options de un mando asignado", new Color(.4f, 1, .6f), LocalPlayers.Ready)) session.StartLocal();
            Text(new Rect(0, by + 72, w, 24), "Pulsa A / Cruz en cada mando para unirte · Esc: volver · podéis elegir el mismo elemento", 14, Color.white, TextAnchor.MiddleCenter);
            Text(new Rect(0, by + 98, w, 22), "Con dos mandos: botón superior X / Cuadrado para cambiar la combinación", 13, new Color(.7f, .8f, .9f), TextAnchor.MiddleCenter);
        }

        void DrawLocalSkills()
        {
            float cw = Mathf.Min(440, (w - 45) / 2);
            for (int i = 0; i < 2; i++)
            {
                var wizard = i == 0 ? session.Player : ArenaWorld.Rival;
                if (!wizard) continue;
                float x = i == 0 ? 15 : w - cw - 15;
                Box(new Rect(x, h - 82, cw, 62), new Color(.025f, .04f, .065f, .95f));
                bool pad = LocalPlayers.UsesPad(i + 1);
                bool ice = wizard.Element == Element.Ice, water = wizard.Element == Element.Water;
                string first = ice ? "esquirla" : water ? "pulso" : "fuego", second = ice ? "muro" : water ? "charco" : "sello";
                Text(new Rect(x + 10, h - 78, cw - 20, 22), "J" + (i + 1) + " · " + ElementTitle(wizard.Element) + " · " + (pad ? $"RT: {first}  LT: {second}  A: esquiva" : $"Clic izq.: {first}  Q: {second}  Espacio: esquiva"), 13, wizard.Look.Marker, TextAnchor.UpperLeft, true);
                float[] waits = { wizard.PrimaryWait, wizard.SecondaryWait, wizard.DashWait };
                string[] names = { ice ? "Esquirla" : water ? "Pulso" : "Fuego", ice ? "Muro" : water ? "Charco" : "Sello", "Esquiva" };
                for (int j = 0; j < 3; j++)
                    Text(new Rect(x + 10 + j * (cw - 20) / 3, h - 50, (cw - 20) / 3, 25), names[j] + ": " + (waits[j] <= 0 ? "LISTO" : waits[j].ToString("0.0") + " s"), 13, Color.white);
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
            if (rival) HealthPanel(new Rect(w - panelW - 14, 10, panelW, 58), (session.IsLocal ? "JUGADOR 2 · " + ElementTitle(rival.Element) : "RIVAL · MAGO DE CENIZA (IA)"), rival, shownRival, true);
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
            float gap = 10;
            float cardW = Mathf.Min(220, (w - 40 - gap * 2) / 3);
            float total = cardW * 3 + gap * 2;
            float x = (w - total) / 2, y = h - 86;
            bool pad = (player.Brain as PlayerWizardInput)?.UsesGamepad == true;
            var kit = player.Kit;
            accent = kit ? kit.Accent : new Color(.98f, .55f, .16f);
            Skill(new Rect(x, y, cardW, 56), 0, pad ? "RT / R2" : "CLIC IZQ.", kit ? kit.PrimaryName : "Disparo", player.PrimaryWait, player.PrimaryCooldown);
            Skill(new Rect(x + cardW + gap, y, cardW, 56), 1, pad ? "LT / L2" : "CLIC DER. / Q", kit ? kit.SecondaryName : "Hechizo", player.SecondaryWait, player.SecondaryCooldown);
            Skill(new Rect(x + (cardW + gap) * 2, y, cardW, 56), 2, pad ? "A / CRUZ" : "ESPACIO", "Esquiva", player.DashWait, Wizard.DashCooldown);
            string hint = pad ? "Stick izq.: mover · Stick der.: apuntar · Start / Options: pausa" : w > 820 ? "WASD / flechas: mover    Ratón: apuntar    Esc: pausa    R: reiniciar" : "Esc: pausa · R: reiniciar";
            Text(new Rect(0, h - 25, w, 20), hint, 12, new Color(.68f, .75f, .81f, .9f), TextAnchor.UpperCenter);
        }

        Color accent = new Color(.98f, .55f, .16f);

        void Skill(Rect rect, int index, string key, string name, float wait, float duration)
        {
            bool ready = wait <= 0;
            duration = Mathf.Max(.01f, duration);
            Box(rect, new Color(.035f, .055f, .08f, .94f));
            if (readyFlash[index] > 0) Box(rect, A(Color.Lerp(accent, Color.white, .3f), readyFlash[index] * .45f));
            // Oscurece la tarjeta según lo que falta de recarga.
            if (!ready) Box(new Rect(rect.x, rect.y, rect.width, rect.height * Mathf.Clamp01(wait / duration)), new Color(0, 0, 0, .35f));
            Box(new Rect(rect.x, rect.y, 3, rect.height), ready ? accent : new Color(.35f, .38f, .43f));
            Text(new Rect(rect.x + 12, rect.y + 6, rect.width - 20, 18), key, 11, A(Color.Lerp(accent, Color.white, .35f), ready ? 1 : .6f), TextAnchor.UpperLeft, true);
            Text(new Rect(rect.x + 12, rect.y + 23, rect.width - 20, 24), name, 16, ready ? Color.white : new Color(.7f, .73f, .78f), TextAnchor.UpperLeft, true);
            Text(new Rect(rect.x + 8, rect.y + 6, rect.width - 16, 18), ready ? "LISTO" : wait.ToString("0.0") + " s", 12, ready ? new Color(.55f, 1, .6f) : new Color(.85f, .88f, .92f), TextAnchor.UpperRight, true);
            Box(new Rect(rect.x, rect.yMax - 4, rect.width, 4), new Color(.12f, .14f, .17f));
            Box(new Rect(rect.x, rect.yMax - 4, rect.width * Mathf.Clamp01(1 - wait / duration), 4), accent);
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
                float barW = wizard.IsLocalPlayer ? 54 : 64;
                Box(new Rect(head.x - barW / 2 - 1, head.y - 1, barW + 2, 7), new Color(.02f, .03f, .05f, .9f));
                Box(new Rect(head.x - barW / 2, head.y, barW * wizard.Health / Wizard.MaxHealth, 5), look.Marker);
                float dash = 1 - wizard.DashWait / Wizard.DashCooldown;
                Box(new Rect(head.x - barW / 2, head.y + 7, barW * dash, 2), wizard.DashWait <= 0 ? look.Light : new Color(.6f, .6f, .65f));
                string tag = session.IsLocal ? (wizard == session.Player ? "▼ JUGADOR 1" : "▼ JUGADOR 2") : wizard.IsLocalPlayer ? "▼ TÚ" : "▼ RIVAL";
                Text(new Rect(head.x - 60, head.y - 22, 120, 20), tag, 13, look.Marker, TextAnchor.MiddleCenter, true);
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
                Text(new Rect(0, h / 2 - 92, w, 30), "RONDA " + duel.Round, 18, new Color(.8f, .84f, .9f), TextAnchor.MiddleCenter, true);
                Text(new Rect(0, h / 2 - 66, w, 100), number.ToString(), Mathf.RoundToInt(72 * pop), new Color(1, .79f, .43f), TextAnchor.MiddleCenter, true);
                Text(new Rect(0, h / 2 + 30, w, 24), "Prepárate: el combate empieza al terminar la cuenta", 14, new Color(.75f, .8f, .86f), TextAnchor.MiddleCenter);
            }
            else if (duel.State == RoundState.Fight && duel.Timer < DuelMatch.FightBannerTime)
            {
                float a = 1 - Mathf.Clamp01((duel.Timer - .5f) / .4f);
                Text(new Rect(0, h / 2 - 60, w, 90), "¡A LUCHAR!", Mathf.RoundToInt(60 + duel.Timer * 20), new Color(1, .8f, .4f, a), TextAnchor.MiddleCenter, true);
            }
            else if (duel.State == RoundState.Over)
            {
                float fade = Mathf.Clamp01(duel.Timer / .5f);
                Box(new Rect(0, 0, w, h), new Color(.02f, .03f, .055f, .6f * fade));
                bool won = duel.PlayerWon;
                Color color = won ? new Color(1, .8f, .35f) : new Color(1, .38f, .38f);
                Text(new Rect(0, h / 2 - 120, w, 70), session.IsLocal ? (won ? "¡GANA JUGADOR 1!" : "¡GANA JUGADOR 2!") : won ? "¡VICTORIA!" : "DERROTA", 54, A(color, fade), TextAnchor.MiddleCenter, true);
                Text(new Rect(0, h / 2 - 50, w, 26), session.IsLocal ? "Una ronda más para el mago vencedor" : won ? "Has apagado la llama del rival" : "El rival te ha dejado sin magia", 17, A(Color.white, fade), TextAnchor.MiddleCenter);
                Text(new Rect(0, h / 2 - 20, w, 26), (session.IsLocal ? "J1 " : "Tú ") + duel.PlayerWins + "  –  " + duel.RivalWins + (session.IsLocal ? " J2" : " Rival"), 20, A(Color.white, fade), TextAnchor.MiddleCenter, true);
                float bw = Mathf.Min(360, w - 40);
                if (Button(new Rect((w - bw) / 2, h / 2 + 20, bw, 70), "Revancha", "Enter / R o A / Cruz en un mando", won ? new Color(1, .8f, .35f) : WizardLook.Rival.Hud, duel.CanRematch))
                    session.RequestRematch();
                Text(new Rect(0, h / 2 + 100, w, 22), "M: cambiar de modo · Esc: pausa", 13, A(new Color(.75f, .8f, .86f), fade), TextAnchor.MiddleCenter);
            }
        }

        void DrawPause()
        {
            Box(new Rect(0, 0, w, h), new Color(.02f, .03f, .055f, .82f));
            float y = h / 2 - 170;
            Text(new Rect(0, y, w, 50), session.InputLost ? "MANDO DESCONECTADO" : "PAUSA", 34, new Color(1, .79f, .43f), TextAnchor.MiddleCenter, true);
            var player = session.Player;
            bool ice = player && player.Element == Element.Ice, water = player && player.Element == Element.Water;
            string primary = ice ? "Esquirla de hielo" : water ? "Pulso de agua" : "Bola de fuego", secondary = ice ? "Muro de hielo" : water ? "Charco" : "Sello de brasas";
            string[] lines =
            {
                "Mover: WASD o flechas",
                "Apuntar: ratón (la línea muestra la trayectoria)",
                primary + ": clic izquierdo (mantener para repetir)" + (ice ? " · ralentiza" : water ? " · empuja" : ""),
                secondary + ": clic derecho o Q (alcance " + (player ? player.SecondaryRange : 6).ToString("0") + " m)" + (ice ? " · el fuego lo derrite" : water ? " · el hielo lo congela · apaga sellos" : ""),
                "Esquiva: Espacio (eres intocable durante el recorrido)",
            };
            if (session.IsLocal || LocalPlayers.SoloUsesPad)
                lines = new[] { "Stick izquierdo: mover · Stick derecho: apuntar", "RT / R2: disparo (bola de fuego, esquirla o pulso) · LT / L2: sello, muro o charco", "A / Cruz: esquiva · Start / Options: pausa", "Inclina el stick derecho a medias para acercar el sello, el muro o el charco", "Teclado: WASD + ratón · Q: sello, muro o charco · Espacio: esquiva" };
            if (session.InputLost)
                lines = new[] { "La ronda está detenida y nadie recibe daño.", "Reconecta el mando o pulsa A / Cruz en uno de reemplazo.", "Cada mando conserva su jugador asignado.", "Después pulsa Start / Options o Esc para continuar.", "M: volver al menú de modos" };
            for (int i = 0; i < lines.Length; i++)
                Text(new Rect(0, y + 64 + i * 26, w, 24), lines[i], 16, Color.white, TextAnchor.MiddleCenter);
            string actions = session.IsDuel ? "Esc / Start: continuar · R: repetir · M / Select en pausa: menú" : "Esc: continuar  ·  R: reiniciar  ·  M: cambiar de modo";
            Text(new Rect(0, y + 64 + lines.Length * 26 + 20, w, 24), actions, 15, new Color(1, .79f, .43f), TextAnchor.MiddleCenter, true);
            if (session.InputLost) return;
            float bw = Mathf.Min(380, w - 40);
            var settingsButton = new Rect((w - bw) / 2, y + 64 + lines.Length * 26 + 58, bw, 66);
            Mark("pausa.ajustes", settingsButton);
            if (Button(settingsButton, "Ajustes", "O en el teclado · Y / Triángulo en el mando", new Color(.75f, .8f, .9f))) session.OpenSettings();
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
            Text(new Rect(rect.x + 20, rect.y + 40, 300, 22), "Solo en el duelo de práctica", 13, new Color(.72f, .78f, .84f));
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
            Text(new Rect(0, h / 2 + 24, w, 28), "Pulsa R para volver a la arena · M: cambiar de modo", 18, new Color(1, 1, 1, fade * (.7f + Mathf.Sin(Time.unscaledTime * 4) * .3f)), TextAnchor.MiddleCenter, true);
        }
    }
}
