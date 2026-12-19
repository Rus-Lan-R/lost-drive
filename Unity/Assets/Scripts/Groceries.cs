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
        public float elapsed, stop;
        public Pos parcel=new Pos();
        public bool Waiting=>arrived&&contents.Count>0;
        public float Handoff=>CourierRoute.Outbound;
        public string Name=>number%3==1?"Соня":number%3==2?"Макс":"Женя";
        public int Seconds=>CeilToInt(Max(0,(arrived?CourierRoute.End:Handoff)-elapsed));
    }

    public sealed partial class Game
    {
        public static readonly Pos Grocer=new Pos(4.25f,-24.5f), Counter=new Pos(4.25f,-21.6f);
        public const int BikeFee=6;
        public static readonly (string name,string icon,int price,int food,int energy)[] Food={
            ("Яблоко","snack",4,20,0),("Сэндвич","lunch",MealPrice,55,5),("Лапша","dinner",22,80,12)
        };
        public int Stock(int i)=>i==0?s.apples:i==1?s.meals:s.bowls;
        public int FoodLeft=>s.apples+s.meals+s.bowls;
        public bool AtGrocer=>Pos.Dist(p,Counter)<2.7f;
        public bool CanOrder=>!s.foodTrip.riding&&!s.foodTrip.Waiting;
        public bool AtParcel=>s.foodTrip.Waiting&&Pos.Dist(p,s.foodTrip.parcel)<2.65f;
        public bool Warm=>s.warmUntil>s.time;

        void PrepareGrocer()
        {
            s.foodTrip??=new FoodTrip();
            s.foodTrip.parcel??=new Pos();
            if(s.grocerReady)return;
            // Only grade the shop site once, including when loading a pre-shop save.
            ground.Forecourt();
            foreach(var item in s.items)
            {
                if(item.id==s.held||Abs(item.x-Grocer.x)>4.8f||Abs(item.z-Grocer.z)>5f)continue;
                // Keep every item and its identity. Move old buried pieces out of the foundation.
                float edge=3.15f+sizes[item.kind].radius;
                if(Abs(item.x-Grocer.x)<edge&&Abs(item.z-Grocer.z)<edge)
                    item.x=Grocer.x+edge+.25f*(item.id%5);
                float surface=ground.Get(item.x,item.z);
                item.depth=Min(item.depth,Max(0,surface-.01f));
                item.y=surface-item.depth;
                item.buried=item.depth>.01f;
            }
            s.grocerReady=true;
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
                t.stop=CourierRoute.StopAt(this);
                if(t.stop<1)return NeedsError("Освободи выезд из магазина.");
                t.number++;
                t.riding=true;
                t.arrived=false;
                t.contents=b;
                t.elapsed=0;
                var pos=CourierRoute.At(t.stop);
                t.parcel.x=pos.x-1.49f;
                t.parcel.z=pos.y-.08f;
                YardObstacles.Resolve(this,t.parcel,.48f);
            }
            else StoreFood(b);
            s.cost+=price;
            notify?.Invoke((delivery?"Заказ принят":"Покупки в запасе")+" · −"+Cash(price),"buy",null);
            return true;
        }

        public bool TakeParcel()
        {
            if(!AtParcel)return false;
            HandOver();
            notify?.Invoke("Заказ получен · еда в запасе","swish",null);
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
            t.elapsed+=dt;
            if(!t.arrived&&t.elapsed>=t.Handoff)
            {
                t.arrived=true;
                if(Pos.Dist(p,t.parcel)<5.25f)HandOver();
                notify?.Invoke(t.Waiting?"Курьер оставил пакет · забери у дороги":"Заказ получен · еда в запасе","bell",null);
            }
            if(t.elapsed>=CourierRoute.End)t.riding=false;
        }
    }

    public sealed partial class Ground
    {
        internal void Forecourt()
        {
            for(int j=0;j<Nz;j++)
            for(int i=0;i<Nx;i++)
            {
                float x=MinX+i*Cell, z=MinZ+j*Cell;
                float edge=Max(Abs(x-Game.Grocer.x)-3.3f,Abs(z-Game.Grocer.z-.75f)-3.3f);
                // Short link from the stall to the existing northern access road.
                float lane=Max(Abs(x-2.4f)-2.9f,Abs(z+20.8f)-1.45f);
                float cap=Max(0,Min(lane,edge))*1.1f;
                int k=j*Nx+i;
                heights[k]=Min(heights[k],cap);
            }
        }
    }
}
