using System;
using UnityEngine;
using static LostDrive.Catalog;
using static UnityEngine.Mathf;

namespace LostDrive
{
    [Serializable]
    public sealed class SpiderUnit : Pos
    {
        public bool off, hasTarget;
        public float tx, tz, yaw, cycle, fill;
        public int bags;
    }

    [Serializable]
    public sealed class DroneUnit : Pos
    {
        public bool off;
        public float y, yaw, wait;
        public int target, section = -1, amount, delivered, earned;
        public string cargo;
        public bool Loaded => !string.IsNullOrEmpty(cargo);
    }

    public sealed partial class Game
    {
        public bool HasFleet => HasPlant || Has("robot");
        bool HasPlant => Has("spider") || Has("drone") || Has("digbot") || Has("stacker") || Has("radar") || Has("sortbot") || Has("piler");
        public float SpiderReach => 6 + 2 * Bonus("spider");
        public float DroneReach => 10 + 2 * Bonus("drone");
        public bool SpiderIdle => spiderRetry > 0 && !s.spider.hasTarget;
        public bool SpiderWalking { get; private set; }
        public bool DroneFlying { get; private set; }
        public const int BagLimit = 5;
        public const float BagVolume = 1.4f;
        public int WaitingBags { get; private set; }
        bool spiderDigging;
        float spiderRetry, droneRetry;

        void PrepareFleet()
        {
            s.digbot ??= new DigbotUnit();
            s.radar ??= new RadarUnit();
            s.stacker ??= new StackerUnit();
            digbotDigging = s.digbot.volume > 0;
            s.spider ??= new SpiderUnit();
            s.drone ??= new DroneUnit();
            s.sortbot ??= new HaulerUnit();
            s.piler ??= new HaulerUnit();
            PrepareZones();
            if (!HasPlant) { s.hasSite = false; return; }
            spiderDigging = s.spider.hasTarget && s.spider.cycle >= .8f;
            if (!s.hasSite || !InYard(s.site))
            {
                s.hasSite = false;
                Deploy(Has("drone") ? "drone" : Has("digbot")?"digbot":Has("stacker")?"stacker":Has("radar")?"radar":Has("spider")?"spider":Has("sortbot")?"sortbot":"piler");
            }
            CountBags();
        }

        public bool CanWorkAt(Pos at) => InYard(at) && !YardObstacles.Blocked(this,at.x,at.z,.6f);

        // Ignore inaccessible heaps when choosing a location or a digging direction.
        float WorkHeight(float x, float z) => OwnsLand(x,z) ? ground.Get(x,z) : 0;

        // Original group order, also used to seed a yard's first shared site.
        public bool SetWorkSite(Pos at)
        {
            if (!HasPlant || !CanWorkAt(at)) return false;
            s.zones.RemoveAll(z=>z.id!="robot");
            s.site=new Pos(at.x,at.z);
            s.hasSite=true;
            foreach(string id in ZoneUnits)
                if(id!="robot" && Has(id))PositionUnit(id,s.site);
            return true;
        }

        void Deploy(string id)
        {
            if (!s.hasSite)
            {
                // Start just outside the player's reach with a workable patch in range.
                var at = new Pos();
                float best = float.MinValue;
                var choice = new Pos(5, 2);
                // A purchase can happen while scouting an unowned plot.
                Pos origin = OwnsLand(p) ? p : new Pos(5, 2);
                for (int ring = 2; ring <= 6; ring += 2)
                for (int i = 0; i < 16; i++)
                {
                    at.x = origin.x + ring * Cos(i * PI / 8);
                    at.z = origin.z + ring * Sin(i * PI / 8);
                    if (!CanWorkAt(at)) continue;
                    float height = ground.Get(at.x, at.z);
                    float score = Min(1.2f, height) - ring * .12f;
                    if (id=="digbot") score = Min(2,WorkHeight(at.x + 4*Cos(i*PI/8), at.z + 4*Sin(i*PI/8))) - height - .12f*ring;
                    if (IsHauler(id)) score = -height - Abs(ring-4)*.25f;
                    if (score <= best) continue;
                    best = score;
                    choice.x = at.x; choice.z = at.z;
                }
                if (id == "digbot" || id == "stacker") choice = BeltSite() ?? choice;
                // Even a dense network must leave this pad clear.
                if (!SetWorkSite(choice)) SetWorkSite(pads[0]);
            }
            else
            {
                var partner=PartnerSite(id);
                if(partner!=null&&Pos.Dist(partner,s.site)>.01f)SetWorkSite(id,partner);
                else if((id=="stacker"||id=="digbot")&&partner==null&&BeltSite() is Pos near)
                    AssignSite(id,near,2,null);
                else PositionUnit(id,s.site);
            }
            if (id == "drone")
            {
                var at=WorkSite(id);
                s.drone.x = at.x;
                s.drone.z = at.z;
                s.drone.y = ground.Get(at.x,at.z) + 4;
            }
        }

        void CountBags()
        {
            WaitingBags = 0;
            var site=WorkSite("spider");
            float distance=WorkRadius("spider")+2;
            foreach (var b in s.items)
                if (b.fromSpider && b.id != s.held && Pos.Dist(site, b) <= distance && OwnsLand(b)) WaitingBags++;
        }

        void RunFleet(float dt)
        {
            if (!s.hasSite) return;
            if (Has("radar")) RunRadar(dt);
            if (Has("digbot")) RunDigbot(dt);
            if (Has("stacker")) RunStacker(dt);
            if (Has("spider")) RunSpider(dt);
            if (Has("drone")) RunDrone(dt);
            if (Has("sortbot")) RunHauler("sortbot",s.sortbot,dt);
            if (Has("piler")) RunHauler("piler",s.piler,dt);
        }

        bool SpiderPath(SpiderUnit a, float x, float z, float distance)
        {
            int steps = Max(1, CeilToInt(distance / .52f));
            for (int i = steps; i > 0; i--)
            {
                float t = i / (float)steps;
                if (YardObstacles.Blocked(this, Lerp(a.x, x, t), Lerp(a.z, z, t), .47f)) return false;
            }
            return true;
        }

        // Search only between bites, preferring thick material and short steps.
        // Work on the existing half-metre grid to pick up even isolated remnants.
        void FindDrillPoint(SpiderUnit a)
        {
            var site=WorkSite("spider");
            var pile=WorkSite("digbot");
            float reach = WorkRadius("spider"), best = float.NegativeInfinity;
            var find = RadarSignal;
            if (find != null && Pos.Dist(find, site) <= reach && SpiderPath(a, find.x, find.z, Pos.Dist(a, find)))
            {
                a.tx = find.x; a.tz = find.z;
                a.hasTarget = true;
                return;
            }
            const float step = Ground.Cell;
            bool avoidDigbot = Has("digbot") && !s.digbot.off;
            float x0 = Ceil((site.x - reach) / step) * step;
            float z0 = Ceil((site.z - reach) / step) * step;
            for (float x = x0; x <= site.x + reach; x += step)
            for (float z = z0; z <= site.z + reach; z += step)
            {
                float dx = x - site.x, dz = z - site.z;
                if (dx * dx + dz * dz > reach * reach) continue;
                float h = WorkHeight(x, z);
                if (h < .12f) continue;
                dx = x - a.x; dz = z - a.z;
                float distance = Sqrt(dx * dx + dz * dz);
                float score = Min(h, 1.8f) - .18f * distance;
                if (avoidDigbot)
                {
                    if (Abs(x-s.digbot.x)<1.35f && Abs(z-s.digbot.z)<1.35f) continue;
                    if (Abs(x-pile.x)<2 && Abs(z-pile.z)<2) score -= 3;
                }
                if (score <= best || !SpiderPath(a, x, z, distance)) continue;
                best = score;
                a.tx = x; a.tz = z;
                a.hasTarget = true;
            }
        }

        void RunSpider(float dt)
        {
            SpiderWalking = false;
            var a = s.spider;
            if (a.off) return;
            if (!a.hasTarget)
            {
                if ((spiderRetry -= dt) > 0) return;
                CountBags();
                spiderRetry = 1;
                if (WaitingBags >= BagLimit) return;
                FindDrillPoint(a);
                if (!a.hasTarget) return;
                spiderRetry = 0;
            }
            if (!DrawBattery(2,dt,.42f)) return;
            float dx = a.tx - a.x, dz = a.tz - a.z;
            float distance = Sqrt(dx * dx + dz * dz);
            float speed = 1 + .2f * Bonus("spider");
            if (distance > .02f)
            {
                float t = Min(1, dt * 2.6f * speed / distance);
                float x = a.x + dx * t, z = a.z + dz * t;
                if (YardObstacles.Blocked(this, x, z, .47f)) { a.hasTarget = false; return; }
                a.yaw = MoveTowardsAngle(a.yaw * Rad2Deg, Atan2(dx, dz) * Rad2Deg, dt * 330) * Deg2Rad;
                a.x = x; a.z = z;
                SpiderWalking = true;
                return;
            }
            // The last centimetres of a trip can still be on the far side
            // of a plot boundary. Drill and release bags at the chosen point.
            if (!OwnsLand(a.tx,a.tz)) { a.hasTarget = false; return; }
            a.x = a.tx; a.z = a.tz;
            float before = a.cycle;
            a.cycle += dt * speed / 4;
            if (before < .8f && a.cycle >= .8f && !YardObstacles.Blocked(this, a.x, a.z, .47f))
            {
                float mined = ground.Dig(a.x, a.z, 1.15f, .7f);
                s.volume += mined;
                a.fill += mined;
                if (mined > 0)
                {
                    spiderDigging = true;
                    dust?.Invoke(a, .94f);
                }
                // Keep fractional fill in the saved hopper. Empty ground cannot mint bags.
                if (a.fill >= BagVolume)
                {
                    float x = a.x + .85f * Cos(a.yaw), z = a.z - .85f * Sin(a.yaw);
                    if (!OwnsLand(x,z) || YardObstacles.Blocked(this, x, z, .42f)) { x = a.x; z = a.z; }
                    Piece bag = Add("bag", x, z, 0, a.yaw);
                    bag.fromSpider = true;
                    a.fill -= BagVolume;
                    a.bags++;
                    WaitingBags++;
                }
            }
            if (a.cycle >= 1) { a.cycle = 0; a.hasTarget = false; }
        }

        bool DroneCanTake(Piece item, Pos site, int weightLimit, float reach)
        {
            if (item == null || item.id == s.held || item.buried || item.kind == "disk" || item.kind == "clue" ||
                item.id == s.stacker.target || HaulerTargets(item.id) || Pos.Dist(item, site) > reach || Abs(item.vy) > .65f ||
                item.vx * item.vx + item.vz * item.vz > 1 || !OwnsLand(item) || ArmTargets(item.id)) return false;
            var size = sizes[item.kind];
            return size.weight <= weightLimit && size.price > 0 && !Conveyor.OverlapsAny(this, item, .05f);
        }

        void FindDroneTarget(DroneUnit d, Pos site, int weightLimit, float reach)
        {
            float best = float.PositiveInfinity;
            foreach (Piece item in s.items)
            {
                if (!DroneCanTake(item, site, weightLimit, reach)) continue;
                float score = Pos.Dist(d, item) - (item.fromSpider ? 25 : Min(6, sizes[item.kind].price * .3f));
                if (score >= best) continue;
                d.target = item.id;
                best = score;
            }
        }

        int DropSection(Pos at)
        {
            float best = Pos.Dist(bin, at);
            var position = new Vector2(at.x, at.z);
            int result = -1;
            int count = Conveyor.Count(this);
            var open = OpenRoutes(count);
            for (int i = 0; i < count; i++)
            {
                if (!open[i]) continue;
                float distance = (Conveyor.Input(this, i) - position).magnitude;
                if (distance < best) { best = distance; result = i; }
            }
            return result;
        }

        bool FlyTo(DroneUnit d, Vector2 goal, float height, float dt)
        {
            float dx = goal.x - d.x, dz = goal.y - d.z;
            float distance = Sqrt(dx * dx + dz * dz);
            float speed = 1 + .2f * Bonus("drone");
            float step = dt * speed * 6;
            if (distance > .02f)
            {
                float t = Min(1, step / distance);
                d.yaw = MoveTowardsAngle(d.yaw * Rad2Deg, Atan2(dx, dz) * Rad2Deg, dt * 320) * Deg2Rad;
                d.x += dx * t;
                d.z += dz * t;
            }
            // Look ahead up the slope. Approach the drop from above, then descend.
            float ahead = distance > 0 ? Min(1, 2 / distance) : 0;
            float floor = ground.Get(d.x, d.z);
            float next = ground.Get(d.x + dx * ahead, d.z + dz * ahead);
            float cruise = Max(floor, next) + 4.1f;
            float y = Lerp(height, cruise, Clamp01(distance / 3));
            d.y = Max(floor + 2.1f, MoveTowards(d.y, y, step));
            DroneFlying = distance > .05f || Abs(d.y - y) > .05f;
            return distance < .1f && Abs(d.y - height) < .13f;
        }

        void FleetPayment(int amount, bool fromDrone, Pos outlet = null)
        {
            if (fromDrone) s.drone.earned += amount;
            else s.stacker.earned += amount;
            notify?.Invoke("+" + Cash(amount), "fleetSale", outlet ?? bin);
        }

        void RunDrone(float dt)
        {
            DroneFlying = false;
            var d = s.drone;
            d.wait = Max(0, d.wait - dt);
            if (d.wait > 0) return;
            if (d.Loaded)
            {
                if (!DrawBattery(3,dt,.48f)) return;
                // A broken line or a moved intake must not strand a parcel in flight.
                int section = d.section;
                if (section >= 0 && (section >= Conveyor.Count(this) || !Conveyor.Connected(this, section)))
                    section = d.section = DropSection(d);
                var goal = section < 0 ? new Vector2(bin.x, bin.z) : Conveyor.Input(this, section);
                var baseAt = section < 0 ? bin : Conveyor.Position(this, section);
                float height = Max(ground.Get(goal.x, goal.y) + 2.15f,
                    ground.Get(baseAt.x, baseAt.z) + (section < 0 ? 3.6f : 3.05f + Conveyor.Elevation(this,section)));
                if (!FlyTo(d, goal, height, dt)) return;
                if (section >= 0)
                {
                    if (!IntakeFree(section)) return;
                    EnqueueLoad(new BeltLoad { section = section, kind = d.cargo, amount = d.amount,
                        count = 1, fromDrone = true });
                }
                else
                {
                    s.income += d.amount;
                    Recycle(1);
                    FleetPayment(d.amount, true);
                }
                d.delivered++;
                d.amount = 0; d.cargo = null;
                d.wait = .65f;
                return;
            }

            if (d.off) { d.target = 0; return; }
            var site = WorkSite("drone");
            float reach = WorkRadius("drone");
            int weightLimit = Bonus("drone") >= 2 ? 3 : 2;
            if (d.target == 0 && (droneRetry -= dt) <= 0)
            {
                FindDroneTarget(d, site, weightLimit, reach);
                droneRetry = .6f;
            }
            if (d.target == 0)
            {
                if (Pos.Dist(d,site) > .02f && !DrawBattery(3,dt,.32f)) return;
                if (PowerReady("drone")) FlyTo(d,new Vector2(site.x,site.z),ground.Get(site.x,site.z)+4,dt);
                return;
            }
            Piece item = ById(d.target);
            // The player, a belt or another collector may get there first.
            if (!DroneCanTake(item, site, weightLimit, reach)) { d.target = 0; return; }
            if (!DrawBattery(3,dt,.48f)) return;
            if (!FlyTo(d, new Vector2(item.x,item.z), Max(item.y, ground.Get(item.x, item.z)) + 2.2f, dt)) return;
            d.cargo = item.kind;
            d.amount = PiecePrice(item);
            d.target = 0;
            d.section = DropSection(d);
            d.wait = .24f;
            Remove(item);
        }
    }
}
