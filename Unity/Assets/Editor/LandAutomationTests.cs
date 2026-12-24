using System;

namespace LostDrive
{
    public static class LandAutomationTests
    {
        static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception("Plot automation: " + message);
        }

        // A flat yard with a single heap just across the western boundary.
        static Game Yard(params string[] equipment)
        {
            var state = new State { seed=73, random=73, ownedPlots=1, income=100000,
                bonusXp=Progression.MaxXp, deliveryPaused=true };
            var terrain = new Ground(73, new float[((int)(Ground.Width/Ground.Cell)+1) *
                ((int)(Ground.Depth/Ground.Cell)+1)]);
            terrain.Dump(-22,-10,1.5f,1.5f);
            var g = new Game(73,state,terrain.Save());
            foreach (string id in equipment) Check(g.Buy(id), "purchase " + id);
            return g;
        }

        static void BuyWest(Game g)
        {
            g.s.sold += g.PlotQuota(1);
            Check(g.BuyPlot(1), "buy west");
        }

        public static void Run()
        {
            Fleet();
            Belt();
            Blade();
            Expansion();
            SeparatedPlots();
        }

        static void SeparatedPlots()
        {
            var g = Yard("conveyor","drone","spider");
            g.s.sold += g.PlotQuota(5);
            Check(g.BuyPlot(5) && g.DropUnit("drone",new Pos(-38,-8),2) &&
                !g.DropUnit("drone",new Pos(-26,-8),2), "western gap");
            BuyWest(g);
            // The last walking step ends less than 2 cm short of the owned
            // target, on a corner of the unpurchased north-west plot.
            Check(g.DropUnit("spider",new Pos(-35,-17.23f),2), "western drill site");
            g.ground.Dump(-33,-16,.4f,.5f);
            g.Step(5,null);
            Check(g.s.volume>0 && g.OwnsLand(g.s.spider), "drill stopped just outside plot");

            g.s.found = true;
            g.s.ownedPlots = (1 << Game.FirstExpansion) - 1;
            int far = Game.Plots-1;
            Check(g.BuyPlot(far) && g.North==Game.NorthLimit && !g.OwnsPlot(far-1), "skip northern strips");
            g.s.items.Clear();
            g = new Game(73,g.s,new float[g.ground.Save().Length]);
            float edge = Game.PlotBounds(far).yMax;
            var site = new Pos(16,edge-3);
            var gap = new Pos(16,edge+1);
            Check(g.DropUnit("drone",site,2) && !g.DropUnit("drone",gap,2) &&
                !Conveyor.Move(g,new Pos(24,edge-1),0) && Conveyor.Move(g,new Pos(24,edge-4),0),
                "machine or belt placement in a gap");

            // Even a priority bag in a skipped strip must be left in place.
            var locked = g.Add("bag",gap.x,gap.z);
            locked.fromSpider = true;
            var local = g.Add("bag",site.x-1,site.z);
            g.Step(4,null);
            Check(g.s.items.Contains(locked) && !g.s.items.Contains(local) && g.s.drone.Loaded &&
                g.s.drone.z>edge, "drone must cross a gap without collecting there");
        }

        static void Expansion()
        {
            var g = Yard("conveyor","digbot","loader");
            g.s.found = true;
            g.s.ownedPlots = (1 << Game.FirstExpansion) - 1;
            g.s.income = 1000000;
            for (int id=Game.FirstExpansion; id<Game.Plots; id++)
            {
                var at = new Pos(18,g.North-8);
                Check(!g.CanWorkAt(at) && !Conveyor.Move(g,at), "building outside the north fence");
                Check(g.NextPlot==id && g.BuyPlot(id) && g.CanWorkAt(at), "expansion "+id);
                var limit = PlacementPan.Constrain(new UnityEngine.Vector2(0,-200),g.North);
                Check(limit.y==g.North, "camera stopped at old fence");
            }

            // Level the new land to isolate placement and excavation from its
            // random heaps and props. Keep the actual expanded save dimensions.
            g.s.items.Clear();
            g = new Game(73,g.s,new float[g.ground.Save().Length]);
            float z = Game.NorthLimit + 8;
            var pile = new Pos(-18,z);
            Check(g.SetWorkSite("digbot",pile) && Conveyor.Move(g,new Pos(30,z)) &&
                Conveyor.Move(g,new Pos(16,z),0,1,Conveyor.Local) && g.BuyArm(1),
                "placement in final expansion");
            Check(!Conveyor.Move(g,new Pos(30,g.North+1)), "belt crossed final fence");
            g = new Game(73,g.s,g.ground.Save());
            Check(Conveyor.Position(g).z==z && g.WorkSite("digbot").z==z, "lost northern placement");
            var d = g.s.digbot;
            g.ground.Dump(d.x + 3,d.z,1.6f,1.5f);
            g.ground.Dump(16,z-5,1.5f,1.5f);
            g.Step(8,null);
            Check(d.moved>0 && g.ground.Get(pile.x,pile.z)>0, "excavator missed expanded grid");
            Check(g.s.awards.armLoads>0 && g.s.sold>0, "arm did not excavate in the expansion");

            g.p.x=5;
            g.p.z=z-Game.BladeFront;
            g.p.yaw=0;
            g.ground.Dump(5,z,1.5f,1.5f);
            Check(g.ground.PushBlade(g,.2f)>0, "blade missed expanded grid");
        }

        static void Fleet()
        {
            var g = Yard("conveyor","spider","drone","radar","stacker","digbot","robot");
            var outside = new Pos(-22,-10);
            var site = new Pos(-18,-12);
            Check(g.SetWorkSite(site) && !g.SetWorkSite(outside), "shared work area");
            foreach (var id in Game.ZoneUnits)
                Check(!g.DropUnit(id,outside,2) && !g.SetWorkSite(id,outside) &&
                    g.OwnsLand(g.UnitPosition(id)), "invalid placement " + id);
            Check(g.DropPile(outside)==null && g.OwnsLand(g.DigbotStation(site)), "excavator position");

            var bag = g.Add("bag",-21,-12);
            var disk = g.Add("disk",-22,-10,.7f);
            g.Step(16,null);
            Check(g.RadarSignal==null && disk.buried && g.s.items.Contains(bag) &&
                g.s.sold==0 && g.s.volume==0 && g.s.digbot.cycle==0 &&
                !g.s.spider.hasTarget && g.ground.Get(-22,-10)==1.5f, "worked on a locked heap");

            g.s.spider.off = g.s.digbot.off = true;
            BuyWest(g);
            Check(g.CanWorkAt(outside), "new work area still locked");
            g.Step(12,null);
            Check(g.RadarSignal==disk && !g.s.items.Contains(bag), "fleet did not resume across border");

            // An already loaded bucket must pour entirely on the owned side.
            var excavator = g.s.digbot;
            excavator.off = false;
            excavator.volume = .5f;
            Check(g.SetWorkSite("digbot",new Pos(19.9f,6)), "edge landing");
            g.Step(4,null);
            Check(excavator.moved>0 && g.ground.Get(20.5f,6)==0, "poured onto locked land");
        }

        static void Belt()
        {
            var g = Yard("conveyor");
            int balance = g.money;
            var edge = new Pos(-19,-10);
            Check(!Conveyor.Move(g,edge,1,1,Conveyor.Local,true) &&
                !Conveyor.Move(g,new Pos(-26,-8),0,1,Conveyor.Local) && g.money==balance,
                "paid for a belt crossing a locked plot");
            Check(Conveyor.Move(g,edge,0,1,Conveyor.Local) && g.BuyArm(1),
                "edge belt: "+Conveyor.Problem(g,edge,0,1));
            var box = g.Add("box",-21,-13);
            g.Step(6,null);
            Check(g.Arm==null && g.NextArmTarget()==null && g.s.items.Contains(box), "arm reached outside");
            BuyWest(g);
            g.Step(1,null);
            Check(g.Arm?.target==box.id, "arm ignored new plot");
        }

        static void Blade()
        {
            var g = Yard("loader");
            g.p.x=-22;
            g.p.z=-10-Game.BladeFront;
            g.p.yaw=0;
            Check(g.ground.PushBlade(g,.2f)==0 && g.ground.Get(-22,-10)==1.5f, "removed locked terrain");
            BuyWest(g);
            Check(g.ground.PushBlade(g,.2f)>0, "blade still locked after purchase");
            g.ground.ReleaseBlade();
            g.ground.Dump(19.5f,-10,.1f,2);
            g.p.x=19.5f-Game.BladeFront;
            g.p.z=-10;
            g.p.yaw=UnityEngine.Mathf.PI/2;
            g.ground.PushBlade(g,.2f);
            Check(g.ground.Get(20.5f,-10)==0, "pushed a mound into the locked east plot");

            var bag = g.Add("bag",22,6);
            g.p.z=6;
            g.Equip("loader");
            // A legacy save can still have a full bucket. Preserve all of it
            // when the discharge would straddle an unpurchased parcel.
            g.s.bucket=2;
            g.Dig(new Pos(19.5f,6));
            Check(g.s.bucket==2 && g.ground.Get(19.5f,6)==0, "lost cargo at parcel boundary");
            g.s.bucket=0;
            g.Step(1.4f,new Pos(1,0));
            Check(g.p.x>20 && bag.x==22, "loader could not survey a plot without moving its scrap");
        }
    }
}
