using System;

namespace LostDrive
{
    public static class NeedsTests
    {
        static void Check(bool condition, string message)
        {
            if (!condition) throw new Exception("Lost Drive needs: " + message);
        }

        static Game Yard() => new Game(73, new State { seed = 73, random = 73 });

        static void AtBed(Game g)
        {
            g.p.x = Game.Bed.x;
            g.p.z = Game.Bed.z;
        }

        public static void Run(Func<State, State> roundTrip)
        {
            Food(roundTrip);
            Effort();
            MovementAndDigging();
            Sleep(roundTrip);
            OvernightBelt(roundTrip);
            OvernightExcavation();
            SleepThroughDawn();
        }

        static void Food(Func<State, State> roundTrip)
        {
            var legacy = new State { seed = 73, random = 73, time = 240, income = Game.MealPrice };
            var g = new Game(73, roundTrip(legacy));
            Check(g.s.needsReady && g.s.meals == 2 && g.s.satiety == 100 && g.s.energy == 100,
                "legacy save did not receive provisions");
            Check(!g.Eat() && g.s.meals == 2, "wasted food at full satiety");
            g.p.x=Game.Counter.x;g.p.z=Game.Counter.z;
            var lunch=new Basket { sandwiches=1 };
            Check(g.BuyFood(lunch,false) && g.money == 0 && g.s.meals == 3, "meal price or quantity");
            Check(!g.BuyFood(lunch,false) && g.money == 0 && g.s.meals == 3, "bought meal on credit");
            g.s.energy = g.s.satiety = 0;
            g.s.meals = 0;
            g = new Game(73, roundTrip(g.s));
            Check(g.s.energy == 0 && g.s.satiety == 0 && !g.Eat() && g.s.meals == 0,
                "empty stores replenished on reload");
            g.p.x = Game.Bed.x + 10;
            Check(!g.FreeMeal(), "ration away from bed");
            AtBed(g);
            Check(g.FreeMeal() && g.money == 0 && g.s.meals == 1 && !g.FreeMeal(), "daily ration");
            g = new Game(73, roundTrip(g.s));
            AtBed(g);
            Check(!g.FreeMeal() && g.Eat() && g.s.meals == 0 && g.s.energy == 5 && g.s.satiety == 55,
                "ration did not survive reload or could be claimed twice");
            Check(g.Sleep(g.HoursToMorning) && g.FreeMeal(), "ration unavailable on new day");
        }

        static void Effort()
        {
            var g = Yard();
            g.Step(1, null);
            Check(g.s.energy < 100 && g.s.satiety < 100, "time passed without needs");
            float Remaining(float food = 100)
            {
                g.s.energy = 100;
                g.s.satiety = food;
                g.TickNeeds(1);
                return g.s.energy;
            }
            float idle = Remaining();
            g.swing = .3f;
            Check(Remaining() < idle, "digging was free");
            g.swing = 0;
            g.motion.speed = Locomotion.Pace;
            float walk = Remaining();
            Check(walk < idle && Remaining(0) < walk, "no walking or hunger penalty");
            g.motion.running = true;
            Check(Remaining() < walk, "sprint cost");
            g.motion.running = false;
            g.motion.grade = .6f;
            float uphill = Remaining();
            g.motion.pull = .45f;
            Check(uphill < walk && Remaining() < uphill, "hill or loaded cart cost");

            g.motion.grade = g.motion.pull = 0;
            g.s.energy = g.s.satiety = 100;
            Check(g.Vigor == 1 && g.CanRun, "starting pace");
            for (int i = 0; i < 235 * 20; i++) g.TickNeeds(.05f);
            Check(g.s.energy >= 20 && g.s.energy <= 35 && g.s.satiety >= 20 && g.s.satiety <= 30,
                "unexpected cost for a shift on foot");
            Check(g.Vigor < 1 && g.Vigor > .6f, "no gradual slowdown");
            g.TickNeeds(600);
            Check(g.s.energy == 0 && g.s.satiety == 0 && !g.CanRun && Math.Abs(g.Vigor - .6f) < .001f,
                "exhaustion must still allow movement and digging");
        }

        static void MovementAndDigging()
        {
            var rested = Yard();
            var tired = Yard();
            tired.s.energy = tired.s.satiety = 0;
            var north = new Pos(0, -1);
            rested.Step(.4f, north, null, true);
            tired.Step(.4f, north, null, true);
            Check(rested.motion.running && !tired.motion.running, "sprint ignored exhaustion");
            Check(Math.Abs(tired.motion.speed - Locomotion.Pace * tired.Vigor) < .001f &&
                tired.p.z < 2 && tired.p.z > rested.p.z, "walking speed ignored vigor");

            foreach (var g in new[] { rested, tired })
            {
                g.motion.Stop();
                g.p.x = 10;
                g.p.z = -3;
                g.p.y = g.ground.Get(g.p.x, g.p.z);
                g.Dig(new Pos(11, -3));
                Check(g.s.volume > 0, "could not dig");
            }
            Check(tired.cooldown > rested.cooldown &&
                Math.Abs(tired.cooldown * tired.Vigor - rested.cooldown) < .001f, "digging rate ignored vigor");
        }

        static Game FlatYard(params string[] equipment)
        {
            int columns = (int)(Ground.Width / Ground.Cell) + 1;
            int rows = (int)(Ground.Depth / Ground.Cell) + 1;
            var g = new Game(73, new State { seed = 73, random = 73, bonusXp = Progression.MaxXp }, new float[columns * rows]);
            foreach (var id in equipment)
            {
                g.s.income += Catalog.gear[id].price;
                Check(g.Buy(id), "overnight setup " + id);
            }
            AtBed(g);
            return g;
        }

        static void OvernightBelt(Func<State, State> roundTrip)
        {
            var g = FlatYard("conveyor", "arm");
            g.s.loads.Add(new BeltLoad { section = 0, kind = "wire", amount = 4, count = 1, progress = .8f });
            g.s.hasConveyorPosition = true;
            g.s.conveyor = new Pos(12, 7);
            Check(g.Sleep(2) && g.s.loads.Count == 1 && g.money == 0, "sold from a broken line");
            g.s.hasConveyorPosition = false;
            var input = Conveyor.End(Conveyor.Position(g), Conveyor.Turns(g), false);
            var scrap = g.Add("box", input.x + 3.2f, input.z);
            int payout = 4 + g.PiecePrice(scrap);
            int messages = 0;
            string summary = "";
            g.notify = (text, cue, point) => { messages++; summary = text; };
            Check(g.Sleep(2) && g.money == payout && g.s.sold == 2 && g.s.loads.Count == 0 &&
                g.s.awards.armLoads == 1 && g.Earned("sale"), "sleep lost belt or arm production");
            Check(messages == 1 && summary.Contains("+" + Catalog.Cash(payout)), "missing net payout or sale spam");
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            AtBed(g);
            Check(g.Sleep(2) && g.money == payout && g.s.sold == 2, "reload credited the same parcel twice");
        }

        static void OvernightExcavation()
        {
            var g = FlatYard("spider", "drone");
            var site = new Pos(10, -17);
            Check(g.SetWorkSite(site), "remote overnight site");
            g.ground.Dump(site.x, site.z, 1.6f, 1.35f);
            g.s.heroDisk = g.Add("disk", site.x, site.z, .15f).id;
            int bursts = 0;
            g.dust = (at, radius) => bursts++;
            Check(g.Sleep(6) && g.s.volume > 0 && g.s.spider.bags > 0 && g.s.drone.delivered > 0 &&
                g.money > 0 && g.money == g.s.drone.earned && g.s.sold == g.s.drone.delivered,
                "overnight drill and drone did not turn real material into receipts");
            Check(g.target != null && !g.target.buried && g.s.drives.Count == 0 && bursts == 0,
                "overnight excavation lost a protected find or replayed dust effects");
        }

        static void SleepThroughDawn()
        {
            var g = FlatYard("charger", "solar");
            g.s.time = 395; // 04:00. Only the second hour gets partial sunlight.
            g.s.power.grid = 0;
            Check(g.Sleep(2) && g.hour == 6 && Math.Abs(g.s.power.grid - 4.5f) < .01f,
                "night and dawn used one constant solar rate");
        }

        static void Sleep(Func<State, State> roundTrip)
        {
            var g = Yard();
            g.p.x = Game.Bed.x + 10;
            Check(!g.Sleep(2), "slept away from bed");
            AtBed(g);
            Check(!g.Sleep(-2) && !g.Sleep(5) && !g.Sleep(float.NaN) && g.s.restTime == 0, "invalid sleep");
            g.s.time = 255; // 21:00
            g.s.energy = 0;
            g.s.hasTrip = true;
            g.s.trip = new Trip { elapsed = 1, routeVersion = 1 };
            g.motion.speed = g.swing = g.cooldown = 1;
            g.s.bonusXp = Progression.MaxXp;
            g.s.income = Catalog.gear["robot"].price;
            Check(g.Buy("robot"), "robot setup");
            g.robotClock = 1;
            var loose = g.Add("wire", g.s.robot.x, g.s.robot.z);
            int price = g.PiecePrice(loose);
            var held = g.Add("box", g.p.x, g.p.z);
            g.Hold(held);
            Check(g.Sleep(2) && g.s.energy == 24 && g.hour == 23, "short nap");
            Check(g.money == price && g.s.sold == 1 && !g.s.items.Contains(loose) && g.held == held,
                "robot did not sell real scrap or took held cargo");
            Check(g.motion.speed == 0 && g.swing == 0 && g.cooldown == 0, "stale input after waking");
            g.s.upgrades.Add("home");
            Check(g.Sleep(2) && g.s.energy == 54 && g.day == 2, "upgraded bed or midnight");
            g.s.upgrades.Add("house");
            Check(g.Sleep(2) && g.s.energy == 90, "house bonus");
            Check(g.Sleep(g.HoursToMorning) && g.hour == 7 && g.s.energy == 100 && g.s.satiety == 90,
                "morning recovery");
            Check(g.s.time == 255 && g.s.hasTrip && g.s.trip.elapsed == 1 && g.money == price &&
                g.s.sold == 1 && g.s.batches == 0, "sleep repeated a sale or advanced a truck");
            g = new Game(73, roundTrip(g.s));
            Check(g.day == 2 && g.hour == 7 && g.s.restTime == 200 && g.s.satiety == 90 &&
                g.money == price && g.s.sold == 1 && g.held?.id == held.id, "lost rest or receipts on reload");
            AtBed(g);
            g.s.energy = g.s.satiety = 0;
            Check(g.Sleep(6) && g.s.energy == 100 && g.s.satiety == 0, "cannot recover when hungry");
        }
    }
}
