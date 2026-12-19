using UnityEngine;
using static UnityEngine.Mathf;
using static LostDrive.Catalog;

namespace LostDrive
{
    public sealed partial class Game
    {
        public static readonly Pos PowerYard=new Pos(-8.45f,21.2f);
    }

    public sealed partial class LostDriveApp
    {
        int PowerTab=>gear["charger"].tab;
        int powerPage, focusPowerSlot=-1;
        static readonly string[] powerPages={"Станции","Заряд","Топливо","ТЭС"};

        void OpenPower(int mode,int focus=-1)
        {
            category=PowerTab;
            powerPage=mode;
            focusPowerSlot=focus;
            Show("shop");
        }

        string SupplyCaption(string id)=>id switch {
            "charger"=>"В запасе "+FloorToInt(s.power.grid)+" / "+g.GridLimit,
            "solar"=>g.SolarRate>0?"Заряд +"+Metric(g.SolarRate)+" ед/с":"Ночь · нет солнца",
            "fuelStation"=>"Топливо "+FloorToInt(s.power.fuel)+" / "+g.FuelLimit+" л",
            _=>s.power.furnaceOff?"Остановлена":g.Burning?"В работе · +"+g.YieldPerWaste/5+" ед/с":
                s.power.waste>0?"Запас отходов "+s.power.waste:"Ждёт отходы"
        };

        void PowerMenu(float h)
        {
            float nav=ShortShop?36:44,gap=SlimShop||ShortShop?8:13;
            float w=(width-3*gap)/4;
            for(int i=0;i<powerPages.Length;i++)
                if(Button(Row(0,nav,i*(w+gap),w),powerPages[i],null,powerPage==i,true,SlimShop?13:16))
                {powerPage=i;page=0;return;}
            top+=nav+gap;h-=nav+gap;
            if(powerPage==3){FurnaceMenu(h);return;}
            if(powerPage>0){SupplyList(h,powerPage==2);return;}

            // One row on a landscape phone and two rows on portrait screens.
            int cols=SlimShop?2:4;
            float footer=ShortShop?0:45;
            float tall=(h-(footer>0?footer+gap:0)-(cols==2?gap:0))/(4/cols);
            float span=(width-gap*(cols-1))/cols;
            for(int i=0;i<4;i++)
                if(ShopTile(Row((i/cols)*(tall+gap),tall,(i%cols)*(span+gap),span),shelves[PowerTab][i]))return;
            if(footer==0)return;
            float half=(width-gap)*.5f;
            if(Button(Row(h-footer,footer,0,half),"К станциям","map",false,true,SlimShop?14:16))
            {Mark(Game.PowerYard);return;}
            if(Button(Row(h-footer,footer,half+gap,half),"Улучшения","upgrade",false,true,SlimShop?14:16))Show("upgrades");
        }

        void PowerGauge(Rect bar,float fraction,Color tint)
        {
            Box(bar,Edge,bar.height/2);
            bar.width*=Clamp01(fraction);
            if(bar.width>0)Box(bar,tint,bar.height/2);
        }

        void SupplyList(float h,bool fuel)
        {
            bool slim=SlimShop,low=ShortShop;
            string station=fuel?"fuelStation":"charger";
            bool built=g.Has(station);
            float cap=fuel?g.FuelLimit:g.GridLimit,stock=fuel?s.power.fuel:s.power.grid;
            float head=low?45:slim?79:88,side=slim?113:147;
            var r=Row(0,head);
            Box(r,ShopBody,13);
            if(!slim)ProductArt(station,Row(2,head-4,4,82));
            float x=slim?11:91,span=width-x-side-20;
            string title=built?SupplyCaption(station):gear[station].name;
            Text(Row(4,head*.38f,x,span),title,FitTitle(title,span,low?14:slim?15:19),Cream,true);
            PowerGauge(Row(head*.46f,5,x,span),built?stock/cap:0,fuel?Gold:Mint);
            string detail=!built?(fuel?"Долив при 10 л":"Заряжает на месте"):fuel?"Долив при 10 л":
                "Солнце +"+Metric(g.SolarRate)+"   ТЭС +"+(g.Burning?g.YieldPerWaste/5:0)+" ед/с";
            Text(Row(head*.51f+3,head*.43f,x,span),detail,FitTitle(detail,span,slim||low?13:16),Faint);
            int cost=fuel?g.BarrelCost:12;
            bool room=stock<=cap-100;
            bool gated=!built&&g.LevelLocked(station);
            string action=gated?UnlockCaption(station):!built?"Купить":room?"+100   "+Cash(cost):"Хватает";
            if(Button(Row((head-40)/2,40,width-side-10,side),action,null,!gated&&(!built||room),!built||room&&g.money>=cost,slim?14:16))
            {
                if(gated)OpenProgress(station);
                else if(!built){powerPage=0;shopInfo=station;}
                else if(g.BuySupply(fuel)){Save();sounds.Play("buy");}
                return;
            }
            int end=fuel?Game.PoweredUnits.Length:g.PowerSlots;
            int count=0,focus=-1;
            for(int i=0;i<end;i++)
            {
                if(Game.FuelSlot(i)!=fuel||!g.Has(Game.SlotId(i)))continue;
                if(i==focusPowerSlot)focus=count;
                count++;
            }
            focusPowerSlot=-1;
            if(count==0)
            {
                Center(Row(head+(h-head)/2-45,48),fuel?"Техники пока нет":"Роботов пока нет",17,Faint);
                if(Button(Row(head+(h-head)/2+9,42,(width-186)/2,186),fuel?"Выбрать технику":"Выбрать робота",null,true))
                {category=fuel?1:RobotsTab;page=0;}
                return;
            }
            float y=head+(low?4:8);
            float note=low?0:slim?44:38;
            if(note>0)Text(Row(y,note-3),fuel?"Топливо расходуется при езде и работе. Можно заправить бак вручную.":
                g.ArmCount>1?"У каждой руки свой заряд. Руки в запасе заряжаются вручную.":
                "Роботы тратят заряд за работой. Можно купить полный заряд для одного робота.",
                slim?14:16,Faint,false,TextAnchor.MiddleLeft,true);
            y+=note;
            int cols=width>=670&&(low||count>=4)?2:1;
            float gap=10,cell=(width-(cols-1)*gap)/cols;
            int rows=(count+cols-1)/cols;
            float minStep=low?43:51;
            int rowsPerPage=h-y<rows*minStep?Max(1,FloorToInt((h-y-47)/minStep)):rows;
            int per=rowsPerPage*cols;
            int pages=(count+per-1)/per;
            page=focus>=0?focus/per:Clamp(page,0,pages-1);
            float step=Min(82,(h-y-(pages>1?47:0))/rowsPerPage);
            int visible=0;
            for(int i=0;i<end;i++)
            {
                string id=Game.SlotId(i);
                if(Game.FuelSlot(i)!=fuel||!g.Has(id))continue;
                int pos=visible++-page*per;
                if(pos<0||pos>=per)continue;
                float px=(pos%cols)*(cell+gap),py=y+(pos/cols)*step,height=step-(low?3:6);
                var area=Row(py,height,px,cell);
                Box(area,Tile,11);
                float pct=g.LevelOf(i);
                Color tint=pct<=15?Rose:pct<35?Gold:Mint;
                int price=g.RefillPrice(i);
                bool small=cell<420||low;
                float button=small?(slim?75:89):139;
                float d=Min(height-4,small?43:57);
                ProductArt(id,Row(py+(height-d)/2,d,px+5,d));
                float tx=px+d+12,tw=cell-d-12-button-21;
                string name=gear[id].name;
                if(id=="arm")
                {
                    int index=Game.SlotArm(i),section=g.ArmSectionAt(index);
                    if(section<0)name="Рука №"+(index+1)+" · запас";
                    else if(g.ArmCount>1)name="Рука №"+(index+1)+(tw<180?" · сек. ":" · секция ")+(section+1);
                }
                string amount=SupplyAmount(pct,fuel);
                Text(Row(py+1,height*.58f,tx,tw-49),name,FitTitle(name,tw-49,small?14:18),Cream,true);
                Text(Row(py+1,height*.58f,tx+tw-49,49),amount,small?13:16,tint,true,TextAnchor.MiddleRight);
                PowerGauge(Row(py+height*.68f,6,tx,tw),pct/100,tint);
                string buy=price==0?"100%":(small?"":fuel?"Залить  ":"Зарядить  ")+Cash(price);
                float bh=Min(39,height-4);
                if(Button(Row(py+(height-bh)/2,bh,px+cell-button-8,button),buy,null,price>0&&pct<20,
                    price>0&&g.money>=price,small?14:15)&&g.Refill(i)){Save();sounds.Play("buy");return;}
            }
            if(pages>1)Pager(count,per,h-41);
        }

        void FurnaceMenu(float h)
        {
            bool slim=SlimShop,shorter=ShortShop,built=g.Has("incinerator");
            float hero=shorter?70:slim?130:Min(218,h*.43f);
            var area=Row(0,hero);
            Box(area,ShopBody,14);
            float art=Min(width*.37f,hero*1.25f);
            ProductArt("incinerator",Row(0,hero,3,art));
            float tx=art+9,tw=width-tx-13;
            string status=built?SupplyCaption("incinerator"):"Мусорная ТЭС";
            Text(Row(hero*.1f,hero*.32f,tx,tw),status,FitTitle(status,tw,slim?17:22),Cream,true);
            Text(Row(hero*.4f,hero*.29f,tx,tw),"Отходы   "+s.power.waste+" / "+Game.WasteCapacity,slim?14:17,Faint);
            PowerGauge(Row(hero*.75f,7,tx,tw),(float)s.power.waste/Game.WasteCapacity,Gold);
            float footer=slim?98:46;
            float t=h-footer;
            string info="После продажи лома в топку идут остатки. За 5 с одна порция даёт "+g.YieldPerWaste+
                " ед. заряда. Если накопитель полон, котёл ждёт.";
            if(!shorter)info+="\n\nМожно положить в топку пакет, коробку или шину из рук. Это ещё 5 порций отходов.";
            Text(Row(hero+4,t-hero-7),info,slim?15:shorter?14:18,Faint,false,TextAnchor.MiddleLeft,true);
            if(!built)
            {
                bool gated=g.LevelLocked("incinerator");
                string buy=gated?UnlockCaption("incinerator"):"Купить ТЭС";
                if(Button(Row(h-46,45),buy+"   "+Cash(gear["incinerator"].price),null,!gated))
                {
                    if(gated)OpenProgress("incinerator");
                    else {powerPage=0;shopInfo="incinerator";}
                }
                return;
            }
            float w=slim?width:(width-12)/2;
            if(Button(Row(t,44,0,w),s.power.furnaceOff?"Запустить ТЭС":"Остановить ТЭС",null,s.power.furnaceOff))
            {s.power.furnaceOff=!s.power.furnaceOff;Save();return;}
            if(Button(Row(slim?t+53:t,44,slim?0:w+12,w),"В топку   +5",null,true,g.CanFeedPlant)&&g.FeedPlant())
            {Save();sounds.Play("metal");}
        }

        static string SupplyAmount(float value,bool fuel)=>
            (value<1?CeilToInt(value):FloorToInt(value))+(fuel?" л":"%");

        void PowerMeter()
        {
            bool driving=Vehicle(s.tool);
            int slot=driving?System.Array.IndexOf(Game.PoweredUnits,s.tool):-1;
            float value=driving?g.LevelOf(s.tool):101;
            if(!driving)
                for(int i=0,end=g.PowerSlots;i<end;i++)
                {
                    float level=g.LevelOf(i);
                    if(level>=value||!g.PowerInstalled(i))continue;
                    slot=i;
                    value=level;
                }
            if(slot<0||!driving&&value>20)return;
            bool fuel=Game.FuelSlot(slot);
            var r=Slim?new Rect(W-101,compact?149:59,91,39):
                new Rect(18,HasBelt?(g.Has("arm")?215:194):142,162,42);
            Card(r,Panel,11);
            Icon(fuel?"fuelStation":"charger",r.x+5,r.center.y-16,32);
            string amount=SupplyAmount(value,fuel);
            if(!Slim)
            {
                int arm=Game.SlotArm(slot);
                amount=arm>=0&&g.ArmCount>1?"Рука "+(arm+1)+"  "+amount+"  P":
                    (fuel?"Бак  ":"Заряд  ")+amount+"   P";
            }
            Center(new Rect(r.x+37,r.y,r.width-42,r.height),amount,Slim?14:15,value<=20?Rose:Gold);
            if(Hit(r))OpenPower(fuel?2:1,slot);
        }
    }
}
