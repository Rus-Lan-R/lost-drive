using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class Ground
    {
        const float PileLimit = 10; // Above the tallest original heap.
        const float HalfCell = Cell * .5f;
        readonly List<(int index, float depth)> cuts = new List<(int, float)>(24);
        readonly List<(int index, float weight)> sites = new List<(int, float)>(96);

        // The mound is part of the actual terrain, including during a save.
        // Remember only the surface underneath it for the next forward step.
        readonly Dictionary<int, float> bed = new Dictionary<int, float>(96);
        float lastX, lastZ, movingHeight;
        public float BladeVolume => movingHeight * Cell * Cell;

        public void ReleaseBlade()
        {
            if (bed.Count == 0) return;
            foreach (int k in bed.Keys) unsettled.Add(k);
            bed.Clear();
            movingHeight = 0;
        }

        float UnderBlade(int k) => bed.TryGetValue(k, out float floor) ? floor : heights[k];

        public float PushBlade(Game g, float distance)
        {
            if (!(distance > 0) || float.IsInfinity(distance)) return 0;
            float fx = Sin(g.p.yaw), fz = Cos(g.p.yaw);
            float frontX = g.p.x + fx * Game.BladeFront, frontZ = g.p.z + fz * Game.BladeFront;
            float slipX = frontX - distance * fx - lastX, slipZ = frontZ - distance * fz - lastZ;
            if (slipX * slipX + slipZ * slipZ > .35f * .35f) ReleaseBlade();
            lastX = frontX;
            lastZ = frontZ;

            float fresh = Sweep(g, distance, frontX, frontZ, fx, fz);
            if (fresh + movingHeight <= 0) return 0;

            // Plan the whole landing first. If the existing mound can no longer
            // fit by a wall or a belt, leave it intact at the last valid spot.
            float radius = Min(2.45f, .95f + .32f * Sqrt((fresh + movingHeight) * Cell * Cell));
            float total = 0, open = 0, maxScale = float.MaxValue;
            float cx = frontX + fx * 1.12f, cz = frontZ + fz * 1.12f;
            sites.Clear();
            int x0 = CeilToInt((cx - radius - MinX) / Cell), x1 = FloorToInt((cx + radius - MinX) / Cell);
            int z0 = CeilToInt((cz - radius - StartZ) / Cell), z1 = FloorToInt((cz + radius - StartZ) / Cell);
            for (int j = z0; j <= z1; j++)
            for (int i = x0; i <= x1; i++)
            {
                float x = MinX + i * Cell, z = StartZ + j * Cell;
                float dx = x - cx, dz = z - cz;
                float weight = 1 - (dx * dx + dz * dz) / (radius * radius);
                float lead = (x - frontX) * fx + (z - frontZ) * fz;
                if (weight <= 0 || lead <= .4f) continue;
                // Fade out the back row as the blade passes to avoid a jump every half metre.
                weight *= weight * Clamp01((lead - .4f) / Cell);
                total += weight;
                int k = j * Nx + i;
                if (i < 0 || j < 0 || i >= Nx || j >= Nz || !Owned(k) ||
                    YardObstacles.Blocked(g, x, z, HalfCell) ||
                    YardObstacles.Blocked(g, (x + frontX) * .5f, (z + frontZ) * .5f, HalfCell)) continue;
                float room = Min(3.6f, PileLimit - UnderBlade(k));
                if (room <= 0) continue;
                sites.Add((k, weight));
                open += weight;
                maxScale = Min(maxScale, room / weight);
            }
            if (open <= 0 || open * maxScale < movingHeight)
            {
                ReleaseBlade();
                return 0;
            }

            float fraction = fresh > 0 ? Clamp01(Min(open / total, (open * maxScale - movingHeight) / fresh)) : 0;
            if (movingHeight == 0 && fraction <= 0) return 0;
            revision++;
            foreach (var cell in bed)
            {
                heights[cell.Key] = cell.Value;
                Invalidate(cell.Key);
            }
            bed.Clear();
            float moved = 0;
            foreach (var cut in cuts)
            {
                int k = cut.index;
                float before = heights[k];
                heights[k] = Max(0, before - cut.depth * fraction);
                moved += before - heights[k];
                Invalidate(k);
            }

            float scale = (movingHeight + moved) / open;
            movingHeight = 0;
            foreach (var site in sites)
            {
                int k = site.index;
                float floor = heights[k];
                bed.Add(k, floor);
                heights[k] += site.weight * scale;
                movingHeight += heights[k] - floor;
                Invalidate(k);
            }
            // Count only new cuts. Rolling the same heap over bare soil earns nothing.
            return moved * Cell * Cell;
        }

        float Sweep(Game g, float distance, float frontX, float frontZ, float fx, float fz)
        {
            cuts.Clear();
            float width = g.BladeWidth, depth = g.BladeDepth;
            float rx = Abs(fx) * (distance + HalfCell) + Abs(fz) * (width + HalfCell);
            float rz = Abs(fz) * (distance + HalfCell) + Abs(fx) * (width + HalfCell);
            int x0 = Max(0, CeilToInt((frontX - rx - MinX) / Cell));
            int x1 = Min(Nx - 1, FloorToInt((frontX + rx - MinX) / Cell));
            int z0 = Max(0, CeilToInt((frontZ - rz - StartZ) / Cell));
            int z1 = Min(Nz - 1, FloorToInt((frontZ + rz - StartZ) / Cell));
            float fresh = 0;
            for (int j = z0; j <= z1; j++)
            for (int i = x0; i <= x1; i++)
            {
                int k = j * Nx + i;
                float height = UnderBlade(k);
                if (height <= 0) continue;
                float x = MinX + i * Cell, z = StartZ + j * Cell;
                float dx = x - frontX, dz = z - frontZ;
                float forward = dx * fx + dz * fz, across = dx * fz - dz * fx;
                // Integrate just the part of this sample crossed since the last
                // position. A full pass cuts one blade depth at any frame rate.
                float swept = Min(0, forward + HalfCell) - Max(-distance, forward - HalfCell);
                float side = Clamp01((width + HalfCell - Abs(across)) / Cell);
                if (swept <= 0 || side <= 0 || !Owned(k) || YardObstacles.Blocked(g, x, z, HalfCell)) continue;
                float cut = Min(height, depth * side * swept / Cell);
                cuts.Add((k, cut));
                fresh += cut;
            }
            return fresh;
        }
    }
}
