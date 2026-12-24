using UnityEngine;
using static UnityEngine.Mathf;
using static LostDrive.Catalog;

namespace LostDrive
{
    public sealed partial class Game
    {
        public const float BladeFront=1.95f;
        public float BladeWidth=>1.10f+.15f*Bonus("loader"); // Half span of the cutting edge.
        public float BladeDepth=>.90f+.15f*Bonus("loader");
        public float BladeLoad { get; private set; }
        public float LoaderDistance { get; private set; }
        readonly Pos driveInput=new Pos(), contactPoint=new Pos();
        float lastScrape;

        // A left click steers towards the pointer. Space or the touch action
        // drives straight when there's no steering input. No work while parked.
        void DriveLoader(float dt, Pos move, Pos aim, bool forward)
        {
            float x=p.x,z=p.z;
            if (aim!=null)
            {
                float dx=aim.x-x,dz=aim.z-z;
                float d=Sqrt(dx*dx+dz*dz);
                driveInput.x=d>.55f?dx/Max(1,d):0;
                driveInput.z=d>.55f?dz/Max(1,d):0;
                move=driveInput;
            }
            else if (forward && (move==null||move.x*move.x+move.z*move.z<.0001f))
            {
                driveInput.x=Sin(p.yaw);
                driveInput.z=Cos(p.yaw);
                move=driveInput;
            }

            motion.Move(this,dt,move,null,false,false);
            BladeLoad=0;
            float travel=motion.loaderTravel;
            if (travel<=.00001f) return;
            float fx=Sin(p.yaw),fz=Cos(p.yaw),half=BladeWidth;
            // Test the moving edge, including extension plates. A turn next to a
            // wall can start in contact, so always allow turning away from it.
            for (int i=-3;i<=3;i++)
            {
                float side=i*(half-.15f)/3;
                float ax=p.x+fx*(BladeFront-.11f)+fz*side;
                float az=p.z+fz*(BladeFront-.11f)-fx*side;
                if (!YardObstacles.Blocked(this,ax,az,.25f)) continue;
                p.x=x;p.z=z;
                p.y=ground.Get(x,z);
                motion.loaderTravel=0;
                return;
            }
            LoaderDistance+=travel;

            // Use the old surface to distinguish protruding scrap from things
            // still buried under it, before the moving ridge covers their feet.
            foreach(var item in s.items)
            {
                if (item.id==s.held || item.kind=="disk" || item.kind=="clue") continue;
                float dx=item.x-p.x,dz=item.z-p.z;
                if (Abs(dx)>5 || Abs(dz)>5) continue;
                float along=dx*fx+dz*fz;
                if (along<.75f) continue;
                var info=sizes[item.kind];
                float across=Abs(dx*fz-dz*fx);
                float flank=Max(0,across-half);
                if (flank>=info.radius) continue;
                float contact=BladeFront+Sqrt(info.radius*info.radius-flank*flank);
                if (along>=contact || !OwnsLand(item)) continue;
                float surface=ground.Get(item.x,item.z);
                if (item.y>surface+1.25f || item.y>p.y+2.1f+info.radius ||
                    item.y+1.2f+info.radius<p.y) continue;
                if (item.buried && surface-item.y>Min(BladeDepth,info.radius*1.55f)) continue;

                // Advance to the face of the scoop, with limited correction for
                // a freshly equipped loader or a piece nudged back by a neighbour.
                float shift=Min(contact-along,travel*1.65f);
                float nx=item.x+fx*shift,nz=item.z+fz*shift;
                BladeLoad=Max(BladeLoad,.13f+.17f*info.weight);
                if (!OwnsLand(nx,nz) || YardObstacles.Blocked(this,nx,nz,Min(info.radius,.65f),false)) continue;
                item.buried=false;
                item.pile=0;
                item.x=nx;item.z=nz;
                item.y=Max(item.y,ground.Get(nx,nz));
                // Leave enough momentum to roll off the lip. Never add an
                // impulse on top of last tick's impulse while pushing.
                float speed=Min(4.55f,travel/dt)*(.26f-.035f*info.weight);
                item.vx=fx*speed;item.vz=fz*speed;
                if (item.kind=="tire")
                    item.roll+=shift*(fx*Sin(item.yaw)+fz*Cos(item.yaw))/.44f;
            }

            float shifted=ground.PushBlade(this,travel);
            s.awards.pushed+=shifted;
            BladeLoad=Max(BladeLoad,Clamp01(ground.BladeVolume/(half*BladeDepth*8)));
            if (shifted>0)
                BladeLoad=Max(BladeLoad,Clamp01(shifted/(travel*2*half*BladeDepth)));
            if (BladeLoad>0 && s.time>=lastScrape)
            {
                lastScrape=s.time+.18f;
                contactPoint.x=p.x+fx*BladeFront;
                contactPoint.z=p.z+fz*BladeFront;
                dust?.Invoke(contactPoint,.45f+.48f*BladeLoad);
                notify?.Invoke(null,"scrape",null);
            }
        }
    }
}
