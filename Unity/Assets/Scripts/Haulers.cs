using System;
using static LostDrive.Catalog;
using static UnityEngine.Mathf;

namespace LostDrive
{
    [Serializable]
    public sealed class HaulerUnit : Pos
    {
        public bool off;
        public float y, yaw;
        public int target, delivered;
        // Keep the actual piece in the save, including its ID and origin.
        // JsonUtility can materialize an empty object for an absent load.
        public Piece cargo;
        public bool Loaded => cargo != null && cargo.id > 0 && !string.IsNullOrEmpty(cargo.kind);
        [NonSerialized] internal Pos landing;
        [NonSerialized] internal float wait;

        internal void ResetRoute()
        {
            target=0;
            landing=null;
            wait=0;
        }
    }

    public sealed partial class Game
    {
        const int Gathered=1, Sorted=2;

        public static bool IsHauler(string id) => id=="piler" || id=="sortbot";
        public HaulerUnit Hauler(string id) => id=="piler"?s.piler:id=="sortbot"?s.sortbot:null;
        bool HaulerTargets(int id) => s.sortbot.target==id || s.piler.target==id;

        public string HaulerStatus(string id)
        {
            var bot=Hauler(id);
            if(bot.Loaded)return bot.wait>0?"Нет места для кучи":id=="sortbot"?"Сортирует лом":"Везёт в кучу";
            return bot.off?"Выключен":bot.target!=0?"Летит за ломом":"Ждёт груз";
        }

        static int ScrapGroup(string kind) => kind switch {
            "can" or "bottle" or "wire" or "bag" or "box" => 0,
            "tv" or "washer" or "fridge" => 1,
            _ => 2
        };

        // Keep all three destinations together, even for a marker at a fence.
        // The map preview and actual deliveries share these same coordinates.
        public static Pos SortPile(Pos at,int category)
        {
            var lot=PlotBounds(PlotAt(at.x,at.z));
            float x=Clamp(at.x,lot.xMin+4.8f,lot.xMax-4.8f);
            float z=Clamp(at.z,lot.yMin+5,lot.yMax-3.4f);
            return category==1?new Pos(x,z-3.5f):new Pos(x+(category==0?-3.1f:3.1f),z+1.8f);
        }

        bool CanHaul(Piece b,bool sorting,Pos site,float radius,HaulerUnit other)
        {
            if(b==null || b.id==s.held || b.buried || b.kind=="disk" || b.kind=="clue" ||
                b.pile==Sorted || (!sorting && b.pile==Gathered) ||
                b.id==other.target || b.id==s.stacker.target || b.id==s.drone.target ||
                Abs(b.vy)>.45f || b.vx*b.vx+b.vz*b.vz>.36f || !OwnsLand(b) ||
                Pos.Dist(b,site)>radius || ArmTargets(b.id))return false;
            return !Conveyor.OverlapsAny(this,b,.05f);
        }

        Piece HaulTarget(HaulerUnit bot,bool sorting,Pos site,float radius)
        {
            var other=sorting?s.piler:s.sortbot;
            var current=bot.target==0?null:ById(bot.target);
            if(CanHaul(current,sorting,site,radius,other))return current;
            Piece best=null;
            float nearest=float.PositiveInfinity;
            foreach(var b in s.items)
            {
                // An item can progress from loose to gathered to sorted only.
                // Leave the piler's output for local consumers while loose scrap remains.
                float score=Pos.Dist(b,bot)+(b.pile==Gathered?200:0);
                if(score>=nearest || !CanHaul(b,sorting,site,radius,other))continue;
                nearest=score;
                best=b;
            }
            bot.target=best?.id??0;
            return best;
        }

        bool FreeLanding(Pos point,float radius) =>
            OwnsLand(point.x,point.z,radius) && Pos.Dist(p,point)>radius+.65f &&
            !YardObstacles.Blocked(this,point.x,point.z,radius) &&
            !Occupied(point.x,point.z,radius);

        Pos PileSlot(Pos site,Piece cargo,bool sorting)
        {
            int group=ScrapGroup(cargo.kind);
            var center=sorting?SortPile(site,group):site;
            var a=sorting?SortPile(site,(group+1)%3):null;
            var b=sorting?SortPile(site,(group+2)%3):null;
            float radius=sizes[cargo.kind].radius+.06f;
            var slot=new Pos();
            // Grow compact rings, keeping sorted loads closer to their own
            // marker than either neighbour. Only search on a new delivery.
            float spacing=Clamp(radius,.48f,1.1f);
            for(int ring=0;ring*spacing<=10;ring++)
            {
                float distance=ring*spacing;
                int count=Max(1,6*ring);
                for(int i=0;i<count;i++)
                {
                    float angle=2*PI*i/count+ring*.37f;
                    slot.x=center.x+distance*Cos(angle);
                    slot.z=center.z+distance*Sin(angle);
                    if(sorting && (Pos.Dist(slot,a)<distance+radius || Pos.Dist(slot,b)<distance+radius))continue;
                    if(FreeLanding(slot,radius))return slot;
                }
            }
            return null;
        }

        bool HaulFlight(HaulerUnit bot,Pos goal,float step)
        {
            float dx=goal.x-bot.x,dz=goal.z-bot.z;
            float distance=Sqrt(dx*dx+dz*dz);
            if(distance>.01f)
            {
                float t=Min(1,step/distance);
                bot.yaw=MoveTowardsAngle(bot.yaw*Rad2Deg,Atan2(dx,dz)*Rad2Deg,step*40)*Deg2Rad;
                bot.x+=dx*t;
                bot.z+=dz*t;
            }
            float floor=ground.Get(bot.x,bot.z);
            float ahead=distance>0?Min(1,2/distance):0;
            float cruise=Max(floor,ground.Get(bot.x+dx*ahead,bot.z+dz*ahead))+4.5f;
            float low=floor+1.65f;
            bot.y=Max(low,MoveTowards(bot.y,Lerp(low,cruise,Clamp01(distance/4)),step));
            return distance<.05f && bot.y-low<.06f;
        }

        void RunHauler(string id,HaulerUnit bot,float dt)
        {
            // A new truckload can raise the ground underneath a parked bot.
            bot.y=Max(bot.y,ground.Get(bot.x,bot.z)+1.65f);
            // Turning off finishes a delivery already in the jaws. A flat
            // battery pauses in place, retaining that same piece until charged.
            if((bot.off&&!bot.Loaded)||!PowerReady(id))
            {
                bot.target=0;
                return;
            }
            if((bot.wait-=dt)>0)return;
            bool sorting=id=="sortbot";
            var site=WorkSite(id);
            Piece target=null;
            if(bot.Loaded)
            {
                bot.landing??=PileSlot(site,bot.cargo,sorting);
                if(bot.landing==null){bot.wait=2;return;}
            }
            else
            {
                target=HaulTarget(bot,sorting,site,WorkRadius(id));
                if(target==null){bot.wait=.8f;return;}
            }
            if(!DrawBattery(Array.IndexOf(PoweredUnits,id),dt,.36f))return;
            if(!HaulFlight(bot,bot.landing??target,dt*9*(1+.25f*Bonus(id))))return;
            if(target!=null)
            {
                Remove(target);
                bot.cargo=target;
                bot.target=0;
                if(target.fromSpider)CountBags();
                return;
            }

            // A truck, a new building or the player may now occupy the slot.
            var piece=bot.cargo;
            if(!FreeLanding(bot.landing,sizes[piece.kind].radius+.06f)){bot.landing=null;return;}
            piece.x=bot.landing.x;
            piece.z=bot.landing.z;
            piece.y=ground.Get(piece.x,piece.z);
            piece.vx=piece.vy=piece.vz=piece.rollSpeed=piece.depth=0;
            piece.pile=sorting?Sorted:Gathered;
            s.items.Add(piece);
            bot.cargo=null;
            bot.landing=null;
            bot.delivered++;
            bot.wait=.35f;
            if(piece.fromSpider)CountBags();
        }
    }
}
