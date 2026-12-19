using System;
using static LostDrive.Catalog;

namespace LostDrive
{
    public static class IndependentLineTests
    {
        static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception("Independent conveyor: " + message);
        }

        static Game Yard(int cash)
        {
            int w = 1 + (int)(Ground.Width / Ground.Cell), h = 1 + (int)(Ground.Depth / Ground.Cell);
            var state = new State { seed = 73, random = 73, bonusXp = Progression.MaxXp, income = cash, deliveryPaused = true };
            var g = new Game(73, state, new float[w*h]);
            Check(g.Buy("conveyor"), "missing base belt");
            return g;
        }

        static Game Reload(Game g, Func<State, State> roundTrip) =>
            new Game(g.s.seed, roundTrip(g.s), g.ground.Save());

        public static void Run(Func<State, State> roundTrip)
        {
            Purchase(roundTrip);
            SimultaneousSales(roundTrip);
            LocalBranches(roundTrip);
            SideTransfer(roundTrip);
            JoinNewerLine(roundTrip);
            MergedStock(roundTrip);
        }

        static void Purchase(Func<State, State> roundTrip)
        {
            int start = gear["conveyor"].price, price = start + Conveyor.PriceStep;
            var g = Yard(start + gear["arm"].price + price - 1);
            var at = new Pos(-14, -34);
            Check(g.Buy("arm") && g.ArmSection == 0 && Conveyor.LinePrice(g) == price, "initial price or mount");
            Check(!Conveyor.Move(g, at, 0, 1, Conveyor.Local) && g.money == price - 1 &&
                Conveyor.Count(g) == 1, "underfunded purchase");
            g.s.income++;
            Check(!Conveyor.Move(g, at, 0, 1) && !Conveyor.Move(g, at, 0, 1, -3) &&
                !Conveyor.Move(g, bin, 0, 1, Conveyor.Local) &&
                !Conveyor.Move(g, Conveyor.Position(g), 0, 1, Conveyor.Local) &&
                Conveyor.Count(g) == 1 && g.money == price, "invalid placement changed the line or balance");
            Check(Conveyor.Move(g, at, 0, 1, Conveyor.Local) && g.money == 0 && Conveyor.Count(g) == 2 &&
                g.ArmSection == 0 && g.BrokenLink < 0 && Conveyor.Connected(g, 1) &&
                Conveyor.LinePrice(g) == price + Conveyor.PriceStep &&
                Conveyor.NextPrice(g) == Conveyor.Price + Conveyor.PriceStep, "purchase changed arm, price or routing");

            var moved = new Pos(20, -33);
            Check(Conveyor.Move(g, moved, 3, 1) && !Conveyor.Move(g, at, 0, 2, Conveyor.Local),
                "moving an existing line costs money or another line was free");
            g = Reload(g, roundTrip);
            Check(Conveyor.Count(g) == 2 && g.money == 0 && g.ArmSection == 0 &&
                Conveyor.Receiver(g, 0) == -1 && Conveyor.Receiver(g, 1) == Conveyor.Local &&
                Pos.Dist(moved, Conveyor.Position(g, 1)) < .001f && Conveyor.Turns(g, 1) == 3 &&
                Conveyor.Connected(g, 1) && g.BrokenLink < 0, "moved receiver lost on reload");
        }

        static void SimultaneousSales(Func<State, State> roundTrip)
        {
            var g = Yard(5000);
            Check(Conveyor.Move(g, new Pos(-14, -34), 0, 1, Conveyor.Local) &&
                Conveyor.Move(g, new Pos(20, -33), 6, 2, Conveyor.Local), "second local receiver");
            g.RefreshAchievements();
            Check(!g.Earned("line"), "three separate outlets counted as a connected line");
            int before = g.money;
            // Deliberately interleave the outlets in the saved load list.
            g.s.loads.Add(new BeltLoad { section = 2, kind = "box", amount = 6, count = 1, progress = 1.95f, fromDrone = true });
            g.s.loads.Add(new BeltLoad { section = 0, kind = "bag", amount = 9, count = 3, progress = 1.95f });
            g.s.loads.Add(new BeltLoad { section = 1, kind = "wire", amount = 4, count = 1, progress = 1.95f, fromStacker = true });
            g = Reload(g, roundTrip);
            g.Step(.05f, null);
            Check(g.s.loads.Count == 0 && g.money == before + 19 && g.s.sold == 5 &&
                g.s.drone.earned == 6 && g.s.stacker.earned == 4, "concurrent unload lost a payment or machine credit");
            g = Reload(g, roundTrip);
            g.Step(3, null);
            Check(g.money == before + 19 && g.s.sold == 5, "outlet paid twice");
        }

        static void LocalBranches(Func<State, State> roundTrip)
        {
            var g = Yard(5000);
            Check(Conveyor.Move(g, new Pos(-14, -34), 0, 1, Conveyor.Local), "local receiver");
            var straight = Conveyor.Extend(g, 0, 2, 1);
            Check(Conveyor.Move(g, straight, 0, 2, 1), "local extension");
            var side = Conveyor.Extend(g, 2, 3, 1);
            Check(Conveyor.Move(g, side, 2, 3, 1) && Conveyor.HasFeeder(g, 1) &&
                g.BrokenLink < 0, "local junction");
            Check(Conveyor.Move(g, new Pos(33, -8), 2, 0) && g.BrokenLink == 0 &&
                g.NearestSection(side, .1f, true) == 3, "main line outage cut off a remote branch");
            g.RefreshAchievements();
            Check(g.Earned("line"), "three linked sections at a single local receiver did not count");
            int before = g.money;
            g.s.loads.Add(new BeltLoad { section = 0, kind = "box", amount = 6, count = 1 });
            g.s.loads.Add(new BeltLoad { section = 3, kind = "bag", amount = 8, count = 2 });
            g.p.x = straight.x - 1.4f;
            g.p.z = straight.z;
            g.s.inventory[2] = 3;
            int value = g.value;
            Check(g.LoadingSection == 2 && g.LoadBelt() && g.weight == 0, "player could not load remote line");
            g.Step(1.8f, null);
            g = Reload(g, roundTrip);
            Check(g.money == before && g.s.loads.Count == 3 && g.s.loads.Exists(l => l.section == 1) &&
                Conveyor.Receiver(g, 2) == 1 && Conveyor.Receiver(g, 3) == 1 &&
                Conveyor.Connected(g, 2) && Conveyor.Connected(g, 3), "premature sale or lost local merge");
            g.Step(8, null);
            Check(g.s.loads.Count == 1 && g.s.loads[0].section == 0 && g.s.sold == 5 &&
                g.money == before + value + 8, "broken and independent cargo mixed");
        }

        static void SideTransfer(Func<State,State> roundTrip)
        {
            var g = Yard(5000);
            for (int i = 1; i <= 3; i++)
                Check(Conveyor.Move(g, new Pos(4.06f*(i-1), -3.81f), 2, i), "main line");
            var side = Conveyor.Extend(g, 0, 4, 2);
            var remote = new Pos(-14, -34);
            Check(Conveyor.Move(g, remote, 0, 4, Conveyor.Local), "paid outlet");
            int before = g.money;
            // A load about to be sold must now wait its turn at the junction.
            g.s.loads.Add(new BeltLoad { section=4, kind="bag", contents="wire", amount=9, count=3,
                progress=1.95f, fromDrone=true });
            g.s.loads.Add(new BeltLoad { section=3, kind="box", amount=6, count=1, progress=1, fromStacker=true });
            Check(!Conveyor.SetOutlet(g,4,2,remote,0,false) && Conveyor.Receiver(g,4)==Conveyor.Local &&
                g.s.loads[0].progress==1.95f && g.money==before, "unreachable socket changed sale");
            Check(Conveyor.SetOutlet(g,4,2,side,0,false) && Conveyor.Connected(g,4) &&
                Conveyor.Receiver(g,3)==2 && Conveyor.Receiver(g,4)==2, "side outlet displaced main traffic");
            g.Step(.1f,null);
            Check(g.s.loads.Count==2 && g.s.loads.FindAll(l=>l.progress>1 || l.section==2).Count==1 &&
                g.money==before && g.s.sold==0, "simultaneous arrivals overlapped or sold at the junction");
            g = Reload(g,roundTrip);
            g.Step(1.2f,null);
            Check(g.s.loads.Count==2 && g.s.loads.Exists(l=>l.section==2 && l.source==4 && l.contents=="wire") &&
                g.s.loads.Exists(l=>l.section==2 && l.source==3) && g.money==before && g.s.sold==0,
                "both shipments must travel along the shared deck");
            g.Step(8,null);
            g = Reload(g,roundTrip);
            g.Step(2,null);
            Check(g.s.loads.Count==0 && g.money==before+15 && g.s.sold==4 &&
                g.s.drone.earned==9 && g.s.stacker.earned==6, "wrong payment or delivery credit after merge");

            Check(Conveyor.HasOutlet(g,4) && Conveyor.Move(g,remote,0,4), "move merged section");
            g.s.loads.Add(new BeltLoad { section=4, kind="wire", amount=4, count=1 });
            g.Step(3,null);
            Check(!Conveyor.Connected(g,4) && g.s.loads.Count==1 && g.money==before+15,
                "moving away silently enabled local sales");
            Check(Conveyor.SetOutlet(g,4,Conveyor.Local,remote,0,false), "restore paid outlet");
            g = Reload(g,roundTrip);
            g.Step(2,null);
            Check(Conveyor.Receiver(g,4)==Conveyor.Local && g.s.loads.Count==0 && g.money==before+19,
                "could not restore independent sale for free");
        }

        static void JoinNewerLine(Func<State,State> roundTrip)
        {
            var g = Yard(5000);
            var target = new Pos(20,-33);
            Check(Conveyor.Move(g,new Pos(-14,-34),0,1,Conveyor.Local) &&
                Conveyor.Move(g,Conveyor.Extend(g,0,2,1),0,2,1) &&
                Conveyor.Move(g,target,2,3,Conveyor.Local), "two independent lines");
            var main = Conveyor.Extend(g,2,4,3);
            Check(Conveyor.Move(g,main,2,4,3) && g.Buy("arm") && g.MountArm(2), "arm on older branch");
            g.s.armOff = true;
            g.s.extensions[1].receiver = 0; // Legacy implicit link to the previous index.
            g.s.drone.section = 4;
            g.s.loads.Add(new BeltLoad { section=1, source=2, kind="bag", count=2, amount=11, progress=.1f });
            int before = g.money;
            var joint = Conveyor.Extend(g,0,5,3);
            var draft = new BeltShape(g,1,false);
            draft.Translate(joint);
            Check(!Conveyor.CanMerge(g,1,1) && !Conveyor.CanMerge(g,1,2) && Conveyor.CanMerge(g,1,3) &&
                Conveyor.SetOutlet(g,1,3,joint,0,false,draft.parts), "failed to merge older branch as a group");
            g = Reload(g,roundTrip);
            // Follow the physical sections after topological renumbering.
            int root = g.NearestSection(target,.01f), branch = g.NearestSection(joint,.01f);
            int tip = g.NearestSection(draft.parts[2],.01f), straight = g.NearestSection(main,.01f);
            Check(root>0 && branch>root && tip>branch && straight>root &&
                Conveyor.Receiver(g,branch)==root && Conveyor.Receiver(g,tip)==branch &&
                Conveyor.Receiver(g,straight)==root && Conveyor.Connected(g,tip), "wrong routes after reorder");
            Check(g.ArmSection==tip && g.s.drone.section==straight && g.s.loads.Count==1 &&
                g.s.loads[0].section==branch && g.s.loads[0].source==tip, "reorder remapped cargo or machines incorrectly");
            Check(!Conveyor.CanMerge(g,root,tip) && !Conveyor.SetOutlet(g,root,tip,target,2,false) &&
                Conveyor.Receiver(g,root)==Conveyor.Local && g.money==before, "cyclic outlet accepted");
            g.Step(6,null);
            Check(g.money==before+11 && g.s.loads.Count==0, "lost queued shipment when joining a newer line");
        }

        static void MergedStock(Func<State,State> roundTrip)
        {
            var g = Yard(5000);
            Check(Conveyor.Move(g,new Pos(-14,-34),0,1,Conveyor.Local) &&
                Conveyor.Move(g,Conveyor.Extend(g,0,2,1),0,2,1), "stock setup");
            var side = Conveyor.Extend(g,2,3,1);
            int quote = Conveyor.LinePrice(g);
            g.s.income = g.s.cost + quote - 1;
            Check(!Conveyor.SetOutlet(g,3,1,side,2,false) && Conveyor.Count(g)==3 &&
                g.money==quote-1, "underfunded attached outlet");
            g.s.income++;
            Check(Conveyor.SetOutlet(g,3,1,side,2,false) && Conveyor.HasOutlet(g,3) &&
                !Conveyor.HasOutlet(g,2) && g.money==0, "wrong hardware or pricing on direct purchase");
            Check(Conveyor.Remove(g,3) && g.s.spareLines==1 && g.s.spareBelts==0, "lost outlet in storage");
            g = Reload(g,roundTrip);
            Check(!Conveyor.SetOutlet(g,3,1,Conveyor.Position(g,1),2,false) && g.s.spareLines==1 &&
                Conveyor.SetOutlet(g,3,1,side,2,false) && g.s.spareLines==0 && g.money==0 &&
                Conveyor.HasOutlet(g,3) && Conveyor.Connected(g,3), "reuse charged twice or consumed invalid preview");
        }
    }
}
