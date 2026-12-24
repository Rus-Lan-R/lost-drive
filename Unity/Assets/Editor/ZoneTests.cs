using System;

namespace LostDrive
{
    public static class ZoneTests
    {
        static readonly float[] flat = new float[((int)(Ground.Width / Ground.Cell) + 1) *
            ((int)(Ground.Depth / Ground.Cell) + 1)];

        static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception("Work zones: " + message);
        }

        static Game Yard(params string[] ids)
        {
            var g = new Game(73, new State { seed = 73, random = 73, bonusXp = Progression.MaxXp, deliveryPaused = true, income = 100000 }, flat);
            foreach (var id in ids) Check(g.Buy(id), "failed purchase " + id);
            return g;
        }

        static Game Reload(Game g, Func<State, State> roundTrip) =>
            new Game(g.s.seed, roundTrip(g.s), g.ground.Save());

        static bool Same(Pos a, Pos b) => a != null && b != null && Pos.Dist(a, b) < .001f;

        static void Until(Game g, Func<bool> ready, string message)
        {
            for (int i = 0; i < 500 && !ready(); i++) g.Step(.1f, null);
            Check(ready(), message);
        }

        public static void Run(Func<State, State> roundTrip)
        {
            LegacyAndIsolation(roundTrip);
            DirectDrops(roundTrip);
            Pickups(roundTrip);
            InFlight(roundTrip);
            RadarAndDrill();
            ProductionLine(roundTrip);
        }

        static void DirectDrops(Func<State, State> roundTrip)
        {
            var g=Yard("conveyor","digbot","stacker","radar","spider","drone","robot","sortbot","piler");
            var pivot=new Pos(18,-28);
            var old=g.WorkSite("digbot");
            float dx=old.x-g.s.digbot.x, dz=old.z-g.s.digbot.z;
            var pile=g.DropPile(pivot);
            Check(pile!=null && Math.Abs(Pos.Dist(pile,pivot)-2.65f)<.001f &&
                Same(pile,new Pos(pivot.x+dx,pivot.z+dz)),"bucket direction changed in free space");
            int cash=g.money;
            g.s.digbot.volume=.4f;
            g.s.stacker.cargo="box";
            g.s.stacker.amount=7;
            g.s.spider.off=true;
            g.s.spider.fill=.6f;
            g.s.power.cells[2]=17;
            g.s.drone.y=3.5f;
            var ids=Game.ZoneUnits;
            var points=new[] {pivot,new Pos(7,-5),new Pos(12,-20),new Pos(26,-15),new Pos(-23,-18),new Pos(31,9),new Pos(14,-30),new Pos(-22,14)};
            g.ground.Dump(26,-15,1.6f,1.1f);
            for(int i=0;i<ids.Length;i++)
            {
                string id=ids[i];
                Check(g.DropUnit(id,points[i],i%3) && Same(g.UnitPosition(id),points[i]),"drop moved away from pointer "+id);
                Check(!g.DropUnit(id,Catalog.pc,0) && !g.DropUnit(id,null,1) &&
                    !g.DropUnit(id,new Pos(47,0),1) && !g.DropUnit(id,points[i],3),"invalid drop accepted "+id);
            }
            Check(!g.DropUnit("stacker",new Pos(30,-32),2) && !g.DropUnit("arm",pivot,1) &&
                g.DropPile(Catalog.pc)==null,"invalid stacker route or occupied pivot");
            g=Reload(g,roundTrip);
            for(int i=0;i<ids.Length;i++)
                Check(Same(g.UnitPosition(ids[i]),points[i]) && g.ZoneSize(ids[i])==i%3 &&
                    Same(g.WorkSite(ids[i]),ids[i]=="digbot"?pile:points[i]),"lost direct placement "+ids[i]);
            Check(g.s.stacker.Loaded && g.s.stacker.amount==7 && g.s.digbot.volume==.4f &&
                g.s.spider.off && g.s.spider.fill==.6f && g.LevelOf("spider")==17 && g.money==cash,
                "drop lost cargo, power, cash, or disabled state");
            Check(Math.Abs(g.s.drone.y-g.ground.Get(26,-15)-3.5f)<.001f,"flight clearance changed");

            // The default aiming direction would cross the boundary.
            var edge=new Pos(dx>0?46:-46,dz>0?24:-50);
            var safe=g.DropPile(edge);
            Check(safe!=null && g.CanWorkAt(safe) && g.DropUnit("digbot",edge,2) &&
                Same(g.WorkSite("digbot"),safe) && Same(g.s.digbot,edge),"unsafe fallback pile");
        }

        static void LegacyAndIsolation(Func<State, State> roundTrip)
        {
            var g = Yard("conveyor", "digbot", "stacker", "radar", "spider", "drone", "robot");
            var shared = new Pos(4, -2);
            Check(g.SetWorkSite(shared), "shared order");
            g.s.zones = null; // Old saves only had s.site.
            g.s.spider.fill = .63f;
            g.s.radar.cycle = .37f;
            g.s.stacker.off = true;
            g.s.power.cells[2] = 17;
            g = Reload(g, roundTrip);
            foreach (string id in Game.ZoneUnits)
                if (id != "robot") Check(Same(g.WorkSite(id), shared), "lost legacy centre for " + id);
            Check(g.WorkSite("robot") == null, "restricted legacy collector");
            var oldSpider = new Pos(g.s.spider.x, g.s.spider.z);
            var oldRadar = new Pos(g.s.radar.x, g.s.radar.z);
            int money = g.money;
            Check(g.SetWorkSite("drone", new Pos(28, -26), 1), "reassign drone");
            Check(Same(g.s.spider, oldSpider) && Same(g.s.radar, oldRadar) && Same(g.WorkSite("spider"), shared) &&
                Math.Abs(g.s.radar.cycle - .37f) < .001f, "drone order moved or reset its neighbours");
            Check(!g.SetWorkSite("drone", Catalog.pc) && !g.SetWorkSite("drone", new Pos(49, -15)) &&
                !g.SetWorkSite("drone", shared, 3) && !g.SetWorkSite("conveyor", shared) &&
                Same(g.WorkSite("drone"), new Pos(28, -26)) && g.ZoneSize("drone") == 1,
                "invalid edit accepted or previous order changed");

            string[] ids = { "digbot", "stacker", "radar", "spider", "robot" };
            var sites = new[] { new Pos(18, -28), new Pos(7, -5), new Pos(-25, -18), new Pos(16, 11), new Pos(30, 10) };
            for (int i = 0; i < ids.Length; i++)
                Check(g.SetWorkSite(ids[i], sites[i], i % 3), "assign " + ids[i]);
            g = Reload(g, roundTrip);
            for (int i = 0; i < ids.Length; i++)
                Check(Same(g.WorkSite(ids[i]), sites[i]) && g.ZoneSize(ids[i]) == i % 3, "lost order " + ids[i]);
            Check(Same(g.WorkSite("drone"), new Pos(28, -26)) && g.ZoneSize("drone") == 1 &&
                g.s.stacker.off && g.LevelOf("spider") == 17 && Math.Abs(g.s.spider.fill - .63f) < .001f &&
                g.money == money, "repositioning changed progress, power, switches or balance");
        }

        static void Pickups(Func<State, State> roundTrip)
        {
            // Each machine has one valid package and one inside its maximum
            // reach but outside the chosen radius. Even spider bags must obey it.
            foreach (string id in new[] { "robot", "drone", "stacker" })
            {
                var g = id == "stacker" ? Yard("conveyor", id) : Yard(id);
                var site = id == "stacker" ? new Pos(5, -2) : new Pos(19, -18);
                float small = g.ZoneRadius(id, 0), large = g.ZoneRadius(id, 2);
                Check(small > 0 && small < large && g.SetWorkSite(id, site, 0), "small zone " + id);
                var near = g.Add("box", site.x, site.z + .5f);
                var far = g.Add("bag", site.x + (small + large) / 2, site.z);
                far.fromSpider = true;
                g.Step(35, null);
                Check(g.s.sold == 1 && !g.s.items.Contains(near) && g.s.items.Contains(far), "pickup limits " + id);
                if (id == "robot")
                {
                    Check(!g.SetWorkSite("drone", site) && g.SetWorkSite("robot", null), "unowned drone or free mode");
                    g = Reload(g, roundTrip);
                    Check(g.WorkSite("robot") == null, "collector still zoned after clearing");
                    g.Add("box", 33, -20);
                }
                else Check(g.SetWorkSite(id, site, 2), "increase radius " + id);
                Until(g, () => g.s.sold == (id == "robot" ? 3 : 2), "expanded reach ignored by " + id);
            }
        }

        static void InFlight(Func<State, State> roundTrip)
        {
            var g = Yard("drone");
            var start = new Pos(18, -20);
            var end = new Pos(30, 10);
            Check(g.SetWorkSite("drone", start), "initial drone site");
            int before = g.money;
            int value = g.PiecePrice(g.Add("box", start.x, start.z));
            Until(g, () => g.s.drone.Loaded, "cargo not picked up");
            int ignored = g.Add("box", start.x, start.z + 1).id;
            Check(g.SetWorkSite("drone", end) && g.s.drone.Loaded && g.money == before, "rerouting lost or sold cargo");
            var airborne = new Pos(g.s.drone.x,g.s.drone.z);
            end=new Pos(24,9);
            Check(g.DropUnit("drone",end,2) && Same(g.s.drone,airborne) && g.s.drone.Loaded &&
                Same(g.WorkSite("drone"),end),"direct drop interrupted a delivery");
            g = Reload(g, roundTrip);
            g.Step(35, null);
            Check(g.s.drone.delivered == 1 && g.s.sold == 1 && g.money == before + value &&
                g.s.items.Exists(b => b.id == ignored) && Pos.Dist(g.s.drone, end) < .15f,
                "drone did not finish delivery and return to its new site");
        }

        static void RadarAndDrill()
        {
            var g = Yard("radar", "spider");
            var site = new Pos(18, -18);
            Check(g.SetWorkSite("spider", new Pos(-20, -18)) && g.SetWorkSite("radar", site, 0), "split search team");
            float x = site.x + (g.ZoneRadius("radar", 0) + g.RadarReach) * .5f;
            g.ground.Dump(x, site.z, 1.6f, 1);
            var disk = g.Add("disk", x, site.z, .25f);
            g.Step(12, null);
            Check(g.RadarSignal == null && disk.buried, "restricted radar scanned outside its zone");
            Check(g.SetWorkSite("radar", site), "expand radar");
            Until(g, () => g.RadarSignal == disk, "radar missed its own signal");
            var nearby = new Pos(x - 5, site.z);
            Check(g.SetWorkSite("spider", nearby, 0) && g.RadarSignal == disk, "drill move reset the radar");
            g.Step(8, null);
            Check(disk.buried && g.s.volume == 0, "drill followed a signal outside its chosen zone");
            Check(g.SetWorkSite("spider", nearby) && g.RadarSignal == disk, "expand drill radius");
            Until(g, () => !disk.buried, "drill ignored signal within its new zone");
            Check(g.s.items.Contains(disk) && g.s.sold == 0, "drill destroyed or sold a find");
        }

        static void ProductionLine(Func<State, State> roundTrip)
        {
            // Link just the excavator and stacker. Other machinery works elsewhere.
            var g = Yard("conveyor", "digbot", "stacker", "spider");
            var pile = new Pos(7, -5);
            Check(g.SetWorkSite("spider", new Pos(-22, -24)) && g.SetWorkSite("digbot", pile) &&
                g.SetWorkSite("stacker", pile), "targeted production line");
            var d = g.s.digbot;
            float span = 3 / Pos.Dist(d, pile);
            g.ground.Dump(d.x + (d.x - pile.x) * span, d.z + (d.z - pile.z) * span, 1.9f, 1.6f);
            Until(g, () => d.volume > 0, "empty bucket");
            float cargo = d.volume;
            Check(g.SetWorkSite("spider", new Pos(-18, -23)) && d.volume == cargo, "drill order emptied bucket");
            g = Reload(g, roundTrip);
            Until(g, () => g.s.stacker.earned > 0, "shared pile did not reach belt");
            Check(g.s.digbot.loads > 0 && g.s.stacker.delivered > 0 && g.s.spider.bags == 0 &&
                Same(g.WorkSite("spider"), new Pos(-18, -23)), "independent team disturbed production");
        }
    }
}
