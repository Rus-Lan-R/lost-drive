using UnityEngine;
using static LostDrive.Catalog;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class LostDriveApp
    {
        float left,top,width;
        Rect Row(float y,float height,float offset=0,float w=0)=>new Rect(left+offset,top+y,w<=0?width-offset:w,height);
        void Line(float y,string str,int size=17,float h=40,bool title=false)
            =>Text(Row(y,h),str,size,title?Gold:Cream,title,TextAnchor.MiddleLeft,true);
        bool Half(float y,bool right,string text,bool primary=false,bool enable=true)
        {
            float w=(width-9)/2;
            return Button(Row(y,44,right?w+9:0,w),text,null,primary,enable,compact?14:16);
        }
        void Modal()
        {
            Box(new Rect(0,0,W,H),Rgb(0x071619,163),0);
            if(panel=="computer"){Computer();return;}
            if(panel is "coin" or "coins" or "result"){ComputerDialog();return;}
            string title;
            float height,mapHeight=0;
            switch(panel)
            {
                case "food": title="Продукты";height=WideFood?374:606;break;
                case "camp": title="Отдых и еда";height=g.Has("portable")?Min(H,632):582;break;
                case "upgrades": title="Улучшения";height=UpgradeHeight;break;
                case "upgrade": title="Улучшения";height=592;break;
                case "map":case "locate":case "land":
                    title=panel=="land"?PlotTitle:panel=="locate"?"Где поставить?":compact?"Карта":"Карта свалки";
                    // Keep the last row of buttons inside the card at any map width.
                    float footer=panel=="land"?156:panel=="locate"?106:HasBelt||g.HasFleet?133:81;
                    float padding=67+footer+19;
                    mapHeight=Min(H-24-padding,Min(W-58,550)/yardMap.Aspect(panel=="land"));
                    height=mapHeight+padding;
                    break;
                case "truck":title="Поставки";height=582;break;
                case "contract":title="Договор";height=546;break;
                case "journal":title="Дело о пропаже";height=551;break;
                case "reset":title="Новая свалка";height=249;break;
#if UNITY_ANDROID && !UNITY_EDITOR
                case "privacy":title="Конфиденциальность";height=524;break;
#endif
                default:title="Пауза";height=582;break;
            }
            float cardWidth=Min(W-22,WideFood?750:640);
            var card=new Rect((W-cardWidth)/2,(H-height)/2,cardWidth,height);
            Card(card,Panel,23);
            left=card.x+18;top=card.y+67;width=card.width-36;
            Text(new Rect(left,card.y+12,width-(panel=="land"?174:54),42),title,
                compact?(panel=="land"?19:23):28,Cream,true);
            if(panel=="map" && Button(new Rect(card.xMax-224,card.y+11,159,40),PlotTitle,null,true))
            {OpenLand();return;}
            if(panel=="food"||panel=="upgrades"||panel=="upgrade"||panel=="land")
                Text(new Rect(left+width-174,card.y+12,121,42),Cash(g.money),17,Gold,true,TextAnchor.MiddleRight);
            if(Button(new Rect(card.xMax-55,card.y+11,40,40),"","close")){Show(panel=="locate"?"place":panel=="privacy"?"pause":"");return;}
            switch(panel)
            {
                case "food":FoodMenu();break;
                case "camp":Camp();break;
                case "upgrades":UpgradeList();break;
                case "upgrade":UpgradeDetails();break;
                case "map":case "locate":Map(mapHeight);break;
                case "land":LandMenu(mapHeight);break;
                case "truck":TruckPanel();break;
                case "contract":Contracts();break;
                case "journal":Journal();break;
#if UNITY_ANDROID && !UNITY_EDITOR
                case "privacy":
                    Line(0,"Lost Drive  ·  Android",18,32,true);
                    Line(37,"Игра сохраняет прогресс и настройки только на этом устройстве. Аккаунт не нужен.",17,82);
                    Line(120,"Мы не собираем и не передаём личные данные игроков.",17,68);
                    Line(189,"Чтобы удалить все сохранения и настройки, очисти данные Lost Drive в настройках Android.",17,87);
                    Line(279,"Связаться с Ruslan_Rodionov можно через страницу Lost Drive в Google Play.",17,82);
                    if(Button(Row(377,48),"Открыть политику в браузере",null,true))
                        Application.OpenURL("https://lost-drive.warnify.org/privacy.html");
                    break;
#endif
                case "reset":
                    Line(0,"Текущая свалка, все покупки и находки будут удалены. Начать заново?",18,85);
                    if(Half(109,false,"Отмена",true))Show("pause");
                    if(Half(109,true,"Начать заново")){canWrite=true;noticeUntil=0;Begin(null);Show("");}
                    break;
                default:Pause();break;
            }
        }
        void Pager(int total,int per,float y)
        {
            int pages=Max(1,CeilToInt(total/(float)per));
            page=Clamp(page,0,pages-1);
            if(pages==1)return;
            if(Button(Row(y,38,0,97),"Назад",null,false,page>0))page--;
            Center(Row(y,38),(page+1)+" / "+pages,16,Cream);
            if(Button(Row(y,38,width-97),"Дальше",null,false,page+1<pages))page++;
        }
        void Map(float mapHeight)
        {
            bool locating=panel=="locate";
            float w=mapHeight*yardMap.Aspect();
            Rect r=Row(0,mapHeight,(width-w)/2,w);
            Pos point=yardMap.Draw(r,body,locating?planned:null,plannedTurns,invalid==null,editing,parent:receiver,raised:plannedRaised,
                group:locating?shape?.parts:null,reconnect:locating?reconnect:-1,outletIndex:locating?outletIndex:-1);
            if(point!=null)
            {
                if(!locating&&yardMap.ClickedUnit!=null){OpenZones(yardMap.ClickedUnit);return;}
                if(!locating)
                {
                    if(yardMap.ClickedGround&&!g.OwnsLand(point.x,point.z))
                        OpenLand(Game.PlotAt(point.x,point.z),point);
                    else Mark(point);
                    return;
                }
                int selected=g.NearestSection(point,Max(.18f,6*102/w-Conveyor.HalfWidth));
                if(pickBelt)
                {
                    Show("place");
                    ChooseInlet(selected);
                    return;
                }
                if(!BuyingLine&&selected>=0)
                {
                    Show("place");
                    SelectSection(selected,keepDraft:true);
                    return;
                }
                anchored=false;
                requestedBelt=reconnect=-1;
                planned=shape!=null ? point : Conveyor.Suggest(g,point,plannedTurns,editing,plannedRaised)??point;
                Show("place");
                FocusPlan();
                return;
            }
            float y=r.height+6;
            if(locating)
            {
                Center(Row(y,27),pickBelt?"Куда передавать груз?":BuyingLine?"Где поставить отдельную ленту?":"Выбери секцию или место",17,Mint);
                Center(Row(y+28,24),pickBelt?(OutletTools?"Нажми на секцию другой ленты":"Выбери секцию"):BuyingLine?"Нажми на свободное место возле кучи":"Нажми на ленту, чтобы начать ветку",compact?14:16,Cream,false);
                float back=BuyingLine||Restoring?width:(width-8)*.45f;
                if(Button(Row(y+60,40,0,back),"Вернуться")){Show("place");return;}
                if(!BuyingLine&&!Restoring&&Button(Row(y+60,40,back+8,width-back-8),"+ Линия  "+Cash(Conveyor.LinePrice(g)),null,true,true,compact?14:16))
                {NewLine();Show("locate");}
                return;
            }
            Center(Row(y,28),g.HasFleet?"Нажми на робота для настройки зоны":"Нажми на карту, чтобы поставить метку",compact?14:16,Faint,false);
            if(Half(y+31,false,"К приёмке"))Mark(bin);
            if(Half(y+31,true,s.hasWaypoint?"Убрать метку":"К компьютеру"))
            {if(s.hasWaypoint){s.hasWaypoint=false;Show("");}else Mark(pc);}
            if(HasBelt&&Button(Row(y+85,42,0,g.HasFleet?(width-9)/2:width),g.HasFleet?"Секции":"Секции конвейера","conveyor"))StartPlacement();
            if(g.HasFleet&&Button(Row(y+85,42,HasBelt?(width+9)/2:0),"Зоны роботов",g.Has("spider")?"spider":"map",true,true,compact?13:16))OpenZones(g.Has(unit)?unit:NextCamera());
        }
        void WatchTruck()
        {
            view.watchBike=false;
            view.follow=true;
            Show("");
        }

        void TruckPanel()
        {
            int type=s.hasTrip?s.trip.type:s.offer;
            var trip=g.DeliveryPreview();
            bool blocked=!s.deliveryPaused&&trip==null;
            var r=Row(0,77);
            Box(r,Tile,13);
            Icon("truck",left+10,r.y+16,40);
            Text(Row(4,32,56,width-126),cargo[type].name,compact?15:20,Cream,true);
            Text(Row(4,32,width-85,74),g.Tipped?"Готово":"+"+Cash(Fee(type)),compact?15:19,Mint,true,TextAnchor.MiddleRight);
            string info=s.hasTrip?(g.Tipped?"Выгружено":"В пути")+"  ·  "+trip.Name:
                s.deliveryPaused?"Подвоз на паузе":blocked?"Нет места. Расчисти площадку.":
                "Через "+Max(0,CeilToInt(s.arrival-s.time))+" с  ·  "+trip.Name;
            Text(Row(32,40,56,width-62),info,compact?14:16,blocked?Rose:Faint,false,TextAnchor.MiddleLeft,true);
            bool automatic=g.PreferredPad<0;
            Text(Row(85,42,0,width-86),"Приоритет разгрузки",compact?15:17,Cream,true);
            if(Button(Row(85,40,width-81),"Авто",null,automatic,true,15))
            {
                g.PreferPad(-1);
                Save();
            }
            for(int i=0;i<pads.Length;i++)
            {
                bool locked=!g.PadOpen(i);
                float fill=g.PadFill(i);
                bool cluttered=!locked&&g.Cluttered(i);
                bool full=fill>=1||cluttered;
                bool selected=i==g.PreferredPad;
                float y=134+i*49;
                var area=Row(y,43);
                Box(area,selected?Green:Tile,10);
                Box(new Rect(area.x+12,area.y+12,17,17),selected?Mint:Edge,9);
                Box(new Rect(area.x+16,area.y+16,9,9),selected?Ink:Tile,5);
                Text(Row(y,40,38,width*.52f),padNames[i],compact?14:16,Cream,true);
                string cap=locked?"Купить участок":cluttered?"Убери лом":full?"Заполнено":fill<.03f?"Свободно":Min(99,RoundToInt(fill*100))+"% занято";
                Color tint=locked?Gold:full?Rose:Mint;
                Text(Row(y,40,width*.55f,width*.45f-12),cap,compact?14:16,tint,false,TextAnchor.MiddleRight);
                if(!locked)
                {
                    var bar=new Rect(area.x+39,area.yMax-6,area.width-52,3);
                    Box(bar,Edge,1.5f);
                    bar.width*=full?1:Clamp01(fill);
                    if(bar.width>0)Box(bar,tint,1.5f);
                }
                if(Hit(area))
                {
                    if(locked){Select("lot");return;}
                    g.PreferPad(selected?-1:i);
                    sounds.Play("click");
                    Save();
                }
            }
            string hint=automatic?"Водитель пополняет расчищенные места на твоей земле.":
                "Если здесь нет места, водитель разгрузится на свободном участке.";
            Text(Row(278,42),hint,compact?14:16,Faint,false,TextAnchor.MiddleLeft,true);
            var mark=trip?.Destination??pads[automatic?0:g.PreferredPad];
            if(Half(322,false,blocked?"К завалу":"К разгрузке")){Mark(mark);return;}
            if(Half(322,true,"Договор")){Show("contract");return;}
            if(Button(Row(377,44),s.deliveryPaused?"Возобновить подвоз":s.hasTrip?"Приостановить после рейса":"Приостановить подвоз",null,s.deliveryPaused,true,compact?15:16))
            {
                s.deliveryPaused=!s.deliveryPaused;
                Save();
            }
            if(s.hasTrip&&!g.Tipped)
            {
                if(Half(449,false,"К игре"))Show("");
                if(Half(449,true,"Смотреть рейс",true))WatchTruck();
            }
            else if(g.waiting)
            {
                if(Half(449,false,"Пропустить")){g.Reject();Show("");Save();return;}
                if(Half(449,true,"К игре",true))Show("");
            }
            else if(Button(Row(449,44),"Вернуться в игру",null,true))Show("");
        }
        void Contracts()
        {
            Line(0,"Выбери, кто будет привозить мусор со следующего рейса.",17,58);
            for(int i=-1;i<cargo.Length;i++)
            {
                bool locked=i>=0&&cargo[i].req!=""&&!g.Has(cargo[i].req);
                string txt=i<0?"Разные грузы":cargo[i].name+"   "+(locked?"нужен апгрейд":"+"+Cash(Economy.RegularFee(s,i)));
                if(Button(Row(70+(i+1)*56,46),txt,null,s.contract==i,!locked,15))
                {
                    s.contract=i;
                    if(i>=0&&!s.hasTrip&&s.arrival-s.time>TruckRoute.ApproachTime)s.offer=i;
                    Show("truck");
                    return;
                }
            }
            if(Button(Row(410,42),"К рейсам"))Show("truck");
        }
        void Journal()
        {
            Line(0,s.found?"Ключ восстановлен":"2013  /  Потерянный диск",21,34,true);
            Line(36,"В 2010-м я добыл 8 000 BTC. Через три года выбросил диск с ключом. На последние деньги купил первый участок свалки.",compact?16:18,107);
            Line(151,"1 BTC = "+Cash(g.price)+"    /    игровой курс",16,30,true);
            Line(188,"Личных вещей "+s.clues+" из 3. Проверено дисков "+s.checkedIds.Count+".",16,41);
            string clue=s.heroDisk==0?"Сдавай лом и купи любые четыре участка. Тогда улики помогут найти диск.":
                g.Has("log")?"Журнал приёмки указывает на "+g.zone+". ":"Поищи в старых кучах или купи журнал приёмки. ";
            if(g.radius>0)clue+="На карте отмечена область радиусом "+g.radius.ToString("0.#").Replace('.',',')+" м.";
            bool land=g.NextPlot>=0 && (s.heroDisk==0 || s.found);
            Line(230,s.found?(!land?"Кошелёк спасён. Можешь развивать завод дальше.":
                g.OriginalComplete?Game.ExpandHint:Game.FinishMapHint):
                g.pending?"Есть непроверенные диски. Подойди к компьютеру в вагончике.":clue,17,99);
            if(Half(351,false,land?"Участки":"Открыть карту")){if(land)OpenLand();else Show("map");return;}
            if(Half(351,true,g.pending?"К компьютеру":"Улики",true))
            {if(g.pending)Mark(pc);else{category=3;Show("shop");}}
            var goal=Goal();
            if(goal.action=="journal")Line(408,goal.title,16,47,true);
            else if(Button(Row(408,47),goal.title,"task",false,true,16))GoalClick(goal.action);
        }
        void Pause()
        {
            LanguageRow();
            Line(48,mobile?"Отклони джойстик до края для бега. Справа зажми инструмент. Веди пальцем по земле для поворота, сведи два пальца для масштаба.":"WASD или стрелки — идти, Shift — бежать. ЛКМ — работать по курсору, пробел — перед собой. ПКМ — вращать камеру, колесо — масштаб.",16,74);
            Line(123,mobile?"Нажимай на метки у построек. У машин жми кнопку действия.":"E — действие, F — груз, U — улучшения, M — карта, J — достижения, Tab — рюкзак, 1–7 — инструменты, B — роботы, C — лента, Q/R — поворот.",15,62);
            Line(186,"Рейсов "+s.batches+"   /   Сдано "+s.sold+"   /   "+RoundToInt(s.volume)+" м³",16,37,true);
#if UNITY_WEBGL && !UNITY_EDITOR
            float half=(width-9)/2;
            if(Button(Row(222,43,half+9,half),compact?"Профиль":"Профиль и рейтинг","trophy",true,true,compact?14:16))
            {
                RecordYard();
                boardOpen=LostDriveBoard(1)!=0;
                if(boardOpen)WebGLInput.captureAllKeyboardInput=false;
                return;
            }
            if(Button(Row(222,43,0,half),mobile?"Уровни и подсказки":"Уровни и подсказки    I",compact?null:"info",false,true,compact?14:16)){OpenProgress();return;}
#elif UNITY_ANDROID && !UNITY_EDITOR
            if(Half(222,false,"Уровни и подсказки")){OpenProgress();return;}
            if(Half(222,true,"Приватность")){Show("privacy");return;}
#else
            if(Button(Row(222,43),mobile?"Уровни и подсказки":"Уровни и подсказки    I","info")){OpenProgress();return;}
#endif
            if(Half(279,false,s.sound?"Звук включён":"Звук выключен"))
            {s.sound=!s.sound;sounds.muted=!s.sound;}
            if(Half(279,true,mobile?"Отдых и еда":"Отдых и еда    H"))Show("camp");
            if(Half(339,false,"Начать заново"))Show("reset");
            if(Half(339,true,"Дело о диске"))Show("journal");
            if(Button(Row(407,55),"Продолжить игру","play",true)){Save();Show("");}
            Center(Row(468,29),canWrite?"Автосохранение на этом устройстве":"Запись отключена",14,Faint,false);
        }
    }
}
