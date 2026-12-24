using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static LostDrive.Catalog;

namespace LostDrive
{
    public sealed partial class LostDriveApp
    {
        // One line for browsing. The complete description is always available
        // from the illustration, without committing a purchase.
        static string Benefit(string id)=>id switch {
            "bag"=>"Вместимость до 36 мест",
            "gloves"=>"Копай быстрее",
            "boots"=>"+40% к скорости бега",
            "cart"=>"+70 мест для лома",
            "magnet"=>"Собирает мелочь до 4,5 м",
            "cutter"=>"Разборка на месте",
            "detector"=>"Поиск дисков до 18 м",
            "loader"=>"Сгребает мусор в кучу",
            "excavator"=>"Копает глубже и шире",
            "crane"=>"Продажа тяжёлого лома",
            "conveyor"=>"Везёт лом в приёмку",
            "arm"=>"Автосбор в радиусе 4,3 м",
            "robot"=>"Сам продаёт мелкий лом",
            "sorter"=>"+50% за груз в рюкзаке",
            "crusher"=>"Двойная цена за крупный лом",
            "dispatcher"=>"Ожидание с 45 до 36 с",
            "lot"=>"Ещё одна площадка",
            "fleet"=>"+25% за рейс",
            "workshop"=>"Бесплатный ремонт дисков",
            "home"=>"Сон даёт 15 сил в час",
            "house"=>"Сон даёт 18 сил в час",
            "log"=>"Открывает сектор поиска",
            "photo"=>"Радиус поиска до 12 м",
            "witness"=>"Радиус поиска до 7 м",
            "scanner"=>"Поиск нужного диска",
            "torch"=>"Свет на 7 м",
            "beam"=>"Шире и дальше, до 12 м",
            "flood"=>"Свет у приёмки и дома",
            "towers"=>"Свет на трёх площадках",
            "portable"=>"Свет в радиусе 10 м",
            "charger"=>"Заряжает роботов",
            "solar"=>"До 1,2 ед/с днём",
            "fuelStation"=>"Автозаправка · 300 л",
            "incinerator"=>"Из мусора в энергию",
            _=>""
        };

        void FocusShop(string id)
        {
            Show("shop");
            category=id=="shovel"?0:gear[id].tab;
            if(category==PowerTab)powerPage=0;
            else if(category==RobotsTab)unit=id;
            else findItem=id;
        }

        bool NeedsProduct(string id)=>id!="shovel"&&gear[id].req!=""&&!g.Has(gear[id].req);
        static string UnlockCaption(string id)=>"С уровня "+Progression.RequiredLevel(id);

        void GuideText(Rect r,string hint,int size)
        {
            if(!Paint)return;
            label.font=body;
            label.wordWrap=true;
            label.fontSize=size;
            var text=new GUIContent(phrases.Get(hint));
            while(size>12 && label.CalcHeight(text,r.width)>r.height)label.fontSize=--size;
            Text(r,hint,size,Faint,false,TextAnchor.MiddleLeft,true);
        }

        int FitTitle(string caption,float width,int preferred)
        {
            if(!Paint)return preferred;
            label.font=bold;
            label.wordWrap=false;
            label.fontSize=preferred;
            float measured=label.CalcSize(new GUIContent(phrases.Get(caption))).x;
            return measured<=width?preferred:Max(10,FloorToInt(preferred*width/measured));
        }

        void ShopLevel(Rect stage,int level,bool active)
        {
            float d=stage.width<195?40:47;
            var chip=new Rect(stage.x+6,stage.y+6,d,29);
            Box(chip,ShopInk,8);
            Center(new Rect(chip.x,chip.y+1,d,17),level==4?"МАКС":level+" / 4",d<44?10:11,level==4?Gold:Mint);
            LevelBar(chip.x+5,chip.y+19,d-10,level);
            if(active)
            {
                Box(new Rect(stage.xMax-31,stage.y+6,25,25),Green,13);
                Icon("check",stage.xMax-28,stage.y+9,19);
            }
        }

        bool ShopTile(Rect r,string id)
        {
            var path=UpgradePath.ById[id];
            int level=g.Level(id);
            bool owned=level>0,max=level==4,active=s.tool==id;
            bool gated=!owned&&g.LevelLocked(id), prerequisite=!owned&&NeedsProduct(id);
            bool locked=gated||prerequisite;
            int blocking=owned||locked ? -1 : Conveyor.BlockingSection(g,id);
            bool select=owned&&!active&&Array.IndexOf(tools,id)>=0;
            bool place=owned&&(id=="conveyor"||id=="arm");
            bool improve=owned&&!place&&!select;
            bool hover=!mobile&&r.Contains(Event.current.mousePosition);
            bool tall=r.height>315;
            float pad=r.width<200?8:11;
            int size=r.width<195?15:r.width<260?17:19;
            float button=r.height<210?37:tall?49:42;
            float textH=tall?116:r.height<215?51:60;
            var action=new Rect(r.x+pad,r.yMax-button-pad-2,r.width-pad*2,button);
            var stage=new Rect(r.x+2,r.y+2,r.width-4,action.y-textH-r.y-2);
            int backdrop=locked?54:max?52:owned?48:50;
            Color edge=hover?Cream:active?Mint:max?Rgb(0xba934b):owned?Rgb(0x367571):Rgb(0x38545e);
            Card(r,edge,15);
            Box(Inset(r,2),ShopBody,13);
            Stamp(stage,backdrop,Color.white,496,240);
            RewardArt(id,Inset(stage,4),hover?1.04f:1);
            if(owned)ShopLevel(stage,level,active);
            else
            {
                Stamp(new Rect(stage.xMax-27,stage.y+8,19,19),46,Faint,96,96);
                if(locked)
                {
                    Box(new Rect(stage.x+7,stage.y+7,26,26),ShopInk,13);
                    Icon("lock",stage.x+11,stage.y+11,18);
                }
            }
            float labelW=r.width-2*pad;
            var title=new Rect(r.x+pad,stage.yMax,labelW,tall?39:26);
            int font=FitTitle(path.title,labelW,tall?size+3:size);
            Center(title,path.title,font,Cream);
            string line=owned&&category==PowerTab?SupplyCaption(id):owned?path.names[max?3:level]:tall?gear[id].desc:Benefit(id);
            if(owned && id=="arm")
            {
                int stock=g.ArmStock,free=g.FreeArmSection();
                line=stock>0?"Всего "+g.ArmCount+" · запас "+stock :
                    "Рук "+g.ArmCount+" · "+(free<0?"покупка в запас":"вход №"+(free+1));
            }
            if(prerequisite)line="Сначала «"+gear[gear[id].req].name+"»";
            if(blocking>=0)line="Мешает секция №"+(blocking+1)+"  ·  "+Cash(gear[id].price);
            int bodySize=tall?17:r.width<200?13:15;
            var caption=new Rect(title.x,title.yMax-2,labelW,action.y-title.yMax-3);
            if(Paint)
            {
                label.font=body;
                label.fontSize=bodySize;
                label.wordWrap=false;
                float textW=label.CalcSize(new GUIContent(phrases.Get(line))).x;
                float prefix=owned&&!max&&id!="arm"?17:0;
                if(!tall&&textW+prefix>labelW)
                {
                    int smaller=Max(11,FloorToInt(bodySize*(labelW-prefix)/textW));
                    textW*=smaller/(float)bodySize;
                    bodySize=smaller;
                }
                if(prefix>0)
                {
                    Icon("upgrade",Max(caption.x,caption.center.x-(textW+prefix)/2),caption.center.y-7,14);
                    caption.xMin+=prefix;
                }
                Text(caption,line,bodySize,blocking>=0?Rose:owned?Mint:Faint,false,TextAnchor.MiddleCenter,true);
            }

            if(Hit(new Rect(r.x,r.y,r.width,action.y-r.y)))
            {
                sounds.Play("click");
                if(owned)Inspect(path);
                else shopInfo=id;
                return true;
            }
            int price=owned?(max?0:path.prices[level]):gear[id].price;
            if(blocking>=0)
            {
                string move="Перенести секцию №"+(blocking+1);
                if(!Button(action,move,size:FitTitle(move,action.width-8,size)))return false;
                StartPlacement(blocking,clearSite:id);
                return true;
            }
            bool can=!locked&&g.money>=price;
            if(owned && id=="arm")
            {
                float leftW=(action.width-5)*.43f;
                var manage=new Rect(action.x,action.y,leftW,action.height);
                string open=g.ArmStock>0 && g.FreeArmSection()>=0?"Ставить":"К рукам";
                if(Button(manage,open,null,false,true,FitTitle(open,leftW-5,size)))
                {OpenArms();return true;}
                var add=new Rect(manage.xMax+5,action.y,action.width-leftW-5,action.height);
                string buy="+1  "+Cash(gear[id].price);
                if(Button(add,buy,null,true,g.money>=gear[id].price,FitTitle(buy,add.width-4,size)))
                {UseProduct(id);return true;}
                return false;
            }
            string text=place?"Секции":
                select?"Выбрать":improve?(max?"Максимум":"Улучшить   "+Cash(price)):
                gated?UnlockCaption(id)+"  ·  "+Cash(price):
                prerequisite?"Закрыто   "+Cash(price):can?"Купить   "+Cash(price):Cash(price);
            if(owned && id=="conveyor")
            {
                float gap=5,leftW=(action.width-gap)*.4f;
                var parts=new Rect(action.x,action.y,leftW,action.height);
                if(Button(parts,"Секции",null,false,true,FitTitle("Секции",leftW-4,size)))
                {StartPlacement();return true;}
                string start=Sections==0?"Поставить":s.spareLines>0?"+ Из запаса":"+ Линия "+Cash(Conveyor.LinePrice(g));
                var extra=new Rect(parts.xMax+gap,action.y,action.width-gap-leftW,action.height);
                if(Button(extra,start,null,true,true,FitTitle(start,extra.width-5,size)))
                {NewLine();return true;}
                return false;
            }
            var color=owned?improve&&max?ShopInk:Green:can?Gold:Tile;
            if(hover&&action.Contains(Event.current.mousePosition))color=Color.Lerp(color,Cream,.12f);
            Card(action,color,10);
            if(!owned&&!locked&&!can)
            {
                float coin=action.height*.55f;
                float total=coin+6+text.Length*size*.71f+3;
                var priceTag=new Rect(action.center.x-total/2,action.y,total,action.height);
                Icon("cash",priceTag.x,action.center.y-coin/2,coin);
                priceTag.xMin+=coin+6;
                Center(priceTag,text,size,Gold);
            }
            else Center(action,text,FitTitle(text,labelW-12,size),owned?(improve&&max?Gold:Cream):can?Ink:Faint);
            if(!Hit(action))return false;
            sounds.Play("click");
            if(gated)OpenProgress(id);
            else if(improve)Inspect(path);
            else if(!owned&&!can)shopInfo=id;
            else UseProduct(id);
            return true;
        }

        void ShopDetails(float h)
        {
            string id=shopInfo;
            var item=gear[id];
            bool gated=g.LevelLocked(id), prerequisite=NeedsProduct(id);
            bool locked=gated||prerequisite,can=g.money>=item.price;
            int blocking=locked ? -1 : Conveyor.BlockingSection(g,id);
            bool slim=SlimShop;
            float w=slim?width:width*.50f-18;
            var art=Row(0,slim?Min(186,h*.28f):h,0,slim?width:width*.46f);
            Card(art,ShopBody,16);
            Stamp(art,locked?54:50,Color.white,496,240);
            string hint=ToolGuide.Hint(id,mobile,s.heroDisk!=0);
            if(string.IsNullOrEmpty(hint))ProductArt(id,Inset(art,slim?6:22));
            else
            {
                // Portrait shares a row with the illustration. In landscape
                // the operating tip fits beneath it without obscuring prices.
                var box=Inset(art,slim?7:10);
                if(slim)box.xMin+=art.width*.39f;
                else box.yMin=box.yMax-Min(105,art.height*.39f);
                var picture=slim?new Rect(art.x+3,art.y,box.x-art.x-6,art.height)
                    :new Rect(art.x+10,art.y+6,art.width-20,box.y-art.y-10);
                ProductArt(id,picture);
                Box(box,ShopInk,11);
                Text(new Rect(box.x+10,box.y+4,box.width-20,21),"Как пользоваться",slim?13:15,Mint,true);
                GuideText(new Rect(box.x+10,box.y+26,box.width-20,box.height-31),hint,slim||ShortShop?14:17);
            }
            float x=slim?left:left+width-w;
            float y=slim?art.yMax+6:top+(h-Min(h,414))*.5f;
            float area=slim?top+h-y:Min(h,414);
            float bottom=y+area;
            bool small=area<315;
            float cost=slim||small?76:110;
            int size=slim?15:small?16:18;
            var name=new Rect(x,y,w-cost-4,37);
            Text(name,item.name,FitTitle(item.name,name.width,slim?20:26),Cream,true);
            Text(new Rect(x+w-cost,y,cost,37),Cash(item.price),size+2,Gold,true,TextAnchor.MiddleRight);
            float row=Clamp((area-199)/3,22,46);
            float listY=bottom-97-row*3;
            GuideText(new Rect(x,y+39,w,listY-y-44),item.desc,size);
            var path=UpgradePath.ById[id];
            for(int rank=1;rank<=3;rank++)
            {
                float py=listY+(rank-1)*row;
                var r=new Rect(x,py,w,row-3);
                Box(r,ShopBody,8);
                Icon("upgrade",x+8,r.center.y-8,16);
                Text(new Rect(x+30,r.y,54,r.height),(rank+1)+" / 4",size-2,Mint,true);
                Text(new Rect(x+81,r.y,w-156,r.height),path.names[rank],
                    FitTitle(path.names[rank],w-156,size),Cream);
                Text(new Rect(x+w-75,r.y,65,r.height),Cash(path.prices[rank]),size-1,Faint,true,TextAnchor.MiddleRight);
            }
            string status=blocking>=0?"Мешает секция №"+(blocking+1):
                gated?"Нужен уровень "+Progression.RequiredLevel(id)+
                (prerequisite?" и «"+gear[item.req].name+"»":"  ·  Сейчас "+g.PlayerLevel):
                prerequisite?"Сначала купи «"+gear[item.req].name+"»":can?
                "Останется "+Cash(g.money-item.price):"Не хватает "+Cash(item.price-g.money);
            Text(new Rect(x,bottom-101,w,42),status,FitTitle(status,w,slim?15:17),blocking>=0||locked||!can?Rose:Mint,true);
            float back=slim?86:100;
            if(Button(new Rect(x,bottom-48,back,48),"Назад")){shopInfo=null;return;}
            string action=blocking>=0?"Перенести секцию №"+(blocking+1):
                gated?"Как открыть":prerequisite?"К нужному товару":"Купить   "+Cash(item.price);
            var button=new Rect(x+back+9,bottom-48,w-back-9,48);
            if(Button(button,action,null,true,blocking>=0||locked||can,FitTitle(action,button.width-8,slim?15:16)))
            {
                if(blocking>=0){StartPlacement(blocking,clearSite:id);return;}
                if(gated){OpenProgress(id);return;}
                shopInfo=null;
                if(prerequisite){FocusShop(item.req);shopInfo=item.req;}
                else UseProduct(id);
            }
        }

        void UseProduct(string id)
        {
            bool owned=g.Level(id)>0;
            if(!owned || id=="arm")
            {
                if(!g.Buy(id))return;
                Highlight(id);
                ExplainTool(id);
                view.Frame(0);
                // Select saves after equipping the tool, including its purchase.
                if(Array.IndexOf(tools,id)<0)Save();
            }
            if(id=="conveyor")StartPlacement(firstPurchase:!owned);
            else if(Array.IndexOf(tools,id)>=0)Select(id);
            else if(id=="photo"||id=="witness"||id=="log")Show("map");
        }
    }
}
