using System;

namespace LostDrive
{
    public static class TruckTests
    {
        static void Check(bool ok, string what)
        {
            if (!ok) throw new InvalidOperationException("Truck: " + what);
        }

        public static void Run()
        {
            var g = new Game(71, new State { seed=71, random=71 });
            var s = g.s;
            s.arrival = 6;
            var previous = TruckRoute.Sample(g);
            Check(!previous.visible, "arrival starts on screen");
            for (int i=1; i<=360; ++i)
            {
                s.time=i/60f;
                var pose = TruckRoute.Sample(g);
                if (previous.visible) Motion(previous,pose);
                previous=pose;
            }
            var waiting = TruckRoute.Sample(g);
            Check(waiting.visible && !waiting.empty && Close(waiting,Catalog.gate), "waiting position");
            Check(TruckRoute.Reserved(Catalog.gate), "unreserved entrance");
            void Drive(Trip trip)
            {
                s.hasTrip=true;
                s.trip = trip;
                previous=TruckRoute.Sample(g);
                Check(Close(previous,Catalog.gate) && Heading(waiting,previous)>.9999, "jump from gate");
                float drop=TruckRoute.DropTime(trip), end=TruckRoute.EndTime(trip);
                bool backed=false;
                for(int i=1; i<=Math.Ceiling(end*60); ++i)
                {
                    s.trip.elapsed=Math.Min(i/60f,end);
                    var pose=TruckRoute.Sample(g);
                    Motion(previous,pose);
                    Check(pose.z>=g.North && Math.Abs(pose.x)<=46,"truck crossed a side or north fence");
                    backed |= pose.travel < previous.travel;
                    Check(pose.empty==(s.trip.elapsed>=drop),"load switched before or after tip");
                    Check(pose.tip<.001f || Math.Abs(pose.travel-previous.travel)<.001f, "driving with raised bed");
                    previous=pose;
                }
                Check(backed && previous.x < -35, "reverse manoeuvre or exit missing");
                s.trip.elapsed=drop;
                var tip=TruckRoute.Sample(g);
                var load = new Pos(tip.x-3.9f*(float)Math.Sin(tip.yaw),tip.z-3.9f*(float)Math.Cos(tip.yaw));
                Check(tip.tip>.999f && tip.empty && Pos.Dist(load,trip.Destination)<.01, "wrong dump site");
                if(trip.pad>=0) Check(TruckRoute.Reserved(new Pos(tip.x,tip.z)),"unreserved loading bay");
            }
            for (int pad=0; pad<Catalog.pads.Length; pad++) Drive(new Trip { pad=pad });
            foreach(var site in new[]{ new Pos(14,-6),new Pos(14,17),new Pos(-32,2),
                new Pos(-14,-25),new Pos(-30,-44),new Pos(38,-43),new Pos(40,17) })
                Drive(new Trip { pad=-1,site=site,routeVersion=2 });
            s.found=true;
            s.batches=2;
            for(int id=Game.FirstExpansion;id<Game.Plots;id++)
            {
                s.hasTrip=false;
                s.trip=null;
                s.income+=g.PlotPrice(id);
                Check(g.BuyPlot(id),"northern delivery setup");
                Drive(new Trip {pad=-1,site=new Pos(id%2==0?42:-42,g.North+4),routeVersion=2});
            }
            s.hasTrip=false;
            s.trip=null;
            g.Step(.05f,null);
            var delivery=s.trip;
            Check(delivery?.site!=null && delivery.site.z<Game.NorthLimit+Game.ExpansionDepth &&
                g.OwnsLand(delivery.site.x,delivery.site.z,3.5f),"far north field not served");
            float before=g.ground.Get(delivery.site.x,delivery.site.z);
            delivery.elapsed=TruckRoute.DropTime(delivery)-.05f;
            g.Step(.1f,null);
            Check(g.Tipped && s.batches==3 && g.ground.Get(delivery.site.x,delivery.site.z)>before+1,
                "no pile at extended field destination");
            DistantStripFirst();
            EmptyYard();
            foreach(int seed in new[]{1,73,3373}) FullBays(seed);
        }

        static void DistantStripFirst()
        {
            var g=new Game(71,new State {seed=71,random=71,found=true,first=false,batches=2,
                ownedPlots=(1<<Game.FirstExpansion)-1});
            const int last=Game.Plots-1;
            g.s.income=g.PlotPrice(last);
            Check(g.DeliveryPreview().Destination.z>=Game.OriginalNorth,"preview outside original yard");
            Check(g.BuyPlot(last) && g.North==Game.NorthLimit,"buying farthest strip first");
            for(int id=Game.FirstExpansion;id<last;id++)
                Check(!g.OwnsPlot(id),"purchase also granted a skipped strip");
            var preview=g.DeliveryPreview();
            Check(preview?.site!=null && Game.PlotAt(preview.site.x,preview.site.z)==last,
                "preview missed the isolated northern plot");
            int serial=g.s.serial;
            g.Step(.05f,null);
            var trip=g.s.trip;
            Check(trip?.site!=null && Pos.Dist(trip.site,preview.site)==0,"incorrect dispatch across skipped strips");
            trip.elapsed=TruckRoute.DropTime(trip)-.05f;
            g.Step(.1f,null);
            Check(g.Tipped && g.s.serial==serial+Catalog.cargo[trip.type].types.Length,
                "delivery failed on the isolated plot");
            foreach(var item in g.s.items)
                if(item.id>serial)Check(Game.PlotAt(item.x,item.z)==last,"cargo in a skipped strip");

            // Runs without the northern preference may use either end of
            // the yard, but the entire heap must clear all skipped strips.
            trip.elapsed=TruckRoute.EndTime(trip)-.01f;
            g.Step(.05f,null);
            for(int i=1;i<=10;i++)
            {
                g.s.time+=2;
                g.s.batches=i*3;
                var at=g.DeliveryPreview().Destination;
                Check(g.OwnsLand(at.x,at.z,3.5f) && (at.z>=Game.OriginalNorth+3.5f ||
                    at.z<=Game.NorthLimit+Game.ExpansionDepth-3.5f),"dump crossed into skipped strips");
            }
        }

        static void FullBays(int seed)
        {
            var g=new Game(seed);
            // In a starter yard the player can clear all soil, leaving loose
            // props at the two bays and the unbought warehouse untouched.
            g.ground.Dig(0,0,35,20);
            for(int i=0;i<2;i++)
            {
                var pad=Catalog.pads[i];
                if(seed==73) g.ground.Dump(pad.x,pad.z,5,6);
                else for(int k=0;k<40;k++) g.Add("can",pad.x,pad.z);
            }
            Check(g.DispatchPad()<0,"expected both available pads blocked");
            g.Step(.05f,null);
            Check(g.s.hasTrip && g.s.trip.pad<0,"starter truck stuck at the gate");
            var site=g.s.trip.site;
            Check(g.OwnsLand(site.x,site.z,3.5f) && Pos.Dist(site,Catalog.pads[2])>6,
                "delivery spilled onto unowned land or locked warehouse");
            g.Step(TruckRoute.DropTime(g.s.trip)+.1f,null);
            Check(g.s.batches==1 && g.money==Economy.FirstLoad && g.ground.Get(site.x,site.z)>1,
                "no usable new heap or first bonus in depleted yard");
        }

        static void EmptyYard()
        {
            var flat=new float[(1+(int)(Ground.Width/Ground.Cell))*(1+(int)(Ground.Depth/Ground.Cell))];
            var g=new Game(72,new State { seed=72,random=72,ownedPlots=1,batches=2,first=false },flat);
            var preview=g.DeliveryPreview();
            Check(preview.pad<0 && g.s.random==72,"automatic delivery did not target cleared land or rolled loot");
            var disk=g.Add("disk",preview.site.x,preview.site.z);
            g.Step(.05f,null);
            var trip=g.s.trip;
            Check(trip.pad<0 && g.OwnsLand(trip.site.x,trip.site.z,3.5f) && Pos.Dist(disk,trip.site)>=4,
                "locked land or protected disk used as dump");
            g.Step(TruckRoute.EndTime(trip)+.1f,null);
            Check(g.s.batches==3 && g.ground.Get(trip.site.x,trip.site.z)>1 && g.s.items.Contains(disk),
                "depleted area was not replenished");
            g.s.time=g.s.arrival;
            g.Step(.05f,null);
            Check(g.s.trip.pad<0 && Pos.Dist(g.s.trip.site,trip.site)>3,"two loads concentrated on same pile");
        }

        static double Heading(TruckRoute.Pose a,TruckRoute.Pose b) => Math.Cos(a.yaw-b.yaw);
        static bool Close(TruckRoute.Pose a,Pos b) => Math.Abs(a.x-b.x)+Math.Abs(a.z-b.z)<.001;

        static void Motion(TruckRoute.Pose a, TruckRoute.Pose b)
        {
            double dx=b.x-a.x,dz=b.z-a.z,dist=Math.Sqrt(dx*dx+dz*dz);
            double travel=b.travel-a.travel;
            Check(dist<.21 && Heading(a,b)>.992, "teleport or abrupt turn");
            Check(Math.Abs(Math.Abs(travel)-dist)<.001,"wheel slip");
            if (dist<.0001) return;
            double sx=Math.Sin(a.yaw)+Math.Sin(b.yaw),sz=Math.Cos(a.yaw)+Math.Cos(b.yaw);
            Check((dx*sx+dz*sz)*Math.Sign(travel)>1.996*dist,"drifting sideways");
        }
    }
}
