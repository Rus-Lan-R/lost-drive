using System;
using System.Collections.Generic;
using UnityEngine;
using static LostDrive.Catalog;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class LostDriveApp
    {
        static Color32 Rgb(int hex,byte alpha=255)=>new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,alpha);
        static readonly Color Ink=Rgb(0x102224),Panel=Rgb(0x13282c,248),Shadow=Rgb(0x091817,110),
            Cream=Rgb(0xfff9e8),Gold=Rgb(0xffc444),Faint=Rgb(0xbdd1ce),Mint=Rgb(0x66f5c4),
            Tile=Rgb(0x274248),Edge=Rgb(0x456166),Green=Rgb(0x0b7369),Rose=Rgb(0xffab88);
        Font bold,body;
        GUIStyle label;
        float W,H,scale=1;
        Rect uiArea,previousArea;
        bool compact=>W<760;
        bool Paint=>Event.current.type==EventType.Repaint;
        readonly Dictionary<string,Texture2D> icons=new Dictionary<string,Texture2D>();
        void InitUI()
        {
            bold=Resources.Load<Font>("Fonts/RussoOne-Regular");
            body=Resources.Load<Font>("Fonts/PT_Sans-Web-Regular");
            InitLanguage();
            foreach(var item in Resources.LoadAll<Texture2D>("Icons"))icons[item.name]=item;
            Layout();
        }
        void Layout()
        {
            uiArea=new Rect(0,0,Max(1,Screen.width),Max(1,Screen.height));
#if UNITY_ANDROID && !UNITY_EDITOR
            // Keep the yard full-bleed but inset both controls and hit testing.
            var safe=Screen.safeArea;
            if(safe.width>0 && safe.height>0)uiArea=safe;
#endif
            float w=uiArea.width,h=uiArea.height;
            scale=Max(.1f,Min(w/390f,h/620f,Max(1,h/880f)));
            if(mobile&&(panel==""||WideFood||WideShop||panel=="progress"||panel=="achievements"||panel=="victory"||panel=="unit"||panel=="worksite"||panel=="computer"))
                scale=Screen.width>Screen.height
                    ?Min(w/780f,h/400f)
                    :Min(w/390f,h/720f);
            W=w/scale; H=h/scale;
        }
        // Touch and camera coordinates start at the bottom left, IMGUI at the top left.
        Vector2 UiPoint(Vector2 pixel)=>new Vector2((pixel.x-uiArea.x)/scale,H-(pixel.y-uiArea.y)/scale);
        Vector2 ScreenPoint(Vector2 ui)=>uiArea.position+new Vector2(ui.x,H-ui.y)*scale;
        void Box(Rect r,Color c,float radius=12)
        {
            if(Paint)GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,radius);
        }
        void Card(Rect r,Color color,float radius=12)
        {
            Box(new Rect(r.x,r.y+4,r.width,r.height),Shadow,radius);
            Box(r,color,radius);
        }
        void Text(Rect r,string str,int size,Color c,bool title=false,TextAnchor anchor=TextAnchor.MiddleLeft,bool wrap=false)
        {
            if(!Paint||string.IsNullOrEmpty(str))return;
            label.font=title?bold:body;
            label.fontSize=size;
            label.normal.textColor=c;
            label.alignment=anchor;
            label.wordWrap=wrap;
            str=phrases.Get(str);
            FitTranslation(r,str,size,wrap);
            GUI.Label(r,str,label);
        }
        void Center(Rect r,string str,int size,Color c,bool title=true)=>Text(r,str,size,c,title,TextAnchor.MiddleCenter);
        void Icon(string name,float x,float y,float d,float opacity=1)
        {
            if(!Paint||!icons.TryGetValue(name,out var t))return;
            GUI.color=new Color(1,1,1,opacity);
            GUI.DrawTexture(new Rect(x,y,d,d),t,ScaleMode.ScaleToFit);
            GUI.color=Color.white;
        }
        bool Hit(Rect r)
        {
            if(Paint&&panel=="")controls.Add(r);
            return GUI.Button(r,GUIContent.none,GUIStyle.none);
        }
        bool Button(Rect r,string str="",string icon=null,bool primary=false,bool enabled=true,int size=16,string cue="click")
        {
            bool over=!mobile&&r.Contains(Event.current.mousePosition);
            Color c=enabled?(primary?Gold:Tile):Rgb(0x1c3439);
            if(over&&enabled)c=Color.Lerp(c,Cream,.13f);
            Card(r,c,Min(11,r.height/3));
            var text=r;
            if(icon!=null)
            {
                float d=Min(r.height-13,32);
                Icon(icon,str==""?r.center.x-d/2:r.x+10,r.center.y-d/2,d,enabled?1:.58f);
                text.xMin+=d+9;
            }
            Center(text,str,size,!enabled?Faint:primary?Ink:Cream);
            if(!Hit(r)||!enabled)return false;
            sounds.Play(cue);
            return true;
        }
        Vector2 Project(Vector3 v)=>UiPoint(view.cam.WorldToScreenPoint(v));
        Rect pointerLabel;
        bool Marker(Pos at,string text,string icon,float height,string target,bool highlight=false,Color? accent=null)
        {
            if(target!="camp"&&!g.Lit(at))return false;
            var pt=Project(at.At(g.ground.Get(at.x,at.z)+height));
            bool activated;
            if(Slim)
            {
                if(pt.x<24||pt.x>W-24||pt.y<(compact?123:79)||pt.y>H-(compact?167:92))return false;
                var hit=new Rect(pt.x-22,pt.y-22,44,44);
                var head=Project(p.At(p.y+2.2f));
                if(AwardCovers(hit)||hit.Overlaps(new Rect(head.x-24,head.y-14,48,78))||hit.Overlaps(ActionArea)||
                    hit.Overlaps(WorkArea)||hit.Overlaps(DropArea)||(pt-StickCenter).sqrMagnitude<65*65)return false;
                Card(Inset(hit,6),Green,16);
                Icon(icon,pt.x-11,pt.y-11,22);
                activated=Hit(hit);
            }
            else
            {
                if(pt.x<22||pt.y<85||pt.x>W-22||pt.y>H-100)return false;
                pt.y=Max(104,pt.y);
                float w=Max(96,text.Length*9.1f+48);
                Rect r=new Rect(Clamp(pt.x-w/2,8,W-w-8),pt.y-23,w,36);
                if(r.x<318&&r.y<(g.Has("arm")?208:HasBelt?187:136))return false;
                if(target=="camp")
                {
                    var hat=Project(p.At(p.y+2.2f));
                    if(Abs(r.center.x-hat.x)<w/2+24&&r.yMax>hat.y-12&&r.y<hat.y+60)
                        r.y=hat.y-12-r.height;
                }
                if(AwardCovers(r))return false;
                Color c=highlight?Green:Panel;
                Box(new Rect(r.center.x-4,r.yMax-1,8,9),c,4);
                Card(r,c,15);
                Icon(icon,r.x+8,r.y+6,24);
                Center(new Rect(r.x+34,r.y,w-39,r.height),text,14,accent??Cream);
                activated=Hit(r);
                if(target=="truck")
                {
                    Vector2 center=Project(gate.At(1.45f));
                    float w2=Min(W*.24f,2.15f*H/view.cam.orthographicSize);
                    if(center.y>130&&center.y<H-75&&center.x>54&&center.x<W-54)
                        {
                        var truck=new Rect(center.x-w2/2,center.y-w2*.22f,w2,w2*.44f);
                        if(!AwardCovers(truck))activated|=Hit(truck);
                    }
                }
            }
            if(!activated)return true;
            if(target=="belt")
            {
                int index=g.LoadingSection;
                if(HasCargo&&index>=0)g.LoadBelt();
                else if(HasCargo)Mark(at);
                else StartPlacement(g.NearestSection(at,.01f));
            }
            else if(target=="grocer"&&g.AtGrocer)Show("food");
            else if(target=="camp"&&g.AtBed)Show("camp");
            else if(target=="truck")Show("truck");
            else if(target=="bag"&&AtBin&&HasCargo)g.Sell();
            else if(target=="computer"&&AtComputer)Show("computer");
            else Mark(at);
            return true;
        }
        void Pointer(Pos target,string title,Color color)
        {
            var delta=Project(target.At(p.y))-Project(p.At(p.y));
            var at=Project(p.At(p.y+1));
            if(delta.sqrMagnitude>1) at+=delta.normalized*Min(135,delta.magnitude*.78f);
            float w=Max(75,title.Length*8+20);
            var r=new Rect(Clamp(at.x-w/2,5,W-w-5),Clamp(at.y-16,112,H-157),w,29);
            if(Paint)pointerLabel=Inset(r,-12);
            Card(r,Panel,12);
            Center(r,title,14,color);
            if(Paint)
            {
                var old=GUI.matrix;
                Vector2 c=r.center+new Vector2(delta.normalized.x*(w/2+10),delta.normalized.y*26);
                GUIUtility.RotateAroundPivot(Atan2(delta.y,delta.x)*Rad2Deg,c);
                Icon("arrow",c.x-9,c.y-9,18);
                GUI.matrix=old;
            }
        }
        static Color LoadColor(int percent) => percent >= 100 ? Rose : percent >= 80 ? Gold : Mint;
        void CartGauge()
        {
            if(!Paint || !g.motion.towing)return;
            int percent = g.LoadPercent;
            Vector2 top = Project(view.CartTop);
            Vector2 person = Project(p.At(p.y + .9f));
            float w = compact ? 64 : 76, h = compact ? 21 : 23;
            float pixels = H/(2*view.cam.orthographicSize);
            // World buttons already registered their hit areas. Keep the load
            // gauge next to the cart without covering the hero or a station.
            var cart=g.motion.cart;
            float above=top.y-.48f*pixels-h-4;
            float below=Project(cart.At(g.ground.Get(cart.x,cart.z))).y+.49f*pixels+4;
            bool near=Abs(top.x-person.x)<w*.5f+.32f*pixels && top.y>person.y;
            var body=new Rect(person.x-.37f*pixels,person.y-.86f*pixels,.74f*pixels,1.65f*pixels);
            bool Fits(Rect candidate)
            {
                if(candidate.x<2||candidate.xMax>W-2||candidate.y<82||candidate.yMax>H-85||
                    candidate.Overlaps(body)||AwardCovers(candidate)||
                    (hoverUnit!=null&&candidate.Overlaps(Inset(hoverTag,-5))))return false;
                foreach(var button in controls)
                    if(candidate.Overlaps(Inset(button,-5)))return false;
                return true;
            }
            var r=new Rect(Round(top.x-w/2),Round(near?below:above),w,h);
            if(!Fits(r))
            {
                r.y=Round(near?above:below);
                if(!Fits(r))
                {
                    r.y=Round(top.y-h/2);
                    r.x=Round(top.x+(top.x<person.x?-w-.65f*pixels:.65f*pixels));
                    if(!Fits(r))return;
                }
            }
            Box(r,Panel,h*.5f);
            var bar = new Rect(r.x+7,r.y+(h-5)/2,w-(compact?44:49),5);
            Box(bar,Edge,2.5f);
            Color tint = LoadColor(percent);
            if(percent>0)
            {
                bar.width = Max(2,bar.width*percent/100f);
                Box(bar,tint,2.5f);
            }
            Text(new Rect(r.xMax-43,r.y,37,h),percent+"%",compact?11:13,percent>0?tint:Faint,true,TextAnchor.MiddleRight);
        }

        void Labels()
        {
            if(view.ShowingDelivery)return;
            if(Paint)pointerLabel=default;
            bool dark=g.Night&&!g.Lit(p);
            var signal=s.tool=="detector"&&!dark?g.detector:null;
            bool tracking=signal!=null&&g.Lit(signal);
            bool full=(g.weight==g.capacity||s.sold==0&&HasCargo)&&!AtBin&&!CanUnload&&g.Lit(p);
            bool bedOnScreen=false;
            if(Slim)
            {
                // A waypoint, signal or full load already has a directional hint.
                if(dark||(!tracking&&!s.hasWaypoint&&!full))bedOnScreen=FieldMarker(dark);
                if(!dark && !HasCargo && !pocketOpen && view.ScanResult is BeltScanner.Result read)
                    Marker(Conveyor.Position(g),"",read.icon,4f+Conveyor.Elevation(g,0),"belt");
            }
            else if(!pocketOpen)
            {
                if(Pos.Dist(p,Game.Counter)<15)Marker(Game.Counter,"Продукты","grocer",2.85f,"grocer",g.AtGrocer);
                bedOnScreen=Marker(Game.Bed,"Кровать","bed",1.7f,"camp",g.AtBed||g.Night);
                Marker(pc,g.pending?"Диск  ×"+s.drives.Count:"Компьютер","pc",2.65f,"computer",g.pending);
                Marker(bin,AtBin&&HasCargo?"Сдать лом":"Приёмка","sell",1.65f,"bag",HasCargo);
                if(g.waiting&&!s.deliveryPaused)Marker(gate,"Нет места","truck",3.65f,"truck",true);
                if(Sections>0)
                {
                    int section=g.LoadingSection;
                    bool unload=HasCargo&&section>=0;
                    if(section<0)section=g.NearestSection(p,12,true,groundOnly:HasCargo);
                    if(section<0)section=Sections-1;
                    var belt=Conveyor.Position(g,section);
                    bool raised=Conveyor.Raised(g,section);
                    string action=unload?"На ленту":HasCargo?"К ленте":"Секция "+(section+1);
                    // Leave the moving claw and the drop visible. The line control
                    // stays in the HUD, and manual unloading still has a world target.
                    if(section==0 && !HasCargo && view.ScanResult is BeltScanner.Result read)
                        Marker(belt,read.label,read.icon,3.87f+Conveyor.Elevation(g,section),"belt",false,read.color);
                    else if(!(raised&&HasCargo)&&(HasCargo||g.ArmAt(section)<0))
                        Marker(belt,action,"conveyor",(section==0?3.87f:2.1f)+Conveyor.Elevation(g,section),"belt",unload);
                }
                CartGauge();
            }
            if(Paint)
            {
                foreach(var item in s.items)
                {
                    if(item.buried||(item.kind!="disk"&&item.kind!="clue")||Pos.Dist(p,item)>12||!g.OwnsLand(item)||!g.Lit(item))continue;
                    var xy=Project(item.At(item.y+.55f));
                    float pulse=6+2*Sin(s.time*5+item.id);
                    Box(new Rect(xy.x-1,xy.y-pulse,2,2*pulse),Cream,1);
                    Box(new Rect(xy.x-pulse,xy.y-1,2*pulse,2),Gold,1);
                }
                if(aim!=null&&hoverUnit==null&&g.Lit(aim)&&(s.tool!="loader"||s.bucket>0)&&s.tool!="detector"&&view.hovered==null&&(!ShowItem||working))
                {
                    float d=Max(.01f,Pos.Dist(aim,p));
                    float r=Min(1,g.reach/d);
                    float x=Lerp(p.x,aim.x,r),z=Lerp(p.z,aim.z,r);
                    float radius=g.DigRadius;
                    int dots=Max(22,RoundToInt(radius*19));
                    for(int i=0;i<dots;i++)
                    {
                        float a=i*2*PI/dots,dx=x+Cos(a)*radius,dz=z+Sin(a)*radius;
                        var v=Project(new Vector3(dx,g.ground.Get(dx,dz)+.055f,-dz));
                        Box(new Rect(v.x-2,v.y-1,4,4),!g.OwnsLand(dx,dz)?Rose:working?Gold:Cream,2);
                    }
                }
                YardReaction();
                foreach(var note in notes)
                {
                    var q=Project(note.at);
                    q.y-=56*(1.15f-note.until+s.time);
                    var rect=new Rect(q.x-120,q.y,240,24);
                    Center(rect,note.text,15,Ink);
                    rect.y-=2;
                    Center(rect,note.text,15,Cream);
                }
            }
            if(pocketOpen)return;
            if(dark)
            {
                if(!g.AtBed&&!bedOnScreen)Pointer(Game.Bed,"Кровать",Gold);
            }
            else if(tracking)
                Pointer(signal,"HDD  "+CeilToInt(Pos.Dist(signal,p))+" м",Gold);
            else if(s.hasWaypoint)
            {
                var direction=Pos.Dist(s.waypoint,Game.Counter)<.01f?g.ShopDirection:s.waypoint;
                Pointer(direction,CeilToInt(Pos.Dist(s.waypoint,p))+" м",Mint);
            }
            else if(full)
            {
                var destination=DropOff();
                Pointer(destination,destination==bin?"Приёмка":"Лента",Mint);
            }
            if(ShowItem)
            {
                var point=Project(nearby.At(nearby.y+Max(.8f,sizes[nearby.kind].radius*1.6f)+.3f));
                // A compact downward caret matches the outline and the action button.
                var old=GUI.matrix;
                point.y-=7+2*Sin(s.time*5);
                var dot=new Rect(point.x-11,point.y-11,22,22);
                Box(dot,Ink,11);
                Icon("menu",point.x-9,point.y-9,18);
                GUI.matrix=old;
            }
        }
        Pos DropOff()
        {
            int index=g.NearestSection(p,120,true,groundOnly:true);
            if(index<0)return bin;
            var point=Conveyor.Position(g,index);
            return Pos.Dist(p,point)<Pos.Dist(p,bin)?point:bin;
        }
        (string title,string action) Goal()
        {
            if(g.Night&&!g.Lit(p))
            {
                if(g.AtBed)return ("Поспи до утра","camp");
                if(g.Has("torch"))return ("Включи фонарь","torch");
                return g.money>=gear["torch"].price?("Купи фонарь за "+Cash(gear["torch"].price),"lights"):("Ночь · отдых до утра","camp");
            }
            if(s.energy<=20)return ("Пора отдохнуть","camp");
            if(s.satiety<=25)return ("Пора поесть","food");
            if(g.hour>=18&&g.hour<20&&!g.Has("torch"))
                return g.money>=gear["torch"].price?("Темнеет · купи фонарь","lights"):("Темнеет · к кровати","camp");
            if(g.pending)return ("Проверь диск у вагончика","computer");
            int broken=HasBelt?g.BrokenLink:-1;
            if(broken>=0)return ("Соедини секцию "+(broken+1),"repair");
            if(CanUnload)return ("Выгрузи лом на ленту","sell");
            if(g.weight>=g.capacity)return (g.Has("cart")?"Разгрузи тележку":"Освободи рюкзак","sell");
            if(s.held!=0)return (DropOff()==bin?"Отнеси груз в приёмку":"Отнеси груз на ленту","sell");
            if(s.sold==0&&!s.found)
            {
                if(HasCargo)return (AtBin?"Сдай первый лом":"Отнеси лом в приёмку","sell");
                if(g.PlayerLevel==1)return ("Собери мелочь у кучи","scrap");
            }
            if(s.hasTrip&&s.batches==0)return ("Смотреть разгрузку","watchTruck");
            if(g.waiting&&!s.deliveryPaused)return ("Освободи площадку","truck");
            if(s.upgrades.Count==0&&g.money>=gear["bag"].price)return ("Купи рюкзак за "+Cash(gear["bag"].price),"bag");
            int next=g.NextPlot;
            if(next>=0 && (s.heroDisk==0 || s.found))
            {
                int quota=g.PlotQuota(next);
                if(g.PlotWork<quota)return ("Сдано лома  "+g.PlotWork+"/"+quota,"land");
                return (g.CanBuyPlot(next)?"Выбери участок":"Участки от "+Cash(g.PlotPrice(next)),"land");
            }
            if(s.found)return ("Развивай производство","shop");
            if(g.radius>0)return ("Проверь круг на карте","map");
            if(!g.LevelLocked("log")&&g.money>=gear["log"].price)return ("Купи журнал приёмки","log");
            if(s.volume<.1f)return ("Раскопай кучу лопатой","dig");
            return ("Ищи диски в старом ломе","journal");
        }
        void GoalClick(string action)
        {
            switch(action)
            {
                case "watchTruck":WatchTruck();break;
                case "land":OpenLand();break;
                case "scrap":PointToSalvage();break;
                case "lights":LightShop();break;
                case "torch":ToggleTorch();break;
                case "computer":if(AtComputer)Show("computer");else Mark(pc);break;
                case "sell":
                    if(CanUnload||AtBin){if(panel!="")Show("");TogglePocket();}
                    else Mark(DropOff());
                    break;
                case "repair":StartPlacement();break;
                case "bag":case "log":Select(action);break;
                case "shop":category=2;Show("shop");break;
                case "dig":
                    Select("shovel");
                    Notify(mobile?"У кучи зажми кнопку с лопатой":"Наведи курсор на кучу и зажми ЛКМ","click",null);
                    break;
                default:Show(action);break;
            }
        }
        void Header()
        {
            if(Slim){FieldStats();if(panel=="")FieldNav();return;}
            float m=18,h=62;
            float cashWidth=128,bagWidth=170;
            var wallet=new Rect(m,m,cashWidth,h);
            var bag=CargoButton;
            Card(new Rect(m,m,cashWidth+bagWidth,h),Panel,14);
            Icon("cash",m+9,m+h/2-15,30);
            string score=xpTime>0?"+"+recentXp+" опыта":"Уровень "+g.PlayerLevel;
            Text(new Rect(m+44,m+1,cashWidth-45,h*.41f),score,FitTitle(score,cashWidth-46,15),Mint);
            Text(new Rect(m+43,m+21,cashWidth-44,30),Cash(g.money),g.money>=10000?16:21,Gold,true);
            ExperienceBar(new Rect(m+11,m+h-9,cashWidth-22,4));
            Box(new Rect(bag.x,bag.y+9,1,h-18),Edge,0);
            bool cart=g.Has("cart");
            Icon(cart?"cart":"bag",bag.x+8,m+h/2-16,31);
            int percent=g.LoadPercent;
            bool full=percent==100;
            Text(new Rect(bag.x+44,m+2,bag.width-46,h*.41f),cart?"Груз":"Рюкзак",15,Faint);
            Text(new Rect(bag.x+44,m+h*.34f,bag.width-45,h*.5f),g.weight+"/"+g.capacity,19,full?Rose:Cream,true);
            Text(new Rect(bag.xMax-64,m+5,53,h-13),Cash(g.value),15,Mint,true,TextAnchor.MiddleRight);
            Rect track=new Rect(bag.x+44,bag.yMax-9,bag.width-56,4);
            Box(track,Edge,2);
            track.width*=g.LoadFraction;
            if(track.width>0)Box(track,LoadColor(percent),2);
            if(Hit(wallet)){OpenProgress();return;}
            if(Hit(bag))TogglePocket();

            float navH=55;
            var pause=new Rect(W-m-navH,m,navH,navH);
            var mapBtn=new Rect(pause.x-111,m,103,navH);
            if(Button(pause,"","pause"))Show("pause");
            if(Button(mapBtn,"Карта","map",false,true,16))Show("map");
            if(g.CanBuyPlot(g.NextPlot))Box(new Rect(mapBtn.xMax-9,mapBtn.y-1,10,10),Gold,5);
            var cup=new Rect(mapBtn.x-(W>=1160?197:63),m,55,navH);
            if(Button(cup,"",TrophyIcon)){OpenAwards();return;}
            if(UnseenAwards)Box(new Rect(cup.xMax-9,cup.y-1,10,10),Gold,5);
            if(W>=1160)
            {
                var clock=new Rect(mapBtn.x-134,m,126,navH);
                Card(clock,Panel,12);
                Icon(SkyIcon,clock.x+11,clock.center.y-13,26);
                Text(new Rect(clock.x+46,m+3,78,23),"День "+g.day,14,Faint);
                Text(new Rect(clock.x+46,m+23,78,27),ClockText,18,Cream,true);
                if(Hit(clock))Show("camp");
            }

            CampStatus();
            float goalW=Min(348,W-524);
            var goal=new Rect(Clamp(W/2-goalW/2,bag.xMax+10,mapBtn.x-goalW-9),
                m,goalW,h);
            Card(goal,Panel,14);
            var objective=Goal();
            bool camp=objective.action=="camp"||objective.action=="food";
            bool light=objective.action=="lights"||objective.action=="torch";
            bool delivery=objective.action=="truck"||objective.action=="watchTruck";
            Icon(delivery?"truck":light?"torch":camp?s.satiety<=25&&!g.Night?"food":"bed":"disk",goal.x+11,goal.center.y-16,32);
            Text(new Rect(goal.x+53,goal.y+3,goalW-60,25),delivery?"Поставки":light?"Ночное освещение":camp?"Отдых и еда":objective.action=="land"?PlotTitle:s.found?"8 000 BTC  /  Найдены":"Поиск диска  /  8 000 BTC",14,Mint);
            Text(new Rect(goal.x+50,goal.y+23,goalW-88,33),objective.title,FitTitle(objective.title,goalW-88,goalW<280?13:17),Cream,true);
            Icon("arrow",goal.xMax-31,goal.center.y-10,20,.85f);
            if(Hit(goal))GoalClick(objective.action);
        }

        Color DeliveryColor=>s.hasTrip?Mint:s.deliveryPaused?Gold:g.waiting?Rose:Cream;
        string DeliveryStatus(bool small)
        {
            if(s.hasTrip)return g.Tipped?(small?"ОК":"Выгружено"):(small?"Едет":"В пути");
            if(s.deliveryPaused)return "Пауза";
            if(g.waiting)return small?"Ждёт":"Нет места";
            return CeilToInt(s.arrival-s.time)+" с";
        }

        void Dock()
        {
            DrawQuickBar();
            if(panel!="")return;
            if(Slim)
            {
                if(mobile)Sticks();
                FieldAction();
                return;
            }
            float m=18,h=66,y=H-m-h;
            var tool=QuickBar;
            float shopW=153;
            var shop=new Rect(W-m-shopW,y,shopW,h);
            var freight=new Rect(shop.x-(178),y,168,h);
            if(Button(shop,"Магазин","shop",true,true,18)){category=0;Show("shop");}
            if(W>=1030&&Button(new Rect(shop.x,y-51,shopW,42),"Улучшения  U","upgrade",false,true,14))Show("upgrades");
            Card(freight,s.hasTrip?Green:Panel,13);
            Icon("truck",freight.x+10,freight.center.y-15,30);
            Text(new Rect(freight.x+46,y+3,freight.width-50,h*.44f),"Поставки",16,Cream);
            Text(new Rect(freight.x+46,y+h*.43f,freight.width-49,h*.5f),DeliveryStatus(false),18,DeliveryColor,true);
            if(Hit(freight))Show("truck");

            if(HasBelt&&!view.ShowingDelivery&&!pocketOpen)BeltButton(m);
            string action=Interaction();
            if(action!=""&&!view.ShowingDelivery)
            {
                float aw=Min(282,freight.x-tool.xMax-24);
                float x=Clamp(W/2-aw/2,tool.xMax+10,freight.x-10-aw);
                var rect=new Rect(x,y,aw,h);
                string caption=g.AtGrocer?"Продуктовый":action=="Участки"?Game.PlotName(Game.PlotAt(p.x,p.z)):CanUnload?"Разгрузить · "+Cash(SaleValue):ShowItem?sizes[nearby.kind].name:AtBin&&HasCargo?"Приёмка":
                    g.AtBed?"Кровать":AtComputer?"Вагончик":AtTruck?"У ворот":s.held!=0?sizes[g.held.kind].name:"";
                Card(rect,Mint,14);
                var keycap=new Rect(rect.x+12,rect.center.y-17,34,34);
                Box(keycap,Ink,8);Center(keycap,"E",18,Cream);
                rect.xMin+=44;
                Center(new Rect(rect.x,rect.y+3,rect.width,25),caption,15,Ink,false);
                Center(new Rect(rect.x,rect.y+25,rect.width,32),action,17,Ink);
                rect.xMin-=44;
                if(Hit(rect))Interact();
            }
        }
        void Hint()
        {
            if(view.ShowingDelivery||pocketOpen||Time.unscaledTime<toolNameUntil)return;
            string hint=FieldHint();
            if(string.IsNullOrEmpty(hint))return;
            float w=Min(W-24,Min(Slim?358:W<1110?534:720,Max(188,hint.Length*(Slim?7:8.35f)+36)));
            float h=Slim?(hint.Length>45?43:33):38;
            float y=Slim?(compact?104:55):H-136;
            var r=new Rect((W-w)/2,y,w,h);
            Card(r,Panel,12);
            Text(new Rect(r.x+10,r.y,w-20,h),hint,Slim?14:w<560&&hint.Length>56?14:16,Cream,false,TextAnchor.MiddleCenter,true);
        }
        void OnGUI()
        {
            if(view==null||Event.current.type==EventType.Layout)return;
            Layout();
            if(label==null) label=new GUIStyle(GUIStyle.none){clipping=TextClipping.Clip,richText=false};
            var old=GUI.matrix;
            var matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            matrix.m03=uiArea.x;
            matrix.m13=Screen.height-uiArea.yMax;
            GUI.matrix=matrix;
            if(Paint)controls.Clear();
            if(panel=="progress")ProgressPanel();
            else if(panel=="unit")UnitControls();
            else if(panel=="worksite")WorkSiteMap();
            else if(panel=="victory")Victory();
            else if(panel=="monitor")FleetMonitor();
            else if(panel==""&&view.WatchingBike)
            {
                // Keep the rider and storefront clear while the camera is away.
                FoodStatus();
                if(NavIcon(0,"pause"))Show("pause");
            }
            else if(panel=="")
            {
                if(hoverUnit!=null&&Paint)UnitTag(hoverUnit);
                Labels();
                if(panel=="")Header();
                if(panel=="")Dock();
                if(panel==""&&!pocketOpen&&!view.ShowingDelivery)PowerMeter();
                if(panel==""){if(pocketOpen)Pocket();else if(!RestReceipt()&&!LevelToast()&&!AwardChip(true)&&!FoodStatus()&&!AwardChip(false))Hint();}
                if(panel==""&&!pocketOpen&&!view.ShowingDelivery)SaleSigns();
            }
            else if(panel=="achievements")AwardPanel();
            else if(panel=="place")Placement();
            else if(panel=="reach")ArmPreview();
            else if(panel=="shop")Shop();
            else Modal();
            GUI.matrix=old;
        }
    }
}
