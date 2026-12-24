using System;
using System.Collections.Generic;
using UnityEngine;
using static LostDrive.Catalog;

namespace LostDrive
{
    // The map uses yard x,z directly. North is decreasing z. The relief is redrawn
    // after terrain edits or a new lead, independently of the moving markers.
    public sealed class YardMap : IDisposable
    {
        const int PixelsPerMetre = 6, Across = 102, Width = Across * PixelsPerMetre;
        const float Left = -51, NorthMargin = 4.5f, Bottom = 30.5f;
        static readonly Color32 Ink = Rgb(0x372d30), Cream = Rgb(0xfff4d5), Teal = Rgb(0x136d65);
        static readonly Color32 PlayerGold = Rgb(0xffc238), Clue = Rgb(0xffe059), Blue = Rgb(0x2678c8);
        static readonly Color32 Red = Rgb(0xd7402c), Closed = Rgb(0x6e6358);
        static readonly Color32 Running = Rgb(0x35e1bc), Stalled = Rgb(0xffad3f);
        static readonly Color32[] Levels = {
            Rgb(0xaeb275), Rgb(0xdbc287), Rgb(0xd3ab69), Rgb(0xc79759), Rgb(0xbc854e),
            Rgb(0xad7142), Rgb(0x9b5f3a), Rgb(0x8c4f36), Rgb(0x74442f)
        };

        readonly Game game;
        readonly Pos truck = new Pos();
        readonly GUIStyle text = new GUIStyle {
            alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, clipping = TextClipping.Clip
        };
        readonly GUIContent content = new GUIContent();
        Texture2D relief, pointer, rangeDisc, plotCheck;
        readonly Texture2D[] unitIcons = new Texture2D[Game.ZoneUnits.Length];
        readonly Vector2[] pins = new Vector2[Game.ZoneUnits.Length];
        readonly Vector2[] sortPiles = new Vector2[3];
        readonly List<Rect> occupied = new List<Rect>(32);
        public string ClickedUnit { get; private set; }
        public bool ClickedGround => hit == null;
        Color32[] pixels;
        int revision = -1;
        float radius = -1;
        string hint;
        Rect frame;
        float scale;
        int north;
        float Top => north - NorthMargin;
        bool paint;
        Vector2 mouse;
        Pos hit;

        public YardMap(Game g) { game = g; }
        // A purchase preview extends the drawing and hit test only. All other
        // maps, including robot zones, stop at the current fence.
        int North(bool buying) => buying && game.VisiblePlots > Game.FirstExpansion
            ? Mathf.RoundToInt(Game.PlotBounds(game.VisiblePlots - 1).yMin) : game.North;
        public float Aspect(bool buying = false) => Across / (Bottom + NorthMargin - North(buying));

        PhraseBook phrases;
        public void SetPhrases(PhraseBook book)=>phrases=book;

        public void Dispose()
        {
            if (relief) UnityEngine.Object.Destroy(relief);
            if (pointer) UnityEngine.Object.Destroy(pointer);
            if (rangeDisc) UnityEngine.Object.Destroy(rangeDisc);
            pixels = null;
        }

        static Color32 Rgb(int hex) =>
            new Color32((byte)(hex >> 16), (byte)((hex >> 8) & 255), (byte)(hex & 255), 255);

        static byte Channel(float value) => (byte)Mathf.Clamp(value, 0, 255);

        void Bake()
        {
            // Cache only the terrain that exists. Previewing land for sale
            // doesn't rebuild the texture or sample beyond the active grid.
            int fence = game.North;
            int height = Mathf.RoundToInt((Bottom + NorthMargin - fence)*PixelsPerMetre);
            float nextRadius = game.s.found ? 0 : game.radius;
            if (revision == game.ground.revision && radius == nextRadius && relief && relief.height == height) return;
            revision = game.ground.revision;
            radius = nextRadius;
            hint = "Поиск · " + radius.ToString("0.#").Replace('.',',') + " м";
            Pos area = radius > 0 ? game.circle : null;
            if (!relief || relief.height != height)
            {
                if (relief) UnityEngine.Object.Destroy(relief);
                relief = new Texture2D(Width, height, TextureFormat.RGBA32, false) {
                    name = "Yard contours", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
                };
                pixels = new Color32[Width * height];
            }

            uint noise = 193;
            for (int j = 0; j < height; j++)
            {
                float z = fence - NorthMargin + j / (float)PixelsPerMetre;
                float road = Ground.RoadCentre(z);
                int index = (height - 1 - j) * Width;
                for (int i = 0; i < Width; i++)
                {
                    float x = Left + i / (float)PixelsPerMetre;
                    float h = game.ground.Get(x, z);
                    int level = h < .03f ? 0 : Mathf.Min(Levels.Length - 1, 1 + (int)h);
                    Color32 color = level == 0 && (Mathf.Abs(x - road) < (z > 0 ? 3f : 1.85f) || Ground.ShopLane(x,z)<=0)
                        ? Rgb(0xf2d8a1) : Levels[level];
                    float slope = h > 0 ? game.ground.Get(x - .33f, z - .33f) - h : 0;
                    noise = unchecked(noise * 1664525u + 1013904223u);
                    float tone = ((noise >> 24) - 128f) * .06f - slope * 55;
                    if (level > 0 && h - (int)h < .082f) tone -= 27;
                    if ((i - 6) % 60 == 0 || (j - 27 + fence*PixelsPerMetre) % 60 == 0) tone -= 16;
                    if (x < -46 || x > 46 || z < fence || z > 24)
                        tone -= (i + j) % 9 < 3 ? 53 : 37;
                    color = new Color32(Channel(color.r + tone), Channel(color.g + tone), Channel(color.b + tone), 255);
                    if (area != null)
                    {
                        float dx = x - area.x, dz = z - area.z;
                        float dist = Mathf.Sqrt(dx * dx + dz * dz);
                        float edge = Mathf.Abs(dist - radius);
                        if (dist < radius) color = Color32.Lerp(color, Clue, .19f + .3f * dist / radius);
                        if (edge < 1.6f) color = Color32.Lerp(color, Clue, 1 - edge / 1.6f);
                        if (edge < .54f) color = Cream;
                        if (edge < .34f && Mathf.Cos(Mathf.Atan2(dz, dx) * Mathf.Round(radius * 3)) > 0)
                            color = Rgb(0x993c1b);
                    }
                    pixels[index + i] = color;
                }
            }
            relief.SetPixels32(pixels);
            relief.Apply(false, false);
        }

        // Reuse one antialiased arrow for the compass, player and conveyors.
        Texture2D Arrow()
        {
            if (pointer) return pointer;
            pointer = new Texture2D(40, 40, TextureFormat.RGBA32, false) {
                name = "Map arrow", wrapMode = TextureWrapMode.Clamp
            };
            for (int j = 0; j < 40; j++)
                for (int i = 0; i < 40; i++)
                {
                    float x = Mathf.Abs(i - 19.5f);
                    float edge = Mathf.Min(18 - x - j * .48f, j - 9 + x * .48f);
                    pointer.SetPixel(i, j, new Color(1, 1, 1, Mathf.Clamp01(edge + .5f)));
                }
            pointer.Apply(false, true);
            return pointer;
        }

        Vector2 Point(Pos p) => new Vector2(frame.x + (p.x - Left) * scale, frame.y + (p.z - Top) * scale);
        Vector2 Local(float x, float y) => new Vector2(frame.x + x * scale / 4, frame.y + y * scale / 4);

        static Rect Box(Vector2 p, float w, float h) => new Rect(p.x - w * .5f, p.y - h * .5f, w, h);

        void Fill(Rect rect, Color32 color, float rounding = 0)
        {
            if (!paint) return;
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, rounding);
        }

        void Dot(Vector2 p, float r, Color32 color) => Fill(Box(p, 2 * r, 2 * r), color, r);

        // Keep the pivot in the same logical coordinates as pins and labels
        // even when the HUD is scaled for a narrow or rotated phone.
        static void RotateAt(float angle, Vector2 centre)
        {
            var origin = new Vector3(centre.x, centre.y, 0);
            GUI.matrix = GUI.matrix * Matrix4x4.TRS(origin, Quaternion.Euler(0, 0, angle), Vector3.one)
                * Matrix4x4.Translate(-origin);
        }

        void Line(Vector2 a, Vector2 b, float width, Color32 color)
        {
            if (!paint) return;
            Vector2 v = b - a;
            var matrix = GUI.matrix;
            RotateAt(Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg, a);
            Fill(new Rect(a.x, a.y - width * .5f, v.magnitude, width), color);
            GUI.matrix = matrix;
        }

        void Letter(Rect rect, string label, Color32 color)
        {
            if (!paint) return;
            text.normal.textColor = color;
            GUI.Label(rect, phrases.Get(label), text);
        }

        void Label(string label, Vector2 centre, Color32 bg, Color32 fg, Pos destination = null)
        {
            content.text = phrases.Get(label);
            float h = text.fontSize + 8;
            var rect = Box(centre, text.CalcSize(content).x + 12, h);
            occupied.Add(rect);
            if (destination != null && rect.Contains(mouse)) hit = destination;
            Fill(rect, Ink, 5);
            Fill(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, h - 2), bg, 4);
            Letter(rect, label, fg);
        }

        void Callout(Pos p, string name, float x, float y, Color32 color)
        {
            // Callout offsets use four units per metre in the original yard.
            // Keep a readable row spacing when the full map gets taller.
            Vector2 pin = Point(p);
            const float originalDepth = Bottom + NorthMargin - Game.OriginalNorth;
            var centre = new Vector2(frame.x + x*scale/4, frame.yMax - (originalDepth-y/4)*Mathf.Max(3,scale));
            Line(pin, centre, 2.8f, Ink);
            Line(pin, centre, 1, Cream);
            Dot(pin, scale + 1.6f, Ink);
            Dot(pin, scale, color.Equals(Ink) ? Cream : color);
            occupied.Add(Box(pin, 13, 13));
            if ((mouse - pin).sqrMagnitude < 49) hit = p;
            Label(name, centre, color, Cream, p);
        }

        // A small unlabelled saucer is a destination, independent of the disk
        // clues and of the scanner. Keep the tap target larger than the art.
        void SaucerPin()
        {
            var at=Point(game.Saucer);
            float r=Mathf.Clamp(2*scale,10,14);
            var dome=at-Vector2.up*(r*.31f);
            Dot(dome,r*.66f,Ink);
            Dot(dome,r*.48f,Running);
            Dot(dome-new Vector2(.14f*r,.15f*r),r*.16f,Cream);
            var rim=at+Vector2.up*(r*.22f);
            Fill(Box(rim,r*2.55f,r*.96f),Ink,r*.48f);
            Fill(Box(rim,r*2.21f,r*.62f),Rgb(0x9065e3),r*.31f);
            for(int i=-1;i<=1;i++) Dot(rim+Vector2.right*(i*r*.68f),r*.14f,Cream);
            occupied.Add(Box(at, r*2.55f, r*2));
            if((at-mouse).sqrMagnitude<400) hit=game.Saucer;
        }

        void Markers()
        {
            float r = Mathf.Max(7, 2.1f * scale);
            Vector2 player = Point(game.p);
            if (game.s.hasWaypoint && game.s.waypoint != null)
            {
                Vector2 goal = Point(game.s.waypoint);
                Vector2 from = player;
                void Trail(Vector2 to)
                {
                    int steps = Mathf.CeilToInt((from - to).magnitude / (2 * scale));
                    for (int i = 1; i < steps; i++) Dot(Vector2.Lerp(from, to, i / (float)steps), 1.5f, Ink);
                    from = to;
                }
                if (Pos.Dist(game.s.waypoint,Game.Counter)<.01f)
                {
                    var next=game.ShopDirection;
                    if (next==YardObstacles.Entrance) Trail(Point(next));
                    if (next!=Game.Counter) Trail(Point(Game.ShopTurn));
                }
                Trail(goal);
                occupied.Add(Box(goal, 2*r, 2*r));
                Dot(goal, r, Ink); Dot(goal, r - 1.5f, Cream); Dot(goal, r - 3, Red);
            }
            foreach (var item in game.s.items)
            {
                if (item.kind != "clue" || item.buried || !game.OwnsLand(item) || !game.Lit(item)) continue;
                var p = Point(item);
                occupied.Add(Box(p, 2*r, 2*r));
                Dot(p, r + 1, Ink); Dot(p, r, Clue);
                Letter(Box(p, 20, 24), "!", Ink);
                if ((p - mouse).sqrMagnitude < r * r) hit = item;
            }
            var t = game.s.foodTrip;
            if (t.riding)
            {
                var bike=Point(t.bike);
                Dot(bike,r+2,Ink); Dot(bike,r,Running);
            }
            var vehicle = TruckRoute.Sample(game);
            if (vehicle.visible)
            {
                truck.x = vehicle.x;
                truck.z = vehicle.z;
                var p = Point(truck);
                occupied.Add(Box(p, 2.6f*r, 2.6f*r));
                var original = GUI.matrix;
                if (paint) RotateAt(90 - vehicle.yaw * Mathf.Rad2Deg, p);
                Fill(Box(p, r * 2.6f, r * 1.7f), Ink, 3);
                Fill(Box(p, r * 2.6f - 2.5f, r * 1.7f - 2.5f), Blue, 2);
                Fill(Box(p + Vector2.right * r * .67f, .48f * r, .9f * r), Cream, 1);
                Dot(p + new Vector2(-.72f * r, .8f * r), .32f * r, Ink);
                Dot(p + new Vector2(.72f * r, .8f * r), .32f * r, Ink);
                if (paint) GUI.matrix = original;
                if ((p - mouse).sqrMagnitude < r * r) hit = truck;
            }
            occupied.Add(Box(player, 2*r+3, 2*r+3));
            Dot(player, r + 1.5f, Cream); Dot(player, r, Ink);
            if (!paint) return;
            var matrix = GUI.matrix;
            RotateAt(180 - game.p.yaw * Mathf.Rad2Deg, player);
            GUI.color = PlayerGold;
            GUI.DrawTexture(Box(player, r * 1.7f, r * 1.7f), Arrow());
            GUI.color = Color.white;
            GUI.matrix = matrix;
        }

        readonly List<(Vector2 from, Vector2 to, Color32 color)> beltStrokes =
            new List<(Vector2, Vector2, Color32)>();
        struct Route
        {
            public Pos input, output;
            public Vector3 centre, dir;
            public int receiver, feeders, turns;
            public bool linked, open, moving, raised;
        }
        Route[] routes=Array.Empty<Route>();

        Vector2 BeltPoint(Vector3 point) =>
            new Vector2(frame.x + (point.x - Left) * scale, frame.y + (-point.z - Top) * scale);

        void BeltSpan(Vector3 start, Vector3 direction, Vector3 end, Vector3 exit, Color32 color)
        {
            var a = BeltPoint(start);
            float cosine = Vector3.Dot(direction, exit);
            if (cosine > .9999f && Vector3.Dot((end - start).normalized, direction) > .9999f)
            {
                beltStrokes.Add((a, BeltPoint(end), color));
                return;
            }
            // The largest map fits a section into 22 pixels. Only sharp turns
            // need more than three short strokes to show the world trajectory.
            var bend = new BeltBend(start, direction, end, exit);
            int steps = cosine < -.5f ? 4 : 3;
            for (int i = 1; i <= steps; i++)
            {
                var b = BeltPoint(bend.Point(i / (float)steps, out _));
                beltStrokes.Add((a, b, color));
                a = b;
            }
        }

        void Conveyors(Pos preview, int previewTurns, bool valid, int index, int parent, bool raised,
                       BeltSection[] group, int reconnect, int outletIndex)
        {
            if (!paint) return;
            int count = Conveyor.Count(game);
            bool moving = preview != null;
            if (moving && index == count) count++;
            if (count == 0) return;

            // Resolve each route through its own downstream section. One broken
            // branch should not colour the rest of the network orange.
            if(routes.Length<count)routes=new Route[count*2];
            for(int i=0;i<count;i++)
            {
                var pose=new BeltPose(game,i,index,preview,previewTurns,raised,parent,group,reconnect,outletIndex);
                var at=pose.at;
                // A translated tree can extend beyond the yard. Keep the
                // invalid preview on the map without changing any positions.
                if (pose.moving && !valid)
                    at = new Pos(Mathf.Clamp(at.x,-46,46),Mathf.Clamp(at.z,game.North,24));
                ref var node=ref routes[i];
                node.moving=pose.moving;
                node.turns=pose.turns;
                node.raised=pose.raised;
                node.input=Conveyor.End(at,node.turns,false);
                node.output=Conveyor.End(at,node.turns,true);
                node.centre=at.At(0);
                node.dir=(node.output.At(0)-node.centre).normalized;
                node.receiver=pose.receiver;
                node.feeders=0;
            }
            for(int i=0;i<count;i++)
            {
                ref var node=ref routes[i];
                int target=node.receiver;
                node.linked=BeltPose.Linked(i,target,node.output,target<0?bin:routes[target].input) &&
                    (target<0 || valid || node.moving==routes[target].moving);
                node.open=node.linked && (!node.moving||valid) && (target<0 ||
                    (target>i?Conveyor.Connected(game,target):routes[target].open));
                if(node.linked && target>=0)routes[target].feeders++;
            }

            beltStrokes.Clear();
            float w = Mathf.Max(9, 2 * scale), h = 2 * Conveyor.HalfDepth * scale;
            Color32 selection=Running;
            for(int i=0;i<count;i++)
            {
                var node=routes[i];
                var color=node.moving&&!valid ? Red : !node.open ? Stalled :
                    node.moving&&group!=null ? Rgb(0x93ffe0) : Running;
                if(moving && i==index)selection=color;
                var centre=BeltPoint(node.centre);
                var from=Point(node.output);
                var to=node.receiver==Conveyor.Local?from:Point(node.receiver<0?bin:routes[node.receiver].input);
                if(node.linked && node.receiver>=0)
                {
                    var dst=routes[node.receiver];
                    if(dst.feeders>1)beltStrokes.Add((centre,to,color));
                    else BeltSpan(node.centre,node.dir,dst.centre,dst.dir,color);
                }
                else beltStrokes.Add((centre,Vector2.MoveTowards(from,centre,w/2),color));

                if(node.linked && node.receiver==-1)
                {
                    Line(from,to,5,Ink);
                    Line(from,to,2.5f,color);
                }
                else if(!node.linked)
                {
                    int dots=Mathf.Clamp(Mathf.RoundToInt((to-from).magnitude/8),1,20);
                    for(int j=0;j<dots;j++)
                    {
                        var p=Vector2.Lerp(from,to,(j+.5f)/dots);
                        Dot(p,2.6f,Ink);
                        Dot(p,1.55f,Stalled);
                    }
                }
                if(node.feeders!=1)
                    beltStrokes.Add((centre,Vector2.MoveTowards(Point(node.input),centre,node.feeders==0?w/2:0),color));
            }

            // Outline the entire route first so no dark seams cross the belt.
            var matrix = GUI.matrix;
            for (int pass = 0; pass < 2; pass++)
            {
                float width = pass == 0 ? w : w - 3;
                foreach (var stroke in beltStrokes)
                {
                    var v = stroke.to - stroke.from;
                    RotateAt(Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg, stroke.from);
                    Fill(Box(stroke.from + Vector2.right * (v.magnitude / 2), v.magnitude + width, width),
                        pass == 0 ? Ink : stroke.color, width / 2);
                    GUI.matrix = matrix;
                }
            }

            // Keep direction arrows legible at phone scale and flag the active section.
            for (int i = 0; i < count; ++i)
            {
                bool selected = moving && i == index;
                if(routes[i].feeders>1)
                {
                    var hub=Point(routes[i].input);
                    Dot(hub,w*.64f,Ink); Dot(hub,w*.44f,PlayerGold); Dot(hub,w*.2f,Ink);
                }
                var centre = BeltPoint(routes[i].centre);
                bool blocked = routes[i].moving && !valid;
                RotateAt(180 + Conveyor.Degrees(routes[i].turns), centre);
                if (selected)
                {
                    Fill(Box(centre, w + 4, h + 4), Cream, 4);
                    Fill(Box(centre, w, h), Ink, 3);
                    Fill(Box(centre, w - 3, h - 3), selection, 2);
                }
                if(routes[i].raised)
                {
                    // Two piers frame a clear lane across the direction of flow.
                    for(int side=-1;side<=1;side+=2)
                    {
                        var pier=centre+Vector2.up*side*Mathf.Max(5,1.32f*scale);
                        Fill(Box(pier,w+5,4.5f),Ink,1);
                        Fill(Box(pier,w+2,2.5f),Cream,1);
                    }
                }
                GUI.color = blocked ? Cream : Ink;
                GUI.DrawTexture(Box(centre, w - 2, Mathf.Min(w + 2, h - 2)), Arrow());
                GUI.color = Color.white;
                GUI.matrix = matrix;
                if(routes[i].receiver==Conveyor.Local)
                {
                    var end=Point(routes[i].output);
                    float r=Mathf.Max(7,w*.76f);
                    Dot(end,r,Ink); Dot(end,r-1,PlayerGold);
                    Letter(Box(end,r*2,r*2+4),"$",Ink);
                }
            }
        }

        public static Color32 ZoneColor(string id) => id switch {
            "digbot" => Rgb(0xff993c), "stacker" => Rgb(0x65bdff),
            "spider" => Rgb(0xffdc53), "drone" => Running,
            "radar" => Rgb(0xd3abff), "robot" => Rgb(0xff9082),
            "sortbot" => Rgb(0x42e8e4), "piler" => Rgb(0xffb43f), _ => Cream
        };

        public static Color32 PileColor(int group) => group==0 ? Running : group==1 ? Rgb(0x80bcff) : PlayerGold;

        // A single tinted sprite covers every radius. Clip its UVs to the map
        // so a large area at the yard edge never bleeds into the controls.
        void Range(Vector2 centre, float reach, Color32 color)
        {
            if (!paint || reach <= 0) return;
            if (!rangeDisc)
            {
                const int n = 160;
                rangeDisc = new Texture2D(n, n, TextureFormat.RGBA32, true) {
                    name = "Robot coverage", wrapMode = TextureWrapMode.Clamp
                };
                var rgba = new Color32[n*n];
                for (int y=0; y<n; y++)
                for (int x=0; x<n; x++)
                {
                    float dx = x + .5f - n/2, dy = y + .5f - n/2;
                    float d = Mathf.Sqrt(dx*dx+dy*dy);
                    byte light = d < 72 || d >= 74 && d < 78 ? (byte)255 : (byte)34;
                    byte alpha = d < 72 ? (byte)(51+d*.57f) : d < 80 ? (byte)255 : (byte)0;
                    rgba[y*n+x] = new Color32(light,light,light,alpha);
                }
                rangeDisc.SetPixels32(rgba);
                rangeDisc.Apply(true, true);
            }
            var rect = Box(centre, 2*reach, 2*reach);
            var crop = Rect.MinMaxRect(Mathf.Max(frame.x,rect.x), Mathf.Max(frame.y,rect.y),
                Mathf.Min(frame.xMax,rect.xMax), Mathf.Min(frame.yMax,rect.yMax));
            if (crop.width <= 0 || crop.height <= 0) return;
            var uv = new Rect((crop.x-rect.x)/rect.width,(rect.yMax-crop.yMax)/rect.height,
                crop.width/rect.width,crop.height/rect.height);
            GUI.color = color;
            GUI.DrawTextureWithTexCoords(crop,rangeDisc,uv);
            GUI.color = Color.white;
        }

        // Reserve the same rectangles on repaint and on click. Several machines can
        // share a legacy site; give each a separate pin and a line to its anchor.
        Vector2 PinLocation(Vector2 anchor, float r, bool selected)
        {
            Vector2 best = anchor;
            int minHits = int.MaxValue;
            for (int i=selected ? 1 : 0; i<=48; i++)
            {
                float a = (i-1)*Mathf.PI/8;
                float dist = i==0 ? 0 : (2*r+4)*(1+(i-1)/16);
                var q = anchor + new Vector2(Mathf.Sin(a), -Mathf.Cos(a))*dist;
                q.x = Mathf.Clamp(q.x, frame.x+r+1, frame.xMax-r-1);
                q.y = Mathf.Clamp(q.y, frame.y+r+1, frame.yMax-r-1);
                var rect = Box(q, 2*r+2, 2*r+2);
                int hits = 0;
                foreach (var other in occupied) if (other.Overlaps(rect)) hits++;
                if (hits >= minHits) continue;
                best = q;
                minHits = hits;
                if (hits == 0) break;
            }
            occupied.Add(Box(best, 2*r+2, 2*r+2));
            return best;
        }

        void Pin(int i, float r, Color32 color, bool selected)
        {
            if (!paint) return;
            var xy = pins[i];
            if (!unitIcons[i]) unitIcons[i] = Resources.Load<Texture2D>("Icons/"+Game.ZoneUnits[i]);
            Dot(xy, r, selected ? Cream : Ink);
            Dot(xy, r-1.5f, color);
            Dot(xy, r-3.4f, Rgb(0x10282c));
            if (unitIcons[i]) GUI.DrawTexture(Box(xy,1.29f*r,1.29f*r),unitIcons[i],ScaleMode.ScaleToFit);
        }

        void Machines(Pos site, bool valid, string unit, int zoneSize, Pos other = null)
        {
            bool plan = site!=null;
            if (plan && !paint) return;
            int active = plan ? Array.IndexOf(Game.ZoneUnits, unit) : -1;
            float r = Mathf.Clamp(scale*2.65f, 11, 14);
            if (plan) r -= 1;
            var color = valid ? ZoneColor(unit) : Rgb(0xff5651);
            bool sorting = valid && unit=="sortbot";
            Vector2 anchor = default;
            if (active >= 0)
            {
                anchor = Point(site);
                if(zoneSize>=0) Range(unit=="digbot" && other!=null ? Point(other) : anchor, game.ZoneRadius(unit,zoneSize)*scale, color);
                if (other != null)
                {
                    var dest = Point(other);
                    Line(anchor,dest,4,Ink); Line(anchor,dest,2,color);
                    Dot(dest,5,Ink); Dot(dest,3,color);
                    occupied.Add(Box(dest,10,10));
                }
                occupied.Add(Box(anchor,14,14));
                if (sorting)
                    for (int i=0; i<sortPiles.Length; i++)
                    {
                        sortPiles[i]=Point(Game.SortPile(site,i));
                        occupied.Add(Box(sortPiles[i],10,10));
                    }
                pins[active] = PinLocation(anchor,r+5,true);
                Line(anchor,pins[active],4,Ink); Line(anchor,pins[active],2,color);
            }

            float nearest = (r+4)*(r+4);
            for (int i=0; i<Game.ZoneUnits.Length; i++)
            {
                string id = Game.ZoneUnits[i];
                if (i==active || !game.Has(id)) continue;
                var at = plan ? game.WorkSite(id) : null;
                var origin = Point(at ?? game.UnitPosition(id));
                var q = pins[i] = PinLocation(origin,r,false);
                if ((origin-q).sqrMagnitude > r*r)
                {
                    Line(origin,q,3,Ink); Line(origin,q,1,ZoneColor(id));
                    Dot(origin,3,Ink); Dot(origin,2,ZoneColor(id));
                }
                if (paint || plan) continue;
                float delta = (mouse-q).sqrMagnitude;
                if (delta < nearest && (hit==null || ClickedUnit!=null || delta<=r*r))
                {
                    nearest = delta;
                    ClickedUnit = id;
                    hit = game.UnitPosition(id);
                }
            }
            for (int i=0; i<Game.ZoneUnits.Length; i++)
            {
                string id = Game.ZoneUnits[i];
                if (i!=active && game.Has(id)) Pin(i,r,ZoneColor(id),false);
            }
            if (active < 0) return;
            Pin(active,r+5,color,true);
            if (sorting)
            {
                float dot=Mathf.Clamp(scale,2.5f,4.5f);
                Dot(anchor,dot,Ink); Dot(anchor,dot*.63f,Cream);
                for (int i=0; i<sortPiles.Length; i++)
                {
                    Dot(sortPiles[i],dot+1,Ink);
                    Dot(sortPiles[i],dot,PileColor(i));
                }
                return;
            }
            float marker = valid && zoneSize>=0 ? Mathf.Clamp(game.ZoneRadius(unit,zoneSize)*scale*.40f,3,6) : 6;
            Dot(anchor,marker,Ink); Dot(anchor,marker*.70f,valid ? Cream : color);
            if (valid) Dot(anchor,marker*.33f,Ink);
            else
            {
                Line(anchor-new Vector2(4,4),anchor+new Vector2(4,4),2,Cream);
                Line(anchor-new Vector2(-4,4),anchor+new Vector2(-4,4),2,Cream);
            }
        }

        void PriceTag(Rect plot, int id, bool selected)
        {
            int size = text.fontSize;
            float room = plot.width - 8;
            string price = Cash(game.PlotPrice(id));
            // Northern strips have space for a name. On the narrow side
            // lots, keep the full price readable on a portrait phone.
            content.text = id >= Game.FirstExpansion ? phrases.Get(Game.PlotName(id))+"  ·  "+price : price;
            if (text.CalcSize(content).x + 8 > room) content.text = price.Replace(" ", "");
            while (text.fontSize > 9 && text.CalcSize(content).x + 4 > room) text.fontSize--;
            var tag = Box(plot.center, Mathf.Min(room,text.CalcSize(content).x + 10), text.fontSize + 8);
            bool ready = game.CanBuyPlot(id);
            if (selected) Fill(Box(plot.center,tag.width+4,tag.height+4), Cream, 7);
            Fill(tag, ready ? PlayerGold : Ink, 5);
            Letter(tag, content.text, ready ? Ink : PlayerGold);
            text.fontSize = size;
        }

        // Plot ownership changes independently of the terrain. Overlay it on
        // every map, keeping detailed pins out of the purchase view.
        void Land(int selected)
        {
            if (!paint) return;
            bool buying = selected >= 0;
            if (buying && !plotCheck) plotCheck = Resources.Load<Texture2D>("Icons/check");
            int count = game.VisiblePlots;
            for (int i = 0; i < count; i++)
            {
                bool owned = game.OwnsPlot(i);
                var plot = Game.PlotBounds(i);
                // Buying a distant plot moves the fence past any intervening
                // land. Keep those unowned gaps on the navigation map.
                if (plot.yMin < north || (!buying && owned)) continue;
                var r = new Rect(frame.x + (plot.x - Left)*scale, frame.y + (plot.y - Top)*scale,
                    plot.width*scale, plot.height*scale);
                var color = owned ? Running : PlayerGold;
                if (plot.yMin < game.North)
                {
                    Fill(r, Rgb(0x74532e));
                    if (plot.yMax == game.North)
                        for (float x = r.x; x + 2*scale < r.xMax; x += 4*scale)
                            Fill(new Rect(x, r.yMax-5, 2*scale, 2), PlayerGold);
                }
                else Fill(r, owned ? new Color32(5,111,95,55) : new Color32(245,168,32,83));
                float w = i == selected ? 3 : 1;
                var edge = i == selected ? Cream : color;
                Fill(new Rect(r.x, r.y, r.width, w), edge);
                Fill(new Rect(r.x, r.yMax-w, r.width, w), edge);
                Fill(new Rect(r.x, r.y, w, r.height), edge);
                Fill(new Rect(r.xMax-w, r.y, w, r.height), edge);
                if (!buying) continue;
                if (!owned)
                {
                    PriceTag(r, i, i == selected);
                    continue;
                }
                var at = r.center;
                float radius = Mathf.Min(Mathf.Clamp(scale*3, 11, 14), Mathf.Min(r.width,r.height)/2-4);
                if (i == selected) Dot(at, radius+4, Cream);
                Dot(at, radius+1, color);
                Dot(at, radius-1, Teal);
                GUI.DrawTexture(Box(at, radius*1.12f, radius*1.12f),plotCheck,ScaleMode.ScaleToFit);
            }
        }

        public Pos Draw(Rect rect, Font font, Pos preview = null, int previewTurns = 0, bool valid = true, int index = 0, Pos site = null, string unit = null, int parent = -1, int zoneSize = 2, Pos routeEnd = null, bool raised = false,
                        BeltSection[] group = null, int reconnect = -1, int outletIndex = -1, int selectedPlot = -1)
        {
            ClickedUnit = null;
            bool moving = preview != null;
            if (rect.width <= 0 || rect.height <= 0) return null;
            north = North(selectedPlot >= 0);
            float depth = Bottom - Top;
            scale = Mathf.Min(rect.width/Across,rect.height/depth);
            frame = Box(rect.center, Across*scale, depth*scale);
            mouse = Event.current.mousePosition;
            bool clicked = GUI.Button(frame, GUIContent.none, GUIStyle.none);
            paint = Event.current.type == EventType.Repaint;
            if (!paint && !clicked) return null;

            var old = GUI.color;
            GUI.color = Color.white;
            text.font = font;
            text.fontSize = Mathf.Clamp(Mathf.RoundToInt(frame.width / 30), 10, 16);
            hit = null;
            occupied.Clear();
            Bake();
            if (paint)
            {
                var terrain = frame;
                terrain.yMin += (game.North - north)*scale;
                if (terrain.yMin > frame.yMin)
                    Fill(new Rect(frame.x, frame.y, frame.width, terrain.yMin-frame.yMin), Ink);
                GUI.DrawTexture(terrain, relief);
            }
            Land(selectedPlot);
            if (selectedPlot >= 0)
            {
                GUI.color = old;
                return clicked ? Destination() : null;
            }
            float compass = Mathf.Max(3,scale);
            var arrow = new Vector2(frame.xMax-8.5f*compass,frame.y+7.5f*compass);
            occupied.Add(Box(arrow,10*compass,10*compass));
            Dot(arrow, compass*5, Ink);
            Letter(Box(arrow - Vector2.up * (2*compass), 28, 24), "С", Cream);
            if (paint) GUI.DrawTexture(Box(arrow + Vector2.up * (1.6f*compass),4*compass,4*compass),Arrow());
            var tick = new Vector2(frame.xMax-11.25f*compass,frame.y+19.75f*compass);
            Label("10 м",tick-Vector2.up*(4*compass),Ink,Cream);
            Line(tick-Vector2.right*(5*scale),tick+Vector2.right*(5*scale),3,Ink);
            for (int side=-1;side<=1;side+=2)
            {
                var end=tick+Vector2.right*(side*5*scale);
                Line(end-Vector2.up*compass,end+Vector2.up*(.75f*compass),2,Ink);
            }
            Conveyors(preview, previewTurns, valid, index, parent, raised, group, reconnect, outletIndex);
            if (site != null)
            {
                var player = Point(game.p);
                Dot(player, 5, Ink); Dot(player, 3, PlayerGold);
                occupied.Add(Box(player,12,12));
                Dot(Point(bin), 6, Ink);
                Letter(Box(Point(bin), 18, 18), "$", Cream);
                occupied.Add(Box(Point(bin),14,14));
                Machines(site,valid,unit,zoneSize,routeEnd);
                GUI.color = old;
                return clicked ? Destination() : null;
            }
            if (moving)
            {
                Callout(bin, "Приёмка", 106, 210, Ink);
                Dot(Point(game.p), 5, Ink); Dot(Point(game.p), 3, PlayerGold);
                GUI.color = old;
                return clicked ? Destination() : null;
            }
            // Shift callouts away from the last, narrow search circle. In particular
            // the western and southern heaps sit under the default label positions.
            Pos area = radius > 0 ? game.circle : null;
            bool west = area != null && area.x < -10 && area.z > -18 && area.z < 11;
            bool south = area != null && area.x > 10 && area.z > 8;
            if (area != null) Label(hint, Local(area.x < 0 ? 270 : 82, 26), Clue, Ink, area);
            bool narrow = scale < 3;
            float hub = west ? 53 : narrow ? 113 : 106;
            // Leave the shop pin visible when the waypoint and rider are on it.
            Callout(Game.Counter,"Продукты",96,312,Teal);
            Callout(Game.Bed, "Кровать", hub, 154, Ink);
            Callout(pc, west ? "База" : "Компьютер", hub, 182, Ink);
            Callout(bin, "Приёмка", hub, 210, Ink);
            Callout(gate, "Ворота", hub, 238, Ink);
            Callout(pads[0], padNames[0], south ? 234 : 300, south ? 243 : 259, Teal);
            Callout(pads[1], padNames[1], 78, 272, Teal);
            Callout(pads[2], padNames[2], south ? 178 : narrow ? 327 : 314, south ? 316 : 300, game.Has("lot") ? Teal : Closed);
            if(game.Has("charger")||game.Has("fuelStation"))
                Callout(Game.PowerYard,"Энергия",south?259:narrow?207:219,309,Teal);
            SaucerPin();
            Markers();
            var signal = game.RadarSignal;
            if (signal != null)
            {
                var mark = Point(signal);
                occupied.Add(Box(mark,24,24));
                Dot(mark, 12, Ink); Dot(mark, 10, Rgb(0xdac0ff));
                Letter(Box(mark,20,24), "?", Ink);
                if ((mouse-mark).sqrMagnitude < 190) hit = signal;
            }
            if (game.HasFleet || game.Has("robot")) Machines(null,true,null,zoneSize);
            GUI.color = old;
            return clicked ? Destination() : null;
        }

        Pos Destination()
        {
            float x = hit != null ? hit.x : (mouse.x - frame.x) / scale + Left;
            float z = hit != null ? hit.z : (mouse.y - frame.y) / scale + Top;
            return new Pos(Mathf.Clamp(x, -46, 46), Mathf.Clamp(z, north, 24));
        }
    }
}
