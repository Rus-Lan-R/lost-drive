using UnityEngine;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class YardView
    {
        // Both frames belong to the deck mesh so preview, rotation and lighting
        // match the rails. Keep the centre clear for a worker towing a cart.
        void BridgeSupports(SectionView belt)
        {
            var along=belt.forward;
            var across=Vector3.Cross(along,Vector3.up);
            var steel=new Color32(61,90,101,255);
            var dark=new Color32(21,44,53,255);
            var mint=new Color32(97,255,212,255);

            // The head beam follows the underside of the sloped deck.
            void Beam(Vector3 basePoint,float w,float d,float front,float rear,Color32 color)
            {
                var x=across*w; var z=along*d;
                var a=basePoint-x-z; var b=basePoint+x-z;
                var c=basePoint+x+z; var e=basePoint-x+z;
                var f=a+Vector3.up*front; var h=b+Vector3.up*front;
                var j=c+Vector3.up*rear; var k=e+Vector3.up*rear;
                PanelFace(a,b,h,f,color); PanelFace(b,c,j,h,color);
                PanelFace(c,e,k,j,color); PanelFace(e,a,f,k,color);
                PanelFace(f,h,j,k,color);
            }

            for(int end=-1;end<=1;end+=2)
            {
                float at=end*1.36f;
                var frame=belt.center+along*at;
                float underside=belt.local&&end>0?1.04f:.29f;
                float front=belt.SupportHeight(at-.14f)-underside;
                float rear=belt.SupportHeight(at+.14f)-underside;
                frame.y=Min(front,rear)-.15f;
                Beam(frame,.695f,.14f,front-frame.y+.02f,rear-frame.y+.02f,steel);
                PanelFace(frame-across*.695f+along*.14f,frame+across*.695f+along*.14f,
                    frame+across*.695f-along*.14f,frame-across*.695f-along*.14f,dark);

                for(int edge=-1;edge<=1;edge+=2)
                {
                    var foot=frame+across*(edge*.54f);
                    foot.y=g.ground.Get(foot.x,-foot.z);
                    float post=frame.y-foot.y;
                    if(post<=0)continue;
                    Beam(foot-Vector3.up*.1f,.15f,.157f,.22f,.22f,steel);
                    Beam(foot+Vector3.up*.12f,.129f,.132f,.07f,.07f,Guard);
                    Beam(foot,.097f,.099f,post,post,FramePaint);
                    // Slanted safety bands wrap around the base of each leg.
                    var sleeve=foot+Vector3.up*.19f;
                    Beam(sleeve,.112f,.114f,.78f,.78f,dark);
                    for(int i=0;i<3;i++)
                    {
                        var stripe=sleeve+Vector3.up*(.035f+.225f*i);
                        var a=stripe-across*.115f-along*.117f;
                        var b=stripe+across*.115f-along*.117f+Vector3.up*.106f;
                        var c=stripe+across*.115f+along*.117f;
                        var d=stripe-across*.115f+along*.117f+Vector3.up*.106f;
                        var rise=Vector3.up*.105f;
                        Bar(a,b,rise,Guard); Bar(b,c,rise,Guard);
                        Bar(c,d,rise,Guard); Bar(d,a,rise,Guard);
                    }
                    var lamp=frame+across*(edge*.697f);
                    Bar(lamp-along*(edge*.09f)+Vector3.up*.034f,
                        lamp+along*(edge*.09f)+Vector3.up*.034f,Vector3.up*.074f,mint);
                }
            }

            // Inward chevrons distinguish the two approaches from belt flow.
            // Sample each corner instead of projecting a flat sign across dirt.
            for(int edge=-1;edge<=1;edge+=2)
            {
                Vector3 Mark(float x,float z,float lift)
                {
                    var p=belt.center+edge*(across*x+along*z);
                    p.y=g.ground.Get(p.x,-p.z)+lift;
                    return p;
                }
                void Chevron(float tip,float half,float thickness,float y,Color32 color)
                {
                    float back=tip+half*.56f;
                    var a=Mark(tip,0,y); var b=Mark(tip+thickness,0,y);
                    PanelFace(Mark(back,-half,y),Mark(back+thickness,-half,y),b,a,color);
                    PanelFace(a,b,Mark(back+thickness,half,y),Mark(back,half,y),color);
                }
                for(int i=0;i<2;i++)
                {
                    float tip=.88f+.34f*i;
                    Chevron(tip,.47f,.18f,.022f,dark);
                    Chevron(tip+.035f,.433f,.11f,.035f,mint);
                }
            }
        }
    }
}
