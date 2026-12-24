using static LostDrive.Catalog;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class Game
    {
        public const float SaucerRadius=3.35f;
        public Pos Saucer=>s.saucer;

        // Reserve the crash site only once, after the seeded yard has been generated.
        // Legacy saves may have an entire production line on the original slope.
        void PrepareSaucer()
        {
            // JsonUtility can supply an empty inline Pos when an old save lacks the field.
            if(s.saucer!=null&&(s.saucer.x!=0||s.saucer.z!=0))return;
            s.saucer=CrashSite();
            foreach(var item in s.items)
            {
                if(item.id==s.held||item.id==s.heroDisk)continue;
                float size=sizes[item.kind].radius;
                if(Pos.Dist(item,Saucer)<SaucerRadius+size)MoveOffHull(item,size);
            }
        }

        Pos CrashSite()
        {
            var spot=new Pos(-41,-38);
            bool Near(Pos unit)=>unit!=null&&Pos.Dist(spot,unit)<SaucerRadius+1.8f;
            // Stay close to the north-west corner, then try the other corners if
            // the player covered the entire area with equipment before updating.
            foreach(float x in new[]{-41f,-37f,41f,37f})
            foreach(float z in new[]{-38f,-46f,-32f,18f,12f})
            {
                spot.x=x; spot.z=z;
                if(Conveyor.OverlapsAny(this,spot,SaucerRadius+.5f)||Near(target)||Near(Arm)||
                   (s.lampPlaced&&Near(s.lamp))||(s.hasSite&&(Near(s.site)||Near(s.digbot)||
                   Near(s.radar)||Near(s.stacker)||Near(s.spider))))continue;
                return spot;
            }
            return new Pos(-41,-38);
        }

        void MoveOffHull(Piece item,float size)
        {
            // Match the remaining cover of a previously excavated piece. Prefer
            // a free patch on the same heap, without using the gameplay RNG.
            float depth=item.buried?Max(0,ground.Get(item.x,item.z)-item.y):0;
            float heading=Atan2(item.z-Saucer.z,item.x-Saucer.x);
            var spot=new Pos();
            float best=-1;
            for(float r=SaucerRadius+size+.16f;r<14;r+=.5f)
            for(int i=0;i<32;i++)
            {
                float angle=heading+(i%2==0?i:-i-1)*PI/32;
                spot.x=Saucer.x+r*Cos(angle);
                spot.z=Saucer.z+r*Sin(angle);
                if(Abs(spot.x)>46-size||spot.z<North+size||spot.z>24-size||
                   Conveyor.OverlapsAny(this,spot,size))continue;
                float h=ground.Get(spot.x,spot.z);
                float cover=Min(depth,Max(0,h-.01f));
                if(cover<=best)continue;
                bool free=true;
                foreach(var other in s.items)
                    if(other!=item&&other.id!=s.held&&Pos.Dist(spot,other)<size+sizes[other.kind].radius)
                    {free=false;break;}
                if(!free)continue;
                item.x=spot.x; item.z=spot.z; item.y=h-cover;
                item.depth=best=cover; item.buried=cover>.01f;
                if(cover>=depth)return;
            }
        }
    }
}
