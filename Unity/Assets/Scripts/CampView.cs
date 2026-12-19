using UnityEngine;
using static LostDrive.Catalog;

namespace LostDrive
{
    public sealed partial class YardView
    {
        // Stand the masts beside the intake and outside the truck's reversing path.
        static readonly Pos intakePost = new Pos(-7.48f,1.26f);
        static readonly Pos[] yardPosts = {
            new Pos(2.6f,11.75f), new Pos(-18.25f,14.2f), new Pos(8.8f,17.1f)
        };
        static readonly string[] postNames = { "southPost", "westPost", "eastPost" };

        void Fixture(string id, string model, Pos at, float yaw, float offset = 0)
        {
            float x=at.x+offset;
            var point=new Vector3(x,g.ground.Get(x,at.z),-at.z);
            if(!buildings.TryGetValue(id,out var t))
                buildings[id]=Place(model,point,yaw);
            else t.position=point;
        }

        void FurnishYard()
        {
            Fixture("cot","cot",Game.Bed,0);
            if(g.Has("flood")) Fixture("intakePost","floodlight",intakePost,-85);
            if(g.Has("towers"))
                for(int i=0;i<yardPosts.Length;i++)
                {
                    var post=yardPosts[i];
                    float yaw=Mathf.Atan2(post.x-pads[i].x,pads[i].z-post.z)*Mathf.Rad2Deg;
                    Fixture(postNames[i],"floodlight",post,yaw);
                }
            if(g.Has("portable")&&g.s.lampPlaced)
                Fixture("portablePost","floodlight",g.s.lamp,55,.89f);
        }
    }
}
