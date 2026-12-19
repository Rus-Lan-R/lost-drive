using System;
using static LostDrive.Catalog;

namespace LostDrive
{
    public static class ObstacleTests
    {
        static void Check(bool ok,string message)
        {
            if(!ok)throw new Exception("Yard collision: "+message);
        }

        static void OldYard()
        {
            var old=new State {seed=73,random=73,hasWaypoint=true,waypoint=new Pos(-4.95f,-2.2f)};
            old.upgrades.AddRange(new[]{"workshop","fleet","conveyor"});
            old.hasConveyorPosition=true;
            old.conveyor=new Pos(1,-4);
            old.items.Add(new Piece {id=1,kind="car",x=spots["workshop"].x,z=spots["workshop"].z});
            old.items.Add(new Piece {id=2,kind="disk",x=-20.1f,z=-6,y=.25f,depth=2,buried=true});
            old.heroDisk=2;
            old.origin=new Pos(-20.1f,-6);
            var terrain=new Ground(73);
            float outside=terrain.Get(11,-3);
            var g=new Game(73,old,terrain.Save());
            Check(Pos.Dist(old.waypoint,pc)<.01f&&Pos.Dist(Conveyor.Position(g),new Pos(1,-4))<.01f,
                "old waypoint or belt migration");
            Check(old.items.Count==2&&Pos.Dist(old.items[0],spots["workshop"])>3&&
                Pos.Dist(g.target,old.origin)==0&&g.target.buried,"lost or blocked salvage");
            Check(g.ground.Get(11,-3)==outside,"changed unrelated heap");
            g.ground.Dump(-13,-2,.4f,.6f);
            var copy=new Game(73,g.s,g.ground.Save());
            Check(copy.ground.Get(-13,-2)>.59f,"graded the lot again on load");
        }

        static void CrashSite()
        {
            var old=new State{seed=79,random=123,held=2,heroDisk=3,serial=3};
            old.coins.scattered=true;
            var terrain=new Ground(old.seed);
            var disk=new Piece{id=1,kind="disk",x=-41,z=-38,depth=1,buried=true,
                y=terrain.Get(-41,-38)-1};
            old.items.Add(disk);
            old.items.Add(new Piece{id=2,kind="box",x=-41,z=-38});
            old.items.Add(new Piece{id=3,kind="disk",x=-28,z=-37});
            old.player.x=-41;old.player.z=-38;
            var g=new Game(old.seed,old,terrain.Save());
            var hull=g.Saucer;
            Check(hull.x==-41&&hull.z==-38,"missing wreck");
            Check(Pos.Dist(hull,g.p)>Game.SaucerRadius+.36f&&YardObstacles.Blocked(g,-41,-38,.25f),
                "saved player trapped in hull or loader blade not blocked");
            Check(old.serial==3&&old.random==123&&old.items.Count==3&&Pos.Dist(g.held,hull)==0&&
                g.target.x==-28&&g.target.z==-37,"changed held item, quest disk or random stream");
            Check(Pos.Dist(hull,disk)>Game.SaucerRadius+sizes["disk"].radius&&disk.buried&&
                Math.Abs(g.ground.Get(disk.x,disk.z)-disk.y-1)<.001f,"lost buried disk or changed cover");
            old.upgrades.Add("conveyor");
            Check(Conveyor.Problem(g,hull)=="Здесь лежит летающая тарелка","belt through wreck");
            old.hasWaypoint=true;old.waypoint=new Pos(hull.x,hull.z);
            g.Step(.04f,new Pos());
            Check(!old.hasWaypoint,"unreachable saucer waypoint");

            var yard=new State{seed=81,random=81,hasConveyorPosition=true,conveyor=new Pos(-41,-38)};
            yard.upgrades.Add("conveyor");
            var moved=new Game(81,yard);
            Check(!Conveyor.OverlapsAny(moved,moved.Saucer,Game.SaucerRadius)&&
                Pos.Dist(Conveyor.Position(moved),hull)==0,"old line obstructed");
            var site=new Pos(moved.Saucer.x,moved.Saucer.z);
            yard.conveyor=new Pos(0,2);
            var loaded=new Game(81,yard,moved.ground.Save());
            Check(Pos.Dist(site,loaded.Saucer)==0,"wreck moved after load");
        }

        public static void Run()
        {
            OldYard();
            CrashSite();
            var g=new Game(71,new State{seed=71,random=71});
            var p=g.p;
            void Walk(float x,float z){p.x+=x;p.z+=z;YardObstacles.Resolve(g,p);}
            void Place(float x,float z){p.x=x;p.z=z;Walk(0,0);}
            Place(47,-51);
            Check(p.x==46&&p.z==-50,"yard limits");
            Place(gate.x,gate.z);
            Check(Pos.Dist(p,gate)>1.5f&&Pos.Dist(p,gate)<3.7f,"truck reach");
            g.s.arrival=100;
            Place(gate.x,gate.z);
            Check(Pos.Dist(p,gate)<.001f,"invisible truck");
            var fence=YardObstacles.WestFence;
            Place(fence.x,fence.z);
            Check(Pos.Dist(p,fence)>.5f,"fence");
            Check(Pos.Dist(gate,bin)>6,"truck too close to intake");
            foreach(string id in spots.Keys)g.s.upgrades.Add(id);
            // A player saved inside a relocated structure should recover in one frame.
            void CheckBuilding(Pos center)
            {
                Check(g.ground.Get(center.x,center.z)<.01f,"building on a heap");
                Place(center.x,center.z);
                Check(Pos.Dist(p,center)>.65f,"trapped in building");
                var settled=new Pos(p.x,p.z);
                Walk(0,0);
                Check(Pos.Dist(p,settled)<.001f,"unstable recovery");
            }
            foreach(Pos center in spots.Values)CheckBuilding(center);
            CheckBuilding(trailer);
            CheckBuilding(pc);
            CheckBuilding(Game.Bed);
            Check(g.ground.Get(fence.x,fence.z)<.01f,"gate on a heap");

            var belt=spots["conveyor"];
            Place(belt.x-Conveyor.HalfWidth-.43f,bin.z+1.55f);
            for(int i=0;i<120&&p.z>pc.z+1.35f;i++)Walk(0,-.1f);
            Check(Pos.Dist(p,pc)<2.6f,"blocked path beside conveyor");
            for(int i=0;i<120&&p.z<bin.z;i++)Walk(0,.1f);
            Check(Pos.Dist(p,bin)<3.15f,"bin unreachable");

            // Tow a loaded cart across the forecourt from the computer to the cot.
            Place(pc.x,pc.z+2.25f);
            p.yaw=-(float)Math.PI/2;
            g.s.upgrades.Add("cart");
            g.s.inventory[0]=g.capacity;
            var west=new Pos(-1,0);
            for(int i=0;i<60&&!g.AtBed;i++)
            {
                g.Step(.05f,west);
                var cart=g.motion.cart;
                Check(g.motion.towing&&!YardObstacles.Blocked(g,cart.x,cart.z,.47f)
                    &&Pos.Dist(p,cart)>=1.12f,"cart stuck beside trailer");
            }
            Check(g.AtBed,"bed unreachable from computer");
            float aisle=(spots["sorter"].z+spots["crusher"].z)/2;
            for(float x=spots["crusher"].x-1;x<=spots["home"].x;x+=.1f)
                Check(!YardObstacles.Blocked(g,x,aisle,.47f),"no cart clearance between machines");

            g.s.hasConveyorPosition=true;
            g.s.conveyor=new Pos(6,2);
            Place(belt.x,belt.z);
            Check(Pos.Dist(p,belt)<.001f,"ghost conveyor");
            Place(4,1);
            for(int i=0;i<20;i++)Walk(.1f,.1f);
            Check(Math.Abs(p.x-4.93f)<.001f&&Math.Abs(p.z-3)<.001f,"wall did not preserve tangent");
            for(int i=0;i<24;i++)Walk(.1f,.1f);
            Check(p.x>6&&p.z>4.37f,"stuck at rounded corner");
            g.s.conveyor=new Pos(46-Conveyor.HalfWidth,22);
            Place(46,22);
            Check(p.x<=46&&!Conveyor.Overlaps(g.s.conveyor,p,.369f),"pinned to boundary");
        }
    }
}
