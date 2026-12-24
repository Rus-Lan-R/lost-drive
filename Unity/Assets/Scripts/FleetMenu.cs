using UnityEngine;
using static UnityEngine.Mathf;
using static LostDrive.Catalog;

namespace LostDrive
{
    public sealed partial class LostDriveApp
    {
        int RobotsTab => gear["spider"].tab;
        static readonly string[] machines = Game.ZoneUnits;
        static readonly string[] shortNames = {
            "Ковш", "Укладчик", "Паук", "Дрон", "Радар", "Сборщик", "Сортировщик", "Сгребатель"
        };
        string unit = "digbot";


        void OpenFleet()
        {
            if(!g.Has(unit)&&g.HasFleet)unit=NextCamera();
            category = RobotsTab;
            Show("shop");
        }

        bool Stopped(string id) => id switch {
            "digbot" => s.digbot.off, "stacker" => s.stacker.off, "spider" => s.spider.off,
            "drone" => s.drone.off, "robot" => s.robotOff,
            "sortbot" or "piler" => g.Hauler(id).off, _ => s.radar.off
        };

        void SwitchUnit()
        {
            switch (unit)
            {
                case "digbot": s.digbot.off = !s.digbot.off; break;
                case "stacker": s.stacker.off = !s.stacker.off; break;
                case "spider": s.spider.off = !s.spider.off; break;
                case "drone": s.drone.off = !s.drone.off; break;
                case "radar": s.radar.off = !s.radar.off; break;
                case "robot": s.robotOff = !s.robotOff; break;
                case "sortbot": case "piler":
                    var bot=g.Hauler(unit);
                    bot.off=!bot.off;
                    break;
            }
            Save();
        }

        string FleetStatus()
        {
            if(!g.PowerReady(unit))return s.power.grid>0?"Заряжается":"Нужна зарядка";
            if(Game.IsHauler(unit))return g.HaulerStatus(unit);
            if (unit=="drone" && s.drone.Loaded) return s.drone.section<0?"В приёмку":"На ленту №"+(s.drone.section+1);
            if (unit=="stacker" && s.stacker.Loaded) return g.StackerStatus;
            if (Stopped(unit)) return "Выключен";
            switch (unit)
            {
                case "digbot": return g.DigbotStatus;
                case "robot": return g.WorkSite("robot")==null?"Ищет лом по всей свалке":"Собирает лом в зоне";
                case "stacker": return g.StackerStatus;
                case "radar":
                    var signal = g.RadarSignal;
                    if (signal!=null) return (signal.kind=="clue"?"Улика":"Диск")+" в "+RoundToInt(Pos.Dist(p,signal))+" м";
                    return "Сканирует · "+CeilToInt((1-s.radar.cycle)*g.ScanTime)+" с";
                case "spider":
                    if (g.WaitingBags>=Game.BagLimit) return "Ждёт вывоза";
                    if (g.SpiderWalking) return "Идёт к куче";
                    if (s.spider.hasTarget) return s.spider.cycle<.8f?"Бурит":"Поднимает бур";
                    return g.SpiderIdle?"Нет доступных куч":"Ищет кучу";
                default:
                    if (s.drone.target!=0) return "Летит за ломом";
                    return g.DroneFlying?"Возвращается":"Ждёт груз";
            }
        }

        static string Metric(float n) => n.ToString("0.#").Replace('.',',');
        // A hauler always has a drop site, even with unrestricted collection.
        // Only the original roaming collector clears its site altogether.
        static bool WholeYard(string id,int size) => Game.IsHauler(id)&&size==2;
        string ZoneExtent(string id,int size) => WholeYard(id,size)?"Вся свалка":Game.Metres(g.ZoneRadius(id,size));
        string Reach() => unit switch {
            "digbot" => "Стрела "+Metric(g.DigbotReach)+" м",
            "stacker" => "До ленты "+g.StackerReach+" м",
            "radar" => "Радиус "+g.RadarReach+" м",
            "spider" => "Радиус "+g.SpiderReach+" м",
            "robot" => "Скорость "+Metric(2.9f*g.RobotSpeed)+" м/с",
            "sortbot" or "piler" => WholeYard(unit,g.ZoneSize(unit))?"Вся свалка":"Радиус "+ZoneExtent(unit,g.ZoneSize(unit)),
            _ => "Радиус "+g.DroneReach+" м"
        };
        string HaulerStats()
        {
            var bot=g.Hauler(unit);
            string load=bot.Loaded?"  ·  Груз  "+sizes[bot.cargo.kind].name:"";
            return "Рейсов "+bot.delivered+load;
        }
        string Stats() => unit switch {
            "digbot" => "Ковшей "+s.digbot.loads+"  ·  Перенёс "+Metric(s.digbot.moved)+" м³",
            "stacker" => "Рейсов "+s.stacker.delivered+"  ·  Доход "+Cash(s.stacker.earned),
            "spider" => "Мешков "+s.spider.bags+"  ·  Ждут "+g.WaitingBags+"/"+Game.BagLimit,
            "drone" => "Рейсов "+s.drone.delivered+"  ·  Доход "+Cash(s.drone.earned),
            "robot" => "Продаёт без ленты",
            "sortbot" or "piler" => HaulerStats(),
            _ => g.RadarSignal!=null?"Глубина "+Metric(Max(0,g.ground.Get(g.RadarSignal.x,g.RadarSignal.z)-g.RadarSignal.y))+" м":"Импульс каждые "+g.ScanTime+" с"
        };

        void WatchUnit(string id)
        {
            unit=id;
            view.follow=view.watchBike=false;
            view.hovered=view.selected=null;
            view.fleetCamera=g.UnitPosition(id);
            Show("monitor");
            view.Frame(0);
        }

        string NextCamera()
        {
            int i=System.Array.IndexOf(machines,unit);
            for(int j=1;j<machines.Length;j++)
            {
                string id=machines[(i+j)%machines.Length];
                if (g.Has(id)) return id;
            }
            return null;
        }

        void FleetMonitor()
        {
            float w=Min(W-28,504), x=(W-w)/2;
            Card(new Rect(x,14,w,69),Panel,17);
            Icon(unit,x+10,24,47);
            string name=gear[unit].name,status=FleetStatus();
            Text(new Rect(x+66,21,w-165,26),name,FitTitle(name,w-165,compact?16:18),Cream,true);
            Text(new Rect(x+66,46,w-165,27),status,FitTitle(status,w-165,16),Mint);
            Text(new Rect(x+w-99,26,85,44),Cash(g.money),17,Gold,true,TextAnchor.MiddleRight);
            float y=H-64;
            string next=NextCamera();
            if (next!=null && Button(new Rect(x,y,54,47),"",next)) WatchUnit(next);
            float extra=next!=null?63:0;
            float each=(w-extra-16)/3;
            int size=each<105?13:16;
            if(Button(new Rect(x+extra,y,each,47),"Роботы",null,false,true,size))OpenFleet();
            if(Button(new Rect(x+extra+each+8,y,each,47),"Зона",null,true,true,size))OpenZones(unit);
            if(Button(new Rect(x+w-each,y,each,47),"К игроку",null,false,true,size))Show("");
        }

        void FleetCards(float height,bool twoRows)
        {
            // Keep both rows in reading order. The selected unit and its
            // controls stay in view when switching between the eight cards.
            float gap=SlimShop?5:twoRows||ShortShop?7:10;
            int columns=twoRows?(machines.Length+1)/2:machines.Length;
            float span=(width-(columns-1)*gap)/columns;
            float tileH=twoRows?(height-gap)/2:height;
            bool side=tileH<90 && span>=128;
            for(int i=0;i<machines.Length;i++)
            {
                string id=machines[i];
                bool active=unit==id, own=g.Has(id), gated=!own&&g.LevelLocked(id);
                var tile=Row((i/columns)*(tileH+gap),tileH,(i%columns)*(span+gap),span);
                bool over=!mobile&&tile.Contains(Event.current.mousePosition);
                Card(tile,active?Gold:over?Mint:Edge,12);
                var inside=Inset(tile,active?3:1);
                Box(inside,ShopBody,10);
                float labelH=tileH<72?32:tileH<100||span<90?34:44;
                var picture=new Rect(inside.x,inside.y,inside.width,
                    side?inside.height:inside.height-labelH+3);
                Stamp(picture,active?52:gated?54:own?48:50,Color.white,496,240);
                if(side)picture.width=Min(inside.width*.38f,82);
                ProductArt(id,picture,over?1.08f:1);
                float x=side?picture.xMax:inside.x;
                float y=side?inside.center.y-labelH/2:inside.yMax-labelH;
                float w=inside.xMax-x;
                int size=labelH<44||w<107?13:15;
                Center(new Rect(x,y,w,labelH*.53f),shortNames[i],FitTitle(shortNames[i],w-2,size),active?Gold:Cream);
                string tag=own?(Stopped(id)?"Выкл.":g.Level(id)+" / 4"):
                    gated?(w<90?"С ур. "+Progression.RequiredLevel(id):UnlockCaption(id)):Cash(gear[id].price);
                Center(new Rect(x,y+labelH*.48f,w,labelH*.46f),tag,FitTitle(tag,w-2,size),
                    own?(Stopped(id)?Rose:Mint):gated?Faint:Gold);
                if(Hit(tile)) {unit=id;sounds.Play("click");}
            }
        }

        void FleetShop(float bodyH)
        {
            bool slim=SlimShop, low=bodyH<420;
            float gap=low?8:slim?10:14, pad=low?9:slim?12:16;
            bool twoRows=!low&&width<720;
            float cards=low?Min(96,bodyH*.275f):Min(twoRows?166:174,bodyH*.30f);
            float footer=low?55:slim?124:width<710?108:86;
            float controls=low?39:slim?43:46;
            FleetCards(cards,twoRows);
            var panelRect=Row(cards+gap,bodyH-cards-footer-2*gap);
            Box(panelRect,ShopBody,16);

            var item=gear[unit];
            bool own=g.Has(unit), gated=!own&&g.LevelLocked(unit), prerequisite=!own&&NeedsProduct(unit);
            float pictureW=slim?Min(130,width*.3f):Min(width*.33f,panelRect.height*1.24f);
            float pictureH=slim?Min(87,panelRect.height*.35f):panelRect.height-2*pad;
            var art=new Rect(left+pad,panelRect.y+pad,pictureW,pictureH);
            Stamp(art,own?48:gated?54:50,Color.white,496,240);
            RewardArt(unit,art);

            float tx=art.xMax+pad, tw=panelRect.xMax-pad-tx;
            float y=art.y, actionY=panelRect.yMax-pad-controls;
            float x=slim?left+pad:tx, w=panelRect.xMax-pad-x;
            int title=slim?17:low||tw<440?19:24;
            int font=slim?14:low?15:17;
            string price=own?g.Level(unit)+" / 4":Cash(item.price);
            title=FitTitle(item.name,slim?tw:tw-85,title);
            if(slim)
            {
                Text(new Rect(tx,y,tw,28),item.name,title,Cream,true);
                float beside=pictureH<76?(own?54:83):0;
                Text(new Rect(tx,y+28,beside>0?beside:tw,24),price,16,own?Mint:Gold,true);
                string reach=Reach();
                Text(new Rect(tx+beside,y+(beside>0?28:52),tw-beside,24),reach,FitTitle(reach,tw-beside,14),Faint,true);
                y=art.yMax+2;
            }
            else
            {
                float h=low?25:34;
                Text(new Rect(tx,y,tw-85,h),item.name,title,Cream,true);
                Text(new Rect(tx+tw-85,y,85,h),price,font+1,own?Mint:Gold,true,TextAnchor.MiddleRight);
                y+=h;
            }
            float infoH=actionY-y-3;
            if(own)
            {
                bool off=Stopped(unit);
                float statusH=infoH*.48f;
                string charge=CeilToInt(g.LevelOf(unit))+"%";
                string status=FleetStatus();
                bool tight=infoH<68;
                Text(new Rect(x,y,w-77,statusH),status,FitTitle(status,w-77,font),off?Rose:Mint,true);
                if(Button(new Rect(x+w-73,y+((tight?infoH:statusH)-33)/2,73,33),charge,"energy",false,true,13))
                {OpenPower(1);return;}
                float statsW=tight?w-77:w;
                string stats=Stats()+(slim?"":"   ·   "+Reach());
                Text(new Rect(x,y+statusH,statsW,infoH-statusH),stats,FitTitle(stats,statsW,font),Faint);
                float col=(w-16)/3;
                int size=col<112?13:col<146?15:16;
                if(Button(new Rect(x,actionY,col,controls),off?"Включить":"Отключить",null,off,true,size)) SwitchUnit();
                if(Button(new Rect(x+8+col,actionY,col,controls),"Улучшения",null,false,true,size))
                {Inspect(UpgradePath.ById[unit]);return;}
                if(Button(new Rect(x+16+col*2,actionY,col,controls),"Камера",null,false,true,size))
                {WatchUnit(unit);return;}
            }
            else
            {
                GuideText(new Rect(x,y,w,infoH),item.desc,font);
                bool locked=gated||prerequisite,can=g.money>=item.price;
                float btn=slim?w:Min(234,w*.56f);
                if(!slim)Text(new Rect(tx,actionY,w-btn-8,controls),Reach(),font,Mint,true);
                string label=gated?"Как открыть  ·  Ур. "+Progression.RequiredLevel(unit):
                    prerequisite?"Сначала купи конвейер":can?"Купить  "+Cash(item.price):
                    "Нужно ещё "+Cash(item.price-g.money);
                if(Button(new Rect(x+w-btn,actionY,btn,controls),label,null,can&&!locked,locked||can,
                    FitTitle(label,btn-10,btn<220?14:16)))
                {
                    if(gated){OpenProgress(unit);return;}
                    if(prerequisite){FocusShop(item.req);return;}
                    if(g.Buy(unit)){Highlight(unit);ExplainTool(unit);view.Frame(0);Save();}
                    return;
                }
            }
            FleetShopFooter(bodyH-footer,footer,controls,own,low);
        }

        void FleetShopFooter(float y,float height,float controls,bool own,bool low)
        {
            bool fleet=g.HasFleet;
            bool signal=own&&unit=="radar"&&g.RadarSignal!=null;
            bool beside=low||(!SlimShop&&width>=710);
            float buttonsW=beside?(fleet?Min(width*.43f,354):207):width;
            float descW=beside?width-buttonsW-14:width;
            float textH=beside?height:height-controls-5;
            float titleH=low?21:25;
            Pos site=own?g.WorkSite(unit):null;
            int sizeIndex=g.ZoneSize(unit);
            string title=own?(site==null?"Вся свалка":"Зона в "+RoundToInt(Pos.Dist(p,site))+" м от тебя  ·  "+
                (WholeYard(unit,sizeIndex)?"Вся свалка":"радиус "+ZoneExtent(unit,sizeIndex))):"Как пользоваться";
            Text(Row(y,titleH,0,descW),title,FitTitle(title,descW,low?15:17),own?YardMap.ZoneColor(unit):Mint,true);
            string hint=own&&unit=="stacker"&&g.StackerStatus=="Нет доступной ленты"?
                "Выбери место ближе к подключённой ленте.":signal?"Построй маршрут к сигналу георадара.":ToolGuide.Hint(unit,mobile);
            GuideText(Row(y+titleH,textH-titleH,0,descW),hint,low||SlimShop?14:16);
            float row=y+(beside?(height-controls)/2:height-controls);
            int size=low||SlimShop?14:16;
            if(!fleet)
            {
                if(Button(Row(row,controls,width-buttonsW,buttonsW),mobile?"Улучшения":"Улучшения   U","upgrade",false,true,size))
                    Show("upgrades");
                return;
            }
            float half=(buttonsW-8)/2;
            if(Button(Row(row,controls,width-buttonsW,half),own?"Зона работы":"Зоны роботов","map",true,true,size))
            {
                OpenZones(own?unit:NextCamera());
                return;
            }
            if(Button(Row(row,controls,width-half,half),signal?"К сигналу":mobile?"В игру":"В игру   B",null,false,true,size))
            {
                if(signal)Mark(g.RadarSignal);else Show("");
            }
        }
    }
}
