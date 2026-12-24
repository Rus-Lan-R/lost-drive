using UnityEngine;
using static LostDrive.Catalog;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class LostDriveApp
    {
        Rect CargoButton=>Slim?new Rect(94,5,101,46):new Rect(146,18,170,62);
        Rect CampButton=>compact?new Rect(10,51,185,46):new Rect(203,5,185,46);
        Rect ActionArea=>compact?new Rect(W/2-81,H-146,162,48):
            mobile?new Rect(W-154,H-159,144,47):new Rect(W/2-88,H-116,176,47);
        Rect DropArea=>compact?new Rect(W-82,H-211,46,46):new Rect(ActionArea.x-48,ActionArea.y,46,46);
        static Rect Inset(Rect r,float d)=>new Rect(r.x+d,r.y+d,r.width-2*d,r.height-2*d);

        void HudMeter(float x, float y, bool food)
        {
            float level=food?s.satiety:s.energy;
            Color tint=level<=(food?30:35)?Rose:food?Mint:Gold;
            Icon(food?"food":"energy",x,y-10,20);
            var gauge=new Rect(x+22,y+6,27,4);
            Box(gauge,Edge,2);
            gauge.width*=level*.01f;
            if(gauge.width>0)Box(gauge,tint,2);
            Center(new Rect(x+18,y-13,35,18),RoundToInt(level).ToString(),12,tint);
        }

        void FieldStats()
        {
            var load=CargoButton;
            var coin=new Rect(10,5,84,46);
            Card(new Rect(coin.x,9,185,38),Panel,12);
            Box(new Rect(14,13,27,27),Green,9);
            Center(new Rect(14,13,27,27),g.PlayerLevel.ToString(),15,Cream);
            Text(new Rect(44,9,48,34),Cash(g.money),g.money<1000?15:g.money<10000?13:11,Gold,true);
            ExperienceBar(new Rect(18,40,69,3));
            if(pocketOpen)Box(new Rect(load.x+1,10,99,36),Green,11);
            else Box(new Rect(load.x,17,1,22),Edge,0);
            Icon(g.Has("cart")?"cart":"bag",load.x+7,17,22);
            var track=new Rect(load.x+33,35,58,4);
            Box(track,Edge,2);
            track.width*=g.LoadFraction;
            if(track.width>0)Box(track,LoadColor(g.LoadPercent),2);
            Center(new Rect(load.x+29,12,66,24),g.weight+"/"+g.capacity,g.capacity>99?12:14,
                g.weight>=g.capacity?Rose:Cream);
            if(Hit(coin)){OpenProgress();return;}
            if(Hit(load))TogglePocket();

            var camp=CampButton;
            float y=camp.center.y;
            Card(new Rect(camp.x,y-19,camp.width,38),Panel,12);
            Icon(SkyIcon,camp.x+6,y-9,18);
            Text(new Rect(camp.x+27,y-15,43,30),ClockText,13,Cream,true);
            Box(new Rect(camp.x+70,y-11,1,22),Edge,0);
            HudMeter(camp.x+75,y,false);
            HudMeter(camp.x+130,y,true);
            if(Hit(new Rect(camp.x+127,camp.y,58,camp.height)))Show("food");
            else if(Hit(new Rect(camp.x,camp.y,127,camp.height)))Show("camp");
        }

        bool NavIcon(int index,string icon,bool alert=false)
        {
            var hit=new Rect(W-5-(index+1)*46,5,46,46);
            var tile=Inset(hit,4);
            Card(tile,Panel,12);
            Icon(icon,tile.center.x-11,tile.center.y-11,22);
            if(alert)Box(new Rect(tile.xMax-8,tile.y-1,9,9),Gold,5);
            return Hit(hit);
        }
        void FieldNav()
        {
            if(NavIcon(0,"pause")){Show("pause");return;}
            if(NavIcon(1,"map",g.CanBuyPlot(g.NextPlot))){Show("map");return;}
            if(NavIcon(2,"task",g.pending)){Show("journal");return;}

            if(NavIcon(3,TrophyIcon,UnseenAwards)){OpenAwards();return;}
            float right=compact?W-6:W-192;
            float y=compact?51:5;
            var truck=new Rect(right-84,y,84,46);
            var card=Inset(truck,4);
            Card(card,s.hasTrip?Green:Panel,12);
            Icon("truck",card.x+5,card.center.y-12,24);
            string text=DeliveryStatus(true);
            Center(new Rect(card.x+29,card.y,card.width-30,38),text,text.Length>4?11:13,DeliveryColor);
            if(Hit(truck)){Show("truck");return;}
            if(!HasBelt||view.ShowingDelivery)return;
            var belt=new Rect(truck.x-76,y,76,46);
            card=Inset(belt,4);
            bool broken=g.BrokenLink>=0;
            Card(card,Panel,12);
            Icon(g.Has("arm")?"arm":"conveyor",card.x+5,card.center.y-12,24,g.Has("arm")&&EnabledArms()==0?.55f:1);
            bool paidArm=s.time<armPaidUntil;
            string state=broken?"!":paidArm?armEarnings:s.loads.Count>0?"› "+s.loads.Count:"×"+Sections;
            Center(new Rect(card.x+29,card.y,card.width-31,38),state,broken?20:state.Length>=4?11:14,
                broken?Rose:paidArm||s.loads.Count>0?Mint:Cream);
            if(Hit(belt))StartPlacement();
        }

        // Only one destination pin is needed. The action button takes over in reach.
        bool FieldMarker(bool dark)
        {
            if(pocketOpen)return false;
            if(dark)return !g.AtBed&&Marker(Game.Bed,"Кровать","bed",1.7f,"camp",true);
            if(!g.AtGrocer&&Pos.Dist(p,Game.Counter)<12&&!s.hasWaypoint)
                Marker(Game.Counter,"Продукты","grocer",2.8f,"grocer",true);
            else if(g.pending&&!AtComputer)Marker(pc,"Компьютер","pc",2.65f,"computer",true);
            else if(HasCargo&&!AtBin&&!CanUnload)
            {
                var dest=DropOff();
                bool sale=dest==bin;
                Marker(dest,"",sale?"sell":"conveyor",sale?1.65f:2.1f,sale?"bag":"belt",true);
            }
            else if(g.waiting&&!s.deliveryPaused&&!AtTruck)Marker(gate,"","truck",3.65f,"truck",true);
            return false;
        }

        void FieldAction()
        {
            if(view.ShowingDelivery)return;
            string action=Interaction();
            if(action=="")return;
            Rect hit=ActionArea;
            var r=Inset(hit,3);
            Card(r,Mint,13);
            if(!mobile)
            {
                var cap=new Rect(r.x+6,r.y+6,29,29);
                Box(cap,Ink,7);Center(cap,"E",15,Cream);
                r.xMin+=35;
            }
            string caption=g.AtGrocer?"":action=="Участки"?Game.PlotName(Game.PlotAt(p.x,p.z)):CanUnload?Cash(SaleValue):ShowItem?sizes[nearby.kind].name:"";
            if(caption=="")Center(r,action,action.Length>14?13:15,Ink);
            else
            {
                Center(new Rect(r.x,r.y+1,r.width,16),caption,12,Ink,false);
                Center(new Rect(r.x,r.y+16,r.width,23),action,action.Length>14?12:14,Ink);
            }
            if(Hit(hit)){Interact();return;}
            if(mobile&&s.held!=0&&action!="Бросить"&&!AtBin&&!CanUnload)
            {
                var drop=DropArea;
                Card(Inset(drop,4),Panel,12);
                Icon("drop",drop.center.x-12,drop.center.y-12,24);
                if(Hit(drop))g.Drop();
            }
        }
    }
}
