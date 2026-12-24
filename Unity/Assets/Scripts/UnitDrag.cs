using UnityEngine;
using static UnityEngine.Mathf;
using static LostDrive.Catalog;

namespace LostDrive
{
    public sealed partial class YardView
    {
        // The machine still works at its real site. Offset its rendered
        // hierarchy only after animation, including any cargo it picked up.
        Transform liftedActor;
        Vector3 livePosition,liftOffset;

        public void LiftUnit(string id)
        {
            liftedActor=UnitActor(id);
            var pos=g.UnitPosition(id);
            livePosition=liftedActor.position;
            liftOffset=livePosition-pos.At(g.ground.Get(pos.x,pos.z));
        }

        public void PreviewDrop(Pos at)
        {
            livePosition=liftedActor.position;
            liftedActor.position=at.At(g.ground.Get(at.x,at.z))+liftOffset;
        }

        public void RestoreUnit()
        {
            if(liftedActor)liftedActor.position=livePosition;
            liftedActor=null;
        }
    }

    public sealed partial class LostDriveApp
    {
        enum GrabPhase { None, Pressed, Moving }
        GrabPhase grab;
        Vector2 unitGrabOffset;
        bool canDrop;
        string dropHint;

        void PressUnit(string id,Vector2 ui,int finger)
        {
            OpenUnit(id);
            if(id=="arm")return; // Attached to a belt. Its section handles placement.
            grab=GrabPhase.Pressed;
            unitFinger=finger;
            unitPress=ui;
            // Keep the same spot on the machine under the pointer. A flying
            // drone can be several metres above its terrain contact.
            unitGrabOffset=GroundPin(g.UnitPosition(id))-ui;
        }

        void ResetGrab()
        {
            if(grab==GrabPhase.Moving)
            {
                view.RestoreUnit();
                if(panel=="unit")SelectZone(unit);
            }
            grab=GrabPhase.None;
        }

        void TrackGrab()
        {
            if(unitFinger<0)
            {
                if(Input.touchCount>0 || Input.GetMouseButtonDown(1)) { CloseUnit();return; }
                bool up=Input.GetMouseButtonUp(0);
                if(!up && !Input.GetMouseButton(0)) { ResetGrab();return; }
                MoveGrab(UiPoint(Input.mousePosition),up);
                return;
            }
            if(Input.touchCount!=1){CloseUnit();return;}
            var t=Input.GetTouch(0);
            if(t.fingerId!=unitFinger || t.phase==TouchPhase.Canceled){CloseUnit();return;}
            MoveGrab(UiPoint(t.position),t.phase==TouchPhase.Ended);
        }

        void MoveGrab(Vector2 ui,bool released)
        {
            if(grab==GrabPhase.Pressed)
            {
                if((ui-unitPress).sqrMagnitude<=(unitFinger<0?25:100))
                {
                    if(released)grab=GrabPhase.None;
                    return;
                }
                grab=GrabPhase.Moving;
                view.LiftUnit(unit);
            }

            if(!released)
                view.PanPlacement(PlacementPan.Edge(ui,W,H,0,0),Time.unscaledDeltaTime);
            Vector2 ground=ui+unitGrabOffset;
            nextSite=view.Point(new Vector2(ground.x,H-ground.y)*scale);
            view.PreviewDrop(nextSite);
            routeEnd=unit=="digbot"?g.DropPile(nextSite):unit=="stacker"?g.StackerDock(nextSite):null;
            bool inside=ui.x>=0 && ui.x<=W && ui.y>=0 && ui.y<=H;
            bool clear=inside && g.CanWorkAt(nextSite);
            canDrop=clear && (unit!="digbot" && unit!="stacker" || routeEnd!=null);
            dropHint=inside && !g.OwnsLand(nextSite)?"Сначала купи участок на карте":
                !clear?"Здесь нельзя поставить робота":
                !canDrop?unit=="stacker"?"Нужен проезд к ленте":"Нет места для кучи":
                unit=="drone" && s.drone.Loaded?"Сменит зону после доставки":
                unit=="sortbot"?"Выбери место для трёх куч":
                unit=="digbot"||unit=="piler"?"Отпусти · метка показывает кучу":"Отпусти, чтобы поставить";
            if(!released)return;

            // Direct release confirms the move. Do not change the saved order
            // on a blocked drop, a canceled touch, focus loss or Escape.
            bool moved=canDrop && g.DropUnit(unit,nextSite,nextSize);
            Show("");
            if(moved)Save();
            view.Frame(0);
            if(!moved)Notify(canDrop?"Не удалось переставить робота":dropHint,null,null);
            else if(unit=="drone" && s.drone.Loaded)Notify("Дрон сменит зону после доставки",null,null);
            else if(Stopped(unit))Notify("Позиция сохранена · робот выключен",null,null);
        }

        void GrabGuide(Color tint)
        {
            if(!Paint)return;
            Color color=canDrop?tint:Rose;
            SiteMarker(color,nextSite,routeEnd,true,canDrop);
            string hint=ZoneExtent(unit,nextSize)+"  ·  "+dropHint;
            float w=Min(386,W-24);
            var r=new Rect((W-w)/2,GroundPin(nextSite).y<H*.4f?H-58:12,w,45);
            Card(r,Panel,14);
            Icon(unit,r.x+10,r.y+8,28);
            Text(new Rect(r.x+46,r.y,w-52,r.height),hint,FitTitle(hint,w-52,16),canDrop?Cream:Rose,true);
        }
    }
}
