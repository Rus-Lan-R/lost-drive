using System;
using UnityEngine;
using static LostDrive.Catalog;
using static UnityEngine.Mathf;

namespace LostDrive
{
    [Serializable]
    public sealed class ArmJob : Pos
    {
        public const float Grab = 1.25f, Drop = 2.95f, End = 3.85f;
        public int target, amount;
        public bool carrying;
        public string kind;
        public float y, yaw, roll, elapsed;

        public void Follow(Piece item)
        {
            x = item.x; z = item.z; y = item.y;
            yaw = item.yaw; roll = item.roll;
        }
    }

    public sealed partial class Game
    {
        // The intake is the centre of the footprint, even after rotating the line.
        // Each extension also raises the maximum working height above the deck base.
        public static float ArmRadiusAt(int rank) => rank switch { 1 => 6, 2 => 8, 3 => 10.5f, _ => 4.3f };
        public static float ArmHeightAt(int rank) => rank switch { 1 => 5.5f, 2 => 7, 3 => 9, _ => 3.9f };
        public static string Metres(float n) => n.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',')+" м";
        public float ArmReach => ArmRadiusAt(Bonus("arm"));
        public float ArmSpeed => 1 + .15f * Bonus("arm");
        // A piece may be in reach of several machines at the same time.
        bool ArmTargets(int id)
        {
            for(int i=0,n=ArmCount;i<n;i++)
                if(ArmJobAt(i)?.target==id)return true;
            return false;
        }

        const float ArmCutRadius = 1.12f, ArmBeltClearance = .67f;

        bool DigReserved(float x, float z, float margin = 0)
        {
            float separation = ArmCutRadius + margin;
            for(int i=0,n=ArmCount;i<n;i++)
            {
                var job=ArmJobAt(i);
                if(job==null || job.target!=0 || job.elapsed>=ArmJob.Grab)continue;
                float dx=job.x-x, dz=job.z-z;
                if(dx*dx+dz*dz<separation*separation)return true;
            }
            return false;
        }

        readonly struct WorkArea
        {
            public readonly Pos input;
            readonly Pos belt;
            readonly Vector2 mount;
            readonly float low, high, reach;
            readonly int turns;
            public WorkArea(Game g, int i, int rank)
            {
                reach = ArmRadiusAt(rank);
                belt = Conveyor.Position(g, i);
                turns = Conveyor.Turns(g, i);
                input = Conveyor.End(belt, turns, false);
                float angle = Conveyor.Degrees(turns)*Deg2Rad;
                mount = new Vector2(input.x+.68f*Cos(angle), input.z+.68f*Sin(angle));
                float baseY = g.ground.Get(belt.x, belt.z);
                low = baseY-2.5f;
                high = baseY+ArmHeightAt(rank);
            }

            public bool Contains(Pos at, float y)
            {
                float dx = at.x-input.x, dz = at.z-input.z;
                if (dx*dx+dz*dz > reach*reach || y < low || y > high) return false;
                dx = at.x-mount.x; dz = at.z-mount.y;
                return dx*dx+dz*dz >= .65f*.65f && !Conveyor.Overlaps(belt, at, .03f, turns);
            }

            public ArmJob Search(Game g, WorkArea? exclude = null)
            {
                Piece best = null;
                float nearest = float.PositiveInfinity;
                foreach (var b in g.s.items)
                {
                    if (!g.ArmCanTake(b) || !Contains(b,b.y) || exclude?.Contains(b,b.y)==true) continue;
                    float distance = Pos.Dist(input,b);
                    if (distance >= nearest || b.id==g.s.stacker.target || b.id==g.s.drone.target || g.HaulerTargets(b.id) || g.ArmTargets(b.id)) continue;
                    nearest = distance;
                    best = b;
                }
                if (best != null)
                {
                    var job = new ArmJob { target=best.id, kind=best.kind };
                    job.Follow(best);
                    return job;
                }

                // Sample the existing half-metre terrain grid. Prefer a deep bite
                // slightly ahead of the intake and never manufacture scrap on dirt.
                var probe = new Pos();
                float score = 0, x = 0, z = 0, y = 0;
                const float step = Ground.Cell;
                float x0 = Ceil((input.x-reach)/step)*step;
                float z0 = Ceil((input.z-reach)/step)*step;
                for (probe.x=x0; probe.x<=input.x+reach; probe.x+=step)
                for (probe.z=z0; probe.z<=input.z+reach; probe.z+=step)
                {
                    if (Abs(probe.x)>46 || probe.z<g.North || probe.z>24) continue;
                    float h = g.WorkHeight(probe.x,probe.z);
                    if (h < .095f || !Contains(probe,h) || exclude?.Contains(probe,h)==true) continue;
                    float rank = h + .13f*(Pos.Dist(probe,belt)-Pos.Dist(probe,input));
                    // Only candidates that could beat the best bite need a full line check.
                    if ((rank <= score && y>0) || g.DigReserved(probe.x,probe.z) ||
                        Conveyor.OverlapsAny(g,probe,ArmBeltClearance)) continue;
                    score=rank; x=probe.x; z=probe.z; y=h;
                }
                return y > 0 ? new ArmJob { kind="bag", x=x, z=z, y=y } : null;
            }
        }

        // Read-only preview on the installed line. Exclude everything the
        // current arm can already take, including across the height threshold.
        public ArmJob NextArmTarget(int index=0)
        {
            int last = ArmSectionAt(index), rank = Bonus("arm");
            if (!Has("arm") || last < 0 || rank >= 3) return null;
            return new WorkArea(this,last,rank+1).Search(this, new WorkArea(this,last,rank));
        }

        bool ArmCanTake(Piece b) => b != null && b.id != s.held && !b.buried &&
            b.kind != "disk" && b.kind != "clue" && Abs(b.vy) < .5f &&
            b.vx*b.vx+b.vz*b.vz < 1 && sizes[b.kind].price > 0 && OwnsLand(b);

        // There is always a single owner of a parcel. Before the claw closes
        // the player, magnet, belt or mobile collector may still get there first.
        bool GrabScrap(ArmJob job, int section)
        {
            var area = new WorkArea(this,section,Bonus("arm"));
            if (job.target != 0)
            {
                Piece b = ById(job.target);
                if (!ArmCanTake(b) || !area.Contains(b,b.y)) return false;
                job.Follow(b);
                job.amount = PiecePrice(b);
                Remove(b);
            }
            else
            {
                float h = ground.Get(job.x,job.z);
                if (h < .095f || !area.Contains(job,h)) return false;
                job.y = h;
                float volume = ground.Dig(job.x,job.z,ArmCutRadius,.44f);
                if (volume <= 0) return false;
                s.volume += volume;
                dust?.Invoke(job,.78f);
                // A full grab is worth about two cans. Thin scraps can be
                // exhausted without reward, just like tiny manual digs.
                job.amount = RoundToInt(volume*2.4f);
                if (job.amount <= 0) return false;
            }
            job.carrying = true;
            if (Pos.Dist(job,p)<11) notify?.Invoke(null,"claw",null);
            return true;
        }

        void RunArm(float dt)
        {
            for(int i=0,n=ArmCount;i<n;i++)
            {
                int section=ArmSectionAt(i);
                if(section>=0)RunArm(i,section,dt);
            }
        }

        void RunArm(int index,int last,float dt)
        {
            ArmJob job = ArmJobAt(index);
            if (job == null)
            {
                if (ArmDisabled(index) || !ArmPowered(index) || (Retry(index)-=dt)>0) return;
                Retry(index) = .45f;
                if (!Conveyor.Connected(this,last) || !IntakeFree(last)) return;
                SetArmJob(index,new WorkArea(this,last,Bonus("arm")).Search(this));
                return;
            }
            if (!DrawArmPower(index,dt)) return;
            float before = job.elapsed;
            // Store cycle progress, so upgrading mid-grab never skips a stage.
            job.elapsed += dt * ArmSpeed;
            if (before < ArmJob.Grab)
            {
                if (job.target != 0)
                {
                    var b = ById(job.target);
                    if (!ArmCanTake(b) || Pos.Dist(job,b)>.55f) { SetArmJob(index,null); return; }
                    job.Follow(b);
                }
                if (job.elapsed >= ArmJob.Grab &&
                    (!Conveyor.Connected(this,last) || !GrabScrap(job,last)))
                { SetArmJob(index,null); return; }
            }
            if (job.carrying && job.elapsed >= ArmJob.Drop)
            {
                if (!Conveyor.Connected(this,last) || !IntakeFree(last))
                { job.elapsed = ArmJob.Drop; return; }
                EnqueueLoad(new BeltLoad { section=last, kind=job.kind, amount=job.amount, count=1, fromArm=true });
                job.carrying = false;
            }
            if (job.elapsed >= ArmJob.End) { SetArmJob(index,null); Retry(index) = 0; }
        }
    }
}
