using System;
using UnityEngine;
using static LostDrive.Catalog;
using static UnityEngine.Mathf;

namespace LostDrive
{
    [Serializable] public struct Basket
    {
        public int apples, sandwiches, bowls;
        public int Count=>apples+sandwiches+bowls;
        public int Cost=>apples*Game.Food[0].price+sandwiches*Game.Food[1].price+bowls*Game.Food[2].price;
        public int Units(int i)=>i==0?apples:i==1?sandwiches:bowls;
        public void Change(int i,int delta)
        {
            if(i==0)apples+=delta;
            else if(i==1)sandwiches+=delta;
            else bowls+=delta;
        }
        public bool Valid=>apples>=0&&apples<=6&&sandwiches>=0&&sandwiches<=6&&bowls>=0&&bowls<=6&&Count>0&&Count<=6;
    }

    [Serializable] public class FoodTrip
    {
        public Basket contents;
        public int number;
        public bool riding, arrived;
        public float elapsed, yaw, distance, speed;
        public Pos bike=new Pos();
        public Pos parcel; // Only read when recovering a roadside order from an older save.
        public float Handoff=>CourierRoute.Outbound;
        public string Name=>number%3==1?"Соня":number%3==2?"Макс":"Женя";
        public int Seconds=>CeilToInt(Max(0,(arrived?CourierRoute.End:Handoff)-elapsed));
    }

    public sealed partial class Game
    {
        public static readonly Pos Grocer=new Pos(-42,19), Counter=new Pos(Grocer.x,Grocer.z+3);
        public static readonly Pos ShopTurn=new Pos(Ground.RoadCentre(Counter.z),Counter.z);
        CourierRoute courier;
        public const int BikeFee=6;
        public static readonly (string name,string icon,int price,int food,int energy)[] Food={
            ("Яблоко","snack",4,20,0),("Сэндвич","lunch",MealPrice,55,5),("Лапша","dinner",22,80,12)
        };
        public int Stock(int i)=>i==0?s.apples:i==1?s.meals:s.bowls;
        public int FoodLeft=>s.apples+s.meals+s.bowls;
        public bool AtGrocer=>Pos.Dist(p,Counter)<2.7f;
        public bool CanOrder=>!s.foodTrip.riding;
        public bool Warm=>s.warmUntil>s.time;

        // The gate and the turn off the truck road are easier to follow than
        // a straight compass bearing through the recycling depot and the hill.
        public Pos ShopDirection
        {
            get
            {
                var gate=YardObstacles.Entrance;
                if(p.x>gate.x+1 && p.z<gate.z+3)return gate;
                if(p.x>ShopTurn.x+1 && p.z<ShopTurn.z-1)return ShopTurn;
                return Counter;
            }
        }

        void PrepareGrocer()
        {
            var t=s.foodTrip??=new FoodTrip();
            if(s.roadsideGrocer)return;
            if(t.arrived && t.contents.Count>0)
            {
                if(s.hasWaypoint && s.waypoint!=null && t.parcel!=null && Pos.Dist(s.waypoint,t.parcel)<.1f)
                    s.hasWaypoint=false;
                HandOver();
            }
            if(t.arrived)t.riding=false;
            if(s.hasWaypoint && s.waypoint!=null && Pos.Dist(s.waypoint,new Pos(4.25f,-21.6f))<.01f)
                s.waypoint=new Pos(Counter.x,Counter.z);

            ground.GradePlot(Ground.ShopEdge);
            foreach(var item in s.items)
            {
                if(item.id==s.held||item.id==s.heroDisk)continue;
                float edge=Ground.ShopEdge(item.x,item.z);
                if(edge>=3)continue;
                float radius=sizes[item.kind].radius;
                if(edge<radius)MoveToRim(item,radius,Ground.ShopEdge);
                float surface=ground.Get(item.x,item.z);
                item.depth=item.buried?Min(item.depth,Max(0,surface-.01f)):0;
                item.y=surface-item.depth;
                item.buried=item.depth>.01f;
            }
            s.roadsideGrocer=true;
            // Resume a paid trip on the new road, retaining the original clock.
            if(t.riding)
            {
                t.bike=new Pos(Counter.x,Counter.z);
                t.yaw=90;
            }
        }

        public bool Eat(int item=1)
        {
            if(item<0||item>=Food.Length||Stock(item)<=0)return NeedsError("Нет в запасе. Загляни в продуктовый.");
            if(s.satiety>=100)return NeedsError("Ты уже сыт.");
            if(item==0)s.apples--;
            else if(item==1)s.meals--;
            else {s.bowls--;s.warmUntil=s.time+60;}
            var meal=Food[item];
            s.satiety=Min(100,s.satiety+meal.food);
            s.energy=Min(100,s.energy+meal.energy);
            notify?.Invoke(meal.name+" · сытость "+RoundToInt(s.satiety)+"%","swish",null);
            return true;
        }

        void StoreFood(Basket b)
        {
            s.apples+=b.apples;
            s.meals+=b.sandwiches;
            s.bowls+=b.bowls;
        }

        public bool BuyFood(Basket b,bool delivery)
        {
            if(!b.Valid||(!delivery&&!AtGrocer)||(delivery&&!CanOrder))return false;
            int price=b.Cost+(delivery?BikeFee:0);
            if(money<price)return NeedsError("Недостаточно денег.");
            if(delivery)
            {
                var t=s.foodTrip;
                if(YardObstacles.Blocked(this,Counter.x,Counter.z,.5f))
                    return NeedsError("Освободи выезд из магазина.");
                t.number++;
                t.riding=true;
                t.arrived=false;
                t.contents=b;
                t.elapsed=t.distance=t.speed=0;
                t.yaw=90;
                t.bike=new Pos(Counter.x,Counter.z);
                courier=null;
            }
            else StoreFood(b);
            s.cost+=price;
            notify?.Invoke((delivery?"Заказ принят":"Покупки в запасе")+" · −"+Cash(price),"buy",null);
            return true;
        }

        void HandOver()
        {
            StoreFood(s.foodTrip.contents);
            s.foodTrip.contents=default;
        }

        public void TickCourier(float dt)
        {
            var t=s.foodTrip;
            if(!t.riding||dt<=0)return;
            courier??=new CourierRoute();
            float before=t.elapsed;
            t.elapsed+=dt;
            if(!t.arrived)
            {
                courier.Ride(this,p,before,t.elapsed,CourierRoute.Outbound,true);
                if(t.elapsed<t.Handoff)return;
                t.arrived=true;
                HandOver();
                notify?.Invoke("Заказ получен · еда в запасе","bell",null);
            }
            float home=t.Handoff+CourierRoute.Greeting;
            if(t.elapsed>home)
                courier.Ride(this,Counter,Max(0,before-home),t.elapsed-home,CourierRoute.Return,false);
            if(t.elapsed>=CourierRoute.End)t.riding=false;
        }
    }

    public sealed partial class Ground
    {
        internal static float ShopLane(float x,float z)=>
            Max(Max(Game.Counter.x-x,x-Game.ShopTurn.x),Abs(z-Game.Counter.z)-1.5f);

        internal static float ShopEdge(float x,float z)
        {
            float shop=Max(Abs(x-Game.Grocer.x)-3.5f,Abs(z-Game.Grocer.z-.75f)-3.5f);
            return Min(shop,ShopLane(x,z));
        }
    }
}
