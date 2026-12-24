using UnityEngine;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class Game
    {
        // Stable save bits. The four outer lots surround the original five on
        // the same height grid, so buying land never resets an excavation.
        public const int FirstRim = 5, FirstExpansion = 9, Plots = 14;
        internal const int OriginalMask = (1 << FirstExpansion) - 1;
        const int CoreMask = (1 << FirstRim) - 1;
        public const int ExpansionDepth = 16, OriginalNorth = Ground.MinZ + 2;
        public const int NorthLimit = OriginalNorth - (Plots-FirstExpansion)*ExpansionDepth;
        public int North => ground.StartZ + 2;
        public bool OriginalComplete => (s.ownedPlots & OriginalMask)==OriginalMask;
        public int VisiblePlots => s.found && OriginalComplete ? Plots : FirstExpansion;
        public const string PendingLead = "Улика сохранена. Она пригодится после четвёртой покупки земли.";
        public const string ExpandHint = "Выбери любой северный участок. Через чужие участки можно пройти.";
        public const string FinishMapHint = "Кошелёк спасён. Выкупи оставшиеся участки, чтобы расширить свалку на север.";
        static Rect Extension(int step) => new Rect(-46,OriginalNorth-ExpansionDepth*step,92,ExpansionDepth);
        static readonly (string name, Rect bounds)[] plots = {
            ("Главный двор",       new Rect(-20,-16,40,40)),
            ("Западный склон",     new Rect(-34,-16,14,40)),
            ("Восточный склон",    new Rect( 20,-16,14,40)),
            ("Северо-запад",       new Rect(-34,-34,34,18)),
            ("Северо-восток",      new Rect(  0,-34,34,18)),
            ("Западная окраина",   new Rect(-46,-34,12,58)),
            ("Восточная окраина",  new Rect( 34,-34,12,58)),
            ("Дальний запад",      new Rect(-46,-50,46,16)),
            ("Дальний восток",     new Rect(  0,-50,46,16)),
            ("Северный отвал",    Extension(1)),
            ("Авторазборка",      Extension(2)),
            ("Склад техники",     Extension(3)),
            ("Промзона",          Extension(4)),
            ("Дальний полигон",   Extension(5))
        };
        static readonly int[] prices = { 0,140,370,750,1250,1750,2100,2600,3100,4000,5500,7500,10000,13500 };
        // Sale milestones belong to the purchase number, never to a location.
        static readonly int[] quotas = { 15,45,85,140 };

        public static Rect PlotBounds(int id) => plots[id].bounds;
        public static string PlotName(int id) => plots[id].name;
        public static int PlotAt(float x,float z)
        {
            if (z < OriginalNorth)
                return Min(Plots-1,FirstExpansion-1+CeilToInt((OriginalNorth-z)/ExpansionDepth));
            if (z < -34) return x < 0 ? 7 : 8;
            if (Abs(x) > 34) return x < 0 ? 5 : 6;
            if (z < -16) return x < 0 ? 3 : 4;
            if (Abs(x) > 20) return x < 0 ? 1 : 2;
            return 0;
        }

        public bool OwnsPlot(int id) => id >= 0 && id < Plots && (s.ownedPlots & (1 << id)) != 0;
        public bool OwnsLand(float x,float z) => z>=North && OwnsPlot(PlotAt(x,z));
        public bool OwnsLand(Pos at) => at != null && OwnsLand(at.x,at.z);

        static bool TouchesPlot(int id,float x,float z,float radius)
        {
            var r = PlotBounds(id);
            float dx = x - Clamp(x,r.xMin,r.xMax), dz = z - Clamp(z,r.yMin,r.yMax);
            return dx*dx + dz*dz < radius*radius;
        }

        public bool OwnsLand(float x,float z,float radius)
        {
            if (!OwnsLand(x,z) || Abs(x)+radius>46 || z-radius < North || z+radius > 24) return false;
            for (int i=1;i<Plots;i++)
                if (!OwnsPlot(i) && TouchesPlot(i,x,z,radius)) return false;
            return true;
        }

        // Retain the seeded prices of the two northern hills in existing yards.
        public int PlotPrice(int id) => prices[(id==3 || id==4) && (DiskRoll(0)&1)==0 ? 7-id : id];
        public int PlotQuota(int id)
        {
            if (s.found || s.heroDisk!=0 || !PlotAvailable(id)) return 0;
            int purchased=PlotCount-1;
            return purchased>=0 && purchased<quotas.Length ? quotas[purchased] : 0;
        }
        public int PlotWork => Max(0,s.sold - s.soldAtPurchase);
        public int PlotCount
        {
            get
            {
                int count = 0;
                for (int i=0;i<Plots;i++) if (OwnsPlot(i)) count++;
                return count;
            }
        }
        // Only a default for the UI. The player can pick any other lot for sale.
        public int NextPlot
        {
            get
            {
                int best=-1;
                for (int id=1;id<VisiblePlots;id++)
                    if (!OwnsPlot(id) && (best<0 || PlotPrice(id)<PlotPrice(best))) best=id;
                return best;
            }
        }

        public bool PlotAvailable(int id) => id > 0 && id < VisiblePlots && !OwnsPlot(id);
        public bool CanBuyPlot(int id) => PlotAvailable(id) && PlotWork >= PlotQuota(id) && money >= PlotPrice(id);

        public bool BuyPlot(int id)
        {
            if (!CanBuyPlot(id)) return false;
            s.cost += PlotPrice(id);
            s.soldAtPurchase = s.sold;
            s.ownedPlots |= 1 << id;
            if (id >= FirstExpansion)
            {
                // Grow only as far as the chosen lot. Intermediate strips are
                // traversable, but their loot and work rights wait for purchase.
                while (North > PlotBounds(id).yMin) ground.ExtendNorth();
                PopulateExtension(id);
            }
            ground.OpenPlot(id);
            if (s.heroDisk == 0 && !s.found && PlotCount == quotas.Length+1)
                BuryOriginal(id);
            bool complete = id<FirstExpansion && OriginalComplete;
            notify?.Invoke(complete ? (s.found ? ExpandHint : "Найди и проверь свой диск, чтобы расширить свалку.") :
                PlotName(id) + " · куплено", "buy", null);
            return true;
        }

        static readonly string[][] extensionCargo = {
            new[] { "box", "bag", "wire" },
            new[] { "car", "tire", "barrel" },
            new[] { "tv", "fridge", "washer" },
            new[] { "barrel", "washer", "wire" },
            new[] { "car", "box", "fridge" }
        };

        // Generate the new plot once, after the terrain is in place. These
        // finds join the ordinary item list and are never respawned on load.
        void PopulateExtension(int id)
        {
            var cargo=extensionCargo[id-FirstExpansion];
            float start=PlotBounds(id).yMin;
            int placed=0;
            for (int i=0;i<260 && placed<72;i++)
            {
                float x=Next()*88-44, z=start+2+Next()*(ExpansionDepth-5);
                float h=ground.Get(x,z);
                if (h<.45f) continue;
                string kind=placed%14==0 ? "disk" : i%2==0 ? cargo[(int)(Next()*cargo.Length)] :
                    salvage[(int)(Next()*salvage.Length)];
                if (Occupied(x,z,Catalog.sizes[kind].radius)) continue;
                float cover=kind=="disk" ? h*.78f : placed%3==1 ? 0 : Next()*Min(h*.7f,1.4f);
                Add(kind,x,z,cover);
                placed++;
            }
        }

        void PrepareLand(bool fresh)
        {
            if (fresh) s.ownedPlots = 1;
            else if (s.ownedPlots == 0)
            {
                // Old campaigns keep the original disk (including pending reads)
                // and all established work sites. Unused borders can still be bought.
                s.ownedPlots = s.heroDisk > 0 ? CoreMask : OriginalMask;
                void Keep(Pos pos,float reach)
                {
                    if (pos == null) return;
                    for (int i=FirstRim;i<FirstExpansion;i++)
                        if (TouchesPlot(i,pos.x,pos.z,reach)) s.ownedPlots |= 1 << i;
                }
                Keep(target,2);
                for (int i=0;i<Conveyor.Count(this);i++)
                    Keep(Conveyor.Position(this,i),Has("arm") ? ArmReach+3 : 3);
                if (s.hasSite) Keep(s.site,Max(DroneReach,DigbotReach));
                if (Has("digbot")) Keep(s.digbot,DigbotReach);
                if (Has("radar")) Keep(s.radar,RadarReach);
                if (Has("spider")) Keep(s.spider,SpiderReach);
                if (s.zones!=null)
                    foreach (var zone in s.zones)
                        if (zone!=null) Keep(zone,ZoneRadius(zone.id,zone.size));
                if (Has("robot")) Keep(s.robot,1);
                if (s.lampPlaced) Keep(s.lamp,1);
            }
            ground.land = s;
        }

        Pos DeepestSpot(Rect area)
        {
            // A crowded heap can exhaust the random probes. Stay in this plot
            // and away from buildings, even on a narrow outer strip.
            var best=new Pos(area.center.x,area.center.y);
            float score=-1;
            for (float x=area.xMin+2;x<=area.xMax-2;x+=Ground.Cell)
            for (float z=area.yMin+2;z<=area.yMax-2;z+=Ground.Cell)
            {
                float h=ground.Get(x,z);
                if (h<=score || YardObstacles.Blocked(this,x,z,1.5f)) continue;
                if (Occupied(x,z,.4f)) h*=.5f;
                if (h<=score) continue;
                best.x=x; best.z=z; score=h;
            }
            return best;
        }

        void BuryOriginal(int id)
        {
            // Only consider deep, unobstructed columns well inside the last
            // purchase. Pick by seed so saving before the deed cannot reroll it.
            var area = PlotBounds(id);
            var spot = new Pos();
            bool found = false;
            for (int i=0;i<512;i++)
            {
                uint roll = DiskRoll(1024+i);
                spot.x = area.xMin + 3 + (roll & 65535) / 65536f * (area.width-6);
                spot.z = area.yMin + 3 + (roll >> 16) / 65536f * (area.height-6);
                float h = ground.Get(spot.x,spot.z);
                if (h < 4 || YardObstacles.Blocked(this,spot.x,spot.z,1.5f)) continue;
                if (Occupied(spot.x,spot.z,.65f)) continue;
                found = true;
                break;
            }
            if (!found) spot = DeepestSpot(area);
            s.origin = spot;
            var original = Add("disk",spot.x,spot.z,ground.Get(spot.x,spot.z)-.22f);
            s.heroDisk = original.id;
            s.broken.Remove(original.id);
        }
    }
}
