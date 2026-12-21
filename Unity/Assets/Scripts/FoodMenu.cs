using UnityEngine;
using static LostDrive.Catalog;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class LostDriveApp
    {
        Basket basket;
        bool WideFood=>mobile&&Screen.width>Screen.height&&panel=="food";
        bool ParcelNearby=>g.AtParcel;
        void CollectFood()
        {
            if(!g.TakeParcel())return;
            if(s.hasWaypoint&&s.waypoint!=null&&Pos.Dist(s.waypoint,s.foodTrip.parcel)<.1f)s.hasWaypoint=false;
            Show("");
            Save();
        }

        bool QuantityButton(Rect r,bool add,bool enabled)
        {
            bool clicked=Button(r,enabled:enabled);
            // Geometric glyphs keep both controls legible in the small WebGL font.
            Color c=enabled?Cream:Edge;
            float x=Round(r.center.x),y=Round(r.center.y);
            Box(new Rect(x-7,y-1.5f,14,3),c,1.5f);
            if(add)Box(new Rect(x-1.5f,y-7,3,14),c,1.5f);
            return clicked;
        }

        void FoodMenu()
        {
            bool local=g.AtGrocer;
            var trip=s.foodTrip;
            bool canBuy=local||g.CanOrder;
            float listWidth=WideFood?382:width;
            float half=listWidth*.5f;
            Box(Row(0,44,0,listWidth),Tile,12);
            Vital(Row(0,44,7,half-15),false,true);
            Vital(Row(0,44,half+7,half-15),true,true);
            float side=WideFood?listWidth+16:0;
            float sideWidth=width-side;
            float infoY=WideFood?0:52;
            var info=Row(infoY,45,side,sideWidth);
            Icon(local?"grocer":"bike",info.x,info.y+7,29);
            Text(Row(infoY,45,side+33,sideWidth*.5f-26),local?"У прилавка":"Доставка +"+Cash(Game.BikeFee),
                compact||WideFood?14:16,local?Mint:Cream,true);
            var route=Row(infoY,45,side+sideWidth*.5f,sideWidth*.5f);
            if(local)Center(route,"Без доплаты",15,Mint);
            else if(Button(route,"К киоску · "+CeilToInt(Pos.Dist(p,Game.Counter))+" м","grocer",false,true,compact||WideFood?13:15))
            {Mark(Game.Counter);return;}

            // Reserve the same columns even when a meal is out of stock.
            const float gap=8,button=44,countWidth=28,controlHeight=45;
            float minusX=listWidth-gap-2*button-countWidth;
            float eatWidth=Clamp(66+(listWidth-332)*.3f,66,90);
            float eatX=minusX-gap-eatWidth;
            bool narrow=listWidth<370;
            float nameX=narrow?36:44,priceWidth=narrow?26:34;
            float priceX=Min(eatX-6,176)-priceWidth;
            int titleSize=narrow?13:compact?15:17;
            for(int i=0;i<Game.Food.Length;i++)
            {
                var item=Game.Food[i];
                float y=(WideFood?52:105)+i*82;
                var r=Row(y,75,0,listWidth);
                int stock=g.Stock(i),n=basket.Units(i);
                Box(r,n>0?Rgb(0x234945):Rgb(0x1e383d),11);
                float controlY=y+(r.height-controlHeight)/2;
                float iconSize=narrow?26:32;
                MealIcon(item.icon,i,r.x+21-iconSize/2,r.y+21-iconSize/2,iconSize);
                Text(Row(y+5,32,nameX,priceX-nameX-3),item.name,titleSize,Cream,true);
                Text(Row(y+5,32,priceX,priceWidth),Cash(item.price),titleSize,Cream,true,TextAnchor.MiddleRight);
                Icon("food",r.x+11,r.y+43,20);
                Text(Row(y+39,28,33,36),"+"+item.food,15,Mint,true);
                if(item.energy>0)
                {
                    Icon("energy",r.x+70,r.y+43,20);
                    Text(Row(y+39,28,92,36),"+"+item.energy,15,Gold,true);
                }
                if(stock>0)
                {
                    var eat=Row(controlY,controlHeight,eatX,eatWidth);
                    Card(eat,s.satiety>=100?Tile:Green,11);
                    Center(Inset(eat,4),"Есть ×"+stock,stock<10?13:12,s.satiety>=100?Faint:Cream);
                    if(Hit(eat)&&s.satiety<100&&EatMeal(i))return;
                }
                if(canBuy)
                {
                    if(QuantityButton(Row(controlY,controlHeight,minusX,button),false,n>0))basket.Change(i,-1);
                    Center(Row(controlY,controlHeight,minusX+button,countWidth),n.ToString(),18,n>0?Gold:Faint);
                    if(QuantityButton(Row(controlY,controlHeight,minusX+button+countWidth,button),true,basket.Count<6))basket.Change(i,1);
                }
                else if(trip.contents.Units(i)>0) Center(Row(controlY,controlHeight,minusX,2*button+countWidth),trip.Waiting?"В пакете ×"+trip.contents.Units(i):
                    trip.arrived?"":"В пути ×"+trip.contents.Units(i),14,Mint);
            }

            string bonus=g.Warm?"Тепло ещё "+CeilToInt(s.warmUntil-s.time)+" с · расход сил −30%":WideFood?"После лапши расход сил на 30% ниже в течение минуты":"Лапша снижает расход сил на 30% на минуту";
            Text(Row(WideFood?52:351,WideFood?54:34,side,sideWidth),bonus,compact?14:16,g.Warm?Gold:Mint,
                false,TextAnchor.MiddleCenter,true);
            var summary=Row(WideFood?112:383,WideFood?52:33,side,sideWidth);
            var pay=Row(WideFood?176:419,50,side,sideWidth);
            if(canBuy)
            {
                int total=basket.Cost+(local?0:Game.BikeFee);
                string note=local?"Самовывоз · до 6 порций":"К базе за "+CeilToInt(CourierRoute.Outbound)+" с · до 6 порций";
                Center(summary,note,15,Faint,false);
                string label=basket.Count==0?"Выбери продукты":total>g.money?"Не хватает "+Cash(total-g.money):
                    (local?"Купить":"Заказать")+"  ×"+basket.Count+"     "+Cash(total);
                if(Button(pay,label,local?"parcel":"bike",true,basket.Count>0&&total<=g.money,17))
                {
                    if(g.BuyFood(basket,!local))
                    {
                        Show("");
                        Save();
                        if(!local)view.WatchCourier();
                    }
                    else Show("");
                    return;
                }
            }
            else
            {
                Center(summary,trip.Waiting?"Еда ждёт у северной дороги":trip.arrived?"До возвращения курьера "+trip.Seconds+" с":
                    "Курьер "+trip.Name+" · в пути ещё "+trip.Seconds+" с",15,Cream,false);
                string action=trip.Waiting?ParcelNearby?"Забрать заказ":"К пакету · "+CeilToInt(Pos.Dist(p,trip.parcel))+" м":
                    trip.arrived?"Вернуться в игру":"Смотреть доставку";
                if(Button(pay,action,trip.Waiting?"parcel":"bike",true))
                {
                    if(trip.Waiting){if(ParcelNearby)CollectFood();else Mark(trip.parcel);}
                    else {Show("");if(!trip.arrived)view.WatchCourier();}
                    return;
                }
            }
            if(Button(Row(WideFood?242:478,WideFood?49:43,side,sideWidth),"Отдых и бесплатный паёк","bed",false,true,15))Show("camp");
        }

        // A single transient chip doubles as the camera switch. After a handoff
        // the job leaves the HUD, even while the cyclist is riding back.
        bool FoodStatus()
        {
            var t=s.foodTrip;
            if(pocketOpen||view.follow||(!view.WatchingBike&&!t.Waiting&&(!t.riding||t.arrived)))return false;
            if(!view.WatchingBike)
            {
                if(Time.unscaledTime<noticeUntil||ParcelNearby)return false;
                if(t.Waiting&&s.hasWaypoint&&s.waypoint!=null&&Pos.Dist(s.waypoint,t.parcel)<.1f)return false;
            }
            string label=view.WatchingBike?t.arrived?t.Waiting?"Пакет у дороги":"Приятного аппетита!":"Курьер "+t.Name+"  ·  "+t.Seconds+" с":
                t.Waiting?"Пакет  ·  "+CeilToInt(Pos.Dist(p,t.parcel))+" м":"Курьер  ·  "+t.Seconds+" с";
            float w=view.WatchingBike?compact?297:328:170;
            float y=view.WatchingBike?7:Slim?(compact?101:53):86;
            var r=new Rect((W-w)/2,y,w,44);
            var tile=Inset(r,3);
            Card(tile,Panel,12);
            Icon(t.Waiting&&!view.WatchingBike?"parcel":"bike",r.x+10,r.y+9,26);
            Center(new Rect(r.x+39,r.y,w-(view.WatchingBike?138:47),44),label,compact?13:14,Cream);
            if(view.WatchingBike)
            {
                if(!t.arrived)
                {
                    float length=r.width-123;
                    Box(new Rect(r.x+17,r.yMax-6,length,3),Edge,1.5f);
                    Box(new Rect(r.x+17,r.yMax-6,length*Clamp01(t.elapsed/t.Handoff),3),Mint,1.5f);
                }
                var back=new Rect(r.xMax-96,r.y+6,90,32);
                Box(back,Green,9);
                Center(back,"К герою",14,Cream);
            }
            if(Hit(r))
            {
                if(view.WatchingBike)view.watchBike=false;
                else if(t.Waiting){if(ParcelNearby)CollectFood();else Mark(t.parcel);}
                else view.WatchCourier();
            }
            return true;
        }
    }
}
