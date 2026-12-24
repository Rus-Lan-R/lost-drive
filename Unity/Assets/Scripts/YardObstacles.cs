using UnityEngine;
using static LostDrive.Catalog;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public static class YardObstacles
    {
        // Push along the normal only. A disc against a box gives flat sides,
        // rounded corners and (for a zero-depth box) a capsule along a fence.
        readonly struct Box
        {
            readonly float x,z,w,d,c,s;
            readonly string upgrade;
            public Box(float x,float z,float w,float d,float degrees=0,string upgrade=null)
            {
                this.x=x; this.z=z; this.w=w; this.d=d; this.upgrade=upgrade;
                c=Cos(degrees*Deg2Rad); s=Sin(degrees*Deg2Rad);
            }
            public Box(Pos at,float w,float d,float degrees=0):this(at.x,at.z,w,d,degrees){}
            public Box(string id,float w,float d):this(spots[id].x,spots[id].z,w,d,0,id){}

            public bool Push(Game g,ref Vector2 pos,float radius,float opening=0)
            {
                float dx=pos.x-x, dz=pos.y-z;
                if(Abs(dx)>w+d+radius || Abs(dz)>w+d+radius || (upgrade!=null&&!g.Has(upgrade)))return false;
                float u=dx*c+dz*s, v=dz*c-dx*s;
                // For the bridge, project against the nearer of two end
                // frames in the same local space as a rotated ground belt.
                float depth=d;
                if(opening>0)
                {
                    depth=(d-opening)*.5f;
                    v+=v<0?d-depth:depth-d;
                }
                float a=u-Clamp(u,-w,w), b=v-Clamp(v,-depth,depth);
                float length=Sqrt(a*a+b*b);
                if(length>=radius-.00001f)return false;
                if(length>.00001f)
                {
                    float scale=(radius-length)/length;
                    a*=scale; b*=scale;
                }
                else if(w-Abs(u)<depth-Abs(v)){a=(u<0?-1:1)*(w+radius)-u;b=0;}
                else {a=0;b=(v<0?-1:1)*(depth+radius)-v;}
                pos.x+=a*c-b*s;
                pos.y+=a*s+b*c;
                return true;
            }
        }

        static readonly Box[] yard={
            new Box(trailer,3,1.58f,-7),new Box(pc,1,.45f,-7),new Box(bin,1.4f,1.12f,-26),
            new Box(Game.Bed,1.06f,.48f),new Box("sorter",1,.95f),new Box("crusher",1,.95f),new Box("fleet",1.23f,2.83f),
            new Box("house",1.94f,1.44f),new Box("workshop",1.94f,1.44f),new Box("home",1.16f,.34f)
        };
        static readonly Box[] utilityRow={
            new Box("solar",1.8f,1.15f),new Box("charger",.95f,.7f),
            new Box("fuelStation",1.8f,1.2f),new Box("incinerator",2.2f,1.5f)
        };
        static readonly Box shop=new Box(Game.Grocer,2.63f,1.84f);
        // The gate marker is at the truck's cab stop. The opening and both
        // fence panels follow it along the same approach road.
        public static readonly Pos Entrance=new Pos(gate.x-3.06f,gate.z+.57f);
        public static readonly Pos WestFence=new Pos(Entrance.x-2.005f,Entrance.z-3.205f),
            EastFence=new Pos(Entrance.x+2.005f,Entrance.z+3.205f);
        static readonly Box west=new Box(WestFence,1.22f,0,58),
            east=new Box(EastFence,1.22f,0,58), truck=new Box(gate,2.83f,1.22f,2.6f);

        // A wreck can still stick out even though its base hasn't been dug free.
        // Match the orientation and the dimensions of its visible upper section.
        public static void Scrap(Game g,Piece item,float surface)
        {
            float cover=surface-item.y;
            if(cover>sizes[item.kind].radius*1.6f || item.y>g.p.y+1.95f)return;
            float w,d,height;
            switch(item.kind)
            {
                case "car": w=cover>.88f?.8f:.94f; d=cover>.88f?1.19f:1.79f; height=1.73f; break;
                case "fridge": w=.61f; d=.63f; height=2.51f; break;
                case "washer": w=.62f; d=.61f; height=1.42f; break;
                case "sofa": w=1.2f; d=.54f; height=1.22f; break;
                default:return;
            }
            // Step over a nearly flush edge, but never collide with invisible scrap.
            if(Max(surface,g.p.y)>item.y+height-.13f)return;
            var pos=new Vector2(g.p.x,g.p.z);
            if(new Box(item,w,d,-item.yaw*Rad2Deg).Push(g,ref pos,.37f))
            {
                g.p.x=pos.x;
                g.p.z=pos.y;
            }
        }

        public static bool Blocked(Game g,float x,float z,float radius,bool belts=true)
        {
            var pos=new Vector2(x,z);
            return Pass(g,ref pos,radius,belts);
        }

        internal static bool PushSaucer(Game g,ref Vector2 pos,float radius)
        {
            float dx=pos.x-g.Saucer.x, dz=pos.y-g.Saucer.z;
            float edge=Game.SaucerRadius+radius;
            if(Abs(dx)>=edge||Abs(dz)>=edge)return false;
            float d=Sqrt(dx*dx+dz*dz);
            if(d>=edge-.00001f)return false;
            if(d<.00001f){dx=1;dz=0;d=1;}
            pos.x=g.Saucer.x+dx*(edge/d);
            pos.y=g.Saucer.z+dz*(edge/d);
            return true;
        }

        static bool Pass(Game g,ref Vector2 pos,float radius,bool belts=true)
        {
            bool moved=PushSaucer(g,ref pos,radius);
            moved|=shop.Push(g,ref pos,radius);
            if(pos.y>21-radius)
                foreach(var facility in utilityRow)moved|=facility.Push(g,ref pos,radius);
            if(pos.x<1+radius&&pos.x> -20-radius&&pos.y> -13-radius&&pos.y<13+radius)
            {
                foreach(var obstacle in yard)moved|=obstacle.Push(g,ref pos,radius);
                moved|=west.Push(g,ref pos,radius+.14f);
                moved|=east.Push(g,ref pos,radius+.14f);
                if(g.waiting)moved|=truck.Push(g,ref pos,radius);
            }
            for(int i=0,n=belts?Conveyor.Count(g):0;i<n;i++)
            {
                var at=Conveyor.Position(g,i);
                float reach=Conveyor.HalfDepth+Conveyor.HalfWidth+radius;
                if(Abs(pos.x-at.x)>reach||Abs(pos.y-at.z)>reach)continue;
                moved|=new Box(at,Conveyor.HalfWidth,Conveyor.HalfDepth,
                    Conveyor.Degrees(Conveyor.Turns(g,i))).Push(g,ref pos,radius,
                        Conveyor.Raised(g,i)?Conveyor.Opening:0);
            }
            if(pos.x < -46 || pos.x > 46 || pos.y < g.North || pos.y > 24)
            {
                pos.x=Clamp(pos.x,-46,46);pos.y=Clamp(pos.y,g.North,24);
                moved=true;
            }
            return moved;
        }

        public static void Resolve(Game g,Pos point,float radius=.37f)
        {
            var pos=new Vector2(point.x,point.z);
            for(int i=0;i<8;i++)
            {
                if(!Pass(g,ref pos,radius))
                {
                    point.x=pos.x;point.z=pos.y;
                    return;
                }
            }
            // An old save or a new building can put the player inside two
            // overlapping volumes. Escape a projection cycle at the closest gap.
            for(float r=.025f;r<=8;r+=Min(.2f,r*.25f))
            for(int i=0;i<24;i++)
            {
                float a=i*(PI/12);
                pos=new Vector2(point.x+Cos(a)*r,point.z+Sin(a)*r);
                if(Pass(g,ref pos,radius))continue;
                point.x=pos.x;point.z=pos.y;
                return;
            }
        }
    }
}
