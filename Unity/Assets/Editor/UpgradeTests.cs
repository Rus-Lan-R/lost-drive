using System;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public static class UpgradeTests
    {
        static void Check(bool ok,string message)
        {
            if(!ok)throw new Exception("Upgrades: "+message);
        }

        // Keep range checks on bare ground and give each digging tool an
        // identical, untouched heap. Ground copies this initial grid.
        static readonly float[] flat=new float[(1+(int)(Ground.Width/Ground.Cell))*
            (1+(int)(Ground.Depth/Ground.Cell))];
        static Game Yard(int cash=1000000) =>
            new Game(73,new State{seed=73,random=73,bonusXp=Progression.MaxXp,income=cash},flat);

        public static void Run(Func<State,State> roundTrip)
        {
            Purchases(roundTrip);
            Digging("shovel",1.12f,.12f,.46f,.09f);
            Digging("excavator",2.25f,.25f,1.25f,.20f);
            Tools();
            LogisticsAndSearch();
        }

        static void Purchases(Func<State,State> roundTrip)
        {
            var poor=Yard(29);
            Check(poor.Level("shovel")==1&&poor.Bonus("shovel")==0,"starter shovel");
            Check(!poor.Upgrade("shovel")&&poor.money==29&&poor.Level("shovel")==1,"shovel bought on credit");
            poor.s.income++;
            Check(poor.Upgrade("shovel")&&poor.money==0&&poor.Level("shovel")==2,"exact shovel price");

            var old=new State{seed=73,random=73,income=100000,improvements=null};
            old.upgrades.Add("bag");
            var legacy=new Game(73,old,flat);
            Check(legacy.Level("bag")==1&&legacy.capacity==36&&legacy.Upgrade("bag")&&legacy.capacity==48,
                "legacy purchase lost or could not be improved");

            var g=Yard();
            int balance=g.money;
            Check(g.Level("invalid")==0&&g.Bonus("invalid")==0&&!g.Upgrade("invalid")&&g.money==balance,
                "unknown equipment");
            var owned=new List<string>{"shovel"};
            foreach(var item in Catalog.upgrades)
            {
                string id=item.id;
                Check(g.Level(id)==0&&g.Bonus(id)==0&&!g.Upgrade(id)&&g.money==balance,"unowned "+id);
                balance-=item.price;
                Check(g.Buy(id)&&g.Level(id)==1&&g.Bonus(id)==0&&g.money==balance,"purchase "+id);
                if(id=="arm")
                {
                    balance-=item.price;
                    Check(g.Buy(id)&&g.money==balance&&g.ArmCount==2&&g.ArmStock==1&&g.Level(id)==1,
                        "repeat arm purchase was an upgrade");
                }
                else Check(!g.Buy(id)&&g.money==balance,"duplicate purchase "+id);
                owned.Add(id);
            }
            Check(owned.Count==UpgradePath.All.Length,"catalog and progression tree disagree");
            foreach(string id in owned)
            {
                var path=UpgradePath.ById[id];
                for(int rank=1;rank<=3;rank++)
                {
                    balance-=path.prices[rank];
                    Check(path.prices[rank]>0&&g.Upgrade(id)&&g.Bonus(id)==rank&&g.Level(id)==rank+1&&g.money==balance,
                        id+" upgrade "+rank);
                }
                Check(!g.Upgrade(id)&&g.Level(id)==4&&g.money==balance,"exceeded maximum "+id);
            }
            var restored=new Game(73,roundTrip(g.s),flat);
            Check(restored.money==balance,"upgrade costs changed on reload");
            balance-=Catalog.gear["arm"].price;
            Check(restored.Buy("arm")&&restored.ArmCount==3&&restored.Level("arm")==4&&restored.money==balance,
                "new arm lost the shared maximum level");
            foreach(string id in owned)
                Check(restored.Level(id)==4&&restored.Bonus(id)==3&&!restored.Upgrade(id)&&restored.money==balance,
                    "lost maximum level on reload "+id);
        }

        static void Digging(string tool,float radius,float widthGain,float depth,float depthGain)
        {
            float previous=0;
            var aim=new Pos(1,2);
            for(int rank=0;rank<=3;rank++)
            {
                var g=Yard();
                if(tool!="shovel")Check(g.Buy("loader"),"loader prerequisite");
                if(tool=="excavator")Check(g.Buy(tool),"excavator purchase");
                for(int i=0;i<rank;i++)Check(g.Upgrade(tool),"improve "+tool);
                g.Equip(tool);
                g.ground.Dump(aim.x,aim.z,5,5);
                g.p.y=g.ground.Get(g.p.x,g.p.z);
                g.Dig(aim);
                float volume=g.s.volume;
                Check(Abs(g.DigRadius-radius-widthGain*rank)<.001f,tool+" radius at rank "+rank);
                float dug=5-g.ground.Get(aim.x,aim.z);
                Check(volume>previous&&Abs(dug-depth-depthGain*rank)<.001f,tool+" volume or depth at rank "+rank);
                previous=volume;
            }
        }

        static void LogisticsAndSearch()
        {
            var clues=new Game(73);
            LandTests.OpenCore(clues);
            clues.s.bonusXp=Progression.MaxXp;
            clues.s.income=100000;
            foreach(string id in new[]{"log","photo","witness"})
            {
                Check(clues.Buy(id),"clue "+id);
                for(int i=1;i<=3;i++)
                {
                    float before=clues.radius;
                    Check(clues.Upgrade(id)&&clues.radius<before&&Pos.Dist(clues.circle,clues.target)<clues.radius,
                        "search perimeter no longer contains the disk");
                }
            }
            clues.s.clues=3;
            Check(clues.radius>0&&Pos.Dist(clues.circle,clues.target)<clues.radius,"minimum search perimeter");

            for(int rank=0;rank<=3;rank++)
            {
                var yard=Yard();
                foreach(var id in new[]{"robot","lot","dispatcher","fleet"})
                {
                    Check(yard.Buy(id),"buy "+id);
                    for(int i=0;i<rank;i++)Check(yard.Upgrade(id),"upgrade "+id);
                }
                var pad=Catalog.pads[2];
                Check(Abs(yard.PadLimit(2)-4.8f-rank)<.001f&&yard.PadLimit(1)==4.8f,"storage area");
                yard.ground.Dump(pad.x,pad.z,2,4.7f+rank);
                Check(yard.CanUnload(2),"warehouse stopped too early");
                yard.ground.Dump(pad.x,pad.z,2,.2f);
                Check(!yard.CanUnload(2),"warehouse overflow");
                Check(Abs(yard.DeliveryDelay-29*(1-.15f*rank))<.001f,"fleet and dispatcher wait");
                yard.Step(.05f,null);
                Check(yard.s.hasTrip&&yard.s.trip.pad==0,"auto delivery");
                yard.s.trip.elapsed=TruckRoute.EndTime(0)-.01f;
                yard.Step(.05f,null);
                Check(!yard.s.hasTrip&&Abs(yard.s.arrival-yard.s.time-29*(1-.15f*rank))<.001f,"dispatcher wait");

                var bot=yard.s.robot;
                float start=bot.x;
                var item=yard.Add("can",start-5,bot.z);
                yard.Step(.1f,null);
                float speed=1+.2f*rank;
                Check(Abs(start-bot.x-.29f*speed)<.001f,"robot travel");
                item.x=bot.x;
                yard.Step(.05f,null);
                Check(yard.s.sold==1&&Abs(yard.robotClock-Economy.RobotDelay/speed)<.001f,"robot cycle");
            }
        }

        static void Tools()
        {
            float cooldown=.46f;
            for(int rank=0;rank<=3;rank++)
            {
                var g=Yard();
                foreach(string id in new[]{"bag","gloves","magnet","detector","loader","crane"})
                {
                    Check(g.Buy(id),"tool purchase "+id);
                    for(int i=0;i<rank;i++)Check(g.Upgrade(id),"improve "+id);
                }
                Check(g.capacity==36+12*rank,"bag capacity");
                g.ground.Dump(1,2,1,.8f);
                g.Dig(new Pos(1,2));
                Check(g.s.volume>0&&g.cooldown>0&&g.cooldown<cooldown,"glove speed at rank "+rank);
                cooldown=g.cooldown;

                g.Equip("crane");
                Check(Abs(g.reach-(3.3f+rank))<.001f,"crane reach");
                var heavy=g.Add("washer",g.p.x,g.p.z-g.reach-Catalog.sizes["washer"].radius-.5f);
                Check(g.InReach(heavy)&&g.CanCarry(heavy),"crane could not reach load");
                heavy.z-=.1f;
                Check(!g.InReach(heavy),"crane grabbed beyond reach");

                g.Equip("detector");
                var disk=g.Add("disk",g.p.x+18+6*rank+.1f,g.p.z);
                Check(g.detector==null,"detector exceeded range");
                disk.x-=.2f;
                Check(g.detector==disk,"detector missed in-range disk");
                g.cooldown=0;
                g.Dig(disk);
                Check(Abs(g.cooldown-.55f/(1+.15f*rank))<.001f,"detector pulse delay");

                g.Equip("magnet");
                float range=4.5f+rank;
                var inside=g.Add("can",g.p.x,g.p.z-range+.1f);
                var outside=g.Add("can",g.p.x,g.p.z-range-.1f);
                float near=inside.z,far=outside.z;
                g.Step(.05f,null);
                Check(inside.z>near&&outside.z==far,"magnet boundary at rank "+rank);
            }
        }
    }
}
