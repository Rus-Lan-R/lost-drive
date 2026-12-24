using System.Collections.Generic;
using UnityEngine;
using static LostDrive.Catalog;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class LostDriveApp
    {
        // Fixed stakes just inside each parcel. On the main road the two
        // plots meet, so put their signs on opposite shoulders of the road.
        static readonly List<Pos>[] salePosts = BuildSalePosts();
        static List<Pos>[] BuildSalePosts()
        {
            var posts=new List<Pos>[Game.Plots];
            for(int id=1;id<Game.Plots;id++)
            {
                var sites=posts[id]=new List<Pos>();
                var r=Game.PlotBounds(id);
                void Across(float edge,float inset)
                {
                    float road=Ground.RoadCentre(edge+inset);
                    float start=road<r.xMin-3 || road>r.xMax+3 ? r.center.x :
                        Clamp(road+(r.center.x>0?3.15f:-3.15f),r.xMin+1,r.xMax-1);
                    for(float x=start;x<=r.xMax-1;x+=10)sites.Add(new Pos(x,edge+inset));
                    for(float x=start-10;x>=r.xMin+1;x-=10)sites.Add(new Pos(x,edge+inset));
                }
                if(r.yMax<24)Across(r.yMax,-.5f);
                if(r.yMin>Game.NorthLimit)Across(r.yMin,.5f);
                for(float z=r.yMax-5;z>r.yMin+2;z-=10)
                {
                    if(r.xMin>-46 && r.xMin!=0)sites.Add(new Pos(r.xMin+.5f,z));
                    if(r.xMax<46 && r.xMax!=0)sites.Add(new Pos(r.xMax-.5f,z));
                }
            }
            return posts;
        }

        // Reuse the last painted rectangles for mouse and touch events. Hit
        // registers them alongside other controls so a tap never starts a dig.
        readonly List<(int id,Rect face,float foot)> saleSigns = new();
        void SaleSigns()
        {
            if(Paint)
            {
                saleSigns.Clear();
                float w=Slim?94:110,h=Slim?48:56;
                float pixels=H/(2*view.cam.orthographicSize);
                float stem=Clamp(.54f*pixels,15,36);
                var head=Project(p.At(p.y+2.1f));
                float radius=Max(12,.54f*pixels);
                var player=new Rect(head.x-radius,head.y-6,2*radius,Project(p.At(p.y)).y-head.y+12);
                for(int id=1;id<g.VisiblePlots;id++)
                {
                    if(!g.PlotAvailable(id))continue;
                    float best=11*11;
                    Rect face=default;
                    foreach(var post in salePosts[id])
                    {
                        // Offer the next expansion at the fence. More distant
                        // bands have no terrain yet and stay on the map.
                        if(post.z<g.North-.5f)continue;
                        float dx=p.x-post.x,dz=p.z-post.z;
                        float distance=dx*dx+dz*dz;
                        if(distance>=best||!g.Lit(post))continue;
                        var foot=Project(post.At(g.ground.Get(post.x,post.z)));
                        var r=new Rect(Round(foot.x-w/2),Round(foot.y-h-stem),w,h);
                        if(r.Overlaps(player)||new Rect(r.center.x-6,r.yMax,12,stem).Overlaps(player))continue;
                        if(!SignFits(new Rect(r.x,r.y,w,h+stem)))continue;
                        best=distance;
                        face=r;
                    }
                    if(face.width>0)saleSigns.Add((id,face,face.yMax+stem));
                }
            }
            foreach(var sign in saleSigns)
            {
                if(Paint)PaintSign(sign.id,sign.face,sign.foot);
                if(!Hit(sign.face))continue;
                sounds.Play("click");
                OpenLand(sign.id);
                return;
            }
        }

        bool SignFits(Rect r)
        {
            if(r.x<6||r.xMax>W-6||r.y<(Slim?(compact?150:100):85)||r.yMax>H-(Slim?72:141)
                ||r.Overlaps(pointerLabel)||AwardCovers(r)||r.Overlaps(QuickBar))return false;
            if(Slim && (r.Overlaps(ActionArea)||r.Overlaps(DropArea)||r.Overlaps(WorkArea)||
                r.Overlaps(new Rect(StickCenter.x-50,StickCenter.y-50,100,100))))return false;
            if(hoverUnit!=null&&r.Overlaps(Inset(hoverTag,-5)))return false;
            foreach(var control in controls)if(r.Overlaps(Inset(control,-5)))return false;
            foreach(var sign in saleSigns)
                if(r.Overlaps(Inset(new Rect(sign.face.x,sign.face.y,sign.face.width,sign.foot-sign.face.y),-8)))return false;
            return true;
        }

        void PaintSign(int id,Rect r,float foot)
        {
            float x=r.center.x,stem=foot-r.yMax;
            bool over=!mobile&&r.Contains(Event.current.mousePosition);
            // Striped stake and riveted enamel plate match the survey tape.
            Box(new Rect(x-8,foot-3,21,6),Shadow,3);
            Box(new Rect(x-5,r.yMax-2,10,stem+2),Ink,1);
            Box(new Rect(x-5,foot-10,10,5),Gold,0);
            Box(new Rect(x-4,r.yMax,2,stem-1),Rgb(0xffffff,68),0);
            Card(Inset(r,-2),over?Cream:Ink,7);
            Box(r,Gold,5);
            float band=Slim?21:24;
            var plate=new Rect(r.x+2,r.y+band,r.width-4,r.height-band-2);
            Box(plate,over?Green:Ink,3);
            Center(new Rect(r.x,r.y,r.width,band),"Продаётся",Slim?13:15,Ink);
            Center(plate,Cash(g.PlotPrice(id)),Slim?16:19,Cream);
            Box(new Rect(plate.x+4,plate.center.y-2,4,4),Gold,2);
            Box(new Rect(plate.xMax-8,plate.center.y-2,4,4),Gold,2);
        }
    }
}
