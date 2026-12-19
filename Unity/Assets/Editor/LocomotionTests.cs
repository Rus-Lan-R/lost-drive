using System;
using UnityEngine;
using static LostDrive.Catalog;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public static class LocomotionTests
    {
        static Game Yard(float x=0, float z=2)
        {
            var game=new Game(73,new State{seed=73, random=73});
            game.p.x=x; game.p.z=z;
            game.p.y=game.ground.Get(x,z);
            return game;
        }

        static readonly Pos north=new Pos(0,-1), south=new Pos(0,1), east=new Pos(1,0);
        static void Check(bool ok,string what)
        {
            if(!ok)throw new Exception("Locomotion: "+what);
        }

        public static void Run()
        {
            Heaps();
            CartLoad();
            float walk=FlatRun(60,false),run=FlatRun(60,true);
            Check(walk>4.3f && walk<4.55f && run>walk*1.24f,"walk and sprint pace");
            foreach(int fps in new[]{10,20,30,120})
            {
                Check(Abs(FlatRun(fps,false)-walk)<.001f,"walk varies with frame rate");
                Check(Abs(FlatRun(fps,true)-run)<.001f,"sprint varies with frame rate");
            }
            var slow=Locomotion.Stick(new Vector2(20,0));
            Check(Locomotion.Stick(new Vector2(3,3)).sqrMagnitude==0,"stick drift");
            Check(slow.x>.2f&&slow.x<.45f&&slow.y==0,"fine control");
            Check(Abs(Locomotion.Stick(new Vector2(50,50)).magnitude-1)<.0001f,"stick diagonal");

            var g=Yard();
            g.s.upgrades.Add("boots");
            g.p.yaw=0;
            g.Step(1f/60,north,null,true);
            Check(g.motion.speed>0 && g.motion.speed<3 && Abs(g.p.yaw)<.36f,"snap on first frame");
            g.Step(.4f,north,null,true);
            Check(g.motion.speed>8 && Cos(g.p.yaw)<-.995f,"boot sprint or turn incomplete");
            float z=g.p.z;
            g.Step(.08f,null);
            Check(z-g.p.z<.2f && g.motion.speed==0,"release slides");
            g.Step(.3f,south);
            g.Step(.12f,north);
            Check(g.p.z<z+1.82f && g.motion.speed>3,"reversal sluggish");
            g.motion.Stop();
            z=g.p.z;
            g.Step(.2f,null);
            Check(g.p.z==z,"pause retained movement");

            g=Yard();
            g.Step(.3f,north,new Pos(0,6),true);
            Check(g.motion.forward<-.99f&&g.motion.speed<4,"backpedal while working");
            g.Step(.2f,north,new Pos(7,g.p.z));
            Check(g.motion.side>.95f,"strafe while aiming");
            g=Yard(3.05f,2);
            g.p.yaw=PI;
            g.Step(.05f,east,null,false,true);
            Check(g.s.volume>0,"dig ahead still used the old heading");
            g=Yard(3.05f,2);
            g.Step(.35f,east,null,true);
            Check(g.p.y>.25f&&g.motion.speed<5 && g.motion.grade>.1f,"uphill response");
            Check(Abs(g.p.y-g.ground.Get(g.p.x,g.p.z))<.001f,"lost surface on slope");

            g=Yard();
            g.Hold(g.Add("bag",1,2));
            g.Step(.6f,north,null,true);
            Check(g.motion.speed>3&&g.motion.speed<3.5f,"sprint with cargo");
            g=Yard();
            g.s.upgrades.Add("cart");
            g.Step(.6f,north);
            g.Step(.2f,null);
            var previous=new Pos(g.motion.cart.x,g.motion.cart.z);
            g.Step(.5f,null,new Pos(5,2));
            Check(Pos.Dist(previous,g.motion.cart)<.001f,"aim spun the cart");
            g.Step(.016f,south);
            Check(Pos.Dist(previous,g.motion.cart)<.1f,"cart teleported on reversal");
            g.Step(1.2f,south);
            Check(g.motion.cart.z<g.p.z-1.4f,"cart failed to follow turn");

            g=Yard(-.1f,0);
            g.s.upgrades.Add("conveyor");
            g.s.upgrades.Add("boots");
            var left=new Pos(-1,0);
            g.Step(.75f,left,null,true);
            float walked=g.motion.distance;
            g.Step(.25f,left,null,true);
            Check(g.p.x> -1.14f&&g.p.x< -1.1f&&g.motion.speed==0&&walked==g.motion.distance,"running through wall or phantom steps");
            g.Step(.5f,new Pos(-1,1),null,true);
            Check(g.p.z>2,"diagonal wall slide");
            g=Yard(pc.x+2.65f,pc.z);
            g.s.hasWaypoint=true; g.s.waypoint=pc;
            g.Step(.1f,left);
            Check(!g.s.hasWaypoint,"arrival at computer");
        }

        // Isolate the material from the grade. Both a level pile and a slope
        // have the same deep layer of scrap at the starting point.
        static Game Ramp(float rise)
        {
            float[] heights=Yard().ground.Save();
            int columns=(int)(Ground.Width/Ground.Cell)+1;
            for(int i=0;i<heights.Length;i++)
            {
                float x=Ground.MinX+i%columns*Ground.Cell;
                heights[i]=Max(0,5+rise*x);
            }
            return new Game(73,new State{seed=73,random=73},heights);
        }

        static Game WithCart(Game g, float fill)
        {
            g.s.bonusXp=Progression.MaxXp;
            g.s.income=gear["cart"].price;
            Check(g.Buy("cart"),"cart purchase");
            g.s.inventory[0]=RoundToInt(g.capacity*fill);
            return g;
        }

        static void CartLoad()
        {
            var solo=Yard();
            solo.s.inventory[0]=solo.capacity;
            var empty=WithCart(Yard(),0);
            var half=WithCart(Yard(),.5f);
            var full=WithCart(Yard(),1);
            foreach(var g in new[]{solo,empty,half,full})g.Step(.04f,north);
            Check(full.p.z>half.p.z && half.p.z>empty.p.z,"load did not affect starting effort");
            foreach(var g in new[]{solo,empty,half,full})g.Step(.5f,north);
            Check(Abs(solo.motion.speed-Locomotion.Pace)<.001f && Abs(empty.motion.speed-solo.motion.speed)<.001f,
                "penalized a backpack or empty cart");
            Check(full.motion.speed<half.motion.speed && half.motion.speed<empty.motion.speed,"cart load progression");
            float road=full.motion.speed/empty.motion.speed;
            empty.Step(.4f,north,null,true);
            full.Step(.4f,north,null,true);
            Check(full.motion.speed<empty.motion.speed*.95f,"sprint bypassed cart load");
            float z=full.p.z;
            full.Step(.15f,null);
            Check(full.motion.speed==0 && z-full.p.z<.2f,"loaded cart dragged the player after release");
            full.s.upgrades.Add("loader");
            full.Equip("loader");
            full.Step(.4f,north);
            Check(!full.motion.towing && Abs(full.motion.speed-Locomotion.Pace)<.001f,"cart slowed a vehicle");
            full.Equip("shovel");
            full.Step(.4f,north);
            Check(full.motion.towing && full.motion.speed<Locomotion.Pace,"cart did not reattach");
            full.Sell();
            full.Step(.5f,north);
            Check(Abs(full.motion.speed-Locomotion.Pace)<.01f,"unloading left cart resistance");

            // Compare ratios against an empty cart on the same incline so
            // normal hill and soft-ground penalties cannot satisfy the test.
            float Ratio(float slope)
            {
                var light=WithCart(Ramp(slope),0);
                var heavy=WithCart(Ramp(slope),1);
                foreach(var g in new[]{light,heavy})
                {
                    g.p.yaw=PI/2;
                    g.Step(.4f,null);
                    Check(g.p.x==0 && g.p.z==2,"cart rolled while idle on slope");
                    g.Step(.8f,east);
                }
                return heavy.motion.speed/light.motion.speed;
            }
            float uphill=Ratio(1),level=Ratio(0),downhill=Ratio(-1);
            Check(uphill>.25f && uphill+.1f<level && uphill+.1f<downhill && level<road && road<.95f,
                "loaded ascent must be harder than level travel or descent and still passable");

            // The player has cleared the ridge but the wheels are still on the incline.
            var heights=Ramp(1).ground.Save();
            for(int i=0;i<heights.Length;i++)heights[i]=Min(5,heights[i]);
            var crest=WithCart(new Game(73,new State{seed=73,random=73},heights),1);
            crest.p.x=.35f;
            crest.p.yaw=PI/2;
            crest.Step(.5f,east);
            float climbing=crest.motion.speed;
            Check(Abs(crest.motion.grade)<.001f,"player not on level ground at crest");
            crest.Step(1.5f,east);
            Check(crest.motion.speed>climbing*1.1f,"load ignored incline under the wheels");
        }

        static void Heaps()
        {
            var wreck=Ramp(0);
            var car=wreck.Add("car",2,2,.72f,0);
            wreck.Step(1.3f,east);
            Check(car.buried && wreck.p.x>.6f && wreck.p.x<.71f,"walked through exposed car");
            wreck.Step(2f,new Pos(1,-1));
            Check(wreck.p.z<-.1f && wreck.p.x>1,"unable to skirt a wreck");
            var hidden=Ramp(0);
            hidden.Add("car",2,2,2.6f,0);
            hidden.Step(1.3f,east);
            Check(hidden.p.x>2.5f,"hidden car blocked the path");
            var flat=Ramp(0);
            var hill=Ramp(1);
            var downhill=Ramp(-1);
            foreach(var g in new[]{flat,hill,downhill})
            {
                g.Step(.6f,east,null,true);
                Check(!g.motion.running&&g.motion.sink>.16f&&g.motion.sink<.24f,"soft ground or sprint on pile");
                Check(g.motion.strideDistance>g.motion.distance*1.45f,"stride not shortened");
                Check(g.s.volume==0&&g.money==0&&g.ground.revision==0,"walking excavated the hill");
            }
            float pace=flat.motion.speed;
            Check(Abs(pace-2.093f)<.01f,"level pile speed");
            Check(hill.motion.speed<pace*.6f && hill.motion.speed>1 && downhill.motion.speed>hill.motion.speed,"ascent effort");
            flat.Step(.3f,east);
            Check(Abs(flat.motion.speed-pace)<.001f,"sprint bypasses soft ground");
            flat.s.upgrades.Add("boots");
            flat.Step(.4f,east,null,true);
            Check(flat.motion.speed>pace && flat.motion.speed<3,"boot grip on scrap");
            var yard=Yard();
            yard.ground.Dump(0,2,2,.6f);
            yard.Step(.4f,null);
            Check(yard.motion.sink>.15f,"delivery not soft");
            yard.ground.Dig(0,2,2,1);
            yard.Step(.4f,north,null,true);
            Check(yard.motion.sink==0 && yard.motion.running && yard.motion.speed>5.8f,"dug path still slow");
        }

        static float FlatRun(int fps,bool run)
        {
            var g=Yard();
            for(int i=0;i<fps;i++)g.Step(1f/fps,north,null,run);
            return 2-g.p.z;
        }
    }
}
