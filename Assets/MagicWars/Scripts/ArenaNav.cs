using System.Collections.Generic;
using UnityEngine;

namespace MagicWars
{
    /// <summary>
    /// Navegación de los bots: rejilla de 0,5 m sobre la arena (del tamaño de cada mapa) con las casillas que ocupan los obstáculos fijos (se rehace al
    /// construir cada mapa) y búsqueda A* con 8 direcciones (sin cortar esquinas). Los muros de hielo alzados bloquean en el
    /// momento de buscar, así que un muro nuevo obliga a buscar otro camino.
    /// </summary>
    public static class ArenaNav
    {
        public const float Cell = .5f;
        static float MinX = -10.5f, MinZ = -8.5f;
        /// <summary>Casillas de ancho y de fondo de la rejilla del mapa actual (43 × 35 en el Patio y el Claustro).</summary>
        public static int W { get; private set; } = 43;
        public static int H { get; private set; } = 35;
        static bool[] blocked = new bool[43 * 35];
        /// <summary>Búsquedas hechas (para las pruebas).</summary>
        public static int Searches { get; private set; }

        public static void Rebuild()
        {
            int nx = Mathf.FloorToInt(ArenaMaps.HalfX / Cell), nz = Mathf.FloorToInt(ArenaMaps.HalfZ / Cell);
            MinX = -nx * Cell; MinZ = -nz * Cell;
            W = nx * 2 + 1; H = nz * 2 + 1;
            blocked = new bool[W * H];
            float r = Wizard.BodyRadius + .06f;
            for (int z = 0; z < H; z++)
                for (int x = 0; x < W; x++)
                {
                    Vector3 c = CellCenter(x, z);
                    bool hit = false;
                    foreach (var col in Physics.OverlapCapsule(c + Vector3.up * (r + .12f), c + Vector3.up * 1.2f, r, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (!col || !col.enabled) continue;
                        if (col.GetComponentInParent<Wizard>() || col.GetComponentInParent<PracticeTarget>() || col.GetComponentInParent<IceWall>()) continue;
                        hit = true;
                        break;
                    }
                    blocked[z * W + x] = hit || Mathf.Abs(c.x) > ArenaMaps.HalfX - r || Mathf.Abs(c.z) > ArenaMaps.HalfZ - r;
                }
        }

        public static Vector3 CellCenter(int x, int z) => new Vector3(MinX + x * Cell, 0, MinZ + z * Cell);
        static int CellX(float x) => Mathf.Clamp(Mathf.RoundToInt((x - MinX) / Cell), 0, W - 1);
        static int CellZ(float z) => Mathf.Clamp(Mathf.RoundToInt((z - MinZ) / Cell), 0, H - 1);

        static bool WallAt(Vector3 p)
        {
            foreach (var wall in IceWall.Active)
                if (wall && wall.State == IceWall.Phase.Standing && wall.DistanceTo(p) < Wizard.BodyRadius + .12f) return true;
            return false;
        }

        static bool Free(int x, int z) => x >= 0 && z >= 0 && x < W && z < H && z * W + x < blocked.Length && !blocked[z * W + x] && !WallAt(CellCenter(x, z));

        /// <summary>¿Se puede estar en ese punto (sin obstáculos fijos ni muros de hielo)?</summary>
        public static bool Walkable(Vector3 p) => Free(CellX(p.x), CellZ(p.z));

        /// <summary>Casilla libre más cercana (búsqueda en espiral), por si el destino cae dentro de un obstáculo.</summary>
        static bool Nearest(ref int x, ref int z)
        {
            if (Free(x, z)) return true;
            for (int ring = 1; ring < 8; ring++)
                for (int dz = -ring; dz <= ring; dz++)
                    for (int dx = -ring; dx <= ring; dx++)
                    {
                        if (Mathf.Abs(dx) != ring && Mathf.Abs(dz) != ring) continue;
                        if (Free(x + dx, z + dz)) { x += dx; z += dz; return true; }
                    }
            return false;
        }

        static readonly int[] DX = { 1, -1, 0, 0, 1, 1, -1, -1 }, DZ = { 0, 0, 1, -1, 1, -1, 1, -1 };

        /// <summary>Camino de <paramref name="from"/> a <paramref name="to"/> (puntos en el suelo); vacío si no hay.</summary>
        public static List<Vector3> FindPath(Vector3 from, Vector3 to)
        {
            Searches++;
            var path = new List<Vector3>();
            int sx = CellX(from.x), sz = CellZ(from.z), tx = CellX(to.x), tz = CellZ(to.z);
            if (!Nearest(ref sx, ref sz) || !Nearest(ref tx, ref tz)) return path;
            int n = W * H, start = sz * W + sx, goal = tz * W + tx;
            var g = new float[n];
            var came = new int[n];
            var closed = new bool[n];
            for (int i = 0; i < n; i++) { g[i] = float.MaxValue; came[i] = -1; }
            g[start] = 0;
            var open = new List<int> { start };
            var f = new float[n];
            f[start] = Heuristic(sx, sz, tx, tz);
            while (open.Count > 0)
            {
                int best = 0;
                for (int i = 1; i < open.Count; i++) if (f[open[i]] < f[open[best]]) best = i;
                int cur = open[best];
                open.RemoveAt(best);
                if (cur == goal) break;
                if (closed[cur]) continue;
                closed[cur] = true;
                int cx = cur % W, cz = cur / W;
                for (int k = 0; k < 8; k++)
                {
                    int nx = cx + DX[k], nz = cz + DZ[k];
                    if (!Free(nx, nz)) continue;
                    if (k >= 4 && (!Free(cx + DX[k], cz) || !Free(cx, cz + DZ[k]))) continue; // sin cortar esquinas
                    int ni = nz * W + nx;
                    if (closed[ni]) continue;
                    float cost = g[cur] + (k >= 4 ? 1.4142f : 1);
                    if (cost >= g[ni]) continue;
                    g[ni] = cost;
                    came[ni] = cur;
                    f[ni] = cost + Heuristic(nx, nz, tx, tz);
                    open.Add(ni);
                }
            }
            if (came[goal] < 0 && goal != start) return path;
            for (int c = goal; c >= 0 && c != start; c = came[c]) path.Add(CellCenter(c % W, c / W));
            path.Reverse();
            return path;
        }

        static float Heuristic(int ax, int az, int bx, int bz)
        {
            int dx = Mathf.Abs(ax - bx), dz = Mathf.Abs(az - bz);
            return Mathf.Max(dx, dz) + .4142f * Mathf.Min(dx, dz);
        }

        /// <summary>¿Hay un obstáculo (fijo o muro de hielo) a la altura de la cintura en ese tramo recto?</summary>
        public static bool StraightBlocked(Vector3 from, Vector3 to)
        {
            Vector3 a = from + Vector3.up * .5f, d = to - from;
            d.y = 0;
            float len = d.magnitude;
            if (len < .05f) return false;
            foreach (var hit in Physics.SphereCastAll(a, Wizard.BodyRadius * .9f, d / len, len, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<Wizard>() || hit.collider.GetComponentInParent<PracticeTarget>()) continue;
                if (hit.distance <= 0 && hit.point == Vector3.zero) continue; // ya estaba dentro (suelo)
                return true;
            }
            return false;
        }
    }
}
