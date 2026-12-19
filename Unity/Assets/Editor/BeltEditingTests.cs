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
    }
}
