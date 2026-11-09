using System.Collections.Generic;
using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Sala de la Batalla de magos en ventanas pequeñas (por ejemplo 800×600): letra a tamaño real y, por cada lugar, solo lo
    /// importante (quién está, su clase, su equipo y si está listo). El trío completo, con los nombres largos, se ve abajo para el
    /// participante elegido.
    /// </summary>
    public sealed partial class ArenaHud
    {
        /// <summary>Participante cuyo trío se muestra en detalle: el elegido, si no quien juega con teclado, si no el primero.</summary>
        static int LobbyFocus()
        {
            if (BattleRoster.Cursor >= 0 && BattleRoster.Slots[BattleRoster.Cursor].Taken) return BattleRoster.Cursor;
            if (BattleRoster.KeyboardSlot >= 0) return BattleRoster.KeyboardSlot;
            for (int i = 0; i < BattleRoster.Size; i++) if (BattleRoster.Slots[i].Taken) return i;
            return -1;
        }

        void DrawBattleLobbyCompact()
        {
            Box(new Rect(0, 0, w, h), new Color(.02f, .03f, .055f, .95f));
            bool cup = BattleRoster.IsCup, teams = BattleRoster.TeamMode;
            float m = 12, side = 204, listW = w - m * 3 - side, y = 4;
            Text(new Rect(0, y, w, 30), cup ? "COPA DE LA ACADEMIA" : "BATALLA DE MAGOS", 24, cup ? Gold : Color.white, TextAnchor.MiddleCenter, true);
            Text(new Rect(0, y + 29, w, 18), (cup ? $"Copa a {BattleRoster.CupGoal} victorias" : "Partida rápida") + (teams ? " · dos equipos" : " · todos contra todos")
                + " · " + (cup && BattleRoster.RotateMaps ? "arenas alternas" : ArenaMaps.Name(BattleRoster.Map)), 13, Muted, TextAnchor.MiddleCenter);
            // Opciones.
            float oy = 54, ox = m;
            if (Chip(new Rect(ox, oy, 76, 28), "RÁPIDA", !cup, Muted, "batalla.formato.rapida")) BattleRoster.SetFormat(BattleFormat.Quick);
            ox += 80;
            if (Chip(new Rect(ox, oy, 58, 28), "COPA", cup, Gold, "batalla.formato.copa")) BattleRoster.SetFormat(BattleFormat.Cup);
            ox += 66;
            Text(new Rect(ox, oy, 40, 28), "Meta", 13, cup ? Color.white : Muted, TextAnchor.MiddleLeft, true);
            ox += 36;
            foreach (int goal in BattleRoster.Goals)
            {
                if (Chip(new Rect(ox, oy, 28, 28), goal.ToString(), cup && BattleRoster.CupGoal == goal, Gold, "batalla.meta." + goal, cup)) BattleRoster.SetFormat(BattleFormat.Cup, goal);
                ox += 32;
            }
            ox += 6;
            if (Chip(new Rect(ox, oy, 96, 28), "INDIVIDUAL", !teams, Muted, "batalla.individual")) BattleRoster.SetTeamMode(false);
            ox += 100;
            if (Chip(new Rect(ox, oy, 84, 28), "EQUIPOS", teams, BattleRoster.TeamColors[0], "batalla.equipos")) { if (!teams) BattleRoster.SetTeamMode(true); }
            ox += 88;
            if (Chip(new Rect(ox, oy, Mathf.Max(60, m + listW - ox), 28), "REPARTIR", false, Muted, "batalla.repartir", teams)) BattleRoster.Balance();
            // Los seis lugares (una fila cada uno).
            float ry = oy + 36, rowH = 44;
            int focus = LobbyFocus();
            for (int i = 0; i < BattleRoster.Size; i++) CompactSlot(i, new Rect(m, ry + i * (rowH + 4), listW, rowH), i == focus);
            float listBottom = ry + BattleRoster.Size * (rowH + 4) - 4;
            DrawMapPanelCompact(new Rect(m * 2 + listW, oy, side, listBottom - oy), cup, teams);
            // Detalle del trío del participante elegido (nombres completos).
            float dy = listBottom + 8;
            var detail = new Rect(m, dy, w - m * 2, 66);
            Mark("batalla.detalle", detail);
            Box(detail, new Color(.05f, .07f, .1f, .95f));
            if (focus >= 0)
            {
                var slot = BattleRoster.Slots[focus];
                Color ec = ElementColor(slot.Element);
                Box(new Rect(detail.x, detail.y, 5, detail.height), BattleRoster.ColorOf(focus));
                ClassIcon(new Rect(detail.x + 12, detail.y + 5, 16, 16), slot.Element, ec);
                Text(new Rect(detail.x + 32, detail.y + 4, detail.width - 40, 18), BattleRoster.Label(focus) + " · " + ElementTitle(slot.Element) + " · " + BattleRoster.KindTag(focus) + " · su trío (botones 1, 2 y 3)", 13, ec, TextAnchor.UpperLeft, true);
                Text(new Rect(detail.x + 32, detail.y + 4, detail.width - 40, 18), slot.Kind == SlotKind.Bot ? "N / J o stick der.: cambiar" : slot.Kind == SlotKind.Keyboard ? "Tab / Z / C o clic: cambiar" : "stick der.: cambiar", 12, Muted, TextAnchor.UpperRight);
                var spells = SpellBook.ForElement(slot.Element);
                var loadout = slot.Loadout;
                float cw = (detail.width - 24 - 12) / 3;
                bool clickable = slot.Kind == SlotKind.Bot || slot.Kind == SlotKind.Keyboard;
                for (int s = 0; s < SpellBook.Slots; s++)
                {
                    var chip = new Rect(detail.x + 12 + s * (cw + 6), detail.y + 26, cw, 34);
                    Mark("batalla.detalle." + s, chip);
                    var info = SpellBook.Get(spells[loadout[s]]);
                    bool edit = slot.EditSlot == s;
                    Box(chip, edit ? new Color(.14f, .18f, .26f) : new Color(.08f, .1f, .14f));
                    if (edit) { Box(new Rect(chip.x, chip.y, chip.width, 2), ec); Box(new Rect(chip.x, chip.yMax - 2, chip.width, 2), ec); }
                    SpellIcon(new Rect(chip.x + 4, chip.y + 4, 26, 26), info, ec);
                    Text(new Rect(chip.x + 34, chip.y + 8, chip.width - 36, 20), (s + 1) + " · " + info.Name, 14, Color.white, TextAnchor.UpperLeft, true);
                    int click = clickable ? ClickIn(chip) : -1;
                    if (click >= 0) { slot.EditSlot = s; BattleRoster.StepSpell(focus, click == 0 ? 1 : -1); BattleRoster.Select(focus); }
                }
            }
            else Text(detail, "Todavía no hay nadie: pulsa Espacio (teclado) o A (mando) para unirte, o B para añadir un bot", 14, Muted, TextAnchor.MiddleCenter, true);
            // Estado, equipos y botones.
            float by = detail.yMax + 6;
            int humans = BattleRoster.Humans, bots = BattleRoster.Bots;
            string problem = BattleRoster.StartProblem;
            Text(new Rect(m, by, w - m * 2, 20), $"{BattleRoster.Count} / {BattleRoster.Size} · {humans} {(humans == 1 ? "persona" : "personas")} · {bots} {(bots == 1 ? "bot" : "bots")}", 15, Color.white, TextAnchor.UpperLeft, true);
            Text(new Rect(m, by, w - m * 2, 20), problem.Length > 0 ? problem : "Listo para empezar", 15, problem.Length > 0 ? new Color(1, .62f, .5f) : new Color(.5f, 1, .6f), TextAnchor.UpperRight, true);
            by += 21;
            if (teams)
            {
                for (int t = 0; t < 2; t++)
                {
                    var members = new List<string>();
                    for (int i = 0; i < BattleRoster.Size; i++)
                        if (BattleRoster.Slots[i].Taken && BattleRoster.Slots[i].Team == t) members.Add(BattleRoster.Label(i));
                    var line = new Rect(m + t * ((w - m * 2) / 2), by, (w - m * 2) / 2, 18);
                    Mark("batalla.aliados." + t, line);
                    Text(line, BattleRoster.TeamTag(t) + ": " + (members.Count == 0 ? "nadie" : string.Join(" · ", members)), 13, BattleRoster.TeamColors[t], t == 0 ? TextAnchor.UpperLeft : TextAnchor.UpperRight, true);
                }
                by += 19;
            }
            float gap = 8, bw = (w - m * 2 - gap * 2) / 3, bh = 42;
            var join = new Rect(m, by, bw, bh);
            var add = new Rect(m + bw + gap, by, bw, bh);
            var start = new Rect(m + (bw + gap) * 2, by, bw, bh);
            Mark("batalla.teclado", join);
            Mark("batalla.anadir", add);
            Mark("batalla.comenzar", start);
            bool keyboardFree = BattleRoster.KeyboardSlot < 0;
            if (Card(join, keyboardFree ? "Unirse con teclado" : "Teclado: " + BattleRoster.Label(BattleRoster.KeyboardSlot), keyboardFree ? null : null, BattleRoster.Colors[0], false, 15) && keyboardFree && !BattleRoster.Full) BattleRoster.JoinKeyboard();
            if (Card(add, "Añadir bot (B · X)", null, new Color(.75f, .8f, .9f), false, 15) && !BattleRoster.Full) BattleRoster.AddBot();
            if (Card(start, (cup ? "Empezar la copa" : "Comenzar") + " (Enter)", null, new Color(.4f, 1, .6f), BattleRoster.CanStart, 15)) session.StartBattle();
            by += bh + 4;
            float age = Time.unscaledTime - BattleRoster.NoticeTime;
            if (age < 4 && BattleRoster.Notice.Length > 0)
                Text(new Rect(0, by, w, 18), BattleRoster.Notice, 13, new Color(1, .85f, .5f, Mathf.Clamp01(4 - age)), TextAnchor.MiddleCenter, true);
            else
            {
                Text(new Rect(0, by, w, 18), "Teclado: Espacio unirse · A / D clase · Tab / Z / C trío · B bot · ↑ ↓ elegir · Q / E clase del bot · Supr quitar · F copa · T equipos · Enter", 12, Color.white, TextAnchor.MiddleCenter);
                Text(new Rect(0, by + 17, w, 18), "Mando: A unirse · cruceta ◄ ► clase · ▲ ▼ elegir · stick der. trío · X bot · Y quitar · B salir · Start empezar · LB arena", 12, Muted, TextAnchor.MiddleCenter);
            }
        }

        void CompactSlot(int i, Rect r, bool focused)
        {
            var slot = BattleRoster.Slots[i];
            Color color = BattleRoster.ColorOf(i);
            Mark("batalla.lugar." + i, r);
            bool cursor = slot.Taken && BattleRoster.Cursor == i;
            Box(r, slot.Taken ? (focused ? new Color(.09f, .12f, .18f, .98f) : new Color(.06f, .08f, .12f, .97f)) : new Color(.04f, .05f, .08f, .9f));
            Box(new Rect(r.x, r.y, 5, r.height), slot.Taken ? color : A(color, .3f));
            if (cursor || focused)
            {
                Box(new Rect(r.x, r.y, r.width, 2), color);
                Box(new Rect(r.x, r.yMax - 2, r.width, 2), color);
            }
            Text(new Rect(r.x + 10, r.y, 40, r.height), BattleRoster.Label(i), 21, slot.Taken ? color : A(color, .45f), TextAnchor.MiddleLeft, true);
            if (!slot.Taken)
            {
                Text(new Rect(r.x + 52, r.y, r.width - 150, r.height), "Libre · A en un mando o Espacio para unirse", 13, Muted, TextAnchor.MiddleLeft);
                if (SmallButton(new Rect(r.xMax - 84, r.y + 7, 76, 30), "+ Bot", "batalla.bot." + i)) BattleRoster.AddBotAt(i);
                return;
            }
            // Clase (con su icono y flechas para teclado y bots) y dispositivo.
            bool clickable = slot.Kind == SlotKind.Bot || slot.Kind == SlotKind.Keyboard;
            Color ec = ElementColor(slot.Element);
            var classRect = new Rect(r.x + 50, r.y + 3, 168, 22);
            Mark("batalla.clase." + i, classRect);
            ClassIcon(new Rect(classRect.x + 16, classRect.y + 2, 18, 18), slot.Element, ec);
            Text(new Rect(classRect.x, classRect.y, 14, 22), "◄", 13, clickable ? Color.white : Muted, TextAnchor.MiddleLeft, true);
            Text(new Rect(classRect.x + 38, classRect.y, 116, 22), ElementTitle(slot.Element), ElementTitle(slot.Element).Length > 7 ? 13 : 16, ec, TextAnchor.MiddleLeft, true);
            Text(new Rect(classRect.xMax - 14, classRect.y, 14, 22), "►", 13, clickable ? Color.white : Muted, TextAnchor.MiddleRight, true);
            if (clickable)
            {
                if (GUI.Button(new Rect(classRect.x, classRect.y, classRect.width / 2, classRect.height), GUIContent.none, GUIStyle.none) && AcceptMouse) { BattleRoster.StepElement(i, -1); BattleRoster.Select(i); }
                if (GUI.Button(new Rect(classRect.center.x, classRect.y, classRect.width / 2, classRect.height), GUIContent.none, GUIStyle.none) && AcceptMouse) { BattleRoster.StepElement(i, 1); BattleRoster.Select(i); }
            }
            bool lost = slot.Kind == SlotKind.Pad && !LocalPlayers.Connected(slot.Pad);
            string device = slot.Kind == SlotKind.Keyboard ? "Teclado y ratón" : slot.Kind == SlotKind.Bot ? "Bot de la computadora" : lost ? "MANDO DESCONECTADO" : "Mando";
            Text(new Rect(r.x + 52, r.y + 25, 170, 16), device, 12, lost ? Lose : Muted, TextAnchor.UpperLeft, slot.Kind != SlotKind.Bot);
            float x = r.x + 226;
            if (BattleRoster.TeamMode)
            {
                var badge = new Rect(x, r.y + 9, 118, 26);
                Mark("batalla.equipo." + i, badge);
                int team = slot.Team;
                bool hover = AcceptMouse && badge.Contains(Event.current.mousePosition);
                Box(badge, A(BattleRoster.TeamColors[team], hover ? 1 : .88f));
                Text(badge, BattleRoster.TeamTag(team), 13, new Color(.05f, .06f, .09f), TextAnchor.MiddleCenter, true);
                if (GUI.Button(badge, GUIContent.none, GUIStyle.none) && AcceptMouse) { BattleRoster.ToggleTeam(i); BattleRoster.Select(i); }
                x += 124;
            }
            // Trío en iconos (los nombres, abajo en el detalle).
            var spells = SpellBook.ForElement(slot.Element);
            var loadout = slot.Loadout;
            for (int s = 0; s < SpellBook.Slots; s++)
            {
                var icon = new Rect(x + s * 25, r.y + 11, 22, 22);
                Mark("batalla.hechizo." + i + "." + s, icon);
                SpellIcon(icon, SpellBook.Get(spells[loadout[s]]), ec);
            }
            // Listo o no: forma y texto.
            var state = new Rect(r.xMax - 124, r.y + 11, 22, 22);
            MarkIcon(state, lost ? GameIcons.Mark.Cross : GameIcons.Mark.Check, lost ? Lose : Win);
            Text(new Rect(state.xMax + 4, r.y, 54, r.height), lost ? "ESPERA" : "LISTO", 13, lost ? Lose : Win, TextAnchor.MiddleLeft, true);
            if (slot.Kind == SlotKind.Bot || slot.Kind == SlotKind.Keyboard)
            {
                var remove = new Rect(r.xMax - 44, r.y + 8, 38, 28);
                if (SmallButton(remove, "×", slot.Kind == SlotKind.Bot ? "batalla.quitar." + i : "batalla.salir." + i))
                {
                    if (slot.Kind == SlotKind.Bot) BattleRoster.RemoveBot(i); else BattleRoster.Leave(i);
                }
                else if (GUI.Button(new Rect(r.x, r.y, r.width - 150, r.height), GUIContent.none, GUIStyle.none) && AcceptMouse) BattleRoster.Select(i);
            }
        }

        void DrawMapPanelCompact(Rect r, bool cup, bool teams)
        {
            Box(r, new Color(.05f, .07f, .1f, .95f));
            Mark("batalla.arena", r);
            Text(new Rect(r.x + 8, r.y + 4, r.width - 16, 18), "ARENA (M · LB)", 12, Gold, TextAnchor.UpperLeft, true);
            float cw = (r.width - 22) / 2;
            for (int i = 0; i < ArenaMaps.All.Length; i++)
            {
                var id = ArenaMaps.All[i];
                if (Chip(new Rect(r.x + 8 + i * (cw + 6), r.y + 24, cw, 28), ArenaMaps.Get(id).Short, BattleRoster.Map == id, new Color(.55f, .75f, 1), "batalla.mapa." + id))
                    BattleRoster.SetMap(id);
            }
            var map = ArenaMaps.Get(BattleRoster.Map);
            Text(new Rect(r.x + 8, r.y + 56, r.width - 16, 18), map.Name, 13, Color.white, TextAnchor.UpperLeft, true);
            float pw = r.width - 16, ph = pw * 19f / 23f;
            var preview = new Rect(r.x + 8, r.y + 76, pw, ph);
            Mark("batalla.vista." + map.Id, preview);
            DrawMapPreview(preview, map, teams);
            var rotate = new Rect(r.x + 8, r.yMax - 34, r.width - 16, 28);
            if (Chip(rotate, cup ? (BattleRoster.RotateMaps ? "ALTERNAR: SÍ (K)" : "ALTERNAR: NO (K)") : "ALTERNAR: SOLO COPA", cup && BattleRoster.RotateMaps, Gold, "batalla.alternar", cup))
                BattleRoster.SetRotateMaps(!BattleRoster.RotateMaps);
        }
    }
}
