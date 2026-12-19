using UnityEngine;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class YardView
    {
        const float IntakeStart=.94f;

        // Replace the final metre of rubber with a recessed pair of rollers.
        // All surfaces share the deck mesh, including the placement preview.
        void LocalIntake(SectionView section)
        {
            var dir=section.forward;
            var side=Vector3.Cross(dir,Vector3.up);
            Vector3 At(float x,float y,float z)=>section.center+side*x+Vector3.up*y+dir*z;
            var dark=new Color32(22,48,58,255);
            var mint=new Color32(70,230,199,255);
            var steel=new Color32(166,188,190,255);
            const float rear=2, front=IntakeStart;

            // Tapered cabinet, kick plate and a recessed steel throat.
            void Shell(float bottom,float low,float top,float high,Color32 paint)
            {
                var a=At(-low,bottom,front); var b=At(low,bottom,front);
                var c=At(low,bottom,rear); var d=At(-low,bottom,rear);
                var e=At(-high,top,front); var f=At(high,top,front);
                var h=At(high,top,rear); var j=At(-high,top,rear);
                PanelFace(a,b,f,e,paint); PanelFace(b,c,h,f,paint);
                PanelFace(c,d,j,h,paint); PanelFace(d,a,e,j,paint);
            }
            Shell(-1.04f,.56f,-.76f,.56f,dark);
            Shell(-.76f,.56f,-.67f,.64f,FramePaint);
            Shell(-.67f,.64f,-.54f,.64f,Guard);
            Shell(-.54f,.64f,-.22f,.70f,FramePaint);
            PanelFace(At(-.7f,-.22f,front),At(.7f,-.22f,front),At(.7f,-.22f,rear),At(-.7f,-.22f,rear),dark);

            // The crowns sit just below the last tread. Alternate the two sets
            // of steel teeth so they interlock in the centre of the hopper.
            for(int row=0;row<2;row++)
            {
                float z=1.18f+row*.427f;
                for(int i=0;i<6;i++)
                {
                    float x=(i-3)*.16f;
                    var color=(i+row)%2==0?steel:Tread;
                    var a=At(x,-.215f,z-.2f);
                    var b=At(x,-.068f,z-.093f);
                    var c=At(x,-.068f,z+.093f);
                    var d=At(x,-.215f,z+.2f);
                    var span=side*.159f;
                    Bar(b,a,span,color); Bar(c,b,span,color); Bar(d,c,span,color);
                }
            }
            for(int s=-1;s<=1;s+=2)
            {
                // The near edge stays open for parcels sliding off the belt.
                float x=.7f*s, inside=.475f*s;
                void Wall(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 paint)
                {
                    if(s>0)PanelFace(a,b,c,d,paint);
                    else PanelFace(d,c,b,a,paint);
                }
                Wall(At(x,-.22f,front),At(x,-.22f,rear),At(x,.25f,rear),At(x,.07f,front),FramePaint);
                Wall(At(x,.07f,front),At(x,.25f,rear),At(inside,.25f,rear),At(inside,.07f,front),mint);
                Wall(At(inside,.07f,front),At(inside,.25f,rear),At(inside,-.22f,rear),At(inside,-.22f,front),dark);
                Wall(At(inside,-.22f,front),At(x,-.22f,front),At(x,.07f,front),At(inside,.07f,front),Guard);
                for(int k=0;k<3;k++)
                {
                    var a=At(.703f*s,-.16f,1.18f+.2f*k);
                    Wall(a,a+dir*.11f,a+dir*.19f+Vector3.up*.20f,a+dir*.08f+Vector3.up*.20f,dark);
                }
            }
            Bar(At(-.70f,.25f,rear),At(.70f,.25f,rear),Vector3.down*.47f,FramePaint);
            Bar(At(.48f,.25f,1.81f),At(-.48f,.25f,1.81f),Vector3.down*.47f,dark);
            Bar(At(-.48f,.25f,1.81f),At(.48f,.25f,1.81f),dir*.19f,Guard);
            IntakeCoin(At(0,.46f,1.92f),side,dir);
        }

        // An embossed two-sided pay marker is legible from either approach.
        void IntakeCoin(Vector3 center,Vector3 side,Vector3 dir)
        {
            var edge=new Color32(195,114,25,255);
            var ink=new Color32(140,70,19,255);
            var shine=new Color32(255,242,146,255);
            const int segments=12;
            var axis=dir*.066f;
            for(int s=-1;s<=1;s+=2)
            {
                var u=side*s;
                var face=center+axis*s;
                int hub=vertices.Count;
                vertices.Add(face); colors.Add(Guard);
                for(int i=0;i<segments;i++)
                {
                    float a=2*PI*i/segments,b=2*PI*(i+1)/segments;
                    var p=u*Sin(a)+Vector3.up*Cos(a);
                    var q=u*Sin(b)+Vector3.up*Cos(b);
                    if(s>0)Bar(center-axis+p*.31f,center-axis+q*.31f,axis*2,edge);
                    int n=vertices.Count;
                    PanelFace(face+p*.26f,face+p*.31f,face+q*.31f,face+q*.26f,shine);
                    Triangle(hub,n,n+3);
                }
                void Mark(float x,float y,float w,float h)
                {
                    var p=face+dir*(s*.006f)+u*x+Vector3.up*y;
                    var dx=u*(w*.5f); var dy=Vector3.up*(h*.5f);
                    PanelFace(p-dx-dy,p-dx+dy,p+dx+dy,p+dx-dy,ink);
                }
                for(int j=-1;j<=1;j++)Mark(0,j*.132f,.21f,.053f);
                Mark(-.079f,.066f,.052f,.083f);
                Mark(.079f,-.066f,.052f,.083f);
                Mark(0,0,.035f,.393f);
            }
        }
    }
}
