using UnityEngine;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public static class LineOverviewTests
    {
        static void Check(bool ok, string reason)
        {
            if (!ok) throw new System.Exception("Line overview: " + reason);
        }

        static void Viewport(Ground ground, BeltSection[] parts, float yaw, float w, float h)
        {
            Check(LineOverview.TryFit(ground,parts,yaw,w,h,out var focus,out var size),"no frame");
            float scale = h/(2*size), a = yaw*Deg2Rad, pitch = LineOverview.Pitch*Deg2Rad;
            var right = new Vector3(Cos(a),0,-Sin(a));
            var forward = new Vector3(Sin(a)*Cos(pitch),-Sin(pitch),Cos(a)*Cos(pitch));
            var up = Vector3.Cross(forward,right);
            float left=w, top=h, lastX=0, lastY=0;
            foreach (var part in parts)
            {
                if (part==null) continue;
                float b = Conveyor.Degrees(part.turns)*Deg2Rad;
                var across = new Vector3(Cos(b),0,-Sin(b))*Conveyor.HalfWidth;
                var along = new Vector3(Sin(b),0,Cos(b))*Conveyor.HalfDepth;
                var feet = part.At(ground.Get(part.x,part.z));
                var rail = feet+Vector3.up*(1.2f+(part.raised ? Conveyor.Lift : 0));
                foreach (var center in new[]{feet,rail})
                for (int i=-1;i<=1;i+=2)
                for (int j=-1;j<=1;j+=2)
                {
                    var p = center+i*across+j*along-focus;
                    float x = w/2+Vector3.Dot(p,right)*scale, y = h/2-Vector3.Dot(p,up)*scale;
                    float d = 34+Vector3.Dot(p,forward);
                    Check(d>13 && d<60,"deck beyond picking range");
                    left=Min(left,x); lastX=Max(lastX,x);
                    top=Min(top,y); lastY=Max(lastY,y);
                }
            }
            Check(left>20 && lastX<w-20,"clipped ends");
            Check(top>PlacementPan.Top+20 && lastY<h-PlacementPan.Bottom-20,"under controls");
            Check(Abs(left+lastX-w)<.02f && Abs(top+lastY-h-PlacementPan.Top+PlacementPan.Bottom)<.02f,
                  "off centre");
            if (parts.Length>10)
                Check(Max((lastX-left)/w,(lastY-top)/(h-PlacementPan.Bottom-PlacementPan.Top))>.70f,
                      "too far out");
        }

        public static void Run()
        {
            var ground = new Ground(17);
            Check(!LineOverview.TryFit(ground,new BeltSection[2],0,390,844,out _,out _),"empty selection");
            Viewport(ground,new[]{new BeltSection{x=44,z=-47,raised=true,turns=3}},0,390,844);
            var line = new BeltSection[16];
            for (int i=1;i<=14;i++)
                line[i]=new BeltSection{x=4*i-30,z=-48,turns=2,raised=i==1 || i==8};
            foreach (float yaw in new[]{0f,38f,90f})
            {
                Viewport(ground,line,yaw,390,844);
                Viewport(ground,line,yaw,1350,620);
                Viewport(ground,line,yaw,1920,880);
            }
        }
    }
}
