using UnityEngine;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public static partial class Conveyor
    {
        // A side feeder uses the same transfer table and queue as a purchased
        // branch. Aim at the nearest reachable inlet in front of the arrows.
        // Parallel lines running alongside each other must stay separate.
        public static int MergeTarget(Game g,int outlet,Pos at,int turns,int preferred=-1)
        {
            Vector2 dir=Forward(turns),lip=Center(at)+Port*dir;
            int best=-1;
            float score=float.PositiveInfinity;
            for(int i=0,n=Count(g);i<n;i++)
            {
                if(i==outlet)continue;
                var offset=Input(g,i)-lip;
                float d=offset.sqrMagnitude;
                if(d>SectionReach*SectionReach)continue;
                float ahead=Vector2.Dot(dir,offset);
                float turn=Vector2.Dot(dir,Forward(Turns(g,i)));
                if(ahead<-.03f||turn<-.8f)continue;
                if(Abs(turn)>.8f && Abs(Vector2.Dot(Axis(turns),offset))>Max(.34f,ahead*.9f))continue;
                float cost=d+(i==preferred?0:.18f);
                if(cost>=score||!CanMerge(g,outlet,i))continue;
                best=i;
                score=cost;
            }
            return best;
        }

        public static Pos SnapOutlet(Game g,int index,Pos cursor,int turns,bool raised)
        {
            var front=Center(cursor)+Port*Forward(turns);
            float best=SnapRadius*SnapRadius;
            var result=cursor;
            for(int i=0,n=Count(g);i<n;i++)
            {
                if((Input(g,i)-front).sqrMagnitude>(SectionReach+SnapRadius)*(SectionReach+SnapRadius))continue;
                var candidate=OutletSeat(g,index,i,cursor,turns,raised,out _,false);
                if(candidate==null)continue;
                float d=(Center(candidate)-Center(cursor)).sqrMagnitude;
                if(d>=best)continue;
                best=d;
                result=candidate;
            }
            return result;
        }

        // Put the outlet flush against a selected inlet. A straight deck can
        // already occupy the approach, leaving a socket on either side.
        public static Pos OutletSeat(Game g,int outlet,int target,Pos near,int turns,bool raised,
                                    out int heading,bool rotate)
        {
            heading=turns;
            if(!CanMerge(g,outlet,target))return null;
            Vector2 inlet=Input(g,target),center=Center(near);
            int face=Turns(g,target);
            float best=float.PositiveInfinity;
            Pos result=null;
            for(int i=0;i<(rotate?6:1);i++)
            {
                int a=i==0?turns:TurnBy(face,i==1?0:i==2?2:i==3?-2:i==4?1:-1);
                var f=Forward(a);
                float dot=Vector2.Dot(f,Forward(face));
                if(dot<-.8f)continue;
                var offset=Abs(dot)<.01f ? -f*(HalfWidth+.17f) : JointGap(g,outlet,target,f);
                var seat=inlet-Port*f+offset;
                float cost=(seat-center).sqrMagnitude+(a==turns?0:1);
                if(cost>=best)continue;
                var pos=new Pos(seat.x,seat.y);
                if(Problem(g,pos,a,outlet,raised)!=null)continue;
                result=pos;
                best=cost;
                heading=a;
            }
            return result;
        }
    }

    public sealed partial class LostDriveApp
    {
        // The handle of a moving group need not be the outlet being edited.
        int pressedOutlet=-1;
        int outletIndex=-1,requestedBelt=-1;
        bool sellHere,pickBelt;
        string pickError;
        bool OutletTools=>outletIndex>=0;
        bool ChangeOutlet=>OutletTools&&reconnect!=-1;
        int OldOutlet=>BuyingLine?Conveyor.Local:Conveyor.Receiver(g,outletIndex);
        Pos OutletPoint=>(Pos)shape?.parts[outletIndex]??planned;
        int OutletTurns=>shape?.parts[outletIndex]?.turns??plannedTurns;
        bool OutletRaised=>shape?.parts[outletIndex]?.raised??plannedRaised;

        int OutletAt(Vector2 pixel)
        {
            if(!HasBelt||view.WatchingBike)return -1;
            Vector2 ui=UiPoint(pixel);
            for(int i=0;i<Sections;i++)
            {
                if(Conveyor.Receiver(g,i)!=Conveyor.Local)continue;
                var at=Conveyor.Position(g,i);
                var coin=Conveyor.End(at,Conveyor.Turns(g,i),true);
                if(!g.Lit(coin))continue;
                float y=g.ground.Get(at.x,at.z)+Conveyor.Elevation(g,i)+1.4f;
                float padding=Max(mobile?20:13,.33f*H/(2*view.cam.orthographicSize));
                if((Project(coin.At(y))-ui).sqrMagnitude<=padding*padding)return i;
            }
            if(HasCargo)return -1;
            int hit=SectionUnderPointer(pixel);
            return hit>=0&&g.Lit(Conveyor.Position(g,hit))?hit:-1;
        }

        void ResetOutlet()
        {
            outletIndex=requestedBelt=-1;
            pickBelt=sellHere=false;
            pickError=null;
        }

        void FindOutlet()
        {
            ResetOutlet();
            if(BuyingLine){outletIndex=editing;return;}
            if(Adding)return;
            int root=editing;
            if(shape!=null)
                while(Conveyor.Receiver(g,root)>=0)root=Conveyor.Receiver(g,root);
            if(Conveyor.HasOutlet(g,root))outletIndex=root;
        }

        void PreviewOutlet()
        {
            if(!OutletTools)return;
            int previous=OldOutlet;
            int next=previous;
            if(sellHere)next=Conveyor.Local;
            else if(requestedBelt>=0)next=requestedBelt;
            else if(SnapEnabled && (previous==Conveyor.Local||movingPlan) &&
                (shape==null || !Conveyor.SamePose(g,outletIndex,OutletPoint,OutletTurns,Conveyor.Raised(g,outletIndex))))
            {
                int match=Conveyor.MergeTarget(g,outletIndex,OutletPoint,OutletTurns,previous);
                if(match>=0)next=match;
            }
            reconnect=next==previous?-1:next;
        }

        void ToggleOutlet()
        {
            movingPlan=false;
            pickError=null;
            requestedBelt=-1;
            sellHere=Destination>=0;
            if(!sellHere)
            {
                requestedBelt=Conveyor.MergeTarget(g,outletIndex,OutletPoint,OutletTurns,OldOutlet);
                pickBelt=requestedBelt<0;
            }
            RefreshPlan();
        }

        void SetInletPicker(bool active)
        {
            movingPlan=spinning=false;
            pickError=null;
            pickBelt=active;
        }

        bool CanPickInlet(int target) => OutletTools ? Conveyor.CanMerge(g,outletIndex,target) :
            SectionInlets && Conveyor.CanDock(g,editing,target);

        void ChooseInlet(int target)
        {
            if(!CanPickInlet(target))
            {
                pickError=OutletTools?"Выбери секцию другой ветки":"Нажми на номер секции";
                return;
            }
            if(!OutletTools)
            {
                // Tapping a numbered intake is an explicit snap, even in free
                // mode. Keep the previous draft if the new entrance is blocked.
                if(!Conveyor.DockAtInlet(g,editing,target,planned,plannedRaised,out var at,out int heading))
                {
                    SetInletPicker(true);
                    pickError="Нет места у входа. Попробуй соседнюю секцию";
                    return;
                }
                SetInletPicker(false);
                if(Adding)receiver=target;
                reconnect=target==receiver ? -1 : target;
                planned=at;
                plannedTurns=heading;
                anchored=true;
                FocusPlan();
                return;
            }
            var origin=OutletPoint;
            if(!Conveyor.OutletLinked(outletIndex,origin,OutletTurns,Conveyor.Position(g,target),Conveyor.Turns(g,target)))
            {
                var seat=Conveyor.OutletSeat(g,outletIndex,target,origin,OutletTurns,OutletRaised,
                    out int turn,shape==null);
                if(seat==null){pickError="Нет места у входа. Попробуй соседнюю секцию";return;}
                if(shape!=null)
                {
                    planned=new Pos(planned.x+seat.x-origin.x,planned.z+seat.z-origin.z);
                    shape.Translate(planned);
                }
                else {planned=seat;plannedTurns=turn;}
            }
            SetInletPicker(false);
            requestedBelt=target;
            FocusPlan();
        }

        Vector2 PortBadge(int i)
        {
            Pos at=Conveyor.Position(g,i),port=Conveyor.End(at,Conveyor.Turns(g,i),false);
            return Project(port.At(g.ground.Get(at.x,at.z)+Conveyor.Elevation(g,i)+.98f));
        }

        void MarkInlets()
        {
            if(!Paint)return;
            for(int i=0;i<Sections;i++)
            {
                if(!CanPickInlet(i))continue;
                var xy=PortBadge(i);
                if(xy.x<10||xy.x>W-10||xy.y<10||xy.y>H-10)continue;
                var badge=Centred(xy.x,xy.y,38,31);
                Box(badge,i==Destination?Gold:Mint,14);
                Center(badge,(i+1).ToString(),15,Ink);
            }
        }

        int InletAt(Vector2 pixel)
        {
            Vector2 ui=UiPoint(pixel);
            int best=-1;
            float distance=22*22;
            for(int i=0;i<Sections;i++)
            {
                if(!CanPickInlet(i))continue;
                var xy=PortBadge(i);
                float d=(xy-ui).sqrMagnitude;
                if(d<distance){best=i;distance=d;}
            }
            // Outside the picker only the badge docks. Tapping the rest of
            // a deck still selects it for moving or editing.
            return best>=0 || !pickBelt ? best : SectionUnderPointer(pixel,true);
        }
    }
}
