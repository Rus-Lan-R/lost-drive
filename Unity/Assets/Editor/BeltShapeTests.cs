using System;
using static LostDrive.Conveyor;

namespace LostDrive
{
    public static class BeltShapeTests
    {
        static void Check(bool ok,string message)
        {
            if (!ok) throw new Exception("Belt drag: "+message);
        }

        static void ConnectedShape(Game g,BeltShape shape)
        {
            var parts=shape.parts;
            for (int i=1;i<parts.Length;i++)
            {
                var b=parts[i];
                if (b==null) continue;
                int parent=Receiver(g,i);
                Check(b.receiver==(parent==Local ? Local : parent+1),"receiver changed");
                string problem=Problem(g,b,b.turns,i,b.raised,parts);
                Check(problem==null || !problem.StartsWith("Мешает секция"),"rails overlap "+i+" "+problem);
                if (parent<0) continue;
                var to=parts[parent];
                Check(Linked(i,End(b,b.turns,true),End(to,to.turns,false)),"broken port "+i);
            }
        }

        public static void Run()
        {
            var s=new State { seed=73,random=73,bonusXp=Progression.MaxXp,income=5000,deliveryPaused=true };
            int w=1+(int)(Ground.Width/Ground.Cell),h=1+(int)(Ground.Depth/Ground.Cell);
            var g=new Game(73,s,new float[w*h]);
            Check(g.Buy("conveyor"),"base");
            for (int i=1;i<=5;i++) s.extensions.Add(new BeltSection {
                x=-36+4.06f*(i-1),z=-25,turns=2,receiver=i==1 ? Local : i,raised=i==3
            });
            s.extensions.Add(new BeltSection { x=31,z=-28,turns=0,receiver=Local });

            var group=new BeltShape(g,3,false);
            Check(group.Count==5 && group.parts[0]==null && group.parts[6]==null,"unrelated line moved");
            var target=new Pos(-24,-30);
            group.Move(target,Heading(113),true);
            group.Rotate(1);
            Check(Pos.Dist(group.parts[3],target)<.001f && Degrees(group.parts[1].turns)==158,"rigid pivot");
            Check(Math.Abs(Pos.Dist(group.parts[1],group.parts[5])-16.24f)<.001f,"rigid length");
            ConnectedShape(g,group);
            group.RotateDegrees(-68);
            Check(Degrees(group.parts[2].turns)==90,"free rotation");
            var repivot=new BeltShape(g,5,true,group.parts);
            repivot.Move(repivot.parts[5],2,true);
            Check(Pos.Dist(repivot.parts[1],group.parts[1])==0 && !group.parts[5].raised,"repivot changed draft");

            foreach (int grip in new[]{5,1,3})
            {
                var snake=new BeltShape(g,grip,true);
                var point=Position(g,grip);
                var head=snake.parts[grip];
                for (int j=1;j<=24;j++)
                {
                    var next=new Pos(point.x,point.z-j*.25f);
                    snake.Move(next,head.turns,head.raised);
                    Check(Pos.Dist(next,head)<.001f && snake.parts[3].raised,"lost grip or bridge");
                    ConnectedShape(g,snake);
                }
                Check(snake.parts[5].turns!=snake.parts[1].turns || grip==3,"end did not steer");
                int tail=grip==1 ? 5 : 1;
                Check(snake.parts[tail].z>head.z+1,"tail translated rigidly");
                var old=new Pos(snake.parts[tail].x,snake.parts[tail].z);
                for (int j=0;j<20;j++) snake.Move(head,head.turns,head.raised);
                Check(Pos.Dist(old,snake.parts[tail])==0,"stationary drift");
                var dock=new Pos(head.x+2,head.z+1);
                snake.Translate(dock);
                Check(Pos.Dist(head,dock)==0 && Pos.Dist(new Pos(old.x+2,old.z+1),snake.parts[tail])<.001f,
                    "docking changed the shape");
                snake.RotateDegrees(17);
                ConnectedShape(g,snake);
            }
            Check(Position(g,5).z==-25 && Turns(g,5)==2 && !Raised(g,5),"draft edited save");
            s.extensions.Add(new BeltSection { x=-34.05f,z=-27.82f,turns=0,receiver=2 });
            var fork=new BeltShape(g,5,true);
            fork.Move(new Pos(-15,-21),2,false);
            Check(fork.Count==6 && fork.parts[6]==null && fork.parts[7]!=null,"missing side branch");
            ConnectedShape(g,fork);
            Heights(g);
        }

        static void Heights(Game g)
        {
            var s=g.s;
            s.extensions[3].turns=Heading(89);
            Check(g.BuyArm(5) && g.BuyArm(6),"mount arms");
            var load=new BeltLoad { section=4,progress=.37f,amount=19,count=1,kind="box" };
            s.loads.Add(load);
            int money=g.money;
            var shape=new BeltShape(g,5,true);
            Check(shape.SpanCount==6 && !shape.AllRaised && !shape.AllLowered &&
                !shape.InSpan(0) && !shape.InSpan(6) && !shape.InSpan(-1) && !shape.InSpan(8),"mixed line");
            shape.SetRaised(true);
            Check(shape.AllRaised && !shape.AllLowered && shape.parts[7].raised &&
                !Raised(g,7) && !Raised(g,5),"bulk lift escaped preview");
            Check(shape.SelectSpan(5,5) && shape.SpanCount==1 && shape.InSpan(5),"single pivot");
            shape.SetRaised(false);
            Check(shape.AllLowered && !shape.AllRaised && shape.parts[4].raised,"single pivot lowered neighbour");
            foreach (var ends in new[]{ (4,7), (7,4) })
            {
                Check(shape.SelectSpan(ends.Item1,ends.Item2) && shape.SpanCount==5 &&
                    shape.InSpan(7) && shape.InSpan(1) && shape.InSpan(4) && !shape.InSpan(5) &&
                    shape.AllRaised,"wrong path across fork");
            }
            Check(!shape.SelectSpan(3,6) && !shape.SelectSpan(0,3) && !shape.SelectSpan(-1,7) &&
                !shape.SelectSpan(4,8) && shape.SpanCount==5 && shape.InSpan(7) && !shape.InSpan(5),
                "invalid endpoints changed selection");
            shape.ClearSpan();
            Check(shape.SpanCount==6 && shape.InSpan(5) && !shape.AllRaised,"clear span");
            shape.SetRaised(false);
            Check(shape.AllLowered && Raised(g,3),"bulk lower escaped preview");
            Check(shape.SelectSpan(4,7),"reselect fork");
            shape.SetRaised(true);
            Check(shape.parts[4].turns==Heading(89) && !shape.parts[5].raised &&
                shape.parts[1].raised && shape.parts[7].raised,"span changed heading or sibling");
            ConnectedShape(g,shape);
            Check(MoveGroup(g,shape.parts),"commit branch lift");
            var saved=new BeltShape(g,3,false);
            Check(saved.SelectSpan(7,4) && saved.AllRaised && !Raised(g,5) && !Raised(g,6) && !Raised(g,0),
                "incorrect heights after commit");
            saved.ClearSpan();
            saved.SetRaised(false);
            Check(MoveGroup(g,saved.parts) && new BeltShape(g,7,true).AllLowered,"commit full lower");
            Check(Turns(g,4)==Heading(89) && Position(g,4).z==-25 && g.ArmAt(5)==0 && g.ArmAt(6)==1 &&
                s.loads.Count==1 && s.loads[0]==load && load.section==4 && load.progress==.37f &&
                load.amount==19 && g.money==money,"bulk edit changed equipment or cargo");
        }
    }
}
