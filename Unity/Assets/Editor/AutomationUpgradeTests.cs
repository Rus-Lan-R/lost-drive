using System;
using static LostDrive.Catalog;

namespace LostDrive
{
    public static class AutomationUpgradeTests
    {
        static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception("Automation upgrades: " + message);
        }

        static Game Yard(int rank, string id)
        {
            var s = new State { seed = 73, random = 73, deliveryPaused = true, time = 315 }; // Midnight
            int columns = (int)(Ground.Width / Ground.Cell) + 1;
            int rows = (int)(Ground.Depth / Ground.Cell) + 1;
            var g = new Game(73, s, new float[columns * rows]);
            g.s.upgrades.Add(id);
            if (rank > 0) g.s.improvements.Add(new Improvement { id = id, rank = rank });
            return g;
        }

        public static void Run()
        {
            for (int rank = 0; rank <= 3; rank++)
            {
                Arm(rank);
                Belt(rank);
                Lighting(rank);
            }
        }

        static void Arm(int rank)
        {
            var g = Yard(rank, "arm");
            g.s.upgrades.Add("conveyor");
            float reach = new[] { 4.3f, 6f, 8f, 10.5f }[rank];
            float height = new[] { 3.9f, 5.5f, 7f, 9f }[rank];
            float speed = 1 + .15f * rank;
            var inlet = Conveyor.End(Conveyor.Position(g), 0, false);
            var box = g.Add("box", inlet.x + reach - .1f, inlet.z);
            g.Step(.1f, null);
            Check(g.Arm != null && g.Arm.target == box.id, "unreachable box at rank " + rank);
            float before = g.Arm.elapsed;
            g.Step(.4f, null);
            Check(Math.Abs(g.Arm.elapsed - before - .4f * speed) < .001f, "wrong arm speed");
            g.Step((ArmJob.Drop - g.Arm.elapsed) / speed + .1f, null);
            Check(g.s.loads.Count == 1 && g.money == 0, "missed drop or premature payout");
            var far = g.Add("box", inlet.x + reach + .1f, inlet.z);
            g.Step(6, null);
            Check(g.money == g.PiecePrice(box) && g.s.sold == 1 && g.s.items.Contains(far) &&
                g.Arm == null && g.BeltSpeed == 1, "overreach or arm bonus affected belt");

            // The nearest grid point inside the upgraded radius lies beyond
            // the previous rank. Only this point contains material.
            float x = (float)Math.Floor((inlet.x + reach) / Ground.Cell) * Ground.Cell;
            g.ground.Dump(x, -3, .2f, .5f);
            g.Step(.6f, null);
            Check(g.Arm != null && g.Arm.target == 0 && g.Arm.x == x, "terrain scan ignored reach");
            g.Step(ArmJob.Grab, null);
            Check(g.ground.Get(x, -3) < .5f, "upgraded arm did not excavate");

            // A raised belt changes both height limits. Reload the terrain
            // before testing so steep samples don't slump during the search.
            g = Yard(rank, "arm");
            g.s.upgrades.Add("conveyor");
            g.ground.Dump(-2, -1, .2f, .6f);
            var belt = Conveyor.Position(g);
            float limit = g.ground.Get(belt.x, belt.z) + height;
            g.ground.Dump(0, -3, .2f, limit + .1f);
            g = new Game(g.s.seed, g.s, g.ground.Save());
            g.Step(.6f, null);
            Check(g.Arm == null, "reached above height limit at rank " + rank);
            g.ground.Dig(0, -3, .2f, .2f);
            g = new Game(g.s.seed, g.s, g.ground.Save());
            g.Step(.6f, null);
            Check(g.Arm != null && Math.Abs(g.Arm.y - (limit - .1f)) < .001f,
                "missed reachable heap above raised belt at rank " + rank);
        }

        static void Belt(int rank)
        {
            var g = Yard(rank, "conveyor");
            var load = new BeltLoad { amount = 5, count = 1, kind = "bag" };
            g.s.loads.Add(load);
            float speed = 1 + .25f * rank;
            g.Step(.1f, null);
            Check(Math.Abs(load.progress - .1f * speed / 1.15f) < .001f, "belt travel speed");
            load.progress = 1;
            g.Step(.1f, null);
            Check(Math.Abs(load.progress - 1 - .1f * speed / .36f) < .001f, "belt transfer speed");
            g.Step(1, null);
            Check(g.s.loads.Count == 0 && g.s.sold == 1 && g.money == 5, "upgrades changed payout");
        }

        static void Lighting(int rank)
        {
            var g = Yard(rank, "torch");
            g.p.yaw = 0;
            bool Ahead(float d) => g.Lit(new Pos(g.p.x, g.p.z + d));
            Check(Ahead(6.9f + rank) && !Ahead(7.1f + rank), "torch distance");
            g.s.upgrades.Add("beam");
            if (rank > 0) g.s.improvements.Add(new Improvement { id = "beam", rank = rank });
            Check(Ahead(11.9f + rank) && !Ahead(12.1f + rank), "beam lost torch upgrades");
            double edge = Math.Acos(.61) + rank * 5 * Math.PI / 180;
            bool Cone(double angle) => g.Lit(new Pos(g.p.x + 5 * (float)Math.Sin(angle),
                g.p.z + 5 * (float)Math.Cos(angle)));
            Check(Cone(edge - .01) && !Cone(edge + .01) && Cone(-edge + .01) && !Cone(-edge - .01),
                "cone width at rank " + rank);

            void Radius(Game yard, Pos center, float r)
            {
                Check(yard.Lit(new Pos(center.x + r - .1f, center.z)) &&
                    !yard.Lit(new Pos(center.x + r + .1f, center.z)), "light radius " + r);
            }
            g = Yard(rank, "flood");
            Radius(g, bin, 11 + 2 * rank);
            g = Yard(rank, "towers");
            Radius(g, pads[2], 10 + 2 * rank);
            g.s.upgrades.Add("portable");
            g.p.x = 20;
            g.p.z = -20;
            Check(g.PlaceLamp(), "could not place light");
            Radius(g, g.s.lamp, 10); // Towers must not increase portable radius.
            if (rank > 0) g.s.improvements.Add(new Improvement { id = "portable", rank = rank });
            Radius(g, g.s.lamp, 10 + 2 * rank);
        }
    }
}
