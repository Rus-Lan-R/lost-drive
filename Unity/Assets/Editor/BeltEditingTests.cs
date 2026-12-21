using System;
using static LostDrive.Conveyor;

namespace LostDrive
{
    public static class BeltEditingTests
    {
        static void Check(bool ok, string reason)
        {
            if (!ok) throw new Exception("Belt editor: " + reason);
        }
        public static void Run(Func<State,State> roundTrip)
        {
            Docking(roundTrip);
            int w = 1 + (int)(Ground.Width/Ground.Cell), h = 1 + (int)(Ground.Depth/Ground.Cell);
            var s = new State { seed=42, random=42, bonusXp=Progression.MaxXp, income=9000, deliveryPaused=true };
            var g = new Game(42,s,new float[w*h]);
            Check(g.Buy("conveyor"),"base");
            Check(Move(g,new Pos(-35,-25),2,1,Local),"separate");
            for(int i=2;i<=5;i++) Check(Move(g,Extend(g,2,i),2,i),"line");
            // Independent paid outlet facing a running line from the side.
            var inlet=End(Position(g,2),2,false);
            var cross=new Pos(inlet.x+.32f,inlet.z+3.75f);
            Check(MergeTarget(g,6,cross,4)==2 && MergeTarget(g,6,cross,0)==-1,
                "outlet ignores the arrows or misses the T");
            var aligned=SnapOutlet(g,6,new Pos(inlet.x-.15f,inlet.z+2.45f),4,false);
            Check(Math.Abs(aligned.x-inlet.x)<.01f && MergeTarget(g,6,aligned,4)==2 &&
                Problem(g,aligned,4,6,false)==null,"snap failed to clear the main rails");
            Check(MergeTarget(g,6,new Pos(Position(g,2).x,inlet.z+1.6f),2)==-1,
                "parallel lane incorrectly sold its output to a neighbour");
            Check(Move(g,new Pos(17,-32),Heading(328),6,Local),"separate fine rotation");
            var cash=g.money;
            s.loads.Add(new BeltLoad {section=5,amount=13,count=1,kind="bag"});
            var shape=new BeltShape(g,5,true);
            var end=Position(g,5);
            shape.Move(new Pos(end.x,end.z-5),2,false);
            Check(MoveGroup(g,shape.parts)&&Connected(g,5)&&Turns(g,5)!=2,"bent chain");
            var old=new Pos(Position(g,5).x,Position(g,5).z);
            shape.Translate(Catalog.bin);
            Check(!MoveGroup(g,shape.parts)&&Pos.Dist(Position(g,5),old)<.001f,"invalid move not atomic");
            var rigid=new BeltShape(g,3,false);
            rigid.RotateDegrees(11);
            Check(MoveGroup(g,rigid.parts)&&Connected(g,5),"rotate bent chain");
            g=new Game(42,roundTrip(s),g.ground.Save());
            Check(g.money==cash&&g.s.loads.Count==1&&Degrees(Turns(g,6))==328&&
                Degrees(Turns(g,3))==Degrees(rigid.parts[3].turns),"saved degrees or money");
            g.Step(15,null);
            Check(g.money==cash+13&&g.s.loads.Count==0,"cargo not delivered");
            Check(Move(g,new Pos(-14,-36),2,6),"move second outlet");
            Check(Move(g,Extend(g,2,7,6),2,7,6),"new extension");
            var pos=End(Position(g,6),2,false);
            var snapped=SnapJoint(g,new Pos(pos.x+2,pos.z+.15f),2,7,4,false,out int parent);
            Check(parent==6&&Math.Abs(snapped.z-pos.z)<.01f,"snap to available input");
            Check(!Reconnect(g,snapped,2,7,7,false),"cyclic route");
            Check(!Reconnect(g,snapped,2,6,5,false),"removed paid outlet");
            var destination = Extend(g,2,8,6);
            Check(Move(g,Extend(g,Turns(g,5),8,5),Turns(g,5),8,5),"add to first line");
            Check(Reconnect(g,destination,2,8,6,false) && Receiver(g,8)==6 && Connected(g,8),"reconnect to other receiver");
        }

        static void Docking(Func<State,State> roundTrip)
        {
            int w=1+(int)(Ground.Width/Ground.Cell), h=1+(int)(Ground.Depth/Ground.Cell);
            var s=new State { seed=42,random=42,bonusXp=Progression.MaxXp,income=9000,deliveryPaused=true };
            var g=new Game(42,s,new float[w*h]);
            Check(g.Buy("conveyor") && Move(g,new Pos(-35,-25),2,1,Local),"dock setup");
            for(int i=2;i<=4;i++) Check(Move(g,Extend(g,2,i),2,i),"first branch");
            Check(Move(g,new Pos(-30,-36),2,5,Local),"other outlet");
            for(int i=6;i<=10;i++) Check(Move(g,Extend(g,2,i),2,i),"second branch");

            // Grab section 9 of 11 and turn it the wrong way. The two ends
            // of the gap should be repaired together without moving a neighbour.
            var loose=new Pos(-14,-25);
            Check(Move(g,loose,6,8) && !Connected(g,10),"detach middle");
            int cash=g.money;
            s.loads.Add(new BeltLoad {section=9,progress=1,amount=13,count=1,kind="box"});
            g.Step(2,null);
            Check(s.loads.Count==1 && s.loads[0].section==9 && g.money==cash,"broken inlet paid");
            Check(TryDock(g,8,7,6,false,true,out var fit,out int turn) &&
                !BreaksFeeders(g,8,fit,turn) && Pos.Dist(Position(g,8),loose)==0,"repair preview");
            Check(Move(g,fit,turn,8,7) && Connected(g,10) && Connected(g,4),"missed upstream section");
            g=new Game(42,roundTrip(s),g.ground.Save());
            g.Step(14,null);
            Check(g.money==cash+13 && g.s.loads.Count==0,"repaired cargo lost or paid twice");

            // Approach a different branch, then rotate around that new inlet.
            var seat=Extend(g,2,Count(g),4);
            var approach=new Pos(seat.x+1.4f,seat.z+.35f);
            var obstacle=g.Add("box",seat.x,seat.z);
            Check(SnapJoint(g,approach,2,10,9,false,out int parent)==approach && parent==9,
                "magnet pulled onto an obstacle");
            Check(DockAtInlet(g,10,4,approach,false,out fit,out turn) && Problem(g,fit,turn,10)==null &&
                Linked(10,End(fit,turn,true),End(Position(g,4),2,false)),"no alternate fit at blocked inlet");
            g.s.items.Remove(obstacle);
            var snapped=SnapJoint(g,approach,2,10,9,false,out parent);
            Check(parent==4 && Pos.Dist(snapped,seat)<.01f && Receiver(g,10)==9,"nearby inlet missed on drag");
            Check(TryDock(g,10,parent,3,false,false,out var rotated,out turn) && turn==3 &&
                Linked(10,End(rotated,turn,true),End(Position(g,4),Turns(g,4),false)) &&
                Receiver(g,10)==9,"rotation fell back to the saved inlet");
            Check(Reconnect(g,rotated,turn,10,parent,false) && Receiver(g,10)==4 && Connected(g,10) &&
                Connected(g,9) && g.money==cash+13,"selected inlet not committed for free");
            Check(!CanDock(g,8,8) && !CanDock(g,8,9) && !CanDock(g,5,4) &&
                CanDock(g,Count(g),10),"illegal or missing inlet badge");

            // In free mode the numbered badge still offers a straight join
            // or a side branch, with no charge or edits to the running line.
            int next=Count(g);
            Check(DockAtInlet(g,next,9,loose,false,out fit,out turn) && turn==2 &&
                Linked(next,End(fit,turn,true),End(Position(g,9),2,false)),"tap free inlet");
            var inlet=End(Position(g,7),2,false);
            foreach(int side in new[]{-1,1})
            {
                var near=new Pos(inlet.x,inlet.z+side*3);
                Check(DockAtInlet(g,next,7,near,true,out fit,out turn) && (fit.z-inlet.z)*side>0 &&
                    Linked(next,End(fit,turn,true),inlet) && Problem(g,fit,turn,next,true)==null,
                    "branch jumped across the running line");
            }
            Check(!DockAtInlet(g,8,9,loose,false,out _,out _) && Count(g)==next && g.money==cash+13 &&
                Receiver(g,8)==7 && Connected(g,9),"inlet preview changed the network");
        }
    }
}
