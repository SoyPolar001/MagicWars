using UnityEngine;

namespace MagicWars
{
    /// <summary>Duelo de práctica personalizado: pantalla del rival y resultado con revancha, cambio de lado, edición y datos por ataque.</summary>
    public sealed partial class ArenaHud
    {
        void FocusFrame(Rect r, bool on, Color color)
        {
            if (!on) return;
            Box(new Rect(r.x - 4, r.y - 4, r.width + 8, 2), color);
            Box(new Rect(r.x - 4, r.yMax + 2, r.width + 8, 2), color);
            Box(new Rect(r.x - 4, r.y - 4, 2, r.height + 8), color);
            Box(new Rect(r.xMax + 2, r.y - 4, 2, r.height + 8), color);
            Text(new Rect(r.x - 24, r.y, 18, Mathf.Min(r.height, 40)), "›", 22, color, TextAnchor.MiddleCenter, true);
        }

        void DrawRivalSelect()
        {
            Box(new Rect(0, 0, w, h), new Color(.02f, .03f, .055f, .94f));
            bool small = w < 1000;
            bool pad = LocalPlayers.SoloUsesPad;
            float margin = small ? 26 : 40, y = small ? 4 : 8, cw = w - margin * 2;
            int focus = DuelSetup.Focus;
            var rival = DuelSetup.RivalElement;
            Color rc = ElementColor(rival), mine = ElementColor(ArenaWorld.ChosenElements[0]);
            Text(new Rect(0, y, w, 32), "DUELO DE PRÁCTICA · TU RIVAL", small ? 24 : 28, Gold, TextAnchor.MiddleCenter, true);
            y += small ? 32 : 38;

            // 0. Jugar ya: el duelo clásico en un paso.
            var play = new Rect(margin, y, cw, small ? 46 : 56);
            Mark("duelo.jugarya", play);
            FocusFrame(play, focus == (int)DuelSetup.Row.PlayNow, Gold);
            if (Card(play, "► Jugar ya · contra el mago de Fuego de siempre", (pad ? "A / Cruz" : "Enter") + " · su trío recomendado en el Patio de las Brasas", new Color(.98f, .55f, .16f), focus == 0, small ? 17 : 20))
                session.PlayNow();
            y = play.yMax + 8;

            // Resumen de lo elegido (se ve antes de confirmar).
            var summary = new Rect(margin, y, cw, small ? 38 : 44);
            Mark("duelo.resumen", summary);
            Box(summary, new Color(.05f, .07f, .1f, .95f));
            ClassIcon(new Rect(summary.x + 8, summary.y + 4, 16, 16), ArenaWorld.ChosenElements[0], mine);
            Text(new Rect(summary.x + 28, summary.y + 2, cw - 36, 18), "TÚ: " + DuelSetup.Describe(ArenaWorld.ChosenElements[0], ArenaWorld.ChosenTrios[0]), small ? 13 : 14, mine, TextAnchor.UpperLeft, true);
            ClassIcon(new Rect(summary.x + 8, summary.y + (small ? 20 : 23), 16, 16), rival, rc);
            Text(new Rect(summary.x + 28, summary.y + (small ? 18 : 21), cw - 36, 18), "RIVAL: " + DuelSetup.Describe(rival, DuelSetup.RivalTrio) + " · " + ArenaMaps.Name(DuelSetup.Map), small ? 13 : 14, rc, TextAnchor.UpperLeft, true);
            y = summary.yMax + 8;

            // 1. Clase del rival.
            int count = ArenaSession.Selectable.Length, cols = small ? 4 : count;
            float gap = small ? 6 : 8, cardW = (cw - gap * (cols - 1)) / cols, cardH = small ? 44 : 64;
            var classArea = new Rect(margin, y, cw, Mathf.CeilToInt(count / (float)cols) * (cardH + 4) - 4);
            FocusFrame(classArea, focus == (int)DuelSetup.Row.RivalClass, rc);
            for (int i = 0; i < count; i++)
            {
                var element = ArenaSession.Selectable[i];
                var rect = new Rect(margin + (i % cols) * (cardW + gap), y + (i / cols) * (cardH + 4), cardW, cardH);
                Mark("duelo.clase." + element, rect);
                if (ClassCard(rect, element, rival == element, (i + 1).ToString())) { DuelSetup.SetRivalElement(element); session.FocusRivalRow((int)DuelSetup.Row.RivalClass); }
            }
            y = classArea.yMax + 10;

            // 2. Ataques del rival (mismo editor que el tuyo).
            var trioArea = new Rect(margin, y, cw, 300);
            float used = TrioEditor(trioArea, rival, DuelSetup.RivalTrio, DuelSetup.EditSlot, pad, "duelo.rival",
                s => { DuelSetup.EditSlot = Mathf.Clamp(s, 0, 2); session.FocusRivalRow((int)DuelSetup.Row.RivalTrio); },
                (s, i) => { DuelSetup.SetRivalSpell(s, i); session.FocusRivalRow((int)DuelSetup.Row.RivalTrio); }, true);
            FocusFrame(new Rect(trioArea.x, trioArea.y, trioArea.width, used), focus == (int)DuelSetup.Row.RivalTrio, rc);
            y += used + 10;

            // 3. Arena, rival al azar y rival clásico.
            float rowH = small ? 30 : 34, chipW = Mathf.Min(170, (cw - 24) / 4);
            var arenaRow = new Rect(margin, y, cw, rowH);
            FocusFrame(arenaRow, focus == (int)DuelSetup.Row.Arena, new Color(.55f, .75f, 1));
            for (int i = 0; i < ArenaMaps.All.Length; i++)
            {
                var id = ArenaMaps.All[i];
                if (Chip(new Rect(margin + i * (chipW + 8), y, chipW, rowH), ArenaMaps.Get(id).Short, DuelSetup.Map == id, new Color(.55f, .75f, 1), "duelo.arena." + id))
                { DuelSetup.Map = id; session.FocusRivalRow((int)DuelSetup.Row.Arena); }
            }
            if (Chip(new Rect(margin + 2 * (chipW + 8), y, chipW, rowH), pad ? "AL AZAR (X)" : "AL AZAR (R)", false, Gold, "duelo.azar")) session.RandomRival();
            if (Chip(new Rect(margin + 3 * (chipW + 8), y, chipW, rowH), pad ? "CLÁSICO (Y)" : "CLÁSICO (H)", DuelSetup.Classic, new Color(.98f, .55f, .16f), "duelo.clasico")) session.ClassicRival();
            y += rowH + 10;

            // 4. Empezar con este rival.
            var start = new Rect(margin, y, cw, small ? 42 : 50);
            Mark("duelo.empezar", start);
            FocusFrame(start, focus == (int)DuelSetup.Row.Start, rc);
            if (Card(start, "► Empezar contra " + ElementTitle(rival).ToLowerInvariant() + " (" + ArenaMaps.Get(DuelSetup.Map).Short.ToLowerInvariant() + ")", null, rc, focus == (int)DuelSetup.Row.Start, small ? 16 : 18))
                session.StartDuel();
            y = start.yMax + 6;
            string hint = pad ? "Cruceta ▲ ▼: fila · ◄ ►: cambiar · LB / RB: botón · stick der.: hechizo · X: al azar · Y: clásico · A: jugar · B: volver"
                : "↑ ↓: fila · ← →: cambiar · 1 a 8: clase · Tab / Z / C: ataques · M: arena · R: al azar · H: clásico · Enter: jugar · Esc: volver";
            Text(new Rect(0, Mathf.Min(y, h - 22), w, 18), hint, small ? 12 : 13, Color.white, TextAnchor.MiddleCenter, true);
        }

        /// <summary>Resultado del duelo de práctica: quién ganó, Revancha, Cambiar de lado, Editar duelo y los tres ataques de cada mago.</summary>
        void DrawDuelResult(DuelMatch duel)
        {
            float keep = scale;
            if (scale < .8f) Rescale(Mathf.Min(Screen.width / 800f, Screen.height / 600f));
            float fade = Mathf.Clamp01(duel.Timer / .5f);
            Box(new Rect(0, 0, w, h), new Color(.02f, .03f, .055f, .72f * fade));
            bool won = duel.PlayerWon, small = w < 1000;
            var me = session.Player;
            var rival = ArenaWorld.Rival;
            bool pad = UsesPad(me);
            Color color = won ? new Color(1, .8f, .35f) : new Color(1, .38f, .38f);
            float pw = Mathf.Min(780, w - 30), x = (w - pw) / 2;
            float y = Mathf.Max(8, h / 2 - (small ? 270 : 290));
            // El icono va a la izquierda del título, midiendo su ancho real (con 50 puntos «¡VICTORIA!» mide más de 300 px).
            string title = won ? "¡VICTORIA!" : "DERROTA";
            int titleSize = small ? 44 : 50;
            label.fontSize = titleSize;
            label.fontStyle = FontStyle.Bold;
            float titleWidth = label.CalcSize(new GUIContent(title)).x;
            MarkIcon(new Rect(w / 2 - titleWidth / 2 - 50, y + 8, 40, 40), won ? GameIcons.Mark.Check : GameIcons.Mark.Cross, A(color, fade));
            Text(new Rect(0, y, w, 56), title, titleSize, A(color, fade), TextAnchor.MiddleCenter, true);
            y += 56;
            string versus = (me ? ElementTitle(me.Element) : "") + " contra " + (rival ? ElementTitle(rival.Element) : "") + " · " + ArenaMaps.Name(ArenaMaps.Current);
            Text(new Rect(0, y, w, 22), versus + " · Tú " + duel.PlayerWins + " – " + duel.RivalWins + " Rival", 16, A(Color.white, fade), TextAnchor.MiddleCenter, true);
            y += 30;
            // Botones.
            float gap = 10, bw = (pw - gap * 2) / 3, bh = small ? 54 : 60;
            var again = new Rect(x, y, bw, bh);
            var swap = new Rect(x + bw + gap, y, bw, bh);
            var edit = new Rect(x + (bw + gap) * 2, y, bw, bh);
            Mark("duelo.revancha", again);
            Mark("duelo.cambiar", swap);
            Mark("duelo.editar", edit);
            bool ready = duel.CanRematch;
            if (Card(again, "Revancha", pad ? "A / Cruz" : "Enter o R", color, true, 18) && ready) session.RequestRematch();
            if (Card(swap, "Cambiar de lado", pad ? "X / Cuadrado" : "C", rival ? ElementColor(rival.Element) : Muted, false, 18) && ready) session.SwapSides();
            if (Card(edit, "Editar duelo", pad ? "Y / Triángulo" : "E", Muted, false, 18) && ready) session.EditDuel();
            y += bh + 12;
            // Datos por ataque: lanzamientos que acertaron y vida que quitaron (en esta ronda).
            float colW = (pw - gap) / 2, rowH = small ? 38 : 42, ph = 26 + rowH * 3 + 8;
            var left = new Rect(x, y, colW, ph);
            var right = new Rect(x + colW + gap, y, colW, ph);
            Mark("duelo.datos", new Rect(x, y, pw, ph));
            AttackColumn(left, me, "TÚ", fade, small);
            AttackColumn(right, rival, "RIVAL (IA)", fade, small);
            y += ph + 8;
            Text(new Rect(0, y, w, 20), "Acertados: lanzamientos que quitaron vida · Vida: todo lo que quitó ese ataque (tornados, ascuas y vainas suman todos sus golpes)", 12, A(Muted, fade), TextAnchor.MiddleCenter);
            Text(new Rect(0, y + 20, w, 20), "M: cambiar de modo · Esc: pausa", 12, A(Muted, fade), TextAnchor.MiddleCenter);
            if (scale != keep) Rescale(keep);
        }

        void AttackColumn(Rect r, Wizard wizard, string who, float fade, bool small)
        {
            Box(r, new Color(.04f, .06f, .09f, .95f * fade));
            if (!wizard || !wizard.Kit) return;
            Color c = ElementColor(wizard.Element);
            Box(new Rect(r.x, r.y, 4, r.height), wizard.Look.Marker);
            ClassIcon(new Rect(r.x + 10, r.y + 5, 16, 16), wizard.Element, c);
            Text(new Rect(r.x + 30, r.y + 3, r.width - 40, 20), who + " · " + ElementTitle(wizard.Element), 13, c, TextAnchor.UpperLeft, true);
            Text(new Rect(r.x + 30, r.y + 3, r.width - 40, 20), "acertados · vida", 11, Muted, TextAnchor.UpperRight);
            float rowH = (r.height - 34) / 3;
            for (int s = 0; s < SpellBook.Slots; s++)
            {
                var info = wizard.Kit.SlotInfo(s);
                var (casts, hits, damage) = CastLedger.Stats(wizard, info.Id);
                var row = new Rect(r.x + 8, r.y + 26 + s * rowH, r.width - 16, rowH - 4);
                Mark("duelo.dato." + (wizard == session.Player ? "tu." : "rival.") + s, row);
                SpellIcon(new Rect(row.x, row.y + 2, rowH - 8, rowH - 8), info, c);
                float tx = row.x + rowH - 2;
                Text(new Rect(tx, row.y, row.width * .55f, 20), info.Name, small ? 13 : 14, Color.white, TextAnchor.UpperLeft, true);
                Text(new Rect(tx, row.y + (small ? 16 : 18), row.width * .55f, 16), casts == 1 ? "1 lanzamiento" : casts + " lanzamientos", 11, Muted);
                Text(new Rect(row.x, row.y, row.width - 4, rowH - 6), hits + " de " + casts + "   ·   −" + damage, small ? 15 : 16, damage > 0 ? Color.white : Muted, TextAnchor.MiddleRight, true);
            }
        }
    }
}
