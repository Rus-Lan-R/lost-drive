using UnityEngine;
using static UnityEngine.Mathf;

namespace LostDrive
{
    // North access lane. Sample a fixed curve by distance so the feet and rims
    // never speed up through a bend and a saved rider resumes on the same spot.
    public static class CourierRoute
    {
        public const float Outbound=8.5f, Greeting=3.4f, Return=7.6f, End=Outbound+Greeting+Return;
        const int Resolution=60;
        static readonly Vector2[] nodes={
            new Vector2(3.6f,-21.23f),new Vector2(1.45f,-21.15f),new Vector2(-.91f,-20.45f),new Vector2(.3f,-18.65f),
            new Vector2(1.52f,-16.84f),new Vector2(3.6f,-15.55f),new Vector2(3.48f,-12.05f),
            new Vector2(3.39f,-9.42f),new Vector2(1.92f,-8.25f),new Vector2(1.8f,-5.25f),
            new Vector2(1.72f,-3.25f),new Vector2(1.56f,-1.83f),new Vector2(.7f,-.85f)
        };
        static readonly Vector2[] samples=new Vector2[1+Resolution*((nodes.Length-1)/3)];
        static readonly float[] metres=new float[samples.Length];
        public static float Length=>metres[metres.Length-1];
        static CourierRoute()
        {
            samples[0]=nodes[0];
            for(int i=1;i<samples.Length;i++)
            {
                int j=(i-1)/Resolution*3;
                float t=((i-1)%Resolution+1f)/Resolution, u=1-t;
                samples[i]=nodes[j]*(u*u*u)+nodes[j+1]*(3*u*u*t)+nodes[j+2]*(3*u*t*t)+nodes[j+3]*(t*t*t);
                metres[i]=metres[i-1]+Vector2.Distance(samples[i-1],samples[i]);
            }
        }
        public static Vector2 At(float distance)
        {
            int a=0,b=samples.Length-1;
            while(b-a>1)
            {
                int mid=(a+b)/2;
                if(metres[mid]<distance)a=mid;else b=mid;
            }
            return Vector2.Lerp(samples[a],samples[b],(distance-metres[a])/(metres[b]-metres[a]));
        }
        public static float StopAt(Game game)
        {
            for(int i=0;i<samples.Length;i+=2)
            {
                var q=samples[i];
                if(YardObstacles.Blocked(game,q.x,q.y,.61f)||game.ground.Get(q.x,q.y)>.52f)
                    return Max(0,metres[i]-1.15f);
            }
            return Length;
        }
        // Accelerate, cruise, then brake to zero at the handover.
        static float Progress(float t,out float velocity)
        {
            const float ramp=.17f;
            float x=Min(t,1-t);
            velocity=Clamp01(x/ramp)/(1-ramp);
            float d=(x<ramp?x*x/(2*ramp):x-ramp*.5f)/(1-ramp);
            return t>.5f?1-d:d;
        }
        public static Vector2 Pose(FoodTrip trip,out float yaw,out float travel,out float speed,out float greeting)
        {
            float clock=trip.elapsed;
            bool returning=clock>=Outbound+Greeting;
            float duration=returning?Return:Outbound;
            float t=Clamp01((returning?clock-Outbound-Greeting:clock)/duration);
            float factor=Progress(t,out var v);
            float d=trip.stop*(returning?1-factor:factor);
            speed=v*trip.stop/duration;
            travel=returning?2*trip.stop-d:d;
            var front=At(d+.2f)-At(d-.2f);
            float turn=SmoothStep(0,1,(clock-Outbound-2.15f)/1.25f);
            yaw=Atan2(front.x,-front.y)*Rad2Deg+180*turn;
            greeting=clock>=Outbound&&clock<Outbound+2.15f?(clock-Outbound)/2.15f:0;
            return At(d);
        }
    }
}
