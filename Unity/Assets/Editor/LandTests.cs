using System;

namespace LostDrive
{
    public static class LandTests
    {
        static void Check(bool ok,string message)
        {
            if (!ok) throw new Exception("Land: "+message);
        }

        public static void OpenCore(Game g)
        {
            for (int i=1;i<Game.FirstRim;i++)
            {
                int id=g.NextPlot;
                Check(g.s.heroDisk==0 && g.target==null && id>0 && id<Game.FirstRim,"early disk or missing plot");
                g.s.income+=g.PlotPrice(id);
                g.s.sold+=g.PlotQuota(id);
                Check(g.BuyPlot(id) && g.OwnsPlot(id),"failed to open "+id);
                if (i==Game.FirstRim-1)
                    Check(g.target!=null && Game.PlotAt(g.target.x,g.target.z)==id,"disk outside final plot");
            }
        }

        public static void Run(Func<State,State> roundTrip)
        {
            var g=new Game(73);
            var s=g.s;
            s.deliveryPaused=true;
            Check(g.PlotCount==1 && g.OwnsPlot(0) && g.NextPlot==1 &&
                !g.CanBuyPlot(-1) && !g.CanBuyPlot(Game.Plots),"initial plots");
            for (int i=0;i<Game.Plots;i++)
            {
                var r=Game.PlotBounds(i);
                Check(Game.PlotAt(r.center.x,r.center.y)==i,"mismatched map");
            }
            var disk=g.Add("disk",-20.5f,-10);
            var box=g.Add("box",-20.5f,-10);
            g.p.x=-19.9f; g.p.z=-10;
            s.upgrades.AddRange(new[]{"cutter","magnet","log","scanner","detector"});
            s.tool="magnet";
            g.Step(.3f,null);
            g.OpenPiece(box);
            g.Hold(box);
            g.BreakPiece(box);
            Check(s.items.Contains(box) && s.items.Contains(disk) && g.held==null && !g.InReach(box) &&
                g.detector!=disk && g.circle==null && !s.found,"locked items or leaked lead");
            float before=g.ground.Get(-20.5f,-10);
            g.Dig(box);
            Check(before>0 && s.volume==0 && g.ground.Dig(-20.5f,-10,2,3)==0,"direct dig");
            Check(g.ground.Dig(-19.5f,-10,3,3)>0 && g.ground.Get(-20.5f,-10)==before,
                "shovel reached into a closed plot");
            double remaining=Volume(g);
            g.ground.Step(.3f,g);
            Check(g.ground.Get(-20.5f,-10)<before && Math.Abs(Volume(g)-remaining)<.001 &&
                !g.OwnsPlot(1) && s.volume==0 && s.sold==0,"border did not slump conservatively");
            s.income=50000;
            Check(!g.BuyPlot(1) && !g.BuyPlot(4) && !g.BuyPlot(8) && g.money==50000,"cash skipped progress");

            for(int stage=1;stage<Game.FirstRim;stage++)
            {
                int id=g.NextPlot, quota=g.PlotQuota(id);
                Check(g.PlotWork==0 && !g.BuyPlot(id) && g.target==null && g.circle==null,"work reused");
                // Use real sales. Save midway, then finish at the exact threshold.
                while(g.PlotWork<quota-1)
                {
                    g.s.inventory[0]=Math.Min(g.capacity,quota-1-g.PlotWork);
                    Check(g.Sell()>0,"empty sale");
                }
                if(stage==2)g=new Game(2,roundTrip(g.s),g.ground.Save());
                Check(g.PlotWork==quota-1 && !g.BuyPlot(id) && g.NextPlot==id,"lost partial work");
                g.s.inventory[0]=1;
                g.Sell();
                int price=g.PlotPrice(id);
                g.s.income=g.s.cost+price-1;
                Check(!g.BuyPlot(id) && g.money==price-1 && g.PlotWork==quota,"purchase on credit");
                g.s.income++;
                Check(g.BuyPlot(id) && !g.BuyPlot(id) && g.money==0 && g.PlotWork==0,"duplicate payment");
                if(stage==1)
                {
                    Check(g.ground.Dig(-20.5f,-10,.8f,.4f)>0 && g.CanCarry(box),"plot still locked");
                    g.OpenPiece(box);
                    Check(!g.s.items.Contains(box),"unowned flag stuck on salvage");
                }
            }
            Check(g.target!=null && g.target.buried && g.detector==g.target && g.circle!=null &&
                !g.s.broken.Contains(g.target.id) && g.NextPlot==Game.FirstRim,"missing drive or clue");
            var old=roundTrip(g.s);
            old.ownedPlots=0;
            old.upgrades.Add("conveyor");
            old.hasConveyorPosition=true;
            old.conveyor=new Pos(40,6);
            var legacy=new Game(1,old,g.ground.Save());
            Check(legacy.OwnsLand(old.conveyor) && legacy.target.id==g.target.id &&
                Pos.Dist(legacy.target,g.target)==0 && legacy.s.serial==g.s.serial,"legacy migration");
            FreeChoice(roundTrip);
            SavedCliff(roundTrip);
        }

        static double Volume(Game g)
        {
            double sum=0;
            foreach(float h in g.ground.Save())sum+=h;
            return sum*Ground.Cell*Ground.Cell;
        }

        static void SavedCliff(Func<State,State> roundTrip)
        {
            // Simulate an old save excavated right up to the northern survey
            // line. A belt is already installed on the cleared side.
            const int cols=(int)(Ground.Width/Ground.Cell)+1;
            var heights=new float[cols*((int)(Ground.Depth/Ground.Cell)+1)];
            for(int j=0;j<heights.Length/cols;j++)
            for(int i=0;i<cols;i++)
            {
                float x=Ground.MinX+i*Ground.Cell, z=Ground.MinZ+j*Ground.Cell;
                if(z< -16 && z>=-24 && x>=6 && x<=16)heights[j*cols+i]=5;
            }
            var s=new State{seed=73,random=73,ownedPlots=1,deliveryPaused=true,
                hasConveyorPosition=true,conveyor=new Pos(11,-12),conveyorTurns=2};
            s.upgrades.Add("conveyor");
            var g=new Game(73,s,heights);
            var box=g.Add("box",11,-16.5f);
            var disk=g.Add("disk",13,-16.5f,.4f);
            double initial=Volume(g);
            Check(g.ground.Get(11,-16)==0 && g.ground.Get(11,-16.5f)==5,"instant regrade on load");
            int slides=0;
            g.slide=(x,z,y,dx,dz)=>{if(z== -16.5f && dz==Ground.Cell)slides++;};
            g.Step(.1f,null);
            float first=g.ground.Get(11,-16);
            Check(slides>0 && first>0 && first<1 && box.y<5,"no gradual slide from locked land");
            g=new Game(73,roundTrip(g.s),g.ground.Save());
            g.Step(5,null);
            Check(g.ground.Get(11,-16)>first && g.ground.Get(11,-15.5f)>0 &&
                g.ground.Get(11,-17)<5 && g.ground.Get(11,-16.5f)-g.ground.Get(11,-16)<.65f,
                "saved cliff remained or moved one row uphill");
            Check(Math.Abs(Volume(g)-initial)<.001 && g.ground.Get(11,-12)==0 &&
                g.s.ownedPlots==1 && g.s.sold==0 && g.s.volume==0 && g.s.items.Count==2,
                "landslide changed ownership, buried belt or created resources");
            int boxId=box.id,diskId=disk.id;
            box=g.s.items.Find(b=>b.id==boxId);
            disk=g.s.items.Find(b=>b.id==diskId);
            Check(box.z== -16.5f && box.y==g.ground.Get(box.x,box.z) && disk.buried &&
                disk.y<=g.ground.Get(disk.x,disk.z) && !g.CanCarry(box),"floating or unlocked loot");

            // Put the same line right against the old cliff. It must not act
            // like a retaining wall reaching all the way to the heap crest.
            var edge=new State{seed=73,random=73,ownedPlots=1,deliveryPaused=true,
                hasConveyorPosition=true,conveyor=new Pos(11,-15.2f),conveyorTurns=2};
            edge.upgrades.Add("conveyor");
            for(int i=-1;i<=1;i+=2)edge.extensions.Add(new BeltSection{x=11+4*i,z=-15.2f,turns=2});
            g=new Game(73,edge,heights);
            initial=Volume(g);
            g.Step(6,null);
            Check(g.ground.Get(11,-16.5f)<3 && g.ground.Get(11,-14)>0 &&
                g.ground.Get(11,-16)==0 && g.ground.Get(11,-15.2f)==0 &&
                Math.Abs(Volume(g)-initial)<.001 && g.s.loads.Count==0 && g.s.sold==0,
                "bank blocked by low rollers, buried a belt, or sold twice");
            Check(Conveyor.Remove(g,0),"cannot remove bank support");
            g.Step(3,null);
            Check(g.ground.Get(11,-16)>0 && g.ground.Get(11,-14.5f)>0 &&
                g.ground.Get(11,-16.5f)-g.ground.Get(11,-16)<.65f && Math.Abs(Volume(g)-initial)<.001,
                "removed belt left an invisible wall");
            g.ground.Dump(20,-4,.1f,3);
            Check(g.ground.Get(20.5f,-4)==0,"direct dump outside owned land");
            g.Step(2,null);
            Check(g.ground.Get(20.5f,-4)>0 && g.ground.Dig(20.5f,-4,1,2)==0,
                "outward slump blocked or granted digging rights");
            // The grid ends beyond the playable fence. No volume may disappear there.
            g.ground.Dump(8,24,.1f,3);
            initial=Volume(g);
            g.Step(2,null);
            Check(g.ground.Get(8,24.5f)==0 && g.ground.Get(8,23.5f)>0 &&
                Math.Abs(Volume(g)-initial)<.001,"out-of-bounds landslide");
        }

        static void FreeChoice(Func<State,State> roundTrip)
        {
            int[] sales={15,45,85,140};
            // Every plot gets a turn both as the first purchase and as the
            // fourth. Each run contains a different set of non-adjacent lots.
            for (int start=0;start<8;start++)
            {
                var g=new Game(13+start*211);
                g.s.income=50000;
                int mask=1;
                for(int step=0;step<4;step++)
                {
                    int id=1+(start+step*3)%8;
                    Check(g.target==null && g.s.heroDisk==0,"early original");
                    g.s.sold+=sales[step]-1;
                    Check(!g.BuyPlot(id),"cheap lot skipped a milestone");
                    g.s.sold++;
                    for(int i=1;i<Game.FirstExpansion;i++)
                        if(!g.OwnsPlot(i))Check(g.CanBuyPlot(i) && g.PlotQuota(i)==sales[step],"restricted choice");
                    int balance=g.money;
                    mask|=1<<id;
                    Check(g.BuyPlot(id) && g.s.ownedPlots==mask && balance-g.money==g.PlotPrice(id),
                        "wrong land or price");
                    if(step==1)g=new Game(0,roundTrip(g.s),g.ground.Save());
                    if(step==3)Check(g.target!=null && g.target.depth>3 && Game.PlotAt(g.target.x,g.target.z)==id,
                        "wrong burial on plot "+id);
                }
                var original=g.target;
                foreach(int i in new[]{8,7,6,5,4,3,2,1})
                    if(!g.OwnsPlot(i))Check(g.BuyPlot(i) && g.target==original,"moved original");
                Check(g.OriginalComplete && g.NextPlot==-1 && !g.BuyPlot(Game.FirstExpansion),
                    "expanded before checking the drive");
            }
        }

        public static void Expand(Game g,Func<State,State> roundTrip)
        {
            int serial=g.s.serial;
            g.s.income+=20000;
            g.s.upgrades.Add("conveyor");
            var before=g.ground.Save();
            foreach(int id in new[]{8,5,7,6})
            {
                Check(!g.BuyPlot(Game.FirstExpansion) && g.VisiblePlots==Game.FirstExpansion,
                    "expanded before buying the entire rim");
                int money=g.money;
                Check(g.BuyPlot(id) && !g.BuyPlot(id) && g.money==money-g.PlotPrice(id),"rim purchase");
                var pos=Game.PlotBounds(id).center;
                Check(g.OwnsLand(pos.x,pos.y) && g.s.found && g.target==null,"rim access or recreated disk");
            }
            var saved=new Game(3,roundTrip(g.s),g.ground.Save());
            Check(saved.PlotCount==Game.FirstExpansion && saved.NextPlot==Game.FirstExpansion && saved.s.serial==serial &&
                saved.money==g.money && saved.s.found && saved.Has("conveyor"),"lost expansion");
            var after=saved.ground.Save();
            for(int i=0;i<before.Length;i++)Check(before[i]==after[i],"regenerated terrain");
            Check(saved.ground.Dig(30,-37,1,1)>0,"rim heap inaccessible");
            ExtendBeyondFence(saved,roundTrip);
        }

        static void ExtendBeyondFence(Game g,Func<State,State> roundTrip)
        {
            int hero=g.s.heroDisk;
            var testPoint=new Pos(0,0);
            foreach (int id in new[]{11,9,13,12,10})
            {
                int price=g.PlotPrice(id), north=g.North, serial=g.s.serial;
                int edge=(int)Game.PlotBounds(id).yMin;
                int newNorth=Math.Min(north,edge);
                g.s.income=g.s.cost+price-1;
                Check(g.PlotAvailable(id) && g.VisiblePlots==Game.Plots && !g.BuyPlot(id),"extension price");
                g.s.income++;
                testPoint.z=north-3;
                YardObstacles.Resolve(g,testPoint);
                Check(testPoint.z==north && !g.OwnsLand(0,north-.5f),"walk through fence");
                var old=g.ground.Save();
                Check(Ground.ValidSize(g.s,old.Length) && !Ground.ValidSize(g.s,old.Length+1),"save size");
                Check(g.BuyPlot(id) && !g.BuyPlot(id) && g.money==0 && g.North==newNorth,
                    "failed to move fence");
                testPoint.z=edge+3;
                YardObstacles.Resolve(g,testPoint);
                Check(testPoint.z==edge+3 && g.OwnsLand(testPoint) && !g.OwnsLand(0,g.North-.5f),
                    "old fence or access outside the new fence");
                if (id==11)
                {
                    testPoint.z=Game.OriginalNorth-5;
                    YardObstacles.Resolve(g,testPoint);
                    Check(testPoint.z==Game.OriginalNorth-5 && !g.OwnsLand(testPoint) &&
                        g.ground.Dig(20,testPoint.z,1,1)==0,"access rights in a skipped plot");
                }
                var now=g.ground.Save();
                int added=now.Length-old.Length;
                Check(added==193*2*(north-newNorth) && Ground.ValidSize(g.s,now.Length) &&
                    Ground.ValidSize(g.s,old.Length)==(added==0),
                    "inconsistent expanded terrain");
                for(int i=0;i<old.Length;i++)Check(old[i]==now[added+i],"changed old ground");
                var b=g.s.items.Find(item=>item.id>serial && item.kind=="disk");
                Check(b!=null && b.buried && Game.PlotAt(b.x,b.z)==id && g.s.serial>serial+10,
                    "missing salvage on new heaps");
                Check(g.ground.Dig(b.x,b.z,.8f,.3f)>0,"no digging in extension");
                float excavated=g.ground.Get(b.x,b.z);
                int count=g.s.items.Count;
                g=new Game(0,roundTrip(g.s),g.ground.Save());
                Check(g.ground.Get(b.x,b.z)==excavated && g.s.items.Count==count &&
                    g.s.found && g.s.heroDisk==hero && g.target==null && g.Has("conveyor"),
                    "lost edits or duplicated finds on reload");
            }
            Check(g.North==Game.NorthLimit && g.PlotCount==Game.Plots && g.NextPlot==-1 &&
                g.VisiblePlots==Game.Plots && !g.BuyPlot(Game.Plots),"final bounds");
        }
    }
}
