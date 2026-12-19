using System;
using static LostDrive.Catalog;

namespace LostDrive
{
    public static class ArmTests
    {
        static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception("Loading arm: " + message);
        }

        static Game Yard()
        {
            int columns = (int)(Ground.Width / Ground.Cell) + 1;
            int rows = (int)(Ground.Depth / Ground.Cell) + 1;
            var state = new State { seed = 73, random = 73, bonusXp = Progression.MaxXp, deliveryPaused = true, income = gear["arm"].price };
            var g = new Game(73, state, new float[columns * rows]);
            Check(!g.Buy("arm") && state.cost == 0, "bought without conveyor");
            state.upgrades.Add("conveyor");
            Check(g.Buy("arm") && g.money == 0 && !state.armOff, "arm not active after purchase");
            return g;
        }

        static Pos Input(Game g)
        {
            int last = Conveyor.Count(g) - 1;
            return Conveyor.End(Conveyor.Position(g, last), Conveyor.Turns(g, last), false);
        }

        static Piece Scrap(Game g, string kind = "box", float offset = 3.2f)
        {
            Pos inlet = Input(g);
            return g.Add(kind, inlet.x + offset, inlet.z);
        }

        static void Target(Game g, int id)
        {
            g.Step(.65f, null);
            Check(g.Arm != null && g.Arm.target == id && !g.Arm.carrying &&
                g.Arm.elapsed < ArmJob.Grab, "wrong or delayed target");
        }

        static void Until(Game g, float elapsed)
        {
            Check(g.Arm != null && elapsed > g.Arm.elapsed, "unexpected cycle phase");
            g.Step(elapsed - g.Arm.elapsed, null);
        }

        public static void Run(Func<State, State> roundTrip)
        {
            ManyArms(roundTrip);
            SaveAndStop(roundTrip);
            OutermostSection();
            BranchMount(roundTrip);
            BrokenLink();
            BusyInlet();
            Relocation(roundTrip);
            ProtectedItems();
            ContestedTarget();
            Excavation();
            ExtendToHeap(roundTrip);
        }

        static void ManyArms(Func<State,State> roundTrip)
        {
            var g=Yard();
            int price=gear["arm"].price;
            g.s.armSection=0;
            g.s.extraArms=null;
            g=new Game(73,g.s,g.ground.Save());
            Check(g.ArmAt(0)==0 && g.ArmCount==1 && !g.Buy("arm"),"old mount or credit check");
            g.s.income+=10000;
            Check(Conveyor.Move(g,new Pos(-14,-34),0,1,Conveyor.Local) &&
                Conveyor.Move(g,new Pos(-10,-34),0,2,Conveyor.Local),"parallel belts");
            int balance=g.money;
            Check(!g.BuyArm(0) && !g.BuyArm(3) && g.money==balance,"charged invalid install");
            Check(g.BuyArm(1) && g.Buy("arm") && g.ArmAt(1)==1 && g.ArmAt(2)==2 &&
                g.ArmStock==0 && g.money==balance-2*price,"could not equip every branch");
            g.SwitchArm(0);
            var box=g.Add("box",-12,-37);
            var wire=g.Add("wire",-9,-38);
            int amount=g.PiecePrice(box)+g.PiecePrice(wire);
            g.Step(.65f,null);
            Check(g.ArmDisabled(0) && !g.ArmDisabled(1) && !g.ArmDisabled(2) &&
                g.ArmJobAt(1)?.target==box.id && g.ArmJobAt(2)?.target==wire.id,
                "competing arms failed to split targets");
            g.Step(1,null);
            g=new Game(73,roundTrip(g.s),g.ground.Save());
            Check(g.ArmDisabled(0) && g.ArmJobAt(1)?.carrying==true && g.ArmJobAt(2)?.carrying==true &&
                g.s.items.Count==0 && g.s.sold==0,"parallel grabs after reload");
            g.SetArmMount(1,-1,true);
            balance=g.money;
            Check(!g.MountArm(2,1) && g.MountArm(1,1) && g.money==balance,"free remount");
            g.Step(10,null);
            Check(g.s.sold==2 && g.s.awards.armLoads==2 && g.money==balance+amount && g.s.loads.Count==0,
                "two independent arm sales");
            g.s.income=g.s.cost+40*price;
            for(int i=0;i<40;i++)Check(g.Buy("arm"),"artificial purchase limit");
            Check(!g.Buy("arm") && g.money==0 && g.ArmStock==40 && g.ArmCount==43 &&
                g.s.upgrades.FindAll(id=>id=="arm").Count==1,"stock purchase price or duplicate unlock");
        }

        static void SaveAndStop(Func<State, State> roundTrip)
        {
            var g = Yard();
            var car = Scrap(g, "car");
            int price = g.PiecePrice(car);
            Target(g, car.id);
            Until(g, ArmJob.Grab + .1f);
            Check(g.Arm.carrying && g.Arm.kind == "car" && g.s.items.Count == 0 &&
                g.s.loads.Count == 0 && g.money == 0, "grab failed or paid immediately");
            g.s.armOff = true;
            var next = Scrap(g);
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            Check(g.s.armOff && g.Arm != null && g.Arm.carrying && g.Arm.kind == "car",
                "lost stop request or cargo on reload");
            Until(g, ArmJob.Drop + .1f);
            Check(g.s.loads.Count == 1 && g.s.loads[0].amount == price && g.s.loads[0].fromArm &&
                g.money == 0 && g.s.sold == 0, "incorrect belt deposit or early payment");
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            int receipts = 0;
            g.notify = (message, cue, position) => { if (cue=="armSale" && message=="+"+Cash(price)) receipts++; };
            g.Step(2 * ArmJob.End, null);
            Check(receipts == 1 && g.money == price && g.s.sold == 1 && g.s.loads.Count == 0 && g.Arm == null &&
                g.s.items.Count == 1 && g.s.items[0].id == next.id, "duplicate sale or ignored stop request");
            g.s.armOff = false;
            Target(g, next.id);
        }

        static void BranchMount(Func<State,State> roundTrip)
        {
            var g=Yard();
            g.s.income+=1000;
            for(int i=1;i<=3;i++)
                Check(Conveyor.Move(g,Conveyor.Extend(g,2),2,i),"arm branch setup");
            Check(g.ArmSection==3,"arm did not follow its own line");
            var box=Scrap(g,"box",2);
            Target(g,box.id);
            Until(g,ArmJob.Grab+.1f);
            Check(Conveyor.Move(g,Conveyor.Extend(g,0,4,2),0,4,2) &&
                g.ArmSection==3 && g.Arm.carrying,"fork stole arm or its load");
            int balance=g.money, price=g.PiecePrice(box);
            g=new Game(73,roundTrip(g.s),g.ground.Save());
            Check(g.ArmSection==3 && !g.MountArm(2) && g.MountArm(4) &&
                g.ArmSection==4 && g.Arm.carrying && g.money==balance,"lost arm mount or free relocation");
            g.Step(.1f,null);
            Check(g.s.loads.Count==1&&g.s.loads[0].section==4,"arm used wrong feeder");
            g.Step(9,null);
            Check(g.s.sold==1&&g.money==balance+price,"duplicate or missing parcel after fork");
        }

        static void OutermostSection()
        {
            var g = Yard();
            g.s.income += Conveyor.Price;
            Check(Conveyor.Move(g, Conveyor.Extend(g, 1), 1, 1) && g.BrokenLink < 0, "extension setup");
            var box = Scrap(g, "box", 4.2f);
            Target(g, box.id);
            Until(g, ArmJob.Drop + .1f);
            Check(g.s.loads.Count == 1 && g.s.loads[0].section == 1, "bypassed outer section");
            g.Step(1.7f, null);
            Check(g.money == 0 && g.s.loads.Count == 1 && g.s.loads[0].section == 0, "skipped transfer");
            g.Step(3, null);
            Check(g.money == g.PiecePrice(box) && g.s.sold == 1, "linked line payout");
        }

        static void BrokenLink()
        {
            var g = Yard();
            Check(Conveyor.Move(g, new Pos(1, -4)) && g.BrokenLink == 0, "break setup");
            // The box is within reach in both positions, clear of both tracks.
            var box = g.Add("box", -2.2f, -6.2f);
            g.Step(ArmJob.End + 1, null);
            Check(g.Arm == null && g.s.items.Contains(box) && g.s.loads.Count == 0 && g.money == 0,
                "started unloading into a broken line");
            Check(Conveyor.Move(g, spots["conveyor"]) && g.BrokenLink < 0, "reconnect setup");
            Target(g, box.id);
        }

        static void Relocation(Func<State, State> roundTrip)
        {
            var g = Yard();
            var box = g.Add("box",-2.2f,-6.2f);
            Target(g,box.id);
            Check(Conveyor.Move(g,new Pos(1,-4)) && g.Arm==null && g.s.items.Contains(box),
                "a move before grab removed the box");
            Check(Conveyor.Move(g,spots["conveyor"]),"return before grab");
            Target(g,box.id);
            Until(g,ArmJob.Grab+.1f);
            Check(Conveyor.Move(g,new Pos(1,-4)),"move after grab");
            g.Step(5,null);
            Check(g.Arm!=null && g.Arm.carrying && g.s.items.Count==0 && g.s.loads.Count==0 &&
                g.money==0, "cargo lost or paid on broken link after move");
            g = new Game(73,roundTrip(g.s),g.ground.Save());
            Check(Conveyor.Move(g,spots["conveyor"]),"return after grab");
            g.Step(7,null);
            Check(g.Arm==null && g.money==g.PiecePrice(box) && g.s.sold==1,
                "held load duplicated after relocation");
        }

        static void BusyInlet()
        {
            var g = Yard();
            var box = Scrap(g);
            Target(g, box.id);
            Until(g, ArmJob.Drop - .08f);
            g.p.x = -.65f;
            g.p.z = -1;
            g.s.inventory[1] = 1;
            int combined = g.value + g.PiecePrice(box);
            Check(g.LoadBelt(), "manual intake setup");
            g.Step(.16f, null);
            Check(g.Arm != null && g.Arm.carrying && g.s.loads.Count == 1 && g.money == 0,
                "lost cargo or forced deposit on occupied inlet");
            g.Step(5, null);
            Check(g.s.sold == 2 && g.money == combined && g.s.loads.Count == 0, "intake did not resume once");
        }

        static void ProtectedItems()
        {
            var g = Yard();
            var inlet = Input(g);
            var disk = g.Add("disk", inlet.x, inlet.z - 2);
            g.s.heroDisk = disk.id;
            var clue = g.Add("clue", inlet.x, inlet.z - 3);
            var far = Scrap(g, "box", 4.5f);
            g.Step(2 * ArmJob.End, null);
            Check(g.s.items.Contains(disk) && g.s.items.Contains(clue) && g.s.items.Contains(far) &&
                g.Arm == null && g.s.loads.Count == 0 && g.money == 0, "quest items or reach ignored");
        }

        static void ContestedTarget()
        {
            var g = Yard();
            var box = Scrap(g);
            Target(g, box.id);
            g.p.x = box.x;
            g.p.z = box.z - 1.05f;
            g.p.yaw = 0;
            g.Hold(box);
            g.Step(2 * ArmJob.End, null);
            Check(g.held == box && g.s.sold == 0 && g.money == 0 && g.Arm == null &&
                g.s.loads.Count == 0, "stole or copied held item");

            g = Yard();
            var bag = Scrap(g, "bag");
            Target(g, bag.id);
            g.s.robot = new Pos(bag.x, bag.z);
            g.s.upgrades.Add("robot");
            g.Step(.1f, null);
            Check(g.s.sold == 1 && !g.s.items.Contains(bag), "robot missed uncontested grab window");
            g.Step(2 * ArmJob.End, null);
            Check(g.money == sizes["bag"].price && g.s.sold == 1 && g.s.loads.Count == 0,
                "sold robot's target twice");
        }

        static double Volume(Game g)
        {
            double total = 0;
            foreach (float h in g.ground.Save()) total += h;
            return total * Ground.Cell * Ground.Cell;
        }

        static void ExtendToHeap(Func<State, State> roundTrip)
        {
            var g = Yard();
            // The nearest material is 4.7 m from the intake, the peak 5.7 m.
            g.ground.Dump(3.5f, -3, 1.2f, 1);
            double before = Volume(g);
            g.Step(ArmJob.End, null);
            Check(g.Arm == null && g.s.volume == 0 && g.s.sold == 0,
                "stock arm reached distant heap");

            var preview = g.NextArmTarget();
            Check(preview != null && preview.target == 0 && Pos.Dist(Input(g),preview) > 4.3f &&
                g.Arm == null && g.money == 0 && Volume(g) == before, "reach preview changed the yard or missed the pile");
            g.s.income += 370;
            Check(g.Upgrade("arm") && g.money == 0, "first reach upgrade price");
            Target(g, 0);
            Check(Pos.Dist(Input(g), g.Arm) > 4.3f, "did not extend beyond stock reach");
            g.Step(ArmJob.Grab, null);
            Check(g.Arm != null && g.Arm.carrying && Volume(g) < before && g.money == 0,
                "extended scoop failed or paid at the heap");
            g.s.armOff = true;
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            Check(g.Level("arm") == 2 && Math.Abs(g.ArmReach - 6) < .001f &&
                g.Arm != null && g.Arm.carrying, "lost arm extension or cargo on reload");
            int price = g.Arm.amount;
            g.Step((ArmJob.Drop - g.Arm.elapsed) / g.ArmSpeed + .1f, null);
            Check(g.s.loads.Count == 1 && g.s.loads[0].fromArm && g.money == 0,
                "extended arm bypassed the conveyor");
            g.Step(5, null);
            Check(price > 0 && g.money == price && g.s.sold == 1 && g.s.loads.Count == 0,
                "extended arm failed to deliver exactly once");
        }

        static void Excavation()
        {
            var g = Yard();
            g.Step(2 * ArmJob.End, null);
            Check(g.Arm == null && g.s.loads.Count == 0 && g.s.sold == 0 && g.money == 0,
                "passive income on empty ground");
            g.ground.Dump(0, -5, 1.8f, 1);
            g.p.x = 30;
            g.s.time = 315;
            var drive = g.Add("disk",0,-5,.15f);
            g.s.heroDisk = drive.id;
            double before = Volume(g);
            Target(g, 0);
            g.s.armOff = true;
            Until(g, ArmJob.Grab + .1f);
            // Slumping can lower one point but conserves total volume.
            Check(g.Arm.carrying && Volume(g) < before - .001 && g.money == 0, "scoop did not remove material");
            Until(g, ArmJob.Drop + .1f);
            Check(g.s.loads.Count == 1 && g.s.loads[0].kind == "bag" && g.money == 0, "scoop bypassed belt");
            int value = g.s.loads[0].amount;
            g.Step(5, null);
            Check(g.s.items.Contains(drive) && !drive.buried && g.s.drives.Count == 0,
                "off-screen night shift sold or concealed the uncovered disk");
            Check(value > 0 && g.money == value && g.s.loads.Count == 0, "incorrect scoop payout");
        }
    }
}
