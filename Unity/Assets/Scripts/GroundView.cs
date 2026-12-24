using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static LostDrive.Ground;

namespace LostDrive
{
    // Shared vertex-colour material. Keep the permanent landscape separate from the
    // eight-metre chunks which get re-meshed as the shovel and landslides move material.
    public sealed class GroundView : IDisposable
    {
        readonly Ground ground;
        readonly Transform root;
        readonly Material material;
        readonly List<Mesh> meshes = new List<Mesh>();
        Mesh[] tiles = Array.Empty<Mesh>();
        int[] versions = Array.Empty<int>();
        readonly List<Mesh> border = new List<Mesh>();
        int borderIndex;
        int revision = -1;

        static readonly int[] Rubble = {
            0x8b6f6a, 0x685260, 0x785753, 0x605363, 0x83625e, 0xcd8662, 0x785959, 0x6b6470,
            0xa0826c, 0xb87452, 0xc5aa92, 0x66616c, 0x907672, 0x777483, 0x655c6b, 0x946d61
        };
        static readonly int[] Scrap = {
            0xdf9e5b, 0xdcbc8c, 0xe2c284, 0xac6843, 0x7f5e49, 0xb89882, 0x676375, 0x3b454e,
            0x484358, 0x534558, 0x908e9d, 0x3f7394, 0x6c9faf, 0x587d7a, 0x609e96, 0x50819a,
            0xb5b8c4, 0xc5c8c8, 0xe4d9bd, 0xfce6b0, 0xe7a335, 0xe28c3f, 0xca5c42, 0xc75f4d,
            0x8e4242, 0xc36e41, 0xc68e69, 0xa28880, 0x696064, 0x444355, 0x746059, 0x9f5e50
        };
        static readonly int[] Boards = { 0xba7843, 0xdca15e, 0xdb9e64, 0xa46138, 0xb57d52, 0xd1a370 };
        static readonly int[] Dirt = { 0xd69765, 0xbf774e, 0xc58457, 0xf3b373, 0xe4ab76, 0xc37c52, 0xa96e50 };
        static readonly int[] Weeds = { 0x779139, 0x9aab38, 0xb5af3b, 0xd6c24f, 0x759349, 0xce9d41, 0x917934 };

        // Each cell has its own stream so excavating a neighbour never reshuffles the pile.
        struct Rng
        {
            uint n;
            public Rng(int seed) { n = unchecked((uint)seed); }
            public float Next()
            {
                n = unchecked(n * 1664525u + 1013904223u);
                return (n >> 8) * (1f / 16777216f);
            }
            public int Pick(int[] palette) => palette[(int)(Next() * palette.Length)];
        }

        public GroundView(Ground ground, Transform parent, Material material)
        {
            this.ground = ground;
            this.material = material;
            root = new GameObject("Yard terrain").transform;
            root.SetParent(parent, false);
            Refresh();
        }

        // Existing soil, tracks and editable meshes stay in place. Only create
        // the additional rows, then move the fence and the surrounding hills.
        void Grow()
        {
            int endZ = MinZ + Depth - tiles.Length / Columns * Tile;
            for (int z = ground.StartZ; z < endZ; z += Game.ExpansionDepth)
            {
                var stream = new Rng(unchecked(ground.seed + z*7919));
                for (int x = MinX; x < MinX + Width; x += 16)
                {
                    Soil(x,z,ref stream);
                    Commit(CreateMesh("Soil and verges", false, false), true);
                }
                Tracks(z,ref stream);
                Commit(CreateMesh("Tyre marks", false, false), true);
            }
            var r = new Rng(ground.seed);
            Border(ref r);
            int length = ground.tileVersions.Length, added = length - tiles.Length;
            var oldTiles = tiles;
            var oldVersions = versions;
            tiles = new Mesh[length];
            versions = new int[length];
            oldTiles.CopyTo(tiles,added);
            oldVersions.CopyTo(versions,added);
            for (int i = 0; i < added; i++)
            {
                tiles[i] = CreateMesh("Scrap heap", true, true);
                versions[i] = -1;
            }
            // Remove the former vertical edge from the first row of old tiles.
            for (int i=added; i<Mathf.Min(added+Columns,length); i++) versions[i]=-1;
        }

        public void Refresh()
        {
            if (revision == ground.revision) return;
            revision = ground.revision;
            if (tiles.Length != ground.tileVersions.Length) Grow();
            for (int i = 0; i < tiles.Length; i++)
            {
                if (versions[i] == ground.tileVersions[i]) continue;
                int x = MinX + i % Columns * Tile, z = ground.StartZ + i / Columns * Tile;
                Heap(x, z);
                Commit(tiles[i], false);
                versions[i] = ground.tileVersions[i];
            }
        }

        public void Dispose()
        {
            foreach (var mesh in meshes) UnityEngine.Object.Destroy(mesh);
            meshes.Clear();
            if (root) UnityEngine.Object.Destroy(root.gameObject);
        }

        Mesh CreateMesh(string name, bool dynamic, bool shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var mesh = new Mesh { name = name };
            if (dynamic) mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.receiveShadows = true;
            meshes.Add(mesh);
            return mesh;
        }

        // One reusable buffer for every mesh. Unshared face normals retain the torn-metal creases.
        readonly List<Vector3> points = new List<Vector3>(24576);
        readonly List<Color32> colors = new List<Color32>(24576);
        readonly List<int> indices = new List<int>(24576);

        void Commit(Mesh mesh, bool permanent)
        {
            mesh.Clear();
            if (points.Count == 0) return;
            if (points.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            if (permanent) mesh.UploadMeshData(true);
            points.Clear();
            colors.Clear();
            indices.Clear();
        }

        static Vector3 P(float x, float y, float z) => new Vector3(x, y, -z);
        static Color32 Tint(int rgb, float value = 1f)
        {
            return new Color32((byte)Mathf.Min(255f, (rgb >> 16 & 255) * value),
                (byte)Mathf.Min(255f, (rgb >> 8 & 255) * value),
                (byte)Mathf.Min(255f, (rgb & 255) * value), 255);
        }

        void Vertex(Vector3 p, Color32 color)
        {
            points.Add(p);
            colors.Add(color);
        }

        void Triangle(Vector3 a, Vector3 b, Vector3 c, Color32 color)
        {
            int i = points.Count;
            Vertex(a, color); Vertex(b, color); Vertex(c, color);
            indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
        }

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 color)
        {
            int i = points.Count;
            Vertex(a, color); Vertex(b, color); Vertex(c, color); Vertex(d, color);
            indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
            indices.Add(i); indices.Add(i + 2); indices.Add(i + 3);
        }

        void Plane(Vector3 p, Vector3 u, Vector3 v, Color32 color)
        {
            Quad(p - u - v, p + u - v, p + u + v, p - u + v, color);
        }

        void Box(Vector3 p, Quaternion rot, float w, float h, float d, Color32 color)
        {
            Vector3 x = rot * Vector3.right * (w * .5f), y = rot * Vector3.up * (h * .5f);
            Vector3 z = rot * Vector3.forward * (d * .5f);
            Plane(p + x, y, z, color); Plane(p - x, z, y, color);
            Plane(p + y, z, x, color); Plane(p - y, x, z, color);
            Plane(p + z, x, y, color); Plane(p - z, y, x, color);
        }

        void Flake(Vector3 p, Quaternion rot, float w, float h, float d, Color32 color)
        {
            Vector3 x = rot * Vector3.right * (w * .6f), y = rot * Vector3.up * (h * .6f);
            Vector3 z = rot * Vector3.forward * (d * .6f);
            Vector3 top = p + y + .27f * x + .26f * z, bottom = p - y - .27f * x + .26f * z;
            Vector3 a = p + x - .14f * y, b = p - z + .24f * x + .29f * y;
            Vector3 c = p - x + .14f * y, e = p + z - .24f * x + .29f * y;
            Triangle(top, a, b, color); Triangle(top, b, c, color);
            Triangle(top, c, e, color); Triangle(top, e, a, color);
            Triangle(bottom, b, a, color); Triangle(bottom, c, b, color);
            Triangle(bottom, e, c, color); Triangle(bottom, a, e, color);
        }

        // Fade shared vertices to the soil individually so the foot of a ridge
        // meets a swept patch without a square edge, including across tile seams.
        const float TraceDepth = .06f, RubbleDepth = .24f;
        static float HeapHeight(float h) => h >= TraceDepth * 2 ? h :
            h * Mathf.SmoothStep(0, 1, (h - TraceDepth) / TraceDepth);

        static Color32 HeapTint(Vector3 p, Color32 rubble) => p.y >= RubbleDepth ? rubble :
            Color32.Lerp(Earth(p.x, -p.z, 1), rubble, Mathf.SmoothStep(0, 1, p.y / RubbleDepth));

        void HeapFace(Vector3 a, Vector3 b, Vector3 peak, int color, ref Rng r)
        {
            if (r.Next() > .75f) color = r.Pick(Rubble);
            float shade = .86f + r.Next() * .12f;
            Color32 face = Tint(color, shade);
            Triangle(a, b, peak, face);
            if (a.y < RubbleDepth) colors[colors.Count - 3] = HeapTint(a, face);
            if (b.y < RubbleDepth) colors[colors.Count - 2] = HeapTint(b, face);
            colors[colors.Count - 1] = HeapTint(peak, Tint(color, shade * 1.1f));
        }

        // Survey stakes and dashed paint follow the surface between owned
        // and unowned cells. The road remains passable even at the boundary.
        void SurveyMark(Vector3 a,Vector3 b,int step)
        {
            var yellow = Tint(0xffc339);
            var black = Tint(0x302d32);
            if (step % 6 == 0 && Mathf.Abs(a.x-RoadCentre(-a.z)) > 3.5f)
            {
                Box(a+Vector3.up*.32f,Quaternion.identity,.13f,.78f,.13f,black);
                Box(a+Vector3.up*.64f,Quaternion.identity,.14f,.16f,.14f,yellow);
                Box(a+Vector3.up*.39f,Quaternion.identity,.14f,.08f,.14f,yellow);
            }
            var along = b-a;
            var across = Vector3.Cross(Vector3.up,along).normalized;
            var mid = (a+b)*.5f + Vector3.up*.105f;
            Plane(mid,along*.49f,across*.092f,black);
            if (step%3 != 0) Plane(mid+Vector3.up*.008f,along*.47f,across*.061f,yellow);
        }

        void Heap(int startX, int startZ)
        {
            var stream = new Rng(unchecked(ground.seed + startX * 91 + startZ * 43));
            for (float z = startZ; z < startZ + Tile; z += Cell)
            {
                int row = (int)((z - ground.StartZ) / Cell);
                for (float x = startX; x < startX + Tile; x += Cell)
                {
                    var r = new Rng((int)(stream.Next() * 16777216f));
                    int col = (int)((x - MinX) / Cell);
                    Vector3 a = P(x, ground.GridHeight(col, row), z);
                    Vector3 b = P(x + Cell, ground.GridHeight(col + 1, row), z);
                    Vector3 c = P(x + Cell, ground.GridHeight(col + 1, row + 1), z + Cell);
                    Vector3 d = P(x, ground.GridHeight(col, row + 1), z + Cell);
                    if (x>=-46 && x<46 && z>=ground.StartZ+2 && z<24)
                    {
                        bool owned = ground.Owned(x+Cell/2,z+Cell/2);
                        if (owned != ground.Owned(x-Cell/2,z+Cell/2)) SurveyMark(a,d,row);
                        if (owned != ground.Owned(x+Cell/2,z-Cell/2)) SurveyMark(a,b,col);
                    }
                    float h = (a.y + b.y + c.y + d.y) * .25f;
                    if (h <= 0) continue;
                    float cx = x + Cell * (.22f + r.Next() * .56f), cz = z + Cell * (.22f + r.Next() * .56f);
                    if (a.y <= TraceDepth && b.y <= TraceDepth && c.y <= TraceDepth && d.y <= TraceDepth)
                    {
                        // Only scattered scraps remain. Use the cell's own stream so they stay put.
                        if (h > .01f && r.Next() < h * 5)
                        {
                            float w = (.06f + .1f * r.Next()) * Mathf.Min(h * 35, 1);
                            Flake(P(cx, w * .1f, cz), Quaternion.Euler(0, r.Next() * 360, 10),
                                w, w * .38f, w * .7f, Tint(r.Pick(Rubble)));
                        }
                        continue;
                    }
                    a.y = HeapHeight(a.y); b.y = HeapHeight(b.y);
                    c.y = HeapHeight(c.y); d.y = HeapHeight(d.y);
                    float cy = ground.Get(cx, cz) + Mathf.Min(h, .16f) * (r.Next() - .22f);
                    Vector3 peak = P(cx, HeapHeight(cy), cz);
                    int baseColor = r.Pick(Rubble);
                    // Mirrored yard z makes +x followed by -Z the upward winding.
                    HeapFace(a, b, peak, baseColor, ref r); HeapFace(b, c, peak, baseColor, ref r);
                    HeapFace(c, d, peak, baseColor, ref r); HeapFace(d, a, peak, baseColor, ref r);
                    if (x == MinX) Quad(a, d, P(x, 0, z + Cell), P(x, 0, z), Tint(baseColor));
                    if (z == ground.StartZ) Quad(b, a, P(x, 0, z), P(x + Cell, 0, z), Tint(baseColor));
                    if (x + Cell == MinX + Width)
                        Quad(c, b, P(x + Cell, 0, z), P(x + Cell, 0, z + Cell), Tint(baseColor));
                    if (z + Cell == MinZ + Depth)
                        Quad(d, c, P(x + Cell, 0, z + Cell), P(x, 0, z + Cell), Tint(baseColor));

                    float size = Mathf.Min(h * 3, 1);
                    if (size < .09f) continue;
                    int n = r.Next() > .34f ? 2 : 1;
                    for (int j = 0; j < n; j++)
                    {
                        float px = x + r.Next() * Cell, pz = z + r.Next() * Cell;
                        float w = size * (j == 0 ? .38f + r.Next() * .54f : .18f + r.Next() * .34f);
                        Vector3 p = P(px, ground.Get(px, pz) + .033f * size, pz);
                        var rot = Quaternion.Euler(r.Next() * 143, r.Next() * 360, r.Next() * 103);
                        Flake(p, rot, w, w * (.26f + r.Next() * .61f), w * (.44f + r.Next() * .57f),
                            Tint(r.Pick(Scrap), .86f + r.Next() * .22f));
                    }
                    if (r.Next() > .51f) continue;
                    bool wood = r.Next() < .44f;
                    float length = size * (wood ? .6f + r.Next() * .92f : .34f + r.Next() * .48f);
                    float depth = size * (wood ? .085f + r.Next() * .18f : .22f + r.Next() * .29f);
                    var tilt = Quaternion.Euler(r.Next() * 132, r.Next() * 360, r.Next() * 55 - 28);
                    Box(peak + Vector3.up * (.038f * size), tilt, length, size * (.042f + r.Next() * .085f),
                        depth, Tint(r.Pick(wood ? Boards : Scrap), .91f + r.Next() * .14f));
                }
            }
        }

        static Color32 Earth(float x, float z, float variation)
        {
            float road = RoadCentre(z);
            float slope = RoadCentre(z + .5f) - RoadCentre(z - .5f);
            float distance = Mathf.Abs(x - road) / Mathf.Sqrt(1 + slope * slope);
            distance = Mathf.Min(distance, ShopLane(x,z) + 1.5f);
            float track = 1 - Mathf.SmoothStep(0, 1, (distance - 1.5f) / 5);
            float yard = Mathf.Clamp01(1 - ((x + 2) * (x + 2) + z * z) * .01f);
            return Color32.Lerp(Tint(0xb56e46, variation), Tint(0xe6a568, variation), Mathf.Max(track, yard));
        }

        void Soil(int startX, int startZ, ref Rng r)
        {
            for (int z = startZ; z < startZ + 16; z++)
            {
                for (int x = startX; x < startX + 16; x++)
                {
                    float shade = .955f + r.Next() * .09f;
                    int i = points.Count;
                    Vertex(P(x, -.005f, z), Earth(x, z, shade));
                    Vertex(P(x + 1, -.005f, z), Earth(x + 1, z, shade));
                    Vertex(P(x + 1, -.005f, z + 1), Earth(x + 1, z + 1, shade));
                    Vertex(P(x, -.005f, z + 1), Earth(x, z + 1, shade));
                    indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
                    indices.Add(i); indices.Add(i + 2); indices.Add(i + 3);
                    // Gravel flecks remain after an area has been fully excavated.
                    for (int j = 0; j < 4; j++)
                    {
                        float px = x + r.Next(), pz = z + r.Next();
                        float s = .038f + .12f * r.Next();
                        var tint = Earth(px, pz, r.Next() < .54f ? .84f : 1.13f);
                        Triangle(P(px - s, .001f, pz), P(px + s, .001f, pz - .04f),
                            P(px + s * .4f, .001f, pz + .06f), tint);
                    }
                    float sx = x + r.Next(), sz = z + r.Next();
                    if (ground.Get(sx, sz) > .06f) continue;
                    float verge = Mathf.Abs(sx - RoadCentre(sz));
                    float width = (.035f + r.Next() * .16f) * (verge < 2 ? .56f : 1);
                    Flake(P(sx, width * .1f, sz), Quaternion.Euler(0, r.Next() * 360, 8),
                        width, width * .47f, width * .77f, Tint(r.Pick(Dirt)));
                    if (verge < 2.6f || ShopLane(sx,sz)<.25f || r.Next() > .11f) continue;
                    int leaf = r.Pick(Weeds);
                    float height = .15f + r.Next() * .36f;
                    bool daisies = r.Next() > .58f;
                    for (int j = 0; j < 9; j++)
                    {
                        float h = height * (.4f + r.Next() * .69f);
                        Vector3 basePoint = P(sx + .43f * r.Next(), -.01f, sz + .43f * r.Next());
                        Vector3 tip = basePoint + new Vector3(r.Next() - .5f, 1, r.Next() - .5f) * h;
                        Vector3 u = Quaternion.Euler(0, r.Next() * 360, 0) * Vector3.right * .058f;
                        Vector3 v = Vector3.Cross(u, Vector3.up);
                        Color32 green = Tint(leaf, .85f + r.Next() * .33f);
                        Triangle(basePoint + u, basePoint - v, tip, green);
                        Triangle(basePoint - v, basePoint - u, tip, green);
                        Triangle(basePoint - u, basePoint + v, tip, green);
                        Triangle(basePoint + v, basePoint + u, tip, green);
                        if (!daisies || j >= 3) continue;
                        Flake(tip, Quaternion.identity, .14f, .052f, .14f, Tint(0xfffee0));
                        Flake(tip + Vector3.up * .026f, Quaternion.identity, .072f, .04f, .072f, Tint(0xffb92d));
                    }
                }
            }
        }

        // Walk the road by arc length so both sets of tyre impressions follow bends.
        void Tracks(int startZ,ref Rng r)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 last = Vector3.zero, across = Vector3.zero, tread = Vector3.zero;
                int steps = Game.ExpansionDepth * 10;
                for (int i = 0; i <= steps; i++)
                {
                    float z = startZ + i * .1f;
                    float dx = RoadCentre(z + .4f) - RoadCentre(z - .4f);
                    Vector3 tangent = P(dx, 0, .8f).normalized;
                    Vector3 right = Vector3.Cross(tangent, Vector3.up);
                    Vector3 p = P(RoadCentre(z), .006f, z) + right * (side * .96f);
                    if (i > 0)
                    {
                        Quad(last - across * .21f, last + across * .21f, p + right * .21f, p - right * .21f,
                            Earth(p.x, -p.z, .89f + r.Next() * .04f));
                    }
                    last = p;
                    across = right;
                    if ((tread - p).sqrMagnitude < .039f) continue;
                    tread = p;
                    Vector3 q = p + .005f * Vector3.up;
                    var shade = Earth(p.x, -p.z, .72f + .1f * r.Next());
                    Vector3 lip = tangent * .04f;
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        Vector3 end = q + right * (.16f * sign) - tangent * .075f;
                        Plane((q + end) * .5f, (end - q) * (.5f * sign), lip, shade);
                    }
                }
            }
        }

        Vector3 Ridge(float x, float z)
        {
            float edge = Mathf.Max(Mathf.Abs(x) - Width * .5f, Mathf.Max(ground.StartZ - z, z - (MinZ + Depth)));
            float h = Mathf.Clamp01((edge - 1) / 9) * (5 + 1.8f * Mathf.Sin(x * .28f + z * .19f)
                + 1.6f * Mathf.Cos(z * .5f - x * .22f) + 1.2f * Mathf.Sin(x * 2.14f + z * 1.3f));
            return P(x, h - .08f, z);
        }

        void BorderMesh(string name)
        {
            if (borderIndex==border.Count) border.Add(CreateMesh(name,false,true));
            Commit(border[borderIndex++],false);
        }

        void Border(ref Rng r)
        {
            borderIndex=0;
            int depth = MinZ + Depth - ground.StartZ;
            // Separate bounds let Unity cull each side from both camera and
            // shadow passes. Keep the seeded row order by deferring east faces.
            const int margin = 56;
            var east = new List<(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 first, Color32 second)>(
                (depth / 4) * (margin / 4));
            for (int z = ground.StartZ - margin; z < MinZ + Depth + margin; z += 4)
            {
                if (z == ground.StartZ || z == MinZ + Depth) BorderMesh("Hills");
                for (int x = MinX - margin; x < MinX + Width + margin; x += 4)
                {
                    if (x >= MinX && x < MinX + Width && z >= ground.StartZ && z < MinZ + Depth) continue;
                    Vector3 a = Ridge(x, z), b = Ridge(x + 4, z), c = Ridge(x + 4, z + 4), d = Ridge(x, z + 4);
                    int[] palette = Mathf.Min(a.y, c.y) < .1f ? Dirt : Rubble;
                    Color32 first = Tint(r.Pick(palette)), second = Tint(r.Pick(palette));
                    if (x >= MinX + Width && z >= ground.StartZ && z < MinZ + Depth)
                    {
                        east.Add((a, b, c, d, first, second));
                        continue;
                    }
                    Triangle(a, b, d, first);
                    Triangle(d, b, c, second);
                }
            }
            BorderMesh("Hills");
            foreach (var face in east)
            {
                Triangle(face.a, face.b, face.d, face.first);
                Triangle(face.d, face.b, face.c, face.second);
            }
            BorderMesh("Hills");
            for (int side = 0; side < 4; side++)
            {
                bool alongZ = side < 2;
                int dir = side % 2 == 0 ? -1 : 1;
                int extent = alongZ ? depth - 4 : Width - 2;
                int spans = Mathf.CeilToInt(extent / 3f);
                float stride = (float)extent / spans;
                for (int i = 0; i <= spans; i++)
                {
                    float t = -extent * .5f + i * stride;
                    float x = alongZ ? dir * 47 : t;
                    float z = alongZ ? t + 25 - extent * .5f : dir < 0 ? ground.StartZ + 1 : 25;
                    Box(P(x, .86f, z), Quaternion.identity, .17f, 1.95f, .17f, Tint(0x8c5937, .76f + r.Next() * .24f));
                    Box(P(x, 1.7f, z), Quaternion.identity, .178f, .19f, .178f, Tint(0xf3b42b));
                    if (i == spans) continue;
                    for (int j = 0; j < 3; j++)
                    {
                        Vector3 p = P(x + (alongZ ? 0 : stride * .5f), .35f + .55f * j, z + (alongZ ? stride * .5f : 0));
                        Box(p, Quaternion.identity, alongZ ? .036f : stride, .036f, alongZ ? stride : .036f, Tint(0x544644));
                    }
                }
                BorderMesh("Fence");
            }
        }
    }
}
