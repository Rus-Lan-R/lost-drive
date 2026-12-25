using UnityEngine;
using static UnityEngine.Mathf;
using static LostDrive.Catalog;

namespace LostDrive
{
    public sealed partial class LostDriveApp
    {
        Vector3 Pivot => planned.At(g.ground.Get(planned.x,planned.z)+PlanHeight);

        // Only show the future building when the player came from its shop card.
        // The outline is advisory. A valid belt can still be installed here.
        void MarkBuildingSite(string id,Color tint)
        {
            var at=spots[id];
            var (w,d)=Conveyor.SiteExtents(id);
            void EdgeDots(float x,float z,float dx,float dz)
            {
                int count=Max(2,CeilToInt((Abs(dx)+Abs(dz))*H/(22*view.cam.orthographicSize)));
                for(int i=0;i<count;i++)
                {
                    float u=x+dx*i/count,v=z+dz*i/count;
                    var pt=Project(new Vector3(u,g.ground.Get(u,v)+.06f,-v));
                    float r=i==0?5:3;
                    Box(new Rect(pt.x-r-1,pt.y-r-1,r*2+2,r*2+2),Ink,2);
                    Box(new Rect(pt.x-r,pt.y-r,r*2,r*2),tint,1);
                }
            }
            EdgeDots(at.x-w,at.z-d,2*w,0);
            EdgeDots(at.x+w,at.z-d,0,2*d);
            EdgeDots(at.x+w,at.z+d,-2*w,0);
            EdgeDots(at.x-w,at.z+d,0,-2*d);
        }

        float PointerAngle(Vector2 pointer)
        {
            var ray=view.cam.ScreenPointToRay(pointer);
            Vector3 centre=Pivot;
            var d=ray.GetPoint((centre.y-ray.origin.y)/ray.direction.y)-centre;
            return Atan2(-d.z,d.x)*Rad2Deg;
        }

        // An off-axis grip keeps both end sockets available for selection.
        Rect SpinHandle()
        {
            float a=Conveyor.Degrees(plannedTurns)*Deg2Rad;
            var centre=Pivot;
            var side=new Vector3(Cos(a),0,-Sin(a));
            float distance=Max(1.8f,2*view.cam.orthographicSize*76/H);
            Vector2 at=Project(centre+side*distance);
            if (at.y<PlacementPan.Top+25 || at.y>H-PlacementPan.Bottom-25 || at.x<25 || at.x>W-25)
                at=Project(centre-side*distance);
            return new Rect(at.x-23,at.y-23,46,46);
        }

        void DrawGrip()
        {
            if (!Paint || movingPlan && !spinning && planDragged || confirmRemoval) return;
            var handle=SpinHandle();
            var from=Project(Pivot);
            var to=handle.center;
            if (to.y<PlacementPan.Top+20 || to.y>H-PlacementPan.Bottom-20 || to.x<20 || to.x>W-20) return;
            bool hot=movingPlan && spinning || !mobile && handle.Contains(Event.current.mousePosition);
            for(int i=2;i<7;i++)
            {
                var at=Vector2.Lerp(from,to,i*.11f);
                Box(new Rect(at.x-2,at.y-2,4,4),Cream,2);
            }
            Card(Inset(handle,2),hot?Mint:Gold,21);
            Box(Inset(handle,5),Ink,18);
            Icon("turnRight",to.x-13,to.y-13,26);
        }

        void EditorTools(float x,float w,bool narrow)
        {
            float top=146;
            if (armTools && !confirmRemoval)
            {
                ArmControls(x,w-53,narrow);
                if (Button(new Rect(x+w-46,top+7,46,45),"","close"))armTools=false;
                return;
            }
            Card(new Rect(x,top,w,59),Panel,14);
            if (confirmRemoval)
            {
                string blocked=Conveyor.RemoveProblem(g,editing);
                string title=blocked??"Снять секцию №"+(editing+1)+"?";
                float buttons=blocked!=null?80:narrow?153:194;
                float labelW=w-buttons-20;
                Text(new Rect(x+11,top+3,labelW,28),title,FitTitle(title,labelW,16),blocked==null?Cream:Rose,true);
                string hint=blocked??"Можно поставить бесплатно";
                Text(new Rect(x+11,top+28,labelW,24),blocked==null?hint:"Выйди из редактора ленты",FitTitle(hint,labelW,14),Faint);
                var back=new Rect(x+w-buttons,top+7,blocked!=null?71:buttons*.44f,44);
                if(Button(back,"Назад",null,false,true,14))confirmRemoval=false;
                if(blocked==null && Button(new Rect(back.xMax+5,back.y,x+w-back.xMax-13,44),"Снять",null,true,true,14, cue:null))
                    RemoveSelected();
                return;
            }

            float gap=narrow?4:6, y=top+7, at=x+7;
            float remove=narrow?63:86;
            float bw=(w-14-4*gap-44-remove)/3;
            for (int i=0;i<3;i++)
            {
                string name=i==0?"Секция":i==1?(narrow?"Линия":"Вся линия"):"Змейка";
                var r=new Rect(at,y,bw,44);
                if (Button(r,name,null,(int)editMode==i,true,FitTitle(name,bw-6,15))) SetMode((EditMode)i);
                at+=bw+gap;
            }
            if (Button(new Rect(at,y,44,44),"","arm"))armTools=true;
            at+=44+gap;
            var take=new Rect(at,y,remove,44);
            if (Paint) trimButton=take;
            Card(take,gesture==BeltGesture.Trim?Rgb(0x80423c):Rgb(0x543333),10);
            Center(take,"Снять",narrow?13:15,Rose);
            if (gesture==BeltGesture.Trim || AtRest && Conveyor.CanTrim(g,editing)) return;
            if(Hit(take)){confirmRemoval=true;movingPlan=false;sounds.Play("click");}
        }

        string SpareLabel(int price,int stock) => price!=0 ? Cash(price) : "Запас ×"+stock;
    }
}
