using System;

namespace LostDrive
{
    public static class PlantTests
    {
        const float X = 4, Z = -2;
        static readonly float[] flat = new float[((int)(Ground.Width / Ground.Cell) + 1) *
            ((int)(Ground.Depth / Ground.Cell) + 1)];

        static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception("Plant: " + message);
        }

        static Game Yard(params string[] purchases)
        {
            var g = new Game(73, new State { seed = 73, random = 73, bonusXp = Progression.MaxXp, deliveryPaused = true, income = 100000 }, flat);
            foreach (var id in purchases) Check(g.Buy(id), "failed purchase " + id);
            if (purchases.Length > 0) Check(g.SetWorkSite(new Pos(X, Z)), "could not place plant");
            return g;
        }

        static void Until(Game g, Func<bool> ready, string message)
        {
            for (int i = 0; i < 600 && !ready(); i++) g.Step(.1f, null);
            Check(ready(), message);
        }

        public static void Run(Func<State, State> roundTrip)
        {
            CargoTransfer(roundTrip);
            StackerCoverage();
            FeedFromPile();
            ExcavatorToBelt();
            RadarSearch(roundTrip);
            RadarCoverage();
            LocateAndExcavate();
            StopWhenFull();
        }

        static void CargoTransfer(Func<State, State> roundTrip)
        {
            var g = Yard();
            Check(!g.Buy("stacker") && g.money == 100000, "stacker acquired without conveyor");
            g = Yard("conveyor", "stacker");
            int balance = g.money;
            var box = g.Add("box", X + 1, Z);
            int price = g.PiecePrice(box);
            g.s.stacker.off = true;
            g.Step(20, null);
            Check(g.s.items.Contains(box) && g.money == balance, "disabled stacker collected scrap");
            g.s.stacker.off = false;
            Until(g, () => g.s.stacker.cargo == "box", "stacker never collected box");
            Check(g.s.items.Count == 0 && g.money == balance && g.s.sold == 0,
                "stacker duplicated or sold box at pickup");
            Check(Conveyor.Move(g, new Pos(1, -4)) && g.BrokenLink == 0, "could not break belt");
            Check(g.SetWorkSite(new Pos(X, Z + 2)), "could not reassign loaded stacker");
            g.Step(15, null);
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            Check(g.s.stacker.cargo == "box" && g.s.items.Count == 0 && g.s.loads.Count == 0 &&
                g.money == balance && g.s.sold == 0, "cargo lost or sold on disconnected line");
            Check(Conveyor.Move(g, Catalog.spots["conveyor"]) && g.BrokenLink < 0, "could not repair belt");
            Until(g, () => g.s.loads.Count > 0, "stacker did not resume after repair");
            Check(g.s.loads.Count == 1 && g.s.loads[0].fromStacker && g.s.loads[0].amount == price &&
                string.IsNullOrEmpty(g.s.stacker.cargo) && g.money == balance && g.s.sold == 0,
                "wrong ownership or early payment during handoff");
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            g.Step(25, null);
            Check(g.s.loads.Count == 0 && g.s.stacker.delivered == 1 && g.s.stacker.earned == price &&
                g.s.sold == 1 && g.money == balance + price, "belt did not pay for the box exactly once");
        }

        static void StackerCoverage()
        {
            var g = Yard("conveyor", "stacker");
            g.p.x = X;
            g.p.z = Z;
            var held = g.Add("box", X, Z + 1);
            g.Hold(held);
            var disk = g.Add("disk", X - 3, Z);
            g.s.heroDisk = disk.id;
            var clue = g.Add("clue", X + 3, Z);
            var far = g.Add("bag", X + 7, Z);
            g.Step(30, null);
            Check(g.held == held && g.target == disk && g.s.items.Contains(clue) && g.s.items.Contains(far)
                && g.s.sold == 0, "stacker took protected, held or distant item");

            g = Yard("conveyor", "stacker");
            // The default intake is at (-2.2, -2.95), just over 13 m from the work site.
            Check(g.SetWorkSite(new Pos(11, -3)) && g.StackerReach == 12, "base stacker radius");
            var bag = g.Add("bag", 11, -3);
            g.Step(30, null);
            Check(g.s.items.Contains(bag) && g.s.sold == 0, "shipped to a distant intake");
            Check(g.Upgrade("stacker") && g.StackerReach == 14, "stacker range upgrade");
            Until(g, () => g.s.stacker.delivered == 1, "upgraded stacker failed to reach intake");
            var fridge = g.Add("fridge", 11, -3);
            g.Step(20, null);
            Check(g.s.items.Contains(fridge) && g.s.sold == 1, "lifted heavy scrap without chassis upgrade");
            Check(g.Upgrade("stacker") && g.Upgrade("stacker"), "could not upgrade chassis");
            Until(g, () => g.s.sold == 2, "upgraded stacker failed to deliver heavy equipment");
            Check(g.s.stacker.earned == g.PiecePrice(bag) + g.PiecePrice(fridge), "wrong earnings after upgrade");
        }

        static void FeedFromPile()
        {
            var g = Yard("conveyor", "stacker");
            int balance = g.money;
            g.Step(25, null);
            Check(g.s.sold == 0 && g.money == balance, "stacker created revenue on empty ground");
            g.ground.Dump(X, Z, 2, 1.6f);
            Until(g, () => g.s.stacker.earned > 0, "pile never reached recycling");
            Check(g.ground.Get(X, Z) < 1.6f && g.s.stacker.delivered > 0 &&
                g.money == balance + g.s.stacker.earned, "stacker failed to remove and recycle material");
        }

        static void ExcavatorToBelt()
        {
            var g = Yard("conveyor", "digbot", "stacker");
            Check(g.SetWorkSite(new Pos(7, -5)), "could not set up the excavation line");
            int balance = g.money;
            // Supply only the far side of the excavator. Its landing starts empty.
            var d = g.s.digbot;
            float scale = 3 / Pos.Dist(d, g.s.site);
            float x = d.x + (d.x - g.s.site.x) * scale;
            float z = d.z + (d.z - g.s.site.z) * scale;
            g.ground.Dump(x, z, 1.9f, 1.6f);
            Check(g.ground.Get(g.s.site.x, g.s.site.z) == 0, "landing already has material");
            Until(g, () => g.s.stacker.earned > 0, "excavator did not feed the stacking robot");
            Check(d.loads > 0 && g.s.stacker.delivered > 0 && g.s.sold > 0 &&
                g.money == balance + g.s.stacker.earned, "invalid integrated recycling payout");
        }

        static Piece Bury(Game g, string kind, float distance)
        {
            g.ground.Dump(X + distance, Z, 1.5f, 1);
            return g.Add(kind, X + distance, Z, .45f);
        }

        static void RadarSearch(Func<State, State> roundTrip)
        {
            var g = Yard("radar");
            int balance = g.money;
            var disk = Bury(g, "disk", 7);
            g.s.heroDisk = disk.id;
            var clue = Bury(g, "clue", 3);
            Bury(g, "box", 0);
            g.Add("disk", X, Z + 2);
            g.s.radar.off = true;
            g.Step(20, null);
            Check(g.RadarSignal == null, "paused radar scanned the site");
            g.s.radar.off = false;
            g.Step(1, null);
            Check(g.RadarSignal == null, "instant radar result");
            Until(g, () => g.RadarSignal != null, "radar did not detect a buried clue");
            Check(g.RadarSignal == clue, "radar missed closer buried clue for another item");
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            Check(g.RadarSignal?.id == clue.id && g.RadarSignal.buried && g.target.buried &&
                g.s.drives.Count == 0 && g.s.clues == 0 && g.money == balance && g.s.sold == 0,
                "radar lost a saved signal, dug up, collected or sold a find");
            Check(g.SetWorkSite(new Pos(X + 8, Z)), "could not redirect radar");
            Until(g, () => g.RadarSignal == g.target, "radar did not acquire the closer disk at new site");
        }

        static void LocateAndExcavate()
        {
            var g = Yard("radar", "spider");
            g.s.spider.off = true;
            var disk = Bury(g, "disk", 4);
            g.ground.Dump(X, Z, 1.5f, 3);
            Until(g, () => g.RadarSignal == disk, "missing drill target");
            g.s.spider.off = false;
            Until(g, () => !disk.buried, "spider ignored radar");
            Check(g.ground.Get(X,Z)>1 && g.s.items.Contains(disk) && g.RadarSignal == null,
                "drilled the wrong pile, lost the disk or kept a stale signal");
        }

        static void StopWhenFull()
        {
            var g = Yard("spider");
            g.ground.Dump(X, Z, 5, 4);
            g.Step(80, null);
            Check(g.s.spider.bags == Game.BagLimit && g.s.sold == 0, "exceeded bag limit");
            Check(g.Buy("drone"), "drone to free up the work site");
            Until(g, () => g.s.spider.bags > Game.BagLimit, "spider failed to resume after pickup");
        }

        static void RadarCoverage()
        {
            var g = Yard("radar");
            var far = Bury(g, "disk", 12);
            g.Step(20, null);
            Check(g.RadarReach == 10 && g.ScanTime == 8 && g.RadarSignal == null, "radar stock coverage");
            Check(g.Upgrade("radar") && g.RadarReach == 13 && g.ScanTime == 6, "radar upgrade");
            Until(g, () => g.RadarSignal == far, "radar upgrade did not increase scan area");
        }
    }
}
