using System;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public static class TractionTests
    {
        static void Check(bool condition,string message)
        {
            if(!condition)throw new Exception("Traction: "+message);
        }

        // Test a consistent grade under the player and the wheels. Rank zero
        // means the base product is owned and has no extra improvements.
        static Game Walk(int boots,int cart,float fill,float grade,bool road=false)
        {
            const int columns=(int)(Ground.Width/Ground.Cell)+1;
            var field=new float[columns*((int)(Ground.Depth/Ground.Cell)+1)];
            if(!road)for(int i=0;i<field.Length;i++)
                field[i]=Max(0,6+grade*(Ground.MinX+i%columns*Ground.Cell));
            var g=new Game(73,new State{seed=73,random=73},field);
            g.p.yaw=PI/2;
            g.s.upgrades.Add("boots");
            g.s.upgrades.Add("cart");
            if(boots>0)g.s.improvements.Add(new Improvement{id="boots",rank=boots});
            if(cart>0)g.s.improvements.Add(new Improvement{id="cart",rank=cart});
            g.s.inventory[0]=RoundToInt(g.capacity*fill);
            g.Step(.8f,new Pos(1,0));
            return g;
        }

        static float Effort(Game g)
        {
            g.s.energy=100;
            g.TickNeeds(10);
            return 100-g.s.energy;
        }

        public static void Run()
        {
            float climb=0,haul=0,bootCost=10,cartCost=10;
            for(int rank=0;rank<=3;rank++)
            {
                var road=Walk(rank,rank,0,0,true);
                var soft=Walk(rank,0,0,0);
                var uphill=Walk(rank,0,0,1);
                Check(Abs(road.motion.speed-6.45f)<.001f,"upgrades inflated road pace");
                Check(Abs(soft.motion.speed/road.motion.speed-(.46f+.06f*rank))<.001f,"loose terrain grip");
                Check(uphill.motion.speed>climb&&uphill.motion.speed<soft.motion.speed*.75f,"boot climb progression");
                climb=uphill.motion.speed;
                float cost=Effort(uphill);
                Check(cost<bootCost,"boot upgrades did not spare energy");
                bootCost=cost;
                uphill.Step(.3f,new Pos(1,0),null,true);
                Check(!uphill.motion.running&&uphill.motion.sink>.16f&&uphill.motion.sink<.24f&&
                    Abs(uphill.p.y-uphill.ground.Get(uphill.p.x,uphill.p.z))<.001f,"lost grounded movement");

                var loaded=Walk(0,rank,1,1);
                var level=Walk(0,rank,1,0);
                var hard=Walk(0,rank,1,0,true);
                Check(loaded.motion.speed>haul,"cart upgrades did not improve hauling");
                haul=loaded.motion.speed;
                Check(loaded.motion.pull>level.motion.pull&&level.motion.pull>hard.motion.pull&&hard.motion.pull>.14f,
                    "cart lost terrain or weight resistance");
                cost=Effort(loaded);
                Check(cost<cartCost,"cart upgrades did not spare energy");
                cartCost=cost;
            }
            var full=Walk(3,3,1,1);
            var half=Walk(3,3,.5f,1);
            var downhill=Walk(3,3,1,-1);
            Check(full.motion.speed<half.motion.speed&&half.motion.speed<climb&&full.motion.speed<climb*.75f,
                "max upgrades cancelled load penalty");
            Check(downhill.motion.pull>0&&downhill.motion.speed>full.motion.speed,"loaded descent");

            var rest=new Game(73,new State{seed=73,random=73});
            rest.s.upgrades.Add("home");
            rest.s.improvements.Add(new Improvement{id="home",rank=3});
            Check(rest.RestPerHour==21,"wagon insulation");
            rest.s.upgrades.Add("house");
            Check(rest.RestPerHour==24,"house discarded wagon bonuses");
            rest.s.improvements.Add(new Improvement{id="house",rank=3});
            rest.p.x=Game.Bed.x; rest.p.z=Game.Bed.z;
            rest.s.energy=0;
            Check(rest.RestPerHour==33&&rest.Sleep(2)&&rest.s.energy==66,"sleep bonus stacking");
        }
    }
}
