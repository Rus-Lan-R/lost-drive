using System;
using UnityEngine;
using static LostDrive.Catalog;

namespace LostDrive
{
    public static class ConveyorTests
    {
        static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception("Conveyor: " + message);
        }

        // Isolate belt income and cargo counts from incoming truckloads.
        static State BeltState(int income = 0) =>
            new State { seed = 73, random = 73, deliveryPaused = true, income = income };

        public static void Run(Func<State, State> roundTrip)
        {
            Clearance();
            BuildingSites(roundTrip);
            Rotation(roundTrip);
            SmoothJoins();
            LinkedSections(roundTrip);
            ScanCargo(roundTrip);
            RepeatPurchases(roundTrip);
            Branches(roundTrip);
            IncomingScrap();
            var g = new Game(73, BeltState());
            var at = new Pos(1, -4);
            Check(!Conveyor.Move(g, at) && g.LoadingSection < 0, "used before purchase");

            // Older saves may reconstruct a missing inline position as either
            // null or (0,0). Neither should override the original equipment slot.
            var start = spots["conveyor"];
            g.s.upgrades.Add("conveyor");
            g.s.conveyor = new Pos();
            g = new Game(73, roundTrip(g.s));
            Check(Pos.Dist(Conveyor.Position(g), start) < .001f, "lost legacy position");
            Check(Conveyor.Problem(g, start) == null, "default slot obstructed");
            Check(Conveyor.Connected(g, 0), "default belt must feed the bin");

            foreach (var blocked in new[] { bin, pc, gate, pads[0], pads[1], pads[2],
                         new Pos(11, -3), new Pos(0, 24), new Pos(float.NaN, 1), null })
                Check(!Conveyor.Move(g, blocked), "placed over an obstacle, steep terrain or boundary");
            var box = g.Add("box", at.x, at.z + Conveyor.HalfDepth + .1f);
            Check(!Conveyor.Move(g, at) && !g.s.hasConveyorPosition, "ignored a box under the end of a rail");
            g.s.items.Remove(box);
            var candidate = Conveyor.Suggest(g, g.p);
            Check(candidate != null && Conveyor.Problem(g, candidate) == null, "no useful preview near spawn");

            g.s.inventory[0] = 3;
            Check(Conveyor.Move(g, at) && g.money == 0, "move was not free");
            at.x = 42;
            var moved = new Pos(1, -4);
            Check(Pos.Dist(Conveyor.Position(g), moved) < .001f, "preview mutated the installed position");
            Check(!Conveyor.Move(g, bin) && Pos.Dist(Conveyor.Position(g), moved) < .001f, "invalid move displaced belt");
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            Check(g.s.hasConveyorPosition && Pos.Dist(Conveyor.Position(g), moved) < .001f, "move did not survive save");
            Check(!g.LoadBelt() && g.weight == 3, "loaded from outside the yard reach");
            g.p.x = 3.1f;
            g.p.z = -5;
            int value = g.value;
            g.Step(6, null);
            Check(g.weight == 3 && g.money == 0, "sold backpack without user action");
            Check(g.LoadBelt() && !g.LoadBelt() && g.weight == 0, "failed to unload only once");
            g.Step(6, null);
            Check(g.s.loads.Count == 1 && g.s.loads[0].progress == 1 && g.money == 0 && g.BrokenLink == 0,
                "disconnected belt paid or lost cargo");
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            var fixedAt = Conveyor.Extend(g, 0, 0);
            Check(Conveyor.Move(g, fixedAt, 0) && g.BrokenLink < 0, "auto reconnect");
            g.Step(1, null);
            Check(g.s.loads.Count == 0 && g.money == value && g.s.sold == 3, "buffer failed to resume");
            Check(Conveyor.Move(g, moved), "failed to move back");
            g.s.upgrades.Add("loader");
            g.Equip("loader");
            g.s.bucket = 1;
            g.Dig(moved);
            Check(g.s.bucket == 1 && g.ground.Get(moved.x, moved.z) == 0, "loader buried the conveyor");
        }

        static void BuildingSites(Func<State, State> roundTrip)
        {
            int w = 1 + (int)(Ground.Width / Ground.Cell), h = 1 + (int)(Ground.Depth / Ground.Cell);
            var state = BeltState(12000);
            state.bonusXp = Progression.MaxXp;
            var g = new Game(73, state, new float[w*h]);
            var third = new Pos(-1.5f, -11.5f);
            Check(g.Buy("conveyor") && g.Buy("home") && Conveyor.Problem(g, spots["house"]) == null &&
                Conveyor.Problem(g, pc) == "Мешает постройка", "empty house site or permanent obstacle");
            Check(Conveyor.Move(g, new Pos(-1.3f, -5.75f), 0, 1) && Conveyor.Move(g, third, 0, 2) &&
                Conveyor.Connected(g, 2) && g.BuyArm(2), "third section and arm on future house site");

            int money = g.money;
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            Check(Conveyor.BlockingSection(g, "house") == 2 && !g.Buy("house") && !g.Has("house") &&
                g.money == money && Pos.Dist(Conveyor.Position(g, 2), third) < .001f &&
                Conveyor.Connected(g, 2) && g.ArmSection == 2, "house displaced a saved line or charged for failure");
            var clear = new Pos(1.8f, -7.75f);
            Check(Conveyor.BlockingSection(g, "house", 2, new Pos(.65f,-8.56f), 2) == 2 &&
                Conveyor.BlockingSection(g, "house", 2, clear, 2) == -1 &&
                Conveyor.BlockingSection(g, "house") == 2, "site preview missed edge contact or changed installed belt");
            Check(Conveyor.Move(g, clear, 2, 2) && Conveyor.Connected(g, 2) &&
                g.ArmSection == 2 && Conveyor.BlockingSection(g, "house") == -1 &&
                g.Buy("house") && g.money == money - gear["house"].price, "house still blocked after moving belt");
            Check(Conveyor.Problem(g, third, 0, 2) == "Мешает постройка · Свой дом" &&
                !Conveyor.Move(g, third, 0, 2), "moved back through a built house");

            // The diagonals share a bounding box, but only one clips the workshop corner.
            var shop = spots["workshop"];
            var corner = new Pos(shop.x + 3.4f, shop.z - 3);
            Check(Conveyor.Move(g, corner, 1, 3, Conveyor.Local) &&
                Conveyor.BlockingSection(g, "workshop") == 3 && !g.Buy("workshop"), "missed a diagonal rail");
            Check(Conveyor.Move(g, corner, 7, 3) && Conveyor.BlockingSection(g, "workshop") == -1 &&
                g.Buy("workshop") && Conveyor.Problem(g, corner, 7, 3) == null &&
                !Conveyor.Move(g, corner, 1, 3), "workshop ignored the actual rail angle");

            // On the initial terrain the far end of this site rises into a
            // heap. The straight joint fits on the flat part before the slope.
            var yard = new Game(9719);
            yard.s.income = 12000;
            yard.s.bonusXp = Progression.MaxXp;
            Check(yard.Buy("conveyor") && yard.Buy("arm") &&
                Conveyor.Move(yard, new Pos(-1.3f, -5.75f), 0, 1) &&
                Conveyor.Problem(yard, third, 0, 2) == "Выровняй площадку лопатой" &&
                Conveyor.TryDock(yard, 2, 1, 0, false, true, out var fit, out int turns) && turns == 0 &&
                Conveyor.Move(yard, fit, turns, 2, 1) && Conveyor.Connected(yard, 2) && yard.ArmSection == 2 &&
                Conveyor.BlockingSection(yard, "house") == 2, "straight joint on empty house site");
        }

        static void Clearance()
        {
            int w = 1 + (int)(Ground.Width / Ground.Cell), h = 1 + (int)(Ground.Depth / Ground.Cell);
            var g = new Game(73, BeltState(10000), new float[w*h]);
            g.s.upgrades.Add("conveyor");
            var at = new Pos(-22, -26);
            g.p.x = at.x;
            g.p.z = at.z + .95f;
            var start = new Pos(g.p.x, g.p.z);
            Check(Conveyor.NeedsClearance(g, at, 2, false) && Conveyor.Problem(g, at, 2) == null &&
                !Conveyor.Move(g, at, 2, 1) && Pos.Dist(start, g.p) == 0,
                "preview or rejected purchase moved player");
            var box = g.Add("box", at.x, at.z);
            Check(!Conveyor.Move(g, at, 2) && Pos.Dist(start, g.p) == 0, "ignored scrap under player");
            g.s.items.Remove(box);
            Check(Conveyor.Move(g, at, 2) && Pos.Dist(start, g.p) < .2f &&
                !Conveyor.NeedsClearance(g, at, 2, false) && !YardObstacles.Blocked(g, g.p.x, g.p.z, .37f),
                "did not take a small step clear of the rail");

            Check(Conveyor.Move(g, Conveyor.Extend(g, 2), 2, 1), "clearance extension");
            box = g.Add("box", at.x, at.z);
            var draft = new BeltShape(g, 1, false);
            draft.parts[1].raised = true;
            Check(Conveyor.MoveGroup(g, draft.parts) && Conveyor.Raised(g, 1) && g.s.items.Contains(box),
                "scrap on an unchanged section blocked editing its neighbour");
            g.s.items.Remove(box);

            var moved = new BeltShape(g, 1, false);
            moved.parts[1].raised = false;
            moved.Translate(new Pos(-18, -30));
            g.s.upgrades.Add("cart");
            g.p.x = -18;
            g.p.z = -30;
            g.motion.towing = true;
            g.motion.cartYaw = Mathf.PI / 2;
            g.motion.cart.x = g.p.x - 1.55f;
            g.motion.cart.z = g.p.z;
            g.s.loads.Add(new BeltLoad { section = 1, progress = .4f, amount = 7, count = 1, kind = "box" });
            int money = g.money;
            box = g.Add("box", moved.parts[0].x, moved.parts[0].z);
            Check(!Conveyor.MoveGroup(g, moved.parts) && Pos.Dist(at, Conveyor.Position(g)) == 0,
                "committed a partially obstructed group");
            g.s.items.Remove(box);
            Check(Conveyor.GroupProblem(g, moved.parts, out _) == null &&
                Conveyor.NeedsClearance(g, null, 0, false, moved.parts) &&
                Pos.Dist(g.p, moved.parts[1]) < .001f && g.motion.cart.z == -30,
                "failed group or preview moved player or cart");
            Check(Conveyor.MoveGroup(g, moved.parts) &&
                !YardObstacles.Blocked(g, g.p.x, g.p.z, .37f) &&
                !YardObstacles.Blocked(g, g.motion.cart.x, g.motion.cart.z, .47f) &&
                Pos.Dist(g.p, moved.parts[1]) < 1.2f && g.s.loads.Count == 1 &&
                g.s.loads[0].section == 1 && g.s.loads[0].progress == .4f && g.money == money,
                "moving a line trapped the player, cart or cargo");
        }

        static void ScanCargo(Func<State, State> roundTrip)
        {
            var g = new Game(73, BeltState());
            g.s.upgrades.Add("conveyor");
            g.s.upgrades.Add("sorter");
            g.p.x = -.65f; g.p.z = -1;
            // Most pieces are copper, but the single gold item is worth more.
            g.s.inventory[0] = 2;
            g.s.inventory[2] = 4;
            g.s.inventory[5] = 1;
            int price = g.value, units = g.weight, random = g.s.random;
            Check(g.LoadBelt() && g.weight == 0 && g.s.loads.Count == 1 &&
                g.s.loads[0].contents == "wire", "lost dominant material on unload");

            // Save on either side of the beam while the same bag is still under it.
            g.s.loads[0].progress = BeltScanner.Gate - .03f;
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            Check(!BeltScanner.Sorted(g.s.loads[0]), "sorted before crossing the beam");
            g.Step(.07f, null);
            Check(BeltScanner.Sorted(g.s.loads[0]), "missed the scanner after loading");
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            var load = g.s.loads[0];
            Check(BeltScanner.Sorted(load) && load.kind == "bag" && BeltScanner.Read(load).bale == "balewire",
                "lost the scanned material or replaced the original cargo");
            Check(g.money == 0 && g.s.sold == 0 && load.amount == price && load.count == units,
                "scanner changed or paid the shipment before arrival");
            g.Step(2, null);
            Check(g.s.loads.Count == 0 && g.money == price && g.s.sold == units && g.s.random == random,
                "sorting changed payout, item count or world RNG");

            // Pre-scanner saves can contain a bag already in flight with no contents field.
            g.s.loads.Add(new BeltLoad { kind = "bag", count = 3, amount = 7, progress = 1.1f });
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            var legacy = g.s.loads[0];
            Check(BeltScanner.Sorted(legacy) && BeltScanner.Read(legacy).bale == "baleiron",
                "missing fallback for legacy bags");
            g.Step(1, null);
            Check(g.s.loads.Count == 0 && g.money == price + 7 && g.s.sold == units + 3 && g.s.random == random,
                "legacy load did not keep its original sale");

            // A sealed bag caught by the belt has no inventory to sample.
            var at = Conveyor.Position(g);
            g.Add("bag", at.x, at.z, yaw: 0f);
            g.Step(.05f, null);
            Check(g.s.loads.Count == 1 && g.s.random == random &&
                (g.s.loads[0].contents is "can" or "bottle" or "wire" or "iron"),
                "found bag used world RNG or invented a rare find");
        }

        static void SmoothJoins()
        {
            int width = 1 + (int)(Ground.Width / Ground.Cell), depth = 1 + (int)(Ground.Depth / Ground.Cell);
            var g = new Game(73, BeltState(), new float[width * depth]);
            g.s.upgrades.Add("conveyor");
            var receiver = new Pos(-14, -34);
            Check(Conveyor.Move(g, receiver, 0), "bend setup");

            Check(Game.SpanProgress(.5f, false) == 0 && Game.SpanProgress(.5f, true) == 1 &&
                Math.Abs(Game.SpanProgress(2, false) - Game.SpanProgress(0, true)) < .00001f,
                "load discontinuity at section handoff");

            // A manually offset receiver can be behind the outgoing tangent.
            // Even the tighter rail must advance along the path without folding.
            foreach (var offset in new[] { new Vector3(.45f, 0, -2.75f), new Vector3(-2.75f, 0, .45f) })
            {
                var span = new BeltBend(Vector3.zero, Vector3.left, offset, Vector3.back);
                var start = span.Point(0, out var tangent);
                for (int k = 1; k <= 100; k++)
                {
                    var end = span.Point(k / 100f, out var next);
                    var shift = Vector3.Cross(next - tangent, Vector3.up) * Conveyor.HalfWidth;
                    Check(Vector3.Dot(end - start, tangent) > Math.Abs(Vector3.Dot(shift, tangent)),
                        "inside rail folded at a sideways joint");
                    start = end;
                    tangent = next;
                }
            }

            // Use the same docked positions as the build tool, including the return bend.
            for (int turns = 0; turns < 8; ++turns)
            {
                var at = Conveyor.Extend(g, turns);
                Check(Conveyor.Linked(g, 1, at, turns) && Conveyor.Problem(g, at, turns, 1) == null,
                    "failed to dock at step " + turns);
                var start = at.At(.94f);
                var end = receiver.At(1.24f);
                var heading = (Conveyor.End(at, turns, true).At(start.y) - start).normalized;
                var bend = new BeltBend(start, heading, end, Vector3.back);
                const int samples = 96;
                float step = bend.Length / samples;
                var point = bend.Point(0, out var forward);
                Check(step > 0 && (point - start).magnitude < .001f && (forward - heading).magnitude < .001f,
                    "misaligned bend start at step " + turns);
                for (int j = 1; j <= samples; ++j)
                {
                    var next = bend.Point((float)j / samples, out var tangent);
                    var delta = next - point;
                    Check(delta.y >= -.0001f && delta.y < .025f, "height jump at step " + turns);
                    delta.y = 0;
                    Check(Math.Abs(delta.magnitude - step) < step * .04f, "uneven travel at step " + turns);
                    Check(Vector3.Dot(forward, tangent) > .98f && Vector3.Dot(delta.normalized, tangent) > .98f,
                        "abrupt or reversed heading at step " + turns);
                    point = next;
                    forward = tangent;
                }
                Check((point - end).magnitude < .001f && (forward - Vector3.back).magnitude < .001f,
                    "misaligned bend end at step " + turns);
            }
        }

        static void RepeatPurchases(Func<State, State> roundTrip)
        {
            // Route the belt east, north and back west to exceed the old 20-section cap.
            int width = 1 + (int)(Ground.Width / Ground.Cell), depth = 1 + (int)(Ground.Depth / Ground.Cell);
            var g = new Game(73, BeltState(145), new float[width * depth]);
            Check(!Conveyor.CanExtend(g), "offered extensions before buying the base");
            g.s.upgrades.Add("conveyor");
            Check(!Conveyor.Move(g, new Pos(20, -33), 6, 1) && g.s.cost == 0, "charged for a detached preview");
            for (int i = 1; i <= 24; ++i)
            {
                int turns = i <= 8 ? 2 : i <= 16 ? 0 : 6;
                int price = 145 + 15 * (i - 1);
                var next = Conveyor.Extend(g, turns);
                if (i > 1)
                {
                    g.s.income += price - 1;
                    Check(!Conveyor.CanExtend(g) && !Conveyor.Move(g, next, turns, i) &&
                        g.money == price - 1 && Conveyor.Count(g) == i, "accepted an underfunded purchase");
                    g.s.income++;
                }
                Check(Conveyor.NextPrice(g) == price && Conveyor.CanExtend(g) && g.money == price,
                    "wrong quote for section " + (i + 1));
                Check(Conveyor.Move(g, next, turns, i) && g.money == 0 && !Conveyor.CanExtend(g),
                    "failed to charge exactly the quoted price for section " + (i + 1));
                if (i == 19 || i == 20) g = new Game(73, roundTrip(g.s), g.ground.Save());
                Check(Conveyor.Count(g) == i + 1 && Pos.Dist(next, Conveyor.Position(g, i)) < .001f &&
                    Conveyor.Connected(g, i), "lost a purchased section or its route");
            }
            g.s.loads.Add(new BeltLoad { section = 24, kind = "bag", amount = 9, count = 3 });
            g.Step(42, null);
            Check(g.s.loads.Count == 0 && g.money == 9 && g.s.sold == 3, "lost cargo beyond section 20");
        }

        static void Branches(Func<State, State> roundTrip)
        {
            // A legacy straight run has no routing data. Add a side feed to the
            // same junction as its last section, without relocating that section.
            int width = 1 + (int)(Ground.Width / Ground.Cell), depth = 1 + (int)(Ground.Depth / Ground.Cell);
            var old = BeltState(190);
            old.upgrades.Add("conveyor");
            for (int i = 0; i < 3; ++i)
                old.extensions.Add(new BeltSection { x = 4.06f * i, z = -3.81f, turns = 2 });
            var g = new Game(73, roundTrip(old), new float[width * depth]);
            Check(Conveyor.Connected(g, 3) && Conveyor.Receiver(g, 3) == 2 && Conveyor.NextPrice(g) == 190,
                "legacy chain lost its route or was repriced retroactively");
            var straight = Conveyor.Position(g, 3);
            var spur = Conveyor.Extend(g, 0, 4, 2);
            Check(!Conveyor.Move(g, spur, 0, 4, 4) && g.money == 190 && Conveyor.Count(g) == 4,
                "accepted a self-feeding branch");
            Check(Conveyor.Move(g, spur, 0, 4, 2) && g.money == 0 && Conveyor.NextPrice(g) == 205 &&
                Conveyor.Receiver(g, 4) == 2 && Conveyor.Connected(g, 4) && Conveyor.Connected(g, 3) &&
                Pos.Dist(straight, Conveyor.Position(g, 3)) == 0, "could not dock a paid branch");
            // Sliding the receiver two metres south retains the straight feed
            // but leaves the side branch just beyond the transfer distance.
            var shifted = new Pos(4.06f, -1.81f);
            Check(Conveyor.Linked(3, Conveyor.End(straight, 2, true), Conveyor.End(shifted, 2, false)) &&
                Conveyor.BreaksFeeders(g, 2, shifted, 2), "move preview ignored a side branch");

            // Two simultaneous loads may not both occupy the same transfer path.
            foreach (int section in new[] { 3, 4 })
                g.s.loads.Add(new BeltLoad { section = section, progress = 1, kind = "bag",
                    amount = section * 2, count = section });
            g.Step(.1f, null);
            var transfers = g.s.loads.FindAll(load => load.progress > 1);
            Check(transfers.Count == 1, "merge did not serialize arrivals");
            int source = transfers[0].section;
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            g.Step(.4f, null);
            var crossing = g.s.loads.Find(load => load.section == 2);
            Check(crossing != null && crossing.source == source && crossing.count == source &&
                g.s.loads.Count == 2 && g.money == 0, "lost a source or skipped the junction on reload");
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            Check(Conveyor.Receiver(g, 4) == 2 && g.s.loads.Find(load => load.section == 2)?.source == crossing.source,
                "forgot the branch during transfer");
            g.Step(10, null);
            Check(g.money == 14 && g.s.sold == 7 && g.s.loads.Count == 0, "merged loads lost or duplicated");

            Check(Conveyor.Move(g, new Pos(33, -8), 2, 3) && !Conveyor.Connected(g, 3) &&
                Conveyor.Connected(g, 4) && g.NearestSection(spur, .1f, true) == 4,
                "broken sibling cut off a working branch");
            g.s.loads.Add(new BeltLoad { section = 3, kind = "bag", amount = 11, count = 1 });
            g.p.x = spur.x + 1.25f;
            g.p.z = spur.z;
            g.s.inventory[0] = 2;
            int sale = g.value;
            Check(g.LoadBelt(true, 4), "could not unload onto working branch");
            g.Step(9, null);
            Check(g.s.loads.Count == 1 && g.s.loads[0].section == 3 && g.money == 14 + sale &&
                g.s.sold == 9, "broken branch blocked or was paid with its sibling");
            g.p.x = 0; g.p.z = 2;
            Check(Conveyor.Move(g, straight, 2, 3) && Conveyor.Move(g, spur, 0, 4) &&
                Conveyor.Receiver(g, 4) == 2 && Conveyor.NextPrice(g) == 205, "move reset routing or price");
            g.Step(9, null);
            Check(g.money == 25 + sale && g.s.sold == 10 && g.s.loads.Count == 0,
                "repair failed to release exactly the held load");
        }

        static void LinkedSections(Func<State, State> roundTrip)
        {
            var g = new Game(73, new State { seed = 73, random = 73, deliveryPaused = true, extensions = null, loads = null });
            g.s.upgrades.Add("conveyor");
            Check(Conveyor.Count(g) == 1 && g.s.loads.Count == 0, "legacy migration");
            var bend = Conveyor.Extend(g, 1);
            Check(!Conveyor.Move(g, bend, 1, 1) && g.money == 0 && Conveyor.Count(g) == 1, "free extension");
            g.s.income = Conveyor.Price * 2 + Conveyor.PriceStep;
            Check(!Conveyor.Move(g, Conveyor.Position(g), 0, 1) && g.s.cost == 0, "overlap or invalid charge");
            Check(Conveyor.Move(g, bend, 1, 1) && g.money == Conveyor.NextPrice(g), "bend purchase");
            var last = Conveyor.Extend(g, 0);
            Check(Conveyor.Move(g, last, 0, 2) && g.money == 0 && Conveyor.Connected(g, 2), "third section");
            g.p.x = last.x + 1.5f;
            g.p.z = last.z;
            g.s.upgrades.Add("sorter");
            g.s.inventory[2] = 2;
            var tire = g.Add("tire", g.p.x, g.p.z);
            g.Hold(tire);
            Check(g.LoadingSection == 2 && g.LoadBelt() && !g.LoadBelt() && g.money == 0 && g.weight == 0 &&
                g.held == null && !g.s.items.Contains(tire) && g.s.loads.Count == 1, "mixed shipment");
            g.p.x = 0; g.p.z = 2;
            g.Step(.8f, null);
            var outer = g.s.loads[0];
            Check(outer.section == 2 && outer.progress > BeltScanner.Gate && !BeltScanner.Sorted(outer),
                "scanned a shipment on an upstream section");
            g.Step(1, null);
            Check(g.s.loads[0].section == 1 && g.money == 0, "skipped transfer");
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            Check(Conveyor.Count(g) == 3 && Conveyor.Turns(g, 1) == 1 &&
                g.s.loads[0].section == 1 && g.s.loads[0].progress > 0, "mid-route save");
            g.Step(1.6f, null);
            Check(g.s.loads[0].section == 0 && g.money == 0, "paid before reaching bin");
            g.Step(4, null);
            Check(g.money == 18 && g.s.sold == 3 && g.s.loads.Count == 0, "incorrect final payout");
            Check(Conveyor.Move(g, last, 0, 2) && g.money == 18, "charged for moving an extension");
            var contact = new Pos(last.x+.85f, last.z);
            YardObstacles.Resolve(g, contact);
            Check(contact.x > last.x+1.06f, "walked through extension");
            g.s.upgrades.Add("loader");
            g.Equip("loader"); g.s.bucket = 1; g.Dig(last);
            Check(g.s.bucket == 1, "buried an extension");
        }

        static void IncomingScrap()
        {
            var g = new Game(73, BeltState());
            g.s.upgrades.Add("conveyor");
            var at = Conveyor.Position(g);
            g.p.x = -.65f; g.p.z = -1;
            g.s.inventory[1] = 1;
            var box = g.Add("box", g.p.x, g.p.z);
            g.Hold(box); g.Drop();
            Check(g.weight == 1 && g.held == null && g.s.loads.Count == 1 && g.money == 0,
                "dropping a held box should keep the backpack");
            Check(!g.LoadBelt() && g.weight == 1, "busy intake consumed cargo");
            g.Step(.5f, null);
            Check(g.LoadBelt(), "second load blocked");
            var clue = g.Add("clue", at.x, at.z);
            var disk = g.Add("disk", at.x, at.z);
            var tire = g.Add("tire", at.x, at.z);
            tire.vy = -1; tire.y = 1.5f;
            g.Step(5, null);
            Check(!g.s.items.Contains(tire) && g.s.loads.Count == 0 && g.money == 13 && g.s.sold == 3,
                "dropped tire or queued shipment was lost or paid twice");
            Check(g.s.items.Contains(disk) && g.s.items.Contains(clue), "recycled a protected find");
        }

        static void Rotation(Func<State, State> roundTrip)
        {
            var g = new Game(73, BeltState());
            g.s.upgrades.Add("conveyor");
            var at = new Pos(1, -4);
            Check(Conveyor.Turns(g) == 0, "legacy angle");
            for (int i = 0; i < 8; ++i)
            {
                Check(Conveyor.Move(g, at, i) && Conveyor.Turns(g) == i &&
                    Conveyor.Degrees(i) == 45*i && Pos.Dist(Conveyor.Position(g), at) < .001f,
                    "rotation moved or blocked the belt at step " + i);
                double angle = i * Math.PI / 4;
                var tip = new Pos(at.x - 1.9f*(float)Math.Sin(angle), at.z + 1.9f*(float)Math.Cos(angle));
                var box = g.Add("box", tip.x, tip.z);
                Check(Conveyor.Problem(g, at, i) != null && Conveyor.Problem(g, at, i+2) == null,
                    "rotated end did not clear the box at step " + i);
                var suggested = Conveyor.Suggest(g, at, i+2);
                Check(suggested != null && Pos.Dist(suggested, at) < .001f && Conveyor.Turns(g) == i,
                    "preview used or changed the installed angle");
                g.s.items.Remove(box);
            }
            Check(Conveyor.Move(g, at, -1) && Conveyor.Turns(g) == 7 && Conveyor.Degrees(8) == 0,
                "wraparound");
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            Check(!Conveyor.Move(g, new Pos(45, -4), 2) && Conveyor.Turns(g) == 7 &&
                Pos.Dist(Conveyor.Position(g), at) < .001f, "save or rejected rotation lost the belt");
            Check(Conveyor.Move(g, at, 2), "horizontal placement");
            var contact = new Pos(at.x + 1.9f, at.z);
            YardObstacles.Resolve(g, contact);
            Check(contact.x > at.x + 2.36f, "walked through horizontal belt");
            g.s.upgrades.Add("loader");
            g.Equip("loader");
            g.s.bucket = 1;
            g.Dig(new Pos(at.x + 3.5f, at.z));
            Check(g.s.bucket == 1, "loader buried rotated end");
        }
    }
}
