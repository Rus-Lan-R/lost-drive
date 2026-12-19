using System;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public static class BladeTests
    {
        static readonly Pos forward=new Pos(0,1), right=new Pos(1,0);
        static readonly float[] flat=new float[((int)(Ground.Width/Ground.Cell)+1)*
            ((int)(Ground.Depth/Ground.Cell)+1)];

        static void Check(bool ok,string message)
        {
            if(!ok)throw new Exception("Loader blade: "+message);
        }

        static Game Yard(int rank=0)
        {
            var state=new State{seed=73,random=73,bonusXp=Progression.MaxXp,income=100000,player=new Player{x=10,z=0,yaw=0}};
            var g=new Game(73,state,flat);
            Check(g.Buy("loader"),"purchase");
            for(int i=0;i<rank;i++)Check(g.Upgrade("loader"),"upgrade");
            g.Equip("loader");
            return g;
        }

        public static void Run(Func<State,State> roundTrip)
        {
            Controls();
            Upgrades();
            foreach(string kind in new[]{"box","bottle","car"})
            {
                var slow=Push(kind,20,roundTrip);
                var fast=Push(kind,60,roundTrip);
                Check(Abs(slow.driver-fast.driver)<.10f&&Abs(slow.item-fast.item)<.15f,
                    kind+" displacement varies with frame rate");
            }
        }

        static (float driver,float item) Push(string kind,int fps,Func<State,State> roundTrip)
        {
            var g=Yard();
            var item=g.Add(kind,10,4,0,0);
            var side=g.Add("box",13.3f,4,0,0);
            // Within the regular on-foot pickup radius, but behind the blade.
            var loose=g.Add("can",10.3f,0);
            int money=g.money;
            g.Step(.35f,null);
            Check(g.p.z==0&&item.z==4&&g.motion.loaderTravel==0,"idle blade moved "+kind);

            float halfway=0;
            for(int i=0;i<fps*2;i++)
            {
                float before=g.p.z;
                g.Step(1f/fps,forward);
                Check(Abs(g.motion.loaderTravel-(g.p.z-before))<.001f,"wrong forward travel");
                if(i==fps-1)halfway=item.z;
            }
            Check(halfway>4.05f&&item.z>halfway+1&&item.z>g.p.z,"no continuous push for "+kind);
            Check(Abs(g.p.x-10)<.001f&&side.x==13.3f&&side.z==4,"off-axis contact for "+kind);
            Check(Abs(g.LoaderDistance-g.p.z)<.001f,"wheel travel did not match movement");
            if(kind=="car")Check(g.motion.speed>Locomotion.Pace*.59f&&g.motion.speed<Locomotion.Pace*.8f,
                "heavy load did not slow the engine or stalled it");
            Check(g.s.items.Contains(item)&&g.s.items.Contains(loose)&&g.weight==0&&
                g.s.held==0&&g.s.sold==0&&g.money==money&&g.s.bucket==0,"collected or sold "+kind);

            var copy=new Game(73,roundTrip(g.s),g.ground.Save());
            var saved=copy.s.items.Find(b=>b.id==item.id);
            Check(saved!=null&&saved.kind==kind&&Pos.Dist(saved,item)<.001f&&Abs(saved.y-item.y)<.001f,
                kind+" returned to its original position after reload");
            float stop=g.p.z, pushed=item.z;
            g.Step(.25f,null);
            Check(g.p.z==stop&&g.motion.loaderTravel==0&&side.z==4,"stale drive input on release");
            return (stop,pushed);
        }

        static void Controls()
        {
            var g=Yard();
            g.s.upgrades.Add("boots");
            g.Step(.5f,forward,null,true);
            Check(Abs(g.motion.speed-Locomotion.Pace)<.001f,"boots or sprint boosted the engine");
            float z=g.p.z;
            g.Step(.1f,right);
            Check(g.p.x==10&&g.p.z==z&&g.motion.loaderTravel==0&&g.p.yaw>0&&g.p.yaw<PI/2,
                "translated before turning");
            g.Step(.65f,right);
            Check(g.p.x>11&&Abs(g.p.z-z)<.001f&&Abs(Sin(g.p.yaw)-1)<.001f,"drifted through a turn");
            float x=g.p.x;
            g.Step(.2f,new Pos(-1,0));
            Check(g.p.x==x&&Abs(g.p.z-z)<.001f,"reversal slid sideways");

            var mouse=Yard();
            mouse.Step(.9f,null,new Pos(20,0));
            Check(mouse.p.x>11&&Abs(mouse.p.z)<.001f&&mouse.s.bucket==0,"mouse drive");
            var space=Yard();
            space.Step(.7f,null,null,false,true);
            Check(space.p.z>1&&Abs(space.p.x-10)<.001f&&space.s.bucket==0,"drive straight with space");
            z=space.p.z;
            space.Step(.9f,new Pos(.5f,0),null,false,true);
            Check(space.p.x>10.5f&&Abs(space.p.z-z)<.001f&&space.s.bucket==0,"stick steering while working");
        }

        static void Upgrades()
        {
            for(int rank=0;rank<=3;rank++)
            {
                var g=Yard(rank);
                Check(Abs(g.BladeWidth-(1.1f+.15f*rank))<.001f&&Abs(g.BladeDepth-(.9f+.15f*rank))<.001f,
                    "incorrect blade dimensions at rank "+rank);
                var edge=g.Add("bottle",11.48f,4);
                g.Step(1.6f,forward);
                Check(rank<2?edge.z==4:edge.z>4.5f,"blade contact at rank "+rank);
            }
        }
    }
}
