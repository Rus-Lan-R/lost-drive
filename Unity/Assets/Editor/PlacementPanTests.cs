using System;
using UnityEngine;

namespace LostDrive
{
    public static class PlacementPanTests
    {
        static void Check(bool ok, string reason)
        {
            if (!ok) throw new Exception("Placement camera: " + reason);
        }

        static void Viewport(float w, float h)
        {
            Vector2 Edge(float x, float y) => PlacementPan.Edge(new Vector2(x,y),w,h);
            float cx=w/2, cy=h/2;
            Check(Edge(cx,cy)==Vector2.zero, "centre must stay still");
            Check(Edge(4,cy)==Vector2.left && Edge(w-4,cy)==Vector2.right, "horizontal direction");
            Check(Edge(cx,208)==Vector2.up && Edge(cx,h-145)==Vector2.down, "vertical direction at panels");
            var corner=Edge(w,0);
            Check(corner.x>0 && corner.y>0 && corner.sqrMagnitude<=1.00001f, "diagonal speed");

            float speed=0;
            bool partial=false;
            for(float x=cx;x>=0;x-=2)
            {
                float next=-Edge(x,cy).x;
                Check(next>=speed && next<=1, "speed must increase toward edge");
                partial |= next>0 && next<1;
                speed=next;
            }
            Check(partial, "edge scroll must have a gradual start");
            float units = h/(2*Mathf.Max(7.7f,5.7f*h/w));
            foreach (float lift in new[]{0f,Conveyor.Lift})
            {
                float rise = units*(1+lift)*.73f;
                var focus = new Vector2(cx,cy+units*lift*.73f);
                Check(PlacementPan.DeckPoint(focus,w,h,units,rise)==focus, "grabbing a deck must not shift it");
                var top = PlacementPan.DeckPoint(new Vector2(-100,0),w,h,units,rise);
                var bottom = PlacementPan.DeckPoint(new Vector2(w+100,h),w,h,units,rise);
                Check(top.x>2*units && bottom.x<w-2*units, "both ends must stay visible");
                Check(top.y-rise>PlacementPan.Top+40 && bottom.y-rise<h-PlacementPan.Bottom-40, "deck behind panel");
            }
        }

        public static void Run()
        {
            Viewport(1920,880);
            Viewport(1350,620);
            Viewport(390,844);
            // A robot inspector occupies just one edge in landscape.
            foreach(bool above in new[]{true,false})
            {
                float top=above?158:0, bottom=above?0:160;
                Vector2 Pan(float y)=>PlacementPan.Edge(new Vector2(390,y),780,400,top,bottom);
                Check(Pan(top)==Vector2.up&&Pan(400-bottom)==Vector2.down,"robot inspector edges");
                Check(Pan((400+top-bottom)/2)==Vector2.zero,"robot inspector drift");
            }
            var inside=new Vector2(3,-12);
            Check(PlacementPan.Constrain(inside)==inside, "inside yard");
            Check(PlacementPan.Constrain(new Vector2(-90,-90))==new Vector2(-46,-50), "minimum bounds");
            Check(PlacementPan.Constrain(new Vector2(90,90))==new Vector2(46,24), "maximum bounds");
        }
    }
}
