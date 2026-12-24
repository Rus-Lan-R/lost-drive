using System;

namespace LostDrive
{
    public static class HaulerTests
    {
        static void Check(bool ok,string reason)
        {
            if(!ok)throw new Exception("Scrap haulers: "+reason);
        }

        static Game Yard(params string[] ids)
        {
            var s=new State {seed=73,random=73,ownedPlots=1,deliveryPaused=true,income=100000,bonusXp=Progression.MaxXp,
                power=new PowerStore {cells=new float[]{100,100,100,100,100,100,100,17,45,0}}};
            var g=new Game(73,s,new float[((int)(Ground.Width/Ground.Cell)+1)*((int)(Ground.Depth/Ground.Cell)+1)]);
            Check(g.LevelOf("loader")==17 && g.LevelOf("excavator")==45 && g.LevelOf("crane")==0,
                "save migration changed fuel tanks");
            foreach(string id in ids)
                Check(g.Buy(id) && g.PowerReady(id) && g.LevelOf(id)==100 && g.ZoneSize(id)==2,
                    "purchase "+id);
            return g;
        }

        static void Until(Game g,Func<bool> ready,string label)
        {
            for(int i=0;i<800 && !ready();i++)g.Step(.1f,null);
            Check(ready(),label);
        }

        public static void Run(Func<State,State> roundTrip)
        {
            Sorting();
            Transit(roundTrip);
            Cooperation(roundTrip);
            North();
        }

        static void Sorting()
        {
            var g=Yard("sortbot");
            var site=new Pos(11,8);
            Check(g.SetWorkSite("sortbot",site),"sorting site");
            var small=g.Add("can",15,-9);
            var tech=g.Add("fridge",-18,14);
            var scrap=g.Add("car",18,-4);
            var disk=g.Add("disk",17,11);
            var clue=g.Add("clue",13,13);
            var locked=g.Add("washer",22,2);
            g.ground.Dump(-14,-14,2,1);
            var hidden=g.Add("tire",-14,-14,1);
            var held=g.Add("box",0,3);
            g.Hold(held);
            int balance=g.money;
            Until(g,()=>g.s.sortbot.delivered==3,"all three groups");
            int i=0;
            foreach(var piece in new[]{small,tech,scrap})
                Check(g.s.items.Contains(piece) && Pos.Dist(piece,Game.SortPile(site,i++))<.01f,
                    "wrong pile for "+piece.kind);
            float battery=g.LevelOf("sortbot");
            g.Step(5,null);
            Check(g.s.sortbot.delivered==3 && battery==g.LevelOf("sortbot") && battery<100 &&
                g.money==balance && g.s.sold==0 && g.held==held && hidden.buried &&
                disk.x==17 && clue.x==13 && locked.x==22 && g.s.items.Count==8 && !g.s.sortbot.Loaded,
                "repeated haul, sale, stolen find or idle drain");
            g.s.sold=g.PlotQuota(2);
            Check(g.BuyPlot(2),"buy east");
            Until(g,()=>g.s.sortbot.delivered==4,"re-scan newly purchased lot");
            Check(Pos.Dist(locked,tech)<3 && Pos.Dist(locked,tech)>1.4f,"overlapping appliances");
        }

        static void Transit(Func<State,State> roundTrip)
        {
            var g=Yard("piler");
            var site=new Pos(12,10);
            Check(g.DropUnit("piler",site,0),"small zone");
            var bag=g.Add("bag",-18,13);
            bag.fromSpider=true;
            int id=bag.id;
            g.Step(2,null);
            Check(g.LevelOf("piler")==100 && g.s.items.Count==1,"ignored zone");
            Check(g.SetWorkSite("piler",site),"whole yard");
            Until(g,()=>g.s.piler.Loaded,"bag pick up");
            Check(g.s.items.Count==0 && g.s.piler.cargo==bag,"cargo ownership");
            int slot=Array.IndexOf(Game.PoweredUnits,"piler");
            Check(!Game.FuelSlot(slot) && Game.FuelSlot(9),"wrong energy type");
            g.s.power.cells[slot]=0;
            g=new Game(g.s.seed,roundTrip(g.s),g.ground.Save());
            g.Step(4,null);
            var bot=g.s.piler;
            var redirected=new Pos(8,-8);
            Check(bot.Loaded && bot.cargo.id==id && g.s.items.Count==0 && g.NeedsRecharge &&
                g.SetWorkSite("piler",redirected) && bot.x==-18 && g.Refill("piler"),"midair save or relocation");
            bot.off=true;
            Until(g,()=>bot.delivered==1,"finish pending drop");
            var result=g.s.items[0];
            Check(!bot.Loaded && result.id==id && result.fromSpider && Pos.Dist(result,redirected)<.01f,
                "lost cargo identity, tag or drop point");
            g.Add("barrel",14,8);
            g.Step(4,null);
            Check(g.s.items.Count==2 && bot.target==0 && bot.delivered==1,"picked up while off");
            bot.off=false;
            Until(g,()=>bot.delivered==2,"resume");
            Check(Pos.Dist(result,g.s.items[1])<2,"did not gather into one pile");
        }

        static void Cooperation(Func<State,State> roundTrip)
        {
            var g=Yard("sortbot","piler");
            Check(g.SetWorkSite("sortbot",new Pos(10,10)) && g.SetWorkSite("piler",new Pos(10,-9)),"independent sites");
            g.Add("wire",16,14);
            g.Add("barrel",16,-13);
            g.Step(.1f,null);
            Check(g.s.piler.target!=0 && g.s.sortbot.target!=0 && g.s.piler.target!=g.s.sortbot.target,"shared target");
            Until(g,()=>g.s.sortbot.delivered==2 && g.s.piler.delivered==1,"handover");
            g=new Game(73,roundTrip(g.s),g.ground.Save());
            g.Step(8,null);
            Check(g.s.items.Count==2 && g.s.items[0].id!=g.s.items[1].id && g.s.sortbot.delivered==2 &&
                g.s.piler.delivered==1 && !g.s.sortbot.Loaded && !g.s.piler.Loaded,"pickup loop after reload");
        }

        static void North()
        {
            var g=Yard("sortbot");
            g.s.found=true;
            g.s.ownedPlots=(1<<Game.FirstExpansion)-1;
            Check(g.BuyPlot(Game.Plots-1),"north plot");
            g.s.items.Clear();
            g=new Game(73,g.s,new float[g.ground.Save().Length]);
            var site=new Pos(43,17);
            Check(g.SetWorkSite("sortbot",site),"edge site");
            var gap=g.Add("bag",5,g.North+20);
            var remote=g.Add("sofa",-43,g.North+3);
            Until(g,()=>g.s.sortbot.delivered==1,"whole map reach");
            Check(Pos.Dist(remote,Game.SortPile(site,2))<.01f && g.OwnsLand(remote.x,remote.z,1.08f) &&
                gap.z==g.North+20,"locked strip or invalid edge drop");
        }
    }
}
