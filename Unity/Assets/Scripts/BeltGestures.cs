using UnityEngine;
using static UnityEngine.Mathf;
using static LostDrive.Catalog;

namespace LostDrive
{
    public sealed partial class LostDriveApp
    {
        enum BeltGesture { None, Trim, Extend, Draw }
        BeltGesture gesture;
        Conveyor.Trims trims;
        Conveyor.Stroke stroke;
        Rect trimButton, extendButton;
        KeyCode trimKey;
        float repeatAt;
        int taken;
        string strokeError;

        bool AtRest => !Adding && shape==null && !pickBelt && !confirmRemoval &&
            !armTools && reconnect==-1 && Conveyor.SamePose(g,editing,planned,plannedTurns,plannedRaised);
        bool CanDraw => AtRest && Conveyor.Connected(g,editing);
        bool CanUndoTrim => AtRest && trims!=null && trims.CanRestore(g,editing);

        Rect PlusGrip
        {
            get
            {
                var at=PortBadge(editing);
                return Centred(at.x,at.y,48,48);
            }
        }

        void DrawPlus()
        {
            if (!Paint || movingPlan || gesture!=BeltGesture.None || !CanDraw) return;
            var r=PlusGrip;
            if (!InYard(r.center)) return;
            Card(Inset(r,3),Ink,21);
            Box(Inset(r,6),!mobile && r.Contains(Event.current.mousePosition) ? Cream : Mint,18);
            Box(Centred(r.center.x,r.center.y,20,4),Ink,2);
            Box(Centred(r.center.x,r.center.y,4,20),Ink,2);
        }

        bool InYard(Vector2 ui) => ui.x>=0 && ui.x<W && ui.y>=0 && ui.y<H &&
            (Abs(ui.x-W/2)>Min(W-22,560)/2 || ui.y>PlacementPan.Top && ui.y<H-PlacementPan.Bottom);

        void StartTrim(KeyCode key=KeyCode.None)
        {
            movingPlan=spinning=false;
            gesture=BeltGesture.Trim;
            trimKey=key;
            taken=0;
            repeatAt=Time.unscaledTime+.4f;
        }

        void TrimTip()
        {
            trims??=new Conveyor.Trims();
            if (!trims.Take(g,editing,out int next)) return;
            removedLink=null;
            taken++;
            SelectSection(next);
            sounds.Play("detach");
        }

        void UndoTrim()
        {
            if (!trims.Restore(g,editing,out int next)) return;
            SelectSection(next);
            sounds.Play("attach");
            Save();
        }

        bool BeginBeltGesture(Vector2 ui,int finger)
        {
            if (!AtRest) return false;
            planFinger=finger;
            if (trimButton.Contains(ui) && Conveyor.CanTrim(g,editing))
            {
                StartTrim();
                return true;
            }
            if (!CanDraw) return false;
            bool straight=extendButton.Contains(ui) && !Conveyor.HasFeeder(g,editing);
            if (!straight && !(InYard(ui) && PlusGrip.Contains(ui))) return false;
            gesture=straight ? BeltGesture.Extend : BeltGesture.Draw;
            stroke=new Conveyor.Stroke(g,editing);
            planPress=ui;
            planDragged=false;
            grabOffset=PortBadge(editing)-ui;
            if (straight)
            {
                repeatAt=Time.unscaledTime+.48f;
                GrowStraight();
            }
            return true;
        }

        void GrowStraight()
        {
            // Holding a free button must stop before the first paid section.
            if (s.spareBelts>0 && stroke.Count>=s.spareBelts) return;
            int before=stroke.Count;
            stroke.Straight();
            if (stroke.Count>before)
            {
                if (before>0) sounds.Play("ratchet");
                RenderStroke();
            }
        }

        void RenderStroke()
        {
            if (stroke.Count==0) { RefreshPlan(); return; }
            int index=Sections+stroke.Count-1;
            var tip=stroke.Parts[index];
            view.Plan(tip,true,tip.turns,index,editing,tip.raised,stroke.Parts);
            if (gesture==BeltGesture.Extend)
                view.Inspect(tip,elevation:tip.raised ? Conveyor.Lift : 0);
        }

        void DrawTo(Vector2 ui,bool released)
        {
            if ((ui-planPress).sqrMagnitude>=(planFinger<0 ? 25 : 100)) planDragged=true;
            if (!planDragged) return;
            if (!released)
                view.PanPlacement(PlacementPan.Edge(ui,W,H,0,86),Time.unscaledDeltaTime);
            // Project onto the intake plane, including raised bridges and a rotated camera.
            var ray=view.cam.ScreenPointToRay(ScreenPoint(ui+grabOffset));
            var target=ray.GetPoint((Pivot.y-ray.origin.y)/ray.direction.y);
            var before=stroke.Parts;
            stroke.Trace(new Pos(target.x,-target.z));
            if (before!=stroke.Parts)
            {
                if (!released) sounds.Play("ratchet");
                RenderStroke();
            }
        }

        // Only the original pointer's genuine release can buy a draft.
        void TrackBeltGesture()
        {
            if (gesture==BeltGesture.Trim && trimKey!=KeyCode.None)
            {
                // A click may select a different branch before the next repeat.
                if (Input.touchCount>0 || Input.GetMouseButtonDown(0)) { EndBeltGesture(false); return; }
                if (!Input.GetKey(trimKey)) { EndBeltGesture(Input.GetKeyUp(trimKey)); return; }
            }
            else
            {
                Vector2 pixel=Input.mousePosition;
                bool released=Input.GetMouseButtonUp(0);
                if (planFinger<0)
                {
                    if (Input.touchCount>0 || Input.GetMouseButtonDown(1) || !released && !Input.GetMouseButton(0))
                    { EndBeltGesture(false); return; }
                }
                else
                {
                    if (Input.touchCount!=1) { EndBeltGesture(false); return; }
                    var t=Input.GetTouch(0);
                    if (t.fingerId!=planFinger || t.phase==TouchPhase.Canceled) { EndBeltGesture(false); return; }
                    pixel=t.position;
                    released=t.phase==TouchPhase.Ended;
                }
                var ui=UiPoint(pixel);
                if (gesture==BeltGesture.Draw)
                {
                    if (ui.x<0 || ui.x>=W || ui.y<0 || ui.y>=H) { EndBeltGesture(false); return; }
                    DrawTo(ui,released);
                }
                else if (!(gesture==BeltGesture.Trim ? trimButton : extendButton).Contains(ui))
                { EndBeltGesture(false); return; }
                if (released) { EndBeltGesture(true); return; }
            }
            if (gesture==BeltGesture.Draw || Time.unscaledTime<repeatAt) return;
            repeatAt=Time.unscaledTime+.22f;
            if (gesture==BeltGesture.Trim) TrimTip();
            else if (stroke.Problem==null) GrowStraight();
        }

        void EndBeltGesture(bool apply)
        {
            var action=gesture;
            if (action==BeltGesture.None) return;
            gesture=BeltGesture.None;
            if (action==BeltGesture.Trim)
            {
                if (apply && taken==0) TrimTip();
                if (taken>0) Save();
                return;
            }
            var draft=stroke;
            stroke=null;
            // A tap on the handle still offers the fine angle and height tools.
            if (apply && action==BeltGesture.Draw && !planDragged) { NewSection(); return; }
            if (apply && draft.Apply())
            {
                placingFirst=false;
                trims=null;
                removedLink=null;
                SelectSection(Sections-1);
                Save();
                sounds.Play("attach");
                return;
            }
            if (panel=="place") FocusPlan();
            strokeError=apply ? draft.Problem : null;
        }

        void StrokeSummary(float x,float w,bool narrow)
        {
            float y=H-81;
            Card(new Rect(x,y,w,68),Panel,16);
            string amount=stroke.Count==0 ? SpareLabel(Conveyor.NextPrice(g),s.spareBelts) :
                "Секций "+stroke.Count+"  ·  "+(stroke.Price==0?"Из запаса":Cash(stroke.Price));
            Center(new Rect(x+6,y+4,w-12,30),amount,narrow?17:19,Mint);
            string tip=stroke.Problem??(stroke.Count>0?"Отпусти, чтобы поставить":"Тяни к краю для прокрутки");
            Center(new Rect(x+6,y+33,w-12,28),tip,FitTitle(tip,w-14,15),stroke.Problem!=null?Rose:Cream,false);
        }
    }
}
