using System.Collections.Generic;
using UnityEngine;

namespace LostDrive
{
    // The simulation and saves use yard coordinates. Only GroundView mirrors z for Unity.
    public sealed partial class Ground
    {
        public const int MinX = -48, MinZ = -52, Width = 96, Depth = 80, Tile = 8;
        internal const int Columns = Width / Tile, Rows = Depth / Tile;
        public const float Cell = .5f;
        const int Nx = (int)(Width / Cell) + 1, Nz = (int)(Depth / Cell) + 1;
        const int TileCells = (int)(Tile / Cell);

        internal readonly int seed;
        internal readonly int[] tileVersions = new int[Columns * Rows];
        readonly float[] heights = new float[Nx * Nz];
        HashSet<int> unsettled = new HashSet<int>(), active = new HashSet<int>();
        float clock;
        public int revision;

        // Centre x,z, footprint radii, and peak height. The lower ridges link adjacent heaps.
        static readonly (float x, float z, float rx, float rz, float h)[] Heaps = {
            (11, -3, 8.8f, 10.8f, 6.55f), (13, 8, 8, 7, 4.5f), (23, -8, 13, 9, 4.8f),
            (36, 3, 10, 14, 7.9f), (24, 17, 11, 8, 5.4f), (43, 20, 10, 9, 6.4f),
            (12, -18, 10, 11, 7.3f), (29, -23, 14, 8, 5.3f), (39, -15, 10, 9, 5.7f),
            (-9, -15.5f, 12, 8.1f, 5.6f), (-22, -6, 10, 13, 7.4f), (-27, 8, 9, 7, 4.3f),
            (-40, 1, 10, 11, 5.8f), (-36, 20, 12, 11, 7.3f), (-36, -18, 12, 12, 7.6f),
            (-18, -23, 11, 10, 5.6f), (-7, -32, 8, 12, 5.1f), (-29, -38, 12, 11, 6.1f),
            (-43, -43, 8, 11, 4.4f), (-15, -47, 11, 9, 6.2f), (7, -36, 10, 12, 7.9f),
            (18, -45, 12, 9, 5.8f), (30, -37, 12, 14, 8.3f), (42, -42, 10, 12, 5.4f)
        };

        public Ground(int seed, float[] saved = null)
        {
            this.seed = seed;
            if (saved != null && saved.Length == heights.Length &&
                System.Array.TrueForAll(saved, v => v >= 0 && !float.IsInfinity(v)))
            {
                saved.CopyTo(heights, 0);
                return;
            }
            for (int j = 0; j < Nz; j++)
                for (int i = 0; i < Nx; i++)
                    heights[j * Nx + i] = Initial(MinX + i * Cell, MinZ + j * Cell);
        }

        public float[] Save() => (float[])heights.Clone();

        // Borrow only for the synchronous JsonUtility.ToJson call, just like
        // Game.s. Callers retaining a snapshot must continue to use Save().
        internal float[] HeightsForSerialization => heights;

        // The mesh builder walks exact grid nodes, including the last row and
        // column. Only samples between vertices need triangle interpolation.
        internal float GridHeight(int column, int row) => heights[row * Nx + column];

        internal static float RoadCentre(float z)
        {
            if (z >= 0) return -1.5f * z;
            return -1.48f * z / (1 + .035f * z * z) + .071f * z + 1.7f * Mathf.Sin(.35f * z);
        }

        float Initial(float x, float z)
        {
            float hub = Mathf.Max(Mathf.Max(-13 - x, x - 3), Mathf.Max(-8 - z, z - 12));
            float pads = Mathf.Max(Mathf.Max(-21 - x, x - 9), Mathf.Max(12 - z, z - 22));
            float road = Mathf.Abs(x - RoadCentre(z)) - (z > 0 ? 3 : 1.95f);
            float setback = Mathf.Min(Mathf.Min(hub, pads), road);
            if (setback <= 0) return 0;
            float h = 0;
            foreach (var heap in Heaps)
            {
                float dx = (x - heap.x) / heap.rx, dz = (z - heap.z) / heap.rz;
                float d2 = dx * dx + dz * dz;
                if (d2 < 1) h = Mathf.Max(h, heap.h * (1 - Mathf.Pow(d2, .65f)));
            }
            if (h <= 0) return 0;
            float k = seed % 139;
            float waves = .32f * Mathf.Cos(x * 1.16f + k) * Mathf.Sin(z * .95f + k)
                        + .2f * Mathf.Cos(z * 2.2f + x * 1.38f + k)
                        + .1f * Mathf.Sin(z * 12.3f + x * 7.25f + k);
            return Mathf.Min(h + waves * Mathf.Min(h, 1), setback * 1.12f);
        }

        // Interpolate on the two triangles of each cell, including the outermost edges.
        public float Get(float x, float z)
        {
            float u = Mathf.Clamp((x - MinX) / Cell, 0, Nx - 1);
            float v = Mathf.Clamp((z - MinZ) / Cell, 0, Nz - 1);
            int i = Mathf.Min(Nx - 2, (int)u), j = Mathf.Min(Nz - 2, (int)v);
            float a = u - i, b = v - j;
            int k = j * Nx + i;
            if (a + b <= 1)
                return heights[k] * (1 - a - b) + heights[k + 1] * a + heights[k + Nx] * b;
            return heights[k + Nx + 1] * (a + b - 1) + heights[k + Nx] * (1 - a) + heights[k + 1] * (1 - b);
        }

        // A sample on a seam affects both adjacent meshes. Keep the physics grid shared.
        void Invalidate(int k)
        {
            int i = k % Nx, j = k / Nx;
            int x1 = Mathf.Min(i / TileCells, Columns - 1), z1 = Mathf.Min(j / TileCells, Rows - 1);
            for (int z = (j - 1) / TileCells; z <= z1; z++)
                for (int x = (i - 1) / TileCells; x <= x1; x++)
                    tileVersions[z * Columns + x] = revision;
            unsettled.Add(k);
        }

        float Change(float x, float z, float radius, float power)
        {
            if (!(radius > 0) || float.IsInfinity(radius) || float.IsInfinity(power) || float.IsNaN(power)) return 0;
            float u = (x - MinX) / Cell, v = (z - MinZ) / Cell, r = radius / Cell;
            float changed = 0;
            int x0 = Mathf.Max(0, Mathf.CeilToInt(u - r)), x1 = Mathf.Min(Nx - 1, Mathf.FloorToInt(u + r));
            int z0 = Mathf.Max(0, Mathf.CeilToInt(v - r)), z1 = Mathf.Min(Nz - 1, Mathf.FloorToInt(v + r));
            for (int j = z0; j <= z1; j++)
            {
                for (int i = x0; i <= x1; i++)
                {
                    float dx = i - u, dz = j - v;
                    float weight = 1 - (dx * dx + dz * dz) / (r * r);
                    if (weight <= 0) continue;
                    int k = j * Nx + i;
                    float before = heights[k], after = Mathf.Max(0, before + weight * power);
                    if (before == after) continue;
                    // A shovel or arm has disturbed the pile. Keep its actual
                    // remaining material here on the next loader step.
                    if (bed.Count > 0 && bed.ContainsKey(k)) ReleaseBlade();
                    if (changed == 0) revision++;
                    heights[k] = after;
                    changed += Mathf.Abs(after - before);
                    Invalidate(k);
                }
            }
            // One metre of change on a half-metre grid represents 0.25 cubic metres.
            return changed * Cell * Cell;
        }

        public float Dig(float x, float z, float radius, float power) => Change(x, z, radius, -Mathf.Max(0, power));
        public void Dump(float x, float z, float radius, float power) => Change(x, z, radius, Mathf.Max(0, power));

        void Transfer(int a, int b, Game game)
        {
            float diff = heights[a] - heights[b];
            float excess = Mathf.Abs(diff) - Cell * 1.26f;
            if (excess < .009f) return;
            if (bed.Count > 0 && (bed.ContainsKey(a) || bed.ContainsKey(b))) return;
            int target = diff > 0 ? b : a;
            if (game != null && YardObstacles.Blocked(game, MinX + (target % Nx) * Cell,
                MinZ + (target / Nx) * Cell, HalfCell)) return;
            float flow = Mathf.Sign(diff) * Mathf.Min(.15f, excess * .32f);
            heights[a] -= flow;
            heights[b] += flow;
            if (unsettled.Count == 0) revision++;
            Invalidate(a);
            Invalidate(b);
        }

        // Relax only steep neighbours of recent edits. Each pair transfers volume once per tick.
        public void Step(float dt, Game game = null)
        {
            if (unsettled.Count == 0 || dt <= 0) return;
            clock += Mathf.Min(dt, .25f);
            while (clock >= .05f && unsettled.Count > 0)
            {
                clock -= .05f;
                (active, unsettled) = (unsettled, active);
                unsettled.Clear();
                foreach (int i in active)
                {
                    if (i % Nx > 0 && !active.Contains(i - 1)) Transfer(i, i - 1, game);
                    if (i % Nx < Nx - 1) Transfer(i, i + 1, game);
                    if (i >= Nx && !active.Contains(i - Nx)) Transfer(i, i - Nx, game);
                    if (i < heights.Length - Nx) Transfer(i, i + Nx, game);
                }
            }
            if (unsettled.Count == 0) clock = 0;
        }
    }
}
