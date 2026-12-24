using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace LostDrive
{
    // The cab follows the path tangent. The front, rear and tipper all share one
    // distance clock so a saved delivery can resume in the middle of any manoeuvre.
    public static class TruckRoute
    {
        public struct Pose
        {
            public float x, z, yaw, travel, steer, tip;
            public bool visible, empty;
        }

        // The second coordinate is yard Z, increasing towards the player.
        readonly struct Bend
        {
            readonly Vector2 a,b,c,d;
            public Bend(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
            {
                this.a=a; this.b=b; this.c=c; this.d=d;
            }
            public Bend Reversed()=>new Bend(d,c,b,a);
            public Vector2 At(float t)
            {
                float u=1-t;
                return a*(u*u*u)+b*(3*t*u*u)+c*(3*t*t*u)+d*(t*t*t);
            }
            public Vector2 Heading(float t)
            {
                float u=1-t;
                return (b-a)*(u*u)+(c-b)*(2*u*t)+(d-c)*(t*t);
            }
            public float Steering(float t)
            {
                Vector2 v=3*Heading(t), w=6*((c-2*b+a)*(1-t)+(d-2*c+b)*t);
                float curvature=(v.y*w.x-v.x*w.y)/Max(.0001f,v.sqrMagnitude*v.magnitude);
                return Clamp(Atan(3.2f*curvature),-.77f,.77f);
            }
        }

        sealed class Leg
        {
            const int Steps=192;
            readonly Bend[] bends;
            readonly float[] distance;
            public readonly float duration, length;
            public Leg(float seconds, params Bend[] bends)
            {
                this.bends=bends;
                distance=new float[1+Steps*bends.Length];
                Vector2 previous=bends[0].At(0);
                int n=0;
                // Cache arc length once. Uniform increments of a Bézier parameter
                // would make the truck speed up or slow down in the bends.
                foreach(var bend in bends)
                {
                    for(int i=1;i<=Steps;i++)
                    {
                        Vector2 v=bend.At((float)i/Steps);
                        length+=Vector2.Distance(previous,v);
                        distance[++n]=length;
                        previous=v;
                    }
                }
                duration=seconds>0?seconds:Max(2,length/6.5f);
            }
            public Pose Drive(float seconds, float start, bool reverse=false)
            {
                // Trapezoidal velocity, including a complete stop before switching gears.
                const float ramp=.24f;
                float s=Clamp01(seconds/duration), t=Min(s,1-s);
                float u=(t<ramp?t*t/(2*ramp):t-.5f*ramp)/(1-ramp);
                float d=length*(s>.5f?1-u:u);
                int lo=0,hi=distance.Length-1;
                while(hi-lo>1)
                {
                    int mid=(lo+hi)/2;
                    if(distance[mid]<d)lo=mid;else hi=mid;
                }
                Bend b=bends[lo/Steps];
                float f=(lo%Steps+(d-distance[lo])/(distance[hi]-distance[lo]))/Steps;
                Vector2 p=b.At(f);
                float sign=reverse?-1:1;
                Vector2 v=sign*b.Heading(f);
                return new Pose {
                    x=p.x,z=p.y,yaw=Atan2(v.x,v.y),travel=start+sign*d,
                    steer=sign*b.Steering(f)*Min(1,t*10),visible=true
                };
            }
            public bool Contains(Vector2 point,float radius)
            {
                // Swept rectangle including mirrors and the bumper overhang.
                foreach(var b in bends)
                {
                    for(int i=0;i<=Steps;i+=Steps/32)
                    {
                        float t=(float)i/Steps;
                        Vector2 rel=point-b.At(t);
                        if(rel.sqrMagnitude>(3.4f+radius)*(3.4f+radius))continue;
                        Vector2 fwd=b.Heading(t).normalized;
                        if(Abs(Vector2.Dot(rel,fwd))<3+radius&&Abs(rel.x*fwd.y-rel.y*fwd.x)<1.45f+radius)
                            return true;
                    }
                }
                return false;
            }
        }

        static Vector2 V(float x,float z)=>new Vector2(x,z);
        static Vector2 Yard(Pos pos)=>V(pos.x,pos.z);
        static readonly Vector2 gate=Yard(Catalog.gate), street=V(-43.5f,29f), entry=gate+V(-3,.85f);
        static readonly Vector2 approach=gate+V(-2.1f,.25f), brake=gate+V(-1.1f,-.05f), start=gate+V(2.75f,.125f);
        static readonly Vector2 main=V(.9f,5.15f), far=V(.6f,5.7f);
        // The tail is 2.8 m from the centre. Allow room for the stream of scrap
        // falling from the raised bed and keep the rear wheels on bare ground.
        static readonly Vector2 southAxis=V(.44f,.898f).normalized, westAxis=V(-.15f,.989f).normalized;
        static readonly Vector2 south=Yard(Catalog.pads[0])-southAxis*3.9f;
        static readonly Vector2 west=Yard(Catalog.pads[1])-westAxis*3.9f;
        static readonly Vector2 east=Yard(Catalog.pads[2])-Vector2.right*3.9f;
        public const float ApproachTime=5.9f;
        static readonly Leg arrival=new Leg(ApproachTime,
            new Bend(street,V(-33.5f,22.33f),V(-17f,10.8f),entry),
            new Bend(entry,approach,brake,gate));
        static readonly Bend exitRoad=new Bend(entry,V(-17,10.8f),V(-33.5f,22.33f),street);
        static readonly Bend southRoad=new Bend(V(-17.5f,19.6f),V(-24.5f,19.6f),V(-26,17.33f),street);
        static readonly Leg[] forward={
            new Leg(2.05f,new Bend(gate,start,V(-1.6f,5.85f),main)),
            null,
            new Leg(2.05f,new Bend(gate,start,V(-2.2f,5.7f),far))
        };
        static readonly Leg[] reverse={
            new Leg(2.15f,new Bend(main,V(-2.09f,5.987f),south-2.52f*southAxis,south)),
            new Leg(2.95f,
                new Bend(gate,brake,approach,entry),
                new Bend(entry,V(-12.5f,7.8f),west-2.3f*westAxis,west)),
            new Leg(5.4f,
                new Bend(far,V(-2.54f,5.7f),V(-5.1f,8.2f),V(-5.1f,11.45f)),
                new Bend(V(-5.1f,11.45f),V(-5.1f,15.68f),V(-2.25f,19),east))
        };
        static readonly Leg[] exit={
            new Leg(7.8f,
                new Bend(south,south-5.5f*southAxis,V(-6.2f,3.6f),entry),exitRoad),
            new Leg(7.6f,
                new Bend(west,west-2.4f*westAxis,V(-16.7f,7.2f),V(-18.32f,10.03f)),
                new Bend(V(-18.32f,10.03f),V(-19.5f,12.09f),V(-21.25f,14.17f),V(-23.5f,15.67f)),
                new Bend(V(-23.5f,15.67f),V(-30.5f,20.34f),V(-36.5f,24.34f),street)),
            new Leg(7.65f,
                new Bend(east,V(-4,19),V(-11,19.6f),V(-17.5f,19.6f)),southRoad)
        };

        const float Shift=.2f, Raise=1f, Lower=1.23f;
        static readonly Vector2 westAisle=V(-19.5f,8), eastAisle=V(3.6f,5.2f);
        internal static bool TurningRoom(Pos at)
        {
            var goal=Yard(at);
            return goal.x< -21 ? goal.y<=13 && Vector2.Distance(goal,westAisle)>=10 :
                Vector2.Distance(goal,eastAisle)>=8;
        }

        // A field truck follows one of the two aisles around the buildings,
        // backs to the saved point and leaves by the same side of the yard.
        // Recreate the arc-length tables only on first use (including reload).
        internal sealed class Route
        {
            readonly Leg approachLeg, backing, departure;
            float BackTime=>approachLeg==null?0:approachLeg.duration+Shift;
            internal float DropTime=>BackTime+backing.duration+Raise;
            internal float EndTime=>DropTime+Lower+departure.duration;

            internal Route(int pad)
            {
                approachLeg=forward[pad];
                backing=reverse[pad];
                departure=exit[pad];
            }

            internal Route(Pos site)
            {
                var goal=Yard(site);
                // Long reverse turns from the west gate swing outside the
                // fence. Use the central aisle for every northern extension.
                bool extension=goal.y<Game.OriginalNorth;
                bool westSide=!extension && goal.x< -21;
                var aisle=westSide?westAisle:eastAisle;
                var along=westSide?Vector2.left:goal.y>aisle.y?Vector2.up:Vector2.down;
                var turn=westSide?aisle:aisle-along*4;
                if(!westSide)
                    approachLeg=new Leg(0,new Bend(gate,start,turn+along*5.5f,turn));

                // Cross to the northwest only after passing the house.
                bool north=extension || !westSide && goal.x<5;
                var pivot=north?V(aisle.x,extension?-36:-14):aisle;
                var direction=(goal-pivot).normalized;
                var stop=goal-direction*3.9f;
                float d=Vector2.Distance(stop,north?pivot:turn);
                var back=new Bend(north?pivot:turn,(north?pivot:turn)+along*(d*.45f),stop-direction*(d*.4f),stop);
                var leave=stop-direction*Min(6,d*.45f);
                if(westSide)
                {
                    backing=new Leg(0,new Bend(gate,brake,approach,entry),
                        new Bend(entry,entry+V(-3,2),V(-17,8),turn),back);
                    departure=new Leg(0,new Bend(stop,leave,V(-20,13.33f),V(-26,17.33f)),
                        new Bend(V(-26,17.33f),V(-30.5f,20.33f),V(-36.5f,24.33f),street));
                }
                else
                {
                    var throughGate=new Bend(far,V(-4,5.7f),V(-9,5.32f),entry);
                    if(north)
                    {
                        backing=new Leg(0,new Bend(turn,turn+along*7,pivot-along*7,pivot),back);
                        var retrace=extension ? back.Reversed() : new Bend(stop,leave,pivot+along*Min(4,d*.4f),pivot);
                        departure=new Leg(0,retrace,
                            new Bend(pivot,V(3.6f,-5),V(6,5.7f),far),throughGate,exitRoad);
                    }
                    else
                    {
                        backing=new Leg(0,back);
                        var lane=V(5+Max(0,d-15)*.09f,5.7f);
                        departure=new Leg(0,new Bend(stop,leave,lane,far),throughGate,exitRoad);
                    }
                }
            }

            internal Pose Sample(float t)
            {
                if(t<BackTime)return approachLeg.Drive(t,0);
                float travel=approachLeg?.length??0, drop=DropTime;
                if(t<drop+Lower)
                {
                    Pose pose=backing.Drive(t-BackTime,travel,true);
                    pose.empty=t>=drop;
                    pose.tip=t<drop?SmoothStep(0,1,(t-drop+Raise)/Raise):SmoothStep(1,0,(t-drop-.19f)/(Lower-.19f));
                    return pose;
                }
                Pose leaving=departure.Drive(t-drop-Lower,travel-backing.length);
                leaving.empty=true;
                return leaving;
            }
        }

        static readonly Route[] bays={new Route(0),new Route(1),new Route(2)};
        static Route For(Trip trip)=>trip.pad>=0?bays[trip.pad]:trip.route??=new Route(trip.site);
        public static float DropTime(Trip trip)=>For(trip).DropTime;
        public static float EndTime(Trip trip)=>For(trip).EndTime;
        public static float DropTime(int pad)=>bays[pad].DropTime;
        public static float EndTime(int pad)=>bays[pad].EndTime;

        public static bool Reserved(Pos at,float margin=0)
        {
            Vector2 point=Yard(at);
            if(arrival.Contains(point,margin))return true;
            for(int i=0;i<forward.Length;i++)
                if((forward[i]?.Contains(point,margin)??false)||reverse[i].Contains(point,margin)||exit[i].Contains(point,margin))
                    return true;
            return false;
        }

        public static Pose Sample(Game game)
        {
            State s=game.s;
            if(!s.hasTrip)
            {
                float remaining=Max(0,s.arrival-s.time);
                if(remaining>arrival.duration)return default;
                return arrival.Drive(arrival.duration-remaining,-arrival.length);
            }
            return For(s.trip).Sample(s.trip.elapsed);
        }
    }
}
