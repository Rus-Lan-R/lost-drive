using System;

namespace LostDrive
{
    public static class PowerTests
    {
        static readonly float[] flat = new float[(1 + (int)(Ground.Width / Ground.Cell)) *
            (1 + (int)(Ground.Depth / Ground.Cell))];

        static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception("Power: " + message);
        }

        // Isolate each ledger from delivery fees, starting objects and diggable soil.
        static Game Yard(params string[] purchases)
        {
            var g = new Game(73, new State { seed = 73, random = 73, bonusXp = Progression.MaxXp, deliveryPaused = true, income = 100000 }, flat);
            foreach (string id in purchases) Check(g.Buy(id), "purchase " + id);
            return g;
        }

        static Game Reload(Game g, Func<State, State> roundTrip) =>
            new Game(g.s.seed, roundTrip(g.s), g.ground.Save());

        public static void Run(Func<State, State> roundTrip)
        {
            SavedCells(roundTrip);
            Idle();
            Collector(roundTrip);
            LoadedArm(roundTrip);
            ArmBatteries(roundTrip);
            Vehicles(roundTrip);
            Solar();
            Combustion(roundTrip);
            Overnight(roundTrip);
        }

        static void SavedCells(Func<State, State> roundTrip)
        {
            var old = new State { seed = 73, random = 73, deliveryPaused = true, power = null };
            string[] ids = { "robot", "arm", "spider", "drone", "digbot", "stacker", "radar",
                "loader", "excavator", "crane" };
            old.upgrades.Add("conveyor");
            old.upgrades.AddRange(ids);
            var g = new Game(73, old, flat);
            for (int i = 0; i < ids.Length; i++)
            {
                Check(g.LevelOf(ids[i]) == 100, "legacy equipment empty on load: " + ids[i]);
                g.s.power.cells[i] = 7 * i;
            }
            g = Reload(g, roundTrip);
            for (int i = 0; i < ids.Length; i++)
                Check(g.LevelOf(ids[i]) == 7 * i, "battery or fuel level reset on reload: " + ids[i]);
        }

        static void Idle()
        {
            var g = Yard("robot", "conveyor", "arm", "spider", "drone", "digbot", "stacker", "radar", "loader");
            g.s.armOff = g.s.spider.off = g.s.drone.off = g.s.digbot.off = g.s.stacker.off = g.s.radar.off = true;
            g.Equip("loader");
            g.Step(5, null);
            foreach (var id in g.s.upgrades)
                if (id != "conveyor") Check(g.LevelOf(id) == 100, "idle drain: " + id);
        }

        static void Collector(Func<State, State> roundTrip)
        {
            var g = Yard("robot");
            int balance = g.money;
            g.s.power.cells[3] = 0;
            Check(!g.Refill("drone") && !g.Refill("robot") && g.money == balance, "billed missing or full equipment");
            g.s.robot.x = 10;
            var box = g.Add("box", g.s.robot.x + 3, g.s.robot.z);
            g.s.power.cells[0] = 0;
            g.s.cost = g.s.income;
            g.Step(5, null);
            Check(g.s.robot.x == 10 && g.s.items.Contains(box) && g.s.sold == 0 && g.money == 0,
                "empty collector moved or earned money");
            Check(!g.Refill("robot") && g.LevelOf("robot") == 0 && g.money == 0, "charged on credit");
            g.s.income += 500;
            Check(g.Refill("robot") && g.money < 500 && g.LevelOf("robot") > 0, "manual recharge");
            float level = g.LevelOf("robot");
            balance = g.money;
            g.Step(5, null);
            Check(!g.s.items.Contains(box) && g.LevelOf("robot") < level && g.s.sold == 1 &&
                g.money == balance + Catalog.sizes["box"].price, "collector failed to resume");
            balance = g.money;
            g = Reload(g, roundTrip);
            g.Step(5, null);
            Check(g.money == balance && g.s.sold == 1, "duplicate robot sale");
        }

        static void LoadedArm(Func<State, State> roundTrip)
        {
            var g = Yard("conveyor", "arm", "charger", "incinerator");
            var inlet = Conveyor.End(Conveyor.Position(g), 0, false);
            int price = g.PiecePrice(g.Add("box", inlet.x + 2, inlet.z));
            g.s.power.grid = 0;
            g.s.power.cells[1] = .6f; // Enough to grab the box, too little to reach the belt.
            g.Step(8, null);
            Check(g.LevelOf("arm") == 0 && g.Arm != null && g.Arm.carrying &&
                g.s.items.Count == 0 && g.s.loads.Count == 0 && g.s.sold == 0 && g.s.power.waste == 0,
                "arm lost or sold cargo when the battery died");
            g = Reload(g, roundTrip);
            int balance = g.money;
            Check(g.BuySupply(false) && g.money < balance && g.s.power.grid == 100, "grid purchase");
            balance = g.money;
            g.p.x = Game.Bed.x;
            g.p.z = Game.Bed.z;
            Check(g.Sleep(2) && g.Arm == null && g.s.loads.Count == 0 && g.s.sold == 1 &&
                g.money == balance + price && g.s.power.burned + g.s.power.waste == 1,
                "overnight charge did not complete the saved arm job and belt sale exactly once");
        }

        static void ArmBatteries(Func<State, State> roundTrip)
        {
            var g = Yard("conveyor", "arm", "charger");
            Check(Conveyor.Move(g, new Pos(-14,-34), 0, 1, Conveyor.Local) &&
                g.Buy("arm") && g.Buy("arm") && g.ArmSectionAt(1) == 1 && g.ArmSectionAt(2) == -1,
                "expected two mounted arms and one spare");
            Check(g.ArmCharge(1) == 100 && g.ArmCharge(2) == 100 && !g.DrawArmPower(2,.1f),
                "new or stored battery was not full");

            g.s.power.cells[1] = 50;
            g.s.extraArms[0].charge = .01f;
            g.s.extraArms[1].charge = 0;
            Check(g.DrawArmPower(1,.1f) && !g.DrawArmPower(1,.1f) && g.ArmCharge(1) == 0 &&
                g.ArmPowered(0) && g.LevelOf("arm") == 50 && g.NeedsRecharge, "shared battery or stop flag");
            g.s.power.grid = 100;
            g.Step(1,null);
            Check(Math.Abs(g.ArmCharge(0)-52) < .001f && Math.Abs(g.ArmCharge(1)-2) < .001f &&
                g.ArmCharge(2) == 0 && Math.Abs(g.s.power.grid-96) < .001f,
                "station failed to split output equally among installed arms");
            g = Reload(g,roundTrip);
            Check(g.ArmPowered(0) && !g.ArmPowered(1) && g.ArmCharge(1) > 0 && g.NeedsRecharge,
                "second arm restarted below threshold after reload");
            g.Step(4.5f,null);
            Check(g.ArmPowered(1) && !g.NeedsRecharge && g.ArmCharge(2) == 0,
                "second arm failed to restart or spare triggered an alert");

            int slot = Game.ArmSlot(1), price = g.RefillPrice(slot), balance = g.money;
            float first = g.ArmCharge(0);
            Check(price > 0 && g.Refill(slot) && !g.Refill(slot) && g.money == balance-price &&
                g.ArmCharge(0) == first && g.ArmCharge(1) == 100 && g.ArmCharge(2) == 0,
                "manual refill billed twice or filled the wrong arm");
        }

        static void Vehicles(Func<State, State> roundTrip)
        {
            var g = Yard("loader", "excavator", "crane");
            var east = new Pos(1, 0);
            g.p.x = 12;
            g.Equip("excavator");
            g.Step(.8f, east);
            Check(g.p.x > 12 && g.LevelOf("excavator") < 100 && g.LevelOf("loader") == 100 &&
                g.LevelOf("crane") == 100, "driving did not debit just the selected tank");
            int balance = g.money;
            g.s.power.cells[8] = .001f;
            g.Step(.5f, east);
            Check(g.s.tool == "shovel" && g.LevelOf("excavator") == 0 && g.money == balance,
                "empty excavator kept driving or charged player");
            g = Reload(g, roundTrip);
            g.Equip("excavator");
            g.Step(.1f, null);
            Check(g.s.tool == "shovel" && g.LevelOf("excavator") == 0, "equipped an empty excavator");
            int price = g.RefillPrice("excavator");
            Check(g.Refill("excavator") && price > 0 && g.money == balance - price && g.LevelOf("excavator") == 100,
                "manual refuel");
            Check(g.Buy("fuelStation") && g.s.power.fuel == 300 && !g.BuySupply(true), "tank capacity");
            g.s.power.cells[7] = 5;
            g.s.power.fuel = 17;
            balance = g.money;
            g.Equip("loader");
            g.Step(.25f, null);
            Check(g.LevelOf("loader") == 22 && g.s.power.fuel == 0 && g.money == balance,
                "station created fuel, wasted fuel, or spent money automatically");
            g = Reload(g, roundTrip);
            Check(g.s.power.fuel == 0 && g.LevelOf("loader") == 22 && g.BuySupply(true) &&
                g.s.power.fuel == 100 && g.money == balance - g.BarrelCost, "reserve lost or refilled on reload");
        }

        static void Solar()
        {
            var g = Yard();
            Check(!g.Buy("solar") && !g.Buy("incinerator") && !g.BuySupply(false), "missing charger prerequisite");
            Check(g.Buy("charger") && g.s.power.grid == 180 && g.Buy("solar"), "charger purchase");
            g.s.time = 315; // Midnight
            g.Step(5, null);
            Check(g.s.power.grid == 180 && !g.Charging && !g.Burning, "power generated at night");
            g.s.time = 75; // Noon
            g.Step(5, null);
            Check(g.s.power.grid > 180 && !g.Charging, "sun did not fill grid");
            float rate = g.SolarRate;
            Check(g.Upgrade("solar") && g.SolarRate > rate, "solar upgrade did not increase production");
            g.s.power.grid = g.GridLimit - 1;
            g.Step(5, null);
            Check(g.s.power.grid == g.GridLimit && !g.BuySupply(false), "stored excess power");
        }

        static void Combustion(Func<State, State> roundTrip)
        {
            var g = Yard("charger", "incinerator", "gloves");
            g.s.time = 315;
            var heavy = g.Add("tv", 1, 2);
            g.Hold(heavy);
            Check(g.held == heavy && !g.FeedPlant() && g.held == heavy, "burned valuable salvage");
            int balance = g.money, sale = g.PiecePrice(heavy);
            Check(g.Sell() == sale && g.s.power.waste == 1 && g.Sell() == 0 && g.s.power.waste == 1,
                "sale residue missing or duplicated");
            foreach (string kind in new[] { "bag", "box", "tire" })
            {
                var item = g.Add(kind, 1, 2);
                g.Hold(item);
                Check(g.FeedPlant() && g.held == null && !g.s.items.Contains(item) && !g.FeedPlant(),
                    "waste item was not consumed exactly once: " + kind);
            }
            g.s.power.grid = g.GridLimit;
            g.Step(1, null);
            Check(!g.Burning && g.s.power.waste == 16 && g.money == balance + sale && g.s.sold == 1,
                "full grid consumed waste or feedstock sold twice");
            g.s.power.grid = 0;
            g.Step(2, null);
            Check(g.Burning && g.s.power.burned == 1 && g.s.power.waste == 15 &&
                g.s.power.grid > 0 && g.s.power.heat > 0, "no night production");
            g = Reload(g, roundTrip);
            g.Step(2, null);
            Check(g.Burning && Math.Abs(g.s.power.grid + g.s.power.heat - g.YieldPerWaste) < .001f &&
                g.s.power.burned == 1 && g.s.power.waste == 15 && g.money == balance + sale,
                "partial burn lost energy or paid twice after reload");
        }

        static void Overnight(Func<State, State> roundTrip)
        {
            var g = Yard("charger", "robot", "incinerator");
            g.p.x = Game.Bed.x;
            g.p.z = Game.Bed.z;
            g.s.time = 315;
            g.s.robot.x = 10;
            g.s.power.cells[0] = 0;
            g.s.power.grid = 0;
            g.s.power.waste = 1;
            var bag = g.Add("bag", 11, g.s.robot.z);
            int balance = g.money;
            g.Step(1, null);
            Check(g.Charging && g.Burning && !g.PowerReady("robot") && g.s.robot.x == 10,
                "empty worker started before receiving a usable charge");
            g = Reload(g, roundTrip);
            Check(!g.PowerReady("robot") && g.Sleep(2), "charge threshold lost on reload or sleep rejected");
            Check(g.PowerReady("robot") && g.s.sold == 1 && g.money == balance + Catalog.sizes[bag.kind].price &&
                g.s.power.burned + g.s.power.waste == 2, "sleep did not restore, run and pay the collector exactly once");
        }
    }
}
