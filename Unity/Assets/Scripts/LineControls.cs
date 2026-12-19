using UnityEngine;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class LostDriveApp
    {
        bool lineOverview, pickingSpan, stepAside;
        int spanStart=-1, spanEnd=-1;
        bool LineMode => editMode==EditMode.Line && shape!=null;
        string HeightScope => (spanEnd<0 ? "Высота всей линии" : "Высота участка №"+(spanStart+1)+" — №"+(spanEnd+1))+
            "  ·  Секций "+shape.SpanCount;

        void ResetSpan()
        {
            pickingSpan=false;
            spanStart=spanEnd=-1;
            shape?.ClearSpan();
        }

        void SetLineHeight(bool raised)
        {
            movingPlan=spinning=false;
            shape.SetRaised(raised);
            plannedRaised=shape.parts[editing].raised;
            FocusPlan();
        }

        void LineChoices(Rect pick,Rect zoom,bool narrow)
        {
            if (Button(pick,spanEnd<0?(language==0?"Участок":"Выбрать участок"):"Все секции",null,spanEnd>=0,!pickBelt,narrow?13:15))
            {
                bool choose=spanEnd<0;
                ResetSpan();
                if (!choose) return;
                movingPlan=spinning=armTools=confirmRemoval=false;
                lineOverview=pickingSpan=true;
                FocusPlan();
            }
            if (Button(zoom,lineOverview?"Крупнее":"Обзор",null,false,!pickBelt,narrow?13:15))
            {
                lineOverview=!lineOverview;
                FocusPlan();
            }
        }

        void LineHeightButtons(Rect area,bool narrow)
        {
            float gap=narrow?4:7;
            area.width=(area.width-gap)/2;
            if (Button(area,narrow?"Вниз":"Опустить",null,false,!pickBelt&&!shape.AllLowered,narrow?13:15))
                SetLineHeight(false);
            area.x+=area.width+gap;
            if (Button(area,narrow?"Вверх":"Поднять",null,false,!pickBelt&&!shape.AllRaised,narrow?13:15))
                SetLineHeight(true);
        }

        Vector2 LineBadge(BeltSection part) =>
            Project(part.At(g.ground.Get(part.x,part.z)+1f+(part.raised?Conveyor.Lift:0)));

        // The centre badge remains a usable target even if the whole deck
        // projects to only a few pixels on a phone. Prefer the nearest one.
        int LineHit(Vector2 pixel)
        {
            Vector2 ui=UiPoint(pixel);
            float best=mobile?23*23:16*16;
            int hit=-1;
            for(int i=0;i<shape.parts.Length;i++)
            {
                var part=shape.parts[i];
                if(part==null)continue;
                float d=(LineBadge(part)-ui).sqrMagnitude;
                if(d>=best)continue;
                hit=i;
                best=d;
            }
            if(hit>=0)return hit;
            hit=SectionUnderPointer(pixel,true);
            return hit>=0 && shape.parts[hit]!=null ? hit : -1;
        }

        void PickSpanEnd()
        {
            if(Input.touchCount>1)return;
            Vector2 pointer;
            if(Input.touchCount==1)
            {
                Touch t=Input.GetTouch(0);
                if(t.phase!=TouchPhase.Began)return;
                pointer=t.position;
            }
            else
            {
                if(!Input.GetMouseButtonDown(0))return;
                pointer=Input.mousePosition;
            }
            var ui=UiPoint(pointer);
            if(ui.y<PlacementPan.Top || ui.y>H-PlacementPan.Bottom)return;
            int i=LineHit(pointer);
            if(i<0)return;
            if(spanStart<0)spanStart=i;
            else if(shape.SelectSpan(spanStart,i))
            {
                spanEnd=i;
                pickingSpan=false;
            }
            sounds.Play("click");
        }

        void SpanPrompt(float x,float w,bool narrow)
        {
            Card(new Rect(x,12,w,77),Panel,15);
            string heading=spanStart<0?"Выбери начало участка":"Выбери конец участка";
            string hint=spanStart<0?"Нажми на номер секции":"Начало на секции №"+(spanStart+1);
            Center(new Rect(x+5,17,w-10,34),heading,narrow?18:20,Cream);
            Center(new Rect(x+5,50,w-10,26),hint,15,Mint,false);
            var r=new Rect(W/2-74,H-76,148,48);
            if(Button(r,"Отмена"))ResetSpan();
        }

        void MarkLine()
        {
            if(!Paint || movingPlan && planDragged || (!lineOverview && spanEnd<0))return;
            float pitch=H*4/(2*view.cam.orthographicSize);
            for(int i=0;i<shape.parts.Length;i++)
            {
                var part=shape.parts[i];
                if(part==null)continue;
                var at=LineBadge(part);
                if(at.x<0||at.x>W||at.y<PlacementPan.Top||at.y>H-PlacementPan.Bottom)continue;
                bool end=i==spanStart||i==spanEnd;
                bool pivot=!pickingSpan&&spanEnd<0&&i==editing;
                bool chosen=spanEnd>=0&&shape.InSpan(i);
                Color accent=end||pivot?Gold:chosen?Mint:spanEnd>=0?Faint:Cream;
                float width=Min(i>=99?36:29,pitch-3);
                if(width<(i>=99?28:20) && !end && !pivot)
                {
                    float d=Clamp(pitch*.56f,5,13);
                    Box(new Rect(at.x-d/2,at.y-d/2,d,d),accent,d/2);
                    continue;
                }
                width=Max(width,22);
                var r=new Rect(at.x-width/2,at.y-12,width,24);
                Box(r,end||pivot||chosen?accent:Ink,8);
                Center(r,(i+1).ToString(),width<25?12:14,end||pivot||chosen?Ink:accent);
            }
        }
    }
}
