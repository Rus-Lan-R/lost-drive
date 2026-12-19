using System;

namespace LostDrive
{
    public static class BridgeTests
    {
        static void Check(bool ok, string reason)
        {
            if (!ok) throw new Exception("Conveyor bridge: " + reason);
        }

        // A straight three-section line in an empty, level corner of the yard.
        static Game Line(int turns, bool raised)
        {
            int w = 1 + (int)(Ground.Width / Ground.Cell), h = 1 + (int)(Ground.Depth / Ground.Cell);
            var state = new State { seed = 73, random = 73, bonusXp = Progression.MaxXp, income = 5000, deliveryPaused = true };
            var g = new Game(73, state, new float[w*h]);
            Check(g.Buy("conveyor") && g.Buy("cart"), "equipment");
            Check(Conveyor.Move(g, new Pos(-22, -26), turns, 1, Conveyor.Local) &&
                Conveyor.Move(g, Conveyor.Extend(g, turns, 2), turns, 2, raised: raised) &&
                Conveyor.Move(g, Conveyor.Extend(g, turns, 3), turns, 3), "could not build test line");
            return g;
        }

        public static void Run(Func<State, State> roundTrip)
        {
            var g = Line(2, false);
            var at = Conveyor.Position(g, 2);
            int money = g.money;
            Check(!Conveyor.Raised(g, 0) && !Conveyor.Raised(g, 2) &&
                YardObstacles.Blocked(g, at.x, at.z, .37f), "ordinary belt lost its collision");
            g.s.loads.Add(new BeltLoad { section = 2, progress = .37f, amount = 19, count = 1, kind = "box" });
            Check(Conveyor.Move(g, at, 2, 2, raised: true) && Conveyor.Move(g, at, 2, 2), "raise in place");
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            Check(Conveyor.Raised(g, 2) && !Conveyor.Raised(g, 1) && !Conveyor.Raised(g, 3) &&
                Conveyor.Connected(g, 3) && g.BrokenLink < 0 && g.money == money &&
                g.s.loads.Count == 1 && Math.Abs(g.s.loads[0].progress - .37f) < .001f, "lift, ownership or shipment lost");
            g.Step(6, null);
            Check(g.s.loads.Count == 0 && g.s.sold == 1 && g.money == money + 19, "payout after lift");
            Cross(g, 2, 1);
            Cross(Line(1, true), 1, -1);
        }

        static void Cross(Game g, int turns, int sign)
        {
            Pos at = Conveyor.Position(g, 2);
            double angle = turns * Math.PI / 4;
            var dir = new Pos(sign * (float)Math.Cos(angle), sign * (float)Math.Sin(angle));
            foreach (int side in new[] { -1, 1 })
                Check(YardObstacles.Blocked(g, at.x - side * dir.z * 1.4f, at.z + side * dir.x * 1.4f, .37f),
                    "missing support on rotated deck");

            g.p.x = at.x - dir.x * 3;
            g.p.z = at.z - dir.z * 3;
            g.p.yaw = (float)Math.Atan2(dir.x, dir.z);
            g.motion.towing = false;
            g.s.inventory[0] = 12;
            bool walked = false, towed = false;
            for (int tick = 0; tick < 100; tick++)
            {
                g.Step(.02f, dir);
                if (!walked && Pos.Dist(g.p, at) < .1f)
                {
                    walked = true;
                    Check(g.LoadingSection < 0 && !g.LoadBelt(true, 2) && !g.LoadBelt() &&
                        g.weight == 12 && g.s.loads.Count == 0, "loaded onto an overhead deck from below");
                    LowerCopy(false);
                }
                if (!towed && Pos.Dist(g.motion.cart, at) < .1f)
                {
                    towed = true;
                    Check(Pos.Dist(g.p, at) > 1.2f, "cart no longer trailing player");
                    LowerCopy(true);
                }
            }
            float across = (g.motion.cart.x - at.x) * dir.x + (g.motion.cart.z - at.z) * dir.z;
            Check(walked && towed && across > 1.2f && Conveyor.Raised(g, 2), "cart did not cross the bridge");
            Check(Conveyor.Move(g, at, turns, 2, raised: false) && !Conveyor.Raised(g, 2) &&
                YardObstacles.Blocked(g, at.x, at.z, .37f) && Conveyor.Connected(g, 3), "lowering did not restore belt");

            // Keep the bridge in the original run intact so the whole crossing
            // is tested, including the cart passing through the opening.
            void LowerCopy(bool cartOnly)
            {
                var copy = Line(turns, true);
                copy.p.x = g.p.x;
                copy.p.z = g.p.z;
                copy.p.yaw = g.p.yaw;
                copy.motion.towing = true;
                copy.motion.cartYaw = g.motion.cartYaw;
                copy.motion.cart.x = g.motion.cart.x;
                copy.motion.cart.z = g.motion.cart.z;
                copy.s.inventory[0] = 12;
                Check(!Conveyor.NeedsClearance(copy, at, turns, true) &&
                    Conveyor.NeedsClearance(copy, at, turns, false) &&
                    Conveyor.Problem(copy, at, turns, 2, false) == null &&
                    Pos.Dist(g.p, copy.p) == 0 && Pos.Dist(g.motion.cart, copy.motion.cart) == 0,
                    "bridge preview displaced player or cart");
                Check(Conveyor.Move(copy, at, turns, 2, raised: false) &&
                    !YardObstacles.Blocked(copy, copy.p.x, copy.p.z, .37f) &&
                    !YardObstacles.Blocked(copy, copy.motion.cart.x, copy.motion.cart.z, .47f) &&
                    copy.weight == 12, "lowered onto player or cart");
                float step = Pos.Dist(g.p, copy.p), gap = Pos.Dist(copy.p, copy.motion.cart);
                Check((cartOnly ? step == 0 : step > .75f && step < 1.3f) && gap >= 1.1f && gap <= 1.8f,
                    "unnecessary displacement or detached cart after lowering");
            }
        }
    }
}
