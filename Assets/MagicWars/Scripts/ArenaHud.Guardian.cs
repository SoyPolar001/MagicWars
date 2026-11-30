using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Estilo 04 en la interfaz: tejas azul pizarra de esquinas recortadas, foco terracota con un triángulo pequeño, visto blanco en los
    /// hechizos equipados, botón LISTO terracota y la pantalla «Elige tu guardián» (el guardián a la izquierda, tu trío, los cinco
    /// hechizos, una sola ficha y los ocho retratos abajo). Sin dorados, filigranas ni brillos.
    /// </summary>
    public sealed partial class ArenaHud
    {
        static readonly Color Rust = new Color(.86f, .42f, .2f), Terracotta = new Color(.78f, .33f, .2f), OffWhite = new Color(.96f, .94f, .89f),
            SlateTile = new Color(.12f, .16f, .25f, .94f), SlateHi = new Color(.17f, .22f, .34f, .96f);

        // Las tejas se dibujan en nueve partes: las esquinas recortadas y el borde miden lo mismo en un botón ancho que en una columna alta.
        static GUIStyle tileStyle, edgeStyle;
        static GUIStyle Sliced(ref GUIStyle style, Texture2D tex)
        {
            if (style == null || !style.normal.background) style = new GUIStyle { normal = { background = tex }, border = new RectOffset(14, 14, 14, 14) };
            return style;
        }
        static void DrawSliced(Rect r, GUIStyle style, Color c)
        {
            if (Event.current.type != EventType.Repaint) { GUI.color = Color.white; return; }
            GUI.color = c;
            // Una teja muy pequeña no cabe con bordes de 14 px: se escala entera.
            if (r.width < 30 || r.height < 30) GUI.DrawTexture(r, style.normal.background);
            else style.Draw(r, false, false, false, false);
            GUI.color = Color.white;
        }
        void Tile04(Rect r, Color fill) => DrawSliced(r, Sliced(ref tileStyle, GameIcons.Tile()), fill);
        void Edge04(Rect r, Color c) => DrawSliced(r, Sliced(ref edgeStyle, GameIcons.TileEdge()), c);

        /// <summary>Dibuja el icono 04 de un hechizo si lo tiene (devuelve falso si no).</summary>
        bool SpellArt(Rect r, SpellId id, float alpha = 1)
        {
            var art = GameIcons.SpellArt(id);
            if (art == null) return false;
            foreach (var layer in art) { GUI.color = A(layer.Color, alpha); GUI.DrawTexture(r, layer.Mask, ScaleMode.ScaleToFit); }
            GUI.color = Color.white;
            return true;
        }

        /// <summary>Hechizo en teja 04: la teja, el dibujo, el foco terracota y, si va equipado, el visto blanco en una esquina oscura.</summary>
        bool SpellTile(Rect r, SpellInfo info, Color accent, bool focused, bool equipped, string key)
        {
            Mark(key, r);
            bool hover = AcceptMouse && r.Contains(Event.current.mousePosition);
            Tile04(r, hover ? SlateHi : SlateTile);
            float pad = r.width * .1f;
            var inner = new Rect(r.x + pad, r.y + pad, r.width - pad * 2, r.height - pad * 2);
            if (!SpellArt(inner, info.Id)) { GUI.color = accent; GUI.DrawTexture(inner, GameIcons.Spell(info.Id), ScaleMode.ScaleToFit); GUI.color = Color.white; }
            if (focused)
            {
                Edge04(r, Rust);
                GUI.color = Rust;
                GUI.DrawTexture(new Rect(r.center.x - 9, r.yMax + 2, 18, 12), GameIcons.Pointer());
                GUI.color = Color.white;
            }
            if (equipped)
            {
                float c = Mathf.Max(18, r.width * .2f);
                var corner = new Rect(r.xMax - c - 3, r.y + 3, c, c);
                Box(corner, new Color(.05f, .07f, .12f, .9f));
                GUI.DrawTexture(new Rect(corner.x + 3, corner.y + 3, c - 6, c - 6), GameIcons.Check());
            }
            return GUI.Button(r, GUIContent.none, GUIStyle.none) && AcceptMouse;
        }

        /// <summary>Retrato de la fila de abajo: el guardián renderizado (o, si la clase aún no lo tiene, el mago anterior).</summary>
        bool PortraitTile(Rect r, Element e, bool selected, string key)
        {
            Mark(key, r);
            bool hover = AcceptMouse && r.Contains(Event.current.mousePosition);
            Tile04(r, hover ? SlateHi : SlateTile);
            var tex = GuardianStudio.Portrait(e, false);
            var inner = new Rect(r.x + 4, r.y + 4, r.width - 8, r.height - 8);
            if (tex) GUI.DrawTexture(inner, tex, ScaleMode.ScaleAndCrop);
            else DrawMage(new Rect(r.center.x - r.height * .45f, r.y + r.height * .05f, r.height * .9f, r.height * .9f), e, selected ? 1 : .8f, false);
            ClassIcon(new Rect(r.x + 6, r.yMax - 22, 16, 16), e, ElementColor(e));
            if (selected)
            {
                Edge04(r, Rust);
                GUI.color = Rust;
                GUI.DrawTexture(new Rect(r.center.x - 10, r.yMax + 2, 20, 13), GameIcons.Pointer());
                GUI.color = Color.white;
            }
            return GUI.Button(r, GUIContent.none, GUIStyle.none) && AcceptMouse;
        }

        bool TerracottaButton(Rect r, string text, int size)
        {
            bool hover = AcceptMouse && r.Contains(Event.current.mousePosition);
            Tile04(r, hover ? Color.Lerp(Terracotta, Color.white, .12f) : Terracotta);
            Text(r, text, size, OffWhite, TextAnchor.MiddleCenter, true);
            return GUI.Button(r, GUIContent.none, GUIStyle.none) && AcceptMouse;
        }

        /// <summary>Elige tu guardián (una persona), según la referencia 02 del estilo 04.</summary>
        void DrawGuardianPick(int i)
        {
            var slot = BattleRoster.Slots[i];
            var e = slot.Element;
            Color c = ElementColor(e);
            bool pad = slot.Kind == SlotKind.Pad;
            bool small = w < 1000;
            // La arena queda detrás, apagada hacia un azul pizarra; sin paneles grandes.
            DrawArtBackdrop(.25f);
            Box(new Rect(w * .49f, 0, w * .51f, h*.78f), new Color(.05f, .07f, .13f, .52f));
            Text(new Rect(0, small ? 10 : 18, w, 50), "ELIGE TU GUARDIÁN", small ? 30 : 40, OffWhite, TextAnchor.UpperCenter, true);
            var back = new Rect(small ? 12 : 24, small ? 12 : 20, small ? 44 : 58, small ? 32 : 40);
            Mark("elegir.volver", back);
            Tile04(back, SlateTile);
            Text(back, "<", small ? 20 : 24, OffWhite, TextAnchor.MiddleCenter, true);
            if (GUI.Button(back, GUIContent.none, GUIStyle.none) && AcceptMouse) { session.BackToLobbyFromPick(); return; }

            // El guardián (modelo 3D del juego) o, si la clase aún no lo tiene, el retrato anterior.
            float heroH = h * (small ? .58f : .64f), heroW = heroH * .89f;
            var hero = new Rect(w * (small ? .17f : .19f), small ? 52 : 70, heroW, heroH);
            Mark("elegir.mago", hero);
            var tex = GuardianStudio.Portrait(e, true);
            if (tex) GUI.DrawTexture(hero, tex, ScaleMode.ScaleToFit);
            else DrawMage(new Rect(hero.center.x - heroH * .45f, hero.y + heroH * .05f, heroH * .9f, heroH * .9f), e);
            float nx = small ? 14 : 30, ny = hero.y + heroH * .48f;
            Text(new Rect(nx, ny, w * .22f, 34), Guardians.Name(e), small ? 20 : 26, OffWhite, TextAnchor.UpperCenter, true);
            GUI.color = Rust; GUI.DrawTexture(new Rect(nx + w * .11f - 8, ny + (small ? 30 : 36), 16, 11), GameIcons.Pointer()); GUI.color = Color.white;
            Text(new Rect(nx, ny + (small ? 44 : 52), w * .22f, 24), Spaced(ElementSettings.Name(e).ToUpperInvariant()), small ? 13 : 16, new Color(.82f, .84f, .9f), TextAnchor.UpperCenter, true);

            // Tu trío (los tres huecos con su tecla) y los cinco hechizos de la clase.
            float rx = w * (small ? .5f : .55f), rw = w - rx - (small ? 14 : 40);
            float big = Mathf.Min(small ? 84 : 100, (rw - 40) / 3), gap = (rw - big * 3) / 2;
            float ty = small ? 56 : 68;
            Text(new Rect(rx, ty, rw, 34), "TU TRÍO", small ? 20 : 28, OffWhite, TextAnchor.UpperCenter, true);
            float sy = ty + (small ? 30 : 42);
            var loadout = slot.Loadout;
            for (int s = 0; s < SpellBook.Slots; s++)
            {
                var r = new Rect(rx + s * (big + gap), sy, big, big);
                var info = SpellBook.Get(SpellBook.SlotSpell(e, slot.Trio, s));
                if (SpellTile(r, info, c, slot.EditSlot == s, false, "elegir.hueco." + s)) BattleRoster.StepEditSlot(i, s - slot.EditSlot);
                var keyTag = new Rect(r.center.x - 30, r.yMax + (slot.EditSlot == s ? 14 : 6), 60, small ? 20 : 24);
                Tile04(keyTag, new Color(.08f, .1f, .17f, .9f));
                Text(keyTag, KeyShort(s, pad), small ? 12 : 14, OffWhite, TextAnchor.MiddleCenter, true);
            }
            float hy = sy + big + (small ? 40 : 54);
            Text(new Rect(rx, hy, rw, 34), "ELIGE TUS HECHIZOS", small ? 20 : 28, OffWhite, TextAnchor.UpperCenter, true);
            var options = SpellBook.ForElement(e);
            float os = Mathf.Min(small ? 58 : 68, (rw - 4 * 10) / 5), og = (rw - os * 5) / 4, oy = hy + (small ? 30 : 40);
            for (int k = 0; k < options.Length; k++)
            {
                var r = new Rect(rx + k * (os + og), oy, os, os);
                bool equipped = System.Array.IndexOf(loadout, k) >= 0;
                if (SpellTile(r, SpellBook.Get(options[k]), c, loadout[slot.EditSlot] == k, equipped, "elegir.opcion." + k)) { BattleRoster.SetSpell(i, slot.EditSlot, k); session.PickReady[i] = false; }
            }
            // Una sola ficha: la del hechizo del hueco elegido.
            var chosen = SpellBook.Get(SpellBook.SlotSpell(e, slot.Trio, slot.EditSlot));
            float dy = oy + os + (small ? 18 : 24);
            var desc = new Rect(rx, dy, rw, small ? 52 : 64);
            Mark("elegir.descripcion", desc);
            GUI.color = Rust; GUI.DrawTexture(new Rect(rx + 4, dy + 7, 14, 14), GameIcons.Tile()); GUI.color = Color.white;
            Text(new Rect(rx + 26, dy, rw - 26, 30), chosen.Name, small ? 18 : 24, OffWhite, TextAnchor.UpperLeft, true);
            Para(new Rect(rx + 26, dy + (small ? 24 : 32), rw - 26, 44), SpellDesign.Tip(chosen.Id), small ? 13 : 15, new Color(.86f, .87f, .92f));
            float ly = desc.yMax + (small ? 8 : 14);
            Box(new Rect(rx, ly, rw, 1), new Color(.5f, .55f, .68f, .5f));
            var random = new Rect(rx, ly + 3, rw * .51f, small ? 30 : 38);
            var recommended = new Rect(random.xMax + 8, random.y, rw - random.width - 8, random.height);
            Mark("elegir.aleatorios", random);
            if (TerracottaButton(random, pad ? "X: ALEATORIOS" : "R: ALEATORIOS", small ? 13 : 16)) session.RandomizePickSpells(i);
            Mark("elegir.recomendados", recommended);
            if (TerracottaButton(recommended, pad ? "Y: RECOMENDADOS" : "H: RECOMENDADOS", small ? 12 : 15)) { BattleRoster.RecommendTrio(i); session.PickReady[i] = false; }
            label.fontStyle = FontStyle.Italic;
            Text(new Rect(rx, ly + (small ? 35 : 44), rw, 22), "Elige un hueco y después un hechizo.", small ? 12 : 14, new Color(.8f, .82f, .9f), TextAnchor.UpperCenter);

            // Los ocho guardianes abajo.
            var all = ArenaSession.Selectable;
            float pw = Mathf.Min(small ? 72 : 104, (w - 60 - 7 * 8) / 8), ph = pw * .9f, pgap = small ? 6 : 10;
            float px = (w - (all.Length * pw + (all.Length - 1) * pgap)) / 2, py = h - ph - (small ? 52 : 74);
            for (int k = 0; k < all.Length; k++)
                if (PortraitTile(new Rect(px + k * (pw + pgap), py, pw, ph), all[k], all[k] == e, "elegir.clase." + all[k])) { BattleRoster.SetElement(i, all[k]); session.PickReady[i] = false; }
            Text(new Rect(small ? 14 : 30, h - (small ? 34 : 46), 300, 26), "Esc · Volver", small ? 14 : 18, OffWhite, TextAnchor.UpperLeft, true);
            Text(new Rect(w * .3f, h - (small ? 30 : 40), w * .4f, 22), pad ? "X: aleatorios  |  A: listo" : "R: aleatorios  |  Enter: listo", small ? 12 : 15, OffWhite, TextAnchor.UpperCenter);
            var ready = new Rect(w - (small ? 14 : 30) - (small ? 170 : 240), h - (small ? 46 : 64), small ? 170 : 240, small ? 40 : 54);
            Mark("elegir.listo", ready);
            if (TerracottaButton(ready, "LISTO  ↵", small ? 20 : 28)) session.TogglePickReady(i);
        }

        static string Spaced(string s) => string.Join(" ", s.ToCharArray());
    }
}

