using System;
using UnityEngine;
using static LostDrive.Catalog;
using static UnityEngine.Mathf;

namespace LostDrive
{
    [Serializable]
    public sealed class StackerUnit : Pos
    {
        public bool off, scooping;
        public string cargo;
        public int target, delivered, earned, amount;
        public float yaw, wait, fill;
        public bool Loaded => !string.IsNullOrEmpty(cargo);
    }

    public sealed partial class Game
    {
        public float StackerReach => 12 + 2 * Bonus("stacker");
        public bool StackerMoving { get; private set; }
        public string StackerStatus { get; private set; } = "Ищет ленту";
        bool stackerDigging;
        float stackerRetry, dockRetry;
        int dockIndex = -1;
        string dockStatus;
        readonly Pos dock = new Pos();

        bool FreeRoute(Pos at, Pos to) => FreeRoute(at, new Vector2(to.x, to.z));

        bool FreeRoute(Pos at, Vector2 to)
        {
            float distance = (new Vector2(at.x, at.z) - to).magnitude;
            int steps = Max(1, CeilToInt(distance / .48f));
            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps;
                if (YardObstacles.Blocked(this, Lerp(at.x,to.x,t), Lerp(at.z,to.y,t), .36f)) return false;
            }
            return true;
        }

        void RefreshDock()
        {
            int section = FindDock(WorkSite("stacker"),dock);
            if (section >= 0 && section != dockIndex) dockStatus = "На ленту №" + (section+1);
            dockIndex = section;
            dockRetry = .4f;
        }

        public Pos StackerDock(Pos site)
        {
            var candidate=new Pos();
            return InYard(site) && FindDock(site,candidate)>=0 ? candidate : null;
        }

        int FindDock(Pos site,Pos destination)
        {
            float shortest = StackerReach;
            var position = new Vector2(site.x, site.z);
            int best = -1;
            int count = Conveyor.Count(this);
            var open = OpenRoutes(count);
            for (int i = 0; i < count; i++)
            {
                if (!open[i] || Conveyor.Raised(this,i)) continue;
                Pos center = Conveyor.Position(this, i);
                var end = Conveyor.Input(this, i);
                float d = (position - end).magnitude;
                if (d > shortest) continue;
                // Park outside the rails. Approach the input from the open side.
                float dx = (end.x-center.x)/1.95f, dz = (end.y-center.z)/1.95f;
                for (int k = 0; k < 3; k++)
                {
                    int side = k == 0 ? 0 : k == 1 ? 1 : -1;
                    float lead = k == 0 ? .98f : .24f;
                    var at = new Vector2(end.x+lead*dx+side*dz*1.25f, end.y+lead*dz-side*dx*1.25f);
                    if (!OwnsLand(at.x,at.y) || !FreeRoute(site, at)) continue;
                    shortest = d;
                    best = i;
                    destination.x = at.x;
                    destination.z = at.y;
                    break;
                }
            }
            return best;
        }

        bool StackerCanTake(Piece b, Pos site, float reach, int weightLimit)
        {
            if (b == null || b.buried || b.id == s.held || b.kind == "disk" || b.kind == "clue" ||
                b.id == s.drone.target || HaulerTargets(b.id) || Pos.Dist(b, site) > reach ||
                Abs(b.vy) > .6f || b.vx*b.vx+b.vz*b.vz > 1 || ArmTargets(b.id)) return false;
            return sizes[b.kind].weight <= weightLimit && OwnsLand(b) &&
                !Conveyor.OverlapsAny(this, b, .12f);
        }

        void FindStackerJob(StackerUnit r, Pos site, float reach, int weightLimit)
        {
            // Prefer the auto-excavator's raised pile before it reaches its limit.
            float height = ground.Get(site.x, site.z);
            if (height >= 1.35f) { r.scooping = true; return; }
            float nearest = float.PositiveInfinity;
            foreach (var b in s.items)
            {
                if (!StackerCanTake(b, site, reach, weightLimit)) continue;
                float d = Pos.Dist(r,b);
                if (d >= nearest || !FreeRoute(site, b)) continue;
                nearest = d;
                r.target = b.id;
            }
            // Give the excavator room to build a visible heap between trips.
            float minimum = Has("digbot") && !s.digbot.off && s.digbot.cycle > 0 && Pos.Dist(WorkSite("digbot"), site) < 1.3f ? 1.15f : .13f;
            r.scooping = r.target == 0 && height >= minimum;
        }

        bool Approach(StackerUnit r, Pos goal, float dt)
        {
            if (!FreeRoute(r, goal))
            {
                if (!FreeRoute(r,WorkSite("stacker")) || Pos.Dist(r,WorkSite("stacker"))<.1f)
                {
                    StackerStatus = "Проезд закрыт";
                    stackerRetry = .7f;
                    if (!r.Loaded) { r.target = 0; r.scooping = false; }
                    return false;
                }
                goal = WorkSite("stacker");
            }
            float dx = goal.x - r.x, dz = goal.z - r.z;
            float dist = Sqrt(dx*dx+dz*dz);
            if (dist <= .08f)
            {
                // A scoop centred just outside the plot would fail on every retry.
                r.x = goal.x; r.z = goal.z;
                return true;
            }
            float angle = Atan2(dx, dz) * Rad2Deg;
            r.yaw = MoveTowardsAngle(r.yaw * Rad2Deg, angle, dt*315) * Deg2Rad;
            if (Abs(DeltaAngle(r.yaw * Rad2Deg, angle)) > 24) return false;
            StackerMoving = true;
            float step = Min(1, 3.5f * (1 + .2f*Bonus("stacker")) * dt / dist);
            r.x += dx * step; r.z += dz * step;
            return false;
        }

        void RunStacker(float dt)
        {
            StackerMoving = false;
            var r = s.stacker;
            if (r.off && !r.Loaded) { r.target = 0; r.scooping = false; StackerStatus = "Выключен"; return; }
            if ((stackerRetry -= dt) > 0) return;
            if (r.wait > 0) { r.wait -= dt; return; }
            // Check occasionally en route and always revalidate at handoff.
            if ((dockRetry -= dt) <= 0 || (r.Loaded && Pos.Dist(r,dock) < .12f))
                RefreshDock();
            int section = dockIndex;
            if (section < 0)
            {
                StackerStatus = "Нет доступной ленты";
                stackerRetry = .6f;
                r.target = 0; r.scooping = false;
                return;
            }
            if (r.Loaded)
            {
                if (!DrawBattery(5,dt,.35f)) return;
                StackerStatus = dockStatus;
                if (!Approach(r, dock, dt)) return;
                if (!IntakeFree(section)) { StackerStatus = "Вход занят"; return; }
                EnqueueLoad(new BeltLoad { section=section, kind=r.cargo, amount=r.amount, count=1, fromStacker=true });
                r.cargo = null; r.amount = 0; r.delivered++; r.wait = .46f;
                StackerStatus = "Разгружает";
                return;
            }
            var site = WorkSite("stacker");
            float reach = WorkRadius("stacker");
            int weightLimit = Bonus("stacker") == 3 ? 3 : 2;
            if (!r.scooping && r.target == 0) FindStackerJob(r, site, reach, weightLimit);
            Piece item = r.target == 0 ? null : ById(r.target);
            if (!r.scooping && !StackerCanTake(item, site, reach, weightLimit))
            {
                r.target = 0;
                StackerStatus = "Ждёт мусор";
                stackerRetry = .5f;
                return;
            }
            if (!DrawBattery(5,dt,.35f)) return;
            StackerStatus = r.scooping ? "Едет к куче" : "Едет за ломом";
            if (!Approach(r, r.scooping ? site : item, dt)) return;
            if (r.scooping)
            {
                r.scooping = false;
                float volume = ground.Dig(r.x, r.z, 1.12f, .62f);
                s.volume += volume;
                stackerDigging = volume > 0;
                r.fill += volume;
                if (r.fill < 1) { stackerRetry = .8f; return; }
                r.cargo = "bag"; r.amount = 2; r.fill -= 1;
            }
            else
            {
                r.target = 0;
                r.cargo = item.kind; r.amount = PiecePrice(item);
                Remove(item);
            }
            r.wait = .62f;
            StackerStatus = "Поднимает груз";
        }
    }
}
