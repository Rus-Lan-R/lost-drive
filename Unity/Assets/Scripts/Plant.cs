using System;
using static UnityEngine.Mathf;

namespace LostDrive
{
    [Serializable]
    public sealed class RadarUnit : Pos
    {
        public float cycle;
        public int signal;
        public bool off;
    }

    public sealed partial class Game
    {
        public float RadarReach => 10 + 3 * Bonus("radar");
        public int ScanTime => 8 - 2 * Bonus("radar");
        public Piece RadarSignal
        {
            get
            {
                if (s.radar.off || !PowerReady("radar") || s.radar.signal == 0) return null;
                var b = ById(s.radar.signal);
                return b != null && b.buried && (b.kind == "disk" || b.kind == "clue") && OwnsLand(b) ? b : null;
            }
        }

        void RunRadar(float dt)
        {
            var radar = s.radar;
            if (radar.off || !DrawBattery(6,dt,.14f)) return;
            radar.cycle += dt / ScanTime;
            if (radar.cycle < 1) return;
            radar.cycle -= 1;
            int previous = radar.signal;
            radar.signal = 0;
            var center=WorkSite("radar");
            float nearest = WorkRadius("radar");
            foreach (var b in s.items)
            {
                if (!b.buried || b.id == s.held || (b.kind != "disk" && b.kind != "clue")) continue;
                float distance = Pos.Dist(center,b);
                if (distance > nearest || !OwnsLand(b)) continue;
                radar.signal = b.id;
                nearest = distance;
            }
            if (radar.signal != 0 && radar.signal != previous)
                notify?.Invoke("Георадар нашёл сигнал. Открой карту", "find", null);
        }

        // A flat spot in front of the outer intake lets the shovel build a
        // pile while leaving room for the stacker to approach the rollers.
        public Pos BeltSite()
        {
            int count = Conveyor.Count(this);
            var open = OpenRoutes(count);
            for (int i = count - 1; i >= 0; i--)
            {
                if (!open[i] || Conveyor.Raised(this,i)) continue;
                var input = Conveyor.Input(this, i);
                var center = Conveyor.Position(this, i);
                float dx = (input.x - center.x) / 1.95f, dz = (input.y - center.z) / 1.95f;
                Pos result = null;
                float best = float.NegativeInfinity;
                for (int side = -2; side <= 2; side++)
                {
                    float angle = side * PI / 5;
                    float x = dx * Cos(angle) - dz * Sin(angle), z = dx * Sin(angle) + dz * Cos(angle);
                    var site = new Pos(input.x + 2.75f*x, input.y + 2.75f*z);
                    if (!CanWorkAt(site) || YardObstacles.Blocked(this, site.x, site.z, 1.3f)) continue;
                    float score = Min(2, WorkHeight(site.x + x * 3, site.z + z * 3)) -
                        ground.Get(site.x, site.z) - Abs(side) * .45f;
                    if (score > best) { best = score; result = site; }
                }
                if (result != null) return result;
            }
            return null;
        }

        // Choose a clear chassis position overlooking the richest material. The
        // centre remains reserved for the pile and the conveyor stays accessible.
        public Pos DigbotStation(Pos site)
        {
            var at = new Pos();
            ParkUnit(site,at,-.78f,true);
            return at;
        }

        void ParkUnit(Pos site, Pos unit, float start, bool excavator)
        {
            float best = float.NegativeInfinity;
            unit.x = site.x; unit.z = site.z;
            for (int i = 0; i < 16; i++)
            {
                float a = start + i * PI / 8;
                float dx = Cos(a), dz = Sin(a);
                float x = site.x + 2.65f * dx, z = site.z + 2.65f * dz;
                if (!OwnsLand(x,z) || YardObstacles.Blocked(this, x, z, .9f) ||
                    YardObstacles.Blocked(this, x - dx * 1.3f, z - dz * 1.3f, .45f)) continue;
                if (!excavator && Abs(s.digbot.x - x) < 2 && Abs(s.digbot.z - z) < 2) continue;
                float score = excavator ? Min(3, WorkHeight(x + 2.5f*dx, z + 2.5f*dz)) -
                    ground.Get(x,z) * .47f : -ground.Get(x, z);
                if (score <= best) continue;
                best = score;
                unit.x = x; unit.z = z;
            }
        }

        void PositionStacker(Pos at)
        {
            var r = s.stacker;
            r.target = 0;
            r.scooping = false;
            RefreshDock();
            r.x = dockIndex < 0 ? at.x : dock.x;
            r.z = dockIndex < 0 ? at.z : dock.z;
            stackerRetry = 0;
        }
    }
}
