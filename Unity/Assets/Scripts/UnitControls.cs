using UnityEngine;
using static UnityEngine.Mathf;
using static LostDrive.Catalog;

namespace LostDrive
{
    public sealed partial class LostDriveApp
    {
        string hoverUnit,pressedUnit;
        Vector2 unitPress;
        Rect hoverTag;
        int unitFinger;
        bool unitPlacing,unitDragging,unitCardAbove;

        string PickMachine(Vector2 pixel,bool touch)
        {
            if(view.WatchingBike||(!g.HasFleet&&!g.Has("arm")))return null;
            return view.PickUnit(pixel,(touch?11:2)*scale);
        }

        void OpenUnit(string id)
        {
            view.follow=view.watchBike=false;
            g.focus=view.selected=view.hovered=null;
            if(id=="arm")
            {
                int section=view.PickedArmSection;
                StartPlacement(section>=0 ? section : g.ArmSection);
                armTools=true;
                return;
            }
            Show("unit");
            SelectZone(id);
            unitPlacing=false;
            unitCardAbove=Project(view.UnitAnchor(id)).y>H-195;
        }

        void CloseUnit()
        {
            if(unitPlacing)
            {
                unitDragging=unitPlacing=false;
                SelectZone(unit);
                view.Frame(0);
                return;
            }
            Show("");
            view.Frame(0);
        }

        void UnitMap()
        {
            var draft=nextSite;
            int size=nextSize;
            OpenZones(unit);
            if(!unitPlacing)return;
            SetPreview(draft);
            nextSize=size;
        }

        bool ValidUnitSite => canReachBelt&&g.CanWorkAt(nextSite);

        void ApplyUnitSite()
        {
            if(!ValidUnitSite||!g.SetWorkSite(unit,nextSite,nextSize))return;
            Save();
            Show("");
            view.Frame(0);
            string status=Stopped(unit)?"Зона сохранена. Робот выключен":
                unit=="drone"&&s.drone.Loaded?"Дрон сменит зону после доставки":"Зона назначена";
            Notify(status,null,null);
        }

        Rect UnitCard
        {
            get
            {
                float w=Min(W-20,564),h=unitPlacing?140:128;
                return new Rect((W-w)/2,unitCardAbove?10:H-h-12,w,h);
            }
        }

        void UpdateUnitControls()
        {
            if(grab!=GrabPhase.None){TrackGrab();return;}
            if(Input.GetKeyDown(KeyCode.M)){UnitMap();return;}
            if(!unitPlacing&&Input.GetKeyDown(KeyCode.U)){Inspect(UpgradePath.ById[unit]);return;}
            if(unitPlacing&&Input.GetKeyDown(KeyCode.Return)){ApplyUnitSite();return;}
            if(Input.touchCount>1){unitDragging=false;return;}
            Vector2 pointer=Input.mousePosition;
            int finger=-1;
            bool down=Input.GetMouseButtonDown(0),held=Input.GetMouseButton(0);
            if(Input.touchCount==1)
            {
                var t=Input.GetTouch(0);
                pointer=t.position;
                finger=t.fingerId;
                down=t.phase==TouchPhase.Began;
                held=t.phase!=TouchPhase.Ended&&t.phase!=TouchPhase.Canceled;
            }
            var ui=UiPoint(pointer);
            if(down)
            {
                unitDragging=false;
                if(Inset(UnitCard,-5).Contains(ui))return;
                if(!unitPlacing)
                {
                    var other=hoverTag.Contains(ui)?unit:PickMachine(pointer,finger>=0);
                    if(other!=null){PressUnit(other,ui,finger);return;}
                }
                unitPlacing=unitDragging=true;
                unitFinger=finger;
                unitPress=ui;
                SetPreview(view.Point(pointer));
                return;
            }
            if(!held||finger!=unitFinger)unitDragging=false;
            if(!unitPlacing)return;
            var pan=new Vector2(Key(KeyCode.D,KeyCode.RightArrow)-Key(KeyCode.A,KeyCode.LeftArrow),
                                Key(KeyCode.W,KeyCode.UpArrow)-Key(KeyCode.S,KeyCode.DownArrow));
            bool drag=unitDragging&&(ui-unitPress).sqrMagnitude>25;
            float top=unitCardAbove?UnitCard.yMax+8:0,bottom=unitCardAbove?H:UnitCard.y-8;
            if(drag)pan+=PlacementPan.Edge(ui,W,H,top,H-bottom);
            view.PanPlacement(Vector2.ClampMagnitude(pan,1),Time.unscaledDeltaTime);
            if(!drag)return;
            // Keep the marker visible even when the finger moves over the card.
            var target=new Vector2(Clamp(ui.x,18,W-18),Clamp(ui.y,top+19,bottom-19));
            SetPreview(view.Point(new Vector2(target.x,H-target.y)*scale));
        }

        void UnitTag(string id)
        {
            var at=Project(view.UnitAnchor(id));
            string name=panel!="unit"?gear[id].name:
                roam||WholeYard(id,nextSize)?"Вся свалка":"Радиус "+ZoneExtent(id,nextSize);
            if(id=="arm" && g.ArmCount>1 && view.PickedArmSection>=0)
                name+=" №"+(g.ArmAt(view.PickedArmSection)+1);
            float width=48+name.Length*10;
            var tag=Centred(Clamp(at.x,width/2+5,W-width/2-5),Max(22,at.y-25),width,34);
            hoverTag=tag;
            Color tint=YardMap.ZoneColor(id);
            Card(tag,Panel,14);
            Icon(id,tag.x+8,tag.y+5,24);
            Center(new Rect(tag.x+34,tag.y,width-40,34),name,14,tint);
            Box(Centred(at.x,tag.yMax+6,8,8),tint,4);
        }

        Vector2 GroundPin(Pos pos)=>Project(pos.At(g.ground.Get(pos.x,pos.z)+.1f));

        void SiteMarker(Color tint,Pos site,Pos end,bool direct=false,bool valid=true)
        {
            var centre=unit=="digbot"&&!direct?end:site;
            if(centre!=null&&!WholeYard(unit,nextSize))ArmRadius(centre,g.ZoneRadius(unit,nextSize),tint);
            var a=GroundPin(site);
            if(unit=="sortbot"&&valid)
            {
                // Near a boundary the group can shift away from the pointer.
                // Keep the selected centre visible as well as the real piles.
                Box(Centred(a.x,a.y,12,12),Ink,6);
                Box(Centred(a.x,a.y,8,8),tint,4);
                float d=Clamp(1.5f*H/view.cam.orthographicSize,20,34);
                for(int i=0;i<3;i++)
                {
                    var point=GroundPin(Game.SortPile(site,i));
                    Box(Centred(point.x,point.y,d,d),YardMap.PileColor(i),d/2);
                    Box(Centred(point.x,point.y,d-5,d-5),Ink,d/2);
                    Icon(i==0?"can":i==1?"board":"iron",point.x-d*.34f,point.y-d*.34f,d*.68f);
                }
                return;
            }
            if(end!=null)
            {
                var b=GroundPin(end);
                int n=CeilToInt(Vector2.Distance(a,b)/13);
                for(int i=1;i<n;i++)
                {
                    var pt=Vector2.Lerp(a,b,i/(float)n);
                    Box(Centred(pt.x,pt.y,7,7),Ink,4);
                    Box(Centred(pt.x,pt.y,5,5),tint,3);
                }
                Box(Centred(b.x,b.y,24,24),Ink,12);
                Icon(unit=="stacker"?"conveyor":direct?"bag":unit,b.x-10,b.y-10,20);
            }
            if(direct)
            {
                Box(Centred(a.x,a.y,16,16),Ink,8);
                Box(Centred(a.x,a.y,11,11),tint,6);
                return;
            }
            Card(Centred(a.x,a.y,42,42),tint,21);
            Box(Centred(a.x,a.y,36,36),Ink,18);
            Icon(unit,a.x-14,a.y-14,28);
        }

        void UnitControls()
        {
            var r=UnitCard;
            Color tint=YardMap.ZoneColor(unit);
            if(grab==GrabPhase.Moving){GrabGuide(tint);return;}
            bool valid=!unitPlacing||ValidUnitSite;
            if(Paint)
            {
                if(unitPlacing)SiteMarker(valid?tint:Rose,nextSite,routeEnd,valid:valid);
                else
                {
                    if(unit=="digbot")SiteMarker(tint,s.digbot,g.WorkSite(unit),true);
                    else if(Game.IsHauler(unit))SiteMarker(tint,nextSite,null);
                    else if(!roam)ArmRadius(nextSite,g.ZoneRadius(unit,nextSize),tint);
                    UnitTag(unit);
                }
            }
            if(grab==GrabPhase.Pressed)return;
            Card(r,Panel,18);
            float x=r.x+11,y=r.y+9,w=r.width-22,right=x+w;
            if(unitPlacing)
            {
                string hint=!g.OwnsLand(nextSite)?"Сначала купи участок на карте":
                    !g.CanWorkAt(nextSite)?"Здесь нельзя поставить робота":
                    !canReachBelt?"Выбери точку ближе к ленте":
                    unit=="sortbot"?"Выбери место для трёх куч":
                    unit=="digbot"||unit=="piler"?"Нажми, где собрать кучу":"Нажми на землю или перетащи метку";
                Icon(unit,x,y,26);
                Text(new Rect(x+32,y,w-32,26),hint,FitTitle(hint,w-32,16),valid?Cream:Rose,true);
                y+=32;
                float third=(w-88)/3;
                Text(new Rect(x,y,70,39),"Радиус",15,Faint,true);
                for(int i=0;i<3;i++)
                {
                    var slot=new Rect(x+72+(third+8)*i,y,third,39);
                    Box(slot,nextSize==i?tint:Tile,10);
                    string extent=ZoneExtent(unit,i);
                    Center(slot,extent,FitTitle(extent,third-5,15),nextSize==i?Ink:Cream);
                    if(Hit(slot)){sounds.Play("click");nextSize=i;}
                }
                y+=46;
                float back=w*.31f;
                if(Button(new Rect(x,y,back,40),"Отмена")){CloseUnit();return;}
                if(Button(new Rect(x+back+8,y,48,40),"","map")){UnitMap();return;}
                if(Button(new Rect(x+back+64,y,w-back-64,40),"Применить",null,true,valid))
                    ApplyUnitSite();
                return;
            }

            bool slim=w<440,off=Stopped(unit);
            float d=slim?52:67,tx=x+d+8,sw=slim?49:115,tw=right-56-sw-tx;
            Box(new Rect(x,y,d,59),Color.Lerp(Tile,tint,.13f),12);
            ProductArt(unit,new Rect(x,y,d,59),1.09f);
            LevelBar(x+6,y+52,d-12,g.Level(unit));
            string name=gear[unit].name;
            Text(new Rect(tx,y,tw,29),name,FitTitle(name,tw-2,slim?17:20),tint,true);
            Icon("energy",tx-1,y+33,19);
            Text(new Rect(tx+19,y+28,47,28),CeilToInt(g.LevelOf(unit))+"%",14,Gold,true);
            string status=FleetStatus();
            Text(new Rect(tx+68,y+28,tw-68,28),status,FitTitle(status,tw-68,14),off?Faint:Mint,true);
            if(Button(new Rect(right-51-sw,y+6,sw,46),slim?"":off?"Включить":"Выключить",
                slim?(off?"play":"pause"):null,false,true,15))SwitchUnit();
            if(Button(new Rect(right-43,y+6,43,46),"","close")){CloseUnit();return;}
            y+=65;
            float col=(w-68)/3;
            if(Button(new Rect(x,y,col,41),"Позиция",null,true,true,slim?14:16))
            {
                if(unit=="digbot")SelectZone(unit);
                unitPlacing=true;
                roam=false;
                // Drones and haulers can be far from their assigned centre.
                var pin=GroundPin(nextSite);
                if(!new Rect(24,24,W-48,H-48).Contains(pin)||Inset(UnitCard,-24).Contains(pin))
                    view.Inspect(nextSite);
                return;
            }
            if(Button(new Rect(x+col+8,y,col+8,41),"Улучшения",slim?null:"upgrade",false,true,slim?14:16))
            {Inspect(UpgradePath.ById[unit]);return;}
            if(Button(new Rect(x+col*2+24,y,col-8,41),"Камера",null,false,true,slim?14:16))
            {WatchUnit(unit);return;}
            if(Button(new Rect(right-44,y,44,41),"","map"))UnitMap();
        }
    }
}
