using System.Collections.Generic;
using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Interfaz del rediseño «Torneo de magos»: menú de cuatro opciones con un mago en primer plano, sala de partida (Batalla y Copa),
    /// «Elige tu mago», combate con la arena despejada (tu vida, tus tres hechizos, la esquiva y el objetivo), resultado con los
    /// detalles aparte y «Magos y hechizos». Pocos paneles, botones grandes y símbolos de clase; las animaciones duran menos de medio segundo.
    /// </summary>
    public sealed partial class ArenaHud
    {
        static readonly Color Night = new Color(.05f, .07f, .12f);
        static readonly Color Panel = new Color(.1f, .13f, .21f, .94f);
        static readonly Color PanelHi = new Color(.15f, .19f, .3f, .97f);
        static readonly Color Ally = new Color(.45f, 1f, .62f);
        static readonly Color Foe = new Color(1f, .42f, .52f);
        int lastMenuSel = -1;
        float menuSelTime;

        /// <summary>Frase corta de cada clase (elección de mago y Magos y hechizos).</summary>
        public static string Tagline(Element e) =>
            e == Element.Ice ? "Frena y controla" : e == Element.Water ? "Empuja y moja el suelo" : e == Element.Wind ? "Rápido y escurridizo" :
            e == Element.Lightning ? "Cadenas entre varios rivales" : e == Element.Earth ? "Golpes pesados de cerca" : e == Element.Nature ? "Trampas y vainas" :
            e == Element.Shadow ? "Cortes desde el ángulo justo" : "Ráfagas y sellos de brasas";

        /// <summary>Retrato del mago de una clase (capas teñidas), con su bastón brillando y una respiración suave.</summary>
        void DrawMage(Rect r, Element e, float alpha = 1, bool animate = true)
        {
            // Estilo 04: el guardián renderizado desde su modelo 3D, sin halo; solo una sombra suave bajo los pies.
            if (Guardians.Has(e))
            {
                if (animate) r.y += Mathf.Sin(Time.unscaledTime * 1.6f) * r.height * .006f;
                GUI.color = new Color(0, 0, 0, .35f * alpha);
                GUI.DrawTexture(new Rect(r.x + r.width * .26f, r.yMax - r.height * .07f, r.width * .48f, r.height * .06f), disc);
                var portrait = GuardianStudio.Portrait(e, true);
                if (portrait) { GUI.color = new Color(1, 1, 1, alpha); GUI.DrawTexture(r, portrait, ScaleMode.ScaleToFit); }
                GUI.color = Color.white;
                return;
            }
            Color c = ElementColor(e);
            float t = Time.unscaledTime;
            float pulse = animate ? .75f + .25f * Mathf.Sin(t * 2.4f) : 1;
            if (animate) r.y += Mathf.Sin(t * 1.6f) * r.height * .006f;
            GUI.color = new Color(0, 0, 0, .4f * alpha);
            GUI.DrawTexture(new Rect(r.x + r.width * .24f, r.yMax - r.height * .1f, r.width * .52f, r.height * .07f), disc);
            float g = r.width * .26f * (animate ? .9f + .1f * pulse : 1);
            GUI.color = A(c, .28f * pulse * alpha);
            GUI.DrawTexture(new Rect(r.x + r.width * .795f - g / 2, r.y + r.height * .23f - g / 2, g, g), disc);
            // Las texturas de los iconos tienen la Y hacia abajo: el retrato se dibuja volteado para que el sombrero quede arriba.
            void Layer(GameIcons.MagePart part, Color col) { GUI.color = A(col, alpha); GUI.DrawTextureWithTexCoords(r, GameIcons.Mage(e, part), new Rect(0, 1, 1, -1)); }
            Layer(GameIcons.MagePart.Staff, new Color(.5f, .36f, .22f));
            Layer(GameIcons.MagePart.Body, Color.Lerp(c, new Color(.1f, .08f, .16f), .42f));
            Layer(GameIcons.MagePart.Face, new Color(.94f, .85f, .74f));
            Layer(GameIcons.MagePart.Trim, Color.Lerp(c, Color.white, .3f));
            Layer(GameIcons.MagePart.Glow, Color.Lerp(c, Color.white, .45f + .4f * pulse));
            GUI.color = Color.white;
        }

        /// <summary>Medallón redondo con el símbolo de una clase.</summary>
        bool Medallion(Rect r, Element e, bool selected, string key)
        {
            Mark(key, r);
            Color c = ElementColor(e);
            bool hover = AcceptMouse && r.Contains(Event.current.mousePosition);
            if (selected) { GUI.color = A(c, .9f); GUI.DrawTexture(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), disc); }
            GUI.color = selected ? Color.Lerp(c, Night, .55f) : hover ? new Color(.2f, .18f, .32f) : new Color(.12f, .11f, .2f);
            GUI.DrawTexture(r, disc);
            float inset = r.width * .22f;
            ClassIcon(new Rect(r.x + inset, r.y + inset, r.width - inset * 2, r.height - inset * 2), e, selected ? Color.white : c);
            GUI.color = Color.white;
            return GUI.Button(r, GUIContent.none, GUIStyle.none) && AcceptMouse;
        }

        /// <summary>
        /// Botón grande (estilo 04): teja de esquinas recortadas. El principal es terracota con texto blanco roto; los demás, azul
        /// pizarra; el resaltado lleva el borde terracota.
        /// </summary>
        bool BigButton(Rect r, string text, bool primary, bool selected, int size, bool enabled = true)
        {
            bool hover = enabled && AcceptMouse && r.Contains(Event.current.mousePosition);
            bool on = enabled && (primary || selected || hover);
            Color fill = !enabled ? new Color(.1f, .12f, .17f, .9f) : primary && (selected || hover) ? Color.Lerp(Terracotta, Color.white, .12f) : primary ? Terracotta : on ? SlateHi : SlateTile;
            Tile04(r, fill);
            if (!primary && selected && enabled) Edge04(r, Rust);
            Text(r, text, size, !enabled ? new Color(.45f, .47f, .53f) : OffWhite, TextAnchor.MiddleCenter, true);
            return enabled && GUI.Button(r, GUIContent.none, GUIStyle.none) && AcceptMouse;
        }

        // ===================================================================== Menú

        void DrawPlayMenu()
        {
            Box(new Rect(0, 0, w, h), new Color(Night.r, Night.g, Night.b, .8f));
            bool small = w < 1000;
            float margin = small ? 28 : 70;
            int count = ArenaSession.MenuCount;
            if (session.MenuSelection != lastMenuSel) { lastMenuSel = session.MenuSelection; menuSelTime = Time.unscaledTime; }
            Text(new Rect(margin, small ? 26 : 50, w, 70), "MAGIC WARS", small ? 46 : 64, OffWhite, TextAnchor.UpperLeft, true);
            Text(new Rect(margin + 4, small ? 82 : 124, w, 30), "T O R N E O   D E   M A G O S", small ? 15 : 19, new Color(.66f, .62f, .8f), TextAnchor.UpperLeft, true);
            // El guardián: cambia de clase cada tres segundos; los símbolos de las ocho clases giran a su alrededor.
            var all = ArenaSession.Selectable;
            int idx = (int)(Time.unscaledTime / 3) % all.Length;
            float phase = (Time.unscaledTime / 3) % 1;
            float fade = phase < .08f ? phase / .08f : phase > .92f ? (1 - phase) / .08f : 1;
            float size = Mathf.Min(h * .56f, w * .4f);
            float cx = small ? w * .3f : w * .33f, cy = h * .57f;
            var mage = new Rect(cx - size / 2, cy - size / 2, size, size);
            Mark("menu.mago", mage);
            float ring = size * .62f;
            for (int i = 0; i < all.Length; i++)
            {
                float a = (i / (float)all.Length) * Mathf.PI * 2 + Time.unscaledTime * .25f;
                float px = cx + Mathf.Cos(a) * ring, py = mage.yMax - size * .1f + Mathf.Sin(a) * ring * .18f;
                float s = small ? 22 : 30;
                bool front = Mathf.Sin(a) > 0;
                ClassIcon(new Rect(px - s / 2, py - s / 2, s, s), all[i], A(ElementColor(all[i]), all[i] == all[idx] ? 1 : front ? .7f : .35f));
            }
            DrawMage(mage, all[idx], fade);
            Text(new Rect(cx - 150, mage.yMax - size * .02f, 300, 26), Guardians.Name(all[idx]) + "  ·  " + ElementSettings.Name(all[idx]).ToUpperInvariant(), small ? 15 : 18, A(OffWhite, fade), TextAnchor.UpperCenter, true);
            // Botones.
            var entries = new (string key, string title)[] { ("jugar", "JUGAR"), ("magos", "Guardianes y hechizos"), ("ajustes", "Ajustes"), ("salir", "Salir") };
            float bw = small ? 300 : 380, bx = w - margin - bw, by = h * (small ? .3f : .34f);
            for (int i = 0; i < count; i++)
            {
                bool primary = i == ArenaSession.PlayIndex;
                float bh = primary ? (small ? 78 : 92) : (small ? 54 : 62);
                var r = new Rect(bx, by, bw, bh);
                bool sel = i == session.MenuSelection;
                if (sel) { float grow = Mathf.SmoothStep(0, 1, Mathf.Clamp01((Time.unscaledTime - menuSelTime) / .18f)) * 6; r = new Rect(r.x - grow, r.y - grow / 2, r.width + grow * 2, r.height + grow); }
                Mark("menu." + entries[i].key, r);
                if (BigButton(r, entries[i].title, primary, sel, primary ? (small ? 30 : 36) : (small ? 20 : 23))) session.SelectMenu(i);
                if (sel) { var m = GUI.matrix; var pr = new Rect(r.x - 24, r.center.y - 8, 16, 16); GUIUtility.RotateAroundPivot(-90, pr.center); GUI.color = Rust; GUI.DrawTexture(pr, GameIcons.Pointer()); GUI.color = Color.white; GUI.matrix = m; }
                by += bh + (small ? 10 : 14);
            }
            Text(new Rect(0, h - 34, w - margin, 22), "↑ ↓ o cruceta: elegir  ·  Enter o A: entrar", 14, new Color(.76f, .73f, .9f), TextAnchor.UpperRight);
        }

        // ===================================================================== Sala de partida

        static string SlotTitle(int i)
        {
            var s = BattleRoster.Slots[i];
            return s.Kind == SlotKind.Keyboard ? "TÚ" : s.Kind == SlotKind.Pad ? BattleRoster.Label(i) + " · MANDO" : "BOT";
        }

        void DrawPlayLobby()
        {
            Box(new Rect(0, 0, w, h), new Color(Night.r, Night.g, Night.b, .93f));
            bool small = w < 1000;
            float margin = small ? 16 : 40;
            float top = small ? 14 : 30;
            Text(new Rect(margin, top, 300, 46), "PARTIDA", small ? 30 : 38, OffWhite, TextAnchor.UpperLeft, true);
            // Formato: Batalla o Copa (y la meta solo en la Copa); equipos.
            float tx = margin + (small ? 170 : 220), th = small ? 38 : 44, tw = small ? 120 : 150;
            if (Pill(new Rect(tx, top + 2, tw, th), "BATALLA", !BattleRoster.IsCup, "sala.formato.batalla")) BattleRoster.SetFormat(BattleFormat.Quick);
            if (Pill(new Rect(tx + tw + 8, top + 2, tw, th), "COPA", BattleRoster.IsCup, "sala.formato.copa")) BattleRoster.SetFormat(BattleFormat.Cup);
            float ox = tx + tw * 2 + 24;
            if (BattleRoster.IsCup)
                for (int g = 0; g < BattleRoster.Goals.Length; g++)
                {
                    int goal = BattleRoster.Goals[g];
                    if (Pill(new Rect(ox + g * (th + 6), top + 2, th, th), goal.ToString(), BattleRoster.CupGoal == goal, "sala.meta." + goal)) BattleRoster.SetFormat(BattleFormat.Cup, goal);
                }
            if (BattleRoster.IsCup) ox += BattleRoster.Goals.Length * (th + 6) + 10;
            if (Pill(new Rect(ox, top + 2, small ? 150 : 200, th), BattleRoster.TeamMode ? "EQUIPOS ▲ ■" : "TODOS CONTRA TODOS", BattleRoster.TeamMode, "sala.equipos", small ? 11 : 14)) BattleRoster.SetTeamMode(!BattleRoster.TeamMode);
            string rule = BattleRoster.IsCup ? "Gana la copa quien llegue antes a " + BattleRoster.CupGoal + " victorias" : BattleRoster.TeamMode ? "Gana el último equipo con magos en pie" : "Gana el último mago en pie";
            Text(new Rect(margin, top + th + 10, w - margin * 2, 22), rule, small ? 14 : 16, new Color(.7f, .66f, .86f));

            // Participantes.
            float panelW = small ? 230 : 300;
            float areaX = margin, areaY = top + th + 44, areaW = w - margin * 2 - panelW - 16, areaH = h - areaY - (small ? 54 : 70);
            var taken = new List<int>();
            for (int i = 0; i < BattleRoster.Slots.Length; i++) if (BattleRoster.Slots[i].Taken) taken.Add(i);
            int cards = taken.Count + (BattleRoster.Full ? 0 : 1);
            int cols = cards <= 3 ? Mathf.Max(cards, 3) : small ? 3 : 4;
            int rows = Mathf.CeilToInt(cards / (float)cols);
            float gap = small ? 8 : 12;
            float cw = (areaW - gap * (cols - 1)) / cols, ch = Mathf.Min((areaH - gap * (rows - 1)) / rows, cw * 1.35f);
            for (int k = 0; k < cards; k++)
            {
                var r = new Rect(areaX + (k % cols) * (cw + gap), areaY + (k / cols) * (ch + gap), cw, ch);
                if (k < taken.Count) LobbyCard(taken[k], r, small);
                else
                {
                    Mark("sala.anadir", r);
                    bool hover = AcceptMouse && r.Contains(Event.current.mousePosition);
                    Box(r, hover ? new Color(.12f, .11f, .2f, .9f) : new Color(.07f, .06f, .12f, .7f));
                    Box(new Rect(r.x, r.y, r.width, 2), new Color(.3f, .28f, .45f)); Box(new Rect(r.x, r.yMax - 2, r.width, 2), new Color(.3f, .28f, .45f));
                    Text(new Rect(r.x, r.y + r.height * .28f, r.width, 60), "+", small ? 40 : 54, new Color(.45f, .42f, .62f), TextAnchor.MiddleCenter, true);
                    Text(new Rect(r.x, r.y + r.height * .28f + 58, r.width, 24), "Añadir bot", small ? 15 : 18, Color.white, TextAnchor.MiddleCenter, true);
                    Text(new Rect(r.x + 8, r.y + r.height * .28f + 84, r.width - 16, 40), "B · X en el mando\nA en otro mando: unirse", small ? 11 : 13, Muted, TextAnchor.UpperCenter);
                    if (GUI.Button(r, GUIContent.none, GUIStyle.none) && AcceptMouse) BattleRoster.AddBot();
                }
            }

            // Arena y empezar.
            float px = w - margin - panelW;
            var map = ArenaMaps.Get(BattleRoster.Map);
            var arena = new Rect(px, areaY, panelW, small ? 210 : 270);
            Mark("sala.arena", arena);
            Box(arena, Panel);
            float pw = panelW - 20, ph = pw * (map.HalfZ + .83f) / (map.HalfX + .83f);
            DrawMapPreview(new Rect(px + 10, areaY + 10, pw, ph), map, BattleRoster.TeamMode);
            float ny = areaY + 16 + ph;
            if (map.Big) Text(new Rect(px + 14, areaY + 14, pw - 8, 18), "GRANDE · la cámara te sigue", small ? 10 : 12, OffWhite, TextAnchor.UpperLeft, true);
            if (SmallArrow(new Rect(px + 8, ny, 30, 30), "◄", "sala.arena.anterior")) BattleRoster.PreviousMap();
            if (SmallArrow(new Rect(px + panelW - 38, ny, 30, 30), "►", "sala.arena.siguiente")) BattleRoster.ToggleMap();
            Text(new Rect(px + 40, ny + 4, panelW - 80, 24), map.Name, small ? 14 : 16, Color.white, TextAnchor.UpperCenter, true);
            if (BattleRoster.IsCup && Pill(new Rect(px, arena.yMax + 8, panelW, 30), BattleRoster.RotateMaps ? "ALTERNAR ARENAS: SÍ" : "ALTERNAR ARENAS: NO", BattleRoster.RotateMaps, "sala.alternar", 13))
                BattleRoster.SetRotateMaps(!BattleRoster.RotateMaps);
            var start = new Rect(px, h - (small ? 54 : 70) - (small ? 68 : 84) + 10, panelW, small ? 68 : 84);
            Mark("sala.empezar", start);
            bool can = BattleRoster.CanStart;
            if (BigButton(start, "EMPEZAR  ↵", true, false, small ? 24 : 30, can)) session.OpenMagePick();
            string notice = Time.unscaledTime - BattleRoster.NoticeTime < 3 ? BattleRoster.Notice : can ? "" : BattleRoster.StartProblem;
            if (notice.Length > 0) Text(new Rect(px - 260, start.y - 26, panelW + 260, 22), notice, 13, can ? Gold : Foe, TextAnchor.UpperRight, true);
            string hint = small
                ? "Enter / Start: empezar · B: bot · ↑↓: elegir · Q/E: su clase · Supr: quitar · F: formato · T: equipos · M: arena · Esc: menú"
                : "Enter / Start: empezar · B / X: añadir bot · ↑ ↓: elegir participante · Q / E: clase del bot · Supr: quitarlo · F: formato · T: equipos · M: arena · Esc: menú";
            Text(new Rect(0, h - (small ? 26 : 32), w, 20), hint, small ? 11 : 13, new Color(.76f, .73f, .9f), TextAnchor.UpperCenter);
        }

        bool Pill(Rect r, string text, bool on, string key, int size = 16)
        {
            Mark(key, r);
            bool hover = AcceptMouse && r.Contains(Event.current.mousePosition);
            Tile04(r, on ? Terracotta : hover ? SlateHi : SlateTile);
            Text(r, text, size, OffWhite, TextAnchor.MiddleCenter, true);
            return GUI.Button(r, GUIContent.none, GUIStyle.none) && AcceptMouse;
        }

        bool SmallArrow(Rect r, string text, string key)
        {
            Mark(key, r);
            bool hover = AcceptMouse && r.Contains(Event.current.mousePosition);
            Tile04(r, hover ? SlateHi : SlateTile);
            Text(r, text, 14, OffWhite, TextAnchor.MiddleCenter, true);
            return GUI.Button(r, GUIContent.none, GUIStyle.none) && AcceptMouse;
        }

        void LobbyCard(int i, Rect r, bool small)
        {
            var slot = BattleRoster.Slots[i];
            Mark("sala.carta." + i, r);
            Color c = ElementColor(slot.Element);
            bool focused = BattleRoster.Cursor == i;
            bool human = slot.Human;
            Tile04(r, focused ? SlateHi : SlateTile);
            Box(new Rect(r.x + r.width * .08f, r.y, r.width * .84f, 4), human ? BattleRoster.ColorOf(i) : A(c, .6f));
            if (focused) Edge04(r, Rust);
            string team = BattleRoster.TeamMode ? BattleRoster.TeamEmblems[slot.Team] + " " : "";
            Text(new Rect(r.x + 10, r.y + 8, r.width - 20, 22), team + SlotTitle(i), small ? 14 : 17, human ? BattleRoster.ColorOf(i) : new Color(.75f, .72f, .9f), TextAnchor.UpperLeft, true);
            if (human && slot.Kind == SlotKind.Pad && !LocalPlayers.Connected(slot.Pad)) Text(new Rect(r.x, r.y + 8, r.width - 10, 22), "SIN MANDO", 12, Foe, TextAnchor.UpperRight, true);
            float mageSize = Mathf.Min(r.width * .78f, r.height * .56f);
            DrawMage(new Rect(r.center.x - mageSize / 2, r.y + 30, mageSize, mageSize), slot.Element, 1, focused || human);
            float ny = r.y + 30 + mageSize;
            Text(new Rect(r.x, ny, r.width, 24), Guardians.Has(slot.Element) ? Guardians.Name(slot.Element) : ElementSettings.Name(slot.Element), small ? 14 : 18, OffWhite, TextAnchor.UpperCenter, true);
            Text(new Rect(r.x, ny + (small ? 16 : 20), r.width, 18), ElementSettings.Name(slot.Element), small ? 11 : 13, A(c, .9f), TextAnchor.UpperCenter, true);
            float icon = Mathf.Min(small ? 24 : 30, (r.width - 40) / 3);
            float ix = r.center.x - (icon * 3 + 12) / 2, iy = ny + (small ? 36 : 44);
            for (int s = 0; s < SpellBook.Slots; s++)
                SpellIcon(new Rect(ix + s * (icon + 6), iy, icon, icon), SpellBook.Get(SpellBook.SlotSpell(slot.Element, slot.Trio, s)), c);
            if (!human)
            {
                // Bot: cambiar su clase o quitarlo, con el ratón (o Q / E y Supr con el teclado).
                if (SmallArrow(new Rect(r.x + 6, ny - 2, 26, 26), "◄", "sala.bot.anterior." + i)) { BattleRoster.Select(i); BattleRoster.CycleElement(i, -1); }
                if (SmallArrow(new Rect(r.xMax - 32, ny - 2, 26, 26), "►", "sala.bot.siguiente." + i)) { BattleRoster.Select(i); BattleRoster.CycleElement(i, 1); }
                if (SmallArrow(new Rect(r.xMax - 32, r.y + 6, 26, 24), "✕", "sala.bot.quitar." + i)) { BattleRoster.RemoveBot(i); return; }
            }
            if (BattleRoster.TeamMode && SmallArrow(new Rect(r.x + 6, r.yMax - 32, 40, 26), BattleRoster.TeamEmblems[slot.Team], "sala.equipo." + i)) BattleRoster.ToggleTeam(i);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none) && AcceptMouse) BattleRoster.Select(i);
        }

        // ===================================================================== Elige tu mago

        void DrawMagePick()
        {
            var humans = new List<int>();
            for (int i = 0; i < BattleRoster.Slots.Length; i++) if (BattleRoster.Slots[i].Human) humans.Add(i);
            if (humans.Count == 1) { DrawGuardianPick(humans[0]); return; }
            Box(new Rect(0, 0, w, h), new Color(Night.r, Night.g, Night.b, .95f));
            bool small = w < 1000;
            Text(new Rect(0, small ? 10 : 18, w, 40), "ELIGE TU GUARDIÁN", small ? 26 : 32, OffWhite, TextAnchor.UpperCenter, true);
            int n = humans.Count;
            float margin = small ? 10 : 24, gap = small ? 8 : 14, top = small ? 54 : 70;
            float cw = (w - margin * 2 - gap * (n - 1)) / n, ch = h - top - (small ? 40 : 50);
            for (int k = 0; k < n; k++) PickColumn(humans[k], new Rect(margin + k * (cw + gap), top, cw, ch), small, n);
            Text(new Rect(0, h - (small ? 30 : 38), w, 22), "Cada uno con su teclado o mando: ← → clase · ↑ ↓ botón · Z C / stick derecho: hechizo · Enter / A: listo · Esc / B: volver a la sala", small ? 11 : 13, new Color(.76f, .73f, .9f), TextAnchor.UpperCenter);
        }

        void DrawMagePickSolo(int i)
        {
            var slot = BattleRoster.Slots[i];
            var e = slot.Element;
            Color c = ElementColor(e);
            bool pad = slot.Kind == SlotKind.Pad;
            bool small = w < 1000;
            Box(new Rect(0, 0, w, h), new Color(Night.r, Night.g, Night.b, .96f));
            // Fondo con el color de la clase y su símbolo grande detrás del mago.
            float size = Mathf.Min(h * .74f, w * .48f);
            float cx = w * .29f, cy = h * .52f;
            GUI.color = A(c, .12f);
            GUI.DrawTexture(new Rect(cx - size * .55f, cy - size * .55f, size * 1.1f, size * 1.1f), disc);
            GUI.color = A(c, .1f);
            GUI.DrawTexture(new Rect(cx - size * .38f, cy - size * .42f, size * .76f, size * .76f), GameIcons.Class(e), ScaleMode.ScaleToFit);
            GUI.color = Color.white;
            var mage = new Rect(cx - size / 2, cy - size / 2 + 10, size, size);
            Mark("elegir.mago", mage);
            DrawMage(mage, e);
            float margin = small ? 20 : 48;
            Text(new Rect(margin, small ? 14 : 28, 500, 22), (pad ? BattleRoster.Label(i) + " · MANDO" : "TÚ · TECLADO Y RATÓN"), small ? 13 : 16, BattleRoster.ColorOf(i), TextAnchor.UpperLeft, true);
            Text(new Rect(margin, small ? 32 : 50, 600, 60), ElementSettings.Name(e).ToUpperInvariant(), small ? 40 : 54, Color.Lerp(c, Color.white, .25f), TextAnchor.UpperLeft, true);
            Text(new Rect(margin + 2, small ? 80 : 112, 600, 26), Tagline(e), small ? 16 : 20, new Color(.82f, .78f, .92f));
            // Tres hechizos equipados.
            float rx = w * (small ? .52f : .56f), rw = w - rx - margin, ry = small ? 70 : 110, rh = small ? 64 : 84;
            for (int s = 0; s < SpellBook.Slots; s++)
            {
                var info = SpellBook.Get(SpellBook.SlotSpell(e, slot.Trio, s));
                bool editing = slot.EditSlot == s;
                var r = new Rect(rx, ry + s * (rh + (small ? 8 : 12)), rw, rh);
                Mark("elegir.hueco." + s, r);
                Box(r, editing ? PanelHi : Panel);
                if (editing) { Box(new Rect(r.x, r.y, 5, r.height), c); }
                float icon = rh - 18;
                SpellIcon(new Rect(r.x + 14, r.y + 9, icon, icon), info, c);
                Text(new Rect(r.x + icon + 28, r.y + (small ? 8 : 12), rw - icon - 40, 18), KeyShort(s, pad), small ? 12 : 14, editing ? c : Muted, TextAnchor.UpperLeft, true);
                Text(new Rect(r.x + icon + 28, r.y + (small ? 26 : 34), rw - icon - 40, 30), info.Name, small ? 19 : 25, Color.white, TextAnchor.UpperLeft, true);
                if (editing) Text(new Rect(r.x, r.y, r.width - 12, r.height), "◄ Z  C ►", small ? 12 : 13, A(c, .9f), TextAnchor.MiddleRight, true);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none) && AcceptMouse) { BattleRoster.StepEditSlot(i, s - slot.EditSlot); }
            }
            // Los cinco hechizos de la clase para el botón que editas, y la frase del resaltado.
            float oy = ry + 3 * (rh + (small ? 8 : 12)) + 2;
            var options = SpellBook.ForElement(e);
            var loadout = slot.Loadout;
            float os = small ? 40 : 50, ogap = 8;
            for (int k = 0; k < options.Length; k++)
            {
                var r = new Rect(rx + k * (os + ogap), oy, os, os);
                Mark("elegir.opcion." + k, r);
                int used = System.Array.IndexOf(loadout, k);
                bool current = loadout[slot.EditSlot] == k;
                if (current) Box(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), c);
                SpellIcon(r, SpellBook.Get(options[k]), c, 0, used < 0);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none) && AcceptMouse) { BattleRoster.SetSpell(i, slot.EditSlot, k); session.PickReady[i] = false; }
            }
            var chosen = SpellBook.Get(SpellBook.SlotSpell(e, slot.Trio, slot.EditSlot));
            var desc = new Rect(rx, oy + os + 12, rw, small ? 64 : 76);
            Mark("elegir.descripcion", desc);
            Box(desc, new Color(.06f, .05f, .1f, .9f));
            Para(new Rect(desc.x + 12, desc.y + 8, desc.width - 24, desc.height - 12), chosen.Name + ": " + chosen.Info(), small ? 13 : 15, new Color(.88f, .85f, .95f));
            // Clases.
            var all = ArenaSession.Selectable;
            float ms = small ? 40 : 52, mg = small ? 8 : 12, my = h - ms - (small ? 46 : 58);
            float mx = margin;
            for (int k = 0; k < all.Length; k++)
            {
                if (Medallion(new Rect(mx + k * (ms + mg), my, ms, ms), all[k], all[k] == e, "elegir.clase." + all[k])) { BattleRoster.SetElement(i, all[k]); session.PickReady[i] = false; }
            }
            var ready = new Rect(w - margin - (small ? 210 : 280), h - (small ? 104 : 128), small ? 210 : 280, small ? 60 : 74);
            Mark("elegir.listo", ready);
            if (BigButton(ready, session.PickReady[i] ? "✓  LISTO" : "✓  LUCHAR", true, session.PickReady[i], small ? 22 : 28)) session.TogglePickReady(i);
            string hint = pad ? "Cruceta ◄ ►: clase · ▲ ▼: botón · stick derecho / LB RB: hechizo · Y: recomendado · A: luchar · B: sala"
                : "← →: clase · ↑ ↓ / Tab: botón · Z C: hechizo · H: recomendado · Enter: luchar · Esc: sala";
            Text(new Rect(0, h - (small ? 30 : 36), w, 20), hint, small ? 11 : 13, new Color(.76f, .73f, .9f), TextAnchor.UpperCenter);
        }

        void PickColumn(int i, Rect r, bool small, int n)
        {
            var slot = BattleRoster.Slots[i];
            var e = slot.Element;
            Color c = ElementColor(e);
            bool pad = slot.Kind == SlotKind.Pad;
            bool ready = session.PickReady[i];
            Mark("elegir.columna." + i, r);
            Tile04(r, SlateTile);
            Box(new Rect(r.x + r.width * .06f, r.y, r.width * .88f, 4), BattleRoster.ColorOf(i));
            if (ready) Edge04(r, Rust);
            Text(new Rect(r.x + 10, r.y + 8, r.width - 20, 22), (BattleRoster.TeamMode ? BattleRoster.TeamEmblems[slot.Team] + " " : "") + (slot.Kind == SlotKind.Keyboard ? "J" + (i + 1) + " · TECLADO" : BattleRoster.Label(i) + " · MANDO"), small ? 12 : 15, BattleRoster.ColorOf(i), TextAnchor.UpperLeft, true);
            float ms = Mathf.Min(r.width * .8f, r.height * .42f);
            DrawMage(new Rect(r.center.x - ms / 2, r.y + 28, ms, ms), e, 1, !ready);
            float y = r.y + 30 + ms;
            Text(new Rect(r.x, y, r.width, 28), "◄  " + (Guardians.Has(e) ? Guardians.Name(e) : ElementSettings.Name(e)) + "  ►", small ? 14 : (n > 3 ? 15 : 19), OffWhite, TextAnchor.UpperCenter, true);
            y += small ? 26 : 32;
            float rowH = small ? 34 : 42;
            for (int s = 0; s < SpellBook.Slots; s++)
            {
                var info = SpellBook.Get(SpellBook.SlotSpell(e, slot.Trio, s));
                var row = new Rect(r.x + 8, y + s * (rowH + 4), r.width - 16, rowH);
                bool editing = slot.EditSlot == s;
                Box(row, editing ? PanelHi : new Color(.06f, .05f, .11f, .9f));
                if (editing) Box(new Rect(row.x, row.y, 3, row.height), c);
                SpellIcon(new Rect(row.x + 6, row.y + 4, rowH - 8, rowH - 8), info, c);
                Text(new Rect(row.x + rowH + 2, row.y + 2, row.width - rowH - 4, 14), KeyShort(s, pad), 10, editing ? c : Muted, TextAnchor.UpperLeft, true);
                Text(new Rect(row.x + rowH + 2, row.y + (small ? 14 : 17), row.width - rowH - 4, 20), info.Name, small ? 11 : (n > 3 ? 12 : 14), Color.white, TextAnchor.UpperLeft, true);
            }
            var state = new Rect(r.x + 8, r.yMax - (small ? 40 : 50), r.width - 16, small ? 32 : 40);
            Mark("elegir.listo." + i, state);
            Tile04(state, ready ? Terracotta : new Color(.08f, .1f, .17f, .95f));
            Text(state, ready ? "✓ LISTO" : pad ? "A: listo" : "Enter: listo", small ? 13 : 16, OffWhite, TextAnchor.MiddleCenter, true);
        }

        // ===================================================================== Combate

        /// <summary>Objetivo arriba en el centro: magos en pie, equipos o el marcador de la copa.</summary>
        void ObjectivePill(DuelMatch duel)
        {
            if (!duel) return;
            string text;
            if (duel.Cup)
                text = duel.TeamMode ? $"COPA · ▲ {duel.TeamWins[0]} – {duel.TeamWins[1]} ■ · a {duel.Goal}" : "COPA · a " + duel.Goal + " · " + CupLeaders(duel);
            else if (duel.TeamMode)
            {
                int a = 0, b = 0;
                foreach (var f in duel.Fighters) if (f && !f.IsDead) { if (f.Look.TeamIndex == 0) a++; else b++; }
                text = $"▲ {a}  contra  {b} ■";
            }
            else text = "BATALLA · quedan " + duel.AliveCount;
            label.fontSize = 18; label.fontStyle = FontStyle.Bold;
            float tw = label.CalcSize(new GUIContent(text)).x + 40;
            var r = new Rect((w - tw) / 2, 10, tw, 38);
            Mark("combate.objetivo", r);
            GUI.color = new Color(0, 0, 0, .55f);
            GUI.DrawTexture(new Rect(r.x - 4, r.y, 38, 38), disc); GUI.DrawTexture(new Rect(r.xMax - 34, r.y, 38, 38), disc);
            GUI.color = Color.white;
            Box(new Rect(r.x + 15, r.y, r.width - 30, r.height), new Color(0, 0, 0, .55f));
            Text(r, text, 18, Gold, TextAnchor.MiddleCenter, true);
        }

        static string CupLeaders(DuelMatch duel)
        {
            var parts = new List<string>();
            foreach (var f in duel.Fighters) if (f) parts.Add((f.IsLocalPlayer && BattleRoster.Humans == 1 ? "tú" : BattleRoster.Label(f.Slot)) + " " + duel.SlotWins[f.Slot]);
            return string.Join("  ", parts);
        }

        /// <summary>
        /// Mapas grandes: un triángulo del color de cada guardián que queda fuera de la vista, en el borde de la pantalla y apuntando
        /// hacia él, con su etiqueta (J1…J6).
        /// </summary>
        void OffscreenMarkers()
        {
            var cam = Camera.main;
            if (!cam || !ArenaMaps.Def.Big) return;
            float top = h * .1f + 14, bottom = h * .87f - 14, left = 16, right = w - 16;
            var middle = new Vector2(w * .5f, (top + bottom) * .5f);
            foreach (var wz in ArenaWorld.Wizards)
            {
                if (!wz || wz.IsDead || wz.Slot < 0) continue;
                var vp = cam.WorldToViewportPoint(wz.transform.position + Vector3.up * .9f);
                var p = new Vector2(vp.x * w, (1 - vp.y) * h);
                if (vp.z > 0 && p.x >= left && p.x <= right && p.y >= top && p.y <= bottom) continue;
                var d = p - middle;
                if (d.sqrMagnitude < 1) continue;
                float tx = Mathf.Abs(d.x) > .01f ? ((d.x > 0 ? right : left) - middle.x) / d.x : float.MaxValue;
                float ty = Mathf.Abs(d.y) > .01f ? ((d.y > 0 ? bottom : top) - middle.y) / d.y : float.MaxValue;
                var q = middle + d * Mathf.Min(tx, ty);
                var mark = new Rect(q.x - 12, q.y - 12, 24, 24);
                Mark("combate.fuera." + wz.Slot, mark);
                var m = GUI.matrix;
                GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90, mark.center);
                GUI.color = wz.Look.Marker;
                GUI.DrawTexture(mark, GameIcons.Pointer());
                GUI.matrix = m;
                GUI.color = Color.white;
                var n = d.normalized;
                string label = wz.IsLocalPlayer && BattleRoster.Humans == 1 ? "TÚ" : BattleRoster.Label(wz.Slot);
                Text(new Rect(q.x - 30 - n.x * 24, q.y - 9 - n.y * 22, 60, 18), label, 12, wz.Look.Marker, TextAnchor.MiddleCenter, true);
            }
        }

        void DrawPlayCombat(Wizard player)
        {
            var duel = session.Duel;
            ObjectivePill(duel);
            OffscreenMarkers();
            var humans = new List<Wizard>();
            foreach (var wz in ArenaWorld.Wizards) if (wz && wz.Slot >= 0 && BattleRoster.Slots[wz.Slot].Human) humans.Add(wz);
            humans.Sort((a, b) => a.Slot.CompareTo(b.Slot));
            bool small = w < 1000;
            if (humans.Count == 1)
            {
                var me = humans[0];
                bool pad = UsesPad(me);
                HealthBlock(new Rect(16, h - (small ? 78 : 92), small ? 260 : 330, small ? 64 : 76), me, true);
                float orb = small ? 54 : 66, gap = small ? 12 : 16;
                float x = w - 16 - (orb * 3 + gap * 2) - orb * .8f - gap * 2;
                for (int s = 0; s < 4; s++)
                {
                    float sz = s == 3 ? orb * .8f : orb;
                    var r = new Rect(x, h - 16 - orb + (orb - sz) / 2 - (small ? 4 : 8), sz, sz);
                    SpellOrb(r, me, s, KeyShort(s, pad));
                    x += sz + gap + (s == 2 ? gap : 0);
                }
                return;
            }
            // Varias personas: un panel por persona en la franja de abajo (vida, tres hechizos y esquiva).
            int n = humans.Count;
            float pw = Mathf.Min(n == 2 ? 360 : 300, (w - 24 - (n - 1) * 10) / n), ph = small ? 74 : 86;
            float x0 = n == 2 ? 0 : (w - (n * pw + (n - 1) * 10)) / 2;
            for (int k = 0; k < n; k++)
            {
                var r = n == 2 ? new Rect(k == 0 ? 12 : w - 12 - pw, h - ph - 10, pw, ph) : new Rect(x0 + k * (pw + 10), h - ph - 10, pw, ph);
                CompactPlayer(r, humans[k]);
            }
        }

        void HealthBlock(Rect r, Wizard wz, bool big)
        {
            Mark("combate.vida." + wz.Slot, r);
            Color c = ElementColor(wz.Element);
            float m = r.height;
            GUI.color = new Color(0, 0, 0, .55f);
            GUI.DrawTexture(new Rect(r.x - 2, r.y - 2, m + 4, m + 4), disc);
            GUI.color = Color.Lerp(c, Night, .5f);
            GUI.DrawTexture(new Rect(r.x, r.y, m, m), disc);
            ClassIcon(new Rect(r.x + m * .22f, r.y + m * .22f, m * .56f, m * .56f), wz.Element, Color.white);
            GUI.color = Color.white;
            float bx = r.x + m + 10, bw = r.width - m - 10;
            var bar = new Rect(bx, r.y + r.height * .3f, bw, big ? 18 : 12);
            Box(new Rect(bar.x - 2, bar.y - 2, bar.width + 4, bar.height + 4), new Color(0, 0, 0, .6f));
            Box(bar, new Color(.18f, .16f, .26f));
            float hp = Mathf.Clamp01(wz.Health / (float)Wizard.MaxHealth);
            if (wz == session.Player) Box(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(shownHealth / Wizard.MaxHealth), bar.height), new Color(1, 1, 1, .35f));
            Color fill = hp <= .3f ? Color.Lerp(Foe, Color.white, Mathf.PingPong(Time.unscaledTime * 3, 1) * .4f) : wz.Look.Marker;
            Box(new Rect(bar.x, bar.y, bar.width * hp, bar.height), fill);
            Text(new Rect(bx, bar.yMax + 2, 80, 24), Mathf.Max(0, wz.Health).ToString(), big ? 20 : 15, Color.white, TextAnchor.UpperLeft, true);
            string state = wz.IsDead ? "ELIMINADO" : (wz.IsSlowed ? "LENTO" : "") + (wz.OnIce ? (wz.IsSlowed ? " · " : "") + "RESBALA" : "");
            if (state.Length > 0)
            {
                label.fontSize = 13; label.fontStyle = FontStyle.Bold;
                float sw = label.CalcSize(new GUIContent(state)).x + 18;
                var chip = new Rect(bx + (big ? 56 : 44), bar.yMax + 4, sw, 20);
                Box(chip, wz.IsDead ? Foe : new Color(.4f, .82f, 1));
                Text(chip, state, 13, new Color(.05f, .06f, .1f), TextAnchor.MiddleCenter, true);
            }
            Text(new Rect(bx, r.y - 2, bw, 20), (BattleRoster.TeamMode ? BattleRoster.TeamEmblems[BattleRoster.Slots[wz.Slot].Team] + " " : "") + (BattleRoster.Slots[wz.Slot].Kind == SlotKind.Keyboard && BattleRoster.Humans == 1 ? "TÚ" : BattleRoster.Label(wz.Slot)) + " · " + ElementSettings.Name(wz.Element), big ? 14 : 12, wz.Look.Marker, TextAnchor.UpperLeft, true);
        }

        /// <summary>Hechizo en un círculo: icono, tecla y recarga (el círculo se oscurece y muestra los segundos que faltan).</summary>
        void SpellOrb(Rect r, Wizard wz, int s, string key)
        {
            Mark("combate.hechizo." + wz.Slot + "." + s, r);
            bool dodge = s == 3;
            float wait = dodge ? wz.DashWait : wz.SlotWait(s);
            float dur = dodge ? Wizard.DashCooldown : Mathf.Max(.01f, wz.Kit.SlotCooldown(s));
            bool ready = wait <= 0;
            Color c = dodge ? new Color(.85f, .85f, .95f) : wz.Kit.Accent;
            int flash = wz == session.Player ? s : -1;
            float glow = flash >= 0 ? readyFlash[flash] : 0;
            GUI.color = new Color(0, 0, 0, .6f);
            GUI.DrawTexture(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), disc);
            GUI.color = ready ? Color.Lerp(c, Color.white, glow * .7f) : new Color(.3f, .3f, .38f);
            GUI.DrawTexture(r, disc);
            float inset = r.width * .1f;
            var inner = new Rect(r.x + inset, r.y + inset, r.width - inset * 2, r.height - inset * 2);
            GUI.color = ready ? Color.Lerp(c, Night, .35f) : new Color(.1f, .09f, .15f);
            GUI.DrawTexture(inner, disc);
            if (!ready)
            {
                // Lo que falta de recarga: un relleno del color de la clase que sube.
                float f = Mathf.Clamp01(1 - wait / dur);
                GUI.BeginGroup(new Rect(inner.x, inner.y + inner.height * (1 - f), inner.width, inner.height * f));
                GUI.color = A(c, .45f);
                GUI.DrawTexture(new Rect(0, -inner.height * (1 - f), inner.width, inner.height), disc);
                GUI.EndGroup();
            }
            float ic = inner.width * .64f;
            GUI.color = ready ? Color.white : new Color(1, 1, 1, .45f);
            var iconRect = new Rect(inner.center.x - ic / 2, inner.center.y - ic / 2, ic, ic);
            if (dodge) Text(inner, "»", Mathf.RoundToInt(r.width * .5f), ready ? Color.white : new Color(1, 1, 1, .5f), TextAnchor.MiddleCenter, true);
            else if (!SpellArt(iconRect, wz.Kit.SlotSpell(s), ready ? 1 : .45f)) GUI.DrawTexture(iconRect, GameIcons.Spell(wz.Kit.SlotSpell(s)), ScaleMode.ScaleToFit);
            GUI.color = Color.white;
            if (!ready) Text(inner, wait < 1 ? wait.ToString("0.0") : Mathf.CeilToInt(wait).ToString(), Mathf.RoundToInt(r.width * .32f), Color.white, TextAnchor.MiddleCenter, true);
            Text(new Rect(r.x - 20, r.y - 20, r.width + 40, 18), key, 12, ready ? Color.white : Muted, TextAnchor.UpperCenter, true);
        }

        void CompactPlayer(Rect r, Wizard wz)
        {
            Box(r, new Color(0, 0, 0, .5f));
            Box(new Rect(r.x, r.y, r.width, 3), wz.Look.Marker);
            HealthBlock(new Rect(r.x + 8, r.y + 10, r.width * .52f, r.height - 20), wz, false);
            bool pad = UsesPad(wz);
            float orb = Mathf.Min(r.height - 30, (r.width * .46f - 20) / 3.8f), x = r.x + r.width * .54f + 6;
            for (int s = 0; s < 4; s++)
            {
                float sz = s == 3 ? orb * .8f : orb;
                SpellOrb(new Rect(x, r.y + 22 + (orb - sz) / 2, sz, sz), wz, s, KeyShort(s, pad));
                x += sz + 6;
            }
        }

        /// <summary>Ronda del rediseño: cuenta atrás, aviso de eliminado y el resultado.</summary>
        void DrawPlayRound(DuelMatch duel)
        {
            var player = session.Player;
            if (duel.State == RoundState.Fight && player && player.IsDead && BattleRoster.Humans == 1 && !session.Paused)
            {
                var banner = new Rect((w - 420) / 2, 58, 420, 40);
                Mark("batalla.eliminado", banner);
                Box(banner, new Color(0, 0, 0, .6f));
                Text(banner, "ELIMINADO · la pelea sigue sin ti", 17, Foe, TextAnchor.MiddleCenter, true);
            }
            if (duel.State != RoundState.Over) { DrawRound(duel); return; }
            DrawPlayResult(duel);
        }

        // ===================================================================== Resultado

        void DrawPlayResult(DuelMatch duel)
        {
            float fade = Mathf.Clamp01(duel.Timer / .45f);
            Box(new Rect(0, 0, w, h), new Color(Night.r, Night.g, Night.b, .78f * fade));
            bool small = w < 1000;
            bool teams = duel.TeamMode;
            var winner = duel.Winner;
            int wt = duel.WinnerTeam;
            var me = session.Player;
            bool solo = BattleRoster.Humans == 1;
            bool iWon = !duel.Draw && me && (teams ? wt >= 0 && me.Look.TeamIndex == wt : winner == me);
            string title = duel.Draw ? "¡EMPATE!"
                : duel.CupOver ? "¡CAMPEÓN: " + (teams && wt >= 0 ? "EQUIPO " + BattleRoster.TeamTag(wt) : winner.IsLocalPlayer && solo ? "TÚ" : BattleRoster.Label(winner.Slot)) + "!"
                : solo ? (iWon ? "¡VICTORIA!" : "DERROTA")
                : teams && wt >= 0 ? "¡GANA " + BattleRoster.TeamTag(wt) + "!" : "¡GANA " + BattleRoster.Label(winner.Slot) + "!";
            Color color = duel.Draw ? new Color(.9f, .9f, 1) : solo ? (iWon ? Gold : Foe) : teams && wt >= 0 ? BattleRoster.TeamColors[wt] : winner.Look.Marker;
            if (session.ResultDetails) { DrawResultDetails(duel, fade, title, color); return; }
            float y = small ? 40 : 60;
            // El mago ganador (o el emblema del equipo) en el centro.
            float ms = small ? 190 : 250;
            if (!duel.Draw && !(teams && wt >= 0) && winner)
            {
                GUI.color = A(color, .16f * fade);
                GUI.DrawTexture(new Rect(w / 2 - ms * .6f, y - ms * .05f, ms * 1.2f, ms * 1.2f), disc);
                GUI.color = Color.white;
                DrawMage(new Rect(w / 2 - ms / 2, y, ms, ms), winner.Element, fade);
            }
            else if (teams && wt >= 0) Text(new Rect(0, y, w, ms), BattleRoster.TeamEmblems[wt], Mathf.RoundToInt(ms * .6f), A(color, fade), TextAnchor.MiddleCenter, true);
            else Text(new Rect(0, y, w, ms), "=", Mathf.RoundToInt(ms * .5f), A(color, fade), TextAnchor.MiddleCenter, true);
            y += ms;
            var titleRect = new Rect(0, y, w, small ? 56 : 72);
            Mark("resultado.titulo", titleRect);
            Text(titleRect, title, small ? 44 : 60, A(color, fade), TextAnchor.MiddleCenter, true);
            y += small ? 56 : 72;
            Text(new Rect(0, y, w, 28), ScoreLine(duel), small ? 17 : 21, A(Color.white, fade), TextAnchor.MiddleCenter, true);
            y += small ? 40 : 50;
            float bw = small ? 230 : 280, bh = small ? 60 : 72, gap = 14;
            var next = new Rect(w / 2 - bw - gap / 2, y, bw, bh);
            var lobby = new Rect(w / 2 + gap / 2, y, small ? 160 : 200, bh);
            Mark("batalla.revancha", next);
            Mark("batalla.sala", lobby);
            string nextTitle = duel.CupOver ? "OTRA COPA" : duel.Cup ? (duel.Draw ? "REPETIR" : "▶  SIGUIENTE") : "REVANCHA";
            if (BigButton(next, nextTitle, true, false, small ? 22 : 26, duel.CanRematch || duel.CanStartNewCup)) session.RequestRematch();
            if (BigButton(lobby, "Sala", false, false, small ? 20 : 22, duel.Timer >= DuelMatch.RematchDelay)) session.ReturnToBattleLobby();
            y += bh + 14;
            var details = new Rect(w / 2 - 120, y, 240, 30);
            Mark("resultado.detalles", details);
            if (BigButton(details, "Ver detalles  (D · Y)", false, false, 14)) session.ToggleResultDetails();
            Text(new Rect(0, h - 30, w, 20), "Enter / A: " + (duel.CupOver ? "otra copa" : duel.Cup ? "siguiente ronda" : "revancha") + " · Retroceso / B: sala · M en pausa: menú", 12, new Color(.76f, .73f, .9f, fade), TextAnchor.UpperCenter);
        }

        static string ScoreLine(DuelMatch duel)
        {
            if (duel.TeamMode) return $"▲ {duel.TeamWins[0]}  –  {duel.TeamWins[1]} ■" + (duel.Cup ? "  ·  a " + duel.Goal : "");
            var order = new List<Wizard>(duel.Fighters);
            order.RemoveAll(f => !f);
            order.Sort((a, b) => duel.SlotWins[b.Slot] != duel.SlotWins[a.Slot] ? duel.SlotWins[b.Slot].CompareTo(duel.SlotWins[a.Slot]) : a.Slot.CompareTo(b.Slot));
            var parts = new List<string>();
            foreach (var f in order) parts.Add((f.IsLocalPlayer && BattleRoster.Humans == 1 ? "Tú" : BattleRoster.Label(f.Slot)) + " " + duel.SlotWins[f.Slot]);
            if (parts.Count > 4) parts.RemoveRange(4, parts.Count - 4);
            return string.Join("   ·   ", parts) + (duel.Cup ? "   ·   a " + duel.Goal : "");
        }

        /// <summary>Vista secundaria del resultado: puesto, clase, victorias y la vida que quitó cada mago (con sus aciertos).</summary>
        void DrawResultDetails(DuelMatch duel, float fade, string title, Color color)
        {
            bool small = w < 1000;
            Text(new Rect(0, small ? 16 : 30, w, 50), title, small ? 30 : 40, A(color, fade), TextAnchor.UpperCenter, true);
            float tw = Mathf.Min(760, w - 30), tx = (w - tw) / 2, y = small ? 76 : 100, rowH = small ? 40 : 48;
            var head = new Rect(tx, y, tw, 22);
            Text(new Rect(tx + 12, y, 200, 20), "MAGO", 12, Muted, TextAnchor.UpperLeft, true);
            Text(new Rect(tx, y, tw * .58f, 20), "VICTORIAS", 12, Muted, TextAnchor.UpperRight, true);
            Text(new Rect(tx, y, tw * .78f, 20), "ACIERTOS", 12, Muted, TextAnchor.UpperRight, true);
            Text(new Rect(tx, y, tw - 12, 20), "VIDA QUITADA", 12, Muted, TextAnchor.UpperRight, true);
            y += 24;
            var order = new List<Wizard>(duel.Fighters);
            order.RemoveAll(f => !f);
            order.Sort((a, b) => duel.Place(a) != duel.Place(b) ? duel.Place(a).CompareTo(duel.Place(b)) : a.Slot.CompareTo(b.Slot));
            foreach (var f in order)
            {
                int casts = 0, hits = 0, damage = 0;
                foreach (var rec in CastLedger.Records) if (rec.Caster == f) { casts++; if (rec.Hit) hits++; damage += rec.Damage; }
                var row = new Rect(tx, y, tw, rowH);
                Mark("resultado.fila." + f.Slot, row);
                Box(row, Panel);
                Box(new Rect(row.x, row.y, 4, row.height), f.Look.Marker);
                ClassIcon(new Rect(row.x + 14, row.y + rowH * .2f, rowH * .6f, rowH * .6f), f.Element, ElementColor(f.Element));
                Text(new Rect(row.x + 14 + rowH * .7f, row.y, 360, rowH), duel.Place(f) + "º  " + (BattleRoster.TeamMode ? BattleRoster.TeamEmblems[f.Look.TeamIndex] + " " : "") + BattleRoster.Label(f.Slot) + " · " + BattleRoster.KindTag(f.Slot) + " · " + ElementSettings.Name(f.Element), small ? 13 : 16, A(Color.white, fade), TextAnchor.MiddleLeft, true);
                Text(new Rect(row.x, row.y, tw * .58f, rowH), duel.SlotWins[f.Slot].ToString(), small ? 14 : 17, Gold, TextAnchor.MiddleRight, true);
                Text(new Rect(row.x, row.y, tw * .78f, rowH), hits + " de " + casts, small ? 14 : 16, Color.white, TextAnchor.MiddleRight);
                Text(new Rect(row.x, row.y, tw - 12, rowH), damage.ToString(), small ? 15 : 18, Color.white, TextAnchor.MiddleRight, true);
                y += rowH + 4;
            }
            Text(new Rect(tx, y + 6, tw, 20), "Aciertos: lanzamientos que quitaron vida a un rival en esta ronda", 12, Muted, TextAnchor.UpperCenter);
            var back = new Rect(w / 2 - 130, Mathf.Min(h - 80, y + 36), 260, 48);
            Mark("resultado.volver", back);
            if (BigButton(back, "Volver al resultado  (D · Y)", false, true, 15)) session.ToggleResultDetails();
        }

        // ===================================================================== Magos y hechizos

        void DrawCodex()
        {
            Box(new Rect(0, 0, w, h), new Color(Night.r, Night.g, Night.b, .95f));
            bool small = w < 1000;
            float margin = small ? 14 : 34;
            var e = Drill.GrimoireClass;
            Color c = ElementColor(e);
            Text(new Rect(margin, small ? 10 : 22, 600, 40), "GUARDIANES Y HECHIZOS", small ? 24 : 32, OffWhite, TextAnchor.UpperLeft, true);
            // Las ocho clases como medallones.
            var all = ArenaSession.Selectable;
            float ms = small ? 34 : 44, mg = small ? 8 : 12, mx = w - margin - all.Length * (ms + mg) + mg, my = small ? 10 : 20;
            for (int k = 0; k < all.Length; k++)
                if (Medallion(new Rect(mx + k * (ms + mg), my, ms, ms), all[k], all[k] == e, "magos.clase." + all[k])) session.SelectGrimoireClass(all[k]);
            float top = my + ms + (small ? 14 : 22);
            // El mago de la clase.
            float pw = small ? 200 : 300;
            var mage = new Rect(margin, top, pw, pw);
            DrawMage(mage, e);
            Text(new Rect(margin, mage.yMax - 6, pw, 34), Guardians.Has(e) ? Guardians.Name(e) : ElementSettings.Name(e).ToUpperInvariant(), small ? 22 : 30, OffWhite, TextAnchor.UpperCenter, true);
            Text(new Rect(margin, mage.yMax + (small ? 22 : 28), pw, 24), ElementSettings.Name(e) + " · " + Tagline(e), small ? 13 : 16, Color.Lerp(c, Color.white, .3f), TextAnchor.UpperCenter);
            // Sus cinco hechizos.
            var spells = SpellBook.ForElement(e);
            float lx = margin + pw + (small ? 10 : 24), lw = small ? 200 : 270, rowH = small ? 46 : 58;
            for (int i = 0; i < spells.Length; i++)
            {
                var info = SpellBook.Get(spells[i]);
                var r = new Rect(lx, top + i * (rowH + 6), lw, rowH);
                Mark("magos.hechizo." + i, r);
                bool sel = i == Drill.GrimoireIndex;
                bool hover = AcceptMouse && r.Contains(Event.current.mousePosition);
                Box(r, sel ? PanelHi : hover ? new Color(.12f, .11f, .2f) : Panel);
                if (sel) Box(new Rect(r.x, r.y, 4, r.height), c);
                SpellIcon(new Rect(r.x + 10, r.y + 7, rowH - 14, rowH - 14), info, c, 0, !sel);
                Text(new Rect(r.x + rowH + 4, r.y, lw - rowH - 8, rowH), info.Name, small ? 13 : 16, Color.white, TextAnchor.MiddleLeft, true);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none) && AcceptMouse) session.SelectGrimoireSpell(i);
            }
            // Ficha del hechizo elegido (solo la de ese).
            var spell = SpellBook.Get(Drill.GrimoireSpell);
            float fx = lx + lw + (small ? 10 : 20), fw = w - fx - margin, fy = top, fh = h - fy - (small ? 76 : 92);
            var panel = new Rect(fx, fy, fw, fh);
            Mark("magos.ficha", panel);
            Box(panel, Panel);
            Box(new Rect(fx, fy, fw, 4), c);
            float big = small ? 44 : 56;
            SpellIcon(new Rect(fx + 14, fy + 16, big, big), spell, c);
            Text(new Rect(fx + big + 28, fy + 14, fw - big - 40, 30), spell.Name, small ? 19 : 25, Color.white, TextAnchor.UpperLeft, true);
            Text(new Rect(fx + big + 28, fy + (small ? 40 : 46), fw - big - 40, 20), "Recarga " + spell.Cooldown().ToString("0.0#") + " s · " + spell.AimLabel, small ? 12 : 14, c, TextAnchor.UpperLeft, true);
            float cy = fy + big + 30, cw = fw - 28, cx = fx + 14;
            int body = small ? 13 : 15;
            void Section(string head, string text)
            {
                if (cy > panel.yMax - 30) return;
                Text(new Rect(cx, cy, cw, 16), head, 12, c, TextAnchor.UpperLeft, true);
                cy += 18;
                cy += Para(new Rect(cx, cy, cw, 200), text, body, new Color(.9f, .88f, .96f)) + (small ? 8 : 12);
            }
            Section("QUÉ HACE", spell.Info());
            Section("DATOS", SpellGuide.Numbers(spell));
            Section("CÓMO RESPONDER", SpellGuide.Counter(spell.Id));
            var back = new Rect(margin, h - (small ? 64 : 78), small ? 160 : 200, small ? 44 : 52);
            Mark("magos.volver", back);
            if (BigButton(back, "◄  Menú", false, false, small ? 16 : 19)) session.OpenMenu();
            Text(new Rect(back.xMax + 20, h - (small ? 52 : 62), w - back.xMax - 20 - margin, 20), "← → o LB RB: clase · ↑ ↓: hechizo · Esc / B: menú · también con el ratón", small ? 11 : 13, new Color(.76f, .73f, .9f), TextAnchor.UpperLeft);
        }
    }
}
