using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace LostDrive
{
    // Only the rider's pose and clock are saved. Rebuild the remaining route
    // from that pose after a reload, a change of destination or a blocked lane.
    public sealed class CourierRoute
    {
        public const float Outbound=8.5f, Greeting=3.4f, Return=7.6f, End=Outbound+Greeting+Return;
        const float Radius=.5f, Reach=1.65f;
        const int Left=-46, Bottom=24, Width=93;
        int top;
        int[] parent;
        float[] cost;
        readonly SortedSet<(float priority,int cell)> open=new SortedSet<(float,int)>();
        readonly List<Vector2> path=new List<Vector2>();
        Vector2 target;
        bool planned, outbound;

        Vector2 Point(int cell)=>new Vector2(Left+cell%Width,top+cell/Width);

        static bool Clear(Game g,Vector2 from,Vector2 to,bool checkSlope)
        {
            int n=Max(1,CeilToInt(Vector2.Distance(from,to)/.38f));
            float a=checkSlope?g.ground.Get(from.x,from.y):0, b=checkSlope?g.ground.Get(to.x,to.y):0;
            for(int i=1;i<=n;i++)
            {
                float u=(float)i/n;
                var q=Vector2.Lerp(from,to,u);
                if(YardObstacles.Blocked(g,q.x,q.y,Radius))return false;
                if(checkSlope && g.ground.Get(q.x,q.y)>Lerp(a,b,u)+.45f)return false;
            }
            return true;
        }

        // Search the one-metre grid only when a direct ride would cross a
        // structure or heap. Prefer bare road, but allow climbing to a dig site.
        void Plan(Game g,Vector2 from,Vector2 goal,bool delivering)
        {
            path.Clear();
            planned=true;
            outbound=delivering;
            target=goal;
            if(Clear(g,from,goal,true))path.Add(goal);
            else
            {
                open.Clear();
                // Buying a new stretch of land can move the fence between
                // the outward leg and the ride back to the grocery store.
                if(parent==null || top!=g.North)
                {
                    top=g.North;
                    parent=new int[Width*(Bottom-top+1)];
                    cost=new float[parent.Length];
                }
                else System.Array.Clear(parent,0,parent.Length);
                int start=(RoundToInt(from.y)-top)*Width+RoundToInt(from.x)-Left;
                int best=start;
                float nearest=Vector2.Distance(from,goal);
                open.Add((0,start));
                parent[start]=-1;
                cost[start]=0;
                while(open.Count>0)
                {
                    var node=open.Min;
                    open.Remove(node);
                    int current=node.cell;
                    var at=current==start?from:Point(current);
                    float d=Vector2.Distance(at,goal);
                    if(d<nearest){best=current;nearest=d;}
                    if(d<=(delivering?Reach:.01f))break;

                    void Visit(int next)
                    {
                        if(parent[next]==-1)return;
                        var q=Point(next);
                        float price=cost[current]+1+Min(4,2*g.ground.Get(q.x,q.y));
                        if(parent[next]!=0 && price>=cost[next])return;
                        if(!Clear(g,at,q,false))return;
                        float estimate=Abs(q.x-goal.x)+Abs(q.y-goal.y);
                        if(parent[next]!=0)open.Remove((cost[next]+estimate,next));
                        parent[next]=current+1;
                        cost[next]=price;
                        open.Add((price+estimate,next));
                    }
                    if(current%Width>0)Visit(current-1);
                    if(current%Width<Width-1)Visit(current+1);
                    if(current>=Width)Visit(current-Width);
                    if(current<parent.Length-Width)Visit(current+Width);
                }
                // Store the corners in reverse so reaching one is a cheap pop.
                for(int cell=best;cell!=start;cell=parent[cell]-1)
                {
                    var q=Point(cell);
                    if(path.Count>=2 && Clear(g,q,path[path.Count-2],true))path.RemoveAt(path.Count-1);
                    path.Add(q);
                }
                while(path.Count>=2 && Clear(g,from,path[path.Count-2],true))path.RemoveAt(path.Count-1);
            }
            if(delivering && path.Count>0)
            {
                var last=path.Count>1?path[1]:from;
                if(Clear(g,last,goal,false))
                    path[0]=Vector2.MoveTowards(goal,last,Reach);
            }
        }

        static float Progress(float t)
        {
            const float ramp=.17f;
            t=Clamp01(t);
            float x=Min(t,1-t);
            float d=(x<ramp?x*x/(2*ramp):x-ramp*.5f)/(1-ramp);
            return t>.5f?1-d:d;
        }

        internal void Ride(Game g,Pos destination,float before,float now,float duration,bool delivering)
        {
            var trip=g.s.foodTrip;
            var at=new Vector2(Clamp(trip.bike.x,Left,Left+Width-1),Clamp(trip.bike.z,g.North,Bottom));
            var goal=new Vector2(Clamp(destination.x,Left,Left+Width-1),Clamp(destination.z,g.North,Bottom));
            // A distant player can run several metres without changing the
            // next corner. Tighten the tracking radius for the actual handoff.
            float tolerance=Clamp((duration-now)*.6f,.45f,3);
            if(!planned || outbound!=delivering || (goal-target).sqrMagnitude>tolerance*tolerance ||
                path.Count>0 && !Clear(g,at,Vector2.MoveTowards(at,path[path.Count-1],1),false))
                Plan(g,at,goal,delivering);

            // Spread a new detour over the remaining time. Never move the
            // beginning of an already travelled route when the player walks.
            float remaining=0;
            for(int i=path.Count-1;i>=0;i--)
                remaining+=Vector2.Distance(i==path.Count-1?at:path[i+1],path[i]);
            float a=Progress(before/duration), b=Progress(now/duration);
            float step=b>=1?remaining:remaining*(b-a)/(1-a);
            trip.speed=b>=1 || now<=before?0:step/(now-before);
            trip.distance+=step;
            if(!delivering && before==0)trip.yaw+=180;
            float heading=trip.yaw;
            while(step>0 && path.Count>0)
            {
                int i=path.Count-1;
                var delta=path[i]-at;
                float span=delta.magnitude;
                if(span>.001f)heading=Atan2(delta.x,-delta.y)*Rad2Deg;
                if(step<span){at+=delta*(step/span);break;}
                at=path[i];
                step-=span;
                path.RemoveAt(i);
            }
            trip.yaw=MoveTowardsAngle(trip.yaw,heading,360*(now-before));
            trip.bike.x=at.x;
            trip.bike.z=at.y;
        }
    }
}
