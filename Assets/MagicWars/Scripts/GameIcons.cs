using System;
using System.Collections.Generic;
using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Iconos propios del juego (sin depender de los símbolos de las fuentes de Windows): uno por hechizo, uno por clase y los
    /// avisos de resultado (superada, fallo, objetivo, pendiente). Se dibujan en código con formas simples (círculos, anillos,
    /// trazos y polígonos) como máscaras blancas con transparencia; la interfaz las tiñe. Se crean la primera vez que hacen falta.
    /// </summary>
    public static class GameIcons
    {
        public const int Size = 64;
        public enum Mark { Check, Cross, Target, Pending }

        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { cache.Clear(); }

        public static Texture2D Spell(SpellId id) => Get("hechizo." + id, p => DrawSpell(p, id));
        public static Texture2D Class(Element element) => Get("clase." + element, p => DrawClass(p, element));
        public static Texture2D Result(Mark mark) => Get("aviso." + mark, p => DrawMark(p, mark));

        static Texture2D Get(string key, Action<Painter> draw)
        {
            if (cache.TryGetValue(key, out var tex) && tex) return tex;
            var painter = new Painter();
            draw(painter);
            tex = painter.Bake("Icono " + key);
            cache[key] = tex;
            return tex;
        }

        /// <summary>Cobertura media (0..1) de un icono. Para las pruebas: comprueba que no está vacío ni lleno.</summary>
        public static float Coverage(Texture2D tex)
        {
            if (!tex) return 0;
            float sum = 0;
            var pixels = tex.GetPixels32();
            foreach (var c in pixels) sum += c.a / 255f;
            return sum / pixels.Length;
        }

        // ---------- Dibujo por distancia con signo ----------

        delegate float Sdf(float x, float y);

        sealed class Painter
        {
            enum Op { Draw, Erase }
            readonly List<(Sdf f, Op op)> ops = new List<(Sdf, Op)>();

            public void Draw(Sdf f) => ops.Add((f, Op.Draw));
            public void Erase(Sdf f) => ops.Add((f, Op.Erase));

            public Texture2D Bake(string name)
            {
                var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = name };
                var pixels = new Color32[Size * Size];
                for (int ty = 0; ty < Size; ty++)
                    for (int tx = 0; tx < Size; tx++)
                    {
                        float x = (tx + .5f) / Size, y = 1 - (ty + .5f) / Size;
                        float cov = 0;
                        foreach (var (f, op) in ops)
                        {
                            float c = Mathf.Clamp01(.5f - f(x, y) * Size);
                            cov = op == Op.Draw ? Mathf.Max(cov, c) : Mathf.Min(cov, 1 - c);
                        }
                        pixels[ty * Size + tx] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(cov * 255));
                    }
                tex.SetPixels32(pixels);
                tex.Apply(false, false);
                return tex;
            }
        }

        static float Len(float x, float y) => Mathf.Sqrt(x * x + y * y);

        static Sdf Circle(float cx, float cy, float r) => (x, y) => Len(x - cx, y - cy) - r;
        static Sdf Ring(float cx, float cy, float r, float t) => (x, y) => Mathf.Abs(Len(x - cx, y - cy) - r) - t / 2;
        static Sdf Ellipse(float cx, float cy, float rx, float ry) => (x, y) => (Len((x - cx) / rx, (y - cy) / ry) - 1) * Mathf.Min(rx, ry);
        static Sdf Box(float cx, float cy, float hw, float hh) => (x, y) =>
        {
            float dx = Mathf.Abs(x - cx) - hw, dy = Mathf.Abs(y - cy) - hh;
            return Len(Mathf.Max(dx, 0), Mathf.Max(dy, 0)) + Mathf.Min(Mathf.Max(dx, dy), 0);
        };

        static Sdf Seg(float ax, float ay, float bx, float by, float t) => (x, y) =>
        {
            float px = x - ax, py = y - ay, vx = bx - ax, vy = by - ay;
            float h = Mathf.Clamp01((px * vx + py * vy) / Mathf.Max(1e-6f, vx * vx + vy * vy));
            return Len(px - vx * h, py - vy * h) - t / 2;
        };

        /// <summary>Arco de circunferencia entre dos ángulos (grados; 0 = derecha, 90 = abajo).</summary>
        static Sdf Arc(float cx, float cy, float r, float from, float to, float t) => (x, y) =>
        {
            float dx = x - cx, dy = y - cy;
            float a = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
            float span = to - from, rel = Mathf.Repeat(a - from, 360);
            if (rel <= span) return Mathf.Abs(Len(dx, dy) - r) - t / 2;
            float ax = cx + Mathf.Cos(from * Mathf.Deg2Rad) * r, ay = cy + Mathf.Sin(from * Mathf.Deg2Rad) * r;
            float bx = cx + Mathf.Cos(to * Mathf.Deg2Rad) * r, by = cy + Mathf.Sin(to * Mathf.Deg2Rad) * r;
            return Mathf.Min(Len(x - ax, y - ay), Len(x - bx, y - by)) - t / 2;
        };

        /// <summary>Polígono relleno (puntos x0, y0, x1, y1...).</summary>
        static Sdf Poly(params float[] p) => (x, y) =>
        {
            int n = p.Length / 2;
            float d = float.MaxValue;
            bool inside = false;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                float xi = p[i * 2], yi = p[i * 2 + 1], xj = p[j * 2], yj = p[j * 2 + 1];
                float ex = xj - xi, ey = yj - yi, wx = x - xi, wy = y - yi;
                float h = Mathf.Clamp01((wx * ex + wy * ey) / Mathf.Max(1e-6f, ex * ex + ey * ey));
                d = Mathf.Min(d, Len(wx - ex * h, wy - ey * h));
                if ((yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi) inside = !inside;
            }
            return inside ? -d : d;
        };

        static Sdf Path(float t, params float[] p) => (x, y) =>
        {
            float d = float.MaxValue;
            for (int i = 0; i + 3 < p.Length; i += 2) d = Mathf.Min(d, Seg(p[i], p[i + 1], p[i + 2], p[i + 3], t)(x, y));
            return d;
        };

        static Sdf RegularPoly(float cx, float cy, float r, int sides, float startDeg)
        {
            var pts = new float[sides * 2];
            for (int i = 0; i < sides; i++)
            {
                float a = (startDeg + i * 360f / sides) * Mathf.Deg2Rad;
                pts[i * 2] = cx + Mathf.Cos(a) * r;
                pts[i * 2 + 1] = cy + Mathf.Sin(a) * r;
            }
            return Poly(pts);
        }

        // ---------- Clases ----------

        static void DrawClass(Painter p, Element element)
        {
            switch (element)
            {
                case Element.Fire:
                    p.Draw(Circle(.5f, .66f, .25f));
                    p.Draw(Poly(.5f, .05f, .74f, .6f, .26f, .6f));
                    p.Erase(Circle(.5f, .74f, .1f));
                    p.Erase(Poly(.5f, .48f, .6f, .72f, .4f, .72f));
                    break;
                case Element.Ice:
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 60 * Mathf.Deg2Rad, dx = Mathf.Cos(a), dy = Mathf.Sin(a);
                        p.Draw(Seg(.5f, .5f, .5f + dx * .42f, .5f + dy * .42f, .07f));
                        float bx = .5f + dx * .27f, by = .5f + dy * .27f;
                        for (int s = -1; s <= 1; s += 2)
                        {
                            float b = a + s * 50 * Mathf.Deg2Rad;
                            p.Draw(Seg(bx, by, bx + Mathf.Cos(b) * .12f, by + Mathf.Sin(b) * .12f, .055f));
                        }
                    }
                    p.Draw(Circle(.5f, .5f, .08f));
                    break;
                case Element.Water:
                    p.Draw(Circle(.5f, .63f, .26f));
                    p.Draw(Poly(.5f, .06f, .745f, .55f, .255f, .55f));
                    p.Erase(Arc(.5f, .63f, .16f, 110, 190, .05f));
                    break;
                case Element.Wind:
                    p.Draw(Seg(.12f, .32f, .64f, .32f, .075f));
                    p.Draw(Arc(.64f, .22f, .1f, -90, 90, .075f));
                    p.Draw(Seg(.08f, .52f, .84f, .52f, .075f));
                    p.Draw(Seg(.2f, .72f, .58f, .72f, .075f));
                    p.Draw(Arc(.58f, .82f, .1f, -90, 90, .075f));
                    break;
                case Element.Lightning:
                    p.Draw(Poly(.6f, .05f, .22f, .55f, .46f, .55f, .36f, .95f, .78f, .42f, .54f, .42f, .68f, .05f));
                    break;
                case Element.Earth:
                    p.Draw(Poly(.06f, .82f, .4f, .2f, .74f, .82f));
                    p.Draw(Poly(.44f, .82f, .68f, .4f, .94f, .82f));
                    p.Draw(Box(.5f, .86f, .45f, .04f));
                    p.Erase(Poly(.4f, .38f, .48f, .52f, .32f, .52f));
                    break;
                case Element.Nature:
                    p.Draw(Circle(.32f, .32f, .5f));
                    p.Erase(Outside(Circle(.68f, .68f, .5f)));
                    p.Erase(Seg(.27f, .73f, .7f, .3f, .04f));
                    p.Draw(Seg(.12f, .88f, .3f, .7f, .05f));
                    break;
                case Element.Shadow:
                    p.Draw(Circle(.5f, .5f, .38f));
                    p.Erase(Circle(.66f, .38f, .32f));
                    p.Draw(RegularPoly(.78f, .7f, .06f, 4, 0));
                    break;
                default:
                    p.Draw(Ring(.5f, .5f, .35f, .1f));
                    break;
            }
        }

        static Sdf Outside(Sdf f) => (x, y) => -f(x, y);

        // ---------- Avisos ----------

        static void DrawMark(Painter p, Mark mark)
        {
            switch (mark)
            {
                case Mark.Check:
                    p.Draw(Ring(.5f, .5f, .42f, .08f));
                    p.Draw(Path(.11f, .27f, .52f, .44f, .69f, .75f, .33f));
                    break;
                case Mark.Cross:
                    p.Draw(Ring(.5f, .5f, .42f, .08f));
                    p.Draw(Seg(.32f, .32f, .68f, .68f, .11f));
                    p.Draw(Seg(.68f, .32f, .32f, .68f, .11f));
                    break;
                case Mark.Target:
                    p.Draw(Ring(.5f, .5f, .4f, .08f));
                    p.Draw(Ring(.5f, .5f, .22f, .08f));
                    p.Draw(Circle(.5f, .5f, .07f));
                    break;
                default:
                    p.Draw(Ring(.5f, .5f, .36f, .08f));
                    break;
            }
        }

        // ---------- Hechizos ----------

        static void DrawSpell(Painter p, SpellId id)
        {
            switch (id)
            {
                // Fuego
                case SpellId.Fireball:
                    p.Draw(Circle(.62f, .4f, .21f));
                    p.Draw(Seg(.5f, .56f, .18f, .84f, .1f));
                    p.Draw(Seg(.64f, .64f, .4f, .88f, .065f));
                    p.Draw(Seg(.4f, .42f, .12f, .6f, .065f));
                    break;
                case SpellId.EmberSeal:
                    p.Draw(Ring(.5f, .5f, .37f, .075f));
                    p.Draw(Ring(.5f, .5f, .2f, .055f));
                    p.Draw(Circle(.5f, .5f, .07f));
                    break;
                case SpellId.EmberFan:
                    p.Draw(Seg(.16f, .8f, .86f, .52f, .07f));
                    p.Draw(Seg(.16f, .8f, .76f, .3f, .07f));
                    p.Draw(Seg(.16f, .8f, .5f, .16f, .07f));
                    p.Draw(Circle(.86f, .52f, .08f));
                    p.Draw(Circle(.76f, .3f, .08f));
                    p.Draw(Circle(.5f, .16f, .08f));
                    break;
                case SpellId.EmberTrail:
                    p.Draw(Ellipse(.22f, .8f, .07f, .1f));
                    p.Draw(Ellipse(.42f, .62f, .07f, .1f));
                    p.Draw(Ellipse(.62f, .44f, .07f, .1f));
                    p.Draw(Circle(.8f, .28f, .09f));
                    p.Draw(Poly(.8f, .04f, .9f, .26f, .7f, .26f));
                    break;
                case SpellId.FlameNova:
                    p.Draw(Circle(.5f, .5f, .14f));
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * 45 * Mathf.Deg2Rad;
                        p.Draw(Seg(.5f + Mathf.Cos(a) * .25f, .5f + Mathf.Sin(a) * .25f, .5f + Mathf.Cos(a) * .43f, .5f + Mathf.Sin(a) * .43f, .075f));
                    }
                    break;
                // Hielo
                case SpellId.IceShard:
                    p.Draw(Poly(.84f, .16f, .6f, .62f, .16f, .84f, .4f, .4f));
                    p.Erase(Seg(.28f, .72f, .72f, .28f, .03f));
                    break;
                case SpellId.IceWall:
                    p.Draw(Box(.5f, .64f, .4f, .14f));
                    p.Draw(Poly(.16f, .5f, .26f, .26f, .36f, .5f));
                    p.Draw(Poly(.4f, .5f, .5f, .18f, .6f, .5f));
                    p.Draw(Poly(.64f, .5f, .74f, .26f, .84f, .5f));
                    break;
                case SpellId.FrostArmor:
                    p.Draw(RegularPoly(.5f, .5f, .42f, 6, 30));
                    p.Erase(RegularPoly(.5f, .5f, .28f, 6, 30));
                    p.Draw(RegularPoly(.5f, .5f, .12f, 6, 30));
                    break;
                case SpellId.FrostMirror:
                    p.Draw(Box(.74f, .5f, .07f, .4f));
                    p.Draw(Seg(.14f, .2f, .6f, .5f, .07f));
                    p.Draw(Seg(.6f, .5f, .2f, .76f, .07f));
                    p.Draw(Poly(.1f, .86f, .14f, .64f, .32f, .8f));
                    break;
                case SpellId.FrostPrison:
                    for (int i = 0; i < 6; i++)
                    {
                        if (i == 1) continue; // la salida
                        float a = (i * 60 + 30) * Mathf.Deg2Rad;
                        p.Draw(Box(.5f + Mathf.Cos(a) * .33f, .5f + Mathf.Sin(a) * .33f, .09f, .09f));
                    }
                    p.Draw(Circle(.5f, .5f, .08f));
                    break;
                // Agua
                case SpellId.WaterPulse:
                    p.Draw(Circle(.32f, .5f, .17f));
                    p.Draw(Arc(.32f, .5f, .32f, -50, 50, .07f));
                    p.Draw(Arc(.32f, .5f, .47f, -38, 38, .07f));
                    break;
                case SpellId.Puddle:
                    p.Draw(Ellipse(.5f, .6f, .42f, .22f));
                    p.Erase(Ellipse(.38f, .55f, .13f, .045f));
                    p.Draw(Circle(.68f, .24f, .07f));
                    p.Draw(Poly(.68f, .08f, .74f, .22f, .62f, .22f));
                    break;
                case SpellId.Undertow:
                    p.Draw(Arc(.5f, .5f, .33f, 20, 300, .08f));
                    p.Draw(Poly(.82f, .32f, .64f, .12f, .86f, .1f));
                    p.Draw(Circle(.5f, .5f, .09f));
                    break;
                case SpellId.GuardBubble:
                    p.Draw(Ring(.5f, .5f, .4f, .07f));
                    p.Draw(Circle(.5f, .38f, .09f));
                    p.Draw(Poly(.35f, .74f, .5f, .5f, .65f, .74f));
                    break;
                case SpellId.BreakingWave:
                    p.Draw(Arc(.42f, .7f, .3f, 180, 330, .09f));
                    p.Draw(Arc(.64f, .8f, .22f, 180, 330, .07f));
                    p.Draw(Seg(.1f, .9f, .9f, .9f, .05f));
                    break;
                // Viento
                case SpellId.AirBlade:
                    p.Draw(Circle(.5f, .5f, .4f));
                    p.Erase(Circle(.38f, .38f, .36f));
                    break;
                case SpellId.GaleStep:
                    p.Draw(Path(.09f, .18f, .2f, .43f, .5f, .18f, .8f));
                    p.Draw(Path(.09f, .48f, .2f, .73f, .5f, .48f, .8f));
                    break;
                case SpellId.Whirlwind:
                    p.Draw(Arc(.5f, .5f, .37f, 0, 270, .07f));
                    p.Draw(Arc(.5f, .5f, .24f, 90, 360, .07f));
                    p.Draw(Arc(.5f, .5f, .11f, 180, 450, .07f));
                    break;
                case SpellId.CrossCut:
                    p.Draw(Seg(.16f, .16f, .84f, .84f, .1f));
                    p.Draw(Seg(.84f, .16f, .16f, .84f, .1f));
                    p.Erase(Circle(.5f, .5f, .1f));
                    p.Draw(Circle(.5f, .5f, .05f));
                    break;
                case SpellId.HurricaneEye:
                    p.Draw(Ring(.5f, .5f, .28f, .11f));
                    p.Draw(Circle(.5f, .5f, .07f));
                    for (int i = 0; i < 4; i++)
                    {
                        float a = (i * 90 + 45) * Mathf.Deg2Rad;
                        p.Draw(Seg(.5f + Mathf.Cos(a) * .38f, .5f + Mathf.Sin(a) * .38f, .5f + Mathf.Cos(a) * .46f, .5f + Mathf.Sin(a) * .46f, .07f));
                    }
                    break;
                // Rayo
                case SpellId.Spark:
                    p.Draw(Poly(.5f, .08f, .58f, .42f, .92f, .5f, .58f, .58f, .5f, .92f, .42f, .58f, .08f, .5f, .42f, .42f));
                    break;
                case SpellId.ChainLightning:
                    p.Draw(Circle(.17f, .2f, .1f));
                    p.Draw(Circle(.83f, .8f, .1f));
                    p.Draw(Path(.07f, .24f, .28f, .54f, .38f, .44f, .6f, .76f, .72f));
                    break;
                case SpellId.StormBeacon:
                    p.Draw(Poly(.5f, .1f, .9f, .84f, .1f, .84f));
                    p.Erase(Poly(.5f, .34f, .73f, .74f, .27f, .74f));
                    p.Draw(Circle(.5f, .6f, .07f));
                    break;
                case SpellId.VoltLance:
                    p.Draw(Seg(.5f, .92f, .5f, .26f, .08f));
                    p.Draw(Poly(.5f, .05f, .67f, .32f, .33f, .32f));
                    p.Draw(Seg(.36f, .62f, .64f, .52f, .05f));
                    p.Draw(Seg(.36f, .78f, .64f, .68f, .05f));
                    break;
                case SpellId.ConductorArc:
                    p.Draw(Box(.14f, .52f, .06f, .26f));
                    p.Draw(Box(.86f, .52f, .06f, .26f));
                    p.Draw(Path(.06f, .2f, .5f, .35f, .34f, .5f, .62f, .65f, .38f, .8f, .5f));
                    break;
                // Tierra
                case SpellId.Pebble:
                    p.Draw(Poly(.5f, .16f, .82f, .38f, .72f, .78f, .3f, .8f, .18f, .4f));
                    p.Erase(Seg(.4f, .36f, .52f, .56f, .035f));
                    break;
                case SpellId.RockPillar:
                    p.Draw(Box(.5f, .55f, .2f, .35f));
                    p.Erase(Seg(.28f, .42f, .72f, .42f, .035f));
                    p.Erase(Seg(.28f, .66f, .72f, .66f, .035f));
                    p.Draw(Seg(.1f, .94f, .9f, .94f, .045f));
                    break;
                case SpellId.SeismicFault:
                    p.Draw(Path(.09f, .06f, .56f, .28f, .42f, .44f, .62f, .6f, .38f, .74f, .58f, .94f, .44f));
                    break;
                case SpellId.StoneCarapace:
                    p.Draw(Poly(.5f, .07f, .87f, .2f, .8f, .58f, .5f, .93f, .2f, .58f, .13f, .2f));
                    p.Erase(Seg(.5f, .2f, .5f, .8f, .045f));
                    p.Erase(Seg(.22f, .42f, .78f, .42f, .045f));
                    break;
                case SpellId.Rockfall:
                    for (int gx = 0; gx < 3; gx++)
                        for (int gy = 0; gy < 3; gy++)
                        {
                            float cx = .2f + gx * .3f, cy = .2f + gy * .3f;
                            bool safe = gx == 0 && gy == 0 || gx == 2 && gy == 1 || gx == 1 && gy == 2;
                            if (safe) p.Draw(Ring(cx, cy, .08f, .04f)); else p.Draw(Box(cx, cy, .11f, .11f));
                        }
                    break;
                // Naturaleza
                case SpellId.Thorn:
                    p.Draw(Seg(.16f, .84f, .58f, .42f, .1f));
                    p.Draw(Poly(.88f, .12f, .52f, .34f, .66f, .48f));
                    break;
                case SpellId.Roots:
                    p.Draw(Seg(.5f, .9f, .5f, .3f, .08f));
                    p.Draw(Path(.07f, .5f, .7f, .26f, .46f, .22f, .2f));
                    p.Draw(Path(.07f, .5f, .7f, .74f, .46f, .78f, .2f));
                    p.Draw(Seg(.1f, .92f, .9f, .92f, .05f));
                    break;
                case SpellId.LifeFlower:
                    for (int i = 0; i < 5; i++)
                    {
                        float a = (-90 + i * 72) * Mathf.Deg2Rad;
                        p.Draw(Circle(.5f + Mathf.Cos(a) * .23f, .5f + Mathf.Sin(a) * .23f, .16f));
                    }
                    p.Erase(Circle(.5f, .5f, .12f));
                    p.Draw(Circle(.5f, .5f, .075f));
                    break;
                case SpellId.SeedPod:
                    p.Draw(Ellipse(.5f, .58f, .26f, .33f));
                    p.Erase(Seg(.5f, .32f, .5f, .84f, .035f));
                    p.Draw(Seg(.5f, .27f, .64f, .08f, .05f));
                    break;
                case SpellId.Bramble:
                    p.Draw(Ring(.5f, .5f, .24f, .08f));
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * 45 * Mathf.Deg2Rad, b = a + .3f, c = a - .3f;
                        p.Draw(Poly(.5f + Mathf.Cos(b) * .26f, .5f + Mathf.Sin(b) * .26f, .5f + Mathf.Cos(a) * .46f, .5f + Mathf.Sin(a) * .46f, .5f + Mathf.Cos(c) * .26f, .5f + Mathf.Sin(c) * .26f));
                    }
                    break;
                // Sombra
                case SpellId.ShadowDart:
                    p.Draw(Seg(.16f, .84f, .64f, .36f, .08f));
                    p.Draw(Poly(.88f, .12f, .56f, .26f, .74f, .44f));
                    p.Draw(Seg(.16f, .84f, .12f, .66f, .05f));
                    p.Draw(Seg(.16f, .84f, .34f, .88f, .05f));
                    break;
                case SpellId.Decoy:
                    p.Draw(Circle(.33f, .32f, .1f));
                    p.Draw(Poly(.15f, .86f, .33f, .46f, .51f, .86f));
                    p.Draw(Ring(.68f, .36f, .09f, .045f));
                    p.Draw(Poly(.5f, .88f, .68f, .5f, .86f, .88f));
                    p.Erase(Poly(.58f, .83f, .68f, .62f, .78f, .83f));
                    break;
                case SpellId.PenumbraMark:
                    p.Draw(Poly(.5f, .08f, .92f, .5f, .5f, .92f, .08f, .5f));
                    p.Erase(Poly(.5f, .24f, .76f, .5f, .5f, .76f, .24f, .5f));
                    p.Draw(Circle(.5f, .5f, .1f));
                    break;
                case SpellId.DarkEcho:
                    p.Draw(Ring(.5f, .5f, .38f, .06f));
                    p.Draw(Ring(.5f, .5f, .23f, .06f));
                    p.Draw(Circle(.5f, .5f, .08f));
                    break;
                case SpellId.ShadowVeil:
                    p.Draw(Circle(.5f, .8f, .4f));
                    p.Erase(Circle(.5f, .8f, .27f));
                    p.Erase(Box(.5f, .95f, .5f, .15f));
                    p.Draw(Seg(.06f, .82f, .94f, .82f, .05f));
                    p.Draw(Circle(.5f, .66f, .07f));
                    break;
                // Ataques de la etapa «40 hechizos de ataque»
                case SpellId.GlacialRidge:
                    p.Draw(Poly(.1f, .84f, .22f, .58f, .34f, .84f));
                    p.Draw(Poly(.34f, .84f, .48f, .4f, .62f, .84f));
                    p.Draw(Poly(.62f, .84f, .77f, .16f, .92f, .84f));
                    p.Draw(Seg(.06f, .88f, .94f, .88f, .05f));
                    break;
                case SpellId.Fragmentation:
                    p.Draw(Poly(.12f, .5f, .32f, .34f, .52f, .5f, .32f, .66f));
                    p.Draw(Seg(.58f, .44f, .82f, .2f, .08f));
                    p.Draw(Seg(.58f, .56f, .82f, .8f, .08f));
                    p.Draw(Poly(.92f, .1f, .74f, .18f, .84f, .28f));
                    p.Draw(Poly(.92f, .9f, .74f, .82f, .84f, .72f));
                    break;
                case SpellId.IceDisc:
                    p.Draw(Ellipse(.26f, .74f, .18f, .09f));
                    p.Draw(Path(.06f, .38f, .66f, .62f, .16f, .9f, .56f));
                    p.Draw(Seg(.4f, .08f, .94f, .08f, .05f));
                    break;
                case SpellId.IceFangs:
                    for (int i = 0; i < 3; i++)
                    {
                        float x = .22f + i * .28f;
                        p.Draw(Poly(x - .11f, .14f, x + .11f, .14f, x, .44f));
                        p.Draw(Poly(x - .11f, .86f, x + .11f, .86f, x, .56f));
                    }
                    break;
                case SpellId.Geyser:
                    p.Draw(Box(.5f, .55f, .11f, .3f));
                    p.Draw(Circle(.36f, .2f, .08f));
                    p.Draw(Circle(.5f, .14f, .09f));
                    p.Draw(Circle(.64f, .2f, .08f));
                    p.Draw(Ellipse(.5f, .88f, .38f, .07f));
                    break;
                case SpellId.PressureBubble:
                    p.Draw(Ring(.42f, .56f, .27f, .07f));
                    p.Draw(Circle(.34f, .48f, .06f));
                    p.Draw(Seg(.74f, .26f, .88f, .12f, .06f));
                    p.Draw(Seg(.8f, .44f, .95f, .42f, .06f));
                    p.Draw(Seg(.58f, .18f, .62f, .04f, .06f));
                    break;
                case SpellId.GaleSlash:
                    p.Draw(Arc(.5f, .66f, .36f, 200, 340, .13f));
                    p.Draw(Circle(.5f, .8f, .08f));
                    break;
                case SpellId.WanderingTornado:
                    p.Draw(Seg(.16f, .18f, .84f, .18f, .09f));
                    p.Draw(Seg(.26f, .37f, .74f, .37f, .09f));
                    p.Draw(Seg(.36f, .56f, .64f, .56f, .09f));
                    p.Draw(Seg(.44f, .74f, .56f, .74f, .09f));
                    p.Draw(Circle(.52f, .88f, .05f));
                    break;
                case SpellId.BasaltStake:
                    p.Draw(Poly(.38f, .84f, .5f, .16f, .62f, .84f));
                    p.Draw(Seg(.08f, .88f, .92f, .88f, .05f));
                    p.Draw(Ring(.5f, .88f, .3f, .04f));
                    p.Erase(Box(.5f, 1.05f, .5f, .16f));
                    break;
                case SpellId.QuarryHammer:
                    p.Draw(Box(.62f, .28f, .26f, .14f));
                    p.Draw(Seg(.56f, .38f, .18f, .86f, .09f));
                    p.Erase(Seg(.46f, .28f, .78f, .28f, .03f));
                    break;
                case SpellId.BriarLash:
                    p.Draw(Path(.07f, .1f, .82f, .3f, .6f, .46f, .7f, .62f, .44f, .88f, .2f));
                    p.Draw(Poly(.3f, .6f, .22f, .5f, .36f, .52f));
                    p.Draw(Poly(.62f, .44f, .54f, .34f, .68f, .36f));
                    p.Draw(Circle(.88f, .2f, .07f));
                    break;
                case SpellId.CarnivorousFlower:
                    p.Draw(Circle(.5f, .42f, .3f));
                    p.Erase(Poly(.5f, .42f, .96f, .2f, .96f, .64f));
                    p.Draw(Poly(.64f, .3f, .7f, .4f, .76f, .26f));
                    p.Draw(Poly(.64f, .54f, .7f, .44f, .76f, .58f));
                    p.Draw(Seg(.5f, .7f, .5f, .92f, .07f));
                    break;
                case SpellId.SpectralExecutioner:
                    p.Draw(Seg(.28f, .92f, .6f, .14f, .07f));
                    p.Draw(Arc(.36f, .3f, .3f, 200, 330, .1f));
                    p.Draw(Circle(.74f, .74f, .08f));
                    break;
                case SpellId.UmbralFissure:
                    p.Draw(Seg(.5f, .86f, .16f, .12f, .1f));
                    p.Draw(Seg(.5f, .86f, .84f, .12f, .1f));
                    p.Draw(Circle(.5f, .88f, .07f));
                    break;
                default:
                    p.Draw(Circle(.5f, .5f, .3f));
                    break;
            }
        }
    }
}
