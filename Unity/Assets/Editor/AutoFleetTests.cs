using System;

namespace LostDrive
{
    public static class AutoFleetTests
    {
        // Outside the player's physics radius. No local pickup or manual digging.
        const float X = 10, Z = -17;
        static readonly float[] flat = new float[((int)(Ground.Width / Ground.Cell) + 1) *
            ((int)(Ground.Depth / Ground.Cell) + 1)];

        static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception("Autonomous equipment: " + message);
        }

        static Game Yard(params string[] purchases)
        {
            var g = new Game(73, new State { seed = 73, random = 73, bonusXp = Progression.MaxXp, deliveryPaused = true, income = 100000 }, flat);
            foreach (var id in purchases) Check(g.Buy(id), "could not purchase " + id);
            Check(g.SetWorkSite(new Pos(X, Z)), "could not assign the remote work site");
            return g;
        }

        static void Until(Game g, Func<bool> ready, string message)
        {
            for (int i = 0; i < 600 && !ready(); i++) g.Step(.1f, null);
            Check(ready(), message);
        }

        static double Volume(Game g)
        {
            double sum = 0;
            foreach (float height in g.ground.Save()) sum += height;
            return sum * Ground.Cell * Ground.Cell;
        }

        public static void Run(Func<State, State> roundTrip)
        {
            DigAndHaul(roundTrip);
            DirectDelivery(roundTrip);
            EligibleScrap();
            SharedTarget();
            BeltDelivery(roundTrip);
            DisconnectInFlight();
            UpgradeCoverage();
        }

        static void DigAndHaul(Func<State, State> roundTrip)
        {
            var g = Yard("spider");
            int balance = g.money;
            g.Step(20, null);
            Check(g.s.spider.bags == 0 && g.s.items.Count == 0 && g.money == balance,
                "drilled scrap from bare soil");

            g.ground.Dump(X, Z, 1.6f, 1.35f);
            g.s.heroDisk = g.Add("disk", X, Z, .15f).id;
            double before = Volume(g);
            g.s.spider.off = true;
            g.Step(15, null);
            Check(g.s.spider.bags == 0 && Math.Abs(Volume(g) - before) < .001, "ignored drill shutdown");
            g.s.spider.off = false;
            Until(g, () => g.s.spider.bags > 0, "no bags from a real pile");
            Check(Volume(g) < before && g.money == balance && g.s.sold == 0 &&
                g.s.items.Exists(b => b.kind == "bag" && b.fromSpider),
                "the drill did not convert terrain into collectible scrap");

            g = new Game(73, roundTrip(g.s), g.ground.Save());
            Check(g.s.items.Exists(b => b.fromSpider) && g.Buy("drone"), "lost the bag or failed to add transport");
            Check(Pos.Dist(g.s.site, new Pos(X, Z)) < .01f, "buying a second machine lost the work site");
            balance = g.money;
            g.Step(120, null);
            int bags = g.s.spider.bags;
            double left = Volume(g);
            Check(left < before * .5 && bags > 0 && g.s.drone.delivered == bags && g.s.sold == bags &&
                g.money > balance && !g.s.items.Exists(b => b.fromSpider), "incomplete remote production cycle");
            Check(Math.Abs(before - left - bags * Game.BagVolume - g.s.spider.fill) < .001,
                "removed volume does not equal filled bags plus the saved hopper remainder");
            Check(g.target != null && !g.target.buried && g.s.drives.Count == 0,
                "remote digging sold, collected or failed to expose the quest disk");

            balance = g.money;
            g.Step(45, null);
            Check(g.s.spider.bags == bags && g.s.sold == bags && g.money == balance &&
                Math.Abs(Volume(g) - left) < .001, "depleted work site still producing");
        }

        static void DirectDelivery(Func<State, State> roundTrip)
        {
            var g = Yard("drone");
            int balance = g.money;
            var box = g.Add("box", X, Z);
            int price = g.PiecePrice(box);
            Until(g, () => !string.IsNullOrEmpty(g.s.drone.cargo), "drone did not pick up a box");
            Check(!g.s.items.Contains(box) && g.s.drone.amount == price && g.s.sold == 0 && g.money == balance,
                "duplicated the box or paid before arrival");
            g.s.drone.off = true;
            var next = g.Add("bag", X + 1, Z);
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            Check(g.s.drone.cargo == "box" && g.s.drone.off && g.s.drone.amount == price &&
                Pos.Dist(g.s.site, new Pos(X, Z)) < .01f, "lost in-flight cargo, site or pause request on reload");
            g.Step(40, null);
            Check(string.IsNullOrEmpty(g.s.drone.cargo) && g.s.drone.delivered == 1 &&
                g.s.sold == 1 && g.money == balance + price && g.s.items.Count == 1 && g.s.items[0].id == next.id,
                "did not finish exactly one delivery when stopped in flight");
            g.s.drone.off = false;
            Until(g, () => g.s.sold == 2, "did not resume after restarting the drone");
            Check(g.money == balance + price + g.PiecePrice(next), "wrong payout after restart");
        }

        static void EligibleScrap()
        {
            var g = Yard("drone");
            int balance = g.money;
            g.p.x = X;
            g.p.z = Z;
            var held = g.Add("box", X, Z + 1);
            g.Hold(held);
            var disk = g.Add("disk", X + 4, Z);
            g.s.heroDisk = disk.id;
            var clue = g.Add("clue", X, Z - 4);
            g.ground.Dump(X - 4, Z, 2, 1);
            var buried = g.Add("bag", X - 4, Z, .7f);
            var far = g.Add("box", X + g.DroneReach + 2, Z);
            g.Step(40, null);
            Check(g.held == held && g.s.items.Contains(disk) && g.s.items.Contains(clue) &&
                g.s.items.Contains(buried) && buried.buried && g.s.items.Contains(far) &&
                string.IsNullOrEmpty(g.s.drone.cargo) && g.s.sold == 0 && g.money == balance,
                "took a protected, buried, held or out-of-range item");
        }

        static void SharedTarget()
        {
            var g = Yard("robot", "drone");
            int balance = g.money;
            var bag = g.Add("bag", X, Z);
            g.s.robot = new Pos(X, Z);
            g.Step(30, null);
            Check(g.s.items.Count == 0 && string.IsNullOrEmpty(g.s.drone.cargo) &&
                g.s.sold == 1 && g.money == balance + g.PiecePrice(bag), "shared target was lost or sold twice");
        }

        static void BeltDelivery(Func<State, State> roundTrip)
        {
            var g = Yard("conveyor", "drone");
            int balance = g.money;
            var bag = g.Add("bag", X, Z);
            int price = g.PiecePrice(bag);
            Check(g.BrokenLink < 0, "belt fixture disconnected");
            Until(g, () => g.s.loads.Count > 0, "bypassed the nearer connected conveyor");
            Check(g.s.loads.Count == 1 && g.s.loads[0].amount == price && g.s.loads[0].fromDrone && g.s.items.Count == 0 &&
                string.IsNullOrEmpty(g.s.drone.cargo) && g.s.sold == 0 && g.money == balance,
                "drone paid for or kept the conveyor's parcel");
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            g.Step(20, null);
            Check(g.s.loads.Count == 0 && g.s.drone.delivered == 1 && g.s.drone.earned == price &&
                g.s.sold == 1 && g.money == balance + price,
                "transferred cargo was lost or paid twice");
        }

        static void DisconnectInFlight()
        {
            var g = Yard("conveyor", "drone");
            int balance = g.money;
            int price = g.PiecePrice(g.Add("box", X, Z));
            Until(g, () => g.s.drone.Loaded, "no pickup before rerouting");
            Check(g.s.drone.section == 0 && Conveyor.Move(g, new Pos(1, -4)) && g.BrokenLink == 0,
                "could not disconnect the selected belt");
            g.Step(30, null);
            Check(!g.s.drone.Loaded && g.s.loads.Count == 0 && g.s.sold == 1 && g.money == balance + price,
                "a broken belt stranded the drone or duplicated its cargo");
        }

        static void UpgradeCoverage()
        {
            var g = Yard("spider", "drone");
            float dig = g.SpiderReach, haul = g.DroneReach;
            var fridge = g.Add("fridge", X + 2, Z);
            g.Step(25, null);
            Check(g.s.items.Contains(fridge) && g.s.sold == 0, "stock drone carried heavy equipment");
            for (int i = 0; i < 3; ++i)
                Check(g.Upgrade("spider") && g.Upgrade("drone"), "could not upgrade the machines");
            Check(g.SpiderReach > dig && g.DroneReach > haul, "upgrades did not expand coverage");
            int balance = g.money;
            Until(g, () => g.s.sold == 1, "upgraded drone did not accept the refrigerator");
            Check(g.money == balance + g.PiecePrice(fridge), "wrong sale price for a heavy load");
        }
    }
}
