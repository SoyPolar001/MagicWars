using UnityEngine;

namespace MagicWars
{
    /// <summary>Interfaz del Grimorio y de las Pruebas de la Academia (fichas, lista, panel en la arena y resultado).</summary>
    public sealed partial class ArenaHud
    {
        static readonly Color Win = new Color(.55f, 1, .6f), Lose = new Color(1, .55f, .45f);

        void ClassIcon(Rect r, Element element, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(r, GameIcons.Class(element), ScaleMode.ScaleToFit);
            GUI.color = Color.white;
        }

        void MarkIcon(Rect r, GameIcons.Mark mark, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(r, GameIcons.Result(mark), ScaleMode.ScaleToFit);
            GUI.color = Color.white;
        }

        /// <summary>Texto con salto de línea. Devuelve el alto que ocupa.</summary>
        float Para(Rect r, string text, int size, Color color, bool bold = false)
        {
            var style = new GUIStyle(label) { wordWrap = true, fontSize = size, alignment = TextAnchor.UpperLeft, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal, clipping = TextClipping.Clip };
            style.normal.textColor = color;
            float height = style.CalcHeight(new GUIContent(text), r.width);
            GUI.Label(new Rect(r.x, r.y, r.width, height), text, style);
            return height;
        }

        /// <summary>Tecla corta para teclado y mando a la vez (por ejemplo «Q / LT»).</summary>
        static string BothKeys(int slot) => KeyShort(slot, false) + " / " + KeyShort(slot, true);

        static string WithBothKeys(string text)
        {
            for (int s = 0; s < SpellBook.Slots; s++) text = text.Replace("{" + s + "}", BothKeys(s));
            return text;
        }

        /// <summary>Tarjeta con título y detalle que se pulsa con el ratón.</summary>
        bool Card(Rect rect, string title, string detail, Color accent, bool selected, int titleSize = 18)
        {
            bool hover = AcceptMouse && rect.Contains(Event.current.mousePosition);
            Box(rect, selected ? new Color(.11f, .15f, .22f, .98f) : hover ? new Color(.09f, .12f, .17f, .97f) : new Color(.05f, .07f, .1f, .95f));
            Box(new Rect(rect.x, rect.y, selected ? 6 : 4, rect.height), accent);
            if (selected) { Box(new Rect(rect.x, rect.y, rect.width, 2), accent); Box(new Rect(rect.x, rect.yMax - 2, rect.width, 2), accent); }
            Text(new Rect(rect.x + 16, rect.y + 5, rect.width - 22, 26), title, titleSize, Color.white, TextAnchor.UpperLeft, true);
            if (!string.IsNullOrEmpty(detail)) Text(new Rect(rect.x + 16, rect.y + 6 + titleSize + 4, rect.width - 22, 20), detail, 13, Muted);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none) && AcceptMouse;
        }

        // ---------- Grimorio ----------

        void DrawGrimoire()
        {
            Box(new Rect(0, 0, w, h), new Color(.02f, .03f, .055f, .94f));
            bool small = w < 1000;
            float margin = small ? 12 : 24, y = small ? 4 : 10;
            Text(new Rect(0, y, w, 36), "GRIMORIO", small ? 26 : 30, Gold, TextAnchor.MiddleCenter, true);
            Text(new Rect(0, y + (small ? 30 : 36), w, 20), "Elige una clase y uno de sus cinco hechizos · «Probar» te lleva a la arena con él en el botón 1", 14, Muted, TextAnchor.MiddleCenter);
            var element = Drill.GrimoireClass;
            Color accent = ElementColor(element);
            // Pestañas de las ocho clases: icono propio y nombre (se distinguen por la forma y el texto, no solo por el color).
            int n = ArenaSession.Selectable.Length;
            float gap = 6, ty = y + (small ? 54 : 64), tabW = (w - margin * 2 - gap * (n - 1)) / n, tabH = small ? 50 : 58;
            for (int i = 0; i < n; i++)
            {
                var e = ArenaSession.Selectable[i];
                var r = new Rect(margin + i * (tabW + gap), ty, tabW, tabH);
                Mark("grimorio.clase." + e, r);
                bool sel = e == element;
                Color c = ElementColor(e);
                bool hover = AcceptMouse && r.Contains(Event.current.mousePosition);
                Box(r, sel ? new Color(.12f, .16f, .23f, .98f) : hover ? new Color(.08f, .1f, .15f, .97f) : new Color(.05f, .07f, .1f, .95f));
                Box(new Rect(r.x, r.yMax - (sel ? 4 : 2), r.width, sel ? 4 : 2), sel ? c : A(c, .35f));
                ClassIcon(new Rect(r.center.x - 12, r.y + 5, 24, 24), e, sel ? c : A(c, .75f));
                Text(new Rect(r.x + 4, r.y + 3, 20, 16), (i + 1).ToString(), 11, Muted, TextAnchor.UpperLeft, true);
                Text(new Rect(r.x, r.y + 30, r.width, 18), ElementTitle(e), small || ElementTitle(e).Length > 8 ? 12 : 14, sel ? c : Color.Lerp(c, Color.white, .35f), TextAnchor.UpperCenter, true);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none) && AcceptMouse) session.SelectGrimoireClass(e);
            }
            // Los cinco hechizos de la clase.
            var spells = SpellBook.ForElement(element);
            float ly = ty + tabH + 10, listW = small ? 252 : 330, rowH = small ? 52 : 62;
            for (int i = 0; i < spells.Length; i++)
            {
                var info = SpellBook.Get(spells[i]);
                var r = new Rect(margin, ly + i * (rowH + 6), listW, rowH);
                Mark("grimorio.hechizo." + i, r);
                bool sel = i == Drill.GrimoireIndex;
                bool hover = AcceptMouse && r.Contains(Event.current.mousePosition);
                Box(r, sel ? new Color(.12f, .16f, .23f, .98f) : hover ? new Color(.08f, .1f, .15f, .97f) : new Color(.05f, .07f, .1f, .95f));
                Box(new Rect(r.x, r.y, sel ? 6 : 3, r.height), sel ? accent : A(accent, .3f));
                if (sel) Text(new Rect(r.xMax - 26, r.y, 22, r.height), "◄", 16, accent, TextAnchor.MiddleCenter, true);
                float icon = rowH - 16;
                SpellIcon(new Rect(r.x + 12, r.y + 8, icon, icon), info, accent, 0, !sel);
                float tx = r.x + icon + 22;
                Text(new Rect(tx, r.y + (small ? 6 : 9), r.xMax - tx - 26, 22), info.Name, small ? 15 : 17, Color.white, TextAnchor.UpperLeft, true);
                Text(new Rect(tx, r.y + (small ? 27 : 33), r.xMax - tx - 26, 18), info.Cooldown().ToString("0.0#") + " s · " + SpellGuide.SituationName(SpellGuide.Situation(info.Id)).ToLowerInvariant(), 12, sel ? accent : Muted, TextAnchor.UpperLeft, sel);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none) && AcceptMouse) session.SelectGrimoireSpell(i);
            }
            float by = ly + spells.Length * (rowH + 6) + 4;
            var probar = new Rect(margin, by, listW, small ? 50 : 58);
            var volver = new Rect(margin, probar.yMax + 6, listW, small ? 40 : 46);
            Mark("grimorio.probar", probar);
            Mark("grimorio.volver", volver);
            if (Card(probar, "► Probar", "Enter · A / Cruz", accent, true, small ? 17 : 19)) session.TryGrimoireSpell();
            if (Card(volver, "Volver al menú", null, new Color(.6f, .65f, .72f), false, 15)) session.OpenMenu();

            // Ficha del hechizo resaltado.
            var spell = SpellBook.Get(Drill.GrimoireSpell);
            float fx = margin + listW + 12, fw = w - fx - margin, fy = ly, fh = h - fy - (small ? 30 : 34);
            var panel = new Rect(fx, fy, fw, fh);
            Mark("grimorio.ficha", panel);
            Box(panel, new Color(.05f, .07f, .1f, .95f));
            Box(new Rect(fx, fy, fw, 4), accent);
            float big = small ? 46 : 58;
            SpellIcon(new Rect(fx + 14, fy + 14, big, big), spell, accent);
            float hx = fx + big + 28;
            Text(new Rect(hx, fy + 12, fw - big - 40, 30), spell.Name, small ? 22 : 26, Color.white, TextAnchor.UpperLeft, true);
            ClassIcon(new Rect(hx, fy + (small ? 42 : 48), 16, 16), element, accent);
            Text(new Rect(hx + 20, fy + (small ? 41 : 47), fw - big - 60, 20), ElementTitle(element) + " · hechizo " + (Drill.GrimoireIndex + 1) + " de 5 · " + spell.AimLabel, 13, accent, TextAnchor.UpperLeft, true);
            float cy = fy + big + 24, cw = fw - 28, cx = fx + 14;
            int body = small ? 14 : 15;
            void Section(string head, string text)
            {
                Text(new Rect(cx, cy, cw, 16), head, 12, accent, TextAnchor.UpperLeft, true);
                cy += 17;
                cy += Para(new Rect(cx, cy, cw, 200), text, body, Color.white) + (small ? 6 : 9);
            }
            Section("QUÉ HACE", spell.Info());
            Section("DATOS (DE LOS AJUSTES DEL JUEGO)", SpellGuide.Numbers(spell));
            var trio = Drill.TrioFor(element, spell.Id);
            string others = SpellBook.Get(SpellBook.SlotSpell(element, trio, 1)).Name + " (" + BothKeys(1) + ") y " + SpellBook.Get(SpellBook.SlotSpell(element, trio, 2)).Name + " (" + BothKeys(2) + ")";
            Section("EN LA PRUEBA", "Lo lanzas con el botón 1: " + KeyLabel(0, false) + " o " + KeyLabel(0, true) + ". También llevas " + others + "; la esquiva sigue en " + KeyLabel(3, false) + " / " + KeyLabel(3, true) + ".");
            Section("CÓMO PUEDE RESPONDER UN RIVAL", SpellGuide.Counter(spell.Id));
            var situation = SpellGuide.Situation(spell.Id);
            Section("SITUACIÓN: " + SpellGuide.SituationName(situation).ToUpperInvariant(), SpellGuide.SituationText(situation) + ".");
            string hint = small ? "← → / LB RB: clase · ↑ ↓: hechizo · Enter / A: probar · Esc / B: volver"
                : "← / → o 1 a 8 (cruceta, LB / RB): clase · ↑ / ↓ (cruceta): hechizo · Enter o A: probar · Esc o B: volver · también con el ratón";
            Text(new Rect(0, h - (small ? 24 : 28), w, 20), hint, 13, Color.white, TextAnchor.MiddleCenter, true);
        }

        // ---------- Pruebas de la Academia ----------

        void DrawAcademy()
        {
            Box(new Rect(0, 0, w, h), new Color(.02f, .03f, .055f, .94f));
            bool small = w < 1000;
            float margin = small ? 12 : 24, y = small ? 4 : 10;
            Text(new Rect(0, y, w, 36), "PRUEBAS DE LA ACADEMIA", small ? 26 : 30, Gold, TextAnchor.MiddleCenter, true);
            Text(new Rect(0, y + (small ? 30 : 36), w, 20), "Ocho desafíos, uno por clase · " + Academy.DoneCount + " de " + Academy.Count + " superados · puedes empezar por cualquiera", 14, Muted, TextAnchor.MiddleCenter);
            float ly = y + (small ? 56 : 66), listW = small ? 372 : 520, rowH = small ? 52 : 60;
            for (int i = 0; i < Academy.Count; i++)
            {
                var c = Academy.All[i];
                Color col = ElementColor(c.Element);
                var r = new Rect(margin, ly + i * (rowH + 5), listW, rowH);
                Mark("academia.prueba." + i, r);
                bool sel = i == Drill.AcademyIndex, done = Academy.Done(i);
                bool hover = AcceptMouse && r.Contains(Event.current.mousePosition);
                Box(r, sel ? new Color(.12f, .16f, .23f, .98f) : hover ? new Color(.08f, .1f, .15f, .97f) : new Color(.05f, .07f, .1f, .95f));
                Box(new Rect(r.x, r.y, sel ? 6 : 3, r.height), sel ? col : A(col, .35f));
                Text(new Rect(r.x + 10, r.y, 20, r.height), (i + 1).ToString(), 15, Muted, TextAnchor.MiddleCenter, true);
                ClassIcon(new Rect(r.x + 34, r.center.y - 14, 28, 28), c.Element, col);
                Text(new Rect(r.x + 70, r.y + (small ? 6 : 8), r.width - 190, 18), ElementTitle(c.Element), 12, col, TextAnchor.UpperLeft, true);
                Text(new Rect(r.x + 70, r.y + (small ? 23 : 27), r.width - 196, 24), c.Title, small ? (c.Title.Length > 20 ? 13 : 15) : 17, Color.white, TextAnchor.UpperLeft, true);
                // Estado: forma (marca o anillo vacío) y texto, no solo color.
                var state = new Rect(r.xMax - 112, r.center.y - 11, 22, 22);
                MarkIcon(state, done ? GameIcons.Mark.Check : GameIcons.Mark.Pending, done ? Win : new Color(.55f, .6f, .66f));
                Text(new Rect(state.xMax + 5, r.y, 92, r.height), done ? "SUPERADA" : "PENDIENTE", 12, done ? Win : Muted, TextAnchor.MiddleLeft, true);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none) && AcceptMouse)
                {
                    if (sel) session.StartChallenge(i); else session.SelectChallenge(i);
                }
            }
            // Detalle del desafío elegido.
            var ch = Academy.All[Drill.AcademyIndex];
            Color accent = ElementColor(ch.Element);
            float fx = margin + listW + 12, fw = w - fx - margin, fy = ly, fh = Academy.Count * (rowH + 5) - 5;
            var panel = new Rect(fx, fy, fw, fh);
            Mark("academia.detalle", panel);
            Box(panel, new Color(.05f, .07f, .1f, .95f));
            Box(new Rect(fx, fy, fw, 4), accent);
            ClassIcon(new Rect(fx + 14, fy + 14, 44, 44), ch.Element, accent);
            Text(new Rect(fx + 68, fy + 12, fw - 80, 18), "PRUEBA DE " + ElementTitle(ch.Element), 13, accent, TextAnchor.UpperLeft, true);
            Text(new Rect(fx + 68, fy + 30, fw - 80, 28), ch.Title, small ? 20 : 24, Color.white, TextAnchor.UpperLeft, true);
            float cy = fy + 70, cx = fx + 14, cw = fw - 28;
            MarkIcon(new Rect(cx, cy, 18, 18), GameIcons.Mark.Target, Gold);
            Text(new Rect(cx + 24, cy, cw - 24, 18), "OBJETIVO", 12, Gold, TextAnchor.UpperLeft, true);
            cy += 21;
            cy += Para(new Rect(cx, cy, cw, 200), WithBothKeys(ch.Goal), small ? 15 : 16, Color.white) + 10;
            Text(new Rect(cx, cy, cw, 16), "TU TRÍO EN ESTA PRUEBA", 12, accent, TextAnchor.UpperLeft, true);
            cy += 20;
            for (int s = 0; s < SpellBook.Slots; s++)
            {
                var info = SpellBook.Get(SpellBook.SlotSpell(ch.Element, ch.Trio, s));
                bool key = info.Id == ch.Key;
                SpellIcon(new Rect(cx, cy, 28, 28), info, accent, 0, false);
                Text(new Rect(cx + 36, cy + 5, cw - 36, 20), BothKeys(s) + " · " + info.Name + (key ? "   ◄ la clave" : ""), 14, key ? accent : Color.white, TextAnchor.UpperLeft, key);
                cy += 33;
            }
            cy += 4;
            cy += Para(new Rect(cx, cy, cw, 200), "Si fallas verás una pista concreta. R o Y: reintento inmediato · Retroceso o B: volver a esta lista. Tu progreso se guarda al superarla.", 13, Muted) + 8;
            float bh = small ? 46 : 52, bw = (cw - 10) / 2;
            float bty = Mathf.Max(cy, fy + fh - bh - 14);
            var start = new Rect(cx, bty, bw, bh);
            var back = new Rect(cx + bw + 10, bty, bw, bh);
            Mark("academia.empezar", start);
            if (Card(start, "► Empezar", "Enter · A / Cruz", accent, true, 18)) session.StartChallenge(Drill.AcademyIndex);
            if (Card(back, "Volver", "Esc · B / Círculo", new Color(.6f, .65f, .72f), false, 18)) session.OpenMenu();
            string hint = small ? "↑ ↓ / cruceta: elegir · 1 a 8: empezar esa · Enter / A: empezar · Esc / B: volver"
                : "↑ / ↓ (cruceta o stick): elegir · 1 a 8: empezar esa prueba · Enter o A: empezar · Esc o B: volver · clic: elegir, otro clic: empezar";
            Text(new Rect(0, h - (small ? 24 : 28), w, 20), hint, 13, Color.white, TextAnchor.MiddleCenter, true);
        }

        // ---------- En la arena ----------

        static bool UsesPad(Wizard player) => player && player.Brain is PlayerWizardInput input && input.UsesGamepad;

        string DrillHint(bool pad)
        {
            bool academy = Drill.Mode == DrillMode.Academy;
            return pad ? (academy ? "Y: reintentar · B: lista de pruebas · Start: pausa" : "Y: repetir la situación · B: volver a la ficha · Start: pausa")
                : (academy ? "R: reintentar · Retroceso: lista de pruebas · Esc: pausa" : "R: repetir la situación · Retroceso: volver a la ficha · Esc: pausa");
        }

        /// <summary>Panel del ejercicio (arriba a la derecha): qué se prueba o qué hay que conseguir.</summary>
        void DrawDrillPanel(Wizard player)
        {
            var d = Drill.Director;
            if (!d) return;
            bool pad = UsesPad(player);
            float keep = scale;
            if (scale < .8f) Rescale(Mathf.Min(Screen.width / 1000f, Screen.height / 750f));
            Color accent = ElementColor(Drill.Element);
            float left = Mathf.Min(360, w * .4f) + 28;
            if (d.Mode == DrillMode.Grimoire)
            {
                var spell = SpellBook.Get(Drill.Spell);
                float bw = Mathf.Min(440, w - left - 14);
                string where = SpellGuide.SituationName(d.Situation) + ": " + SpellGuide.SituationText(d.Situation);
                var small = new GUIStyle(label) { wordWrap = true, fontSize = 12 };
                float whereH = small.CalcHeight(new GUIContent(where), bw - 20);
                var r = new Rect(w - bw - 14, 10, bw, 76 + whereH);
                Mark("arena.grimorio", r);
                Box(r, new Color(.035f, .055f, .08f, .92f));
                Box(new Rect(r.x, r.y, 4, r.height), accent);
                ClassIcon(new Rect(r.x + 12, r.y + 6, 16, 16), Drill.Element, accent);
                Text(new Rect(r.x + 32, r.y + 5, bw - 40, 18), "GRIMORIO · " + ElementTitle(Drill.Element), 12, accent, TextAnchor.UpperLeft, true);
                SpellIcon(new Rect(r.x + 12, r.y + 28, 38, 38), spell, accent);
                Text(new Rect(r.x + 58, r.y + 26, bw - 66, 24), spell.Name, 18, Color.white, TextAnchor.UpperLeft, true);
                Text(new Rect(r.x + 58, r.y + 49, bw - 66, 18), "Botón 1 · " + KeyLabel(0, pad), 13, accent, TextAnchor.UpperLeft, true);
                Para(new Rect(r.x + 12, r.y + 71, bw - 20, whereH + 2), where, 12, Muted);
            }
            else
            {
                var c = d.Current;
                float bw = Mathf.Min(560, w - left - 14);
                float x = w - bw - 14, cy = 10;
                var style = new GUIStyle(label) { wordWrap = true, fontSize = 15, fontStyle = FontStyle.Normal };
                string goal = Academy.WithKeys(c.Goal, pad);
                float goalH = style.CalcHeight(new GUIContent(goal), bw - 46);
                bool notice = Time.unscaledTime - d.NoticeTime < 3.2f && d.Notice.Length > 0;
                float bh = 30 + goalH + 8 + (d.Progress.Length > 0 ? 22 : 0) + (notice ? 22 : 0) + 6;
                var r = new Rect(x, cy, bw, bh);
                Mark("arena.prueba", r);
                Box(r, new Color(.035f, .055f, .08f, .93f));
                Box(new Rect(r.x, r.y, 4, r.height), accent);
                ClassIcon(new Rect(x + 12, cy + 6, 18, 18), c.Element, accent);
                Text(new Rect(x + 36, cy + 6, bw - 150, 18), "PRUEBA DE " + ElementTitle(c.Element) + " · " + c.Title, 13, accent, TextAnchor.UpperLeft, true);
                Text(new Rect(x + bw - 110, cy + 6, 100, 18), "Intento " + Drill.Attempt, 12, Muted, TextAnchor.UpperRight, true);
                MarkIcon(new Rect(x + 12, cy + 31, 20, 20), GameIcons.Mark.Target, Gold);
                Para(new Rect(x + 40, cy + 30, bw - 46, goalH + 4), goal, 15, Color.white);
                float py = cy + 30 + goalH + 6;
                if (d.Progress.Length > 0) { Text(new Rect(x + 40, py, bw - 46, 20), d.Progress, 13, accent, TextAnchor.UpperLeft, true); py += 22; }
                if (notice)
                {
                    float blink = Mathf.Sin(Time.unscaledTime * 10) > 0 ? 1 : .7f;
                    Text(new Rect(x + 40, py, bw - 46, 20), "! " + d.Notice, 13, new Color(1, .85f, .45f, blink), TextAnchor.UpperLeft, true);
                }
            }
            if (scale != keep) Rescale(keep);
        }

        /// <summary>Resultado de un desafío: forma (marca o aspa) + texto + qué hacer ahora.</summary>
        void DrawDrillResult(Wizard player)
        {
            var d = Drill.Director;
            if (!d || !d.Finished || d.Mode != DrillMode.Academy) return;
            bool pad = UsesPad(player);
            float keep = scale;
            if (scale < .8f) Rescale(Mathf.Min(Screen.width / 1000f, Screen.height / 750f));
            bool won = d.State == DrillDirector.Outcome.Won;
            float fade = Mathf.Clamp01((Time.unscaledTime - d.ResultTime) / .25f);
            Box(new Rect(0, 0, w, h), new Color(.02f, .03f, .055f, .55f * fade));
            float pw = Mathf.Min(600, w - 40);
            var style = new GUIStyle(label) { wordWrap = true, fontSize = 17 };
            float msgH = style.CalcHeight(new GUIContent(d.Message), pw - 40);
            float ph = 96 + msgH + 92;
            var panel = new Rect((w - pw) / 2, h / 2 - ph / 2 - 30, pw, ph);
            Mark("arena.resultado", panel);
            Color col = won ? Win : Lose;
            Box(panel, new Color(.04f, .06f, .09f, .97f));
            Box(new Rect(panel.x, panel.y, pw, 5), col);
            MarkIcon(new Rect(panel.x + 20, panel.y + 20, 56, 56), won ? GameIcons.Mark.Check : GameIcons.Mark.Cross, col);
            Text(new Rect(panel.x + 90, panel.y + 18, pw - 110, 34), won ? "¡PRUEBA SUPERADA!" : "NO ESTA VEZ", 28, col, TextAnchor.UpperLeft, true);
            Text(new Rect(panel.x + 90, panel.y + 54, pw - 110, 20), won ? Academy.DoneCount + " de " + Academy.Count + " pruebas superadas · guardado" : "PISTA PARA EL SIGUIENTE INTENTO", 13, won ? Muted : Gold, TextAnchor.UpperLeft, true);
            Para(new Rect(panel.x + 20, panel.y + 92, pw - 40, msgH + 4), d.Message, 17, Color.white);
            float by = panel.y + 92 + msgH + 16, bh = 56;
            if (won)
            {
                float bw = (pw - 40 - 20) / 3;
                var next = new Rect(panel.x + 20, by, bw, bh);
                var again = new Rect(next.xMax + 10, by, bw, bh);
                var list = new Rect(again.xMax + 10, by, bw, bh);
                Mark("resultado.siguiente", next);
                if (Card(next, "Siguiente ►", pad ? "A / Cruz" : "Enter", col, true, 16)) session.NextChallenge();
                if (Card(again, "Repetir", pad ? "Y / Triángulo" : "R", new Color(.75f, .8f, .9f), false, 16)) session.RetryDrill();
                if (Card(list, "Lista", pad ? "B / Círculo" : "Retroceso", new Color(.6f, .65f, .72f), false, 16)) session.BackFromDrill();
            }
            else
            {
                float bw = (pw - 40 - 10) / 2;
                var again = new Rect(panel.x + 20, by, bw, bh);
                var list = new Rect(again.xMax + 10, by, bw, bh);
                Mark("resultado.reintentar", again);
                if (Card(again, "Reintentar ►", pad ? "A o Y" : "R o Enter", col, true, 16)) session.RetryDrill();
                if (Card(list, "Lista de pruebas", pad ? "B / Círculo" : "Retroceso", new Color(.6f, .65f, .72f), false, 16)) session.BackFromDrill();
            }
            if (scale != keep) Rescale(keep);
        }
    }
}
