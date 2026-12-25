using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static LostDrive.Catalog;

namespace LostDrive
{
    public static partial class Conveyor
    {
        public const int Price = 145, PriceStep = 15;
        public const float HalfWidth = .7f, HalfDepth = 2f;
        public const float Port = HalfDepth - .05f;
        // The opening runs across the deck, with the final 80 cm at each
        // end reserved for the support frame and the descending ramp.
        public const float Lift = 2.85f, Opening = 1.2f, DeckOffset = .94f;
        public static bool Raised(Game g, int index) => index == 0 ? g.s.conveyorRaised :
            index > 0 && index <= g.s.extensions.Count && g.s.extensions[index-1].raised;
        public static float Elevation(Game g, int index) => Raised(g,index) ? Lift : 0;
        const float BinReach = 3.65f, SectionReach = 2.6f;

        // The first outlet normally feeds the bin. If only independent lines
        // remain, the first of their built-in receivers occupies slot zero.
        public const int Local = -2;
        public static int Count(Game g) => g.Has("conveyor") && !g.s.baseStored ? 1 + g.s.extensions.Count : 0;
        // Removing hardware never rolls the price of the next paid purchase back.
        static int Owned(Game g) => Count(g) + g.s.spareBelts + g.s.spareLines + (g.s.baseStored ? 1 : 0);
        public static int LinePrice(Game g) => g.s.spareLines > 0 ? 0 : gear["conveyor"].price + PriceStep * Owned(g);
        static int SectionQuote(Game g, int ahead)
        {
            int stock = g.s.spareBelts + (g.s.baseStored ? 1 : 0);
            if (ahead < stock) return 0;
            return Price + PriceStep * Max(0,Owned(g)-1 + ahead-stock);
        }
        public static int NextPrice(Game g) => SectionQuote(g,0);
        public static int AfterNextPrice(Game g) => SectionQuote(g,1);
        public static bool CanExtend(Game g) => Count(g) > 0 && g.money >= NextPrice(g);

        public static int Receiver(Game g, int index, int parent = -1)
        {
            if (index <= 0) return index == 0 && g.s.baseLocal ? Local : -1;
            if (index > g.s.extensions.Count)
                return parent == Local || (parent >= 0 && parent < index) ? parent : index-1;
            int saved = g.s.extensions[index-1].receiver;
            if (saved == Local) return Local;
            return saved > 0 && saved <= index ? saved-1 : index-1;
        }

        public static bool HasFeeder(Game g, int section, int except=-1)
        {
            for(int i=section+1, n=Count(g); i<n; i++)
                if(i!=except && Receiver(g,i)==section) return true;
            return false;
        }

        // Saves originally hold octants 0..7. Reserve a disjoint range for
        // exact headings so old saves and callers passing wrapped steps still work.
        const int Fine = 1000;
        public static int NormalizeTurns(int turns) => turns >= Fine && turns < Fine+360 ? turns : turns & 7;
        public static int Turns(Game g, int index = 0) =>
            NormalizeTurns(index == 0 ? g.s.conveyorTurns : g.s.extensions[index - 1].turns);
        public static float Degrees(int turns) =>
            turns >= Fine && turns < Fine+360 ? turns-Fine : (turns & 7)*45;
        public static int Heading(float degrees)
        {
            int n = (RoundToInt(degrees)%360+360)%360;
            return n%45 == 0 ? n/45 : Fine+n;
        }
        public static int TurnBy(int turns,int steps) => Heading(Degrees(turns)+45*steps);

        // Local +x in yard coordinates. Rotate it a quarter turn to follow the arrows.
        const float Diagonal = .7071067812f;
        static readonly Vector2[] axes = {
            new Vector2(1, 0), new Vector2(Diagonal, Diagonal),
            new Vector2(0, 1), new Vector2(-Diagonal, Diagonal),
            new Vector2(-1, 0), new Vector2(-Diagonal, -Diagonal),
            new Vector2(0, -1), new Vector2(Diagonal, -Diagonal)
        };

        static Vector2 Center(Pos at) => new Vector2(at.x, at.z);
        static Vector2 Axis(int turns)
        {
            if (turns < Fine) return axes[turns & 7];
            float a = Degrees(turns)*Deg2Rad;
            return new Vector2(Cos(a),Sin(a));
        }
        static Vector2 Forward(int turns)
        {
            Vector2 across=Axis(turns);
            return new Vector2(-across.y,across.x);
        }
        // Yard x,z in a value type for fleet searches and moving drop targets.
        internal static Vector2 Input(Game g, int index) =>
            Center(Position(g, index)) - Port * Forward(Turns(g, index));
        static Vector2 Target(Game g, int receiver) =>
            receiver == -1 ? Center(bin) : Input(g, receiver);

        public static Pos End(Pos at, int turns, bool output)
        {
            var end = Center(at) + (output ? Port : -Port) * Forward(turns);
            return new Pos(end.x, end.y);
        }

        static bool Linked(int index, Vector2 output, Vector2 target)
        {
            float reach = index == 0 ? BinReach : SectionReach;
            return (output - target).sqrMagnitude <= reach * reach;
        }

        // Map and world previews may be editing the receiving section as well.
        public static bool Linked(int index, Pos output, Pos target) =>
            Linked(index, Center(output), Center(target));
        public static bool Linked(Game g, int index, Pos at, int turns, int parent = -1)
        {
            int receiver = Receiver(g,index,parent);
            return receiver == Local || Linked(index, Center(at) + Port * Forward(turns), Target(g, receiver));
        }

        // When moving a junction, every branch that feeds it must still reach
        // the new input. A disconnected sibling elsewhere is irrelevant.
        static bool BreaksFeeders(Game g, int index, Vector2 input)
        {
            for(int i=index+1, n=Count(g); i<n; i++)
            {
                if(Receiver(g,i)!=index) continue;
                Vector2 output=Center(Position(g,i))+Port*Forward(Turns(g,i));
                if(!Linked(i,output,input)) return true;
            }
            return false;
        }
        public static bool BreaksFeeders(Game g,int index,Pos at,int turns) =>
            BreaksFeeders(g,index,Center(at)-Port*Forward(turns));

        public static bool Connected(Game g, int index)
        {
            if (index < 0 || index >= Count(g)) return false;
            for (int i = index; i >= 0; i = Receiver(g,i))
                if (!Linked(g, i, Position(g, i), Turns(g, i))) return false;
            return true;
        }

        // An empty construction site can carry belts until the building is
        // bought. Use the same half-extents in both directions of the check.
        static readonly Dictionary<string,(float width,float depth)> buildingSites = new()
        {
            {"home",(1.3f,.5f)}, {"sorter",(1.2f,1.2f)}, {"crusher",(1.2f,1.2f)},
            {"house",(2.2f,1.7f)}, {"workshop",(2.2f,1.7f)}, {"fleet",(1.4f,3f)},
            {"solar",(1.95f,1.3f)}, {"charger",(1.1f,.85f)},
            {"fuelStation",(1.95f,1.35f)}, {"incinerator",(2.35f,1.65f)}
        };

        internal static (float width,float depth) SiteExtents(string id) => buildingSites[id];

        public static int BlockingSection(Game g,string id,int editing=-1,Pos draft=null,int turns=0,
            BeltSection[] group=null)
        {
            if (!buildingSites.TryGetValue(id,out var site)) return -1;
            for (int i=0,n=Count(g);i<n;i++)
            {
                // Preview the same line the player will commit, including its branches.
                var part=group?[i];
                var belt=part!=null ? new Footprint(part,part.turns) :
                    i==editing && draft!=null ? new Footprint(draft,turns) : new Footprint(Position(g,i),Turns(g,i));
                if (belt.Intersects(spots[id],site.width,site.depth)) return i;
            }
            return -1;
        }

        readonly struct Footprint
        {
            readonly Pos at;
            readonly float c, s, extentX, extentZ;

            public Footprint(Pos at, int turns)
            {
                this.at = at;
                var axis = Axis(turns);
                c = axis.x;
                s = axis.y;
                extentX = Abs(c) * HalfWidth + Abs(s) * HalfDepth;
                extentZ = Abs(s) * HalfWidth + Abs(c) * HalfDepth;
            }

            public bool InsideYard(Game g) => at != null && Abs(at.x) + extentX <= 46 &&
                at.z - extentZ >= g.North && at.z + extentZ <= 24;

            public bool Overlaps(Pos center, float radius)
            {
                float x = center.x - at.x, z = center.z - at.z;
                float dx = Max(0, Abs(c*x + s*z) - HalfWidth);
                float dz = Max(0, Abs(c*z - s*x) - HalfDepth);
                return dx * dx + dz * dz <= radius * radius;
            }

            public bool Blocks(Pos point, float radius, bool elevated)
            {
                // Match YardObstacles: tangent contact and the centre of a
                // raised bridge are walkable, including near rounded corners.
                float x=point.x-at.x, z=point.z-at.z;
                float along=Abs(c*z-s*x);
                float dx=Max(0,Abs(c*x+s*z)-HalfWidth);
                float dz=Max(0,along-HalfDepth);
                if(elevated)dz=Max(dz,Opening-along);
                radius-=.00001f;
                return dx*dx+dz*dz < radius*radius;
            }

            public bool Intersects(Pos building, float width, float depth) =>
                Intersects(building.x, building.z, width, depth);

            bool Intersects(float centerX, float centerZ, float width, float depth)
            {
                // Separating axes of the reserved rectangle and the rotated belt.
                float x = centerX - at.x, z = centerZ - at.z;
                return Abs(x) < extentX + width && Abs(z) < extentZ + depth &&
                    Abs(c*x + s*z) < HalfWidth + Abs(c)*width + Abs(s)*depth &&
                    Abs(c*z - s*x) < HalfDepth + Abs(s)*width + Abs(c)*depth;
            }

            public bool OnOwnedLand(Game g)
            {
                // A diagonal rail can clip a locked plot even with all four
                // corners in the two neighbouring plots.
                for (int id = 0; id < Game.Plots; id++)
                {
                    if (g.OwnsPlot(id)) continue;
                    var plot = Game.PlotBounds(id);
                    if (Intersects(plot.center.x, plot.center.y, plot.width*.5f, plot.height*.5f)) return false;
                }
                return true;
            }

            public bool Intersects(Footprint other)
            {
                // Project both rectangles onto all four rail axes. Permit end-to-end
                // contact, including the small rounding error on diagonal sections.
                float x = other.at.x - at.x, z = other.at.z - at.z;
                float cosine = Abs(c*other.c + s*other.s);
                float sine = Abs(c*other.s - s*other.c);
                float width = HalfWidth*(1 + cosine) + HalfDepth*sine - .0001f;
                float depth = HalfDepth*(1 + cosine) + HalfWidth*sine - .0001f;
                return Abs(c*x + s*z) < width && Abs(c*z - s*x) < depth &&
                    Abs(other.c*x + other.s*z) < width && Abs(other.c*z - other.s*x) < depth;
            }

            public string BuildingProblem(Game g)
            {
                if (Intersects(Game.Grocer, 2.85f, 2.18f) || Intersects(Game.Counter, 2, .85f) ||
                    Intersects(trailer, 3.25f, 1.9f) || Intersects(pc, .9f, .8f) ||
                    Intersects(Game.Bed, 1.12f, .54f) || Intersects(bin, 1.9f, 1.8f) ||
                    Intersects(YardObstacles.WestFence, 1, 1.4f) || Intersects(YardObstacles.EastFence, 1, 1.4f))
                    return "Мешает постройка";
                foreach (var site in buildingSites)
                    if (Intersects(spots[site.Key],site.Value.width,site.Value.depth) && g.Has(site.Key))
                        return "Мешает постройка · " + gear[site.Key].name;
                return null;
            }

            public bool Level(Ground ground)
            {
                float low = ground.Get(at.x, at.z), high = low;
                for (int ix = -2; ix <= 2; ix++)
                for (int iz = -4; iz <= 4; iz++)
                {
                    float u = ix * HalfWidth / 2, v = iz * HalfDepth / 4;
                    float h = ground.Get(at.x + c*u - s*v, at.z + s*u + c*v);
                    low = Min(low, h);
                    high = Max(high, h);
                    if (high - low > .5f) return false;
                }
                return true;
            }

            public bool BlocksTraffic()
            {
                // Three overlapping one-metre discs along the centreline cover both rails.
                var point = new Pos();
                for (int i = -1; i <= 1; i++)
                {
                    float v = i * 1.4f;
                    point.x = at.x - s*v;
                    point.z = at.z + c*v;
                    if (TruckRoute.Reserved(point, 1f)) return true;
                }
                return false;
            }
        }

        // Unity may deserialize an absent inline Pos as (0,0). Only trust an explicit placement.
        public static Pos Position(Game g, int index = 0)
        {
            if (index > 0) return g.s.extensions[index - 1];
            return g.s.hasConveyorPosition && new Footprint(g.s.conveyor, Turns(g)).InsideYard(g) ?
                g.s.conveyor : spots["conveyor"];
        }

        public static bool Overlaps(Pos at, Pos center, float radius, int turns = 0) =>
            new Footprint(at, turns).Overlaps(center, radius);

        public static bool OverlapsAny(Game g, Pos point, float radius) =>
            OverlappingSection(g,point,radius) >= 0;

        internal static int OverlappingSection(Game g, Pos point, float radius)
        {
            float reach = HalfWidth + HalfDepth + Abs(radius);
            for (int i = 0, n = Count(g); i < n; i++)
            {
                var at = Position(g, i);
                if (Abs(point.x - at.x) > reach || Abs(point.z - at.z) > reach) continue;
                if (Overlaps(at, point, radius, Turns(g, i))) return i;
            }
            return -1;
        }

        // The player cannot walk out of a construction preview. Warn before
        // placement, then let the normal collision solver step them aside.
        public static bool NeedsClearance(Game g, Pos at, int turns, bool raised, BeltSection[] group=null)
        {
            if (group!=null)
            {
                foreach (var part in group)
                    if (part!=null && NeedsClearance(g,part,part.turns,part.raised)) return true;
                return false;
            }
            if (at==null) return false;
            var belt=new Footprint(at,turns);
            return belt.Blocks(g.p,.37f,raised) || g.Has("cart") && !Vehicle(g.s.tool) &&
                belt.Blocks(g.motion.cart,.47f,raised);
        }

        // Resolve once against the final network, never a partially moved line.
        static void ClearDeck(Game g)
        {
            YardObstacles.Resolve(g,g.p);
            g.p.y=g.ground.Get(g.p.x,g.p.z);
            g.motion.Stop();
            g.motion.FollowCart(g,Vector2.zero);
        }

        public static string Problem(Game g, Pos at) => Problem(g, at, Turns(g));

        public static string Problem(Game g, Pos at, int turns, int index = 0, bool? raised = null, BeltSection[] group = null)
        {
            int count = Count(g);
            if (count == 0 && !g.Has("conveyor")) return "Сначала купи конвейер";
            if (index < 0 || index > count) return "Выбери секцию";
            var belt = new Footprint(at, turns);
            if (!belt.InsideYard(g)) return "Выбери место внутри ограды";
            if (!belt.OnOwnedLand(g)) return "Сначала купи участок на карте";
            for (int i = 0; i < count; i++)
            {
                if (i == index) continue;
                var moved = group?[i];
                Pos other = (Pos)moved ?? Position(g, i);
                if (Abs(other.x-at.x)>4.25f || Abs(other.z-at.z)>4.25f) continue;
                if (belt.Intersects(new Footprint(other, moved?.turns ?? Turns(g, i))))
                    return "Мешает секция №" + (i + 1);
            }
            if (belt.Overlaps(g.Saucer, Game.SaucerRadius)) return "Здесь лежит летающая тарелка";
            var building = belt.BuildingProblem(g);
            if (building != null) return building;
            var trip=g.s.foodTrip;
            if(trip.riding&&belt.Overlaps(trip.bike,.83f))return "Сейчас здесь едет курьер";
            foreach (var pad in pads)
                if (belt.Overlaps(pad, 3.5f)) return "Оставь место для разгрузки";
            if (g.s.hasTrip && g.s.trip.pad < 0 && !g.Tipped && belt.Overlaps(g.s.trip.site, 3.5f))
                return "Оставь место для разгрузки";
            if (!belt.Level(g.ground)) return "Выровняй площадку лопатой";
            if (belt.BlocksTraffic()) return "Здесь проезд грузовика";
            foreach (var piece in g.s.items)
            {
                if (piece.id == g.s.held) continue;
                float radius = sizes[piece.kind].radius;
                if (!belt.Overlaps(piece, radius)) continue;
                if (piece.buried && (piece.kind == "disk" || piece.kind == "clue" ||
                    g.ground.Get(piece.x, piece.z) - piece.y > radius * 1.6f)) continue;
                return "Убери мусор с площадки";
            }
            return null;
        }

        static float Snap(float coordinate) => Round(coordinate * 4) * .25f;

        public static Pos Suggest(Game g, Pos near) => Suggest(g, near, Turns(g));

        public static Pos Suggest(Game g, Pos near, int turns, int index = 0, bool? raised = null)
        {
            if (near == null || !g.Has("conveyor")) return null;
            var candidate = new Pos(Snap(near.x), Snap(near.z));
            // Prefer a spot beside the player for automatic suggestions.
            bool high=raised ?? Raised(g,index);
            bool Free() => !NeedsClearance(g,candidate,turns,high) && Problem(g,candidate,turns,index,high)==null;
            if (Free()) return candidate;
            for (int ring = 1; ring <= 8; ring++)
            {
                float radius = ring * .75f;
                int count = 8 * ring;
                for (int i = 0; i < count; i++)
                {
                    float angle = 2 * PI * i / count;
                    candidate.x = Snap(near.x + radius * Cos(angle));
                    candidate.z = Snap(near.z + radius * Sin(angle));
                    if (Free()) return candidate;
                }
            }
            return null;
        }

        static Vector2 JointGap(Game g, int index, int receiver, Vector2 forward)
        {
            if (receiver < 0) return -forward * 2.5f;
            int previous = Turns(g, receiver);
            // If the straight input already has a feeder, bring a side
            // branch in perpendicular to the same port, clear of both rails.
            if (Abs(Vector2.Dot(forward,Axis(previous))) > .99f && HasFeeder(g,receiver,index))
                return -forward*(HalfWidth+.17f);
            return JointGap(previous,forward);
        }

        static Vector2 JointGap(int previous, Vector2 forward)
        {
            var ahead = Forward(previous);
            var right = Axis(previous);
            float along = Vector2.Dot(forward, ahead);
            float across = Vector2.Dot(forward, right);
            return along >= -.0001f ? -ahead * (.16f + HalfWidth * Abs(across))
                : right * ((across > 0 ? -1 : 1) * (.12f + HalfWidth * (1 - along)));
        }

        // Anchor the new output to the preceding input. Leave clearance for the
        // outside rail at bends, or turn back alongside the old belt at a hairpin.
        public static Pos Extend(Game g, int turns, int index = -1, int parent = -1, bool? raised = null)
        {
            if (index < 0) index = Count(g);
            // Rotating a preview must follow its chosen inlet, even before
            // Reconnect commits the change to an already installed section.
            int receiver = CanDock(g,index,parent) ? parent : Receiver(g,index,parent);
            if (receiver == Local) return index < Count(g) ? Position(g,index) : Suggest(g,g.p,turns,index,raised);
            var target = Target(g, receiver);
            var forward = Forward(turns);
            var gap = JointGap(g,index,receiver,forward);
            var anchor = target - Port * forward;
            var best = new Pos(anchor.x + gap.x, anchor.y + gap.y);
            var candidate = new Pos();
            int score = int.MaxValue;
            bool hasNext = HasFeeder(g,index);

            // When repairing a middle section, first try to reconnect both ends.
            // A transfer thrown backwards over the rails is a last resort.
            bool TryGap(Vector2 offset)
            {
                Vector2 at = anchor + offset;
                int penalty = Vector2.Dot(offset, forward) > .001f ? 1 : 0;
                if (hasNext && BreaksFeeders(g, index, at-Port*forward)) penalty += 2;
                if (penalty >= score) return false;
                candidate.x = at.x;
                candidate.z = at.y;
                if (Problem(g, candidate, turns, index, raised) != null) return false;
                best.x = at.x;
                best.z = at.y;
                score = penalty;
                return score == 0;
            }
            if (TryGap(gap)) return best;

            // A building or loose scrap may cover the ideal site. Search only
            // within transfer distance, never silently leave a gap in the line.
            float start = Atan2(gap.y, gap.x);
            float reach = index == 0 ? BinReach : SectionReach;
            for (float radius = index == 0 ? 2 : .25f; radius <= reach; radius += .25f)
                for (int i = 0; i < 32; i++)
                {
                    int step = (i & 1) == 0 ? i / 2 : -(i + 1) / 2;
                    float angle = start + step * (PI / 16);
                    if (TryGap(radius * new Vector2(Cos(angle), Sin(angle)))) return best;
                }
            return best;
        }

        // A stroke starts at a selected intake. The array shares the network's
        // indexing for rendering, but never contains live sections from the save.
        public sealed class Stroke
        {
            readonly Game g;
            readonly int start, installed;
            readonly BeltSection origin;
            BeltSection[] parts;
            public BeltSection[] Parts => parts;
            public int Count => parts.Length-installed;
            public int Price { get; private set; }
            public string Problem { get; private set; }

            public Stroke(Game g, int start)
            {
                this.g=g;
                this.start=start;
                installed=Conveyor.Count(g);
                parts=new BeltSection[installed];
                if (start<0 || start>=installed) return;
                var at=Position(g,start);
                origin=new BeltSection { x=at.x, z=at.z, turns=Turns(g,start), raised=Raised(g,start) };
            }

            bool Current()
            {
                if (origin!=null && installed==Conveyor.Count(g) &&
                    SamePose(g,start,origin,origin.turns,origin.raised))
                    return true;
                Problem="Выбери линию заново";
                return false;
            }

            static Vector2 Inlet(BeltSection b) => Center(b)-Port*Forward(b.turns);

            string Obstacle(BeltSection b, int index)
            {
                var problem=Conveyor.Problem(g,b,b.turns,installed,b.raised);
                if (problem!=null) return problem;
                // Inserting into an existing gap would renumber the rest of
                // this draft. Only the explicit single-section tool does that.
                if (index==installed && GapAfter(g,start,b,b.turns)>=0)
                    return "Выбери секцию";
                var belt=new Footprint(b,b.turns);
                for (int i=installed;i<index;i++)
                    if (belt.Intersects(new Footprint(parts[i],parts[i].turns)))
                        return "Мешает секция №"+(i+1);
                return null;
            }

            bool Append(int turns, Vector2 seat)
            {
                int cost=SectionQuote(g,Count);
                if (Price+cost>g.money) { Problem="Не хватает "+Cash(Price+cost-g.money); return false; }
                int index=parts.Length;
                var section=new BeltSection { x=seat.x, z=seat.y, turns=turns, raised=origin.raised,
                    receiver=Count==0 ? start+1 : index };
                Problem=Obstacle(section,index);
                if (Problem!=null) return false;
                System.Array.Resize(ref parts,index+1);
                parts[index]=section;
                Price+=cost;
                return true;
            }

            public void Straight()
            {
                if (!Current()) return;
                var previous=Count==0 ? origin : parts[parts.Length-1];
                var forward=Forward(previous.turns);
                Append(previous.turns,Inlet(previous)+JointGap(previous.turns,forward)-Port*forward);
            }

            public void Trace(Pos cursor)
            {
                Problem=null;
                if (!Current()) return;
                var point=Center(cursor);
                var previous=origin;
                var inlet=Inlet(previous);
                // Retrace even across a dropped frame. A little hysteresis at
                // the middle of a deck keeps the preview steady under a finger.
                for (int i=installed;i<parts.Length;i++)
                {
                    previous=parts[i];
                    var next=Inlet(previous);
                    var step=next-inlet;
                    float t=Clamp01(Vector2.Dot(point-inlet,step)/step.sqrMagnitude);
                    if ((point-(inlet+t*step)).sqrMagnitude<1.5f*1.5f)
                    {
                        int keep=i+(t>.45f?1:0);
                        for (int j=keep;j<parts.Length;j++) Price-=SectionQuote(g,j-installed);
                        if (keep<parts.Length) System.Array.Resize(ref parts,keep);
                        return;
                    }
                    inlet=next;
                }

                // Consume as many full steps as the cursor covers. Every step
                // must bring the preview tip closer, including at right angles.
                while ((point-inlet).sqrMagnitude>HalfDepth*HalfDepth)
                {
                    var delta=point-inlet;
                    float heading=Atan2(delta.x,-delta.y)*Rad2Deg;
                    int bend=RoundToInt(DeltaAngle(Degrees(previous.turns),heading)/45);
                    if (Abs(bend)>2) return;
                    int turns=TurnBy(previous.turns,bend);
                    var forward=Forward(turns);
                    var gap=Count==0 ? JointGap(g,installed,start,forward) : JointGap(previous.turns,forward);
                    var seat=inlet+gap-Port*forward;
                    var next=seat-Port*forward;
                    var step=next-inlet;
                    if (Vector2.Dot(delta,step)<.54f*step.sqrMagnitude) return;
                    if (!Append(turns,seat)) return;
                    previous=parts[parts.Length-1];
                    inlet=next;
                }
            }

            public bool Apply()
            {
                if (Count==0 || !Current()) return false;
                // Simulation continues during the drag. Validate all sites,
                // joints and the entire quote before consuming any stock.
                var inlet=Inlet(origin);
                int cost=0;
                for (int i=installed;i<parts.Length;i++)
                {
                    var b=parts[i];
                    if (b==null || b.receiver!=(i==installed ? start+1 : i) ||
                        !Linked(i,Center(b)+Port*Forward(b.turns),inlet))
                    {
                        Problem="Выбери линию заново";
                        return false;
                    }
                    Problem=Obstacle(b,i);
                    if (Problem!=null) return false;
                    cost+=SectionQuote(g,i-installed);
                    inlet=Inlet(b);
                }
                if (cost!=Price) { Problem="Выбери линию заново"; return false; }
                if (cost>g.money) { Problem="Не хватает "+Cash(cost-g.money); return false; }
                // Sequential append only, so Move cannot insert
                // into a gap or renumber a section that is still to be added.
                for (int i=installed;i<parts.Length;i++)
                {
                    var b=parts[i];
                    if (!Move(g,b,b.turns,i,b.receiver-1,b.raised)) return false;
                }
                return true;
            }
        }

        public static bool Move(Game g, Pos at) => Move(g, at, Turns(g));

        public static bool Move(Game g, Pos at, int turns, int index = 0, int parent = -1, bool? raised = null)
        {
            int count = Count(g);
            if (index < 0 || index > count || parent < Local || parent >= index) return false;
            if (count == 0 && parent != -1) return false;
            // Moving a purchased section cannot silently convert or reparent it.
            if (index < count && parent != -1 && parent != Receiver(g,index)) return false;
            bool high = raised ?? Raised(g,index);
            if (Problem(g, at, turns, index, high) != null) return false;
            bool moving = index < count && !SamePose(g,index,at,turns,high);
            if (moving) g.ground.ReleaseBelt(Position(g,index));
            int arm = moving ? g.ArmAt(index) : -1;
            if (index == 0)
            {
                g.s.conveyor = new Pos(at.x, at.z);
                g.s.conveyorTurns = NormalizeTurns(turns);
                g.s.conveyorRaised = high;
                g.s.hasConveyorPosition = true;
                g.s.baseStored = false;
                g.ResetBeltDock();
                if (count == 0 && g.ArmCount > 0) arm = 0;
                if (arm >= 0) g.SetArmMount(arm,0,true);
                if (NeedsClearance(g,at,turns,high)) ClearDeck(g);
                return true;
            }
            int receiver = Receiver(g,index,parent);
            var section = new BeltSection { x = at.x, z = at.z, turns = NormalizeTurns(turns), raised = high,
                hasOutlet = receiver == Local || HasOutlet(g,index),
                receiver = receiver == Local ? Local : receiver+1 };
            if (index == count)
            {
                int price = receiver == Local ? LinePrice(g) : NextPrice(g);
                if (g.money < price || !Linked(g,index,at,turns,receiver)) return false;
                int gap = GapAfter(g,receiver,at,turns);
                if (gap >= 0) FillGap(g,gap,section);
                else
                {
                    // Only the arm at this intake follows the new extension.
                    int intakeArm = receiver >= 0 ? g.ArmAt(receiver) : -1;
                    g.s.extensions.Add(section);
                    if (intakeArm >= 0) g.SetArmMount(intakeArm,index,true);
                }
                g.s.cost += price;
                if (price == 0)
                {
                    if (receiver == Local) g.s.spareLines--;
                    else g.s.spareBelts--;
                }
            }
            else
            {
                g.s.extensions[index - 1] = section;
                if (arm >= 0) g.SetArmMount(arm,index,true);
            }
            g.ResetBeltDock();
            if (NeedsClearance(g,at,turns,high)) ClearDeck(g);
            return true;
        }
    }
}
