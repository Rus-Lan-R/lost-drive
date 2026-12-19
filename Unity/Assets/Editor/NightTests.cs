using System;
using static LostDrive.Catalog;

namespace LostDrive
{
    public static class NightTests
    {
        static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception("Lost Drive night: " + message);
        }

        static Game Midnight() => new Game(73, new State { seed = 73, random = 73, bonusXp = Progression.MaxXp, time = 315 });

        static void Buy(Game g, string id)
        {
            int before = g.money;
            g.s.income += gear[id].price;
            Check(g.Buy(id) && g.Has(id) && g.money == before, "purchase failed: " + id);
        }

        public static void Run(Func<State, State> roundTrip)
        {
            DayCycle();
            var stranded = Midnight();
            stranded.s.energy = 17;
            Buy(stranded, "robot");
            var item = stranded.Add("can", stranded.s.robot.x, stranded.s.robot.z);
            Check(stranded.WaitForDawn() && stranded.hour == 7 && stranded.s.energy == 17 &&
                stranded.s.satiety == 86 && !stranded.WaitForDawn(), "waiting in the dark");
            Check(stranded.money == stranded.PiecePrice(item) && stranded.s.sold == 1 && stranded.s.batches == 0,
                "waiting for dawn stopped the robot or collected a delivery fee");
            Flashlight();
            Floodlights(roundTrip);
            Housing();
        }

        static void DayCycle()
        {
            var g = Midnight();
            var far = new Pos(30, -30);
            foreach (int hour in new[] { 0, 5, 6, 7, 12, 18, 19, 20, 23 })
            {
                g.s.time = 315 + 20 * hour;
                if (hour <= 5 || hour >= 20)
                    Check(g.Daylight == 0 && g.Night && !g.Lit(far), "night sky at " + hour);
                else if (hour >= 7 && hour <= 18)
                    Check(g.Daylight == 1 && !g.Night && g.Lit(far), "daylight at " + hour);
                else
                    Check(g.Daylight > 0 && g.Daylight < 1, "twilight at " + hour);
            }
            for (int i = 0; i <= 24; i++)
            {
                g.s.time = 315 + 20 * 18 + i * (40f / 24);
                Check(g.Night == (g.Daylight < .15f), "night threshold");
            }
        }

        static void Flashlight()
        {
            var g = Midnight();
            g.p.yaw = 0;
            bool Lit(float x, float z) => g.Lit(new Pos(g.p.x + x, g.p.z + z));
            Check(!g.LampOn && !Lit(0, 1) && !Lit(0, 5), "free starting light");
            Check(!g.PlaceLamp(), "placed unowned lamp");
            Check(!g.Buy("torch") && !g.LampOn, "bought torch on credit");
            Buy(g, "torch");
            Check(g.LampOn && Lit(0, 6.9f) && !Lit(0, 7.1f), "basic range");
            Check(Lit(0, -1.4f) && !Lit(0, -1.6f), "basic light at feet");
            Check(Lit(2, 4) && !Lit(3, 3), "basic cone");
            var dark = new Piece { kind = "box", id = 1, x = g.p.x, z = g.p.z - 1.6f };
            var visible = new Piece { kind = "box", id = 2, x = g.p.x, z = g.p.z + 2 };
            g.s.items.Add(dark);
            g.s.items.Add(visible);
            g.focus = dark;
            Check(g.NearPiece() == visible, "hidden object stole interaction from object in beam");
            Buy(g, "beam");
            Check(g.NearPiece() == dark, "wider light did not allow nearby interaction");
            Check(Lit(0, 11.9f) && !Lit(0, 12.1f), "upgraded range");
            Check(Lit(0, -2.3f) && !Lit(0, -2.4f), "upgraded light at feet");
            Check(Lit(3, 3) && !Lit(4, 2), "wider cone");
            g.p.yaw = (float)Math.PI / 2;
            Check(Lit(5, 0) && !Lit(0, 5), "cone did not turn with player");
            g.s.torchOff = true;
            Check(!g.LampOn && !Lit(5, 0) && !Lit(0, -1), "switch left torch on");
        }

        static void Radius(Game g, Pos center, float radius, float dx = 1, float dz = 0)
        {
            Pos Edge(float r) => new Pos(center.x + dx * r, center.z + dz * r);
            Check(g.Lit(center) && g.Lit(Edge(radius - .1f)) && !g.Lit(Edge(radius + .1f)),
                $"light radius {radius} at {center.x}, {center.z}");
        }

        static void Floodlights(Func<State, State> roundTrip)
        {
            var g = Midnight();
            // Try to skip exactly one tier at a time, always with sufficient money.
            g.s.income = 10000;
            Check(!g.Buy("beam"), "beam before torch");
            Buy(g, "torch");
            Check(!g.Buy("flood"), "flood before beam");
            Buy(g, "beam");
            g.s.torchOff = true;
            Check(!g.Lit(bin), "free recycler light");
            Check(!g.Buy("towers"), "towers before flood");
            Buy(g, "flood");
            Radius(g, bin, 11);
            foreach (var pad in pads) Check(!g.Lit(pad), "free yard tower");
            Check(!g.Buy("portable") && g.money == 10000, "skipping towers or billed failed purchase");
            Buy(g, "towers");
            // Sample each circle on the side clear of neighboring light pools.
            Radius(g, pads[0], 10, .8f, -.6f);
            Radius(g, pads[1], 10, -1);
            Radius(g, pads[2], 10);
            g.p.x = 20;
            g.p.z = -20;
            var start = new Pos(g.p.x, g.p.z);
            Check(!g.Lit(start), "fixed lamps lit entire yard");
            Buy(g, "portable");
            g.p.x = -20;
            Check(g.s.lampPlaced && Pos.Dist(g.s.lamp, start) < .01f && !g.Lit(g.p), "lamp followed player");
            Radius(g, start, 10);
            Check(g.PlaceLamp() && g.Lit(g.p) && !g.Lit(start), "relocation duplicated or lost light");
            g = new Game(73, roundTrip(g.s));
            Check(g.s.torchOff && !g.LampOn && g.s.lampPlaced && !g.Lit(start), "light controls lost on load");
            Radius(g, new Pos(-20, -20), 10);
            Check(g.Lit(bin) && g.Lit(pads[0]), "stationary lighting lost on load");
        }

        static void Housing()
        {
            var g = Midnight();
            Check(!g.Lit(spots["home"]), "lit trailer before repairs");
            Buy(g, "home");
            Radius(g, spots["home"], 4);
            Check(!g.Lit(spots["house"]), "lit house before purchase");
            Buy(g, "house");
            Radius(g, spots["house"], 4);
        }
    }
}
