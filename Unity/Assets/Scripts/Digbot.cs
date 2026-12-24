using System;
using static UnityEngine.Mathf;

namespace LostDrive
{
    [Serializable]
    public sealed class DigbotUnit : Pos
    {
        public bool off;
        public int loads;
        public float sx, sz, cycle, volume, moved;
    }

    public sealed partial class Game
    {
        const float ScoopAt = .32f, PourAt = .79f, StackHeight = 2.2f;
        public float DigbotReach => 4.5f + .6f * Bonus("digbot");
        bool digbotDigging;
        float digbotRetry;

        bool StackBlocked => YardObstacles.Blocked(this, WorkSite("digbot").x, WorkSite("digbot").z, .35f) ||
            YardObstacles.Blocked(this, s.digbot.x, s.digbot.z, .65f);
        bool StackFull => ground.Get(WorkSite("digbot").x, WorkSite("digbot").z) >= StackHeight;
        public string DigbotStatus
        {
            get
            {
                var d = s.digbot;
                if (d == null || !s.hasSite) return "Выбери участок";
                if (d.off) return "На паузе";
                if (StackBlocked) return "Место занято";
                if (d.volume > 0 && d.cycle < PourAt) return "Переносит мусор";
                if (StackFull) return "Куча полная";
                if (d.cycle >= PourAt) return "Выгружает";
                if (d.cycle > 0) return "Набирает ковш";
                return digbotRetry > 0 ? "Нет мусора рядом" : "Ищет мусор";
            }
        }

        void RelocateDigbot()
        {
            var d = s.digbot;
            digbotRetry = 0;
            d.sx = WorkSite("digbot").x;
            d.sz = WorkSite("digbot").z;
            // A loaded scoop is part of the saved mass, even while relocating.
            d.cycle = d.volume > 0 ? ScoopAt : 0;
        }

        // A belt can be moved or equipped after the excavator was parked.
        // Update only its own automatic order, never the shared yard anchor.
        Pos AimDigbot()
        {
            if (ArmCount == 0) return null;
            var zone = Assigned("digbot");
            var site = WorkSite("digbot");
            if (zone?.fixedPile == true || (Has("stacker") && Pos.Dist(site, WorkSite("stacker")) < .01f))
                return null;
            var landing = ArmLanding(s.digbot, out var intake);
            if (landing == null || Pos.Dist(landing, site) < .01f) return intake;
            var d = s.digbot;
            if (d.volume > 0)
            {
                // Swing from the previous landing to the new one with the
                // same cargo. Restart after the cut, so it cannot dig twice.
                d.sx = site.x;
                d.sz = site.z;
                d.cycle = ScoopAt;
            }
            StoreZone("digbot", landing, ZoneSize("digbot"));
            return intake;
        }

        float ScoopRadius(float x, float z, float reach, Pos intake)
        {
            var d = s.digbot;
            float dx = x - d.x, dz = z - d.z;
            float distance = Sqrt(dx * dx + dz * dz);
            if (distance > reach) return 0;
            var pile=WorkSite("digbot");
            float ux = x - pile.x, uz = z - pile.z;
            // Reserve the whole cutting footprint, not just the bucket centre.
            float radius = Min(1.1f, Min(distance - 1.1f, Sqrt(ux * ux + uz * uz) - 2.25f));
            if (intake != null)
            {
                // A cut must bring material closer to the intake.
                float ax = x - intake.x, az = z - intake.z;
                radius = Min(radius, Sqrt(ax * ax + az * az) - Pos.Dist(pile, intake));
            }
            return radius < .45f ? 0 : radius;
        }

        bool ClearSwing(float x, float z, float radius)
        {
            if (Abs(x) + radius > 46 || z - radius < North || z + radius > 24 ||
                DigReserved(x, z, radius) || YardObstacles.Blocked(this, x, z, radius + Ground.Cell * .5f)) return false;
            var d = s.digbot;
            float dx = x - d.x, dz = z - d.z;
            int steps = CeilToInt(Sqrt(dx * dx + dz * dz) / Ground.Cell);
            for (int i = 1; i < steps; i++)
            {
                float t = (float)i / steps;
                if (YardObstacles.Blocked(this, d.x + dx * t, d.z + dz * t, .22f)) return false;
            }
            return true;
        }

        bool FindScoop(DigbotUnit d, Pos intake)
        {
            float reach = WorkRadius("digbot"), best = 0;
            const float step = Ground.Cell;
            float x0 = Ceil((d.x - reach) / step) * step;
            float z0 = Ceil((d.z - reach) / step) * step;
            for (float x = x0; x <= d.x + reach; x += step)
            for (float z = z0; z <= d.z + reach; z += step)
            {
                float h = WorkHeight(x, z);
                if (h < .09f) continue;
                float radius = ScoopRadius(x, z, reach, intake);
                float score = Min(h, 1.5f) * radius * radius;
                if (score <= best || !ClearSwing(x, z, radius)) continue;
                d.sx = x;
                d.sz = z;
                best = score;
            }
            return best > 0;
        }

        void RunDigbot(float dt)
        {
            var d = s.digbot;
            if (d.off || (digbotRetry -= dt) > 0) return;
            if (d.cycle == 0)
            {
                var intake = AimDigbot();
                if (StackBlocked || StackFull || !FindScoop(d, intake))
                {
                    digbotRetry = 1;
                    return;
                }
            }
            if (!DrawBattery(4,dt,.40f)) return;
            float before = d.cycle;
            d.cycle += dt * (1 + .2f * Bonus("digbot")) / 6;
            if (before < ScoopAt && d.cycle >= ScoopAt)
            {
                float radius = ScoopRadius(d.sx, d.sz, WorkRadius("digbot"), AimDigbot());
                if (radius <= 0 || StackBlocked || StackFull || !ClearSwing(d.sx, d.sz, radius))
                { d.cycle = 0; return; }
                d.volume = ground.Dig(d.sx, d.sz, radius, .68f);
                if (d.volume <= 0) { d.cycle = 0; return; }
                digbotDigging = true;
                dust?.Invoke(new Pos(d.sx, d.sz), .9f);
            }
            if (d.volume > 0 && d.cycle >= PourAt)
            {
                AimDigbot();
                if (d.cycle < PourAt) return;
                float deposited = StackBlocked || StackFull ? 0 : ground.StackBucket(this, d.volume);
                d.moved += deposited;
                d.volume -= deposited;
                if (deposited > 0) dust?.Invoke(WorkSite("digbot"), .8f);
                if (d.volume > .00001f)
                {
                    // A newly placed belt or a full landing leaves the excess in the bucket.
                    d.cycle = PourAt;
                    digbotRetry = .6f;
                    return;
                }
                d.volume = 0;
                d.loads++;
            }
            if (d.cycle >= 1) d.cycle = 0;
        }
    }

    public sealed partial class Ground
    {
        // Convert the measured bucket volume into a peaked patch on the shared
        // terrain grid. Ordinary slope relaxation takes over on the next tick.
        internal float StackBucket(Game game, float volume)
        {
            var center = game.WorkSite("digbot");
            const float radius = 1.3f;
            float capacity = 0;
            int x0 = CeilToInt((center.x - radius - MinX) / Cell);
            int z0 = CeilToInt((center.z - radius - StartZ) / Cell);
            int x1 = FloorToInt((center.x + radius - MinX) / Cell);
            int z1 = FloorToInt((center.z + radius - StartZ) / Cell);
            // Reuse the blade's temporary landing list. Its persistent moving
            // layer remains independent until the new pile touches that layer.
            sites.Clear();
            for (int j = z0; j <= z1; j++)
            for (int i = x0; i <= x1; i++)
            {
                float x = MinX + i * Cell, z = StartZ + j * Cell;
                float dx = x - center.x, dz = z - center.z;
                float weight = 1 - (dx * dx + dz * dz) / (radius * radius);
                int k = j * Nx + i;
                if (weight <= 0 || !Owned(k) || YardObstacles.Blocked(game, x, z, HalfCell)) continue;
                float room = Min(3.2f - heights[k], weight * weight);
                if (room <= 0) continue;
                sites.Add((k, room));
                capacity += room;
            }
            if (capacity <= 0) return 0;
            float scale = Min(1, volume / (Cell * Cell * capacity)), placed = 0;
            revision++;
            foreach (var site in sites)
            {
                int k = site.index;
                if (bed.Count > 0 && bed.ContainsKey(k)) ReleaseBlade();
                float before = heights[k];
                heights[k] += site.weight * scale;
                placed += heights[k] - before;
                Invalidate(k);
            }
            return placed * Cell * Cell;
        }
    }
}
