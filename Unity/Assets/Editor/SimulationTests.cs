using System;
using System.IO;
using System.Xml.Serialization;

namespace LostDrive
{
    // No scene, input devices or test runner are needed. The build can inject
    // its own save serializer. The standalone entry point also makes a deep copy.
    public static class SimulationTests
    {
        public static void Run()
        {
            var serializer = new XmlSerializer(typeof(State));
            Run(state => {
                using (var stream = new MemoryStream())
                {
                    serializer.Serialize(stream, state);
                    stream.Position = 0;
                    return (State)serializer.Deserialize(stream);
                }
            });
        }

        public static void Run(Func<State, State> roundTrip)
        {
            LocaleTests.Run();
            TruckTests.Run();
            ProgressionTests.Run(roundTrip);
            EconomyTests.Run();
            ConveyorTests.Run(roundTrip);
            IndependentLineTests.Run(roundTrip);
            BridgeTests.Run(roundTrip);
            PlacementPanTests.Run();
            BeltShapeTests.Run();
            LineOverviewTests.Run();
            BeltEditingTests.Run(roundTrip);
            BeltRemovalTests.Run(roundTrip);
            ObstacleTests.Run();
            LocomotionTests.Run();
            NeedsTests.Run(roundTrip);
            GrocerTests.Run(roundTrip);
            AchievementTests.Run(roundTrip);
            NightTests.Run(roundTrip);
            PowerTests.Run(roundTrip);
            ArmTests.Run(roundTrip);
            UpgradeTests.Run(roundTrip);
            UpgradeEconomyTests.Run();
            TractionTests.Run();
            AutomationUpgradeTests.Run();
            AutoFleetTests.Run(roundTrip);
            DigbotTests.Run(roundTrip);
            PlantTests.Run(roundTrip);
            ZoneTests.Run(roundTrip);
            HaulerTests.Run(roundTrip);
            MovementAndTerrain();
            TargetSelection();
            CarryAndThrow();
            SalesAndAutomation();
            CartContents(roundTrip);
            FirstDelivery(roundTrip);
            DeliveryPads(roundTrip);
            PauseDeliveries(roundTrip);
            foreach (float oldTime in new[]{3.8f,4f,5f})
            {
                var state = new State { seed=1, random=1, hasTrip=true, first=false, trip=new Trip { elapsed=oldTime } };
                if (oldTime >= 4) { state.income=50; state.batches=1; }
                var legacy = new Game(1, roundTrip(state));
                legacy.Step(TruckRoute.EndTime(0),null);
                Check(legacy.s.batches==1 && legacy.money==50,"legacy delivery paid twice or skipped");
            }
            Dispatcher();
            Loader(roundTrip);
            BladeTests.Run(roundTrip);
            BladeTerrainTests.Run();
            ProtectedFinds(roundTrip);
            CoinTests.Run(roundTrip);
            LandAutomationTests.Run();
            LandTests.Run(roundTrip);
            foreach (int seed in new[] { 1, 3373, 13924 }) FindOriginal(seed, roundTrip);
        }

        static void Check(bool condition, string message)
        {
            if (!condition) throw new Exception("Lost Drive simulation: " + message);
        }

        static void Near(float actual, float expected, string message)
        {
            Check(Math.Abs(actual - expected) < .001f, $"{message} (expected {expected}, got {actual})");
        }

        // Use the real terrain but isolate physics and economy checks from random clutter.
        static Game Yard() => new Game(73, new State { seed = 73, random = 73 });

        static void Stand(Game g, float x, float z)
        {
            g.motion.Stop();
            g.p.x = x;
            g.p.z = z;
            g.p.y = g.ground.Get(x, z);
        }

        static void Fund(Game g, params string[] ids)
        {
            // These fixtures exercise prices and dependencies after the player unlocks the catalogue.
            g.s.bonusXp = Progression.MaxXp;
            foreach (string id in ids)
            {
                int before = g.money;
                g.s.income += Catalog.gear[id].price;
                Check(g.Buy(id) && g.Has(id) && g.money == before, "purchase failed: " + id);
            }
        }

        static Game Reload(Game g, Func<State, State> roundTrip)
        {
            var saved = roundTrip(g.s);
            Check(saved != g.s && saved.items != g.s.items, "save must be independent of live state");
            var heights = g.ground.Save();
            var copy = new Game(999, saved, heights);
            Check(copy.s.seed == g.s.seed && copy.s.random == g.s.random && copy.s.serial == g.s.serial,
                "load changed the seed, generator or item counter");
            Check(copy.money == g.money && copy.weight == g.weight && copy.s.items.Count == g.s.items.Count,
                "load changed money, bag or yard contents");
            var restored = copy.ground.Save();
            Check(heights.Length == restored.Length, "terrain grid size changed");
            for (int i = 0; i < heights.Length; ++i)
                if (heights[i] != restored[i]) throw new Exception("Lost Drive simulation: changed terrain sample " + i);
            return copy;
        }

        static void MovementAndTerrain()
        {
            var g = Yard();
            var start = new Pos(g.p.x, g.p.z);
            g.Step(.2f, new Pos(0, -1));
            float distance = Pos.Dist(g.p, start);
            Check(distance > .5f && g.p.z < start.z, "forward input did not move the player");
            Stand(g, start.x, start.z);
            g.Step(.2f, new Pos(1, -1));
            Near(Pos.Dist(g.p, start), distance, "diagonal speed");
            Stand(g, start.x, start.z);
            var peak = new Pos(11, -3);
            float high = g.ground.Get(peak.x, peak.z);
            g.Step(.05f, null, peak);
            Check(g.s.volume == 0 && high > 5, "shovel reached a distant hill");
            Near(g.ground.Get(peak.x, peak.z), high, "distant terrain changed");
            Stand(g, 3, 4);
            g.Step(1.1f, new Pos(1, 0));
            Check(g.p.y > 0, "player failed to climb");
            Near(g.p.y, g.ground.Get(g.p.x, g.p.z), "player left the surface");
            Stand(g, 45.9f, 23.9f);
            g.Step(.5f, new Pos(1, 1));
            Check(g.p.x <= 46 && g.p.z <= 24, "player left the yard");

            // Drop a steep heap at a tile corner in the empty yard. Settling must
            // move soil across the seam without creating or destroying volume.
            g.ground.Dump(0, 12, .8f, 5);
            float[] before = g.ground.Save();
            for (int i = 0; i < 30; ++i) g.ground.Step(.1f);
            float[] after = g.ground.Save();
            double delta = 0;
            for (int i = 0; i < after.Length; ++i) delta += after[i] - before[i];
            Check(Math.Abs(delta) < .001 && g.ground.Get(0, 12) < 5 && g.ground.Get(1, 12) > 0,
                "settling did not conserve and redistribute soil");
        }

        static void TargetSelection()
        {
            var g=Yard();
            Stand(g,0,0);
            var box=g.Add("box",1,0);
            var bag=g.Add("bag",0,2);
            Check(g.NearPiece()==box,"no nearest target");
            g.focus=bag;
            Check(g.NearPiece()==bag,"aimed target lost to nearer box");
            bag.buried=true;
            Check(g.NearPiece()==box,"buried item still targeted");
            bag.buried=false;
            bag.z=10;
            Check(g.NearPiece()==box,"out of reach item still targeted");
            g.focus=box;
            g.Hold(box);
            Check(g.NearPiece()==null,"target held or distant item");
            var car=g.Add("car",g.reach+.55f+Catalog.sizes["car"].radius-.01f,0);
            Check(g.InReach(car)&&g.NearPiece()==car,"edge of large prop in reach");
            car.x+=.02f;
            Check(!g.InReach(car)&&g.NearPiece()==null,"beyond reach of large prop");
            g.s.tool="crane";
            Check(g.NearPiece()==car,"crane reach lost after switching tools");
        }

        static void CarryAndThrow()
        {
            var g = Yard();
            g.p.yaw = 0;
            var tire = g.Add("tire", 0, 3, 0, 0);
            g.Hold(tire);
            g.Step(.1f, null);
            Check(g.held == tire && tire.y > g.p.y, "tire was not lifted");
            float start = tire.z;
            g.Drop();
            Check(g.held == null && tire.vy > 0, "drop did not launch the tire");
            g.Step(2, null);
            Check(tire.z > start + .5f && tire.roll > 0, "thrown tire did not travel and roll");
            Near(tire.y, g.ground.Get(tire.x, tire.z), "tire did not land");
            var a = g.Add("box", 2, 2);
            var b = g.Add("box", 2, 2);
            g.Step(.05f, null);
            Check(Pos.Dist(a, b) > .8f, "overlapping boxes remained stuck");
            var car = g.Add("car", -2, 2);
            g.Hold(car);
            Check(g.held == null, "car could be lifted by hand");
            Fund(g, "loader", "crane");
            g.Equip("crane");
            g.Hold(car);
            Check(g.held == car && g.Sell() == Catalog.sizes["car"].price && !g.s.items.Contains(car),
                "crane sale left the car in the yard or mispriced it");
        }

        static void SalesAndAutomation()
        {
            var g = Yard();
            g.s.bonusXp = Progression.MaxXp;
            Check(!g.Buy("bag"), "purchased an upgrade without cash");
            g.Add("wire", 0, 2);
            g.Add("can", 0, 2);
            g.Step(.05f, null);
            Check(g.weight == 2 && g.Sell() == 5 && g.money == 5 && g.s.sold == 2, "pickup or sale value");
            Check(g.weight == 0 && g.Sell() == 0, "duplicate sale");
            g.s.income += Catalog.gear["excavator"].price;
            Check(!g.Buy("excavator"), "excavator unlocked before loader");
            Fund(g, "bag", "cart", "conveyor", "sorter", "robot");
            Check(g.capacity == 106 && !g.Buy("bag"), "capacity or duplicate purchase");
            int start = g.money;
            g.Add("wire", 0, 2);
            var robot = g.s.robot;
            var disk = g.Add("disk", robot.x, robot.z);
            var clue = g.Add("clue", robot.x, robot.z);
            var can = g.Add("can", robot.x, robot.z);
            g.Step(.1f, null);
            Stand(g, -.8f, 0);
            Check(g.LoadBelt(), "failed to unload wire");
            g.Step(4, null);
            Check(!g.s.items.Contains(can) && g.s.items.Contains(disk) && g.s.items.Contains(clue),
                "robot failed to distinguish scrap from protected finds");
            Check(g.weight == 0 && g.money == start + 1 + 6, "robot, conveyor or sorter payout");
        }

        static void CartContents(Func<State, State> roundTrip)
        {
            foreach (bool largerBag in new[] { false, true })
            {
                var g = Yard();
                if (largerBag) Fund(g, "bag");
                g.s.inventory[0] = 1;
                Check(g.CartLayers == 0, "cart displayed before purchase");
                Fund(g, "cart");
                int slots = largerBag ? 106 : 86;
                Check(g.capacity == slots && g.CartLayers == 1, "first piece invisible");
                int last = 0, previous = 0;
                for (int i = 0; i <= slots; ++i)
                {
                    g.s.inventory[0] = i;
                    int layers = g.CartLayers;
                    Check(layers >= last && layers <= last + 1 && g.LoadPercent >= previous,
                        "cargo size did not track inventory");
                    Check((i == 0) == (layers == 0) && (i == 0) == (g.LoadPercent == 0) &&
                        (i == slots) == (layers == 8) && (i == slots) == (g.LoadPercent == 100),
                        "cart falsely appeared empty or full");
                    last = layers;
                    previous = g.LoadPercent;
                }
                g = Reload(g, roundTrip);
                Check(g.CartLayers == 8 && g.LoadPercent == 100, "full cart did not survive a reload");
                Check(g.Sell() == slots && g.CartLayers == 0 && g.LoadPercent == 0, "sold cargo stayed visible");
                Fund(g, "conveyor");
                Stand(g, -.8f, 0);
                g.s.inventory[2] = slots / 2;
                Check(g.LoadPercent == 50 && g.CartLayers == 4, "half full");
                Check(g.LoadBelt() && g.CartLayers == 0 && g.LoadPercent == 0 && g.s.loads.Count == 1,
                    "cart did not empty when the load entered the belt");
            }
        }

        static void FirstDelivery(Func<State, State> roundTrip)
        {
            var g = Yard();
            var pad = Catalog.pads[0];
            Check(g.waiting && g.s.first && !g.Accept(2), "first delivery gates");
            g.PreferPad(1);
            Check(g.PreferredPad == 1, "pad selection unavailable before hiring a dispatcher");
            g.PreferPad(-1);
            Check(g.PreferredPad == -1, "could not switch back to automatic pad selection");
            g.Step(.05f, null);
            Check(g.s.hasTrip && g.s.trip.pad == 0 && g.s.trip.type == 0 && !g.s.first &&
                !g.Accept(1) && !g.Has("dispatcher"), "first truck required manual acceptance or an upgrade");
            g.Step(TruckRoute.DropTime(0)-1, null);
            Check(g.s.batches == 0 && g.money == 0 && g.s.items.Count == 0, "delivery paid early");
            g = Reload(g, roundTrip);
            g.Step(2, null);
            Check(g.money == 50 && g.s.batches == 1 && g.ground.Get(pad.x, pad.z) > 0 &&
                g.s.items.Count == Catalog.cargo[0].types.Length, "first load did not dump and pay");
            g = Reload(g, roundTrip);
            g.Step(TruckRoute.EndTime(0) - TruckRoute.DropTime(0), null);
            Check(!g.waiting && !g.s.hasTrip && g.s.trip == null && g.money == 50 && g.s.batches == 1,
                "delivery duplicated or stalled after loading");

            // The next load must rotate through the unlocked types automatically.
            float delay = g.s.arrival - g.s.time;
            Check(delay > 0 && delay <= g.DeliveryDelay && g.s.offer == 1, "missing next delivery");
            g.Step(delay - .25f, null);
            g = Reload(g, roundTrip);
            Check(!g.s.hasTrip && g.s.batches == 1 && g.money == 50, "second truck left early");
            g.Step(.5f, null);
            Check(g.s.hasTrip && g.s.trip.type == 1 && g.s.trip.pad == 1 && g.money == 50,
                "lost scheduled delivery or ignored the emptier pad on reload");
            g.Step(TruckRoute.EndTime(g.s.trip.pad), null);
            Check(!g.s.hasTrip && g.s.offer == 0 && g.s.batches == 2 && g.money == 50 + Catalog.cargo[1].fee &&
                g.s.items.Exists(b => b.kind == "disk"), "missed electronics, repeated bonus or offered locked load");
        }

        static void DeliveryPads(Func<State, State> roundTrip)
        {
            // A legacy yard without a dispatcher may already have a truck at the gate.
            var g = Yard();
            g.s.autoPad = 1;
            g.s.first = false;
            g.s.time = 100;
            g.s.batches = 2;
            for (int i = 0; i < 2; i++)
            {
                var pad = Catalog.pads[i];
                g.ground.Dump(pad.x, pad.z, 5, 6);
            }
            var overflow = Reload(g, roundTrip);
            overflow.Step(2, null);
            Check(overflow.s.hasTrip && overflow.s.trip.pad<0 && overflow.s.batches==2 &&
                overflow.money==0 && overflow.PreferredPad==1, "full bays blocked the field detour or paid early");
            Pos site=overflow.s.trip.Destination;
            float initial=overflow.ground.Get(site.x,site.z);
            float drop=TruckRoute.DropTime(overflow.s.trip);
            overflow=Reload(overflow,roundTrip);
            Check(Pos.Dist(site,overflow.s.trip.Destination)==0 && drop==TruckRoute.DropTime(overflow.s.trip),
                "field destination changed in transit");
            overflow.Step(drop-overflow.s.trip.elapsed+.1f,null);
            Check(overflow.Tipped && overflow.s.batches==3 && overflow.money==Catalog.cargo[0].fee &&
                overflow.ground.Get(site.x,site.z)>initial+1 && overflow.s.items.Count==Catalog.cargo[0].types.Length,
                "overflow truck failed to replenish the destination");
            overflow=Reload(overflow,roundTrip);
            overflow.Step(TruckRoute.EndTime(overflow.s.trip),null);
            Check(!overflow.s.hasTrip && overflow.s.batches==3 && overflow.money==Catalog.cargo[0].fee &&
                overflow.s.items.Count==Catalog.cargo[0].types.Length,"field delivery repeated on reload");

            var expanded = Reload(g, roundTrip);
            Fund(expanded, "lot");
            expanded.Step(.5f, null);
            Check(expanded.s.hasTrip && expanded.s.trip.pad == 2, "truck ignored newly purchased warehouse");
            var freed = Catalog.pads[0];
            g.ground.Dig(freed.x, freed.z, 5, 8);
            g.Step(.5f, null);
            Check(g.s.hasTrip && g.s.trip.pad == 0 && g.PreferredPad == 1 && g.money == 0,
                "did not resume at the newly available pad or lost the preference");
            g.Step(TruckRoute.EndTime(0), null);
            Check(g.s.batches == 3 && g.money == Catalog.cargo[0].fee && g.ground.Get(freed.x, freed.z) > 0,
                "waiting truck did not unload exactly once on the available pad");

            // Clearing the terrain alone must not allow piles of loose props
            // to grow forever. Protected finds and carried items don't block a pad.
            g = Yard();
            g.PreferPad(0);
            for (int i = 0; i < 39; i++) g.Add("can", freed.x, freed.z);
            g.Add("disk", freed.x, freed.z);
            g.Add("clue", freed.x, freed.z);
            Check(g.DispatchPad() == 0, "protected finds filled a pad");
            var bag = g.Add("bag", freed.x, freed.z);
            Check(g.DispatchPad() == 1 && !g.CanUnload(0), "routed a truck onto a cluttered pad");
            g.Hold(bag);
            Check(g.DispatchPad() == 0 && g.CanUnload(0), "did not restore the preferred pad after clearing it");
        }

        static void PauseDeliveries(Func<State, State> roundTrip)
        {
            var g = Yard();
            g.s.deliveryPaused = true;
            g = Reload(g, roundTrip);
            g.Step(8, null);
            Check(g.s.deliveryPaused && !g.s.hasTrip && g.s.batches == 0 && g.money == 0,
                "paused arrivals resumed on reload");
            g.s.deliveryPaused = false;
            g.Step(.5f, null);
            Check(g.s.hasTrip, "truck failed to resume");
            g.s.deliveryPaused = true;
            g.Step(TruckRoute.EndTime(g.s.trip.pad) + g.DeliveryDelay + 1, null);
            Check(!g.s.hasTrip && g.s.batches == 1 && g.money == Economy.FirstLoad &&
                Math.Abs(g.s.arrival - g.s.time - g.DeliveryDelay) < .05f,
                "pause interrupted the active truck or dispatched another");
        }

        static void Dispatcher()
        {
            var g = Yard();
            Check(g.DeliveryDelay == 45, "wrong base delivery interval");
            g.s.arrival = g.s.time + g.DeliveryDelay;
            Fund(g, "dispatcher");
            Check(g.DeliveryDelay == 36 && g.s.arrival - g.s.time == 36, "dispatcher did not shorten pending wait");
            Fund(g, "fleet");
            Check(g.DeliveryDelay == 29 && g.s.arrival - g.s.time == 29, "fleet did not shorten pending wait");
            g.s.time = g.s.arrival;
            g.PreferPad(1);
            g.s.contract = 1;
            g.Reject();
            Check(!g.waiting && g.s.offer == 1, "rejected delivery did not queue the chosen contract");
            g.s.time = g.s.arrival;
            g.Step(TruckRoute.DropTime(1)+.5f, null);
            Check(g.s.hasTrip && g.s.trip.pad == 1 && g.s.trip.type == 1 && g.money == 55,
                "dispatcher or fleet bonus");
            g.Step(TruckRoute.EndTime(1) - TruckRoute.DropTime(1)+.1f, null);
            Check(!g.s.hasTrip && g.s.arrival > g.s.time && g.s.arrival - g.s.time < 31, "fleet delay");
            g.s.time = g.s.arrival;
            var pad = Catalog.pads[1];
            g.ground.Dump(pad.x, pad.z, 4, 5.5f);
            g.Step(.05f, null);
            Check(g.s.hasTrip && g.s.trip.pad == 0 && g.s.trip.type == 1 && g.s.batches == 1 && g.money == 55,
                "dispatcher failed to reroute a contracted delivery");
        }

        static void Loader(Func<State, State> roundTrip)
        {
            var g = Yard();
            Fund(g, "loader");
            g.Equip("loader");
            Stand(g, 9, -3);
            float start = g.ground.Get(11, -3);
            g.Dig(new Pos(11, -3));
            Check(g.s.bucket == 0 && g.ground.Get(11, -3) == start, "stationary loader still dug a hole");
            // Older saves can still contain soil in transit. Deposit it once.
            float volume = g.s.bucket = 2.3f;
            g = Reload(g, roundTrip);
            Check(g.Has("loader") && g.s.tool == "loader", "equipped loader lost on load");
            Stand(g, Catalog.bin.x + 2, Catalog.bin.z);
            g.Dig(Catalog.bin);
            Near(g.s.bucket, volume, "loader dumped onto the recycler or lost the load");
            g.Step(1, null);
            var pad = Catalog.pads[1];
            Stand(g, pad.x + 2, pad.z);
            g.Dig(pad);
            Check(g.s.bucket == 0 && g.ground.Get(pad.x, pad.z) > 0 && g.money == 0,
                "loader failed to move soil without generating money");

            // Push loose scrap into a live belt while passing an exposed disk
            // and a clue. Only the box may enter the processing line.
            int nx=1+(int)(Ground.Width/Ground.Cell),nz=1+(int)(Ground.Depth/Ground.Cell);
            g=new Game(73,new State{seed=73,random=73,deliveryPaused=true},new float[nx*nz]);
            Fund(g,"loader","conveyor");
            g.Equip("loader");
            Stand(g,6,-1);
            g.p.yaw=-UnityEngine.Mathf.PI/2;
            var box=g.Add("box",1.5f,-1);
            var drive=g.Add("disk",3.5f,-1);
            g.s.heroDisk=drive.id;
            var clue=g.Add("clue",2.5f,-1);
            g.Step(4,new Pos(-1,0));
            Check(!g.s.items.Contains(box)&&g.s.sold==1&&g.money==Catalog.sizes["box"].price,"loader to conveyor");
            Check(g.s.drives.Contains(drive.id)&&g.s.clues==1&&!g.s.items.Contains(clue),"quest item touched blade");
            Check(g.p.x>.42f&&g.p.x<1.2f&&g.s.bucket==0,"cutting edge passed through conveyor");
            g=Reload(g,roundTrip);
            g.Step(3,null);
            Check(g.s.sold==1&&g.money==6&&g.ReadDisk(drive.id)!=null&&g.s.found,"blade duplicate payout or lost disk");

            // A complete pass must leave a measurable trench in a real heap,
            // keep its mass on site and never produce a digging reward.
            g=Yard();
            Fund(g,"loader");
            g.Equip("loader");
            Stand(g,0,2);
            g.p.yaw=UnityEngine.Mathf.PI/2;
            var old=g.ground.Save();
            g.Step(3.5f,new Pos(1,0));
            var after=g.ground.Save();
            double moved=0,net=0;
            for(int i=0;i<old.Length;i++)
            {
                net+=after[i]-old[i];
                moved+=Math.Max(0,old[i]-after[i]);
            }
            Check(moved*Ground.Cell*Ground.Cell>1&&Math.Abs(net)<.01,"heap did not move conservatively");
            Check(g.money==0&&g.weight==0&&g.s.volume==0&&g.s.bucket==0,"loader created loot");
            Reload(g,roundTrip); // Includes an exact grid comparison.
        }

        static void ProtectedFinds(Func<State, State> roundTrip)
        {
            var g = Yard();
            g.s.inventory[0] = g.capacity;
            var disk = g.Add("disk", 0, 2);
            g.s.broken.Add(disk.id);
            g.Add("clue", 0, 2);
            var can = g.Add("can", 0, 2);
            g.Step(.1f, null);
            Check(g.s.clues == 1 && g.circle == null && g.pending && g.s.items.Contains(can) && g.weight == g.capacity,
                "full bag blocked clues or disks, or accepted extra scrap");
            Check(g.RepairFee(disk.id)==38 && !g.ReadDisk(disk.id).HasValue && g.pending,
                "incorrect repair quote or unpaid repair consumed the disk");
            g.Sell();
            g = Reload(g, roundTrip);
            Check(g.s.drives.Contains(disk.id) && g.s.broken.Contains(disk.id) && g.s.clues == 1, "lost pending finds");
            Fund(g, "workshop");
            Check(g.RepairFee(disk.id)==0, "computer charged for a workshop repair");
            int before = g.money;
            var result = g.ReadDisk(disk.id);
            int expected = 2 * Catalog.files[(disk.id + g.s.seed) % Catalog.files.Length].gain;
            Check(result.HasValue && result.Value.gain == expected && g.money == before + expected && !g.s.found,
                "workshop repair, false positive or fake disk payout");
            Check(!g.ReadDisk(disk.id).HasValue && !g.pending && !g.s.broken.Contains(disk.id) &&
                g.money == before + expected, "same disk paid twice");
        }

        static void FindOriginal(int seed, Func<State, State> roundTrip)
        {
            var g = new Game(seed);
            Check(g.money == 0 && g.s.tool == "shovel" && g.waiting && g.PreferredPad == -1 &&
                g.circle == null && g.target == null && g.s.heroDisk == 0, "new game " + seed);
            LandTests.OpenCore(g);
            g = Reload(g, roundTrip);
            int id = g.s.heroDisk;
            var origin = g.s.origin;
            Check(g.circle == null && g.target != null && g.target.buried && g.target.depth > 3 &&
                Pos.Dist(g.target, origin) == 0 && !g.ReadDisk(id).HasValue, "deep burial " + seed);
            float radius = float.PositiveInfinity;
            foreach (string clue in new[] { "log", "photo", "witness" })
            {
                Fund(g, clue);
                Check(g.radius < radius && Pos.Dist(g.circle, g.target) <= g.radius, "search radius " + clue);
                radius = g.radius;
            }
            Fund(g, "detector", "scanner", "bag", "cart", "gloves", "loader", "excavator");
            Check(g.detector == g.target, "scanner did not identify the original disk");
            g.Equip("excavator");
            Stand(g, origin.x, origin.z - .35f);
            // Exercise the live input path, including reach, cooldown, exposure and pickup.
            for (int i = 0; i < 350 && !g.s.drives.Contains(id); ++i)
            {
                g.Step(.05f, null, origin);
                if (g.weight == g.capacity) g.Sell();
            }
            Check(g.s.drives.Contains(id) && g.target == null && !g.s.found && g.s.volume > 0,
                "could not excavate the original disk in world " + seed);
            Stand(g, Catalog.pc.x, Catalog.pc.z);
            g = Reload(g, roundTrip);
            Check(g.PlotAvailable(Game.FirstRim) && !g.PlotAvailable(Game.FirstExpansion),
                "unverified drive changed expansion rights");
            var result = g.ReadDisk(id);
            Check(result.HasValue && result.Value.title == "wallet.dat" && g.s.found && !g.ReadDisk(id).HasValue,
                "wallet verification failed in world " + seed);
            g = Reload(g, roundTrip);
            Check(g.s.found && g.s.checkedIds.Contains(id), "victory lost on load");
            if (g.s.hasTrip) g.Step(TruckRoute.EndTime(g.s.trip) - g.s.trip.elapsed + .1f, null);
            int before = g.money, fee = Economy.DeliveryFee(g.s, g.s.offer);
            g.s.time = g.s.arrival;
            g.Step(.05f, null);
            Check(g.s.hasTrip, "post-win automatic delivery blocked");
            g.Step(TruckRoute.DropTime(g.s.trip)+.2f, null);
            Check(g.money == before + fee, "post-win delivery paid incorrectly");
            LandTests.Expand(g,roundTrip);
        }
    }
}
