using UnityEngine;
using static LostDrive.Catalog;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class LostDriveApp
    {
        string ClockText => FloorToInt(g.hour).ToString("00")+":"+FloorToInt(g.hour%1*60).ToString("00");
        string SkyIcon => g.hour<6||g.hour>=19?"moon":"sun";

        void Vital(Rect r, bool food, bool showName)
        {
            float level=food?s.satiety:s.energy;
            Color tint=level<=(food?30:35)?Rose:food?Mint:Gold;
            float d=showName?24:21;
            Icon(food?"food":"energy",r.x,r.center.y-d/2,d);
            r.xMin+=d+3;
            if(showName)
                Text(new Rect(r.x,r.y,r.width-32,r.height-9),food?"Сытость":"Силы",14,Faint);
            Text(new Rect(r.x,r.y,r.width,r.height-9),RoundToInt(level)+"%",showName?14:13,tint,true,
                showName?TextAnchor.MiddleRight:TextAnchor.MiddleCenter);
            var bar=new Rect(r.x,r.yMax-10,r.width,5);
            Box(bar,Edge,3);
            bar.width*=level/100;
            if(bar.width>0)Box(bar,tint,3);
        }

        void CampStatus()
        {
            bool smallClock=W<1160;
            float m=compact?10:18;
            var r=compact?new Rect(m,121,W-2*m-(HasBelt?121:0),43):new Rect(m,88,298,45);
            Card(r,Panel,12);
            var foodButton=new Rect(r.xMax-(smallClock?116:158),r.y,smallClock?116:158,r.height);
            bool foodClicked=Hit(foodButton);
            bool clicked=Hit(new Rect(r.x,r.y,foodButton.x-r.x,r.height));
            if(smallClock)
            {
                Icon(SkyIcon,r.x+9,r.center.y-11,22);
                Center(new Rect(r.x+33,r.y,49,r.height),ClockText,14,Cream);
                r.xMin+=88;
                Box(new Rect(r.x,r.y+9,1,r.height-18),Edge,0);
            }
            float w=(r.width-37)*.5f;
            Vital(new Rect(r.x+8,r.y,w,r.height),false,w>=115);
            Vital(new Rect(r.x+17+w,r.y,w,r.height),true,w>=115);
            Icon("menu",r.xMax-18,r.center.y-7,14,.8f);
            if(foodClicked)Show("food");
            else if(clicked)Show("camp");
        }

        void LightShop()
        {
            FocusShop(g.Has("towers")&&!g.Has("portable")?"portable":"torch");
        }
        void ToggleTorch()
        {
            if(!g.Has("torch")){LightShop();return;}
            s.torchOff=!s.torchOff;
            view.Frame(0);
            Save();
            Notify(g.LampOn?"Фонарь включён":"Фонарь выключен","swish",null);
        }
        float receiptUntil;
        string receipt;
        void Wake(bool rested=true)
        {
            if(rested)
            {
                receipt=notice;
                receiptUntil=noticeUntil;
                view.follow=false;
            }
            Show("");
            view.Frame(0);
            Save();
        }

        // Give the net result priority over individual sales and awards.
        bool RestReceipt()
        {
            if(Time.unscaledTime>=receiptUntil)return false;
            float width=Min(W-24,332);
            var r=new Rect((W-width)*.5f,Slim?(compact?104:55):H-136,width,39);
            Card(r,Panel,12);
            float wake=Clamp01((Time.unscaledTime-receiptUntil+2.6f)/.83f);
            Icon("bed",r.x+9,r.y+7,25);
            for(int i=0;i<3;i++)
            {
                float age=Clamp01((wake-.16f*i)*1.5f);
                if(age>0&&age<1)Center(new Rect(r.x+18+i*9,r.y-27*age,16,18),"z",12+2*i,
                    new Color(Mint.r,Mint.g,Mint.b,Sin(PI*age)));
            }
            Center(new Rect(r.x+36,r.y,r.width-43,r.height),receipt,15,Mint);
            return true;
        }

        void Camp()
        {
            Icon(SkyIcon,left,top+4,24);
            Text(Row(0,32,32),"День "+g.day+"   ·   "+ClockText,17,Cream,true);
            Text(Row(0,32),Cash(g.money),18,Gold,true,TextAnchor.MiddleRight);
            Box(Row(38,55),Tile);
            float w=(width-36)/2;
            Vital(Row(42,47,9,w),false,true);
            Vital(Row(42,47,27+w,w),true,true);
            Box(Row(48,35,width/2,1),Edge,0);

            MealIcon("parcel",1,left,top+111,26);
            Text(Row(104,37,34),"В запасе  ×"+g.FoodLeft,17,Cream,true);
            Text(Row(104,37),g.Warm?"Тепло · −30% затрат":"Сэндвичи  ×"+s.meals,15,Mint,false,TextAnchor.MiddleRight);
            if(Half(146,false,"Съесть сэндвич",s.satiety<=45,s.meals>0&&s.satiety<100))EatMeal(1);
            if(Half(146,true,"Еда и доставка",true)){Show("food");return;}
            bool taken=s.lastRationDay>=g.day;
            if(Button(Row(200,39),taken?"Паёк получен · следующий завтра":g.AtBed?"Взять бесплатный паёк":"Бесплатный паёк у кровати",null,false,g.AtBed&&!taken,15)&&g.FreeMeal())Save();

            Box(Row(256,1),Edge,0);
            Icon("bed",left,top+270,26);
            bool house=g.Has("house")&&Pos.Dist(p,spots["house"])<3.25f;
            Text(Row(265,36,34),house?"Свой дом":"Кровать у вагончика",compact?15:18,Cream,true);
            Text(Row(265,36),"+"+g.RestPerHour+" сил/ч",15,Mint,false,TextAnchor.MiddleRight);
            if(g.AtBed)
            {
                bool running=g.HasFleet||g.Has("arm")||g.Has("robot");
                Text(Row(299,26),running?"Сытость −1/ч  ·  Роботы тратят заряд":"Сон расходует 1 ед. сытости в час",15,Faint);
                float b=(width-16)/3;
                bool overnight=g.hour>=17||g.hour<7;
                if(Button(Row(333,45,0,b),"2 часа",null,false,true,15)&&g.Sleep(2)){Wake();return;}
                if(Button(Row(333,45,b+8,b),"6 часов",null,!overnight,true,15)&&g.Sleep(6)){Wake();return;}
                if(Button(Row(333,45,2*b+16,b),"До 07:00",null,overnight,overnight,15)&&g.Sleep(g.HoursToMorning)){Wake();return;}
            }
            else
            {
                bool stuck=g.Night&&!g.Lit(p);
                Text(Row(299,26),stuck?"Вдали от кровати силы не восстановятся":"Подойди к кровати, чтобы поспать",15,Faint);
                if(Button(Row(333,45,0,stuck?(width-9)/2:width),"К кровати  ·  "+CeilToInt(Pos.Dist(p,Game.Bed))+" м",null,true,true,compact?14:16))
                {Mark(Game.Bed);return;}
                if(stuck&&Half(333,true,"Ждать до 07:00")&&g.WaitForDawn()){Wake();return;}
            }

            Box(Row(397,1),Edge,0);
            Icon("torch",left,top+412,24);
            string status=!g.Has("torch")?"Нет фонаря":g.LampOn?"Фонарь включён":"Фонарь выключен";
            Text(Row(405,37,32),status,compact?15:18,Cream,true);
            Text(Row(405,37),"Темнеет с 18:00",14,Faint,false,TextAnchor.MiddleRight);
            if(!g.Has("torch"))
            {
                if(Button(Row(448,45),"Фонарь и прожекторы  ·  от "+Cash(gear["torch"].price),null,g.Night,true,15))LightShop();
            }
            else
            {
                if(Half(448,false,(g.LampOn?"Выключить":"Включить")+(mobile?"":"   L")))ToggleTorch();
                if(Half(448,true,"Магазин света"))LightShop();
                if(g.Has("portable")&&Button(Row(504,43),"Поставить прожектор рядом",null,true)&&g.PlaceLamp())
                {Notify("Прожектор установлен","swish",null);Wake(false);}
            }
        }
    }
}
