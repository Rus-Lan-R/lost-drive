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
            for (int pad=0; pad<Catalog.pads.Length; pad++)
            {
                s.hasTrip=true;
                s.trip = new Trip { pad=pad };
                previous=TruckRoute.Sample(g);
                Check(Close(previous,Catalog.gate) && Heading(waiting,previous)>.9999, "jump from gate");
                float drop=TruckRoute.DropTime(pad), end=TruckRoute.EndTime(pad);
                bool backed=false;
                for(int i=1; i<=Math.Ceiling(end*60); ++i)
                {
                    s.trip.elapsed=Math.Min(i/60f,end);
                    var pose=TruckRoute.Sample(g);
                    Motion(previous,pose);
                    backed |= pose.travel < previous.travel;
                    Check(pose.empty==(s.trip.elapsed>=drop),"load switched before or after tip");
                    Check(pose.tip<.001f || Math.Abs(pose.travel-previous.travel)<.001f, "driving with raised bed");
                    previous=pose;
                }
                Check(backed && previous.x < -35, "reverse manoeuvre or exit missing");
                s.trip.elapsed=drop;
                var tip=TruckRoute.Sample(g);
                var load = new Pos(tip.x-3.9f*(float)Math.Sin(tip.yaw),tip.z-3.9f*(float)Math.Cos(tip.yaw));
                Check(tip.tip>.999f && tip.empty && Pos.Dist(load,Catalog.pads[pad])<.01, "wrong dump site");
                Check(TruckRoute.Reserved(new Pos(tip.x,tip.z)),"unreserved loading bay");
            }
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
