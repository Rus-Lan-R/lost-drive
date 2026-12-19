using UnityEngine;
using static UnityEngine.Mathf;
using static LostDrive.Catalog;

namespace LostDrive
{
    // Transient movement state. Resuming a save never replays input or coasts.
    public sealed class Locomotion
    {
        public const float Pace = 4.55f;
        public float distance, strideDistance, speed, forward = 1, side, grade;
        public float loose, sink, pull;
        public bool running;
        // Ground height measures the actual remaining depth of the dump.
        // Even a level top is soft. A scraped path goes back to hard ground.
        static float Softness(float height) => SmoothStep(0,1,Clamp01((height-.025f)/.31f));
        internal static float ClimbCost(int bootRank) => 1-.15f*bootRank;
        public float StrideScale => 1 + loose*(.52f + .36f*Clamp01(grade)) + .44f*pull;
        public readonly Pos cart = new Pos();
        public float cartYaw;
        public bool towing;
        // Resolved forward metres and signed radians for the current simulation tick.
        public float loaderTravel, loaderTurn;
        float bladeResistance;
        bool drivingLoader;
        Vector2 velocity, start, requested;
        float heading;
        bool turning;

        public void Stop()
        {
            velocity = Vector2.zero;
            speed = 0;
            pull = 0;
            loaderTravel = loaderTurn = bladeResistance = 0;
            turning = false;
            running = false;
        }

        public static Vector2 Stick(Vector2 delta)
        {
            float r = delta.magnitude;
            if (r <= 5) return Vector2.zero;
            // Leave room at the rim for sprint, and give small movements finer control.
            float t = Clamp01((r - 5) / 37);
            return delta * (t * (.65f + .35f * t) / r);
        }

        static float Difference(float a, float b) => Atan2(Sin(a-b), Cos(a-b));

        // A stick direction is a destination heading. Spend the turn time
        // pivoting, then use only the remainder of this tick to drive forward.
        float SteerLoader(Game g, float dt, ref Vector2 dir, float amount)
        {
            const float turnRate = 2*PI;
            var p = g.p;
            float delta = amount>0 ? Difference(Atan2(dir.x,dir.y),p.yaw) : 0;
            float pivot = Min(dt,Abs(delta)/turnRate);
            loaderTurn = Clamp(delta,-turnRate*dt,turnRate*dt);
            p.yaw += loaderTurn;
            dir = new Vector2(Sin(p.yaw),Cos(p.yaw));
            // Keep momentum on a small course correction, but never keep
            // the old lateral velocity or push the blade with the stick up.
            velocity = amount>0 ? dir*Max(0,velocity.magnitude-32*pivot) : Vector2.zero;
            bladeResistance = Lerp(bladeResistance,Clamp01(g.BladeLoad),1-Exp(-10*dt));
            return dt-pivot;
        }

        float CartResistance(Game g, Vector2 dir, float slope, float load)
        {
            // The wheels can still be climbing after the player crests a heap.
            // Sample in the direction of travel, independent of aim and camera.
            if (!towing) FollowCart(g,Vector2.zero);
            float front = g.ground.Get(cart.x + dir.x*.5f, cart.z + dir.y*.5f);
            float back = g.ground.Get(cart.x - dir.x*.5f, cart.z - dir.y*.5f);
            float incline = Clamp(.4f*slope + .6f*(front-back), -1, 1);
            int rank = g.Bonus("cart");
            // Wider wheels and tracks help most on a soft surface. Scale the
            // downhill assist with rolling resistance so the cart never self-propels.
            float rolling = .28f + (incline>0 ? .58f : .18f)*incline;
            float drag = .14f*Softness((front+back)*.5f);
            return load*(rolling*(1-.15f*rank) + drag*(1-.20f*rank));
        }

        public void Move(Game g, float dt, Pos input, Pos aim, bool sprint, bool workAhead)
        {
            var p = g.p;
            start = new Vector2(p.x,p.z);
            var wish = new Vector2(input?.x ?? 0,input?.z ?? 0);
            float amount = wish.magnitude;
            if (amount < .01f) amount = 0;
            var dir = amount > 0 ? wish / amount : Vector2.zero;
            bool loader = g.s.tool=="loader";
            if (loader!=drivingLoader)
            {
                Stop();
                drivingLoader=loader;
            }
            loaderTravel=loaderTurn=0;
            float driveTime = loader ? SteerLoader(g,dt,ref dir,amount) : dt;
            bool machine = Vehicle(g.s.tool);
            bool handsFull = g.s.held != 0 && !machine;
            bool working = aim != null || workAhead;
            float fill = !machine && g.Has("cart") ? g.LoadFraction : 0;
            float load = fill*(.68f + .32f*fill);
            pull = 0;
            loose = machine ? 0 : Softness(p.y);
            int bootRank = machine ? 0 : g.Bonus("boots");
            float limit = loader ? Pace*(1-.4f*bladeResistance) : g.Has("boots") ? 6.45f : Pace;
            running = sprint && g.CanRun && !machine && !working && !handsFull && amount > 0 && loose < .1f;
            if (handsFull) limit *= .73f;
            else if (!machine && working) limit *= .83f;
            else if (running) limit *= 1.3f - .15f*load;
            // Tread improves footing without flattening the heap, cancelling
            // sink or unlocking a sprint on loose material.
            limit *= Lerp(1,.46f+.06f*bootRank,loose);
            if (!machine) limit *= g.Vigor;

            if (amount > 0)
            {
                // Sample across a whole foot rather than reacting to each terrain triangle.
                float rise = g.ground.Get(p.x + dir.x*.55f, p.z + dir.y*.55f)
                    - g.ground.Get(p.x - dir.x*.2f, p.z - dir.y*.2f);
                float slope = Clamp(rise/.75f, -1.5f, 1.5f);
                grade = Lerp(grade, slope, 1-Exp(-15*dt));
                limit /= Sqrt(1 + .7f*slope*slope) + (.19f+.37f*loose)*Max(0,slope)*ClimbCost(bootRank);
                if (load > 0)
                {
                    pull = CartResistance(g,dir,slope,load);
                    limit /= 1 + pull;
                }
            }
            var target = dir * (Min(1,amount)*limit);
            // Piecewise linear acceleration integrated exactly, including the part of
            // this tick after reaching target speed. Reversals brake faster than starts.
            if (!loader && velocity.sqrMagnitude < .0001f && amount > 0)
                velocity = dir * Min(1.2f*(1-.55f*load)*(1-.6f*pull), target.magnitude);
            var change = target - velocity;
            // A heavier start shouldn't make releasing a key feel slippery.
            float rate = loader ? 16 : amount == 0 ? 185 : Vector2.Dot(change,velocity)<0 ?
                125 - 60*load : 47/(1 + 1.1f*load + 1.8f*pull);
            float duration = change.magnitude / rate;
            float accelerating = Min(driveTime,duration);
            var next = duration <= driveTime ? target : velocity + change*(driveTime/duration);
            requested = next*driveTime + (velocity-next)*(.5f*accelerating);
            velocity = next;
            // Keep each contact short enough for rounded corners at low frame rates.
            int parts = requested.sqrMagnitude > .21f*.21f ? 2 : 1;
            for (int i=0;i<parts;i++)
            {
                p.x += requested.x/parts;
                p.z += requested.y/parts;
                YardObstacles.Resolve(g,p);
            }
            p.y = g.ground.Get(p.x,p.z);
            loose = machine ? 0 : Softness(p.y);
            // Settle into the heap over several frames without removing material,
            // lowering the collision surface, or earning any excavation rewards.
            float depth = loose * (.19f + .035f*Clamp01(grade));
            sink = machine ? 0 : Min(p.y,Lerp(sink,depth,1-Exp(-dt*(depth>sink ? 10 : 18))));
            if (loader)
            {
                // Resolve may slide along a wall or depenetrate a new obstacle.
                // Neither sideways drift nor a forced correction moves material.
                loaderTravel=Clamp(Vector2.Dot(new Vector2(p.x,p.z)-start,dir),0,requested.magnitude);
                return;
            }

            // Aim has priority over travel. The tool still hits the cursor while the
            // body finishes its turn. Stick/space work follows the direction of travel.
            Vector2 facing = dir;
            if (aim != null && !handsFull)
            {
                var to = new Vector2(aim.x-p.x, aim.z-p.z);
                if (to.sqrMagnitude > .01f) facing = to;
            }
            if (facing.sqrMagnitude > 0)
            {
                heading = Atan2(facing.x,facing.y);
                turning = true;
            }
            if (turning)
            {
                float delta = Difference(heading,p.yaw);
                float turn = (machine ? 8f : handsFull ? 13f : working ? 24f : 19f)*dt;
                if (Abs(delta) <= turn) {p.yaw = heading; turning = false;}
                else p.yaw += Clamp(delta,-turn,turn);
            }
        }

        public void Finish(Game g)
        {
            var p = g.p;
            var delta = new Vector2(p.x,p.z)-start;
            float moved = delta.magnitude;
            float wanted = requested.magnitude;
            // Depenetration after loading, or a heavy object rolling into the player,
            // must not cause running sounds, a fake stride, or a burst of velocity.
            if (moved > .00001f && wanted > .00001f && Vector2.Dot(delta,requested)>0)
            {
                Vector2 direction = delta/moved;
                forward = direction.x*Sin(p.yaw)+direction.y*Cos(p.yaw);
                side = direction.x*Cos(p.yaw)-direction.y*Sin(p.yaw);
                if (moved < wanted-.00001f)
                    velocity = direction*Max(0,Vector2.Dot(velocity,direction));
                speed = velocity.magnitude;
                if (!Vehicle(g.s.tool))
                {
                    distance += Min(moved,wanted);
                    strideDistance += Min(moved,wanted)*StrideScale;
                }
            }
            else
            {
                speed = 0;
                running = false;
                if (wanted > .00001f) velocity = Vector2.zero;
            }
            FollowCart(g,delta);
        }

        internal void FollowCart(Game g, Vector2 delta)
        {
            if (!g.Has("cart") || Vehicle(g.s.tool)) {towing=false; return;}
            var p = g.p;
            if (!towing)
            {
                towing=true;
                cartYaw=p.yaw;
            }
            else if (delta.sqrMagnitude > .000001f)
            {
                // A short drawbar follows the route taken, never the mouse aim.
                float diff = Difference(Atan2(delta.x,delta.y),cartYaw);
                cartYaw += Clamp(diff,-1.45f,1.45f)*(1-Exp(-delta.magnitude/1.05f));
            }
            // A wall directly behind the player can fold the cart into the
            // backpack. In that case let the drawbar swing toward the open side.
            for(int i=0;i<=16;i++)
            {
                float angle=cartYaw+(i%2==0 ? -1 : 1)*((i+1)/2)*(PI/8);
                cart.x=p.x-Sin(angle)*1.55f;
                cart.z=p.z-Cos(angle)*1.55f;
                YardObstacles.Resolve(g,cart,.47f);
                float gap=Pos.Dist(p,cart);
                if(gap>=1.12f && gap<=1.75f)
                {
                    cartYaw=Atan2(p.x-cart.x,p.z-cart.z);
                    break;
                }
            }
        }
    }
}
