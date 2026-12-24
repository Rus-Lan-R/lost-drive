using System.Collections.Generic;
using UnityEngine;

namespace LostDrive
{
    // The simulation and saves use yard coordinates. Only GroundView mirrors z for Unity.
    public sealed partial class Ground
    {
        public const int MinX = -48, MinZ = -52, Width = 96, Depth = 80, Tile = 8;
        internal const int Columns = Width / Tile;
        public const float Cell = .5f;
        const int Nx = (int)(Width / Cell) + 1, BaseRows = (int)(Depth / Cell) + 1;
        const int ExtraRows = (int)(Game.ExpansionDepth / Cell);
        int Nz => heights.Length / Nx;
        internal int StartZ { get; private set; } = MinZ;
        internal int Rows => (Nz - 1) / TileCells;
        const int TileCells = (int)(Tile / Cell);

        internal readonly int seed;
        internal int[] tileVersions;
        float[] heights;
        HashSet<int> unsettled = new HashSet<int>(), active = new HashSet<int>();
        float clock;
        public int revision;
        internal State land;

        internal bool Owned(float x,float z) => land == null ||
            (z>=StartZ+2 && (land.ownedPlots & (1 << Game.PlotAt(x,z))) != 0);
        bool Owned(int k) => Owned(MinX + (k % Nx)*Cell,StartZ + (k / Nx)*Cell);

        // Refresh only the boundary markers. Buying a plot must not wake a
        // whole hillside, regrade the yard or change the saved heights.
        internal void OpenPlot(int id)
        {
            var r = Game.PlotBounds(id);
            revision++;
            for (int i=0;i<tileVersions.Length;i++)
            {
                float x = MinX + (i % Columns)*Tile, z = StartZ + (i / Columns)*Tile;
                if (x<=r.xMax && x+Tile>=r.xMin && z<=r.yMax && z+Tile>=r.yMin)
                    tileVersions[i] = revision;
            }
        }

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

        static int Bands(int length)
        {
            int extra = length - Nx * BaseRows;
            if (extra < 0 || extra % (Nx * ExtraRows) != 0) return -1;
            int count = extra / (Nx * ExtraRows);
            return count <= Game.Plots - Game.FirstExpansion ? count : -1;
        }

        // All original saves have the same size, including those without plot bits.
        // The farthest purchased strip sets the size, even with gaps in ownership.
        public static bool ValidSize(State state, int length)
        {
            int count = Bands(length);
            if (count == 0) return state.ownedPlots >= 0 && state.ownedPlots < (1 << Game.FirstExpansion);
            return count > 0 && state.found && (state.ownedPlots & Game.OriginalMask)==Game.OriginalMask &&
                (state.ownedPlots >> (Game.FirstExpansion + count - 1))==1;
        }

        public Ground(int seed, float[] saved = null)
        {
            this.seed = seed;
            if (saved != null)
            {
                if (Bands(saved.Length)<0) throw new System.ArgumentException("Invalid saved terrain");
                heights = (float[])saved.Clone();
            }
            else
            {
                heights = new float[Nx * BaseRows];
                for (int j = 0; j < BaseRows; j++)
                    for (int i = 0; i < Nx; i++)
                        heights[j * Nx + i] = Initial(MinX + i * Cell, MinZ + j * Cell);
            }
            StartZ = MinZ - (Nz - BaseRows) / ExtraRows * Game.ExpansionDepth;
            tileVersions = new int[Columns * Rows];
        }

        internal void ExtendNorth()
        {
            // Prepend rows. World coordinates, the common seam and every old
            // sample keep their values, including any moving loader mound.
            const int offset = Nx * ExtraRows;
            var previous = heights;
            heights = new float[previous.Length + offset];
            previous.CopyTo(heights,offset);
            StartZ -= Game.ExpansionDepth;
            var oldTiles = tileVersions;
            tileVersions = new int[Columns * Rows];
            oldTiles.CopyTo(tileVersions,tileVersions.Length-oldTiles.Length);
            active.Clear();
            foreach (int k in unsettled) active.Add(k + offset);
            (active, unsettled) = (unsettled, active);
            if (bed.Count > 0)
            {
                var oldBed = new Dictionary<int,float>(bed);
                bed.Clear();
                foreach (var pair in oldBed) bed.Add(pair.Key + offset,pair.Value);
            }

            // Stagger six seeded mounds around the same winding access road.
            var rng = new System.Random(unchecked(seed + StartZ * 7919));
            for (int hill=0;hill<6;hill++)
            {
                float cx = -38 + hill*15 + rng.Next(-3,4);
                float cz = StartZ + 10 + rng.Next(-2,3);
                float rx = rng.Next(8,14), rz = rng.Next(5,9), peak = rng.Next(42,83)*.1f;
                for (int j=0;j<ExtraRows;j++)
                {
                    float z=StartZ+j*Cell, dz=(z-cz)/rz, road=RoadCentre(z);
                    for (int i=0;i<Nx;i++)
                    {
                        float x=MinX+i*Cell, dx=(x-cx)/rx;
                        float d2=dx*dx+dz*dz;
                        if (d2>=1) continue;
                        float setback=Mathf.Min(Mathf.Abs(x-road)-2,Mathf.Min(z-StartZ-2,StartZ+Game.ExpansionDepth-z));
                        if (setback<=0) continue;
                        float h=Surface(x,z,peak*(1-Mathf.Pow(d2,.65f)),setback);
                        int k=j*Nx+i;
                        heights[k]=Mathf.Max(heights[k],h);
                    }
                }
            }
            // Continue a heap that was cut off at the old fence.
            for (int k=offset-1;k>=0;k--)
                heights[k]=Mathf.Max(heights[k],heights[k+Nx]-.55f);
        }

        public float[] Save() => (float[])heights.Clone();

        // Borrow only for the synchronous JsonUtility.ToJson call, just like
        // Game.s. Callers retaining a snapshot must continue to use Save().
        internal float[] HeightsForSerialization => heights;

        // The mesh builder walks exact grid nodes, including the last row and
        // column. Only samples between vertices need triangle interpolation.
        internal float GridHeight(int column, int row) => heights[row * Nx + column];

        internal bool ChangedSince(float x, float z, int previous)
        {
            if (previous == revision) return false;
            int i = Mathf.Clamp((int)((x-MinX)/Tile),0,Columns-1);
            int j = Mathf.Clamp((int)((z-StartZ)/Tile),0,Rows-1);
            return tileVersions[j*Columns+i] > previous;
        }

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
            return Surface(x,z,h,setback);
        }

        float Surface(float x,float z,float h,float setback)
        {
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
            float v = Mathf.Clamp((z - StartZ) / Cell, 0, Nz - 1);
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
            if (!Owned(x,z)) return 0;
            float u = (x - MinX) / Cell, v = (z - StartZ) / Cell, r = radius / Cell;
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
                    if (before == after || !Owned(k)) continue;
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

        const float MaxRise = Cell * 1.26f, MinExcess = .009f;
        int slideBudget;

        // Old saves contain the height field but no pending transfers. Restart
        // unstable cuts at plot edges without grading the rest of the map.
        internal void WakePlotEdges()
        {
            void CheckEdge(int a, int b)
            {
                if (Mathf.Abs(heights[a]-heights[b]) < MaxRise+MinExcess) return;
                if (Game.PlotAt(MinX+a%Nx*Cell,StartZ+a/Nx*Cell) ==
                    Game.PlotAt(MinX+b%Nx*Cell,StartZ+b/Nx*Cell)) return;
                unsettled.Add(a);
                unsettled.Add(b);
            }
            for (int j=0;j<Nz;j++)
            for (int i=0;i<Nx;i++)
            {
                int k=j*Nx+i;
                if (i>0) CheckEdge(k,k-1);
                if (j>0) CheckEdge(k,k-Nx);
            }
        }

        // When a supporting section leaves, resume settlement in its old
        // footprint even if no shovel has touched the slope since loading.
        internal void ReleaseBelt(Pos at)
        {
            int cx = Mathf.RoundToInt((at.x-MinX)/Cell), cz = Mathf.RoundToInt((at.z-StartZ)/Cell);
            int span = Mathf.CeilToInt((Conveyor.HalfDepth+Conveyor.HalfWidth+HalfCell)/Cell);
            for (int j=Mathf.Max(0,cz-span);j<=Mathf.Min(Nz-1,cz+span);j++)
            for (int i=Mathf.Max(0,cx-span);i<=Mathf.Min(Nx-1,cx+span);i++)
                unsettled.Add(j*Nx+i);
        }

        bool InsideFence(int k)
        {
            float z=StartZ+k/Nx*Cell;
            return Mathf.Abs(MinX+k%Nx*Cell)<=46 && z>=StartZ+2 && z<=24;
        }

        // Low rollers have a finite height. A high bank can spill over one
        // belt onto open ground, never into the belt bed or through buildings.
        readonly Pos spillPoint = new Pos();
        bool SpillOverBelt(Game game, int source, ref int target, ref float excess)
        {
            if (heights[source] <= Conveyor.DeckOffset+MaxRise || Conveyor.Count(game)==0) return false;
            int step = target-source;
            // The rail envelope is 1.9 m wide, up to 2.7 m on a diagonal.
            for (int n=0;n<=6;n++,target+=step)
            {
                if (!InsideFence(target) || bed.ContainsKey(target)) return false;
                spillPoint.x = MinX + target%Nx*Cell;
                spillPoint.z = StartZ + target/Nx*Cell;
                if (YardObstacles.Blocked(game,spillPoint.x,spillPoint.z,HalfCell,false)) return false;
                int section = Conveyor.OverlappingSection(game,spillPoint,HalfCell);
                if (section<0)
                {
                    if (n==0 || heights[target]>=heights[source]) return false;
                    // The falling stream rolls down the receiving bank. Stop
                    // at level ground, another obstacle or after 2.5 metres.
                    for (int run=0;run<5;run++)
                    {
                        int next = target+step;
                        if (!InsideFence(next) || bed.ContainsKey(next) ||
                            heights[next]+.14f>=heights[target] ||
                            YardObstacles.Blocked(game,MinX+next%Nx*Cell,StartZ+next/Nx*Cell,HalfCell)) break;
                        target = next;
                    }
                    excess = Mathf.Min(excess,heights[source]-heights[target]-MaxRise);
                    return excess>=MinExcess;
                }
                if (Conveyor.Raised(game,section)) return false;
                var at = Conveyor.Position(game,section);
                float deck = Get(at.x,at.z)+Conveyor.DeckOffset;
                excess = Mathf.Min(excess,heights[source]-deck-MaxRise);
                if (excess<MinExcess) return false;
            }
            return false;
        }

        void Transfer(int a, int b, Game game)
        {
            float diff = heights[a] - heights[b];
            float excess = Mathf.Abs(diff) - MaxRise;
            if (excess < MinExcess) return;
            // Ownership limits excavation and dumping. Gravity acts across
            // survey lines, including the neighbouring rows behind the cut.
            if (land != null && (!InsideFence(a) || !InsideFence(b))) return;
            if (bed.Count > 0 && (bed.ContainsKey(a) || bed.ContainsKey(b))) return;
            int source = diff > 0 ? a : b, target = diff > 0 ? b : a;
            if (game != null && YardObstacles.Blocked(game, MinX + (target % Nx) * Cell,
                StartZ + (target / Nx) * Cell, HalfCell) && !SpillOverBelt(game,source,ref target,ref excess)) return;
            float flow = Mathf.Min(.15f, excess * .32f);
            heights[source] -= flow;
            heights[target] += flow;
            if (unsettled.Count == 0) revision++;
            Invalidate(source);
            Invalidate(target);
            if (slideBudget > 0 && flow > .04f)
            {
                slideBudget--;
                game.slide(MinX+source%Nx*Cell, StartZ+source/Nx*Cell, heights[source],
                    (target%Nx-source%Nx)*Cell, (target/Nx-source/Nx)*Cell);
            }
        }

        // Relax only steep neighbours of recent edits. Each pair transfers volume once per tick.
        public void Step(float dt, Game game = null)
        {
            if (unsettled.Count == 0 || dt <= 0) return;
            clock += Mathf.Min(dt, .25f);
            while (clock >= .05f && unsettled.Count > 0)
            {
                clock -= .05f;
                slideBudget = game?.slide == null ? 0 : 6;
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
