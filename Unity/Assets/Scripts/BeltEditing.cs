using UnityEngine;
using static UnityEngine.Mathf;
using static LostDrive.Catalog;

namespace LostDrive
{
    public static partial class Conveyor
    {
        // Take the snapshot before changing the section count or reordering
        // decks. A stored arm has no deck and remains in stock during edits.
        static int[] CaptureArmMounts(Game g)
        {
            var mounts = new int[g.ArmCount];
            for (int i=0;i<mounts.Length;i++) mounts[i]=g.ArmSectionAt(i);
            return mounts;
        }

        static void RemapArmMounts(Game g, int[] mounts, System.Func<int,int> shift, int removed=-1)
        {
            if (mounts.Length==0) return;
            var occupied = new bool[Count(g)];
            for (int i=1;i<occupied.Length;i++)
            {
                int receiver=Receiver(g,i);
                if (receiver>=0) occupied[receiver]=true;
            }
            // First reserve the arms that still have their physical intake.
            // A change of section number alone must not restart a grab.
            for (int i=0;i<mounts.Length;i++)
            {
                int old=mounts[i];
                if (old<0 || old==removed) continue;
                int next=shift(old);
                if (occupied[next]) continue;
                occupied[next]=true;
                if (old!=next) g.SetArmMount(i,next,false);
                mounts[i]=-1;
            }
            // A removed intake or a new junction may displace another arm.
            // Follow its branch, keeping the arm and cargo in stock on conflict.
            for (int i=0;i<mounts.Length;i++)
            {
                if (mounts[i]<0) continue;
                int tip=OutletTip(g,Max(0,shift(mounts[i])));
                g.SetArmMount(i,occupied[tip] ? -1 : tip,true);
                occupied[tip]=true;
            }
        }

        // Preview all new footprints together. A link can enter the space vacated
        // by its neighbour, but cannot overlap another proposed or stationary link.
        public static string GroupProblem(Game g, BeltSection[] parts, out int broken)
        {
            broken = -1;
            if (parts == null || parts.Length != Count(g)) return "Выбери линию заново";
            for (int i=0;i<parts.Length;i++)
            {
                var link = parts[i];
                if (link == null) continue;
                int parent = Receiver(g,i);
                if (parent >= 0 && parts[parent] == null) return "Выбери всю линию";
                if (parent != Local && broken < 0)
                {
                    Pos target = parent < 0 ? bin : End(parts[parent],parts[parent].turns,false);
                    if (!Linked(i,End(link,link.turns,true),target)) broken=i;
                }
                // Stationary decks may already be carrying loose scrap. Each
                // moved deck still checks its footprint against all neighbours.
                if (SamePose(g,i,link,link.turns,link.raised)) continue;
                var reason = Problem(g,link,link.turns,i,link.raised,parts);
                if (reason != null) return "№"+(i+1)+"  ·  "+reason;
            }
            return null;
        }

        public static bool MoveGroup(Game g, BeltSection[] parts)
        {
            if (GroupProblem(g,parts,out _) != null) return false;
            for (int i=0;i<parts.Length;i++)
            {
                var link=parts[i];
                if (link==null || SamePose(g,i,link,link.turns,link.raised)) continue;
                g.ground.ReleaseBelt(Position(g,i));
                if (i==0)
                {
                    g.s.conveyor=new Pos(link.x,link.z);
                    g.s.hasConveyorPosition=true;
                    g.s.conveyorTurns=NormalizeTurns(link.turns);
                    g.s.conveyorRaised=link.raised;
                }
                else
                {
                    var installed=g.s.extensions[i-1];
                    installed.x=link.x;
                    installed.z=link.z;
                    installed.turns=NormalizeTurns(link.turns);
                    installed.raised=link.raised;
                }
                int arm=g.ArmAt(i);
                if (arm>=0) g.SetArmMount(arm,i,true);
            }
            g.ResetBeltDock();
            if (NeedsClearance(g,null,0,false,parts)) ClearDeck(g);
            return true;
        }

        // Ordinary sections can only feed an earlier section. Hoppers have
        // their own routing and can reorder the network through SetOutlet.
        public static bool CanDock(Game g,int index,int target) =>
            target>=0 && target<index && index<=Count(g) && !HasOutlet(g,index);

        // A tap on a free inlet continues the belt. At a T, use the side
        // from which the player approached instead of jumping across the line.
        public static bool DockAtInlet(Game g,int index,int target,Pos from,bool raised,
                                       out Pos point,out int heading)
        {
            point=null;
            heading=0;
            if (!CanDock(g,index,target)) return false;
            int face=Turns(g,target);
            if (HasFeeder(g,target,index))
            {
                float side=Vector2.Dot(Center(from)-Input(g,target),Axis(face));
                face=TurnBy(face,side<0?-2:2);
            }
            return TryDock(g,index,target,face,raised,true,out point,out heading);
        }

        // Try the requested angle first, then alternate left and right.
        // Keep the first footprint for the red preview if every fit is blocked.
        public static bool TryDock(Game g,int index,int target,int turns,bool raised,bool findAngle,
                                   out Pos point,out int heading)
        {
            point=null;
            heading=turns;
            if (index==0 ? target!=-1 || HasOutlet(g,0) : !CanDock(g,index,target)) return false;
            var inlet=Target(g,target);
            float best=float.PositiveInfinity;
            for (int i=0;i<(findAngle?8:1);i++)
            {
                int offset=i%2==0 ? -i/2 : (i+1)/2;
                int angle=TurnBy(turns,offset);
                var at=Extend(g,angle,index,target,raised);
                if (i==0) point=at;
                var output=Center(at)+Port*Forward(angle);
                if (!Linked(index,output,inlet) || Problem(g,at,angle,index,raised)!=null) continue;
                // Preserve both neighbours before shortening the transfer.
                float score=(output-inlet).magnitude+Abs(offset)*.6f+
                    (BreaksFeeders(g,index,at,angle)?10:0);
                if (score<best) { point=at; heading=angle; best=score; }
                if (best<=Max(.88f,Abs(offset)*.6f) || (index==0 && best<4)) break;
            }
            return best<float.PositiveInfinity;
        }

        // This is a placement aid only. Actual transfer distances are unchanged.
        const float SnapRadius=1.7f;
        public static Pos SnapJoint(Game g, Pos cursor, int turns, int index, int preferred, bool raised, out int parent)
        {
            parent=preferred;
            if (preferred==Local || index<0 || index>Count(g) || HasOutlet(g,index)) return cursor;
            Vector2 f=Forward(turns), center=Center(cursor);
            float best=SnapRadius*SnapRadius;
            float reach=SnapRadius+(index==0?BinReach:SectionReach);
            Pos result=cursor;
            for(int i=index==0?-1:0;i<index;i++)
            {
                var anchor=Target(g,i)-Port*f;
                if ((anchor-center).sqrMagnitude>reach*reach) continue;
                var snap=anchor+JointGap(g,index,i,f);
                float score=(snap-center).sqrMagnitude+(i==preferred?0:.25f);
                if (score>=best) continue;
                var candidate=new Pos(snap.x,snap.y);
                if(Problem(g,candidate,turns,index,raised)!=null)continue;
                // A valid manual fit between two neighbours beats a snap
                // that would pull the upstream belt out of reach.
                if(BreaksFeeders(g,index,candidate,turns) && !BreaksFeeders(g,index,cursor,turns))continue;
                parent=i;
                best=score;
                result=candidate;
            }
            return result;
        }

        public static bool Reconnect(Game g, Pos at, int turns, int index, int receiver, bool high)
        {
            if (index>=Count(g) || !CanDock(g,index,receiver) ||
                !Linked(index,Center(at)+Port*Forward(turns),Input(g,receiver))) return false;
            if (!Move(g,at,turns,index,-1,high)) return false;
            var mounts=CaptureArmMounts(g);
            g.s.extensions[index-1].receiver=receiver+1;
            RemapArmMounts(g,mounts,i=>i);
            return true;
        }
    }
}
