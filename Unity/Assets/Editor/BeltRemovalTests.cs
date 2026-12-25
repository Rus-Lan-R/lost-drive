using System;
using static LostDrive.Catalog;

namespace LostDrive
{
    public static class BeltRemovalTests
    {
        static void Check(bool ok, string reason)
        {
            if (!ok) throw new Exception("Conveyor removal: " + reason);
        }

        static Game Yard()
        {
            int w = 1 + (int)(Ground.Width / Ground.Cell), h = 1 + (int)(Ground.Depth / Ground.Cell);
            var s = new State { seed=73, random=73, bonusXp=Progression.MaxXp, income=8000, deliveryPaused=true, armOff=true };
            var g = new Game(73,s,new float[w*h]);
            Check(g.Buy("conveyor"),"missing belt");
            return g;
        }

        static void Add(Game g, int parent, int turns)
        {
            int index = Conveyor.Count(g);
            Check(Conveyor.Move(g,Conveyor.Extend(g,turns,index,parent),turns,index,parent),
                "could not add feeder to " + parent);
        }

        public static void Run(Func<State,State> roundTrip)
        {
            TrimBranch(roundTrip,false);
            TrimBranch(roundTrip,true);
            LoadedMiddle(roundTrip);
            RepairGap(roundTrip);
            PromoteAndStore(roundTrip);
            Junction();
            ArmedMerge(roundTrip);
        }

        static void TrimBranch(Func<State,State> roundTrip, bool occupied)
        {
            var g = Yard();
            var trims = new Conveyor.Trims();
            Check(Conveyor.Move(g,new Pos(-14,-34),0,1,Conveyor.Local),"trim outlet");
            Add(g,1,0);
            Add(g,2,0);
            Add(g,2,2); // The second feeder must stay on the junction.
            Check(Conveyor.Move(g,new Pos(20,-33),6,5,Conveyor.Local),"separate line");
            Add(g,3,0); // Section 6 feeds section 3, not its array neighbour.
            g.s.extensions[2].raised = true;
            var bridge = Conveyor.Position(g,3);
            var end = Conveyor.Position(g,6);
            Check(g.BuyArm(6) && g.BuyArm(5) && (!occupied || g.BuyArm(4)),"trim mounts");
            g.s.arm = new ArmJob { carrying=true, kind="box", amount=6 };
            g.s.loads.Add(new BeltLoad { section=6, kind="wire", count=1, amount=7 });
            int price = Conveyor.NextPrice(g);
            g.s.income = g.s.cost;
            Check(!Conveyor.CanTrim(g,0) && !Conveyor.CanTrim(g,5) && !Conveyor.CanTrim(g,3) &&
                trims.Take(g,6,out int next) && next==3 && g.ArmSection==3 &&
                trims.Take(g,3,out next) && next==2 && !trims.Take(g,2,out next) && next==2,
                "held removal crossed the junction or changed branches");
            Check(g.s.spareBelts==2 && g.ArmSection==(occupied ? -1 : 3) && g.ArmAt(4)==1 &&
                g.s.loads[0].section==2 && g.s.loads[0].amount==7 && !trims.CanRestore(g,3),
                "trim lost inventory, cargo, or arm");

            var block = new Piece { id=99, kind="bag", x=bridge.x, z=bridge.z };
            g.s.items.Add(block);
            Check(!trims.Restore(g,2,out _) && g.s.spareBelts==2,"restored through debris");
            g.s.items.Remove(block);
            g.s.spareBelts = 0;
            Check(!trims.CanRestore(g,2),"offered paid undo");
            g.s.spareBelts = 2;
            Check(trims.Restore(g,2,out int joint) && joint==5 && Conveyor.SamePose(g,5,bridge,0,true) &&
                trims.Restore(g,joint,out int tip) && tip==6 && Conveyor.SamePose(g,6,end,0,false) &&
                !trims.CanRestore(g,tip),"could not undo the exact branch");
            g = new Game(73,roundTrip(g.s),g.ground.Save());
            Check(g.BrokenLink<0 && Conveyor.Receiver(g,3)==2 && Conveyor.Receiver(g,5)==2 &&
                Conveyor.Receiver(g,6)==5 && g.ArmSection==6 && g.Arm?.amount==6 && g.ArmAt(4)==1 &&
                g.ArmAt(3)==(occupied ? 2 : -1) && g.s.spareBelts==0 && g.s.loads.Count==1 &&
                g.money==0 && Conveyor.NextPrice(g)==price,"trim undo changed routes, mounts, or price");
        }

        static void RepairGap(Func<State,State> roundTrip)
        {
            var g = Yard();
            Check(Conveyor.Move(g,new Pos(-14,-34),0,1,Conveyor.Local),"repair outlet");
            Add(g,1,0);
            Add(g,2,0);
            Add(g,3,0);
            Add(g,1,2); // A working side branch on the very same outlet.
            Check(Conveyor.Move(g,new Pos(20,-33),6,6,Conveyor.Local),"other outlet");
            Check(g.Buy("arm") && g.MountArm(4),"repair intake");
            Check(g.BuyArm(6) && g.BuyArm(5),"arms on unrelated and sibling lines");
            g.s.extraArms[0].job = new ArmJob { kind="bag", elapsed=.5f };
            g.s.drone.section = 4;
            g.s.income = g.s.cost;
            var location = Conveyor.Position(g,2);
            var intake = Conveyor.Position(g,4);
            g.s.loads.Add(new BeltLoad { section=3, source=4, kind="bag", amount=9, count=2, progress=.1f });
            g.s.loads.Add(new BeltLoad { section=6, kind="wire", amount=4, count=1 });
            Check(Conveyor.Remove(g,2) && g.BrokenLink==2 && g.ArmSection==3 &&
                Conveyor.Connected(g,4) && Conveyor.Connected(g,5) && g.ArmAt(5)==1 &&
                g.ArmAt(4)==2 && g.ArmJobAt(1)?.elapsed==.5f,"repair setup");
            g.s.extensions[2].receiver = 0; // Implicit link across the insertion point.
            Check(Conveyor.GapAfter(g,1,location,0)==2 &&
                Conveyor.GapAfter(g,1,location,4)<0 &&
                Conveyor.GapAfter(g,Conveyor.Local,location,0)<0 &&
                Conveyor.GapAfter(g,0,location,0)<0,"wrong socket for repair");
            Check(Conveyor.Move(g,location,0,6,1,true) && Conveyor.Count(g)==7 &&
                g.s.spareBelts==0 && g.money==0,"repair failed or charged twice");
            g = new Game(73,roundTrip(g.s),g.ground.Save());
            Check(g.BrokenLink<0 && Conveyor.Receiver(g,3)==2 && Conveyor.Receiver(g,4)==3 &&
                Conveyor.Raised(g,2) && Conveyor.Receiver(g,5)==1 &&
                Conveyor.Receiver(g,6)==Conveyor.Local,"repair stole or broke another route");
            Check(g.ArmSection==4 && g.s.drone.section==4 && Pos.Dist(intake,Conveyor.Position(g,4))<.001f &&
                g.ArmAt(6)==1 && g.ArmAt(5)==2 && g.ArmJobAt(1)?.elapsed==.5f &&
                g.s.loads[0].section==3 && g.s.loads[0].source==4 && g.s.loads[1].section==6,
                "insertion shifted a machine or parcel onto a different belt");
            g.Step(10,null);
            Check(g.s.loads.Count==0 && g.money==13 && g.s.sold==3,"payment after gap repair");
        }

        static void ArmedMerge(Func<State,State> roundTrip)
        {
            var g = Yard();
            Check(Conveyor.Move(g,new Pos(-14,-34),0,1,Conveyor.Local) &&
                Conveyor.Move(g,new Pos(20,-33),0,2,Conveyor.Local) &&
                g.BuyArm(2) && g.BuyArm(1),"arm both outlets");
            g.s.arm = new ArmJob { carrying=true, kind="wire", amount=9, elapsed=2 };
            g.s.extraArms[0].job = new ArmJob { carrying=true, kind="box", amount=6, elapsed=2 };
            Add(g,1,0);
            Check(g.ArmAt(3)==1 && g.ArmAt(1)<0 && g.ArmAt(2)==0 &&
                g.ArmJobAt(1)?.elapsed==ArmJob.Drop && g.Arm?.elapsed==2,
                "extension moved the wrong arm or interrupted the other claw");
            Check(Conveyor.Remove(g,3) && g.ArmAt(1)==1 && g.ArmAt(2)==0 &&
                g.ArmJobAt(1)?.carrying==true,"removing the extension lost the second arm");

            // The younger receiver moves ahead of the incoming line in save order.
            // Its first-purchased arm must yield to the one already on the new tip.
            int cash = g.money;
            var joint = Conveyor.Extend(g,0,3,2);
            Check(Conveyor.SetOutlet(g,1,2,joint,0,false) && Conveyor.Receiver(g,2)==1 &&
                !Conveyor.CanTrim(g,2) && g.ArmAt(2)==1 && g.ArmAt(1)<0 && g.ArmSectionAt(0)<0 && g.ArmStock==1,
                "occupied merge replaced the incoming arm");
            g = new Game(73,roundTrip(g.s),g.ground.Save());
            Check(g.ArmCount==2 && g.ArmAt(2)==1 && g.ArmStock==1 &&
                g.Arm?.carrying==true && g.Arm.amount==9 && g.ArmJobAt(1)?.amount==6,
                "stored claw or incoming cargo lost on reload");
            g.Step(6,null);
            Check(g.money==cash+6 && g.s.sold==1 && g.Arm?.carrying==true &&
                !g.MountArm(2,0) && g.MountArm(0,0),"stored arm sold early or could not remount");
            g.Step(6,null);
            Check(g.money==cash+15 && g.s.sold==2 && g.s.loads.Count==0 && g.ArmStock==0,
                "arm cargo missing or paid twice after remount");
        }

        static void LoadedMiddle(Func<State,State> roundTrip)
        {
            var g = Yard();
            Check(Conveyor.Move(g,new Pos(-14,-34),0,1,Conveyor.Local),"independent outlet");
            Add(g,1,0);
            Add(g,2,0);
            Check(g.Buy("arm") && g.MountArm(3),"arm at intake");
            g.s.extensions[2].receiver = 0; // Legacy implicit continuation.
            g.s.drone.section = 3;
            g.s.loads.Add(new BeltLoad { section=2, kind="bag", count=1, amount=7, fromDrone=true });
            g.s.loads.Add(new BeltLoad { section=3, kind="wire", count=2, amount=9, progress=1.4f });
            g.s.loads.Add(new BeltLoad { section=1, kind="box", count=1, amount=4, source=2, progress=.6f });
            int price = Conveyor.NextPrice(g), line = Conveyor.LinePrice(g);
            g.s.income = g.s.cost;
            Check(Conveyor.Remove(g,2) && Conveyor.Receiver(g,2)==1 && g.BrokenLink==2 &&
                g.s.drone.section==2 && g.ArmSection==2, "middle removal lost its neighbours");
            Check(g.money==0 && g.s.loads[0].section==1 && g.s.loads[1].section==2 &&
                g.s.loads[1].progress==1 && g.s.loads[2].source==0, "mid-transfer cargo");
            g = new Game(73,roundTrip(g.s),g.ground.Save());
            Check(g.s.spareBelts==1 && Conveyor.CanExtend(g) && Conveyor.NextPrice(g)==0 &&
                Conveyor.AfterNextPrice(g)==price && Conveyor.LinePrice(g)==line,
                "warehouse or prices changed on reload");
            Check(!Conveyor.Move(g,bin,0,3,2) && g.s.spareBelts==1,"invalid preview consumed spare");
            Check(Conveyor.Move(g,Conveyor.Extend(g,0,2,1),0,2,1),"repair middle joint");
            Add(g,2,0);
            Check(g.money==0 && g.s.spareBelts==0 && Conveyor.NextPrice(g)==price &&
                !Conveyor.CanExtend(g),"reused spare affected price or balance");
            g.Step(10,null);
            Check(g.s.loads.Count==0 && g.s.sold==4 && g.money==20 && g.s.drone.earned==7,
                "remapped cargo was lost or sold twice");
        }

        static void PromoteAndStore(Func<State,State> roundTrip)
        {
            var g = Yard();
            var remote = new Pos(-14,-34);
            Check(Conveyor.Move(g,remote,0,1,Conveyor.Local,true),"raised outlet");
            Add(g,0,1); // A primary feeder bought after an unrelated outlet.
            var feeder = Conveyor.Position(g,2);
            int cash = g.money, line = Conveyor.LinePrice(g), extension = Conveyor.NextPrice(g);
            Check(Conveyor.Remove(g,0) && Conveyor.Receiver(g,0)==-1 &&
                Pos.Dist(feeder,Conveyor.Position(g))<.001f && Conveyor.Receiver(g,1)==Conveyor.Local &&
                g.s.spareBelts==1,"promotion displaced an unrelated line");
            Check(Conveyor.Remove(g,0) && g.s.baseLocal && Conveyor.Connected(g,0) &&
                Conveyor.Raised(g,0) && Pos.Dist(remote,Conveyor.Position(g))<.001f &&
                g.s.spareLines==1,"independent outlet lost after removing primary");
            g.s.loads.Add(new BeltLoad { section=0, kind="bag", amount=8, count=2 });
            g = new Game(73,roundTrip(g.s),g.ground.Save());
            Check(!Conveyor.Remove(g,0) && Conveyor.Count(g)==1 && g.money==cash,
                "dropped the last shipment");
            g.Step(3,null);
            Check(g.money==cash+8 && Conveyor.Remove(g,0) && g.s.baseStored && !g.s.baseLocal &&
                Conveyor.Count(g)==0 && !Conveyor.Remove(g,0),"could not store last belt");
            g = new Game(73,roundTrip(g.s),g.ground.Save());
            Check(!Conveyor.Move(g,bin,0) && !Conveyor.Move(g,remote,0,0,Conveyor.Local) &&
                Conveyor.Count(g)==0 && Conveyor.Move(g,spots["conveyor"],0) &&
                Conveyor.Receiver(g,0)==-1 && Conveyor.LinePrice(g)==0,"base restore");
            Check(Conveyor.Move(g,remote,0,1,Conveyor.Local),"restoring local receiver");
            Add(g,1,0);
            Check(g.money==cash+8 && Conveyor.LinePrice(g)==line && Conveyor.NextPrice(g)==extension &&
                g.s.spareLines==0 && g.s.spareBelts==0,"double credit after unpacking");
        }

        static void Junction()
        {
            var g = Yard();
            Check(Conveyor.Move(g,new Pos(-14,-34),0,1,Conveyor.Local),"junction outlet");
            Add(g,1,0);
            Add(g,1,2);
            Check(g.Buy("arm") && g.MountArm(3),"mount on sibling");
            Check(Conveyor.Remove(g,1) && Conveyor.Receiver(g,1)==Conveyor.Local &&
                Conveyor.Receiver(g,2)==1 && g.ArmSection==2 && g.s.spareLines==0,
                "lost a sibling or cloned the receiver");
            g.s.arm = new ArmJob { carrying=true, amount=9, kind="wire" };
            Check(Conveyor.Remove(g,2) && g.ArmSection==1 && g.Arm?.carrying==true &&
                g.Arm.amount==9 && g.Arm.elapsed==ArmJob.Drop,"claw lost cargo during remount");
            Check(Conveyor.Remove(g,0) && !Conveyor.Remove(g,0) && g.ArmSection==0,
                "could store a loaded arm without a destination");
        }
    }
}
