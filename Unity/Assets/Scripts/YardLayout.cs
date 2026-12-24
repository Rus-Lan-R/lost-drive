using static LostDrive.Catalog;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class Ground
    {
        // Signed distance to the expanded plots. The notch behind the trailer
        // leaves the hill with the personal belongings intact.
        internal static float LotEdge(float x,float z)
        {
            float workshop=Max(Abs(x+14)-3,Abs(z+4.5f)-7.5f);
            float parking=Max(Abs(x+17.5f)-2,Abs(z+3.5f)-3.5f);
            float house=Max(Abs(x+1.5f)-2.5f,Abs(z+9.5f)-3);
            float entrance=Max(Abs(x+13.5f)-2,Abs(z-4)-2);
            return Min(Min(workshop,entrance),Min(parking,house));
        }

        internal void GradePlot(System.Func<float,float,float> edgeAt)
        {
            for(int j=0;j<Nz;j++)
            for(int i=0;i<Nx;i++)
            {
                float edge=edgeAt(MinX+i*Cell,StartZ+j*Cell);
                if(edge>=3)continue;
                int k=j*Nx+i;
                heights[k]=Min(heights[k],Max(0,edge)*1.12f+Max(0,edge-1)*3);
            }
        }
    }

    public sealed partial class Game
    {
        // Run once for new worlds and for pre-expansion saves. Keep original
        // piece IDs, the quest sector, cargo in transit and player-built belts.
        void PrepareYard()
        {
            if(s.expandedYard)return;
            if(s.hasWaypoint&&s.waypoint!=null)
            {
                if(Pos.Dist(s.waypoint,new Pos(-4.95f,-2.2f))<.01f)s.waypoint=new Pos(pc.x,pc.z);
                else if(Pos.Dist(s.waypoint,new Pos(-8.63f,-1.36f))<.01f)s.waypoint=new Pos(Bed.x,Bed.z);
                else if(Pos.Dist(s.waypoint,new Pos(-7.25f,5.45f))<.01f)s.waypoint=new Pos(gate.x,gate.z);
            }
            ground.GradePlot(Ground.LotEdge);
            foreach(var item in s.items)
            {
                if(item.id==s.held)continue;
                float edge=Ground.LotEdge(item.x,item.z);
                if(edge>=3)continue;
                float radius=sizes[item.kind].radius;
                bool move=edge<radius&&item.id!=s.heroDisk;
                if(move)MoveToRim(item,radius,Ground.LotEdge);
                float surface=ground.Get(item.x,item.z);
                if(!move&&(!item.buried||item.y<surface-.01f))continue;
                // Previously uncovered loot must not be buried again on migration.
                item.depth=item.buried?Min(item.depth,Max(0,surface-.01f)):0;
                item.y=surface-item.depth;
                item.buried=item.depth>.01f;
            }
            s.expandedYard=true;
        }

        void MoveToRim(Piece item,float radius,System.Func<float,float,float> edge)
        {
            // Find free space on the adjacent heap, not in the middle of the driveway.
            var point=new Pos();
            for(float r=.5f;r<=14;r+=.5f)
            for(int i=0;i<24;i++)
            {
                float angle=(i+item.id%24)*PI/12;
                point.x=item.x+r*Cos(angle);
                point.z=item.z+r*Sin(angle);
                if(Abs(point.x)>46-radius||point.z<North+radius||point.z>24-radius||
                    edge(point.x,point.z)<radius+.3f||ground.Get(point.x,point.z)<.5f||
                    Conveyor.OverlapsAny(this,point,radius))continue;
                bool free=true;
                foreach(var other in s.items)
                    if(other!=item&&Pos.Dist(point,other)<radius+sizes[other.kind].radius)
                    {free=false;break;}
                if(!free)continue;
                item.x=point.x;item.z=point.z;
                return;
            }
        }
    }
}
