using UnityEngine;
using static UnityEngine.Mathf;
using static LostDrive.Catalog;

namespace LostDrive
{
    public sealed partial class LostDriveApp
    {
        string zoneSource;
        Pos nextSite,byBelt,byPlayer,byPartner,routeEnd;
        int nextSize;
        bool roam,zoneSaved,canReachBelt;

        void OpenZones(string id)
        {
            if(id==null||!g.Has(id))return;
            zoneSource=panel;
            Show("worksite");
            byBelt=g.BeltSite();
            byPlayer=NearPlayer();
            SelectZone(id);
        }

        Pos NearPlayer()
        {
            if(g.CanWorkAt(p))return new Pos(p.x,p.z);
            for(int n=1;n<=6;n++)
            for(int i=0;i<12;i++)
            {
                var at=new Pos(p.x+n*.56f*Sin(i*PI/6),p.z+n*.56f*Cos(i*PI/6));
                if(g.CanWorkAt(at))return at;
            }
            return null;
        }

        void CloseZones()
        {
            if(zoneSource=="unit")OpenUnit(unit);
            else if(zoneSource=="map")Show("map");
            else if(zoneSource=="monitor")WatchUnit(unit);
            else OpenFleet();
        }

        void SelectZone(string id)
        {
            unit=id;
            byPartner=g.PartnerSite(id);
            var site=g.WorkSite(id);
            SetPreview(site??g.UnitPosition(id));
            nextSize=g.ZoneSize(id);
            roam=id=="robot"&&site==null;
        }

        void SetPreview(Pos at)
        {
            nextSite=new Pos(at.x,at.z);
            RefreshZoneRoute();
            zoneSaved=roam=false;
        }

        void RefreshZoneRoute()
        {
            routeEnd=unit=="stacker"?g.StackerDock(nextSite):unit=="digbot"?g.DigbotStation(nextSite):null;
            canReachBelt=unit!="stacker"||routeEnd!=null;
        }

        string ZoneHelp(bool valid)
        {
            if(zoneSaved)return Stopped(unit)?"Сохранено. Робот пока выключен.":"Зона сохранена. Можно выбрать другого робота.";
            if(roam)return "Собирает по всей свалке. Нажми на карту, чтобы ограничить зону.";
            if(!g.OwnsLand(nextSite))return "Сначала купи участок на карте";
            if(!valid)return "Место занято. Выбери свободную точку на карте.";
            if(!canReachBelt)return "До подключённой ленты нет проезда в пределах "+Game.Metres(g.StackerReach)+".";
            return unit switch {
                "digbot"=>"Укажи место для кучи. Круг показывает, откуда ковш берёт мусор.",
                "stacker"=>"Отметь кучу. Линия ведёт к доступному входу конвейера.",
                "drone"=>s.drone.Loaded?"Сначала доставит груз, потом полетит в новую зону.":"Забирает лом в круге и доставляет на ленту или в приёмку.",
                "radar"=>"Ищет закопанные диски и улики внутри круга.",
                "spider"=>"Бурит в круге. Мешки можно вывозить дроном.",
                "sortbot" or "piler"=>ToolGuide.Hint(unit,mobile),
                _=>"Собирает и продаёт мелкий лом внутри круга."
            };
        }

        void ZoneSelectors(Rect strip,int count)
        {
            float gap=count>6?4:6,span=(strip.width-gap*(count-1))/count;
            float x=strip.x;
            foreach(string id in machines)
            {
                if(!g.Has(id))continue;
                bool active=id==unit,withName=span>116;
                var tile=new Rect(x,strip.y,span,strip.height);
                Color tint=YardMap.ZoneColor(id);
                Box(tile,active?tint:Edge,12);
                Box(Inset(tile,active?2.5f:1),active?Color.Lerp(Panel,tint,.18f):Tile,10);
                float d=Min(Min(span-7,tile.height-7),48);
                float px=withName?tile.x+6:tile.center.x-d/2;
                Icon(id,px,tile.center.y-d/2,d);
                if(withName)
                {
                    string label=shortNames[System.Array.IndexOf(machines,id)];
                    float width=tile.xMax-px-d-7;
                    Text(new Rect(px+d+4,tile.y,width,tile.height),label,FitTitle(label,width,14),active?tint:Cream,true);
                }
                else Box(new Rect(tile.center.x-8,tile.yMax-4,16,3),tint,2);
                if(Hit(tile)&&!active){sounds.Play("click");SelectZone(id);}
                x+=span+gap;
            }
        }

        // A free-roaming collector has no fixed work circle. Compare assigned
        // radii, including the actual pivot of each excavator, not its pile.
        void Neighbours(Rect row)
        {
            Pos at=unit=="digbot"?routeEnd:nextSite;
            float radius=g.ZoneRadius(unit,nextSize);
            float size=Min(Min(32,row.height-6),(row.width-142)/(machines.Length-1)-5);
            float end=row.xMax-9;
            Box(row,Rgb(0x213b40),10);
            int count=0;
            for(int i=machines.Length-1;i>=0;i--)
            {
                var id=machines[i];
                if(id==unit||!g.Has(id)||WholeYard(id,g.ZoneSize(id)))continue;
                Pos center=id=="digbot"?g.UnitPosition(id):g.WorkSite(id);
                if(center==null||Pos.Dist(center,at)>radius+g.ZoneRadius(id,g.ZoneSize(id)))continue;
                end-=size;
                Icon(id,end,row.center.y-size/2,size);
                end-=5;
                count++;
            }
            if(count==0)Icon("check",end-22,row.center.y-11,22);
            string text=count>0?"Пересечение зон":"Без пересечений";
            float space=end-row.x-12;
            Text(new Rect(row.x+12,row.y,space,row.height),text,FitTitle(text,space,15),count>0?Cream:Mint,true);
        }

        void ZoneInfo(Rect r,bool valid)
        {
            if(!Paint)return;
            if(r.height>=164)
            {
                var card=new Rect(r.x,r.y+5,r.width,Min(94,r.height*.43f));
                Box(card,Rgb(0x1c363b),12);
                float d=card.height-8;
                ProductArt(unit,new Rect(card.x+4,card.y+4,d,d),1);
                float x=card.x+d+14,w=card.xMax-x-10;
                string status=FleetStatus();
                Text(new Rect(x,card.y,w-73,card.height*.51f),status,FitTitle(status,w-73,16),Stopped(unit)?Rose:Mint,true);
                Icon("energy",card.xMax-72,card.y+card.height*.255f-10,20);
                Text(new Rect(card.xMax-53,card.y,42,card.height*.51f),CeilToInt(g.LevelOf(unit))+"%",14,Gold,true,TextAnchor.MiddleRight);
                string stats=Stats();
                Text(new Rect(x,card.y+card.height*.47f,w,card.height*.45f),stats,FitTitle(stats,w,15),Faint);
                r.yMin=card.yMax+1;
            }
            if(valid&&canReachBelt&&!roam&&!WholeYard(unit,nextSize)&&r.height>=77)
            {
                float line=Clamp(r.height*.42f,32,46);
                Neighbours(new Rect(r.x,r.yMax-line-3,r.width,line));
                r.yMax-=line+4;
            }
            Text(r,ZoneHelp(valid),r.height<51?14:r.height<65?15:17,!valid||!canReachBelt?Rose:zoneSaved?Mint:Cream,false,TextAnchor.MiddleLeft,true);
        }

        void ZoneControls(Rect r,bool valid)
        {
            bool small=r.height<314;
            float button=small?40:46,gap=small?6:10;
            float footer=r.yMax-button;
            float quick=footer-gap-button;
            float choices=quick-gap-button;
            float sub=choices-(small?24:33);
            float infoTop=r.y+(small?30:43);
            float w=r.width;
            Color tint=YardMap.ZoneColor(unit);
            string name=gear[unit].name;
            float badge=86;
            Text(new Rect(r.x,r.y,w-badge,infoTop-r.y),name,FitTitle(name,w-badge,small?17:22),tint,true);
            Text(new Rect(r.xMax-badge,r.y,badge,infoTop-r.y),roam?"Везде":RoundToInt(Pos.Dist(p,nextSite))+" м от тебя",
                14,Faint,false,TextAnchor.MiddleRight);
            var info=new Rect(r.x,infoTop,w,sub-infoTop-1);
            ZoneInfo(info,valid);

            Text(new Rect(r.x,sub,w,choices-sub),unit=="digbot"?"Радиус копания":unit=="radar"?"Радиус сканирования":"Радиус работы",14,Faint,true);
            float third=(w-gap*2)/3;
            for(int i=0;i<3;i++)
            {
                var cell=new Rect(r.x+(third+gap)*i,choices,third,button);
                bool active=!roam&&nextSize==i;
                Box(cell,active?tint:Tile,10);
                string extent=ZoneExtent(unit,i);
                Center(cell,extent,FitTitle(extent,third-6,16),active?Ink:Cream);
                if(Hit(cell))
                {
                    sounds.Play("click");
                    if(roam||nextSize!=i)zoneSaved=false;
                    nextSize=i;roam=false;
                    return;
                }
            }

            bool useBelt=byBelt!=null&&(unit=="stacker"||unit=="digbot"||unit=="drone"||Game.IsHauler(unit));
            bool usePartner=byPartner!=null;
            int n=1+(useBelt?1:0)+(usePartner?1:0)+(unit=="robot"?1:0);
            float slot=(w-gap*(n-1))/n;
            int size=slot<112?13:15;
            float x=r.x;
            Rect Next()
            {
                var box=new Rect(x,quick,slot,button);
                x+=slot+gap;
                return box;
            }
            if(Button(Next(),"У меня",null,false,byPlayer!=null,size))SetPreview(byPlayer);
            if(useBelt&&Button(Next(),"К ленте",null,false,true,size))SetPreview(byBelt);
            if(usePartner)
            {
                string other=unit switch {
                    "stacker"=>"К ковшу","digbot" or "piler"=>"К укладчику",
                    "spider"=>g.Has("drone")?"К дрону":"К радару",_=>"К пауку"
                };
                if(Button(Next(),other,null,false,true,size))SetPreview(byPartner);
            }
            if(unit=="robot"&&Button(Next(),"Вся свалка",null,roam,true,size))
            {
                SetPreview(s.robot);
                roam=true;
            }

            float side=Max(97,w*.33f);
            if(Button(new Rect(r.x,footer,side,button),"Камера",null,false,true,15))
            {WatchUnit(unit);return;}
            var apply=new Rect(r.x+side+gap,footer,w-side-gap,button);
            if(zoneSaved)
            {
                if(Button(apply,"В игру","check",true))Show("");
            }
            else if(Button(apply,roam?"Снять границы":"Назначить зону",null,true,valid&&canReachBelt,16)&&
                g.SetWorkSite(unit,roam?null:nextSite,nextSize))
            {
                zoneSaved=true;
                view.Frame(0);
                Save();
            }
        }

        void WorkSiteMap()
        {
            bool wide=W>=755,low=H<510;
            float pad=low?11:wide?18:12,gap=low?9:wide?15:10;
            float height=Min(H-(low?12:24),wide?607:770),w=Min(W-(wide?26:16),wide?1004:508);
            var frame=Centred(W/2,H/2,w,height);
            Box(new Rect(0,0,W,H),Rgb(0x06161b,183),0);
            Card(frame,Edge,21);
            Box(Inset(frame,2),Panel,19);
            float header=low?48:wide?68:55;
            float x=frame.x+pad,y=frame.y+header;
            float inner=w-2*pad,h=height-pad-header;
            Icon("map",x,frame.y+header*.5f-14,28);
            Text(new Rect(x+36,frame.y,inner-88,header),"Зоны роботов",wide&&!low?27:21,Cream,true);
            if(wide&&!low)Text(new Rect(x+273,frame.y,inner-333,header),"Выбери робота и нажми на карту",17,Faint);
            if(Button(new Rect(frame.xMax-pad-39,frame.y+header*.5f-19,39,38),"","close")){CloseZones();return;}

            float tabs=low?45:Min(61,h*.096f);
            float ratio=yardMap.Aspect();
            int count=0;
            foreach(string id in machines)if(g.Has(id))count++;
            // Leave room for 40-pixel targets when the complete fleet is owned.
            float mapLimit=Min(inner*.574f,inner-gap-(44*count-4));
            float mw=wide?Min(mapLimit,h*ratio):Min(inner,(h-tabs-2*gap-269)*ratio);
            float mh=mw/ratio;
            var map=new Rect(wide?x:x+(inner-mw)/2,wide?y+(h-mh)/2:y+tabs+gap,mw,mh);
            float right=wide?map.xMax+gap:x;
            var strip=new Rect(right,y,x+inner-right,tabs);
            ZoneSelectors(strip,count);
            float bottom=wide?strip.yMax+gap:map.yMax+gap;
            bool valid=roam||g.CanWorkAt(nextSite);
            Box(Inset(map,-3),Edge,4);
            Pos point=yardMap.Draw(map,body,valid:valid&&canReachBelt,site:nextSite,unit:unit,
                zoneSize:roam||WholeYard(unit,nextSize)?-1:nextSize,routeEnd:routeEnd);
            if(point!=null){SetPreview(point);return;}
            ZoneControls(new Rect(right,bottom,strip.width,y+h-bottom),valid);
        }
    }
}
