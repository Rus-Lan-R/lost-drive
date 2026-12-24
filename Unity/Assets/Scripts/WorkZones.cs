using System;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace LostDrive
{
    // Only overrides need serialising. Existing production lines keep using
    // their original shared anchor until the player assigns individual jobs.
    [Serializable]
    public sealed class WorkZone : Pos
    {
        public string id;
        public int size;
        public bool fixedPile; // Preserve a landing explicitly chosen on the map or in Position.
    }

    public sealed partial class Game
    {
        public static readonly string[] ZoneUnits={"digbot","stacker","spider","drone","radar","robot","sortbot","piler"};

        public Pos UnitPosition(string id) => id switch {
            "digbot"=>s.digbot, "stacker"=>s.stacker, "spider"=>s.spider,
            "drone"=>s.drone, "radar"=>s.radar, "robot"=>s.robot,
            "sortbot" or "piler"=>Hauler(id), _=>null
        };

        bool InYard(Pos at)=>at!=null && Abs(at.x)<=46 && at.z>=North && at.z<=24 && OwnsLand(at);

        void PrepareZones()
        {
            s.robot ??= new Pos(-4,2);
            s.zones ??= new List<WorkZone>();
            for(int i=s.zones.Count-1;i>=0;i--)
            {
                var z=s.zones[i];
                if(!InYard(z)||!Has(z.id)||UnitPosition(z.id)==null||z.size<0||z.size>2||Assigned(z.id)!=z)
                    s.zones.RemoveAt(i);
            }
        }

        WorkZone Assigned(string id)
        {
            foreach(var z in s.zones)if(z!=null&&z.id==id)return z;
            return null;
        }

        public Pos WorkSite(string id)
        {
            if(UnitPosition(id)==null)return null;
            var zone=Assigned(id);
            if(zone!=null)return zone;
            return id=="robot"||!s.hasSite?null:s.site;
        }

        public int ZoneSize(string id)=>Assigned(id)?.size??2;
        public float ZoneRadius(string id,int size)
        {
            if(IsHauler(id))return size==0?12:size==1?24:200;
            float reach=id switch {
                "digbot"=>DigbotReach,"stacker"=>4,"spider"=>SpiderReach,
                "drone"=>DroneReach,"radar"=>RadarReach,"robot"=>10,_=>0
            };
            // Store relative coverage. A reach upgrade immediately enlarges
            // the chosen circle without requiring another order.
            return Round(reach*(size==0?.5f:size==1?.75f:1)*10)/10;
        }

        float WorkRadius(string id)=>ZoneRadius(id,ZoneSize(id));

        // Direct dragging fixes the pivot. Only keep the previous heading
        // when there is no working arm close enough to take a load.
        public Pos DropPile(Pos point)
        {
            if(!Has("digbot") || !InYard(point) || YardObstacles.Blocked(this,point.x,point.z,.65f))return null;
            var landing=ArmLanding(point,out _);
            if(landing!=null)return landing;
            var previous=WorkSite("digbot");
            float heading=previous==null?0:Atan2(previous.z-s.digbot.z,previous.x-s.digbot.x);
            return FindPile(point,heading,2.65f);
        }

        Pos ArmLanding(Pos pivot,out Pos intake)
        {
            intake=null;
            Pos result=null;
            if(ArmCount==0)return null;
            float nearest=ArmReach+2.65f;
            for(int i=0,n=ArmCount;i<n;i++)
            {
                int section=ArmSectionAt(i);
                if(section<0 || ArmDisabled(i) || !ArmPowered(i))continue;
                var port=Conveyor.Input(this,section);
                float dx=port.x-pivot.x, dz=port.y-pivot.z;
                float distance=Sqrt(dx*dx+dz*dz);
                if(distance>nearest || !Conveyor.Connected(this,section))continue;
                var area=new WorkArea(this,section,Bonus("arm"));
                // Leave room for the pile in front of the rollers.
                var pile=FindPile(pivot,Atan2(dz,dx),Clamp(distance-1.4f,1.65f,2.65f),area);
                if(pile==null)continue;
                nearest=distance;
                intake=area.input;
                result=pile;
            }
            return result;
        }

        Pos FindPile(Pos point,float heading,float distance,WorkArea? arm=null)
        {
            var pile=new Pos();
            // When feeding an arm, try only the forward half of the swing.
            for(int i=0;i<(arm.HasValue?7:16);i++)
            {
                int step=(i+1)/2;
                float angle=heading+(i%2==0?-step:step)*PI/8;
                pile.x=point.x+distance*Cos(angle);
                pile.z=point.z+distance*Sin(angle);
                if(arm is WorkArea area && (!area.Contains(pile,ground.Get(pile.x,pile.z)) ||
                    Conveyor.OverlapsAny(this,pile,ArmBeltClearance)))continue;
                if(CanWorkAt(pile)&&FreeRoute(point,pile))return pile;
            }
            return null;
        }

        public bool DropUnit(string id,Pos point,int size)
        {
            if(!CanWorkAt(point) || (id=="stacker" && StackerDock(point)==null))return false;
            var site=id=="digbot"?DropPile(point):point;
            return site!=null && AssignSite(id,site,size,point);
        }

        public bool SetWorkSite(string id,Pos at,int size=2) => AssignSite(id,at,size,null,true);

        bool AssignSite(string id,Pos at,int size,Pos drop,bool manual=false)
        {
            if(UnitPosition(id)==null||!Has(id)||size<0||size>2)return false;
            if(id=="robot"&&at==null)
            {
                s.zones.Remove(Assigned(id));
                return true;
            }
            if(!CanWorkAt(at))return false;
            var zone=StoreZone(id,at,size);
            zone.fixedPile=id=="digbot" && manual;
            PositionUnit(id,zone,drop);
            return true;
        }

        WorkZone StoreZone(string id,Pos at,int size)
        {
            var z=Assigned(id);
            if(z==null)
            {
                z=new WorkZone{id=id};
                s.zones.Add(z);
            }
            z.x=at.x; z.z=at.z; z.size=size;
            return z;
        }

        // Only cancel an uncollected target. Physical cargo, partial bags,
        // batteries, disabled states and accounting all belong to the machine.
        void PositionUnit(string id,Pos at,Pos drop=null)
        {
            switch(id)
            {
                case "robot":
                    s.robot.x=at.x; s.robot.z=at.z;
                    break;
                case "sortbot":
                case "piler":
                    var bot=Hauler(id);
                    bot.ResetRoute();
                    if(!bot.Loaded)
                    {
                        bot.x=at.x; bot.z=at.z;
                        bot.y=ground.Get(at.x,at.z)+1.65f;
                    }
                    break;
                case "spider":
                    var a=s.spider;
                    a.x=at.x; a.z=at.z;
                    a.hasTarget=false;
                    a.cycle=0;
                    spiderRetry=0;
                    SpiderWalking=false;
                    CountBags();
                    break;
                case "drone":
                    var drone=s.drone;
                    drone.target=0;
                    droneRetry=0;
                    // A loaded drone finishes its delivery before changing area.
                    if(drop!=null && !drone.Loaded)
                    {
                        float clearance=Clamp(drone.y-ground.Get(drone.x,drone.z),2.1f,5.5f);
                        drone.x=drop.x; drone.z=drop.z;
                        drone.y=ground.Get(drop.x,drop.z)+clearance;
                    }
                    break;
                case "digbot":
                    if(drop==null)ParkUnit(at,s.digbot,-.78f,true);
                    else {s.digbot.x=drop.x; s.digbot.z=drop.z;}
                    RelocateDigbot();
                    break;
                case "stacker":
                    PositionStacker(at);
                    if(drop!=null){s.stacker.x=drop.x; s.stacker.z=drop.z;}
                    break;
                case "radar":
                    if(drop==null)ParkUnit(at,s.radar,1.25f,false);
                    else {s.radar.x=drop.x; s.radar.z=drop.z;}
                    s.radar.signal=0;
                    s.radar.cycle=0;
                    break;
            }
        }

        // Place partners where they can exchange material. Precise orders
        // already given to another machine are never overwritten on purchase.
        public Pos PartnerSite(string id)
        {
            string partner=id switch {
                "drone" or "radar" or "robot"=>"spider",
                "piler"=>"stacker",
                "stacker"=>"digbot", "digbot"=>"stacker",
                "spider"=>Has("drone")?"drone":"radar", _=>null
            };
            if(partner==null||!Has(partner))return null;
            var at=WorkSite(partner);
            return CanWorkAt(at)?at:null;
        }
    }
}
